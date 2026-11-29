using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.CodeAnalysis;

namespace Fishwork.Mond.SourceGenerator;

/// <summary>
/// 按 Mond 可见的方法名保存全部重载，按形参数量分组，并单独保存使用 <c>params</c> 的重载。
/// </summary>
internal partial class MethodTable {
  /// <summary>
  /// 方法的 Mond 可见名称。
  /// </summary>
  public readonly string Name;

  /// <summary>
  /// 生成的调度函数使用的标识符。
  /// </summary>
  public readonly string Identifier;

  /// <summary>
  /// 按 Mond 形参数量分组的重载；列表下标即为形参数量。
  /// </summary>
  public readonly List<List<Method>> Methods;

  /// <summary>
  /// 通过 <c>params</c> 接收可变数量 Mond 实参的重载。
  /// </summary>
  public readonly List<Method> ParamsMethods;

  /// <summary>
  /// 根据预先分组的重载列表创建方法表。
  /// </summary>
  public MethodTable(string name, string identifier, List<List<Method>> methods, List<Method> paramsMethods) {
    Name = name;
    Identifier = identifier;
    Methods = methods;
    ParamsMethods = paramsMethods;
  }

  /// <summary>
  /// 枚举表中所有重载（不含按形参数量产生的重复项），并按 Mond 形参数量排序。
  /// </summary>
  public IEnumerable<Method> AllMethods() {
    return Methods
      .SelectMany(l => l)
      .Concat(ParamsMethods)
      .Distinct()
      .OrderBy(m => m.MondParameterCount);
  }
}

/// <summary>
/// 单个绑定方法重载，包含生成实参检查和调用所需的符号与参数信息。
/// </summary>
internal class Method : IComparable<Method> {
  /// <summary>
  /// 绑定方法的 Roslyn 符号。
  /// </summary>
  public readonly IMethodSymbol Info;

  /// <summary>
  /// 方法的 Mond 可见名称。
  /// </summary>
  public readonly string Name;

  /// <summary>
  /// 生成的调度函数使用的标识符。
  /// </summary>
  public readonly string Identifier;

  /// <summary>
  /// 方法可接收的 <see cref="ParameterType.Value"/> 参数的最大数量。
  /// </summary>
  public readonly int MondParameterCount;

  /// <summary>
  /// 方法必须提供的 <see cref="ParameterType.Value"/> 参数数量。
  /// </summary>
  public readonly int RequiredMondParameterCount;

  /// <summary>
  /// 方法的所有参数，包括 state 和 instance 参数。
  /// </summary>
  public readonly List<Parameter> Parameters;

  /// <summary>
  /// 从脚本接收值的参数。
  /// </summary>
  public readonly List<Parameter> ValueParameters;

  /// <summary>
  /// 方法是否带有 <c>params</c> 参数。
  /// </summary>
  public readonly bool HasParams;

  /// <summary>
  /// 根据方法符号构建重载元数据并对每个参数分类。
  /// </summary>
  public Method(SourceProductionContext context, TypeLookup types, string name, string identifier, IMethodSymbol info) {
    Name = name;
    Identifier = identifier;
    Info = info;

    var parameters = info.Parameters;

    Parameters = parameters
      .Select(p => Parameter.Create(context, types, p))
      .ToList();

    ValueParameters = Parameters
      .Where(p => p.Type == ParameterType.Value)
      .ToList();

    MondParameterCount = ValueParameters.Count;
    RequiredMondParameterCount = ValueParameters.Count(p => !p.IsOptional);

    HasParams = Parameters.Any(p => p.Type == ParameterType.Params);
  }

  /// <summary>
  /// 返回可读的签名，可选参数以问号标记。
  /// </summary>
  public override string ToString() {
    var sb = new StringBuilder();
    sb.Append(Name);
    sb.Append('(');

    string sep = null;

    foreach (var p in Parameters.Where(p => p.Type == ParameterType.Value || p.Type == ParameterType.Params)) {
      if (sep != null)
        sb.Append(sep);

      sb.Append(p);

      if (p.IsOptional)
        sb.Append('?');

      sep = ", ";
    }

    sb.Append(')');
    return sb.ToString();
  }

  /// <summary>
  /// 按形参数组的优先级比较重载，使更具体的重载排在更通用的重载之前。
  /// </summary>
  public int CompareTo(Method other) {
    var x = this;
    var y = other;

    var xParams = x.Parameters.Where(p => p.Type == ParameterType.Value || p.Type == ParameterType.Params).ToList();
    var yParams = y.Parameters.Where(p => p.Type == ParameterType.Value || p.Type == ParameterType.Params).ToList();

    for (var i = 0;; i++) {
      if (i >= xParams.Count && i >= yParams.Count)
        return 0; // x 等于 y

      if (i >= xParams.Count)
        return -1; // x 小于 y

      if (i >= yParams.Count)
        return 1; // x 大于 y

      var diff = xParams[i].Priority - yParams[i].Priority;
      if (diff != 0)
        return diff;
    }
  }
}

/// <summary>
/// 描述 CLR 参数在生成绑定中如何被提供。
/// </summary>
internal enum ParameterType {
  /// <summary>
  /// 参数类型无法转换为 Mond 实参。
  /// </summary>
  Unsupported,

  /// <summary>
  /// 参数由脚本提供的一个值传入。
  /// </summary>
  Value,

  /// <summary>
  /// 参数以 span 形式接收剩余的脚本实参。
  /// </summary>
  Params,

  /// <summary>
  /// 参数是由运行时提供的 <c>MondState</c>。
  /// </summary>
  State,

  /// <summary>
  /// 参数是由运行时提供的绑定类实例。
  /// </summary>
  Instance
}

/// <summary>
/// 描述绑定方法的一个参数，包括它可接受的 Mond 类型及其在生成代码中的角色。
/// </summary>
internal class Parameter {
  /// <summary>
  /// 用于表示无类型 <c>MondValue</c> 实参的 Mond 类型。
  /// </summary>
  private static readonly MondValueType[] AnyTypes = [MondValueType.Undefined];

  /// <summary>
  /// 参数为绑定类实例时可接受的 Mond 类型。
  /// </summary>
  private static readonly MondValueType[] ObjectTypes = [MondValueType.Object];

  /// <summary>
  /// 参数的 Roslyn 符号。
  /// </summary>
  public readonly IParameterSymbol Info;

  /// <summary>
  /// 脚本是否可以省略该参数。
  /// </summary>
  public readonly bool IsOptional;

  /// <summary>
  /// 该参数在生成绑定中的角色。
  /// </summary>
  public ParameterType Type { get; private set; }

  /// <summary>
  /// 用于签名和错误信息的 Mond 侧类型名称。
  /// </summary>
  public string TypeName { get; private set; }

  /// <summary>
  /// 重载排序使用的相对优先级；数值越大越通用。
  /// </summary>
  public int Priority { get; private set; }

  /// <summary>
  /// 可传给该参数的 Mond 值类型。
  /// </summary>
  public MondValueType[] MondTypes { get; private set; }

  /// <summary>
  /// 当参数是 Mond 绑定类的实例时，对应的绑定类类型。
  /// </summary>
  public ITypeSymbol UserDataType { get; private set; }

  /// <summary>
  /// 根据 Roslyn 参数符号创建参数包装对象。
  /// </summary>
  private Parameter(IParameterSymbol info) {
    Info = info;
    IsOptional = info.IsOptional;
  }

  /// <summary>
  /// 返回参数的 Mond 侧类型名称。
  /// </summary>
  public override string ToString() {
    return TypeName;
  }

  /// <summary>
  /// 对参数符号进行分类；当类型无法绑定时报告诊断。
  /// </summary>
  public static Parameter Create(SourceProductionContext context, TypeLookup types, IParameterSymbol info) {
    var param = new Parameter(info);
    var paramType = info.Type;

    if (types.TypeCheckMap.TryGetValue(paramType, out var mondTypes)) {
      param.Type = ParameterType.Value;
      param.TypeName = mondTypes[0].GetName();

      if (SymbolEqualityComparer.Default.Equals(paramType, types.Bool))
        param.Priority = 10;
      else if (types.NumberTypes.Contains(paramType))
        param.Priority = 20;
      else if (SymbolEqualityComparer.Default.Equals(paramType, types.String)) param.Priority = 30;

      param.MondTypes = mondTypes;
    } else if (SymbolEqualityComparer.Default.Equals(paramType, types.MondValue)) {
      if (info.HasAttribute("MondInstanceAttribute")) {
        param.Type = ParameterType.Instance;
        param.TypeName = "instance";
      } else {
        param.Type = ParameterType.Value;
        param.TypeName = "any";
        param.Priority = 100;
        param.MondTypes = AnyTypes;
      }
    } else if (SymbolEqualityComparer.Default.Equals(paramType, types.MondValueNullable)) {
      param.Type = ParameterType.Value;
      param.TypeName = "any?";
      param.Priority = 100;
      param.MondTypes = AnyTypes;
    } else if (info.IsParams) {
      if (types.MondValueSpan == null)
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.SpanTypeNotFound, info.Locations.First()));
      else if (!SymbolEqualityComparer.Default.Equals(paramType, types.MondValueSpan))
        context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundMethodParamsMustBeSpan, info.Locations.First(), info.Type.GetFullyQualifiedName()));

      param.Type = ParameterType.Params;
      param.TypeName = "...";
      param.Priority = 75;
    } else if (SymbolEqualityComparer.Default.Equals(paramType, types.MondState)) {
      param.Type = ParameterType.State;
      param.TypeName = "state";
    } else if (paramType.TryGetAttribute("MondClassAttribute", out var mondClass)) {
      param.Type = ParameterType.Value;
      param.TypeName = mondClass.GetArgument<string>() ?? paramType.Name;
      param.MondTypes = ObjectTypes;
      param.UserDataType = info.Type;
    } else {
      param.Type = ParameterType.Unsupported;
      param.TypeName = "unknown";

      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.UnsupportedParameterType, info.Locations.First(), info.Type.GetFullyQualifiedName()));
    }

    return param;
  }
}
