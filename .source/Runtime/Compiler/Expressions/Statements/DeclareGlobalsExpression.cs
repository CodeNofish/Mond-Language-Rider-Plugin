using System;
using System.Collections.Generic;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示全局变量声明语句（如 global a, b;）。
/// 不生成运行时指令，而是在简化阶段把名字登记到编译上下文，使后续标识符按全局变量解析，
/// 用于脚本之间共享状态或暴露给宿主环境。
/// </summary>
internal class DeclareGlobalsExpression : Expression, IStatementExpression, IDeclarationExpression {
  private readonly List<string> _names;

  public bool HasChildren => false;

  /// <summary>
  /// 本语句声明的全局变量名集合，供声明收集与重复定义检查使用。
  /// </summary>
  public IEnumerable<string> DeclaredIdentifiers => _names;

  public DeclareGlobalsExpression(Token token, List<string> names)
    : base(token) {
    _names = names ?? throw new ArgumentNullException(nameof(names));
  }

  /// <summary>
  /// 声明仅存在于编译期，不发射任何指令，返回 0 表示求值栈不变。
  /// </summary>
  public override int Compile(FunctionContext context) {
    return 0;
  }

  /// <summary>
  /// 将声明的名字写入编译上下文；若该名字已被定义则抛出 IdentifierAlreadyDefined 编译错误。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    // 重复声明会在编译期直接报错，避免运行时全局表被意外覆盖
    foreach (var name in _names)
      if (!context.DefineGlobal(name))
        throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, name);

    return this;
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
