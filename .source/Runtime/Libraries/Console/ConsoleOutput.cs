using System;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Console;

/// <summary>
/// 提供 ConsoleOutput 模块的 print/println 函数，输出目标由 ConsoleOutputLibrary 注入，
/// 可替换为日志文件或 Unity 控制台，避免脚本直接耦合 System.Console。
/// </summary>
[MondModule("ConsoleOutput", true)]
internal partial class ConsoleOutput {
  private readonly ConsoleOutputLibrary _consoleOutput;

  /// <summary>
  /// 绑定到指定的输出库容器，容器中的 TextWriter 决定实际输出目标。
  /// </summary>
  /// <param name="consoleOutput">提供输出流的库容器，不能为空。</param>
  public ConsoleOutput(ConsoleOutputLibrary consoleOutput) {
    _consoleOutput = consoleOutput ?? throw new ArgumentNullException(nameof(consoleOutput));
  }

  /// <summary>
  /// Writes each argument to the console as a string.
  /// 中文说明：参数逐个转换为字符串并连续写入，参数之间不自动插入空格或分隔符。
  /// </summary>
  /// <param name="arguments">要输出的脚本值；Span 参数避免可变参数数组带来的分配。</param>
  [MondFunction]
  public void Print(params Span<MondValue> arguments) {
    foreach (var v in arguments) _consoleOutput.Out.Write((string)v);
  }

  /// <summary>
  /// Writes each argument to the console as a string, followed by a line break.
  /// 中文说明：与 Print 类似，但在所有参数写完后统一追加一次换行。
  /// </summary>
  /// <param name="arguments">要输出的脚本值。</param>
  [MondFunction]
  public void PrintLn(params Span<MondValue> arguments) {
    foreach (var v in arguments) _consoleOutput.Out.Write((string)v);

    _consoleOutput.Out.WriteLine();
  }
}
