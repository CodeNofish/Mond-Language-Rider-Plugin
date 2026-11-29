namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 return 语句，负责把返回值交给当前函数的调用者。
/// 普通函数生成求值加返回指令；生成器函数内改为把值写入枚举器 current 并跳到结束点；
/// 对自身的直接调用可改写为尾调用，避免额外栈帧。
/// </summary>
internal class ReturnExpression : Expression, IStatementExpression {
  public Expression Value { get; private set; }

  public bool HasChildren => false;

  /// <summary>
  /// 语句的结束位置：优先使用显式设置，否则取返回值表达式的结束位置，便于调试信息覆盖整条语句。
  /// </summary>
  public override Token EndToken {
    get => base.EndToken ?? Value.EndToken;
    set => base.EndToken = value;
  }

  public ReturnExpression(Token token, Expression value)
    : base(token) {
    Value = value ?? new UndefinedExpression(token);
  }

  /// <summary>
  /// 生成返回字节码：优先处理生成器的产出语义与尾调用优化，否则求值返回值并生成返回指令。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;

    // 生成器中的 return 表示产出一项：写入 current 后结束本次 moveNext
    if (context.Root is SequenceBodyContext sequenceContext) {
      var sequenceBody = sequenceContext.SequenceBody;

      stack += Value.Compile(context);
      stack += context.Load(sequenceBody.Enumerable);
      stack += context.StoreField(context.String("current"));

      stack += context.Jump(sequenceBody.EndLabel);

      CheckStack(stack, 0);
      return stack;
    }

    // 具名函数直接返回对自身的调用时改写为尾调用，避免栈帧增长
    if (context.AssignedName != null)
      if (Value is CallExpression callExpression)
        if (callExpression.Method is IdentifierExpression identifierExpression &&
            context.Identifier(identifierExpression.Name) == context.AssignedName) {
          stack += callExpression.CompileTailCall(context);
          CheckStack(stack, 0);
          return stack;
        }

    // 常规路径：求值返回值后显式返回
    stack += Value.Compile(context);
    stack += context.Return();

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 简化返回值表达式，使后续编译看到简化后的树。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Value = Value?.Simplify(context);
    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);
    Value?.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
