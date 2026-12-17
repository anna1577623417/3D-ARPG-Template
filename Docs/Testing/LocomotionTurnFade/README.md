# Locomotion 转向与姿态淡变对照

基于 [PR #71](https://github.com/anna1577623417/3D-ARPG-Template/pull/71) 的 `43329fd1543df1c7d08d7b215cefacdfbb8966a5`。本批实测代码为 `8af80f42d4ef6a16a1203d22fd4a4a8ca04c3d3a`。未把实验接到正式角色 Prefab。

| Move | 结果 |
| --- | --- |
| 16 · 沙盒运动回执 | 新增 `CharacterPreview.StepResolvedMovement`。调用方先完成运动，再传入实际位移与时长。只用水平距离计算地速和步态相位，回执本身不写根位置。 |
| 17 · 动作退场 | 完成和取消均测试全身动作期间持续收入移动回执，退场回到最近地速与累计相位。专项测试沿用仓库的 Robot 角色夹具，输入是指定的位移。 |
| 18 · 转向候选 | Starter 上对照 90°、180° 各左右转、左右脚标签，共八段 Reface。四条 90° 保留研究。四条 180° 因源末段带反向速度，从当前起跑候选排除。另从已有轨迹核对四条跑中直线折返候选。 |
| 19 · 指标 | A/B 的根轨、朝向、速度一致。比较左右大腿、小腿、脚的最大局部角度变化，以及切换开始后的脚踝水平移动。当前轨迹缺可靠接触窗，脚踝移动无法判为支撑脚滑动。 |
| 20 · Starter 预览 | 同角色、同机位、同路线、同帧号。上方 A 为 0 ms 直接切换，下方 B 为 150 ms 淡变。每次切换后六帧同步放慢 3 倍。 |

## 方法和结论

直接切换会在一帧内改到新 Clip 姿态，动作分界明显。KV 的 `PlayFromCurrentPose` 保留当前输出，逐步降低旧姿态权重并提高新姿态权重，减少手脚和骨盆突然换位。它只改变姿态混合，碰撞反馈与转向根轨迹由两组共用的输入提供。上一版启用了 150 ms 淡变，但没有直接切换对照，平滑的画面也让动作分界更不明显。

碰墙首帧的最大腿部角度变化由 **62.6° 降至 13.6°**，接回前跑由 **49.0° 降至 10.8°**。21 个切换点的首帧角差均降低，切换后五帧峰值在 19 个点降低。两个左转 180° 接跑样本的五帧峰值由 **17.8° 增至 20.3°**。个别脚踝窗口位移增加，150 ms 还不宜作为所有转向的固定配置。[切换数据](SwitchMetrics.csv)

180° Reface 的源轨迹最后 100 ms 沿新朝向约为 **−3.86 m/s**，测试随后安排的跑步首帧则为 **+4.00 m/s**。跳变出现在两组，淡变无法修正。四条已有 `Neutral Run Turn 180` 直线折返轨迹末段沿新朝向约 **+5.15 m/s**，更适合作为移动中折返的下一批候选，需与真实入速、支撑窗和下一段接地验证。左右脚为源片变体标签，运行时按实际支撑脚选片仍待做。[Reface 数据](TurnVariants.csv) · [跑中折返候选](MovingTurnCandidates.csv)

Starter 碰墙段由真实 CharacterController 计算移动结果，反向时测试直接设朝向；转向段保留各自源根轨和逐帧朝向。转向段未运行 CharacterController。测试中的新版 UAL 刺拳是固定时间触发，用于观察出拳和恢复跑步，战斗输入、命中与取消窗另验。

## 本次执行

Unity 6000.7.0b11 实测 PlayMode 62/62、EditMode 32/32，.NET 20/20，布局扫描 165 个文件、0 违规。初次编译因新增测试的两个 Seek 实参为 double 失败，改用 API 需要的 float 后重跑。工程原有 TagManager 导入告警继续记录。[日志摘要](Run.txt) · [PlayMode](PlayMode.xml) · [EditMode](EditMode.xml) · [.NET](Dotnet.trx)

复现时使用项目锁定版本，batchmode 执行默认两种测试模式。可见对照的 A/B 路线及离线网格渲染由私有研究库复拍脚本提供。

[下载 Starter 31.5 秒 A/B MP4（私有库）](https://github.com/anna1577623417/GASP-Animation-Library/raw/b3f4a961bb963be6a3adc47f6f022c948e10fc6f/Reports/StarterTurnPoseFade/Starter-Direct-Cut-and-150ms-Pose-Fade.mp4?download=1)
