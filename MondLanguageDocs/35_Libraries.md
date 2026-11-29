可以通过在 state 上设置 `Libraries` 属性来将库加载到 state 中。例如，如果我们只想要打印函数，可以像这样创建 state：

```csharp
var state = new MondState
{
    Libraries = new MondLibraryManager
    {
        new ConsoleOutputLibrary()
    }
};
```

某些库具有可以更改的属性。ConsoleOutput 库有一个选项可以更改输出发送的位置。要访问此选项，需要使用配置函数：

```csharp
state.Libraries.Configure(libs =>
{
    var consoleOutput = libs.Get<ConsoleOutputLibrary>();

    consoleOutput.Out = new StreamWriter("output.txt")
    {
        AutoFlush = true
    };
});
```

现在可以在此 state 中运行的脚本里使用这些库：

```csharp
state.Run("printLn('hello world');");
```
