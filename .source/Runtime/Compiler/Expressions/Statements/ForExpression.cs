namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 for (init; condition; increment) 循环语句。
/// 初始化、条件、增量与循环体共用简化阶段创建的作用域；条件为 null 时视为恒真，
/// continue 跳到增量表达式，break 跳到循环出口，适用于按固定步长推进的循环逻辑。
/// </summary>
internal class ForExpression : Expression, IStatementExpression {
  public BlockExpression Initializer { get; private set; }
  public Expression Condition { get; private set; }
  public BlockExpression Increment { get; private set; }
  public ScopeExpression Block { get; private set; }

  public bool HasChildren => true;

  private Scope _innerScope;

  public ForExpression(Token token, BlockExpression initializer, Expression condition, BlockExpression increment, ScopeExpression block)
    : base(token) {
    Initializer = initializer;
    Condition = condition;
    Increment = increment;
    Block = block;
  }

  /// <summary>
  /// 生成 for 循环字节码：先执行初始化，再按条件测试、循环体、增量的顺序循环。
  /// continue 落到增量表达式，break 落到循环出口；条件省略时不生成测试指令。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    // 循环内的声明放入独立作用域，编译结束后弹出
    context.PushScope(_innerScope);

    var stack = 0;
    var start = context.MakeLabel("forStart");
    var increment = context.MakeLabel("forContinue");
    var end = context.MakeLabel("forEnd");

    if (Initializer != null) stack += Initializer.Compile(context);

    // loop body
    context.Bind(start);

    if (Condition != null) {
      context.Statement(Condition);
      stack += Condition.Compile(context);
      stack += context.JumpFalse(end);
    }

    // 增量标签作为 continue 目标，出口标签作为 break 目标
    context.PushLoop(increment, end);
    stack += Block.Compile(context);
    context.PopLoop();

    stack += context.Bind(increment); // continue

    if (Increment != null)
      // no need to output a statement, block will do it for us
      stack += Increment.Compile(context);

    stack += context.Jump(start);

    stack += context.Bind(end); // break

    context.PopScope();

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 创建循环作用域并依次简化初始化、条件、增量与循环体，使这些部分共享同一组声明。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    _innerScope = context.PushScope();

    Initializer = (BlockExpression)Initializer?.Simplify(context);
    Condition = Condition?.Simplify(context);
    Increment = (BlockExpression)Increment?.Simplify(context);
    Block = (ScopeExpression)Block.Simplify(context);

    context.PopScope();

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Initializer?.SetParent(this);
    Condition?.SetParent(this);
    Increment?.SetParent(this);
    Block.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
