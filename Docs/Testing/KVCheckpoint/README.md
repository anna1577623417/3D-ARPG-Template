# KV 阶段验收与 Locomotion 交接

以 `73cec507389241f5f7d8ccb6bebe0ee459c78ce0` 为 KV 代码基线，合入原主线 `ff8f9255550600b119d6cf04c9dd3f4cadb6b221` 的知识库。测试候选为 `c5be42105207253591936bf6f7694185cef0e37d`。研究目录以主线 P01 ZIP 内 `01_Book` 为准，共 7 组 27 篇。ZIP SHA-256 为 `4764c6245a03c7a1a45e28a75c423fab440d9c27115178cf0a954b36c0115195`。研究书保留原有候选设计地位。[研究归档](../../../Knowledge/Research/Animation/KineVance/Archive20261205)

**主线功能开发暂缓。恢复顺序为增量整理新资料 → Locomotion 专项 → ACD 动画 Clip 定义。**

## 27 篇逐项盘点

「已验」表示章中核心能力已有可调用实现和测试。「部分」含正式子集或可运行实验。「研究」表示研究、外部领域或尚无对应交付。各章工作量不同，篇数不能换算为软件完成百分比。

| 章 | 题目 | 状态 | 实现和剩余边界 |
| --- | --- | --- | --- |
| 01.01 | 产品边界与历史起点 | 部分 | 已分开 Presentation、Integration 与 Gameplay Action。独立商业插件交付待验证。 |
| 01.02 | Animancer v8 源码研究边界 | 研究 | 作为参考证据，既有能力盘点未运行 Animancer，也未建立性能对比。 |
| 01.03 | 动画插件架构与 Graph 所有权 | 已验 | ClipPlayback 持有专用 Animator 的输出，角色级绑定有拒绝重复、停用释放及隔离回归。通用外部图互操作待验。 |
| 02.01 | Clip、AnimationPlan 与 PlaybackInstance | 部分 | 有单 Clip 播放、循环包装器、Seek、停止、速率、代次句柄和 ActionClipDefinition。通用计划和实例池未产品化。 |
| 02.02 | CrossFade、权重与连续中断 | 已验 | 有线性权重连续中断，以及按当前位置姿态淡变；验证旧输入退场和动作结束回移动态。骨骼速度另见 02.03。 |
| 02.03 | Inertialization、Rebase 与姿态历史 | 研究 | 当前有快照姿态淡变和离屏恢复实验。缺少含速度的姿态历史与惯性求值。 |
| 02.04 | 1D Mixer 与 2D BlendSpace | 部分 | 正式角色有多速度样本；KV 图有待机与四向接口。八向常驻与独立待机时钟已在实验中验证，仍待接入角色输入。 |
| 02.05 | 步态同步、停止与脚滑 | 部分 | GaitCycle 支持左右脚触地和离地映射；有 FootSlipAccumulator。Starter 路线已测左右片段和姿态选片。支撑脚驱动的决策及世界空间闭环待做。 |
| 02.06 | Layer、Hips 与逐骨骼 Mask | 部分 | 运行时支持移动底层加一层 AvatarMask。Starter 验了头颈随移动和 K125；通用多层、加法及逐骨骼权重编辑待做。 |
| 03.01 | 跳跃起落与空中参数 | 部分 | 单 Jump Clip 与攻击叠加有播放实测。Jump Start、Fall、Landing 分段及空中参数驱动待做。 |
| 03.02 | ActionData、AnimationBinding、外部 API | 部分 | ActionClock → ActionKineVanceBinding → CharacterActionPlayer 已接通，含完成、取消、接招与移动恢复。完整 ActionData/AD 资产契约待定。 |
| 03.03 | ActionClock、积分 TimeWarp 与事件跨越 | 已验 | 有速率积分、区间裁剪、暂停、末端 Marker 先于完成、跨循环事件和 Seek 静默。 |
| 03.04 | MotionProfile、Root Motion 与 KCC | 部分 | 私有 GASP 档案有位移曲线和原地/带根运动对照，当前调度使用原地 Clip。缺项目内世界根位移与 KCC 单一移动权威。 |
| 03.05 | Flash 与地形安全落点 | 研究 | 留给位移和碰撞系统，未见地形安全落点的端到端交付。 |
| 03.06 | 撞墙结束冲刺与阶段衔接 | 研究 | 现有动作终态可复用。撞墙回执、有效位移和技能跳阶段尚未接通。 |
| 04.01 | SkillRoute、SkillStage 与 CFG 权威 | 研究 | ActionClock 处理当前动作，尚无该章所述技能流程执行体系。 |
| 04.02 | ActionTimeline、Cancel Window、动画事件 | 部分 | 动作级取消和回调已测。可编辑取消窗口、战斗轨道及权威路由待做。 |
| 04.03 | Marker、脚步音效与混合去重 | 部分 | MarkedClipPlayer 验证同 Clip 重播失效、跨循环、Seek 及淡变期间只由当前目标交付。脚步混合去重尚无业务闭环。 |
| 05.01 | UI Toolkit 与节点图路线 | 部分 | 有 ClipPreviewWindow 和 ActionClipDefinition Inspector。节点图选型与正式创作工具待做。 |
| 05.02 | 隔离 Preview Scene、手动采样及释放 | 已验 | ClipPreviewSession 及其 EditMode 测试覆盖独立预览、采样和释放。 |
| 05.03 | 缩略图节点与事件轨道 | 部分 | 已有资源 Inspector 与预览抓手。节点缩略图、可编辑事件轨道和批量创作未交付。 |
| 05.04 | Animation Transition Lab 与图调试 | 部分 | AnimationLab 和 PlayMode 实验可输出网格、权重和过渡数据。统一交互式过渡调试器待做。 |
| 06.01 | Motion Matching 解决的问题 | 研究 | 有少量 GASP 研究输入与骨骼采样。当前按腿部姿态或固定版本切换，暂无在线 MM。 |
| 06.02 | MM 特征烘焙、搜索与施工路线 | 研究 | 特征数据库、标准化、搜索、查询裁决及端到端性能均未验收。 |
| 07.01 | Graph 生命周期、池化、Domain Reload | 部分 | 有解绑、重启、多角色隔离和实验性重复采样验证。通用池化、借用图、完整 Domain Reload 矩阵待验。 |
| 07.02 | 性能、UPM 产品化与许可 | 部分 | 已有 1/10/20 人等实验样本及许可记录。真实负载长尾、独立 UPM 安装、设备预算和资产商业许可仍需验收。 |
| 07.03 | Kernel 0.1 施工与验收 | 部分 | 已有 KV 基础代码、蓝图索引、原生 Unity 及 .NET 验证路径。独立 CI、设备验收和完整研究路线仍开放。 |

主要证据可从 [Starter/GASP](../GaspPlayback/README.md)、[动作交接](../ActionKineVanceHandoff/README.md)、[MOVE 实验](../../Tasks/KV-MOVE.md) 和 [KV 时钟](../KV-05/README.md) 定位。现有 `ActionClipDefinition` 可保存 Clip、动作时长、裁剪区间、速率与 Marker，Robot 有两份已配置资产。ACD 专项将审查和扩充该实现。

## 恢复施工顺序

1. **新资料到达后增量编修**。同一主题下独立保留原始批次与整理成果，已整理章节按稳定编号定点更新。核对旧结论、变更、来源与未决问题，再发布包含最新内容的完整整理 ZIP。
2. **Locomotion 专项**。在 Starter 上用有限样本覆盖 Run、Start、Stop、Turn、Pivot 和有实际左右差异的变体。Turn 按原地转身或移动转弯记录；Pivot 要验证移动中的制动、转向与重新加速。为每段记录左右脚触地、离地、支撑窗、根速和朝向，并区分源曲线、运动学估算与人工核对。至少跑 Idle → Start → Run → Stop → Idle、Run → Pivot → Run、Idle → Turn → Idle，以及左右支撑、打断和反向重输。比较过渡前后局部姿态、关节角速度、根速度、世界空间足底位移、响应时间及 K125 掩码回归。以数据复核足滑和过渡，不凭视频宣布通过。
3. **ACD 动画 Clip 定义**。复用现有 ActionClipDefinition，由 Locomotion 专项数据决定接触标注、入口/出口姿态、循环、速率、角色绑定等字段归属。保持动作时钟、游戏事件及移动权威边界。用第二个动作和真实资产预览验证制作流程。

此前 MOVE-76～80、正式八向接口、离屏优化、Motion Matching 与 UPM 交付均留在暂停点。Locomotion 开工以最新资料完成整理为触发条件。

## 合并候选验证

| 检查 | 结果 |
| --- | --- |
| Unity 6000.7.0b11 PlayMode，启用四个预览符号和本地合法测试输入 | PASS 146/146，退出码 0 |
| Unity 6000.7.0b11 EditMode，默认符号 | PASS 32/32，退出码 0 |
| .NET 8 NUnit | PASS 20/20，退出码 0 |
| 目录、GUID 和依赖门禁 | PASS，0 违规 |
| GitHub 独立 Unity CI 与设备验收 | 本地报告未覆盖 |

Unity 使用 `-batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode` 或 `EditMode`，分别保存 `-testResults` 与 `-logFile`。桌面渲染、实际手感、世界空间滑步及 KCC 碰撞均未在这次回归验收。本地 .NET 测试首次运行因沙箱禁用测试宿主的回环套接字而退出，开放所需网络权限后完整通过。合并时原主线只增加了 Knowledge 文件，与 Starter 候选相比，Assets、Packages、ProjectSettings、Dotnet、Scripts 和工作流内容一致。

证据文件包括 [PlayMode XML](PlayMode.xml)、[EditMode XML](EditMode.xml)、[.NET TRX](Dotnet.trx)、[Unity 采样和退出摘要](UnityMetrics.txt)、[目录门禁](Layout.txt) 和 [报告审计脚本自测](ReportAuditTests.txt)。测试候选之后只增加盘点文档和执行证据。
