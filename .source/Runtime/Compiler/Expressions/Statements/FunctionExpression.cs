using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示函数声明或函数表达式，编译为闭包值，可绑定为局部变量或全局字段。
/// 具名函数参与声明收集，匿名函数通过 DebugName 保留调试名称；
/// 参数（含可变参数）在独立函数作用域中定义，函数体末尾自动补 undefined 返回值。
/// </summary>
internal class FunctionExpression : Expression, IStatementExpression, IDeclarationExpression {
  public string Name { get; }
  public ReadOnlyCollection<string> Arguments { get; }
  public string OtherArguments { get; }
  public ScopeExpression Block { get; private set; }

  public string DebugName { get; set; }

  public bool HasChildren => false;

  public IEnumerable<string> DeclaredIdentifiers => Name != null ? new[] { Name } : [];

  private Scope _functionScope;

  public FunctionExpression(Token token, string name, List<string> arguments, string otherArgs, ScopeExpression block, string debugName = null)
    : base(token) {
    Name = name;
    Arguments = arguments.AsReadOnly();
    OtherArguments = otherArgs;
    Block = block;

    DebugName = debugName;
  }

  /// <summary>
  /// 编译函数体字节码：先执行语句块，再压入 undefined 作为默认返回值并生成返回指令。
  /// 声明为 virtual，便于派生节点生成自定义函数体。
  /// </summary>
  public virtual void CompileBody(FunctionContext context) {
    var stack = 0;

    stack += Block.Compile(context);

    // 没有显式 return 时返回 undefined，保证函数始终有值
    stack += context.LoadUndefined();
    stack += context.Return();

    CheckStack(stack, 0);
  }

  /// <summary>
  /// 生成闭包创建与绑定字节码：先编译函数体，再按需把闭包值存入局部变量或全局字段。
  /// 位于语句位置时不留下栈值，位于表达式位置时闭包值留在栈顶供调用方使用。
  /// </summary>
  public override int Compile(FunctionContext context) {
    // 语句位置的函数不留下栈值，表达式位置则保留闭包供使用
    var isStatement = Parent is IBlockExpression;
    var shouldBeGlobal = context.MakeDeclarationsGlobal;
    var shouldStore = Name != null;

    var identifier = shouldStore && !shouldBeGlobal
      ? context.Identifier(Name)
      : null;

    // compile body
    var functionContext = context.MakeFunction(Name ?? DebugName, _functionScope, this);
    functionContext.Position(Token);
    CompileBody(functionContext);
    functionContext.PopScope();

    // assign result
    var stack = 0;

    context.Position(Token); // debug info
    stack += context.Closure(functionContext.Label);

    if (shouldStore) {
      if (!isStatement) // statements should leave nothing on the stack
        stack += context.Dup();

      if (!shouldBeGlobal) {
        stack += context.Store(identifier);
      } else {
        stack += context.LoadGlobal();
        stack += context.StoreField(context.String(Name));
      }

      if (isStatement) {
        CheckStack(stack, 0);
        return stack;
      }
    }

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 简化函数体内的语句块；声明为 virtual，便于派生节点在函数作用域中插入额外处理。
  /// </summary>
  protected virtual void SimplifyBody(SimplifyContext context) {
    Block = (ScopeExpression)Block.Simplify(context);
  }

  /// <summary>
  /// 注册具名函数（只读）并在独立的函数作用域中定义参数与可变参数，随后简化函数体。
  /// 函数名或参数重名时会抛出编译错误。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    if (Name != null && !context.MakeDeclarationsGlobal &&
        !context.DefineIdentifier(Name, true))
      throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, Name);

    _functionScope = context.PushFunctionScope();

    for (var i = 0; i < Arguments.Count; i++) {
      var name = Arguments[i];

      if (!_functionScope.DefineArgument(i, name)) throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, name);
    }

    if (OtherArguments != null && !_functionScope.DefineArgument(Arguments.Count, OtherArguments))
      throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, OtherArguments);

    SimplifyBody(context);

    context.PopScope();

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Block.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
