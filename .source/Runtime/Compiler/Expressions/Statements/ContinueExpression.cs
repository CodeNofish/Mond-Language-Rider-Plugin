namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示脚本中的 continue 语句，用于跳到最近一层循环的下一轮迭代。
/// 编译时向当前循环的 continue 标签发射无条件跳转；循环外使用会报未解析跳转错误。
/// </summary>
internal class ContinueExpression : Expression, IStatementExpression {
  public bool HasChildren => false;

  public ContinueExpression(Token token)
    : base(token) { }

  /// <summary>
  /// 生成 continue 跳转指令；跳转不改变求值栈，返回值恒为 0。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var target = context.ContinueLabel();
    // continue 只能在已压入 continue 标签的循环内使用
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
