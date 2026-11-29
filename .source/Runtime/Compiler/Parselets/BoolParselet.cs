using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 把 <c>true</c> 与 <c>false</c> 字面量转换为布尔常量表达式。
/// 解析器实例在创建时就固定了布尔值，因此脚本中的布尔字面量在编译期即可确定，不产生额外的运行时分支。
/// </summary>
internal class BoolParselet : IPrefixParselet {
  private readonly bool _value;

  /// <summary>
  /// 创建一个固定输出布尔值的解析器实例。
  /// </summary>
  /// <param name="value">该实例对应的字面量值：<c>true</c> 或 <c>false</c>。</param>
  public BoolParselet(bool value) {
    _value = value;
  }

  /// <summary>
  /// 以触发标记的位置生成布尔常量节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token">布尔字面量标记，用于提供源码位置。</param>
  /// <returns>布尔常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new BoolExpression(token, _value);
  }
}
