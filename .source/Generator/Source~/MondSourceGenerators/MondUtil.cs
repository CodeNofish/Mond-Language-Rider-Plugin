using System.Collections.Generic;
using System.Linq;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 把 Mond 运算符标记转换为生成代码使用的合法 C# 标识符的辅助方法。
/// </summary>
internal static class MondUtil {
  /// <summary>
  /// 把每个运算符字符映射到生成标识符中可读的名称片段。
  /// </summary>
  private static readonly Dictionary<char, string> OperatorChars = new() {
    { '.', "Dot" },
    { '=', "Equals" },
    { '+', "Plus" },
    { '-', "Minus" },
    { '*', "Asterisk" },
    { '/', "Slash" },
    { '%', "Percent" },
    { '&', "Ampersand" },
    { '|', "Pipe" },
    { '^', "Caret" },
    { '~', "Tilde" },
    { '<', "LeftAngle" },
    { '>', "RightAngle" },
    { '!', "Bang" },
    { '?', "Question" },
    { '@', "At" },
    { '#', "Hash" },
    { '$', "Dollar" },
    { '\\', "Backslash" }
  };

  /// <summary>
  /// 把 <c>==</c> 之类的运算符标记转换为 <c>op_EqualsEquals</c> 之类的标识符。
  /// </summary>
  public static string GetOperatorIdentifier(string operatorToken) {
    var names = operatorToken.ToCharArray().Select(c => OperatorChars[c]);
    return $"op_{string.Join("", names)}";
  }
}
