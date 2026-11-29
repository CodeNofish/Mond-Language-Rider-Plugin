using System;
using System.Collections.Generic;
using System.ComponentModel;
using JetBrains.Annotations;

namespace Fishwork.Mond;

/// <summary>
/// MondValue 的工厂方法分部：提供从宿主 C# 数据创建脚本值的统一入口。
/// 游戏逻辑向脚本传递参数或初始化全局表时使用，避免调用方直接依赖内部结构。
/// </summary>
public partial struct MondValue {
  /// <summary>
  /// 创建数值脚本值，对应宿主 double。
  /// </summary>
  public static MondValue Number(double value) {
    return new MondValue(value);
  }

  /// <summary>
  /// 创建字符串脚本值。
  /// </summary>
  public static MondValue String([NotNull] string value) {
    return new MondValue(value);
  }

  /// <summary>
  /// 把宿主静态函数包装为可调用的脚本函数值。
  /// </summary>
  public static MondValue Function([NotNull] MondFunction value) {
    return new MondValue(value);
  }

  /// <summary>
  /// 创建绑定到指定状态的对象，可附带初始键值对；绑定对象需要状态才能解析原型与全局变量。
  /// </summary>
  public static MondValue Object([NotNull] MondState state, IEnumerable<KeyValuePair<MondValue, MondValue>> entries = null) {
    if (state == null)
      throw new ArgumentNullException(nameof(state));

    var value = new MondValue(state);

    if (entries != null) {
      var dict = value.AsDictionary;
      foreach (var kvp in entries) dict.Add(kvp.Key, kvp.Value);
    }

    return value;
  }

  /// <summary>
  /// 创建不绑定状态的独立对象，可附带初始键值对；适合作为纯数据容器传给脚本。
  /// </summary>
  public static MondValue Object(IEnumerable<KeyValuePair<MondValue, MondValue>> entries = null) {
    var value = new MondValue(MondValueType.Object);

    if (entries != null) {
      var dict = value.AsDictionary;
      foreach (var kvp in entries) dict.Add(kvp.Key, kvp.Value);
    }

    return value;
  }

  /// <summary>
  /// 创建脚本数组；传入序列时会逐项复制，适合把宿主列表一次性传入脚本。
  /// </summary>
  public static MondValue Array(IEnumerable<MondValue> values = null) {
    // 无初值时直接创建空数组，避免为 null 序列做无谓分配
    if (values == null) return new MondValue(MondValueType.Array);

    return new MondValue(values);
  }

  /// <summary>
  /// 创建脚本代理对象：对 target 的读写由 handler 中的 get/set 等陷阱接管。
  /// 用于给游戏对象附加自定义访问行为，handler 必须是对象且与目标属于同一状态。
  /// </summary>
  public static MondValue ProxyObject(MondValue target, MondValue handler, [NotNull] MondState state) {
    // 陷阱集合必须放在对象上，否则虚拟机无法按元方法查找
    if (handler.Type != MondValueType.Object)
      throw new ArgumentException("Proxy handler must be an object");

    if (state == null)
      throw new ArgumentNullException(nameof(state));

    var value = new MondValue(target, handler, state);
    return value;
  }

  /// <summary>
  /// 由绑定层内部调用，把 C# 实例包装成带指定原型的脚本对象，UserData 保存宿主引用。
  /// 包装后对象会被锁定，防止脚本任意改写绑定对象的字段结构。
  /// </summary>
  [EditorBrowsable(EditorBrowsableState.Never)]
  public static MondValue ClassInstance<T>([NotNull] MondState state, [NotNull] T instance, string prototypeName)
    where T : class {
    if (state == null)
      throw new ArgumentNullException(nameof(state));

    if (instance == null)
      throw new ArgumentNullException(nameof(instance));

    if (!state.TryFindPrototype(prototypeName, out var prototype))
      throw new MondRuntimeException($"Could not find prototype for bound class in the current Mond state: {prototypeName}");

    var obj = new MondValue(state);
    obj.Prototype = prototype;
    obj.UserData = instance;
    obj.Lock();
    return obj;
  }
}
