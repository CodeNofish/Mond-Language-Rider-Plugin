刚才对项目做只读扫描时触发了循环保护，我已停止继续读取。下面基于已经读到的 `README.md`、`build.gradle.kts`、`plugin.xml`、语法文件和核心 Java 类给出分析。

## 结论

当前项目已经是一个较完整的 Rider Mond 语言插件：词法/语法解析、PSI、语法高亮、补全、注释、Annotator、引用解析、查找使用、重命名、折叠、结构视图、Go to Symbol 都已具备。

```5:11:d:/UnityProject/Mond Language/README.md
## 功能

- `.mnd` 文件类型、词法与语法解析、完整 PSI 树
- 语法高亮、颜色设置页、行/块注释切换（块注释可嵌套）
- 代码补全（关键字、常量、内置函数、当前文件符号）
- Annotator、引用解析、查找使用、就地重命名
- 代码折叠、结构视图、Go to Symbol
```

目前已注册的 IDE 扩展点如下：

```19:46:d:/UnityProject/Mond Language/src/main/resources/META-INF/plugin.xml
    <extensions defaultExtensionNs="com.intellij">
        <fileType .../>
        <lang.parserDefinition .../>
        <lang.syntaxHighlighterFactory .../>
        <colorSettings .../>
        <lang.commenter .../>
        <annotator .../>
        <completion.contributor .../>
        <psi.referenceContributor .../>
        <lang.findUsagesProvider .../>
        <lang.refactoringSupport .../>
        <lang.foldingBuilder .../>
        <lang.psiStructureViewFactory .../>
        <gotoSymbolContributor .../>
    </extensions>
```

## 一个关键限制：目前只支持 Rider

`plugin.xml` 中硬依赖了 `com.intellij.modules.rider`，Gradle 里也指定的是 Rider 2026.3：

```16:17:d:/UnityProject/Mond Language/src/main/resources/META-INF/plugin.xml
    <depends>com.intellij.modules.platform</depends>
    <depends>com.intellij.modules.rider</depends>
```

```19:26:d:/UnityProject/Mond Language/build.gradle.kts
dependencies {
    intellijPlatform {
        rider("2026.3")
        testFramework(TestFrameworkType.Platform)
        grammarKit("2023.3.4")
        jflex("1.10.17")
    }
```

所以如果你的“支持 IDE 扩展”是指 **支持 IntelliJ IDEA / WebStorm / CLion / Android Studio 等更多 JetBrains IDE**，第一步应该是：

- 去掉 Rider 硬依赖，仅保留 `com.intellij.modules.platform`
- 把 Rider/.NET/Unity 专属能力放到可选依赖或运行时判断中
- 用 `verifyPlugin` 验证多个 IDE 版本兼容性

## 当前最值得补的功能

### P0：语义正确性，优先级最高

当前符号解析基本是“当前文件内按名字查找”，不是真正的词法作用域：

```113:162:d:/UnityProject/Mond Language/src/main/java/cool/nofish/mondlanguage/MondUtil.java
    public static List<PsiElement> findDeclarations(@NotNull PsiElement context, @NotNull String name) {
        List<PsiElement> result = new ArrayList<>();
        PsiFile file = context.getContainingFile();
        if (file != null) {
            for (PsiElement declaration : declarationsInFile(file)) {
                if (name.equals(nameOf(declaration))) result.add(declaration);
            }
        }
        return result;
    }
```

可以补：

- 块级作用域解析：Mond 文档明确是块级词法作用域，当前重复声明检查只覆盖顶层
- `import` / `from ... import` 的符号级解析
- `Util.clamp(...)` 这类限定名解析
- 跨文件重命名、跨文件 Find Usages
- 未定义变量检查
- 给 `const` 重新赋值检查
- 重复参数检查
- 未使用局部变量检查
- 未解析的装饰器 / `require()` 模块检查

相关Annotator目前只有两类诊断：

```13:37:d:/UnityProject/Mond Language/src/main/java/cool/nofish/mondlanguage/MondAnnotator.java
public class MondAnnotator implements Annotator {
    @Override
    public void annotate(@NotNull PsiElement element, @NotNull AnnotationHolder holder) {
        if (MondUtil.isDeclaration(element) && MondUtil.isTopLevelDeclaration(element)) {
            ...
        }

        IElementType type = element.getNode().getElementType();
        if (type == MondTypes.IMPORT_STATEMENT || type == MondTypes.FROM_IMPORT_STATEMENT) {
            ...
        }
    }
}
```

### P1：编辑体验类扩展

这些是 JetBrains 自定义语言插件常见的 IDE 能力，当前还没接：

| 功能 | 对应扩展点/机制 | 价值 |
|---|---|---|
| Formatter / 代码格式化 | `lang.formatter` / `FormattingModelBuilder` | `Ctrl+Alt+L` 格式化 `.mnd` |
| Code Style 设置页 | `codeStyleSettingsProvider` | 缩进、空格、换行策略 |
| Quick Documentation | `lang.documentationProvider` | 悬停显示函数/模块/装饰器文档 |
| Line Marker | `lineMarkerProvider` | 标记导出、导入、装饰器、C# 绑定 |
| Inlay Hints | `codeInsight.inlayProvider` | 显示参数名、推断类型提示 |
| Parameter Hints | `ParameterHintsProvider` | 函数调用参数名提示 |
| Live Templates | `liveTemplate` | 快速生成 `fun`、`seq`、`foreach`、`export` 等 |
| Intentions | `intentionAction` | 快速转成 `export`、生成模块、提取函数 |
| Postfix Completion | `codeInsight.postfixTemplate` | 如 `expr.printLn` |
| 括号/引号自动匹配 | `lang.bracketMatcher` / `typedHandler` | 提升编辑手感 |
| 语义高亮 | `RainbowHighlighter` / `HighlightVisitor` | 区分局部变量、参数、导入符号、常量 |
| Spell Checking | `spellchecker` | 注释、字符串拼写检查 |

参考资料目录中其实已经给了教程线索，比如 `16 Formatter.md`、`17 Code Style Settings.md`、`20 Documentation.md`、`21 Spell Checking.md`，只是当前项目还没落地。

### P2：智能补全和内置库支持

当前补全是“关键字 + 常量 + 内置函数 + 当前文件符号”的平铺列表：

```20:54:d:/UnityProject/Mond Language/src/main/java/cool/nofish/mondlanguage/MondCompletionContributor.java
        extend(CompletionType.BASIC,
                PlatformPatterns.psiElement().withLanguage(MondLanguage.INSTANCE),
                new CompletionProvider<>() {
                    @Override
                    protected void addCompletions(...) {
                        ...
                    }
                });
```

可以继续做：

- 上下文感知补全：调用位置只补可调用符号，模块名位置只补 `.mnd` 文件
- 成员补全：`obj.` 后根据对象初始化器/原型补全字段
- 装饰器补全：只补可解析的装饰器函数
- 导入符号补全：`from Constants import { <caret> }` 补出该模块导出的符号
- 库命名空间补全：`Json`、`Math`、`Random`、`Async`、`Task` 等
- 元方法补全：`__add`、`__call`、`__eq`、`__string` 等
- 自动 import：输入符号后自动补全 `from ... import ...`

### P3：Rider / Unity / .NET 专属集成

这是最能体现“IDE 扩展”的方向，但需要重新引入 Rider/.NET 相关依赖：

- 为 `.mnd` 添加 Run Configuration，调用 Mond 解释器 / dotnet / Unity 执行脚本
- 集成 Mond REPL 控制台
- 对接 `MondRemoteDebugger`，文档中提到端口 `1597`
- 支持 `debugger;` 语句断点、变量查看、调用栈
- C# ↔ Mond 互操作导航：从 `state["add"]` / `MondFunction` 绑定到 `.mnd` 函数
- Unity 项目模板、脚本存放目录识别、`Assets` 下的模块解析
- `.mnd` 文件右键“Run Mond Script”/“Open REPL Here”

## 建议实施路线

```mermaid
flowchart LR
  A[当前基础能力] --> B[作用域索引与跨模块解析]
  B --> C[诊断与 Quick Fix]
  C --> D[Formatter 与 Code Style]
  D --> E[Quick Doc / Inlay / Templates]
  E --> F[Rider/Unity Run & Debug]
```

建议第一阶段先做：

1. 作用域与模块索引：为后面的所有能力打基础
2. 跨文件引用/重命名/Find Usages：立刻提升实用性
3. Formatter + Code Style：最容易感知的 IDE 能力
4. Quick Documentation：把 `Docs~` 里的语言/库说明接进 IDE
5. 测试补齐：当前只有少量解析、高亮、补全、折叠、注释测试，引用/重命名/查找使用还没有覆盖

## 下一步

当前处于问答模式，我不能直接修改文件。如果你认可这个方向，请切换到 Craft 模式，我可以从“作用域索引 + 跨模块解析 + 诊断”开始逐步实现。若需要我直接落地多文件改动和构建验证，建议切换到能力更强的模型后再开始。