namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 下标访问表达式 obj[key]，实现可存储接口以支持数组/表元素的读写。
/// 字符串下标在简化阶段会转换为字段访问，生成更高效的字节码。
/// </summary>
internal class IndexerExpression : Expression, IStorableExpression {
  /// <summary>
  /// 被索引的容器表达式。
  /// </summary>
  public Expression Left { get; private set; }

  /// <summary>
  /// 下标表达式。
  /// </summary>
  public Expression Index { get; private set; }

  /// <summary>
  /// 以容器表达式的起点作为整体起点。
  /// </summary>
  public override Token StartToken => Left.StartToken;

  /// <summary>
  /// 构造下标访问节点。
  /// </summary>
  public IndexerExpression(Token token, Expression left, Expression index)
    : base(token) {
    Left = left;
    Index = index;
  }

  /// <summary>
  /// 依次压入容器和下标，再执行 LoadArray 取出元素。
  /// </summary>
  /// <returns>元素值留在栈顶，净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;

    stack += Left.Compile(context);
    stack += Index.Compile(context);

    context.Position(Token); // debug info
    stack += context.LoadArray();

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 预压容器与下标；times 大于 1 时复制这对值，让复合赋值的读写阶段共享同一地址。
  /// </summary>
  public int CompilePreLoadStore(FunctionContext context, int times) {
    var stack = 0;

    stack += Left.Compile(context);
    stack += Index.Compile(context);

    for (var i = 1; i < times; i++) stack += context.Dup2();

    return stack;
  }

  /// <summary>
  /// 从栈顶的容器与下标读取元素，供复合赋值的读阶段使用。
  /// </summary>
  public int CompileLoad(FunctionContext context) {
    var stack = 0;

    context.Position(Token); // debug info
    stack += context.LoadArray();

    return stack;
  }

  /// <summary>
  /// 用栈顶的值写入先前准备好的容器下标位置，供复合赋值的写阶段使用。
  /// </summary>
  public int CompileStore(FunctionContext context) {
    var stack = 0;

    context.Position(Token); // debug info
    stack += context.StoreArray();

    return stack;
  }

  /// <summary>
  /// 递归简化容器与下标；字符串常量下标转换为字段访问，减少运行时索引开销。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Left = Left.Simplify(context);
    Index = Index.Simplify(context);

    if (Index is StringExpression indexStr) {
      var token = new Token(indexStr.Token, TokenType.String, indexStr.Value);
      return new FieldExpression(token, Left);
    }

    return this;
  }

  /// <summary>
  /// 设置父节点，并把容器与下标表达式的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Left.SetParent(this);
    Index.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按下标访问节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
