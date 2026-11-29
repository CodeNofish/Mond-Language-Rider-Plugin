using Fishwork.Mond.Binding;

namespace Fishwork.Mond.VirtualMachine.Prototypes;

/// <summary>
/// 数值类型暴露给脚本的原型成员，构建在通用 Value 原型之上。
/// Contains members available on every number.
/// </summary>
[MondPrototype("Number")]
internal static partial class NumberPrototype {
  internal static MondValue ValueReadOnly;
  public static MondValue Value => ValueReadOnly;

  // 继承 Value 原型，使数值也能调用 tostring、gettype 等通用方法。
  static NumberPrototype() {
    ValueReadOnly = PrototypeObject.Build(ValuePrototype.Value);
  }

  /// <summary>
  /// 判断数值是否为非法运算结果（如 0 / 0），NaN 之间不相等，必须用它检测。
  /// Returns true when the number is the result of an undefined operation, such as 0 / 0.
  /// </summary>
  [MondFunction]
  public static MondValue IsNaN([MondInstance] MondValue instance) {
    return double.IsNaN(instance);
  }
}
