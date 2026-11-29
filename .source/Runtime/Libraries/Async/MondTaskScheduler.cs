using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Fishwork.Mond.Libraries.Async;

/// <summary>
/// 单线程协作式任务调度器：把排队的 Task 与同步上下文回调留在调用线程上执行。
/// 与 MondSynchronizationContext 配合，使脚本的 await 续延回到同一调度循环，避免依赖 Unity 的线程模型。
/// </summary>
internal class MondTaskScheduler : TaskScheduler {
  private readonly MondSynchronizationContext _syncContext;
  // 两个队列都是并发安全的，任务与续延回调可分批处理。
  private ConcurrentQueue<Task> _tasks;
  private ConcurrentQueue<Tuple<SendOrPostCallback, object>> _callbacks;

  /// <summary>
  /// 创建调度器及其默认同步上下文，初始队列为空。
  /// </summary>
  public MondTaskScheduler() {
    _syncContext = new MondSynchronizationContext(this);
    _tasks = new ConcurrentQueue<Task>();
    _callbacks = new ConcurrentQueue<Tuple<SendOrPostCallback, object>>();
  }

  /// <summary>
  /// 在调用线程上执行一批任务与续延回调，完成后恢复原有 SynchronizationContext。
  /// </summary>
  /// <remarks>本轮处理数量在进入时固定，执行期间新入队的工作留到下一次 Run。</remarks>
  public void Run() {
    var originalSyncContext = SynchronizationContext.Current;
    // 临时安装 Mond 上下文，使 await 的续延回到当前调度器。
    SynchronizationContext.SetSynchronizationContext(_syncContext);

    try {
      // 固定本轮处理数量，避免新任务导致单次 Run 无限执行。
      var count = _tasks.Count + _callbacks.Count;

      if (count == 0)
        return;

      while (count-- > 0) {
        // 先处理 Post 进来的续延回调，再执行一个排队的 Task。
        if (_callbacks.TryDequeue(out var callback))
          callback.Item1(callback.Item2);

        if (!_tasks.TryDequeue(out var task))
          break;

        TryExecuteTask(task);
      }
    } finally {
      // 无论任务是否抛错，都必须还原调用方原来的同步上下文。
      SynchronizationContext.SetSynchronizationContext(originalSyncContext);
    }
  }

  /// <summary>
  /// 把同步上下文投递的续延回调放入队列，等待下一轮 Run 执行。
  /// </summary>
  /// <param name="d">要执行的回调。</param>
  /// <param name="state">回调状态参数。</param>
  internal void PostCallback(SendOrPostCallback d, object state) {
    _callbacks.Enqueue(Tuple.Create(d, state));
  }

  /// <summary>
  /// 返回当前排队的任务快照，供调试器枚举。
  /// </summary>
  protected override IEnumerable<Task> GetScheduledTasks() {
    return _tasks;
  }

  /// <summary>
  /// 把新任务追加到队列尾部；实际执行时机由 Run 控制。
  /// </summary>
  protected override void QueueTask(Task task) {
    _tasks.Enqueue(task);
  }

  /// <summary>
  /// 不支持从队列中移除任务，因此始终返回 false。
  /// </summary>
  protected override bool TryDequeue(Task task) {
    return false;
  }

  /// <summary>
  /// 尝试在当前线程直接执行任务，用于 StartNew().Wait() 等可能死锁的场景。
  /// </summary>
  /// <remarks>并发队列无法可靠移除指定任务，已排队任务不在此处内联执行。</remarks>
  protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) {
    if (taskWasPreviouslyQueued && !TryDequeue(task))
      return false;

    return TryExecuteTask(task);
  }
}

/// <summary>
/// 与 MondTaskScheduler 配套的同步上下文：把 await 续延通过 Post 放回调度队列，
/// 让异步脚本在单线程上顺序恢复；同步 Send 会导致上下文切换问题，因此不支持。
/// </summary>
internal class MondSynchronizationContext : SynchronizationContext {
  private readonly MondTaskScheduler _scheduler;

  /// <summary>
  /// 创建绑定到指定调度器的同步上下文。
  /// </summary>
  /// <param name="scheduler">负责执行续延回调的调度器。</param>
  public MondSynchronizationContext(MondTaskScheduler scheduler) {
    _scheduler = scheduler;
  }

  /// <summary>
  /// 创建共享同一调度器的副本，保证 Copy 后 await 仍回到原调度循环。
  /// </summary>
  public override SynchronizationContext CreateCopy() {
    return new MondSynchronizationContext(_scheduler);
  }

  /// <summary>
  /// 把异步续延投递到调度器队列，下一轮 Run 中执行。
  /// </summary>
  /// <param name="d">要执行的续延回调。</param>
  /// <param name="state">回调状态参数。</param>
  public override void Post(SendOrPostCallback d, object state) {
    _scheduler.PostCallback(d, state);
  }

  /// <summary>
  /// 不支持同步发送，避免等待其他线程执行回调时造成死锁。
  /// </summary>
  public override void Send(SendOrPostCallback d, object state) {
    throw new NotSupportedException("MondSynchronizationContext.Send");
  }
}
