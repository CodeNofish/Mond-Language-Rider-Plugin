using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 中文概述：检测表达式是否会写入指定名字的标识符，供复合赋值的原地优化做安全检查。
/// 只在确认右侧表达式不会改动左侧变量时才允许使用 AddLocF 等原地指令。
///
/// Detects whether an expression could write to a given identifier name.
///
/// This is used by compound assignment (<c>x += y</c>) to check that the right side does not
/// modify the variable being assigned to. Normally the variable is loaded before the right
/// side is evaluated, but the in-place instructions read it afterwards, so the two are only
/// equivalent when the right side leaves the variable alone.
/// </summary>
internal sealed class IdentifierMutationVisitor : ExpressionVisitor<object> {
  private readonly string _name;

  private IdentifierMutationVisitor(string name) {
    _name = name;
  }

  private bool Found { get; set; }

  /// <summary>
  /// 对表达式运行一次检测；只要发现任何对目标名字的赋值、自增/自减或同名嵌套声明就返回 true。
  /// </summary>
  /// <param name="name">被调用方打算原地更新的变量名。</param>
  public static bool Mutates(Expression expression, string name) {
    var visitor = new IdentifierMutationVisitor(name);
    expression.Accept(visitor);
    return visitor.Found;
  }

  public override object Visit(BinaryOperatorExpression expression) {
    if (expression.IsAssign)
      CheckTarget(expression.Left);

    return base.Visit(expression);
  }

  public override object Visit(PrefixOperatorExpression expression) {
    if (expression.Operation is TokenType.Increment or TokenType.Decrement)
      CheckTarget(expression.Right);

    return base.Visit(expression);
  }

  public override object Visit(PostfixOperatorExpression expression) {
    CheckTarget(expression.Left);

    return base.Visit(expression);
  }

  public override object Visit(VarExpression expression) {
    // a nested declaration of the same name shadows ours, so writes found below this point
    // may not refer to the same variable - bail out rather than try to track scopes
    foreach (var declaration in expression.Declarations)
      if (declaration.Name == _name)
        Found = true;

    return base.Visit(expression);
  }

  private void CheckTarget(Expression target) {
    if (target is IdentifierExpression identifier && identifier.Name == _name)
      Found = true;
  }
}
