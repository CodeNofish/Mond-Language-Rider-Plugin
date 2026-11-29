using System.Collections.Generic;

namespace Fishwork.Mond;

/// <summary>
/// MondValue 的枚举分部：桥接脚本迭代器协议与 C# 的 IEnumerable。
/// 宿主读取脚本返回的数组式对象或把 C# 集合交给脚本遍历时使用。
/// </summary>
public partial struct MondValue {
  /// <summary>
  /// 判断该值是否提供 moveNext 或 getEnumerator，可按脚本迭代器协议遍历。
  /// </summary>
  public bool IsEnumerable {
    get {
      var hasGetEnumerator = this["getEnumerator"].Type == MondValueType.Function;
      var hasEnumeratorFunc = this["moveNext"].Type == MondValueType.Function;

      return hasGetEnumerator || hasEnumeratorFunc;
    }
  }

  /// <summary>
  /// 按脚本迭代器协议遍历当前值：优先使用已有的 moveNext，否则调用 getEnumerator 获取迭代器。
  /// 每次迭代都会在虚拟机中调用脚本函数，开销高于遍历原生 C# 集合。
  /// </summary>
  /// <returns>依次产出的元素；值不可枚举时抛出 MondRuntimeException。</returns>
  public IEnumerable<MondValue> Enumerate(MondState state) {
    var enumerator = this;
    var moveNext = enumerator["moveNext"];

    if (moveNext.Type != MondValueType.Function) {
      var getEnumerator = this["getEnumerator"];
      if (getEnumerator.Type != MondValueType.Function)
        throw new MondRuntimeException("Value is not enumerable");

      enumerator = state.Call(getEnumerator, this);

      moveNext = enumerator["moveNext"];
      if (moveNext.Type != MondValueType.Function)
        throw new MondRuntimeException("Value is not enumerable");
    }

    // moveNext 由脚本实现，返回假表示迭代结束；current 在调用后才有效
    while (state.Call(moveNext, this)) yield return enumerator["current"];
  }

  /// <summary>
  /// 把 C# 集合包装成遵循脚本迭代器协议的对象，供脚本用 for-each 遍历宿主数据。
  /// 包装对象持有枚举器，遍历结束应调用 dispose 释放；一次性序列不要重复遍历。
  /// </summary>
  public static MondValue FromEnumerable(IEnumerable<MondValue> enumerable) {
    var enumerator = enumerable.GetEnumerator();
    var enumerableObj = new MondValue(MondValueType.Object);

    enumerableObj["current"] = Null;

    enumerableObj["moveNext"] = new MondFunction((_, args) => {
      var success = enumerator.MoveNext();
      enumerableObj["current"] = success ? enumerator.Current : Null;
      return success;
    });

    enumerableObj["dispose"] = new MondFunction((_, args) => {
      enumerator.Dispose();
      return Undefined;
    });

    enumerableObj["getEnumerator"] = new MondFunction((_, args) => enumerableObj);

    return enumerableObj;
  }
}
