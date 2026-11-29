using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// Mond 字节码操作码列表：涵盖栈操作、常量与变量读写、运算、调用/闭包、跳转，
/// 以及 >= DebugInfo 的调试伪指令；伪指令不写入最终字节码。
/// </summary>
internal enum InstructionType : byte {
  Dup,
  Dup2,
  Drop,
  Swap,
  Swap1For2, // duplicates, drop, swaps

  LdUndef,
  LdNull, // load undefined/null constant
  LdTrue,
  LdFalse, // load true/false constant
  LdNum,
  LdStr, // load number/string constant
  LdGlobal,
  LdGlobalFld, // load global object, load field from global object

  LdLocF,
  StLocF, // load/store local in current frame
  LdArgF,
  StArgF, // load/store args in current frame
  LdFld,
  StFld, // load/store field
  LdArr,
  StArr, // load/store array
  LdArrF,
  StArrF, // load/store to static index of array in current frame
  LdUp,
  LdUpValue,
  StUpValue, // load upvalue array, load/store upvalues (variables captured by closures)
  SeqResume,
  SeqSuspend, // load/store current frame stack and evals for sequences

  NewObject,
  NewArray, // create object/array
  Slice, // slice array

  Add,
  Sub,
  Mul,
  Div,
  Mod,
  Exp, // math
  AddC,
  SubC,
  MulC,
  DivC,
  ModC,
  ExpC, // math with a number constant as the right operand
  Neg, // negate
  Eq,
  Neq,
  Gt,
  Gte,
  Lt,
  Lte, // comparison operators
  Not, // logical not

  In,
  NotIn, // contains, !contains

  BitLShift,
  BitRShift, // bitwise shift
  BitAnd,
  BitOr,
  BitXor, // bitwise and, bitwise or, bitwise xor
  BitNot, // bitwise not (one's compliment)

  Closure, // make function closure
  Enter,
  Ret, // push locals/begin function, pop locals and return from function
  VarArgs, // setup variable length args
  Call,
  InstanceCall, // call function, call a field = x.y(z) -> x.y(x, z), but only evaluate x once
  CallVoid,
  InstanceCallVoid, // call/instance call, discarding the result instead of pushing it
  TailCall, // tail call function, discarding the current frame instead of pushing a new one

  Jmp, // jump unconditionally
  JmpTrueP,
  JmpFalseP, // jump if peek() == true/false
  JmpTrue,
  JmpFalse, // jump if pop() == true/false
  JmpTable, // jump to one of multiple locations

  IncF,
  DecF, // increment/decrement local in current frame
  AddLocF,
  SubLocF, // math applied in place to a local in the current frame
  AddFld,
  SubFld, // math applied in place to a field of an object

  Breakpoint, // break if a debugger is attached
  DebugCheckpoint, // break if a debugger is attached and wants to break here

  // ----------------- //

  // 200 以上只用于编译阶段，不占用最终字节码槽位
  Label = 200, // label binding

  DebugInfo, // debug info (shouldn't be used)
  Function, // debug info
  Position, // debug info
  Statement, // debug info
  Scope // debug info
}

/// <summary>
/// 一条待编码的指令：保存操作码、只读操作数列表和补丁后的字节偏移。
/// 标签与调试伪指令同样用该类型表示，由 Length/Write 决定是否真正落盘。
/// </summary>
internal sealed class Instruction {
  private int _offset;

  public InstructionType Type { get; }
  public ReadOnlyCollection<IInstructionOperand> Operands { get; }

  public Instruction(InstructionType type, params IInstructionOperand[] operands) {
    Type = type;
    Operands = new ReadOnlyCollection<IInstructionOperand>(operands);
  }

  /// <summary>
  /// 补丁后的字节码偏移；设置标签指令的 Offset 时会同步绑定其跳转目标位置。
  /// </summary>
  public int Offset {
    get => _offset;
    set {
      if (Type == InstructionType.Label) {
        var label = (LabelOperand)Operands[0];
        label.Position = value;
      }

      _offset = value;
    }
  }

  /// <summary>
  /// 指令占用的 int 槽位数；标签和调试伪指令为 0，真实指令至少占 1 个槽位。
  /// 取所有操作数的最大长度以兼容操作数的紧凑首值编码。
  /// </summary>
  public int Length {
    get {
      if (Type == InstructionType.Label ||
          Type >= InstructionType.DebugInfo)
        return 0;

      return Math.Max(Operands.Sum(o => o.Length), 1);
    }
  }

  public void Print() {
    if (Type == InstructionType.Label)
      Console.ForegroundColor = ConsoleColor.DarkGreen;
    else if (Type >= InstructionType.DebugInfo)
      Console.ForegroundColor = ConsoleColor.DarkYellow;

    Console.Write("{0:X4} {1,-15} ", Offset, Type.ToString().ToLower());

    foreach (var operand in Operands) operand.Print();

    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Gray;
  }

  /// <summary>
  /// 将指令写入字节码缓冲区：首个操作数与指令类型合并为一个 int，其余操作数各占一个首值槽位。
  /// 标签和调试伪指令直接跳过。
  /// </summary>
  public void Write(BytecodeWriter writer) {
    if (Type == InstructionType.Label ||
        Type >= InstructionType.DebugInfo)
      return;

    var firstOperand = Operands.FirstOrDefault();
    writer.Write(Type, firstOperand?.FirstValue ?? 0);
    firstOperand?.Write(writer);

    foreach (var operand in Operands.Skip(1)) {
      writer.Write(operand.FirstValue);
      operand.Write(writer);
    }
  }
}
