using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace Fishwork.Mond.Debugger;

/// <summary>
/// 调试器基类：维护已注册程序与断点表，并在虚拟机检查断点时决定是否暂停。
/// 派生类实现具体的断点命中处理（如协议通信或编辑器 UI），所有共享状态都通过 SyncRoot 保护。
/// </summary>
public abstract class MondDebugger {
  // 断点表与程序表由虚拟机线程和调试器客户端线程共同访问，必须加锁
  protected readonly object SyncRoot = new();
  protected readonly List<MondProgram> Programs;
  protected readonly Dictionary<MondProgram, List<int>> ProgramBreakpoints;

  private bool _attached;

  protected MondDebugger() {
    Programs = new List<MondProgram>();
    ProgramBreakpoints = new Dictionary<MondProgram, List<int>>();

    _attached = false;
  }

  /// <summary>
  /// Set to true when the VM should break on the next statement.
  /// </summary>
  protected bool IsBreakRequested { get; set; }

  /// <summary>
  /// Called when the debugger is attached to a state.
  /// </summary>
  protected virtual void OnAttached() { }

  /// <summary>
  /// Called when the debugger is detached from a state.
  /// </summary>
  protected virtual void OnDetached() { }

  /// <summary>
  /// 在首次发现一个新程序时调用，便于派生类把它登记到客户端或建立路径索引。
  /// </summary>
  /// <param name="program">首次被断点检查器发现的程序。</param>
  protected virtual void OnProgramAdded(MondProgram program) { }

  /// <summary>
  /// Called when the VM breaks. This should block until an action should be taken.
  /// </summary>
  /// <returns>The action the VM should continue with.</returns>
  protected abstract MondDebugAction OnBreak(MondDebugContext context, int address /* TODO */);

  /// <summary>
  /// Adds a breakpoint to the given program.
  /// </summary>
  protected void AddBreakpoint(MondProgram program, int address) {
    lock (SyncRoot) {
      if (!ProgramBreakpoints.TryGetValue(program, out var breakpoints)) {
        breakpoints = new List<int>();
        ProgramBreakpoints.Add(program, breakpoints);
        Programs.Add(program);
      }

      // 断点统一对齐到语句首地址，否则虚拟机永远不会检查到这个地址
      // snap breakpoints to the statement's address if it isn't already
      // the VM will only check checkpoint instructions which align with statement addresses
      var statement = program.DebugInfo?.FindStatement(address);
      if (statement != null)
        address = statement.Value.Address;

      if (breakpoints.Contains(address))
        return;

      breakpoints.Add(address);
    }
  }

  /// <summary>
  /// Removes a breakpoint from the given program.
  /// </summary>
  protected void RemoveBreakpoint(MondProgram program, int address) {
    lock (SyncRoot) {
      if (!ProgramBreakpoints.TryGetValue(program, out var breakpoints))
        return;

      breakpoints.Remove(address);
    }
  }

  /// <summary>
  /// Removes all breakpoints from the given program.
  /// </summary>
  protected void ClearBreakpoints(MondProgram program) {
    lock (SyncRoot) {
      if (ProgramBreakpoints.TryGetValue(program, out var breakpoints))
        breakpoints.Clear();
    }
  }

  // -------------------------------

  /// <summary>
  /// 虚拟机入口：把断点命中交由派生类处理，返回值决定虚拟机如何恢复执行。
  /// </summary>
  /// <param name="context">断点处的执行上下文。</param>
  /// <param name="address">命中的字节码地址。</param>
  /// <returns>虚拟机接下来应采用的调试动作。</returns>
  internal MondDebugAction Break(MondDebugContext context, int address /* TODO */) {
    return OnBreak(context, address);
  }

  /// <summary>
  /// 由虚拟机在每个检查点调用，判断是否应在当前地址暂停；同时负责首次发现程序时的注册。
  /// </summary>
  /// <param name="program">正在执行并被检查的程序。</param>
  /// <param name="address">当前检查点的字节码地址。</param>
  /// <returns>true 表示需要暂停；请求的一次性中断会被消费掉。</returns>
  protected internal virtual bool ShouldBreak(MondProgram program, int address) {
    lock (SyncRoot) {
      // 必须先注册程序再判断中断条件，否则 --wait 等场景下的暂停请求会让程序对客户端不可见
      // register the program before anything else can return - otherwise a break requested
      // before the program ever hit a breakpoint (eg. --wait) would leave it unknown to the
      // debugger, so clients could not resolve it by path to set breakpoints in it
      var breakpointsFound = ProgramBreakpoints.TryGetValue(program, out var breakpoints);
      if (!breakpointsFound) {
        ProgramBreakpoints.Add(program, new List<int>());
        Programs.Add(program);
        OnProgramAdded(program);
      }

      if (IsBreakRequested) {
        IsBreakRequested = false;
        return true;
      }

      return breakpointsFound && breakpoints.Contains(address);
    }
  }

  /// <summary>
  /// 尝试把调试器附加到运行状态；重复附加会返回 false，附加成功后通知派生类。
  /// </summary>
  /// <returns>本次调用是否完成了附加。</returns>
  internal bool TryAttach() {
    lock (SyncRoot) {
      if (_attached)
        return false;

      _attached = true;
    }

    OnAttached();
    return true;
  }

  /// <summary>
  /// 断开调试器并清空断点表；仅当之前确实处于附加状态时才触发 OnDetached。
  /// </summary>
  internal void Detach() {
    bool detached;

    lock (SyncRoot) {
      detached = _attached;
      _attached = false;

      ProgramBreakpoints.Clear();
    }

    if (detached)
      OnDetached();
  }
}
