using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析 <c>null</c> 字面量，生成空值常量表达式。
/// 与 <c>undefined</c> 不同，<c>null</c> 表示明确的“无对象”值，常用于字段占位和可选参数默认值。
/// </summary>
internal class NullParselet : IPrefixParselet {
  /// <summary>
  /// 以 <c>null</c> 标记的位置生成空值常量节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token"><c>null</c> 关键字标记。</param>
  /// <returns>空值常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new NullExpression(token);
  }
}
