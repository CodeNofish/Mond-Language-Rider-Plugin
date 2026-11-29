using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 对象字面量表达式（如 { x: 1, y: f() }）。编译时创建空对象，再对每个属性名求值并写入字段，
/// 常用于构造脚本中的配置对象与返回值。
/// </summary>
internal class ObjectExpression : Expression {
  /// <summary>
  /// 属性名到值表达式的只读映射，顺序即写入字段的顺序。
  /// </summary>
  public ReadOnlyCollection<KeyValuePair<string, Expression>> Values { get; private set; }

  /// <summary>
  /// 构造对象字面量节点。
  /// </summary>
  public ObjectExpression(Token token, List<KeyValuePair<string, Expression>> values)
    : base(token) {
    Values = values.AsReadOnly();
  }

  /// <summary>
  /// 生成对象创建与字段写入字节码：对象引用保留在栈底，属性名在编译期转成常量并入栈。
  /// </summary>
  /// <returns>构造出的对象留在栈顶，净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;

    stack += context.NewObject();

    // 复用栈顶对象引用，逐个求值属性值并写入对应字段
    foreach (var value in Values) {
      stack += context.Dup();
      stack += value.Value.Compile(context);
      stack += context.Swap();
      stack += context.StoreField(context.String(value.Key));
    }

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 递归简化每个属性值，属性名保持不变。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Values = Values
      .Select(v => new KeyValuePair<string, Expression>(v.Key, v.Value.Simplify(context)))
      .ToList()
      .AsReadOnly();

    return this;
  }

  /// <summary>
  /// 设置父节点，并把每个属性值的父节点指向本对象节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    foreach (var value in Values) value.Value.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按对象字面量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
