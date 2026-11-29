using System.Collections.Generic;
using System.Linq;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler.Parselets.Statements;

/// <summary>
/// 解析装饰器语法：把一个或多个装饰器表达式包裹到随后的变量、函数或序列声明上。
/// 装饰器在语义上等价于对声明值依次调用可调用表达式，并可将结果声明为导出项。
/// </summary>
internal class DecoratorParselet : IStatementParselet {
  /// <summary>
  /// 解析装饰器列表及其修饰的声明，必要时再包装为导出节点。
  /// </summary>
  /// <param name="parser">当前解析器。</param>
  /// <param name="token">首个装饰器 token，用于记录节点位置。</param>
  /// <param name="trailingSemicolon">输出参数，由被修饰的声明形式决定。</param>
  /// <returns>装饰后的变量声明或导出节点。</returns>
  public Expression Parse(Parser parser, Token token, out bool trailingSemicolon) {
    trailingSemicolon = false;
    // 首个装饰器必定存在，随后收集连续的 @ 装饰器
    var exprs = new List<Expression> {
      parser.ParseExpression()
    };

    while (parser.MatchAndTake(TokenType.Decorator))
      exprs.Add(parser.ParseExpression());

    // export 可出现在装饰器之后，需要把整个装饰结果包装为导出节点
    var isExport = parser.MatchAndTake(TokenType.Export, out var exportToken);

    var stmt = parser.ParseStatement();

    Expression result;
    // 变量声明：装饰器作用于单个变量的初始化表达式
    if (stmt is VarExpression varExpr) {
      if (varExpr.Declarations.Count != 1)
        throw new MondCompilerException(stmt, CompilerError.DecoratorCantApplyMultiple);

      var decl = varExpr.Declarations[0];
      var decorator = WrapDecorators(decl.Initializer, exprs);
      var decls = new List<VarExpression.Declaration> {
        new(decl.Name, decorator)
      };

      if (isExport && !varExpr.IsReadOnly) throw new MondCompilerException(stmt, CompilerError.ExportMustBeFollowedByKeywords);

      result = new VarExpression(token, decls, varExpr.IsReadOnly);
    } else {
      if (stmt is not FunctionExpression && stmt is not SequenceExpression)
        throw new MondCompilerException(stmt, CompilerError.DecoratorOnlyOnDeclarations);

      // 函数/序列：装饰结果绑定为只读变量，沿用原声明名
      var name = GetName(stmt);
      var decorator = WrapDecorators(stmt, exprs);
      var decls = new List<VarExpression.Declaration> {
        new(name, decorator)
      };

      result = new VarExpression(token, decls, true);
    }

    // 导出节点需要正确的结束位置，便于错误定位
    if (isExport) {
      result.EndToken = parser.Previous;
      return new ExportExpression(exportToken, result);
    }

    return result;
  }

  /// <summary>
  /// 将装饰器列表依次包裹到目标声明上：列表靠前的装饰器先应用，最后一个位于最外层。
  /// 函数声明会先转成匿名形式，以便作为值传给装饰器调用。
  /// </summary>
  /// <param name="stmt">被装饰的声明表达式。</param>
  /// <param name="decorators">装饰器表达式列表，可为空。</param>
  /// <returns>包装后的表达式；无装饰器时原样返回。</returns>
  public static Expression WrapDecorators(Expression stmt, List<Expression> decorators) {
    if (decorators == null || decorators.Count == 0) return stmt;

    if (stmt is FunctionExpression) stmt = MakeAnonymous(stmt);

    var decorator = MakeCallable(decorators.First(), stmt);
    foreach (var expr in decorators.Skip(1)) decorator = MakeCallable(expr, decorator);
    return decorator;
  }

  /// <summary>
  /// 去掉函数或序列的声明名，生成可作为参数传递的匿名节点。
  /// </summary>
  /// <param name="stmt">具名函数/序列节点。</param>
  /// <returns>匿名节点；其他类型返回 null。</returns>
  private static Expression MakeAnonymous(Expression stmt) {
    switch (stmt) {
    case SequenceExpression seq:
      return new SequenceExpression(seq.Token, null, seq.Arguments.ToList(), seq.OtherArguments, seq.Block, seq.Name);

    case FunctionExpression func:
      return new FunctionExpression(func.Token, null, func.Arguments.ToList(), func.OtherArguments, func.Block, func.Name);

    default: return null;
    }
  }

  /// <summary>
  /// 提取函数或序列声明的名字，供装饰结果绑定使用。
  /// </summary>
  /// <param name="stmt">声明节点。</param>
  /// <returns>声明名；其他类型返回 null。</returns>
  private static string GetName(Expression stmt) {
    switch (stmt) {
    case SequenceExpression seq: return seq.Name;
    case FunctionExpression func: return func.Name;
    default: return null;
    }
  }

  /// <summary>
  /// 将装饰器表达式转换为以被装饰对象为首个实参的调用节点。
  /// 调用形式的装饰器保留自身实参，其余形式要求表达式本身可调用（标识符或字段）。
  /// </summary>
  /// <param name="expr">装饰器表达式。</param>
  /// <param name="stmt">被装饰的表达式，作为调用的第一个实参。</param>
  /// <returns>调用表达式节点；不可调用时抛出编译错误。</returns>
  private static Expression MakeCallable(Expression expr, Expression stmt) {
    var args = new List<Expression> { stmt };

    switch (expr) {
    // 调用形式：被装饰对象插在原有实参之前
    case CallExpression call:
      return new CallExpression(call.Token, call.Method, args.Concat(call.Arguments).ToList());

    case FieldExpression _:
    case IdentifierExpression _:
      return new CallExpression(expr.Token, expr, args);

    default:
      throw new MondCompilerException(expr, CompilerError.DecoratorMustBeCallable);
    }
  }
}
