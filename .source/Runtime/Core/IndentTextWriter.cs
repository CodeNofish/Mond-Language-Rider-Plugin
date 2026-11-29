using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Fishwork.Mond;

/// <summary>
/// 为底层 TextWriter 自动添加行首缩进的装饰器，主要用于把脚本值或对象结构序列化成层级清晰的文本。
/// 缩进延迟到下一次实际写入时才输出，因此空行不会产生多余的空白字符。
/// </summary>
internal class IndentTextWriter : TextWriter {
  private readonly TextWriter _writer;
  private readonly string _indentStr;
  private bool _shouldIndent;

  /// <summary>
  /// 当前缩进层级，一级对应一次 indentStr；序列化嵌套结构时进入/退出层级前后调整。
  /// </summary>
  public int Indent { get; set; }

  /// <summary>
  /// 创建包装写入器；格式化信息固定为不变文化，避免不同区域设置影响脚本数值输出。
  /// </summary>
  /// <param name="writer">实际承接文本输出的写入器。</param>
  /// <param name="indentStr">一个缩进层级使用的字符串，默认两个空格。</param>
  public IndentTextWriter(TextWriter writer, string indentStr = "  ") {
    _writer = writer;
    _indentStr = indentStr;
    _shouldIndent = false;
  }

  public override Encoding Encoding => Encoding.Unicode;

  public override IFormatProvider FormatProvider => CultureInfo.InvariantCulture;

  /// <summary>
  /// 写入单个字符；若上一行刚换行，则先补上当前层级的缩进。
  /// </summary>
  public override void Write(char value) {
    if (_shouldIndent) {
      _shouldIndent = false; // shouldIndent must be cleared first
      WriteIndent();
    }

    _writer.Write(value);
  }

  public override void WriteLine() {
    base.WriteLine();

    _shouldIndent = true; // defer indenting until the next Write
  }

  public override void WriteLine(string value) {
    Write(value);
    WriteLine();
  }

  /// <summary>
  /// 按当前层级重复输出缩进字符串。
  /// </summary>
  private void WriteIndent() {
    for (var i = 0; i < Indent; i++)
      Write(_indentStr);
  }
}
