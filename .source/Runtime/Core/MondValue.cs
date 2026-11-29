using System;
using System.Collections.Generic;
using Fishwork.Mond.VirtualMachine;
using Fishwork.Mond.VirtualMachine.Prototypes;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using Closure = Fishwork.Mond.VirtualMachine.Closure;

namespace Fishwork.Mond;

/// <summary>
/// 脚本运行时的统一值容器：用显式布局在同一块内存上保存类型标签及数字、字符串、数组、对象或函数数据。
/// 结构体按值传递且为只读，运算符先走数值快路径，再回退到元方法派发；适合虚拟机高频读写场景。
/// </summary>
[StructLayout(LayoutKind.Explicit)]
public readonly partial struct MondValue : IEquatable<MondValue>, IComparable<MondValue> {
  // 常用常量预创建为静态只读值，避免脚本判空与判未定义时反复构造
  public static readonly MondValue Undefined = new(MondValueType.Undefined);
  public static readonly MondValue Null = new(MondValueType.Null);
  public static readonly MondValue True = new(MondValueType.True);
  public static readonly MondValue False = new(MondValueType.False);

  [FieldOffset(0)]
  private readonly MondValueType _type;

  // Stored in the padding after _type so it costs nothing. Without this every
  // field lookup would recompute the string's (uncached) hash code.
  [FieldOffset(4)]
  private readonly int _stringHash;

  [FieldOffset(8)]
  private readonly double _numberValue;

  [FieldOffset(16)]
  internal readonly VirtualMachine.Object ObjectValue;

  [FieldOffset(16)]
  internal readonly List<MondValue> ArrayValue;

  [FieldOffset(16)]
  private readonly string _stringValue;

  [FieldOffset(16)]
  internal readonly Closure FunctionValue;

  /// <summary>
  /// Construct a new MondValue. Should only be used for Object or Array.
  /// </summary>
  private MondValue(MondValueType type) {
    _type = type;
    _stringHash = 0;
    _numberValue = 0;

    switch (type) {
    case MondValueType.Undefined:
    case MondValueType.Null:
    case MondValueType.True:
    case MondValueType.False:
      ObjectValue = null;
      ArrayValue = null;
      _stringValue = null;
      FunctionValue = null;
      break;

    case MondValueType.Object:
      ArrayValue = null;
      _stringValue = null;
      FunctionValue = null;
      ObjectValue = new VirtualMachine.Object();
      break;

    case MondValueType.Array:
      ObjectValue = null;
      _stringValue = null;
      FunctionValue = null;
      ArrayValue = new List<MondValue>();
      break;

    default:
      throw new MondException("Incorrect MondValue constructor use");
    }
  }

  /// <summary>
  /// Construct a new Object MondValue and attach a MondState to it. Should be used if using metamethods.
  /// </summary>
  private MondValue(MondState state)
    : this(MondValueType.Object) {
    ObjectValue.State = state ?? throw new ArgumentNullException(nameof(state));
  }

  /// <summary>
  /// Construct a new proxy Object MondValue.
  /// </summary>
  private MondValue(MondValue target, MondValue handler, MondState state) {
    if (handler.Type != MondValueType.Object)
      throw new ArgumentException("Proxy handler must be an object", nameof(handler));

    if (state == null)
      throw new ArgumentNullException(nameof(state));

    _type = MondValueType.Object;
    ObjectValue = new VirtualMachine.Object(target, handler.ObjectValue.Values, state);
  }

  /// <summary>
  /// Construct a new Number MondValue with the specified value.
  /// </summary>
  private MondValue(double value) {
    _type = MondValueType.Number;
    _stringHash = 0;
    _numberValue = value;

    ObjectValue = null;
    ArrayValue = null;
    _stringValue = null;
    FunctionValue = null;
  }

  /// <summary>
  /// Construct a new String MondValue with the specified value.
  /// </summary>
  private MondValue(string value) {
    if (ReferenceEquals(value, null))
      throw new ArgumentNullException(nameof(value));

    _type = MondValueType.String;
    _numberValue = 0;
    _stringHash = value.GetHashCode();
    _stringValue = value;

    ObjectValue = null;
    ArrayValue = null;
    FunctionValue = null;
    _stringValue = value;
  }

  /// <summary>
  /// Construct a new Function MondValue with the specified value.
  /// </summary>
  private MondValue(MondFunction function) {
    if (ReferenceEquals(function, null))
      throw new ArgumentNullException(nameof(function));

    _type = MondValueType.Function;
    _stringHash = 0;
    _numberValue = 0;

    ObjectValue = null;
    ArrayValue = null;
    _stringValue = null;
    FunctionValue = new Closure(function);
  }

  /// <summary>
  /// Construct a new Array MondValue with the specified values.
  /// </summary>
  private MondValue(IEnumerable<MondValue> values)
    : this(MondValueType.Array) {
    if (ReferenceEquals(values, null))
      throw new ArgumentNullException(nameof(values));

    var arr = ArrayValue;
    foreach (var item in values) arr.Add(item);
  }

  internal MondValue(Closure closure) {
    _type = MondValueType.Function;
    _stringHash = 0;
    _numberValue = 0;

    ObjectValue = null;
    ArrayValue = null;
    _stringValue = null;
    FunctionValue = closure;
  }

  /// <summary>
  /// Gets the type of this value.
  /// </summary>
  public MondValueType Type {
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    get => _type;
  }

  /// <summary>
  /// Get or set values in the Object or Array or its' prototype.
  /// </summary>
  public MondValue this[in MondValue index] {
    get {
      if (Type == MondValueType.Array && (index.Type == MondValueType.Number || index.Type == MondValueType.Object)) {
        var n = (int)index;

        // 负数下标从数组末尾计数，符合脚本侧习惯
        if (n < 0)
          n += ArrayValue.Count;

        if (n < 0 || n >= ArrayValue.Count)
          throw new MondRuntimeException(RuntimeError.IndexOutOfBounds);

        return ArrayValue[n];
      }

      MondValue indexValue;
      if (Type == MondValueType.Object) {
        if (ObjectValue.IsProxy && TryProxyGet(index, out indexValue))
          return indexValue;

        if (ObjectValue.Values.TryGetValue(index, out indexValue))
          return indexValue;
      }

      var i = 0;
      ref readonly var prototype = ref GetPrototypeReadOnly();

      while (prototype.Type == MondValueType.Object) {
        var currentObjValue = prototype.ObjectValue;
        if (currentObjValue.Values.TryGetValue(index, out indexValue))
          return indexValue;

        prototype = ref prototype.GetPrototypeReadOnly();
        i++;

        // 限制原型链深度，防止环形原型导致查找无限循环
        if (i > 100)
          throw new MondRuntimeException(RuntimeError.CircularPrototype);
      }

      return Undefined;
    }
    set {
      if (Type == MondValueType.Array && (index.Type == MondValueType.Number || index.Type == MondValueType.Object)) {
        var n = (int)index;

        if (n < 0)
          n += ArrayValue.Count;

        if (n < 0 || n >= ArrayValue.Count)
          throw new MondRuntimeException(RuntimeError.IndexOutOfBounds);

        ArrayValue[n] = value;
        return;
      }

      if (Type == MondValueType.Object) {
        // 锁定对象（含原型）禁止脚本改写字段，保护绑定对象结构
        if (ObjectValue.Locked)
          throw new MondRuntimeException(RuntimeError.ObjectIsLocked);

        // 代理对象把写入交给 set 陷阱；陷阱未处理时才落到自身字段
        if (ObjectValue.IsProxy && TryProxySet(index, value))
          return;

        // 只有写入可能的元方法名时才置位，避免日常字段写入触发元方法查找开销
        if (!ObjectValue.MayHaveMetamethods && MayBeMetamethodName(index))
          ObjectValue.MayHaveMetamethods = true;

        ObjectValue.Values[index] = value;
        return;
      }

      throw new MondRuntimeException(RuntimeError.CantCreateField, Type.GetName());
    }
  }

  // Don't inline these because it will bring the Metamethod cctor check into the hot get/set paths
  /// <summary>
  /// 尝试通过代理的 get 陷阱读取字段；返回 false 表示陷阱不存在，调用方继续常规查找。
  /// </summary>
  [MethodImpl(MethodImplOptions.NoInlining)]
  private bool TryProxyGet(in MondValue index, out MondValue result) {
    return TryDispatch(Metamethod.Get, out result, ObjectValue.ProxyTarget, index);
  }

  /// <summary>
  /// 尝试通过代理的 set 陷阱写入字段；返回 false 表示调用方需自行写入。
  /// </summary>
  [MethodImpl(MethodImplOptions.NoInlining)]
  private bool TryProxySet(in MondValue index, in MondValue value) {
    return TryDispatch(Metamethod.Set, out _, ObjectValue.ProxyTarget, index, value);
  }

  /// <summary>
  /// 粗判字段名是否可能是元方法名：仅以下划线开头才需要进一步检查。
  /// </summary>
  private static bool MayBeMetamethodName(in MondValue index) {
    return index.Type == MondValueType.String &&
           index._stringValue.Length > 0 &&
           index._stringValue[0] == '_';
  }

  /// <summary>
  /// Adds to a field defined directly on this object, without going through the normal
  /// indexer. Returns false when the fast path does not apply - the caller must then fall
  /// back to the indexer, which handles proxies, prototypes and metamethods.
  /// 这是复合赋值的快路径：直接修改自身字段，避免走索引器与元方法派发；NET6+ 下用引用避免二次查找。
  /// </summary>
  internal bool TryAddToOwnField(in MondValue index, in MondValue right) {
    var obj = GetOwnFieldTarget();
    if (obj == null) return false;

#if NET6_0_OR_GREATER
            ref var field = ref CollectionsMarshal.GetValueRefOrNullRef(obj.Values, index);
            if (Unsafe.IsNullRef(ref field))
            {
                return false;
            }

            field += right;
            return true;
#else
    if (!obj.Values.TryGetValue(index, out var value)) return false;

    obj.Values[index] = value + right;
    return true;
#endif
  }

  /// <summary>
  /// Subtracts from a field defined directly on this object. See <see cref="TryAddToOwnField"/>.
  /// </summary>
  internal bool TrySubtractFromOwnField(in MondValue index, in MondValue right) {
    var obj = GetOwnFieldTarget();
    if (obj == null) return false;

#if NET6_0_OR_GREATER
            ref var field = ref CollectionsMarshal.GetValueRefOrNullRef(obj.Values, index);
            if (Unsafe.IsNullRef(ref field))
            {
                return false;
            }

            field -= right;
            return true;
#else
    if (!obj.Values.TryGetValue(index, out var value)) return false;

    obj.Values[index] = value - right;
    return true;
#endif
  }

  /// <summary>
  /// Returns the backing object when in-place field updates are safe, otherwise null. The
  /// field itself must still be verified to exist on the object - if it only exists on a
  /// prototype, the update has to create a new field instead of modifying the prototype.
  /// </summary>
  private VirtualMachine.Object GetOwnFieldTarget() {
    if (Type != MondValueType.Object) return null;

    var obj = ObjectValue;
    return obj.Locked || obj.IsProxy ? null : obj;
  }

  /// <summary>
  /// Gets the dictionary instance used to store this object's values.
  /// </summary>
  public IDictionary<MondValue, MondValue> AsDictionary {
    get {
      if (Type != MondValueType.Object)
        throw new InvalidOperationException("MondValue.AsDictionary is only valid on objects");

      // the caller can add anything it wants through this, so we have to assume metamethods may show up in it
      ObjectValue.MayHaveMetamethods = true;

      return ObjectValue.Values;
    }
  }

  /// <summary>
  /// Gets the list instance used to store this array's values.
  /// </summary>
  public IList<MondValue> AsList {
    get {
      if (Type != MondValueType.Array)
        throw new InvalidOperationException("MondValue.AsList is only valid on arrays");

      return ArrayValue;
    }
  }

  /// <summary>
  /// 返回当前值应使用的原型：对象优先用自身原型，否则按类型回退到各内建原型。
  /// </summary>
  private ref readonly MondValue GetPrototypeReadOnly() {
    switch (Type) {
    case MondValueType.Object:
      if (ObjectValue.HasPrototype)
        return ref ObjectValue.Prototype;

      return ref ObjectPrototype.ValueReadOnly;

    case MondValueType.Array:
      return ref ArrayPrototype.ValueReadOnly;

    case MondValueType.Number:
      return ref NumberPrototype.ValueReadOnly;

    case MondValueType.String:
      return ref StringPrototype.ValueReadOnly;

    case MondValueType.Function:
      return ref FunctionPrototype.ValueReadOnly;

    default:
      return ref ValuePrototype.ValueReadOnly;
    }
  }

  /// <summary>
  /// Gets the prototype object for this value.
  /// 
  /// <para>
  /// Sets the prototype object for this object. If set to MondValue.Undefined
  /// or null, the default prototype will be used. If set to MondValue.Null,
  /// ValuePrototype will be used.
  /// </para>
  /// 修改原型会改变对象的字段查找路径；绑定对象与已锁定对象不允许设置。
  /// </summary>
  public MondValue Prototype {
    get => GetPrototypeReadOnly();
    set {
      if (Type != MondValueType.Object)
        throw new MondRuntimeException("Prototypes can only be set on objects");

      if (ObjectValue.Locked)
        throw new MondRuntimeException(RuntimeError.ObjectIsLocked);

      if (ObjectValue.IsProxy)
        throw new MondRuntimeException(RuntimeError.ProxyObjectCannotSetPrototype);

      if (value.Type == MondValueType.Undefined) {
        ObjectValue.HasPrototype = false;
        ObjectValue.Prototype = Undefined;
        return;
      }

      if (value.Type == MondValueType.Null)
        value = ValuePrototype.Value;
      else if (value.Type != MondValueType.Object)
        throw new MondRuntimeException("Prototypes must be an object, null, or undefined");

      ObjectValue.HasPrototype = true;
      ObjectValue.Prototype = value;
    }
  }

  /// <summary>
  /// Gets or sets the user data value of an Object.
  /// 绑定层用它保存对应的 C# 实例，脚本不直接访问；仅对象类型可用。
  /// </summary>
  public object UserData {
    get {
      if (Type != MondValueType.Object)
        throw new MondRuntimeException("UserData is only available on Objects");

      return ObjectValue.UserData;
    }
    set {
      if (Type != MondValueType.Object)
        throw new MondRuntimeException("UserData is only available on Objects");

      ObjectValue.UserData = value;
    }
  }

  /// <summary>
  /// Locks an Object to prevent modification from scripts. All prototypes should be locked.
  /// 锁定是单向操作，无法解锁；绑定对象与原型创建后应立即调用。
  /// </summary>
  public void Lock() {
    if (Type != MondValueType.Object)
      throw new MondRuntimeException("Cannot lock non-object");

    ObjectValue.Locked = true;
  }

  /// <summary>
  /// 对象是否已被锁定；非对象类型始终为 false。
  /// </summary>
  public bool IsLocked => Type == MondValueType.Object && ObjectValue.Locked;

  /// <summary>
  /// 实现脚本的 in 运算：字符串判子串、数组判元素、对象查字段并可派发 __in。
  /// </summary>
  public bool Contains(in MondValue search) {
    if (Type == MondValueType.String && search.Type == MondValueType.String)
      return _stringValue.Contains(search._stringValue);

    if (Type == MondValueType.Object) {
      if (ObjectValue.Values.ContainsKey(search))
        return true;

      if (TryDispatch(Metamethod.In, out var result, this, search))
        return result;

      return false;
    }

    if (Type == MondValueType.Array)
      return ArrayValue.Contains(search);

    ThrowCantUseOperatorOnTypes("in", Type, search.Type);
    return false; // impossible
  }

  /// <summary>
  /// 统一的切片实现：支持负索引、负步长与省略边界，返回新数组而非共享底层存储。
  /// 参数非法时抛出对应脚本运行时异常，切片较大时会产生新数组分配。
  /// </summary>
  private static T[] SliceImpl<T>(IList<T> values, MondValue? start, MondValue? end, MondValue? step) {
    int ToIntOrDefault(MondValue? value, int defaultValue) {
      if (value == null || !value.Value)
        return defaultValue;

      return (int)value.Value;
    }

    // get start value
    var startIndex = ToIntOrDefault(start, 0);

    if (startIndex < 0)
      startIndex += values.Count;

    if (startIndex < 0 || (startIndex >= values.Count && values.Count > 0))
      throw new MondRuntimeException(RuntimeError.SliceStartBounds);

    // get end value
    var endIndex = ToIntOrDefault(end, Math.Max(0, values.Count - 1));

    if (endIndex < 0)
      endIndex += values.Count;

    if (endIndex < 0 || (endIndex >= values.Count && values.Count > 0))
      throw new MondRuntimeException(RuntimeError.SliceEndBounds);

    // get step value
    var stepValue = ToIntOrDefault(step, startIndex <= endIndex ? 1 : -1);

    if (stepValue == 0)
      throw new MondRuntimeException(RuntimeError.SliceStepZero);

    // allow reversing with default indices, ex: [::-1]
    if (stepValue < 0 && (start == null || !start.Value) && (end == null || !end.Value)) {
      startIndex = Math.Max(0, values.Count - 1);
      endIndex = 0;
    }

    // make sure the range makes sense
    if ((stepValue < 0 && endIndex > startIndex) || (stepValue > 0 && startIndex > endIndex))
      throw new MondRuntimeException(RuntimeError.SliceInvalid); // TODO: better error message

    // find size of slice
    int length;

    if (values.Count == 0 && startIndex == 0 && endIndex == 0) {
      length = 0; // allow cloning empty arrays
    } else {
      var range = endIndex - startIndex + Math.Sign(stepValue);
      length = range / stepValue + (range % stepValue != 0 ? 1 : 0);
    }

    // copy values to new array
    var result = new T[length];

    var src = startIndex;
    for (var dst = 0; dst < length; src += stepValue, dst++) result[dst] = values[src];

    return result;
  }

  /// <summary>
  /// 对字符串或数组按 start:end:step 取子序列；对象需实现 __slice，其他类型抛异常。
  /// </summary>
  public MondValue Slice(MondValue? start = null, MondValue? end = null, MondValue? step = null) {
    if (Type == MondValueType.String)
      return new string(SliceImpl(_stringValue.ToCharArray(), start, end, step));

    if (Type == MondValueType.Array)
      return new MondValue(SliceImpl(ArrayValue, start, end, step));

    if (Type == MondValueType.Object) {
      if (TryDispatch(Metamethod.Slice, out var result, this, start ?? Undefined, end ?? Undefined, step ?? Undefined))
        return result;

      throw new MondRuntimeException(RuntimeError.SliceMissingMethod);
    }

    throw new MondRuntimeException(RuntimeError.SliceWrongType, Type.GetName());
  }

  /// <summary>
  /// 脚本相等语义：对象可派发 __eq，容器与函数按引用比较，数值按值比较，字符串先比缓存哈希。
  /// </summary>
  public bool Equals(in MondValue other) {
    switch (Type) {
    case MondValueType.Object:
      if (TryDispatch(Metamethod.Eq, out var result, this, other))
        return result;

      return other.Type == MondValueType.Object && ReferenceEquals(ObjectValue, other.ObjectValue);

    case MondValueType.Array:
      return other.Type == MondValueType.Array && ReferenceEquals(ArrayValue, other.ArrayValue);

    case MondValueType.Number:
      // ReSharper disable once CompareOfFloatsByEqualityOperator
      return other.Type == MondValueType.Number && _numberValue == other._numberValue;

    case MondValueType.String:
      if (other.Type != MondValueType.String)
        return false;

      // constant strings from the same program are usually the same instance
      return ReferenceEquals(_stringValue, other._stringValue) ||
             (_stringHash == other._stringHash && _stringValue == other._stringValue);

    case MondValueType.Function:
      return other.Type == MondValueType.Function && ReferenceEquals(FunctionValue, other.FunctionValue);

    default:
      return Type == other.Type;
    }
  }

  bool IEquatable<MondValue>.Equals(MondValue other) {
    return Equals(other);
  }

  /// <summary>
  /// 基于脚本相等与大于运算得出排序次序，供宿主对脚本值列表排序。
  /// </summary>
  public int CompareTo(in MondValue other) {
    if (this == other)
      return 0;

    return this > other ? 1 : -1;
  }

  int IComparable<MondValue>.CompareTo(MondValue other) {
    return CompareTo(other);
  }

  public override bool Equals(object other) {
    return other is MondValue otherValue && Equals(otherValue);
  }

  /// <summary>
  /// 按类型生成哈希表键：字符串复用构造时缓存的哈希，对象可派发 __hash 元方法。
  /// 对象与数组的默认哈希基于引用，不要跨脚本状态持久化。
  /// </summary>
  public override int GetHashCode() {
    switch (Type) {
    case MondValueType.Undefined:
      return int.MinValue;

    case MondValueType.Null:
      return int.MaxValue;

    case MondValueType.True:
      return 1;

    case MondValueType.False:
      return 0;

    case MondValueType.Object:
      if (TryDispatch(Metamethod.Hash, out var result, this)) {
        if (result.Type != MondValueType.Number)
          throw new MondRuntimeException(RuntimeError.HashWrongType);

        return (int)result;
      }

      return ObjectValue.GetHashCode();

    case MondValueType.Array:
      return ArrayValue.GetHashCode();

    case MondValueType.Number:
      return _numberValue.GetHashCode();

    case MondValueType.String:
      return _stringHash;

    case MondValueType.Function:
      return FunctionValue.GetHashCode();
    }

    throw new NotSupportedException();
  }

  /// <summary>
  /// 把值转成脚本显示文本：对象可派发 __string，数值使用往返格式保证可重新解析。
  /// </summary>
  public override string ToString() {
    switch (Type) {
    case MondValueType.True:
      return "true";
    case MondValueType.False:
      return "false";
    case MondValueType.Object: {
      if (TryDispatch(Metamethod.String, out var result, this)) {
        if (result.Type != MondValueType.String)
          throw new MondRuntimeException(RuntimeError.StringCastWrongType);

        return result._stringValue;
      }

      return "object";
    }
    case MondValueType.Number:
      return _numberValue.ToString("R");
    case MondValueType.String:
      return _stringValue;
    default:
      return Type.GetName();
    }
  }

  /// <summary>
  /// 沿自身及原型链查找并调用元方法；返回 false 表示未找到，调用方需走默认语义。
  /// 查找不能直接复用索引器，否则会在元方法内部再次触发索引器造成递归。
  /// </summary>
  internal bool TryDispatch(in MondValue name, out MondValue result, params Span<MondValue> args) {
    if (Type != MondValueType.Object) {
      result = Undefined;
      return false;
    }

    // we can't use the indexer for metamethod lookups because that
    // could lead to infinite recursion, so we have a simplified
    // lookup here

    MondState state = null;
    MondValue callable;

    ref readonly var current = ref this;
    while (true) {
      if (current.ObjectValue.MayHaveMetamethods &&
          current.ObjectValue.Values.TryGetValue(name, out callable)) {
        // we need to use the state from the metamethod's object
        state = current.ObjectValue.State;
        break;
      }

      current = ref current.GetPrototypeReadOnly();

      if (current.Type != MondValueType.Object) {
        callable = Undefined;
        break;
      }
    }

    if (callable == Undefined) {
      result = Undefined;
      return false;
    }

    if (state == null)
      throw new MondRuntimeException("MondValue must have an attached state to use metamethods");

    result = state.Call(callable, args);
    return true;
  }
}
