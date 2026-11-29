using System.Collections.Generic;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 带独立词法作用域的语句块。编译和简化时成对推入/弹出作用域，
/// 保证块内声明的局部变量不会泄漏到外层，常用于 if/loop/function 的嵌套体。
/// </summary>
internal class ScopeExpression : BlockExpression {
  // 简化阶段创建的作用域，编译阶段直接复用，保证引用解析结果一致
  private Scope _innerScope;

  /// <summary>
  /// 由已有语句块包装出带作用域的块。
  /// </summary>
  public ScopeExpression(BlockExpression block)
    : base(block.Token, block.Statements) { }

  /// <summary>
  /// 用指定 Token 和语句列表构造带作用域的块。
  /// </summary>
  public ScopeExpression(Token token, IList<Expression> statements)
    : base(token, statements) { }

  /// <summary>
  /// 由语句列表构造块，源码位置自动推断。
  /// </summary>
  public ScopeExpression(IList<Expression> statements)
    : base(statements) { }

  /// <summary>
  /// 在编译期推入缓存的作用域，编译完块内语句后弹出。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.PushScope(_innerScope);
    var stack = base.Compile(context);
    context.PopScope();

    return stack;
  }

  /// <summary>
  /// 在简化期新建并缓存作用域，简化块内语句后弹出，供后续编译阶段复用。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    _innerScope = context.PushScope();
    var result = base.Simplify(context);
    context.PopScope();
    return result;
  }

  /// <summary>
  /// 交给 Visitor 按作用域块节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
