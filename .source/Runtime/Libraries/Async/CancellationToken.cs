using System.Threading;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Async;

/// <summary>
/// Signals to running tasks that they should stop.
/// 中文概述：把 .NET CancellationToken 包装成脚本对象，供异步任务查询取消状态、注册回调或主动抛出取消异常。
/// </summary>
[MondClass("CancellationToken")]
internal partial class CancellationTokenClass {
  /// <summary>
  /// 被包装的 .NET 取消令牌，供异步 API 内部传递。
  /// </summary>
  internal CancellationToken CancellationToken { get; }

  /// <summary>
  /// 把 CancellationTokenSource 发放的令牌包装为脚本对象。
  /// </summary>
  /// <param name="cancellationToken">源令牌。</param>
  internal CancellationTokenClass(CancellationToken cancellationToken) {
    CancellationToken = cancellationToken;
  }

  /// <summary>
  /// Creates a token that is either already cancelled or can never be cancelled.
  /// 中文说明：脚本可据此创建哨兵令牌，true 表示已取消，false 表示永远无法取消。
  /// </summary>
  /// <param name="canceled">令牌的初始取消状态。</param>
  [MondConstructor]
  public CancellationTokenClass(bool canceled) {
    CancellationToken = new CancellationToken(canceled);
  }

  /// <summary>
  /// Returns true once cancellation has been requested.
  /// 中文说明：脚本可用它在协程循环中主动检查取消状态。
  /// </summary>
  /// <returns>取消是否已被请求。</returns>
  [MondFunction]
  public bool IsCancellationRequested() {
    return CancellationToken.IsCancellationRequested;
  }

  /// <summary>
  /// Calls the given function when cancellation is requested.
  /// 中文说明：回调会在发出取消请求的线程上执行，需避免在其中做耗时操作。
  /// </summary>
  /// <param name="state">用于回调脚本函数的状态。</param>
  /// <param name="function">取消时调用的无参脚本函数。</param>
  [MondFunction]
  public void Register(MondState state, MondValue function) {
    if (function.Type != MondValueType.Function)
      throw new MondRuntimeException("register: first argument must be a function");

    // 取消时仍通过原脚本状态调用函数，保持脚本对象生命周期一致。
    CancellationToken.Register(() => state.Call(function));
  }

  /// <summary>
  /// Throws an error when cancellation has been requested, otherwise does nothing.
  /// 中文说明：适合在长循环的检查点调用，以中断可取消的脚本流程。
  /// </summary>
  [MondFunction]
  public void ThrowIfCancellationRequested() {
    CancellationToken.ThrowIfCancellationRequested();
  }
}
