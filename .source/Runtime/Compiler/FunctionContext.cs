using System;
using System.Collections.Generic;
using System.Linq;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 函数编译上下文（主声明）：维护当前指令流、作用域链和循环跳转标签，
/// 把化简阶段解析出的标识符与捕获关系转换为 Enter/Load/Store 等指令。
/// </summary>
internal partial class FunctionContext {
  private readonly List<Instruction> _instructions;
  private readonly IndexedStack<Tuple<LabelOperand, LabelOperand>> _loopLabels;

  public ExpressionCompiler Compiler { get; }

  /// <summary>
  /// 当前栈帧深度，决定局部变量/参数应使用当前帧指令还是 upvalue 指令。
  /// </summary>
  public int FrameDepth => Scope.FrameDepth;

  /// <summary>
  /// 当前词法作用域深度，用于闭包向上查找捕获变量。
  /// </summary>
  public int LexicalDepth => Scope.LexicalDepth;

  /// <summary>
  /// 当前作用域，标识符解析和局部变量编号都基于它。
  /// </summary>
  public Scope Scope { get; protected set; }

  public string ParentName { get; }
  public string Name { get; }
  public string FullName { get; }

  public IdentifierOperand AssignedName { get; }
  public LabelOperand Label { get; }

  /// <summary>
  /// 是否把声明直接写入全局对象；只有根函数的最外层作用域且选项开启时才成立。
  /// </summary>
  public bool MakeDeclarationsGlobal => FrameDepth == 0 && LexicalDepth == 0 && Compiler.Options.MakeRootDeclarationsGlobal;

  /// <summary>
  /// 创建上下文并生成函数入口标签与调试全名；name 为空表示匿名函数。
  /// </summary>
  public FunctionContext(ExpressionCompiler compiler, Scope scope, string parentName, string name) {
    _instructions = new List<Instruction>();
    _loopLabels = new IndexedStack<Tuple<LabelOperand, LabelOperand>>();

    Compiler = compiler;
    Scope = scope;

    ParentName = parentName;
    Name = name;
    FullName = $"{parentName}{(string.IsNullOrEmpty(parentName) ? "" : ".")}{Name ?? ""}";

    AssignedName = name != null ? scope.Get(name) : null;
    Label = Compiler.MakeLabel("function");
  }

  public virtual FunctionContext Root => this;

  public IEnumerable<Instruction> Instructions => _instructions;

  protected virtual FunctionContext NewContext(ExpressionCompiler compiler, Scope scope, string parentName, string name) {
    return new FunctionContext(compiler, scope, parentName, name);
  }

  /// <summary>
  /// 为函数/序列表达式创建独立编译上下文，并注册到 ExpressionCompiler。
  /// 传入的 scope 必须已链接到当前作用域且帧深度正好加一，否则捕获关系会错乱。
  /// </summary>
  /// <param name="name">函数名，为空时自动分配 lambda_N。</param>
  /// <param name="scope">化简阶段为函数体创建的作用域。</param>
  /// <param name="functionExpression">需要知道固定参数个数（含可变参数）时传入的源表达式。</param>
  public FunctionContext MakeFunction(string name, Scope scope, FunctionExpression functionExpression = null) {
    if (scope == null) throw new ArgumentNullException(nameof(scope));

    if (scope.Previous != Scope) throw new ArgumentException("Function scope must be linked to the current scope", nameof(scope));

    if (scope.FrameDepth != (Scope?.FrameDepth ?? -1) + 1) throw new ArgumentException("Function scope must have depth right above the current scope", nameof(scope));

    name ??= $"lambda_{Compiler.LambdaId++}";

    var context = NewContext(Compiler, scope.Previous, FullName, name);
    Compiler.RegisterFunction(context);

    context.Bind(context.Label);
    context.Function(context.FullName);

    int? varArgsFixedCount = functionExpression?.OtherArguments != null
      ? functionExpression.Arguments.Count
      : null;
    context.PushScope(scope, varArgsFixedCount);
    return context;
  }

  public LabelOperand MakeLabel(string name = null) {
    return Compiler.MakeLabel(name);
  }

  /// <summary>
  /// 进入一个已化简的作用域：预处理局部槽位编号，按需发出 Enter、VarArgs 和捕获数组初始化指令，
  /// 并把被捕获的参数提前写入捕获数组。
  /// </summary>
  /// <param name="varArgsFixedCount">可变参数函数中的固定参数个数；普通作用域传 null。</param>
  public void PushScope(Scope scope, int? varArgsFixedCount = null) {
    if (scope.Previous != Scope) throw new ArgumentException("Pushed scope must be linked to the current scope", nameof(scope));

    var (captureArray, captureCount) = scope.Preprocess();

    Compiler.ScopeDepth++;

    // 完整调试信息下插入成对的 Scope 伪指令，记录作用域边界和标识符表
    if (Compiler.Options.DebugInfo >= MondDebugInfoLevel.Full) {
      var startLabel = MakeLabel("scopeStart");
      var endLabel = MakeLabel("scopeEnd");

      scope.PopAction = () => Bind(endLabel);

      Emit(new Instruction(InstructionType.Scope, new IInstructionOperand[] {
        new ImmediateOperand(scope.Id),
        new ImmediateOperand(scope.FrameDepth),
        new ImmediateOperand(Compiler.ScopeDepth),
        new ImmediateOperand(Scope?.Id ?? -1),
        startLabel,
        endLabel,
        new DeferredOperand<ListOperand<DebugIdentifierOperand>>(() => {
          var operands = scope.Identifiers
            .Select(i => new DebugIdentifierOperand(String(i.Name), i.IsReadOnly, i.IsGlobal, i.IsCaptured, i is ArgumentIdentifierOperand, i.FrameIndex, i.Id))
            .ToList();

          return new ListOperand<DebugIdentifierOperand>(operands);
        })
      }));

      Bind(startLabel);
    }

    Scope = scope;

    // 跨栈帧时先分配局部变量槽位；DeferredOperand 等到编号全部确定后再计算数量
    if (Scope.FrameDepth != Scope.Previous?.FrameDepth) {
      var currentScope = Scope; // note: capture Scope at this point in time
      var identifierCount = new DeferredOperand<ImmediateOperand>(() =>
        new ImmediateOperand(currentScope.IdentifierCount));

      Emit(new Instruction(InstructionType.Enter, identifierCount));
    }

    if (varArgsFixedCount != null) Emit(new Instruction(InstructionType.VarArgs, new ImmediateOperand(varArgsFixedCount.Value)));

    // 闭包捕获的变量统一放进数组，内部指令只操作数组下标
    if (captureArray != null && captureCount > 0) {
      NewArray(captureCount);
      Store(captureArray);
    }

    foreach (var identifier in Scope.Identifiers)
      if (identifier is ArgumentIdentifierOperand { IsCaptured: true } argIdentifier) {
        Emit(new Instruction(InstructionType.LdArgF, new ImmediateOperand(argIdentifier.ArgumentId)));
        Store(identifier); // should store into the capture array
      }
  }

  /// <summary>
  /// 退出当前作用域，触发作用域退出时的标签绑定回调并恢复上层作用域。
  /// </summary>
  public void PopScope() {
    Scope.PopAction?.Invoke();

    Scope = Scope.Previous;
    Compiler.ScopeDepth--;
  }

  /// <summary>
  /// 压入当前循环的 continue/break 跳转目标，嵌套循环按栈序解析。
  /// </summary>
  public virtual void PushLoop(LabelOperand continueTarget, LabelOperand breakTarget) {
    _loopLabels.Push(Tuple.Create(continueTarget, breakTarget));
  }

  public virtual void PopLoop() {
    _loopLabels.Pop();
  }

  public ConstantOperand<double> Number(double value) {
    return Compiler.NumberPool.GetOperand(value);
  }

  public ConstantOperand<string> String(string value) {
    return Compiler.StringPool.GetOperand(value);
  }

  public IdentifierOperand Identifier(string name) {
    return Scope.Get(name);
  }

  public bool TryGetIdentifier(string name, out IdentifierOperand identifier) {
    identifier = Identifier(name);
    return identifier != null;
  }

  /// <summary>
  /// 取得最近的 continue 目标；没有循环上下文时返回 null，由调用方编译错误。
  /// </summary>
  public virtual LabelOperand ContinueLabel() {
    for (var i = _loopLabels.Count - 1; i >= 0; i--) {
      var label = _loopLabels[i].Item1;
      if (label != null)
        return label;
    }

    return null;
  }

  /// <summary>
  /// 取得最近的 break 目标；查找方向与 ContinueLabel 一致，保证嵌套循环语义正确。
  /// </summary>
  public virtual LabelOperand BreakLabel() {
    for (var i = _loopLabels.Count - 1; i >= 0; i--) {
      var label = _loopLabels[i].Item2;
      if (label != null)
        return label;
    }

    return null;
  }

  /// <summary>
  /// 在当前作用域定义以 # 开头的编译器内部变量；canHaveMultiple 用于需要多个匿名临时槽位的场景。
  /// </summary>
  public IdentifierOperand DefineInternal(string name, bool canHaveMultiple = false) {
    return Scope.DefineInternal(name, canHaveMultiple);
  }

  /// <summary>
  /// 追加一条指令到当前函数的指令流；LoopContext 会重写此方法把指令转交给父上下文。
  /// </summary>
  public virtual void Emit(Instruction instruction) {
    _instructions.Add(instruction);
  }
}
