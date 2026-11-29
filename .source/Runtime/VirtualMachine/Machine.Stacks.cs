using System;
using System.Runtime.CompilerServices;

namespace Fishwork.Mond.VirtualMachine;

/// <summary>
/// Machine 的栈管理部分：调用栈、局部变量帧栈与求值栈都以定长数组加游标实现。
/// 调用帧对象复用池中槽位，求值栈记录最高水位以便及时清理残值；这些设计用于避免脚本执行期间产生额外 GC 分配。
/// </summary>
internal partial class Machine {
  private const int CallStackCapacity = 250;
  private const int EvalStackCapacity = 250;

  private readonly ReturnAddress[] _callStack;
  private int _callStackSize;

  private readonly MondValue[][] _localStack;
  private int _localStackSize;

  private readonly MondValue[] _evalStack;
  private int _evalStackSize;
  // 求值栈曾达到的最高位置，用于返回或异常后清理残留引用，避免 MondValue 间接持有对象造成内存滞留。
  private int _evalStackDirtySize;

  /// <summary>
  /// 一次性分配三块定长栈存储，游标初始化为 -1 表示空栈。
  /// </summary>
  public Machine() {
    _callStack = new ReturnAddress[CallStackCapacity];
    _callStackSize = -1;

    _localStack = new MondValue[CallStackCapacity][];
    _localStackSize = -1;

    _evalStack = new MondValue[EvalStackCapacity];
    _evalStackSize = -1;
  }

  /// <summary>
  /// 压入一层调用记录；复用槽位里已有的 ReturnAddress 对象，避免每次函数调用都分配。
  /// </summary>
  /// <returns>可写入本次调用信息的返回地址对象。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private ReturnAddress PushCall() {
    return _callStack[++_callStackSize] ??= new ReturnAddress();
  }

  /// <summary>
  /// 弹出栈顶调用记录；调用方负责稍后清空槽位引用。
  /// </summary>
  /// <returns>被弹出的返回地址对象。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private ReturnAddress PopCall() {
    return _callStack[_callStackSize--];
  }

  /// <summary>
  /// 查看但不弹出当前调用记录，用于读取当前函数的参数与闭包信息。
  /// </summary>
  /// <returns>当前栈顶的返回地址对象。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private ReturnAddress PeekCall() {
    return _callStack[_callStackSize];
  }

  /// <summary>
  /// 压入一个局部变量帧，帧数组通常来自数组池。
  /// </summary>
  /// <param name="value">本次调用的局部变量数组。</param>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private void PushLocal(MondValue[] value) {
    _localStack[++_localStackSize] = value;
  }

  /// <summary>
  /// 弹出局部变量帧，可按情况归还数组池。
  /// </summary>
  /// <param name="returnToPool">普通返回时归还数组；序列挂起需保留帧则传 false。</param>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private void PopLocal(bool returnToPool) {
    var locals = _localStack[_localStackSize--];
    if (returnToPool) _arrayPool.Return(locals);
  }

  /// <summary>
  /// 查看当前局部变量帧而不弹出，用于函数返回后恢复上层执行上下文。
  /// </summary>
  /// <returns>当前栈顶的局部变量数组。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private MondValue[] PeekLocal() {
    return _localStack[_localStackSize];
  }

  /// <summary>
  /// 把一个值压入求值栈，并同步更新脏区最高水位。
  /// 不做越界检查：越界时由 CLR 抛出 IndexOutOfRangeException，主循环统一翻译成脚本层的栈溢出错误。
  /// </summary>
  /// <param name="value">要压入的值。</param>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private void Push(in MondValue value) {
    _evalStack[++_evalStackSize] = value;
    if (_evalStackSize > _evalStackDirtySize) _evalStackDirtySize = _evalStackSize;
  }

  /// <summary>
  /// 以引用方式查看栈顶值，便于指令原地修改操作数。
  /// </summary>
  /// <returns>栈顶元素的引用。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private ref MondValue Peek() {
    return ref _evalStack[_evalStackSize];
  }

  /// <summary>
  /// 以引用方式查看距栈顶 n 个槽位的元素，n 为 0 时等同 Peek()。
  /// </summary>
  /// <param name="n">距离栈顶的槽位数。</param>
  /// <returns>目标元素的引用。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private ref MondValue Peek(int n) {
    return ref _evalStack[_evalStackSize - n];
  }

  /// <summary>
  /// 弹出栈顶值并返回只读引用；槽位内容不会被立即清空，由 ClearDirty 统一回收引用。
  /// </summary>
  /// <returns>被弹出元素的只读引用。</returns>
  [MethodImpl(MethodImplOptions.AggressiveInlining)]
  private ref readonly MondValue Pop() {
    return ref _evalStack[_evalStackSize--];
  }

  /// <summary>
  /// 清空当前栈顶以上的脏区槽位，解除对已弹出值的引用，降低托管对象的存活时间。
  /// </summary>
  private void ClearDirty() {
    for (var i = _evalStackSize + 1; i <= _evalStackDirtySize; i++) _evalStack[i] = default;
  }
}
