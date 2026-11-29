using Fishwork.Mond.Binding;

namespace Fishwork.Mond.VirtualMachine.Prototypes;

/// <summary>
/// 函数类型暴露给脚本的原型成员，构建在通用 Value 原型之上。
/// Contains members available on every function.
/// </summary>
[MondPrototype("Function")]
internal static partial class FunctionPrototype {
  internal static MondValue ValueReadOnly;
  public static MondValue Value => ValueReadOnly;

  // 继承 Value 原型，使函数也能调用 tostring、gettype 等通用方法。
  static FunctionPrototype() {
    ValueReadOnly = PrototypeObject.Build(ValuePrototype.Value);
  }

  private const string MustBeAFunction = "Function.{0}: must be called on a function";

  /// <summary>
  /// 返回脚本中声明的函数名；原生函数、匿名函数或缺少调试信息时返回 undefined。
  /// Returns the declared name of the function, or undefined when it has none.
  /// </summary>
  [MondFunction]
  public static MondValue GetName([MondInstance] MondValue instance) {
    EnsureFunction("getName", instance);

    var closure = instance.FunctionValue;
    // 宿主原生函数没有 Mond 源码声明，自然也没有名字可取。
    if (closure.Type != ClosureType.Mond)
      return MondValue.Undefined;

    var program = closure.Program;
    // 函数名只存在于调试信息中；发布版剥离调试信息后只能得到 undefined。
    var function = program.DebugInfo?.FindFunction(closure.Address);
    if (function == null)
      return MondValue.Undefined;

    return closure.Program.Strings[function.Value.Name];
  }

  /// <summary>
  /// 校验调用实例确实是函数，否则抛出带方法名的脚本运行时异常。
  /// </summary>
  /// <param name="methodName">用于报错的原型方法名。</param>
  /// <param name="instance">被调用方法绑定的实例。</param>
  private static void EnsureFunction(string methodName, MondValue instance) {
    if (instance.Type != MondValueType.Function)
      throw new MondRuntimeException(MustBeAFunction, methodName);
  }
}
