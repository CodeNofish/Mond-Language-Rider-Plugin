using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// yield 表达式，仅用于序列函数：先把当前值写入 enumerator.current、记录恢复点，
/// 然后挂起 VM；下次恢复时重新载入状态，并按需把新输入值压回栈顶。
/// </summary>
internal class YieldExpression : Expression {
  /// <summary>
  /// 本次 yield 产出并写入 current 的值表达式。
  /// </summary>
  public Expression Value { get; private set; }

  /// <summary>
  /// 构造 yield 节点。
  /// </summary>
  public YieldExpression(Token token, Expression value)
    : base(token) {
    Value = value;
  }

  /// <summary>
  /// 生成序列挂起/恢复字节码。只能在序列函数体内编译，否则抛 YieldInFun 错误。
  /// </summary>
  /// <remarks>
  /// 挂起前保存 current 值和下一次恢复的状态编号，SeqSuspend 返回后由 SeqResume 还原栈帧。
  /// 若 yield 结果被使用，恢复后从 #input 取回调用方传入的新值。
  /// </remarks>
  /// <returns>结果被使用为 1，否则为 0。</returns>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var sequenceContext = context.Root as SequenceBodyContext;
    if (sequenceContext == null)
      throw new MondCompilerException(this, CompilerError.YieldInFun);

    var state = sequenceContext.SequenceBody.State;
    var enumerable = sequenceContext.SequenceBody.Enumerable;

    var stack = 0;
    var nextState = sequenceContext.SequenceBody.NextState;
    var nextStateLabel = sequenceContext.SequenceBody.MakeStateLabel(context);

    stack += Value.Compile(context);
    stack += context.Load(enumerable);
    stack += context.StoreField(context.String("current"));

    // 写入恢复点编号，挂起后 VM 据此决定下次从哪条状态标签继续
    stack += context.Load(context.Number(nextState)); // set resume point
    stack += context.Store(state);

    // 保存运行状态并返回 true；恢复时从绑定标签处继续
    stack += context.SeqSuspend(); // save state, return true

    stack += context.Bind(nextStateLabel);
    stack += context.SeqResume(); // restore state

    // 作为值使用时取回恢复调用传入的输入；作为语句时不需要结果
    if (!(Parent is IBlockExpression)) {
      stack += context.Load(context.Identifier("#input"));
      CheckStack(stack, 1);
      return stack;
    }

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 递归简化产出值表达式。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Value = Value.Simplify(context);
    return this;
  }

  /// <summary>
  /// 设置父节点，并把产出值表达式的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Value.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按 yield 节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
