namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 foreach (item in collection) 循环语句，支持以对象解构形式绑定当前元素。
/// 编译时调用 getEnumerator/moveNext/current/dispose 协议遍历集合，
/// 每轮迭代使用独立作用域，break 与 continue 均跳向统一的 dispose 出口以保证资源释放。
/// </summary>
internal class ForeachExpression : Expression, IStatementExpression {
  public Token InToken { get; }
  public string Identifier { get; }
  public Expression Expression { get; private set; }
  public ScopeExpression Block { get; private set; }
  public Expression DestructureExpression { get; private set; }

  public bool HasChildren => true;

  private Scope _innerScope;

  public ForeachExpression(Token token, Token inToken, string identifier, Expression expression, ScopeExpression block, Expression destructure = null)
    : base(token) {
    InToken = inToken;
    Identifier = identifier;
    Expression = expression;
    Block = block;
    DestructureExpression = destructure;
  }

  /// <summary>
  /// 生成 foreach 字节码：取得枚举器后循环调用 moveNext，把 current 绑定给循环变量并执行语句块。
  /// 循环结束后统一调用 dispose，解构形式先把 current 保存到内部临时变量再解构。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;
    var start = context.MakeLabel("foreachStart");
    var end = context.MakeLabel("foreachEnd");

    // 枚举器存入内部变量，避免与用户声明的循环变量冲突
    var enumerator = context.DefineInternal("enumerator", true);

    // set enumerator
    context.Statement(Expression);
    stack += Expression.Compile(context);
    stack += context.InstanceCall(context.String("getEnumerator"), 0, []);
    stack += context.Store(enumerator);

    CheckStack(stack, 0);

    // loop body
    stack += context.Bind(start); // continue

    // loop while moveNext returns true
    context.Statement(InToken, InToken);
    stack += context.Load(enumerator);
    stack += context.InstanceCall(context.String("moveNext"), 0, []);
    stack += context.JumpFalse(end);

    CheckStack(stack, 0);

    // 每轮迭代使用独立作用域，循环变量不会泄漏到循环之外
    context.PushScope(_innerScope);

    // 解构形式先把 current 存到内部临时变量，再按字段解构
    var identifier = DestructureExpression != null
      ? context.DefineInternal("current", true)
      : context.Identifier(Identifier);

    stack += context.Load(enumerator);
    stack += context.LoadField(context.String("current"));
    stack += context.Store(identifier);

    if (DestructureExpression != null) {
      stack += context.Load(identifier);
      stack += DestructureExpression.Compile(context);
    }

    CheckStack(stack, 0);

    context.PushLoop(start, end);
    stack += Block.Compile(context);
    context.PopLoop();

    context.PopScope();

    stack += context.Jump(start);

    CheckStack(stack, 0);

    // after loop
    // 统一在出口释放枚举器，break 与正常结束都会经过这里
    stack += context.Bind(end); // break
    stack += context.Load(enumerator);
    stack += context.InstanceCall(context.String("dispose"), 0, []);
    stack += context.Drop();

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 简化被遍历表达式，并为循环变量创建独立作用域；解构形式复用解构节点完成绑定与简化。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Expression = Expression.Simplify(context);

    _innerScope = context.PushScope();

    if (DestructureExpression == null && !context.DefineIdentifier(Identifier)) throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, Identifier);

    DestructureExpression = DestructureExpression?.Simplify(context);
    Block = (ScopeExpression)Block.Simplify(context);

    context.PopScope();

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Expression.SetParent(this);
    Block.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
