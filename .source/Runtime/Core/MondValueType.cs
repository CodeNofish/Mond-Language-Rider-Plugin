using System;

namespace Fishwork.Mond;

/// <summary>
/// Mond 脚本值的类型标签，虚拟机据此分派运算与比较逻辑。
/// 布尔值按真假拆成两个标签，便于用单一枚举值直接表示常量。
/// </summary>
public enum MondValueType {
  Undefined,
  Null,
  True,
  False,
  Object,
  Array,
  Number,
  String,
  Function
}

/// <summary>
/// 提供脚本类型到可读名称的转换，供异常提示和调试输出使用。
/// </summary>
public static class MondValueTypeExtensions {
  /// <summary>
  /// 返回类型在脚本中使用的名称；布尔真假统一显示为 bool。
  /// </summary>
  /// <returns>脚本侧类型名，如 number、object、function。</returns>
  public static string GetName(this MondValueType type) {
    switch (type) {
    case MondValueType.Undefined:
      return "undefined";

    case MondValueType.Null:
      return "null";

    // 真假两种标签在脚本提示中统一呈现为 bool
    case MondValueType.True:
    case MondValueType.False:
      return "bool";

    case MondValueType.Object:
      return "object";

    case MondValueType.Array:
      return "array";

    case MondValueType.Number:
      return "number";

    case MondValueType.String:
      return "string";

    case MondValueType.Function:
      return "function";

    default:
      throw new NotSupportedException();
    }
  }
}
