using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示数组解构声明（如 var [a, b, ...rest] = expr;）。
/// 编译时先求值初始化表达式并读取 length，再按索引或切片取值写入局部变量或全局字段；
/// 切片使一条语句能同时取固定前缀和剩余元素，常用于批量提取数组形式的配置或返回值。
/// </summary>
internal class DestructuredArrayExpression : Expression, IStatementExpression {
  /// <summary>
  /// 描述解构目标中的一个位置：绑定的变量名，以及是否为剩余元素切片（...name）。
  /// </summary>
  public class Index {
    public string Name { get; }
    public bool IsSlice { get; }

    public Index(string name, bool isSlice) {
      Name = name;
      IsSlice = isSlice;
    }
  }

  public ReadOnlyCollection<Index> Indices { get; }
  public Expression Initializer { get; private set; }
  public bool IsReadOnly { get; }
  public bool HasChildren => false;

  public DestructuredArrayExpression(Token token, IList<Index> indices, Expression initializer, bool isReadOnly)
    : base(token) {
    Indices = new ReadOnlyCollection<Index>(indices);
    Initializer = initializer;
    IsReadOnly = isReadOnly;
  }

  /// <summary>
  /// 生成数组解构字节码：读取 length 并按索引或切片取值赋给各目标。
  /// 索引越界时普通目标得到 undefined、切片得到空数组；多个切片会在编译期报错。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = Initializer?.Compile(context) ?? 1;
    var global = context.MakeDeclarationsGlobal;

    // 至多允许一个切片，它把索引划分为固定头部与尾部两段
    var hasSlice = false;
    var headSize = 0;
    var tailSize = 0;

    foreach (var index in Indices)
      if (index.IsSlice) {
        if (hasSlice)
          throw new InvalidOperationException($"Multiple slices in {nameof(DestructuredArrayExpression)}");

        hasSlice = true;
      } else if (hasSlice) {
        tailSize++;
      } else {
        headSize++;
      }

    var fixedSize = headSize + tailSize;

    // 保留一份数组用于取值，另一份用于读取 length
    stack += context.Dup();
    stack += context.InstanceCall(context.String("length"), 0, new List<ImmediateOperand>());

    var inTail = false;
    var fixedI = 0;
    for (var i = 0; i < Indices.Count; i++) {
      var index = Indices[i];
      var assign = context.MakeLabel("arrayDestructureAssign");
      var destruct = context.MakeLabel("arrayDestructureIndex");

      if (index.IsSlice)
        inTail = true;

      if (i < Indices.Count - 1)
        stack += context.Dup2(); // -> init.length(), init

      // 越界时普通目标填 undefined，切片目标填空数组，避免解构因数组过短而失败
      stack += context.Load(context.Number(index.IsSlice ? fixedSize : fixedI));
      stack += context.BinaryOperation(TokenType.GreaterThan);
      stack += context.JumpTrue(destruct);
      stack += context.Drop(); // drops initializer
      stack += index.IsSlice ? context.NewArray(0) : context.LoadUndefined();
      stack += context.Jump(assign);

      stack += context.Bind(destruct);

      if (index.IsSlice) {
        // 切片区间为 [fixedI, length - tailSize)，尾部索引从数组末端反向计算
        stack += context.Load(context.Number(fixedI));
        stack += context.Load(context.Number(-tailSize - 1));
        stack += context.LoadUndefined();
        stack += context.Slice();
      } else {
        stack += context.Load(context.Number(inTail ? fixedI - fixedSize : fixedI));
        stack += context.LoadArray();
      }

      stack += context.Bind(assign);

      // 模块顶层声明写入全局表，否则写入当前栈帧局部变量
      if (global) {
        stack += context.LoadGlobal();
        stack += context.StoreField(context.String(index.Name));
      } else {
        stack += context.Store(context.Identifier(index.Name));
      }

      if (!index.IsSlice)
        fixedI++;
    }

    CheckStack(stack, 0);
    return -1;
  }

  /// <summary>
  /// 简化初始化表达式并定义解构出的局部变量；全局声明交由外层处理，重名时抛出编译错误。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Initializer = Initializer?.Simplify(context);

    if (!context.MakeDeclarationsGlobal)
      foreach (var index in Indices)
        if (!context.DefineIdentifier(index.Name, IsReadOnly))
          throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, index.Name);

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
