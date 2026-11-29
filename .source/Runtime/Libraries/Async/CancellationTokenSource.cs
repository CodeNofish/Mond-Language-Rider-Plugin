using System;
using System.Threading;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Async;

/// <summary>
/// Hands out cancellation tokens and decides when they are cancelled.
/// 中文概述：取消令牌源的脚本封装，负责发放令牌并支持立即取消或延时自动取消。
/// </summary>
[MondClass("CancellationTokenSource")]
internal partial class CancellationTokenSourceClass {
  private readonly CancellationTokenSource _cts;

  /// <summary>
  /// Creates a source, cancelling itself after the given number of seconds when one is given.
  /// 中文说明：无参版本创建不会自动取消的令牌源，需显式调用 Cancel 或 CancelAfter。
  /// </summary>
  [MondConstructor]
  public CancellationTokenSourceClass() {
    _cts = new CancellationTokenSource();
  }

  /// <summary>
  /// Creates a source, cancelling itself after the given number of seconds when one is given.
  /// 中文说明：创建定时取消的令牌源，适合脚本中的超时控制。
  /// </summary>
  /// <param name="seconds">自动取消前的秒数。</param>
  [MondConstructor]
  public CancellationTokenSourceClass(double seconds) {
    _cts = new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
  }

  /// <summary>
  /// Returns true once cancellation has been requested.
  /// 中文说明：手动取消和定时取消都会令该值变为 true。
  /// </summary>
  /// <returns>是否已请求取消。</returns>
  [MondFunction]
  public bool IsCancellationRequested() {
    return _cts.IsCancellationRequested;
  }

  /// <summary>
  /// Returns the token that this source cancels.
  /// 中文说明：每次调用返回新的脚本包装对象，但内部共享同一个令牌。
  /// </summary>
  /// <returns>由该令牌源发放的取消令牌对象。</returns>
  [MondFunction]
  public CancellationTokenClass GetToken() {
    return new CancellationTokenClass(_cts.Token);
  }

  /// <summary>
  /// Requests cancellation immediately.
  /// 中文说明：同步触发已注册回调，调用前需确认回调不会重入脚本关键流程。
  /// </summary>
  [MondFunction]
  public void Cancel() {
    _cts.Cancel();
  }

  /// <summary>
  /// Requests cancellation after the given number of seconds.
  /// 中文说明：通过计时器延时取消，适合为异步脚本操作设置超时。
  /// </summary>
  /// <param name="seconds">延时秒数。</param>
  [MondFunction]
  public void CancelAfter(double seconds) {
    _cts.CancelAfter(TimeSpan.FromSeconds(seconds));
  }
}
