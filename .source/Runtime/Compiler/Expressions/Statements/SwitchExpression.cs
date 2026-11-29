using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 switch 语句：求值一次测试表达式，按匹配的常量分支执行对应语句块。
/// 支持多个条件共用同一分支和 default 分支；编译时优先把连续整数 case 编成跳转表，
/// 其余条件退化为逐项相等比较，以减少大量 case 时的比较开销。
/// </summary>
internal class SwitchExpression : Expression {
  /// <summary>
  /// 表示一个 case 分支：Conditions 为可命中该分支的常量列表（含 null 表示 default），
  /// Block 为命中后执行的语句块。
  /// </summary>
  public class Branch {
    public ReadOnlyCollection<Expression> Conditions { get; }
    public ScopeExpression Block { get; }

    public Branch(List<Expression> conditions, ScopeExpression block) {
      Conditions = conditions?.AsReadOnly();
      Block = block;
    }
  }

  public Expression Expression { get; private set; }
  public ReadOnlyCollection<Branch> Branches { get; private set; }

  public SwitchExpression(Token token, Expression expression, List<Branch> branches)
    : base(token) {
    Expression = expression;
    Branches = branches.AsReadOnly();
  }

  /// <summary>
  /// 生成 switch 字节码：先为每个分支与 default 分配标签，再按常量跳转表或逐项比较进行分派，
  /// 命中后执行分支语句块并统一跳到出口；switch 测试值在每个分支入口前被丢弃。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;
    var caseLabels = new List<LabelOperand>(Branches.Count);

    var caseEnd = context.MakeLabel("caseEnd");
    LabelOperand caseDefault = null;
    BlockExpression defaultBlock = null;

    // 为每个分支分配标签，并识别条件中含 null 的 default 分支
    for (var i = 0; i < Branches.Count; i++) {
      var label = context.MakeLabel("caseBranch_" + i);
      caseLabels.Add(label);

      var conditions = Branches[i].Conditions;
      if (conditions.Any(c => c == null)) {
        caseDefault = label;

        if (conditions.Count == 1)
          defaultBlock = Branches[i].Block;
      }
    }

    // 即使源码没有 default，也要有标签作为所有比较失败后的落点
    var emptyDefault = caseDefault == null;
    if (emptyDefault)
      caseDefault = context.MakeLabel("caseDefault");

    context.Statement(Expression);
    stack += Expression.Compile(context);

    var branchConditions = Branches
      .Select(b => (IReadOnlyList<Expression>)b.Conditions)
      .ToList();

    var flattenedBranches = SwitchJumpTable.FlattenBranches(branchConditions, caseLabels, caseDefault);
    SwitchJumpTable.BuildTables(flattenedBranches, caseDefault, out var tables, out var rest);

    // 连续整数 case 用跳转表一次分派，避免逐个比较
    foreach (var table in tables) {
      var start = table.Entries[0].Value;
      var labels = table.Entries.Select(e => e.Label).ToList();

      stack += context.Dup();
      stack += context.JumpTable(start, labels);
    }

    // 非整数或稀疏 case 退化为相等比较，命中则跳到对应标签
    foreach (var entry in rest) {
      stack += context.Dup();
      stack += entry.Condition.Compile(context);
      stack += context.BinaryOperation(TokenType.EqualTo);
      stack += context.JumpTrue(entry.Label);
    }

    stack += context.Jump(caseDefault);

    // switch 内 break 跳到 caseEnd；没有 continue 目标，传入 null
    context.PushLoop(null, caseEnd);

    for (var i = 0; i < Branches.Count; i++) {
      var branchStack = stack;
      var branch = Branches[i];

      if (defaultBlock != null && branch.Block == defaultBlock)
        branchStack += context.Bind(caseDefault);

      branchStack += context.Bind(caseLabels[i]);
      branchStack += context.Drop();
      branchStack += branch.Block.Compile(context);
      branchStack += context.Jump(caseEnd);

      CheckStack(branchStack, 0);
    }

    // only bind if we have no default block
    if (emptyDefault)
      stack += context.Bind(caseDefault);

    // always drop the switch value
    stack += context.Drop();

    context.PopLoop();

    stack += context.Bind(caseEnd);

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 简化测试表达式、各 case 条件与语句块；default 条件以 null 保留。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Expression = Expression.Simplify(context);

    Branches = Branches
      .Select(b => {
        var conditions = b.Conditions
          .Select(c => c?.Simplify(context))
          .ToList();

        return new Branch(conditions, (ScopeExpression)b.Block.Simplify(context));
      })
      .ToList()
      .AsReadOnly();

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Expression.SetParent(this);

    foreach (var branch in Branches) {
      foreach (var condition in branch.Conditions) condition?.SetParent(this);

      branch.Block.SetParent(this);
    }
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
