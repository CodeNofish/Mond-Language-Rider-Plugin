using JetBrains.Annotations;
using Fishwork.Mond.Compiler;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond;

/// <summary>
/// 编译期异常，携带脚本文件名与行列号，便于在游戏运行时把报错定位到具体脚本文本。
/// 支持由文件位置、词法记号或语法表达式直接构造，消息统一带上位置前缀。
/// </summary>
public class MondCompilerException : MondException {
  /// <summary>
  /// 以明确的文件位置构造编译错误。
  /// </summary>
  /// <param name="fileName">出错脚本文件名，可为空。</param>
  /// <param name="line">出错行号。</param>
  /// <param name="column">出错列号。</param>
  /// <param name="format">错误消息格式串。</param>
  /// <param name="args">格式串参数。</param>
  [StringFormatMethod("format")]
  internal MondCompilerException(string fileName, int line, int column, string format, params object[] args)
    : base($"{fileName ?? "null"}(line {line}:{column}): {string.Format(format, args)}") { }

  /// <summary>
  /// 直接由出错的记号构造异常，位置信息取自该记号。
  /// </summary>
  /// <param name="token">触发错误的词法记号。</param>
  /// <param name="format">错误消息格式串。</param>
  /// <param name="args">格式串参数。</param>
  [StringFormatMethod("format")]
  internal MondCompilerException(Token token, string format, params object[] args)
    : this(token.FileName, token.Line, token.Column, format, args) { }

  /// <summary>
  /// 直接由出错的语法表达式构造异常，位置信息取自表达式关联的首个记号。
  /// </summary>
  /// <param name="expression">触发错误的表达式。</param>
  /// <param name="format">错误消息格式串。</param>
  /// <param name="args">格式串参数。</param>
  [StringFormatMethod("format")]
  internal MondCompilerException(Expression expression, string format, params object[] args)
    : this(expression.Token.FileName, expression.Token.Line, expression.Token.Column, format, args) { }
}
