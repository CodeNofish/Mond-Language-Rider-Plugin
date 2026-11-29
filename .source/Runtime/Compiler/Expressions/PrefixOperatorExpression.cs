using System;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 前缀运算符表达式：包括 ++/--、一元负号、逻辑非和按位取反。
/// 对可存储目标执行“读—运算—写回”，并在结果未被使用时优先采用就地更新指令。
/// </summary>
internal class PrefixOperatorExpression : Expression {
  /// <summary>
  /// 前缀运算符类型。
  /// </summary>
  public TokenType Operation { get; }

  /// <summary>
  /// 运算符右侧的操作数。
  /// </summary>
  public Expression Right { get; private set; }

  /// <summary>
  /// 构造前缀运算节点。
  /// </summary>
  public PrefixOperatorExpression(Token token, Expression right)
    : base(token) {
    Operation = token.Type;
    Right = right;
  }

  /// <summary>
  /// 按运算符分派：增减目标支持就地更新，其他一元运算直接生成 UnaryOperation 指令。
  /// </summary>
  /// <remarks>
  /// 只有通用读改写路径需要把结果写回目标，写回前必须验证 Right 实现 IStorableExpression。
  /// </remarks>
  /// <returns>结果被使用为 1，否则为 0。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;
    // 标记是否需要走“读—运算—写回”的通用路径
    var isAssignment = false;
    var needResult = Parent is not IBlockExpression;

    switch (Operation) {
    case TokenType.Increment:
      if (!needResult && Right is IdentifierExpression incIdentExpr &&
          incIdentExpr.SupportsLocalCompoundAssign(context, out var incOperand)) {
        context.Position(Token); // debug info
        stack += context.IncrementF(incOperand);
        break;
      }

      if (!needResult && Right is FieldExpression incFieldExpr &&
          incFieldExpr.Left is not GlobalExpression) {
        stack += incFieldExpr.Left.Compile(context);
        stack += context.Load(context.Number(1));

        context.Position(Token); // debug info
        stack += context.BinaryOperationField(TokenType.Add, context.String(incFieldExpr.Name));
        break;
      }

      stack += Right.Compile(context);
      stack += context.Load(context.Number(1));

      context.Position(Token); // debug info
      stack += context.BinaryOperation(TokenType.Add);
      // 通用路径算出的新值需要回写到目标
      isAssignment = true;
      break;

    case TokenType.Decrement:
      if (!needResult && Right is IdentifierExpression decIdentExpr &&
          decIdentExpr.SupportsLocalCompoundAssign(context, out var decOperand)) {
        context.Position(Token); // debug info
        stack += context.DecrementF(decOperand);
        break;
      }

      if (!needResult && Right is FieldExpression decFieldExpr &&
          decFieldExpr.Left is not GlobalExpression) {
        stack += decFieldExpr.Left.Compile(context);
        stack += context.Load(context.Number(1));

        context.Position(Token); // debug info
        stack += context.BinaryOperationField(TokenType.Subtract, context.String(decFieldExpr.Name));
        break;
      }

      stack += Right.Compile(context);
      stack += context.Load(context.Number(1));

      context.Position(Token); // debug info
      stack += context.BinaryOperation(TokenType.Subtract);
      // 通用路径算出的新值需要回写到目标
      isAssignment = true;
      break;

    case TokenType.Subtract:
    case TokenType.Not:
    case TokenType.BitNot:
      stack += Right.Compile(context);

      context.Position(Token); // debug info
      stack += context.UnaryOperation(Operation);
      break;

    default:
      throw new NotSupportedException();
    }

    if (isAssignment) {
      if (Right is not IStorableExpression storable)
        throw new MondCompilerException(this, CompilerError.LeftSideMustBeStorable);

      if (needResult)
        stack += context.Dup();

      stack += storable.CompilePreLoadStore(context, 1);
      stack += storable.CompileStore(context);
    }

    CheckStack(stack, needResult ? 1 : 0);
    return stack;
  }

  /// <summary>
  /// 递归简化操作数；数值常量的一元负号与按位取反在编译期折叠为新的数值节点。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Right = Right.Simplify(context);

    if (Operation == TokenType.Subtract)
      if (Right is NumberExpression number) {
        var token = new Token(Right.Token, TokenType.Number, null);
        return new NumberExpression(token, -number.Value);
      }

    if (Operation == TokenType.BitNot)
      if (Right is NumberExpression number) {
        var token = new Token(Right.Token, TokenType.Number, null);
        return new NumberExpression(token, ~(int)number.Value);
      }

    return this;
  }

  /// <summary>
  /// 设置父节点，并把操作数的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Right.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按前缀运算节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
