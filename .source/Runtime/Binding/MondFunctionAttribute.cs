using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 标记类或模块绑定中要暴露给脚本的方法或属性。
/// 可用 Name 指定脚本侧名称，便于为游戏逻辑提供简明或符合脚本习惯的 API。
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = false)]
public class MondFunctionAttribute : Attribute {
  /// <summary>
  /// 脚本侧可见的成员名；为空时绑定器采用成员原始名称。
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// 配置暴露给脚本的成员名称。
  /// </summary>
  /// <param name="name">脚本中调用该方法或属性时使用的名称，可为空。</param>
  public MondFunctionAttribute(string name = null) {
    Name = name;
  }
}
