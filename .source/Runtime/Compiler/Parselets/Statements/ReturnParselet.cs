using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 return 语句：可选地带回一个表达式作为函数返回值；无表达式时返回 undefined。
/// 语句以分号结束，要求解析器在调用前尚未消费 return 关键字。
/// </summary>
internal class ReturnParselet : IStatementParselet {
  /// <summary>
  /// 构造 return 节点；紧跟分号时视为空返回，不解析返回值表达式。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">return 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>return 语句节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;

    Expression value = null;
    // 分号前没有表达式时按无返回值处理
    if (!parser.Match(TokenType.Semicolon))
      value = parser.ParseExpression();

    return new ReturnExpression(token, value);
  }
}
