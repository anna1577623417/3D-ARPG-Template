# ACD 资产读回与 Starter 刺拳节奏

基于 [PR #74](https://github.com/anna1577623417/3D-ARPG-Template/pull/74) 的 `39e9124be070560ae3718fc17e96a902b261952f`。实测源码为 `98d2460934a486080bfd580ddd3cd37938263236`。复用 `ActionClipDefinition`、`ActionClipTimeMap`、`CharacterActionPlayer` 与 `ActionKineVanceBinding`。既有 SO、GUID 和运行时接口保持原状。

| Move | 结果 |
| --- | --- |
| ACD-MOVE-01 · 数据契约 | Clip 是源引用，Duration 是动作秒数，From/To 是源 Clip 的归一裁剪边界，Rate 和 Marker 都用归一动作进度。接触、语义和运动分析数据继续缺省。 |
| ACD-MOVE-02 · 保存与读回 | Unity 创建 SO、保存、卸载、重新读取。PlayMode 核对 Clip 引用、裁剪首末、速率积分及既有角色入口。 |
| ACD-MOVE-03 · Inspector | `Preview model` 可临时指定带有效 Avatar 的人形模型，修补独立 Humanoid .anim 无法从源路径找到模型的问题。Inspector 并列显示动作秒数与素材秒数。指定模型须有独立 Animator。 |
| ACD-MOVE-04 · 运行 Marker | 从保存后的 SO 开播。实测中点 Marker 先于末端 Marker，末端 Marker 先于 Finished。完成后旧句柄不能再推进。 |
| ACD-MOVE-05 · Starter A/B | 同一实际 UAL Punch_Jab 与裁剪区间，A 匀速，B 先慢后快。每组将隔离预览的姿态与绑定实际输出逐帧比对。 |

## A/B 方法

两组的动作总时长均为 1 秒，素材裁剪均为 6.25%–93.75%，折合约 0.054–0.813 秒。A 使用等值速率节点 1→1，B 为 0.25→1.75。两组的动作时钟 0.500 秒都交付同一个演示 Marker，此时 A 采到素材 **0.433 秒**，B 采到 **0.291 秒**。速率曲线改变同一时刻的姿态，不能替代对命中时刻的调校。本轮 Marker 只是示例。

Starter 的两份临时 SO 都在 Unity 保存并读回。两组各 31 帧，六个手臂关节局部旋转对比均在 0.15° 阈值内，记录值为 0°。它验证所采时间点上的预览与动画绑定一致。可交互的 Inspector 画面、武器命中、接触事件和动作窗口未验收。[逐帧表](Timeline.csv)

默认工程回归为 PlayMode 64/64、EditMode 32/32、.NET 20/20。静态门禁 165 文件、0 违规。基线 TagManager 仍有导入警告。首次私有复拍退出时提示测试宿主未释放两张播放图。补充临时复拍宿主的释放后复跑，无该告警。[日志摘要](Run.txt) · [PlayMode XML](PlayMode.xml) · [EditMode XML](EditMode.xml) · [.NET](Dotnet.trx)

在隔离测试副本中将中点 Marker 从 0.50 改至 0.75。已保存后读回的资产在半程缺失预期 Marker，专项测试退出 2。恢复原值后同一用例通过。[故障注入](Fault.xml) · [恢复结果](Recovery.xml)

[下载 Starter 刺拳节奏 A/B MP4（私有仓库）](https://github.com/anna1577623417/GASP-Animation-Library/raw/9da2e4e1387eafe85e0a07e2ef199d8f95fe2613/Reports/StarterAcdTiming/Starter-Jab-Linear-and-Ramped-Timing.mp4?download=1)。完整原速一遍，约 2.03 秒开始完整 ⅓ 倍速一遍。
