namespace Fishwork.Mond.Compiler;

/// <summary>
/// 循环体专用的 FunctionContext：自身不保存指令或跳转栈，而是把 Emit、循环标签和 Root
/// 全部转发给父上下文，使循环中的 break/continue 与外层函数共享同一套上下文状态。
/// </summary>
internal sealed class LoopContext : FunctionContext {
  private readonly FunctionContext _parent;

  /// <summary>
  /// 创建转发上下文；继承父上下文的作用域和函数名，但不创建新的函数指令区。
  /// </summary>
  public LoopContext(FunctionContext parent)
    : base(parent.Compiler, parent.Scope, null, parent.Name) {
    _parent = parent;
  }

  public override FunctionContext Root => _parent.Root;

  public override void PushLoop(LabelOperand continueTarget, LabelOperand breakTarget) {
    _parent.PushLoop(continueTarget, breakTarget);
  }

  public override void PopLoop() {
    _parent.PopLoop();
  }

  public override LabelOperand ContinueLabel() {
    return _parent.ContinueLabel();
  }

  public override LabelOperand BreakLabel() {
    return _parent.BreakLabel();
  }

  public override void Emit(Instruction instruction) {
    _parent.Emit(instruction);
  }
}
