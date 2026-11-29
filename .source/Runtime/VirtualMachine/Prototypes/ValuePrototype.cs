using Fishwork.Mond.Binding;

namespace Fishwork.Mond.VirtualMachine.Prototypes;

/// <summary>
/// 所有 Mond 值共享的原型方法，例如类型名、字符串表示、序列化与原型查询。
/// Contains members common to ALL values.
/// </summary>
[MondPrototype("Value")]
internal static partial class ValuePrototype {
  internal static MondValue ValueReadOnly;
  public static MondValue Value => ValueReadOnly;

  // 由源生成器生成的 Build 装配标有 MondFunction 的方法，并链接到基原型；这里作为原型链的根节点。
  static ValuePrototype() {
    ValueReadOnly = PrototypeObject.Build(MondValue.Undefined);
  }

  /// <summary>
  /// 返回值的类型名（如 number、object），供脚本做运行时类型判断。
  /// Returns the name of the value's type, such as "number" or "object".
  /// </summary>
  [MondFunction]
  public static string GetType([MondInstance] MondValue instance) {
    return instance.Type.GetName();
  }

  /// <summary>
  /// 返回便于阅读的字符串表示，用于日志和文本拼接。
  /// Returns a human readable string for the value.
  /// </summary>
  [MondFunction]
  public static string ToString([MondInstance] MondValue instance) {
    return instance.ToString();
  }

  /// <summary>
  /// 把值序列化成 Mond 源码文本，便于脚本把数据写回文件后重新加载。
  /// Returns the value written as Mond source, so it can be read back later.
  /// </summary>
  [MondFunction]
  public static string Serialize([MondInstance] MondValue instance) {
    return instance.Serialize();
  }

  /// <summary>
  /// 返回该值的原型对象；普通值通常没有原型，返回 undefined。
  /// Returns the object this value inherits its members from.
  /// </summary>
  [MondFunction]
  public static MondValue GetPrototype([MondInstance] MondValue instance) {
    return instance.Prototype;
  }
}
