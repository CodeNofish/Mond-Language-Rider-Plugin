using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析二元运算符，包括算术、比较、逻辑、位运算、赋值以及自定义运算符。
/// 根据注册时的优先级决定右操作数的解析深度：赋值类按右结合，其余按左结合；自定义运算符会降级为对同名函数的调用。
/// </summary>
internal class BinaryOperatorParselet : IInfixParselet {
  private readonly int _precedence;
  private readonly bool _isRight;

  /// <summary>
  /// 供 Pratt 解析器比较结合顺序，同时用于推导右操作数的解析阈值。
  /// </summary>
  public int Precedence => _precedence;

  /// <summary>
  /// 创建二元运算符解析器，并固定其优先级与结合性。
  /// </summary>
  /// <param name="precedence">运算符优先级数值，数值越大结合越紧。</param>
  /// <param name="isRight">为 <see langword="true"/> 时按右结合解析，典型场景是赋值运算符。</param>
  public BinaryOperatorParselet(int precedence, bool isRight) {
    _precedence = precedence;
    _isRight = isRight;
  }

  /// <summary>
  /// 解析运算符右侧表达式，并根据标记类型生成内置运算节点或自定义函数调用。
  /// </summary>
  /// <param name="parser">当前解析器，负责按阈值继续解析右操作数。</param>
  /// <param name="left">运算符左侧已解析出的表达式。</param>
  /// <param name="token">当前运算符标记。</param>
  /// <returns>表示完整二元运算的表达式节点。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    // 右结合时降低阈值一位，使同级运算符继续并入右子树，如 a = b = c。
    var right = parser.ParseExpression(Precedence - (_isRight ? 1 : 0));

    // 自定义运算符没有对应 VM 指令，改写为同名二元函数调用。
    if (token.Type == TokenType.UserDefinedOperator) {
      var name = Lexer.GetOperatorIdentifier(token.Contents);
      var ident = new Token(token, TokenType.Identifier, name);
      var func = new IdentifierExpression(ident);
      return new CallExpression(token, func, new List<Expression> { left, right });
    }

    return new BinaryOperatorExpression(token, left, right);
  }
}
