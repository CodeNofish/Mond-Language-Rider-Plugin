using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 定义 Pratt 解析器中缀解析器的契约。
/// 实现类处理二元运算、函数调用、成员访问等需要左侧操作数的语法，并通过 <see cref="Precedence"/> 参与结合顺序判定。
/// </summary>
internal interface IInfixParselet {
  /// <summary>
  /// 中缀运算符的结合优先级，数值越大越先与左侧表达式结合。
  /// </summary>
  int Precedence { get; }

  /// <summary>
  /// 以已解析的左侧表达式为输入，继续消费当前中缀标记及其右侧语法。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="left">中缀标记左侧已解析出的表达式。</param>
  /// <param name="token">当前中缀标记。</param>
  /// <returns>包含左右操作数的完整表达式。</returns>
  Expression Parse(Parser parser, Expression left, Token token);
}
