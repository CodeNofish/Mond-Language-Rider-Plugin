using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Async;

/// <summary>
/// Runs asynchronous functions and drives the task scheduler.
/// 中文概述：脚本侧 Async 模块的宿主实现，负责启动异步迭代器、统计活跃任务数量，
/// 并通过 Run/RunToCompletion 在主线程上推进调度器和转发未处理异常。
/// </summary>
[MondModule("Async")]
internal partial class AsyncClass {
  private readonly MondTaskScheduler _scheduler;
  private readonly TaskFactory _factory;
  // 活跃任务计数，Run 借此判断调度循环是否还有工作。
  private int _activeTasks;

  // 后台任务的异常先入队，避免跨线程直接抛出打断脚本宿主。
  private readonly Queue<Exception> _exceptions;

  /// <summary>
  /// 创建独立的调度器与任务工厂，初始时没有活动任务与待处理异常。
  /// </summary>
  private AsyncClass() {
    _scheduler = new MondTaskScheduler();
    _factory = new TaskFactory(_scheduler);
    _activeTasks = 0;

    _exceptions = new Queue<Exception>();
  }

  /// <summary>
  /// Begins running an asynchronous function and returns a task for its completion.
  /// 中文概述：取得脚本对象的迭代器后在 Mond 调度器上启动它，返回可被 await 的任务对象。
  /// 任务内部异常会在 Run 中统一抛出，避免跨线程破坏脚本调用栈。
  /// </summary>
  /// <param name="state">运行异步函数的脚本状态。</param>
  /// <param name="value">异步函数或实现了 getEnumerator 的任务对象。</param>
  /// <returns>表示异步函数完成的任务对象。</returns>
  [MondFunction]
  public MondValue Start(MondState state, MondValue value) {
    // 传入函数时先调用一次，得到可迭代的异步对象。
    if (value.Type == MondValueType.Function)
      value = state.Call(value);

    var getEnumerator = value["getEnumerator"];

    if (getEnumerator.Type != MondValueType.Function)
      throw new MondRuntimeException("Task objects must define getEnumerator");

    var enumerator = state.Call(getEnumerator);

    var task = _factory.StartNew(async () => {
      try {
        await AsyncUtil.RunMondTask(state, enumerator);
      } catch (Exception e) {
        // 后台任务异常入队，交给同步侧的 Run 统一抛出。
        lock (_exceptions) {
          _exceptions.Enqueue(e);
        }
      } finally {
        // 无论成功失败都要递减计数，否则 Run 会误判仍有活跃任务。
        Interlocked.Decrement(ref _activeTasks);
      }
    });

    Interlocked.Increment(ref _activeTasks);

    // return a task that completes when the started task completes
    // 外层任务等待内层 async 委托真正结束，再向脚本报告完成。
    var waitTask = async () => { await await task; };

    return AsyncUtil.ToObject(waitTask());
  }

  /// <summary>
  /// Runs pending work once and returns whether any tasks are still outstanding.
  /// 中文概述：主线程泵，每次先抛出一个后台任务异常，再执行一批调度任务。
  /// 返回 true 表示还有任务或未处理异常，调用方应继续调用 Run。
  /// </summary>
  /// <returns>是否仍有未完成的工作。</returns>
  [MondFunction]
  public bool Run() {
    // 在异步函数内调用会破坏单线程调度顺序，直接拒绝。
    if (SynchronizationContext.Current is MondSynchronizationContext)
      throw new MondRuntimeException("Async.run: cannot be called in an async function");

    Exception ex = null;

    lock (_exceptions) {
      // 每次只抛出一个异常，其余留给后续 Run 处理。
      if (_exceptions.Count > 0)
        ex = _exceptions.Dequeue();
    }

    if (ex != null) {
      var sb = new StringBuilder();
      sb.AppendLine("Unhandled error in task:");
      sb.Append(ex.Message);

      throw new MondRuntimeException(sb.ToString(), ex);
    }

    // 推进调度器：执行一批 Task 与 await 续延。
    _scheduler.Run();

    lock (_exceptions) {
      // 活跃任务或新入队异常都表示尚未结束。
      return _activeTasks > 0 || _exceptions.Count > 0;
    }
  }

  /// <summary>
  /// Blocks until every started task has finished.
  /// 中文概述：反复调用 Run 直到没有未完成工作；会阻塞调用线程，适合脚本生命周期边界使用。
  /// </summary>
  [MondFunction]
  public void RunToCompletion() {
    var waitTask = Task.Run(async () => {
      // Run 返回 true 表示还有工作，让出时间片避免忙等占满 CPU。
      while (Run()) await Task.Delay(1);
    });

    waitTask.Wait();
  }
}
