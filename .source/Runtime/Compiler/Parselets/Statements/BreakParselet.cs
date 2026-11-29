using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 break 语句：在循环体内提前跳出当前循环，语句本身需要以分号结尾。
/// 仅负责构造语法节点，实际跳转目标由编译器在生成循环字节码时绑定。
/// </summary>
internal class BreakParselet : IStatementParselet {
  /// <summary>
  /// 构造 break 语句节点；同时告知调用方需要继续消费结尾分号。
  /// </summary>
  /// <param name="parser">当前解析器，本语句不消费额外 token。</param>
  /// <param name="token">break 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>break 语句对应的表达式节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;
    return new BreakExpression(token);
  }
}
