using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 continue 语句：跳过当前迭代的剩余代码，直接进入下一次循环判定。
/// 只生成语法节点，实际跳转目标在循环字节码生成阶段绑定。
/// </summary>
internal class ContinueParselet : IStatementParselet {
  /// <summary>
  /// 构造 continue 语句节点，并要求调用方消费结尾分号。
  /// </summary>
  /// <param name="parser">当前解析器，本语句不消费额外 token。</param>
  /// <param name="token">continue 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>continue 语句对应的表达式节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;
    return new ContinueExpression(token);
  }
}
