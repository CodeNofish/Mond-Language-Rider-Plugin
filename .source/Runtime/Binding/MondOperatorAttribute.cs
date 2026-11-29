using System;
using Fishwork.Mond.Compiler;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 标记绑定类型中用于重载脚本运算符的静态方法，例如为自定义游戏数值类型提供加法或比较语义。
/// 构造时会校验运算符名：必须是词法器认可的符号，且不能覆盖内置运算符。
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class MondOperatorAttribute : Attribute {
  /// <summary>
  /// 重载的运算符符号，由构造时的校验保证为合法的自定义运算符。
  /// </summary>
  public string Operator { get; private set; }

  /// <summary>
  /// 配置要重载的运算符，并在绑定注册前完成合法性校验。
  /// </summary>
  /// <param name="operator">脚本中的运算符符号，如 "+"、"=="。</param>
  /// <exception cref="ArgumentException">符号无效或试图覆盖内置运算符时抛出。</exception>
  public MondOperatorAttribute(string @operator) {
    // 必须是词法器可识别的运算符，否则脚本中无法解析该符号
    if (!Lexer.IsOperatorToken(@operator))
      throw new ArgumentException($"`{@operator}` is not a valid operator name");

    // 禁止覆盖内置运算符，避免改变脚本语言的基础语义
    if (Lexer.OperatorExists(@operator))
      throw new ArgumentException(CompilerError.CantOverrideBuiltInOperator, @operator);

    Operator = @operator;
  }
}
