using System.Linq;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 访问者的默认遍历实现：对容器节点依次 Accept 子节点并返回 default(T)。
/// 子类只需重写关心的节点类型即可实现分析或收集，无需重复整棵树的遍历逻辑。
/// </summary>
internal abstract class ExpressionVisitor<T> : IExpressionVisitor<T> {
  #region Statements

  public virtual T Visit(BreakExpression expression) {
    return default;
  }

  public virtual T Visit(ContinueExpression expression) {
    return default;
  }

  public virtual T Visit(DebuggerExpression expression) {
    return default;
  }

  public T Visit(DeclareGlobalsExpression expression) {
    return default;
  }

  public virtual T Visit(DoWhileExpression expression) {
    expression.Block.Accept(this);
    expression.Condition.Accept(this);

    return default;
  }

  public virtual T Visit(ForeachExpression expression) {
    expression.Expression.Accept(this);
    expression.Block.Accept(this);

    return default;
  }

  public virtual T Visit(ForExpression expression) {
    expression.Initializer.Accept(this);
    expression.Condition.Accept(this);
    expression.Block.Accept(this);
    expression.Increment.Accept(this);

    return default;
  }

  public virtual T Visit(FunctionExpression expression) {
    expression.Block.Accept(this);

    return default;
  }

  public virtual T Visit(IfExpression expression) {
    foreach (var branch in expression.Branches) {
      branch.Condition.Accept(this);
      branch.Block.Accept(this);
    }

    if (expression.Else != null)
      expression.Else.Block.Accept(this);

    return default;
  }

  public virtual T Visit(ReturnExpression expression) {
    expression.Value.Accept(this);

    return default;
  }

  public virtual T Visit(SequenceExpression expression) {
    expression.Block.Accept(this);

    return default;
  }

  public virtual T Visit(SwitchExpression expression) {
    foreach (var branch in expression.Branches) {
      foreach (var branchCondition in branch.Conditions)
        if (branchCondition != null)
          branchCondition.Accept(this);

      branch.Block.Accept(this);
    }

    return default;
  }

  /// <summary>
  /// 遍历 switch 表达式：主体、各分支条件、解构模式、守卫和分支体都算作子节点。
  /// 可选部分为 null 时跳过，default 分支没有条件列表。
  /// </summary>
  public virtual T Visit(SwitchValueExpression expression) {
    expression.Subject.Accept(this);

    foreach (var arm in expression.Arms) {
      if (arm.Conditions != null)
        foreach (var condition in arm.Conditions)
          condition.Accept(this);

      arm.Pattern?.Accept(this);
      arm.Guard?.Accept(this);
      arm.Body.Accept(this);
    }

    return default;
  }

  /// <summary>
  /// 变量声明节点只遍历初始化表达式；声明名本身不是表达式子节点。
  /// </summary>
  public virtual T Visit(VarExpression expression) {
    foreach (var decl in expression.Declarations.Where(d => d.Initializer != null)) decl.Initializer.Accept(this);

    return default;
  }

  public virtual T Visit(WhileExpression expression) {
    expression.Condition.Accept(this);
    expression.Block.Accept(this);

    return default;
  }

  public virtual T Visit(YieldExpression expression) {
    expression.Value.Accept(this);

    return default;
  }

  public virtual T Visit(ExportExpression expression) {
    expression.DeclarationExpression.Accept(this);

    return default;
  }

  public virtual T Visit(ImportExpression expression) {
    return default;
  }

  public virtual T Visit(ExportAllExpression expression) {
    return default;
  }

  #endregion


  public virtual T Visit(ArrayExpression expression) {
    foreach (var value in expression.Values) value.Accept(this);

    return default;
  }

  public virtual T Visit(BinaryOperatorExpression expression) {
    expression.Left.Accept(this);
    expression.Right.Accept(this);

    return default;
  }

  public virtual T Visit(BlockExpression expression) {
    foreach (var expr in expression.Statements) expr.Accept(this);

    return default;
  }

  public virtual T Visit(BoolExpression expression) {
    return default;
  }

  public virtual T Visit(CallExpression expression) {
    expression.Method.Accept(this);

    foreach (var arg in expression.Arguments) arg.Accept(this);

    return default;
  }

  public virtual T Visit(EmptyExpression expression) {
    return default;
  }

  public virtual T Visit(FieldExpression expression) {
    expression.Left.Accept(this);

    return default;
  }

  public virtual T Visit(GlobalExpression expression) {
    return default;
  }

  public virtual T Visit(IdentifierExpression expression) {
    return default;
  }

  public virtual T Visit(IndexerExpression expression) {
    expression.Left.Accept(this);
    expression.Index.Accept(this);

    return default;
  }

  public virtual T Visit(NullExpression expression) {
    return default;
  }

  public virtual T Visit(NumberExpression expression) {
    return default;
  }

  public virtual T Visit(ObjectExpression expression) {
    foreach (var value in expression.Values) value.Value.Accept(this);

    return default;
  }

  public virtual T Visit(PipelineExpression expression) {
    expression.Left.Accept(this);
    expression.Right.Accept(this);

    return default;
  }

  public virtual T Visit(PostfixOperatorExpression expression) {
    expression.Left.Accept(this);

    return default;
  }

  public virtual T Visit(PrefixOperatorExpression expression) {
    expression.Right.Accept(this);

    return default;
  }

  public virtual T Visit(ScopeExpression expression) {
    foreach (var expr in expression.Statements) expr.Accept(this);

    return default;
  }

  /// <summary>
  /// 切片节点的起始、结束和步长都可能省略，只有非空的子表达式才参与遍历。
  /// </summary>
  public virtual T Visit(SliceExpression expression) {
    expression.Left.Accept(this);

    if (expression.Start != null)
      expression.Start.Accept(this);

    if (expression.End != null)
      expression.End.Accept(this);

    if (expression.Step != null)
      expression.Step.Accept(this);

    return default;
  }

  public virtual T Visit(StringExpression expression) {
    return default;
  }

  public virtual T Visit(TernaryExpression expression) {
    expression.Condition.Accept(this);
    expression.IfTrue.Accept(this);
    expression.IfFalse.Accept(this);

    return default;
  }

  public virtual T Visit(UndefinedExpression expression) {
    return default;
  }

  public virtual T Visit(UnpackExpression expression) {
    expression.Right.Accept(this);

    return default;
  }

  public T Visit(DestructuredObjectExpression expression) {
    if (expression.Initializer != null)
      expression.Initializer.Accept(this);

    return default;
  }

  public T Visit(DestructuredArrayExpression expression) {
    if (expression.Initializer != null)
      expression.Initializer.Accept(this);

    return default;
  }
}
