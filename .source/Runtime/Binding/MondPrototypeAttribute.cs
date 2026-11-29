using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 内部使用的类绑定特性：把 C# 类型标记为脚本原型，供绑定器生成原型链而非直接实例化绑定。
/// 仅框架内部注册使用，通常不由宿主业务代码直接标注。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
internal class MondPrototypeAttribute : MondBindClassAttribute {
  /// <summary>
  /// 以指定的脚本原型名创建绑定元数据。
  /// </summary>
  /// <param name="name">原型名称，可为空。</param>
  public MondPrototypeAttribute(string name = null)
    : base(name) { }
}
