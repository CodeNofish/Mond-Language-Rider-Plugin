using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Json;

/// <summary>
/// JsonModule 的反序列化部分：通过自包含的词法分析器和递归下降解析器把 JSON 文本转换成
/// Mond 值；格式错误以 MondRuntimeException 形式报告给脚本调用方。
/// </summary>
internal static partial class JsonModule {
  private const string DeserializePrefix = "Json.deserialize: ";

  /// <summary>
  /// 解析 JSON 文本并返回对应的 Mond 值，是脚本读取 JSON 数据的唯一入口。
  /// </summary>
  /// <param name="text">完整的 JSON 文本，允许首尾空白。</param>
  /// <returns>解析出的值；空文本返回 undefined，格式错误抛出运行时异常。</returns>
  /// <summary>
  /// Reads JSON text and returns the value it describes.
  /// </summary>
  [MondFunction]
  public static MondValue Deserialize(string text) {
    text = text.Trim();

    if (string.IsNullOrEmpty(text))
      return MondValue.Undefined;

    // 解析完成后要求令牌流结束，防止文本尾部夹带额外的非法内容。
    var parser = new Parser(text);

    var value = parser.ParseValue();
    parser.Require(TokenType.End);

    return value;
  }

  /// <summary>
  /// 递归下降解析器：按需从词法分析器取令牌，把 JSON 结构构造成 Mond 值。
  /// </summary>
  private class Parser {
    private readonly Lexer _lexer;
    // 小型前瞻缓冲区支持 Match/Take 模式，避免一遍扫描时重复解析。
    private readonly List<Token> _read;

    /// <summary>
    /// 用待解析文本初始化词法分析器和前瞻缓冲区。
    /// </summary>
    /// <param name="text">已去除首尾空白的 JSON 文本。</param>
    public Parser(string text) {
      _lexer = new Lexer(text);
      _read = new List<Token>(4);
    }

    /// <summary>
    /// 按当前令牌类型解析一个 JSON 值，对象与数组递归调用自身。
    /// </summary>
    /// <returns>解析出的 Mond 值。</returns>
    public MondValue ParseValue() {
      var token = Take();

      switch (token.Type) {
      case TokenType.True:
        return MondValue.True;

      case TokenType.False:
        return MondValue.False;

      case TokenType.Null:
        return MondValue.Null;

      case TokenType.String:
        return MondValue.String(token.Value);

      case TokenType.Number:
        if (!double.TryParse(token.Value, out var number))
          throw new MondRuntimeException("Json.deserialize: invalid number '{0}'", token.Value);

        return MondValue.Number(number);

      case TokenType.ObjectStart:
        return ParseObject();

      case TokenType.ArrayStart:
        return ParseArray();

      default:
        throw new MondRuntimeException("Json.deserialize: expected Value but got {0}", token.Type);
      }
    }

    /// <summary>
    /// 解析 JSON 对象，要求键为字符串，成员之间以逗号分隔。
    /// </summary>
    /// <returns>包含所有键值对的 Mond 对象。</returns>
    private MondValue ParseObject() {
      var obj = MondValue.Object();
      var first = true;

      while (!Match(TokenType.ObjectEnd)) {
        if (first)
          first = false;
        else
          Require(TokenType.Comma);

        var key = Require(TokenType.String);

        Require(TokenType.Colon);

        var value = ParseValue();

        obj[key.Value] = value;
      }

      Require(TokenType.ObjectEnd);
      return obj;
    }

    /// <summary>
    /// 解析 JSON 数组，空数组直接返回，非空数组按逗号逐个读取元素。
    /// </summary>
    /// <returns>包含所有元素的 Mond 数组。</returns>
    private MondValue ParseArray() {
      var arr = MondValue.Array();

      if (Match(TokenType.ArrayEnd)) {
        Take();
        return arr;
      }

      arr.AsList.Add(ParseValue());

      while (!Match(TokenType.ArrayEnd)) {
        Require(TokenType.Comma);
        arr.AsList.Add(ParseValue());
      }

      Require(TokenType.ArrayEnd);
      return arr;
    }

    /// <summary>
    /// 取下一个令牌并校验类型，不符时抛出带位置信息的解析错误。
    /// </summary>
    /// <param name="type">当前语法位置期望的令牌类型。</param>
    /// <returns>类型匹配的令牌。</returns>
    public Token Require(TokenType type) {
      var token = Take();

      if (token.Type != type)
        throw new MondRuntimeException("Json.deserialize: expected {0} but got {1}", type, token.Type);

      return token;
    }

    /// <summary>
    /// 只查看前瞻令牌而不消费，用于判断对象或数组是否结束。
    /// </summary>
    private bool Match(TokenType type) {
      return Peek().Type == type;
    }

    /// <summary>
    /// 消费并返回前瞻队列中的首个令牌。
    /// </summary>
    private Token Take() {
      Peek();

      var result = _read[0];
      _read.RemoveAt(0);
      return result;
    }

    /// <summary>
    /// 按需向前填充令牌缓冲区，返回指定距离处的令牌而不消费。
    /// </summary>
    /// <param name="distance">相对当前位置的前瞻距离，0 表示下一个令牌。</param>
    private Token Peek(int distance = 0) {
      if (distance < 0)
        throw new ArgumentOutOfRangeException(nameof(distance), "distance can't be negative");

      while (_read.Count <= distance) {
        var token = _lexer.MoveNext() ? _lexer.Current : new Token(TokenType.End);

        _read.Add(token);
      }

      return _read[distance];
    }
  }

  /// <summary>
  /// JSON 语法中的令牌种类，覆盖结构符、字面量、字符串、数字和文本结束标记。
  /// </summary>
  private enum TokenType {
    ObjectStart,
    ObjectEnd,

    ArrayStart,
    ArrayEnd,

    Colon,
    Comma,

    True,
    False,
    Null,

    String,
    Number,

    End
  }

  /// <summary>
  /// 词法分析器产出的不可变令牌，携带类型以及字符串、数字的字面量文本。
  /// </summary>
  private struct Token {
    /// <summary>
    /// 令牌所属的语法类别。
    /// </summary>
    public TokenType Type { get; }

    /// <summary>
    /// 字符串或数字令牌的字面量内容；结构令牌为 null。
    /// </summary>
    public string Value { get; }

    /// <summary>
    /// 构造令牌；结构类令牌无需提供字面量值。
    /// </summary>
    /// <param name="type">令牌类别。</param>
    /// <param name="value">可选的字面量文本。</param>
    public Token(TokenType type, string value = null) {
      Type = type;
      Value = value;
    }
  }

  /// <summary>
  /// 手写词法分析器：逐字符扫描 JSON 文本并产出令牌，以 IEnumerator 形式供解析器按需拉取。
  /// </summary>
  private class Lexer : IEnumerator<Token> {
    private readonly string _text;

    // 当前扫描位置；解析错误中的位置信息也据此生成。
    private int _position;

    /// <summary>
    /// 用完整 JSON 文本初始化词法分析器。
    /// </summary>
    /// <param name="text">待扫描的文本。</param>
    public Lexer(string text) {
      _text = text;
      _position = 0;
    }

    /// <summary>
    /// 最近一次 MoveNext 成功产出的令牌。
    /// </summary>
    public Token Current { get; private set; }

    /// <summary>
    /// 跳过空白并识别下一个令牌；到达文本末尾时返回 false。
    /// </summary>
    /// <returns>是否成功产出令牌。</returns>
    public bool MoveNext() {
      if (SkipWhiteSpace())
        return false;

      var ch = TakeChar();

      switch (ch) {
      case '{':
        Current = new Token(TokenType.ObjectStart);
        return true;

      case '}':
        Current = new Token(TokenType.ObjectEnd);
        return true;

      case '[':
        Current = new Token(TokenType.ArrayStart);
        return true;

      case ']':
        Current = new Token(TokenType.ArrayEnd);
        return true;

      case ':':
        Current = new Token(TokenType.Colon);
        return true;

      case ',':
        Current = new Token(TokenType.Comma);
        return true;

      // 三个字面量关键字逐字符比对，匹配失败立即报出位置明确的错误。
      case 't':
        if (!IncrementIfNext("rue"))
          throw UnexpectedChar();

        Current = new Token(TokenType.True);
        return true;

      case 'f':
        if (!IncrementIfNext("alse"))
          throw UnexpectedChar();

        Current = new Token(TokenType.False);
        return true;

      case 'n':
        if (!IncrementIfNext("ull"))
          throw UnexpectedChar();

        Current = new Token(TokenType.Null);
        return true;

      case '"':
        // 转义序列需要解码为真实字符，因此用 StringBuilder 累积结果而非直接切片。
        var sb = new StringBuilder();
        var stringStart = _position - 1;

        while (true) {
          if (_position >= _text.Length)
            throw new MondRuntimeException(DeserializePrefix + "unterminated string starting at position {0}",
              stringStart);

          ch = _text[_position++];

          if (ch == '"')
            break;

          if (ch != '\\') {
            sb.Append(ch);
            continue;
          }

          ch = TakeChar();

          switch (ch) {
          case '"':
          case '\\':
          case '/':
            sb.Append(ch);
            break;

          case 'b':
            sb.Append('\b');
            break;

          case 'f':
            sb.Append('\f');
            break;

          case 'n':
            sb.Append('\n');
            break;

          case 'r':
            sb.Append('\r');
            break;

          case 't':
            sb.Append('\t');
            break;

          case 'u':
            // JSON 的 \u 转义固定四位十六进制，生成一个 UTF-16 码元。
            var digits = "" + TakeChar() + TakeChar() + TakeChar() + TakeChar();

            if (!short.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
              goto default;

            sb.Append((char)value);
            continue;

          default:
            throw new MondRuntimeException(DeserializePrefix + "invalid escape sequence '{0}' at position {1}",
              ch, _position - 1);
          }
        }

        Current = new Token(TokenType.String, sb.ToString());
        return true;

      case '-':
      case '0':
      case '1':
      case '2':
      case '3':
      case '4':
      case '5':
      case '6':
      case '7':
      case '8':
      case '9':
        // 数字先按文本扫描成片段，再交给 double.TryParse，避免自行处理浮点边界。
        var start = _position - 1;

        if (ch == '-')
          // - must be followed by a digit
          if (!char.IsDigit(TakeChar()))
            goto default;

        var hasDecimal = false;
        var hasExp = false;

        while (_position < _text.Length) {
          ch = _text[_position++];

          if (ch == '.' && !hasDecimal && !hasExp) {
            hasDecimal = true;
            continue;
          }

          if (ch == 'e' || (ch == 'E' && !hasExp)) {
            hasExp = true;

            ch = TakeChar();

            // e must be followed by a digit or +/-
            if (char.IsDigit(ch))
              continue;

            if (ch != '+' && ch != '-')
              goto default;

            // +/- must be followed by a digit
            if (!char.IsDigit(TakeChar()))
              goto default;

            continue;
          }

          if (char.IsDigit(ch))
            continue;

          _position--;
          break;
        }

        var numberStr = _text.Substring(start, _position - start);
        Current = new Token(TokenType.Number, numberStr);
        return true;

      default:
        throw UnexpectedChar();
      }
    }

    /// <summary>
    /// 消费并返回下一个字符，文本提前结束时抛出带统一前缀的解析异常。
    /// </summary>
    private char TakeChar() {
      if (_position >= _text.Length)
        throw EndOfString();

      return _text[_position++];
    }

    /// <summary>
    /// 若后续字符恰好匹配给定字面量则前移位置，否则保持位置不变。
    /// </summary>
    private bool IncrementIfNext(string value) {
      if (!IsNext(value))
        return false;

      _position += value.Length;
      return true;
    }

    /// <summary>
    /// 从当前位置起逐个比对字符，不修改扫描位置。
    /// </summary>
    private bool IsNext(string value) {
      var j = _position;
      for (var i = 0; i < value.Length; i++, j++) {
        if (j >= _text.Length)
          return false;

        if (value[i] != _text[j])
          return false;
      }

      return true;
    }

    /// <summary>
    /// 跳过 JSON 文本中的空白字符，返回值表示是否已到达末尾。
    /// </summary>
    private bool SkipWhiteSpace() {
      while (_position < _text.Length && char.IsWhiteSpace(_text[_position])) _position++;

      return _position >= _text.Length;
    }

    /// <summary>
    /// 构造文本意外结束的解析异常，供脚本侧定位不完整的 JSON。
    /// </summary>
    private static Exception EndOfString() {
      return new MondRuntimeException(DeserializePrefix + "unexpected end of string");
    }

    /// <summary>
    /// 构造包含出错字符和位置的解析异常，便于脚本报告具体语法错误。
    /// </summary>
    private Exception UnexpectedChar() {
      return new MondRuntimeException(DeserializePrefix + "unexpected character '{0}' at position {1}",
        _text[_position - 1], _position - 1);
    }

    public void Reset() {
      _position = 0;
    }

    public void Dispose() { }

    object IEnumerator.Current => Current;
  }
}
