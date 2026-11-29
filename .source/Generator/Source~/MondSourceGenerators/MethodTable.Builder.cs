using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Fishwork.Mond.SourceGenerator;

internal partial class MethodTable {
  #region MethodTables

  /// <summary>
  /// 根据提供的绑定方法，为每个 Mond 可见的方法名构建一个方法表。
  /// </summary>
  public static List<MethodTable> Build(SourceProductionContext context, TypeLookup types, IEnumerable<(IMethodSymbol Method, string Name, string Identifier)> source) {
    return source
      .GroupBy(m => m.Name)
      .Select(g => BuildMethodTable(context, g.Select(m => new Method(context, types, g.Key, m.Identifier, m.Method))))
      .ToList();
  }

  /// <summary>
  /// 按形参数量分组重载，去除映射到相同 Mond 类型的重复项，并报告因冲突被丢弃的重载。
  /// </summary>
  private static MethodTable BuildMethodTable(SourceProductionContext context, IEnumerable<Method> source) {
    var sourceList = source.ToList();

    string name = null;
    string identifier = null;
    var methods = new List<List<Method>>();
    var paramsMethods = new List<Method>();

    foreach (var method in sourceList) {
      if (name == null || identifier == null) {
        name = method.Name;
        identifier = method.Identifier;
      }

      if (method.HasParams) paramsMethods.Add(method);

      for (var i = method.RequiredMondParameterCount; i <= method.MondParameterCount; i++) {
        while (methods.Count <= i) methods.Add(new List<Method>());

        methods[i].Add(method);
      }
    }

    for (var i = 0; i < methods.Count; i++) {
      methods[i].Sort();
      methods[i] = methods[i].Distinct(new MethodParameterEqualityComparer(i)).ToList();
    }

    paramsMethods.Sort();

    // 确认所有函数都已纳入表中
    var sourceMethodInfo = sourceList.Select(m => m.Info);

    var tableMethodInfo = methods.SelectMany(l => l).Select(m => m.Info);
    var paramsMethodInfo = paramsMethods.Select(m => m.Info);

    var difference = sourceMethodInfo
      .Except(tableMethodInfo.Concat(paramsMethodInfo))
      .ToList();

    foreach (var method in difference) {
      var methodName = method.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
      context.ReportDiagnostic(Diagnostic.Create(Diagnostics.BoundMethodOverloadConflicts, method.Locations.First(), methodName));
    }

    return new MethodTable(name, identifier, methods, paramsMethods);
  }

  /// <summary>
  /// 比较重载指定数量的可见参数的 Mond 类型（及可选性），用于去除冲突的重载。
  /// </summary>
  private class MethodParameterEqualityComparer : IEqualityComparer<Method> {
    private readonly int _length;

    /// <summary>
    /// 创建针对给定 Mond 实参数量的比较器。
    /// </summary>
    public MethodParameterEqualityComparer(int length) {
      _length = length;
    }

    /// <summary>
    /// 判断两个重载在给定实参数量下是否无法区分。
    /// </summary>
    public bool Equals(Method x, Method y) {
      var xParams = x.Parameters.Where(p => p.Type == ParameterType.Value || p.Type == ParameterType.Params).ToList();
      var yParams = y.Parameters.Where(p => p.Type == ParameterType.Value || p.Type == ParameterType.Params).ToList();

      for (var i = 0; i < _length; i++)
        if (!xParams[i].MondTypes.SequenceEqual(yParams[i].MondTypes) ||
            xParams[i].IsOptional != yParams[i].IsOptional)
          return false;

      return true;
    }

    /// <summary>
    /// 返回固定哈希码；该比较器仅用于小规模列表上的 Distinct 操作。
    /// </summary>
    public int GetHashCode(Method obj) {
      return 0;
    }
  }

  #endregion
}
