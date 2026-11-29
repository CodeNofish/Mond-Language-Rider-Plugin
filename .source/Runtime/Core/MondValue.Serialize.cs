using System.IO;
using System.Text;

namespace Fishwork.Mond;

/// <summary>
/// MondValue 的序列化分部：把脚本对象、数组与标量转成带缩进的可读文本。
/// 用于调试日志、存档检查和脚本对象转储，遍历深度受限以避免循环引用导致栈溢出。
/// </summary>
public partial struct MondValue {
  /// <summary>
  /// Serialize the value to a string.
  /// 转换结果包含完整层级文本，日志输出或存档调试时使用；大对象会产生较多临时字符串。
  /// </summary>
  public string Serialize() {
    var stringBuilder = new StringBuilder();

    using (var stringWriter = new StringWriter(stringBuilder))
    using (var writer = new IndentTextWriter(stringWriter)) {
      SerializeImpl(writer, 0);
    }

    return stringBuilder.ToString();
  }

  /// <summary>
  /// Serialize the value to a TextWriter.
  /// 直接写入给定写入器，适合大对象转储到文件而不额外生成完整字符串。
  /// </summary>
  public void Serialize(TextWriter textWriter) {
    using (var writer = new IndentTextWriter(textWriter)) {
      SerializeImpl(writer, 0);
    }
  }

  /// <summary>
  /// 递归输出当前值的文本表示；返回 false 表示因层数超限而中止，调用方需停止继续写入。
  /// </summary>
  private bool SerializeImpl(IndentTextWriter writer, int depth) {
    // 深度上限防止脚本中自引用对象导致无限递归与栈溢出
    if (depth >= 32) {
      writer.Write("< max depth reached >");
      return false;
    }

    var first = true;

    switch (Type) {
    case MondValueType.True:
      writer.Write("true");
      break;

    case MondValueType.False:
      writer.Write("false");
      break;

    case MondValueType.Object:
      // 对象若定义了 __serialize，则完全由脚本自定义输出，不再展开字段
      if (TryDispatch(Metamethod.Serialize, out var result, this)) {
        if (!result.SerializeImpl(writer, depth + 1))
          return false;

        break;
      }

      writer.WriteLine("{");
      writer.Indent++;

      foreach (var objValue in AsDictionary) {
        if (first) {
          first = false;
        } else {
          writer.Write(",");
          writer.WriteLine();
        }

        if (!objValue.Key.SerializeImpl(writer, depth + 1))
          break;

        writer.Write(": ");

        if (!objValue.Value.SerializeImpl(writer, depth + 1))
          break;
      }

      writer.WriteLine();
      writer.Indent--;
      writer.Write("}");
      break;

    case MondValueType.Array:
      writer.WriteLine("[");
      writer.Indent++;

      foreach (var arrValue in ArrayValue) {
        if (first) {
          first = false;
        } else {
          writer.Write(",");
          writer.WriteLine();
        }

        if (!arrValue.SerializeImpl(writer, depth + 1))
          break;
      }

      writer.WriteLine();
      writer.Indent--;
      writer.Write("]");
      break;

    case MondValueType.Number:
      writer.Write("{0:R}", _numberValue);
      break;

    case MondValueType.String:
      SerializeString(writer, _stringValue);
      break;

    default:
      writer.Write(Type.GetName());
      break;
    }

    return true;
  }

  /// <summary>
  /// 按脚本字符串字面量规则转义特殊字符，保证序列化结果可安全读回。
  /// </summary>
  private static void SerializeString(TextWriter writer, string value) {
    writer.Write('"');

    foreach (var c in value)
      switch (c) {
      case '\\':
        writer.Write("\\\\");
        break;

      case '\"':
        writer.Write("\\\"");
        break;

      case '\b':
        writer.Write("\\b");
        break;

      case '\f':
        writer.Write("\\f");
        break;

      case '\n':
        writer.Write("\\n");
        break;

      case '\r':
        writer.Write("\\r");
        break;

      case '\t':
        writer.Write("\\t");
        break;

      default:
        writer.Write(c);
        break;
      }

    writer.Write('"');
  }
}
