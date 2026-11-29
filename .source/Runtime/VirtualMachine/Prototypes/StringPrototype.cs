using System;
using System.Linq;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.VirtualMachine.Prototypes;

/// <summary>
/// 字符串类型暴露给脚本的原型成员：查找、截取、拼接、格式化与枚举。
/// Contains members available on every string.
/// </summary>
[MondPrototype("String")]
internal static partial class StringPrototype {
  internal static MondValue ValueReadOnly;
  public static MondValue Value => ValueReadOnly;

  // 继承 Value 原型，字符串因此也能调用 tostring、gettype 等通用方法。
  static StringPrototype() {
    ValueReadOnly = PrototypeObject.Build(ValuePrototype.Value);
  }

  private const string IndexOutOfBounds = "String.{0}: index out of bounds";

  /// <summary>
  /// 返回指定下标的单个字符组成的字符串，下标越界时抛运行时异常。
  /// Returns the character at the given index as a string.
  /// </summary>
  [MondFunction]
  public static string CharAt([MondInstance] MondValue instance, int index) {
    var instStr = (string)instance;

    if (index < 0 || index >= instStr.Length)
      throw new MondRuntimeException(IndexOutOfBounds, "charAt");

    return new string(instStr[index], 1);
  }

  /// <summary>
  /// 返回指定下标字符的 UTF-16 编码值。
  /// Returns the character code of the character at the given index.
  /// </summary>
  [MondFunction]
  public static int CharCodeAt([MondInstance] MondValue instance, int index) {
    var instStr = (string)instance;

    if (index < 0 || index >= instStr.Length)
      throw new MondRuntimeException(IndexOutOfBounds, "charCodeAt");

    return instStr[index];
  }

  /// <summary>
  /// 判断是否包含指定子串。
  /// Returns true when the string contains the given substring.
  /// </summary>
  [MondFunction]
  public static bool Contains([MondInstance] MondValue instance, string value) {
    return ((string)instance).Contains(value);
  }

  /// <summary>
  /// 判断字符串是否以指定子串结尾。
  /// Returns true when the string ends with the given substring.
  /// </summary>
  [MondFunction]
  public static bool EndsWith([MondInstance] MondValue instance, string value) {
    return ((string)instance).EndsWith(value);
  }

  /// <summary>
  /// 返回子串首次出现的位置，未找到返回 -1；使用序数比较，不受区域设置影响。
  /// Returns the index of the first occurrence of the substring, or -1 when there is none.
  /// </summary>
  [MondFunction]
  public static int IndexOf([MondInstance] MondValue instance, string value) {
    return ((string)instance).IndexOf(value, StringComparison.Ordinal);
  }

  /// <summary>
  /// 在指定位置插入子串并返回新字符串，原字符串不变；下标允许等于长度。
  /// Returns a new string with the given value inserted at the given index.
  /// </summary>
  [MondFunction]
  public static string Insert([MondInstance] MondValue instance, int index, string value) {
    var instStr = (string)instance;

    if (index < 0 || index > instStr.Length)
      throw new MondRuntimeException(IndexOutOfBounds, "insert");

    return instStr.Insert(index, value);
  }

  /// <summary>
  /// 返回子串最后一次出现的位置，未找到返回 -1。
  /// Returns the index of the last occurrence of the substring, or -1 when there is none.
  /// </summary>
  [MondFunction]
  public static int LastIndexOf([MondInstance] MondValue instance, string value) {
    return ((string)instance).LastIndexOf(value, StringComparison.Ordinal);
  }

  /// <summary>
  /// 把子串的所有出现替换为新内容并返回新字符串；空模式串直接返回原值以避免死循环。
  /// Returns a new string with every occurrence of one substring swapped for another.
  /// </summary>
  [MondFunction]
  public static string Replace([MondInstance] MondValue instance, string oldValue, string newValue) {
    // 空模式串在 .NET Replace 中会被视为匹配每个位置，这里保持原样返回。
    if (string.IsNullOrEmpty(oldValue))
      return instance;

    return ((string)instance).Replace(oldValue, newValue);
  }

  /// <summary>
  /// 按分隔符拆分字符串，返回由各段组成的 Mond 数组；保留空段。
  /// Splits the string on the given separator and returns the parts as an array.
  /// </summary>
  [MondFunction]
  public static MondValue Split([MondInstance] MondValue instance, string separator) {
    var values = ((string)instance).Split(new[] { separator }, StringSplitOptions.None);
    return MondValue.Array(values.Select(v => (MondValue)v));
  }

  /// <summary>
  /// 判断字符串是否以指定子串开头。
  /// Returns true when the string starts with the given substring.
  /// </summary>
  [MondFunction]
  public static bool StartsWith([MondInstance] MondValue instance, string value) {
    return ((string)instance).StartsWith(value);
  }

  /// <summary>
  /// 返回从起始下标到末尾的子串；下标越界时返回空串而不是抛错。
  /// Returns the part of the string starting at the given index, optionally limited to a length.
  /// </summary>
  [MondFunction]
  public static string Substring([MondInstance] MondValue instance, int startIndex) {
    var instStr = (string)instance;

    if (startIndex < 0 || startIndex >= instStr.Length)
      return "";

    return instStr.Substring(startIndex);
  }

  /// <summary>
  /// 返回指定范围内最多 length 个字符的子串；长度超过剩余字符数时自动截断。
  /// Returns the part of the string starting at the given index, optionally limited to a length.
  /// </summary>
  [MondFunction]
  public static string Substring([MondInstance] MondValue instance, int startIndex, int length) {
    var instStr = (string)instance;

    if (startIndex < 0 || startIndex >= instStr.Length)
      return "";

    // 截断到字符串末尾，避免 .NET Substring 对超长 length 抛异常。
    if (startIndex + length >= instStr.Length)
      length = Math.Max(instStr.Length - startIndex, 0);

    return instStr.Substring(startIndex, length);
  }

  /// <summary>
  /// 返回转为大写的副本，遵循当前区域设置。
  /// Returns the string converted to upper case.
  /// </summary>
  [MondFunction]
  public static string ToUpper([MondInstance] MondValue instance) {
    return ((string)instance).ToUpper();
  }

  /// <summary>
  /// 返回转为小写的副本，遵循当前区域设置。
  /// Returns the string converted to lower case.
  /// </summary>
  [MondFunction]
  public static string ToLower([MondInstance] MondValue instance) {
    return ((string)instance).ToLower();
  }

  /// <summary>
  /// 去掉首尾空白字符后返回新字符串。
  /// Returns the string with leading and trailing whitespace removed.
  /// </summary>
  [MondFunction]
  public static string Trim([MondInstance] MondValue instance) {
    return ((string)instance).Trim();
  }

  /// <summary>
  /// 转为 Unicode NFC 标准形式，使视觉相同的文本具有一致编码后再比较。
  /// Returns the string in Unicode normalization form C, so equivalent text compares equal.
  /// </summary>
  [MondFunction]
  public static string Normalize([MondInstance] MondValue instance) {
    return ((string)instance).Normalize();
  }

  /// <summary>
  /// 把模板字符串中的 {0}、{1} 等占位符依次替换为实参，用于拼接日志或提示文本。
  /// Treats the string as a template and fills its numbered placeholders with the arguments.
  /// </summary>
  [MondFunction]
  public static string Format([MondInstance] MondValue instance, params Span<MondValue> arguments) {
    var values = new object[arguments.Length];
    for (var i = 0; i < arguments.Length; i++) {
      var x = arguments[i];
      if (x.Type == MondValueType.Number) {
        var value = (double)x;
        // 整数值的 Mond 数字以 int 传入格式化器，避免输出 "1" 变成 "1.0"。
        if (value % 1.0 == 0.0)
          values[i] = (int)value;
        else
          values[i] = value;
      } else {
        values[i] = x.ToString();
      }
    }

    return string.Format(instance.ToString(), values);
  }

  /// <summary>
  /// 返回字符串长度，按 UTF-16 字符单元计数。
  /// Returns the number of characters in the string.
  /// </summary>
  [MondFunction]
  public static int Length([MondInstance] MondValue instance) {
    return ((string)instance).Length;
  }

  /// <summary>
  /// 返回逐字符枚举器；每个字符都会新建一个单字符字符串，长字符串遍历有一定分配开销。
  /// Returns an enumerator that yields each character of the string.
  /// </summary>
  [MondFunction]
  public static MondValue GetEnumerator([MondInstance] MondValue instance) {
    var enumerator = MondValue.Object();
    var str = (string)instance;
    var i = 0;

    enumerator["current"] = MondValue.Undefined;
    enumerator["moveNext"] = MondValue.Function((_, args) => {
      if (i >= str.Length)
        return false;

      enumerator["current"] = new string(str[i++], 1);
      return true;
    });

    enumerator["dispose"] = new MondFunction((_, args) => MondValue.Undefined);

    return enumerator;
  }
}
