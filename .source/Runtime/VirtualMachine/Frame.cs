using System;
using System.Runtime.CompilerServices;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// 只读栈帧结构，封装函数调用的局部变量数组（MondValue[]）。
/// 访问器标记为强制内联，让虚拟机的高频指令分发避免额外调用开销；不提供越界保护，由调用方保证下标合法。
/// </summary>
internal readonly struct Frame {
  public readonly MondValue[] Values;

  /// <summary>
  /// 直接接管已有数组作为局部变量区，传入 null 时退化为空帧。
  /// </summary>
  /// <param name="values">要使用的局部变量数组。</param>
  public Frame(MondValue[] values) {
    Values = values ?? [];
  }

  /// <summary>
  /// 按数量分配新的局部变量区，零个变量时使用共享空数组。
  /// </summary>
  /// <param name="valueCount">局部变量槽位数量。</param>
  public Frame(int valueCount) {
    Values = valueCount > 0 ? new MondValue[valueCount] : [];
  }

  /// <summary>
  /// 从临时 Span 复制出独立数组，用于把池化或栈上的数据固化为帧。
  /// 注意会分配一次数组，只在需要长期持有局部变量时使用。
  /// </summary>
  /// <param name="values">局部变量初值。</param>
  public Frame(Span<MondValue> values) {
    Values = values.Length == 0 ? [] : values.ToArray();
  }

  /// <summary>
  /// 以只读引用读取局部变量，避免复制 MondValue。
  /// </summary>
  /// <param name="index">局部变量槽位下标。</param>
  /// <returns>对应槽位的只读引用。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public ref readonly MondValue Get(int index) {
    return ref Values[index];
  }

  /// <summary>
  /// 按引用语义写入局部变量槽位。
  /// </summary>
  /// <param name="index">局部变量槽位下标。</param>
  /// <param name="value">要写入的值。</param>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  public void Set(int index, in MondValue value) {
    Values[index] = value;
  }
}
