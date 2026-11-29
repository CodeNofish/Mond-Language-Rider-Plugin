using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析反引号中缀调用，例如 <c>left `func` right</c>。
/// 反引号两侧的操作数会被改写为以函数名为目标的二元调用；其优先级与自定义运算符一致，便于脚本为已有值调用命名函数。
/// </summary>
internal class BacktickParselet : IInfixParselet {
  /// <summary>
  /// 与自定义运算符保持同一优先级，确保反引号调用和 <c>op</c> 表达式混合时结合顺序一致。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Relational; // same as UDOs

  /// <summary>
  /// 把反引号标记中的标识符还原为函数调用，并按左、右操作数顺序生成调用表达式。
  /// </summary>
  /// <param name="parser">当前解析器，用于按本优先级解析右侧表达式。</param>
  /// <param name="left">反引号左侧已经解析出的操作数。</param>
  /// <param name="token">反引号标识符标记，同时提供函数名和源码位置。</param>
  /// <returns>以命名函数为目标的调用表达式。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    // 右侧按相同优先级解析，避免与同级自定义运算符产生歧义。
    var right = parser.ParseExpression(Precedence);
    var ident = new Token(token, TokenType.Identifier, token.Contents);
    var method = new IdentifierExpression(ident);
    return new CallExpression(token, method, new List<Expression> { left, right });
  }
}
