using System.Collections.Generic;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// 闭包种类：Mond 表示字节码定义的脚本函数，Native 表示宿主注入的 C# 委托函数。
/// </summary>
internal enum ClosureType {
  Native,
  Mond
}

/// <summary>
/// 函数调用体：Mond 闭包持有程序、函数入口地址和捕获的上值；Native 闭包持有宿主委托。
/// 可挂起的脚本函数在 yield 时还会把局部变量帧和求值栈残值保存在这里，供恢复时重建现场。
/// </summary>
internal class Closure {
  public readonly ClosureType Type;

  public readonly MondProgram Program;
  public readonly int Address;
  public readonly MondValue[] Upvalues; // note: all MondValues should be arrays!
  // 每个上值用数组（cell）包装，多个闭包才能共享同一个变量并互相看到写回结果。

  // 
  // 序列挂起时保存的局部变量帧和求值栈残值；普通函数和原生函数保持为空。
  public MondValue[] StoredFrame;
  public List<MondValue> StoredEvals;

  public readonly MondFunction NativeFunction;

  /// <summary>
  /// 构造脚本闭包，入口地址指向函数中第一条指令。
  /// </summary>
  /// <param name="program">定义该函数的字节码程序。</param>
  /// <param name="address">函数入口的字节码地址。</param>
  /// <param name="upvalues">按捕获顺序排列的上值单元格。</param>
  public Closure(MondProgram program, int address, MondValue[] upvalues) {
    Type = ClosureType.Mond;

    Program = program;
    Address = address;
    Upvalues = upvalues;
  }

  /// <summary>
  /// 把宿主委托包装为原生闭包，脚本侧调用时直接进入 C# 代码。
  /// </summary>
  /// <param name="function">宿主提供的函数实现。</param>
  public Closure(MondFunction function) {
    Type = ClosureType.Native;

    NativeFunction = function;
  }
}
