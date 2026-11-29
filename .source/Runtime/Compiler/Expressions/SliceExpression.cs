namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 切片表达式 obj[start:end:step]。缺失的边界压入 undefined，由 VM 决定默认起止位置与步进语义；
/// 常用于数组/字符串的子序列提取。
/// </summary>
internal class SliceExpression : Expression {
  /// <summary>
  /// 被切片的容器表达式。
  /// </summary>
  public Expression Left { get; private set; }

  /// <summary>
  /// 起始下标表达式，可为 null 表示省略。
  /// </summary>
  public Expression Start { get; private set; }

  /// <summary>
  /// 结束下标表达式，可为 null 表示省略。
  /// </summary>
  public Expression End { get; private set; }

  /// <summary>
  /// 步进表达式，可为 null 表示省略。
  /// </summary>
  public Expression Step { get; private set; }

  /// <summary>
  /// 以容器表达式起点作为整体起点。
  /// </summary>
  public override Token StartToken => Left.StartToken;

  /// <summary>
  /// 构造切片节点，三个边界均允许为 null。
  /// </summary>
  public SliceExpression(Token token, Expression left, Expression start, Expression end, Expression step)
    : base(token) {
    Left = left;
    Start = start;
    End = end;
    Step = step;
  }

  /// <summary>
  /// 依次压入容器和三个边界，缺省边界用 undefined 占位，最后执行 Slice 指令。
  /// </summary>
  /// <returns>切片结果留在栈顶，净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;

    stack += Left.Compile(context);

    // 缺省边界压 undefined，让运行时根据容器长度与步进方向决定默认值
    if (Start != null)
      stack += Start.Compile(context);
    else
      stack += context.LoadUndefined();

    if (End != null)
      stack += End.Compile(context);
    else
      stack += context.LoadUndefined();

    if (Step != null)
      stack += Step.Compile(context);
    else
      stack += context.LoadUndefined();

    context.Position(Token); // debug info
    stack += context.Slice();

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 递归简化容器和所有存在的边界表达式。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Left = Left.Simplify(context);
    Start = Start?.Simplify(context);
    End = End?.Simplify(context);
    Step = Step?.Simplify(context);

    return this;
  }

  /// <summary>
  /// 设置父节点，并把容器与所有存在的边界表达式的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Left.SetParent(this);
    Start?.SetParent(this);
    End?.SetParent(this);
    Step?.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按切片节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
