# ACD · 静态定义与实际使用

一次换片常常暴露三个不同问题。首先，新动画能否在目标骨架上播放。其次，素材中有价值的时刻落在什么位置。最后，同一素材用在另一招或另一个角色时，哪些信息可以复用。本卷沿这三问阅读。首批素材足够少时，用一拳和一次折返就能检查许多边界。

- **做动作**。先读 00–04，随后读 09。对同一拳改节奏，预览两个游标，再查旧标记。若素材进度和动作进度不相同，先确认标记属于哪一边。
- **做移动**。先读 05–08，再到 [LMX 步态章](../02_LMX/LMX-03_Time_Gait_Sync.md) 和 [LOC 转向章](../07_Locomotion_Research/LOC-05_Turn_Pivot_Strafe.md)。只有运动事实与骨架标注可信时，才可比较左右脚候选。
- **接入工程**。读 11、[资产清单](../06_Engineering_Audit/Asset_Migration_Inventory.md) 和 [历史施工规范](../03_Historical_Development/ACD-DEV-02_Foundation_Spec.md)。第 10 章是未来扩展，需要另行论证。

## 分章阅读

原料为 [ACD.md](../../Original/ACD.md)。区间包含原稿分隔符和导出界面残留。01 前的 AP 专题沿用 00 位置，原编号以 AP 记录。共 11 篇可辨识正文及 1 份缺章说明。下表沿原阅读顺序，在 05、07 之后另标插叙位置。

|读哪一章|原行|要带走的问题|
|---|---:|---|
|[ACD-00 · 一段素材为什么能有几种动作节奏](ACD-00_System_Introduction.md)|1–815|为什么沿用现有定义，直接播放还能否保留？|
|[ACD-01 · 从 Clip 到定义、分析与实例](ACD-01_Asset_Model.md)|816–1782|把 Clip、区间、分析和实例分别放在哪里？|
|[ACD-02 · 消费者绑定与动作权威](ACD-02_Consumer_Binding.md)|1783–2567|共用一组姿势的两招由谁决定节奏？|
|[ACD-03 · 七种时间怎样落到同一帧](ACD-03_TimeMap_TimeWarp.md)|2568–3757|如何处理速率、平台、暂停与有界反查？|
|[ACD-04 · 姿态标记如何给动作时间轴提供依据](ACD-04_Markers_ADTL.md)|3758–4962|素材语义怎样交给动作时间轴？|
|[ACD-05 · 根运动测量、独立轨迹与三轴编辑](ACD-05_Motion_Analysis.md)|4963–6119|如何从原始运动得到可编辑的独立计划？|
|[无章号的研究分流](../03_Historical_Development/Interlude_Research_and_Delivery.md)与 [DEV-00](../03_Historical_Development/ACD-DEV-00_Decision_Freeze_V1.0.md)、[01](../03_Historical_Development/ACD-DEV-01_Technical_Selection_V1.1.md)、[02](../03_Historical_Development/ACD-DEV-02_Foundation_Spec.md)|6120–9261|何处调整了早期建议，哪些决议仍需核实？|
|[ACD-06 · 步态、支撑脚与足部接触](ACD-06_Gait_Contact.md)|未见|缺少独立正文，哪些结论仍有后文旁证？|
|[ACD-07 · 从反向意图到支撑脚接管](ACD-07_Locomotion_Semantics.md)|9262–10524|为何反向输入不能直接决定身体旋转？|
|[诊断插叙](../03_Historical_Development/KV-DBG-00_Diagnostics.md)|10525–11426|如何从视频帧回到原始测量？|
|[ACD-08 · 从一条外来动画到可信的跨骨架素材](ACD-08_Import_Retargeting.md)|11427–12792|跨骨架之后还能相信哪些原始标注？|
|[ACD-09 · 同一姿态的两把时间尺](ACD-09_Editor_Authoring.md)|12793–13964|怎样在两个时间域同时定位一个姿势？|
|[ACD-10 · 哪一帧可以进入，哪一帧值得进入](ACD-10_Motion_Matching_Data.md)|13965–15559|如何区分可续播、可新入与可检索的采样点？|
|[ACD-11 · 从可编辑资产到可复现的播放版本](ACD-11_Compile_Cache_Migration.md)|15560–17201|改一条脚点时需要重建什么，旧动作会受影响吗？|

## 证据、路径与修订方式

- 正文为按研究问题重编的提议和分析。章末表格保留原始技术编号、测试项、DC 能力目标和行号，均按章定位。原文声称的历史测试只适用于当时的范围。主分支 [实测与阻塞](../06_Engineering_Audit/Baseline_Test_Report.md) 单列。文中公式复原以单位、端点和给定样例交叉验证，无法恢复的图与交互逻辑不作行为承诺。
- SOURCE 基准为 bc39889b5e898a4b29ac443392e8d474a5f25d40。KV/ 前缀相对于 Assets/Arpg/Code/Runtime/Presentation，Integration/ 前缀相对于 Assets/Arpg/Code/Runtime，ActionKineVanceBinding.cs 在其 Integration/Animation 下，Editor/ 相对于 Assets/Arpg/Code。SO_QuickJab 在 Assets/Arpg/Content/Characters/RobotExpressive，MotionIndex.csv 在 Docs/Testing/HumanoidMasks。
- ACD-R001…342 保留原编号，不能用后文历史分类反推缺章原句。核查时先看 [决议账本](../05_Decisions/ACD_Decision_Ledger.md) 和 [冲突处理](../05_Decisions/Decision_Conflicts.md)，再查 [来源注册表](../04_References/Reference_Links.md)。后续补充保留原件、定位受影响章节、补充更正理由与验收影响。
