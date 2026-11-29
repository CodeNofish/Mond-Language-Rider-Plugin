using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 debugger 语句：在脚本中放置显式断点标记，运行时遇到该语句时可触发调试器中断。
/// 不产生业务值，仅用于调试，语句本身需要以分号结尾。
/// </summary>
internal class DebuggerParselet : IStatementParselet {
  /// <summary>
  /// 构造 debugger 语句节点，并要求调用方消费结尾分号。
  /// </summary>
  /// <param name="parser">当前解析器，本语句不消费额外 token。</param>
  /// <param name="token">debugger 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>debugger 语句对应的表达式节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;
    return new DebuggerExpression(token);
  }
}
