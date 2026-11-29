using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Fishwork.Mond.Compiler;
using Fishwork.Mond.VirtualMachine;

namespace Fishwork.Mond.Debugger;

/// <summary>
/// 断点命中时的执行上下文快照：保存当前字节码地址、局部变量槽、参数与调用栈。
/// 对外提供局部变量读取和调试表达式求值，客户端求值期间会临时把局部变量代理挂到全局环境。
/// 上下文仅在断点暂停期间有效，不应跨恢复执行长期持有。
/// </summary>
public class MondDebugContext {
  // 求值期间承载局部变量代理的临时全局键，求值结束后立即恢复原值
  private const string LocalObjectName = "__local";

  private readonly MondState _state;
  private readonly int _address;
  private readonly MondValue[] _locals;
  private readonly ReturnAddress _args;

  // 变量名到读写闭包的映射：闭包捕获当前帧，故快照必须与实际暂停帧一一对应
  private readonly Dictionary<string, (Func<MondValue> Getter, Action<MondValue> Setter)> _localAccessors;
  private readonly MondValue _localObject;

  /// <summary>
  /// 断点所在的可执行程序，用于定位调试信息与字符串表。
  /// </summary>
  public MondProgram Program { get; }

  /// <summary>
  /// 从当前帧到最外层帧的调用栈快照，末尾可能包含本机调用占位项。
  /// </summary>
  public ReadOnlyCollection<CallStackEntry> CallStack { get; }

  /// <summary>
  /// 由虚拟机在断点处创建上下文，并按当前地址解析可见变量与调用栈。
  /// </summary>
  /// <param name="state">暂停的执行状态，用于访问全局变量和求值。</param>
  /// <param name="program">当前执行的程序。</param>
  /// <param name="address">暂停处的字节码地址。</param>
  /// <param name="locals">当前帧的局部变量槽。</param>
  /// <param name="args">当前帧的参数与闭包信息。</param>
  /// <param name="callStack">虚拟机的返回地址数组。</param>
  /// <param name="callStackTop">调用栈顶索引。</param>
  /// <param name="callStackBottom">调用栈底索引，之前为本机调用帧。</param>
  internal MondDebugContext(
    MondState state,
    MondProgram program,
    int address,
    MondValue[] locals,
    ReturnAddress args,
    ReturnAddress[] callStack,
    int callStackTop,
    int callStackBottom) {
    _state = state;
    _address = address;
    _locals = locals;
    _args = args;

    Program = program;
    CallStack = GenerateCallStack(address, callStack, callStackTop, callStackBottom).AsReadOnly();

    _localAccessors = GetLocalAccessors();
    _localObject = CreateLocalObject();
  }

  /// <summary>
  /// 收集当前帧可见的局部变量，会过滤掉与全局表中同名同值的项以减少噪音。
  /// </summary>
  /// <returns>变量名到值的 Mond 对象；每次调用都会新建对象。</returns>
  public MondValue GetLocals() {
    var result = MondValue.Object();
    var globalDict = _state.Global.AsDictionary;

    foreach (var kvp in _localAccessors) {
      var name = kvp.Key;
      var localValue = kvp.Value.Getter();
      var globalValue = _state[name];

      if (!globalDict.ContainsKey(name) || localValue != globalValue) result[name] = localValue;
    }

    return result;
  }

  /// <summary>
  /// 在当前断点帧求值一段 Mond 表达式：包装为 return 语句编译后立即在暂停状态上执行。
  /// 仅应在断点暂停期间调用；每次求值都会编译新程序，属于调试期开销，不适合热路径。
  /// </summary>
  /// <param name="expression">不含 return 的表达式文本。</param>
  /// <returns>表达式的求值结果。</returns>
  public MondValue Evaluate(string expression) {
    var options = new MondCompilerOptions();

    var source = "return " + expression;
    var lexer = new Lexer(source, "debug", options);
    var parser = new Parser(lexer);

    var expr = parser.ParseStatement(false);

    // 把表达式里未在语法上声明的标识符重定向到局部变量代理
    var rewriter = new DebugExpressionRewriter(LocalObjectName);
    expr = expr.Accept(rewriter);

    // 临时暴露代理对象，finally 保证求值失败时也不污染全局环境
    var oldLocal = _state[LocalObjectName];
    _state[LocalObjectName] = _localObject;

    try {
      var program = new ExpressionCompiler(options).Compile(expr, "debug-expr", source);
      return _state.Load(program);
    } finally {
      _state[LocalObjectName] = oldLocal;
    }
  }

  /// <summary>
  /// 创建一个只读语义由访问器控制的代理对象，供表达式重写器以索引方式读写局部变量。
  /// </summary>
  /// <returns>包装了空目标对象的 Mond 代理对象。</returns>
  private MondValue CreateLocalObject() {
    var proxyHandler = MondValue.Object(_state);
    proxyHandler.Prototype = MondValue.Null;

    // 读取变量：参数依次为代理目标和变量名
    proxyHandler["get"] = new MondFunction((_, args) => {
      if (args.Length != 2)
        throw new MondRuntimeException("LocalObject.get: requires 2 parameters");

      var name = (string)args[1];

      if (!_localAccessors.TryGetValue(name, out var accessors))
        throw new MondRuntimeException("`{0}` is not defined", name);

      return accessors.Getter();
    });

    // 写入变量：只读标识符（如 const）在访问器层面直接拒绝
    proxyHandler["set"] = new MondFunction((_, args) => {
      if (args.Length != 3)
        throw new MondRuntimeException("LocalObject.set: requires 3 parameters");

      var name = (string)args[1];
      var value = args[2];

      if (!_localAccessors.TryGetValue(name, out var accessors))
        throw new MondRuntimeException("`{0}` is not defined", name);

      if (accessors.Setter == null)
        throw new MondRuntimeException("`{0}` is read-only", name);

      accessors.Setter(value);
      return value;
    });

    var target = MondValue.Object(_state);
    var obj = MondValue.ProxyObject(target, proxyHandler, _state);
    return obj;
  }

  /// <summary>
  /// 沿调试信息的作用域链向上查找可见标识符，为每种存储位置（全局、闭包、参数、局部变量）生成读写闭包。
  /// 缺少调试信息、局部变量表或匹配作用域时返回空字典。
  /// </summary>
  /// <returns>变量名到读写委托的映射；只读变量的 Setter 为 null。</returns>
  private Dictionary<string, (Func<MondValue>, Action<MondValue>)> GetLocalAccessors() {
    var result = new Dictionary<string, (Func<MondValue>, Action<MondValue>)>();

    var debugInfo = Program.DebugInfo;
    if (debugInfo?.Scopes == null || _locals == null)
      return result;

    var scope = debugInfo.FindScope(_address);
    if (scope == null)
      return result;

    var currentFrameIndex = scope.FrameIndex;
    var scopes = debugInfo.Scopes;
    var id = scope.Id;

    do {
      scope = scopes[id];

      var frameIndex = scope.FrameIndex;

      var identifiers = scope.Identifiers;
      foreach (var ident in identifiers) {
        var name = Program.Strings[ident.Name];
        if (result.ContainsKey(name))
          continue;

        var localId = ident.Id;

        Func<MondValue> getter;
        Action<MondValue> setter;

        // 按存储位置选择读写路径，避免把闭包变量误当成当前帧的局部变量
        if (ident.IsGlobal) {
          // globals (including the standard libraries) live on the state's global
          // object, they never occupy a slot in the frame
          getter = () => _state[name];
          setter = value => _state[name] = value;
        } else if (ident.IsCaptured) {
          getter = () => _args.Closure.Upvalues[frameIndex][localId];
          setter = value => _args.Closure.Upvalues[frameIndex][localId] = value;
        } else if (frameIndex != currentFrameIndex) {
          continue; // not accessible from this frame
        } else if (ident.IsArgument) {
          // 参数通过 ReturnAddress 按索引读写，不占用局部变量槽
          getter = () => _args.GetArgument(localId);
          setter = value => _args.SetArgument(localId, value);
        } else {
          getter = () => _locals[localId];
          setter = value => _locals[localId] = value;
        }

        // 只读标识符只暴露 Getter，写入由代理对象抛出运行时异常
        if (ident.IsReadOnly)
          setter = null;

        result.Add(name, (getter, setter));
      }

      id = scope.ParentId;
    } while (id >= 0);

    return result;
  }

  /// <summary>
  /// 以当前暂停点为栈顶，沿返回地址向下重建脚本调用栈；本机帧折叠为一个占位项。
  /// </summary>
  /// <returns>按“当前帧 → 外层帧”排列的调用栈条目。</returns>
  private List<CallStackEntry> GenerateCallStack(int address, ReturnAddress[] callStack, int callStackTop, int callStackBottom) {
    var result = new List<CallStackEntry>();

    // current location
    result.Add(GenerateCallStackEntry(Program, address));

    // previous locations
    for (var i = callStackTop; i >= 0; i--) {
      if (i == callStackBottom) {
        if (callStackBottom > 0)
          result.Add(new CallStackEntry(null, 0, "[... native ...]", null, 0, -1));

        continue;
      }

      var returnAddress = callStack[i];
      if (returnAddress.IsEntry) continue;

      result.Add(GenerateCallStackEntry(returnAddress.Program, returnAddress.Address));
    }

    return result;
  }

  /// <summary>
  /// 把字节码地址转换为可展示的调用栈条目：优先匹配语句范围，其次匹配单条位置信息。
  /// 没有调试信息时退化为程序哈希和地址十六进制字符串。
  /// </summary>
  /// <returns>包含文件、函数与行列信息的调用栈条目。</returns>
  private static CallStackEntry GenerateCallStackEntry(MondProgram program, int address) {
    var debugInfo = program.DebugInfo;

    if (debugInfo == null)
      return new CallStackEntry(
        program, address, program.GetHashCode().ToString("X8"), address.ToString("X8"), 0, -1);

    var fileName = program.DebugInfo.FileName;
    string function = null;
    var startLineNumber = 0;
    var startColumnNumber = -1;
    int? endLineNumber = null;
    int? endColumnNumber = null;

    var func = program.DebugInfo.FindFunction(address);
    if (func.HasValue)
      function = program.Strings[func.Value.Name];

    var statement = program.DebugInfo.FindStatement(address);
    if (statement.HasValue) {
      startLineNumber = statement.Value.StartLineNumber;
      startColumnNumber = statement.Value.StartColumnNumber;
      endLineNumber = statement.Value.EndLineNumber;
      endColumnNumber = statement.Value.EndColumnNumber;
    } else {
      var position = program.DebugInfo.FindPosition(address);
      if (position.HasValue) {
        startLineNumber = position.Value.LineNumber;
        startColumnNumber = position.Value.ColumnNumber;
      }
    }

    if (fileName == null)
      fileName = program.GetHashCode().ToString("X8");

    if (function == null)
      function = address.ToString("X8");
    else if (string.IsNullOrEmpty(function))
      function = "<top level>";

    return new CallStackEntry(
      program, address, fileName, function, startLineNumber, startColumnNumber, endLineNumber, endColumnNumber);
  }

  /// <summary>
  /// 调用栈中的一帧：保存程序、返回地址以及对应的源码位置，供客户端展示堆栈窗口。
  /// </summary>
  public class CallStackEntry {
    /// <summary>
    /// 该帧所属的程序。
    /// </summary>
    public MondProgram Program { get; }

    /// <summary>
    /// 该帧暂停或返回处的字节码地址。
    /// </summary>
    public int Address { get; }

    /// <summary>
    /// 源文件名；没有调试信息时退化为程序哈希。
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// 函数名；顶层代码显示为 &lt;top level&gt;，本机帧显示为占位文本。
    /// </summary>
    public string Function { get; }

    /// <summary>
    /// 命中语句的起始行号。
    /// </summary>
    public int StartLineNumber { get; }

    /// <summary>
    /// 命中语句的起始列号。
    /// </summary>
    public int StartColumnNumber { get; }

    /// <summary>
    /// 命中语句的结束行号；仅有位置信息时为 null。
    /// </summary>
    public int? EndLineNumber { get; }

    /// <summary>
    /// 命中语句的结束列号；仅有位置信息时为 null。
    /// </summary>
    public int? EndColumnNumber { get; }

    /// <summary>
    /// 根据程序、地址和源码位置创建调用栈条目。
    /// </summary>
    internal CallStackEntry(
      MondProgram program,
      int address,
      string fileName,
      string function,
      int startLineNumber,
      int startColumnNumber,
      int? endLineNumber = null,
      int? endColumnNumber = null) {
      Program = program;
      Address = address;
      FileName = fileName;
      Function = function;
      StartLineNumber = startLineNumber;
      StartColumnNumber = startColumnNumber;
      EndLineNumber = endLineNumber;
      EndColumnNumber = endColumnNumber;
    }
  }
}
