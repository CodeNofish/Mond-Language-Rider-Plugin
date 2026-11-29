using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 把 Mond 值的运算符行为桥接为可从脚本调用的绑定函数，使自定义值类型的加法、比较、
/// 位运算和成员访问等语义与脚本语法保持一致。
/// </summary>
[MondModule("Operators", true)]
internal static partial class OperatorModule {
  /// <summary>
  /// 实现脚本的成员访问运算，把 y 作为键从 x 中读取对应成员。
  /// </summary>
  [MondFunction("op_Dot")]
  public static MondValue Dot(MondValue x, MondValue y) {
    return x[y];
  }

  /// <summary>
  /// 实现脚本的加法运算，具体语义由操作数的 Mond 值类型决定。
  /// </summary>
  [MondFunction("op_Plus")]
  public static MondValue Add(MondValue x, MondValue y) {
    return x + y;
  }

  /// <summary>
  /// 实现脚本的减法运算，委托给 MondValue 的减法运算符。
  /// </summary>
  [MondFunction("op_Minus")]
  public static MondValue Subtract(MondValue x, MondValue y) {
    return x - y;
  }

  /// <summary>
  /// 实现脚本的一元负号运算，返回 x 的相反值。
  /// </summary>
  [MondFunction("op_Minus")]
  public static MondValue Neg(MondValue x) {
    return -x;
  }

  /// <summary>
  /// 实现脚本的乘法运算，委托给 MondValue 的乘法运算符。
  /// </summary>
  [MondFunction("op_Asterisk")]
  public static MondValue Multiply(MondValue x, MondValue y) {
    return x * y;
  }

  /// <summary>
  /// 实现脚本的除法运算，除数为零时的行为由 MondValue 运算符决定。
  /// </summary>
  [MondFunction("op_Slash")]
  public static MondValue Divide(MondValue x, MondValue y) {
    return x / y;
  }

  /// <summary>
  /// 实现脚本的取模运算，返回 x 除以 y 的余数。
  /// </summary>
  [MondFunction("op_Percent")]
  public static MondValue Modulo(MondValue x, MondValue y) {
    return x % y;
  }

  /// <summary>
  /// 实现脚本的幂运算，使用 MondValue.Pow 以支持幂运算符语义。
  /// </summary>
  [MondFunction("op_AsteriskAsterisk")]
  public static MondValue Exponent(MondValue x, MondValue y) {
    return x.Pow(y);
  }

  /// <summary>
  /// 实现脚本的按位与运算，常用于标志位判断。
  /// </summary>
  [MondFunction("op_Ampersand")]
  public static MondValue BitAnd(MondValue x, MondValue y) {
    return x & y;
  }

  /// <summary>
  /// 实现脚本的按位或运算，常用于组合标志位。
  /// </summary>
  [MondFunction("op_Pipe")]
  public static MondValue BitOr(MondValue x, MondValue y) {
    return x | y;
  }

  /// <summary>
  /// 实现脚本的按位异或运算。
  /// </summary>
  [MondFunction("op_Caret")]
  public static MondValue BitXor(MondValue x, MondValue y) {
    return x ^ y;
  }

  /// <summary>
  /// 实现脚本的按位取反运算，返回 x 的逐位反码。
  /// </summary>
  [MondFunction("op_Tilde")]
  public static MondValue BitNot(MondValue x) {
    return ~x;
  }

  /// <summary>
  /// 实现脚本的左移运算，移位量使用 MondValue.LShift 的规则处理。
  /// </summary>
  [MondFunction("op_LeftAngleLeftAngle")]
  public static MondValue BitLeftShift(MondValue x, MondValue y) {
    return x.LShift(y);
  }

  /// <summary>
  /// 实现脚本的右移运算，移位量使用 MondValue.RShift 的规则处理。
  /// </summary>
  [MondFunction("op_RightAngleRightAngle")]
  public static MondValue BitRightShift(MondValue x, MondValue y) {
    return x.RShift(y);
  }

  /// <summary>
  /// 实现脚本的自增运算，返回 x 加一后的值。
  /// </summary>
  [MondFunction("op_PlusPlus")]
  public static MondValue Increment(MondValue x) {
    return ++x;
  }

  /// <summary>
  /// 实现脚本的自减运算，返回 x 减一后的值。
  /// </summary>
  [MondFunction("op_MinusMinus")]
  public static MondValue Decrement(MondValue x) {
    return --x;
  }

  /// <summary>
  /// 实现脚本的相等比较，遵循 MondValue 的值相等规则。
  /// </summary>
  [MondFunction("op_EqualsEquals")]
  public static MondValue EqualTo(MondValue x, MondValue y) {
    return x == y;
  }

  /// <summary>
  /// 实现脚本的不相等比较。
  /// </summary>
  [MondFunction("op_BangEquals")]
  public static MondValue NotEqualTo(MondValue x, MondValue y) {
    return x != y;
  }

  /// <summary>
  /// 实现脚本的大于比较。
  /// </summary>
  [MondFunction("op_RightAngle")]
  public static MondValue GreaterThan(MondValue x, MondValue y) {
    return x > y;
  }

  /// <summary>
  /// 实现脚本的大于等于比较。
  /// </summary>
  [MondFunction("op_RightAngleEquals")]
  public static MondValue GreaterThanOrEqual(MondValue x, MondValue y) {
    return x >= y;
  }

  /// <summary>
  /// 实现脚本的小于比较。
  /// </summary>
  [MondFunction("op_LeftAngle")]
  public static MondValue LessThan(MondValue x, MondValue y) {
    return x < y;
  }

  /// <summary>
  /// 实现脚本的小于等于比较。
  /// </summary>
  [MondFunction("op_LeftAngleEquals")]
  public static MondValue LessThanOrEqual(MondValue x, MondValue y) {
    return x <= y;
  }

  /// <summary>
  /// 实现脚本的逻辑非运算，按 MondValue 的真值规则取反。
  /// </summary>
  [MondFunction("op_Bang")]
  public static MondValue Not(MondValue x) {
    return !x;
  }

  /// <summary>
  /// 实现脚本的逻辑与运算，返回 MondValue 层面的复合结果。
  /// </summary>
  /// <remarks>桥接函数会同时收到两侧操作数，短路行为仍由脚本编译器负责。</remarks>
  [MondFunction("op_AmpersandAmpersand")]
  public static MondValue ConditionalAnd(MondValue x, MondValue y) {
    return x && y;
  }

  /// <summary>
  /// 实现脚本的逻辑或运算，返回 MondValue 层面的复合结果。
  /// </summary>
  /// <remarks>桥接函数会同时收到两侧操作数，短路行为仍由脚本编译器负责。</remarks>
  [MondFunction("op_PipePipe")]
  public static MondValue ConditionalOr(MondValue x, MondValue y) {
    return x || y;
  }
}
