namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示脚本中的 debugger 语句，用于在执行到该位置时触发断点，配合外部调试器检查运行状态。
/// </summary>
internal class DebuggerExpression : Expression, IStatementExpression {
  public bool HasChildren => false;

  public DebuggerExpression(Token token)
    : base(token) { }

  /// <summary>
  /// 发射断点指令并附带源码位置信息，供 VM 在运行时通知调试器；不产生求值栈变化。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);
    // 断点由 VM 在执行时挂起并交给调试器处理，本身没有栈操作
    return context.Breakpoint();
  }

  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
