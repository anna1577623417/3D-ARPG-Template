# INF-002 · Unity 6.7 升级验证

- 基准 PR #1 头提交：`60602f5c8da58b50fcabc94a35786e68f9238124`。升级分支 `infra/unity-6-7`，本报告与测试的工程快照同一提交。
- Linux x86_64 Codex Cloud，Unity `6000.7.0b11 (9a8d8be46479)` 与现有合法 Personal，.NET `8.0.416`。
- 输入保留 `6000.0.62f1` 的 ProjectVersion。实际运行 `Unity -batchmode -nographics -quit -projectPath <checkout> -logFile <log>`，Unity 自动导入、编译、退出并写回新 ProjectVersion、manifest、锁文件和实际设置。项目设置只保留共享文本资产，未提交生成的本机 PackageManager.policy。

| 项目 | 结果 | 证据 |
| --- | --- | --- |
| 真实 Unity 导入与脚本编译 | PASS | Unity 批退出 0，Tundra 编译成功，见 Evidence/upgrade.log |
| EditMode | PASS | 5/5，退出 0，[NUnit XML](Evidence/EditMode.xml) |
| PlayMode | PASS | 1/1，退出 0，[NUnit XML](Evidence/PlayMode.xml) |
| .NET 还原与 NUnit | PASS | 3/3，退出 0，[TRX](Evidence/INF-002.trx) |
| 目录治理与资产完整性 | PASS | 26 个资产文件，0 违规。相对基准的 Assets 树，无路径、内容与 .meta/GUID 差异。EditMode 覆盖正式资源依赖治理 |
| 独立 Unity CI | BLOCKED | 不存在对应公开 Beta 镜像，许可和自定义镜像未验证 |
| Android / Windows | BLOCKED | 官方发布 API 提供对应模块；云端磁盘不足且已安装编辑器无 PlaybackEngines，未生成包 |
| 真机体验与 Windows 本地脚本 | NOT RUN | 此次只运行 Linux 云端验证 |

两种测试用相同编辑器运行 `-batchmode -nographics -runTests -testPlatform <EditMode|PlayMode> -testResults <xml>`。纯 C# 执行 `dotnet restore Dotnet/Tests --locked-mode` 和 `dotnet test Dotnet/Tests --no-restore -c Release`。静态门禁执行 `python3 Scripts/validate-layout.py`。

依赖变化由编辑器产生。Unity Test Framework 1.4.6 → 1.9.0，Unity NUnit 2.0.3 → 2.1.1 解析为内置依赖，独立 .NET NUnit 保持原版本。编辑器引入了八项 1.0.0 内置模块，如 PhysicsCore2D、Smart Strings 和 Timeline Foundation，锁文件包含其传递依赖。保持 Built-in Render Pipeline。测试覆盖当前原型；Beta 的序列化、渲染与目标平台行为不能从 EditMode/PlayMode 推及正式制品。详见 [工具链研究](../../Research/Unity67Toolchain.md)。

额外验收：从 `1360328497581e009712dc17b32b0c726d9e5c53` 干净检出复跑，EditMode 5/5、PlayMode 1/1。首次打开仅在两个设置文件的空值后恢复 Unity 序列化空格，忽略行末空白后没有版本化差异。最终分支保存了编辑器生成的这两个文件原样。[复跑日志](Evidence/clean-checkout.log)
