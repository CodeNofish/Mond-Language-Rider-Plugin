using System.Globalization;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 为 Mond 脚本提供字符串到数值的转换入口，分别处理十进制浮点数、整数和十六进制整数；
/// 转换失败时返回 undefined 而不是抛异常，便于脚本自行判断输入是否合法。
/// </summary>
[MondModule("Parse", true)]
internal static partial class ParseModule {
  /// <summary>
  /// 按十进制浮点数解析字符串，用于脚本读取配置或用户输入的数值。
  /// </summary>
  /// <returns>解析成功返回对应数值，失败返回 undefined，便于脚本自行判空。</returns>
  /// <summary>
  /// Parses the string as a decimal number, returning undefined when it is not one.
  /// </summary>
  [MondFunction]
  public static MondValue ParseFloat(string str) {
    // 固定使用 InvariantCulture，避免运行环境区域设置改变脚本中的数值格式。
    return double.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out var result)
      ? result
      : MondValue.Undefined;
  }

  /// <summary>
  /// 按十进制整数解析字符串，用于脚本读取计数、索引等整数配置。
  /// </summary>
  /// <returns>解析成功返回对应数值，失败返回 undefined。</returns>
  /// <summary>
  /// Parses the string as a whole number, returning undefined when it is not one.
  /// </summary>
  [MondFunction]
  public static MondValue ParseInt(string str) {
    return long.TryParse(str, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result)
      ? result
      : MondValue.Undefined;
  }

  /// <summary>
  /// 按十六进制整数解析字符串，字符串本身不应包含 0x 前缀。
  /// </summary>
  /// <returns>解析成功返回对应数值，失败返回 undefined。</returns>
  /// <summary>
  /// Parses the string as a hexadecimal number, returning undefined when it is not one.
  /// </summary>
  [MondFunction]
  public static MondValue ParseHex(string str) {
    return long.TryParse(str, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var result)
      ? result
      : MondValue.Undefined;
  }
}
