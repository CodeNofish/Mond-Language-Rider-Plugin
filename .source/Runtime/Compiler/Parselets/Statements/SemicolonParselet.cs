using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析孤立分号：生成空语句节点，使“;;”这类占位写法合法且不产生运行时行为。
/// </summary>
internal class SemicolonParselet : IStatementParselet {
  /// <summary>
  /// 构造空语句节点，并声明该语句自身不需要额外分号。
  /// </summary>
  /// <param name="parser">当前解析器，此实现不消费 token。</param>
  /// <param name="token">分号 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示无需继续消费分号。</param>
  /// <returns>空语句节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;
    return new EmptyExpression(token);
  }
}
