namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 三元条件表达式 cond ? a : b。编译为两段标签跳转，只有被选中分支的结果留在栈上，
/// 未选中分支的字节码不会执行，因此其副作用也不会发生。
/// </summary>
internal class TernaryExpression : Expression {
  /// <summary>
  /// 条件表达式，求值结果决定走哪个分支。
  /// </summary>
  public Expression Condition { get; private set; }

  /// <summary>
  /// 条件为真时求值的表达式。
  /// </summary>
  public Expression IfTrue { get; private set; }

  /// <summary>
  /// 条件为假时求值的表达式。
  /// </summary>
  public Expression IfFalse { get; private set; }

  /// <summary>
  /// 以条件表达式起点作为整体起点。
  /// </summary>
  public override Token StartToken => Condition.StartToken;

  /// <summary>
  /// 构造三元表达式节点。
  /// </summary>
  public TernaryExpression(Token token, Expression condition, Expression ifTrue, Expression ifFalse)
    : base(token) {
    Condition = condition;
    IfTrue = ifTrue;
    IfFalse = ifFalse;
  }

  /// <summary>
  /// 先求值条件并按结果跳转，两个分支各压入一个值，最终净栈为 1。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;
    var falseLabel = context.MakeLabel("ternaryFalse");
    var endLabel = context.MakeLabel("ternaryEnd");

    // 条件为假跳到 falseLabel，避免求值 ifTrue 分支
    stack += Condition.Compile(context);
    stack += context.JumpFalse(falseLabel);
    CheckStack(IfTrue.Compile(context), 1);
    stack += context.Jump(endLabel);
    stack += context.Bind(falseLabel);
    CheckStack(IfFalse.Compile(context), 1);
    stack += context.Bind(endLabel);

    CheckStack(stack, 0);
    return 1;
  }

  /// <summary>
  /// 递归简化条件与两个分支。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Condition = Condition.Simplify(context);
    IfTrue = IfTrue.Simplify(context);
    IfFalse = IfFalse.Simplify(context);

    return this;
  }

  /// <summary>
  /// 设置父节点，并把条件与两个分支的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Condition.SetParent(this);
    IfTrue.SetParent(this);
    IfFalse.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按三元表达式节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
