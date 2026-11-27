## 导出
* [Async](#async)
  * [start](#start)
  * [run](#run)
  * [runToCompletion](#runtocompletion)
* [Task](#task)
  * [delay](#delay)
  * [whenAll](#whenall)
  * [whenAny](#whenany)
* [TaskCompletionSource](#taskcompletionsource)
  * [getTask](#gettask)
  * [setCanceled](#setcanceled)
  * [setException](#setexception)
  * [setResult](#setresult)
* [CancellationTokenSource](#cancellationtokensource)
  * [isCancellationRequested](#iscancellationrequested)
  * [getToken](#gettoken)
  * [cancel](#cancel)
  * [cancelAfter](#cancelafter)
* [CancellationToken](#cancellationtoken)
  * [isCancellationRequested](#iscancellationrequested2)
  * [register](#register)
  * [throwIfCancellationRequested](#throwifcancellationrequested)

## Async
Async 对象包含以下函数。

### start
`start(enumerator: object): object`

开始运行一个任务。返回一个任务，该任务在启动的任务完成时完成。

`start(action: function): object`

开始运行一个任务。调用时，`action` 应返回一个枚举器。

### run
`run(): bool`

运行一些任务。如果所有任务都已完成，则返回 `false`。

### runToCompletion
`runToCompletion()`

运行任务直到全部完成。

## Task
Task 对象包含以下函数。

### delay
`delay(seconds: number): object`

返回一个将在 `seconds` 秒后完成的任务。

`delay(seconds: number, cancellationToken: object)`

返回一个将在 `seconds` 秒后完成的任务，或者当 `cancellationToken` 被取消时完成。

### whenAll
`whenAll(...tasks: object): object`

返回一个将在所有 `tasks` 完成后完成的任务。

### whenAny
`whenAny(...tasks: object): object`

返回一个将在至少一个 `tasks` 完成后完成的任务。

## TaskCompletionSource
`TaskCompletionSource(): object`

创建一个新的 TaskCompletionSource。

### getTask
`getTask(): object`

返回一个任务，该任务在调用 `setResult` 时完成。

### setCanceled
`setCanceled()`

### setException
`setException(message: string)`

### setResult
`setResult(result: any)`

为 `getTask` 返回的任务设置结果值。

## CancellationTokenSource
`CancellationTokenSource(): object`

创建一个新的 CancellationTokenSource。

### isCancellationRequested
`isCancellationRequested(): bool`

如果已请求取消，则返回 true。

### getToken
`getToken(): object`

为此实例返回一个 CancellationToken。

### cancel
`cancel()`

通知从 `getToken` 返回的所有 CancellationToken 进行取消。

### cancelAfter
`cancelAfter(seconds: double)`

在 `seconds` 秒后调用 `cancel`。

## CancellationToken
`CancellationToken(canceled: bool): object`

创建一个新的 CancellationToken。

### <a name="iscancellationrequested2"></a>isCancellationRequested
`isCancellationRequested(): bool`

如果已请求取消，则返回 true。

### register
`register(action: function)`

注册一个在请求取消时调用的函数。

### throwIfCancellationRequested
`throwIfCancellationRequested()`

如果已请求取消，则抛出异常。
