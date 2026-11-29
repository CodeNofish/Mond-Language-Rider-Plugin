using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 语句块容器：按源码顺序编译一组表达式，并丢弃每条语句的求值结果，保证块的净栈变化为 0。
/// 实现 <see cref="IBlockExpression"/> 让子表达式知道自己的值会被丢弃，从而启用就地更新优化。
/// </summary>
internal class BlockExpression : Expression, IBlockExpression {
  /// <summary>
  /// 块内语句的只读列表，顺序即执行顺序。
  /// </summary>
  public ReadOnlyCollection<Expression> Statements { get; private set; }

  /// <summary>
  /// 用指定 Token 构造语句块；Token 为空时从首条语句推断位置信息。
  /// </summary>
  public BlockExpression(Token token, IList<Expression> statements)
    : base(token) {
    if (token == null) {
      if (statements.Count == 0)
        Token = new Token(null, -1, -1, TokenType.Eof, null);
      else
        Token = statements.First().StartToken;
    }

    if (Token.FileName == null) {
      var fileNameToken = statements.Select(e => e.Token).FirstOrDefault(t => t.FileName != null);

      if (fileNameToken != null)
        Token = new Token(fileNameToken.FileName, Token.Line, Token.Column, Token.Type, Token.Contents);
    }

    Statements = new ReadOnlyCollection<Expression>(statements);

    if (Statements.Count > 0)
      EndToken = Statements.Last().EndToken;
  }

  /// <summary>
  /// 由语句列表构造块，Token 与源码位置从列表内容自动推断。
  /// </summary>
  public BlockExpression(IList<Expression> statements)
    : this(null, statements) { }

  /// <summary>
  /// 逐条编译语句，并立即丢弃其求值结果；块本身始终返回 0，保证不向外层泄漏栈值。
  /// </summary>
  public override int Compile(FunctionContext context) {
    foreach (var expression in Statements) {
      // 语句型节点且没有子语句时标记边界，方便调试器映射到源码语句
      var statement = expression as IStatementExpression;
      if (statement == null || !statement.HasChildren)
        context.Statement(expression);

      var stack = expression.Compile(context);

      // 表达式语句的返回值对外不可见，立即出栈避免累积造成栈溢出
      while (stack > 0) {
        context.Drop();
        stack--;
      }
    }

    return 0;
  }

  /// <summary>
  /// 递归简化块内每条语句。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Statements = Statements
      .Select(s => s.Simplify(context))
      .ToList()
      .AsReadOnly();

    return this;
  }

  /// <summary>
  /// 设置父节点，并把块内每条语句的父节点指向本块。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    foreach (var statement in Statements) statement.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按语句块节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
