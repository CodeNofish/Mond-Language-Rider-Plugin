using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 将 C# 静态类暴露为脚本模块，用于向脚本提供全局工具函数，如日志、计时、资源查询等宿主服务。
/// BareMethods 决定模块方法是作为模块字段调用，还是直接以全局函数形式注入脚本环境。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class MondModuleAttribute : MondBindClassAttribute {
  /// <summary>
  /// 是否为裸函数模式：为 true 时方法直接注册为全局函数，调用时无需模块名前缀。
  /// </summary>
  public bool BareMethods { get; }

  /// <summary>
  /// 配置脚本模块名称以及方法是否以全局函数形式暴露。
  /// </summary>
  /// <param name="name">脚本中的模块名，可为空。</param>
  /// <param name="bareMethods">为 true 时省略模块名前缀，适合高频调用的宿主工具函数。</param>
  public MondModuleAttribute(string name = null, bool bareMethods = false)
    : base(name) {
    BareMethods = bareMethods;
  }
}
