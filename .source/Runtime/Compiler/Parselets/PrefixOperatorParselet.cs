using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析前置一元运算符，如 <c>-x</c>、<c>!flag</c>、<c>++i</c> 以及自定义一元运算符。
/// 自定义运算符会改写为对同名函数的单参数调用；内置运算符生成 <see cref="PrefixOperatorExpression"/>，由编译器发出对应字节码。
/// </summary>
internal class PrefixOperatorParselet : IPrefixParselet {
  private readonly int _precedence;

  /// <summary>
  /// 创建前置运算符解析器并固定右操作数的解析阈值。
  /// </summary>
  /// <param name="precedence">运算符优先级数值。</param>
  public PrefixOperatorParselet(int precedence) {
    _precedence = precedence;
  }

  /// <summary>
  /// 按固定优先级解析右操作数，并生成内置或自定义的一元运算表达式。
  /// </summary>
  /// <param name="parser">当前解析器，用于解析右操作数。</param>
  /// <param name="token">前置运算符标记。</param>
  /// <returns>一元运算表达式或函数调用表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    var right = parser.ParseExpression(_precedence);

    // 自定义一元运算符降级为同名函数的单参数调用，复用普通调用编译路径。
    if (token.Type == TokenType.UserDefinedOperator) {
      var name = Lexer.GetOperatorIdentifier(token.Contents);
      var ident = new Token(token, TokenType.Identifier, name);
      var func = new IdentifierExpression(ident);
      return new CallExpression(token, func, new List<Expression> { right });
    }

    return new PrefixOperatorExpression(token, right);
  }
}
