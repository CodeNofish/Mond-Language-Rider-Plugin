using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 C 风格 for 语句：初始化、条件、递增三部分均可省略，循环体作为独立作用域。
/// 初始化部分只允许变量声明或普通表达式语句，避免将控制流语句放进 for 头部。
/// </summary>
internal class ForParselet : IStatementParselet {
  /// <summary>
  /// 依次解析 for 头部三段表达式与循环体，构造 for 循环节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">for 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示块语句不需要分号。</param>
  /// <returns>for 循环节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;

    parser.Take(TokenType.LeftParen);

    BlockExpression initializer = null;
    // 初始化段遇分号表示省略，否则按语句解析
    if (!parser.Match(TokenType.Semicolon)) {
      var initializerExpr = parser.ParseStatement(false);

      // 防止 if/for 等控制流语句出现在 for 头部
      if (initializerExpr is IStatementExpression && !(initializerExpr is VarExpression))
        throw new MondCompilerException(token, CompilerError.BadForLoopInitializer);

      initializer = new BlockExpression(new List<Expression> {
        initializerExpr
      });
    }

    parser.Take(TokenType.Semicolon);

    Expression condition = null;
    if (!parser.Match(TokenType.Semicolon))
      condition = parser.ParseExpression();

    parser.Take(TokenType.Semicolon);

    BlockExpression increment = null;
    // 递增段允许逗号分隔的多个表达式，统一放进一个块中
    if (!parser.Match(TokenType.RightParen)) {
      var statements = new List<Expression>();

      do {
        statements.Add(parser.ParseExpression());

        if (!parser.Match(TokenType.Comma))
          break;

        parser.Take(TokenType.Comma);
      } while (true);

      increment = new BlockExpression(statements);
    }

    parser.Take(TokenType.RightParen);

    var block = new ScopeExpression(parser.ParseBlock());

    return new ForExpression(token, initializer, condition, increment, block);
  }
}
