# KV 研究范围功能核算

依据 [研究书 34971d3](https://github.com/anna1577623417/3D-ARPG-Template/tree/34971d30b4b18f55bcbd2ecb87c2680323b0250e/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook/01_Book) 的 27 章。01.01、01.02 是产品界限和参照来源，余下章节按可验收的能力拆分，合并重复叙述。含跨模块候选和远期产品化，未将研究提案升级为已批准任务。对象为候选分支源码，未计外部插件或研究原型。

每项等权，完整 1 分、部分 0.5、缺口 0。测试通过仅计完整项且有对应的本轮用例或自动回归核对记录。该估算衡量功能广度，无法推算工时或代码行数。下表的通过数以各行限定范围为准，部分项已有的测试不计入。代表用例可在 [EditMode](EditMode.xml)、[PlayMode](PlayMode.xml) 中检索。

|领域|总项|完整|部分|缺口|折算实现|已验收|
|---|---:|---:|---:|---:|---:|---:|
|图与播放|9|5|2|2|66.7%|5 (55.6%)|
|混合与姿态|8|4|0|4|50.0%|4 (50.0%)|
|移动与空间|8|2|1|5|31.2%|2 (25.0%)|
|动作与事件|9|6|1|2|72.2%|6 (66.7%)|
|编辑与诊断|8|4|2|2|62.5%|3 (37.5%)|
|高级与交付|6|1|0|5|16.7%|1 (16.7%)|
|总计|48|22|6|20|52.1%|21 (43.8%)|

|领域|章节|验收范围|代码|代表证据或缺口|
|---|---|---|---|---|
|图与播放|01.03|专用 Animator 独占与冲突拒绝|全|RuntimeBinding_WhenAnimatorHasLocomotionGraph_RejectsStartWithoutChangingPoseOrActionId|
|图与播放|07.01|自有图重复创建、停用与释放|全|PoseFade_RepeatedOwnershipCyclesReleaseAllGraphs|
|图与播放|02.01|单 Clip 播放、定位、末帧保持|全|Advance_WhenClipIsBound_SamplesAndHoldsEndPose|
|图与播放|02.01|同片重播及旧句柄失效|全|MarkedClips_WhenLoopingSeekingAndInterrupted_OnlyCurrentTargetEmits|
|图与播放|03.03|正向倍速和暂停恢复|全|MarkedPlayback_WhenSpeedChanges_ScalesPoseAndMarkerTimeTogether|
|图与播放|02.01|不可变播放计划与节点缓存|部分|ActionClipDefinition 和时间映射已分离，缺通用缓存|
|图与播放|01.03|外部图与 Controller 协作|缺|当前拒绝外部图|
|图与播放|07.01|对象池和 Domain Reload 两种模式|部分|停用重启已测，缺双模式和池化压力验证|
|图与播放|03.03|反向播放与逆向事件|缺|负速率不支持|
|混合与姿态|02.02|线性 CrossFade 与连续改选|全|CrossFade_WhenInterrupted_PreservesWeightsAndSampledPose|
|混合与姿态|02.02|角色进入、完成、取消与中途重入|全|CharacterFades_ReenterDuringRecoveryAndRejectStaleTicks|
|混合与姿态|02.04|非等距多点一维速度混合|全|MultiSampleBlend_CrossesUnevenThresholdsWithoutRestartingSilentClips|
|混合与姿态|02.04|中心加四方向混合|全|DirectionalBlend_WhenVelocityTurnsAndReverses_SamplesCardinalPoses|
|混合与姿态|02.04|自由二维布点插值|缺|仅固定方向|
|混合与姿态|02.03|带速度历史的惯性化及 Rebase|缺|当前只保留姿态权重|
|混合与姿态|02.06|上下身分层与骨骼 Mask|缺|单层|
|混合与姿态|02.06|加法层与 Hips 权重裁决|缺|未接入|
|移动与空间|02.05|不同片长的多样本触地同步|全|ThreeCycles_DifferentContactsAndLengths_SampleEachLogicalStrike|
|移动与空间|02.05|环形支撑判定与滑距累积|全|Observe_WhenFootDrifts_AccumulatesOnlyWithinSupport|
|移动与空间|02.05|起停、急转、脚锁与世界滑距闭环|部分|有相位和脚骨数据，缺实际移动反馈|
|移动与空间|03.01|跳跃起落与空中连续参数|缺|未接入|
|移动与空间|03.04|MotionProfile 与根位移提取|缺|根运动禁用|
|移动与空间|03.04|KCC 碰撞与实际位移反馈|缺|待跨系统|
|移动与空间|03.05|Flash 安全落点与一次性提交|缺|待跨系统|
|移动与空间|03.06|撞墙反馈与阶段切换|缺|待跨系统|
|动作与事件|03.02|可复用动作资产及第二动作实例|全|AuthoredActions_WhenChained_RestoreLocomotionAfterLastAction|
|动作与事件|03.03|时间积分、裁剪与零速段|全|SampleSeconds_AcceptsConstantRateAndHoldsThroughZeroRateSegment|
|动作与事件|03.03|跳帧、跨循环及静默 Seek|全|MarkedClips_WhenLoopingSeekingAndInterrupted_OnlyCurrentTargetEmits|
|动作与事件|04.03|淡出源抑制与目标事件交付|全|MarkedClips_WhenLoopingSeekingAndInterrupted_OnlyCurrentTargetEmits|
|动作与事件|04.03|多源脚步聚合与去重|缺|仅交付目标事件|
|动作与事件|04.02|动作中断、终态与回调连拳|全|CharacterPlayer_WhenCompletionStartsNextPunch_DisableAndDestroyPublishOnce|
|动作与事件|03.02|角色之间的实例隔离|全|RuntimeBinding_WhenTwoActorsShareAnActionId_UpdatesOnlyTheTargetBinding|
|动作与事件|04.01|SkillRoute、CFG 分支权威|缺|尚无技能路由|
|动作与事件|04.02|Timeline 与取消窗口配置|部分|已有主动取消和 Marker，缺窗口裁决|
|编辑与诊断|05.02|隔离场景采样、重建和清理|全|Preview_WhenRepeatedAndRejected_ReleasesScenesAndPreservesActiveScene|
|编辑与诊断|05.02|动作资产裁剪曲线预览采样|全|QuickJab_WhenPreviewed_SamplesCroppedWarpedPoseInIsolatedScene|
|编辑与诊断|05.02|Inspector 按钮、滑条与画面交互|全|待人工操作|
|编辑与诊断|05.04|角色实验、单步与双组姿态导出|全|CharacterPreview_BlendsGaitChainAndCancellation|
|编辑与诊断|05.04|实时过渡权重及角速度诊断|部分|有离线位移对照和实验权重，缺统一仪表|
|编辑与诊断|05.03|缩略图、事件轨道与节点制作|缺|未接入|
|编辑与诊断|05.01|UI Toolkit 图编辑与编译|缺|当前为 IMGUI|
|编辑与诊断|07.03|RenderTexture 缓存与重载回收|部分|已有 PreviewRenderUtility 清理，缺缓存压力测量|
|高级与交付|06.01|Motion Matching 姿态与轨迹特征|缺|未实现|
|高级与交付|06.02|数据库烘焙及参考搜索|缺|未实现|
|高级与交付|06.02|检索切换、回放与性能验收|缺|未实现|
|高级与交付|07.02|多角色 CPU、GC、内存预算|缺|生命周期测试不计性能验收|
|高级与交付|07.02|UPM 打包及干净宿主安装|缺|未实施|
|高级与交付|07.03|回归用例比对及交接证据|全|Regression.txt|
