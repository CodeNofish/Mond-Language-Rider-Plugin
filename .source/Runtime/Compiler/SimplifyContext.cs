using System;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// 表达式化简阶段的作用域上下文：为 Simplify 遍历分配 Scope、定义标识符，
/// 并标记跨帧引用为“被捕获”，供后续指令生成阶段选择 upvalue 寻址。
/// </summary>
internal class SimplifyContext {
  /// <summary>
  /// 所属编译器，共享 ScopeId/ScopeDepth 计数器与选项。
  /// </summary>
  public ExpressionCompiler Compiler { get; }

  /// <summary>
  /// 当前化简作用域，标识符定义和查找都基于它。
  /// </summary>
  public Scope Scope { get; protected set; }

  private int FrameDepth => Scope?.FrameDepth ?? -1;
  private int LexicalDepth => Scope?.LexicalDepth ?? -1;

  /// <summary>
  /// 根作用域且选项开启时为真，化简器据此把声明改写为全局定义。
  /// </summary>
  public bool MakeDeclarationsGlobal => FrameDepth == 0 && LexicalDepth == 0 && Compiler.Options.MakeRootDeclarationsGlobal;

  /// <summary>
  /// 从上一次化简保留的作用域继续工作；顶层编译时传入 null。
  /// </summary>
  public SimplifyContext(ExpressionCompiler compiler, Scope prevScope) {
    Compiler = compiler;
    Scope = prevScope;
  }

  /// <summary>
  /// 进入普通词法作用域，帧深度保持不变。
  /// </summary>
  public Scope PushScope() {
    return PushScopeImpl(0);
  }

  /// <summary>
  /// 进入函数体作用域，帧深度加一以区分局部变量与外层捕获变量。
  /// </summary>
  public Scope PushFunctionScope() {
    return PushScopeImpl(1);
  }

  /// <summary>
  /// 分配唯一 ScopeId 并压入新作用域；词法深度始终递增，帧深度由调用方指定增量。
  /// </summary>
  private Scope PushScopeImpl(int frameDepthOffset) {
    Compiler.ScopeDepth++;

    var scopeId = Compiler.ScopeId++;
    Scope = new Scope(scopeId, Math.Max(FrameDepth + frameDepthOffset, 0), LexicalDepth + 1, Scope);
    return Scope;
  }

  /// <summary>
  /// 退出当前作用域并触发其退出回调，随后恢复上层作用域与深度计数。
  /// </summary>
  public void PopScope() {
    Scope.PopAction?.Invoke();

    Scope = Scope.Previous;
    Compiler.ScopeDepth--;
  }

  public bool DefineIdentifier(string name, bool isReadOnly = false) {
    return Scope.Define(name, isReadOnly);
  }

  public bool DefineGlobal(string name) {
    return Scope.DefineGlobal(name);
  }

  public IdentifierOperand DefineInternal(string name, bool canHaveMultiple = false) {
    return Scope.DefineInternal(name, canHaveMultiple);
  }

  public IdentifierOperand Identifier(string name) {
    return Scope.Get(name);
  }

  /// <summary>
  /// 记录一次标识符引用：跨栈帧引用会标记为捕获，使函数退出后闭包仍能访问该变量。
  /// DEBUG 构建下还会校验该标识符确实位于当前作用域链中。
  /// </summary>
  public void ReferenceIdentifier(IdentifierOperand ident) {
#if DEBUG
    // sanity check that the ident's scope is actually within the scope chain
    var found = false;
    var scope = Scope;
    while (scope != null) {
      if (ident.Scope == scope) {
        found = true;
        break;
      }

      scope = scope.Previous;
    }

    if (!found) throw new InvalidOperationException("Referencing an identifier from an inaccessible scope!");
#endif

    if (ident.IsGlobal) return;

    if (ident.Scope.FrameDepth == Scope.FrameDepth)
      // within the same frame so we don't need to track it as captured by a closure
      return;

    ident.IsCaptured = true;
  }
}
