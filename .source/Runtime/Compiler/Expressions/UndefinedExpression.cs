namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// undefined 字面量表达式，实现常量表达式接口；与 null 区分，用于表示未初始化或缺失值。
/// </summary>
internal class UndefinedExpression : Expression, IConstantExpression {
  /// <summary>
  /// 构造 undefined 字面量节点。
  /// </summary>
  public UndefinedExpression(Token token)
    : base(token) { }

  /// <summary>
  /// 压入 undefined 值，净栈增量为 1。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    return context.LoadUndefined();
  }

  /// <summary>
  /// 常量无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按 undefined 常量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 返回 undefined 常量，供 switch 表达式比较分支使用。
  /// </summary>
  public MondValue GetValue() {
    return MondValue.Undefined;
  }
}
