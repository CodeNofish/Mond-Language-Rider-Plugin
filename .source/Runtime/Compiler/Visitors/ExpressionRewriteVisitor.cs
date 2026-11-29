using System;
using System.Collections.Generic;
using System.Linq;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Visitors;

/// <summary>
/// 表达式树改写访问者：默认实现为每个复合节点创建同类型的新实例，
/// 递归接受子节点后复制 Token 与 EndToken，叶子节点则原样返回。
/// 子类重写少数 Visit 方法即可实现常量折叠或语法糖展开。
/// </summary>
internal abstract class ExpressionRewriteVisitor : IExpressionVisitor<Expression> {
  #region Statements

  public virtual Expression Visit(BreakExpression expression) {
    return expression;
  }

  public virtual Expression Visit(ContinueExpression expression) {
    return expression;
  }

  public virtual Expression Visit(DebuggerExpression expression) {
    return expression;
  }

  public Expression Visit(DeclareGlobalsExpression expression) {
    return expression;
  }

  /// <summary>
  /// 重建 do-while 节点：块必须仍是 ScopeExpression，条件递归改写。
  /// </summary>
  public virtual Expression Visit(DoWhileExpression expression) {
    return new DoWhileExpression(
      expression.Token,
      (ScopeExpression)expression.Block.Accept(this),
      expression.Condition.Accept(this)) {
      // 改写节点保留原范围，确保后续错误信息仍指向正确源码位置
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(ForeachExpression expression) {
    var destructure = expression.DestructureExpression?.Accept(this);
    return new ForeachExpression(
      expression.Token,
      expression.InToken,
      expression.Identifier,
      expression.Expression.Accept(this),
      (ScopeExpression)expression.Block.Accept(this),
      destructure) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(ForExpression expression) {
    return new ForExpression(
      expression.Token,
      (BlockExpression)expression.Initializer?.Accept(this),
      expression.Condition?.Accept(this),
      (BlockExpression)expression.Increment?.Accept(this),
      (ScopeExpression)expression.Block.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(FunctionExpression expression) {
    return new FunctionExpression(
      expression.Token,
      expression.Name,
      expression.Arguments.ToList(),
      expression.OtherArguments,
      (ScopeExpression)expression.Block.Accept(this),
      expression.DebugName) {
      EndToken = expression.EndToken
    };
  }

  /// <summary>
  /// 重建 if/else if 链；条件和每个分支块都递归改写，null 分支（无 else）保持为 null。
  /// </summary>
  public virtual Expression Visit(IfExpression expression) {
    IfExpression.Branch VisitBranch(IfExpression.Branch b) {
      if (b == null) return null;

      var condition = b.Condition?.Accept(this);
      return new IfExpression.Branch(condition, (ScopeExpression)b.Block.Accept(this));
    }

    var branches = expression.Branches.Select(VisitBranch).ToList();

    return new IfExpression(expression.Token, branches, VisitBranch(expression.Else)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(ReturnExpression expression) {
    return new ReturnExpression(expression.Token, expression.Value.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(SequenceExpression expression) {
    return new SequenceExpression(
      expression.Token,
      expression.Name,
      expression.Arguments.ToList(),
      expression.OtherArguments,
      (ScopeExpression)expression.Block.Accept(this),
      expression.DebugName) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(SwitchExpression expression) {
    SwitchExpression.Branch VisitBranch(SwitchExpression.Branch b) {
      if (b == null) return null;

      var conditions = b.Conditions.Select(c => c?.Accept(this)).ToList();

      return new SwitchExpression.Branch(conditions, (ScopeExpression)b.Block.Accept(this));
    }

    var branches = expression.Branches.Select(VisitBranch).ToList();

    return new SwitchExpression(expression.Token, expression.Expression.Accept(this), branches) {
      EndToken = expression.EndToken
    };
  }

  /// <summary>
  /// 重建 switch 表达式；arm 的种类、绑定名和可选条件/模式/守卫都要保留，
  /// 因此通过 Arm.Create 按原语义重新构造。
  /// </summary>
  public virtual Expression Visit(SwitchValueExpression expression) {
    SwitchValueExpression.Arm VisitArm(SwitchValueExpression.Arm a) {
      var conditions = a.Conditions?.Select(c => c.Accept(this)).ToList();

      return SwitchValueExpression.Arm.Create(
        a.Kind,
        conditions,
        a.Pattern?.Accept(this),
        a.BindingName,
        a.Guard?.Accept(this),
        a.Body.Accept(this));
    }

    var arms = expression.Arms.Select(VisitArm).ToList();

    return new SwitchValueExpression(expression.Token, expression.Subject.Accept(this), arms) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(VarExpression expression) {
    var declarations = expression.Declarations.Select(d => {
      if (d.Initializer == null)
        return new VarExpression.Declaration(d.Name, null);

      return new VarExpression.Declaration(d.Name, d.Initializer.Accept(this));
    }).ToList();

    return new VarExpression(expression.Token, declarations, expression.IsReadOnly) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(WhileExpression expression) {
    return new WhileExpression(
      expression.Token,
      expression.Condition.Accept(this),
      (ScopeExpression)expression.Block.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(YieldExpression expression) {
    return new YieldExpression(expression.Token, expression.Value.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(ExportExpression expression) {
    return new ExportExpression(expression.Token, expression.DeclarationExpression.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(ImportExpression expression) {
    if (expression.BindName != null)
      return new ImportExpression(expression.Token, expression.ModuleName, expression.BindName) {
        EndToken = expression.EndToken
      };

    return new ImportExpression(expression.Token, expression.ModuleName, expression.Fields) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(ExportAllExpression expression) {
    return new ExportAllExpression(expression.Token, expression.ModuleName) {
      EndToken = expression.EndToken
    };
  }

  #endregion


  public virtual Expression Visit(ArrayExpression expression) {
    var values = expression.Values.Select(e => e.Accept(this)).ToList();
    return new ArrayExpression(expression.Token, values) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(BinaryOperatorExpression expression) {
    return new BinaryOperatorExpression(
      expression.Token,
      expression.Left.Accept(this),
      expression.Right.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(BlockExpression expression) {
    var statements = expression.Statements.Select(s => s.Accept(this)).ToList();
    return new BlockExpression(expression.Token, statements) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(BoolExpression expression) {
    return expression;
  }

  public virtual Expression Visit(CallExpression expression) {
    var arguments = expression.Arguments.Select(e => e.Accept(this)).ToList();
    return new CallExpression(expression.Token, expression.Method.Accept(this), arguments);
  }

  public virtual Expression Visit(EmptyExpression expression) {
    return expression;
  }

  public virtual Expression Visit(FieldExpression expression) {
    return new FieldExpression(expression.Token, expression.Left.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(GlobalExpression expression) {
    return expression;
  }

  public virtual Expression Visit(IdentifierExpression expression) {
    return expression;
  }

  public virtual Expression Visit(IndexerExpression expression) {
    return new IndexerExpression(
      expression.Token,
      expression.Left.Accept(this),
      expression.Index.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(NullExpression expression) {
    return expression;
  }

  public virtual Expression Visit(NumberExpression expression) {
    return expression;
  }

  public virtual Expression Visit(ObjectExpression expression) {
    var values = expression.Values
      .Select(kv => new KeyValuePair<string, Expression>(kv.Key, kv.Value.Accept(this)))
      .ToList();

    return new ObjectExpression(expression.Token, values) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(PipelineExpression expression) {
    return new PipelineExpression(
      expression.Token,
      expression.Left.Accept(this),
      expression.Right.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(PostfixOperatorExpression expression) {
    return new PostfixOperatorExpression(expression.Token, expression.Left.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(PrefixOperatorExpression expression) {
    return new PrefixOperatorExpression(expression.Token, expression.Right.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  /// <summary>
  /// 重建显式作用域节点；先改写内部语句，再包回 ScopeExpression 以保持作用域边界。
  /// </summary>
  public virtual Expression Visit(ScopeExpression expression) {
    var statements = expression.Statements.Select(s => s.Accept(this)).ToList();
    return new ScopeExpression(new BlockExpression(expression.Token, statements)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(SliceExpression expression) {
    return new SliceExpression(
      expression.Token,
      expression.Left.Accept(this),
      expression.Start?.Accept(this),
      expression.End?.Accept(this),
      expression.Step?.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(StringExpression expression) {
    return expression;
  }

  public virtual Expression Visit(TernaryExpression expression) {
    return new TernaryExpression(
      expression.Token,
      expression.Condition.Accept(this),
      expression.IfTrue.Accept(this),
      expression.IfFalse.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(UndefinedExpression expression) {
    return expression;
  }

  public virtual Expression Visit(UnpackExpression expression) {
    return new UnpackExpression(expression.Token, expression.Right.Accept(this)) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(DestructuredObjectExpression expression) {
    var initializer = expression.Initializer?.Accept(this);
    return new DestructuredObjectExpression(expression.Token, expression.Fields, initializer, expression.IsReadOnly) {
      EndToken = expression.EndToken
    };
  }

  public virtual Expression Visit(DestructuredArrayExpression expression) {
    var initializer = expression.Initializer?.Accept(this);
    return new DestructuredArrayExpression(expression.Token, expression.Indices, initializer, expression.IsReadOnly) {
      EndToken = expression.EndToken
    };
  }
}
