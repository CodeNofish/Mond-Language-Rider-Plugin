using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Fishwork.Mond.Compiler.Parselets;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// Mond 词法分析器（主声明）：把字符流逐个转换为 Token，供 Parser 按优先级组装表达式树。
/// 支持运算符、标点、字符串转义、多进制数字、反引号标识符和可嵌套注释，并记录每个 Token 的源码位置。
/// </summary>
internal partial class Lexer : IEnumerable<Token> {
  /// <summary>
  /// 记录进入某个词素时的行列位置，词素结束后弹出以生成带起始位置的 Token。
  /// </summary>
  private struct Position {
    public int Line { get; }
    public int Column { get; }

    public Position(int line, int column)
      : this() {
      Line = line;
      Column = column;
    }
  }

  private readonly MondCompilerOptions _options;
  private readonly string _fileName;
  private readonly IEnumerable<char> _sourceEnumerable;
  private readonly StringBuilder _sourceCode;

  private IEnumerator<char> _source;
  private int _length;
  private List<char> _read;

  private int _index;
  private int _currentLine;
  private int _currentColumn;
  private Stack<Position> _positions;

  /// <summary>
  /// 创建词法分析器；buildSourceString 为真时会在读取过程中缓存源码，供调试信息使用。
  /// </summary>
  public Lexer(
    IEnumerable<char> source,
    string fileName = null,
    MondCompilerOptions options = null,
    bool buildSourceString = false) {
    _options = options;
    _fileName = fileName;
    _sourceEnumerable = source;
    _positions = new Stack<Position>();

    if (buildSourceString)
      _sourceCode = new StringBuilder(4096);
  }

  /// <summary>
  /// 取出并清空本次读取过程中缓存的源码文本；未启用缓存时返回 null。
  /// </summary>
  public string SourceCode {
    get {
      if (_sourceCode == null)
        return null;

      var result = _sourceCode.ToString();
      _sourceCode.Length = 0;
      return result;
    }
  }

  /// <summary>
  /// 输入流是否已被消费完；_length 在预读遇到流末尾时才确定。
  /// </summary>
  public bool AtEof => _index >= _length;

  /// <summary>
  /// 逐个产生 Token：跳过空白和注释后，按顺序尝试各类词素识别，失败则抛出带位置的编译错误。
  /// </summary>
  public IEnumerator<Token> GetEnumerator() {
    _length = int.MaxValue;
    _source = _sourceEnumerable.GetEnumerator();
    _read = new List<char>(16);

    _index = 0;
    _currentLine = _options?.FirstLineNumber ?? 1;
    _currentColumn = 1;

    if (_sourceCode != null)
      _sourceCode.Length = 0;

    while (!AtEof) {
      SkipWhiteSpace();

      if (SkipComments())
        continue;

      if (AtEof)
        break;

      var ch = PeekChar();

      if (!TryLexPunctuation(ch, out var token) &&
          !TryLexOperator(ch, out token) &&
          !TryLexString(ch, out token) &&
          !TryLexWord(ch, out token) &&
          !TryLexNumber(ch, out token))
        throw new MondCompilerException(_fileName, _currentLine, _currentColumn, CompilerError.UnexpectedCharacter, ch);

      yield return token;
    }

    // Parser 使用 Eof 作为哨兵，必须无限供给以避免枚举器提前结束
    while (true)
      yield return new Token(_fileName, _currentLine, _currentColumn, TokenType.Eof, null);
  }

  /// <summary>
  /// 识别内置运算符和用户自定义运算符；未知的合法符号序列会保留为 UserDefinedOperator，
  /// 由语义阶段解析成函数名（如 op_Plus）。
  /// </summary>
  private bool TryLexOperator(char ch, out Token token) {
    if (_operatorChars.ContainsKey(ch)) {
      MarkPosition();
      var builder = new StringBuilder().Append(TakeChar());
      Position start;

      // Lex the '!in' operator
      if (ch == '!' && TakeIfNext("in")) {
        start = _positions.Pop();
        token = new Token(_fileName, start.Line, start.Column, TokenType.NotIn, "!in", TokenSubType.Operator);
        return true;
      }

      // Lex the lambda arrow '->'
      if (ch == '-' && PeekChar() == '>') {
        TakeChar();
        start = _positions.Pop();
        token = new Token(_fileName, start.Line, start.Column, TokenType.Pointy, "->", TokenSubType.Punctuation);
        return true;
      }

      var rest = TakeWhile(_operatorChars.ContainsKey);
      builder.Append(rest);

      var operatorString = builder.ToString();
      var operatorType = _operators.ContainsKey(operatorString) ? _operators[operatorString] : TokenType.UserDefinedOperator;

      start = _positions.Pop();
      token = new Token(_fileName, start.Line, start.Column, operatorType, operatorString, TokenSubType.Operator);
      return true;
    }

    token = null;
    return false;
  }

  /// <summary>
  /// 按首字符查标点表并优先匹配最长的标点串，匹配失败时恢复已记录的位置。
  /// </summary>
  private bool TryLexPunctuation(char ch, out Token token) {
    var opList = _punctuation.Lookup(ch);
    if (opList != null) {
      MarkPosition();
      var op = opList.FirstOrDefault(o => TakeIfNext(o.Item1));

      if (op != null) {
        var start = _positions.Pop();
        token = new Token(_fileName, start.Line, start.Column, op.Item2, op.Item1, op.Item3);
        return true;
      }

      _positions.Pop();
    }

    token = null;
    return false;
  }

  /// <summary>
  /// 读取单/双引号字符串并解析转义序列；\u 后必须跟四位十六进制数。
  /// 未闭合字符串或非法转义会抛出带起始位置的 MondCompilerException。
  /// </summary>
  private bool TryLexString(char ch, out Token token) {
    if (ch != '\"' && ch != '\'') {
      token = null;
      return false;
    }

    MarkPosition();
    TakeChar();

    Position start;
    var stringTerminator = ch;
    var stringContentsBuilder = new StringBuilder();

    while (true) {
      if (AtEof) {
        start = _positions.Peek();
        throw new MondCompilerException(_fileName, start.Line, start.Column, CompilerError.UnterminatedString);
      }

      ch = TakeChar();

      if (ch == stringTerminator)
        break;

      if (ch != '\\') {
        stringContentsBuilder.Append(ch);
        continue;
      }

      MarkPosition();
      ch = TakeChar();

      if (AtEof) {
        start = _positions.Peek();
        throw new MondCompilerException(_fileName, start.Line, start.Column, CompilerError.UnexpectedEofString);
      }

      switch (ch) {
      case '\\':
        stringContentsBuilder.Append('\\');
        break;

      case '/':
        stringContentsBuilder.Append('/');
        break;

      case '"':
        stringContentsBuilder.Append('"');
        break;

      case '\'':
        stringContentsBuilder.Append('\'');
        break;

      case 'b':
        stringContentsBuilder.Append('\b');
        break;

      case 'f':
        stringContentsBuilder.Append('\f');
        break;

      case 'n':
        stringContentsBuilder.Append('\n');
        break;

      case 'r':
        stringContentsBuilder.Append('\r');
        break;

      case 't':
        stringContentsBuilder.Append('\t');
        break;

      case 'u':
        var i = 0;
        var hex = TakeWhile(c => ++i <= 4);
        short hexValue;

        if (!short.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out hexValue)) {
          start = _positions.Peek();
          throw new MondCompilerException(_fileName, start.Line, start.Column, CompilerError.InvalidEscapeSequence, ch + hex);
        }

        stringContentsBuilder.Append((char)hexValue);
        break;

      default:
        start = _positions.Peek();
        throw new MondCompilerException(_fileName, start.Line, start.Column, CompilerError.InvalidEscapeSequence, ch);
      }

      _positions.Pop();
    }

    var stringContents = stringContentsBuilder.ToString();
    start = _positions.Pop();
    token = new Token(_fileName, start.Line, start.Column, TokenType.String, stringContents);
    return true;
  }

  /// <summary>
  /// 识别关键字、普通标识符和反引号包裹的转义标识符；反引号允许使用与关键字同名的变量名。
  /// </summary>
  private bool TryLexWord(char ch, out Token token) {
    if (!char.IsLetter(ch) && ch != '_' && ch != '`') {
      token = null;
      return false;
    }

    var isBacktick = ch == '`';

    if (isBacktick)
      TakeChar();

    MarkPosition();
    var wordContents = TakeWhile(c => char.IsLetterOrDigit(c) || c == '_');
    var isKeyword = _keywords.TryGetValue(wordContents, out var keywordType);

    var start = _positions.Pop();

    if (isBacktick) {
      if (AtEof || TakeChar() != '`')
        throw new MondCompilerException(
          _fileName,
          start.Line,
          start.Column,
          "Malformed backtick identifier");

      if (string.IsNullOrWhiteSpace(wordContents))
        throw new MondCompilerException(
          _fileName,
          start.Line,
          start.Column,
          "Empty backtick identifier");
    }

    token = new Token(
      _fileName,
      start.Line,
      start.Column,
      isKeyword ? keywordType : isBacktick ? TokenType.BacktickIdentifier : TokenType.Identifier,
      wordContents,
      isKeyword ? TokenSubType.Keyword : TokenSubType.None);

    return true;
  }

  /// <summary>
  /// 识别十进制、十六进制（0x）和二进制（0b）数字，支持下划线分隔和小数/指数写法。
  /// NumberFormat 作为 Tag 随 Token 传递，供 Parselet 解析字面值。
  /// </summary>
  private bool TryLexNumber(char ch, out Token token) {
    if (!char.IsDigit(ch)) {
      token = null;
      return false;
    }

    MarkPosition();

    var format = NumberFormat.Decimal;
    var hasDecimal = false;
    var hasExp = false;
    var justTake = false;

    if (ch == '0') {
      var nextChar = PeekChar(1);

      if (nextChar == 'x' || nextChar == 'X')
        format = NumberFormat.Hexadecimal;

      if (nextChar == 'b' || nextChar == 'B')
        format = NumberFormat.Binary;

      if (format != NumberFormat.Decimal) {
        // 0x_ or 0b_ aren't allowed
        if (PeekChar(2) == '_') {
          TakeChar(); // '0'

          token = new Token(_fileName, _currentLine, _currentColumn, TokenType.Number, "0", tag: format);
          return true;
        }

        TakeChar(); // '0'
        TakeChar(); // 'x' or 'b'
      }
    }

    bool IsDigit(char c) {
      return char.IsDigit(c) || (format == NumberFormat.Hexadecimal && _hexChars.Contains(c));
    }

    var numberContents = TakeWhile(c => {
      if (justTake) {
        justTake = false;
        return true;
      }

      if (c == '_') {
        // 下划线只作分隔符，不进入字面值；必须紧跟合法数字
        // _ must be followed by a digit
        if (!IsDigit(PeekChar(1)))
          return false;

        // skip _ so it takes the digit
        TakeChar();
        return true;
      }

      if (format == NumberFormat.Decimal) {
        // only allowed one . and it cant be after e
        if (c == '.' && !hasDecimal && !hasExp) {
          hasDecimal = true;

          // . must be followed by a digit
          return IsDigit(PeekChar(1));
        }

        // only allowed one e
        if ((c == 'e' || c == 'E') && !hasExp) {
          var next = PeekChar(1);

          // e can be followed by +/-
          if (next == '+' || next == '-')
            // take it next time
            justTake = true;

          hasExp = true;
          return true;
        }
      }

      return IsDigit(c);
    });

    var start = _positions.Pop();

    if (string.IsNullOrEmpty(numberContents))
      throw new MondCompilerException(_fileName, start.Line, start.Column, CompilerError.EmptyNumber, format.GetName());

    token = new Token(_fileName, start.Line, start.Column, TokenType.Number, numberContents, tag: format);
    return true;
  }

  /// <summary>
  /// 跳过单行 // 注释或可嵌套的 /* */ 块注释；返回 true 表示当前位置已消费掉注释。
  /// 块注释未闭合时按起始位置报错。
  /// </summary>
  private bool SkipComments() {
    // single line comment
    if (TakeIfNext("//")) {
      while (!AtEof && !IsNext("\n")) TakeChar();

      return true;
    }

    // multi line comment
    // 用深度计数支持注释嵌套，遇到未闭合的 /* 时压栈记录位置
    if (TakeIfNext("/*")) {
      var depth = 1;
      MarkPosition();

      while (!AtEof && depth > 0) {
        if (TakeIfNext("/*")) {
          MarkPosition();
          depth++;
          continue;
        }

        if (TakeIfNext("*/")) {
          _positions.Pop();
          depth--;
          continue;
        }

        TakeChar();
      }

      if (AtEof && depth > 0) {
        var lastPosition = _positions.Peek();
        throw new MondCompilerException(_fileName, lastPosition.Line, lastPosition.Column, CompilerError.UnexpectedEofComment);
      }

      return true;
    }

    return false;
  }

  private void SkipWhiteSpace() {
    while (!AtEof) {
      var ch = PeekChar();

      if (!char.IsWhiteSpace(ch))
        break;

      TakeChar();
    }
  }

  private bool TakeIfNext(string value) {
    if (!IsNext(value))
      return false;

    for (var i = 0; i < value.Length; i++)
      TakeChar();

    return true;
  }

  private bool IsNext(string value) {
    if (_index + value.Length > _length)
      return false;

    return !value.Where((t, i) => PeekChar(i) != t).Any();
  }

  private string TakeWhile(Func<char, bool> condition) {
    var sb = new StringBuilder();

    while (!AtEof) {
      var ch = PeekChar();

      if (!condition(ch))
        break;

      sb.Append(TakeChar());
    }

    return sb.ToString();
  }

  /// <summary>
  /// 消费一个字符并更新行列计数；非 \n 行尾会报编译错误，换行时重置列号。
  /// 启用源码缓存时同步追加到 StringBuilder，跳过 \0 哨兵。
  /// </summary>
  public char TakeChar() {
    PeekChar();
    PeekChar(1);

    var result = _read[0];
    _read.RemoveAt(0);

    // 统一要求 CRLF，避免源码行列映射在不同平台产生偏差
    if (result == '\r' && _read[0] != '\n')
      throw new MondCompilerException(_fileName, _currentLine, _currentColumn, CompilerError.CrMustBeFollowedByLf);

    if (result == '\n')
      AdvanceLine();

    if (_sourceCode != null && result != '\0')
      _sourceCode.Append(result);

    _index++;
    _currentColumn++;

    return result;
  }

  /// <summary>
  /// 前瞻指定距离的字符并按需从底层流预读；遇到流末尾时用 \0 填充并锁定 _length。
  /// </summary>
  public char PeekChar(int distance = 0) {
    if (distance < 0)
      throw new ArgumentOutOfRangeException(nameof(distance), "distance can't be negative");

    while (_read.Count <= distance) {
      var success = _source.MoveNext();
      _read.Add(success ? _source.Current : '\0');

      if (!success)
        _length = _index + _read.Count - 1;
    }

    return _read[distance];
  }

  private void AdvanceLine() {
    _currentLine++;
    _currentColumn = 0;
  }

  private void MarkPosition() {
    var position = new Position(_currentLine, _currentColumn);
    _positions.Push(position);
  }

  IEnumerator IEnumerable.GetEnumerator() {
    return GetEnumerator();
  }
}
