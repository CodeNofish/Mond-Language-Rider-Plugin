# JetBrains Marketplace 上架清单（1.0.0 EAP）

插件 ID：`cool.nofish.mondlanguage`；名称：`Mond Language Support`；版本：`1.0.0`；渠道：`eap`（小写，必须与网页端渠道名一致）。

## 重要规则

JetBrains 规定**首次发布必须手动上传**。只有插件条目在 Marketplace 上存在后，后续版本才能由 GitHub Actions 通过 `publishPlugin` 自动发布。

## 网页端必须完成

1. 登录 JetBrains 账户，进入 Marketplace，选择 **Upload plugin** / **Add new plugin**。
2. 接受 Marketplace Developer Agreement，创建并选择 Vendor profile。
3. 准备并上传构建产物：`build/distributions/mond-language-plugin-1.0.0.zip`（由 `./gradlew buildPlugin` 生成，上限 400 MB）。
4. 在上传表单中填写版本号 `1.0.0`、选择或创建渠道 `eap`、接受 EULA（可引用本仓库 `LICENSE`）、填写至少一个标签，并确认是否含广告（本插件不含）。
5. 审核通过后，在插件管理页 **Media** 区上传截图。
6. 生成发布 Token：账户 → Profile → My Tokens → Generate Token；使用 permanent token，仅在 GitHub Actions Secret 中使用。

## 资料清单

| 项目 | 状态 | 说明 |
| --- | --- | --- |
| 插件名称 | 已具备 | `Mond Language Support`，见 `plugin.xml` 与 `build.gradle.kts` |
| 短描述 | 已具备 | `<description>` 前 40 字符为英文摘要 |
| 完整描述 | 已具备 | `plugin.xml` 中的 HTML CDATA；可在网页后台微调 |
| 插件图标 | 已具备 | `src/main/resources/META-INF/pluginIcon.svg`，按 40×40 设计 |
| 截图 | 待准备 | 建议 2–4 张，≥1200×760 px，同一宽高比，使用默认 IDE 主题 |
| 标签 | 待选择 | 至少 1 个；建议 Languages / Development |
| Vendor 名称 | 已具备 | `Mond Language Plugin` |
| Vendor 邮箱 / URL | 待补充 | 在 Marketplace Vendor profile 中填写 |
| EULA | 待确认 | 可引用仓库 `LICENSE`（MIT） |
| 开源源码链接 | 待补充 | 开源许可时必填；推送到公开仓库后填写 URL |
| 隐私 / 数据声明 | 待确认 | 本插件无遥测、无账号、无网络传输，可声明不收集用户数据 |
| 第三方依赖 | 已具备 | 无第三方 JAR，未重打包依赖 |
| EAP 渠道 | 待创建 | 网页端渠道名使用小写 `eap` |
| 插件签名 | 待配置 | 推荐配置证书；未签名时安装可能显示警告 |
| 发布 Token | 待生成 | 最小权限，存入仓库 Secret `PUBLISH_TOKEN` |

## 后续自动发布

1. 在仓库 `Settings > Secrets and variables > Actions` 新建 Secret `PUBLISH_TOKEN`，值为 Marketplace permanent token。
2. 推送版本标签，例如 `git tag v1.0.0 && git push origin v1.0.0`。
3. `.github/workflows/release.yml` 会执行构建、测试、`verifyPlugin`，然后把插件发布到 `eap` 渠道。
4. 若需要同时进入 Stable 渠道，需同时在两个渠道发布；自定义渠道不会自动收到 Stable 更新。

## 本地验证与发布命令

```powershell
# 构建与验证
./gradlew.bat generateLexer generateParser build test verifyPlugin

# 生成本地发布包
./gradlew.bat buildPlugin

# 手动发布到 EAP（需要 Token；首次发布请走网页端）
$env:ORG_GRADLE_PROJECT_intellijPlatformPublishingToken = '<TOKEN>'
./gradlew.bat publishPlugin
```

不要在聊天、代码或日志中明文保存 Token；CI 中通过环境变量注入，工作流不会回显其值。

## 参考

- <https://plugins.jetbrains.com/docs/intellij/publishing-plugin.html>
- <https://plugins.jetbrains.com/docs/marketplace/uploading-a-new-plugin.html>
- <https://plugins.jetbrains.com/docs/marketplace/custom-release-channels.html>
- <https://plugins.jetbrains.com/docs/marketplace/best-practices-for-listing.html>
- <https://plugins.jetbrains.com/docs/intellij/plugin-signing.html>
