using System;
using System.Collections.Generic;

namespace Fishwork.Mond;

/// <summary>
/// 把可比较类型的自然顺序反转，用于脚本数组或容器实现降序排列。
/// 无状态，通过静态 Instance 复用同一实例，排序时不产生额外分配。
/// </summary>
internal class ReverseComparer<T> : IComparer<T> where T : IComparable<T> {
  /// <summary>
  /// 该类型的共享比较器实例。
  /// </summary>
  public static IComparer<T> Instance { get; } = new ReverseComparer<T>();

  /// <summary>
  /// 交换参数调用自然比较，得到降序结果。
  /// </summary>
  public int Compare(T x, T y) {
    return y.CompareTo(x);
  }
}
