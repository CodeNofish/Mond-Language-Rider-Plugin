using System;
using System.Threading.Tasks;
using Fishwork.Mond.Binding;

namespace Fishwork.Mond.Libraries.Async;

/// <summary>
/// Creates and combines tasks for use with await.
/// 中文概述：Task 模块的脚本实现，提供延时以及任务的全部完成/任一完成组合。
/// 所有函数都只能在异步函数中调用，返回值是可供 await 的 Mond 任务对象。
/// </summary>
[MondModule("Task")]
internal static partial class TaskModule {
  /// <summary>
  /// Returns a task that completes after the given number of seconds.
  /// 中文概述：返回一个延时任务，可在异步函数中 await；取消令牌可提前中止等待。
  /// </summary>
  /// <param name="seconds">等待秒数，负数表示无限等待。</param>
  /// <param name="cancellationToken">可选的 CancellationToken 对象，省略则不可取消。</param>
  /// <returns>包装后的 Mond 任务对象。</returns>
  [MondFunction]
  public static MondValue Delay(double seconds, MondValue? cancellationToken = null) {
    AsyncUtil.EnsureAsync();

    var ct = AsyncUtil.AsCancellationToken(cancellationToken ?? MondValue.Undefined);

    // 传入非令牌对象时明确报错，避免把普通值误当成可取消参数。
    if (!ct.HasValue)
      throw new MondRuntimeException("Task.delay: second argument must be a CancellationToken");

    // -1 毫秒让 .NET Task.Delay 永久等待，适合配合取消令牌使用。
    var timeSpan = seconds >= 0 ? TimeSpan.FromSeconds(seconds) : TimeSpan.FromMilliseconds(-1);

    return AsyncUtil.ToObject(Task.Delay(timeSpan, ct.Value));
  }

  /// <summary>
  /// Returns a task that completes once every given task has, with all of their results.
  /// 中文概述：等待所有输入任务完成，并把各任务结果按输入顺序收集为 Mond 数组。
  /// 支持传入多个任务或单个任务数组（脚本侧的可变参数形式）。
  /// </summary>
  /// <param name="state">用于驱动非 Task 脚本对象的状态。</param>
  /// <param name="tasks">待等待的任务列表。</param>
  /// <returns>结果为 Mond 数组的组合任务。</returns>
  [MondFunction]
  public static MondValue WhenAll(MondState state, params Span<MondValue> tasks) {
    AsyncUtil.EnsureAsync();

    var taskArray = AsyncUtil.ToTaskArray(state, tasks);

    // 用延续把 Task<MondValue>[] 转成脚本数组，避免暴露 C# 数组类型。
    var task = Task.WhenAll(taskArray).ContinueWith(t => {
      var array = MondValue.Array();
      array.ArrayValue.AddRange(t.Result);
      return array;
    });

    return AsyncUtil.ToObject(task);
  }

  /// <summary>
  /// Returns a task that completes as soon as any given task does, with that task.
  /// 中文概述：任一输入任务完成即返回，结果为最先完成的原始 Mond 任务对象（而非其结果），
  /// 脚本可随后自行 await 它来获取具体值。
  /// </summary>
  /// <param name="state">用于驱动非 Task 脚本对象的状态。</param>
  /// <param name="tasks">待竞争的任务列表。</param>
  /// <returns>结果为最先完成任务的组合任务。</returns>
  [MondFunction]
  public static MondValue WhenAny(MondState state, params Span<MondValue> tasks) {
    AsyncUtil.EnsureAsync();

    // Span 不能捕获到延续闭包中，必须先复制为数组。
    var sourceTasks = tasks.ToArray(); // need a copy here to reference in the continuation
    var taskArray = AsyncUtil.ToTaskArray(state, tasks);
    var task = Task.WhenAny(taskArray).ContinueWith(t => {
      // 通过完成的 Task 实例反查对应的原始脚本对象。
      var index = Array.IndexOf(taskArray, t.Result);
      return sourceTasks[index];
    });

    return AsyncUtil.ToObject(task);
  }
}
