using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析方括号后缀，区分普通索引 <c>a[i]</c> 与切片 <c>a[start:end:step]</c>。
/// 先根据冒号决定是否进入切片分支；切片中的起始、结束、步长均可省略，缺失部分以 <see langword="null"/> 表示，由 <see cref="SliceExpression"/> 按默认边界解释。
/// </summary>
internal class IndexerParselet : IInfixParselet {
  /// <summary>
  /// 使用后缀级别优先级，使索引与成员访问一样紧贴左侧对象表达式。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Postfix;

  /// <summary>
  /// 读取方括号内的索引或切片语法，并生成对应的表达式节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="left">方括号左侧的被访问对象。</param>
  /// <param name="token">左方括号标记。</param>
  /// <returns>索引表达式或切片表达式。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    // 以冒号开头，说明起始下标被省略。
    if (parser.Match(TokenType.Colon))
      return ParseSlice(parser, left, token);

    var index = parser.ParseExpression();

    // 索引后出现冒号，说明这是带起始下标的切片。
    if (parser.Match(TokenType.Colon))
      return ParseSlice(parser, left, token, index);

    parser.Take(TokenType.RightSquare);
    return new IndexerExpression(token, left, index);
  }

  /// <summary>
  /// 解析冒号之后的切片边界与步长。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="left">被切片的表达式。</param>
  /// <param name="token">左方括号标记，用于生成切片节点。</param>
  /// <param name="start">已解析的起始表达式；为 <see langword="null"/> 时表示省略起始下标。</param>
  /// <returns>表示切片读取的表达式节点。</returns>
  private static Expression ParseSlice(Parser parser, Expression left, Token token, Expression start = null) {
    parser.Take(TokenType.Colon);

    // [start:] 形式：结束与步长都省略。
    if (parser.MatchAndTake(TokenType.RightSquare))
      return new SliceExpression(token, left, start, null, null);

    Expression end = null;

    if (!parser.Match(TokenType.Colon)) {
      end = parser.ParseExpression();

      // [start:end] 形式：没有第三段步长。
      if (parser.MatchAndTake(TokenType.RightSquare))
        return new SliceExpression(token, left, start, end, null);
    }

    // 走到这里必然存在第二段冒号，之后解析步长。
    parser.Take(TokenType.Colon);

    var step = parser.ParseExpression();

    parser.Take(TokenType.RightSquare);

    return new SliceExpression(token, left, start, end, step);
  }
}
