namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 while 循环语句：每轮先求值条件，为真才执行循环体。
/// 条件为常量 true 时省略条件判断指令；continue 跳回循环开头，break 跳到循环出口。
/// </summary>
internal class WhileExpression : Expression, IStatementExpression {
  public Expression Condition { get; private set; }
  public ScopeExpression Block { get; private set; }

  public bool HasChildren => true;

  public WhileExpression(Token token, Expression condition, ScopeExpression block)
    : base(token) {
    Condition = condition;
    Block = block;
  }

  /// <summary>
  /// 生成 while 字节码：在循环开头判断条件，为假时跳到出口；条件为常量 true 时省去判断指令。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;
    var start = context.MakeLabel("whileStart");
    var end = context.MakeLabel("whileEnd");

    // 常量 true 条件无需每轮判断，也无需记录语句位置
    var boolExpression = Condition as BoolExpression;
    var isInfinite = boolExpression != null && boolExpression.Value;

    stack += context.Bind(start); // continue

    if (!isInfinite) {
      context.Statement(Condition);
      stack += Condition.Compile(context);
      stack += context.JumpFalse(end);
    }

    // 压入 continue/break 标签，供循环体中的跳转解析
    context.PushLoop(start, end);
    stack += Block.Compile(context);
    context.PopLoop();

    stack += context.Jump(start);

    stack += context.Bind(end); // break

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 递归简化条件与循环体，使内部声明在后续编译阶段可见。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Condition = Condition.Simplify(context);
    Block = (ScopeExpression)Block.Simplify(context);

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Condition.SetParent(this);
    Block.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
