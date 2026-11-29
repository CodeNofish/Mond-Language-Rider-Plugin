using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析 <c>Infinity</c> 字面量，生成值为正无穷的浮点常量表达式。
/// 该常量在编译期确定，常用于数值边界比较或初始化累加结果。
/// </summary>
internal class InfinityParselet : IPrefixParselet {
  /// <summary>
  /// 以 <c>Infinity</c> 标记的位置生成正无穷常量节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token"><c>Infinity</c> 关键字标记。</param>
  /// <returns>正无穷浮点常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new NumberExpression(token, double.PositiveInfinity);
  }
}
