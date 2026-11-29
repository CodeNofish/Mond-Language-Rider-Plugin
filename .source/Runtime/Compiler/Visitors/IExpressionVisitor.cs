using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Expressions.Statements;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 表达式树访问者协议：为每种 AST 节点提供一个 Visit 重载。
/// 协变返回类型 T 让访问者既能做只读分析（如返回 bool/object），也能返回改写后的新表达式。
/// </summary>
internal interface IExpressionVisitor<out T> {
  // 语句类节点
  T Visit(BreakExpression expression);
  T Visit(ContinueExpression expression);
  T Visit(DebuggerExpression expression);
  T Visit(DeclareGlobalsExpression expression);
  T Visit(DoWhileExpression expression);
  T Visit(ForeachExpression expression);
  T Visit(ForExpression expression);
  T Visit(FunctionExpression expression);
  T Visit(IfExpression expression);
  T Visit(ReturnExpression expression);
  T Visit(SequenceExpression expression);
  T Visit(SwitchExpression expression);
  T Visit(SwitchValueExpression expression);
  T Visit(VarExpression expression);
  T Visit(WhileExpression expression);
  T Visit(YieldExpression expression);

  // 表达式类节点
  T Visit(ArrayExpression expression);
  T Visit(BinaryOperatorExpression expression);
  T Visit(BlockExpression expression);
  T Visit(BoolExpression expression);
  T Visit(CallExpression expression);
  T Visit(EmptyExpression expression);
  T Visit(FieldExpression expression);
  T Visit(GlobalExpression expression);
  T Visit(IdentifierExpression expression);
  T Visit(IndexerExpression expression);
  T Visit(NullExpression expression);
  T Visit(NumberExpression expression);
  T Visit(ObjectExpression expression);
  T Visit(PipelineExpression expression);
  T Visit(PostfixOperatorExpression expression);
  T Visit(PrefixOperatorExpression expression);
  T Visit(ScopeExpression expression);
  T Visit(SliceExpression expression);
  T Visit(StringExpression expression);
  T Visit(TernaryExpression expression);
  T Visit(UndefinedExpression expression);
  T Visit(UnpackExpression expression);
  T Visit(DestructuredObjectExpression expression);
  T Visit(DestructuredArrayExpression expression);
  T Visit(ExportExpression expression);
  T Visit(ImportExpression expression);
  T Visit(ExportAllExpression expression);
}
