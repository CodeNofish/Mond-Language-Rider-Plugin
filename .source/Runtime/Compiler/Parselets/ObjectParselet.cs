using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;
using Fishwork.Mond.Compiler.Parselets.Statements;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析对象字面量 <c>{ key: value, ... }</c> 及函数、序列成员简写。
/// 键可以是标识符或字符串；值支持普通表达式、同名变量简写、<c>name(args) {...}</c> 函数简写以及带装饰器的 fun/seq 成员。
/// </summary>
internal class ObjectParselet : IPrefixParselet {
  /// <summary>
  /// 逐个解析花括号内的键值对，并生成对象字面量表达式。
  /// </summary>
  /// <param name="parser">当前解析器，用于解析键与值。</param>
  /// <param name="token">左花括号标记，作为对象表达式的位置来源。</param>
  /// <returns>对象字面量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    var values = new List<KeyValuePair<string, Expression>>();

    while (!parser.Match(TokenType.RightBrace)) {
      string key;
      Expression value = null;

      if (parser.Match(TokenType.Identifier)) {
        // 标识符后紧跟左括号，按 name(...) { ... } 函数简写解析。
        if (parser.Match(TokenType.LeftParen, 1)) {
          var identToken = parser.Peek();
          FunctionParselet.ParseFunction(parser, identToken, true, out _,
            out var name,
            out var arguments,
            out var otherArgs,
            out var body);

          key = name;
          value = new FunctionExpression(identToken, name, arguments, otherArgs, body);
        } else {

          var identifier = parser.Take(TokenType.Identifier);
          key = identifier.Contents;

          // {foo} 或 {foo,} 形式，值默认取同名变量。
          if (parser.Match(TokenType.Comma) || parser.Match(TokenType.RightBrace)) value = new IdentifierExpression(identifier);
        }
      } else if (parser.Match(TokenType.String)) {
        key = parser.Take(TokenType.String).Contents;
      } else {
        var decoratorExprs = new List<Expression>();
        // 先收集全部装饰器，再应用到后面的函数或序列成员。
        while (parser.MatchAndTake(TokenType.Decorator)) decoratorExprs.Add(parser.ParseExpression());

        if (parser.Match(TokenType.Fun) || parser.Match(TokenType.Seq)) {
          var typeToken = parser.Take();
          FunctionParselet.ParseFunction(parser, typeToken, true, out _,
            out var name,
            out var arguments,
            out var otherArgs,
            out var body);

          key = name;
          value = typeToken.Type == TokenType.Fun
            ? new FunctionExpression(typeToken, name, arguments, otherArgs, body)
            : new SequenceExpression(typeToken, name, arguments, otherArgs, body);

          value = DecoratorParselet.WrapDecorators(value, decoratorExprs);
        } else {
          var errorToken = parser.Take();
          throw new MondCompilerException(errorToken, CompilerError.ExpectedButFound3, TokenType.Identifier, TokenType.String, "function", errorToken);
        }
      }

      if (value == null) {
        parser.Take(TokenType.Colon);
        value = parser.ParseExpression();

        // 用对象键补充函数调试名，便于栈回溯和错误提示。
        if (value is FunctionExpression function)
          function.DebugName = key;
      }

      values.Add(new KeyValuePair<string, Expression>(key, value));

      if (!parser.Match(TokenType.Comma))
        break;

      parser.Take(TokenType.Comma);
    }

    parser.Take(TokenType.RightBrace);

    return new ObjectExpression(token, values);
  }
}
