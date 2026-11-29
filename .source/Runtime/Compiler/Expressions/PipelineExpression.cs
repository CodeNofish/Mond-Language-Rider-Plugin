using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 管道表达式 a |&gt; f(b)：编译期改写为 f(a, b) 调用，左侧成为首个实参，
/// 从而复用普通调用和尾调用设施，无需在 VM 中引入额外的管道语义。
/// </summary>
internal class PipelineExpression : Expression {
  /// <summary>
  /// 管道左侧表达式，改写后作为第一个实参。
  /// </summary>
  public Expression Left { get; private set; }

  /// <summary>
  /// 管道右侧表达式，必须是调用表达式。
  /// </summary>
  public Expression Right { get; private set; }

  /// <summary>
  /// 以左侧表达式的起点作为整体起点。
  /// </summary>
  public override Token StartToken => Left.StartToken;

  /// <summary>
  /// 构造管道节点。
  /// </summary>
  public PipelineExpression(Token token, Expression left, Expression right)
    : base(token) {
    Left = left;
    Right = right;
  }

  /// <summary>
  /// 校验右侧为调用后，构造“左侧作为首参”的新 CallExpression 并复用其编译逻辑。
  /// 前置条件：右侧必须是调用节点，否则抛 PipelineNeedsCall 编译错误。
  /// </summary>
  public override int Compile(FunctionContext context) {
    var callExpression = Right as CallExpression;
    if (callExpression == null)
      throw new MondCompilerException(this, CompilerError.PipelineNeedsCall);

    // 用左括号 Token 构造新调用节点，左侧表达式成为第一个实参
    var token = new Token(callExpression.Token, TokenType.LeftParen, null);
    var transformedArgs = Enumerable.Repeat(Left, 1).Concat(callExpression.Arguments).ToList();
    var transformedCall = new CallExpression(token, callExpression.Method, transformedArgs);

    return transformedCall.Compile(context);
  }

  /// <summary>
  /// 递归简化管道两侧节点。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Left = Left.Simplify(context);
    Right = Right.Simplify(context);

    return this;
  }

  /// <summary>
  /// 设置父节点，并把管道两侧的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Left.SetParent(this);
    Right.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按管道节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
