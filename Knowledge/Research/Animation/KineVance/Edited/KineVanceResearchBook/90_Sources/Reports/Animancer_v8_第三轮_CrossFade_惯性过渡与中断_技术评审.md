# Animancer Pro v8.0.0 第三轮：CrossFade、Inertialization、PlayableGraph 中断设计

> 证据等级：**[S]** 来自用户上传 Package 中的 C# 静态源码；**[W]** Unity / Epic / GDC 官方公开资料；**[D]** 本项目的独立设计建议；**[T]** 尚需 Unity PlayMode 验证。  
> 版本：Animancer Pro 8.0.0；Unity 6 是目标环境。检查过程**没有运行 REA、没有 Unity 编译或运行，也没有对 Animancer 做性能基准**。不复制其受限商业源码到新插件。

## 1. 核心结论

1. **[S]** `AnimancerLayer.Play(...)` 将播放请求转成 Fade 控制，`FadeGroup` 更新节点权重，骨骼采样和最终融合仍由 Unity Playables 完成。
2. **[S]** `FadeGroup` 保存 `FadeIn`、`FadeOut` 的 `NodeWeight.StartingWeight`，并非最终骨骼姿态。多次中断后旧动画状态可能继续参与姿态混合。
3. **[S]** v8 在 `IsAlreadyFadingIn` 中避免因重复请求而将较快的现有过渡重启；`FromStart` 可以重启同一 Clip 并根据需要寻找低权重状态或克隆。
4. **[S]** 已有 `AnimancerGraph.InsertOutputJob<T>()` 扩展点，可接入自定义 `IAnimationJob`；它并不意味着 Animancer 的 FadeGroup 已经实现姿态惯性化。
5. **[D]** 独立插件建议采用「Graph 时钟 + 权重 CrossFade + 输出姿态历史缓冲 + 可重基准的 Inertialization Job + IK」分层；**不要**将业务战斗状态机耦合进姿态求解层。

## 2. 源码调用与确切定位

包内源码根目录：`Packages/com.kybernetik.animancer/`。

| 机制 | 源码位置 | 源码能证明的事实 |
|---|---|---|
| 过渡入口 | `Runtime/Core/Nodes/AnimancerLayer.cs:951-1005` | 处理零时长、FadeMode、状态选择、FadeGroup 的建立和复用 |
| 相同目标重复请求 | `Runtime/Core/Nodes/AnimancerLayer.cs:1010-1025` | 当前目标正在更快淡入时可保留其过渡 |
| 过渡组复用 | `Runtime/Core/Nodes/AnimancerLayer.cs:1030-1045` | 优先清理并复用当前状态关联的 FadeGroup，必要时从池中取得 |
| 保存起始权重 | `Runtime/Core/Fades/NodeWeight.cs:9-25` | 保存 `AnimancerNode` 及 `Weight`，**不保存骨骼 Pose** |
| 成组淡入淡出 | `Runtime/Core/Fades/FadeGroup.cs:147-175` | 记录目标节点与所有要淡出的活动节点 |
| 更新时钟 | `Runtime/Core/Fades/FadeGroup.cs:272-291` | 增加 `NormalizedTime`，使用 Graph DeltaTime、父级 EffectiveSpeed 和 FadeSpeed |
| 数学权重计算 | `Runtime/Core/Fades/FadeGroup.cs:328-368` | 新目标从起始权重插到目标权重，其他状态乘以剩余进度 |
| Fade 完成处理 | `Runtime/Core/Fades/FadeGroup.cs:296-324` | 完成后停止/断开淡出的状态（取决于连接策略） |
| Fade 取消与池化 | `Runtime/Core/Fades/FadeGroup.cs:379-405` | 注销 PreUpdate，并清理关联后释放对象到池 |
| Clip 重入 | `Runtime/Core/Nodes/AnimancerLayer.cs:678-765` | 为 FromStart 寻找权重较低的实例，或创建克隆；限制克隆数 |
| 播放模式计算 | `Runtime/Core/Nodes/AnimancerLayer.cs:1190-1251` | 对 Fixed/Normalized/FromStart 模式计算速度和层级时长 |
| 主 Graph 预/后更新 | `Runtime/Core/AnimancerGraph.cs:374-391,1272-1295` | 通过 ScriptPlayable 前后更新；后更新涉及事件 |
| 更新回调入口 | `Runtime/Core/UpdatableListPlayable.cs:32-55` | PlayableBehaviour.PrepareFrame 调用自定义更新列表 |
| 输出动画 Job 插入点 | `Runtime/Core/AnimancerGraph.cs:537-562` | 在最终 Graph 输出之前插入 AnimationScriptPlayable |

### 2.1 CrossFade 的数学抽象

设目标状态 C 在新过渡开始时权重为 `c0`，目标权重 `c1`，原状态 i 的起始权重为 `wi0`，fade 进度为 `u ∈ [0,1]`，缓动函数 `f(u)`，未指定时为 `u`：

- `w_C(u) = (1-f(u))·c0 + f(u)·c1`
- `w_i(u) = (1-f(u))·wi0`

示例：切换瞬间 `A=.3, B=.7, C=0`，进度 `.5` 时为 `A=.15, B=.35, C=.5`。只有同层权重和原来是 1、目标是 1 等条件成立时，才可推出权重和保持为 1。不要把动画姿态误解为直接对 Euler 角度逐骨骼线性相加。

### 2.2 过渡中断：取消的是 Fade 控制，不一定是动画节点

当 A→B 未完成而请求 C 时，新 Fade 会读取各活动状态 **当前**权重作为新起点，淡入 C 并淡出其余活动状态。旧过渡控制组可以被清理或复用，但旧 A/B 仍可能继续采样并提供权重，直至结束。另有 `IsAlreadyFadingIn` 特殊规则避免重复目标的无意义重启。

`FadeGroup` 表达的是 **weight-space transition**，不是 **pose-space inertial transition**。前者关心输出贡献比例，后者关心输出姿态及其导数的连续性。

### 2.3 需要验证的源码级疑点：FixedSpeed 与 FixedDuration

**[T] 静态公式推导与注释之间出现疑似语义不一致，不能在 Unity 未实测前断言是产品缺陷。**

在 `AnimancerLayer.cs:1203-1210,1250` 中，`FixedSpeed` 提供的 `fadeDistance=1`，`FixedDuration` 提供的 `fadeDistance=abs(1-state.Weight)`，`stateFadeSpeed=fadeDistance/fadeDuration`。`FadeGroup.cs:282,351` 中又通过 `u += dt * FadeSpeed` 并将 `StartingWeight` 插向目标。

例如 state.Weight=0.5、传入 duration=0.25、父级速度=1、没有特殊回退时，按这一路径计算：

- FixedSpeed 的 FadeGroup 进度在 0.25 秒到 1。
- FixedDuration 的 FadeGroup 进度在 0.5 秒到 1。

而 `FadeMode.cs:25-75` 中的文字说明对这两个模式给出相反的预期。必须在 Unity 6 中构建精确实验，分别记录 `FadeGroup.NormalizedTime`、`state.Weight`、`RemainingFadeDuration`、帧号和最后完成时间，并排除已有过渡保留、层权重、父级速度影响；再决定是否确有实现或注释问题。这个案例也说明：**不能仅凭命名/注释定义我们自己的 API 合同**。

此外，自定义 `Easing` 使用 `LerpUnclamped`，边界限制是检查而不是自动强行 Clamp；自定义过冲曲线要单独测试负权重与超额权重的行为。源码：`FadeGroup.cs:130-137,331-360,477-490`。

## 3. 为什么 CrossFade 可能出现 C1 速度突变

在一维角度的**概念模型**中，混合结果 `θ=(1-w)θ_A+wθ_B`，求导：

`dθ/dt=(1-w)v_A + w v_B + (dw/dt)(θ_B-θ_A)`。

即使权重连续，一旦新请求改变 `dw/dt`，关节速度也可立即发生跳变。SmoothStep 使权重在过渡两端斜率为 0，但不自动保持**旧的最终姿态速度**。真实骨骼旋转应使用 quaternion / SO(3)，不能将上述简化标量公式用于真正的旋转解算。

## 4. 惯性过渡的数学：姿态差异的衰减

**[W]** 参考 David Bollo 在 GDC 2018《Inertialization: High Performance Animation Transitions in Gears of War》的公开资料。核心思想是只采样新目标动作，把旧输出姿态与目标姿态之间的差异转化为随时间衰减的补偿。

### 4.1 三次 Hermite 初版（开发原型）

令 `x0 = oldPose - newPose`，`v0 = oldOutputVelocity - newTargetVelocity`，`T = transition duration`，`u=t/T`。姿态差值衰减为：

`offset(t) = (2u³ - 3u² + 1) x0 + (u³ - 2u² + u) T v0`。

此公式满足 `offset(0)=x0`、`offset'(0)=v0`、`offset(T)=0`、`offset'(T)=0`，但不必然让加速度连续。位置与旋转应分别在正确的空间运算，旋转用四元数对数映射到旋转向量后再衰减。

### 4.2 五次多项式（高级候选）

要进一步约束起点与终点加速度，可使用五次多项式：

`x(t)=A t⁵+B t⁴+C t³+(a0/2)t²+v0 t+x0`

要求 `x(T)=0, x'(T)=0, x''(T)=0`；`A, B, C` 来自这些边界条件。GDC 文档展示了系数及避免 Overshoot 的讨论；实现中还必须考虑异常速度、T 太短、180°附近旋转、非均匀采样等情况。

### 4.3 旋转如何实现

设目标骨骼局部旋转 `q_target`、旧最终局部旋转 `q_old`，约定左乘修正：`q_delta=q_old * inverse(q_target)`，令 `r0=log(q_delta)`，按 Hermite / Quintic 在旋转向量空间衰减 `r(t)`，然后输出 `q_final=exp(r(t))*q_target(t)`。

必须对四元数符号、最短路径、旋转向量幅度和顺序作统一约定；切换时需要参考 **最终已应用修正的输出姿态**，不能只读取上次采样的原始 Clip。

### 4.4 惯性不等于物理

这是计算骨骼 pose 偏差的衰减，不给角色的 KCC / Rigidbody 施加运动冲量。Root Motion、地形碰撞和技能位移继续由单独的角色移动权威模块处理。

## 5. Unity PlayableGraph 候选架构

```text
AnimationClipPlayable(A/B/C...)
           │
           ▼
AnimationMixerPlayable / AnimationLayerMixerPlayable
           │
           ▼
AnimationScriptPlayable: InertializationJob
  ├─ history: last output poses and time deltas
  ├─ offset: initial position/rotation/velocity difference
  ├─ fade: cubic Hermite then optional quintic
  └─ single active transition; interrupt means rebase
           │
           ▼
AnimationScriptPlayable: IK / Pose Correction (optional)
           │
           ▼
AnimationPlayableOutput → Animator
```

这只是**独立候选架构**，不是对 Animancer 源码的移植。Unity 6 官方提供 `AnimationScriptPlayable.Create`、`GetJobData/SetJobData`、`IAnimationJob.ProcessAnimation` 和 `Animator.BindStreamTransform` + `TransformStreamHandle`，理论上具备需要的 API。真正采样源/目标、维护历史、Job 内读写、Root Motion、后处理顺序仍须通过实验确认。

### 5.1 指令与 Pose 两个不同层次

- `TransitionRequest` 由 Controller 处理目标、时长、模式、优先级；不负责决定业务攻击合法性。
- CrossFade Controller 调整 Graph 上的 **节点权重**。
- Inertialization Controller 接受新的目标命令，采集 **最终历史输出 + 当前目标姿态**，建立新的 offset，并用一个持久 `AnimationScriptPlayable` 修正目标姿态。
- 一个播放句柄/状态实例与一个 Clip 资源并不是同一对象。

### 5.2 中断算法（避免堆叠）

1. 保存最近 2~3 个最终**输出**姿态样本以及准确 `deltaTime`，即使上一次 Inertialization 还未结束，也缓存它修正后的结果。
2. 当 B 的惯性过渡中途又请求 C，令当前可见最终姿态/历史速度作为新的 source，而不是退回原先 A 或裸 B。
3. 本帧评估新的 target=C，计算新的位置/旋转差异 `x0`，估计新目标速度后算 `v0`；没有可靠速度时可降级使用 0 或速度钳制策略。
4. 重置一个持久 Inertialization 状态，**不要把每个中断都追加一个长期运行的骨骼修正节点**。
5. 按数学曲线让偏差趋向零；到期后直接输出目标姿态。再次中断时重复步骤 2~5。

待验证：过渡请求恰好发生在 `Update/FixedUpdate/ProcessAnimation` 的哪个阶段；首次样本不足；同一帧多个请求的优先级；手动 `Evaluate` 与暂停、时标跳变下的速度估计；处理器与 IK 的先后顺序；姿态历史的 Job 同步及 Native 内存生命周期。

## 6. 技术风险与性能

| 问题 | 方案 | 不允许的未经测量结论 |
|---|---|---|
| CrossFade 多 Clip 采样 | 淡出节点上限、短路不活跃节点、状态实例池 | 「CrossFade 永远比 Inertialization 慢」 |
| 惯性每骨骼求解 | 预绑定骨骼 Handle、合理的缓存、简单曲线起步 | 「加 Burst 一定更快」 |
| 根运动 | Root Motion 与 Pose 修正分离，KCC 最终裁定 | 「姿态连续代表不滑步」 |
| 层 / Mask | 在必要位置放局部惯性化，测试层权重切换 | 「一个 Inertializer 适用所有层」 |
| IK | 对比先惯性后 IK 与先 IK 后惯性的结果 | 「后置 IK 必然更好」 |
| 二次中断 | 从最终可见历史输出重基准，限制速度与旋转 | 「数学 C1 就一定自然」 |

关键测量：1/10/50/100 个角色、30/80/150 根骨骼、1/3/5 个旧 Clip；`Animation` profiler markers、CPU 主线程/Worker 总耗时、GC Alloc、Native 内存与 Job 频率，并用屏幕录像和骨骼姿态速度曲线评估视觉质量。

## 7. 最小验收实验（建议优先级）

1. **EXP-01** 权重重入：A→B(30%)→C，采每帧权重、活动状态数、姿态差值。
2. **EXP-02** FadeMode 语义：从 0.5 权重至 1，比较 FixedSpeed / FixedDuration 的实际耗时；检查上述疑点。
3. **EXP-03** CrossFade C0/C1：采选定手腕/脊柱的局部 quaternion 与角速度，比较 Linear 和 SmoothStep。
4. **EXP-04** Cubic Inertialization：先用单根骨骼，验证起始 Pose/速度及结束 Pose/速度条件。
5. **EXP-05** A→B→C 连续惯性中断：使用最终输出历史进行 rebase，检查接缝。
6. **EXP-06** Root Motion/KCC：同一攻击动作先用 CrossFade 再用惯性化，比较实际位移与脚滑。
7. **EXP-07** Layer + AvatarMask：上半身攻击切换时只平滑上半身，不影响下半身相位。
8. **EXP-08** IK 顺序：脚 IK + 武器 IK 对比不同管线顺序，确保不破坏约束。
9. **EXP-09** 性能对照：完全同样 Clips、Rig、Graph 和角色数量，输出 CPU、GC、内存统计。
10. **EXP-10** 时间边界：0/负/超大 deltaTime，暂停、倒放、手动 Evaluate，多请求同帧。

## 8. 架构决策建议（非冻结）

- **ADR-T01** 先完成可测试的权重 CrossFade，不立即取代基础过渡。
- **ADR-T02** 惯性化作为独立 Pose Processor，可被禁用、替换或作用于特定 Layer。
- **ADR-T03** 同时支持 `Snap`、`CrossFade`、`Inertialization` 三种显式策略；不要仅按动作类型自动推断。
- **ADR-T04** 中断采用 single active inertializer + rebase-on-current-final-output；不堆叠历史 Pose 节点。
- **ADR-T05** 姿态历史始终来自统一的最终输出采样定义，且必须明确 IK 是前还是后。
- **ADR-T06** Root Motion 不直接跟随姿态惯性化，先定义与 KCC 的位移权威契约。
- **ADR-T07** 第一个商业 Alpha 不承诺 C2 连续或量化性能优势，直到 Unity 6 设备实测。

## 9. 公共资料参考

- Unity 6 Playables Examples: https://docs.unity.com/en-us/engine/6000.0/manual/animation-section/animation-mecanim/playables/examples
- Unity AnimationScriptPlayable: https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/animations/animationscriptplayable
- Unity TransformStreamHandle: https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/animations/transformstreamhandle
- Animancer v8.0 changelog: https://kybernetik.com.au/animancer/docs/changes/animancer-v8-0/
- Animancer Fade Modes: https://kybernetik.com.au/animancer/docs/manual/blending/fading/modes/
- GDC 2018 David Bollo: https://cdn.gearsofwar.com/thecoalition/publications/GDC%202018%20-%20Inertialization%20-%20High%20Performance%20Animation%20Transitions%20in%20Gears%20of%20War.pdf
- Unreal Blend Nodes: https://dev.epicgames.com/documentation/en-us/unreal-engine/animation-blueprint-blend-nodes-in-unreal-engine
- UE Dead Blending: https://dev.epicgames.com/documentation/en-us/unreal-engine/API/Runtime/Engine/FAnimNode_DeadBlending

> **下一轮建议：** 首先把 EXP-01、EXP-02、EXP-03、EXP-04 变成 Unity 6 Animation Lab 中的 PlayMode 实验，再让 Runtime / Animation Math / Performance / QA 四个智能体围绕真实数据评审。不要把未经 Unity 证实的静态读码结论当作性能事实。
