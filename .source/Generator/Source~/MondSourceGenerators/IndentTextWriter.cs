using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 一个 <see cref="TextWriter"/>，负责维护缩进级别并在每行开头插入缩进字符串，用于生成格式清晰的 C# 源代码。
/// </summary>
internal class IndentTextWriter : TextWriter {
  /// <summary>
  /// 接收缩进后文本的底层写入器。
  /// </summary>
  private readonly TextWriter _writer;

  /// <summary>
  /// 每个缩进级别写入的字符串。
  /// </summary>
  private readonly string _indentStr;

  /// <summary>
  /// 是否等待在下一次写入字符时应用缩进。
  /// </summary>
  private bool _shouldIndent;

  /// <summary>
  /// 当前缩进级别数。
  /// </summary>
  public int Indent { get; set; }

  /// <summary>
  /// 创建写入器，委托给 <paramref name="writer"/> 并使用 <paramref name="indentStr"/> 进行缩进。
  /// </summary>
  public IndentTextWriter(TextWriter writer, string indentStr = "    ") {
    _writer = writer;
    _indentStr = indentStr;
    _shouldIndent = false;
  }

  /// <summary>
  /// 底层写入器的编码，固定为 Unicode。
  /// </summary>
  public override Encoding Encoding => Encoding.Unicode;

  /// <summary>
  /// 写入时使用的格式提供程序，固定为不变区域设置以保证生成源码的一致性。
  /// </summary>
  public override IFormatProvider FormatProvider => CultureInfo.InvariantCulture;

  /// <summary>
  /// 写入单个字符，写入前先应用待处理的缩进。
  /// </summary>
  public override void Write(char value) {
    if (_shouldIndent) {
      _shouldIndent = false; // 必须先清除 shouldIndent 标记
      WriteIndent();
    }

    _writer.Write(value);
  }

  /// <summary>
  /// 结束当前行，并将缩进延迟到下一次写入时应用。
  /// </summary>
  public override void WriteLine() {
    base.WriteLine();

    _shouldIndent = true; // 将缩进延迟到下一次 Write 时执行
  }

  /// <summary>
  /// 写入一行文本并换行。
  /// </summary>
  public override void WriteLine(string value) {
    Write(value);
    WriteLine();
  }

  /// <summary>
  /// 在新行写入左花括号并增加缩进级别。
  /// </summary>
  public void OpenBracket() {
    WriteLine("{");
    Indent++;
  }

  /// <summary>
  /// 减少缩进级别并在新行写入右花括号。
  /// </summary>
  public void CloseBracket() {
    Indent--;
    WriteLine("}");
  }

  /// <summary>
  /// 按当前缩进级别数写入相应次数的缩进字符串。
  /// </summary>
  private void WriteIndent() {
    for (var i = 0; i < Indent; i++)
      Write(_indentStr);
  }
}
