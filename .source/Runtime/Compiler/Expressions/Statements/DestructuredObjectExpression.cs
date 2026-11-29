using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示对象解构声明（如 var { a, b: c } = expr;）。
/// 编译时求值一次初始化表达式并复用其副本，逐字段读取后绑定到局部变量或全局字段，
/// 便于从游戏配置、模块导出等对象值中一次性取出多个字段。
/// </summary>
internal class DestructuredObjectExpression : Expression, IStatementExpression {
  /// <summary>
  /// 描述一个解构字段：源对象上的字段名 Name，以及绑定到的变量名 Alias（为空时使用源字段名）。
  /// </summary>
  public class Field {
    public string Name { get; }
    public string Alias { get; }

    public Field(string name, string alias) {
      Name = name;
      Alias = alias;
    }
  }

  public ReadOnlyCollection<Field> Fields { get; }
  public Expression Initializer { get; private set; }
  public bool IsReadOnly { get; }
  public bool HasChildren => false;

  public DestructuredObjectExpression(Token token, IList<Field> fields, Expression initializer, bool isReadOnly)
    : base(token) {
    Fields = new ReadOnlyCollection<Field>(fields);
    Initializer = initializer;
    IsReadOnly = isReadOnly;
  }

  /// <summary>
  /// 生成对象解构字节码：复用初始化表达式的结果逐字段读取并绑定，最后丢弃对象副本。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = Initializer?.Compile(context) ?? 1;
    var global = context.MakeDeclarationsGlobal;

    foreach (var field in Fields) {
      var name = field.Alias ?? field.Name;

      // 保留对象副本供下一次取值使用，循环结束后统一丢弃
      stack += context.Dup();
      stack += context.LoadField(context.String(field.Name));

      // 全局声明写入全局表字段，局部声明写入当前栈帧
      if (global) {
        stack += context.LoadGlobal();
        stack += context.StoreField(context.String(name));
      } else {
        stack += context.Store(context.Identifier(name));
      }
    }

    stack += context.Drop();

    CheckStack(stack, 0);
    return -1;
  }

  /// <summary>
  /// 简化初始化表达式并定义解构出的局部变量（别名优先）；全局声明交由外层处理，重名时报错。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Initializer = Initializer?.Simplify(context);

    if (!context.MakeDeclarationsGlobal)
      foreach (var field in Fields) {
        var name = field.Alias ?? field.Name;
        if (!context.DefineIdentifier(name, IsReadOnly)) throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, name);
      }

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Initializer?.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
