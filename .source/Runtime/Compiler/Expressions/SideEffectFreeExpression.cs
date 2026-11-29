namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// Determines if an expression can be evaluated without running any user code or otherwise
/// observing/modifying program state. This lets the compiler reorder the evaluation of an
/// expression relative to other operations.
/// </summary>
/// <remarks>
/// 中文说明：只有常量和当前函数内的局部变量/参数被视为无副作用；全局变量可能被代理或元方法拦截，
/// 因此不能重排其求值时机。该判断用于复合赋值优化中确认右值可安全提前求值。
/// </remarks>
internal static class SideEffectFreeExpression {
  /// <summary>
  /// 判断表达式是否可在不执行用户代码、不观察或修改程序状态的前提下求值。
  /// </summary>
  /// <returns>常量以及已解析的局部标识符返回 true，其余情况返回 false。</returns>
  public static bool Check(Expression expression, FunctionContext context) {
    switch (expression) {
    // 常量总是安全：求值不触发任何用户代码
    // constants are always safe
    case IConstantExpression:
      return true;

    // 局部变量和参数读取不执行用户代码；全局变量可能被代理或元方法拦截，故不算
    // reading a local or argument cannot run code - globals can, because the global
    // object may be a proxy or have metamethods
    case IdentifierExpression identifier:
      return context.TryGetIdentifier(identifier.Name, out _);

    default:
      return false;
    }
  }
}
