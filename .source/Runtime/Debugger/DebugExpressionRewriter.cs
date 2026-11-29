using Fishwork.Mond.Compiler;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;
using Fishwork.Mond.Compiler.Visitors;

namespace Fishwork.Mond.Debugger;

/// <summary>
/// 调试表达式重写器：把表达式中未在当前词法作用域声明的标识符改写为对局部变量代理的访问。
/// 这样在断点处求值 "x + 1" 时，x 会从调试上下文提供的局部变量表中读取，而不是被当作全局变量。
/// </summary>
internal class DebugExpressionRewriter : ExpressionRewriteVisitor {
  // 局部变量代理对象在全局表中的名字，由 MondDebugContext 在求值期间临时挂载
  private readonly string _localAccessor;
  private Scope _scope;

  /// <summary>
  /// 创建重写器，并初始化一个不关联任何帧的根作用域。
  /// </summary>
  /// <param name="localAccessor">局部变量代理对象在全局环境中的键名。</param>
  public DebugExpressionRewriter(string localAccessor) {
    _localAccessor = localAccessor;
    _scope = new Scope(0, 0, 0, null);
  }

  /// <summary>
  /// 把未声明的标识符改写为 <c>__local["名字"]</c>；已声明的局部变量保持原样以免遮蔽真实的词法绑定。
  /// </summary>
  /// <param name="expression">待重写的标识符表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(IdentifierExpression expression) {
    // 已声明的局部变量直接按原有绑定求值
    if (_scope.IsDefined(expression.Name))
      return base.Visit(expression);

    // 未知标识符改走代理对象的索引器，由 MondDebugContext 按需解析局部变量或全局变量
    var blankToken = new Token(expression.Token, TokenType.Eof, null);
    var accessorToken = new Token(expression.Token, TokenType.Identifier, _localAccessor);

    var accessor = new FieldExpression(accessorToken, new GlobalExpression(blankToken));

    return new IndexerExpression(blankToken, accessor, new StringExpression(blankToken, expression.Name));
  }

  /// <summary>
  /// 进入显式作用域时压入一层词法作用域，遍历结束后弹出，避免内层声明泄漏到外层。
  /// </summary>
  /// <param name="expression">作用域表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(ScopeExpression expression) {
    PushScope();
    var result = base.Visit(expression);
    PopScope();

    return result;
  }

  /// <summary>
  /// 预先登记 var 声明的名字，使同一语句中的后续初始化表达式不会误改写到局部变量代理。
  /// </summary>
  /// <param name="expression">变量声明表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(VarExpression expression) {
    foreach (var def in expression.Declarations) {
      _scope.Define(def.Name, false);
    }

    return base.Visit(expression);
  }

  /// <summary>
  /// 登记数组解构产生的所有名字，随后继续遍历解构表达式。
  /// </summary>
  /// <param name="expression">数组解构表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(DestructuredArrayExpression expression) {
    foreach (var index in expression.Indices) {
      _scope.Define(index.Name, false);
    }

    return base.Visit(expression);
  }

  /// <summary>
  /// 登记对象解构产生的名字，优先使用别名作为可见变量名。
  /// </summary>
  /// <param name="expression">对象解构表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(DestructuredObjectExpression expression) {
    foreach (var field in expression.Fields) {
      _scope.Define(field.Alias ?? field.Name, false);
    }

    return base.Visit(expression);
  }

  /// <summary>
  /// 处理函数表达式：函数名在外层可见，参数和可变参数只在函数体内可见。
  /// </summary>
  /// <param name="expression">函数表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(FunctionExpression expression) {
    // 具名函数自身可以在函数体内递归引用，所以先在外层登记名字
    if (expression.Name != null) {
      _scope.Define(expression.Name, false);
    }

    PushScope();

    foreach (var arg in expression.Arguments) {
      _scope.Define(arg, false);
    }

    if (expression.OtherArguments != null) {
      _scope.Define(expression.OtherArguments, false);
    }

    var result = base.Visit(expression);
    PopScope();

    return result;
  }

  /// <summary>
  /// 处理序列/生成器表达式，规则与函数表达式一致：名字对外可见，参数仅内部可见。
  /// </summary>
  /// <param name="expression">序列表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(SequenceExpression expression) {
    if (expression.Name != null) {
      _scope.Define(expression.Name, false);
    }

    PushScope();

    foreach (var arg in expression.Arguments) {
      _scope.Define(arg, false);
    }

    if (expression.OtherArguments != null) {
      _scope.Define(expression.OtherArguments, false);
    }

    var result = base.Visit(expression);
    PopScope();

    return result;
  }

  /// <summary>
  /// 为 foreach 的迭代变量建立独立作用域；解构形式的名字由对应的解构访问器负责登记。
  /// </summary>
  /// <param name="expression">foreach 表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(ForeachExpression expression) {
    PushScope();

    if (expression.DestructureExpression == null) {
      _scope.Define(expression.Identifier, false);
    }

    var result = base.Visit(expression);
    PopScope();

    return result;
  }

  /// <summary>
  /// for 循环体的声明只属于本层作用域，遍历前后各做一次压栈/出栈。
  /// </summary>
  /// <param name="expression">for 表达式。</param>
  /// <returns>重写后的表达式。</returns>
  public override Expression Visit(ForExpression expression) {
    PushScope();
    var result = base.Visit(expression);
    PopScope();

    return result;
  }

  /// <summary>
  /// 以当前作用域为父节点压入新的空作用域。
  /// </summary>
  private void PushScope() {
    _scope = new Scope(0, 0, 0, _scope);
  }

  /// <summary>
  /// 回到父作用域，确保作用域栈与遍历深度保持一致。
  /// </summary>
  private void PopScope() {
    _scope = _scope.Previous;
  }
}
