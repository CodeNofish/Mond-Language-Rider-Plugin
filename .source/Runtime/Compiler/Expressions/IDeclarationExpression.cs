using System.Collections.Generic;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 声明型表达式标记接口。作用域分析和简化阶段通过它收集节点引入的局部变量名，
/// 用于重复定义检查与闭包捕获分析。
/// </summary>
internal interface IDeclarationExpression {
  /// <summary>
  /// 该表达式新声明的标识符名称集合。
  /// </summary>
  IEnumerable<string> DeclaredIdentifiers { get; }
}
