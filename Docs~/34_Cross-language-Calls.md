### Mond 调用 C#
大多数情况下，推荐使用[[自动绑定|36_Automatic-Binding]]将 C# 代码暴露给 Mond，但也可以手动完成。符合 `MondFunction` 委托的函数可以隐式转换为 `MondValue`，以便在 Mond 脚本中使用。

```csharp
var state = new MondState();
state["add"] = MondValue.Function((_, args) => args[0] + args[1]);

var result = state.Run("return global.add(1, 1);");
```

### C# 调用 Mond
可以使用 `MondState.Call` 从 C# 调用 Mond 函数。

```csharp
var state = new MondState();
state.Run("global.add = fun (a, b) -> a + b;");

var result = state.Call(state["add"], 1, 1);
```
