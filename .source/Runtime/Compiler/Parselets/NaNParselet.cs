using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析 <c>NaN</c> 字面量，生成值为 <see cref="double.NaN"/> 的浮点常量表达式。
/// 该常量在编译期确定，脚本可用它表示无效数值或与 <c>isNaN</c> 类判断配合使用。
/// </summary>
internal class NaNParselet : IPrefixParselet {
  /// <summary>
  /// 以 <c>NaN</c> 标记的位置生成 NaN 常量节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token"><c>NaN</c> 关键字标记。</param>
  /// <returns>NaN 浮点常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new NumberExpression(token, double.NaN);
  }
}
