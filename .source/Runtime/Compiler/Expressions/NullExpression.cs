namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// null 字面量表达式，实现常量表达式接口，可直接参与 switch 常量匹配。
/// </summary>
internal class NullExpression : Expression, IConstantExpression {
  /// <summary>
  /// 构造 null 字面量节点。
  /// </summary>
  public NullExpression(Token token)
    : base(token) { }

  /// <summary>
  /// 压入 null 值，净栈增量为 1。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    return context.LoadNull();
  }

  /// <summary>
  /// 常量无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按 null 常量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 返回 null 常量，供 switch 表达式比较分支使用。
  /// </summary>
  public MondValue GetValue() {
    return MondValue.Null;
  }
}
