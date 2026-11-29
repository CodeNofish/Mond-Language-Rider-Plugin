namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 字段访问表达式 obj.name。实现 <see cref="IStorableExpression"/>，既可读也可写；
/// 对全局对象上的字段使用专用指令，省去一次全局对象加载。
/// </summary>
internal class FieldExpression : Expression, IStorableExpression {
  /// <summary>
  /// 产生被访问对象的表达式；全局变量场景下为 GlobalExpression。
  /// </summary>
  public Expression Left { get; private set; }

  /// <summary>
  /// 字段名，取自 Token 文本内容。
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// 以对象表达式的起点作为整个字段访问的起点。
  /// </summary>
  public override Token StartToken => Left.StartToken;

  /// <summary>
  /// 构造字段访问节点。
  /// </summary>
  public FieldExpression(Token token, Expression left)
    : base(token) {
    Left = left;
    Name = token.Contents;
  }

  /// <summary>
  /// 编译字段读取：全局字段使用专用加载指令，其余先求值对象再取字段。
  /// </summary>
  /// <returns>字段值留在栈顶，净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;

    // 全局对象无需先压栈，LoadGlobalField 直接读取其字段
    if (Left is GlobalExpression) {
      context.Position(Token); // debug info
      stack += context.LoadGlobalField(context.String(Name));
      return stack;
    }

    stack += Left.Compile(context);

    context.Position(Token); // debug info
    stack += context.LoadField(context.String(Name));

    return stack;
  }

  /// <summary>
  /// 为复合赋值预先压入对象引用；times 大于 1 时复制多份，供读取和写回复用。
  /// </summary>
  public int CompilePreLoadStore(FunctionContext context, int times) {
    var stack = 0;

    stack += Left.Compile(context);

    for (var i = 1; i < times; i++) stack += context.Dup();

    return stack;
  }

  /// <summary>
  /// 从栈顶对象引用读取字段值，供复合赋值的读阶段使用。
  /// </summary>
  public int CompileLoad(FunctionContext context) {
    var stack = 0;

    context.Position(Token); // debug info
    stack += context.LoadField(context.String(Name));

    return stack;
  }

  /// <summary>
  /// 用栈顶的值写入对象引用所指对象的字段，供赋值与复合赋值的写阶段使用。
  /// </summary>
  public int CompileStore(FunctionContext context) {
    var stack = 0;

    context.Position(Token); // debug info
    stack += context.StoreField(context.String(Name));

    return stack;
  }

  /// <summary>
  /// 递归简化被访问对象表达式。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Left = Left.Simplify(context);
    return this;
  }

  /// <summary>
  /// 设置父节点，并把对象表达式的父节点指向本字段节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Left.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按字段访问节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
