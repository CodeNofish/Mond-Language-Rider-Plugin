using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 描述带有 Mond 绑定特性的类声明，并记录阻止为其生成绑定的问题。
/// </summary>
internal sealed class BindingCandidate {
  /// <summary>
  /// 候选类的命名类型符号。
  /// </summary>
  public INamedTypeSymbol Symbol { get; }

  /// <summary>
  /// 类是否标记了 <c>MondPrototypeAttribute</c>。
  /// </summary>
  public bool IsPrototype { get; }

  /// <summary>
  /// 类是否标记了 <c>MondModuleAttribute</c>。
  /// </summary>
  public bool IsModule { get; }

  /// <summary>
  /// 类是否标记了 <c>MondClassAttribute</c>。
  /// </summary>
  public bool IsClass { get; }

  /// <summary>
  /// 用于报告缺少 <c>partial</c> 修饰符的位置；当声明及其所有外层类型都是 partial 时为 <see langword="null"/>。
  /// </summary>
  public Location MissingPartialLocation { get; }

  /// <summary>
  /// 根据类声明上的绑定特性创建候选对象。
  /// </summary>
  private BindingCandidate(
    INamedTypeSymbol symbol,
    bool isPrototype,
    bool isModule,
    bool isClass,
    Location missingPartialLocation) {
    Symbol = symbol;
    IsPrototype = isPrototype;
    IsModule = isModule;
    IsClass = isClass;
    MissingPartialLocation = missingPartialLocation;
  }

  /// <summary>
  /// 检查语法节点，当它是带有至少一个 Mond 绑定特性的类时返回 <see cref="BindingCandidate"/>，否则返回 <see langword="null"/>。
  /// </summary>
  public static BindingCandidate TryCreate(GeneratorSyntaxContext context) {
    if (context.Node is not ClassDeclarationSyntax classDecl) return null;

    var symbol = ModelExtensions.GetDeclaredSymbol(context.SemanticModel, classDecl);
    if (!(symbol is INamedTypeSymbol classSymbol))
      // todo: 可以在哪里记录日志？
      return null;

    var attributes = classSymbol.GetAttributes();
    var isPrototype = attributes.HasAttribute("MondPrototypeAttribute");
    var isModule = attributes.HasAttribute("MondModuleAttribute");
    var isClass = attributes.HasAttribute("MondClassAttribute");

    if (!isPrototype && !isModule && !isClass) return null;

    var missingPartialLocation = IsMissingPartial(classDecl)
      ? classDecl.Identifier.GetLocation()
      : null;

    return new BindingCandidate(classSymbol, isPrototype, isModule, isClass, missingPartialLocation);

    // 检查当前声明或任意外层类型声明是否缺少 partial 修饰符。
    static bool IsMissingPartial(ClassDeclarationSyntax klass) {
      while (klass != null) {
        if (!klass.Modifiers.Any(SyntaxKind.PartialKeyword)) return true;

        klass = klass.Parent as ClassDeclarationSyntax;
      }

      return false;
    }
  }
}
