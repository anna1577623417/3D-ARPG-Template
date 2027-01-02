# KineVance 专题 07：Motion Matching × Strafe × 新版 Gameplay FSM

> **v0.2 AI 工程实施增强版**：保留 v0.1 的研究内容与 ADR-050～059，在末尾增加数学推导、架构契约、代码级施工计划、测试与 AI 执行指令。新增章节属于独立设计方案，不等同于第三方框架现成 API 或通过 Unity 6.6 编译验证的代码。

- 日期：2026-11-29
- 修订：v0.2（算法与 AI 实施细化）
- 目标：Unity 6.6，KineVance 独立 Playables 动画框架 + ARPG Adapter
- 文档属性：**技术研究 / 新架构提案 / 非最终冻结规范**
- 上游：KineVance 01–10 轮研究、《ARPG FSM：旧项目源码复盘与从零重建参考 v0.1》（2026-11-29，审计提交 `f8f8a0693d9ab066f2dab88c8fc5316277f79d67`）
- 验证边界：外部资料核验 + 上传的 Animancer Pro v8.0.0 包目录检查 + 旧 FSM 报告原文读取。未在 Unity 6.6 编译或 Profile Motion Matching。

## 1. 执行摘要

Motion Matching（MM）并不是专门解决 Strafe 腿部脚滑的算法，而是**根据当前姿态和未来轨迹，从动画库中选择最合适的动作帧**的一类数据驱动动画技术。它可显著改善任意方向启动、停止、转向、反向和连续动作衔接；但不能凭空产生缺失的动画，也不直接处理接触脚锁定、地形适配、步幅匹配、KCC 碰撞和 Gameplay 行为权限。

**建议**：KineVance 核心保持 **AnimationPoseProvider / LocomotionPoseSelector / PoseTransition / PoseCorrection** 的可替换结构；第一版保持 BlendSpace + 相位协调 + IK + 过渡；随后开发小范围 Pose-Matched Start/Stop/Pivot；最后再增加可选的完整 Motion Matching 数据库与检索模块。大多数强约束 ARPG Attack、Dodge、Skill 仍由 ActionData 的 AnimationBinding 和 ActionClock 控制。

## 2. 数据与职责分层：与新 FSM 研究统一

旧 FSM 文件事实 [F]：纯 C# 状态机简单，复杂度主要集中在 1398 行 PlayerActionState、630 行 PlayerLocomotionState 等；转换提交权分散；同状态 ForceChange 可能因只比较对象引用导致状态事件观察不完整。文档为旧系统事实复盘而非新版规范。

建议 [P]：

```text
Input / AI / Replay
 → Intent / FrameSnapshot
 → Gameplay FSM (Free / Executing / Traversal / Disabled；候选状态)
 → ActionSession + CFG/Route (唯一流程仲裁者)
    ├── ActionClock、Hit、Cancel、Flash、MotionProfile
    └── Animation Binding / Layer 权威策略
 → Motor/KCC (速度、接地、碰撞，真实位移权威)
 → KineVance Adapter (不直接引用 Gameplay 类)
 → Locomotion Pose Selection (BlendSpace / Phase / Optional MM)
 → Action Pose Playback (ClipRange / TimeWarp)
 → CrossFade / Inertialization / BoneMask
 → Stride/Orientation Warping, FootLock, IK
 → Final Pose + Presentation Markers
```

MM 的切换（Clip A 0.37 秒 → Clip B 0.19 秒）不应使 Gameplay FSM 产生一次 `Change`。查询、姿态转换和玩法转换属于不同粒度。旧的 Gameplay 主状态 `Locomotion/Airborne/Action/Dead` 也不能与新版候选状态直接混同。

### 2.1 场景选择

| 情形 | Gameplay | 动画推荐方案 |
|---|---|---|
| 无锁定自由走跑 | Free | Base Loco：BlendSpace 或 MM |
| 锁定敌人的 Strafe | Free | FaceYaw 与 MoveVelocity 分离；有左右侧移、后退、启动/急停动画；Phase/MM |
| 原地转身 | Free | Turn-in-Place / RootYawOffset + FootLock；MM 仅可辅助匹配 |
| 上半身移动射击 | Executing | Loco 仍驱动下肢；Action 层覆盖上肢；需检查 Hips、Mask、IK |
| 全身攻击/闪避/跳跃 | Executing/Traversal | Action AnimationBinding、ActionClock，通常禁止任意 MM 选择覆盖关键姿态 |
| 动作结束返回移动 | Executing → Free | 当前下肢姿态 + 运动目标驱动 Reentry Pose Select，短过渡 / Inertialization |
| 受击/击飞/死亡 | Disabled/Executing 候选 | Gameplay 优先；选择特定反应 Clip；MM 不裁决受击 |

## 3. Strafe 脚步异常的五类根因

1. **方向素材不覆盖**：后退/左移/右移靠前进动作强行旋转；MM 能选择素材但不能创造缺失动作。
2. **脚步相位不一致**：当前左脚落地时切到右脚落地的循环；Phase Matching/Pose Matching 是更轻量的专门方案。
3. **角色速度与动画步幅不匹配**：KCC 的真实速度不同于动画原始速度；Stride Warping（必要时调播放速率）解决。
4. **触地后脚掌仍平移**：Foot Lock 将触地脚绑定到世界空间并用腿 IK 调整；MM 不能严格保证。
5. **ActorYaw 瞬时变化**：Strafe FacingYaw 与 Movement Heading 混同，导致脚拧、骨盆跳；Orientation Warping / Turn-in-Place / RootYawOffset + 角色朝向策略解决。

UE 官方 Lyra 示例还组合了 Distance Matching（起步停止）、Stride Warping（速度匹配）、Orientation Warping（四方向 Strafe 补角度）、Turn-in-Place、Mask 与 Animation Layers，而不是一种 MM 算法通吃。

## 4. 核心数学：Pose Search

将当前查询特征记为：

`q = [p_current, v_current, feet_contact, future_position_offsets, future_facing, gait_tags]`

离线动画数据库条目 `i`：

`f_i = [p_i, v_i, contact_i, future_trajectory_i, facing_i, tags_i]`

概念性评分：

`Cost(i) = wp ||p-p_i||² + wv ||v-v_i||² + wt Σ||trajectory(tk)-trajectory_i(tk)||² + wf FacingError + wc ContactMismatch + ws SwitchPenalty`

查询前应进行**硬性过滤**：骨架兼容、步态标签、武器姿态、当前 Grounding、跳跃/攻击许可等。代价最低并不代表可执行 Gameplay Action。

关键点：当前姿态约束让切换更连续；未来轨迹约束让动作符合意图；二者冲突时需要可解释的权重策略和切换门槛。

**避免每帧无意义换 Clip**：持续播放候选有继续播放偏置，设最小切换收益 `min_gain`、搜索节流、滞回及相位门槛；并对真正方向反转允许更高响应优先级。

### 4.1 Strafe 预测轨迹

- 当前前向 `F = ActorFacingYaw` 与水平速度 `v` **分别保存**。
- 输入方向转换到角色朝向空间：`v_local = inverse(F) * v_world`，例如左移可为 `(-1,0)`。
- 对过去速度、当前真实速度与未来短期轨迹分别编码，不要简单用当前输入代替过去运动。
- 未来轨迹应来自 Motor/移动意图、加减速约束；在靠墙时依据最近碰撞及可行走速度作约束，不能始终预测冲进墙体。
- KCC 为最终实际位移权威。与数据库中的 root 轨迹不一致需要 Stride/FootIK/根视觉偏移修正。

## 5. 与 MotionProfile 的兼容

MotionProfile 的 X/Y/Z 累计位移 `D(u)` 仍由 ActionClock 驱动，增量为 `D(u1)-D(u0)`，经 Motion Coordinator 和 KCC 求解。MM 的动画库根轨迹可以**离线作为匹配参考**，而不直接驱动 Actor Transform。

如果动画是 In-Place 而缺少根轨迹，需要提供导入源的 RootMotion 特征、移动速度元数据或者由 MotionProfile/样本轨迹推导训练特征；不要让零根轨迹条目参与期望高速前进的查询并期待搜索自然成功。

ActionData 的 ClipRange、Duration、RateShape、事件 Marker 保持 AnimationBinding 权威。MM 只能在明确允许的 Locomotion 动画域中进行候选搜索；不能替代攻击命中和取消时间轴。状态机与 CFG 的重入/提交预算仍由 Gameplay 管理。

## 6. 动画事件与足部相位

- ClipMarkerTrack：LeftFootContact / RightFootContact / ToeOff，按 Clip 原始采样时间保存。
- LocomotionSelection：输出主导片段、当前帧、可选镜像、接触脚状态和 gait phase；混合多个 Loop 时避免两套脚步事件重复发声。
- FootLock：有接地前置条件，维护世界接触锚点，转换/取消时解除/转移；IK 层参考 Grounding/Slope。
- 音效 Presenter：根据接触脚的世界坐标查询地面材质，通知 SFX/VFX；不由 Motion Matching 内核直接播放音效。
- `SeekPose` 是纯视觉随机访问，不应自动触发接触事件；`Advance` 才允许区间事件求值与去重。

## 7. KineVance 结构提议（先定契约，不冻结字段）

```text
KineVance.Runtime
  Core: AnimationGraphOwner, PlaybackInstance, AnimationPlan
  Locomotion:
    ILocomotionPoseProvider
    BlendSpaceProvider
    PhaseMatchedProvider
    Optional MotionMatchingProvider
  Selection:
    PoseCandidate / PoseSelectionResult / PoseQueryContext
    DatabaseFilters / ContinuingPoseBias / SelectionDiagnostics
  Correctives:
    StrideWarp / OrientationWarp / FootLock / IKAdapter
  Timing, Mixing, Events, Transition

KineVance.Editor
  PoseDatabaseBaker
  AnimationPreview / PoseSearchInspector
  CharacterTrajectoryVisualizer
  FootContactAuthoring / SelectionReplay
```

概念接口：`SelectPose(in Query, in Context) -> SelectionResult`。输出 `Clip + StartTime + Confidence/Cost + Mirroring + Style`，随后依旧由 KineVance Playables 组件实现播放与 Fade。接口不依赖 `ActionData`、`Player`、`CFG` 或 `KCC` 具体类。

## 8. 三阶段落地路线

### Stage A：低风险视觉质量基线（优先）

`2D BlendSpace + GaitPhase + Marker/Synchronization + Start/Stop Clips + Distance Matching + Short Fade/Inertialization + Foot Lock + StrideWarp + OrientationWarp`。

要求严格记录 Strafe 急转、脚滑、脚接触错误率。不依赖大型 MotionMatching 数据库。

### Stage B：小型 Pose-Matched Transition（推荐作为首个搜索实验）

- 数据库只包含起步、急停、180° 转向、左右脚起步，数段短 Clip。
- Editor 烘焙当前脚部位置/速度、骨盆/朝向、接触相位和未来 0.2–0.5 秒轨迹。
- 角色 `Free` 内检测需求变化，查询较合适的入口 `ClipStartTime`；通过现有 PlayableGraph 和 Fade 播放。
- 配置低于预设改进阈值时返回常规 BlendSpace，不强制 MM。
- 不直接驱动 KCC；调试窗口记录每次候选分数、最终状态、接地与脚滑。

### Stage C：可选完整 MM

- 单独 UPM 扩展程序集：`KineVance.MotionMatching`。
- 大规模 PoseSearch Database 与归一化特征；粗筛/索引/Burst Jobs/缓存/可解释搜索诊断。
- 候选数据集按 Locomotion Style、Weapon、Grounding、速度组限制；允许 AI/NPC 仅用轻量模式。
- 环境感知扩展考虑障碍物、狭窄空间和动态 Agent，但不是基础依赖。
- 明确动画资产许可和内存预算；商业插件不能随意捆绑第三方 MoCap 数据。

## 9. 本轮 ADR 候选

| ADR | 结论 | 状态 |
|---|---|---|
| ADR-050 | MM 是可选的 LocomotionPoseSelector，不是 Gameplay FSM | 建议确定 |
| ADR-051 | FaceYaw 与 MoveDirection 独立输入、分别建模 | 建议确定 |
| ADR-052 | Pose Selection、Transition、Correction 分离 | 建议确定 |
| ADR-053 | 第一优先级修复 Strafe 相位与脚滑，不直接全面 MM | 推荐 |
| ADR-054 | ActionData/ActionClock 仍拥有技能动画播放语义 | 延续已有原则 |
| ADR-055 | 运动预测基于 Motor 期望/可达性，KCC 仍位置权威 | 候选 |
| ADR-056 | 数据库可选且离线烘焙、运行时只读 | 候选 |
| ADR-057 | 真实 Foot Contact Marker 与音效去重和 Foot Lock 协同 | 候选 |
| ADR-058 | 反向、急停、跳停优先采用小型 Pose-Matched Entry 实验 | 推荐 |
| ADR-059 | CFG/Route 只决定 Action，MM 不提交战斗阶段 | 建议确定 |

## 10. Unity 6.6 实验矩阵

| Case | 场景 | 核心指标 |
|---|---|---|
| MM-01 | 锁定 Strafe 左右快速切换 | 支撑脚切换、脚滑累计距离、骨盆角速度 |
| MM-02 | 原地 180° 反转 | 脚部穿插、姿态跳闪、输入到响应延迟 |
| MM-03 | 左右脚不同相位起步 | 比较手工 Start Clip、PhaseMatched、MM |
| MM-04 | 慢速 Backpedal → 快速 Forward | 足部 Contact 事件唯一、步幅误差 |
| MM-05 | 靠墙加速/停止 | 期望轨迹与真实碰撞修正差值 |
| MM-06 | 上半身射击 + 下半身 Strafe | Hips/Mask/FootLock 兼容，无腰部错位 |
| MM-07 | 全身 Attack 结束转 Run | Action 回 Loco 的入口姿态、运动连续性 |
| MM-08 | 同一 Clip 的 ActionBinding 与 Loco 数据库共存 | 事件游标和 TimeWarp 不互相污染 |
| MM-09 | 动态攻速/暂停/Seek | ActionClock、局部 AnimationTime、MM 搜索时钟无错位 |
| MM-10 | 8/32/64 角色 | 热路径 CPU/GC、数据库内存、Burst Jobs 性能 |
| MM-11 | 轨迹方向与角色面朝方向分离 | Strafe 左/右/后退选择语义正确 |
| MM-12 | 低质量动画数据库 | 可解释回退、不会强制选择错误脚步 |

## 11. 资料及证据

### 个人工程源

- `ARPG_FSM_旧项目复盘与从零重建参考_v0.1.md`，已通过当前 Library 重新读取；审计提交 `f8f8a0693d9ab066f2dab88c8fc5316277f79d67`，v0.1 明确不是新框架最终规范。
- `/mnt/data/Animancer Pro v8.0.0.unitypackage`：此轮检查包内 `pathname` 索引，没有名为 MotionMatching / PoseSearch 的专项模块；Animancer 的 Mixer 和 Clip/State 体系可用于播放搜索出的动画，但不能据此声称已包含完整 MM 引擎。

### 官方与开源资料

- Unity Kinematica 早期技术概览（运动匹配和未来轨迹）：https://docs.unity.cn/Packages/com.unity.kinematica@0.5/manual/Overview.html
- Epic Game Animation Sample（动画数据库、Pose History、Chooser 分层）：https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine
- Epic Lyra（Distance Matching、Stride、Orientation、Turn）：https://dev.epicgames.com/documentation/en-us/unreal-engine/animation-in-lyra-sample-game-in-unreal-engine
- Epic Pose Warping：https://dev.epicgames.com/documentation/en-us/unreal-engine/pose-warping-in-unreal-engine
- Ubisoft La Forge Learned Motion Matching（MM 资源代价及 FootLock）：https://www.ubisoft.com/en-us/studio/laforge/news/6xXL85Q3bF2vEj76xmnmIu/introducing-learned-motion-matching
- Unity 可运行 MM 开源参考 MIT：https://github.com/JLPM22/MotionMatching
- 环境感知 MM，SIGGRAPH Asia 2025，Unity 6.2 实测项目，MIT：https://github.com/UPC-ViRVIG/Environment-aware-Motion-Matching
- Kinema 开源 Unity 项目，Burst/PoseDatabase/FootPhase 的 README：https://github.com/Nekuzaky/kinema-motion-matching
- Epic Motion Matching Debugger（候选排名、得分与回放）：https://dev.epicgames.com/documentation/en-us/unreal-engine/motion-matching-debugging-in-unreal-engine

**验证声明**：上述第三方库的 README 功能为维护者公开陈述，不能视为已在 KineVance 的 Unity 6.6 基准平台实测；论文样例在 Unity 6.2 测试，不证明 6.6 无修改兼容。


---

# 第二编：核心技术精讲（设计深化）

## 12. 首先解决术语误用：六个看似相近的技术并不是一件事

| 名称 | 输入 | 输出 | 关键问题 | 不负责 |
|---|---|---|---|---|
| Motion Matching（MM） | 当前姿态、轨迹意图、环境/语义约束 | Clip ID + 选中采样时间 | 从数据库选什么姿态 | 不决定 Gameplay 权限及最终位移 |
| Pose Matching | 当前姿态、目标候选集合 | 对应姿态入口时间 | 突然切换时从哪一帧切入 | 不需要完整未来轨迹 |
| Phase Matching | 左/右脚接触、步态相位 | 等价循环相位/偏移 | 不要在错误的步态阶段切入 | 不解决速度与步幅匹配 |
| Distance Matching | 预计剩余运动距离/停止距离 | AnimationClip 采样相位 | 起步/急停步伐与剩余距离对应 | 不解决撞墙权限 |
| Stride/Orientation Warping | 实际速度、移动/朝向差 | 修改后的腿部/骨盆等姿态 | 步幅、运动方向/腿方向不一致 | 不能生成缺失动画 |
| Foot Lock / Foot IK | 脚接触、支撑点、地形 | 地面约束后的脚与关节姿态 | 支撑脚的世界滑动和接地高度 | 不搜索下一段动画 |

**设计含义**：KV 不创建一个包揽上述功能的 `MotionMatchingController`。搜索、过渡、姿态修正、实际移动四个阶段有各自清晰的可测试契约。MM 甚至可以完全禁用，其他功能仍可工作。

### 12.1 Strafe 的具体难点

世界位置 `P_world`、身体朝向 `Yaw_actor`、移动方向 `Heading_move`、面向敌人的 `Facing_target` 需要分开。锁定模式中 `Yaw_actor ≈ Facing_target`，而 `Heading_move` 可以任意变化。此时一个角色可能“朝北、向西运动”；搜索特征必须在明确的朝向局部空间中编码，不能直接用世界坐标或简单的 `speed` 替代方向。

常见失败实例：角色从右脚支撑状态瞬时输入左移，普通 Strafe BlendSpace 选择的左移循环中左脚恰好处于支撑。两个动画姿态混合会让脚在地面交叉或滑动。MM 能在存在合适样本时挑出“右脚支撑、准备左迈”的时刻，但还应通过 Foot Lock、IK 及姿态过渡补救剩余不连续。

**MotionProfile 不是 Motion Matching**：本文专用缩写 `MP` = 你现有的 X/Y/Z 位移曲线系统；`MM` = Motion Matching 动画搜索。它们只通过只读运动上下文协作。

## 13. MM 搜索问题的标准数学建模

### 13.1 时间与坐标：必须在第一天统一

设计概念：

- `t`：现实/固定逻辑运行时刻；单位秒。
- `Δt_logic`：游戏逻辑调度步长，由上层 FrameStep 注入；不是在库内部读取 `Time.deltaTime`。
- `t_clip`：被搜索动画 Clip 自己的采样时间，单位秒。
- `u_action`：技能归一化时间 `[0,1]`，与 MM 查询没有自动等价关系。
- `R_actor`：角色水平面 FacingYaw；`R_actor^-1` 将世界矢量投到角色本地空间。
- `R_pose`：被烘焙动画帧的根朝向。
- `p_foot,local`：以根朝向坐标系表示的脚相对位置（米）。
- `v_foot,local`：对应脚相对位置的时间导数（米/秒）。
- `trajectory(k)`：未来第 k 个采样时刻的位移/朝向（相对于当前参考帧/角色）。

**严禁**某些特征用世界坐标、某些特征用局部坐标，却依靠数值归一化遮掩错误。导入坐标系、角色 Facing、根节点、轴向以及单位换算必须有显式约定。

### 13.2 数据库第 i 行的特征向量

一个示例 `FeatureSchema`：

```
Pose:
  LeftFoot.LocalPositionXZ         2
  RightFoot.LocalPositionXZ        2
  LeftFoot.LocalVelocityXZ         2
  RightFoot.LocalVelocityXZ        2
  Pelvis.LocalVelocityXZ           2
  FacingAngularVelocity            1
Trajectory @ +0.20s:
  RootDisplacementXZ               2
  FacingDirectionXZ                2
Trajectory @ +0.40s:
  RootDisplacementXZ               2
  FacingDirectionXZ                2
------------------------------------
示意合计                            19 floats
```

数目仅作为首个实验的 **示例 Schema**，不是行业统一标准。我们暂时不将 BoneRotation 全量纳入，因为会放大维度、姿态索引规模和复杂度。若左右脚位置接近，但膝盖/骨盆姿态不合理，再逐步增加额外关节信息。

单个样本还必须存元数据：`ClipId`、`SampleTimeSeconds`、`Loop`、`GaitTag`、`AllowedEntry`、`ContactL`/`ContactR`、`AssetGuid`、`SchemaVersion`、`Mirror`（若实际有镜像支持）。

**姿态向量与搜索元数据分开存储**。静态 Meta 用于候选过滤，连续 float 特征用于代价计算。不要在热路径查询 `AnimationClip` 的名称或从 SO 字符串生成 Tag。

### 13.3 数据库在离线烘焙时采样哪些内容？

假设 Clip 长 1.0s，数据库采样率 30Hz，可以从若干时间点生成行：

```
Clip: Run_Left
Time 0.000 --> sample 0
Time 0.033 --> sample 1
Time 0.067 --> sample 2
...（实际末端包含策略由 Baker 统一规定）
```

对每个时间点：

1. 使用隔离预览角色（已建立的 `KVIsolatedPreviewSession` 理念）对 Clip 进行指定时间采样。
2. 提取骨盆、左右脚等预设关节的根相对位置。
3. 用中心差分估算骨骼速度，边界使用前/后差分或跨 Loop 取样。
4. 对未来 `+0.20s/+0.40s` 计算根相对位移和 Facing。不能通过简单相加每帧**局部位移方向**得到世界轨迹而忽略旋转。
5. 若来源是 In-Place 动画，则根轨迹为 0，须显式给定轨迹源（原始 MoCap / ReferenceRootCurve / 运动元数据），否则速度很高的样本应视作不满足完整 MM 条件。
6. 读取/推导接触脚标签；接触事件可由编辑器标注，不应完全依赖脚 Y 高度。应组合低足部速度、近地距离、时序滞回，并允许作者修订。
7. 跳过被标记的 `ExcludeFromSearch` 片段；保留 `NoJumpEntry` 片段作为正常连续播放可经过的帧，但不可作为搜索新入口。
8. 写入规范化前的原始特征、索引/元数据、原始 Clip Asset GUID、生成设置哈希。

**数据库采样率 ≠ 原动画帧率**：例如导入的动作 60fps，特征数据库可以 30Hz 查询。播放动画时依旧通过 `AnimationClipPlayable` 在实际秒数上连续采样，不能错误把数据库帧索引视为 Unity 动画的 60fps 帧号。O3DE 的 MM 文档也明确区分这两类采样率。

### 13.4 规范化与权重

米、米/秒、角度以及离散脚接触布尔值具有不同量纲，不可直接做朴素欧氏距离。建议首版：

\[
 z_{i,j}=\frac{f_{i,j}-\mu_j}{\max(\sigma_j,\varepsilon)}
\]

\[
 z_{q,j}=\frac{q_j-\mu_j}{\max(\sigma_j,\varepsilon)}
\]

权重后的得分：

\[
 C_i =\sum_{j=1}^d w_j(z_{q,j}-z_{i,j})^2 + C_{\rm tags}+C_{\rm contact}+C_{\rm switch}+C_{\rm history}
\]

- 均值/标准差仅由**烘焙的训练数据库**统计，并且连同 SchemaVersion 一起持久化；运行时查询不能按当前帧重新计算均值/标准差。
- 接近常量的特征使用 `epsilon` 处理并诊断警告；不能因为标准差接近 0 产生无限成本。
- 朝向的周期性使用单位向量、`sin/cos` 或 wrap-angle 差，不能用 179° 与 -179° 的直接差值。
- 语义类硬限制优先用过滤：例如 `GroundedOnly` 与 `Airborne` 不在同一个合法候选组，而不是试图通过一个巨额软权重来劝退。
- 如果骨骼长度、比例不同，脚部位置特征受角色身材影响：首个实验只支持同一 Rig 的一组 Clip；未来跨角色必须有骨架兼容策略或归一化尺度。

### 13.5 继续播放与重选的代价

不能每个逻辑帧只返回 `min C_i` 就立刻跳播。设 `candidateCost` 为新候选代价，`continuingCost` 为继续当前 Clip 下一时间的代价。只有在以下条件成立才切换：

\[
 C_{\rm candidate} + h < C_{\rm continuing}
\]

其中 `h` 是“新候选必须改善的最低收益”。它可与 `MinSearchInterval`、短时间重选黑名单、继续播放 Bias、明确的方向骤变强制查询策略一起工作。

**注意 Bias 符号约定**：本文为了直观统一定义 `C` 越低越好，负 `ContinuingBias` 表示鼓励继续播放；不同第三方实现可能采用不同字段符号。Epic 官方 Pose Search 的 Continuing Pose Cost Bias 就是可以正负调整的量，另外还有 `Exclude From Database` 和 `Block Transition` 等区间语义。严禁 AI 直接复制字段名字却反向实现符号。

### 13.6 单调性与相位连续性不是一回事

正确的 MM 搜索可能跳到新 Clip 的 `0.37s`，这意味着新 Clip 内时间从 0.37s 正向连续推进，但上一 Clip 可能位于 `0.81s`；**跨 Clip 的绝对采样时间不要求单调**。正确要求是：

- Gameplay 逻辑时间单调/受暂停与回放协议约束；
- 当前 AnimationPlaybackInstance 的局部 Clip 时间语义清晰；
- Pose Transition 能从旧姿态平稳衔接到新姿态；
- FootContact 不漏发、不因叠加两个 Clip 的 Marker 而重复触发；
- 旧 PlaybackInstance 的 Marker 游标不能污染新实例。

这与 ActionData 的 `F(u)` 积分 TimeWarp 完全不同：`F(u)` 用于由明确 ActionDuration 控制的 Clip 片段，MM 的检索入口时间由搜索结果决定。两者不能直接合并成同一条时间轴。

## 14. Trajectory Prediction：动作数据还不够，未来运动意图如何计算？

### 14.1 输入轨迹不是一串“未来按键”

MM 的未来路径应该是 Motor 能**合理达到**的预测，而不是简单将输入方向乘最大速度；特别是 KCC 发生墙体接触、角色在加减速、角色锁定目标 Strafe 时，输入意图和可达运动差异很大。

一个最小、可解释的预测器可以采用指数接近期望速度的模型：

\[
 \mathbf v_{k+1}=\mathbf v_k + \operatorname{clamp01}(a\Delta t)\,(\mathbf v_{\rm desired}-\mathbf v_k)
\]

\[
 \mathbf p_{k+1}=\mathbf p_k+\mathbf v_{k+1}\Delta t
\]

这里 `a` 是响应速率（非直接 m/s² 物理加速度）；如果希望使用物理限制加速度，应改为 `MoveTowards(v, desired, a_max Δt)`。两者不能混用单位。

对锁定 Strafe：

```
FacingYaw    = face target policy output
MoveVelocity = input requested movement solved by Motor
LocalMove    = InverseYaw(FacingYaw) * MoveVelocity
Trajectory   = predict positions & facing at t+[0.2,0.4] seconds
```

若预期撞墙：首版至少使用近一帧真实运动阻断事实限制预测速度；更高级模式才在未来每个轨迹点进行 PhysX 扫描或环境特征约束。不能在 Burst Jobs 里随意调用非 Job 安全的 `UnityEngine.Physics` API。

### 14.2 运动事实分三个层级

- `IntentVelocity`：玩家/AI 希望达到的运动。
- `PredictedReachableVelocity`：考虑加减速、Grounding 和最近碰撞后的可达速度估算。
- `ActualVelocity`：KCC 上一个逻辑步实现的速度。

MM 查询可同时使用**过去的真实速度**和**未来的可达预测轨迹**。这样能处理靠墙急停，不会持续选择“向墙加速”素材。未来如果扩展环境感知 MM，可以加入带障碍物的候选代价，但第一阶段没有必要烘焙完整地形 Mesh。

### 14.3 动作锁定与 Timeline

在 `ActionSession` 明确锁定全身动画时，Locomotion MM 可以不执行搜索/不输出；或只在能够与上半身动作分层的下半身通道生效。其启停由上层 AnimationPolicy 告知，不允许搜索器绕过 Gameplay 权限。

对于攻击末尾返回移动，先获取动作实际**被混合后的下半身姿态**，再以其作为搜索入口的查询来源；否则查询仅使用上一次 Locomotion 子图中的老姿态，会造成攻击结束突然“接不上步子”。但如使用过了 IK、脚部锁定后的最终骨骼姿态，又需避免目标脚 IK 引入虚假的长期速度历史。可先采用“下肢混合后、程序化 IK 前”的一致采样点，独立记录 CurrentPoseSnapshot。

## 15. 选择、过渡、修正的完整运行序列

```text
[Input/AI/Replay]
      ↓
[Gameplay FSM/ActionSession: Resolve → Commit]  // 决定行为权限，事件因果可审计
      ↓
[Locomotion Intent + ActionClock + Phase Policy]
      ↓
[Motor Prediction + Previous KCC Result]
      ↓
[Pose Query Builder]
      ↓
[Pose Database: Hard Filters → Cost Search]
      ├── 无候选：Fallback（BlendSpace/继续当前姿态）
      └── 有候选：SelectionResult (Clip, Time, Score, Reason)
      ↓
[Hysteresis / Search Throttle / Continuation Decision]
      ↓
[KineVance Playback Request]
      ↓
[CrossFade / Inertialization + Layer Composition]
      ↓
[Pose Correction: Stride/Orientation/Foot IK]
      ↓
[Presentation Events & Footstep Context]
```

**依赖顺序约束**：Pose Query 不能在 Motor 尚未产生上一帧真实运动信息时错误读取未来结果；KCC/Graph/IK 的 Unity 更新时相需另立实验，不把上图强行当作固定 `Update()` 方法顺序。查询、状态提交、实际运动和动画图求值应有可回放的 StepId 和时间戳。

### 15.1 搜索与播放之间的唯一接口

如下是**架构层伪代码**（真实接口字段在 Kernel 0.1 开发时确定，不宣称可直接编译）：

```csharp
// KineVance 侧，独立于任何 ARPG 类型。
public interface IPoseSelector
{
    PoseSelectionResult Select(
        in PoseQuery query,
        in PoseSelectionContext context);
}

// 调用方先做请求，KineVance 负责播放决策的实现。
PoseSelectionResult proposed = poseSelector.Select(query, context);
PoseSelectionDecision decision = selectionPolicy.Evaluate(proposed, continuingPose);
if (decision.ShouldSwitch)
{
    animationPlayer.PlayPose(decision.Clip, decision.ClipStartSeconds, decision.FadePolicy);
}
```

**明确假设**：`PoseSelectionDecision` 不等于 Gameplay TransitionDecision。两者的日志记录可以统一 StepId，但没有相同的提交权威。

### 15.2 最小完整代价求解伪代码

```csharp
// 伪代码：暴力搜索确定性参考实现。先写这版做 oracle。
SearchResult FindBest(
    ReadOnlySpan<float> queryNormalized,
    PoseDatabase db,
    AllowedMask allowed,
    SearchContext ctx)
{
    int best = -1;
    float bestCost = float.PositiveInfinity;

    for (int i = 0; i < db.SampleCount; i++)
    {
        if (!allowed.Contains(db.Meta[i])) continue;
        if (!db.Meta[i].CanEnter) continue;

        float cost = 0f;
        int offset = i * db.FeatureDimension;
        for (int d = 0; d < db.FeatureDimension; d++)
        {
            float diff = queryNormalized[d] - db.NormalizedFeatures[offset + d];
            cost += db.DimensionWeights[d] * diff * diff;
        }

        cost += ContactPenalty(ctx, db.Meta[i]);
        cost += SwitchingPenalty(ctx, db.Meta[i]);

        // 确定性：同分选择 stable SampleId 最小值
        if (best < 0 || cost < bestCost || (cost == bestCost && StableId(i) < StableId(best)))
        {
            best = i;
            bestCost = cost;
        }
    }
    return best < 0 ? SearchResult.None : SearchResult.Success(best, bestCost);
}
```

上面是结构草案，已通过 `best < 0` 的短路规则处理初始候选；真实实现对浮点近似同分最好采用明确的 `tie epsilon` 处理；`ReadOnlySpan<T>` 能否进入某种 Job 结构要由具体程序集和运行环境决定。**先要求写一个纯 C# 参考搜索器并通过单元测试，再优化到 NativeArray/Burst**。

### 15.3 代价项与优先级的实务边界

- **PoseCost**：越像当前身体越低。
- **TrajectoryCost**：越接近期望轨迹越低。
- **ContactPenalty**：支撑脚切换不合理时惩罚。
- **TransitionExclusion**：禁止跳入指定范围时直接过滤，而不是设置一个任意很大的数字。
- **PastSelectionHistory**：短时间内避免重复选择同一危险入口点。
- **ContinuousBias**：鼓励继续当前 Clip，避免每帧抖动。
- **GaitChangePenalty**：从 Walk 直接选 Sprint 时抑制不合理跳变；不同动作域可以使用硬过滤或允许的过渡规则。

权重不是越多越“专业”；新增任何代价项都必须说明它解的是哪个可复现的坏例子，并展示新增前后 SelectionTrace 的具体变化。

## 16. FootContact、Foot Lock 与音效事件的正确协作

### 16.1 三种数据的根本区别

```
Clip Marker      = 这个动画在某个时间点通常左/右脚落地（作者/离线语义）
Runtime Contact  = 本帧实际脚与地面是否满足接触条件（运动 + 地形）
Foot Lock Anchor = 当前左/右脚被认定支撑后的世界锁定点（运行时状态）
```

Marker 不是地面物理事实，Contact 也不等于需要播放一次脚步声。停止、倒放、突然进入 Clip 中段以及 Foot IK 都可能改变事实。

### 16.2 足部状态机（只属于姿态修正器，不属于 Gameplay FSM）

```text
Released
   --检测到有效着地且允许支撑--> ContactCandidate
   --确认支撑/保持阈值---------> Locked(worldAnchor)
Locked
   --准备离地/Contact Loss----> Releasing
   --脚步相位重选/Jump/Teleport-> Released
Releasing
   --短时渐变完成-------------> Released
```

**算法约束**：

1. 锁定时脚世界位置作为 Anchor；角色 KCC 继续前进，脚局部 IK 目标相应反向移动以保持世界稳定。
2. 锁定权重不必瞬间 0↔1；以平滑接触权重避免 IK 突变。
3. 腿部伸长超过最大长度、旋转过大、脚穿地、移动平台被移除时必须解除或重新锚定。
4. Flash/Teleport、明确的全身 Dash、击飞、坡度不合法时释放对应脚锁。
5. 动态平台的 Anchor 应可保存平台本地空间并在每帧重新计算；只有固定世界锚点会随移动平台滑脚。
6. IK 后更新足部世界位置用于最终可视化评估，但 **MM Query Pose History 优先采用 IK 前的一致骨骼阶段**，防止反馈环。

### 16.3 多 Clip 混合时避免重复脚步声

Walk/Run 同时存在权重的情况下，两个 Clip 可以分别有 LeftFootContact 事件。建议 `FootContactCoordinator` 决定 **一个步态组的权威脚步事件**：

- 基础版：只从主导 Clip 的经过事件中产生候选，依赖 FootContact 验证 + 每只脚最短声音间隔。
- 进阶版：基于同步步态相位在逻辑步跨越触地相位时只发一次事件。
- MM 跳播：Seek 到新 Clip 中间不是发生了物理落脚；禁止因为跳过 Marker 区间而补发未发生的 Footstep 音效。
- 若角色进入 Strafe/攻击中且面向/速度策略改变，FootContactCoordinator 需更新状态，不可继续引用旧播放实例。

Presentation 消息可转发到用户已有非热路径 MessageBus，**而 Gameplay Hit/Cancel/ActionFinish 不经过这个 Presenter**。

## 17. 数据量、复杂度和搜索优化的实际算账

假定 100 个动画 Clip、每个 2 秒、数据库采样 30Hz：

\[
 N=100\times2\times30=6000\text{ samples}
\]

若示例 Schema 为 19 float，粗特征矩阵大小：

\[
 6000\times19\times4=456000\text{ bytes}\approx445.3\text{ KiB}
\]

还要另计 Clip 索引、采样时间、接触/Tag、标准化参数和数据库加载开销。**这个 445 KiB 不是完整动画资产大小，也不是某个真实商业项目的 Profiler 结果。**

对小型数据库，朴素逐行搜索每次约需计算 `N×D=114,000` 个维度差值；是否够快必须使用目标设备、实际数据和 Burst 对比测量，不能由数量推断 60 FPS/120 FPS 保证。

优化顺序：

1. 固定小型测试数据库，纯 C# Reference Search，先保证对。
2. 预先归一化存储，避免热路径重复计算标准差。
3. 硬过滤使合法候选显著减少；按步态/武器/接地拆数据库分组。
4. 数据布局从对象数组变成紧凑 `float` Buffer（AoS/SoA 根据实际 Benchmark 决定）。
5. 调整搜索节流、继续偏置与变化阈值，减少不必要的全库搜索。
6. `NativeArray` + Burst Jobs；同基线结果与 Reference 差异在预期容差内。
7. 更大数据库再研究 PCA/KDTree、ANN 等。**它们可能得到近似候选并改变结果**，必须与全量准确搜索比较失配率。
8. 多 Actor 共享只读数据库，不复制整个特征矩阵；每 Actor 仅保存 Query/History/PlaybackInstance。

可选 LOD：主角高频搜索，近距离敌人低频，远处 NPC BlendSpace 或播放缓存姿态。不要把复杂度直接累积到所有敌人身上。

## 18. 与 Animancer v8.0 的技术兼容性

已复核上传包的以下文件实际存在：

```
Packages/com.kybernetik.animancer/Runtime/Core/Nodes/AnimancerState.cs
Packages/com.kybernetik.animancer/Runtime/Core/AnimancerGraph.cs
Packages/com.kybernetik.animancer/Runtime/Core/Fades/FadeGroup.cs
Packages/com.kybernetik.animancer/Runtime/Core/Events/AnimancerEvent.Dispatcher.cs
Packages/com.kybernetik.animancer/Runtime/Utilities/Transitions/Transition Types/ClipTransition.cs
```

我们借鉴的是 PlayableGraph、State、Fade 与事件管理的设计思路，不复制 Animancer 的商业源码。**没有验证该包存在完整 PoseSearch/MotionMatching 数据库检索模块**。新增 MM 应独立成 KineVance 的可选搜索/Locomotion 模块。

对时序特别规定：

- `SeekPose(t)` 只是编辑器随机采样；不提交 Footstep/Combat/Flash 等事件。
- `AdvancePlayback(prev,now)` 是运行时经过区间；应由自己的 MarkerDispatcher 处理跨越、循环、倒放和跳播。
- 高层 GraphOwner 统一管理 MM 选择出的 Clip Playable；搜索器绝对不能销毁共享 Graph。
- 新 Clip 在旧 Clip FadeOut 时应保留需要的旧姿态；不要以“同 Clip 缓存”覆盖尚未结束的 PlaybackInstance。
- 如果搜索频繁跳帧导致 AnimationClipPlayable 的 Unity 原生 `AnimationEvent` 行为不可预测，优先使用 KV 的显式 MarkerTrack 并按本项目协议处理；要有 Unity 6.6 实际实验而非凭空断言。

---

# 第三编：AI 开发代理施工规范与验收门禁

## 19. 本章约定：不是让 AI 自由发挥的需求清单

以下用于今后提供给 Codex/Claude Code/开发代理执行，**每项任务要有输入、允许修改范围、必须产生的工件、自动测试和实际 Editor 验收**。

必须共同遵守：

1. **先读现有工程**：`package.json`、`asmdef`、GraphOwner、现有 PreviewSession、AnimationPlan、Timeline、Runtime 时间源；不得凭本文件创造已存在同名类的假定。
2. **禁止直接迁移旧 10 万行系统**：旧系统是架构反例与行为参考，重新设计稳定契约。
3. **禁止把第三方源码改名当成原创实现**：可研究 MIT 项目的公开思路，但任何直接复用必须遵循许可证、保留权利声明并审计依赖；Animancer Pro 商业源码不得复制进 KineVance。
4. **禁止将 Gameplay FSM、CFG、SkillRoute 放进 KineVance.Runtime**：它们仅通过可选 ARPG Adapter 提供轨迹和动画播放策略。
5. **每个 PR 只解决一个可测能力**：如“离线提取脚部位置和速度”，不得在一个任务里重写 Root Motion、Animator、FSM、UI Toolkit。
6. **禁止静默修改公共 API、序列化版本与用户资产**：先列迁移计划；在当前概念研究阶段不冻结具体字段。
7. **性能数字只能出自真实设备 + Unity Profiler/Recorder + 完整 Benchmark 场景**。没有 Unity Editor 就标注 `Not Verified`。
8. **无法运行 Unity Editor 时照样写纯 C# 数学和测试；不能声称运行成功**。
9. **热路径默认不分配临时列表/委托闭包/字符串日志**，但先保证正确性再测性能。
10. **任何修改必须给出回归测试和理由**，禁止 AI 为通过测试而删除错误检查或降低验收阈值。

## 20. 文件与程序集边界（建议目录，不是承诺的已有目录）

```text
com.kinevance.animation/
  Runtime/
    Core/                    # GraphOwner、PlaybackInstance、AnimationPlan（已有主线）
    Timing/                  # ClipRange、TimeWarp、EventClock
    Locomotion/
      Abstractions/          # IPoseSelector、Query、Result
      BlendSpace/            # 默认低成本基线
      PhaseMatching/         # A/B 阶段
    Corrections/             # FootLock、Stride、Orientation（按模块逐步投入）
  Editor/
    Preview/                 # 隔离预览，公共预览基础设施
    PoseDebug/               # Pose Trace、候选可视化
    MarkerAuthoring/         # 左/右脚 Contact Marker

com.kinevance.motionmatching/   # 可选 UPM 扩展，只有阶段 C 建立
  Runtime/
    Database/                # Schema、只读 PoseSearchDatabase
    Query/                   # PoseFeatureWriter、TrajectoryPredictor
    Search/                  # ReferenceBruteForceSearch、Burst Search
    Selection/               # SelectionPolicy、History、Fallback
    Playback/                # 只依赖 KineVance 抽象播放接口
  Editor/
    Baking/                  # BakeConfig、PoseDatabaseBaker、Validator
    Debugger/                # Top-K、Cost Channels、Trajectory Timeline
  Tests/
    Editor/
    Runtime/
    Benchmarks/
  Samples~/
    StrafeAndPivots/
```

资产格式不应直接依赖 `UnityEditor.GraphToolkit` 等版本敏感的编辑器包；编辑器可替换，数据库和 Runtime Schema 不变。可用一个 `MMDatabaseDefinition : ScriptableObject` 存烘焙设置、引用和内容哈希，用纯只读二进制/NativeArray 数据承载运行时搜索矩阵。

### 20.1 资产及版本设计

建议每份数据库至少有：

```
DatabaseId
SchemaVersion
FeatureDimension
SampleRateHz
ClipSourceGuids + ImportHashes
RigSignature / Avatar Compatibility Key
NormalizationMean[] / StdDev[]
DimensionWeights[]
PoseRows (ClipId, Time, Tags, EntryFlags, ContactFlags)
FeatureBuffer (row-major for baseline)
BuildHash
```

- `ClipSourceGuids` 指 Editor 的 Asset GUID，运行时使用稳定索引映射，避免依赖 UnityEditor API。
- `RigSignature` 不需要首版解决任意骨架混合，但必须在加载与烘焙时阻止不同骨架数据被意外混用。
- `BuildHash` 用于检查 Clip/Schema/导入参数变化后缓存是否失效。
- 不在每次游戏启动时重新采样全动画；必须有离线 Bake。

## 21. 施工任务 M00：建立最小可测试项目与基线

**前提**：以 Unity 6.6 的干净工程运行现有 KineVance Kernel/Preview Session，记录精确 Editor 版本、Render Pipeline、硬件配置和包依赖。

**允许修改**：测试程序集、示例场景、测试工件文档；不修改 Gameplay FSM 和 Combat Flow Graph。

**AI 执行步骤**：

1. 扫描现有 `.asmdef`、Package、测试框架；列出现有类型而非假设。
2. 建立 `StrafeTestScene`：可控角色、平地、墙壁、简单摄像机、FixedStep/手动模拟输入回放。
3. 准备已取得合法使用权的 Idle、Forward、Back、Left、Right、Start/Stop（若资源缺失则留状态 Missing，不虚构 Clip）。
4. 实现测试输入脚本：`Forward→Left→Right→Back→Stop`，并记录时间戳和 Motor 实际水平速度。
5. 定义 `PoseTelemetry` 的字段草案：StepId、FrameDt、ActorYaw、MoveVelocity、ActiveClip、FootContact、FootSlip、SelectionReason。
6. 跑一次普通 BlendSpace 作为对照，保存录屏/Profiler/Trace；没有 Unity 时保留未执行标记。

**交付**：样例 Scene、资产清单、合法授权记录、Baseline Trace、初始性能数据（若实际测量）。

**验收**：从相同输入脚本可重复播放所有场景；无 Action/Combat 依赖；Unity 平台/包版本真实记录。

## 22. 施工任务 M01：明确 `PoseFeatureSchema` 与数据契约

**AI 步骤**：

1. 写下每个维度名称、单位、坐标系、采样时刻、左右脚的映射和默认权重。
2. 定义普通浮点特征与离散元数据的分离，列出样本合法性过滤规则。
3. 定义 19 维最小测试 Schema 或基于实际动作素材的等价小 Schema（变更需要 ADR 说明）。
4. 提供 `SchemaDescriptor` 的序列化和内容 Hash；为加载错误返回原因。
5. 写纯 C# 测试：维度布局、通道 Offset、单位、FacingYaw 正负、左右镜像、NaN/Infinity 防护。

**交付**：`PoseFeatureSchema`、`FeatureLayout`、`FeatureSchemaTests`、`schema.md`。

**验收**：同样的 Schema 与特征查询顺序完全一致；错误布局无法静默加载；零维/负权重会拒绝。

## 23. 施工任务 M02：离线动画采样与数据库烘焙

**AI 步骤**：

1. 使用现有隔离预览基础设施在 Editor 中创建角色克隆；确认它在 Preview Scene，不能调用 Gameplay KCC。
2. 为 Clip 的采样时间做明确终端处理：Loop 裁剪、非循环末尾、不允许切入的时间范围。
3. 读取指定骨骼 Transform 的根相对位置与朝向；计算有限差分速度；验证单位。
4. 若源 Clip 没有可用 RootMotion，要求显式 `TrajectorySource`，不能悄悄使用零轨迹。
5. 集成左右脚 Contact Marker；明确推断与手工标注的优先级。
6. 烘焙原始特征 → 验证 NaN/无效速度 → 生成均值标准差 → 生成归一化 FeatureBuffer。
7. 写入 PoseRow 与 ClipSource 只读引用、SchemaVersion 和 BuildHash；持久化资产。
8. 重烘焙同一资源应具备相同序列化结果（排除无关时间戳/随机值）。

**交付**：`PoseDatabaseBaker`、`PoseDatabaseValidator`、`MMDatabaseDefinition`、Editor Bake 菜单、烘焙前后 Trace。

**验收**：随机抽取至少 10 个样本，重新采样真实 Clip 验证姿态特征；重复 Bake 结果稳定；源 Prefab 和 Scene 不被标记 Dirty；所有 PreviewScene 与 PlayableGraph 在异常退出路径释放。

## 24. 施工任务 M03：纯 C# Reference Search（绝对不能跳过）

**AI 步骤**：

1. 实现单线程穷举搜索，并采用确定性样本 ID 解决同分。
2. 先支持 Pose 与 Trajectory 两类浮点特征；接触、Tag 用元数据过滤/惩罚。
3. 允许持续播放候选参与比较；使用可配置继续偏置和改善门槛。
4. 没有候选时返回明确的 `NoValidCandidate`，不能返回数据库第 0 行当默认。
5. 提供 Top-K 诊断（仅调试模式分配或预分配 Buffer）；输出每个通道的代价，不直接拼大字符串。
6. 所有测试使用内存中的人工 FeatureBuffer，不依赖角色模型、AnimationClip 或图形 Editor。

**必须测试**：

- 查询与数据库一行完全相同 → 最佳得分为零（不含额外惩罚时）。
- 两候选姿态相同、轨迹不同 → 更符合轨迹者被选中。
- 两候选轨迹相同、脚接触不同 → 接触一致者优先。
- 禁止进入片段永不被选中；允许“继续播放经过禁止跳入区间”不被误阻止。
- 重复相同输入的得分与选中 ID 完全一致。
- 空数据库、全禁止候选、非有限输入返回结构化错误。
- 连续 100 次相同查询不会产生不必要的临时托管分配（Profiler 目标，不能只凭代码目测声明）。

**交付**：Reference Search、NUnit Tests、文字说明、可读的 Top-K 结果。

**验收**：全部纯数学测试通过，并存一份 Goldens 作为后续 Burst/索引优化的基准。

## 25. 施工任务 M04：小型 Pose-Matched Transition

**这是最值得优先验证可见效果的阶段**，无需完整数据库。

**AI 步骤**：

1. 仅为 Stop、Start、Pivot、180° Turn 和下肢 AttackReentry 建小数据库。
2. 构建 Query：当前下肢姿态（混合后、IK 前）、过去真实速度、未来目标方向。
3. 只在已允许的 Locomotion 模式或 Action Exit 回退时执行选择；Gameplay Action 仍由 CFG/ActionSession 决定。
4. 搜索后不直接写 `AnimationClipPlayable.SetTime()` 到现有状态，而是通过 KV PlaybackRequest 创建/复用带独立 PlaybackId 的播放实例。
5. 由原先 CrossFade/Inertialization 实现姿态过渡；一段时间内防止重复选择。
6. 和 BlendSpace 基线逐镜头对比：脚步相位错误数、切换是否瞬闪、反向响应延迟。

**交付**：`PhaseMatchedProvider`（若已有则接入）、`PoseMatchedEntryProvider`、可视化比较场景、对照视频与测试报告。

**验收**：至少一个可复现的 Strafe 急变场景中，姿态切入比纯 BlendSpace 更符合支撑脚；若没有改善，需要提供 trace 而非主观声明成功。动作被取消时旧 PosePlayback 不误发 Gameplay Marker。

## 26. 施工任务 M05：完整 Motion Matching Provider

**AI 步骤**：

1. 用已测试的 Search Oracle 做连续的 Locomotion 数据库搜索。
2. 搜索节流、继续播放偏置、最小改善门槛、选择历史全部独立成 `SelectionPolicy`。
3. 允许 `Idle/Walk/Run/Strafe/Pivot` 等语义域，具体筛选依赖外部 AnimationModePolicy。
4. 使用 Motor 的实际速度和可达预测轨迹，验证面朝与移动方向互不覆盖。
5. 显式处理 Clip 播放到末端、循环、候选跳转与随机片段入口。
6. 保持 MotionProfile、KCC、Gameplay FSM 无依赖；ActionWindow/Flash 事件仍在 Gameplay。
7. 更新 Foot Contact 协调器，确保 MM 多次跳播不会重复脚步声。

**交付**：`MotionMatchingProvider`、`SelectionPolicy`、`PoseHistory`、完整 Player 示例、Trace + 场景回放。

**验收**：所有基础选择测试与实际 PlayMode 视觉测试通过；禁用 MM 后回退 BlendSpace 无错误；角色被销毁后数据库引用与 Graph 资源释放正确。

## 27. 施工任务 M06：性能优化与 Burst、数据共享

**先完成 M03–M05 再做本项。**

**AI 步骤**：

1. 记录 C# Reference 在 1/8/32/64 角色下的 CPU、GC、总内存。
2. 将热路径查询数据迁移至 `NativeArray`/等价非托管只读存储；明确 DB 由谁 Dispose、共享读者计数或 ResourceOwner。
3. 使用 Unity Burst Jobs 对大数据库并行计算；确定线程写入的 `BestCandidate` 合并顺序及同分 tie-break。
4. 通过逐个已知 Query 与 Reference 比对选中 ID 与代价；浮点容差预先确定。
5. 测试空数据、角色热销毁、场景卸载、Domain Reload 开/关、JobHandle 尚未 Complete 时的释放协议。
6. 用真实 Profiler 评估是否需要更高级索引。不要在没有受测大数据时实现 PCA/KDTree 仅为技术名词。

**交付**：Burst 后端、性能对比 CSV、Profiler 截图/数据导出、回归清单。

**验收**：搜索结果与 Oracle 一致或差异有明确解释；无 Native 容器释放异常；热路径 GC 目标达标；单独展示 CPU 时间和数据库内存，而非只报 FPS。

## 28. 施工任务 M07：Debugger、可视化解释与商用文档

参照 Unreal Rewind Debugger 的信息结构，而不是复制界面代码：

```
Motion Matching Debugger
├─ Query Snapshot: actorYaw, moveHeading, speed, contactL/R
├─ Trajectory: history / predicted / selected candidate
├─ Top-K Candidates: clip, time, total cost
├─ Cost Breakdown: Pose / Velocity / Trajectory / Contact / Bias
├─ Selection: continuing or switched? reason? cooldown?
├─ Foot Locks: left/right anchor, max reach, slip error
├─ Timeline: searches, jumps, fade, Marker events
└─ Replay: StepId, state, Query Hash, database hash
```

**AI 步骤**：

1. 制作纯数据 `SelectionTrace`，游戏无 UI 时也可采集；仅在 Debug Enable 时存 Top-K。
2. Unity Editor 面板绘制当前查询轨迹和候选根轨迹，可切换局部/世界空间。
3. 允许点击候选直接跳到该 Clip 的选中时间，使用隔离预览角色；`SeekPose` 不发 Gameplay 事件。
4. 用记录的输入与时间帧重放，并输出“本次选择为什么发生”。
5. 导出 CSV/JSON 可读数据，但不要在每帧热路径字符串拼接。
6. 加入中文简明用户文档和例子，不把内部算法术语强塞给只想配置角色的人。

**验收**：给一个错误的 Strafe 案例，开发者能在 5 分钟内分清是数据库缺动画、错误 Facing、错误足部接触、Cost 权重还是 IK 问题。

## 29. 实验驱动验收矩阵（新增 MM-13—MM-32）

| 编号 | 具体场景 | 必须断言/记录 |
|---|---|---|
| MM-13 | 同一 Schema 连续 Bake | 行顺序、Hash、归一化参数可复现 |
| MM-14 | 60fps Clip 烘焙 30Hz | Clip 时间（秒）与数据库行匹配，不按帧率混算 |
| MM-15 | 缺少 RootMotion | 明确元数据轨迹来源或失败，不静默用错误零速度 |
| MM-16 | ±179° Facing 切换 | 角度误差遵循周期性，无 358° 假差 |
| MM-17 | 一侧脚接触不匹配 | 高风险样本被过滤/罚分，记录选择理由 |
| MM-18 | 跳跃中搜索 Grounded | Grounded-only 组不可能被选中 |
| MM-19 | `NoJumpEntry` 区间 | 可正常播放经过，但无法作为搜索入口 |
| MM-20 | 连续姿态偏置 | 不会每帧选新 Clip，激烈反转仍能及时重选 |
| MM-21 | 玩家面朝北、向西侧移 | 局部坐标与选择的 Strafe 方向正确 |
| MM-22 | 靠墙阻断左移 | 轨迹预测接近可达结果，脚步不持续原地侧滑 |
| MM-23 | 攻击结束进入 Loco | 使用动作结束实际下肢姿态；无跳姿态和错过脚步 Marker |
| MM-24 | 攻击分层 + Lower MM | Hips 权重、腿部 Mask、Foot IK 不互相覆盖 |
| MM-25 | 同一动作反复重选 | 独立 PlaybackGeneration，不触发旧 Marker |
| MM-26 | Seek 到脚接触中间 | 仅更新姿态，不凭空发出脚步声 |
| MM-27 | 两个 Clip 混合落脚 | Footstep 音效在每次真实落脚最多触发一次 |
| MM-28 | Flash / Teleport 时 Foot Lock | 旧世界 Anchor 被清理或重新锚定 |
| MM-29 | 动态移动平台 | 支撑脚 Anchor 随平台变换，退出平台后解除 |
| MM-30 | 100 个 Clip×2s，30Hz×19D | 数据库尺寸的人工计算与实际 Size 一致（额外 Meta 单独列出） |
| MM-31 | Burst 与 Reference 对比 | 预设误差容差内一致，异常 ID 稳定 |
| MM-32 | 关闭/重新加载场景 100 次 | PlayableGraph/NativeArray/事件无泄漏，Profiler 有证据 |

### 29.1 需要单独度量的量化指标

1. `FootSlipDistance`: FootContact 为真时，脚的世界水平位移累计米数。只统计满足接触验证的周期，并给出原地/移动场景。
2. `PoseJumpScore`: 过渡首帧每个骨骼相对姿态和角速度变化的加权量；不能把单位不同的差直接加。
3. `ResponseLatency`: 意图发生到动画选择有效的实际延迟，毫秒。
4. `SwitchRate`: 每秒无意义重选次数；在相同轨迹下比较。
5. `SearchTimeMs`: 纯搜索 CPU 耗时；单独与动画 Eval/IK 区分。
6. `GCAllocBytes`: 稳态搜寻过程每帧托管分配。
7. `DatabaseResidentBytes`: FeatureBuffer + Meta + 共享引用开销。

**不宜提前伪造阈值**：先固定同一测试场景得出 BlendSpace Baseline，再按有意义的用户视觉收益设目标。例如“FootSlip 比基线降低多少”需要使用同动画素材做对照，只有结果测到才填写。

## 30. 给 AI 代理的正式任务提示模板（可直接复制）

### 30.1 系统级执行约束

> 你正在开发 Unity 6.6 的独立 KineVance 动画插件。当前任务只涉及本文指定的 MM 模块，不得擅自重构 Gameplay FSM、ActionData、SkillRoute、CFG 或 KCC。保持现有接口和资源所有权。开始前必须审查项目中的真实代码文件、程序集和 Playables 生命周期；如果一个类型尚未存在，不可假设存在，应先提出精简接口或添加最小适配器。现有 Animancer Pro 商业源码只可作为分析参考，不得复制。所有新代码必须配备单元测试和可运行入口，并给出成功/失败/未执行的真实验证记录。若没有 Unity Editor，禁止声称 Unity 编译通过。

### 30.2 分步工作任务提示

**任务 M01｜PoseFeatureSchema**

> 仅实现 M01。先扫描 `/Packages` 下现存的 Runtime/Editor asmdef，列出计划新增的文件及命名空间；然后实现姿态特征 Schema 和验证器，定义 19 维示例特征的布局、单位和坐标空间，保存版本签名，处理权重/维度/NaN/朝向 wrap。写纯 C# NUnit 用例。禁止导入动画、建立 Graph 或做 Burst 优化。最后给出：文件清单、关键接口、测试结果、尚未验证项目和下一阶段输入要求。

**任务 M02｜PoseDatabaseBaker**

> 仅实现 M02。读取现有 IsolatedPreviewSession 的实际代码，复用其场景隔离和 Dispose 规则，不要复制一套新的预览资源系统。采样一段真实 Clip 的指定骨骼，输出根相对位置、脚速度和未来根轨迹；必须区分 Clip 帧率、数据库采样率和 Loop 边界。若没有真实根轨迹，显式失败或要求轨迹源配置。保存 SchemaVersion、Clip GUID 和 BuildHash。提交编辑器烘焙窗口、验证器和可复现测试。不能声称已在 Unity 编译，除非提供 Editor 日志。

**任务 M03｜Reference Search**

> 仅实现 M03。使用内存合成 4–16 个 PoseRows，构造确定性 BruteForceSearch，按 Schema 归一化各维并计算多通道平方误差。实现过滤、继续偏置、同分 tie-break 和无候选回退。输出 Top-K 诊断以用于测试。与 MonoBehaviour、PlayableGraph、Animator 彻底解耦。先通过 Test Runner，再考虑任何 Burst/KDTree 方案。

**任务 M04｜PoseMatchedEntry**

> 仅实现 M04。提供一个小型 Strafe/Pivot 场景，接受统一 `FrameStep`、Motor 上一帧真实速度和 FacingYaw，返回 ClipId+StartTime，不直接移动 Actor Transform。通过 KineVance 已有播放请求接口进行短淡入/惯性过渡。给出与 2D BlendSpace 的同轨迹 A/B 对照，以及相位、PoseJump 和 FootSlip 记录。不要将选择结果转换为 Gameplay FSM Change。

**任务 M06｜Burst Search**

> 仅在 M03 的 Goldens 已存在且 M05 运行版可测时执行。优化搜索数据布局，并用 Unity Jobs/Burst 实现候选评分；任何 CPU/GC 数值必须包含设备、Editor/Player、Profiler 模式、角色数、数据库行数和维度。与 Reference 所有合成 Query 做逐行对照。必须列出 NativeArray 资源所有者和 JobHandle 释放时序。若出现结果差异，停止合并并调查，不能仅提高容差解决。

### 30.3 每次 AI 提交必须附带的审查信息

```
Change Request:
Target Module:
Existing Files Read:
New Files:
Modified Files:
Public API Changes:
Runtime Allocation Impact:
PlayableGraph/Native Owner:
Time Source and Coordinate Contract:
Unit Tests Written:
Unity Editor Version:
Unity Compilation: PASS / FAIL / NOT RUN
PlayMode Tests: PASS / FAIL / NOT RUN
Profiler Results: MEASURED / NOT MEASURED
Known Limitations:
Next Permitted Task:
```

## 31. 特别需要防止的 AI“局部最优”与演示欺诈

| 反模式 | 为什么危险 | 审查方法 |
|---|---|---|
| 直接使用 `Random.Range` 从样本库选动作 | 看似动起来，其实没有 Pose Search | 验证每次候选成本、输入变化导致正确选择 |
| 把 2D BlendSpace 改名 Motion Matching | 不构建数据库、没有基于姿态的相似度搜索 | 要求 FeatureSchema/Row/Cost/Top-K |
| 只读取当前输入构建“未来轨迹” | 遇墙、减速或加速时预测不成立 | 断墙/急停测试，比较实际 KCC 速度 |
| `Animator.Play` 代替现有 PlayableGraph | 破坏 KV Kernel 与 Layer/Mask/TimeWarp 集成 | 查 GraphOwner 与 AnimationPlayRequest |
| 每次 Query 都创建 List/数组 | 数十 NPC 后 GC 抖动 | ProfilerRecorder 测量长期稳态 Alloc |
| 只考虑局部最小成本 | 每帧跳 Clip、脚接触抖动 | 添加 continuing baseline/hysteresis 与重选记录 |
| 完全信任 AI 推导的脚触地 | 斜坡/特效/人物跳跃误触发 | Marker+Contact+Grounding 交叉验证 |
| 找不到动作就返回数据库第一帧 | 错误素材会随机被播放 | 结构化 NoCandidate + fallback |
| 搜索时间与 Gameplay ActionClock 共用 | 攻速、HitStop 会改变 Locomotion 候选错相位 | 独立时钟语义 + pause tests |
| 复制 Animancer 源码当原创 | 法律风险且使技术契约不可控 | 审核许可证、贡献来源、代码差异 |
| 声称“已测试 60FPS”但没有证据 | 无法指导商业化质量 | 必须给 Editor/Player 配置与 Profiler 数据 |
| 为了让画面好看硬编码 Clips/骨骼 | 演示成功不代表可移植 | 用第二个兼容 Avatar + 不同 Clip 测试 |

## 32. 新增 ADR-060～069

| ADR | 设计选择 | 状态 |
|---|---|---|
| ADR-060 | PoseFeatureSchema 必须保存维度、单位、坐标空间、版本签名 | 建议确定 |
| ADR-061 | 数据库离线烘焙：原始特征→验证→规范化→只读运行时数据 | 建议确定 |
| ADR-062 | Reference BruteForce Search 是 Burst/KDTree 优化的数学正确性 Oracle | 建议确定 |
| ADR-063 | Clip 局部时间与 ActionNormalizedTime 不统一；随机 PoseSeek 不触发运行时事件 | 建议确定 |
| ADR-064 | 位移权威永远在 Motor/KCC；MM 可用 RootTrajectory 但不能自动改写 Transform | 继承 MP/KCC 决策 |
| ADR-065 | FootContact Coordinator 将 Clip Marker、Runtime Contact、Foot Lock 状态分离 | 建议确定 |
| ADR-066 | 继续播放 Bias、最小改善门槛、搜索节流共同防止切换抖动 | 候选 |
| ADR-067 | 禁止进入区间、排除数据库区间语义不同，必须分别处理 | 建议确定 |
| ADR-068 | 首个可测里程碑为 Pose-Matched Entry，不以全量 MM 为第一阶段 | 建议确定 |
| ADR-069 | AI 合并代码必须附测试、资源所有权和 Editor 实测标记，不通过不继续扩展 | 建议确定 |

## 33. 源码证据、外部资料与更新边界（截至 2026-11-29）

### 33.1 本次确实重新阅读的原始资料

- 本文件 v0.1：`KineVance_专题07_MotionMatching与FSM统一动画架构_2026-11-29.md`，完整读取后增补，没有以摘要替代。
- Animancer Pro 8.0.0 UnityPackage：核实 `AnimancerState`、`AnimancerGraph`、`FadeGroup`、`AnimancerEvent.Dispatcher` 等文件存在；之前专题的内部时序/资源所有权研究继续作为参考，**此次未声称实测新的 MM 功能**。
- 最新 FSM 复盘 v0.1（2026-11-29 固定 Git 提交 `f8f8a0693d9ab066f2dab88c8fc5316277f79d67`）：本轮通过当前资料重新读取事实、建议及实验矩阵；它是审查报告而非新架构最终规范。

### 33.2 官方资料（区分事实与设计提案）

- Unreal Engine 5.9 Motion Matching / Pose Search Schema、Continuing Pose Bias、Block Transition、Exclude From Database：<https://dev.epicgames.com/documentation/zh-cn/unreal-engine/motion-matching-in-unreal-engine>
- Unreal Motion Matching Debugging：候选得分、轨迹成本、Pose Cost、Bias、Frame 与镜像查看：<https://dev.epicgames.com/documentation/en-us/unreal-engine/motion-matching-debugging-in-unreal-engine>
- Unreal Game Animation Sample：Motion Matching 与 Pose History：<https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine>
- Unity Kinematica 0.5（**旧 Preview 技术概览，不是 Unity 6.6 现成方案**）：<https://docs.unity.cn/Packages/com.unity.kinematica@0.5/manual/Overview.html>
- O3DE MotionMatching 特征矩阵、数据库采样率与原 Clip 采样率分离：<https://github.com/o3de/o3de/blob/development/Gems/MotionMatching/README.md>
- Unity Manual DirectorUpdateMode.Manual：<https://docs.unity3d.com/cn/6000.0/ScriptReference/Playables.DirectorUpdateMode.Manual.html>

### 33.3 外部 Unity 开源研究（不能视为 KV 已实测）

- `JLPM22/MotionMatching`：<https://github.com/JLPM22/MotionMatching>，README 要求 Unity 6+、提供 MotionMatchingController/Inertialization/FootLock 入口。
- `UPC-ViRVIG/Environment-aware-Motion-Matching`：<https://github.com/UPC-ViRVIG/Environment-aware-Motion-Matching>，论文 SIGGRAPH Asia 2025，工程作者声明在 Unity 6.2 实测，环境特征和障碍物惩罚。
- `Nekuzaky/kinema-motion-matching`：<https://github.com/Nekuzaky/kinema-motion-matching>，README 宣称支持 Burst、离线烘焙、步态相位、回放调试与测试；具体功能需在源码和 Unity 6.6 中复核，不能拿宣传作为本项目性能结果。

### 33.4 验证级别说明

| 分类 | 状态 |
|---|---|
| 上一版文档内容、FSM 审查报告 | 已重新读取 |
| Animancer 上传包特定文件路径 | 已核实存在 |
| Unreal 官方 PoseSearch、Unity MM 文档 | 已查阅并在文内说明借鉴范围 |
| 本文 M00–M07 模块完整源码 | **尚未实现**；这是 AI 施工计划 |
| Unity 6.6 编译与 PlayMode | **未执行** |
| Burst 性能与数据库量化基准 | **未实测**；文中数字是明确假设下的理论算术 |

**本文件的验收目标不是“写得足够详尽”，而是为未来开发提供可证明的输入、输出、边界、任务依赖和回归标准。**
