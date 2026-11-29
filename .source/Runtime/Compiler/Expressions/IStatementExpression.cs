namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 语句型表达式标记接口。语句块编译时用它判断是否需要先标记语句边界，
/// HasChildren 为 true 表示语句自身包含子语句，边界由子语句负责标记。
/// </summary>
internal interface IStatementExpression {
  /// <summary>
  /// 该语句是否包含需要单独标记边界的子语句。
  /// </summary>
  bool HasChildren { get; }
}
