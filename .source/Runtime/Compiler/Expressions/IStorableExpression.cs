namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 可存储位置抽象：局部变量、字段与数组元素都实现它。
/// 把赋值拆成“预压地址 / 读 / 写”三段，便于复合赋值复用同一份地址，避免重复求值。
/// </summary>
internal interface IStorableExpression {
  /// <summary>
  /// 预压目标地址（对象引用、数组与下标等）到栈上，times 指定需要复制的份数。
  /// </summary>
  int CompilePreLoadStore(FunctionContext context, int times);

  /// <summary>
  /// 从栈顶地址读取当前值并压栈，供复合赋值使用。
  /// </summary>
  int CompileLoad(FunctionContext context);

  /// <summary>
  /// 用栈顶的值写入先前准备好的目标位置。
  /// </summary>
  int CompileStore(FunctionContext context);
}
