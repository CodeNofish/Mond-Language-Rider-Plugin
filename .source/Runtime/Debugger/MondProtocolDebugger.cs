using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Threading;
using System.Linq;
using Fishwork.Mond.Libraries.Json;

namespace Fishwork.Mond.Debugger;

/// <summary>
/// 基于 JSON 调试协议的调试器基类：把客户端请求翻译成断点、单步、求值和堆栈查询等操作，
/// 并在断点命中间隔中广播状态通知。派生类只需实现 Send 把 JSON 消息送到具体传输通道。
/// </summary>
/// <summary>
/// Abstract class for developing debuggers based on Mond's JSON-based debug protocol.
/// </summary>
public abstract class MondProtocolDebugger : MondDebugger {
  // 协议版本随断点/状态消息格式变化，客户端需据此兼容
  public const int ProtocolVersion = 2;

  // 求值串行化，防止多个表达式同时改写全局状态；超时后强制请求一次中断
  private SemaphoreSlim _evalSemaphore;
  private bool _evalTimedOut;

  // 仅暂停期间有效：上下文、等待客户端动作的 Task 以及当前位置快照
  private MondDebugContext _context;
  private TaskCompletionSource<MondDebugAction> _breaker;
  private BreakPosition _position;

  /// <summary>
  /// Send debug state notification messages to the debugger client.
  /// </summary>
  /// <param name="json">The message JSON which needs to be sent.</param>
  protected abstract void Send(string json);

  /// <summary>
  /// Gets the initial debugger state to send to the debugger client when attaching.
  /// </summary>
  /// <returns>Initial state JSON to be sent to the debugger client.</returns>
  public string GetInitialState() {
    GetState(out var isRunning, out _);

    var message = MondValue.Object();
    message["type"] = "initialState";
    message["version"] = ProtocolVersion;
    message["isRunning"] = isRunning;

    return JsonModule.Serialize(message);
  }

  /// <summary>
  /// Handles a request sent from the debugger client.
  /// </summary>
  /// <param name="requestJson">The request JSON sent from the debugger client.</param>
  /// <returns>Response JSON to be sent back to the debugger client.</returns>
  public string HandleRequest(string requestJson) {
    MondValue obj;
    try {
      obj = JsonModule.Deserialize(requestJson);
    } catch (Exception e) {
      throw new ArgumentException($"Failed to deserialize request JSON: {requestJson}", nameof(requestJson), e);
    }

    try {
      // 协议按 type 分发；任何处理异常统一转换为 error 响应，避免断连客户端
      switch (obj["type"]) {
      case "action": {
        var value = (string)obj["action"];

        // "break" 是异步请求：只置标志，等下一个检查点才真正暂停
        if (value == "break") {
          RequestBreak();
          return ReplyWithOk();
        }

        PerformAction(ParseAction(value));
        return ReplyWithOk();
      }

      case "stackTrace": {
        var stackFrames = GetStackFramesArray();
        var response = MondValue.Object();
        response["stackFrames"] = stackFrames;
        return ReplyWithOk(response);
      }

      case "setBreakpoints": {
        var programId = GetProgramId();
        var breakpoints = obj["breakpoints"].AsList
          .Select(o => (Line: (int)o["line"], Column: Utility.GetInt(o, "column")))
          .ToList();

        var breakpointStatements = SetBreakpoints(programId, breakpoints);

        var response = MondValue.Object();
        response["programId"] = programId;
        response["breakpoints"] = MondValue.Array(breakpointStatements.Select(Utility.JsonBreakpoint));
        return ReplyWithOk(response);
      }

      case "getBreakpointLocations": {
        var programId = GetProgramId();
        var startLine = (int)obj["line"];
        var startColumn = Utility.GetInt(obj, "column") ?? int.MinValue;
        var endLine = Utility.GetInt(obj, "endLine") ?? startLine;
        var endColumn = Utility.GetInt(obj, "endColumn") ?? int.MaxValue;

        var breakpointLocations = GetBreakpointLocations(programId, startLine, startColumn, endLine, endColumn);

        var response = MondValue.Object();
        response["programId"] = programId;
        response["locations"] = MondValue.Array(breakpointLocations.Select(Utility.JsonBreakpoint));
        return ReplyWithOk(response);
      }

      case "eval": {
        // 空表达式表示请求局部变量列表，非空则按当前帧求值
        var expression = (string)obj["expression"];
        var value = string.IsNullOrWhiteSpace(expression)
          ? GetLocals()
          : Evaluate(expression);

        var response = MondValue.Object();
        response["value"] = value.ToString();
        response["type"] = value.Type.GetName();
        response["properties"] = Utility.JsonValueProperties(value);
        return ReplyWithOk(response);
      }

      default: {
        var response = MondValue.Object();
        response["status"] = "error";
        response["error"] = $"unhandled type {obj["type"]}";
        return ReplyWith(response);
      }
      }

      // 客户端可用数值 ID 或文件路径定位程序；路径匹配为后缀不区分大小写
      int GetProgramId() {
        var programId = obj["programId"];
        if (programId.Type == MondValueType.Number)
          return (int)programId;

        var programPath = obj["programPath"];
        if (programPath.Type == MondValueType.String)
          return FindProgramIndex(programPath);

        throw new InvalidOperationException("Both Program ID and Program Path were unspecified");
      }
    } catch (Exception e) {
      HandleRequestError(e);

      var response = MondValue.Object();
      response["status"] = "error";
      response["error"] = e.Message;
      return ReplyWith(response);
    }

    string ReplyWithOk(MondValue responseObj = default) {
      if (responseObj.Type != MondValueType.Object)
        responseObj = MondValue.Object();

      responseObj["status"] = "ok";
      return ReplyWith(responseObj);
    }

    string ReplyWith(MondValue responseObj) {
      responseObj["seq"] = obj["seq"];
      return JsonModule.Serialize(responseObj);
    }
  }

  /// <summary>
  /// Called when a request from the debugger client threw an exception.
  /// </summary>
  /// <param name="exception">The exception that was caught.</param>
  protected virtual void HandleRequestError(Exception exception) { }

  /// <summary>
  /// Requests for the runtime to pause execution as soon as possible.
  /// </summary>
  public void RequestBreak() {
    IsBreakRequested = true;
  }

  /// <summary>
  /// 附加时初始化求值信号量和暂停状态；每次附加都会重建这些运行时资源。
  /// </summary>
  protected override void OnAttached() {
    _evalSemaphore = new SemaphoreSlim(1);
    _evalTimedOut = false;
    _breaker = null;
  }

  /// <summary>
  /// 断开时释放仍被阻塞的断点处理线程，使其按继续执行返回。
  /// </summary>
  protected override void OnDetached() {
    _breaker?.SetResult(MondDebugAction.Run);
  }

  /// <summary>
  /// 断点命中入口：广播暂停状态后阻塞，直到客户端发来继续/单步动作。
  /// 求值超时或调试信息不完整时直接给出安全动作，避免卡死虚拟机线程。
  /// </summary>
  /// <returns>虚拟机恢复执行时采用的动作。</returns>
  protected override MondDebugAction OnBreak(MondDebugContext context, int address) {
    // 上一次求值超时时，先把超时异常传回虚拟机再恢复执行
    if (_evalTimedOut) {
      _evalTimedOut = false;
      throw new MondRuntimeException("Execution timed out");
    }

    // 表达式求值自身触发的断点不应再次暂停，否则会死锁在同一线程上
    if (_evalSemaphore.CurrentCount == 0)
      return MondDebugAction.Run;

    // if missing debug info, leave the function
    if (IsMissingDebugInfo(context.Program.DebugInfo))
      return MondDebugAction.StepOut;

    lock (SyncRoot) {
      if (_breaker != null)
        throw new InvalidOperationException("Debugger hit breakpoint while waiting on another");

      _context = context;
      _breaker = new TaskCompletionSource<MondDebugAction>();
    }

    // update the current state
    UpdateState(context, address);

    // block until an action is set
    return WaitForAction();
  }

  /// <summary>
  /// 同步等待客户端设置动作，随后清理暂停状态并广播“恢复运行”。
  /// </summary>
  /// <returns>客户端选择的调试动作。</returns>
  private MondDebugAction WaitForAction() {
    var result = _breaker.Task.Result;

    lock (SyncRoot) {
      _context = null;
      _breaker = null;
    }

    var message = MondValue.Object();
    message["type"] = "state";
    message["isRunning"] = true;

    Broadcast(message);

    return result;
  }

  /// <summary>
  /// 在锁内读取运行状态与最近一次命中位置，保证两个值来自同一快照。
  /// </summary>
  private void GetState(out bool isRunning, out BreakPosition position) {
    lock (SyncRoot) {
      isRunning = _breaker == null;
      position = _position;
    }
  }

  /// <summary>
  /// 把客户端选择的动作交给正在等待的断点处理线程；未暂停时调用无副作用。
  /// </summary>
  private void PerformAction(MondDebugAction action) {
    _breaker?.SetResult(action);
  }

  /// <summary>
  /// 把客户端请求的行/列解析为语句地址并重建断点表；返回值与请求一一对应，无法绑定处为 null。
  /// 同一语句只绑定一次，避免多行请求在编辑器里堆叠成多个断点。
  /// </summary>
  /// <summary>
  /// Resolves each requested breakpoint to the statement it will actually break on. The returned list
  /// always has one entry per request, in the same order, and contains null where nothing could be bound.
  /// </summary>
  private List<MondDebugInfo.Statement?> SetBreakpoints(int programId, List<(int Line, int? Column)> breakpoints) {
    lock (SyncRoot) {
      var resolved = new List<MondDebugInfo.Statement?>(breakpoints.Count);

      if (programId < 0 || programId >= Programs.Count) {
        for (var i = 0; i < breakpoints.Count; i++) resolved.Add(null);

        return resolved;
      }

      var program = Programs[programId];
      var statements = program.DebugInfo?.Statements;
      // setBreakpoints 是全量替换语义，先清空旧断点再绑定新请求
      ClearBreakpoints(program);

      var candidates = breakpoints
        .Select(bp => statements == null ? null : FindBreakpointStatement(statements, bp.Line, bp.Column))
        .ToList();

      // several requests can land on the same statement, which would otherwise leave the client
      // showing a pile of breakpoints on one line - only the first one to claim a statement binds
      var claimed = new HashSet<int>();

      foreach (var candidate in candidates)
        if (candidate != null && claimed.Add(candidate.Value.Address)) {
          AddBreakpoint(program, candidate.Value.Address);
          resolved.Add(candidate);
        } else {
          resolved.Add(null);
        }

      return resolved;
    }
  }

  /// <summary>
  /// 在指定行（可精确到列）上寻找语句首地址；同一行有多条语句时取最靠前的一条。
  /// </summary>
  /// <returns>可绑定断点的语句，没有匹配时返回 null。</returns>
  private static MondDebugInfo.Statement? FindBreakpointStatement(IEnumerable<MondDebugInfo.Statement> statements, int line, int? column) {
    // the VM only breaks on checkpoint instructions, which line up with statement addresses, so a
    // breakpoint only binds if the requested line actually starts a statement - it never moves to
    // another line, otherwise blank lines would stack their breakpoints onto the next line of code
    var candidates = column == null
      ? statements.Where(s => s.StartLineNumber == line)
      : statements.Where(s => s.StartLineNumber == line && s.StartColumnNumber == column);

    return candidates
      .OrderBy(s => s.StartColumnNumber)
      .Select(s => (MondDebugInfo.Statement?)s)
      .FirstOrDefault();
  }

  /// <summary>
  /// 查询指定源码范围内所有可设置断点的语句位置，用于编辑器显示断点可用位置。
  /// </summary>
  /// <returns>程序不存在或无调试信息时返回空列表。</returns>
  private List<MondDebugInfo.Statement> GetBreakpointLocations(int programId, int startLine, int startColumn, int endLine, int endColumn) {
    lock (SyncRoot) {
      if (programId < 0 || programId >= Programs.Count)
        return new List<MondDebugInfo.Statement>();

      var program = Programs[programId];
      return program.DebugInfo.FindStatements(startLine, startColumn, endLine, endColumn).ToList();
    }
  }

  /// <summary>
  /// 根据命中地址更新位置快照并向客户端广播暂停状态；同时标记是否由断点触发。
  /// </summary>
  private void UpdateState(MondDebugContext context, int address) {
    var program = context.Program;
    var debugInfo = program.DebugInfo;

    // find out where we are in the source code
    var statement = debugInfo.FindStatement(address);
    if (!statement.HasValue) {
      var position = debugInfo.FindPosition(address);

      if (position.HasValue) {
        var line = position.Value.LineNumber;
        var column = position.Value.ColumnNumber;
        statement = new MondDebugInfo.Statement(0, line, column, line, column);
      } else {
        statement = new MondDebugInfo.Statement(0, -1, -1, -1, -1);
      }
    }

    // apply new state and broadcast it
    MondValue message;
    lock (SyncRoot) {
      var stmtValue = statement.Value;
      var programId = FindProgramIndex(program);

      // 区分主动请求暂停与命中断点，客户端据此展示不同的状态提示
      var stoppedOnBreakpoint = ProgramBreakpoints.TryGetValue(program, out var breakpoints) &&
                                breakpoints.Contains(address);

      _position = new BreakPosition(
        programId,
        program.DebugInfo?.FileName,
        stmtValue.StartLineNumber,
        stmtValue.StartColumnNumber,
        stmtValue.EndLineNumber,
        stmtValue.EndColumnNumber);

      message = MondValue.Object();
      message["type"] = "state";
      message["isRunning"] = false;
      message["stoppedOnBreakpoint"] = stoppedOnBreakpoint;
    }

    Broadcast(message);
  }

  /// <summary>
  /// 把上下文中的调用栈转换为 JSON 数组；未暂停时返回空数组。
  /// </summary>
  private MondValue GetStackFramesArray() {
    if (_context == null)
      return MondValue.Array();

    var entries = _context.CallStack;
    var objs = new List<MondValue>(entries.Count);

    foreach (var entry in entries) {
      var programId = FindProgramIndex(entry.Program);
      objs.Add(Utility.JsonCallStackEntry(programId, entry));
    }

    return MondValue.Array(objs);
  }

  /// <summary>
  /// 返回当前帧的局部变量集合；未暂停时返回空对象。
  /// </summary>
  private MondValue GetLocals() {
    return _context?.GetLocals() ?? MondValue.Object();
  }

  /// <summary>
  /// 在断点帧上求值表达式：串行化访问，并用 500ms 定时器强制中断死循环式表达式。
  /// 超时通过请求下一次 VM 中断来恢复控制，错误以字符串形式返回给客户端。
  /// </summary>
  /// <returns>求值结果，或失败时的错误消息。</returns>
  private MondValue Evaluate(string expression) {
    if (_context == null)
      return MondValue.Undefined;

    try {
      _evalSemaphore.Wait();

      // 定时器只请求中断，具体抛出超时异常由 OnBreak 在下一个检查点完成
      Timer timer = null;
      try {
        timer = new Timer(_ => {
          _evalTimedOut = true;
          IsBreakRequested = true;
        }, null, -1, -1);

        _evalTimedOut = false;
        timer.Change(500, -1);

        // 编译并执行表达式，期间会临时占用全局变量槽
        return _context.Evaluate(expression);

      } finally {
        timer?.Change(-1, -1);
        timer?.Dispose();
        _evalTimedOut = false;

        _evalSemaphore.Release();
      }

    } catch (Exception e) {
      return e.Message;
    }
  }

  /// <summary>
  /// 返回程序在调试器程序表中的索引；未注册时返回 -1。
  /// </summary>
  private int FindProgramIndex(MondProgram program) {
    lock (SyncRoot) {
      return Programs.IndexOf(program);
    }
  }

  /// <summary>
  /// 按文件路径后缀查找程序索引；匹配时不区分大小写，未找到返回 -1。
  /// </summary>
  private int FindProgramIndex(string path) {
    lock (SyncRoot) {
      return Programs.FindIndex(p => p.DebugInfo?.FileName?.EndsWith(path, StringComparison.InvariantCultureIgnoreCase) ?? false);
    }
  }

  /// <summary>
  /// 序列化消息并通过派生类实现的通道发送给调试器客户端。
  /// </summary>
  private void Broadcast(MondValue obj) {
    var data = JsonModule.Serialize(obj);
    Send(data);
  }

  /// <summary>
  /// 判断调试信息是否缺失到无法安全单步；缺任一核心表都应跳过无信息的帧。
  /// </summary>
  private static bool IsMissingDebugInfo(MondDebugInfo debugInfo) {
    return
      debugInfo == null ||
      debugInfo.SourceCode == null ||
      debugInfo.Functions == null ||
      debugInfo.Lines == null ||
      debugInfo.Statements == null ||
      debugInfo.Scopes == null;
  }

  /// <summary>
  /// 把客户端动作字符串映射为内部调试动作；未知值直接抛异常由请求处理器转成 error 响应。
  /// </summary>
  private static MondDebugAction ParseAction(string value) {
    switch (value) {
    case "continue":
      return MondDebugAction.Run;

    case "stepIn":
      return MondDebugAction.StepInto;

    case "stepOver":
      return MondDebugAction.StepOver;

    case "stepOut":
      return MondDebugAction.StepOut;

    default:
      throw new NotSupportedException("Unknown action: " + value);
    }
  }

  /// <summary>
  /// 协议 JSON 转换辅助：把 MondValue 拆装为客户端需要的断点、堆栈和属性结构。
  /// </summary>
  private static class Utility {
    /// <summary>
    /// 读取可选整数字段；字段不存在或类型不符时返回 null。
    /// </summary>
    public static int? GetInt(MondValue obj, string fieldName) {
      var field = obj[fieldName];
      return field.Type == MondValueType.Number
        ? (int)field
        : null;
    }

    /// <summary>
    /// 把可能为空的语句转换为断点 JSON；无法绑定时输出 null。
    /// </summary>
    public static MondValue JsonBreakpoint(MondDebugInfo.Statement? statement) {
      return statement == null ? MondValue.Null : JsonBreakpoint(statement.Value);
    }

    /// <summary>
    /// 把语句范围转换为断点 JSON，缺省列号用 Undefined 表示。
    /// </summary>
    public static MondValue JsonBreakpoint(MondDebugInfo.Statement statement) {
      var obj = MondValue.Object();
      obj["address"] = statement.Address;
      obj["line"] = statement.StartLineNumber;
      obj["column"] = statement.StartColumnNumber != int.MinValue ? statement.StartColumnNumber : MondValue.Undefined;
      obj["endLine"] = statement.EndLineNumber != int.MinValue ? statement.EndLineNumber : MondValue.Undefined;
      obj["endColumn"] = statement.EndColumnNumber != int.MinValue ? statement.EndColumnNumber : MondValue.Undefined;
      return obj;
    }

    /// <summary>
    /// 把调用栈帧转换为含程序 ID 与源码位置的 JSON 对象。
    /// </summary>
    public static MondValue JsonCallStackEntry(int programId, MondDebugContext.CallStackEntry callStackEntry) {
      var obj = MondValue.Object();
      obj["programId"] = programId;
      obj["address"] = callStackEntry.Address;
      obj["fileName"] = callStackEntry.FileName;
      obj["function"] = callStackEntry.Function;
      obj["line"] = callStackEntry.StartLineNumber;
      obj["column"] = callStackEntry.StartColumnNumber;
      obj["endLine"] = callStackEntry.EndLineNumber ?? MondValue.Undefined;
      obj["endColumn"] = callStackEntry.EndColumnNumber ?? MondValue.Undefined;
      return obj;
    }

    /// <summary>
    /// 展开对象或数组的一层属性，供客户端展示变量面板；其他类型返回空数组。
    /// </summary>
    public static MondValue JsonValueProperties(MondValue value) {
      switch (value.Type) {
      case MondValueType.Object:
        // 只展示基础类型键，避免把复杂键的 ToString 结果塞进变量面板
        var objProperties = value.AsDictionary
          .Where(kvp => IsPrimitive(kvp.Key))
          .Select(kvp => JsonValueProperty(kvp.Key, kvp.Value));
        return MondValue.Array(objProperties);

      case MondValueType.Array:
        var arrayProperties = value.AsList
          .Select((v, i) => JsonValueProperty(i, v));
        return MondValue.Array(arrayProperties);

      default:
        return MondValue.Array();
      }
    }

    /// <summary>
    /// 生成单个属性条目，包含键与值的文本表示及各自类型名。
    /// </summary>
    private static MondValue JsonValueProperty(MondValue key, MondValue value) {
      var property = MondValue.Object();
      property["name"] = key.ToString();
      property["nameType"] = key.Type.GetName();
      property["value"] = value.ToString();
      property["valueType"] = value.Type.GetName();
      return property;
    }

    /// <summary>
    /// 判断键是否适合直接展示为属性名。
    /// </summary>
    private static bool IsPrimitive(in MondValue value) {
      return value.Type != MondValueType.Object &&
             value.Type != MondValueType.Array &&
             value.Type != MondValueType.Function;
    }
  }
}
