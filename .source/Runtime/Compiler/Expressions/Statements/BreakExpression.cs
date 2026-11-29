namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示脚本中的 break 语句，用于跳出最近一层循环或 switch。
/// 编译时向当前作用域的 break 标签发射一条无条件跳转；若不在可跳出的结构内则报未解析跳转错误。
/// </summary>
internal class BreakExpression : Expression, IStatementExpression {
  public bool HasChildren => false;

  public BreakExpression(Token token)
    : base(token) { }

  /// <summary>
  /// 生成 break 跳转指令；跳转不改变求值栈，返回值恒为 0。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var target = context.BreakLabel();
    // 只有已压入 break 标签的循环或 switch 内部才能使用 break
    if (target == null)
      throw new MondCompilerException(this, CompilerError.UnresolvedJump);

    return context.Jump(target);
  }

  public override Expression Simplify(SimplifyContext context) {
    return this;
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
