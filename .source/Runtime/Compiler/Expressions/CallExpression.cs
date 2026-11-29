using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Compiler.Expressions;

/// <summary>
/// 调用表达式，负责函数/方法调用的字节码生成：区分实例调用与普通调用，支持 discard 结果、
/// 参数解包（...args）以及尾调用优化。脚本中的函数调用、构造调用都由此节点承载。
/// </summary>
internal class CallExpression : Expression {
  /// <summary>
  /// 被调用的表达式，通常是标识符或字段访问。
  /// </summary>
  public Expression Method { get; private set; }

  /// <summary>
  /// 实参表达式列表，顺序与调用参数顺序一致。
  /// </summary>
  public ReadOnlyCollection<Expression> Arguments { get; private set; }

  /// <summary>
  /// 以被调用表达式的起点作为整体起点。
  /// </summary>
  public override Token StartToken => Method.StartToken;

  /// <summary>
  /// 构造调用节点。
  /// </summary>
  public CallExpression(Token token, Expression method, List<Expression> arguments)
    : base(token) {
    Method = method;
    Arguments = arguments.AsReadOnly();
  }

  /// <summary>
  /// 编译普通调用：先压入被调用者和实参，再选择实例调用或全局调用指令。
  /// </summary>
  /// <remarks>
  /// 当父节点是语句块时请求 VM 丢弃返回值，省去外层 Drop；
  /// 首字母大写的字段/标识符视为类型名，不走实例调用路径。
  /// </remarks>
  /// <returns>结果被使用为 1，否则为 0。</returns>
  public override int Compile(FunctionContext context) {
    var stack = 0;

    // when the result is unused we can tell the call to discard it, instead of pushing it
    // just so the enclosing block can immediately drop it
    var discardResult = Parent is IBlockExpression;

    // 小写开头的字段访问按实例方法处理，让 VM 走专用 InstanceCall 指令
    if (Method is FieldExpression methodField &&
        methodField.Left is not GlobalExpression &&
        !(methodField.Left is FieldExpression instanceField && IgnoreInstanceCall(instanceField.Name)) &&
        !(methodField.Left is IdentifierExpression instanceIdent && IgnoreInstanceCall(instanceIdent.Name))) {
      stack += methodField.Left.Compile(context);
      stack += Arguments.Sum(argument => argument.Compile(context));

      context.Position(Token); // debug info
      stack += context.InstanceCall(context.String(methodField.Name), Arguments.Count, GetUnpackIndices(), discardResult);
    } else {
      stack += Method.Compile(context);
      stack += Arguments.Sum(argument => argument.Compile(context));

      context.Position(Token); // debug info
      stack += context.Call(Arguments.Count, GetUnpackIndices(), discardResult);
    }

    CheckStack(stack, discardResult ? 0 : 1);
    return stack;
  }

  /// <summary>
  /// 按命名约定判断是否为静态/类型名调用：首字母大写者不走实例调用路径。
  /// </summary>
  private static bool IgnoreInstanceCall(string name) {
    return !string.IsNullOrEmpty(name) && char.IsUpper(name[0]);
  }

  /// <summary>
  /// 编译尾调用：只压入实参，由 TailCall 指令复用当前栈帧，避免递归爆栈。
  /// 前置条件：该调用位于函数尾部且由 Statements 层识别为尾调用位置。
  /// </summary>
  public int CompileTailCall(FunctionContext context) {
    var stack = Arguments.Sum(argument => argument.Compile(context));

    context.Position(Token); // debug info
    stack += context.TailCall(Arguments.Count, context.Label, GetUnpackIndices());

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 收集所有解包实参的下标并按降序排列，便于 VM 从后展开参数列表；超过 255 个报错。
  /// </summary>
  private List<ImmediateOperand> GetUnpackIndices() {
    var unpackIndices = Arguments
      .Select((e, i) => new { Expression = e, Index = i })
      .Where(e => e.Expression is UnpackExpression)
      .Select(e => new ImmediateOperand(e.Index))
      .OrderByDescending(i => i.Value)
      .ToList();

    if (unpackIndices.Count < byte.MinValue || unpackIndices.Count > byte.MaxValue)
      throw new MondCompilerException(this, CompilerError.TooManyUnpacks);

    return unpackIndices;
  }

  /// <summary>
  /// 递归简化被调用表达式和所有实参。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    Method = Method.Simplify(context);

    Arguments = Arguments
      .Select(a => a.Simplify(context))
      .ToList()
      .AsReadOnly();

    return this;
  }

  /// <summary>
  /// 设置父节点，并让被调用表达式与所有实参的父节点指向本调用节点。
  /// </summary>
  public override void SetParent(Expression parent) {
    base.SetParent(parent);

    Method.SetParent(this);

    foreach (var arg in Arguments) arg.SetParent(this);
  }

  /// <summary>
  /// 交给 Visitor 按调用节点处理。
  /// </summary>
  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
