using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析 <c>global</c> 关键字，生成全局对象常量表达式。
/// 脚本通过它访问宿主注入的全局表；该节点属于常量表达式，编译时可直接加载全局对象而无需查局部变量槽。
/// </summary>
internal class GlobalParselet : IPrefixParselet {
  /// <summary>
  /// 以 <c>global</c> 标记的位置生成全局对象常量表达式，不消费额外标记。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token"><c>global</c> 关键字标记。</param>
  /// <returns>全局对象常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    return new GlobalExpression(token);
  }
}
