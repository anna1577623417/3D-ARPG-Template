# ACTION-05 · Action × KV 双角色隔离验证

源码候选 `c19bc6f4b3ee112c4f6bca0774b83cf1b71337f1`，父候选 `1d41f8f8701621d825b8c301f982f19874fe61cf`。依据 `STD-ARCH-INTEGRITY-001@8845da7` 与 `ACTION-02-OWNER`。审查方式为 Codex 自查。

## 验证切片

`RuntimeBinding_WhenTwoActorsShareAnActionId_UpdatesOnlyTheTargetBinding` 使用两个 Animator、各自的绑定及两个 Lab Clip。两个角色首次启动复用相同数值 ID。推进并取消第一个后，第二个应保持原先的进度及姿态，并能继续到末端 Marker 和完成姿态。这验证调用方显式选择绑定时的行为。正式命令路由、绑定重建后的生命周期标识、角色停用的取消回执及同 Animator 所有权交接仍待单角色正式装配。

| 验收 | 证据 |
| --- | --- |
| 纯 .NET | PASS，干净任务检出锁定恢复，20/20。[TRX](Dotnet.trx) · [命令日志](Commands.txt) |
| 布局治理 | PASS，99 个资产文件，0 项违规。[命令日志](Commands.txt) |
| 外部 Roslyn | PASS，使用 Unity 6.7 引用程序集与相同依赖的已编译参考 DLL，覆盖修改后的 PlayMode 源文件。[编译输出](managed-api.txt) |
| 真实 Unity 初次启动 | BLOCKED，编辑器版本 `6000.7.0b11` 与项目锁定一致，许可证失败后退出 198，导入与编译未开始。[退出日志节选](Editor.Initial.txt) |
| 新 PlayMode 及全量原生回归 | NOT RUN，初次 Unity 启动未生成 NUnit XML。 |

启动命令在此任务的干净 Unity 工作树上执行，以官方安装的 Editor 使用 `-batchmode -nographics -projectPath <worktree> -runTests -testPlatform EditMode -testResults <results.xml> -logFile <editor.log>`。测试正常进入框架后再执行 PlayMode，按 NUnit XML 与进程退出码核验完成情况。

[测试草稿 PR #22](https://github.com/anna1577623417/3D-ARPG-Template/pull/22)

## 官方 CLI 授权复查

本轮使用官方 Unity CLI 1.2.0 和会话内系统密钥环发起手机授权。等待上限 240 秒，CLI 返回 `Sign-in cancelled.`，超时包装命令退出 124。登录、Personal 激活和激活后状态检查未完成；此后没有再启动 Editor。授权链接与日志中的授权参数保留在会话外的临时目录，仓库仅记录退出结果。云端清理了闲置工程中的生成缓存，运行验证前约有 134 MiB 可用磁盘空间，完整导入的空间需求仍待实测。

[2026-12-08 云端恢复验证](Resume20261208/README.md)

[Unity Personal 激活与真实 Unity 验收](Personal20261208/README.md)
