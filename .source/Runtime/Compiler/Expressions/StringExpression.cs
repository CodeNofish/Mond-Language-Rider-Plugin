namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 字符串字面量表达式，实现常量表达式接口，参与编译期字符串拼接折叠与 switch 常量匹配。
/// </summary>
internal class StringExpression : Expression, IConstantExpression {
  /// <summary>
  /// 字面量的字符串内容。
  /// </summary>
  public string Value { get; }

  /// <summary>
  /// 构造字符串字面量节点。
  /// </summary>
  public StringExpression(Token token, string value)
    : base(token) {
    Value = value;
  }

  /// <summary>
  /// 把字符串驻留到常量池后压栈，相同字面量共享常量项以减少字节码体积。
  /// </summary>
  /// <returns>净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    context.Position(Token);
    return context.Load(context.String(Value));
  }

  /// <summary>
  /// 常量无需简化，返回自身。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  /// <summary>
  /// 交给 Visitor 按字符串常量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 返回编译期已知的字符串常量，供 switch 表达式比较分支使用。
  /// </summary>
  public MondValue GetValue() {
    return Value;
  }
}
