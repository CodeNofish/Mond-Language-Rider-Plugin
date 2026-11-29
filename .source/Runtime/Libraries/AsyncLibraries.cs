using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Fishwork.Mond.Libraries.Async;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// Library containing <c>Async</c>, <c>Task</c>, <c>TaskCompletionSource</c>,
/// <c>CancellationTokenSource</c>, and <c>CancellationToken</c>.
/// 中文概述：异步库的集合工厂，向脚本暴露 Async 调度器、Task 工具以及取消令牌相关类。
/// </summary>
public class AsyncLibraries : IMondLibraryCollection {
  /// <summary>
  /// 创建异步模块、Task、任务完成源以及取消令牌相关的库。
  /// </summary>
  /// <param name="state">即将加载这些库的脚本状态。</param>
  /// <returns>异步相关库的序列。</returns>
  public IEnumerable<IMondLibrary> Create(MondState state) {
    yield return new AsyncClass.Library();
    yield return new TaskModule.Library();
    yield return new TaskCompletionSourceClass.Library();
    yield return new CancellationTokenSourceClass.Library();
    yield return new CancellationTokenClass.Library();
  }
}

/// <summary>
/// 异步桥接工具：校验异步上下文、驱动 Mond 迭代器任务、在 Task 与 MondValue 间转换，并处理取消令牌。
/// </summary>
public static class AsyncUtil {
  /// <summary>
  /// Throws an exception if not running in an async function.
  /// 中文说明：只有 MondSynchronizationContext 中的脚本异步函数才能使用 await 相关 API。
  /// </summary>
  /// <param name="message">自定义错误信息，为空时使用默认提示。</param>
  public static void EnsureAsync(string message = null) {
    if (!(SynchronizationContext.Current is MondSynchronizationContext))
      throw new MondRuntimeException(message ?? "Cannot use async functions in a synchronous context");
  }

  /// <summary>
  /// Runs a Mond sequence as an async function.
  /// Should only be used when implementing your own async methods.
  /// 中文概述：把脚本迭代器当作协程驱动，每次 moveNext 后 await 其 yield 的任务，
  /// 并把任务结果作为下一次 moveNext 的 send 值，直到迭代器结束。
  /// </summary>
  /// <param name="state">驱动迭代器的脚本状态。</param>
  /// <param name="enumerator">脚本异步函数生成的迭代器对象。</param>
  /// <returns>迭代器 final current 中的返回值。</returns>
  public static async Task<MondValue> RunMondTask(MondState state, MondValue enumerator) {
    EnsureAsync();

    var input = MondValue.Undefined;

    while (true) {
      // 每次恢复执行前都校验上下文，避免续延落到非 Mond 线程。
      EnsureAsync();

      var yielded = state.Call(enumerator["moveNext"], input);
      var result = enumerator["current"];

      // 迭代器结束，current 即异步函数的返回值。
      if (!yielded)
        return result;

      if (result.Type != MondValueType.Object)
        throw new MondRuntimeException("Tasks may only yield objects");

      if (result.UserData is Task<MondValue> task) {
        // 原生 Task 直接 await，结果作为下次 moveNext 的输入。
        input = await task;
        continue;
      }

      var getEnumerator = result["getEnumerator"];

      if (getEnumerator.Type != MondValueType.Function)
        throw new MondRuntimeException("Task objects must define getEnumerator");

      // 其他可迭代对象递归驱动，支持脚本自定义的可等待类型。
      var resultEnumerator = state.Call(getEnumerator);
      input = await RunMondTask(state, resultEnumerator);
    }
  }

  /// <summary>
  /// Converts a Task to a MondValue.
  /// 中文说明：无返回值的 Task 会被包装成结果恒为 Undefined 的任务，使其可以被 await。
  /// </summary>
  /// <param name="task">要包装的 .NET 任务。</param>
  /// <returns>可供脚本 await 的任务对象。</returns>
  public static MondValue ToObject(Task task) {
    return ToObject(task.ContinueWith(t => MondValue.Undefined));
  }

  /// <summary>
  /// Converts a Task to a MondValue.
  /// 中文说明：用一个无原型对象承载 Task，UserData 是运行时识别任务的实际载体。
  /// </summary>
  /// <param name="task">带 MondValue 结果的 .NET 任务。</param>
  /// <returns>包装该任务的 Mond 对象。</returns>
  public static MondValue ToObject(Task<MondValue> task) {
    var result = MondValue.Object();
    result.Prototype = MondValue.Null;
    result.UserData = task;
    return result;
  }

  /// <summary>
  /// 编译期保护重载：禁止把泛型 Task&lt;T&gt; 隐式转换为 Task 而丢失 MondValue 结果类型。
  /// </summary>
  /// <typeparam name="T">任务结果类型，必须是 MondValue。</typeparam>
  /// <param name="task">被拒绝转换的任务。</param>
  [Obsolete("Mond tasks must return MondValue", true)]
  public static void ToObject<T>(Task<T> task) {
    // this is just a dummy function that prevents the implicit
    // conversion from Task<T> to Task when T is not MondValue
  }

  /// <summary>
  /// Converts an array of MondValues to an array of Tasks.
  /// 中文概述：把脚本侧的任务列表统一转成 .NET 任务数组，供 WhenAll/WhenAny 使用。
  /// 已是任务对象的直接复用，普通迭代器则启动为新的协程任务。
  /// </summary>
  /// <param name="state">用于驱动普通迭代器的脚本状态。</param>
  /// <param name="tasks">任务对象、脚本迭代器或单个任务数组。</param>
  /// <returns>与输入顺序一致的 .NET 任务数组。</returns>
  public static Task<MondValue>[] ToTaskArray(MondState state, params Span<MondValue> tasks) {
    // 脚本可变参数可能只传了一个数组，此时展开为多个任务。
    if (tasks.Length == 1 && tasks[0].Type == MondValueType.Array) tasks = tasks[0].AsList.ToArray();

    var actualTasks = new Task<MondValue>[tasks.Length];
    // UserData 命中说明已是 Task，避免重复启动同一个 Mond 迭代器。
    for (var i = 0; i < tasks.Length; i++) actualTasks[i] = tasks[i].UserData as Task<MondValue> ?? RunMondTask(state, tasks[i]);

    return actualTasks;
  }

  /// <summary>
  /// Tries to convert a MondValue to a CancellationToken. If value is null, this will
  /// return CancellationToken.None.
  /// 中文说明：Undefined 视为不可取消令牌，类型不匹配返回 null 让调用方给出参数错误。
  /// </summary>
  /// <param name="value">脚本传入的取消令牌对象。</param>
  /// <returns>解析出的令牌；参数类型错误时为 null。</returns>
  public static CancellationToken? AsCancellationToken(MondValue value) {
    if (value == MondValue.Undefined)
      return CancellationToken.None;

    if (value.Type != MondValueType.Object)
      return null;

    var token = value.UserData as CancellationTokenClass;

    if (token == null)
      return null;

    return token.CancellationToken;
  }

  /// <summary>
  /// Used to rethrow exceptions thrown in async methods that have bindings generated for them.
  /// 中文说明：供生成的绑定代码使用 ExceptionDispatchInfo 重抛，保留原始异常堆栈供脚本诊断。
  /// </summary>
  /// <param name="e">异步任务聚合出的异常。</param>
  /// <returns>仅为适配绑定签名而存在，实际不会返回。</returns>
  [EditorBrowsable(EditorBrowsableState.Never)]
  [UsedImplicitly]
  public static MondValue RethrowAsyncException(AggregateException e) {
    // 只有一个内部异常时展开它，否则保留整个 AggregateException。
    var exception = e.InnerExceptions.Count != 1 ? e : e.InnerException ?? e;
    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception).Throw();
    throw exception;
  }
}
