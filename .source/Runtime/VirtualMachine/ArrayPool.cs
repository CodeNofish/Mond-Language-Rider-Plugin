using System;
using System.Collections.Generic;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// 固定规格的数组池，以栈式后进先出方式复用数组，减少虚拟机频繁创建临时数组带来的 GC 压力。
/// 只回收长度恰好等于池规格的数组；超规格或超容量的数组直接交给 GC。
/// </summary>
internal class ArrayPool<T> {
  private readonly Stack<T[]> _arrays;
  private readonly int _maxPooled;
  private readonly int _maxSize;
  private int _taken;
  private int _returned;

  /// <summary>
  /// 预创建指定数量的定长数组备用，构造时一次性分配，运行期不再扩张池容量。
  /// </summary>
  /// <param name="maxPooled">池中最多保留的数组数量。</param>
  /// <param name="maxSize">池中每个数组的长度，超过此长度的租借请求无法复用。</param>
  public ArrayPool(int maxPooled, int maxSize) {
    _arrays = new Stack<T[]>(maxPooled);
    _maxPooled = maxPooled;
    _maxSize = maxSize;

    for (var i = 0; i < maxPooled; i++) _arrays.Push(new T[maxSize]);
  }

  /// <summary>
  /// 租借数组并以 ref struct 句柄返回，调用方应使用 using 确保用完后归还。
  /// </summary>
  /// <param name="size">实际需要的元素数量，Span 只暴露这个长度。</param>
  /// <returns>作用域受限的租借句柄，不可长期保存或装箱。</returns>
  public ArrayPoolHandle<T> Rent(int size) {
    var array = RentRaw(size);
    return new ArrayPoolHandle<T>(this, array, size);
  }

  /// <summary>
  /// 取出原始数组；池空时才新建，超规格请求直接按需分配且不入池。
  /// 注意返回的数组长度可能是 _maxSize，调用方必须按请求的 size 访问。
  /// </summary>
  /// <param name="size">实际需要的元素数量。</param>
  /// <returns>可写的底层数组。</returns>
  public T[] RentRaw(int size) {
    if (size == 0) return [];

    if (size > _maxSize)
      // too big for us to keep in the pool
      return new T[size];

    if (!_arrays.TryPop(out var array)) array = new T[_maxSize];

    return array;
  }

  /// <summary>
  /// 归还数组到池中；只接受本池规格且池未满的数组，其余情况直接丢弃由 GC 回收。
  /// </summary>
  /// <param name="array">已不再使用的数组。</param>
  public void Return(T[] array) {
    if (array == null) throw new ArgumentNullException(nameof(array));

    if (array.Length != _maxSize || _arrays.Count >= _maxPooled) return;

    _arrays.Push(array);
  }
}

// C# 12 不允许 ref struct 实现接口。C# 13 才放开这个限制。
// internal ref struct ArrayPoolHandle<T>(ArrayPool<T> pool, T[] array, int size) : IDisposable {
/// <summary>
/// 数组租借句柄：以 ref struct 保证只能存在于栈上，用 using 作用域控制生命周期。
/// Dispose 时先清空有效区间再归还，避免数组继续引用旧值而延长对象存活时间。
/// </summary>
internal ref struct ArrayPoolHandle<T>(ArrayPool<T> pool, T[] array, int size) {
  private T[] _array = array;
  private Span<T> _span = new(array, 0, size);

  /// <summary>
  /// 租借期间的数组视图，长度是请求的大小而不是底层数组容量。
  /// </summary>
  public Span<T> Span => _span;

  /// <summary>
  /// 清理租借区间并把数组归还池；重复调用是安全的。
  /// </summary>
  public void Dispose() {
    if (pool == null) return;

    _span.Clear();
    _span = default;
    pool.Return(_array);
    _array = null;
  }
}
