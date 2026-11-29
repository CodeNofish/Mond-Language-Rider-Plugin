using System;

namespace Fishwork.Mond.Binding;

/// <summary>
/// 标记类绑定中希望暴露给脚本的构造函数，使脚本可以 new 出对应的游戏对象实例。
/// 未标记的构造函数不会注册到脚本侧，以适应只开放受控创建入口的场景。
/// </summary>
[AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false)]
public class MondConstructorAttribute : Attribute { }
