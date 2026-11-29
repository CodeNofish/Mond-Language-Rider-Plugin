using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析数组字面量表达式，例如 <c>[1, 2, 3]</c>。
/// 逐个解析元素直到右方括号，支持尾随逗号；结果交给 <see cref="ArrayExpression"/> 承载，供脚本在运行时创建数组对象。
/// </summary>
internal class ArrayParselet : IPrefixParselet {
  /// <summary>
  /// 将左方括号之后的表达式序列解析为数组字面量。
  /// </summary>
  /// <param name="parser">当前 Pratt 解析器，用于读取元素表达式与分隔符。</param>
  /// <param name="token">触发本解析器的左方括号标记，作为数组表达式的位置来源。</param>
  /// <returns>表示整个数组字面量的表达式节点。</returns>
  public Expression Parse(Parser parser, Token token) {
    var values = new List<Expression>();

    while (!parser.Match(TokenType.RightSquare)) {
      var value = parser.ParseExpression();
      values.Add(value);

      if (!parser.Match(TokenType.Comma))
        break;

      parser.Take(TokenType.Comma);

      // allow trailing comma
      // 尾随逗号后直接遇到右方括号，视为合法结尾，不再要求下一个元素。
      if (parser.Match(TokenType.RightSquare))
        break;
    }

    parser.Take(TokenType.RightSquare);
    return new ArrayExpression(token, values);
  }
}
