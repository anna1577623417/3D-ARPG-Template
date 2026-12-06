# KV 架构复查 · KV-05 和组合候选证据

| 候选源码提交 | 静态和引用程序集 | 干净检出 .NET | 真实 Unity |
|---|---|---|---|
| 循环淡出修复 `9e3b168` | 62 个资产文件、0 项违规，引用程序集编译通过。[输出](CyclicFade.Managed.txt) | N/A。此修复只改变 Unity 播放图。 | BLOCKED |
| KV-05 `dc9feb9` | 72 个资产文件、0 项违规，引用程序集编译通过。[布局](ActionTime.Layout.txt) · [编译](ActionTime.Managed.txt) | 8/8。既有 3 项和本次映射、Marker 5 项。[TRX](ActionTime.trx) | BLOCKED |
| 组合候选 `b6aa66c` | 78 个资产文件、0 项违规，引用程序集编译通过。[布局](Integrated.Layout.txt) · [编译](Integrated.Managed.txt) | 12/12。额外包含步态回归 4 项。[TRX](Integrated.trx) | BLOCKED |

三次真实 Editor 进程均因当前 Personal 许可不可用退出 198。PlayMode 未运行，缺少 NUnit XML。[退出码与日志节选](Editor.txt)

组合候选先解决 AnimationLab 和 PlayMode 测试的文件冲突。引用程序集编译随后报告缺少旧 Sample 方法及 Lab 变量重名。修复后复跑对照编译。保留了循环淡出、绝对 Seek、事件越过和步态测试。真实引擎复跑时重点检查跨循环帧的姿态、单输入采样、活动多输入保护、取消后旧实例和预览隔离。[首次编译诊断](InitialIntegrationFailures.txt)

Linux Unity Editor 6000.7.0b11，.NET SDK 8.0.416。复现时以表中 SHA 新检出并运行 `python Scripts/validate-layout.py`、`dotnet restore Dotnet/Tests/Tests.csproj --locked-mode` 及 `dotnet test Dotnet/Tests/Tests.csproj --no-restore --logger trx`。在已授权 Editor 中分别用 `-batchmode -nographics -runTests -testPlatform EditMode` 和 `PlayMode`，并指定项目路径、结果 XML 和日志。

[架构自审与追溯](https://github.com/anna1577623417/3D-ARPG-Template/blob/9ebffe335d1fad7c14f5bfa0f15de47dcdb58df0/Knowledge/Testing/Animation/KineVanceArchitectureReview.md) · [KV-05 PR #14](https://github.com/anna1577623417/3D-ARPG-Template/pull/14) · [循环淡出修复 PR #15](https://github.com/anna1577623417/3D-ARPG-Template/pull/15)
