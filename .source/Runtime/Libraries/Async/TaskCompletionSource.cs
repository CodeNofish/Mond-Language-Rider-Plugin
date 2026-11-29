using System.Threading.Tasks;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Async;

/// <summary>
/// Produces a task whose result is supplied by hand, for bridging callback based code.
/// 中文概述：供脚本手动兑现的任务源，常用于把 C# 回调式 API 或游戏事件桥接成可 await 的 Mond 任务。
/// </summary>
[MondClass("TaskCompletionSource")]
internal partial class TaskCompletionSourceClass {
  // 任务由脚本显式兑现，未设置结果前所有 await 方都会挂起。
  private readonly TaskCompletionSource<MondValue> _tcs;

  /// <summary>
  /// Creates a source whose task has not completed yet.
  /// 中文说明：新建的任务处于 Pending 状态，需调用 SetResult/SetException/SetCanceled 才会完成。
  /// </summary>
  [MondConstructor]
  public TaskCompletionSourceClass() {
    _tcs = new TaskCompletionSource<MondValue>();
  }

  /// <summary>
  /// Returns the task controlled by this source.
  /// 中文说明：可多次调用，返回的都是同一个底层任务的不同 Mond 包装对象。
  /// </summary>
  /// <returns>可被脚本 await 的任务对象。</returns>
  [MondFunction]
  public MondValue GetTask() {
    return AsyncUtil.ToObject(_tcs.Task);
  }

  /// <summary>
  /// Completes the task as cancelled.
  /// 中文说明：等待方会收到取消异常，适用于中止中的游戏流程。
  /// </summary>
  [MondFunction]
  public void SetCanceled() {
    _tcs.SetCanceled();
  }

  /// <summary>
  /// Completes the task with an error carrying the given message.
  /// 中文说明：消息会被包装为 MondRuntimeException，等待方在 await 处收到该脚本错误。
  /// </summary>
  /// <param name="message">脚本可见的错误信息。</param>
  [MondFunction]
  public void SetException(string message) {
    _tcs.SetException(new MondRuntimeException(message));
  }

  /// <summary>
  /// Completes the task with the given result.
  /// 中文说明：只能兑现一次，重复调用会抛出异常。
  /// </summary>
  /// <param name="result">传给所有等待方的脚本值。</param>
  [MondFunction]
  public void SetResult(MondValue result) {
    _tcs.SetResult(result);
  }
}
