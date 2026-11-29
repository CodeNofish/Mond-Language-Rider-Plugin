namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 空表达式占位节点：不生成任何字节码，也不产生栈值，用于表示省略的语句或空位置。
/// </summary>
internal class EmptyExpression : Expression {
  /// <summary>
  /// 构造占位节点，并让起点和终点都指向同一个 Token。
  /// </summary>
  public EmptyExpression(Token token)
    : base(token) {
    EndToken = token;
  }

  /// <summary>
  /// 空操作：净栈变化为 0。
  /// </summary>
  public override int Compile(FunctionContext context) {
    return 0;
  }

  /// <summary>
  /// 空节点无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按空表达式处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
