# KV-05 · Action 消费端与组合验证

最终实测源码提交 `60660a8b7dd2dbec8249c2f8376d7447b27f5230`。Linux Unity 6000.7.0b11，.NET SDK 8.0.416。Unity 和 .NET 从独立干净检出开始。

| 检查 | 结果 |
|---|---|
| 真实 Unity EditMode | 26/26，退出 0。[NUnit XML](EditMode.xml) |
| 真实 Unity PlayMode | 15/15，退出 0。[NUnit XML](PlayMode.xml) |
| .NET | 15/15，锁定依赖恢复。[TRX](Dotnet.trx) |
| 静态目录治理 | 80 个资产文件、0 项违规。[输出](layout.txt) |

PlayMode 覆盖循环来源淡出、单输入 Seek 与多输入保护、方向混合、步态采样及动作时间的实际姿态。新纯逻辑用例验证同一进度在不同帧划分下的 Marker 顺序，非法进度不推进游标，以及替换后旧实例的取消与完成请求不影响当前实例。

首次 EditMode 共 26 项，25 项通过。隔离断言发现 `ObjectFactory` 创建的 Rig 落在普通场景。通过 Unity 生成专用 Editor-only Prefab，以稳定 GUID 加载，再通过 `PreviewRenderUtility.InstantiatePrefabInScene` 直接克隆。修复后原断言通过，加入空 Clip 导致构造中途失败的清理回归。[首次失败 XML](Initial.EditMode.xml) · [Editor 日志节选与退出码](Editor.txt)

截至公开主线 `ff8f925` 与已检查候选分支，未见已批准的 Action 时钟、取消和完成回执契约，也没有真实 Action 提供方。合成输入覆盖 KV 消费端。真实 Action 接线、图形窗口人工操作和正式角色表现仍待验证。

[验收 PR #16](https://github.com/anna1577623417/3D-ARPG-Template/pull/16) · [下一次执行任务](https://github.com/anna1577623417/3D-ARPG-Template/blob/aca181ae47f0f04ea0cffddfe863659ac792cd09/Knowledge/Tasks/Animation/KV-05-ProviderAcceptance.md)
