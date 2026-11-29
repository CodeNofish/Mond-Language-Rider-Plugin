using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 if / else if / else 条件语句。
/// 编译时按声明顺序测试各分支条件，命中后执行对应语句块并跳到末尾；
/// 全部条件为假时执行 else 块（若存在），适用于脚本中实现分支逻辑。
/// </summary>
internal class IfExpression : Expression, IStatementExpression {
  /// <summary>
  /// 表示一个条件分支：Condition 为测试表达式，Block 为命中后执行的语句块；
  /// else 分支复用此结构，其 Condition 为 null。
  /// </summary>
  public class Branch {
    public Expression Condition { get; }
    public ScopeExpression Block { get; }

    public Branch(Expression condition, ScopeExpression block) {
      Condition = condition;
      Block = block;
    }
  }

  public ReadOnlyCollection<Branch> Branches { get; private set; }
  public Branch Else { get; private set; }

  public bool HasChildren => true;

  public IfExpression(Token token, List<Branch> branches, Branch elseBranch)
    : base(token) {
    Branches = branches.AsReadOnly();
    Else = elseBranch;
  }

  /// <summary>
  /// 生成条件分支字节码：预先分配标签，先逐个测试条件，再依次发出各分支语句块和 else 块。
  /// 每个分支执行后跳到统一出口，避免落入后续分支。
  /// </summary>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var stack = 0;
    var branchLabels = new List<LabelOperand>(Branches.Count);

    // 预先分配标签，保证跳转目标在发出指令前已确定
    for (var i = 0; i < Branches.Count; i++) branchLabels.Add(context.MakeLabel("ifBranch_" + i));

    var branchElse = context.MakeLabel("ifElse");
    var branchEnd = context.MakeLabel("ifEnd");

    for (var i = 0; i < Branches.Count; i++) {
      var branch = Branches[i];

      context.Statement(branch.Condition);
      stack += branch.Condition.Compile(context);
      stack += context.JumpTrue(branchLabels[i]);
    }

    // 所有条件都不满足时进入 else
    stack += context.Jump(branchElse);

    for (var i = 0; i < Branches.Count; i++) {
      var branch = Branches[i];

      stack += context.Bind(branchLabels[i]);
      stack += branch.Block.Compile(context);
      stack += context.Jump(branchEnd);
    }

    stack += context.Bind(branchElse);

    if (Else != null)
      stack += Else.Block.Compile(context);

    stack += context.Bind(branchEnd);

    CheckStack(stack, 0);
    return 0;
  }

  /// <summary>
  /// 递归简化各分支的条件与语句块；else 分支以 Condition 为 null 的 Branch 表示。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Branches = Branches
      .Select(b => new Branch(b.Condition.Simplify(context), (ScopeExpression)b.Block.Simplify(context)))
      .ToList()
      .AsReadOnly();

    if (Else != null)
      Else = new Branch(null, (ScopeExpression)Else.Block.Simplify(context));

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    foreach (var branch in Branches) {
      branch.Condition.SetParent(this);
      branch.Block.SetParent(this);
    }

    Else?.Block.SetParent(this);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
