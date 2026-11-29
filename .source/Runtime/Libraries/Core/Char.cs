using System;
using System.Globalization;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 面向 Mond 脚本的字符检查与转换工具库，按索引读取字符串中的 UTF-16 码元或码点，
/// 提供 Unicode 分类、大小写判断和编码互转，供脚本进行文本解析与输入校验。
/// </summary>
/// <summary>
/// Inspects and converts individual characters of a string.
/// </summary>
[MondModule("Char")]
internal static partial class CharModule {
  /// <summary>
  /// 返回字符串指定位置字符的 UTF-16 编码值，便于脚本逐字符解析文本。
  /// </summary>
  /// <param name="s">待读取的字符串。</param>
  /// <param name="index">字符索引，默认为首个字符。</param>
  /// <summary>
  /// Returns the character code of the character at the given index.
  /// </summary>
  [MondFunction]
  public static short ToNumber(string s, int index = 0) {
    // 脚本传入的索引可能越界，先转为 .NET 标准参数异常再交给宿主处理。
    if (index < 0 || index >= s.Length)
      throw new ArgumentOutOfRangeException(nameof(index));

    return (short)s[index];
  }

  /// <summary>
  /// Returns the single character string for the given character code.
  /// </summary>
  [MondFunction]
  public static string FromNumber(short num) {
    return "" + (char)num;
  }

  /// <summary>
  /// 把 Unicode 码点转换为字符串，超出基本平面时会生成代理项对。
  /// </summary>
  /// <param name="utf32">有效的 Unicode 码点值。</param>
  /// <remarks>码点超出 Unicode 范围时由 .NET 抛出异常。</remarks>
  /// <summary>
  /// Returns the string for a Unicode code point, which may be a surrogate pair.
  /// </summary>
  [MondFunction]
  public static string ConvertFromUtf32(int utf32) {
    return char.ConvertFromUtf32(utf32);
  }

  /// <summary>
  /// 读取指定位置的 Unicode 码点，自动合并高、低代理项，用于正确处理补充字符。
  /// </summary>
  /// <param name="index">码元索引；若该处是高位代理项，会连同下一个码元一起解析。</param>
  /// <summary>
  /// Returns the Unicode code point at the given index, combining surrogate pairs.
  /// </summary>
  [MondFunction]
  public static int ConvertToUtf32(string s, int index = 0) {
    return char.ConvertToUtf32(s, index);
  }

  /// <summary>
  /// 返回字符表示的数值（如全角数字），无数值含义时返回 -1。
  /// </summary>
  /// <summary>
  /// Returns the numeric value the character represents, or -1 when it has none.
  /// </summary>
  [MondFunction]
  public static double GetNumericValue(string s, int index = 0) {
    return char.GetNumericValue(s, index);
  }

  /// <summary>
  /// 返回字符所属 Unicode 分类的名称，供脚本做细粒度文本校验。
  /// </summary>
  /// <summary>
  /// Returns the name of the Unicode category the character belongs to.
  /// </summary>
  [MondFunction]
  public static string GetUnicodeCategory(string s, int index = 0) {
    return CharUnicodeInfo.GetUnicodeCategory(s, index).ToString();
  }

  /// <summary>
  /// Returns true when the character is a control character.
  /// </summary>
  [MondFunction]
  public static bool IsControl(string s, int index = 0) {
    return char.IsControl(s, index);
  }

  /// <summary>
  /// Returns true when the character is a decimal digit.
  /// </summary>
  [MondFunction]
  public static bool IsDigit(string s, int index = 0) {
    return char.IsDigit(s, index);
  }

  /// <summary>
  /// Returns true when the character is the first half of a surrogate pair.
  /// </summary>
  [MondFunction]
  public static bool IsHighSurrogate(string s, int index = 0) {
    return char.IsHighSurrogate(s, index);
  }

  /// <summary>
  /// Returns true when the character is a letter.
  /// </summary>
  [MondFunction]
  public static bool IsLetter(string s, int index = 0) {
    return char.IsLetter(s, index);
  }

  /// <summary>
  /// Returns true when the character is a letter or a decimal digit.
  /// </summary>
  [MondFunction]
  public static bool IsLetterOrDigit(string s, int index = 0) {
    return char.IsLetterOrDigit(s, index);
  }

  /// <summary>
  /// Returns true when the character is a lower case letter.
  /// </summary>
  [MondFunction]
  public static bool IsLower(string s, int index = 0) {
    return char.IsLower(s, index);
  }

  /// <summary>
  /// Returns true when the character is the second half of a surrogate pair.
  /// </summary>
  [MondFunction]
  public static bool IsLowSurrogate(string s, int index = 0) {
    return char.IsLowSurrogate(s, index);
  }

  /// <summary>
  /// Returns true when the character is any kind of number, including fractions and subscripts.
  /// </summary>
  [MondFunction]
  public static bool IsNumber(string s, int index = 0) {
    return char.IsNumber(s, index);
  }

  /// <summary>
  /// Returns true when the character is punctuation.
  /// </summary>
  [MondFunction]
  public static bool IsPunctuation(string s, int index = 0) {
    return char.IsPunctuation(s, index);
  }

  /// <summary>
  /// Returns true when the character is a space, line, or paragraph separator.
  /// </summary>
  [MondFunction]
  public static bool IsSeparator(string s, int index = 0) {
    return char.IsSeparator(s, index);
  }

  /// <summary>
  /// Returns true when the character is either half of a surrogate pair.
  /// </summary>
  [MondFunction]
  public static bool IsSurrogate(string s, int index = 0) {
    return char.IsSurrogate(s, index);
  }

  /// <summary>
  /// Returns true when the character and the one after it form a surrogate pair.
  /// </summary>
  [MondFunction]
  public static bool IsSurrogatePair(string s, int index = 0) {
    return char.IsSurrogatePair(s, index);
  }

  /// <summary>
  /// Returns true when the character is a symbol, such as a currency or math sign.
  /// </summary>
  [MondFunction]
  public static bool IsSymbol(string s, int index = 0) {
    return char.IsSymbol(s, index);
  }

  /// <summary>
  /// Returns true when the character is an upper case letter.
  /// </summary>
  [MondFunction]
  public static bool IsUpper(string s, int index = 0) {
    return char.IsUpper(s, index);
  }

  /// <summary>
  /// Returns true when the character is whitespace.
  /// </summary>
  [MondFunction]
  public static bool IsWhiteSpace(string s, int index = 0) {
    return char.IsWhiteSpace(s, index);
  }
}
