using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 if / else if / else 语句：首分支必须带条件，后续分支形成 else-if 链，最后的 else 为默认分支。
/// </summary>
internal class IfParselet : IStatementParselet {
  /// <summary>
  /// 循环读取所有条件分支及可选默认分支，构造 if 语句节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">if 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示块语句不需要分号。</param>
  /// <returns>if 语句节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;

    var first = true;
    var branches = new List<IfExpression.Branch>();
    IfExpression.Branch elseBranch = null;

    do {
      // 非首个分支若没有 if 关键字，则为 else 默认分支
      var isDefaultBlock = !first && !parser.MatchAndTake(TokenType.If);
      first = false;

      Expression condition = null;
      if (!isDefaultBlock) {
        parser.Take(TokenType.LeftParen);

        condition = parser.ParseExpression();

        parser.Take(TokenType.RightParen);
      }

      var block = new ScopeExpression(parser.ParseBlock());
      var branch = new IfExpression.Branch(condition, block);

      if (isDefaultBlock)
        elseBranch = branch;
      else
        branches.Add(branch);

      // else 为终点分支，解析后不再继续匹配后续 else if
      if (isDefaultBlock)
        break;
    } while (parser.MatchAndTake(TokenType.Else));

    return new IfExpression(token, branches, elseBranch);
  }
}
