using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 语句解析器的统一契约：Parser 按 token 类型分发到具体实现。
/// 实现负责消费该语句专属的 token，并通过输出参数告知调用方是否需要继续消费分号。
/// </summary>
internal interface IStatementParselet {
  /// <summary>
  /// 从当前 token 开始解析一条语句。
  /// </summary>
  /// <param name="parser">共享的解析器实例，调用时 token 尚未被消费。</param>
  /// <param name="token">触发本次解析的 token。</param>
  /// <param name="trailingSemicolon">输出参数，true 表示语句需要以分号结尾。</param>
  /// <returns>语句对应的表达式节点。</returns>
  Expression Parse(Parser parser, Token token, out bool trailingSemicolon);
}
