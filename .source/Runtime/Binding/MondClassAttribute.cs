using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 将 C# 类型暴露为脚本可实例化的类绑定；常用于把游戏逻辑对象（如角色、技能、道具）交给脚本创建和访问。
/// 通过 Name 指定脚本侧类名，AllowReturn 控制该类型实例能否作为绑定函数的返回值传入脚本。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class MondClassAttribute : MondBindClassAttribute {
  /// <summary>
  /// Allows the type to be used as a return value from other functions.
  /// </summary>
  public bool AllowReturn { get; set; }

  public MondClassAttribute(string name = null)
    : base(name) {
    AllowReturn = true;
  }
}
