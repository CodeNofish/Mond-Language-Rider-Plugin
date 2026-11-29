using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 switch 语句：多个 case 可共享同一分支体，default 分支最多出现一次。
/// 分支体在遇到下一个 case/default 或右花括号时结束，无需 break。
/// </summary>
internal class SwitchParselet : IStatementParselet {
  /// <summary>
  /// 解析 switch 头部表达式及所有 case/default 分支，构造 switch 节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">switch 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示块语句不需要分号。</param>
  /// <returns>switch 语句节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;

    parser.Take(TokenType.LeftParen);

    var expression = parser.ParseExpression();

    parser.Take(TokenType.RightParen);
    parser.Take(TokenType.LeftBrace);

    var hasDefault = false;
    var branches = new List<SwitchExpression.Branch>();

    while (!parser.Match(TokenType.RightBrace)) {
      var conditions = new List<Expression>();

      while (true) {
        if (parser.MatchAndTake(TokenType.Case)) {
          var condition = parser.ParseExpression();
          conditions.Add(condition);

          parser.Take(TokenType.Colon);
          continue;
        }

        if (!parser.Match(TokenType.Default))
          break;

        var defaultToken = parser.Take(TokenType.Default);

        // default 最多出现一次，重复定义直接报错
        if (hasDefault)
          throw new MondCompilerException(defaultToken, CompilerError.DuplicateDefault);

        // null 条件表示 default 分支，匹配阶段作为兜底
        conditions.Add(null); // special default condition
        hasDefault = true;

        parser.Take(TokenType.Colon);
      }

      if (conditions.Count > 0) {
        // 连续 case/default 可以共用同一段分支体
        var block = ParseBlock(parser);
        var branch = new SwitchExpression.Branch(conditions, block);
        branches.Add(branch);
        continue;
      }

      var errorToken = parser.Peek();
      throw new MondCompilerException(errorToken, CompilerError.ExpectedButFound2, TokenType.Case, TokenType.Default, errorToken);
    }

    parser.Take(TokenType.RightBrace);

    return new SwitchExpression(token, expression, branches);
  }

  /// <summary>
  /// 读取单个 case 对应的语句列表，遇到下一个 case/default 或右花括号即停止。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <returns>包含该分支语句的作用域节点。</returns>
  private static ScopeExpression ParseBlock(Parser parser) {
    var statements = new List<Expression>();

    while (!parser.Match(TokenType.Case) &&
           !parser.Match(TokenType.Default) &&
           !parser.Match(TokenType.RightBrace))
      statements.Add(parser.ParseStatement());

    return new ScopeExpression(statements);
  }
}
