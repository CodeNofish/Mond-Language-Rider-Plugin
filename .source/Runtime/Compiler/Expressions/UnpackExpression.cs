namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 参数解包表达式 ...expr。只能作为调用实参出现，编译期由 CallExpression 记录其下标，
/// 运行时由调用指令把容器展开为多个参数。
/// </summary>
internal class UnpackExpression : Expression {
  /// <summary>
  /// 要展开的容器表达式。
  /// </summary>
  public Expression Right { get; private set; }

  /// <summary>
  /// 构造解包节点。
  /// </summary>
  public UnpackExpression(Token token, Expression right)
    : base(token) {
    Right = right;
  }

  /// <summary>
  /// 校验父节点必须是调用表达式且本节点不是被调用者，否则抛 UnpackMustBeInCall。
  /// 实际的展开逻辑由父调用的 GetUnpackIndices / Call 指令完成。
  /// </summary>
  public override int Compile(FunctionContext context) {
    var parentCall = Parent as CallExpression;
    if (parentCall == null || parentCall.Method == this)
      throw new MondCompilerException(this, CompilerError.UnpackMustBeInCall);

    return Right.Compile(context);
  }

  /// <summary>
  /// 递归简化被展开的容器表达式。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Right = Right.Simplify(context);
    return this;
  }

  /// <summary>
  /// 设置父节点，并把被展开表达式的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Right.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按解包节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
