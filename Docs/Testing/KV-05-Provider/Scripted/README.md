# Action × KV · 脚本化提供方的消费端验收

在无 Library 的干净检出 `d32585e19baba9517c3f11ff928404994df90a10` 中运行。Unity 6000.7.0b11，.NET SDK 8.0.416。

| 检查 | 结果 |
|---|---|
| 真实 Unity EditMode | 26/26，退出 0。[NUnit XML](EditMode.xml) |
| 真实 Unity PlayMode | 17/17，退出 0，新增两条配对用例均通过。[NUnit XML](PlayMode.xml) |
| .NET | 15/15，锁定依赖恢复。[TRX](Dotnet.trx) |
| 静态治理 | 80 个资产文件、0 项违规。[输出](layout.txt) |

实际配对运行生产时间映射、Marker 游标及 Unity PlayableGraph，输入由测试内脚本提供。暂停时重复相同进度，姿态保持且 Marker 不重复。恢复推进时保留事件顺序。取消与替换后，迟到的旧实例完成或取消无法改写新姿态。测试覆盖过程中角色根位置不受表现回执影响。

最新远程主线 `ff8f925` 与可检查的代码候选尚缺正式 Action 提供方及已批准的对应契约。真实 Action 接线验收仍待这些前置。工程 C# 的此次改动仅限 PlayMode 测试。

[Editor 日志和退出码](Editor.txt) · [接线候选](https://github.com/anna1577623417/3D-ARPG-Template/blob/51e205bb296380b84b43afd3f3288e8720c1daac/Knowledge/Blueprints/Integration/ActionKineVanceIntegration.md) · [下一次任务卡](https://github.com/anna1577623417/3D-ARPG-Template/blob/51e205bb296380b84b43afd3f3288e8720c1daac/Knowledge/Tasks/Action/ActionProviderBaseline.md)
