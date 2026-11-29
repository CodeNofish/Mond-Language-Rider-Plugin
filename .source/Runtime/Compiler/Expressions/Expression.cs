namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 脚本表达式抽象基类：绑定源码 Token、维护父子关系，并规定表达式必须实现的编译、简化和访问者接口。
/// 所有字面量、运算、调用等 AST 节点都继承它，Compiler 通过 Compile 生成 VM 字节码。
/// </summary>
internal abstract class Expression {
  /// <summary>
  /// 该表达式对应的源 Token，携带文件名、行列与文本，用于报错定位和调试信息。
  /// </summary>
  public Token Token { get; protected set; }

  /// <summary>
  /// 表达式在源码中的起始 Token；复合表达式通常覆写为最左侧子表达式的起点。
  /// </summary>
  public virtual Token StartToken => Token;

  /// <summary>
  /// 表达式在源码中的结束 Token；简化或构造阶段可被显式设置以保留完整源码范围。
  /// </summary>
  public virtual Token EndToken { get; set; }

  /// <summary>
  /// 父表达式引用。编译器据此判断当前表达式的结果是否会被外层语句块丢弃。
  /// </summary>
  public Expression Parent { get; private set; }

  /// <summary>
  /// 创建表达式并绑定其来源 Token。
  /// </summary>
  protected Expression(Token token) {
    Token = token;
  }

  /// <summary>
  /// 把表达式编译为 VM 字节码。
  /// </summary>
  /// <returns>执行该表达式后对求值栈的净增量；通常为 0 或 1。</returns>
  public abstract int Compile(FunctionContext context);

  /// <summary>
  /// 在编译前对 AST 做常量折叠等局部优化。
  /// </summary>
  /// <returns>优化后的表达式；无可优化时返回自身。</returns>
  public abstract Expression Simplify(SimplifyContext context);

  /// <summary>
  /// 访问者模式入口，交由具体 Visitor 处理该节点类型。
  /// </summary>
  public abstract T Accept<T>(IExpressionVisitor<T> visitor);

  /// <summary>
  /// 设置父节点。包含子表达式的派生类必须覆写并递归传递。
  /// </summary>
  public virtual void SetParent(Expression parent) {
    Parent = parent;
  }

  /// <summary>
  /// 校验编译结果是否符合预期栈深度，防止生成破坏 VM 栈平衡的字节码。
  /// 前置条件：调用方已累计本表达式及其子表达式的栈变化。
  /// </summary>
  public void CheckStack(int stack, int requiredStack) {
    if (stack != requiredStack)
      throw new MondCompilerException(this, CompilerError.BadStackState);
  }
}
