通过 Binding API，可以轻松地在 Mond 中使用 C# 类。Binding API 会生成函数，在进入你的代码之前检查参数类型。如果传入了错误的类型，将抛出异常。

自动绑定使用编译时源代码生成，因此需要在要绑定的类所在的项目中安装 `Mond.SourceGenerator` NuGet 包。

### 示例

要绑定下面这个类，必须使用 `MondModule`、`MondClass`、`MondConstructor` 和 `MondFunction` 特性来标记需要绑定的内容。如果函数需要以其他名称暴露，`MondModule`、`MondClass` 和 `MondFunction` 接受一个可选的名称参数。

对于像 `System.Math` 这样的静态类，应使用 `MondModule`。

```csharp
[MondClass]
partial class Person // 必须是 partial
{
    [MondFunction] // 将绑定为 getName()
    public string Name { get; private set; }

    [MondConstructor]
    public Person(string name)
    {
        Name = name;
    }

    [MondFunction]
    public void Speak(string words)
    {
        Console.WriteLine("{0} says: {1}", Name, words);
    }
}
```

`Mond.SourceGenerator` 会在后台自动生成绑定，因此你只需像这样将它添加到 `MondState`：
```csharp
var state = new MondState
{
    Libraries = new MondLibraryManager
    {
        new Person.Library(), // 这个嵌套类就是自动生成的 Mond 库
    }
};
```

绑定一个简单的类只需要做这些。现在可以在 Mond 中这样使用它：
```
var brian = Person("Brian");
brian.speak("hi my name is " + brian.getName());
```

如果调用 `Person.Speak` 时传入了错误的参数，将抛出异常：
```csharp
brian.speak(123);
/* 或 */ brian.speak("hi!", 123);

// Person.speak：参数类型与任何可用函数都不匹配
// - speak(string)
```

### 支持的类型
| C# 类型名称 | Mond 类型名称 |
|----------------------------------------------------------------------|-------------------------|
| `bool`                                                               | `bool`                  |
| `double`, `float`, `int`, `uint`, `short`, `ushort`, `sbyte`, `byte` | `number`                |
| `string`                                                             | `string`                |
| `MondValue`                                                          | 任意类型                |
| 使用 `MondClass` 标记的类                                            | `object`                |
| `params MondValue[]`                                                 | 剩余的参数              |
| `MondState`                                                          | 调用该函数的 state      |
| `[MondInstance] MondValue`                                           | 包含该函数的 `object`   |
