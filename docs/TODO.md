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

### P1：编辑体验类扩展（已完成）

这十二项已全部落地，且没有改动 `Mond.bnf` / `Mond.flex`，官方 20 个样例仍保持零解析错误、零语义诊断：

| 功能 | 实现类 | 扩展点 |
|---|---|---|
| Formatter / 代码格式化 | `formatting.MondFormattingModelBuilder`、`formatting.MondBlock` | `lang.formatter` |
| Code Style 设置页 | `formatting.MondCodeStyleSettingsProvider`、`MondLanguageCodeStyleSettingsProvider`、`MondCodeStyleSettings` | `codeStyleSettingsProvider`、`langCodeStyleSettingsProvider` |
| Quick Documentation | `MondDocumentationProvider` | `lang.documentationProvider` |
| Line Marker | `MondLineMarkerProvider` | `codeInsight.lineMarkerProvider` |
| Inlay Hints | `hints.MondInlayHintsProvider`、`hints.MondInlayHintComputer` | `codeInsight.inlayProvider` |
| Parameter Hints | `hints.MondParameterHintsProvider` | `codeInsight.parameterNameHints` |
| Live Templates | `templates.MondTemplateContextType` + `resources/liveTemplates/Mond.xml` | `liveTemplateContext`、`defaultLiveTemplates` |
| Intentions | `intentions.MondExportIntention`、`MondExtractFunctionIntention`、`MondCreateModuleIntention` | `intentionAction` |
| Postfix Completion | `templates.MondPostfixTemplateProvider`、`templates.MondWrapPostfixTemplate` | `codeInsight.template.postfixTemplateProvider` |
| 括号/引号自动匹配 | `editor.MondBraceMatcher`、`MondQuoteHandler`、`MondTypedHandler` | `lang.braceMatcher`、`lang.quoteHandler`、`typedHandler` |
| 语义高亮 | `highlighting.MondSemanticRoles`、`highlighting.MondSemanticAnnotator` | 第二个 `annotator` + 颜色键 |
| Spell Checking | `spellcheck.MondSpellcheckingStrategy` | `spellchecker.support` |

#### 配置与快捷键

- 格式化：`Ctrl+Alt+L`。设置路径 `Settings | Editor | Code Style | Mond`：标准缩进/空格/空行页签 + Mond 自定义页签
  （`SPACE_INSIDE_OBJECT_BRACES` 对象花括号内空格，`BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS` 顶层声明之间空行）。
- Code Style 默认值：4 空格缩进、不使用 Tab、顶层声明之间 1 个空行。
- 语义高亮配色：`Settings | Editor | Color Scheme | Mond`，可单独配置局部变量、参数、导入符号、常量、内置符号、装饰器、宿主全局 7 类颜色。
- Inlay Hints：`Settings | Editor | Inlay Hints | Mond`，仅保留 `Literal kind hints`（字面量值类别提示，默认开启）。
  动态语言不做静态类型推断，参数名提示默认跟随平台参数名提示开关。
- Live Templates：在 `.mnd` 文件中输入 `fun`、`seq`、`udo`、`foreach`、`export`、`import` 后按 `Tab`；
  模板上下文 ID 为 `MOND`，可在 `Settings | Editor | Live Templates | Mond` 中查看与编辑。
- Postfix Completion：`expr.printLn`、`expr.print`、`expr.not`，在 `Settings | Editor | General | Postfix Completion` 中可开关。
- Intentions（`Alt+Enter`）：`Add export`（仅 `fun`/`seq`/`udo`/`const`）、`Extract function`、`Create module file`。
- 拼写检查：设置路径 `Settings | Editor | Natural Languages | Spelling`，只检查注释与字符串，跳过标识符、关键字和模块路径。

### P2：智能补全和内置库支持（已完成）

补全已从「关键字 + 常量 + 内置函数 + 当前文件符号」的平铺列表升级为按位置判定的候选集合：

| 能力 | 实现类 | 验证方式 |
|---|---|---|
| 上下文感知补全（调用位置只补可调用符号，模块名位置只补 `.mnd`/`.mond` 文件） | `completion.MondCompletionContext`、`MondCompletionContributor` | `MondCompletionContextTest`、`MondCompletionTest` |
| 成员补全（`obj.` 后补对象字面量字段、原型链、工厂返回值、库命名空间与通用值成员） | `completion.MondObjectShape`、`completion.MondMemberResolver` | `MondMemberCompletionTest` |
| 装饰器补全（`@` 后只补可解析的装饰器函数） | `MondCompletionContributor#completeDecorators` | `MondCompletionTest` |
| 导入符号补全（`from Constants import { <caret> }`） | `MondCompletionContributor#completeImportBindings` | `MondCompletionTest`、`MondImportResolutionTest` |
| 库命名空间与成员（`Math`、`Random`、`Json`、`Char`、`Async`、`Task` 等） | `completion.MondLibrarySymbols` | `MondLibrarySymbolsTest` |
| 元方法补全（26 个 `__add`/`__call`/`__eq`/`__string` 等，对象键位置） | `MondCompletionContributor#completeObjectKeys`、`MondLibrarySymbols#metaMethods` | `MondLibrarySymbolsTest`、`MondCompletionTest` |
| 自动 import（跨模块候选附带 `from ... import ...` 并自动插入） | `completion.MondAutoImportCandidates`、`completion.MondImportInsertion`、`completion.MondAutoImportContributor` | `MondAutoImportTest` |

已知边界：

- 成员补全只沿限定符声明链在文件内推导（深度上限 3、防环缓存），不做跨文件指针分析；无法推导时降级为值类型通用成员。
- 运行时才确定的对象形状（动态 `setPrototype`、跨模块工厂返回值）不保证补全。
- 自动 import 只在通用/装饰器位置触发，全项目扫描上限 2000 个文件、200 个候选，超限回退到设置目录内的模块；可在 `Settings | Editor | Mond` 用 `Enable automatic import completion` 关闭。

对应补全数据表的条目全部取自 `MondLanguageDocs`，未新增臆造名称。

### P3：Rider / Unity / .NET 专属集成

这是最能体现“IDE 扩展”的方向，但需要重新引入 Rider/.NET 相关依赖：

- 为 `.mnd` `.mond` 添加 Run Configuration，调用 Mond 解释器 / dotnet / Unity 执行脚本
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

实施进度：

1. 作用域与模块索引：已完成（`MondScopeResolver`、`MondModuleIndex`）
2. 跨文件引用/重命名/Find Usages：已完成
3. Formatter + Code Style：已完成
4. Quick Documentation / Line Marker / Inlay & Parameter Hints：已完成
5. Live Templates / Postfix Completion / Intentions：已完成
6. 括号引号匹配 / 语义高亮 / Spell Checking：已完成
7. 测试补齐：已覆盖格式化、文档、行标记、Inlay、后缀模板、Intention、编辑行为、语义高亮、拼写检查
8. 智能补全与内置库：已完成（上下文判定、成员补全、装饰器/对象键/导入符号、库命名空间与元方法、自动 import）

## 下一步

P1 十二项与 P2 七项均已落地，回归方式：

- 全量测试：`gradlew.bat test -Pmond.test.idea=true`（26 个测试类 / 121 个用例全绿）
- 插件打包：`gradlew.bat buildPlugin`，产物为 `build/distributions/mond-language-plugin-<version>.zip`
- 兼容性验证：`gradlew.bat verifyPlugin`，要求 `Compatible` 且不生成 `deprecated-api-usages.txt`
- `OfficialSampleDiagnosticsTest` 用于守住官方样例“零解析错误、零语义诊断”基线

新增 API 前请先阅读 [DEPRECATED_APIS.md](DEPRECATED_APIS.md)：其中列明禁止使用的平台废弃 API
（`TemplateContextType` 多参构造器、`InlayHintsSink.addInlineElement` 三参重载、
`InlayParameterHintsProvider.getSettingsPreview()` 等）及替代写法与校验手段。

后续可继续投入 P3（Rider/Unity Run & Debug 集成）。