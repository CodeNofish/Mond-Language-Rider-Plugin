using System.Globalization;
using System.Text;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Json;

/// <summary>
/// 提供 Mond 值与 JSON 文本之间的双向转换；本声明包含序列化实现，
/// 反序列化实现位于同类型的另一个 partial 文件中，供脚本保存配置与交换数据。
/// </summary>
/// <summary>
/// Converts values to and from JSON text.
/// </summary>
[MondModule("Json")]
internal static partial class JsonModule {
  private const string SerializePrefix = "Json.serialize: ";
  private const string CantSerializePrefix = SerializePrefix + "can't serialize ";

  /// <summary>
  /// 把 Mond 值转换为 JSON 文本，供脚本持久化数据或组装网络响应。
  /// </summary>
  /// <param name="value">要序列化的值，仅支持 JSON 可表达的类型。</param>
  /// <returns>紧凑格式的 JSON 字符串。</returns>
  /// <summary>
  /// Converts the value to JSON text.
  /// </summary>
  [MondFunction]
  public static string Serialize(MondValue value) {
    var sb = new StringBuilder();

    SerializeImpl(value, sb, 0);

    return sb.ToString();
  }

  /// <summary>
  /// 按值类型递归写入 JSON 片段，所有输出都追加到同一个 StringBuilder 以减少分配。
  /// </summary>
  /// <param name="value">当前待序列化的值。</param>
  /// <param name="sb">共享的输出缓冲区。</param>
  /// <param name="depth">当前嵌套层数，用于防御过深结构。</param>
  private static void SerializeImpl(MondValue value, StringBuilder sb, int depth) {
    // 限制递归深度，避免循环引用或异常深的结构导致栈溢出。
    if (depth >= 32)
      throw new MondRuntimeException(SerializePrefix + "maximum depth exceeded");

    var first = true;

    switch (value.Type) {
    case MondValueType.True:
      sb.Append("true");
      break;

    case MondValueType.False:
      sb.Append("false");
      break;

    case MondValueType.Null:
    case MondValueType.Undefined:
      sb.Append("null");
      break;

    case MondValueType.Number:
      // JSON 没有 NaN/Infinity 表示，遇到时明确报错而不是输出非法文本。
      var number = (double)value;

      if (double.IsNaN(number))
        throw new MondRuntimeException(CantSerializePrefix + "NaN");

      if (double.IsInfinity(number))
        throw new MondRuntimeException(CantSerializePrefix + "Infinity");

      sb.Append(number.ToString(CultureInfo.InvariantCulture));
      break;

    case MondValueType.String:
      SerializeString(value, sb);
      break;

    case MondValueType.Object:
      sb.Append('{');

      foreach (var kvp in value.AsDictionary) {
        // undefined 是脚本特有概念，序列化时跳过对应键以免产出无意义的数据。
        if (kvp.Value == MondValue.Undefined)
          continue;

        if (first)
          first = false;
        else
          sb.Append(',');

        SerializeImpl(kvp.Key, sb, depth + 1);

        sb.Append(':');

        SerializeImpl(kvp.Value, sb, depth + 1);
      }

      sb.Append('}');
      break;

    case MondValueType.Array:
      sb.Append('[');

      foreach (var v in value.AsList) {
        if (first)
          first = false;
        else
          sb.Append(',');

        SerializeImpl(v, sb, depth + 1);
      }

      sb.Append(']');
      break;

    default:
      throw new MondRuntimeException(CantSerializePrefix + "{0}s", value.Type.GetName());
    }
  }

  /// <summary>
  /// 按 JSON 规范转义字符串中的引号、反斜杠和控制字符，并追加到输出缓冲区。
  /// </summary>
  /// <param name="value">待转义的脚本字符串。</param>
  /// <param name="sb">共享的输出缓冲区。</param>
  private static void SerializeString(string value, StringBuilder sb) {
    sb.Append('"');

    foreach (var c in value)
      switch (c) {
      case '\\':
        sb.Append("\\\\");
        break;

      case '\"':
        sb.Append("\\\"");
        break;

      case '\b':
        sb.Append("\\b");
        break;

      case '\f':
        sb.Append("\\f");
        break;

      case '\n':
        sb.Append("\\n");
        break;

      case '\r':
        sb.Append("\\r");
        break;

      case '\t':
        sb.Append("\\t");
        break;

      default:
        sb.Append(c);
        break;
      }

    sb.Append('"');
  }
}
