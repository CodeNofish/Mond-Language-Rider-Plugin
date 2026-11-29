using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;
using Fishwork.Mond.Compiler.Parselets.Statements;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析标识符前缀，并识别单参数 lambda 简写 <c>x -&gt; ...</c>。
/// 普通标识符生成变量引用；紧跟箭头时把该标识符作为唯一参数，函数体交给公共 lambda 体解析逻辑处理。
/// </summary>
internal class IdentifierParselet : IPrefixParselet {
  /// <summary>
  /// 解析标识符：普通情形生成变量引用，紧跟箭头时转入 lambda 简写解析。
  /// </summary>
  /// <param name="parser">当前解析器，用于判断是否为 lambda 简写。</param>
  /// <param name="token">标识符标记。</param>
  /// <returns>变量引用或 lambda 函数表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    // 单个标识符后紧跟箭头，属于 lambda 简写而不是变量读取。
    if (parser.MatchAndTake(TokenType.Pointy)) // ident ->
      return ParseLambdaExpression(parser, token);

    return new IdentifierExpression(token);
  }

  /// <summary>
  /// 把当前标识符作为唯一参数，解析其后的函数体并生成 lambda 表达式。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">作为参数名的标识符标记。</param>
  /// <returns>单参数 lambda 函数表达式。</returns>
  private static Expression ParseLambdaExpression(Parser parser, Token token) {
    var arguments = new List<string> {
      token.Contents
    };

    var body = FunctionParselet.ParseLambdaExpressionBody(parser, token);
    return new FunctionExpression(token, null, arguments, null, body);
  }
}
