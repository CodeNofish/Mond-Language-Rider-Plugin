# 废弃 API 使用规范（Disallowed Deprecated APIs）

本插件目标平台为 Rider/IDEA 2026.3（`sinceBuild = 263`）。IntelliJ Platform 会在每个大版本移除废弃 API，
一旦插件仍引用这些 API，用户在升级 IDE 后会出现 `NoSuchMethodError` / `NoClassDefFoundError`。
因此这里维护一份**禁止使用**的废弃 API 清单，新增或修改代码必须遵守。

当前状态（最近一次 `gradlew.bat verifyPlugin`，IDE `RD-263.7307.355`）：

- `Compatible.`
- 废弃 API 使用：**0**（验证报告目录中不再生成 `deprecated-api-usages.txt`）
- 实验性 API 使用：39（全部集中在 `com.intellij.codeInsight.hints.*`，见文末）

## 一、禁止使用的废弃 API

### 1. `TemplateContextType` 多参构造器

| 项 | 内容 |
|---|---|
| 禁止 | `TemplateContextType(String id, String presentableName)`<br>`TemplateContextType(String id, String presentableName, Class<? extends TemplateContextType> baseContextType)` |
| 允许 | `TemplateContextType(String presentableName)` |
| 平台依据 | 两个多参构造器在 263 上都带 `java.lang.Deprecated`；单参构造器不设置 `myContextId`，由扩展点注入 |
| 替代方案 | 上下文 id 与 base context 交给 `plugin.xml` 的 `<liveTemplateContext>` 扩展点：`contextId="MOND"`、可选 `baseContextId`，未填时平台默认 `OTHER` |
| 本仓库实现 | `templates/MondTemplateContextType.java` 使用 `super("Mond")`，`MondTemplateContextType.CONTEXT_ID` 必须与 `plugin.xml` 中的 `contextId` 保持一致 |

> 说明：`LiveTemplateContextBean.createInstance` 会在实例未设置 `myContextId` 时，把扩展点的 `contextId`
> 直接写入该字段，并据 `baseContextId` 初始化 `myBaseContextType`。因此单参构造器是在 EP 注册场景下的正确写法，
> `getContextId()` 也不会再抛 `AssertionError`。

### 2. `InlayHintsSink.addInlineElement` 三参重载

| 项 | 内容 |
|---|---|
| 禁止 | `InlayHintsSink.addInlineElement(int offset, boolean relatesToPrecedingText, InlayPresentation presentation)` |
| 允许 | `InlayHintsSink.addInlineElement(int offset, boolean relatesToPrecedingText, InlayPresentation presentation, boolean placeAtTheEndOfLine)` |
| 平台依据 | Kotlin `@Deprecated(message = "Use addInlineElement(Int, Boolean, InlayPresentation, Boolean) instead")` |
| 替代方案 | 传 `false` 即与原三参重载行为完全一致（原默认实现内部就是传 `false`） |
| 本仓库实现 | `hints/MondInlayHintsProvider.java` 使用四参重载 |

### 3. `InlayParameterHintsProvider.getSettingsPreview()`

| 项 | 内容 |
|---|---|
| 禁止 | `InlayParameterHintsProvider.getSettingsPreview()` |
| 允许 | 不再覆盖该方法；需要设置页预览文本时使用新 Inlay API 的 `InlayHintsProvider.getPreviewText()` |
| 平台依据 | 该方法带 `java.lang.Deprecated`，且已无任何调用方：全量扫描 2026.3 平台（含全部 bundled plugins）的 2524 个 jar，只有接口自身声明存在该字符串 |
| 替代方案 | 直接删除覆盖（默认实现返回 `null`），不影响参数名提示功能；设置页说明文案使用 `getMainCheckboxText()` / `getDescription()` |
| 本仓库实现 | `hints/MondParameterHintsProvider.java` 已删除 `getSettingsPreview()` 覆盖 |

## 二、其他需要避免的 API 类别

| 类别 | 处理方式 |
|---|---|
| `com.intellij.util.*` 中被 `@Deprecated` 标记的集合/字符串工具 | 使用 `java.util` 或 `com.intellij.openapi.util.*` 中的现行版本 |
| `com.intellij.openapi.editor.HighlighterIterator`（错误包名） | 正确包名为 `com.intellij.openapi.editor.highlighter.HighlighterIterator` |
| `FormattingModelBuilder.createModel(PsiElement, FormattingContext)` | 已移除，必须使用 `createModel(FormattingContext)` |
| `InlayParameterHintsProvider` / `InlayHintsSink` 的旧版 `addInlineElement`/`getSettingsPreview` | 见上文三条 |
| `Annotator` 中 `AnnotationHolder.createInfoAnnotation` 等旧工厂方法 | 使用 `newAnnotation` / `newSilentAnnotation` 构建器 |

新增依赖注入点、颜色键、扩展点时，先用 `javap -v` 确认目标成员**不带** `Deprecated: true` 属性与
`kotlin.Deprecated` 注解，再落地代码。

## 三、本仓库的校验手段

1. **javac 废弃告警（默认开启）**
   `build.gradle.kts` 已为所有 `JavaCompile` 任务加上 `-Xlint:deprecation`。
   只要新代码用到 `java.lang.Deprecated` 成员，构建日志就会出现
   `警告: [deprecation] ... 已过时`，必须清零后再提交。
   注意：`kotlin.Deprecated` 标记的成员（如上面第 2 条）javac 不一定报，需要第 2 步兜底。

2. **插件验证器（权威口径）**
   ```bat
   gradlew.bat verifyPlugin
   ```
   报告输出到 `build/reports/pluginVerifier/<IDE build>/`：
   - `verification-verdict.txt`：首行应为 `Compatible.`
   - `deprecated-api-usages.txt`：**该文件不得存在**；一旦出现，说明又引入了废弃 API
   - `experimental-api-usages.txt`：允许存在，但需要人工 review 数量与位置

3. **回归基线**
   ```bat
   gradlew.bat test -Pmond.test.idea=true
   ```
   全量测试必须通过（含 `OfficialSampleDiagnosticsTest` 官方样例零解析错误/零语义诊断）。

## 四、允许但需谨慎的实验性 API（2026.3）

以下 API 带 `@ApiStatus.Experimental`，不构成“废弃”，但平台可能在不通知的情况下改签名，
升级平台版本时需优先回归：

| API | 使用位置 | 风险 |
|---|---|---|
| `InlayHintsProvider` / `InlayHintsCollector` / `FactoryInlayHintsCollector` | `hints/MondInlayHintsProvider.java` | 签名变动会直接编译失败，属于编译期可发现问题 |
| `InlayHintsSink.addInlineElement(int, boolean, InlayPresentation, boolean)` | `hints/MondInlayHintsProvider.java` | 同上 |
| `SettingsKey` / `ImmediateConfigurable` / `ChangeListener` | `hints/MondInlayHintsProvider.java` | 设置页 UI 契约可能调整 |
| `InlayParameterHintsProvider.getDefaultBlackList()` / `createTraversal()` | `hints/MondParameterHintsProvider.java` | 参数名提示遍历契约可能调整 |

处理原则：这些是当前实现 Inlay/Parameter Hints 的唯一官方入口，允许使用；但每次升级 `sinceBuild` 时，
必须重跑 `verifyPlugin` 并复核 `experimental-api-usages.txt` 与 `deprecated-api-usages.txt`。
