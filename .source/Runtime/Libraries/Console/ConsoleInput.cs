using System;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Console;

/// <summary>
/// 提供 ConsoleInput 模块的 readLn 函数，输入源由 ConsoleInputLibrary 注入，
/// 可替换为内存流或宿主提供的输入，便于脚本测试与重定向。
/// </summary>
[MondModule("ConsoleInput", true)]
internal partial class ConsoleInput {
  private readonly ConsoleInputLibrary _consoleInput;

  /// <summary>
  /// 绑定到指定的输入库容器，容器中的 TextReader 决定实际输入来源。
  /// </summary>
  /// <param name="consoleInput">提供输入流的库容器，不能为空。</param>
  public ConsoleInput(ConsoleInputLibrary consoleInput) {
    _consoleInput = consoleInput ?? throw new ArgumentNullException(nameof(consoleInput));
  }

  /// <summary>
  /// Reads a line of text from the console, or null at the end of the input.
  /// 中文说明：输入结束时返回 null，脚本应显式判断，不要直接把返回值当作有效字符串使用。
  /// </summary>
  /// <returns>读取的一行文本；输入流结束时为 null。</returns>
  [MondFunction]
  public string ReadLn() {
    return _consoleInput.In.ReadLine();
  }
}
