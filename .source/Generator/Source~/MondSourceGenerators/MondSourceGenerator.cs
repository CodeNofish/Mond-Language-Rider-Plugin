using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 增量源代码生成器，为带有 Mond 绑定特性的类生成绑定，并可选地生成描述所有暴露内容的 JSON 定义文件。
/// </summary>
[Generator]
public partial class MondSourceGenerator : IIncrementalGenerator {
  /// <summary>
  /// 注册用于查找绑定候选的语法提供程序，以及用于生成绑定的源输出。
  /// </summary>
  public void Initialize(IncrementalGeneratorInitializationContext context) {
#if DEBUG && false
    if (!Debugger.IsAttached) {
      Debugger.Launch();
    }
#endif

    var candidates = context.SyntaxProvider
      .CreateSyntaxProvider(
        static (node, _) => node is ClassDeclarationSyntax,
        static (ctx, _) => BindingCandidate.TryCreate(ctx))
      .Where(static candidate => candidate != null)
      .Collect();

    var input = context.CompilationProvider
      .Combine(candidates)
      .Combine(context.AnalyzerConfigOptionsProvider);

    context.RegisterSourceOutput(
      input,
      static (spc, source) => Execute(spc, source.Left.Left, source.Left.Right, source.Right));
  }

  /// <summary>
  /// 验证所有候选并报告诊断，为每个有效的原型、模块和类生成源文件，最后输出可选的定义文件。
  /// </summary>
  private static void Execute(SourceProductionContext context, Compilation compilation, ImmutableArray<BindingCandidate> candidates, AnalyzerConfigOptionsProvider options) {
    // Unity 会把分析器应用到所有程序集；没有绑定候选的程序集通常没有引用 Mond，
    // 提前返回可避免在这些程序集上误报 MOND01/MOND02。
    if (candidates.IsEmpty) return;

    if (!TypeLookup.TryCreate(context, compilation, out var types)) return;

    var prototypes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
    var modules = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
    var classes = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
    var missingPartials = new HashSet<Location>();

    foreach (var candidate in candidates) {
      if (candidate.MissingPartialLocation != null) missingPartials.Add(candidate.MissingPartialLocation);

      if (candidate.IsPrototype) prototypes.Add(candidate.Symbol);

      if (candidate.IsModule) modules.Add(candidate.Symbol);

      if (candidate.IsClass) classes.Add(candidate.Symbol);
    }

    foreach (var location in missingPartials) {
      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundClassesMustBePartial, location));
    }

    foreach (var prototype in prototypes) {
      if (prototype.Arity != 0) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CannotBindGeneric, prototype.Locations.First()));
        continue;
      }

      context.AddSource($"{FullName(prototype)}.Prototype.g.cs", GenerateWith(context, types, prototype, PrototypeBindings));
    }

    foreach (var module in modules) {
      if (module.Arity != 0) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CannotBindGeneric, module.Locations.First()));
        continue;
      }

      context.AddSource($"{FullName(module)}.Module.g.cs", GenerateWith(context, types, module, ModuleBindings));
    }

    foreach (var klass in classes) {
      if (klass.Arity != 0) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CannotBindGeneric, klass.Locations.First()));
        continue;
      }

      if (klass.IsStatic) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ClassesCannotBeStatic, klass.Locations.First()));
        continue;
      }

      context.AddSource($"{FullName(klass)}.Class.g.cs", GenerateWith(context, types, klass, ClassBindings));
    }

    EmitDefinitions(context, options, types, modules, classes, prototypes);

    // 返回用于生成源文件名的完整限定名称。
    static string FullName(INamedTypeSymbol type) {
      return type.GetFullyQualifiedName();
    }
  }

  /// <summary>
  /// 生成调用绑定方法或构造函数、并把返回值转换回 <c>MondValue</c> 的 C# 代码。
  /// </summary>
  private static void CallMethod(SourceProductionContext context, TypeLookup types, IndentTextWriter writer, string qualifier, Method method, int offset, int argCount = 10000) {
    var isConstructor = method.Info.MethodKind == MethodKind.Constructor;
    var returnType = isConstructor
      ? method.Info.ContainingType
      : method.Info.ReturnType;
    var hasReturn = !SymbolEqualityComparer.Default.Equals(returnType, types.Void);
    if (hasReturn) writer.Write("var result = ");
    writer.WriteLine(isConstructor
      ? $"new {method.Info.ContainingType.GetFullyQualifiedName()}({BindArguments(context, types, method, offset, argCount)});"
      : $"{qualifier}.{method.Info.Name}({BindArguments(context, types, method, offset, argCount)});");
    writer.WriteLine(hasReturn
      ? $"return {ConvertToMondValue(context, types, "result", returnType, method.Info)};"
      : "return MondValue.Undefined;");
  }

  /// <summary>
  /// 构建调用的逗号分隔实参列表；对于带可选参数的重载，跳过超出指定实参个数的值。
  /// </summary>
  private static string BindArguments(SourceProductionContext context, TypeLookup types, Method method, int offset, int argCount) {
    var valueIdx = 0;
    var args = new List<string>();
    foreach (var param in method.Parameters) {
      if (valueIdx >= argCount && param.Type == ParameterType.Value) continue;

      args.Add(BindArgument(context, types, offset + valueIdx, param));

      if (param.Type == ParameterType.Value) valueIdx++;
    }

    return string.Join(", ", args);
  }

  /// <summary>
  /// 生成从调度函数获取单个参数值的 C# 表达式。
  /// </summary>
  private static string BindArgument(SourceProductionContext context, TypeLookup types, int i, Parameter parameter) {
    return parameter.Type switch {
      ParameterType.Unsupported => $"default /* unsupported type {parameter.Info.Type.GetFullyQualifiedName()} */",
      ParameterType.Value => ConvertFromMondValue(context, types, i, parameter.Info.Type, parameter.Info),
      ParameterType.Params => $"args[{i}..]",
      ParameterType.State => "state",
      ParameterType.Instance => "instance",
      _ => throw new NotSupportedException($"{nameof(BindArgument)} {nameof(ParameterType)} {parameter.Type}")
    };
  }

  /// <summary>
  /// 生成把 <c>MondValue</c> 实参转换为绑定参数类型的 C# 表达式；不支持时报告诊断。
  /// </summary>
  private static string ConvertFromMondValue(SourceProductionContext context, TypeLookup types, int i, ITypeSymbol type, ISymbol typeSource) {
    var input = $"args[{i}]";
    switch (type.SpecialType) {
    case SpecialType.System_Double:
      return $"(double){input}";
    case SpecialType.System_Single:
      return $"(float){input}";
    case SpecialType.System_Int32:
      return $"(int){input}";
    case SpecialType.System_UInt32:
      return $"(uint){input}";
    case SpecialType.System_Int16:
      return $"(short){input}";
    case SpecialType.System_UInt16:
      return $"(ushort){input}";
    case SpecialType.System_SByte:
      return $"(sbyte){input}";
    case SpecialType.System_Byte:
      return $"(byte){input}";
    case SpecialType.System_String:
      return $"(string){input}";
    case SpecialType.System_Boolean:
      return $"(bool){input}";
    default:
      if (SymbolEqualityComparer.Default.Equals(type, types.MondValue)) return input;

      if (SymbolEqualityComparer.Default.Equals(type, types.MondValueNullable)) return $"({input} == MondValue.Undefined ? null : (MondValue?){input})";

      if (type.TryGetAttribute("MondClassAttribute", out var attr)) {
        var name = attr.GetArgument<string>() ?? type.Name;
        return $"({input}.UserData as global::{type.GetFullyQualifiedName()} ?? throw new MondRuntimeException(\"Unable to convert argument {i} to {name}\"))";
      }

      var typeName = type.GetFullyQualifiedName();
      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CannotConvertFromMondValue, typeSource.Locations.First(), typeName));
      return $"default /* cannot convert MondValue -> {typeName} */";
    }
  }

  /// <summary>
  /// 生成把绑定方法返回值转换为 <c>MondValue</c> 的 C# 表达式，包括 Task 和绑定类实例的包装。
  /// </summary>
  private static string ConvertToMondValue(SourceProductionContext context, TypeLookup types, string input, ITypeSymbol type, ISymbol typeSource) {
    switch (type.SpecialType) {

    case SpecialType.System_Double:
    case SpecialType.System_Single:
    case SpecialType.System_Int32:
    case SpecialType.System_UInt32:
    case SpecialType.System_Int16:
    case SpecialType.System_UInt16:
    case SpecialType.System_SByte:
    case SpecialType.System_Byte:
    case SpecialType.System_String:
    case SpecialType.System_Boolean:
      return $"(MondValue){input}";

    default:
      if (SymbolEqualityComparer.Default.Equals(type, types.MondValue)) return input;

      if (SymbolEqualityComparer.Default.Equals(type, types.MondValueNullable)) return $"({input} ?? MondValue.Undefined)";

      if (SymbolEqualityComparer.Default.Equals(type, types.Task)) return $"Fishwork.Mond.Libraries.AsyncUtil.ToObject({input});";

      if (type is INamedTypeSymbol { Arity: 1 } namedType && SymbolEqualityComparer.Default.Equals(namedType.ConstructedFrom, types.TaskOfT)) {
        var returnType = namedType.TypeArguments[0];
        var returnWrapper = ConvertToMondValue(context, types, "t.Result", returnType, typeSource);
        return $"Fishwork.Mond.Libraries.AsyncUtil.ToObject({input}.ContinueWith(t => t.IsFaulted ? AsyncUtil.RethrowAsyncException(t.Exception) : {returnWrapper}));";
      }

      if (type.HasAttribute("MondClassAttribute")) return $"MondValue.ClassInstance(state, {input}, \"{type.GetFullyQualifiedName()}\")";

      var typeName = type.GetFullyQualifiedName();
      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.CannotConvertToMondValue, typeSource.Locations.First(), typeName));
      return $"MondValue.Undefined /* cannot convert {typeName} -> MondValue */";
    }
  }

  /// <summary>
  /// 构建用于检查前 <c>limit</c> 个脚本实参是否匹配某个重载的条件，可指定起始偏移。
  /// </summary>
  private static string CompareArguments(Method method, int offset = 0, int limit = 10000) {
    var argComparers = method.Parameters
      .Take(limit)
      .Where(p => p.Type == ParameterType.Value)
      .Select((p, i) => CompareArgument(offset + i, p))
      .ToList();
    return argComparers.Count > 0
      ? string.Join(" && ", argComparers)
      : "true /* no arguments */";
  }

  /// <summary>
  /// 构建单个实参的类型检查条件，缺失的可选实参视为匹配。
  /// </summary>
  private static string CompareArgument(int i, Parameter p) {
    var isAny = p.MondTypes == null || p.MondTypes.Length == 0 ||
                (p.MondTypes.Length == 1 && p.MondTypes[0] == MondValueType.Undefined); // 表示任意类型的特殊值
    var comparer = isAny
      ? $"(true /* args[{i}] is any */)"
      : "(" + string.Join(" || ", p.MondTypes.Select(t => $"args[{i}].Type == MondValueType.{t}")) + ")";

    return p.IsOptional
      ? $"(args.Length > {i} && {comparer})"
      : comparer;
  }

  /// <summary>
  /// 构建运行时错误信息，列出所有可用的重载。
  /// </summary>
  private static string GetMethodNotMatchedErrorMessage(string prefix, MethodTable methodTable) {
    var sb = new StringBuilder();

    sb.Append(prefix);
    sb.AppendLine("argument types do not match any available functions");

    var methods = methodTable.Methods
      .SelectMany(l => l)
      .Concat(methodTable.ParamsMethods)
      .Distinct();

    foreach (var method in methods) {
      sb.Append("- ");
      sb.AppendLine(method.ToString());
    }

    return sb.ToString().Trim();
  }

  /// <summary>
  /// 转义字符串，使其可原样嵌入生成的 C# 字符串字面量中。
  /// </summary>
  private static string EscapeForStringLiteral(string str) {
    return str
      .Replace("\r", "")
      .Replace(@"\", @"\\")
      .Replace("\n", @"\n");
  }

  /// <summary>
  /// 收集标记了 <c>MondFunctionAttribute</c> 或 <c>MondOperatorAttribute</c> 的公共方法，并对无效声明报告诊断。
  /// </summary>
  private static List<(IMethodSymbol Method, string Name, string Identifier)> GetMethods(SourceProductionContext context, INamedTypeSymbol klass, bool? isStatic = null) {
    var result = new List<(IMethodSymbol, string, string)>();
    foreach (var member in klass.GetMembers()) {
      if (member is not IMethodSymbol { MethodKind: MethodKind.Ordinary } method || (isStatic != null && method.IsStatic != isStatic)) continue;

      var attributes = method.GetAttributes();
      var hasFuncAttr = attributes.TryGetAttribute("MondFunctionAttribute", out var funcAttr);
      var hasOpAttr = attributes.TryGetAttribute("MondOperatorAttribute", out var opAttr);

      if (!hasFuncAttr && !hasOpAttr) continue;

      if (hasFuncAttr && hasOpAttr) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundMethodsCannotBeFunctionAndOperator, method.Locations.First()));
        continue;
      }

      if (method.DeclaredAccessibility != Accessibility.Public) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundMembersMustBePublic, method.Locations.First()));
        continue;
      }

      var name = hasFuncAttr
        ? (funcAttr.GetArgument<string>() ?? method.Name).ToCamelCase()
        : opAttr.GetArgument<string>();
      var ident = hasFuncAttr
        ? name
        : MondUtil.GetOperatorIdentifier(name);
      result.Add((method, name, ident));
    }

    return result;
  }

  /// <summary>
  /// 收集标记了 <c>MondFunctionAttribute</c> 的公共属性；它们会被绑定为 getter/setter 函数对。
  /// </summary>
  private static List<(IPropertySymbol Property, string Name)> GetProperties(SourceProductionContext context, INamedTypeSymbol klass, bool? isStatic = null) {
    var result = new List<(IPropertySymbol, string)>();
    foreach (var member in klass.GetMembers()) {
      if (member is not IPropertySymbol property || (isStatic != null && property.IsStatic != isStatic)) continue;

      if (!property.TryGetAttribute("MondFunctionAttribute", out var attr)) continue;

      if (property.DeclaredAccessibility != Accessibility.Public) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundMembersMustBePublic, property.Locations.First()));
        continue;
      }

      result.Add((property, attr.GetArgument<string>() ?? property.Name));
    }

    return result;
  }

  /// <summary>
  /// 收集标记了 <c>MondConstructorAttribute</c> 的公共构造函数。
  /// </summary>
  private static List<IMethodSymbol> GetConstructors(SourceProductionContext context, INamedTypeSymbol klass) {
    var result = new List<IMethodSymbol>();
    foreach (var member in klass.GetMembers()) {
      if (member is not IMethodSymbol { MethodKind: MethodKind.Constructor } method) continue;

      if (!method.HasAttribute("MondConstructorAttribute")) continue;

      if (method.DeclaredAccessibility != Accessibility.Public) {
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundMembersMustBePublic, method.Locations.First()));
        continue;
      }

      result.Add(method);
    }

    return result;
  }

  /// <summary>
  /// 表示向生成的分部类写入绑定代码的生成例程。
  /// </summary>
  private delegate void GeneratorAction(SourceProductionContext context, TypeLookup types, INamedTypeSymbol symbol, IndentTextWriter writer);

  /// <summary>
  /// 为生成的绑定代码包装标准文件头、命名空间和分部类型声明。
  /// </summary>
  private static string GenerateWith(SourceProductionContext context, TypeLookup types, INamedTypeSymbol symbol, GeneratorAction generator) {
    var stringBuilder = new StringBuilder();
    using var stringWriter = new StringWriter(stringBuilder);
    using var writer = new IndentTextWriter(stringWriter);

    writer.WriteLine("// <auto-generated />");
    writer.WriteLine();
    writer.WriteLine("#pragma warning disable CS0162 // Unreachable code detected");
    writer.WriteLine();
    writer.WriteLine("using System;");
    writer.WriteLine("using System.Collections.Generic;");
    writer.WriteLine("using Fishwork.Mond;");
    writer.WriteLine("using Fishwork.Mond.Libraries;");
    writer.WriteLine();

    var ns = symbol.GetFullNamespace();
    if (ns != null) {
      writer.WriteLine($"namespace {ns}");
      writer.OpenBracket();
    }

    var parents = symbol.GetParentTypes();
    for (var i = parents.Count - 1; i >= 0; i--) {
      writer.WriteLine($"partial class {parents[i].Name}");
      writer.OpenBracket();
    }

    writer.WriteLine($"partial class {symbol.Name}");
    writer.OpenBracket();

    generator(context, types, symbol, writer);

    writer.CloseBracket();

    for (var i = 0; i < parents.Count; i++) writer.CloseBracket();

    if (ns != null) writer.CloseBracket();

    return stringBuilder.ToString();
  }
}
