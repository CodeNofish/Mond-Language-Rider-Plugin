using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析 <c>...</c> 展开前缀，用于把可枚举值拆成多个调用实参。
/// 本解析器只生成 <see cref="UnpackExpression"/> 节点；是否位于合法调用参数位置由表达式编译阶段校验。
/// </summary>
internal class UnpackParselet : IPrefixParselet {
  /// <summary>
  /// 解析 <c>...</c> 之后的表达式，并生成参数展开节点。
  /// </summary>
  /// <param name="parser">当前解析器，用于解析被展开的表达式。</param>
  /// <param name="token">省略号标记，作为展开节点的位置来源。</param>
  /// <returns>参数展开表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    // 这里只记录待展开的表达式，合法性由 UnpackExpression.Compile 校验。
    var right = parser.ParseExpression();
    return new UnpackExpression(token, right);
  }
}
