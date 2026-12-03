# CI 与许可证

在 GitHub 仓库启用 Actions。创建 `unity-ci` Environment，并把 `UNITY_LICENSE`、`UNITY_EMAIL`、`UNITY_PASSWORD` 放在该 Environment 的 Secrets 中。当前配置使用 GameCI 的许可证文件与账号方案。仅使用组织或个人有权使用的 Unity 计划，许可证文件与账号信息禁止进入源码及交接日志。使用序列号或浮动许可证时需按实际授权修改激活方式。 [GameCI 激活](https://game.ci/docs/github/activation/) · [Unity 许可方案](https://unity.com/products)

限制 `unity-ci` 的部署分支为受信分支。若计划允许，启用独立审批，并在审批前核对 workflow 与待运行提交。需要在合并前验证 Unity 时，临时允许经审查的任务分支，选择该分支执行，验收后移除临时规则。主分支保护建议要求 PR 审查以及纯 C# 检查。启用 GitHub-hosted Ubuntu runner 及其 Docker，按 GitHub 计划核对私有仓库运行分钟数和产物配额。

手机端从 GitHub Issue 或 PR 提交任务与查阅审查状态。可在手机浏览器的 GitHub Actions 页面运行已注册的 Unity workflow，选择受信分支并按需开启 WebGL。首次启用或手动派发前 GitHub 要求 workflow 存在于默认分支。每日 02:23 UTC 在默认分支运行纯 C#、完整 EditMode 与 PlayMode 回归。普通成功运行随后构建 Windows x64 与 Android APK，Android 使用调试签名。手动 WebGL 产物用于测试，需要 HTTP 服务加载。

.NET 作业上传日志和 TRX。Unity 测试作业扫描非空 NUnit XML，并上传 GameCI 测试目录。构建作业上传玩家包，编译和失败详情留在 Actions 作业日志。Unity 最终作业生成包含提交、触发类型、测试与构建结果、运行链接的 Markdown 交接。GitHub 产物保留 14 天。Windows 本地报告位于 `Artifacts/local/<运行标识>/`。

## Unity 6.7 独立流水线

`ProjectVersion.txt` 精确锁定 `6000.7.0b11`。公开 GameCI Beta 镜像尚不可用。已验证的本机 Unity Personal 不自动授权独立 runner。

在独立 runner 完成镜像和许可验收后，维护者可设置仓库变量 `UNITY_6_7_TEST_IMAGE`，以及 `UNITY_6_7_BUILD_IMAGES`（JSON 字典，键为 `StandaloneWindows64`、`Android` 和可选 `WebGL`），然后设置 `UNITY_6_7_CI_READY=true`。镜像应固定到版本或摘要，使用同一编辑器版本和匹配模块，并与 GameCI action 的容器入口兼容。许可证激活方案若有变化，需要先审核工作流。缺配置时报告为 BLOCKED，不能将报告作业成功视为 Unity 通过。GitHub 纯 C# 和目录治理作业可独立运行。
