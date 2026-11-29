using System;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 枚举 <c>MondValue</c> 可能具有的运行时类型标记，与 Mond 运行时保持一致。
/// </summary>
internal enum MondValueType {
  /// <summary>
  /// 尚未赋值。
  /// </summary>
  Undefined,

  /// <summary>
  /// 空值。
  /// </summary>
  Null,

  /// <summary>
  /// 布尔真值。
  /// </summary>
  True,

  /// <summary>
  /// 布尔假值。
  /// </summary>
  False,

  /// <summary>
  /// 对象值。
  /// </summary>
  Object,

  /// <summary>
  /// 数组值。
  /// </summary>
  Array,

  /// <summary>
  /// 数值。
  /// </summary>
  Number,

  /// <summary>
  /// 字符串值。
  /// </summary>
  String,

  /// <summary>
  /// 函数值。
  /// </summary>
  Function
}

/// <summary>
/// 提供用于签名和重载检查的 Mond 侧类型名称。
/// </summary>
internal static class MondValueTypeExtensions {
  /// <summary>
  /// 返回类型标记对应的 Mond 名称，例如 <c>bool</c>、<c>number</c> 或 <c>function</c>。
  /// </summary>
  public static string GetName(this MondValueType type) {
    switch (type) {
    case MondValueType.Undefined:
      return "undefined";

    case MondValueType.Null:
      return "null";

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
