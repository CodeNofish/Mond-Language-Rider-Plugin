using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析三元条件表达式 <c>cond ? trueExpr : falseExpr</c>。
/// 左侧已解析的条件作为判定值，冒号两侧分别解析为真分支与假分支；两个分支都会保留到表达式树中，由 VM 在运行时择一求值。
/// </summary>
internal class ConditionalParselet : IInfixParselet {
  /// <summary>
  /// 三元条件表达式的优先级，高于赋值、低于普通二元运算。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Ternary;

  /// <summary>
  /// 解析问号后的真分支、冒号后的假分支，并生成三元表达式节点。
  /// </summary>
  /// <param name="parser">当前解析器，用于解析两个分支。</param>
  /// <param name="left">问号左侧的条件表达式。</param>
  /// <param name="token">问号标记，作为三元表达式的位置来源。</param>
  /// <returns>三元条件表达式。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    var trueExpr = parser.ParseExpression();
    // 冒号分隔真分支与假分支，缺失时由 Take 报错并定位。
    parser.Take(TokenType.Colon);
    var falseExpr = parser.ParseExpression();

    return new TernaryExpression(token, left, trueExpr, falseExpr);
  }
}
