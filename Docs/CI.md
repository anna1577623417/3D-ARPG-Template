# CI 与许可证

在 GitHub 仓库启用 Actions。创建 `unity-ci` Environment，并把 `UNITY_LICENSE`、`UNITY_EMAIL`、`UNITY_PASSWORD` 放在该 Environment 的 Secrets 中。当前配置使用 GameCI 的许可证文件与账号方案。仅使用组织或个人有权使用的 Unity 计划，许可证文件与账号信息禁止进入源码及交接日志。使用序列号或浮动许可证时需按实际授权修改激活方式。 [GameCI 激活](https://game.ci/docs/github/activation/) · [Unity 许可方案](https://unity.com/products)

限制 `unity-ci` 的部署分支为受信分支。若计划允许，启用独立审批，并在审批前核对 workflow 与待运行提交。需要在合并前验证 Unity 时，临时允许经审查的任务分支，选择该分支执行，验收后移除临时规则。主分支保护建议要求 PR 审查以及纯 C# 检查。启用 GitHub-hosted Ubuntu runner 及其 Docker，按 GitHub 计划核对私有仓库运行分钟数和产物配额。

手机端可从 GitHub Issue 或 PR 发起任务，并在 Actions 页面派发已注册的 Unity 测试工作流，选择受信分支。GitHub 要求手动派发的工作流位于默认分支。独立 runner 就绪后，每日 02:23 UTC 执行 Unity EditMode 和 PlayMode 回归；纯 C# 每日回归独立执行。

.NET 作业上传日志和 TRX。Unity 测试作业检查非空 NUnit XML，并上传测试报告。Unity 最终作业交接包含提交、触发类型、测试结果与运行链接。报告保留 14 天。Windows 编辑器本地报告位于 `Artifacts/local/<运行标识>/`。当前阶段不包含平台游戏打包。

## Unity 6.7 独立流水线

`ProjectVersion.txt` 精确锁定 `6000.7.0b11`。公开 GameCI Beta 镜像尚不可用。已验证的本机 Unity Personal 不自动授权独立 runner。

在独立 runner 完成镜像和许可验收后，维护者可设置仓库变量 `UNITY_6_7_TEST_IMAGE`，然后设置 `UNITY_6_7_CI_READY=true`。镜像应固定到版本或摘要，使用同一编辑器版本，并与 GameCI action 的容器入口兼容。许可证激活方案若有变化，需要先审核工作流。缺配置时报告为 BLOCKED，不能将报告作业成功视为 Unity 通过。GitHub 纯 C# 和目录治理作业可独立运行。
