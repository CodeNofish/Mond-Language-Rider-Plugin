using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Fishwork.Mond.SourceGenerator;

public partial class MondSourceGenerator {
  /// <summary>
  /// 在项目中设置 <c>MondDefinitionsFile</c> 可写出一份 JSON 描述，说明绑定暴露的所有内容。
  /// Mond VS Code 扩展读取这些文件用于补全和悬停提示，因此嵌入定制 Mond 的项目也可以用同样的方式发布自己的模块元数据。
  /// </summary>
  private const string DefinitionsFileOption = "build_property.MondDefinitionsFile";

  /// <summary>
  /// 当文件结构发生消费者必须感知的变化时递增。
  /// </summary>
  private const int DefinitionsVersion = 1;

  /// <summary>
  /// 当设置了 <c>MondDefinitionsFile</c> MSBuild 属性时写出 JSON 定义文件。
  /// </summary>
  private static void EmitDefinitions(
    SourceProductionContext context,
    AnalyzerConfigOptionsProvider options,
    TypeLookup types,
    IEnumerable<INamedTypeSymbol> modules,
    IEnumerable<INamedTypeSymbol> classes,
    IEnumerable<INamedTypeSymbol> prototypes) {
    if (!options.GlobalOptions.TryGetValue(DefinitionsFileOption, out var outputPath) ||
        string.IsNullOrWhiteSpace(outputPath))
      return;

    var json = new JsonWriter();
    json.OpenObject();
    json.Property("version", DefinitionsVersion);

    json.Name("globals");
    json.OpenArray();
    foreach (var module in modules.OrderBy(GetBindingName, StringComparer.Ordinal)) WriteModule(json, context, types, module);
    foreach (var klass in classes.OrderBy(GetBindingName, StringComparer.Ordinal)) WriteClass(json, context, types, klass);
    json.CloseArray();

    json.Name("prototypes");
    json.OpenArray();
    foreach (var prototype in prototypes.OrderBy(GetBindingName, StringComparer.Ordinal)) WritePrototype(json, context, types, prototype);
    json.CloseArray();

    json.CloseObject();

    WriteIfChanged(outputPath.Trim(), json.ToString());
  }

  /// <summary>
  /// 写出一个模块条目，可能是命名全局对象，也可能是直接放在全局作用域的成员。
  /// </summary>
  private static void WriteModule(JsonWriter json, SourceProductionContext context, TypeLookup types, INamedTypeSymbol module) {
    var moduleAttr = module.GetAttribute("MondModuleAttribute");
    var name = moduleAttr?.GetArgument<string>() ?? module.Name;
    var bareMethods = moduleAttr != null && moduleAttr.GetArgument<bool>(1);
    var members = GetMembers(context, types, module, null, true);

    if (bareMethods) {
      // 裸模块直接把成员贡献到全局作用域
      foreach (var member in members) WriteMember(json, member, "function");

      return;
    }

    json.OpenObject();
    json.Property("name", name);
    json.Property("kind", "module");
    WriteDocumentation(json, module);
    WriteMembers(json, members);
    json.CloseObject();
  }

  /// <summary>
  /// 写出一个类条目，包含其构造签名和实例成员；仅当该类可从脚本构造时写出。
  /// </summary>
  private static void WriteClass(JsonWriter json, SourceProductionContext context, TypeLookup types, INamedTypeSymbol klass) {
    var name = klass.GetAttribute("MondClassAttribute")?.GetArgument<string>() ?? klass.Name;

    var constructors = GetConstructors(context, klass);
    if (constructors.Count == 0) return; // 无法从脚本构造，因此没有可提示的内容

    var constructorMethods = MethodTable
      .Build(context, types, constructors.Select(c => (c, name, name)))
      .SelectMany(t => t.AllMethods());

    json.OpenObject();
    json.Property("name", name);
    json.Property("kind", "class");
    WriteSignatures(json, types, constructorMethods);
    WriteDocumentation(json, klass);
    WriteMembers(json, GetMembers(context, types, klass, false, true));
    json.CloseObject();
  }

  /// <summary>
  /// 写出一个原型条目，包含其静态方法和 XML 文档摘要。
  /// </summary>
  private static void WritePrototype(JsonWriter json, SourceProductionContext context, TypeLookup types, INamedTypeSymbol prototype) {
    var name = prototype.GetAttribute("MondPrototypeAttribute")?.GetArgument<string>() ?? prototype.Name;

    json.OpenObject();
    json.Property("name", name);
    WriteDocumentation(json, prototype);
    WriteMembers(json, GetMembers(context, types, prototype, true, false));
    json.CloseObject();
  }

  /// <summary>
  /// 写出包含某个类型所有绑定成员的 <c>members</c> 数组。
  /// </summary>
  private static void WriteMembers(JsonWriter json, List<Member> members) {
    json.Name("members");
    json.OpenArray();
    foreach (var member in members) WriteMember(json, member, "method");
    json.CloseArray();
  }

  /// <summary>
  /// 写出单个成员条目，包括名称、种类、签名和可选文档。
  /// </summary>
  private static void WriteMember(JsonWriter json, Member member, string kind) {
    json.OpenObject();
    json.Property("name", member.Name);
    json.Property("kind", kind);

    if (member.Signatures.Count > 0) {
      json.Name("signatures");
      json.OpenArray();
      foreach (var signature in member.Signatures) json.Value(signature);
      json.CloseArray();
    }

    if (!string.IsNullOrEmpty(member.Documentation)) json.Property("documentation", member.Documentation);

    json.CloseObject();
  }

  /// <summary>
  /// 描述为定义文件收集的一个 Mond 可见成员。
  /// </summary>
  private sealed class Member {
    /// <summary>
    /// 成员的 Mond 可见名称。
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// 成员的所有去重签名。
    /// </summary>
    public List<string> Signatures { get; set; } = [];

    /// <summary>
    /// 成员的 XML 文档摘要（如果有）。
    /// </summary>
    public string Documentation { get; set; }
  }

  /// <summary>
  /// 把符号的绑定属性和方法收集为 <see cref="Member"/> 条目，跳过编译器生成的运算符实现。
  /// </summary>
  private static List<Member> GetMembers(
    SourceProductionContext context,
    TypeLookup types,
    INamedTypeSymbol symbol,
    bool? isStatic,
    bool includeProperties) {
    var result = new List<Member>();

    if (includeProperties)
      // 绑定属性以一对函数暴露，而不是字段
      foreach (var (property, name) in GetProperties(context, symbol, isStatic)) {
        var documentation = GetSummary(property);
        var typeName = GetMondTypeName(types, property.Type) ?? "any";

        if (property.GetMethod is { DeclaredAccessibility: Accessibility.Public })
          result.Add(new Member {
            Name = $"get{name}",
            Signatures = [$"get{name}(): {typeName}"],
            Documentation = documentation
          });

        if (property.SetMethod is { DeclaredAccessibility: Accessibility.Public })
          result.Add(new Member {
            Name = $"set{name}",
            Signatures = [$"set{name}(value: {typeName})"],
            Documentation = documentation
          });
      }

    foreach (var table in MethodTable.Build(context, types, GetMethods(context, symbol, isStatic))) {
      // 这些由编译器生成调用以实现运算符，不会有人手写
      if (table.Name.StartsWith("op_", StringComparison.Ordinal)) continue;

      var overloads = table.AllMethods().ToList();
      result.Add(new Member {
        Name = table.Name,
        Signatures = overloads.Select(m => GetSignature(types, m)).Distinct(StringComparer.Ordinal).ToList(),
        Documentation = overloads
          .Select(m => GetSummary(m.Info))
          .FirstOrDefault(d => !string.IsNullOrEmpty(d))
      });
    }

    return result.OrderBy(m => m.Name, StringComparer.Ordinal).ToList();
  }

  /// <summary>
  /// 写出一组方法的去重重载签名。
  /// </summary>
  private static void WriteSignatures(JsonWriter json, TypeLookup types, IEnumerable<Method> methods) {
    var signatures = methods
      .Select(m => GetSignature(types, m))
      .Distinct(StringComparer.Ordinal)
      .ToList();

    if (signatures.Count == 0) return;

    json.Name("signatures");
    json.OpenArray();
    foreach (var signature in signatures) json.Value(signature);
    json.CloseArray();
  }

  /// <summary>
  /// 构建面向脚本的签名，省略运行时提供的 state 和 instance 参数，并在有返回值时追加 Mond 侧返回类型。
  /// </summary>
  private static string GetSignature(TypeLookup types, Method method) {
    var sb = new StringBuilder();
    sb.Append(method.Name);
    sb.Append('(');

    var first = true;
    foreach (var parameter in method.Parameters) {
      // state 和 instance 参数由运行时提供，脚本从不传递
      if (parameter.Type != ParameterType.Value && parameter.Type != ParameterType.Params) continue;

      if (!first) sb.Append(", ");

      first = false;

      if (parameter.Type == ParameterType.Params) sb.Append("...");

      sb.Append(parameter.Info.Name.ToCamelCase());

      if (parameter.IsOptional) sb.Append('?');

      if (parameter.Type == ParameterType.Value) {
        sb.Append(": ");
        sb.Append(parameter.TypeName);
      }
    }

    sb.Append(')');

    var returnType = method.Info.MethodKind == MethodKind.Constructor
      ? null
      : GetMondTypeName(types, method.Info.ReturnType);

    if (returnType != null) {
      sb.Append(": ");
      sb.Append(returnType);
    }

    return sb.ToString();
  }

  /// <summary>
  /// 尽力把绑定的 CLR 类型映射为脚本看到的 Mond 类型。
  /// </summary>
  private static string GetMondTypeName(TypeLookup types, ITypeSymbol type) {
    if (type == null || SymbolEqualityComparer.Default.Equals(type, types.Void)) return null;

    if (types.TypeCheckMap.TryGetValue(type, out var mondTypes)) return mondTypes[0].GetName();

    if (SymbolEqualityComparer.Default.Equals(type, types.Task)) return null;

    if (type is INamedTypeSymbol { IsGenericType: true } named &&
        SymbolEqualityComparer.Default.Equals(named.ConstructedFrom, types.TaskOfT))
      return GetMondTypeName(types, named.TypeArguments[0]);

    return "any";
  }

  /// <summary>
  /// 返回任意绑定特性声明的 Mond 可见名称，没有时使用 CLR 类型名。
  /// </summary>
  private static string GetBindingName(INamedTypeSymbol symbol) {
    return symbol.GetAttribute("MondModuleAttribute")?.GetArgument<string>()
           ?? symbol.GetAttribute("MondClassAttribute")?.GetArgument<string>()
           ?? symbol.GetAttribute("MondPrototypeAttribute")?.GetArgument<string>()
           ?? symbol.Name;
  }

  /// <summary>
  /// 当符号存在 XML 文档摘要时，将其写为 <c>documentation</c> 属性。
  /// </summary>
  private static void WriteDocumentation(JsonWriter json, ISymbol symbol) {
    var summary = GetSummary(symbol);
    if (!string.IsNullOrEmpty(summary)) json.Property("documentation", summary);
  }

  /// <summary>
  /// 从 XML 文档注释中提取 <c>summary</c>，并整理为单行纯文本。
  /// </summary>
  private static string GetSummary(ISymbol symbol) {
    var xml = symbol.GetDocumentationCommentXml();
    if (string.IsNullOrWhiteSpace(xml)) return null;

    try {
      var summary = XDocument.Parse(xml).Root?.Element("summary");
      if (summary == null) return null;

      var text = string.Join(" ", summary.Value
        .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim())
        .Where(line => line.Length > 0));

      return string.IsNullOrEmpty(text) ? null : text;
    } catch (XmlException) {
      return null;
    }
  }

  /// <summary>
  /// 仅在内容变化时写入文件——生成器会为每个目标框架运行一次，每次构建都重写会持续使监听该文件的程序失效。
  /// </summary>
  /// <remarks>
  /// RS1035 的存在是因为生成器也会在 IDE 内运行，那里写文件并非好做法。此处通过只有真正的命令行构建才会设置的 MSBuild 属性选择启用，
  /// 且内容未变化时写入为空操作，因此不会干扰编辑会话。
  /// </remarks>
#pragma warning disable RS1035
  private static void WriteIfChanged(string path, string content) {
    try {
      if (File.Exists(path) && File.ReadAllText(path) == content) return;

      var directory = Path.GetDirectoryName(path);
      if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

      File.WriteAllText(path, content);
    } catch (IOException) {
      // 另一个目标框架正在同时写入相同内容
    } catch (UnauthorizedAccessException) { }
  }
#pragma warning restore RS1035
}
