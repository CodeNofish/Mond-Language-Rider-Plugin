using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析函数调用后缀 <c>(...)</c>。
/// 左侧表达式作为被调用目标，括号内参数按出现顺序解析；空参数列表直接生成无参调用，结果交给 <see cref="CallExpression"/> 在编译阶段决定调用方式。
/// </summary>
internal class CallParselet : IInfixParselet {
  /// <summary>
  /// 使用后缀级别优先级，使调用紧贴左侧目标表达式，先于大多数二元运算结合。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Postfix;

  /// <summary>
  /// 读取括号内的实参列表，并把左侧表达式包装为调用表达式。
  /// </summary>
  /// <param name="parser">当前解析器，用于逐个解析实参。</param>
  /// <param name="left">左括号左侧的被调用目标表达式。</param>
  /// <param name="token">左括号标记，作为调用表达式的位置来源。</param>
  /// <returns>函数调用表达式。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    var args = new List<Expression>();

    // 先尝试消费右括号，避免为空参数列表多解析一次表达式。
    if (!parser.MatchAndTake(TokenType.RightParen)) {
      do {
        args.Add(parser.ParseExpression());
      } while (parser.MatchAndTake(TokenType.Comma));

      parser.Take(TokenType.RightParen);
    }

    return new CallExpression(token, left, args);
  }
}
