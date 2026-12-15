# ACTION-05 · Personal 激活与原生验收（2026-12-08）

候选源码 `aafc23cc32b502720b46efbd3e23c52b4378248d`，运行时代码及用例与 `c19bc6f4b3ee112c4f6bca0774b83cf1b71337f1` 一致。开始时核对 GitHub 分支与干净工作树。Unity 版本为 `6000.7.0b11 (9a8d8be46479)`。

| 验收项 | 结果 |
| --- | --- |
| Unity CLI 手机登录与 Personal 激活 | **PASS**。第三次授权成功。登录确认、激活、激活后查询及独立终端许可证查询均退出 0。[脱敏 CLI 证据](Authorization.txt) |
| 真实 Unity 导入与 C# 编译 | **PASS**。第一次授权后的启动因 UPM 缓存只读退出 1。使用可写的 `UPM_CACHE_ROOT`，移除该验证副本新生成的 Library 后从干净资源状态重跑。包解析、全量导入与 C# 脚本编译完成。[Editor 日志节选与退出码](Editor.txt) |
| Unity EditMode | **PASS**，31/31，失败 0，跳过 0，退出 0。包括 `ProductionContentHasNoExperimentalDependencies`。[NUnit XML](EditMode.xml) |
| Unity PlayMode | **PASS**，24/24，失败 0，跳过 0，退出 0。包括双角色同 ID、新旧动作隔离、Lab 生命周期、准备失败保留原姿态和禁用解绑。[NUnit XML](PlayMode.xml) |
| 纯 .NET 与静态布局 | **PASS**，锁定依赖恢复、20/20，99 个资产文件、0 项违规。[TRX](Dotnet.trx) · [命令输出](Commands.txt) |

原生执行使用同一工作树的 `-batchmode -nographics -runTests -testPlatform EditMode` 及 `PlayMode`，分别保存 `-logFile`、`-testResults` 和进程退出码。逐项核对了 ACTION-02 至 ACTION-05 的新增关键用例。两次授权保存失败通过限定 Unity Hub 数据目录的写入权限及创建、验证独立解锁的 Secret Service 密钥环恢复。未归档登录链接、账户凭据或许可证文件。

本证据覆盖当前候选。独立终端的查询在当前云端实例上进行，实例重启后的持久性未测试。正式角色装配仍需要目标角色 Prefab、Clip 和交接契约。平台构建不在本轮范围。

[草稿 PR #22](https://github.com/anna1577623417/3D-ARPG-Template/pull/22)
