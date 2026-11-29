如果你不能或不想使用 `Mond.SourceGenerator` 自动生成的绑定，可以手动绑定任何希望在 Mond 中使用的内容。

你需要定义一个实现 `IMondLibrary` 接口的类。它应该为 `MondState` 输出所需的绑定，并提供内置名称的暴露方式。

```csharp
public class MyAwesomeLibrary : IMondLibrary
{
    public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state)
    {
        var hello = MondValue.Function((_, args) =>
        {
            Console.WriteLine("hello world!");
            return MondValue.Undefined;
        });

        yield return new KeyValuePair<string, MondValue>("hello", hello);
    }
}
```

上面的类绑定了一个函数，并指示 Mond 以内置函数 `hello` 的形式使其可访问。

必须将 `MyAwesomeLibrary` 库添加到 `MondState` 才能使用。

```csharp
var state = new MondState
{
    Libraries =
    {
        new MyAwesomeLibrary(),
    }
};
```

这个新构造的 `MondState` 实例将定义 `hello` 内置函数，因此我们可以编写这样的脚本：

```csharp
hello();
```

如果需要，Mond 库还可以支持配置以适应不同场景。一些标准的 Mond 库支持多种配置，例如 `printLn` 应该打印到哪里、如何使用 `require` 加载模块等。

```csharp
state.Libraries.Configure(libraries =>
{
    var myLibrary = libraries.Get<MyAwesomeLibrary>();
    // 待办：在其上设置属性
});
```
