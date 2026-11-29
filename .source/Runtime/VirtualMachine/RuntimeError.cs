namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// 虚拟机运行时错误消息的集中定义；{0}、{1}、{2} 占位符由 MondRuntimeException 在抛出时填入类型名、方法名等上下文。
/// 以常量而非字面量分散书写，便于统一维护面向脚本作者的报错文案。
/// </summary>
internal static class RuntimeError {
  // 运算符重载失败
  public const string CantUseOperatorOnTypes = "Cannot use {0} operator on {1} and {2}";
  public const string CantUseOperatorOnType = "Cannot use {0} operator on {1}";

  // 下标与索引越界
  public const string IndexOutOfBounds = "Index out of bounds";

  // 显式类型转换失败
  public const string FailedCastToNumber = "Cannot cast {0} to number, __number must be implemented";

  // 字段写入与原型链错误
  public const string CantCreateField = "Fields cannot be created on type {0}";

  public const string ObjectIsLocked = "Object is locked and cannot be modified";
  public const string ProxyObjectCannotSetPrototype = "Cannot set a prototype for proxy objects";

  public const string CircularPrototype = "Circular prototype definition";

  // 调用非函数值
  public const string ValueNotCallable = "Value of type {0} is not callable";
  public const string FieldNotCallable = "Field '{0}' is not callable";

  // 元方法返回了错误类型
  public const string NumberCastWrongType = "__number must return a number";
  public const string StringCastWrongType = "__string must return a string";
  public const string BoolCastWrongType = "__bool must return a bool";
  public const string HashWrongType = "__hash must return a number";

  // 切片操作错误
  public const string SliceWrongType = "Slicing cannot be done on type {0}";
  public const string SliceMissingMethod = "Cannot use slice operator on object, __slice must be implemented";
  public const string SliceStartBounds = "Slice start index out of bounds";
  public const string SliceEndBounds = "Slice end index out of bounds";
  public const string SliceStepZero = "Slice step value must be non-zero";
  public const string SliceInvalid = "Slice range is invalid";

  // 虚拟机栈状态异常，通常由解释器内部错误引起
  public const string StackOverflow = "Stack overflow";
  public const string StackEmpty = "Stack is empty (runtime bug)";

  // 指令分发或闭包类型未被处理，属于解释器实现缺陷
  public const string UnhandledOpcode = "Unhandled opcode (runtime bug)";
  public const string UnhandledClosureType = "Unhandled closure type (runtime bug)";
}
