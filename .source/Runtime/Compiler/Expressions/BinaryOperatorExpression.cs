using System;
using System.Collections.Generic;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 二元运算表达式，涵盖算术、位运算、比较、逻辑短路以及 += 等复合赋值。
/// 编译期会对常量运算做折叠，并在结果未被使用时为局部变量和字段生成就地更新指令。
/// </summary>
internal class BinaryOperatorExpression : Expression {
  /// <summary>
  /// 运算符 Token 类型，同时决定是否为赋值类运算。
  /// </summary>
  public TokenType Operation { get; }

  /// <summary>
  /// 左操作数；赋值运算时它必须是可存储位置。
  /// </summary>
  public Expression Left { get; private set; }

  /// <summary>
  /// 右操作数；复合赋值时会作为运算的右值再次使用。
  /// </summary>
  public Expression Right { get; private set; }

  /// <summary>
  /// 以左操作数的起点作为整个表达式的源码起点。
  /// </summary>
  public override Token StartToken => Left.StartToken;

  /// <summary>
  /// 构造二元运算节点，Token 类型即运算符。
  /// </summary>
  public BinaryOperatorExpression(Token token, Expression left, Expression right)
    : base(token) {
    Operation = token.Type;
    Left = left;
    Right = right;
  }

  /// <summary>
  /// 生成二元运算字节码。赋值运算优先走就地更新路径，&& 和 || 生成短路跳转。
  /// </summary>
  /// <remarks>
  /// 结果未被使用时（父节点是语句块），局部变量与普通对象字段会改用专用复合赋值指令，
  /// 省去一次读回；右侧含用户代码或可能被右侧观察的字段则回退到通用读改写流程。
  /// </remarks>
  /// <returns>结果被使用为 1，否则为 0。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;

    // 复合赋值先映射到真实运算符，便于复用同一套二元运算指令
    var isAssignOperation = _assignMap.TryGetValue(Operation, out var assignOperation);

    if (IsAssign) {
      // 赋值左值必须可存储，否则生成无效字节码前先报错
      var storable = Left as IStorableExpression;
      if (storable == null)
        throw new MondCompilerException(this, CompilerError.LeftSideMustBeStorable);

      // 位于语句块中时赋值结果无人使用，可省略最后一次回读
      var needResult = !(Parent is IBlockExpression);

      if (isAssignOperation) {
        // when the result is unused and the target is a plain local we can apply the
        // operation to it in place, skipping the load and store around it
        if (!needResult &&
            Left is IdentifierExpression identExpr &&
            FunctionContext.HasLocalBinaryOperation(assignOperation) &&
            identExpr.SupportsLocalCompoundAssign(context, out var local) &&
            !IdentifierMutationVisitor.Mutates(Right, identExpr.Name)) {
          stack += Right.Compile(context);

          context.Position(Token); // debug info
          stack += context.BinaryOperationLocal(assignOperation, local);

          CheckStack(stack, 0);
          return stack;
        }

        // the same applies to fields of an object, as long as evaluating the right side
        // cannot run code that observes the field before we read it
        if (!needResult &&
            Left is FieldExpression fieldExpr &&
            fieldExpr.Left is not GlobalExpression &&
            FunctionContext.HasFieldBinaryOperation(assignOperation) &&
            SideEffectFreeExpression.Check(Right, context)) {
          stack += fieldExpr.Left.Compile(context);
          stack += Right.Compile(context);

          context.Position(Token); // debug info
          stack += context.BinaryOperationField(assignOperation, context.String(fieldExpr.Name));

          CheckStack(stack, 0);
          return stack;
        }

        int preTotal;
        var preTimes = needResult ? 3 : 2;

        stack += preTotal = storable.CompilePreLoadStore(context, preTimes);

        stack += storable.CompileLoad(context);
        stack += CompileOperation(context, assignOperation);

        switch (preTotal / preTimes) {
        case 0:
          break;
        case 1:
          stack += context.Swap();
          break;
        case 2:
          stack += context.Swap1For2();
          break;
        default:
          throw new NotSupportedException();
        }

        stack += storable.CompileStore(context);

        if (needResult)
          stack += storable.CompileLoad(context);
      } else {
        stack += Right.Compile(context);

        if (needResult)
          stack += context.Dup();

        stack += storable.CompilePreLoadStore(context, 1);
        stack += storable.CompileStore(context);
      }

      CheckStack(stack, needResult ? 1 : 0);
      return stack;
    }

    // 逻辑或：左侧为真时保留该值并跳过右侧，避免右侧副作用被执行
    if (Operation == TokenType.ConditionalOr) {
      var endOr = context.MakeLabel("endOr");
      stack += Left.Compile(context);
      stack += context.JumpTruePeek(endOr);
      stack += context.Drop();
      stack += Right.Compile(context);
      stack += context.Bind(endOr);

      CheckStack(stack, 1);
      return stack;
    }

    // 逻辑与：左侧为假时保留该值并跳过右侧
    if (Operation == TokenType.ConditionalAnd) {
      var endAnd = context.MakeLabel("endAnd");
      stack += Left.Compile(context);
      stack += context.JumpFalsePeek(endAnd);
      stack += context.Drop();
      stack += Right.Compile(context);
      stack += context.Bind(endAnd);

      CheckStack(stack, 1);
      return stack;
    }

    stack += Left.Compile(context);
    stack += CompileOperation(context, Operation);

    CheckStack(stack, 1);
    return stack;
  }

  /// <summary>
  /// 编译运算本身：右操作数为数值字面量时使用带常量的专用指令，减少一次运行时装载。
  /// </summary>
  private int CompileOperation(FunctionContext context, TokenType operation) {
    if (Right is NumberExpression rightNumber && FunctionContext.HasConstBinaryOperation(operation)) {
      var operand = context.Number(rightNumber.Value);

      context.Position(Token); // debug info
      return context.BinaryOperation(operation, operand);
    }

    var stack = Right.Compile(context);

    context.Position(Token); // debug info
    stack += context.BinaryOperation(operation);

    return stack;
  }

  /// <summary>
  /// 递归简化两侧：数值常量运算与字符串常量拼接在编译期折叠为新的字面量节点。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Left = Left.Simplify(context);
    Right = Right.Simplify(context);

    if (_simplifyMap.TryGetValue(Operation, out var simplifyOp)) {
      var leftNum = Left as NumberExpression;
      var rightNum = Right as NumberExpression;

      if (leftNum != null && rightNum != null) {
        var result = simplifyOp(leftNum.Value, rightNum.Value);
        return new NumberExpression(Token, result) { EndToken = EndToken };
      }
    }

    if (Operation == TokenType.Add) {
      var leftStr = Left as StringExpression;
      var rightStr = Right as StringExpression;

      if (leftStr != null && rightStr != null) {
        var result = leftStr.Value + rightStr.Value;
        return new StringExpression(Token, result) { EndToken = EndToken };
      }
    }

    return this;
  }

  /// <summary>
  /// 设置父节点，并把左右操作数的父节点指向本运算节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Left.SetParent(this);
    Right.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按二元运算节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }

  /// <summary>
  /// 当前运算符是否为普通赋值或复合赋值。
  /// </summary>
  public bool IsAssign => Operation == TokenType.Assign || _assignMap.ContainsKey(Operation);

  // 复合赋值运算符到基础运算符的映射
  private static readonly Dictionary<TokenType, TokenType> _assignMap;
  private static readonly Dictionary<TokenType, Func<double, double, double>> _simplifyMap;

  /// <summary>
  /// 一次性初始化复合赋值映射表和常量折叠运算表，避免每次构造表达式时重复分配。
  /// </summary>
  static BinaryOperatorExpression() {
    _assignMap = new Dictionary<TokenType, TokenType> {
      { TokenType.AddAssign, TokenType.Add },
      { TokenType.SubtractAssign, TokenType.Subtract },
      { TokenType.MultiplyAssign, TokenType.Multiply },
      { TokenType.DivideAssign, TokenType.Divide },
      { TokenType.ModuloAssign, TokenType.Modulo },
      { TokenType.ExponentAssign, TokenType.Exponent },
      { TokenType.BitLeftShiftAssign, TokenType.BitLeftShift },
      { TokenType.BitRightShiftAssign, TokenType.BitRightShift },
      { TokenType.BitAndAssign, TokenType.BitAnd },
      { TokenType.BitOrAssign, TokenType.BitOr },
      { TokenType.BitXorAssign, TokenType.BitXor }
    };

    _simplifyMap = new Dictionary<TokenType, Func<double, double, double>> {
      { TokenType.Add, (x, y) => x + y },
      { TokenType.Subtract, (x, y) => x - y },
      { TokenType.Multiply, (x, y) => x * y },
      { TokenType.Divide, (x, y) => x / y },
      { TokenType.Modulo, (x, y) => x % y },
      { TokenType.Exponent, Math.Pow },
      { TokenType.BitLeftShift, (x, y) => (int)x << (int)y },
      { TokenType.BitRightShift, (x, y) => (int)x >> (int)y },
      { TokenType.BitAnd, (x, y) => (int)x & (int)y },
      { TokenType.BitOr, (x, y) => (int)x | (int)y },
      { TokenType.BitXor, (x, y) => (int)x ^ (int)y }
    };
  }
}
