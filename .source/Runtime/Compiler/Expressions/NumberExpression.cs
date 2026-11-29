namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 数值字面量表达式，内部统一用 double 表示，参与编译期常量折叠与 switch 常量跳转表。
/// </summary>
internal class NumberExpression : Expression, IConstantExpression {
  /// <summary>
  /// 字面量的数值。
  /// </summary>
  public double Value { get; }

  /// <summary>
  /// 构造数值字面量节点。
  /// </summary>
  public NumberExpression(Token token, double value)
    : base(token) {
    Value = value;
  }

  /// <summary>
  /// 把数值加入常量池后压栈，相同字面量可复用同一常量项。
  /// </summary>
  /// <returns>净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    context.Position(Token);
    return context.Load(context.Number(Value));
  }

  /// <summary>
  /// 常量无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按数值常量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 返回编译期已知的数值常量，供 switch 跳转表使用。
  /// </summary>
  public MondValue GetValue() {
    return Value;
  }
}
