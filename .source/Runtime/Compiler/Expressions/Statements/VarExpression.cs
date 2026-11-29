using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 var/const 声明语句，一条语句可声明多个变量并附带各自的初始化表达式。
/// 简化阶段把名字注册为局部或全局标识符（const 为只读），编译阶段只生成初始化赋值；
/// 声明列表同时对外暴露，供 export 等语句收集导出的标识符。
/// </summary>
internal class VarExpression : Expression, IStatementExpression, IDeclarationExpression {
  /// <summary>
  /// 描述单个变量的声明：名字与可选的初始化表达式，Initializer 为 null 表示没有初值。
  /// </summary>
  public class Declaration {
    public string Name { get; }
    public Expression Initializer { get; }

    public Declaration(string name, Expression initializer) {
      Name = name;
      Initializer = initializer;
    }
  }

  /// <summary>
  /// 本语句包含的所有变量声明，只读集合。
  /// </summary>
  public ReadOnlyCollection<Declaration> Declarations { get; private set; }
  public bool IsReadOnly { get; }

  public bool HasChildren => true;

  /// <summary>
  /// 对外暴露声明的名字集合，供 export 等节点收集导出的标识符。
  /// </summary>
  public IEnumerable<string> DeclaredIdentifiers => Declarations.Select(d => d.Name);

  public VarExpression(Token token, List<Declaration> declarations, bool isReadOnly = false)
    : base(token) {
    Declarations = declarations.AsReadOnly();
    IsReadOnly = isReadOnly;
  }

  /// <summary>
  /// 生成初始化赋值字节码：仅编译带初值的声明，局部声明写入栈帧槽位，全局声明写入全局表字段。
  /// 单变量初始化时整条声明记录一次语句位置，多变量时分别给初始化表达式记录。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var isSingleInitialized = Declarations.Count == 1 && Declarations[0].Initializer != null;
    if (isSingleInitialized)
      context.Statement(this);

    var stack = 0;
    var shouldBeGlobal = context.MakeDeclarationsGlobal;

    foreach (var declaration in Declarations) {
      var name = declaration.Name;
      if (declaration.Initializer == null)
        continue;

      if (!isSingleInitialized)
        context.Statement(declaration.Initializer);

      // 局部声明写入栈帧槽位，全局声明写入全局表字段
      if (!shouldBeGlobal) {
        var identifier = context.Identifier(name);

        stack += declaration.Initializer.Compile(context);
        stack += context.Store(identifier);
      } else {
        stack += declaration.Initializer.Compile(context);
        stack += context.LoadGlobal();
        stack += context.StoreField(context.String(name));
      }
    }

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 注册所有声明（按 IsReadOnly 决定只读性）并递归简化初始化表达式；全局声明交由外层处理，重名时报错。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    if (!context.MakeDeclarationsGlobal)
      foreach (var declaration in Declarations)
        if (!context.DefineIdentifier(declaration.Name, IsReadOnly))
          throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, declaration.Name);

    Declarations = Declarations
      .Select(d => new Declaration(d.Name, d.Initializer?.Simplify(context)))
      .ToList()
      .AsReadOnly();

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    foreach (var declaration in Declarations.Where(d => d.Initializer != null)) declaration.Initializer.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
