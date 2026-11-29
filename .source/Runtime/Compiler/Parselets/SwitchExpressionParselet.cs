using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;
using Fishwork.Mond.Compiler.Parselets.Statements;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 解析类似 C# 的 switch 表达式，例如 <c>subject switch { 1 -&gt; "one", _ -&gt; "other" }</c>。
/// 左侧是被匹配的值，花括号内按顺序解析各个 arm，并要求最后出现不可达的 <c>_</c> 兜底分支。
/// Parses C#-like switch expressions: <c>subject switch { 1 -&gt; "one", _ -&gt; "other" }</c>
/// </summary>
internal class SwitchExpressionParselet : IInfixParselet {
  private const string DiscardName = "_";
  private const string GuardKeyword = "when";

  /// <summary>
  /// 使用后缀级别优先级，使 <c>switch</c> 紧贴被匹配表达式结合。
  /// </summary>
  public int Precedence => (int)PrecedenceValue.Postfix;

  /// <summary>
  /// 解析花括号内的所有 arm，并校验兜底分支存在且位于最后。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="left">被匹配的表达式。</param>
  /// <param name="token">switch 标记。</param>
  /// <returns>switch 表达式节点。</returns>
  public Expression Parse(Parser parser, Expression left, Token token) {
    parser.Take(TokenType.LeftBrace);

    var arms = new List<SwitchValueExpression.Arm>();
    var hasDiscard = false;

    while (!parser.Match(TokenType.RightBrace)) {
      var armToken = parser.Peek();

      // 兜底分支之后不允许再出现 arm，否则后续分支永远不会执行。
      if (hasDiscard)
        throw new MondCompilerException(armToken, CompilerError.SwitchExprArmAfterDiscard);

      var arm = ParseArm(parser, out var isDiscard);
      arms.Add(arm);
      hasDiscard |= isDiscard;

      if (!parser.MatchAndTake(TokenType.Comma))
        break;
    }

    parser.Take(TokenType.RightBrace);

    // 缺少兜底分支会导致部分输入没有结果，编译期直接拒绝。
    if (!hasDiscard)
      throw new MondCompilerException(token, CompilerError.SwitchExprMissingDiscard);

    return new SwitchValueExpression(token, left, arms);
  }

  /// <summary>
  /// 解析单个 switch arm 的模式、可选守卫与结果表达式。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="isDiscard">当 arm 为 <c>_</c> 兜底分支时返回 <see langword="true"/>。</param>
  /// <returns>表示单个分支的 arm 节点。</returns>
  private static SwitchValueExpression.Arm ParseArm(Parser parser, out bool isDiscard) {
    isDiscard = false;

    var armToken = parser.Peek();

    // 花括号开头按对象解构模式解析。
    if (parser.MatchAndTake(TokenType.LeftBrace)) {
      var fields = VarParselet.ParseObjectDestructuring(parser);
      var pattern = new DestructuredObjectExpression(armToken, fields, null, true);
      var guard = ParseGuard(parser);
      return SwitchValueExpression.Arm.Object(pattern, guard, ParseBody(parser));
    }

    // 方括号开头按数组解构模式解析。
    if (parser.MatchAndTake(TokenType.LeftSquare)) {
      var indices = VarParselet.ParseArrayDestructuring(parser);
      var pattern = new DestructuredArrayExpression(armToken, indices, null, true);
      var guard = ParseGuard(parser);
      return SwitchValueExpression.Arm.Array(pattern, guard, ParseBody(parser));
    }

    // note: we need the var keyword here because otherwise a lone identifier would be treated as a value equality arm, which would prevent the user from binding the value to a variable
    // var 前缀表示把匹配值绑定到新变量，而不是与同名常量做相等比较。
    if (parser.MatchAndTake(TokenType.Var)) {
      var name = parser.Take(TokenType.Identifier);
      var guard = ParseGuard(parser);
      return SwitchValueExpression.Arm.Binding(name.Contents, guard, ParseBody(parser));
    }

    // _ 作为兜底 arm，不能带 when 守卫。
    if (IsDiscard(parser.Peek())) {
      parser.Take(TokenType.Identifier);
      isDiscard = true;

      if (IsGuard(parser.Peek()))
        throw new MondCompilerException(armToken, CompilerError.SwitchExprDiscardGuard);

      return SwitchValueExpression.Arm.Discard(ParseBody(parser));
    }

    // 逗号分隔的多个值共享同一个 arm，命中任意一个即可。
    var conditions = new List<Expression>();
    do {
      conditions.Add(ParseArmExpression(parser));
    } while (!parser.Match(TokenType.Pointy) && !IsGuard(parser.Peek()) && parser.MatchAndTake(TokenType.Comma));

    var valuesGuard = ParseGuard(parser);
    return SwitchValueExpression.Arm.Values(conditions, valuesGuard, ParseBody(parser));
  }

  /// <summary>
  /// 解析 arm 上可选的 <c>when</c> 守卫表达式。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <returns>守卫表达式；没有 <c>when</c> 时返回 <see langword="null"/>。</returns>
  private static Expression ParseGuard(Parser parser) {
    if (!IsGuard(parser.Peek()))
      return null;

    // 消费 when 关键字，随后解析守卫表达式。
    parser.Take(TokenType.Identifier);
    return ParseArmExpression(parser);
  }

  /// <summary>
  /// 解析以箭头结束的 arm 表达式；单独出现的标识符必须在此特判。
  /// 因为 <c>ident -&gt;</c> 会被解析为 lambda 简写，直接交给通用表达式解析会丢失变量读取语义。
  /// Parses an expression that is terminated by '->'. A lone identifier must be handled
  /// here because <c>ident -&gt;</c> is the lambda shorthand.
  /// </summary>
  private static Expression ParseArmExpression(Parser parser) {
    // 提前识别 lambda 简写，把标识符作为普通值读取。
    if (parser.Match(TokenType.Identifier) && parser.Match(TokenType.Pointy, 1))
      return new IdentifierExpression(parser.Take(TokenType.Identifier));

    return parser.ParseExpression();
  }

  /// <summary>
  /// 消费箭头并解析 arm 的结果表达式。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <returns>arm 的结果表达式。</returns>
  private static Expression ParseBody(Parser parser) {
    // 箭头之后是 arm 的结果表达式。
    parser.Take(TokenType.Pointy);
    return parser.ParseExpression();
  }

  /// <summary>
  /// 判断标记是否为表示兜底分支的 <c>_</c> 标识符。
  /// </summary>
  /// <param name="token">待检查的标记。</param>
  /// <returns>是 <c>_</c> 标识符时返回 <see langword="true"/>。</returns>
  private static bool IsDiscard(Token token) {
    return token.Type == TokenType.Identifier && token.Contents == DiscardName;
  }

  /// <summary>
  /// 判断标记是否为守卫关键字 <c>when</c>。
  /// </summary>
  /// <param name="token">待检查的标记。</param>
  /// <returns>是 <c>when</c> 标识符时返回 <see langword="true"/>。</returns>
  private static bool IsGuard(Token token) {
    return token.Type == TokenType.Identifier && token.Contents == GuardKeyword;
  }
}
