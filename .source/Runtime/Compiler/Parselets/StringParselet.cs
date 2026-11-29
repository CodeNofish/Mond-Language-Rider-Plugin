using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析字符串字面量，生成字符串常量表达式。
/// 词法器已完成转义处理，这里直接取 <see cref="Token.Contents"/> 作为常量值，无需运行时拼接或分配。
/// </summary>
internal class StringParselet : IPrefixParselet {
  /// <summary>
  /// 以字符串标记的内容生成常量节点，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token">字符串字面量标记。</param>
  /// <returns>字符串常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new StringExpression(token, token.Contents);
  }
}
