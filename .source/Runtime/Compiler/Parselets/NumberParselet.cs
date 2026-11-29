using System;
using System.Globalization;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler.Parselets;

/// <summary>
/// 词法器标记的数字字面量格式，决定 <see cref="NumberParselet"/> 采用哪条转换路径。
/// </summary>
internal enum NumberFormat {
  Decimal,
  Hexadecimal,
  Binary
}

/// <summary>
/// 解析数字字面量，支持十进制、十六进制与二进制三种写法。
/// 非十进制字面量按 32 位整数解析后存入双精度常量；失败时报告带格式名的编译错误，避免把非法文本带入运行时。
/// </summary>
internal class NumberParselet : IPrefixParselet {
  /// <summary>
  /// 根据标记中记录的格式把文本转换为数值，并生成数字常量表达式。
  /// </summary>
  /// <param name="parser">当前解析器，本方法无需使用。</param>
  /// <param name="token">数字字面量标记，<see cref="Token.Tag"/> 保存格式枚举。</param>
  /// <returns>数值常量表达式。</returns>
  public Expression Parse(Parser parser, Token token) {
    var format = (NumberFormat)token.Tag;

    bool success;
    double value;
    int intValue;

    // 格式由词法器写入 Token.Tag，这里只负责分派转换。
    switch (format) {
    // 十六进制最多 8 位，结果限定在 32 位整数范围内。
    case NumberFormat.Hexadecimal:
      success = TryHexToInt32(token.Contents, out intValue);
      value = intValue;
      break;

    // 二进制最多 32 位，同样限定在 int 范围内。
    case NumberFormat.Binary:
      success = TryBinToInt32(token.Contents, out intValue);
      value = intValue;
      break;

    // 十进制使用固定区域性和显式样式，避免脚本行为受系统区域设置影响。
    case NumberFormat.Decimal:
      success = double.TryParse(token.Contents, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out value);
      break;

    // 新增数字格式时必须在此补齐转换分支。
    default:
      throw new NotSupportedException("Unimplemented number format: " + format.GetName());
    }

    if (!success)
      throw new MondCompilerException(token, CompilerError.InvalidNumber, format.GetName(), token.Contents);

    return new NumberExpression(token, value);
  }

  /// <summary>
  /// 手工将十六进制文本解析为 32 位整数，避免额外分配转换中间对象。
  /// </summary>
  /// <param name="number">不含前缀的十六进制数字文本。</param>
  /// <param name="result">解析成功时返回对应整数，失败时为零。</param>
  /// <returns>文本合法且在 32 位范围内时返回 <see langword="true"/>。</returns>
  private static bool TryHexToInt32(string number, out int result) {
    result = 0;

    if (string.IsNullOrEmpty(number) || number.Length > 8) // max 8 chars per number
      return false;

    // 逐位左移并拼入半字节，空串或超过 8 位已在入口处拒绝。
    foreach (var c in number) {
      result <<= 4; // 4 bits per digit

      int add;
      if (c >= '0' && c <= '9')
        add = c - '0';
      else if (c >= 'A' && c <= 'F')
        add = 10 + (c - 'A');
      else if (c >= 'a' && c <= 'f')
        add = 10 + (c - 'a');
      else
        return false;

      result |= add;
    }

    return true;
  }

  /// <summary>
  /// 手工将二进制文本解析为 32 位整数，保持与十六进制路径一致的低分配开销。
  /// </summary>
  /// <param name="number">只含 0 和 1 的文本。</param>
  /// <param name="result">解析成功时返回对应整数，失败时为零。</param>
  /// <returns>文本合法且不超过 32 位时返回 <see langword="true"/>。</returns>
  private static bool TryBinToInt32(string number, out int result) {
    result = 0;

    if (string.IsNullOrEmpty(number) || number.Length > 32) // max 32 chars per number
      return false;

    // 逐位左移并拼入 0/1，长度上限保证不溢出 int。
    foreach (var c in number) {
      result <<= 1; // 1 bit per digit

      int add;
      if (c >= '0' && c <= '1')
        add = c - '0';
      else
        return false;

      result |= add;
    }

    return true;
  }
}

/// <summary>
/// 为 <see cref="NumberFormat"/> 提供统一的错误展示名称。
/// </summary>
internal static class NumberFormatExtensions {
  /// <summary>
  /// 把枚举名转为小写形式，直接用于编译器错误提示。
  /// </summary>
  /// <param name="format">需要展示的数字格式。</param>
  /// <returns>小写的格式名称。</returns>
  public static string GetName(this NumberFormat format) {
    return format.ToString().ToLower();
  }
}
