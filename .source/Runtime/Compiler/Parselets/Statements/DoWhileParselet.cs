using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 do-while 语句：先解析循环体再解析 while 条件，保证循环体至少执行一次。
/// </summary>
internal class DoWhileParselet : IStatementParselet {
  /// <summary>
  /// 依次消费 do 块、while 关键字、括号及条件表达式，构造 do-while 循环节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">do 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>do-while 循环节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;

    // 先解析循环体，保证 do 块至少执行一次
    var block = new ScopeExpression(parser.ParseBlock());

    parser.Take(TokenType.While);
    parser.Take(TokenType.LeftParen);

    var condition = parser.ParseExpression();

    parser.Take(TokenType.RightParen);

    return new DoWhileExpression(token, block, condition);
  }
}
