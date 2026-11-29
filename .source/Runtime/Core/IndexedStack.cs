using System.Collections.Generic;

namespace Fishwork.Mond;

/// <summary>
/// 基于 List 实现的栈，额外允许按索引从栈底向栈顶读取元素。
/// 适合虚拟机调用帧、编译器作用域等既需要压弹栈、又需要遍历中间层状态的场景，
/// 预分配容量可避免频繁扩容产生的 GC 压力。
/// </summary>
internal class IndexedStack<T> {
  private readonly List<T> _items;

  /// <summary>
  /// 预分配底层列表容量，减少连续压栈时的数组扩容。
  /// </summary>
  /// <param name="capacity">初始容量，默认 16。</param>
  public IndexedStack(int capacity = 16) {
    _items = new List<T>(capacity);
  }

  /// <summary>
  /// 当前栈中元素数量。
  /// </summary>
  public int Count => _items.Count;

  /// <summary>
  /// 按下标访问栈内元素，0 为栈底，Count - 1 为栈顶。
  /// </summary>
  public T this[int index] => _items[index];

  /// <summary>
  /// 将元素压入栈顶。
  /// </summary>
  public void Push(T value) {
    _items.Add(value);
  }

  /// <summary>
  /// 弹出并返回栈顶元素；空栈时抛出 ArgumentOutOfRangeException。
  /// </summary>
  /// <returns>移除前的栈顶元素。</returns>
  public T Pop() {
    var value = Peek();
    _items.RemoveAt(_items.Count - 1);
    return value;
  }

  /// <summary>
  /// 查看但不移除栈顶元素；空栈时抛出 ArgumentOutOfRangeException。
  /// </summary>
  /// <returns>当前的栈顶元素。</returns>
  public T Peek() {
    return _items[_items.Count - 1];
  }
}
