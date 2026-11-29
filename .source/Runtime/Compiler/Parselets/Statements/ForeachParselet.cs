using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析 foreach 语句：支持普通标识符、对象解构和数组解构三种迭代变量形式。
/// 循环体作为独立作用域；迭代源表达式在循环开始时求值一次。
/// </summary>
internal class ForeachParselet : IStatementParselet {
  /// <summary>
  /// 消费 foreach (var ... in expr) 头部并解析循环体，构造迭代节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">foreach 关键字 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，置 false 表示块语句不需要分号。</param>
  /// <returns>foreach 循环节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;

    parser.Take(TokenType.LeftParen);
    var varToken = parser.Take(TokenType.Var);
    Token inToken;
    Expression declaration;
    Expression expression;
    ScopeExpression block;

    // { 开头表示对象解构：字段名可通过冒号指定别名
    if (parser.MatchAndTake(TokenType.LeftBrace)) {
      var fields = VarParselet.ParseObjectDestructuring(parser);
      inToken = parser.Take(TokenType.In);

      expression = parser.ParseExpression();
      declaration = new DestructuredObjectExpression(varToken, fields, null, false);

      parser.Take(TokenType.RightParen);
      block = new ScopeExpression(parser.ParseBlock());

      // 解构形式使用固定占位名，实际绑定由解构节点描述
      return new ForeachExpression(token, inToken, "input", expression, block, declaration);
    }

    // [ 开头表示数组解构：其中可含 ... 切片绑定
    if (parser.MatchAndTake(TokenType.LeftSquare)) {
      var indices = VarParselet.ParseArrayDestructuring(parser);
      inToken = parser.Take(TokenType.In);

      expression = parser.ParseExpression();
      declaration = new DestructuredArrayExpression(varToken, indices, null, false);

      parser.Take(TokenType.RightParen);
      block = new ScopeExpression(parser.ParseBlock());

      // 解构形式使用固定占位名，实际绑定由解构节点描述
      return new ForeachExpression(token, inToken, "input", expression, block, declaration);
    }

    // 普通形式：单个循环变量绑定当前迭代项
    var identifier = parser.Take(TokenType.Identifier).Contents;

    inToken = parser.Take(TokenType.In);
    expression = parser.ParseExpression();

    parser.Take(TokenType.RightParen);

    block = new ScopeExpression(parser.ParseBlock());

    return new ForeachExpression(token, inToken, identifier, expression, block);
  }
}
