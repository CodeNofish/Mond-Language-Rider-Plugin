using System.Linq;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.VirtualMachine.Prototypes;

/// <summary>
/// 对象类型暴露给脚本的原型成员：字段增删改查、原型设置、锁定与枚举。
/// Contains members available on every object.
/// </summary>
[MondPrototype("Object")]
internal static partial class ObjectPrototype {
  internal static MondValue ValueReadOnly;
  public static MondValue Value => ValueReadOnly;

  // 继承 Value 原型，普通对象因此也具备通用方法。
  static ObjectPrototype() {
    ValueReadOnly = PrototypeObject.Build(ValuePrototype.Value);
  }

  private const string MustBeAnObject = "Object.{0}: must be called on an object";
  private const string LockedError = "Object.{0}: " + RuntimeError.ObjectIsLocked;

  /// <summary>
  /// 设置指定键的值，已存在则覆盖；对象被锁定后禁止写入。
  /// Stores a value under the given key, replacing any existing entry.
  /// </summary>
  [MondFunction]
  public static void Add([MondInstance] MondValue instance, MondValue key, MondValue value) {
    EnsureObject("add", instance);

    if (instance.ObjectValue.Locked)
      throw new MondRuntimeException(LockedError, "add");

    // 一旦写入了元方法名这类成员，就打开慢路径标记供虚拟机检查。
    instance.ObjectValue.MayHaveMetamethods = true;
    instance.ObjectValue.Values[key] = value;
  }

  /// <summary>
  /// 清空对象的全部自有字段；锁定对象不可清空。
  /// Removes every entry from the object.
  /// </summary>
  [MondFunction]
  public static void Clear([MondInstance] MondValue instance) {
    EnsureObject("clear", instance);

    if (instance.ObjectValue.Locked)
      throw new MondRuntimeException(LockedError, "clear");

    instance.ObjectValue.Values.Clear();
  }

  /// <summary>
  /// 判断对象自有字段中是否存在指定键，不沿原型链查找。
  /// Returns true when the object has an entry under the given key.
  /// </summary>
  [MondFunction]
  public static bool ContainsKey([MondInstance] MondValue instance, MondValue key) {
    EnsureObject("containsKey", instance);

    return instance.ObjectValue.Values.ContainsKey(key);
  }

  /// <summary>
  /// 判断自有字段中是否存在值等于给定值的条目。
  /// Returns true when any entry holds a value equal to the given one.
  /// </summary>
  [MondFunction]
  public static bool ContainsValue([MondInstance] MondValue instance, MondValue value) {
    EnsureObject("containsValue", instance);

    return instance.ObjectValue.Values.ContainsValue(value);
  }

  /// <summary>
  /// 读取自有字段的值，不存在的键返回 undefined 而不是抛错。
  /// Returns the value stored under the given key, or undefined when there is none.
  /// </summary>
  [MondFunction]
  public static MondValue Get([MondInstance] MondValue instance, MondValue key) {
    EnsureObject("get", instance);

    if (!instance.ObjectValue.Values.TryGetValue(key, out var value))
      return MondValue.Undefined;

    return value;
  }

  /// <summary>
  /// 删除指定键的自有字段，返回是否确实删除了条目；锁定对象不可删除。
  /// Removes the entry under the given key and returns whether one was found.
  /// </summary>
  [MondFunction]
  public static bool Remove([MondInstance] MondValue instance, MondValue key) {
    EnsureObject("remove", instance);

    if (instance.ObjectValue.Locked)
      throw new MondRuntimeException(LockedError, "remove");

    return instance.ObjectValue.Values.Remove(key);
  }

  /// <summary>
  /// 返回自有字段数量，不包含原型链上的成员。
  /// Returns the number of entries in the object.
  /// </summary>
  [MondFunction]
  public static int Length([MondInstance] MondValue instance) {
    EnsureObject("length", instance);

    return instance.ObjectValue.Values.Count;
  }

  /// <summary>
  /// 返回对象枚举器，逐项产出包含 key 与 value 的对象；每次遍历都会分配键列表和闭包。
  /// Returns an enumerator that yields each entry as a key and value pair.
  /// </summary>
  [MondFunction]
  public static MondValue GetEnumerator([MondInstance] MondValue instance) {
    EnsureObject("getEnumerator", instance);

    var enumerator = MondValue.Object();
    // 先快照键列表：遍历过程中增删字段不会导致字典枚举器失效。
    var keys = instance.ObjectValue.Values.Keys.ToList();
    var i = 0;

    enumerator["current"] = MondValue.Undefined;
    enumerator["moveNext"] = MondValue.Function((_, args) => {
      if (i >= keys.Count)
        return false;

      var pair = MondValue.Object();
      pair["key"] = keys[i];
      pair["value"] = instance.ObjectValue.Values[keys[i]];

      enumerator["current"] = pair;
      i++;
      return true;
    });

    enumerator["dispose"] = new MondFunction((_, args) => MondValue.Undefined);

    return enumerator;
  }

  /// <summary>
  /// 设置属性查找时继承的原型对象，并返回该对象本身以便链式调用。
  /// 原型只能是对象、null 或 undefined；形成环时会在属性查找阶段报错。
  /// Sets the object this one inherits its members from and returns the object.
  /// </summary>
  [MondFunction]
  public static MondValue SetPrototype([MondInstance] MondValue instance, MondValue value) {
    EnsureObject("setPrototype", instance);

    if (value.Type != MondValueType.Object && value.Type != MondValueType.Null && value.Type != MondValueType.Undefined)
      throw new MondRuntimeException("Object.setPrototype: prototype value must be an object, null, or undefined");

    instance.Prototype = value;

    return instance;
  }

  /// <summary>
  /// 把对象标记为只读（不可再增删字段），返回该对象本身。
  /// Makes the object read only and returns it.
  /// </summary>
  [MondFunction]
  public static MondValue Lock([MondInstance] MondValue instance) {
    EnsureObject("lock", instance);

    instance.Lock();
    return instance;
  }

  /// <summary>
  /// 先设置原型再锁定对象，常用于一次性构造不可变的原型模板。
  /// Sets the prototype, makes the object read only, and returns it.
  /// </summary>
  [MondFunction]
  public static MondValue SetPrototypeAndLock([MondInstance] MondValue instance, MondValue value) {
    EnsureObject("setPrototypeAndLock", instance);

    SetPrototype(instance, value);
    Lock(instance);

    return instance;
  }

  /// <summary>
  /// 校验方法调用实例是对象，否则抛出带方法名的运行时异常。
  /// </summary>
  /// <param name="methodName">用于报错的原型方法名。</param>
  /// <param name="instance">被调用方法绑定的实例。</param>
  private static void EnsureObject(string methodName, MondValue instance) {
    if (instance.Type != MondValueType.Object)
      throw new MondRuntimeException(MustBeAnObject, methodName);
  }
}
