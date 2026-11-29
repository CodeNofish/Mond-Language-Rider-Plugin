using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 标记绑定方法的某个参数接收脚本调用对象自身（类似实例方法的 this）。
/// 用于把宿主对象以参数形式传给静态绑定函数，从而支持脚本侧的点号调用语法。
/// </summary>
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false)]
public class MondInstanceAttribute : Attribute { }
