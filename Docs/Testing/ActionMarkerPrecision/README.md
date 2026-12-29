# ACD · 素材提示写入与跨帧率验收

Codex 在 [#76](https://github.com/anna1577623417/3D-ARPG-Template/pull/76) 的 20da68e 上开发。实测源码 [a377d89](https://github.com/anna1577623417/3D-ARPG-Template/commit/a377d89afb99e25d68a21e7caef7a1c0430f0c7b)。只改既有 Inspector 和测试，保留动作时钟、运行时事件游标、SO 字段与所有原资产。

| Move | 方法 | 结果 |
|---|---|---|
| 11 帧率 | 反查变速后素材中点对应的动作进度，在固定 30、60、120 Hz 逐步推进 | [原写法 3 项均失败](Before.xml)，分别晚一帧。新写法回到 20、40、80 帧。[修复后专项 7/7](Recovery.xml) |
| 12 长帧 | 不均匀跳步，重复采样，同刻双提示与恰好晚于半程的标记 | 按顺序各一次，半程未提前触发 0.500000001。覆盖公共 C# 游标 |
| 13 暂停 | Unity 绑定在动作进度 25% 暂停，传入 3 秒后恢复并跨到 75% | 暂停时无推进、无事件。恢复后速率仍为零，姿态不变，时钟跨越的两项提示均已送达 |
| 14 裁剪边界 | 首尾及中段零速平台、剪裁外查询、相邻顺序冲突、Undo | 非唯一的姿势时间需手选。裁剪外与越序写入被拒，合法编辑可撤销 |
| 15 Starter 双拳 | 4 份 SO 经磁盘读回，3 种时钟各跑 A、B，使用同一个角色入口完成刺拳接直拳 | [准备](Prepare.xml)与[播放](Capture.xml)独立通过，12 次提示符合预期。[明细](Delivery.csv) |

## 操作和适用边界

在 ActionClipDefinition 的 Preview action 中选择预览模型，在 Find source second 输入**原素材秒数**。Locate in action 仅定位，点击相应的 Set … from source 才写入该 Marker。使用 Unity 的序列化和撤销机制。手动标记和已有资产不会批量调整。以后更改速率或裁剪，需重新核对目标。

运行时使用 double 比较，素材反查的 2/3 默认转 float 得到 0.6666666865，刚好在目标帧之后。新按钮在默认值偏高时取相邻较小的可表示值，得到 0.6666666269。这样保存的提示可能略早于数学目标，幅度小于一个 float 间隔，极小正值避免归到起点。该策略仅供主动写入素材提示，精确玩法时钟仍按原规则配置。不会给所有事件添加提前量。

## 实测

[下载 MP4，需私库权限](https://github.com/anna1577623417/GASP-Animation-Library/raw/379ff7f814629300c278f1fb5ad70415db89f8b0/Reports/StarterPunchPrecision/Starter-Punch-Marker-Frame-Precision.mp4?download=1) · [私有采集脚本和逐帧表](https://github.com/anna1577623417/GASP-Animation-Library/tree/379ff7f814629300c278f1fb5ad70415db89f8b0/Reports/StarterPunchPrecision) · [编码核验](Video.txt)

两组都从手腕局部前向 Z 最大的[素材采样点](Targets.csv)反查，速率 0.25→1.75，每拳 1 秒。A 使用默认 float，B 使用新按钮的写入方法。实际 PlayMode 中手动递交固定 tick 的时间增量，频率指动作时钟，未测设备渲染帧率。每拳从 0 开始计帧。误差按收到提示时的素材秒数与目标的绝对差计算。

| 时钟 | Jab A → B 帧号 | Jab A → B 素材偏差 | Cross 两组帧号 | Cross 两组素材偏差 |
|---|---|---|---|---|
| 30 Hz | 21 → 20 | 36.83 → 约 0 ms | 14 | 30.00 ms |
| 60 Hz | 41 → 40 | 18.24 → 约 0 ms | 27 | 14.38 ms |
| 120 Hz | 81 → 80 | 9.07 → 约 0 ms | 53 | 6.72 ms |

Cross 的目标动作进度约 43.426%，在采样点之间。两组都等到下次推进才交付。变速后素材时间偏差与动作时间偏差不同。未测试真实命中、伤害、脚底接触或手感。

视频采集 60 Hz 的实际 Starter 网格，再用 CPU 离线渲染。A/B 的 121 对采样姿态逐点相同，单个网格 29,936 顶点。上方共享动作，下方定格与提示边框显示时序差异。先 2 秒原速，随后 6 秒完整慢放。4.00 秒可见 B 先亮。其余两个频率只记录骨骼与时序。

## 回归与交接

在内存盘从基线导出工程，加入修复前专项后复现，再同步最终变更并逐文件比对。Unity 6000.7.0b11 [EditMode 49/49](EditMode.xml)、[PlayMode 68/68](PlayMode.xml)、[.NET 23/23](Dotnet.trx)。[基线比较](Regression.txt) 保留原用例，长帧用例跨两个测试环境复用。私有两项测试在公共全量之后执行。[静态检查](Layout.txt) 165 文件、0 违规。[日志和退出码](Run.txt) 保留既有 TagManager 行 41 解析警告。手动 Inspector 交互和真机体验待验收。回退按相反顺序撤销本批两项提交，已自行编辑的 SO 需单独撤销或还原。

对照 KV-DEV-03 的 F03、F04、F07，本次验证非循环点标记的写入和逆查。尚未解决持久化源域窗口、循环跨界或脚步语义，接触仍为 Unknown。
