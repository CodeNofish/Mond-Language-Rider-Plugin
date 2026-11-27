## 导出
* [error](#error)
* [try](#try)

### error
`error(message: string)`

抛出带有给定消息的运行时异常。

### try
`try(action: function, ...arguments: any): object`

使用给定参数调用 `action`，并返回一个对象，其中 `result` 设置为其返回值，或 `error` 设置为错误消息。
