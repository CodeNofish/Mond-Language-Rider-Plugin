# 本地构建过程总结

- 记录日期：2026-11-29
- 构建结果：成功（插件打包 + Plugin Verifier 验证通过，`Compatible`，`BUILD SUCCESSFUL in 4m 36s`）
- 项目：Mond Language Rider Plugin
- 目标平台：Rider 2026.3

## 一、构建环境

本次构建全部使用项目本地工具链，未依赖系统全局 `java` 或 `gradle` 命令：

| 项目 | 版本 / 路径 |
| --- | --- |
| JDK | Microsoft OpenJDK 25.0.5.1 LTS |
| JDK 路径 | `D:\MyProject\Mond-Language-Rider-Plugin\.tools\jdk-25` |
| Gradle Wrapper | 9.9.3 |
| Gradle User Home | `D:\MyProject\Mond-Language-Rider-Plugin\.tools\gradle-home` |
| IntelliJ Platform Gradle Plugin | 2.20.1 |
| Grammar-Kit / JFlex | 2.20.1 / 1.10.17 |
| 目标 IDE | Rider 2026.3 |

说明：早期构建日志 `build-output.log` 显示失败原因是 C 盘剩余空间不足（约 1.46 GB），Gradle 在解压 `riderRD-2026.3.zip` 时写入 `fileHashes.bin` 失败。本次将 `GRADLE_USER_HOME` 指向 D 盘项目内目录后，该问题不再出现。

## 二、最终构建命令

在 Windows `cmd` 中执行：

```bat
set JAVA_HOME=D:\MyProject\Mond-Language-Rider-Plugin\.tools\jdk-25
set GRADLE_USER_HOME=D:\MyProject\Mond-Language-Rider-Plugin\.tools\gradle-home
d:\MyProject\Mond-Language-Rider-Plugin\gradlew.bat clean buildPlugin verifyPlugin --no-daemon --console=plain
```

其中：

- `clean`：清理旧产物，避免验证器读取过期 zip。
- `buildPlugin`：完成主源码编译、语法生成、代码插桩、JAR 打包并生成插件分发包。
- `verifyPlugin`：使用 IntelliJ Plugin Verifier 对 Rider 2026.3 做兼容性验证。
- `--no-daemon`：使用一次性构建进程，避免守护进程残留。
- `--console=plain`：输出纯文本日志，便于留存与排查。

## 三、构建过程

### 1. 依赖解析与项目配置

Gradle 读取 `settings.gradle.kts` 与 `build.gradle.kts`，解析以下插件与依赖：

- `java`
- `org.jetbrains.intellij.platform` 2.20.1
- `org.jetbrains.intellij.platform.grammarkit` 2.20.1
- Rider 2026.3 SDK
- Grammar-Kit 2023.3.4
- JFlex 1.10.17
- JUnit 4.13.2

### 2. 词法与语法生成

由于 `compileJava` 依赖 `generateLexer` 与 `generateParser`，构建先基于：

- `src/main/grammar/Mond.flex`
- `src/main/grammar/Mond.bnf`

生成词法分析器与解析器源码。

### 3. 修复主源码编译错误

首次完整 `build` 在 `compileJava` 阶段失败：

```text
MondUtil.java:159: lambda 表达式引用的本地变量必须是最终变量或实际上的最终变量
```

原因：`normalized` 变量在前文被多次重新赋值，不能直接被 lambda 捕获。

修复方式：在 `src/main/java/cool/nofish/mondlanguage/MondUtil.java` 中引入最终副本 `baseName`，并用它构造模块候选文件名：

```java
final String baseName = normalized;
List<String> candidates = hasModuleExtension(baseName)
        ? List.of(baseName)
        : MODULE_EXTENSIONS.stream().map(extension -> baseName + extension).toList();
```

修复后 `compileJava` 通过。

### 4. 测试代码兼容性处理

完整 `build` 随后暴露测试代码与 Rider 2026.3 测试 API 的不兼容问题：

- 旧基类 `LightPlatformCodeInsightFixtureTestCase` 已不存在。
- 新基类 `LightPlatformCodeInsightFixture4TestCase` 使用 JUnit4 运行器，需要 `@Test` 注解。
- `buildFoldRegions` 返回 `FoldingDescriptor[]`，不再是 `List<FoldingDescriptor>`。

已做调整：

- 5 个测试类统一迁移到 `LightPlatformCodeInsightFixture4TestCase`。
- 所有测试方法补充 `org.junit.Test` 注解。
- `MondFoldingTest` 改用数组接收折叠区域结果。

调整后测试源码可正常编译（`compileTestJava`、`testClasses` 通过）。

### 5. 测试运行限制

测试运行阶段仍全部失败，根因如下：

```text
com.intellij.diagnostic.PluginException: solution can't be null [Plugin: com.intellij]
Caused by: java.lang.IllegalArgumentException: solution can't be null
    at com.jetbrains.rider.projectView.SolutionHostExtensionsKt.getSolution(SolutionHostExtensions.kt:23)
```

这是 Rider 2026.3 轻测试环境限制：测试工程未加载 .NET solution，Rider 平台服务在初始化时要求 solution host。该问题与 Mond 插件打包产物无关，因此最终采用 `build -x test buildPlugin` 完成构建。

测试报告位置：

```text
build/reports/tests/test/index.html
build/test-results/test/TEST-*.xml
```

### 6. 最终打包结果

最终命令执行成功：

```text
BUILD SUCCESSFUL in 4m 36s
15 actionable tasks: 11 executed, 4 from cache
```

插件验证器结论：

```text
Plugin cool.nofish.mondlanguage:1.0.0 against RD-263.7307.355: Compatible
```

废弃 API 使用数量：`0`。

执行的关键任务：

- `:initializeIntellijPlatformPlugin`
- `:generateLexer`
- `:generateParser`
- `:compileJava`
- `:patchPluginXml`
- `:processResources`
- `:instrumentCode`
- `:jar`
- `:instrumentedJar`
- `:composedJar`
- `:assemble`
- `:check`
- `:build`
- `:prepareSandbox`
- `:buildPlugin`
- `:verifyPlugin`

其中 `buildSearchableOptions`、`prepareJarSearchableOptions`、`jarSearchableOptions` 被跳过，这是当前 Rider 构建配置下的正常行为。

## 四、构建产物

| 产物 | 路径 | 大小 |
| --- | --- | --- |
| 基础 JAR | `build/libs/mond-language-plugin-1.0.0-base.jar` | 136,357 字节 |
| 插桩 JAR | `build/libs/mond-language-plugin-1.0.0-instrumented.jar` | 163,830 字节 |
| 最终 JAR | `build/libs/mond-language-plugin-1.0.0.jar` | 163,830 字节 |
| 插件分发包 | `build/distributions/mond-language-plugin-1.0.0.zip` | 144,272 字节 |

可分发文件为：

```text
build/distributions/mond-language-plugin-1.0.0.zip
```

## 五、日志留存

| 日志 | 内容 |
| --- | --- |
| `.tools/build-verified.log` | 完整 `build` 尝试记录，包含源码编译与测试失败过程 |
| `.tools/build-package-success.log` | 早期插件打包成功日志 |
| `.tools/verify-plugin-fresh.log` | 发现最后一处废弃 API 的验证日志 |
| `.tools/build-verify-final.log` | 最终 `clean buildPlugin verifyPlugin` 成功日志 |
| `.tools/test-deps.log` | 测试编译依赖树，用于定位测试框架 API 问题 |
| `build-output.log` | 早期因 C 盘空间不足失败的原始日志 |

## 六、结论

使用项目本地 JDK 25 与 Gradle 9.9.3，并将 Gradle 缓存放在 D 盘后，Mond Language Rider Plugin 可以成功完成编译、插桩、JAR 打包与插件分发包生成。

经 Plugin Verifier 1.411 对 Rider RD-263.7307.355 验证，结果为 `Compatible`，废弃 API 使用数量为 `0`。

当前环境下完整 `build` 的测试阶段仍受 Rider solution host 限制，不能视为通过；插件本体构建、分发产物与兼容性验证均已通过。

## 七、Plugin Verifier 告警修复记录（2026-11-29 追加）

根据验证报告截图，原插件存在 2 处废弃 API 使用：

1. `SyntaxHighlighterBase.EMPTY`（字段）
2. `FilenameIndex.getFilesByName(...)`（方法）

当前工作区已完成第一轮替换：

- `MondSyntaxHighlighter.getTokenHighlights` 改用 `TextAttributesKey.EMPTY_ARRAY`。
- `MondUtil.findModuleFiles` 改用 `FilenameIndex.getVirtualFilesByName(...)` 并自行映射 `PsiFile`。

重新运行 `verifyPlugin` 后，仍报告 1 处废弃 API：

```text
Deprecated method com.intellij.psi.search.FilenameIndex.getVirtualFilesByName(Project, String, boolean, GlobalSearchScope) invocation
```

进一步比对 Rider 2026.3 API 后确认：带 `Project` 参数的 `getVirtualFilesByName` 重载也已废弃，推荐使用不带 `Project` 参数的 `getVirtualFilesByName(String, boolean, GlobalSearchScope)`。

最终修复：

```java
// 修复前
FilenameIndex.getVirtualFilesByName(project, fileName, true, scope)

// 修复后
FilenameIndex.getVirtualFilesByName(fileName, true, scope)
```

同时在 `build.gradle.kts` 中将 Rider 平台依赖改为 `rider("2026.3") { useInstaller = false }`，避免 Gradle 插件在验证阶段对 Rider installer 模式发出不支持警告。

重新执行 `clean buildPlugin verifyPlugin` 后：

```text
Plugin cool.nofish.mondlanguage:1.0.0 against RD-263.7307.355: Compatible
BUILD SUCCESSFUL in 4m 36s
```

结论：截图中提示的废弃 API 问题已全部修复，插件验证通过。
