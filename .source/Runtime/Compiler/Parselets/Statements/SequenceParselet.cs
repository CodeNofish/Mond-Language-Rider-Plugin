using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 seq（序列/协程）声明：复用函数解析流程，生成可产生多段值的序列节点。
/// 同时实现前缀解析接口，使 seq 也能作为表达式出现在赋值右侧。
/// </summary>
internal class SequenceParselet : IStatementParselet, IPrefixParselet {
  /// <summary>
  /// 以语句形式解析具名序列声明。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">seq 关键字 token。</param>
  /// <param name="trailingSemicolon">输出参数，由函数体形式决定是否消费分号。</param>
  /// <returns>序列声明节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    FunctionParselet.ParseFunction(parser, token, true, out trailingSemicolon,
      out var name,
      out var arguments,
      out var otherArgs,
      out var body);

    return new SequenceExpression(token, name, arguments, otherArgs, body);
  }

  /// <summary>
  /// 以表达式形式解析匿名序列，忽略分号输出；用于赋值右侧或作为函数参数。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">seq 关键字 token。</param>
  /// <returns>匿名序列节点。</returns>
  public Expression Parse(Parser parser, Token token) {
    FunctionParselet.ParseFunction(parser, token, false, out _,
      out var name,
      out var arguments,
      out var otherArgs,
      out var body);

    return new SequenceExpression(token, name, arguments, otherArgs, body);
  }
}
