using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Core;

/// <summary>
/// 为 Mond 脚本提供代理对象创建功能，把目标对象的成员读写转发给脚本侧处理器，
/// 可用于实现拦截、日志、只读视图等元编程需求。
/// </summary>
[MondModule("Proxy", true)]
internal partial class ProxyModule {
  /// <summary>
  /// 把目标值包装成代理对象，成员访问由脚本提供的处理器接管。
  /// </summary>
  /// <param name="target">被代理的目标值，自身内容保持不变。</param>
  /// <param name="handler">脚本侧处理器对象，必须是 Object 类型。</param>
  [MondFunction]
  public MondValue ProxyCreate(MondState state, MondValue target, MondValue handler) {
    // 代理语义依赖处理器对象上的成员，传入其他类型时直接拒绝。
    if (handler.Type != MondValueType.Object)
      throw new MondRuntimeException("proxyCreate: handler must be an object");

    return MondValue.ProxyObject(target, handler, state);
  }
}
