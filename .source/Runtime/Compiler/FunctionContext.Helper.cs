using System;
using System.Collections.Generic;
using Fishwork.Mond.Compiler.Expressions;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 函数编译上下文（指令辅助声明）：把表达式编译器需要的栈操作封装成指令发射方法。
/// 每个方法的 int 返回值表示执行后相对栈深度的净变化，供调用方维护栈平衡；
/// 带调试信息的指令会按 MondCompilerOptions.DebugInfo 分级跳过。
/// </summary>
internal partial class FunctionContext {
  /// <summary>
  /// 在 StackTrace 及以上级别记录函数入口地址，用于构造调用栈。
  /// </summary>
  public void Function(string functionName) {
    if (Compiler.Options.DebugInfo < MondDebugInfoLevel.StackTrace)
      return;

    Emit(new Instruction(InstructionType.Function, String(functionName ?? "")));
  }

  /// <summary>
  /// 记录源码行列位置；异常栈回溯会把它映射到对应 token。
  /// </summary>
  public void Position(Token token) {
    if (Compiler.Options.DebugInfo < MondDebugInfoLevel.StackTrace)
      return;

    Emit(new Instruction(InstructionType.Position, new ImmediateOperand(token.Line), new ImmediateOperand(token.Column)));
  }

  /// <summary>
  /// 记录语句区间并发射调试断点检查点；仅 Full 级别需要，且跳过无源码位置的合成表达式。
  /// </summary>
  public void Statement(Token start, Token end) {
    if (Compiler.Options.DebugInfo < MondDebugInfoLevel.Full)
      return;

    // synthetic expressions have no source position and never get a checkpoint, so recording them
    // only shadows the real statement sharing their address - debug info is deduplicated by address
    if (start.Line <= 0 || end.Line <= 0)
      return;

    Emit(new Instruction(InstructionType.Statement, new IInstructionOperand[] {
      new ImmediateOperand(start.Line),
      new ImmediateOperand(start.Column),
      new ImmediateOperand(end.Line),
      new ImmediateOperand(end.Column + end.Contents.Length - 1)
    }));

    Emit(new Instruction(InstructionType.DebugCheckpoint));
  }

  public void Statement(Expression expression) {
    Statement(expression.StartToken, expression.EndToken);
  }

  public int Breakpoint() {
    Emit(new Instruction(InstructionType.Breakpoint));
    return 0;
  }

  public int Bind(LabelOperand label) {
    Emit(new Instruction(InstructionType.Label, label));
    return 0;
  }

  public int LoadUndefined() {
    Emit(new Instruction(InstructionType.LdUndef));
    return 1;
  }

  public int LoadNull() {
    Emit(new Instruction(InstructionType.LdNull));
    return 1;
  }

  public int LoadTrue() {
    Emit(new Instruction(InstructionType.LdTrue));
    return 1;
  }

  public int LoadFalse() {
    Emit(new Instruction(InstructionType.LdFalse));
    return 1;
  }

  /// <summary>
  /// 根据操作数种类发射对应的加载指令：常量走常量池，标识符按全局/当前帧/捕获变量分类寻址。
  /// </summary>
  /// <returns>固定为 1：加载完成后栈顶多出一个值。</returns>
  public int Load(IInstructionOperand operand) {
    if (operand is ConstantOperand<double>) {
      Emit(new Instruction(InstructionType.LdNum, operand));
      return 1;
    }

    if (operand is ConstantOperand<string>) {
      Emit(new Instruction(InstructionType.LdStr, operand));
      return 1;
    }

    if (operand is IdentifierOperand identifier) {
      if (identifier.IsGlobal) {
        // 全局声明在根作用域解析时已经写为全局字段名
        Emit(new Instruction(InstructionType.LdGlobalFld, String(identifier.Name)));
      } else if (identifier.FrameIndex == FrameDepth) {
        if (identifier.IsCaptured)
          Emit(new Instruction(InstructionType.LdArrF,
            new ImmediateOperand(identifier.CaptureArray.Id), new ImmediateOperand(identifier.Id)));
        else if (operand is ArgumentIdentifierOperand)
          Emit(new Instruction(InstructionType.LdArgF, new ImmediateOperand(identifier.Id)));
        else
          Emit(new Instruction(InstructionType.LdLocF, new ImmediateOperand(identifier.Id)));
      } else if (identifier.IsCaptured) {
        // 跨帧捕获：通过词法深度定位外层闭包数组，再按下标取值
        Emit(new Instruction(InstructionType.LdUpValue,
          new ImmediateOperand(identifier.Scope.LexicalDepth), new ImmediateOperand(identifier.Id)));
      } else {
        throw new InvalidOperationException();
      }

      return 1;
    }

    throw new NotSupportedException();
  }

  public int LoadGlobal() {
    Emit(new Instruction(InstructionType.LdGlobal));
    return 1;
  }

  public int LoadGlobalField(ConstantOperand<string> operand) {
    Emit(new Instruction(InstructionType.LdGlobalFld, operand));
    return 1;
  }

  public int LoadField(ConstantOperand<string> operand) {
    Emit(new Instruction(InstructionType.LdFld, operand));
    return -1 + 1;
  }

  public int LoadArray() {
    Emit(new Instruction(InstructionType.LdArr));
    return -2 + 1;
  }

  /// <summary>
  /// 发射标识符写入指令；选择局部、参数、捕获数组还是 upvalue 与 Load 的寻址规则一致。
  /// 全局变量只读，不能通过此方法赋值。
  /// </summary>
  /// <returns>-1：消费栈顶的一个值。</returns>
  public int Store(IdentifierOperand operand) {
    if (operand.IsGlobal)
      // should always be readonly
      throw new InvalidOperationException();

    if (operand.FrameIndex == FrameDepth) {
      if (operand.IsCaptured)
        Emit(new Instruction(InstructionType.StArrF,
          new ImmediateOperand(operand.CaptureArray.Id), new ImmediateOperand(operand.Id)));
      else if (operand is ArgumentIdentifierOperand)
        Emit(new Instruction(InstructionType.StArgF, new ImmediateOperand(operand.Id)));
      else
        Emit(new Instruction(InstructionType.StLocF, new ImmediateOperand(operand.Id)));
    } else if (operand.IsCaptured) {
      Emit(new Instruction(InstructionType.StUpValue, new ImmediateOperand(operand.Scope.LexicalDepth), new ImmediateOperand(operand.Id)));
    } else {
      throw new InvalidOperationException();
    }

    return -1;
  }

  public int StoreField(ConstantOperand<string> operand) {
    Emit(new Instruction(InstructionType.StFld, operand));
    return -2;
  }

  public int StoreArray() {
    Emit(new Instruction(InstructionType.StArr));
    return -3;
  }

  public int SeqSuspend() {
    Emit(new Instruction(InstructionType.SeqSuspend));
    return 0;
  }

  public int SeqResume() {
    Emit(new Instruction(InstructionType.SeqResume));
    return 0;
  }

  public int NewObject() {
    Emit(new Instruction(InstructionType.NewObject));
    return 1;
  }

  public int NewArray(int length) {
    Emit(new Instruction(InstructionType.NewArray, new ImmediateOperand(length)));
    return 1;
  }

  public int Slice() {
    Emit(new Instruction(InstructionType.Slice));
    return -4 + 1;
  }

  public int Dup() {
    Emit(new Instruction(InstructionType.Dup));
    return 1;
  }

  public int Dup2() {
    Emit(new Instruction(InstructionType.Dup2));
    return 2;
  }

  public int Drop() {
    Emit(new Instruction(InstructionType.Drop));
    return -1;
  }

  public int Swap() {
    Emit(new Instruction(InstructionType.Swap));
    return 0;
  }

  public int Swap1For2() {
    Emit(new Instruction(InstructionType.Swap1For2));
    return 0;
  }

  /// <summary>
  /// 发射弹出两个栈顶值并将结果压回的二元运算指令；运算符映射在静态构造时初始化。
  /// </summary>
  /// <returns>-1：两个操作数换成一个结果。</returns>
  public int BinaryOperation(TokenType operation) {
    if (!_binaryOperationMap.TryGetValue(operation, out var type))
      throw new NotSupportedException();

    Emit(new Instruction(type));
    return -2 + 1;
  }

  public static bool HasConstBinaryOperation(TokenType operation) {
    return _binaryOperationConstMap.ContainsKey(operation);
  }

  public int BinaryOperation(TokenType operation, ConstantOperand<double> operand) {
    if (!_binaryOperationConstMap.TryGetValue(operation, out var type))
      throw new NotSupportedException();

    Emit(new Instruction(type, operand));
    return -1 + 1;
  }

  public static bool HasLocalBinaryOperation(TokenType operation) {
    return _binaryOperationLocalMap.ContainsKey(operation);
  }

  /// <summary>
  /// Emits a binary operation which applies the value on the stack directly to a local in the
  /// current frame, so the local does not need to be loaded and stored around the operation.
  /// </summary>
  public int BinaryOperationLocal(TokenType operation, IdentifierOperand local) {
    if (!_binaryOperationLocalMap.TryGetValue(operation, out var type))
      throw new NotSupportedException();

    if (local.FrameIndex != FrameDepth)
      throw new ArgumentException("Cannot use in-place math on out of frame locals");

    Emit(new Instruction(type, new ImmediateOperand(local.Id)));
    return -1;
  }

  public static bool HasFieldBinaryOperation(TokenType operation) {
    return _binaryOperationFieldMap.ContainsKey(operation);
  }

  /// <summary>
  /// Emits a binary operation which applies the value on the stack directly to a field of the
  /// object below it, so the field does not need to be loaded and stored around the operation.
  /// Expects the stack to be [object, value] and leaves nothing behind.
  /// </summary>
  public int BinaryOperationField(TokenType operation, ConstantOperand<string> operand) {
    if (!_binaryOperationFieldMap.TryGetValue(operation, out var type))
      throw new NotSupportedException();

    Emit(new Instruction(type, operand));
    return -2;
  }

  public int UnaryOperation(TokenType operation) {
    if (!_unaryOperationMap.TryGetValue(operation, out var type))
      throw new NotSupportedException();

    Emit(new Instruction(type));
    return -1 + 1;
  }

  public int IncrementF(IdentifierOperand local) {
    if (local.FrameIndex != FrameDepth)
      throw new ArgumentException("Cannot use IncF on out of frame locals");

    Emit(new Instruction(InstructionType.IncF, new ImmediateOperand(local.Id)));
    return 0;
  }

  public int DecrementF(IdentifierOperand local) {
    if (local.FrameIndex != FrameDepth)
      throw new ArgumentException("Cannot use DecF on out of frame locals");

    Emit(new Instruction(InstructionType.DecF, new ImmediateOperand(local.Id)));
    return 0;
  }

  /// <summary>
  /// 构造闭包：先沿作用域链把外层帧或捕获数组压栈，再由 Closure 指令打包成 upvalue 数组。
  /// 标签必须指向已登记的函数入口指令。
  /// </summary>
  public int Closure(LabelOperand label) {
    var callingFrameDepth = FrameDepth;

    var upFrameCount = 0;
    var scope = Scope;
    while (scope != null) {
      if (scope.FrameDepth != callingFrameDepth)
        Emit(new Instruction(InstructionType.LdUp, new ImmediateOperand(scope.LexicalDepth)));
      else if (scope.CaptureArray != null)
        Load(scope.CaptureArray);
      else
        LoadUndefined();

      scope = scope.Previous;
      upFrameCount++;
    }

    if (upFrameCount != Scope.LexicalDepth + 1) throw new InvalidOperationException();

    Emit(new Instruction(InstructionType.Closure, new ImmediateOperand(upFrameCount), label));
    return 1;
  }

  /// <summary>
  /// 发射普通调用；unpackIndices 告诉 VM 哪些实参需要展开数组，discardResult 决定使用 Call 还是 CallVoid。
  /// </summary>
  /// <param name="argumentCount">调用处传入的实参个数（展开前）。</param>
  /// <param name="unpackIndices">需要展开的实参下标列表。</param>
  /// <param name="discardResult">表达式结果未使用时为 true，可省去一次结果压栈。</param>
  public int Call(int argumentCount, List<ImmediateOperand> unpackIndices, bool discardResult = false) {
    Emit(new Instruction(
      discardResult ? InstructionType.CallVoid : InstructionType.Call,
      new ImmediateOperand(argumentCount),
      new ImmediateOperand(unpackIndices.Count),
      new ListOperand<ImmediateOperand>(unpackIndices)));

    return discardResult
      ? -argumentCount - 1 // pop arguments, pop function
      : -argumentCount - 1 + 1; // pop arguments, pop function, push result
  }

  /// <summary>
  /// 发射尾调用：复用当前栈帧跳转到目标函数，避免递归调用增长调用栈。
  /// 只能在返回值直接作为函数结果的位置使用。
  /// </summary>
  public int TailCall(int argumentCount, LabelOperand label, List<ImmediateOperand> unpackIndices) {
    Emit(new Instruction(
      InstructionType.TailCall,
      new ImmediateOperand(argumentCount),
      label,
      new ImmediateOperand(unpackIndices.Count),
      new ListOperand<ImmediateOperand>(unpackIndices)));

    return -argumentCount; // pop arguments
  }

  /// <summary>
  /// 发射实例方法调用：只求值一次接收者对象，再按字段名查找并调用，等价于 x.field(x, ...)。
  /// </summary>
  public int InstanceCall(ConstantOperand<string> field, int argumentCount, List<ImmediateOperand> unpackIndices, bool discardResult = false) {
    Emit(new Instruction(
      discardResult ? InstructionType.InstanceCallVoid : InstructionType.InstanceCall,
      field,
      new ImmediateOperand(argumentCount),
      new ImmediateOperand(unpackIndices.Count),
      new ListOperand<ImmediateOperand>(unpackIndices)));

    return discardResult
      ? -argumentCount - 1 // pop arguments, pop instance
      : -argumentCount - 1 + 1; // pop arguments, pop instance, push result
  }

  public int Return() {
    Emit(new Instruction(InstructionType.Ret));
    return -1;
  }

  public int Jump(LabelOperand label) {
    Emit(new Instruction(InstructionType.Jmp, label));
    return 0;
  }

  public int JumpTrue(LabelOperand label) {
    Emit(new Instruction(InstructionType.JmpTrue, label));
    return -1;
  }

  public int JumpFalse(LabelOperand label) {
    Emit(new Instruction(InstructionType.JmpFalse, label));
    return -1;
  }

  /// <summary>
  /// 按栈顶值是否为真跳转但不弹出它，用于循环条件判断后仍需复用该值的场景。
  /// </summary>
  public int JumpTruePeek(LabelOperand label) {
    Emit(new Instruction(InstructionType.JmpTrueP, label));
    return 0;
  }

  /// <summary>
  /// 按栈顶值是否为假跳转但不弹出它，与 JumpTruePeek 配合实现短路求值。
  /// </summary>
  public int JumpFalsePeek(LabelOperand label) {
    Emit(new Instruction(InstructionType.JmpFalseP, label));
    return 0;
  }

  /// <summary>
  /// 发射跳转表：start 是 case 值的最小值，labels 按下标顺序对应各 case 分支。
  /// 标签数量延迟到写入字节码时确定，避免遍历时重复构建。
  /// </summary>
  public int JumpTable(int start, List<LabelOperand> labels) {
    var startOp = new ImmediateOperand(start);

    var count = new DeferredOperand<ImmediateOperand>(() =>
      new ImmediateOperand(labels.Count));

    var list = new ListOperand<LabelOperand>(labels);

    Emit(new Instruction(InstructionType.JmpTable, startOp, count, list));
    return -1;
  }

  private static Dictionary<TokenType, InstructionType> _binaryOperationMap;
  private static Dictionary<TokenType, InstructionType> _binaryOperationConstMap;
  private static Dictionary<TokenType, InstructionType> _binaryOperationLocalMap;
  private static Dictionary<TokenType, InstructionType> _binaryOperationFieldMap;
  private static Dictionary<TokenType, InstructionType> _unaryOperationMap;

  // 运算分四类：通用、常量右操作数、原地更新局部变量、原地更新字段。
  // 后三类是性能优化，避免额外的加载/保存指令；不支持的运算符会在发射时报错。
  static FunctionContext() {
    _binaryOperationMap = new Dictionary<TokenType, InstructionType> {
      { TokenType.Add, InstructionType.Add },
      { TokenType.Subtract, InstructionType.Sub },
      { TokenType.Multiply, InstructionType.Mul },
      { TokenType.Divide, InstructionType.Div },
      { TokenType.Modulo, InstructionType.Mod },
      { TokenType.Exponent, InstructionType.Exp },

      { TokenType.BitLeftShift, InstructionType.BitLShift },
      { TokenType.BitRightShift, InstructionType.BitRShift },
      { TokenType.BitAnd, InstructionType.BitAnd },
      { TokenType.BitOr, InstructionType.BitOr },
      { TokenType.BitXor, InstructionType.BitXor },

      { TokenType.EqualTo, InstructionType.Eq },
      { TokenType.NotEqualTo, InstructionType.Neq },
      { TokenType.GreaterThan, InstructionType.Gt },
      { TokenType.GreaterThanOrEqual, InstructionType.Gte },
      { TokenType.LessThan, InstructionType.Lt },
      { TokenType.LessThanOrEqual, InstructionType.Lte },
      { TokenType.In, InstructionType.In },
      { TokenType.NotIn, InstructionType.NotIn }
    };

    _binaryOperationConstMap = new Dictionary<TokenType, InstructionType> {
      { TokenType.Add, InstructionType.AddC },
      { TokenType.Subtract, InstructionType.SubC },
      { TokenType.Multiply, InstructionType.MulC },
      { TokenType.Divide, InstructionType.DivC },
      { TokenType.Modulo, InstructionType.ModC },
      { TokenType.Exponent, InstructionType.ExpC }
    };

    _binaryOperationLocalMap = new Dictionary<TokenType, InstructionType> {
      { TokenType.Add, InstructionType.AddLocF },
      { TokenType.Subtract, InstructionType.SubLocF }
    };

    _binaryOperationFieldMap = new Dictionary<TokenType, InstructionType> {
      { TokenType.Add, InstructionType.AddFld },
      { TokenType.Subtract, InstructionType.SubFld }
    };

    _unaryOperationMap = new Dictionary<TokenType, InstructionType> {
      { TokenType.Subtract, InstructionType.Neg },
      { TokenType.BitNot, InstructionType.BitNot },

      { TokenType.Not, InstructionType.Not }
    };
  }
}
