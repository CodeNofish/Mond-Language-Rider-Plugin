using System;
using System.Collections.Generic;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// 一次函数调用的返回现场：记录返回目标、闭包、实参列表和调用前的求值栈深度。
/// 由虚拟机的调用栈复用同一个对象，通过 Initialize 覆盖上一轮状态，避免每次调用都分配。
/// </summary>
internal class ReturnAddress {
  public MondProgram Program;
  public int Address;

  public readonly List<MondValue> Arguments = new(16);

  public Closure Closure;
  public short EvalDepth;
  public bool IsEntry;

  /// <summary>
  /// 调用方使用无返回值调用时置位：返回值会被丢弃，而不是留在求值栈上。
  /// Set when the caller does not want the return value, so it is dropped instead of being
  /// left on the eval stack.
  /// </summary>
  public bool DiscardResult;

  /// <summary>
  /// 重置返回现场以复用于新一轮调用，同时清空上一轮参数列表。
  /// </summary>
  /// <param name="program">返回后继续执行所属的字节码程序。</param>
  /// <param name="address">调用返回后的下一条指令地址。</param>
  /// <param name="closure">被调用的闭包。</param>
  /// <param name="evalDepth">调用前的求值栈深度，用于序列挂起时保存残值。</param>
  /// <param name="isEntry">是否是外部 API 发起的入口调用。</param>
  /// <param name="discardResult">调用方是否不关心返回值。</param>
  public void Initialize(MondProgram program, int address, Closure closure, short evalDepth, bool isEntry, bool discardResult = false) {
    Program = program;
    Address = address;
    Arguments.Clear();
    Closure = closure;
    EvalDepth = evalDepth;
    IsEntry = isEntry;
    DiscardResult = discardResult;
  }

  /// <summary>
  /// 读取形参，脚本访问未提供的形参时得到 undefined 而不是抛异常。
  /// </summary>
  /// <param name="index">形参加数下标，从 0 开始。</param>
  /// <returns>对应实参；越界时返回 undefined。</returns>
  public MondValue GetArgument(int index) {
    return index >= 0 && index < Arguments.Count
      ? Arguments[index]
      : MondValue.Undefined;
  }

  /// <summary>
  /// 写入形参，必要时用 undefined 补齐中间空缺的槽位。
  /// </summary>
  /// <param name="index">形参加数下标，不可为负。</param>
  /// <param name="value">要写入的值。</param>
  public void SetArgument(int index, in MondValue value) {
    if (index < 0) throw new ArgumentOutOfRangeException(nameof(index));

    while (index >= Arguments.Count) Arguments.Add(MondValue.Undefined);

    Arguments[index] = value;
  }

  /// <summary>
  /// 调整实参列表长度：缩短时截断，增长时用 undefined 补齐。
  /// 用于尾调用复用当前栈帧时匹配新函数的形参数量。
  /// </summary>
  /// <param name="newCount">调整后的实参个数。</param>
  public void ResizeArguments(int newCount) {
    var currentCount = Arguments.Count;
    if (newCount == currentCount) return;

    if (newCount == 0) {
      Arguments.Clear();
      return;
    }

    if (currentCount > newCount) {
      Arguments.RemoveRange(newCount, currentCount - newCount);
      return;
    }

    while (currentCount < newCount) {
      Arguments.Add(MondValue.Undefined);
      currentCount++;
    }
  }

  /// <summary>
  /// 把固定参数之后的多余实参打包成数组，存入最后一个形参槽位，供脚本的可变参数语法读取。
  /// </summary>
  /// <param name="fixedArgCount">固定形参的个数。</param>
  public void SetupVarArgs(int fixedArgCount) {
    var varArgs = MondValue.Array();

    for (var i = fixedArgCount; i < Arguments.Count; i++) varArgs.ArrayValue.Add(Arguments[i]);

    ResizeArguments(fixedArgCount + 1);
    Arguments[fixedArgCount] = varArgs;
  }
}
