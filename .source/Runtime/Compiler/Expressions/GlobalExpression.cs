namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 全局对象引用表达式，代表脚本的 global 表；字段访问的左值或隐式全局变量读取会用到它。
/// 实现常量接口但值为 null，仅作为占位，不参与实际常量比较。
/// </summary>
internal class GlobalExpression : Expression, IConstantExpression {
  /// <summary>
  /// 构造全局对象引用节点。
  /// </summary>
  public GlobalExpression(Token token)
    : base(token) { }

  /// <summary>
  /// 压入全局对象本身，净栈增量为 1。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);
    return context.LoadGlobal();
  }

  /// <summary>
  /// 全局对象引用无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按全局对象节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 全局对象不是真正的常量，这里返回 null 占位以满足接口约定。
  /// </summary>
  public MondValue GetValue() {
    return MondValue.Null;
  }
}
