## 导出
* [require](#require)

### require
`require(fileName: string): object`

从文件加载[[模块|11_Modules]]并返回其导出内容。

## 配置
默认情况下，Mond 会从当前工作目录的文件系统，或者从由 [`require`](#require) 加载的其他脚本的相对路径加载模块。可以通过为 `MondState` 配置 `RequireLibrary` 来更改此行为，从而限制可加载的文件，或完全绕过文件系统。

```cs
var state = new MondState(); // 默认包含 require
state.Libraries.Configure(libraries =>
{
  var requireLibrary = libraries.Get<RequireLibrary>();

  // 默认是 [ "." ]
  requireLibrary.SearchDirectories = [ "/scripts" ];

  // 默认是 true，会将调用 require() 的脚本所在路径添加到搜索目录
  requireLibrary.SearchBesideScript = true;
  
  requireLibrary.Resolver = (name, directories) =>
  {
    // 在任意搜索 `directories` 中返回模块 `name` 解析后的完整路径
    return $"/scripts/{name}.mnd";
  };

  requireLibrary.Loader = resolvedName =>
  {
    // 返回上面 resolver 方法返回的路径对应的脚源代码
    return moduleSources[resolvedName];
});
```
