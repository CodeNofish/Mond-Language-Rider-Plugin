## 导出
* [proxyCreate](#proxyCreate)

### proxyCreate
`proxyCreate(target: any, handlers: object): object`

使用给定的 `handlers` 为 `target` 创建代理对象。handlers 值必须是一个对象。支持以下处理程序方法：
* `get(target: any, key: any): any`：从代理读取值时调用
* `set(target: any, key: any, value: any)`：向代理写入值时调用
