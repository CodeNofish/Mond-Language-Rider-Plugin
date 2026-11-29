using System;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 export 声明语句（如 export var hp = 100;），把声明出的标识符暴露为模块接口。
/// 编译时先完成声明本身，再逐个读取局部变量写入模块函数的 exports 参数对象；
/// 仅允许出现在模块顶层，便于宿主脚本通过 require 获取这些值。
/// </summary>
internal class ExportExpression : Expression, IStatementExpression, IBlockExpression {
  public Expression DeclarationExpression { get; private set; }

  public bool HasChildren => true;

  public ExportExpression(Token token, Expression declarationExpression)
    : base(token) {
    if (declarationExpression == null)
      throw new ArgumentNullException(nameof(declarationExpression));
    if (declarationExpression is not IDeclarationExpression)
      throw new ArgumentException($"Declaration expression must implement {nameof(IDeclarationExpression)}", nameof(declarationExpression));

    DeclarationExpression = declarationExpression;
  }

  /// <summary>
  /// 生成导出字节码：声明本身的赋值由子表达式完成，这里逐个把声明出的值写入 exports 对象。
  /// </summary>
  public override int Compile(FunctionContext context) {
    var stack = DeclarationExpression.Compile(context);
    CheckStack(stack, 0);

    // exports 必须是模块函数参数，且语句位于模块顶层，否则导出没有实际接收者
    if (!context.TryGetIdentifier("exports", out var exportsOperand)) throw new MondCompilerException(this, CompilerError.ExportCannotBeUsedOutsideModule);

    if (exportsOperand is not ArgumentIdentifierOperand || exportsOperand.FrameIndex != context.FrameDepth)
      throw new MondCompilerException(this, CompilerError.ExportCannotBeUsedOutsideModule);

    if (Parent is not ScopeExpression { Parent: FunctionExpression moduleFunction } ||
        moduleFunction.Arguments.Count != 1 || moduleFunction.Arguments[0] != "exports")
      throw new MondCompilerException(this, CompilerError.ExportOnlyOnTopLevelDeclarations);

    context.Position(Token);

    var declaration = (IDeclarationExpression)DeclarationExpression;
    // 按声明顺序逐个导出，字段名与局部变量名保持一致
    foreach (var identifier in declaration.DeclaredIdentifiers) {
      stack += context.Load(context.Identifier(identifier));
      stack += context.Load(exportsOperand);
      stack += context.StoreField(context.String(identifier));
    }

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 简化被导出的声明表达式，保证后续编译看到的是简化后的声明树。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    DeclarationExpression = DeclarationExpression.Simplify(context);
    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    DeclarationExpression.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
