namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 标识符表达式：解析为局部变量、参数或隐式全局变量，并实现可存储接口以支持赋值和复合赋值。
/// 若在禁用隐式全局变量时找不到局部定义，则抛出未定义标识符编译错误。
/// </summary>
internal class IdentifierExpression : Expression, IStorableExpression {
  /// <summary>
  /// 标识符名称，取自 Token 文本。
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// 构造标识符节点。
  /// </summary>
  public IdentifierExpression(Token token)
    : base(token) {
    Name = token.Contents;
  }

  /// <summary>
  /// 编译标识符读取：优先查局部变量/参数，未找到时按隐式全局变量读取。
  /// op_ 前缀的运算符函数即使禁用隐式全局也允许访问。
  /// </summary>
  /// <returns>变量值留在栈顶，净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;
    var identifier = context.Identifier(Name);

    // anything that starts with 'op_' is always an implicit global
    if (!context.Compiler.Options.UseImplicitGlobals && identifier == null && !Name.StartsWith("op_"))
      throw new MondCompilerException(this, CompilerError.UndefinedIdentifier, Name);

    context.Position(Token); // debug info

    if (identifier == null) {
      stack += context.LoadGlobal();
      stack += context.LoadField(context.String(Name));
    } else {
      stack += context.Load(identifier);
    }

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 局部变量无需预压地址，返回 0。
  /// </summary>
  public int CompilePreLoadStore(FunctionContext context, int times) {
    return 0;
  }

  /// <summary>
  /// 读取变量值等同于普通标识符求值。
  /// </summary>
  public int CompileLoad(FunctionContext context) {
    return Compile(context);
  }

  /// <summary>
  /// 编译赋值：写入局部变量或全局字段，并拒绝修改只读局部变量。
  /// </summary>
  /// <returns>全局字段路径会额外压入全局对象，故返回值可能大于 0。</returns>
  public int CompileStore(FunctionContext context) {
    var stack = 0;
    var identifier = context.Identifier(Name);

    if (!context.Compiler.Options.UseImplicitGlobals && identifier == null && !Name.StartsWith("op_"))
      throw new MondCompilerException(this, CompilerError.UndefinedIdentifier, Name);

    if (identifier == null) {
      stack += context.LoadGlobal();

      context.Position(Token); // debug info
      stack += context.StoreField(context.String(Name));
    } else {
      if (identifier.IsReadOnly)
        throw new MondCompilerException(this, CompilerError.CantModifyReadonlyVar, Name);

      context.Position(Token); // debug info
      stack += context.Store(identifier);
    }

    return stack;
  }

  /// <summary>
  /// 记录标识符引用，供作用域与闭包捕获分析使用；标识符本身无法折叠。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    var identifier = context.Identifier(Name);
    if (identifier != null) context.ReferenceIdentifier(identifier);

    return this;
  }

  /// <summary>
  /// 交给 Visitor 按标识符节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// Checks if this identifier is a plain local in the current frame, which can be modified
  /// in place instead of being loaded and stored around an operation. Arguments are excluded
  /// because they live in a separate array to locals.
  /// </summary>
  /// <remarks>
  /// 仅当前栈帧中未捕获、非只读的普通局部变量适用；被闭包捕获的变量必须走通用读改写路径。
  /// </remarks>
  public bool SupportsLocalCompoundAssign(FunctionContext context, out IdentifierOperand operand) {
    return context.TryGetIdentifier(Name, out operand) &&
           operand.FrameIndex == context.FrameDepth &&
           !operand.IsReadOnly && !operand.IsCaptured &&
           operand is not ArgumentIdentifierOperand;
  }
}
