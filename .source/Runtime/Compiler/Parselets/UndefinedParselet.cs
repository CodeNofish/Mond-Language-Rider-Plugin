using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析 <c>undefined</c> 字面量，生成未定义值常量表达式。
/// 该节点在编译时加载 <see cref="MondValue.Undefined"/>，用于表达尚未赋值的默认值。
/// </summary>
internal class UndefinedParselet : IPrefixParselet {
  /// <summary>
  /// 以 <c>undefined</c> 标记的位置生成未定义值常量节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token"><c>undefined</c> 关键字标记。</param>
  /// <returns>未定义值常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new UndefinedExpression(token);
  }
}
