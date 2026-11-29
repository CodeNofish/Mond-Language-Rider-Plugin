using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 fun 声明与函数表达式：支持具名函数、运算符重载、箭头短函数以及变长参数。
/// 同时实现语句与前缀解析接口，使函数既可声明也可作为值传递（如回调、装饰器参数）。
/// </summary>
internal class FunctionParselet : IStatementParselet, IPrefixParselet {
  /// <summary>
  /// 以语句形式解析具名函数（或运算符函数）。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">fun 关键字 token。</param>
  /// <param name="trailingSemicolon">输出参数，箭头函数体返回 true，块体返回 false。</param>
  /// <returns>函数声明节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    ParseFunction(parser, token, true, out trailingSemicolon,
      out var name,
      out var arguments,
      out var otherArgs,
      out var body);

    return new FunctionExpression(token, name, arguments, otherArgs, body);
  }

  /// <summary>
  /// 以表达式形式解析匿名函数，忽略分号输出；用于回调、赋值或作为装饰器参数。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">fun 关键字 token。</param>
  /// <returns>匿名函数节点。</returns>
  public Expression Parse(Parser parser, Token token) {
    ParseFunction(parser, token, false, out _,
      out var name,
      out var arguments,
      out var otherArgs,
      out var body);

    return new FunctionExpression(token, name, arguments, otherArgs, body);
  }

  /// <summary>
  /// 函数解析的核心实现：语句形式才允许具名（含运算符名），并解析参数列表与函数体。
  /// 运算符函数额外校验参数个数与变长参数限制。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">fun 关键字 token，用于错误定位。</param>
  /// <param name="isStatement">true 表示具名声明，false 表示匿名函数表达式。</param>
  /// <param name="trailingSemicolon">输出参数，箭头函数体置 true，块体置 false。</param>
  /// <param name="name">输出参数，函数名；匿名函数返回 null。</param>
  /// <param name="arguments">输出参数，普通参数名列表。</param>
  /// <param name="otherArgs">输出参数，省略号后的变长参数名，可为空。</param>
  /// <param name="body">输出参数，函数体作用域节点。</param>
  public static void ParseFunction(
    Parser parser,
    Token token,
    bool isStatement,
    out bool trailingSemicolon,
    out string name,
    out List<string> arguments,
    out string otherArgs,
    out ScopeExpression body) {
    trailingSemicolon = false;

    name = null;
    arguments = new List<string>();
    otherArgs = null;
    var isOperator = false;

    // only statements can be named
    if (isStatement) {
      if (parser.MatchAndTake(TokenType.LeftParen)) {
        var operatorToken = parser.Take(TokenType.UserDefinedOperator);
        parser.Take(TokenType.RightParen);

        isOperator = true;
        name = Lexer.GetOperatorIdentifier(operatorToken.Contents);
      } else {
        name = parser.Take(TokenType.Identifier).Contents;
      }
    }

    // parse argument list
    parser.Take(TokenType.LeftParen);

    if (!parser.Match(TokenType.RightParen))
      while (true) {
        if (parser.MatchAndTake(TokenType.Ellipsis)) {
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

    // 运算符重载仅允许一元或二元形式，且不能使用变长参数
    if (isOperator) {
      if (arguments.Count != 1 && arguments.Count != 2)
        throw new MondCompilerException(token, CompilerError.IncorrectOperatorArity, arguments.Count);

      if (otherArgs != null)
        throw new MondCompilerException(token, CompilerError.EllipsisInOperator);
    }

    // parse body
    if (parser.MatchAndTake(TokenType.Pointy)) {
      body = new ScopeExpression(new List<Expression> {
        new ReturnExpression(parser.Peek(), parser.ParseExpression())
      });

      trailingSemicolon = true;
    } else {
      body = new ScopeExpression(parser.ParseBlock(false));
    }
  }

  /// <summary>
  /// 解析箭头函数体：花括号为语句块，否则按单个表达式解析并包装成 return 语句。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">箭头 token，用于记录位置。</param>
  /// <returns>函数体作用域节点。</returns>
  public static ScopeExpression ParseLambdaExpressionBody(Parser parser, Token token) {
    if (parser.Match(TokenType.LeftBrace))
      return new ScopeExpression(parser.ParseBlock());

    return new ScopeExpression(new List<Expression> {
      new ReturnExpression(parser.Peek(), parser.ParseExpression())
    });
  }
}
