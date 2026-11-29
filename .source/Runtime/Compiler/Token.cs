namespace Fishwork.Mond.Compiler;

/// <summary>
/// Token 的子类型，区分标识符/字面量之外的关键字、运算符和标点，供 Parser 分派 parselet。
/// </summary>
internal enum TokenSubType {
  None,
  Keyword,
  Operator,
  Punctuation
}

/// <summary>
/// Mond 语言的全部 Token 类型：字面量、关键字/保留字、运算符与标点、模块声明以及 Eof 哨兵。
/// 词法分析器按此分类生成 Token，Parser 按此查表选择解析规则。
/// </summary>
internal enum TokenType {
  Identifier,
  BacktickIdentifier,
  Number,
  String,

  Global,
  Undefined,
  Null,
  True,
  False,
  NaN,
  Infinity,

  Var,
  Const,
  Fun,
  Return,
  Seq,
  Yield,
  If,
  Else,
  For,
  Foreach,
  In,
  NotIn,
  While,
  Do,
  Break,
  Continue,
  Switch,
  Case,
  Default,

  Export,
  Import,
  From,

  Debugger,
  DeclareGlobals,

  Semicolon,
  Comma,
  Dot,
  Assign,
  AddAssign,
  SubtractAssign,
  MultiplyAssign,
  DivideAssign,
  ModuloAssign,
  ExponentAssign,
  BitLeftShiftAssign,
  BitRightShiftAssign,
  BitOrAssign,
  BitAndAssign,
  BitXorAssign,

  LeftParen,
  RightParen,

  LeftBrace,
  RightBrace,

  LeftSquare,
  RightSquare,

  Add,
  Subtract,
  Multiply,
  Divide,
  Modulo,
  Exponent,
  Increment,
  Decrement,
  BitLeftShift,
  BitRightShift,
  BitAnd,
  BitOr,
  BitXor,
  BitNot,

  Not,
  EqualTo,
  NotEqualTo,
  GreaterThan,
  GreaterThanOrEqual,
  LessThan,
  LessThanOrEqual,
  ConditionalAnd,
  ConditionalOr,

  QuestionMark,
  Colon,
  Pointy,
  Pipeline,
  Ellipsis,
  UserDefinedOperator,
  Decorator,

  Eof
}

/// <summary>
/// 不可变的词法单元：保存来源文件名、行列位置、类型、原文内容和附加标签。
/// Tag 用于携带字面量的数字格式等解析期辅助信息，不参与 Token 相等性判断。
/// </summary>
internal sealed class Token {
  /// <summary>
  /// 源码文件名，用于编译错误消息和调试信息。
  /// </summary>
  public string FileName { get; }
  public int Line { get; }
  public int Column { get; }
  public TokenType Type { get; }
  public TokenSubType SubType { get; }

  /// <summary>
  /// Token 对应的源文本；数字 Token 保存原始字面串（含下划线或进制前缀）。
  /// </summary>
  public string Contents { get; }

  /// <summary>
  /// 解析期附加信息，目前主要用于保存数字的 NumberFormat。
  /// </summary>
  public object Tag { get; }

  /// <summary>
  /// 从词法分析器创建 Token；行列号用于错误定位和表达式节点范围。
  /// </summary>
  public Token(string fileName, int line, int column, TokenType type, string contents, TokenSubType subType = TokenSubType.None, object tag = null) {
    FileName = fileName;
    Line = line;
    Column = column;
    Type = type;
    SubType = subType;
    Contents = contents;
    Tag = tag;
  }

  /// <summary>
  /// 复用已有 Token 的位置和文件名创建变体，常在化简阶段改写节点类型时使用。
  /// </summary>
  public Token(Token token, TokenType type, string contents, TokenSubType subType = TokenSubType.None, object tag = null)
    : this(token.FileName, token.Line, token.Column, type, contents, subType, tag) { }

  /// <summary>
  /// 生成诊断用短文本；长字面量截断到 13 个字符并加省略号。
  /// </summary>
  public override string ToString() {
    switch (Type) {
    case TokenType.Identifier:
    case TokenType.Number:
    case TokenType.String:
      var contentsStr = Contents;
      if (contentsStr.Length > 16)
        contentsStr = contentsStr.Substring(0, 13) + "...";

      return string.Format("{0}('{1}')", Type, contentsStr);

    default:
      return string.Format("{0}({1})", Type, SubType);
    }
  }
}
