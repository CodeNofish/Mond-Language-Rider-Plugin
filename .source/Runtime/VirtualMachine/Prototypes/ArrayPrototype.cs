using System.Collections.Generic;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.VirtualMachine.Prototypes;

/// <summary>
/// 数组类型暴露给脚本的原型成员：增删查改、排序、长度与枚举器。
/// Contains members available on every array.
/// </summary>
[MondPrototype("Array")]
internal static partial class ArrayPrototype {
  internal static MondValue ValueReadOnly;
  public static MondValue Value => ValueReadOnly;

  // 继承 Value 原型，数组因此也能调用 tostring、gettype 等通用方法。
  static ArrayPrototype() {
    ValueReadOnly = PrototypeObject.Build(ValuePrototype.Value);
  }

  private const string MustBeAnArray = "Array.{0}: must be called on an array";
  private const string IndexOutOfBounds = "Array.{0}: index out of bounds";

  /// <summary>
  /// 在数组末尾追加一个元素。
  /// Appends an item to the end of the array.
  /// </summary>
  [MondFunction]
  public static void Add([MondInstance] MondValue instance, MondValue item) {
    EnsureArray("add", instance);

    instance.ArrayValue.Add(item);
  }

  /// <summary>
  /// 清空数组中的全部元素。
  /// Removes every item from the array.
  /// </summary>
  [MondFunction]
  public static void Clear([MondInstance] MondValue instance) {
    EnsureArray("clear", instance);

    instance.ArrayValue.Clear();
  }

  /// <summary>
  /// 判断数组中是否存在与给定值相等的元素。
  /// Returns true when the array holds an item equal to the given one.
  /// </summary>
  [MondFunction]
  public static bool Contains([MondInstance] MondValue instance, MondValue item) {
    EnsureArray("contains", instance);

    return instance.ArrayValue.Contains(item);
  }

  /// <summary>
  /// 返回首个匹配元素的下标，没有匹配时返回 -1。
  /// Returns the index of the first matching item, or -1 when there is none.
  /// </summary>
  [MondFunction]
  public static int IndexOf([MondInstance] MondValue instance, MondValue item) {
    EnsureArray("indexOf", instance);

    return instance.ArrayValue.IndexOf(item);
  }

  /// <summary>
  /// 在指定下标插入元素，后续元素依次后移；下标允许等于当前长度以表示追加。
  /// Inserts an item at the given index, shifting the following items along.
  /// </summary>
  [MondFunction]
  public static void Insert([MondInstance] MondValue instance, int index, MondValue item) {
    EnsureArray("insert", instance);

    if (index < 0 || index > instance.ArrayValue.Count)
      throw new MondRuntimeException(IndexOutOfBounds, "insert");

    instance.ArrayValue.Insert(index, item);
  }

  /// <summary>
  /// 返回最后一个匹配元素的下标，没有匹配时返回 -1。
  /// Returns the index of the last matching item, or -1 when there is none.
  /// </summary>
  [MondFunction]
  public static int LastIndexOf([MondInstance] MondValue instance, MondValue item) {
    EnsureArray("lastIndexOf", instance);

    return instance.ArrayValue.LastIndexOf(item);
  }

  /// <summary>
  /// 删除首个匹配元素，返回是否确实删除了元素。
  /// Removes the first matching item and returns whether one was found.
  /// </summary>
  [MondFunction]
  public static MondValue Remove([MondInstance] MondValue instance, MondValue item) {
    EnsureArray("remove", instance);

    return instance.ArrayValue.Remove(item);
  }

  /// <summary>
  /// 删除指定下标的元素，下标必须在现有元素范围内。
  /// Removes the item at the given index.
  /// </summary>
  [MondFunction]
  public static void RemoveAt([MondInstance] MondValue instance, int index) {
    EnsureArray("removeAt", instance);

    if (index < 0 || index >= instance.ArrayValue.Count)
      throw new MondRuntimeException(IndexOutOfBounds, "removeAt");

    instance.ArrayValue.RemoveAt(index);
  }

  /// <summary>
  /// 原地对整个数组做升序排序，会修改调用者持有的数组。
  /// Sorts the array, or a range of it, in ascending order.
  /// </summary>
  [MondFunction]
  public static void Sort([MondInstance] MondValue instance) {
    SortImpl("sort", instance, 0, instance.ArrayValue.Count, false);
  }

  /// <summary>
  /// 原地对数组的指定区间做升序排序。
  /// Sorts the array, or a range of it, in ascending order.
  /// </summary>
  [MondFunction]
  public static void Sort([MondInstance] MondValue instance, int index, int count) {
    SortImpl("sort", instance, index, count, false);
  }

  /// <summary>
  /// 原地对整个数组做降序排序。
  /// Sorts the array, or a range of it, in descending order.
  /// </summary>
  [MondFunction]
  public static void SortDescending([MondInstance] MondValue instance) {
    SortImpl("sortDescending", instance, 0, instance.ArrayValue.Count, true);
  }

  /// <summary>
  /// 原地对数组的指定区间做降序排序。
  /// Sorts the array, or a range of it, in descending order.
  /// </summary>
  [MondFunction]
  public static void SortDescending([MondInstance] MondValue instance, int index, int count) {
    SortImpl("sortDescending", instance, index, count, true);
  }

  /// <summary>
  /// 排序的公共实现：先校验下标区间，再按升降序选择比较器原地排序。
  /// 比较过程依赖 MondValue 自身的大小比较语义，可能触发用户定义的元方法。
  /// </summary>
  /// <param name="name">报错时使用的原型方法名。</param>
  /// <param name="instance">调用该方法的数组实例。</param>
  /// <param name="index">排序区间的起始下标。</param>
  /// <param name="count">排序区间长度。</param>
  /// <param name="reverse">为 true 时降序排列。</param>
  private static void SortImpl(string name, MondValue instance, int index, int count, bool reverse) {
    EnsureArray(name, instance);

    if (index < 0 || index >= instance.ArrayValue.Count ||
        count < 0 || index + count > instance.ArrayValue.Count)
      throw new MondRuntimeException(IndexOutOfBounds, name);

    // 复用单例比较器，避免每次排序都分配比较器对象。
    var comparer = reverse ? ReverseComparer<MondValue>.Instance : Comparer<MondValue>.Default;
    instance.ArrayValue.Sort(index, count, comparer);
  }

  /// <summary>
  /// 返回数组元素个数，供脚本的 length 或循环边界使用。
  /// Returns the number of items in the array.
  /// </summary>
  [MondFunction]
  public static int Length([MondInstance] MondValue instance) {
    EnsureArray("length", instance);

    return instance.ArrayValue.Count;
  }

  /// <summary>
  /// 返回数组枚举器，供脚本 foreach 遍历；每次遍历都会创建一个对象及闭包。
  /// Returns an enumerator that walks the array, as used by foreach.
  /// </summary>
  [MondFunction]
  public static MondValue GetEnumerator([MondInstance] MondValue instance) {
    EnsureArray("getEnumerator", instance);

    var enumerator = MondValue.Object();
    var i = 0;

    enumerator["current"] = MondValue.Undefined;
    // 委托闭包捕获索引与原数组：遍历期间修改长度会即时反映到 moveNext 的判断上。
    enumerator["moveNext"] = MondValue.Function((_, args) => {
      if (i >= instance.ArrayValue.Count)
        return false;

      enumerator["current"] = instance.ArrayValue[i++];
      return true;
    });

    // 不需要释放资源，提供空实现以适配 foreach 协议。
    enumerator["dispose"] = new MondFunction((_, args) => MondValue.Undefined);

    return enumerator;
  }

  /// <summary>
  /// 校验方法调用实例是数组，否则抛出带方法名的运行时异常。
  /// </summary>
  /// <param name="methodName">用于报错的原型方法名。</param>
  /// <param name="instance">被调用方法绑定的实例。</param>
  private static void EnsureArray(string methodName, MondValue instance) {
    if (instance.Type != MondValueType.Array)
      throw new MondRuntimeException(MustBeAnArray, methodName);
  }
}
