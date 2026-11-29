namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 do-while 循环语句：先执行一次循环体，再判断条件决定是否继续。
/// 编译时为循环体、继续点与结束点各分配标签，并把 continue/break 标签压入上下文，
/// 使循环体内的跳转语句能解析到正确位置。
/// </summary>
internal class DoWhileExpression : Expression, IStatementExpression {
  public ScopeExpression Block { get; private set; }
  public Expression Condition { get; private set; }

  public bool HasChildren => true;

  public DoWhileExpression(Token token, ScopeExpression block, Expression condition)
    : base(token) {
    Block = block;
    Condition = condition;
  }

  /// <summary>
  /// 生成 do-while 字节码：循环体至少执行一次，continue 跳到条件判断，条件为真则回到循环体开头。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;
    var start = context.MakeLabel("doWhileStart");
    var cont = context.MakeLabel("doWhileContinue");
    var end = context.MakeLabel("doWhileEnd");

    // body
    stack += context.Bind(start);

    // 循环体编译期间压入标签，break/continue 才能解析到本循环的出口和继续点
    context.PushLoop(cont, end);
    stack += Block.Compile(context);
    context.PopLoop();

    // condition check
    stack += context.Bind(cont); // continue

    context.Statement(Condition);
    stack += Condition.Compile(context);
    stack += context.JumpTrue(start);

    stack += context.Bind(end); // break

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 递归简化循环体与条件表达式，使内部声明在后续编译阶段可见。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Block = (ScopeExpression)Block.Simplify(context);
    Condition = Condition.Simplify(context);
    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Block.SetParent(this);
    Condition.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
