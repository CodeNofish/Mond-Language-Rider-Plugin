using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 标记可由宿主程序绑定并注册到 Mond 脚本环境的类型：所有类式绑定特性的公共基类。
/// 派生特性决定类型在脚本中呈现为模块、类还是原型，供绑定器统一读取注册名称。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public abstract class MondBindClassAttribute : Attribute {
  /// <summary>
  /// 类型在脚本中注册的名称；为空时绑定器通常按 C# 类型名或调用方指定的默认名处理。
  /// </summary>
  public string Name { get; }

  /// <summary>
  /// 由派生特性传入脚本侧注册名称，完成绑定元数据的初始化。
  /// </summary>
  /// <param name="name">脚本中暴露的类型名，可为空。</param>
  protected MondBindClassAttribute(string name) {
    Name = name;
  }
}
