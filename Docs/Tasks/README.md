# 任务索引
**下一阶段提案**　[KV 架构复核与移动、动作交接](KV-Architecture-Roadmap.md)。先执行 KV-ARCH-REVIEW-01～05，画出功能全貌并用现有入口尝试主路线。以整体功能为先，ACD-MOVE-66～70 暂缓。实施范围以复核和批准结果为准。

最近一批为 [ACD-MOVE-61～65](../Testing/ActionMarkerBoundary/README.md)。见 [Locomotion 交接](../Testing/LocomotionTurnCollision/README.md)、[ACD 读回](../Testing/ActionClipRoundTrip/README.md) 和 [ACD 重播与提示](../Testing/ActionClipReplay/README.md)。

| 编号 | 任务 | 状态 |
| --- | --- | --- |
| [INF-001](INF-001.md) | 云端研发基础设施初始化 | 本地交付，GitHub 发布及 Unity 验收阻塞 |
| [INF-002](INF-002.md) | Unity 6.7 引擎基线与工具链 | 云端升级验证，Codex Cloud 已验证；独立 Unity 测试 CI 为后续优化 |
| [KV LAYER-01～05](../Testing/UpperBodyLayer/README.md) | RobotExpressive 上身动作与下身步态独立播放，Codex 开发 | 云端回归通过，网格观感待验收 |
| [KV HUM-01～06](../Testing/HumanoidStride/README.md) | Codex · Starter Armature 人形重定向与网格预览 | 8 向独立跑步与上身挥击验证，连续转向及实机观感待验收 |
| [KV 三排混合测试](../Testing/ThreeViewBlends/README.md) | Codex · 前跑、后跑、跳跃与同一挥击逐帧对照 | 3 个 PlayMode 用例通过，MOVE 批次未启动 |
| [KV 临时右手道具](../Testing/CrystalHandProp/README.md) | Codex · Starter 水晶杖挂点、替换及网格对照 | 沙盒验证，正式道具层待设计 |
| [MASK-01～05](../Testing/HumanoidMasks/README.md) | Codex · 头颈归属、世界旋转对照、217 个动作编号 | 道具预览默认 02，04 仅实验，MOVE 暂停 |

### KV-K103 · 道具预览
基于 #45 在 AnimationLab 生成私有预制体，保留原轻击回归。默认头颈随移动，验证 K103 三种组合及右手槽位。回退至 b1e7c8e，移走本地输入即可。
完成 51c7d7f 的 [三组 K103 验证](../Testing/KnightRelease/README.md)。沿用 MASK-02，当前模型握姿冻结，MOVE 保持暂停。

### KV-K125 · 默认演示
基于 #46，将三组默认演示改为 K125，冻结既有槽位与 MASK-02。K103 独立回归，MOVE 仅规划。
[默认轻击验证](../Testing/DefaultLight/README.md) · [下一批 MOVE-01～05 计划](KV-MOVE.md)，待恢复。

### KV MOVE-01～05
按 [计划](KV-MOVE.md) 在 #47 上执行真实角色方向与打断验证，所有源素材留在忽略目录，回退点 3461612。
验证完成，见 [MOVE 实测](../Testing/ContinuousMove/README.md)。急反向姿态突变列为 P1，[MOVE-06～10](KV-MOVE.md) 待执行。

### MOVE-06～10 · 方向响应
基于 #48 的 c4e09be，按 KV-MOVE 计划在现有增强测试中对照四个时长和三种半速采样。保持生产接口与素材不变。MM 后续仅用小规模样本。

### MOVE-06～10 · 实验完成
[响应与斜向对照](../Testing/TurnResponse/README.md) · [MOVE-11～15 候选任务](KV-MOVE.md)。保持正式运行时不变。

### KV MOVE-11～15 · Codex
基于 #49 的 3429a04。仅扩展 MovementTests 的私有素材实验、KV-MOVE 和 Docs/Testing/MotionIntegration。验证起停、八向、点按和分层回归。正式接口与序列化不动，通过独立提交回退。
已完成[三组原地实验与回归](../Testing/MotionIntegration/README.md)，[MOVE-16～20](KV-MOVE.md) 待执行。

### KV MOVE-16～20 · Codex
基于 #50 的 f70fa88，仅扩展 MovementTests 与任务记录、Docs/Testing/ResidentGait。验证边界重建、半速八向、长停与点按。保持运行时和资产不变，独立提交回退。
已完成[九输入与待机验证](../Testing/ResidentGait/README.md)，[MOVE-21～25](KV-MOVE.md) 已规划。

### MOVE-21～25 · Codex
基于 #51 c688e8f，在 MovementTests 与 RobotExpressiveTests 对照采样开销、独立时钟、反向及回调抢占。仅更新测试、任务与 Docs/Testing/GaitCost，无生产或资产更改，独立提交回退。
完成[成本与接入评估](../Testing/GaitCost/README.md)，见 [MOVE-26～30](KV-MOVE.md)。

### MOVE-26～30 · Codex
基于 #52 f71f37f，限定在现有 MovementTests、任务文档和 Docs/Testing/IndependentGait。验证独立图、权重、反复变向、多角色与释放，正式 API、Prefab、主线不变，按独立提交回退。
完成[独立图验证](../Testing/IndependentGait/README.md)，[MOVE-31～35](KV-MOVE.md) 已规划。

### MOVE-31～35 · Codex
基于 #53 的 750e157，限定 MovementTests、RobotExpressiveTests、任务文档与 Docs/Testing/GaitLifecycle。验证同帧换主、回调重入、暂停恢复和回收计数。无正式接口或资产变更，按独立提交回退。
完成[生命周期和恢复验证](../Testing/GaitLifecycle/README.md)，[MOVE-36～40](KV-MOVE.md) 已规划。

### MOVE-36～40 · Codex
基于 #54 9d0d385，仅修改 MovementTests、任务与 Docs/Testing/HiddenActions。独立图验证不可见期间的逻辑、暂停和恢复。正式图与资产不变，按独立提交回退。
完成[隐藏动作验证](../Testing/HiddenActions/README.md)，见 [MOVE-41～45 后续计划](KV-MOVE.md)。

### MOVE-41～45 · Codex
基于 #55 ad87925，仅修改 MovementTests、任务与 Docs/Testing/ActionRecovery。独立图验证裁剪时间映射、多次替换与异常恢复。正式 API 与资产不变，按独立提交回退。
完成[恢复实验](../Testing/ActionRecovery/README.md)，下一批见 [MOVE-46～50](KV-MOVE.md)。

### MOVE-46～50 · Codex
基于 #56 b7b8d0a，限 MovementTests、任务和 Docs/Testing/Frustum。验证相机预测及动作恢复。按提交回退。
见[入镜恢复验证](../Testing/Frustum/README.md)和 [MOVE-51～55](KV-MOVE.md)。

### MOVE-51～55 · Codex
基于 #58，限 MovementTests、任务和 Docs/Testing/VisibilityGrace。延迟停采及耗时研究，按提交回退。
完成[延迟停采实验](../Testing/VisibilityGrace/README.md)，下一批见 [MOVE-56～60](KV-MOVE.md)。

### MOVE-56～60 · Codex
基于 #59，限 MovementTests、任务与 Docs/Testing/PoseReturn。固定时间宽限、分区恢复与多角色批量计时。按提交回退。
完成[分区恢复及多角色采样](../Testing/PoseReturn/README.md)，下一批见 [MOVE-61～65](KV-MOVE.md)。

### MOVE-61～65 · Codex
基于 #60，限 MovementTests、任务与 Docs/Testing/ResidentEntry。正式入口对照、非等间隔采样与接入草案。按提交回退。
完成[常驻入口与恢复对照](../Testing/ResidentEntry/README.md)，下一批见 [MOVE-66～70](KV-MOVE.md)。

### MOVE-66～70 · Codex
基于 #61，范围为 MovementTests、任务及 Docs/Testing/SupportReturn。支撑相和分段计时实验，按提交回退。
完成[近地腿恢复实验](../Testing/SupportReturn/README.md)，下一批见 [MOVE-71～75](KV-MOVE.md)。

### MOVE-71～75 · Codex
基于 #62，在 MovementTests 追踪图求值、验证同速相位与接招，报告 Docs/Testing/Evaluation。无资产和正式接口变更。全量回归，按提交回退。
完成[图求值与同速实验](../Testing/Evaluation/README.md)，下一批见 [MOVE-76～80](KV-MOVE.md)。

### LOC-MOVE-16～20 · 运动回执和姿态切换

[完成沙盒回执、转向选片和 Starter 同帧对照](../Testing/LocomotionTurnFade/README.md)。下一批接入跑中直线折返候选，以实测支撑窗、末端速度和足底漂移验证转向接跑，再推进 ACD。

### LOC-MOVE-21～25 · 跑中直线折返与接跑相位

[完成四种 Starter 折返样本的轨迹和入场帧对照](../Testing/LocomotionStraightTurn/README.md)。下一步给跑中折返配置可核验的接触窗，验证结合真实位移回执的可控路线，随后推进 ACD。视频先整段原速，再整段慢速。

### LOC-MOVE-26～30 · 真实碰撞回执与折返退场

[完成 Starter 转向碰撞、旧路线退场与重启验证](../Testing/LocomotionTurnCollision/README.md)。进入 ACD 基础批时先复用 ActionClipDefinition，验证 Clip、裁剪、速率与 Marker 的读回及运行绑定。接触数据先保留 Unknown，脚底与物理地面对齐留作独立验收。

### ACD-MOVE-01～05 · 资产读回与角色播放

[完成现有 ActionClipDefinition 的磁盘读回、预览模型选择和 Starter 刺拳 A/B](../Testing/ActionClipRoundTrip/README.md)。下一批用第二条已有动作验证配置复用和同片重播失效，再决定是否需要独立的源域事件和动作窗口。足部接触继续保留 Unknown。

### ACD-MOVE-06～10 · 两个动作的重播与提示时刻
Codex 基于 #75 的 e62eb1f，验证双动作复用、重播与重入、素材时间反查和 Starter 双拳。改动范围为既有动作入口、预览 Inspector、对应测试与本批证据。保持 SO 字段、公共接口和 GUID。按隔离复现、全量回归、私有模型对照顺序执行，回退用本批独立提交。

[06～10 证据](../Testing/ActionClipReplay/README.md)。下一批 11～15 先测 30/60/120 Hz，再测不均匀长帧、暂停恢复、裁剪边界与零速平台，最后用双拳复核交付误差。保留固定动作时间和跟随素材姿势两类需求，暂不扩 SO。

### ACD-MOVE-11～15 · Marker 精度与帧率
Codex 从 #76 的 20da68e 出发。既有 Inspector 增加可撤销的素材提示写入，测试覆盖 30/60/120 Hz、长帧、暂停和裁剪停顿，复测 Starter 两拳。限 Editor、测试和本批证据，不改共享资产、运行时、SO 格式或 GUID。可独立撤销本批提交。

[11～15 实测](../Testing/ActionMarkerPrecision/README.md) 已完成。下一批 ACD-MOVE-16～20 以独立实验验证素材窗口两端映射、长帧一次跨过整个窗口、暂停取消时退出、重播隔离和 Starter 双拳窗口对照。先复用点标记，评估缺口后再决定是否扩展 SO。

### ACD-MOVE-16～20 · 双标记窗口实验
Codex 基于 #77 的 0a7221b。沿用相邻的两个 Marker，验证编辑器成对写入、长帧跨越、暂停与终止、重播隔离及 Starter 双拳。限原 Inspector、测试及证据。无运行时或 SO 变更，独立提交回退。

[16～20 实测](../Testing/ActionSourceWindows/README.md)。下一批 ACD-MOVE-21～25 验证相邻窗口同刻交接、重叠窗口独立关闭、长帧有效区间、取消重入清理、Starter 双窗口对照。保持在独立实验范围。

### ACD-MOVE-21～25 · 相邻与重叠双窗口
Codex 基于 #78 的 6173f0b，限定既有 Inspector、动画测试程序集及证据。增加指定退出标记、独立实验接收方，按动作进度计算长帧覆盖，验证同刻交接、重叠、取消重入、Starter 双拳。无运行时、SO 或第三方资产迁移，按提交回退。

### ACD-MOVE-21～25 · 攻击与输入双窗口
Codex 基于 #78，[已完成双窗口对照及取消重入故障验证](../Testing/ActionWindowOverlap/README.md)。下一批 26～30 在测试程序集依次验证窗内单次锁存、窗外与边界输入、重复按键只消费一次、取消及换动作清空、Starter 按输入接第二拳与不接拳对照。未授权扩展 SO 或正式战斗系统。

### ACD-MOVE-26～30 · 单次输入与接拳
Codex 从 #79 的 51e8926 验证窗内记录、边界、重复消费、取消与切换，以及由测试按键驱动的 Starter 双拳。测试代码限现有 PlayMode 动画程序集，证据归入 Docs/Testing，私有角色另存。保留正式运行时、SO、GUID。以本批提交为回退单位。

[26～30 实测](../Testing/ActionBufferedInput/README.md) 已完成。下一批 ACD-MOVE-31～35 依次复现长帧漏按、按时间戳拆步、核对开闭边界、验证暂停取消与跨完成只消费一次、Starter 同时刻按键对照。仍限定实验，暂不新增正式输入系统或 SO 字段。

### ACD-MOVE-31～35 · 长帧内的按键时间
Codex 从 #80 的 8f99c47 在 PlayMode/Animation 的 ActionWindowProbe 和 ClipPlaybackTests 验证帧末误判、单个事件时间戳、半开边界、暂停取消与跨动作隔离。Starter 真实播放与回归证据进入 Docs/Testing，素材留在私库。保留运行时、SO、GUID，按本批提交逆序回退。

[31～35 实测](../Testing/ActionTimestampedInput/README.md) 已完成。下一批 ACD-MOVE-36～40 建议限定 PlayMode 实验，依次验证同帧多按、同刻排序与事件去重、乱序非法时间戳无部分推进、取消及接管时未处理输入的归属、Starter 首次按早再按准与重复按键对照。尚未批准正式输入契约。

### ACD-MOVE-36～40 · 同帧多按
Codex 基于 #81 的 7f91b96，限定 PlayMode/Animation 既有 ActionWindowProbe 和 ClipPlaybackTests。验证按键批次、事件去重、无效批次拒绝、动作归属及 Starter 对照。保留 Runtime、SO、资产和 GUID。证据归入 Docs/Testing，私有素材隔离。按本批提交逆序回退。

[36～40 实测](../Testing/ActionBurstInput/README.md) 已完成。下一批 ACD-MOVE-41～45 建议测刺拳接直拳的交接姿态、现有过渡参数短中长三档、拳峰时刻及伸展距离、足部与 Marker 一致性、Starter 直接切换与候选过渡对照。暂不将输入实验写入 Runtime 或 ACD 资产。

### ACD-MOVE-41～45 · 刺拳交接与过渡时长
Codex 基于 #82 的 91beb89。复用既有 ConfigureTransitions 与完成回调，先在 PlayMode/Animation 的 ClipPlaybackTests 核对静止角色的姿态继承。若证实旧图过早释放，仅修复 Integration/Animation/CharacterActionPlayer 的同步交接。对照 0、50、100、200 ms，记录角色姿态、拳峰、足部、Marker 与图释放，证据归入 Docs/Testing。私有模型隔离，保留 SO、运行时公开接口、输入逻辑和 GUID，按提交逆序回退。

[41～45 实测](../Testing/ActionPunchBlend/README.md) 修复静止角色完成回调中过早释放动画图。完整刺拳交接无需额外混合，裁剪实验以 100 ms 为候选。下一批 ACD-MOVE-46～50 建议依次验证混合中暂停恢复、取消退场、第三动作提前接管、旧标记隔离与动画图回收、Starter 连续中断对照。未更改默认时长。

### ACD-MOVE-46～50 · 混合中断与同步接管
Codex 从 #83 的 11e19b3 复用 CharacterActionPlayer 的 Cancel、Finished 和既有过渡。先在 PlayMode/Animation 的 ClipPlaybackTests 验证暂停、取消、连续接管、标记和动画图生命周期。只在已复现时调整 Integration/Animation 的静止角色交接，保持公开接口、SO、默认过渡和 GUID。Starter 采用隔离副本，证据归入 Docs/Testing。逆序按提交回退。

[46～50 实测](../Testing/ActionBlendInterrupt/README.md) 修复静止角色同步取消接管。下一批 ACD-MOVE-51～55 建议测无混合参考轨迹、混合末端速度变化、线性与缓入缓出实验、拳峰与足部偏差、Starter 同时刻对照。先在实验中验证，保留默认过渡。

### ACD-MOVE-51～55 · 混合曲线与腕部速度
Codex 从 #84 的 069e302 继续。复用 ClipPlayback、PlayMode/Animation 下的 ClipPlaybackTests，在 Editor 内按实例试验残余权重曲线。保留 Player、默认线性、公开接口、SO 和 GUID。以无混合为速度参考，检查混合末端、拳峰、足部、事件和暂停，Starter 隔离采集。证据归入 Docs/Testing，逆序按提交回退。

[51～55 实测](../Testing/ActionBlendCurves/README.md) 保留线性默认。下一批 ACD-MOVE-56～60 建议按顺序核对勾拳源时长与播放倍率、定位 300～333 ms 右腕高速段、对照原时长与 0.6 秒、复核标记与拳峰相对时序、输出 Starter 对照并决定是否调整单动作配置。

### ACD-MOVE-56～60 · 勾拳时长与标记
Codex 基于 #85 的 b248d1b，在 PlayMode/Animation 的 ClipPlaybackTests 补时长缩放回归，Starter 隔离对照源时长与 600 ms，测高速段、拳峰、标记及同相位轨迹。只改测试与文档，证据在 Docs/Testing，逆序按提交回退。

[56～60 实测](../Testing/ActionHookTiming/README.md) 暂留勾拳 600 ms 实验配置。ACD-MOVE-61～65 建议核对 clip.length 与整数帧时长、复现临界 Marker、对照不同步长、在 Starter 上比较 60% 前伸探针与实际交付、确定编辑器是否需显示帧偏差。未批准更改运行时时钟语义。

### ACD-MOVE-61～65 · Marker 的采样边界
Codex 基于 #86 的 9e72861，验证片长精度、边界事件、不同步长和 Starter 前伸。仅在 Editor/Animation 的 ActionClipDefinitionEditor 增加只读理想采样网格提示，覆盖同模块 EditMode 和 PlayMode 测试。保留运行时比较、SO 字段、现有写入方式与 GUID。Docs/Testing 留证，按提交逆序回退。

[61～65 实测](../Testing/ActionMarkerBoundary/README.md) 已有绝对采样网格提示，保持运行时严格比较。原建议 ACD-MOVE-66～70 暂缓，候选内容包括多频率并排预估、比较相邻浮点值、检查相邻窗口冲突、验证已有显式写入与撤销、用 Starter 复查拳峰及长帧。保持只读建议，未经批准不调整全局时钟。

### KV-ARCH-REVIEW-01～05、角色入口 06～10 · 一批十步
Codex 基于 #88 的 7da61f7，先查五组边界，再以同一入口核对运动回执、资产替换、两个节奏、非法配置和攻击恢复。限定现有测试和角色接线、Docs/Testing、任务与蓝图索引，隔离素材，不动 SO 字段、程序集、公共契约或原始资料。按提交逆序撤回。

[01～10 结果](../Testing/KvRouteEntry/README.md) · 下一批 11～20 按十步整合起停、相位和方向选择，原 21～25 保留至整体验收。

### KV 11～20 · 平地移动与方向交接
Codex 从 #89 的 ffec58f 执行用户授权的十步，按 WP04～06 在既有 AnimationLab 内实现内部路线选择与实移采样，PlayMode 复验，Docs/Testing 归档。依赖方向、序列化和产品接口不变，测试友元仅限现有 PlayMode 动画程序集。Starter 与受限素材在隔离工程使用。撤回本批提交恢复 #89。

[11～20 实测和剩余范围](../Testing/KvStrideRoute/README.md) · 下一批 21～30 接攻击交接、三条反例及主路线复演。收拳提前释放腿部仍为实验候选。

### KV · 跑步接缝和转向交接修复
Codex 基于 #90 ca307e2，暂停 21～30，按用户反馈检查旧片 26～30 s 与 37～41 s。限定 AnimationLab 内部、既有 PlayMode 测试及报告。验证同一输入下的六关节与双脚连续性，保留原始片和正式角色契约。按提交逆序回退。

[跑步跨圈与转向交接复查](../Testing/KvStrideContinuity/README.md) · 已提交对照实验，F171 与足底表现待人工复验。

### KV · Visual Debugger 滑步
基于 #91 ca85ce3，按用户指示独立检查 Starter 平地 Run 支撑期鞋底漂移与相位速度。仅改 Scripts、Docs 和私有复演附件，不修改运行角色或控制器。回退本次提交即可撤销。

[滑步检测与故障注入结果](../Testing/KvSlipDebugger/README.md) · 下一步复核脚底离地高度和右脚横向偏移。

### KV · Visual Debugger 路线检查
基于 #92 2bb9188。按用户指示定位悬空、拆分左右脚偏差，并在原路线复测起停与转向。限离线 Scripts、Docs 和私库隔离采集，保持运行时与资产不变。按提交逆序撤回。

[地面高度与移动路线复验](../Testing/KvGroundRoute/README.md) · 后续优先 F59 斜走混合、F347 急停。

### KV · 平地步态修复实验
Codex 基于 #93 9cb1bc4，按 WP04～06 与用户授权执行 10 Move。限 AnimationLab 内部、既有 PlayMode 测试、验证脚本和报告。私库同输入 Starter 对照，检查高度、支撑、步幅、方向、相位、急停入口与距离、两种转向及全回归。不改产品控制器、资源、GUID 或程序集。最多两次修复，逆序回退本批提交。

[十步实测](../Testing/KvPlantRoute/README.md) · 交接复核 F84～92、F347～349 和右折返峰值，暂缓晋升。

### KV · P0 21～30 同角色联合验收
Codex 从 #94 05abb62 按 WP07、08、10 复演。限原 AnimationLab、PlayMode 测试与报告，Starter、UAL 和 GASP 隔离采集。目标是同角色跑攻交接、反例、换片重启与跳跃边界。不修改公共运行时、SO 结构和素材。两轮修复上限，按提交逆序回退。

[21～30 联合验收](../Testing/KvRouteAcceptance/README.md) · 沙盒累计 8/10，下一批优先核对 ACD 现有字段与正式消费者，保留第 5、10 项未决。

### KV · Move 31～40 ACD 消费验收
Codex 从 #95 407b9fe 核对 ACD-R036～038、047、051 与现有角色入口，限定动画 PlayMode 测试与报告。测试替换、裁剪、停帧、标记窗口、中断及预览一致性。仅隔离工程采集 Starter，无序列化改动。两轮修复、120 分钟，按提交逆序回退。

[31～40 验收](../Testing/KvAcdConsumers/README.md) · 新增停帧改片回归，素材动作与标记时间错位可复现。下一批先验证反查和提示，不改 SO。

### KV 41～50 · 共享 Clip 与多角色隔离
按用户裁决，动作 Marker、时间轴、窗口及其反查统一留给正式 ADS，取代前批末尾的优先级建议。Codex 从 #96 6b3e08e 依 R041、045、049～051 做多角色共享 Clip、独立配置、取消与移动层验收。仅修改动画 PlayMode 回归和报告。素材隔离，不改 schema、公共接口或运行时，最多两轮修复、120 分钟，逆序回退。

[41～50 共享素材验收](../Testing/KvClipReuse/README.md) · 后续 51～60 优先多角色生命周期与资源占用，动作语义留给 ADS。

### KV 51～60 · 角色生命周期与开销
Codex 基于 #97 f675844。限既有动画 PlayMode 回归与验收报告。核对播放器创建、禁用、复用、销毁、共享素材、批量更新和资源释放。Starter 在隔离副本测量，不改正式池、资产或公共接口。两轮修复、120 分钟，按提交逆序回退。ADS 与 MM 继续后置。

[51～60 验收](../Testing/KvActorLifetime/README.md) · 生命周期回归通过，分配字节数和尖峰归因未确认。后续优先多角色可见性、更新频率和恢复策略验收，暂不扩展 ADS 或 MM。

### KV 61～70 · 可见性与更新频率
Codex 基于 #98 968f266。仅在 AnimationLab 增加内部采样策略与配套 meta，补充原 PlayMode 测试和报告。验证固定 60 Hz 输入、离屏宽限、回场、分组和攻跑恢复。隔离 Starter 实验，禁止降低逻辑时钟频率。公共接口、正式角色、ADS、MM 不动。两轮修复、120 分钟，逆序回退。

[61～70 验收](../Testing/KvPoseCadence/README.md) · 沙盒可见性与错帧复测通过，保留正式接线。下一批建议验证多相机、距离切档与近战升频。

### KV 71～80 · 动画联调与合并
用户授权 Codex 汇总 #98 以及后续 61～80 至 main 并打标签。以 864c4b5 为合并基线，在既有动画 PlayMode 测试验证三层和加法权重，隔离 Starter 联合演示，更新 27 章对照和版本说明。不得把测试原型标为产品能力。两轮修复上限，120 分钟。回退采用新 PR 撤销合并，不重写历史。

[71～80 联调与研究书对照](../Testing/KvAnimationCheckpoint/README.md)

### CMVP Phase A · ADS 验收与脚手架

[基线与证据](../Testing/CmvpPhaseA/README.md) · [复验命令](../Testing/CmvpPhaseA/VerifyArpg.md) · [后续任务](../Testing/CmvpPhaseA/Next.md)。独立验收工具候选，未批准正式 AD 资产迁移。

[P01 开发记录 · Starter 跑步出拳连续性与采集开销](../DevLogs/CMVP-P01.md) · [增量实测证据](../Testing/CmvpPhaseA/P01Evidence.zip)。待人工复核。

### CMVP P02 · 时间与资产边界

[Move 01～10 开发记录](../DevLogs/CMVP-P02.md) · [Move 11～20 计划及模型档位](../Testing/CmvpFit/Next.md)。隔离验证完成，正式迁移待审。

### CMVP P02 · 共享源与双层裁剪

[Move 11～20 开发记录](../DevLogs/CMVP-P02-Ranges.md) · [字段决议与复验](../Testing/CmvpFit/RangeDecision.md) · [下一批十项与档位](../Testing/CmvpFit/AfterRanges.md)。正式迁移待审。

### CMVP P02 · 双区间复验与执行身份

[Move 21～30 开发记录](../DevLogs/CMVP-P02-Review.md) · [执行身份与退出](../Testing/CmvpFit/IdentityReview.md) · [Move 31～40 与档位](../Testing/CmvpFit/NextReview.md)。隔离实测通过，采集开销待复测，P03 待审。

### CMVP · 角色身份与动作退出

[Move 31～40 开发记录](../DevLogs/CMVP-Identity.md) · [身份复验](../Testing/CmvpFit/IdentityChecks.md) · [下一批及档位](../Testing/CmvpFit/AfterIdentity.md)。代际保护缺口已复现，正式迁移待评审。

### CMVP · 动作制作到执行

[Move 41～50 开发记录与下一批](../DevLogs/CMVP-Author.md) · [制作实验](../Testing/CmvpFit/Authoring.md)。独立 .NET 已验证，Unity 授权受阻，原编号补跑。

### CMVP · 可撤销时长编辑

[Move 51～60 及 44～49 补验](../DevLogs/CMVP-Duration.md) · [预览对照方法](../Testing/CmvpFit/DurationEdit.md)。隔离样例通过，正式编辑器及人工验收待办。

### CMVP · 组合裁剪与预览一致性

[Move 61～70 及下一批](../DevLogs/CMVP-Timing.md) · [联合采样实验](../Testing/CmvpFit/Timing.md)。已验证隔离草稿、乱序查看与双角色播放。正式编辑器、代际保护和人工验收待办。

[CMVP · ADS 到 KV 的输入、角色与表现请求验证](../DevLogs/CMVP-Response.md)
