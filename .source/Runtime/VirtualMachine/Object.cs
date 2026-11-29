using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// 脚本对象的运行时表示：以字典保存成员，附带原型链和宿主用户数据。
/// 用位标志维护锁定、原型、代理和元方法状态；代理对象把 Prototype 当作真实目标，Values 存放拦截处理器。
/// </summary>
internal sealed class Object {
  /// <summary>
  /// 对象状态的紧凑位标志，读取时用位测试，写入时只翻转指定位。
  /// </summary>
  [Flags]
  private enum Flags {
    Locked = 1 << 0,
    HasPrototype = 1 << 1,
    IsProxy = 1 << 2,
    MayHaveMetamethods = 1 << 3
  }

  private Flags _flags;

  // 自有成员表；代理对象这里存放的是 handler 而非普通字段
  public readonly Dictionary<MondValue, MondValue> Values;
  public MondValue Prototype;
  public object UserData;

  // 代理对象的元方法/枚举回调需要固定的脚本状态上下文
  private MondState _dispatcherState;

  /// <summary>
  /// 获取元方法分派所用的脚本状态；只允许首次赋值，避免运行中切换归属。
  /// </summary>
  public MondState State {
    get => _dispatcherState;
    set => _dispatcherState ??= value;
  }

  /// <summary>
  /// 代理对象所拦截的真实目标；只有 IsProxy 为真时有效。
  /// </summary>
  /// <returns>被代理的目标值。</returns>
  public MondValue ProxyTarget =>
    IsProxy
      ? Prototype
      : throw new InvalidOperationException("Object is not a proxy, cannot get target");

  /// <summary>
  /// 对象是否被锁定为只读，锁定后所有字段写入都应被拒绝。
  /// </summary>
  public bool Locked {
    get => _flags.HasFlag(Flags.Locked);
    set => SetFlag(ref _flags, Flags.Locked, value);
  }

  /// <summary>
  /// 是否设置了原型；用于快速跳过原型链查找。
  /// </summary>
  public bool HasPrototype {
    get => _flags.HasFlag(Flags.HasPrototype);
    set => SetFlag(ref _flags, Flags.HasPrototype, value);
  }

  /// <summary>
  /// 标记该对象是否为代理，决定 Prototype 字段的语义。
  /// </summary>
  public bool IsProxy {
    get => _flags.HasFlag(Flags.IsProxy);
    set => SetFlag(ref _flags, Flags.IsProxy, value);
  }

  /// <summary>
  /// 对象是否可能定义了元方法；虚拟机据此决定是否需要走慢路径分派。
  /// 一旦置位就不再清零，避免频繁重新扫描成员表。
  /// </summary>
  public bool MayHaveMetamethods {
    get => _flags.HasFlag(Flags.MayHaveMetamethods);
    set => SetFlag(ref _flags, Flags.MayHaveMetamethods, value);
  }

  /// <summary>
  /// 构造普通空对象，成员表初始为空且没有原型。
  /// </summary>
  public Object() {
    Values = new Dictionary<MondValue, MondValue>();
    Prototype = MondValue.Undefined;
    UserData = null;
  }

  /// <summary>
  /// 构造代理对象，用 handler 拦截对 target 的访问。
  /// </summary>
  /// <param name="target">被代理的目标值。</param>
  /// <param name="handler">拦截方法表，不可为 null。</param>
  /// <param name="state">元方法分派使用的脚本状态，不可为 null。</param>
  public Object(MondValue target, Dictionary<MondValue, MondValue> handler, MondState state) {
    Prototype = target;
    Values = handler ?? throw new ArgumentNullException(nameof(handler));
    _dispatcherState = state ?? throw new ArgumentNullException(nameof(state));
    IsProxy = true;
    MayHaveMetamethods = true;
  }

  /// <summary>
  /// 置位或清除单个状态标志，不影响其它位。
  /// </summary>
  /// <param name="flags">目标位标志字段。</param>
  /// <param name="flag">要修改的位。</param>
  /// <param name="value">true 置位，false 清除。</param>
  private static void SetFlag(ref Flags flags, Flags flag, bool value) {
    if (value)
      flags |= flag;
    else
      flags &= ~flag;
  }
}
