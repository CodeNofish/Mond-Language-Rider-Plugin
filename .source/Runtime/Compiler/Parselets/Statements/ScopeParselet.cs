using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析独立的花括号代码块：逐条解析其中语句直到右花括号，生成一个作用域节点。
/// 在游戏脚本中常用于限制临时变量可见范围。
/// </summary>
internal class ScopeParselet : IStatementParselet {
  /// <summary>
  /// 构造作用域节点；块内语句全部解析完毕后再消费右花括号。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">左花括号 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示块语句不需要分号。</param>
  /// <returns>包含块内语句列表的作用域节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;

    var statements = new List<Expression>();

    while (!parser.Match(TokenType.RightBrace)) statements.Add(parser.ParseStatement());

    parser.Take(TokenType.RightBrace);
    return new ScopeExpression(token, statements);
  }
}
