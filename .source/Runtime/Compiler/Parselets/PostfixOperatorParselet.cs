using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析后置一元运算符，如 <c>i++</c> 与 <c>i--</c>。
/// 该解析器不需要额外读取操作数，直接以左侧表达式构造后置运算节点；优先级由注册时传入，通常为后缀级别。
/// </summary>
internal class PostfixOperatorParselet : IInfixParselet {
  private readonly int _precedence;

  /// <summary>
  /// 返回注册时固定的后缀优先级。
  /// </summary>
  public int Precedence => _precedence;

  /// <summary>
  /// 创建后置运算符解析器并固定其优先级。
  /// </summary>
  /// <param name="precedence">运算符优先级数值。</param>
  public PostfixOperatorParselet(int precedence) {
    _precedence = precedence;
  }

  /// <summary>
  /// 以左侧表达式为操作数生成后置运算节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="left">运算符左侧的操作数表达式。</param>
  /// <param name="token">后置运算符标记。</param>
  /// <returns>后置运算表达式。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    return new PostfixOperatorExpression(token, left);
  }
}
