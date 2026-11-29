using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 while 语句：先求值括号内的条件，再决定是否执行循环体。
/// </summary>
internal class WhileParselet : IStatementParselet {
  /// <summary>
  /// 消费左括号、条件表达式、右括号及循环体，构造 while 循环节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">while 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示块语句不需要分号。</param>
  /// <returns>while 循环节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;

    parser.Take(TokenType.LeftParen);

    var condition = parser.ParseExpression();

    parser.Take(TokenType.RightParen);

    var block = new ScopeExpression(parser.ParseBlock());
    return new WhileExpression(token, condition, block);
  }
}
