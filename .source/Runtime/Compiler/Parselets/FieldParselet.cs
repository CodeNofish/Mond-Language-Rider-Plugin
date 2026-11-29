using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析成员访问后缀 <c>left.field</c>。
/// 点号后的标识符作为字段名，左侧表达式作为对象来源；生成的 <see cref="FieldExpression"/> 会在编译时转为取属性字节码。
/// </summary>
internal class FieldParselet : IInfixParselet {
  /// <summary>
  /// 使用后缀级别优先级，保证成员访问紧跟对象表达式结合。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Postfix;

  /// <summary>
  /// 消费点号后的标识符，并把左侧表达式包装为字段访问。
  /// </summary>
  /// <param name="parser">当前解析器，用于读取字段名标记。</param>
  /// <param name="left">点号左侧的对象表达式。</param>
  /// <param name="token">点号标记，仅用于保持中缀解析器契约。</param>
  /// <returns>成员访问表达式。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    var identifier = parser.Take(TokenType.Identifier);
    return new FieldExpression(identifier, left);
  }
}
