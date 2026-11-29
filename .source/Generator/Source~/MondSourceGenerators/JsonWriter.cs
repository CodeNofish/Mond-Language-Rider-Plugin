using System.Globalization;
using System.Text;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 一个精简的美化输出 JSON 写入器。分析器面向 netstandard2.0，该目标没有 <c>System.Text.Json</c>；
/// 而且输出结构足够简单，引入额外依赖并不划算。
/// </summary>
internal sealed class JsonWriter {
  /// <summary>
  /// 写入过程中累积 JSON 文档。
  /// </summary>
  private readonly StringBuilder _sb = new();

  /// <summary>
  /// 当前嵌套深度，用于缩进嵌套的对象和数组。
  /// </summary>
  private int _indent;

  /// <summary>
  /// 写入下一个标记前是否需要逗号。
  /// </summary>
  private bool _needsComma;

  /// <summary>
  /// 开始一个新的 JSON 对象。
  /// </summary>
  public void OpenObject() {
    Open('{');
  }

  /// <summary>
  /// 结束当前 JSON 对象。
  /// </summary>
  public void CloseObject() {
    Close('}');
  }

  /// <summary>
  /// 开始一个新的 JSON 数组。
  /// </summary>
  public void OpenArray() {
    Open('[');
  }

  /// <summary>
  /// 结束当前 JSON 数组。
  /// </summary>
  public void CloseArray() {
    Close(']');
  }

  /// <summary>
  /// 写入属性名和冒号，值由下一次调用写入。
  /// </summary>
  public void Name(string name) {
    WriteSeparator();
    WriteString(name);
    _sb.Append(": ");
    _needsComma = false;
  }

  /// <summary>
  /// 写入字符串值；当值为 <see langword="null"/> 时写入 <c>null</c>。
  /// </summary>
  public void Value(string value) {
    WriteSeparator();

    if (value == null)
      _sb.Append("null");
    else
      WriteString(value);

    _needsComma = true;
  }

  /// <summary>
  /// 使用不变区域设置写入整数值。
  /// </summary>
  public void Value(int value) {
    WriteSeparator();
    _sb.Append(value.ToString(CultureInfo.InvariantCulture));
    _needsComma = true;
  }

  /// <summary>
  /// 写入由名称和字符串值组成的属性。
  /// </summary>
  public void Property(string name, string value) {
    Name(name);
    Value(value);
  }

  /// <summary>
  /// 写入由名称和整数值组成的属性。
  /// </summary>
  public void Property(string name, int value) {
    Name(name);
    Value(value);
  }

  /// <summary>
  /// 返回生成并以换行符结尾的 JSON 文档。
  /// </summary>
  public override string ToString() {
    return _sb + "\n";
  }

  /// <summary>
  /// 开始对象或数组并增加嵌套深度。
  /// </summary>
  private void Open(char bracket) {
    WriteSeparator();
    _sb.Append(bracket);
    _indent++;
    _needsComma = false;
  }

  /// <summary>
  /// 减少嵌套深度并结束当前对象或数组；空容器保持在同一行。
  /// </summary>
  private void Close(char bracket) {
    _indent--;

    // 空对象或数组保持在同一行
    if (_needsComma || _sb[_sb.Length - 1] != (bracket == '}' ? '{' : '[')) WriteNewLine();

    _sb.Append(bracket);
    _needsComma = true;
  }

  /// <summary>
  /// 在写入下一个标记前按需写入逗号和换行。
  /// </summary>
  private void WriteSeparator() {
    if (_needsComma) _sb.Append(',');

    // 第一个标记直接开始文档，属性名之后的值保持在同一行
    if (_sb.Length > 0 && (_needsComma || _sb[_sb.Length - 1] is '{' or '[')) WriteNewLine();

    _needsComma = false;
  }

  /// <summary>
  /// 追加换行符以及当前嵌套深度对应的缩进。
  /// </summary>
  private void WriteNewLine() {
    _sb.Append('\n');
    _sb.Append(' ', _indent * 2);
  }

  /// <summary>
  /// 追加带双引号并进行 JSON 转义的字符串字面量。
  /// </summary>
  private void WriteString(string value) {
    _sb.Append('"');

    foreach (var c in value)
      switch (c) {
      case '"':
        _sb.Append("\\\"");
        break;
      case '\\':
        _sb.Append("\\\\");
        break;
      case '\b':
        _sb.Append("\\b");
        break;
      case '\f':
        _sb.Append("\\f");
        break;
      case '\n':
        _sb.Append("\\n");
        break;
      case '\r':
        _sb.Append("\\r");
        break;
      case '\t':
        _sb.Append("\\t");
        break;
      default:
        if (c < ' ' || c > '~') {
          _sb.Append("\\u");
          _sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
        } else {
          _sb.Append(c);
        }

        break;
      }

    _sb.Append('"');
  }
}
