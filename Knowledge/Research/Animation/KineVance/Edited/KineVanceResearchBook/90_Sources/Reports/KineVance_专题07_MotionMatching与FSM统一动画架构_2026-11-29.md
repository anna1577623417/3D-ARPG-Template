# KineVance 专题 07：Motion Matching × Strafe × 新版 Gameplay FSM

- 日期：2026-11-29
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
