using System;
using System.Collections.Generic;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示生成器函数（含 yield 的 sequence）。
/// 外层函数返回一个枚举器对象，其中 current 保存产出值，moveNext 由生成器主体驱动，
/// getEnumerator 返回自身，dispose 满足迭代器协议；状态变量与标签使执行位置可在多次调用间延续。
/// </summary>
internal class SequenceExpression : FunctionExpression {
  private readonly SequenceBodyExpression _body;

  private IdentifierOperand _state;
  private IdentifierOperand _enumerable;
  private Scope _getEnumeratorScope;
  private Scope _disposeScope;

  public SequenceExpression(Token token, string name, List<string> arguments, string otherArgs, ScopeExpression block, string debugName = null)
    : base(token, name, arguments, otherArgs, block, debugName) {
    // 生成器主体编译成 moveNext 函数，由它按状态标签恢复执行
    var bodyToken = new Token(Token, TokenType.Fun, null);
    _body = new SequenceBodyExpression(bodyToken, null, Block, "moveNext");
  }

  /// <summary>
  /// 编译生成器外层函数体：构造枚举器对象，挂上 moveNext/getEnumerator/dispose 三个方法并返回该对象。
  /// current 初始为 undefined，state 从 0 开始，惰性执行由 moveNext 主体负责。
  /// </summary>
  public override void CompileBody(FunctionContext context) {
    // getEnumerator 直接返回枚举器自身，满足 foreach 的迭代器协议
    var getEnumerator = context.MakeFunction("getEnumerator", _getEnumeratorScope);
    getEnumerator.Load(_enumerable);
    getEnumerator.Return();
    getEnumerator.PopScope();

    // dispose 当前无需释放资源，仅提供空实现以满足协议
    var dispose = context.MakeFunction("dispose", _disposeScope);
    dispose.LoadUndefined();
    dispose.Return();
    dispose.PopScope();

    var stack = 0;

    stack += context.Load(context.Number(0));
    stack += context.Store(_state);

    // 枚举器对象承载 current 与三个协议方法
    stack += context.NewObject();

    stack += context.Dup();
    stack += context.LoadUndefined();
    stack += context.Swap();
    stack += context.StoreField(context.String("current"));

    stack += context.Dup();
    var seqContext = new SequenceContext(context.Compiler, "moveNext", _body, context);
    stack += _body.Compile(seqContext);
    stack += context.Swap();
    stack += context.StoreField(context.String("moveNext"));

    stack += context.Dup();
    stack += context.Closure(getEnumerator.Label);
    stack += context.Swap();
    stack += context.StoreField(context.String("getEnumerator"));

    stack += context.Dup();
    stack += context.Closure(dispose.Label);
    stack += context.Swap();
    stack += context.StoreField(context.String("dispose"));

    // 枚举器保存在内部变量中，供三个闭包共同捕获
    stack += context.Store(_enumerable);

    stack += context.Load(_enumerable);
    stack += context.Return();

    CheckStack(stack, 0);
  }

  /// <summary>
  /// 分配 state/enumerable 内部变量，为 getEnumerator/dispose 建立独立函数作用域，
  /// 并让生成器主体引用这些变量；简化阶段完成后编译阶段才能生成闭包。
  /// </summary>
  protected override void SimplifyBody(SimplifyContext context) {
    _state = context.DefineInternal("state", true);
    _enumerable = context.DefineInternal("enumerable", true);

    _getEnumeratorScope = context.PushFunctionScope();
    context.ReferenceIdentifier(_enumerable);
    context.PopScope();

    _disposeScope = context.PushFunctionScope();
    context.PopScope();

    _body.State = _state;
    _body.Enumerable = _enumerable;
    _body.Simplify(context);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}

/// <summary>
/// 表示生成器的 moveNext 主体函数。
/// 入口按状态值跳转表分派到上次 yield 之后的位置；yield 产生的 return 保存 current 并结束本轮，
/// 迭代结束时把状态置为 -1 并返回 false。
/// </summary>
internal class SequenceBodyExpression : FunctionExpression {
  private readonly List<LabelOperand> _stateLabels;

  public IdentifierOperand State { get; set; }
  public IdentifierOperand Enumerable { get; set; }

  /// <summary>
  /// 下一个可用状态编号，同时等于当前已分配的状态数。
  /// </summary>
  public int NextState => _stateLabels.Count;

  /// <summary>
  /// 本轮 moveNext 的结束标签，yield 产生的 return 会跳到这里。
  /// </summary>
  public LabelOperand EndLabel { get; private set; }

  public SequenceBodyExpression(Token token, string name, ScopeExpression block, string debugName)
    : base(token, name, ["#instance", "#input"], null, block, debugName) {
    _stateLabels = new List<LabelOperand>();
  }

  /// <summary>
  /// 为下一个可恢复的执行位置分配状态标签，编号随 yield 次数递增。
  /// </summary>
  public LabelOperand MakeStateLabel(FunctionContext context) {
    var label = context.MakeLabel($"state_{NextState}");
    _stateLabels.Add(label);
    return label;
  }

  /// <summary>
  /// 编译 moveNext 主体：按 state 做跳转表分派，首次调用从状态 0 开始执行，
  /// 迭代结束后置状态为 -1 并返回 false。
  /// </summary>
  public override void CompileBody(FunctionContext context) {
    var stack = 0;

    EndLabel = context.MakeLabel("state_end");

    // 按状态分派到上次 yield 之后的位置，非法状态直接进入结束分支
    // jump to state label
    stack += context.Load(State);
    stack += context.JumpTable(0, _stateLabels);
    stack += context.Jump(EndLabel);

    // first state
    stack += context.Bind(MakeStateLabel(context));

    // compile body
    stack += Block.Compile(context);

    // set enumerator.current to undefined
    // do this before EndLabel so we dont overwrite return values
    // 必须放在 EndLabel 之前，避免覆盖 yield 写入的返回值
    stack += context.LoadUndefined();
    stack += context.Load(Enumerable);
    stack += context.StoreField(context.String("current"));

    stack += context.Bind(EndLabel);

    // set state to end
    // -1 表示迭代结束，后续调用直接跳到结束分支
    stack += context.Load(context.Number(-1));
    stack += context.Store(State);

    stack += context.LoadFalse();
    stack += context.Return();

    CheckStack(stack, 0);
  }

  /// <summary>
  /// 简化主体语句块，并显式标记对 enumerator/state 内部变量的引用以保留闭包捕获关系。
  /// </summary>
  protected override void SimplifyBody(SimplifyContext context) {
    base.SimplifyBody(context);

    context.ReferenceIdentifier(Enumerable);
    context.ReferenceIdentifier(State);
  }
}

/// <summary>
/// 生成器主体的编译上下文：把内部创建的指令转发到外层枚举器函数，
/// 使 moveNext 及其嵌套函数与外层共享指令流和标签空间。
/// </summary>
internal class SequenceContext : FunctionContext {
  private readonly SequenceBodyExpression _sequenceBody;
  private readonly FunctionContext _forward;

  public SequenceContext(ExpressionCompiler compiler, string name, SequenceBodyExpression sequenceBody, FunctionContext forward)
    : base(compiler, forward.Scope, forward.FullName, name) {
    _sequenceBody = sequenceBody;
    _forward = forward;
  }

  /// <summary>
  /// 为 moveNext 内部的嵌套函数创建带生成器主体引用的上下文，避免重复追加 moveNext 名称。
  /// </summary>
  protected override FunctionContext NewContext(ExpressionCompiler compiler, Scope scope, string parentName, string name) {
    // note: not using parentName+name args because we don't want to append moveNext twice
    return new SequenceBodyContext(Compiler, scope, ParentName, Name, _sequenceBody);
  }

  /// <summary>
  /// 把生成的指令转发到外层枚举器函数，使状态机代码与闭包处于同一指令流。
  /// </summary>
  public override void Emit(Instruction instruction) {
    _forward.Emit(instruction);
  }
}

/// <summary>
/// 携带生成器主体表达式的编译上下文，供 ReturnExpression 识别自己位于生成器中，
/// 从而把返回值写入 enumerator.current 并跳到本轮结束标签。
/// </summary>
internal class SequenceBodyContext : FunctionContext {
  public SequenceBodyExpression SequenceBody { get; }

  public SequenceBodyContext(ExpressionCompiler compiler, Scope scope, string parentName, string name, SequenceBodyExpression sequenceBody)
    : base(compiler, scope, parentName, name) {
    SequenceBody = sequenceBody;
  }
}
