using Microsoft.CodeAnalysis;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 定义 Mond 源代码生成器报告的所有诊断信息，统一使用 "Mond" 类别。
/// </summary>
internal static class Diagnostics {
  private const string Category = "Mond";

  /// <summary>
  /// 当无法从引用的 Mond 程序集中解析 <c>MondValue</c> 类型时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor MondValueNotFound = new(
    "MOND01",
    "MondValue type symbol was not found",
    "The MondValue type symbol was not found. Are you missing an assembly reference to Mond.", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当无法从引用的 Mond 程序集中解析 <c>MondState</c> 类型时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor MondStateNotFound = new(
    "MOND02",
    "MondState type symbol was not found",
    "The MondState type symbol was not found. Are you missing an assembly reference to Mond.", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当开放式泛型类型标记了 Mond 绑定特性时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor CannotBindGeneric = new(
    "MOND03",
    "Cannot generate Mond bindings for generic types",
    "Open generic types cannot be bound to Mond. Either remove the generic parameters from this or bind closed types which derive from this type instead.", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当 <c>MondClassAttribute</c> 应用于无法实例化的静态类时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor ClassesCannotBeStatic = new(
    "MOND04",
    "Static classes cannot be bound with MondClassAttribute",
    "MondClassAttribute is only meant for classes that can be instantiated. Either switch to MondModuleAttribute or remove the static modifier.", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当绑定类或其任意外层类型缺少 <c>partial</c> 修饰符时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor BoundClassesMustBePartial = new(
    "MOND05",
    "Bound classes and all parent types must have the partial modifier",
    "Bound classes and all parent types must have the partial modifier to support source generation", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当绑定成员不是公共可见、因而无法从脚本调用时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor BoundMembersMustBePublic = new(
    "MOND06",
    "Bound members must be public",
    "Bound class members must have public visibility", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当方法同时标记了 <c>MondFunctionAttribute</c> 和 <c>MondOperatorAttribute</c> 时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor BoundMethodsCannotBeFunctionAndOperator = new(
    "MOND07",
    "Bound methods cannot have both MondFunctionAttribute and MondOperatorAttribute",
    "Methods cannot have both the MondFunctionAttribute and MondOperatorAttribute attributes applied", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当绑定方法声明了无法映射到 Mond 实参类型的参数时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor UnsupportedParameterType = new(
    "MOND08",
    "Method parameter type is not supported",
    "The method parameter type `{0}` is not supported in Mond bindings", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当方法返回类型无法在生成代码中转换为 <c>MondValue</c> 时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor CannotConvertToMondValue = new(
    "MOND09",
    "Cannot convert type to MondValue",
    "The type `{0}` cannot be automatically converted to a MondValue in generated bindings", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当 <c>MondValue</c> 实参无法转换为绑定方法的参数类型时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor CannotConvertFromMondValue = new(
    "MOND10",
    "Cannot convert type from MondValue",
    "The type `{0}` cannot be automatically converted from a MondValue in generated bindings", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当同名方法的多个重载映射到相同的 Mond 实参类型序列、导致运行时无法区分时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor BoundMethodOverloadConflicts = new(
    "MOND11",
    "Bound method has overloads which map to the same MondValue types",
    "The method `{0}` has parameters which map to the same MondValue types as other overloads. Method would not be callable.", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当无法解析 <c>System.Span&lt;T&gt;</c> 类型时报告；<c>params Span&lt;MondValue&gt;</c> 方法需要该类型。
  /// </summary>
  public static readonly DiagnosticDescriptor SpanTypeNotFound = new(
    "MOND12",
    "Span<T> type symbol was not found",
    "The System.Span<T> type symbol was not found. You may need to install the System.Memory package if you are trying to build on an older version of .NET.", Category,
    DiagnosticSeverity.Error, true);

  /// <summary>
  /// 当绑定方法的 <c>params</c> 参数使用了 <c>Span&lt;MondValue&gt;</c> 以外的类型时报告。
  /// </summary>
  public static readonly DiagnosticDescriptor BoundMethodParamsMustBeSpan = new(
    "MOND13",
    "Bound method using `params` must use Span<MondValue> as its argument type",
    "The type `{0}` cannot be used for `params` in bound methods - you must use `params Span<MondValue>` instead", Category,
    DiagnosticSeverity.Error, true);
}
