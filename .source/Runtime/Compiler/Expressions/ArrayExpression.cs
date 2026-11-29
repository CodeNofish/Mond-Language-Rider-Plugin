using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 数组字面量表达式（如 [1, 2, x]）。编译时先创建定长数组，再逐个求值元素并写入对应下标，
/// 常用于脚本中构造临时列表、配置数据和返回值。
/// </summary>
internal class ArrayExpression : Expression {
  /// <summary>
  /// 只读的元素表达式列表，顺序即最终数组下标顺序。
  /// </summary>
  public ReadOnlyCollection<Expression> Values { get; private set; }

  /// <summary>
  /// 用源码 Token 和元素列表构造数组字面量。
  /// </summary>
  public ArrayExpression(Token token, List<Expression> values)
    : base(token) {
    Values = values.AsReadOnly();
  }

  /// <summary>
  /// 生成数组创建与逐项赋值的字节码：数组引用始终留在栈底，元素求值后通过 Swap 写入下标。
  /// </summary>
  /// <returns>数组引用留在栈顶，净栈增量为 1。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;

    context.Position(Token);
    stack += context.NewArray(Values.Count);

    // 保留数组引用，求值元素后交换到栈顶写入，避免为每个元素重复加载数组
    for (var i = 0; i < Values.Count; ++i) {
      stack += context.Dup();
      stack += Values[i].Compile(context);
      stack += context.Swap();
      stack += context.Load(context.Number(i));
      stack += context.StoreArray();
    }

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 递归简化所有元素；数组结构本身无法进一步折叠。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Values = Values
      .Select(e => e.Simplify(context))
      .ToList()
      .AsReadOnly();

    return this;
  }

  /// <summary>
  /// 设置父节点并把每个元素表达式的父节点指向本数组节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    foreach (var value in Values) value.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按数组字面量节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
