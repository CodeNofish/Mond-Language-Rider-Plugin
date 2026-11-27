# Mond Language Support (Rider)

面向 Rider 2026.3+ 的 Mond 语言支持插件，文件扩展名为 `.mnd`。

## 功能

- `.mnd` 文件类型、词法与语法解析、完整 PSI 树
- 语法高亮、颜色设置页、行/块注释切换（块注释可嵌套）
- 代码补全（关键字、常量、内置函数、当前文件符号）
- Annotator、引用解析、查找使用、就地重命名
- 代码折叠、结构视图、Go to Symbol

## 构建与运行

需要 JDK 21 与 Gradle 9.0+（插件使用 IntelliJ Platform Gradle Plugin 2.20.1）。若 `gradle/wrapper/gradle-wrapper.jar` 缺失，请先在有 Gradle 的环境中执行 `gradle wrapper`，或直接在 Rider 中以 Gradle 项目打开。

```powershell
./gradlew.bat build
./gradlew.bat runIde
./gradlew.bat test
./gradlew.bat verifyPlugin
```

`generateLexer`（JFlex）与 `generateParser`（Grammar-Kit）由 Gradle 任务在 `compileJava` 前自动执行；语法源文件位于 `src/main/grammar/Mond.flex` 与 `src/main/grammar/Mond.bnf`。修改语法后无需手工维护生成代码。

`Docs~` 与 `Reference~` 是随项目提供的语言和插件教程参考资料，不会被打包进插件。

## 发布

版本 `1.0.0` 先发布到 Marketplace 的 `eap` 渠道。

- 首次上架必须手动完成，详见 `docs/MARKETPLACE_SUBMISSION.md`。
- 插件条目创建后，向仓库添加 Secret `PUBLISH_TOKEN`，推送 `v*` 标签即可由 `.github/workflows/release.yml` 自动构建、验证并发布。
- `build.yml` 在 push 与 PR 时执行构建、测试与 `verifyPlugin`。

本地手动发布（仅在已有 Marketplace 插件条目后使用）：

```powershell
$env:ORG_GRADLE_PROJECT_intellijPlatformPublishingToken = '<TOKEN>'
./gradlew.bat buildPlugin publishPlugin
```
