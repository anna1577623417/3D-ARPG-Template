# P02 · Move 01～10 开发记录

2027-01-01 UTC · Codex · 分支 infra/cmvp-phase-a-verification · [代码 e9c269c](https://github.com/anna1577623417/3D-ARPG-Template/commit/e9c269c3669c4ff80b38be262351c9750011b882) · [原始需求、推导与复验](../Testing/CmvpFit/Contract.md)

本批交付独立的工程验证代码。原工程仍由既有 ActionClipDefinition 与 CharacterActionPlayer 驱动。未迁移正式资产、未安装新系统、未生成视频。代码位于 Scripts/CmvpFit，仅在运行脚手架时复制到临时工程。

| Move | 交付与观察 |
|---|---|
| 01 | 固定工程 7fe2936261d2579fd385d0b2602628ab102c31c2，检查原脚本、两份 SO、meta、模型和序列化引用。记录 10 个源码读写点所在文件 |
| 02 | 按原索引回读 75a、73a 和 77b，分开记录用户需求、迁移方案和候选字段 |
| 03 | 只读适配 Punch、QuickJab。各 101 个采样点与旧预览映射一致，旧对象没有被写脏 |
| 04 | 编译候选计划，拒绝空素材、零或非有限时长、空区间、负速率和零总面积，原有效计划保留 |
| 05 | 两份独立 AD 引用同一 ACD，修改第一份速率后第二份和已生成快照不变 |
| 06 | 默认 Fit，2 秒与 1 秒往返 100 次，50% 轨道点在 1 秒与 0.5 秒之间切换，速度翻倍且无累计漂移 |
| 07 | 0.25～0.75 裁剪与前半段零速驻留，用解析解对照现有 KV 时间映射 |
| 08 | 在临时工程保存三份 SO，卸载重读，验证稳定 ID、GUID、共享同一对象及各自动作时长 |
| 09 | 通过 CharacterActionPlayer.StartClip 和 Advance 跑 2 秒与 1 秒两条曲线，每条 16 步。计时、进度、Marker 节点 Y 坐标与预期一致。夹具拒绝冲突时长，KV 拒绝旧 ID，下一帧图数量恢复 |
| 10 | 全套基线、AnimationLab 路线、独立窗口与 Fit 专项通过，临时工程结束前重新读取受保护资产，未漂移。7 个新增故障对照全部拒绝 |

## 结果与边界

Unity 6000.7.0b11，SDK 8.0.416。干净导出的原工程编译退出 0，.NET 30/30、EditMode 67/67、PlayMode 189/189。另复跑已有路线 3/3、独立窗口 1/1。随后在隔离副本内运行本批新增 EditMode 6/6 和 PlayMode 1/1。原工程的全套测试在注入前运行。专项使用可量化的 MarkerRise，未检查角色观感和编辑器锁按钮。

[脱敏证据 ZIP](../Testing/CmvpFit/Evidence.zip) 的 SHA-256 为 `5e4febe3ff94f0ba8e117bbccb56a6a77d84783fc7906508488dae619e1efd77`。包含原始摘要、脱敏 XML/TRX、分组退出码、脚本哈希、校验与故障记录。已解压复核，未包含私有素材与登录会话，临时授权目录已移除。

旧资产裁剪差异决定了不能单按 Clip 合并定义。正式结构、未锁定 Fit、旧事件迁移和图形验收尚待决议。此次不改变 16 条路径的正式批准数。下一批建议 [Move 11～20](../Testing/CmvpFit/Next.md)，GPT-6.3 Astra，High。
