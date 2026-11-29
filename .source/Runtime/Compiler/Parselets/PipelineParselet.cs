using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析管道表达式 <c>value |&gt; func(args)</c>。
/// 右侧必须是调用表达式；编译时左侧值会作为第一个参数插入到调用参数列表前面，实现数据流式传递。
/// </summary>
internal class PipelineParselet : IInfixParselet {
  /// <summary>
  /// 使用赋值级别优先级，使连续管道按从左到右顺序串联。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Assign;

  /// <summary>
  /// 解析管道右侧表达式，并把它与左侧值包装为管道节点。
  /// </summary>
  /// <param name="parser">当前解析器，用于按本级优先级解析右侧。</param>
  /// <param name="left">管道左侧待传递的值表达式。</param>
  /// <param name="token">管道标记。</param>
  /// <returns>管道表达式节点。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    var right = parser.ParseExpression(Precedence);
    return new PipelineExpression(token, left, right);
  }
}
