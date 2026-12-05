# Mond Language Support

JetBrains IDE 平台的 Mond 语言插件，完全使用 Kotlin 实现。支持 `.mnd` / `.mond` 文件的解析、高亮、补全、导航、重构、运行、REPL、远程调试以及 Unity 项目集成。

插件 ID：`cool.nofish.mondlanguage`  
当前版本：`1.0.1`  
最低兼容 IDE 构建：`263`（IntelliJ Platform 2026.3）

[![Build](https://github.com/CodeNofish/Mond-Language-Rider-Plugin/actions/workflows/build.yml/badge.svg)](https://github.com/CodeNofish/Mond-Language-Rider-Plugin/actions/workflows/build.yml)
[![Compatibility verification](https://github.com/CodeNofish/Mond-Language-Rider-Plugin/actions/workflows/verify.yml/badge.svg)](https://github.com/CodeNofish/Mond-Language-Rider-Plugin/actions/workflows/verify.yml)
[![Code Inspection](https://github.com/CodeNofish/Mond-Language-Rider-Plugin/actions/workflows/code-inspection.yml/badge.svg)](https://github.com/CodeNofish/Mond-Language-Rider-Plugin/actions/workflows/code-inspection.yml)

## 功能

### 语言与编辑
- 基于 JFlex + Grammar-Kit 生成的词法器/解析器，支持嵌套块注释和完整 Mond PSI。
- 语法高亮、语义高亮、颜色设置、注释切换、括号匹配、引号处理、拼写检查。
- 代码折叠、结构视图、文件符号导航、Live Template 与 Postfix Template。
- 上下文感知补全：关键字、常量、内置函数、模块名、导入绑定、对象字段、原型链成员、库命名空间和元方法。
- 自动 import：跨模块候选自动生成 `from ... import ...`，并支持插入或合并导入语句。

### 分析与导航
- Annotator：重复声明、未定义变量、只读赋值、导入错误、switch 分支、运算符重载等诊断。
- 引用解析、查找使用、重命名、装饰器和导出声明的行标记。
- 字面量类型与参数名 Inlay Hints。
- 文档提示、快速导航信息、参数说明与模块导出列表。

### 运行与调试
- Mond Run Configuration：配置解释器命令，使用 `%SCRIPT%` 占位符运行 `.mnd` / `.mond` 脚本。
- 内置 REPL 工具窗口：启动解释器进程、发送命令并查看输出；编辑器右键可在此目录打开 REPL。
- 远程调试：连接 `MondRemoteDebugger`（默认端口 `1597`），支持暂停/继续、步入/步过，变量与调用栈面板。
- `debugger;` 语句显示断点标记。

### 互操作与 Unity
- `state["add"]` / `MondFunction("add")` 可跳转到 `.mnd` 中的函数声明。
- 自动识别 Unity 项目的 `ProjectSettings/ProjectVersion.txt` 与 `Assets` 目录，并纳入模块解析。
- 在 `Assets` 目录右键可创建 Mond Unity 脚本模板。

### 国际化与配置
- 诊断消息、提示、文档、补全类型文案和设置界面支持英文/中文。
- `Display language` 可选英文、中文或跟随系统；默认英文，系统语言为中文时自动切换。
- `Settings | Editor | Mond` 可调整：
  - 成员推导深度（默认 40 层）
  - 模块目录递归深度（默认 40 层）
  - 全项目扫描文件上限（默认 5000）
  - 导入候选数量上限（默认 200）
  - 解释器/REPL 参数、Unity 可执行文件路径、调试端口（默认 1597）等

## 环境要求

- JDK 25（IntelliJ Platform 2026.3 包含 Java 25 字节码）
- Gradle Wrapper 9.9.2（无需单独安装 Gradle）
- IntelliJ Platform 2026.3 或更高版本（最低构建 `263`）

## 快速开始

```bash
# 构建插件 ZIP
bash ./gradlew buildPlugin

# 运行测试
bash ./gradlew test

# 运行完整检查
bash ./gradlew check

# 启动沙箱 IDE（默认 IDEA Community）
bash ./gradlew runIde
```

Windows 可使用 `.\gradlew.bat` 或 `bash ./gradlew`。

生成的插件包位于：

```text
build/distributions/mond-language-plugin-<version>.zip
```

## 目标 IDE 切换

通过 Gradle 属性选择平台与版本：

```bash
bash ./gradlew runIde -PplatformType=RD -PplatformVersion=2026.3
bash ./gradlew buildPlugin -PplatformType=IU -PplatformVersion=2026.3
bash ./gradlew buildPlugin -PplatformType=PY -PplatformVersion=2026.3.0.2
```

| `platformType` | 产品 |
|---|---|
| `IC`, `IJ`, `IU` | IntelliJ IDEA Community / Ultimate（默认 `IC`） |
| `RD` | Rider |
| `PY`, `PC` | PyCharm |
| `GO` | GoLand |
| `WS` | WebStorm |
| `CL` | CLion |
| `PS` | PhpStorm |
| `RM` | RubyMine |
| `RR` | RustRover |
| `DB`, `DG` | DataGrip |
| `AI` | Android Studio |
| `DS` | DataSpell |
| `MPS` | MPS |
| `GW` | Gateway |
| `FB`, `FLIJ` | Fleet Backend |
| `JC`, `JBC` | JetBrains Client |

部分产品使用独立版本序列，需显式覆盖 `platformVersion`。Fixture 测试在 IntelliJ IDEA 上运行，IDE 矩阵负责跨产品编译验证。

如果本机已有 IDE 安装，可跳过下载：

```bash
bash ./gradlew runIde "-Pmond.localIdeaPath=D:\Program Files\JetBrains\IntelliJ IDEA OSS"
```

## 项目结构

```text
src/main/grammar/         Mond.flex / Mond.bnf，生成 lexer 与 parser
src/main/kotlin/          插件主实现（全部 Kotlin）
src/main/resources/       plugin.xml、文案资源、Live Template
src/test/kotlin/          JUnit 测试
docs/                     路线图与已知边界
.github/workflows/        CI/CD 工作流
gradle/libs.versions.toml 依赖版本目录
```

## CI/CD

工作流参考 [Scriban-Support](https://github.com/CodeNofish/Scriban-Support) 的拆分方式：构建测试、兼容性验证和发布各自独立，均支持手动触发。

- **Build**（`build.yml`）：在 push / PR 时执行 `check buildPlugin`，上传插件 ZIP 和失败时的测试报告。
- **Compatibility verification**（`verify.yml`）：
  - `verifyPlugin` 运行 Plugin Verifier 并上传报告；
  - `verify-ides` 在 10 个 IDE 家族矩阵中执行 `buildPlugin compileTestKotlin`，确保跨产品编译通过。
- **Code Inspection**（`code-inspection.yml`）：Qodana 使用 Plugin DevKit 配置进行代码检查。
- **Release and publish**（`publish.yml`）：
  - 推送 `v*` 标签时，自动执行构建测试、创建 GitHub Release 草稿并上传插件 ZIP；
  - Marketplace 发布成功后，自动将 GitHub Release 转为正式版；
  - 也支持在 Actions 中手动输入版本发布，或对已发布的 GitHub Release 重新上传附件并发布插件。
- **Dependabot**：每周更新 Gradle 与 GitHub Actions 依赖。

发布需要仓库 Secret `JETBRAINS_MARKETPLACE_TOKEN`（兼容旧的 `PUBLISH_TOKEN`）。Marketplace 的首次上传仍需手动完成；之后推送版本标签即可完成 GitHub Release 与 Marketplace 的自动发布。

## 已知边界

- 成员补全只沿限定符声明链在文件内推导，不做跨文件指针分析；无法推导时降级为值类型通用成员。
- 运行时才确定的对象形状（动态 `setPrototype`、跨模块工厂返回值）不保证补全。
- 自动 import 只在通用/装饰器位置触发，扫描超限时回退到设置目录内的模块。
- 远程调试使用纯文本行协议（`pause`、`resume`、`stepInto`、`stepOver`），具体命令需与 MondRemoteDebugger 实际协议保持一致。

