using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Fishwork.Mond.Compiler;
using Fishwork.Mond.Debugger;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// Mond 字节码虚拟机：加载并执行编译后的 MondProgram，负责指令分发、函数调用、元方法分派和栈管理。
/// 解释器状态（调用栈、局部变量帧、求值栈）在 Machine.Stacks.cs 中维护，调试能力在 NO_DEBUG 编译符号下可完全剥离。
/// </summary>
internal partial class Machine {
  private readonly MondState _state;
  // 频繁使用的临时数组（实参、局部变量帧）从这里租借，避免每次调用都分配数组。
  private readonly ArrayPool<MondValue> _arrayPool = new(32, 16);

  // 脚本可读写的全局对象，所有 MondProgram 共享。
  internal MondValue Global;

#if !NO_DEBUG
  private MondDebugAction _debugAction;
  private int _debugDepth;
  internal MondDebugger Debugger;
#endif

  /// <summary>
  /// 创建绑定到指定脚本状态的虚拟机实例，并初始化全局对象。
  /// 栈存储由无参构造函数一次性分配。
  /// </summary>
  /// <param name="state">提供宿主绑定与元方法分派的脚本状态。</param>
  public Machine(MondState state)
    : this() {
    _state = state;
    Global = MondValue.Object(state);

#if !NO_DEBUG
    _debugAction = MondDebugAction.Run;
    _debugDepth = 0;
    Debugger = null;
#endif
  }

  /// <summary>
  /// 当前正在执行的脚本文件名，取自栈顶调用记录的调试信息；无脚本运行时抛异常。
  /// </summary>
  public string CurrentScript {
    get {
      if (_callStackSize == -1)
        throw new InvalidOperationException("No scripts are running");

      return _callStack[_callStackSize].Program.DebugInfo?.FileName;
    }
  }

  /// <summary>
  /// 加载并执行一个编译好的程序，即从入口函数开始运行并返回其结果。
  /// </summary>
  /// <param name="program">待执行的字节码程序。</param>
  /// <returns>入口函数的返回值。</returns>
  public MondValue Load(MondProgram program) {
    if (program == null)
      throw new ArgumentNullException(nameof(program));

    return Call(program.EntryPoint);
  }

  /// <summary>
  /// 从宿主侧发起一次外部调用：对象会先尝试 __call 元方法，函数则按闭包类型分派。
  /// Mond 闭包会建立入口栈帧并进入主循环；原生闭包直接同步执行委托。
  /// </summary>
  /// <param name="function">被调用的值。</param>
  /// <param name="arguments">实参列表。</param>
  /// <returns>调用结果。</returns>
  public MondValue Call(MondValue function, params Span<MondValue> arguments) {
    if (function.Type == MondValueType.Object) {
      // insert "this" value into argument array
      // 对象调用元方法时把自身放在第 0 个实参位置，使宿主代码能拿到调用者。
      using var argsCopyHandle = _arrayPool.Rent(arguments.Length + 1);
      var argsCopy = argsCopyHandle.Span;
      arguments.CopyTo(argsCopy[1..]);
      argsCopy[0] = function;

      if (function.TryDispatch(Metamethod.Call, out var result, argsCopy))
        return result;
    }

    if (function.Type != MondValueType.Function)
      throw new MondRuntimeException(RuntimeError.ValueNotCallable, function.Type.GetName());

    var closure = function.FunctionValue;

    switch (closure.Type) {
    case ClosureType.Mond:
      var returnAddress = PushCall();
      returnAddress.Initialize(closure.Program, closure.Address, closure, (short)_evalStackSize, true);
      foreach (var arg in arguments) returnAddress.Arguments.Add(arg);

      DebuggerOnCall();
      break;

    case ClosureType.Native:
      return closure.NativeFunction(_state, arguments);

    default:
      throw new NotSupportedException();
    }

    return Run();
  }

  /// <summary>
  /// 虚拟机主循环：按 32 位字取指，高 8 位为操作码，其余位为操作数，通过 switch 分发执行。
  /// 允许重入——元方法或原生函数回调可再次进入 Run；进入/退出时的栈深度快照用于还原现场。
  /// 异常路径会把 CLR 越界异常翻译成脚本层的栈错误、拼接 Mond 调用栈并回滚所有栈游标。
  /// </summary>
  /// <returns>本次运行的返回值；调用仍在进行时由 DoReturn 返回 false 继续循环。</returns>
  private MondValue Run() {
    var functionAddress = PeekCall();
    var program = functionAddress.Program;
    var code = program.Bytecode;

    // 记录进入时的栈深度，作为异常回滚和判断“是否已回到最外层调用”的基准。
    var initialCallDepth = _callStackSize - 1; // "- 1" to not include values pushed by Call()
    var initialLocalDepth = _localStackSize;
    var initialEvalDepth = _evalStackSize;
    var initialEvalDirtyDepth = _evalStackDirtySize;

    // to allow re-entrancy with our ref stack set up we need to preserve the dirty portion of the stack
    // this is because we may have Pop()'d a value to use but then had to run more code (ex. metamethod)
    // 重入时把曾弹出的脏区一并纳入可见范围，避免回调期间对已弹出槽位的引用失效。
    _evalStackSize = initialEvalDirtyDepth;
    _evalStackDirtySize = initialEvalDirtyDepth;

    var ip = functionAddress.Address;

    MondValue[] locals = null;

    try {
      while (true) {
        var opcode = code[ip++];
        var instruction = opcode >> 24;

        //Console.WriteLine($"{ip - 1:X4} {(InstructionType)instruction}");
        switch (instruction) {


        #region Stack Manipulation
        // 栈内元素的复制、丢弃与交换，全部通过 ref 引用就地操作以避免复制 MondValue。

        case (int)InstructionType.Dup: {
          Push(Peek());
          break;
        }

        case (int)InstructionType.Dup2: {
          ref readonly var value2 = ref Peek();
          ref readonly var value1 = ref Peek(1);
          Push(value1);
          Push(value2);
          break;
        }

        case (int)InstructionType.Drop: {
          Pop();
          break;
        }

        case (int)InstructionType.Swap: {
          ref var value1 = ref Peek();
          ref var value2 = ref Peek(1);
          var temp = value1;
          value1 = value2;
          value2 = temp;
          break;
        }

        case (int)InstructionType.Swap1For2: {
          ref var one = ref Peek();
          ref var two2 = ref Peek(1);
          ref var two1 = ref Peek(2);
          var temp = one;
          one = two2;
          two2 = two1;
          two1 = temp;
          break;
        }

        #endregion


        #region Constants
        // 常量与全局变量入栈；常量索引由编译器写入指令的低 24 位。

        case (int)InstructionType.LdUndef: {
          Push(MondValue.Undefined);
          break;
        }

        case (int)InstructionType.LdNull: {
          Push(MondValue.Null);
          break;
        }

        case (int)InstructionType.LdTrue: {
          Push(MondValue.True);
          break;
        }

        case (int)InstructionType.LdFalse: {
          Push(MondValue.False);
          break;
        }

        case (int)InstructionType.LdNum: {
          var index = UnpackFirstOperand(opcode);
          Push(program.Numbers[index]);
          break;
        }

        case (int)InstructionType.LdStr: {
          var index = UnpackFirstOperand(opcode);
          Push(program.Strings[index]);
          break;
        }

        case (int)InstructionType.LdGlobal: {
          Push(Global);
          break;
        }

        case (int)InstructionType.LdGlobalFld: {
          var stringIndex = UnpackFirstOperand(opcode);
          Push(Global[program.Strings[stringIndex]]);
          break;
        }

        #endregion


        #region Storables
        // 局部变量、参数、字段、数组元素及上值的读写；带 F 后缀的指令从操作数直接取索引。

        case (int)InstructionType.LdLocF: {
          var index = UnpackFirstOperand(opcode);
          Push(locals[index]);
          break;
        }

        case (int)InstructionType.StLocF: {
          var index = UnpackFirstOperand(opcode);
          locals[index] = Pop();
          break;
        }

        case (int)InstructionType.LdArgF: {
          var index = UnpackFirstOperand(opcode);
          Push(functionAddress.GetArgument(index));
          break;
        }

        case (int)InstructionType.StArgF: {
          var index = UnpackFirstOperand(opcode);
          functionAddress.SetArgument(index, in Pop());
          break;
        }

        case (int)InstructionType.LdFld: {
          ref var value = ref Peek();
          var stringIndex = UnpackFirstOperand(opcode);
          value = value[program.Strings[stringIndex]];
          break;
        }

        case (int)InstructionType.StFld: {
          ref readonly var obj = ref Pop();
          ref readonly var value = ref Pop();
          var stringIndex = UnpackFirstOperand(opcode);
          obj[program.Strings[stringIndex]] = value;
          break;
        }

        case (int)InstructionType.LdArr: {
          ref readonly var index = ref Pop();
          ref var value = ref Peek();
          value = value[index];
          break;
        }

        case (int)InstructionType.StArr: {
          ref readonly var index = ref Pop();
          ref readonly var array = ref Pop();
          ref readonly var value = ref Pop();
          array[index] = value;
          break;
        }

        case (int)InstructionType.LdArrF: {
          var arrayLocal = UnpackFirstOperand(opcode);
          var arrayIndex = code[ip++];
          ref readonly var array = ref locals[arrayLocal];
          Push(array[arrayIndex]);
          break;
        }

        case (int)InstructionType.StArrF: {
          var arrayLocal = UnpackFirstOperand(opcode);
          var arrayIndex = code[ip++];
          ref readonly var array = ref locals[arrayLocal];
          array[arrayIndex] = Pop();
          break;
        }

        case (int)InstructionType.LdUp: {
          var index = UnpackFirstOperand(opcode);
          var value = functionAddress.Closure.Upvalues[index];
          Push(value);
          break;
        }

        case (int)InstructionType.LdUpValue: {
          var depth = UnpackFirstOperand(opcode);
          var index = code[ip++];
          var value = functionAddress.Closure.Upvalues[depth][index];
          Push(value);
          break;
        }

        case (int)InstructionType.StUpValue: {
          var depth = UnpackFirstOperand(opcode);
          var index = code[ip++];
          var value = Pop();
          functionAddress.Closure.Upvalues[depth][index] = value;
          break;
        }

        case (int)InstructionType.SeqResume: {
          var closure = functionAddress.Closure;
          if (closure.StoredFrame == null) throw new InvalidOperationException();

          // sequences have an `enter` instruction before jumping to the resume point so we need to pop that and then replace with the saved locals
          // 恢复执行时丢弃恢复点新建的空帧，换回挂起时保存的局部变量帧。
          PopLocal(true);
          locals = closure.StoredFrame;
          PushLocal(locals);

          var evals = closure.StoredEvals;
          if (evals != null) {
            // 保存时按出栈顺序压入，这里逆序恢复才能还原原始求值栈顺序。
            for (var i = evals.Count - 1; i >= 0; i--) Push(evals[i]); // TODO: use array

            evals.Clear();
          }

          break;
        }

        case (int)InstructionType.SeqSuspend: {
          var closure = functionAddress.Closure;
          // 挂起序列：把局部变量帧和超出调用基准的求值栈残值一起存入闭包，供下次 SeqResume 重建。
          closure.StoredFrame = locals;

          var initialEvals = _callStackSize >= 0 ? PeekCall().EvalDepth : 0;
          var currentEvals = _evalStackSize;

          if (currentEvals != initialEvals) {
            var evals = closure.StoredEvals ??= new List<MondValue>(); // TODO: use array

            while (currentEvals != initialEvals) {
              evals.Add(Pop()); // TODO: use array
              currentEvals--;
            }
          }

          Push(in MondValue.True);

          if (DoReturn(initialCallDepth, initialEvalDepth, initialEvalDirtyDepth, false, out program,
                out code, out ip, out functionAddress, out locals, out var returnValue))
            return returnValue;

          break;
        }

        #endregion


        #region Object Creation
        // 对象、数组与切片的构造；数组按编译期已知数量预置容量。

        case (int)InstructionType.NewObject: {
          var obj = MondValue.Object(_state);
          Push(obj);
          break;
        }

        case (int)InstructionType.NewArray: {
          var count = UnpackFirstOperand(opcode);
          var array = MondValue.Array();
          array.ArrayValue.Capacity = count;

          for (var i = 0; i < count; i++)
            array.ArrayValue.Add(default);

          Push(array);
          break;
        }

        case (int)InstructionType.Slice: {
          ref readonly var step = ref Pop();
          ref readonly var end = ref Pop();
          ref readonly var start = ref Pop();
          ref var array = ref Peek();
          array = array.Slice(start, end, step);
          break;
        }

        #endregion


        #region Math
        // 算术与位运算：右操作数先出栈，结果写回栈顶左操作数；带 C 后缀使用常量池值。

        case (int)InstructionType.Add: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left += right;
          break;
        }

        case (int)InstructionType.Sub: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left -= right;
          break;
        }

        case (int)InstructionType.Mul: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left *= right;
          break;
        }

        case (int)InstructionType.Div: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left /= right;
          break;
        }

        case (int)InstructionType.Mod: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left %= right;
          break;
        }

        case (int)InstructionType.Exp: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left.Pow(right);
          break;
        }

        // 常量操作数指令：右操作数直接从常量池取，省去一次出栈和一次入栈。
        case (int)InstructionType.AddC: {
          var index = UnpackFirstOperand(opcode);
          ref var left = ref Peek();
          left += program.Numbers[index];
          break;
        }

        case (int)InstructionType.SubC: {
          var index = UnpackFirstOperand(opcode);
          ref var left = ref Peek();
          left -= program.Numbers[index];
          break;
        }

        case (int)InstructionType.MulC: {
          var index = UnpackFirstOperand(opcode);
          ref var left = ref Peek();
          left *= program.Numbers[index];
          break;
        }

        case (int)InstructionType.DivC: {
          var index = UnpackFirstOperand(opcode);
          ref var left = ref Peek();
          left /= program.Numbers[index];
          break;
        }

        case (int)InstructionType.ModC: {
          var index = UnpackFirstOperand(opcode);
          ref var left = ref Peek();
          left %= program.Numbers[index];
          break;
        }

        case (int)InstructionType.ExpC: {
          var index = UnpackFirstOperand(opcode);
          ref var left = ref Peek();
          left = left.Pow(program.Numbers[index]);
          break;
        }

        case (int)InstructionType.AddLocF: {
          var index = UnpackFirstOperand(opcode);
          ref readonly var right = ref Pop();
          locals[index] += right;
          break;
        }

        case (int)InstructionType.SubLocF: {
          var index = UnpackFirstOperand(opcode);
          ref readonly var right = ref Pop();
          locals[index] -= right;
          break;
        }

        case (int)InstructionType.AddFld: {
          var stringIndex = UnpackFirstOperand(opcode);
          ref readonly var right = ref Pop();
          ref readonly var obj = ref Pop();
          ref readonly var field = ref program.Strings[stringIndex];

          if (!obj.TryAddToOwnField(field, right)) {
            // the slow path can run user code, which would clobber the
            // popped stack slots we are holding references to
            // 快路径失败说明字段不在对象自身或涉及元方法，改为普通赋值；先复制值再计算，防止用户代码改写引用的栈槽。
            var objCopy = obj;
            var rightCopy = right;
            objCopy[field] = objCopy[field] + rightCopy;
          }

          break;
        }

        case (int)InstructionType.SubFld: {
          var stringIndex = UnpackFirstOperand(opcode);
          ref readonly var right = ref Pop();
          ref readonly var obj = ref Pop();
          ref readonly var field = ref program.Strings[stringIndex];

          if (!obj.TrySubtractFromOwnField(field, right)) {
            var objCopy = obj;
            var rightCopy = right;
            objCopy[field] = objCopy[field] - rightCopy;
          }

          break;
        }


        case (int)InstructionType.BitLShift: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left.LShift(right);
          break;
        }

        case (int)InstructionType.BitRShift: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left.RShift(right);
          break;
        }

        case (int)InstructionType.BitAnd: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left &= right;
          break;
        }

        case (int)InstructionType.BitOr: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left |= right;
          break;
        }

        case (int)InstructionType.BitXor: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left ^= right;
          break;
        }

        case (int)InstructionType.Neg: {
          ref var value = ref Peek();
          value = -value;
          break;
        }

        case (int)InstructionType.BitNot: {
          ref var value = ref Peek();
          value = ~value;
          break;
        }

        case (int)InstructionType.IncF: {
          var index = UnpackFirstOperand(opcode);
          ref var value = ref locals[index];
          value++;
          break;
        }

        case (int)InstructionType.DecF: {
          var index = UnpackFirstOperand(opcode);
          ref var value = ref locals[index];
          value--;
          break;
        }

        #endregion


        #region Logic
        // 比较与逻辑运算，结果以布尔 MondValue 覆盖栈顶操作数。

        case (int)InstructionType.Eq: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left == right;
          break;
        }

        case (int)InstructionType.Neq: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left != right;
          break;
        }

        case (int)InstructionType.Gt: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left > right;
          break;
        }

        case (int)InstructionType.Gte: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left >= right;
          break;
        }

        case (int)InstructionType.Lt: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left < right;
          break;
        }

        case (int)InstructionType.Lte: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = left <= right;
          break;
        }

        case (int)InstructionType.Not: {
          ref var value = ref Peek();
          value = !value;
          break;
        }

        case (int)InstructionType.In: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = right.Contains(left);
          break;
        }

        case (int)InstructionType.NotIn: {
          ref readonly var right = ref Pop();
          ref var left = ref Peek();
          left = !right.Contains(left);
          break;
        }

        #endregion


        #region Functions
        // 闭包创建、普通/实例调用、尾调用、栈帧进入与返回；函数调用围绕 ReturnAddress 记录展开。

        case (int)InstructionType.Closure: {
          var upvalueCount = UnpackFirstOperand(opcode);
          var address = code[ip++];

          var upvalues = upvalueCount > 0
            ? new MondValue[upvalueCount]
            : Array.Empty<MondValue>();
          // 上值由编译器装箱为单元素数组（cell），只有数组类型才代表真实的捕获变量。
          for (var i = 0; i < upvalueCount; i++) {
            ref readonly var value = ref Pop();
            if (value.Type == MondValueType.Array) upvalues[i] = value;
          }

          Push(new MondValue(new Closure(program, address, upvalues)));
          break;
        }

        case (int)InstructionType.Call: {
          DoCall(UnpackFirstOperand(opcode), ref code, ref ip, ref program, ref functionAddress, ref locals);
          break;
        }

        case (int)InstructionType.CallVoid: {
          DoCall(UnpackFirstOperand(opcode), ref code, ref ip, ref program, ref functionAddress, ref locals, true);
          break;
        }

        case (int)InstructionType.TailCall: {
          var argCount = UnpackFirstOperand(opcode);
          var address = code[ip++];
          var unpackCount = code[ip++];

          List<MondValue> unpackedArgs = null;

          if (unpackCount > 0)
            unpackedArgs = UnpackArgs(code, ref ip, argCount, unpackCount);

          var unpackedArgCount = unpackedArgs?.Count ?? argCount;
          functionAddress.ResizeArguments(unpackedArgCount);

          // replace arguments in current frame
          // 尾调用复用当前返回地址，只替换实参并直接跳转，不增加调用栈深度。
          if (unpackedArgs == null)
            for (var i = unpackedArgCount - 1; i >= 0; i--)
              functionAddress.Arguments[i] = Pop();
          else
            for (var i = 0; i < unpackedArgCount; i++)
              functionAddress.Arguments[i] = unpackedArgs[i];

          // get rid of old locals, because tailcall is a variant of ret
          PopLocal(true);

          functionAddress.EvalDepth = (short)_evalStackSize;
          ip = address;
          break;
        }

        case (int)InstructionType.InstanceCall: {
          var field = program.Strings[UnpackFirstOperand(opcode)];
          var argCount = code[ip++];
          ref var instance = ref Peek(argCount);
          var function = instance[field];
          if (!DoInstanceCall(function, argCount, ref code, ref ip, ref program, ref functionAddress)) throw new MondRuntimeException(RuntimeError.FieldNotCallable, (string)field);
          break;
        }

        case (int)InstructionType.InstanceCallVoid: {
          var field = program.Strings[UnpackFirstOperand(opcode)];
          var argCount = code[ip++];
          ref var instance = ref Peek(argCount);
          var function = instance[field];
          if (!DoInstanceCall(function, argCount, ref code, ref ip, ref program, ref functionAddress, true))
            throw new MondRuntimeException(RuntimeError.FieldNotCallable, (string)field);
          break;
        }


        case (int)InstructionType.Enter: {
          var localCount = UnpackFirstOperand(opcode);

          // 从数组池租借局部变量区，避免每个函数调用都新建数组。
          var newFrame = _arrayPool.RentRaw(localCount);
          PushLocal(newFrame);

          locals = newFrame;
          break;
        }

        case (int)InstructionType.Ret: {
          if (DoReturn(initialCallDepth, initialEvalDepth, initialEvalDirtyDepth, true,
                out program, out code, out ip, out functionAddress, out locals, out var returnValue))
            return returnValue;
          break;
        }

        case (int)InstructionType.VarArgs: {
          var fixedCount = UnpackFirstOperand(opcode);
          functionAddress.SetupVarArgs(fixedCount);
          break;
        }

        #endregion


        #region Branching
        // 跳转与 switch 分派；带 P 后缀的分支保留栈顶布尔值，其余分支会弹出它。

        case (int)InstructionType.Jmp: {
          var address = UnpackFirstOperand(opcode);
          ip = address;
          break;
        }

        case (int)InstructionType.JmpTrueP: {
          var address = UnpackFirstOperand(opcode);

          if (Peek())
            ip = address;

          break;
        }

        case (int)InstructionType.JmpFalseP: {
          var address = UnpackFirstOperand(opcode);

          if (!Peek())
            ip = address;

          break;
        }

        case (int)InstructionType.JmpTrue: {
          var address = UnpackFirstOperand(opcode);

          if (Pop())
            ip = address;

          break;
        }

        case (int)InstructionType.JmpFalse: {
          var address = UnpackFirstOperand(opcode);

          if (!Pop())
            ip = address;

          break;
        }

        case (int)InstructionType.JmpTable: {
          var start = UnpackFirstOperand(opcode);
          var count = code[ip++];
          var endIp = ip + count;

          var value = Pop();
          // switch 分派表只接受落在区间内的整数值，否则跳到表尾的默认分支。
          if (value.Type == MondValueType.Number) {
            var number = (double)value;
            var numberInt = (int)number;

            if (number >= start && number < start + count &&
                Math.Abs(number - numberInt) <= double.Epsilon) {
              ip = code[ip + (numberInt - start)];
              break;
            }
          }

          ip = endIp;
          break;
        }

        #endregion


        // 调试指令仅在非 NO_DEBUG 构建中生效，发布构建会被编译期剔除。
        case (int)InstructionType.Breakpoint: {
#if !NO_DEBUG
          if (Debugger != null) DebuggerBreak(program, locals, functionAddress, ip - 1, initialCallDepth);
#endif
          break;
        }

        case (int)InstructionType.DebugCheckpoint: {
#if !NO_DEBUG
          if (Debugger != null) {
            // ip was already advanced past this instruction, but debug info records
            // statements at the address of the checkpoint itself
            var checkpointAddress = ip - 1;

            var shouldStopAtStmt =
              _debugAction == MondDebugAction.StepInto ||
              (_debugAction == MondDebugAction.StepOver && _debugDepth == 0) ||
              (_debugAction == MondDebugAction.StepOut && _debugDepth < 0);

            var shouldBreak = shouldStopAtStmt || Debugger.ShouldBreak(program, checkpointAddress);

            if (shouldBreak)
              DebuggerBreak(program, locals, functionAddress, checkpointAddress, initialCallDepth);
          }
#endif
          break;
        }

        default:
          throw new MondRuntimeException(RuntimeError.UnhandledOpcode);
        }
      }
    } catch (Exception e) {
      // 统一异常出口：补足脚本层调用栈、翻译栈错误，并回滚栈以保证虚拟机可继续复用。
      var message = e.Message.Trim();

      // we skip the OOB checks in the stack methods because the CLR has issues eliminating 
      // its own checks, so we let it throw and check here for a bit of a speed boost
      // 根据游标位置区分栈溢出与栈空；热路径省去显式边界判断以换取执行速度。
      if (e is IndexOutOfRangeException) {
        if (_callStackSize >= CallStackCapacity || _localStackSize >= CallStackCapacity || _evalStackSize >= EvalStackCapacity)
          message = RuntimeError.StackOverflow;
        else if (_callStackSize < 0 || _localStackSize < 0 || _evalStackSize < 0) message = RuntimeError.StackEmpty;
      }

      StringBuilder stackTraceBuilder;

      if (e is MondRuntimeException runtimeException &&
          runtimeException.MondStackTrace != null) {
        stackTraceBuilder = new StringBuilder(runtimeException.MondStackTrace);

        // check if we are running in a wrapped function
        // 识别由宿主包装器引入的额外原生帧，避免在脚本调用栈中留下误导性的边界标记。
        var stackTrace = new System.Diagnostics.StackTrace(e, false);
        var frames = stackTrace.GetFrames();
        var foundWrapper = false;

        // skip the first frame because it's this method? need to verify
        for (var i = 1; i < frames.Length; i++) {
          var method = frames[i].GetMethod();
          if (method == null)
            continue; // ???

          var type = method.DeclaringType;

          // stop at the next call to Machine.Run because it can be recursive
          if (type == typeof(Machine) && method.Name == "Run")
            break;

          // the wrapper is a lambda so it's in a compiler generated type, which will be nested
          var parentType = type.DeclaringType;
          if (parentType == null)
            continue;

          // the type and method are compiler generated so they have a weird (and compiler specific) name
          const string wrapperMagic = "<CheckWrapFunction>";

          // make sure the type is nested in MondValue and check both the type and method name
          if (parentType == typeof(MondValue) && (method.Name.Contains(wrapperMagic) || type.Name.Contains(wrapperMagic))) {
            foundWrapper = true;
            break;
          }
        }

        // don't show a native transition for wrappers
        if (!foundWrapper)
          stackTraceBuilder.AppendLine("[... native ...]");
      } else {
        stackTraceBuilder = new StringBuilder();
      }

      // first line of the stack trace is where we are running
      // ip always points just past the word we were reading, and debug info lookups
      // snap to the nearest entry at or below the address, so this resolves to the
      // instruction that faulted without having to track it on every dispatch
      stackTraceBuilder.AppendLine(GetAddressDebugInfo(program, ip - 1));

      // generate stack trace and reset stacks
      // 先按调用记录拼出脚本调用栈，再把三块栈恢复到进入 Run 前的状态。
      for (var i = Math.Min(_callStackSize - 1, CallStackCapacity - 1); i > initialCallDepth; i--) {
        var returnAddress = _callStack[i];
        stackTraceBuilder.AppendLine(GetAddressDebugInfo(returnAddress.Program, returnAddress.Address));
      }

      _callStackSize = initialCallDepth;
      for (var i = _callStackSize + 1; i < CallStackCapacity; i++) _callStack[i] = default;

      _localStackSize = initialLocalDepth;
      for (var i = _localStackSize + 1; i < CallStackCapacity; i++) _localStack[i] = default;

      _evalStackSize = initialEvalDepth;
      _evalStackDirtySize = initialEvalDirtyDepth;
      for (var i = _evalStackDirtySize + 1; i < EvalStackCapacity; i++) _evalStack[i] = default;

      throw new MondRuntimeException(message, e) {
        MondStackTrace = stackTraceBuilder.ToString()
      };
    }
  }

  /// <summary>
  /// 从 32 位指令字中取出低 24 位操作数，并按补码还原为有符号整数。
  /// 内联展开以适配主循环的译码热路径。
  /// </summary>
  /// <param name="opcode">包含操作码和操作数的完整指令字。</param>
  /// <returns>还原后的有符号操作数。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private static int UnpackFirstOperand(int opcode) {
    const int operandMask = 0x00FFFFFF;
    const int operandSignBit = 0x00800000;

    return ((opcode & operandMask) ^ operandSignBit) - operandSignBit;
  }

  /// <summary>
  /// 处理 Call / CallVoid 指令：收集实参，先尝试对象的 __call 元方法，再交给 CallImpl 分派闭包。
  /// 所有临时数组都通过 using 句柄租借，离开作用域即归还数组池。
  /// </summary>
  /// <param name="argCount">编译期记录的位置实参数量。</param>
  /// <param name="code">正在执行的字节码数组。</param>
  /// <param name="ip">指令指针，会被推进到实参之后。</param>
  /// <param name="program">当前程序；进入新闭包时会被替换。</param>
  /// <param name="funcAddress">当前调用记录；进入新闭包时会被替换。</param>
  /// <param name="locals">当前局部变量数组。</param>
  /// <param name="discardResult">无返回值调用时丢弃结果。</param>
  private void DoCall(int argCount, ref int[] code, ref int ip, ref MondProgram program, ref ReturnAddress funcAddress, ref MondValue[] locals, bool discardResult = false) {
    var unpackCount = code[ip++];
    using var argValuesHandle = GetArgsArray(code, ref ip, argCount, unpackCount);
    var argValues = argValuesHandle.Span;
    var function = Pop();

    var returnAddress = ip;

    if (function.Type == MondValueType.Object) {
      using var argArrHandle = _arrayPool.Rent(argValues.Length + 1);
      var argArr = argArrHandle.Span;
      argValues.CopyTo(argArr[1..]);
      argArr[0] = function;

      if (function.TryDispatch(Metamethod.Call, out var result, argArr)) {
        if (!discardResult) Push(result);

        return;
      }
    }

    if (function.Type != MondValueType.Function) throw new MondRuntimeException(RuntimeError.ValueNotCallable, function.Type.GetName());

    CallImpl(function.FunctionValue, argValues, returnAddress, ref program, ref code, ref ip, ref funcAddress, discardResult);
  }

  /// <summary>
  /// 处理实例方法调用：取出栈上的实例并放入第 0 个实参槽位，再按 __call 元方法或闭包分派。
  /// </summary>
  /// <param name="function">从实例字段取出的候选函数值。</param>
  /// <param name="argCount">编译期记录的位置实参数量。</param>
  /// <param name="code">正在执行的字节码数组。</param>
  /// <param name="ip">指令指针，会被推进到实参之后。</param>
  /// <param name="program">当前程序；进入新闭包时会被替换。</param>
  /// <param name="funcAddress">当前调用记录；进入新闭包时会被替换。</param>
  /// <param name="discardResult">无返回值调用时丢弃结果。</param>
  /// <returns>调用是否成功；字段不可调用时返回 false，由调用方抛 FieldNotCallable。</returns>
  private bool DoInstanceCall(MondValue function, int argCount, ref int[] code, ref int ip, ref MondProgram program, ref ReturnAddress funcAddress, bool discardResult = false) {
    var unpackCount = code[ip++];
    using var argValuesHandle = GetArgsArray(code, ref ip, argCount, unpackCount, 1);
    var argValues = argValuesHandle.Span;
    var instance = Pop();
    argValues[0] = instance;

    var returnAddress = ip;

    if (function.Type == MondValueType.Object) {
      using var argArrHandle = _arrayPool.Rent(argValues.Length + 1);
      var argArr = argArrHandle.Span;
      argValues.CopyTo(argArr[1..]);
      argArr[0] = function;

      if (function.TryDispatch(Metamethod.Call, out var result, argArr)) {
        if (!discardResult) Push(result);

        return true;
      }
    }

    if (function.Type != MondValueType.Function) return false;

    CallImpl(function.FunctionValue, argValues, returnAddress, ref program, ref code, ref ip, ref funcAddress, discardResult);
    return true;
  }

  /// <summary>
  /// 闭包分派的核心：Mond 闭包压入新调用记录并切换字节码上下文；原生闭包直接调用宿主委托。
  /// 脚本闭包切换到新程序后，调用方传入的 ref 参数会被更新，主循环据此继续取指。
  /// </summary>
  /// <param name="closure">被调用的闭包。</param>
  /// <param name="argValues">已经整理好的实参区间。</param>
  /// <param name="returnAddress">调用返回后的下一条指令地址。</param>
  /// <param name="program">当前程序；进入新闭包时会被替换。</param>
  /// <param name="code">当前字节码；进入新闭包时会被替换。</param>
  /// <param name="ip">指令指针；进入新闭包时会被替换。</param>
  /// <param name="funcAddress">当前调用记录；进入新闭包时会被替换。</param>
  /// <param name="discardResult">调用方是否不关心返回值。</param>
  private void CallImpl(
    Closure closure,
    Span<MondValue> argValues,
    int returnAddress,
    ref MondProgram program,
    ref int[] code,
    ref int ip,
    ref ReturnAddress funcAddress,
    bool discardResult = false) {
    switch (closure.Type) {
    case ClosureType.Mond:
      var newFuncAddress = PushCall();
      newFuncAddress.Initialize(program, returnAddress, closure, (short)_evalStackSize, false, discardResult);
      foreach (var arg in argValues) newFuncAddress.Arguments.Add(arg);

      program = closure.Program;
      code = program.Bytecode;
      ip = closure.Address;
      funcAddress = newFuncAddress;

      DebuggerOnCall();
      break;

    case ClosureType.Native:
      var result = closure.NativeFunction(_state, argValues);
      if (!discardResult) Push(result);
      break;

    default:
      throw new MondRuntimeException(RuntimeError.UnhandledClosureType);
    }
  }

  /// <summary>
  /// 把栈上的实参整理为连续区间：按需展开可变参数，调用方用 using 保证句柄归还。
  /// 出栈顺序是从右到左，因此写入区间时反向填入才能还原参数顺序。
  /// </summary>
  /// <param name="code">字节码数组，提供待展开参数的位置索引。</param>
  /// <param name="ip">指令指针，读取展开索引后会推进。</param>
  /// <param name="argCount">位置实参数量。</param>
  /// <param name="unpackCount">需要展开的参数个数。</param>
  /// <param name="offset">实例方法为 this 预留的槽位数。</param>
  /// <returns>指向池化数组的租借句柄。</returns>
  private ArrayPoolHandle<MondValue> GetArgsArray(int[] code, ref int ip, int argCount, int unpackCount, int offset = 0) {
    if (argCount == 0 && unpackCount == 0 && offset == 0) return _arrayPool.Rent(0);

    if (unpackCount > 0) {
      var unpackArgs = UnpackArgs(code, ref ip, argCount, unpackCount);
      var unpackHandle = _arrayPool.Rent(unpackArgs.Count + offset);
      var unpackSpan = unpackHandle.Span;
      for (var i = 0; i < unpackArgs.Count; i++) unpackSpan[offset + i] = unpackArgs[i];

      return unpackHandle;
    }

    var handle = _arrayPool.Rent(argCount + offset);
    var span = handle.Span;
    for (var i = argCount - 1; i >= 0; i--) span[offset + i] = Pop();

    return handle;
  }

  /// <summary>
  /// 展开参数：把标记为可变参数的实参通过 Enumerate 摊平为多个值。
  /// 少量索引用 stackalloc 避免分配；大量时才退化为堆数组。
  /// </summary>
  /// <param name="code">字节码数组，提供待展开参数的位置索引。</param>
  /// <param name="ip">指令指针，读取索引后会推进。</param>
  /// <param name="argCount">位置实参数量。</param>
  /// <param name="unpackCount">待展开的参数个数。</param>
  /// <returns>按调用顺序排列的实参列表。</returns>
  private List<MondValue> UnpackArgs(int[] code, ref int ip, int argCount, int unpackCount) {
    var unpackIndices = unpackCount < 32
      ? stackalloc int[unpackCount]
      : new int[unpackCount];

    for (var i = 0; i < unpackCount; i++) unpackIndices[i] = code[ip++];

    var unpackedArgs = new List<MondValue>(argCount + unpackCount * 16);
    var argIndex = 0;
    var unpackIndex = 0;

    for (var i = argCount - 1; i >= 0; i--) {
      var value = Pop();

      if (unpackIndex < unpackIndices.Length && i == unpackIndices[unpackIndex]) {
        unpackIndex++;

        var start = argIndex;
        var count = 0;

        // 参数是从右往左出栈的，摊平后先局部反转，末尾再整体反转以恢复调用顺序。
        foreach (var unpackedValue in value.Enumerate(_state)) {
          unpackedArgs.Add(unpackedValue);
          argIndex++;
          count++;
        }

        unpackedArgs.Reverse(start, count);

        continue;
      }

      unpackedArgs.Add(value);
      argIndex++;
    }

    unpackedArgs.Reverse();
    return unpackedArgs;
  }

  /// <summary>
  /// 统一处理返回：弹出调用记录与局部帧，恢复上层字节码上下文，并清理求值栈脏区。
  /// 当回到进入 Run 时的调用深度时返回 true 结束主循环；否则返回 false 继续在上层函数中执行。
  /// </summary>
  /// <param name="initialCallDepth">进入 Run 前的调用栈深度。</param>
  /// <param name="initialEvalDepth">进入 Run 前的求值栈深度。</param>
  /// <param name="initialEvalDirtyDepth">进入 Run 前记录的求值栈最高水位。</param>
  /// <param name="returnLocalsToPool">是否把当前局部帧归还数组池；序列挂起时须保留。</param>
  /// <param name="program">输出：返回后继续执行的程序。</param>
  /// <param name="code">输出：返回后继续执行的字节码。</param>
  /// <param name="ip">输出：返回后的指令指针。</param>
  /// <param name="functionAddress">输出：上层函数的调用记录。</param>
  /// <param name="locals">输出：上层函数的局部变量数组。</param>
  /// <param name="returnValue">输出：最外层调用完成时的返回值。</param>
  /// <returns>是否已经回到最外层调用并可以结束运行。</returns>
  private bool DoReturn(
    int initialCallDepth,
    int initialEvalDepth,
    int initialEvalDirtyDepth,
    bool returnLocalsToPool,
    out MondProgram program,
    out int[] code,
    out int ip,
    out ReturnAddress functionAddress,
    out MondValue[] locals,
    out MondValue returnValue) {
    var returnAddress = PopCall();
    PopLocal(returnLocalsToPool);

    if (returnAddress.DiscardResult)
      // 丢弃返回值集中在这里完成，省去每个无返回值调用点都生成一条 Drop 指令。
      // the caller used a void call, so the value it would have received is dropped here
      // instead of costing a separate drop instruction at every call site. a suspending
      // sequence pushes a sentinel, which is exactly what the caller receives, so it gets
      // discarded the same way
      Pop();

    program = returnAddress.Program;
    code = program.Bytecode;
    ip = returnAddress.Address;

    functionAddress = _callStackSize >= 0 ? PeekCall() : null;
    locals = _localStackSize >= 0 ? PeekLocal() : null;

    DebuggerOnReturn();

    if (_callStackSize == initialCallDepth) {
      var result = Pop();
      ClearDirty();

      // restore the previous stack offsets
      _evalStackSize = initialEvalDepth;
      _evalStackDirtySize = initialEvalDirtyDepth;

      returnValue = result;
      return true;
    }

    ClearDirty();

    returnValue = MondValue.Undefined;
    return false;
  }

  /// <summary>
  /// 单步调试时记录进入更深一层调用，供 StepOver / StepOut 判断何时暂停。
  /// 发布构建中为空操作。
  /// </summary>
  private void DebuggerOnCall() {
#if !NO_DEBUG
    if (Debugger != null && _debugAction != MondDebugAction.Run) _debugDepth++;
#endif
  }

  /// <summary>
  /// 单步调试时抵消 DebuggerOnCall 的深度变化，返回上层函数后恢复原有单步语义。
  /// 发布构建中为空操作。
  /// </summary>
  private void DebuggerOnReturn() {
#if !NO_DEBUG
    if (Debugger != null && _debugAction != MondDebugAction.Run) _debugDepth--;
#endif
  }

#if !NO_DEBUG
  /// <summary>
  /// 构造调试上下文并暂停在指定字节码地址，把调试器返回的下一步动作保存下来。
  /// </summary>
  /// <param name="program">当前执行的程序。</param>
  /// <param name="locals">当前局部变量数组。</param>
  /// <param name="args">当前调用记录。</param>
  /// <param name="address">断点的字节码地址。</param>
  /// <param name="initialCallDepth">进入 Run 前的调用栈深度。</param>
  private void DebuggerBreak(MondProgram program, MondValue[] locals, ReturnAddress args, int address, int initialCallDepth) {
    var context = new MondDebugContext(
      _state, program, address, locals, args, _callStack, _callStackSize, initialCallDepth);

    // so eval can work
    // 暂停期间表达式求值依赖主循环继续运行，因此临时把调试动作切回 Run。
    _debugAction = MondDebugAction.Run;

    _debugAction = Debugger.Break(context, address);
    _debugDepth = 0;
  }
#endif

  /// <summary>
  /// 把字节码地址格式化为“函数名 + 文件行号”的调试文本；缺少调试信息时退化为十六进制地址。
  /// 用于异常调用栈和断点上下文，不影响正常执行路径。
  /// </summary>
  /// <param name="program">地址所属的程序。</param>
  /// <param name="address">要查询的字节码地址。</param>
  /// <returns>可读的位置描述。</returns>
  private static string GetAddressDebugInfo(MondProgram program, int address) {
    if (program.DebugInfo != null) {
      var func = program.DebugInfo.FindFunction(address);
      var position = program.DebugInfo.FindPosition(address);

      if (func.HasValue && position.HasValue) {
        var prefix = "";
        var funcName = program.Strings[func.Value.Name];
        var fileName = program.DebugInfo.FileName ?? program.GetHashCode().ToString("X8");

        if (!string.IsNullOrEmpty(funcName))
          prefix = string.Format("at {0} ", funcName);

        return string.Format("{0}in {1}: line {2}:{3}", prefix, fileName, position.Value.LineNumber, position.Value.ColumnNumber);
      }
    }

    return address.ToString("X8");
  }
}
