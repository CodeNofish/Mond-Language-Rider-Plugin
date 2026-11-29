namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 编译期常量表达式标记接口。实现者可在生成 switch 跳转表时提供确定的比较值。
/// </summary>
internal interface IConstantExpression {
  /// <summary>
  /// Used by SwitchExpression
  /// </summary>
  /// <remarks>
  /// 返回该常量表达式的 MondValue，供 SwitchExpression 构建跳转表与等值比较分支。
  /// </remarks>
  MondValue GetValue();
}
