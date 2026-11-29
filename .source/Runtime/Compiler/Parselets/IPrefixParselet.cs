using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 定义 Pratt 解析器前缀解析器的契约。
/// 实现类处理字面量、变量、括号、一元运算等出现在表达式开头的语法，并负责消费自身需要的后续标记。
/// </summary>
internal interface IPrefixParselet {
  /// <summary>
  /// 从当前前缀标记开始解析出一个完整表达式。
  /// </summary>
  /// <param name="parser">当前解析器，可继续读取后续标记。</param>
  /// <param name="token">触发本解析器的前缀标记。</param>
  /// <returns>解析得到的表达式节点。</returns>
  Expression Parse(Parser parser, Token token);
}
