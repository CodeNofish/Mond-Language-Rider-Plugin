namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 布尔字面量表达式（true / false），实现常量表达式接口，可在 switch 匹配中直接参与常量比较。
/// </summary>
internal class BoolExpression : Expression, IConstantExpression {
  /// <summary>
  /// 字面量代表的布尔值。
  /// </summary>
  public bool Value { get; }

  /// <summary>
  /// 构造布尔字面量节点。
  /// </summary>
  public BoolExpression(Token token, bool value)
    : base(token) {
    Value = value;
  }

  /// <summary>
  /// 压入 true 或 false 常量，产生 1 个栈值。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    if (Value)
      context.LoadTrue();
    else
      context.LoadFalse();

    return 1;
  }

  /// <summary>
  /// 布尔常量无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按布尔常量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 返回编译期已知的布尔常量，供 switch 表达式比较分支使用。
  /// </summary>
  public MondValue GetValue() {
    return Value;
  }
}
