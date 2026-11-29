using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;
using Fishwork.Mond.Compiler.Parselets.Statements;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析圆括号表达式，并在此统一识别 lambda 简写与括号运算符函数引用。
/// 普通括号只用于改变优先级；检测到 <c>() -&gt;</c>、<c>(x) -&gt;</c>、<c>(x,</c> 或 <c>(...</c> 时转入 lambda 解析，<c>(+)</c> 这类写法则还原为对应运算符的函数标识符。
/// </summary>
internal class GroupParselet : IPrefixParselet {
  /// <summary>
  /// 根据括号内的前瞻标记决定解析为 lambda、运算符函数引用还是普通分组表达式。
  /// </summary>
  /// <param name="parser">当前 Pratt 解析器。</param>
  /// <param name="token">左括号标记，作为生成节点的位置来源。</param>
  /// <returns>括号表达式、lambda 或运算符函数引用。</returns>
  public Expression Parse(Parser parser, Token token) {
    // 这些前缀都意味着括号内是参数列表，而不是普通表达式。
    if ((parser.Match(TokenType.RightParen) && parser.Match(TokenType.Pointy, 1)) || // () ->
        (parser.Match(TokenType.Identifier) && parser.Match(TokenType.RightParen, 1) && parser.Match(TokenType.Pointy, 2)) || // (ident) ->
        (parser.Match(TokenType.Identifier) && parser.Match(TokenType.Comma, 1)) || // (ident,
        parser.Match(TokenType.Ellipsis)) // (...
      return ParseLambdaExpression(parser, token);

    if (parser.Match(TokenSubType.Operator) && parser.Match(TokenType.RightParen, 1)) {
      var operatorToken = parser.Take();
      parser.Take(); // right paren

      // 与自定义运算符一致，函数名由 Lexer 映射为可读标识符。
      var name = Lexer.GetOperatorIdentifier(operatorToken.Contents);
      var ident = new Token(operatorToken, TokenType.Identifier, name);

      return new IdentifierExpression(ident);
    }

    var expression = parser.ParseExpression();
    parser.Take(TokenType.RightParen);
    return expression;
  }

  /// <summary>
  /// 解析括号参数列表及箭头后的函数体，支持用 <c>...</c> 声明剩余参数。
  /// </summary>
  /// <param name="parser">当前解析器，用于读取参数与函数体。</param>
  /// <param name="token">左括号标记，用于错误定位和生成函数表达式。</param>
  /// <returns>不带名称的 lambda 函数表达式。</returns>
  private static Expression ParseLambdaExpression(Parser parser, Token token) {
    var arguments = new List<string>();
    string otherArgs = null;

    // parse argument list
    if (!parser.Match(TokenType.RightParen))
      while (true) {
        if (parser.MatchAndTake(TokenType.Ellipsis)) {
          // 剩余参数名在调用时用于收集额外实参。
          otherArgs = parser.Take(TokenType.Identifier).Contents;
          break;
        }

        var identifier = parser.Take(TokenType.Identifier);
        arguments.Add(identifier.Contents);

        if (parser.Match(TokenType.RightParen))
          break;

        parser.Take(TokenType.Comma);
      }

    parser.Take(TokenType.RightParen);
    parser.Take(TokenType.Pointy);

    var body = FunctionParselet.ParseLambdaExpressionBody(parser, token);
    return new FunctionExpression(token, null, arguments, otherArgs, body);
  }
}
