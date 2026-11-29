using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// A C#-like switch expression: <c>subject switch { pattern -&gt; value, _ -&gt; value }</c>
/// </summary>
/// <remarks>
/// 中文说明：依次用 subject 匹配各 arm 的模式，常量条件可编译为跳转表，
/// 解构与绑定模式会在独立作用域中引入局部变量，最后一个 arm 作为默认分支兜底。
/// </remarks>
internal class SwitchValueExpression : Expression {
  /// <summary>
  /// 匹配分支的形态：常量比较、对象解构、数组解构、变量绑定或默认丢弃。
  /// </summary>
  public enum ArmKind {
    Values,
    Object,
    Array,
    Binding,
    Discard
  }

  /// <summary>
  /// switch 表达式的单个匹配分支，保存匹配条件/模式、可选 guard、结果表达式以及该分支的作用域。
  /// </summary>
  public class Arm {
    /// <summary>
    /// 分支的匹配形式。
    /// </summary>
    public ArmKind Kind { get; }

    /// <summary>Values compared against the subject with <c>==</c>. Only set for <see cref="ArmKind.Values"/>.</summary>
    public ReadOnlyCollection<Expression> Conditions { get; private set; }

    /// <summary>Destructuring pattern. Only set for <see cref="ArmKind.Object"/> and <see cref="ArmKind.Array"/>.</summary>
    public Expression Pattern { get; }

    /// <summary>Name the subject is bound to. Only set for <see cref="ArmKind.Binding"/>.</summary>
    public string BindingName { get; }

    /// <summary>
    /// 额外的守卫表达式，仅在模式匹配成功后求值；为 null 表示无条件通过。
    /// </summary>
    public Expression Guard { get; private set; }

    /// <summary>
    /// 匹配成功时求值并返回的结果表达式。
    /// </summary>
    public Expression Body { get; private set; }

    /// <summary>
    /// 简化阶段为该分支创建的作用域，编译分支体时复用。
    /// </summary>
    internal Scope Scope { get; set; }

    /// <summary>
    /// 由工厂方法统一构造分支，conditions 为 null 表示非值匹配形态。
    /// </summary>
    private Arm(ArmKind kind, List<Expression> conditions, Expression pattern, string bindingName, Expression guard, Expression body) {
      Kind = kind;
      Conditions = conditions?.AsReadOnly();
      Pattern = pattern;
      BindingName = bindingName;
      Guard = guard;
      Body = body;
    }

    /// <summary>
    /// 构造“值与任一条件相等即匹配”的分支。
    /// </summary>
    public static Arm Values(List<Expression> conditions, Expression guard, Expression body) {
      return new Arm(ArmKind.Values, conditions, null, null, guard, body);
    }

    /// <summary>
    /// 构造对象解构分支。
    /// </summary>
    public static Arm Object(DestructuredObjectExpression pattern, Expression guard, Expression body) {
      return new Arm(ArmKind.Object, null, pattern, null, guard, body);
    }

    /// <summary>
    /// 构造数组解构分支。
    /// </summary>
    public static Arm Array(DestructuredArrayExpression pattern, Expression guard, Expression body) {
      return new Arm(ArmKind.Array, null, pattern, null, guard, body);
    }

    /// <summary>
    /// 构造把 subject 绑定到指定名字的分支。
    /// </summary>
    public static Arm Binding(string name, Expression guard, Expression body) {
      return new Arm(ArmKind.Binding, null, null, name, guard, body);
    }

    /// <summary>
    /// 构造无条件匹配的默认分支。
    /// </summary>
    public static Arm Discard(Expression body) {
      return new Arm(ArmKind.Discard, null, null, null, null, body);
    }

    /// <summary>
    /// 按指定形态构造分支，主要供解析器或工厂方法内部使用。
    /// </summary>
    internal static Arm Create(ArmKind kind, List<Expression> conditions, Expression pattern, string bindingName, Expression guard, Expression body) {
      return new Arm(kind, conditions, pattern, bindingName, guard, body);
    }

    /// <summary>
    /// 该分支是否会向所在作用域引入新的标识符。
    /// </summary>
    internal bool BindsIdentifiers => Kind == ArmKind.Object || Kind == ArmKind.Array || Kind == ArmKind.Binding;

    /// <summary>
    /// 在独立作用域中简化条件、模式、守卫和分支体，并登记绑定的标识符。
    /// 重复定义绑定名会抛 IdentifierAlreadyDefined 错误。
    /// </summary>
    internal void Simplify(SimplifyContext context) {
      if (Conditions != null)
        Conditions = Conditions
          .Select(c => c.Simplify(context))
          .ToList()
          .AsReadOnly();

      Scope = context.PushScope();

      Pattern?.Simplify(context);

      if (BindingName != null && !context.DefineIdentifier(BindingName, true))
        throw new MondCompilerException(Body, CompilerError.IdentifierAlreadyDefined, BindingName);

      Guard = Guard?.Simplify(context);
      Body = Body.Simplify(context);

      context.PopScope();
    }

    /// <summary>
    /// 把分支内所有表达式的父节点统一指向 switch 节点。
    /// </summary>
    internal void SetParent(Expression parent) {
      if (Conditions != null)
        foreach (var condition in Conditions)
          condition.SetParent(parent);

      Pattern?.SetParent(parent);
      Guard?.SetParent(parent);
      Body.SetParent(parent);
    }
  }

  /// <summary>
  /// 被匹配的主表达式，求值一次后供所有分支复用。
  /// </summary>
  public Expression Subject { get; private set; }

  /// <summary>
  /// 分支列表，最后一项通常作为默认分支。
  /// </summary>
  public ReadOnlyCollection<Arm> Arms { get; }

  /// <summary>
  /// 以 subject 的起点作为整体起点。
  /// </summary>
  public override Token StartToken => Subject.StartToken;

  /// <summary>
  /// 构造 switch 表达式节点。
  /// </summary>
  public SwitchValueExpression(Token token, Expression subject, List<Arm> arms)
    : base(token) {
    Subject = subject;
    Arms = arms.AsReadOnly();
  }

  /// <summary>
  /// 编译 switch 表达式：subject 只求值一次，按分支形态选择跳转表或逐项比较，末尾默认分支兜底。
  /// </summary>
  /// <remarks>
  /// 整体净栈恒为 1：进入时压入 subject，各分支最终都用一个结果值替换它。
  /// </remarks>
  /// <returns>始终返回 1。</returns>
  public override int Compile(FunctionContext context) {
    context.Position(Token);

    var end = context.MakeLabel("switchExprEnd");
    var discard = context.MakeLabel("switchExprDiscard");
    var discardArm = Arms[Arms.Count - 1];
    var valueArms = Arms.Take(Arms.Count - 1).ToList();

    var stack = 0;
    stack += Subject.Compile(context);

    // 全为常量且无 guard 时生成跳转表，降低多分支匹配成本
    if (CanUseJumpTable(valueArms)) {
      stack += CompileJumpTable(context, valueArms, discard, out var armLabels);

      for (var i = 0; i < valueArms.Count; i++) {
        stack += context.Bind(armLabels[i]);
        CompileArmBody(context, valueArms[i], stack, null, end, true);
      }
    } else {
      foreach (var arm in valueArms) {
        var next = context.MakeLabel("switchExprNextArm");

        stack += CompileArmTest(context, arm, next);
        CompileArmBody(context, arm, stack, next, end, true);
        stack += context.Bind(next);
      }
    }

    stack += context.Bind(discard);
    CompileArmBody(context, discardArm, stack, null, end, false);

    stack += context.Bind(end);

    return 1;
  }

  /// <summary>
  /// 判断一组分支能否编译为跳转表：必须全为值匹配、无 guard，且条件都是编译期常量。
  /// </summary>
  private static bool CanUseJumpTable(List<Arm> arms) {
    return arms.Count > 0 && arms.All(a =>
      a.Kind == ArmKind.Values &&
      a.Guard == null &&
      a.Conditions.All(c => c is IConstantExpression));
  }

  /// <summary>
  /// 把常量条件展开为跳转表：连续整数区间用 JumpTable 指令，剩余稀疏条件退化为相等比较。
  /// <paramref name="armLabels"/> 返回每个分支对应的目标标签。
  /// </summary>
  private static int CompileJumpTable(FunctionContext context, List<Arm> arms, LabelOperand discardLabel, out List<LabelOperand> armLabels) {
    armLabels = new List<LabelOperand>(arms.Count);

    for (var i = 0; i < arms.Count; i++) armLabels.Add(context.MakeLabel("switchExprArm_" + i));

    var conditionGroups = arms
      .Select(a => (IReadOnlyList<Expression>)a.Conditions)
      .ToList();

    var flattened = SwitchJumpTable.FlattenBranches(conditionGroups, armLabels, discardLabel);
    SwitchJumpTable.BuildTables(flattened, discardLabel, out var tables, out var rest);

    var stack = 0;

    foreach (var table in tables) {
      var start = table.Entries[0].Value;
      var labels = table.Entries.Select(e => e.Label).ToList();

      stack += context.Dup();
      stack += context.JumpTable(start, labels);
    }

    foreach (var entry in rest) {
      stack += context.Dup();
      stack += entry.Condition.Compile(context);
      stack += context.BinaryOperation(TokenType.EqualTo);
      stack += context.JumpTrue(entry.Label);
    }

    stack += context.Jump(discardLabel);

    return stack;
  }

  /// <summary>
  /// Emits the pattern test and identifier bindings for an arm. Jumps to
  /// <paramref name="next"/> when the arm does not match. The subject remains on
  /// the stack either way, so this has no net stack effect.
  /// </summary>
  /// <remarks>
  /// 中文说明：值模式做等值比较，对象模式检查字段是否存在，数组模式先校验元素个数。
  /// 不匹配时跳转到下一个分支；subject 始终保留在栈上供后续分支复用。
  /// </remarks>
  private static int CompileArmTest(FunctionContext context, Arm arm, LabelOperand next) {
    var stack = 0;

    switch (arm.Kind) {
    case ArmKind.Values: {
      var matched = context.MakeLabel("switchExprArmMatch");

      foreach (var condition in arm.Conditions) {
        stack += context.Dup();
        stack += condition.Compile(context);
        stack += context.BinaryOperation(TokenType.EqualTo);
        stack += context.JumpTrue(matched);
      }

      stack += context.Jump(next);
      stack += context.Bind(matched);
      break;
    }

    case ArmKind.Object: {
      var pattern = (DestructuredObjectExpression)arm.Pattern;

      stack += CompileTypeTest(context, "object", next);

      // 逐个字段检查存在性，任一缺失立即跳到下一个分支
      foreach (var field in pattern.Fields) {
        stack += context.Dup();
        stack += context.Load(context.String(field.Name));
        stack += context.Swap();
        stack += context.BinaryOperation(TokenType.In);
        stack += context.JumpFalse(next);
      }

      break;
    }

    case ArmKind.Array: {
      var pattern = (DestructuredArrayExpression)arm.Pattern;
      var hasSlice = pattern.Indices.Any(i => i.IsSlice);
      var fixedSize = pattern.Indices.Count(i => !i.IsSlice);

      stack += CompileTypeTest(context, "array", next);

      // 含切片时只要求长度不小于固定下标数，否则必须完全相等
      stack += context.Dup();
      stack += context.InstanceCall(context.String("length"), 0, new List<ImmediateOperand>());
      stack += context.Load(context.Number(fixedSize));
      stack += context.BinaryOperation(hasSlice ? TokenType.GreaterThanOrEqual : TokenType.EqualTo);
      stack += context.JumpFalse(next);
      break;
    }
    }

    return stack;
  }

  /// <summary>
  /// 生成 getType() 与类型名比较的字节码，不匹配时跳转到指定标签。
  /// </summary>
  private static int CompileTypeTest(FunctionContext context, string typeName, LabelOperand next) {
    var stack = 0;

    stack += context.Dup();
    stack += context.InstanceCall(context.String("getType"), 0, new List<ImmediateOperand>());
    stack += context.Load(context.String(typeName));
    stack += context.BinaryOperation(TokenType.EqualTo);
    stack += context.JumpFalse(next);

    return stack;
  }

  /// <summary>
  /// Binds the arm's identifiers to a copy of the subject. Must be called with the
  /// arm's scope pushed. Has no net stack effect.
  /// </summary>
  /// <remarks>
  /// 中文说明：解构模式由 Pattern.Compile 完成绑定，简单绑定则直接存入对应局部变量；
  /// 前置条件是调用方已推入该分支的作用域。
  /// </remarks>
  private static int CompileArmBindings(FunctionContext context, Arm arm) {
    var stack = 0;

    switch (arm.Kind) {
    case ArmKind.Object:
    case ArmKind.Array:
      stack += context.Dup();
      stack += arm.Pattern.Compile(context); // consumes the duplicate
      break;

    case ArmKind.Binding:
      stack += context.Dup();
      stack += context.Store(context.Identifier(arm.BindingName));
      break;
    }

    return stack;
  }

  /// <summary>
  /// Emits the body of an arm. The subject is dropped and replaced with the arm's value.
  /// </summary>
  /// <remarks>
  /// 中文说明：在分支作用域中先完成绑定，再求值 guard（失败跳下一分支），然后丢弃 subject
  /// 并编译结果表达式；非默认分支执行完跳到统一出口 end。
  /// </remarks>
  private void CompileArmBody(FunctionContext context, Arm arm, int stack, LabelOperand next, LabelOperand end, bool jumpToEnd) {
    context.PushScope(arm.Scope);

    stack += CompileArmBindings(context, arm);

    if (arm.Guard != null) {
      stack += arm.Guard.Compile(context);
      stack += context.JumpFalse(next);
    }

    var armStack = stack;
    armStack += context.Drop();
    armStack += arm.Body.Compile(context);

    if (jumpToEnd)
      armStack += context.Jump(end);

    context.PopScope();

    CheckStack(armStack, 1);
  }

  /// <summary>
  /// 递归简化 subject 以及所有分支的条件、模式、守卫和结果表达式。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Subject = Subject.Simplify(context);

    foreach (var arm in Arms) arm.Simplify(context);

    return this;
  }

  /// <summary>
  /// 设置父节点，并把 subject 与所有分支内的表达式的父节点指向本节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Subject.SetParent(this);

    foreach (var arm in Arms) arm.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按 switch 表达式节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
