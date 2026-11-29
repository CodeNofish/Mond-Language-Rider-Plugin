using System;
using System.Collections.Generic;

namespace Fishwork.Mond;

/// <summary>
/// 将自定义比较委托包装成 IComparer&lt;T&gt;，用于脚本对象排序、优先级队列等需要比较器的场景。
/// 委托通常只创建一次并复用，避免在每帧排序时反复分配比较器对象。
/// </summary>
internal class GenericComparer<T> : IComparer<T> {
  private readonly Func<T, T, int> _comparer;

  /// <summary>
  /// 用给定的比较逻辑构造比较器；委托应为无副作用的纯比较函数。
  /// </summary>
  /// <param name="comparer">返回负数、零或正数分别表示 x 小于、等于、大于 y 的比较委托。</param>
  public GenericComparer(Func<T, T, int> comparer) {
    _comparer = comparer;
  }

  /// <summary>
  /// 调用包装的比较委托得出两个元素的相对次序。
  /// </summary>
  /// <returns>负数、零或正数，分别表示 x 小于、等于、大于 y。</returns>
  public int Compare(T x, T y) {
    return _comparer(x, y);
  }
}
