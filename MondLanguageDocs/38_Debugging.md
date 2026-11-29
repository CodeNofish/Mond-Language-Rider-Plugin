可以通过将 state 切换为生成完整调试信息并设置 `Debugger` 属性来启用调试。

```csharp
state.Options.DebugInfo = MondDebugInfoLevel.Full;
state.Debugger = new MondRemoteDebugger(1597);
```

没有完整调试信息的脚本将不支持使用 `MondRemoteDebugger` 进行调试。

设置好 state 的调试器后，可以正常运行脚本，并使用 [Mond VSCode 扩展](https://marketplace.visualstudio.com/items?itemName=Rohansi.mond-vscode) 从 Visual Studio Code 附加到它。

附加后你应该会看到类似这样的画面：
![VSCode 调试器](https://i.imgur.com/zRKKSGv.png)
