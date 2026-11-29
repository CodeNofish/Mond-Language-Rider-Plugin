using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 yield 语句/表达式：向序列（seq）调用方产出一个值，省略值时产出 undefined。
/// 同时实现语句与前缀表达式接口，便于在表达式位置使用 yield。
/// </summary>
internal class YieldParselet : IStatementParselet, IPrefixParselet {
  /// <summary>
  /// 以语句形式解析 yield，并要求调用方消费结尾分号。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">yield 关键字 token。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>yield 表达式节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;

    return Parse(parser, token);
  }

  /// <summary>
  /// 以表达式形式解析 yield：根据下一个 token 判断是否存在产出值。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">yield 关键字 token。</param>
  /// <returns>yield 表达式节点。</returns>
  public Expression Parse(Parser parser, Token token) {
    // check next token to see if we could have a value
    var missingValue = parser.Match(TokenType.Semicolon) ||
                       parser.Match(TokenType.Comma) ||
                       parser.Match(TokenType.Dot) ||
                       parser.Match(TokenType.RightParen) ||
                       parser.Match(TokenType.RightBrace) ||
                       parser.Match(TokenType.RightSquare) ||
                       parser.Match(TokenType.Pipeline);

    // 边界 token 之后视为省略产出值，用 undefined 占位以免吞掉后续语句
    var value = missingValue ? new UndefinedExpression(token) : parser.ParseExpression();
    return new YieldExpression(token, value);
  }
}
