using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// switch 跳转表优化工具：把常量 case 展平为条件到标签的映射，
/// 将连续的整数 case 整理成跳转表，其余保留为逐项比较。
/// 该优化在 case 数量较多时减少比较指令，但会跳过稀疏和非整数索引。
/// </summary>
/// <summary>
/// Shared jump table building logic used by the switch statement and switch expression.
/// </summary>
internal static class SwitchJumpTable {
  /// <summary>
  /// 表示一条 case 条件到目标标签的映射；Condition 为 null 时代表 default 分支。
  /// </summary>
  public class JumpEntry {
    public Expression Condition { get; }
    public LabelOperand Label { get; }

    public JumpEntry(Expression condition, LabelOperand label) {
      Condition = condition;
      Label = label;
    }
  }

  /// <summary>
  /// 带索引值的跳转表条目：Value 为整数 case 值，Label 为目标标签；
  /// Condition 为 null 表示用于填充空洞的 default 项。
  /// </summary>
  public class JumpTableEntry<T> {
    public Expression Condition { get; }
    public T Value { get; }
    public LabelOperand Label { get; }

    public JumpTableEntry(Expression condition, T value, LabelOperand label) {
      Condition = condition;
      Value = value;
      Label = label;
    }
  }

  /// <summary>
  /// 一张连续整数索引的跳转表：Entries 从起始值开始依次排列，空洞项指向 default。
  /// </summary>
  public class JumpTable {
    /// <summary>
    /// 表项集合，按索引连续排列且只读，避免构建后被调用方修改。
    /// </summary>
    public ReadOnlyCollection<JumpTableEntry<int>> Entries { get; }

    /// <summary>
    /// 空洞数量，用于在构建阶段评估跳转表是否足够紧凑。
    /// </summary>
    public int Holes { get; }

    public JumpTable(List<JumpTableEntry<int>> entries, int holes) {
      Entries = entries.AsReadOnly();
      Holes = holes;
    }
  }

  /// <summary>
  /// 把每个分支的多个 case 条件展平为跳转条目，条件为 null 的项直接指向 default。
  /// 条件必须是常量，重复常量会抛出 DuplicateCase 编译错误。
  /// </summary>
  /// <param name="branchConditionGroups">各分支的条件列表，null 条件代表 default。</param>
  /// <param name="labels">与分支一一对应的目标标签。</param>
  /// <param name="defaultLabel">没有匹配 case 时的跳转目标。</param>
  public static IEnumerable<JumpEntry> FlattenBranches(IList<IReadOnlyList<Expression>> branchConditionGroups, IList<LabelOperand> labels, LabelOperand defaultLabel) {
    var branchConditions = new HashSet<MondValue>();

    for (var i = 0; i < branchConditionGroups.Count; i++)
      foreach (var condition in branchConditionGroups[i]) {
        if (condition == null) // default
        {
          yield return new JumpEntry(null, defaultLabel);
          continue;
        }

        // 只有编译期常量才能参与跳转表优化，default 分支前面已单独处理
        var constantExpression = condition as IConstantExpression;
        if (constantExpression == null)
          throw new MondCompilerException(condition, CompilerError.ExpectedConstant);

        if (!branchConditions.Add(constantExpression.GetValue()))
          throw new MondCompilerException(condition, CompilerError.DuplicateCase);

        yield return new JumpEntry(condition, labels[i]);
      }
  }

  /// <summary>
  /// 将跳转条目按整数索引排序并划分成若干张连续跳转表；无法成表的条目留在 rest 中逐项比较。
  /// </summary>
  /// <param name="jumps">展平后的 case 条目。</param>
  /// <param name="defaultLabel">表内空洞指向的 default 标签。</param>
  /// <param name="tables">输出：构建成功的跳转表。</param>
  /// <param name="rest">输出：需要逐项比较的条目。</param>
  public static void BuildTables(IEnumerable<JumpEntry> jumps, LabelOperand defaultLabel, out List<JumpTable> tables, out List<JumpEntry> rest) {
    rest = new List<JumpEntry>();

    var numbers = FilterJumps(jumps, rest);

    // 先按索引排序，才能识别连续区间
    var comparer = new GenericComparer<JumpTableEntry<int>>((b1, b2) => b1.Value - b2.Value);
    numbers.Sort(comparer);

    tables = new List<JumpTable>();

    for (var i = 0; i < numbers.Count; i++) {
      var table = TryBuildTable(numbers, i, defaultLabel);

      if (table != null) {
        tables.Add(table);
        // 跳过已被这张表覆盖的索引，避免重复构建
        i += table.Entries.Count - table.Holes - 1;
      } else {
        rest.Add(new JumpEntry(numbers[i].Condition, numbers[i].Label));
      }
    }
  }

  /// <summary>
  /// 筛选出值为整数的 NumberExpression 常量；default、NaN/Infinity、小数以及非数字条件放入 rest。
  /// </summary>
  private static List<JumpTableEntry<int>> FilterJumps(IEnumerable<JumpEntry> jumps, ICollection<JumpEntry> rest) {
    var numbers = new List<JumpTableEntry<int>>();

    foreach (var jump in jumps) {
      var condition = jump.Condition;

      if (condition == null) // default
        continue;

      var numberExpression = condition as NumberExpression;
      if (numberExpression == null) {
        rest.Add(jump);
        continue;
      }

      var number = numberExpression.Value;
      // 非整数索引无法用连续数组表示，只能逐项比较
      if (double.IsNaN(number) || double.IsInfinity(number) || Math.Abs(number - (int)number) > double.Epsilon) {
        rest.Add(jump);
        continue;
      }

      numbers.Add(new JumpTableEntry<int>(jump.Condition, (int)number, jump.Label));
    }

    return numbers;
  }

  /// <summary>
  /// 从 offset 开始尝试构造连续整数跳转表：空洞过多、表项过少或稀疏比例过高时返回 null。
  /// </summary>
  private static JumpTable TryBuildTable(IList<JumpTableEntry<int>> jumps, int offset, LabelOperand defaultLabel) {
    var tableEntries = new List<JumpTableEntry<int>>();
    var tableHoles = 0;

    var prev = jumps[offset].Value;
    for (var i = offset; i < jumps.Count; i++) {
      var holeSize = jumps[i].Value - prev;
      if (holeSize < 0) throw new Exception("not sorted");

      holeSize--;

      // 空洞太大时拆成多张表比填充 default 更划算
      if (holeSize > 3)
        break;

      for (var j = 0; j < holeSize; j++) tableEntries.Add(new JumpTableEntry<int>(null, 0, defaultLabel));

      tableEntries.Add(jumps[i]);

      tableHoles += Math.Max(holeSize, 0);
      prev = jumps[i].Value;
    }

    // 表太小则逐项比较更直接，跳转表的额外指令不值得
    if (tableEntries.Count < 3)
      return null;

    // 空洞占比过高时跳转表的空间与指令收益不足
    if ((double)tableHoles / tableEntries.Count >= 0.25) // TODO: allow more holes for large tables?
      return null;

    return new JumpTable(tableEntries, tableHoles);
  }
}
