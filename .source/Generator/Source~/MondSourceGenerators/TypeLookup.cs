using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 解析生成器所需的已知框架符号和 Mond 符号，并保存从 CLR 类型到运行时接受的 Mond 值类型的映射。
/// </summary>
internal sealed class TypeLookup {
  /// <summary>
  /// <c>System.Void</c> 符号，用于检测方法是否没有返回值。
  /// </summary>
  public INamedTypeSymbol Void { get; private set; }

  /// <summary>
  /// <c>System.String</c> 符号。
  /// </summary>
  public INamedTypeSymbol String { get; private set; }

  /// <summary>
  /// <c>System.Boolean</c> 符号。
  /// </summary>
  public INamedTypeSymbol Bool { get; private set; }

  /// <summary>
  /// 非泛型 <c>System.Threading.Tasks.Task</c> 符号。
  /// </summary>
  public INamedTypeSymbol Task { get; private set; }

  /// <summary>
  /// 泛型 <c>System.Threading.Tasks.Task&lt;T&gt;</c> 符号。
  /// </summary>
  public INamedTypeSymbol TaskOfT { get; private set; }

  /// <summary>
  /// <c>Fishwork.Mond.MondValue</c> 符号。
  /// </summary>
  public INamedTypeSymbol MondValue { get; private set; }

  /// <summary>
  /// 构造出的 <c>MondValue?</c> 符号。
  /// </summary>
  public INamedTypeSymbol MondValueNullable { get; private set; }

  /// <summary>
  /// 构造出的 <c>Span&lt;MondValue&gt;</c> 符号，供 <c>params</c> 方法使用。
  /// </summary>
  public INamedTypeSymbol MondValueSpan { get; private set; }

  /// <summary>
  /// <c>Fishwork.Mond.MondState</c> 符号。
  /// </summary>
  public INamedTypeSymbol MondState { get; private set; }

  /// <summary>
  /// 把可直接从脚本传入的 CLR 类型映射到它们接受的 Mond 值类型。
  /// </summary>
  public Dictionary<ITypeSymbol, MondValueType[]> TypeCheckMap { get; private set; }

  /// <summary>
  /// 与 <c>MondValue</c> 可直接相互转换的 CLR 类型。
  /// </summary>
  public HashSet<ITypeSymbol> BasicTypes { get; private set; }

  /// <summary>
  /// 可与 <c>double</c> 相互转换的 CLR 数值类型。
  /// </summary>
  public HashSet<ITypeSymbol> NumberTypes { get; private set; }

  /// <summary>
  /// 创建空的查找对象；使用 <see cref="TryCreate"/> 从编译中填充。
  /// </summary>
  private TypeLookup() { }

  /// <summary>
  /// 从编译中解析所有必需符号；当无法引用 Mond 本身时报告诊断并返回 <see langword="false"/>。
  /// </summary>
  public static bool TryCreate(SourceProductionContext context, Compilation compilation, out TypeLookup types) {
    types = null;

    var doubleSym = compilation.GetSpecialType(SpecialType.System_Double);
    var floatSym = compilation.GetSpecialType(SpecialType.System_Single);
    var intSym = compilation.GetSpecialType(SpecialType.System_Int32);
    var uintSym = compilation.GetSpecialType(SpecialType.System_UInt32);
    var shortSym = compilation.GetSpecialType(SpecialType.System_Int16);
    var ushortSym = compilation.GetSpecialType(SpecialType.System_UInt16);
    var sbyteSym = compilation.GetSpecialType(SpecialType.System_SByte);
    var byteSym = compilation.GetSpecialType(SpecialType.System_Byte);
    var voidSym = compilation.GetSpecialType(SpecialType.System_Void);
    var stringSym = compilation.GetSpecialType(SpecialType.System_String);
    var boolSym = compilation.GetSpecialType(SpecialType.System_Boolean);
    var nullableSym = compilation.GetSpecialType(SpecialType.System_Nullable_T);
    var spanSym = compilation.GetTypeByMetadataName("System.Span`1");
    var taskSym = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task");
    var taskOfTSym = compilation.GetTypeByMetadataName("System.Threading.Tasks.Task`1");

    var mondValueSym = compilation.GetTypesByMetadataName("Fishwork.Mond.MondValue")
      .SingleOrDefault(s => s.ContainingNamespace?.ToDisplayString() == "Fishwork.Mond");

    if (mondValueSym == null) {
      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MondValueNotFound, Location.None));
      return false;
    }

    var mondStateSym = compilation.GetTypesByMetadataName("Fishwork.Mond.MondState")
      .SingleOrDefault(s => s.ContainingNamespace?.ToDisplayString() == "Fishwork.Mond");

    if (mondStateSym == null) {
      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.MondStateNotFound, Location.None));
      return false;
    }

    var numberTypesArray = new[] { MondValueType.Number, MondValueType.Object };

    types = new TypeLookup {
      Void = voidSym,
      String = stringSym,
      Bool = boolSym,
      Task = taskSym,
      TaskOfT = taskOfTSym,
      MondValue = mondValueSym,
      MondValueNullable = nullableSym.Construct(mondValueSym),
      MondValueSpan = spanSym?.Construct(mondValueSym),
      MondState = mondStateSym,

      TypeCheckMap = new Dictionary<ITypeSymbol, MondValueType[]>(SymbolEqualityComparer.Default) {
        { doubleSym, numberTypesArray },
        { floatSym, numberTypesArray },
        { intSym, numberTypesArray },
        { uintSym, numberTypesArray },
        { shortSym, numberTypesArray },
        { ushortSym, numberTypesArray },
        { sbyteSym, numberTypesArray },
        { byteSym, numberTypesArray },
        { stringSym, [MondValueType.String, MondValueType.Object] },
        { boolSym, [MondValueType.True, MondValueType.False, MondValueType.Object] }
      },

      // 与 MondValue 可直接相互转换的类型
      BasicTypes = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default) {
        doubleSym,
        stringSym,
        boolSym
      },

      // 可与 double 相互转换的类型
      NumberTypes = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default) {
        doubleSym,
        floatSym,
        intSym,
        uintSym,
        shortSym,
        ushortSym,
        sbyteSym,
        byteSym
      }
    };

    return true;
  }
}
