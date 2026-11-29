using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析变量声明：支持多变量声明、对象/数组解构，并通过构造参数区分 var 与 const。
/// const 声明要求每个变量都带初始化表达式，普通 var 可只声明不赋值。
/// </summary>
internal class VarParselet : IStatementParselet {
  private readonly bool _isReadOnly;

  /// <summary>
  /// 创建变量声明解析器。
  /// </summary>
  /// <param name="isReadOnly">true 表示 const 声明，变量必须初始化且之后不可重新赋值。</param>
  public VarParselet(bool isReadOnly) {
    _isReadOnly = isReadOnly;
  }

  /// <summary>
  /// 解析变量声明：根据起始 token 分派到对象解构、数组解构或普通声明列表。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">var/const 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 true 表示语句以分号结束。</param>
  /// <returns>变量声明或解构声明节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = true;

    if (parser.MatchAndTake(TokenType.LeftBrace)) {
      var fields = ParseObjectDestructuring(parser);
      parser.Take(TokenType.Assign);

      return new DestructuredObjectExpression(token, fields, parser.ParseExpression(), _isReadOnly);
    }

    if (parser.MatchAndTake(TokenType.LeftSquare)) {
      var indices = ParseArrayDestructuring(parser);
      parser.Take(TokenType.Assign);

      return new DestructuredArrayExpression(token, indices, parser.ParseExpression(), _isReadOnly);
    }

    var declarations = new List<VarExpression.Declaration>();
    do {
      var identifier = parser.Take(TokenType.Identifier);
      Expression initializer = null;

      // const 必须初始化；普通 var 仅在带 = 时初始化
      if (_isReadOnly || parser.Match(TokenType.Assign)) {
        parser.Take(TokenType.Assign);
        initializer = parser.ParseExpression();
      }

      var declaration = new VarExpression.Declaration(identifier.Contents, initializer);
      declarations.Add(declaration);
    } while (parser.MatchAndTake(TokenType.Comma));

    return new VarExpression(token, declarations, _isReadOnly);
  }

  /// <summary>
  /// 解析对象解构字段列表（调用前已消费左花括号），支持“字段名: 别名”，结束时消费右花括号。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <returns>字段名与别名对列表。</returns>
  internal static List<DestructuredObjectExpression.Field> ParseObjectDestructuring(Parser parser) {
    var fields = new List<DestructuredObjectExpression.Field>();
    do {
      var field = parser.Take(TokenType.Identifier);
      var alias = parser.MatchAndTake(TokenType.Colon) ? parser.Take(TokenType.Identifier).Contents : null;
      fields.Add(new DestructuredObjectExpression.Field(field.Contents, alias));
    } while (parser.MatchAndTake(TokenType.Comma));

    parser.Take(TokenType.RightBrace);

    return fields;
  }

  /// <summary>
  /// 解析数组解构位置列表（调用前已消费左方括号），省略号最多出现一次，结束时消费右方括号。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <returns>绑定名及是否为切片位的列表。</returns>
  internal static List<DestructuredArrayExpression.Index> ParseArrayDestructuring(Parser parser) {
    var indices = new List<DestructuredArrayExpression.Index>();
    var hasEllipsis = false;
    do {
      var slice = parser.MatchAndTake(TokenType.Ellipsis);
      var name = parser.Take(TokenType.Identifier);

      // 一个解构模式中只允许一个 ... 切片绑定
      if (hasEllipsis && slice)
        throw new MondCompilerException(name, CompilerError.MultipleDestructuringSlices);

      if (slice)
        hasEllipsis = true;

      indices.Add(new DestructuredArrayExpression.Index(name.Contents, slice));
    } while (parser.MatchAndTake(TokenType.Comma));

    parser.Take(TokenType.RightSquare);

    return indices;
  }
}
