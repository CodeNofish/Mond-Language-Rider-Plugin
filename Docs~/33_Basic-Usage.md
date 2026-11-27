要运行 Mond 脚本，需要创建一个新的状态（state）。
```csharp
var state = new MondState();
```

然后可以使用 `state.Run` 运行脚本。
```csharp
var result = state.Run("return 1 + 1;");
```

所有值都可以通过其 `Serialize` 函数转换为字符串。
```csharp
Console.WriteLine(result.Serialize());
```

可以通过 state 的索引器访问全局变量。
```csharp
state["a"] = 10;

state.Run("global.b = global.a * global.a;");

Console.WriteLine(state["b"].Serialize());
```

## 缓存脚本
如果你预计多次运行相同的脚本源代码，最好先在 `MondState` 实例中编译脚本。这可以通过跳过后续运行的解析和编译来显著提高性能。

```csharp
var program = MondProgram.Compile("return 1 + 1;");
```

然后可以根据需要将 `MondProgram` 实例加载到任意 `MondState` 中多次运行。

```csharp
var result = state.Load(program);
```

如果你计划分发脚本并希望缩短加载时间和/或不分发脚本源代码，也可以将 `MondProgram` 实例保存到磁盘。
