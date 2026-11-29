using Microsoft.CodeAnalysis;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 为生成器提供 Roslyn 符号、特性和名称格式化方面的扩展辅助方法。
/// </summary>
internal static class Util {
  /// <summary>
  /// 判断符号是否带有指定名称的 Mond 绑定特性。
  /// </summary>
  public static bool HasAttribute(this ISymbol symbol, string name) {
    return symbol.GetAttributes().HasAttribute(name);
  }

  /// <summary>
  /// 判断特性集合是否包含指定名称的 Mond 绑定特性。
  /// </summary>
  public static bool HasAttribute(this ImmutableArray<AttributeData> attributes, string name) {
    return attributes.TryGetAttribute(name, out _);
  }

  /// <summary>
  /// 返回指定名称的 Mond 绑定特性，不存在时返回 <see langword="null"/>。
  /// </summary>
  public static AttributeData GetAttribute(this ISymbol symbol, string name) {
    return symbol.GetAttributes().GetAttribute(name);
  }

  /// <summary>
  /// 从集合中返回指定名称的 Mond 绑定特性，不存在时返回 <see langword="null"/>。
  /// </summary>
  public static AttributeData GetAttribute(this ImmutableArray<AttributeData> attributes, string name) {
    return attributes.TryGetAttribute(name, out var value) ? value : null;
  }

  /// <summary>
  /// 尝试在符号上查找指定名称的 Mond 绑定特性。
  /// </summary>
  public static bool TryGetAttribute(this ISymbol symbol, string name, out AttributeData attribute) {
    return symbol.GetAttributes().TryGetAttribute(name, out attribute);
  }

  /// <summary>
  /// 尝试在特性集合中查找指定名称的 Mond 绑定特性。
  /// </summary>
  public static bool TryGetAttribute(this ImmutableArray<AttributeData> attributes, string name, out AttributeData attribute) {
    attribute = attributes.SingleOrDefault(a =>
      a.AttributeClass != null &&
      a.AttributeClass.ContainingNamespace?.ToDisplayString() == "Fishwork.Mond.Binding" &&
      a.AttributeClass.Name == name);
    return attribute != null;
  }

  /// <summary>
  /// 读取指定位置的构造函数实参；不存在时返回默认值。
  /// </summary>
  public static T GetArgument<T>(this AttributeData attribute, int i = 0) {
    var args = attribute.ConstructorArguments;
    if (i >= args.Length) return default;

    return (T)args[i].Value;
  }

  /// <summary>
  /// 判断非静态类型是否无需实参即可构造。
  /// </summary>
  public static bool HasDefaultConstructor(this INamedTypeSymbol klass) {
    return !klass.IsStatic && (klass.InstanceConstructors.Length == 0 || klass.InstanceConstructors.Any(c => c.Parameters.Length == 0));
  }

  /// <summary>
  /// 返回符号的所有外层类型，由内向外排列。
  /// </summary>
  public static List<INamedTypeSymbol> GetParentTypes(this ITypeSymbol type) {
    var result = new List<INamedTypeSymbol>();

    var parent = type.ContainingType;
    while (parent != null) {
      result.Add(parent);
      parent = parent.ContainingType;
    }

    return result;
  }

  /// <summary>
  /// 返回类型的完整限定名，包括命名空间和外层类型。
  /// </summary>
  public static string GetFullyQualifiedName(this ITypeSymbol symbol) {
    string result = null;

    var parent = symbol.ContainingType;
    while (parent != null) {
      result = result != null
        ? parent.Name + "." + result
        : parent.Name;

      parent = parent.ContainingType;
    }

    var ns = GetFullNamespace(symbol);
    var withNs = result != null
      ? ns + "." + result
      : ns;

    return string.IsNullOrEmpty(withNs)
      ? symbol.Name
      : withNs + "." + symbol.Name;
  }

  /// <summary>
  /// 返回类型的完整命名空间，全局命名空间时返回 <see langword="null"/>。
  /// </summary>
  public static string GetFullNamespace(this ITypeSymbol symbol) {
    string result = null;

    var ns = symbol.ContainingNamespace;
    while (ns is { IsGlobalNamespace: false }) {
      result = result != null
        ? ns.Name + "." + result
        : ns.Name;

      ns = ns.ContainingNamespace;
    }

    return result;
  }

  /// <summary>
  /// 把标识符首字母转为小写，作为 Mond 侧名称使用。
  /// </summary>
  public static string ToCamelCase(this string identifier) {
    if (string.IsNullOrEmpty(identifier)) return identifier;

    if (!char.IsLetter(identifier[0])) return identifier;

    var chars = identifier.ToCharArray();
    chars[0] = char.ToLowerInvariant(chars[0]);
    return new string(chars);
  }
}
