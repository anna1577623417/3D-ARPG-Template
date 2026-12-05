---
uid: "KV-QA-011"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 4576
source_line_end: 5419
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "assistant_continuation_question_missing"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-011 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：4576–5419。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：
	思考了 7m 42s

### Animancer Pro 8.0 源码剖析 · 第五轮

Mixer + Synchronization 深度评审｜播放速度、加权时间、步态相位、嵌套 Mixer、Foot Sync 与 Unity 6 独立架构

这一轮承接 ADR-019 的 2D BlendSpace 评审，研究一个比权重插值更深入的问题：

当 Walk、Run、Sprint 这些长度、节奏和姿态都不同的动画同时播放时，怎样保证它们不仅按正确的比例混合，而且在正确的时间呈现正确的动作？

本轮已重新读取你上传的 Animancer Pro v8.0.0 原始 Package。一个重要发现是：Animancer 的混合权重、动画时间、公开播放速度和 Playable 实际播放速度是四个不同的概念。 理解它们的关系，才能设计出真正自然的 Locomotion 系统。

### 一、源码揭示的核心机制

| 模块                     | 源码职责                    | 本轮研究问题               |
| ---------------------- | ----------------------- | -------------------- |
| MixerState<TParameter> | 参数改变时标记权重需要重算           | 权重和时间的更新顺序           |
| LinearMixerState       | 根据速度阈值计算 Walk/Run 权重    | 混合权重是否决定步频           |
| ManualMixerState       | 管理子状态、同步组与时间计算          | 如何同步不同长度的 Clip       |
| TimeSynchronizer<T>    | 切换动画时传递归一化播放时间          | Mixer 内同步和跨状态同步有什么区别 |
| ManualMixerTransitionT | 序列化每个子状态的速度和同步开关        | 编辑器如何表达同步策略          |
| AnimancerGraph         | 调度 PreUpdate 与 Graph 求值 | 参数更新能否及时影响本帧姿态       |

源码里有三个值得重点关注的事实。

第一，参数变化和同步可以在同一次更新中协作。

`MixerStateT.cs:184–207, 283–288` 会先根据 Dirty Flag 重算权重，再调用父类 `ManualMixerState.Update()` 执行时间同步。

换句话说，Walk/Run 权重发生变化时，时间同步计算能够使用更新后的权重，而不必固定落后一帧。

第二，Animancer 并不是简单让所有 Clip 使用同一个 `Speed`。

`ManualMixerState.cs:1120–1233` 会计算同步子状态的加权归一化时间与速度，再直接调整各个内部 Playable 的速度，使它们趋向共同的时间位置。

它修改的是内部 Playable 速度，而不是直接改写开发者配置的 `AnimancerState.Speed`。官方文档也明确解释了这一区别。kybernetik.com.au +1

第三，同步组不是越大越好。

`ManualMixerState` 的默认同步配置会把新增的子状态加入同步组，但这不意味着 Idle、Walk、Run、Sprint 都应该同步。

Idle 缺少交替落脚周期，强行与 Walk 同步，可能使 Walk 被不合理地减速。Animancer 官方教程专门提醒了这一点。kybernetik.com.au

因此，这轮最重要的初步判断是：

动画混合与动画同步必须拆成两个独立的可配置能力，而高级步态同步不能仅靠 NormalizedTime 实现。

### 二、源码数学还原：它究竟怎样让 Walk 和 Run 同步？

下面是第五轮最关键的数学部分。

### 2.1 为什么不同长度的动画会失去同步？

假设两段动画：

| 动画   | 原始时长  | 每秒推进的归一化周期 |
| ---- | ----- | ---------- |
| Walk | 1.2 秒 | 0.833 周期/秒 |
| Run  | 0.7 秒 | 1.429 周期/秒 |

即使两段动画都以 `Speed = 1` 运行，它们的归一化时间推进速度也不同。

对于动画 ：

\\phi_i=\\frac{t_i}{L_i},\\qquad
\\dot{\\phi}_i=\\frac{s_i}{L_i}

其中：

* ：动画自身播放时间。

* ：Clip 长度。

* ：播放倍率。

* ：归一化时间，循环动画可以持续超过 1。

如果两个 Clip 一开始都处于左脚触地的阶段，经过一段时间后，Walk 可能刚完成一轮，而 Run 已经进入第二轮。

这时即使二者权重各为 50%，混合姿态也可能明显不自然。

### 2.2 Animancer 的加权同步公式

我根据 `ManualMixerState.ApplySynchronizeChildren()` 的实际计算步骤，还原出如下数学关系。

首先计算各个同步子状态的相对权重 ，以及总权重：

W=\\sum_iw_i

再计算加权平均归一化时间：

\\boxed{\\bar{\\phi}=\\frac{\\sum_iw_i\\phi_i}{W}}

以及加权平均归一化速度：

\\boxed{\\bar{\\omega}=\\frac{\\sum_iw_i(s_i/L_i)}{W}}

下一帧的目标归一化时间：

\\boxed{\\phi^\*=\\bar{\\phi}+\\Delta t\\bar{\\omega}}

最后，把每段子动画的内部 Playable 速度设置为：

\\boxed{
s_i^\*=
\\frac{(\\phi^\*-\\phi_i)L_i}{\\Delta t}
}

这样在理想的本帧时间推进中：

\\phi_i+\\frac{s_i^\*\\Delta t}{L_i}=\\phi^\*

所有参与同步的 Clip 都会趋向同一个归一化时间。

这是一种很有意思的方案：不直接瞬移子动画的播放时间，而是通过临时改变 Playable 速度，让它们在下一次求值中追上共同目标。

源码对应：

`ManualMixerState.cs:1124–1233`

### 2.3 但是它有一个非常值得讨论的代价

假设：

* Walk 时长 1.2 秒，当前归一化时间 0.20。

* Run 时长 0.7 秒，当前归一化时间 0.70。

* 两者权重均为 0.5。

* 两者配置 Speed 均为 1。

* 帧间隔为 1/60 秒。

根据源码公式，计算结果为：

离线公式复算：两段动画初始不同步

Walk 本帧内部速度

### 19.36×

Run 本帧内部速度

### −9.71×

共同目标归一化时间约为 0.46885。上述结果是对源码公式的独立数值复算，并非 Unity 实测。

这说明同步算法在初始相位差距很大时，理论上可能要求某段动画瞬间高速前进，另一段动画反向播放。

它不是说角色平时就会以 19 倍速走路，而是说：让多个不同步的 Clip 在一帧内精确汇合，可能带来极大的瞬时速度修正。

因此我们自己的系统需要回答一个新问题：

> 同步应该追求一帧内严格对齐，还是允许用有限时间逐渐收敛，以换取更稳定的视觉运动？

我认为这是必须进行实验验证的架构决策，而不是一个可以忽略的数值细节。

### 2.4 已经同步之后，播放速度会是多少？

如果两个 Clip 都已经对齐在相同的归一化时间，仍使用上面的时长和权重，计算得到：

* Walk 的内部速度约为 1.357×。

* Run 的内部速度约为 0.792×。

这很合理：较长的 Walk 需要加速，较短的 Run 需要减速，使二者维持相同的步态周期推进。

所以要区分两类情况：

稳态同步：控制不同动画以共同的周期推进，通常比较稳定。

追赶同步：已有较大相位误差时，为对齐而产生短暂速度修正，可能需要限制。

### 三、源码中存在两种容易混淆的同步机制

这次还确认了 `ManualMixerState` 和 `TimeSynchronizer<T>` 并不是同一个系统。

|        | Mixer 子动画同步      | TimeSynchronizer  |
| ------ | ---------------- | ----------------- |
| 作用对象   | 同时参与混合的多个动画      | 切换前后的动画状态         |
| 触发方式   | 持续执行             | 切换时执行             |
| 核心操作   | 临时调整 Playable 速度 | 将旧动画时间传递到新动画      |
| 典型场景   | Walk + Run 共同混合  | 四方向角色从 Walk 切 Run |
| 足部语义同步 | 不支持              | 不支持               |

`TimeSynchronizer.cs:89–153` 的核心操作是：保存旧动画归一化时间，在播放新动画后检查两者是否属于同一个同步组，然后调整新动画的播放位置。

比如角色从 `Walk_Forward` 切换到 `Run_Forward`，新动作就不必总从第 0 帧开始。

这对离散方向动画集合尤其有价值。Animancer 官方的 Directional Character 示例也采用了这种方式。07-02 Directional Character

但对于我们自己的框架，我建议把它们统一归入一个 `AnimationSyncService`，通过不同策略实现，而不是公开两套容易让用户困惑的同步 API。

### 四、为什么还需要 Foot Phase Synchronization？

Animancer 官方文档明确指出，自己的 Mixer 时间同步并不等同于 Unity Mecanim 内部更复杂的 Foot Phase Synchronization。后者会根据脚步运动的不同阶段进行协调。Mixer Synchronization

举个场景：

Walk 动画的左脚落地在周期 10%，Run 动画的左脚落地在周期 25%。

把两段动画的归一化时间都调整到 10%，实际上并没有使左脚真正对齐。

我们需要将原始动画时间转换成统一的语义步态相位。

### 4.1 用足部标记同步，而不是仅用时间百分比

交互演示：语义步态相位同步

60%

Walk 原始归一化时间

### 72.0%

Run 原始归一化时间

### 81.0%

示例标记为人为设定的测试数据，不代表某段实际动画。完整周期的最后一个标记位于下一周期，显示时作循环折返。

注意，拖动滑块时，Walk 和 Run 的原始播放时间不一定相等，但它们对应的脚部运动语义是一致的。

这才是我们想实现的升级。

其数学关系可以定义为：

\\psi=F_i(\\phi_i)\\boxed{\\phi_i=F_i^{-1}(\\psi)}

* ：全同步组共享的语义步态相位。

* ：某段 Clip 的时间到语义相位的映射。

* ：根据共享相位找到该 Clip 应采样的时间。

例如 Walk 60% 的时刻和 Run 75% 的时刻，都可以代表右脚刚触地。

UE 的 Sync Marker 体系也采用类似的思想，通过不同动画中的对应标记来协调动作，还能用于非循环的 Start/Stop 动画。Epic Developer Community

### 4.2 两种方案如何取舍？

| 维度              | 归一化时间同步        | 语义足部相位同步     |
| --------------- | -------------- | ------------ |
| 实现成本            | 低              | 中高           |
| 资源标注            | 通常不需要额外 Marker | 需要           |
| 相同周期的 Walk/Run  | 表现良好           | 表现良好         |
| 不规则步态           | 可能失准           | 更适合          |
| 一段 Clip 含多个脚步周期 | 需要额外约定         | 可以通过多周期标记处理  |
| Editor 工具需求     | 简单             | 需要足部时间轴与验证工具 |

我的决定是：NormalizedSync 作为基础能力，MarkerPhaseSync 作为高级能力；两者使用同一 SyncGroup 契约。

### 五、这次发现的四个架构风险

1\. 循环边界的错误对齐

两个相位为 `0.98` 和 `0.02` 的动画，可能事实上只相差周期的 4%，但直接算术平均会得到 `0.50`。

我们必须设计循环相位展开（Phase Unwrapping），不能只依赖 `% 1` 后的浮点数平均。

2\. 嵌套 Mixer 的同步所有权

Animancer 会把嵌套 Mixer 的同步子状态交给最高层 Mixer 管理，源码位置为 `ManualMixerState.cs:925–963`。

我们需要明确 SyncGroup 的唯一 Owner，避免 Walk/Run 与方向型 Mixer 被不同层重复调整时间。

3\. 更新顺序不完全确定

Animancer 的 `RequirePreUpdate` 文档明确指出，注册对象之间的执行顺序并不保证稳定。

对我们独立开发的新系统，我建议建立显式调度阶段，避免参数求解、相位同步和事件处理互相依赖偶然的执行顺序。

4\. 相位同步不等于消除滑步

即使两只脚的触地时刻正确，KCC 的真实位移速度仍可能和动画隐含的步长不匹配。

因此同步之后，还需要速度匹配、Stride Warping 和 Foot Sliding Debugger 等能力。

### 六、我们的独立插件应该如何实现？

候选 Runtime 分层设计

Locomotion Parameters

实际速度、方向、Gait、接地信息

Blend Weight Solver

ADR-019：1D / 2D 混合权重

Animation Sync Service

Sync Group Owner

Phase Clock

Normalized Sync

Marker Phase Sync

Rate Correction

Cycle Unwrapping

Playable Binding

设置子 Clip 时间、实际速度和混合权重

Unity PlayableGraph → Animator

我建议我们的同步接口支持三种明确策略：

```csharp
public enum PhaseSyncMode
{
    Off,
    Normalized,
    MarkerPhase
}

public enum SyncAuthority
{
    LeaderFollower,
    WeightedConsensus
}
```

这不是 Animancer 原有 API，而是我们自己的原创接口草案。

其中 `LeaderFollower` 可以让主要动画成为周期权威，其余动画跟随；`WeightedConsensus` 则综合所有有效动画权重决定周期推进。

UE 的 Sync Group 也有 Leader/Follower 机制，主导动画通常会受到混合权重的影响，而且官方提醒切换主导动画时需要注意播放速度跳变。Epic Developer Community

这里需要做一项重要取舍：是否允许一帧内完全追齐，还是限制追赶速度、允许多个帧完成同步。 我倾向于后者作为安全默认模式，但必须通过实验确认实际视觉效果。

### 七、下一批应该验证的实验

| 实验      | 测试内容              | 验证目标                 |
| ------- | ----------------- | -------------------- |
| SYNC-01 | Walk/Run 不同长度     | 稳态同步与周期漂移            |
| SYNC-02 | 初始相位差距很大          | 限制速度尖峰与倒放            |
| SYNC-03 | 0.98 / 0.02 循环边界  | 周期展开是否正确             |
| SYNC-04 | Idle + Walk + Run | 非周期 Idle 不拉慢步态       |
| SYNC-05 | 八方向 Strafe        | 方向切换后仍然正确落脚          |
| SYNC-06 | 非均匀 Foot Marker   | 语义同步能否改善姿态           |
| SYNC-07 | Run→Stop→Idle     | 进入停止动作时保留脚步语义        |
| SYNC-08 | 嵌套 1D/2D Mixer    | 不重复同步、不出现权威冲突        |
| SYNC-09 | HitStop、慢动作、倒放    | 时间同步数值稳定性            |
| SYNC-10 | 1–100 个角色         | CPU、GC、活动 Clip 与性能差异 |

这里我会重点对比三种结果：原始时间各自推进、Animancer 式归一化同步、我们自己设计的限速或 Marker 同步。

必须用相同动画素材、同一角色和同一 KCC 速度，才能判断新方案是否真正改善了运动表现。

### 八、本轮交付与架构结论

本轮已经完成：

* 实际检查 v8.0.0 的 Mixer 和同步相关源代码。

* 还原主要同步数学公式与时间更新链路。

* 验证不同长度动画的同步速度计算。

* 区分持续 Mixer Sync 与一次性 TimeSynchronizer。

* 设计 Normalized Sync、Marker Phase Sync 和同步所有权的候选架构。

* 规划 10 项 Unity 实验，尚未执行运行时性能或视觉测试。

Animancer Pro 8.0 · 第五轮完整技术报告

Markdown · 约 20 KB · 源码定位、数学复算、架构选型、Foot Marker 与测试矩阵

下载第五轮完整技术报告

### 本轮新增架构决策

| ADR     | 命题                          | 当前状态 |
| ------- | --------------------------- | ---- |
| ADR-020 | 同步 API 与 SyncGroup 所有权      | 初步提出 |
| ADR-021 | 归一化同步及大误差捕获策略               | 待实验  |
| ADR-022 | Foot Marker 相位数据与 Editor 烘焙 | 待实验  |
| ADR-023 | 播放速度、步频与 KCC 速度解耦           | 初步提出 |
| ADR-024 | 步态事件和脚步音效的去重权威              | 初步提出 |
| ADR-025 | Stop/Pivot/Idle 相位衔接        | 后续专题 |

第五轮最重要的结论是：一个好的动画系统应该明确区分“权重是否正确”“姿态相位是否正确”和“实际移动是否正确”。

Animancer 8.0 为前两项中的基础工作提供了成熟机制，但对于复杂的 Foot Phase、脚掌落地稳定性和跑步滑步，我们仍然需要扩展独立模块与调试工具。

下一正式轮按照既定大纲，应当是第六轮：Layer + WeightedMask + Animation Jobs 深度剖析，重点研究蓄力时局部覆盖、释放时全身接管、骨骼权重渐变、IK 执行顺序，以及这些能力如何与本轮的下半身步态同步系统共同工作。

思考了 7m 15s

### Animancer Pro 8.0 源码剖析 · 第六轮

Layer / WeightedMask / Animation C# Jobs / 全身动作接管 / Root Motion / IK 执行顺序

本轮继续推进我们之前制定的十轮研究计划，重点解决：

如何让一个角色在移动、攻击、蓄力、受击、瞄准等多种动作同时存在时，各部分骨骼得到正确的姿态，并在状态切换时保持动作连续性？

这涉及四种不同的权重：

* State Weight：同一动画层内，各播放状态的混合权重。

* Layer Weight：一个动画层相对其他层的整体影响。

* Bone Mask Weight：该层具体影响哪些骨骼，以及影响多少。

* Constraint Weight：IK、LookAt 等姿态约束对结果施加多少修正。

这四种权重不能混为一谈。特别是，上半身动画层权重为 100%，不代表它必须控制全身骨骼。

### 一、本轮源码的关键发现

我重新解包了你上传的 `Animancer Pro v8.0.0.unitypackage`，并核对了实际实现。

| 源码模块                    | 确认的机制                                | 需要讨论的局限                     |
| ----------------------- | ------------------------------------ | --------------------------- |
| AnimancerLayerMixerList | 基于 Unity AnimationLayerMixerPlayable | AvatarMask 与 Additive 的配置能力 |
| AnimancerLayer          | 每层管理独立播放状态、权重和过渡                     | 跨层播放、状态实例及时间一致性             |
| WeightedMaskLayerList   | 自定义 AnimationScriptPlayable          | v8.0 仅实现 Base + 1 个覆盖层      |
| WeightedMaskMixerJob    | 按骨骼混合局部位置与旋转                         | 未实现逐骨骼缩放、Additive 和多覆盖层     |
| WeightedMaskLayers      | 可配置骨骼权重组及渐变                          | 权重组中断、资源验证和实时编辑             |
| LayeredAnimationManager | 示例中实现局部动作转全身动作                       | 不是完整的蓄力攻击控制框架               |

其中最重要的发现是：

Animancer 8.0 的 WeightedMask 是一个双层骨骼混合器，而不是通用无限层姿态计算框架。

具体来说，`WeightedMaskMixerJob.ProcessAnimation()` 只读取第 0、1 两个输入动画流，为所有绑定的骨骼分别混合位置和旋转。

它的局部混合可以简化为：

\\alpha_b=W_{\\text{layer}}\\cdot M_bp_b=\\operatorname{Lerp}(p_{0b},p_{1b},\\alpha_b)q_b=\\operatorname{Slerp}(q_{0b},q_{1b},\\alpha_b)

这里 是骨骼 的 Mask 权重。

更值得注意的是，该版本的 Root Motion 没有采用同一套逐骨骼 Mask 计算，而是根据覆盖层整体权重混合两个输入流的根运动线速度与角速度。

这对你的 ARPG 角色十分关键：让上半身蓄力攻击，不应该意外改变下半身的实际移动轨迹。

源码依据：`WeightedMaskMixerJob.cs:16–81`、`WeightedMaskLayerList.cs:10–19, 59–94`。

这也是我们需要独立设计 Root Motion Policy 的直接理由，而不能简单认为骨骼 Mask 自动解决所有运动冲突。

### 二、场景研究：蓄力时奔跑，松手后全身攻击

![으랴 : 마비노기영웅전](https://images.openai.com/static-rsc-4/OtQmLwU6Lxb3nfi5tewThDO44VaFoEPEroX9t81qTiaA-9u6Eh4nZbS9Zby1gBso_vrBbz5pQIfF9X8R-skXpksfkk3dyP2Fri1t1G3LNVR-0Wuqk9lF8W9cRRDJitykys2OEtD7I_TImawVwxL8Gqr6LUPDGBqIqkUTHNI5-SiUxPR3VQJH_Zk3HEEiqMqo?purpose=fullsize)

阶段 A：移动蓄力

腿部继续跑步，上半身蓄力。

![觉醒者：遗忘之誓/The Awakener: Forgotten Oath_酷玩游戏](https://images.openai.com/static-rsc-4/wW4DnKsr3NiKXUKlzWWBdUQ8ZxjIqRlch6B7G-HK7rhlooS6zb74nJSKmR6ijNMq6EiqDwQ0Hw7B8Ubg6XtcB3XIrLSqBE0qbtay9d80eKR_uRfk0RgCzL6RndtfHW5UaLY1OiOIgRcELnAztqvjg4lTFYJLb1i78T0KE-To04qguDMg3x6tM-1v0C_0en9-?purpose=fullsize)

阶段 B：全身释放

骨盆、双腿、躯干和手臂共同完成重击。

动作场景参考图，用于说明姿态需求，不是 Animancer 源码的运行截图。

### 2.1 第一阶段：移动 + 上半身蓄力

最基础的 Graph 可以是：

Base Layer

Walk / Run BlendSpace

Upper Layer

Charge Hold

Layer Mixer + Upper-Body Mask

下半身保持 Locomotion，上半身叠加蓄力姿态

最终角色姿态

但一个二值 AvatarMask 的限制是：腰部要么受蓄力影响，要么不受影响，无法给腰椎 20%、胸椎 80% 这种平滑的影响强度。

这也是 WeightedMask 的价值。

### 2.2 逐骨骼权重渐变

假设蓄力动作对不同骨骼的影响如下：

交互示意：局部蓄力 → 全身接管

0%

骨盆

0%

双腿

0%

腰椎

20%

胸椎

80%

双臂

100%

移动蓄力全身攻击接管

这里演示的是覆盖动画对各骨骼的最终有效影响。实际系统还要同时考虑 Action Layer 的整体权重、播放中的 Clip 和 Root Motion。

对应的权重渐变数学为：

M_b(t)=(1-f(t))M_b^{\\text{Charge}}
+f(t)M_b^{\\text{Release}}

如果释放时要求全身接管，则：

M_b^{\\text{Release}}=1

这样上半身原本已经接近 100% 的骨骼变化较小，而双腿、骨盆逐渐从 Locomotion 转交给攻击动作。

### 2.3 为什么不能简单把 Mask 调到全身就结束？

因为 Mask 只规定谁控制骨骼，没有规定正在播放什么姿态。

如果上层仍然播放 `ChargeHold`，我们把双腿的权重调到 100%，角色双腿可能转向蓄力动画本身的腿部姿态，而不是释放攻击的腿部动作。

因此正确的请求应该同时包含：

* 将上层动作从 `ChargeHold` 过渡到 `ReleaseAttack`。

* 让腿部与骨盆逐步受 `ReleaseAttack` 控制。

* 维护切换过程中的动画时间、姿态和过渡关系。

* 将移动权限交还给战斗系统决定。

* 根据动作的运动策略处理 Root Motion 和 KCC。

而且不能只依靠统一的 Layer Weight。若上半身本来已经稳定蓄力，直接淡出整个覆盖层，又在另一层淡入攻击，可能引入不必要的手臂姿态变化。

### 2.4 现成技术应该怎样选择？

| 方案                            | 优点                       | 局限                               |
| ----------------------------- | ------------------------ | -------------------------------- |
| Unity LayerMixer + AvatarMask | 简单、成熟、维护成本低              | 不支持逐骨骼连续权重                       |
| Animancer 式双层 WeightedMask    | 腰部和四肢可平滑交接               | v8.0 仅两个输入层                      |
| 自研通用多层 WeightedMask Job       | 逐骨骼控制灵活，能扩展多个覆盖层         | 性能、混合顺序、Additive、Root Motion 更复杂 |
| 双轨道同动作时间对齐                    | 容易使用内置 LayerMixer 实现全身过渡 | 可能需要额外播放实例与时间同步                  |

我的初步选择：基础插件默认使用 Unity LayerMixer；高级模块再提供多层 WeightedMask。

不必让每个用户为了一个简单的上半身射击动作，都承担完整自定义骨骼求解框架的复杂度。

### 三、源代码中一个值得保留的设计：骨骼权重组

![Animancer - Weighted Mask Layers](https://images.openai.com/static-rsc-4/ulixXp5Fk6A6gB1qtWch-p-vr1zQeslRi1cI2CWWROOYNUACGyK4d9Moes44dq3K0e6pVrASNxF7f-SMdlpgb1KZFRW-xuN8GFXlhG27H_aI2XOQnL8QvUw1mnmJr6EWe8nxuK6oAVY_H1fyl8r9_zp5kN2_oPg1-G5KL08-3gB4xSV92TguACcFgXhKPMgd?purpose=fullsize)

Animancer 官方 Weighted Mask 编辑窗口。按骨骼树组织多组权重，可配置并切换不同的权重预设。Weighted Mask Layers

Animancer 8.0 在 `WeightedMaskLayersDefinition` 中使用骨骼列表与一维权重数组，按组顺序保存配置。

`WeightedMaskLayers.FadeWeights()` 则会记录当前权重，并向指定预设插值。

对应源码：

* `WeightedMaskLayersDefinition.cs:25–63`

* `WeightedMaskLayers.cs:77–113`

* `WeightedMaskLayers.cs:138–218`

这让我们可以建立：

| 预设          | 使用场景         |
| ----------- | ------------ |
| FullBody    | 全身攻击、处决、特殊动作 |
| UpperBody   | 移动时蓄力、挥剑、开火  |
| Aim         | 上半身瞄准、保持枪口方向 |
| LeftArm     | 单独左手动作       |
| RightArm    | 单独右手动作       |
| HitReaction | 局部受击覆盖       |

技术收益在于：不用每帧逐根骨骼写控制代码，动画作者直接选择或渐变到一个已有预设。

但自研插件应该进一步改良数据设计。

Animancer 8.0 的这部分配置直接存放了 `Transform` 引用。对于跨角色复用的商业插件，更适合将 Mask 数据与具体角色实例拆开：

```text
BoneMaskProfile Asset
├── Skeleton / Semantic Bone IDs
├── Weight Presets
├── Per-Bone Weights
└── Default Transition Curves
             │
             ▼
Runtime Skeleton Binding
├── Resolve Bone IDs
├── Validate Hierarchy
├── Bind Stream Handles
└── Native Weight Buffers
```

这样一套 `UpperBody` 预设就有机会在多个兼容角色上复用，而不是必须保存某个 Scene 里具体角色骨骼对象的引用。

不过这也带来了新问题：同样名为 `Spine` 的骨骼，不一定在所有角色中拥有相同的结构。因此需要定义骨骼语义、Avatar 类型和映射失败时的行为，不能只靠 Transform 名称匹配。

### 四、Root Motion：本轮最值得警惕的隐藏问题

考虑以下配置：

| 参数           | 当前值             |
| ------------ | --------------- |
| Base Layer   | Run，权重 1        |
| Action Layer | ChargeHold，权重 1 |
| Hips 骨骼 Mask | 0               |
| 双腿骨骼 Mask    | 0               |
| 双臂骨骼 Mask    | 1               |

你会期待角色：

* 下半身继续跑步。

* 上半身保持蓄力姿态。

* 实际移动仍来自 Run。

但 v8.0 自定义 `WeightedMaskMixerJob.ProcessRootMotion()` 的主要行为是：

v_{\\text{root}}=(1-W)v_{\\text{base}}+Wv_{\\text{action}}

其中 是覆盖层权重，并不是骨盆的 Mask 权重。

假如 `ChargeHold` 动画也包含 Root Motion，或者它的根运动与 Run 不同，就有可能产生视觉上腿仍在跑、根运动却受蓄力动画控制的情况。

最终是否实际改变角色的位置，还取决于 `Animator.applyRootMotion`、`OnAnimatorMove` 和角色控制器如何消费根运动。

这一点不能只靠修改骨骼权重解决。

我建议把 Root Motion 单独设计成可选策略：

```csharp
public enum RootMotionPolicy
{
    BaseOnly,
    ExplicitSource,
    WeightedSources,
    ExternalKCC
}
```

对于你的蓄力攻击，建议：

* 蓄力移动：`BaseOnly`，仍使用 Locomotion 运动来源。

* 全身重击：切换到明确的攻击运动来源，或由技能 MotionProfile 提交移动请求。

* 攻击结束：重新交回 KCC 正常移动逻辑。

还发现一个重要版本差异：Animancer 官方在 v8.3.0（2026 年 3 月 28 日） 新增了 Weighted Mask Layers 的 Root Motion 权重控制功能。说明我们研究的确实是 v8.0 的版本限制，不应把它误认为 Animancer 至今没有解决。Animancer v8.3

### 五、Animation Jobs 与 IK：如何安排姿态处理顺序？

我建议优先实验以下管线：

建议的姿态计算流水线

01

Clip Sampling

AnimationClip、BlendSpace 采样

02

Layer Composition

Override、Additive、Bone Mask

03

Pose Inertialization

可选历史姿态修正

04

Rigging / IK

手部、脚部、瞄准约束

05

Animation Output

向 Animator 输出最终姿态

这是供实验验证的候选拓扑；Root Motion、事件调度与角色碰撞另外建立管线。

### 为什么优先把 IK 放在动画混合后？

假设角色在斜坡上奔跑，同时做上半身蓄力。

如果先执行 Foot IK，把双脚修正到地面，然后再进行其他大幅度的全身姿态融合，后续混合可能重新移动已经定位好的脚掌。

将 Foot IK 安排在主要姿态混合之后，可以让它针对最新的姿态和地形数据工作。

但也不能将所有 IK 一律放到最后。例如手部武器 IK、Aim Rig、Inertialization、Root Motion Warping 之间可能存在相互依赖。

因此应该有可配置的处理阶段，但不应该允许用户任意连线构造无法验证的执行顺序。

### 直接利用 Unity Animation Rigging

Unity 的 `RigBuilder` 有一个很适合我们使用的 API：

```csharp
rigBuilder.Build(playableGraph);
```

它允许在已有的 `PlayableGraph` 内构建 Rigging 节点，而不是必须创建第二套互相独立的动画图。手动求值的集成方式还需要正确调用 `SyncLayers()`。1.3.0

这是一个非常有价值的技术选型：不重写成熟的骨骼约束 Solver，只为它提供统一的 Graph 生命周期、数据配置和可视化操作。

### 六、性能：自定义 Animation Job 真的更先进吗？

不能仅凭使用 `IAnimationJob`、`NativeArray` 就认为性能必然更好。

检查 v8.0 的 `WeightedMaskLayerList.cs:64–84` 后，我确认它会获取 Animator 子层级中的 Transform，并为排除根对象后的每个 Transform 绑定一个 `TransformStreamHandle`。

`WeightedMaskMixerJob.ProcessAnimation()` 则遍历这些句柄，分别处理本地位置与旋转。

对于单角色的单次双层混合，骨骼处理成本大体随绑定 Transform 数量线性增长：

T_{\\text{weighted}}\\propto O(B)

其中 是参与处理的 Transform 数量。

这还没有算上 Clip 采样、动画流准备、其他层、IK、蒙皮与渲染的成本。

因此真正要测量的是以下几个部分：

| 测量项目               | 为什么重要                |
| ------------------ | -------------------- |
| Layer Mixer CPU    | 验证内置与自定义 Job 的实际差异   |
| Animation Sampling | 活跃 Clip 越多可能越贵       |
| Job Scheduling     | 小规模角色可能被调度开销抵消收益     |
| Native Memory      | 多角色各自拥有骨骼句柄和权重缓冲区    |
| GC Alloc           | 检查是否在热路径中分配托管对象      |
| Rigging Cost       | 约束数量与更新频率的代价         |
| Graph Rebuild      | 换角色、换 Avatar、重新绑定的成本 |

尤其需要注意 NativeArray 和 TransformStreamHandle 的所有权。

Animancer 8.0 已经使用 Graph 的 `Disposables` 集中清理自定义 Job 的 NativeArray，不能把它描述成缺乏生命周期管理的旧式代码。

我们可以做得更完善的地方是：明确 GraphOwner、SkeletonBinding 和 NativeBuffer 的关系，对角色销毁、Avatar 替换、编辑器退出预览建立自动化测试。

另外，v8.0 的 WeightedMask Job 未显式处理骨骼缩放通道。未来如果要支持缩放动画，需要单独测试和定义缩放的混合语义。

### 七、这轮形成的架构决策

| ADR     | 命题                      | 初步结论                            |
| ------- | ----------------------- | ------------------------------- |
| ADR-026 | 内置 LayerMixer 还是自研      | 内置默认，自研 Weighted 可选             |
| ADR-027 | 多层 Bone Mask 如何叠加       | 有序 Override，Additive 单独定义       |
| ADR-028 | Mask 如何跨骨架复用            | 骨骼语义 ID + 运行时绑定                 |
| ADR-029 | Root Motion 由谁控制        | 必须拥有独立 Policy                   |
| ADR-030 | 蓄力→全身攻击                 | 先验证双轨道接管，再开发动态全身 Mask           |
| ADR-031 | IK 与 Inertialization 顺序 | 默认 Layer→Inertialization→IK，待实验 |
| ADR-032 | Animation Jobs 与性能      | 明确 Native 生命周期，用 Profiler 决策    |

这些仍然是架构候选，不代表经过 Unity 验证的最终实现方案。

### 八、第六轮的 Unity 实验安排

首批最有价值的实验，我会优先排序为：

LAYER-01

奔跑 + 上半身蓄力

检查腿部、骨盆和脊柱是否受到正确覆盖

LAYER-02

蓄力释放全身攻击

检查骨骼接管、动画时间和姿态连续性

LAYER-03

Root Motion 来源冲突

验证上身动作是否改变实际移动来源

LAYER-04

连续中断

Charge → Release → Dodge → Hit，检查权重残留

LAYER-05

动画层 + IK

验证支撑脚与握剑手在不同执行顺序下的稳定性

LAYER-06

50 / 100 个角色

比较官方 LayerMixer 与自定义 Job 的性能

完整报告中另外包含 Additive、Avatar 替换、缺失骨骼、Native 资源释放等实验，共计 10 项。

### 九、本轮技术报告

已将本轮源码定位、数学公式、蓄力攻击场景、不同技术选型的收益、Root Motion 陷阱、IK 管线和自动化测试整理为独立报告。

Animancer Pro 8.0 · 第六轮技术评审

Layer / WeightedMask / Animation Jobs

Markdown · 源码行号 · 数学模型 · 7 项 ADR · 10 项实验

下载第六轮完整技术报告

本轮最重要的架构结论：动画分层的核心不只是“身体哪里播放哪个动作”，而是让每个动作来源在姿态、时间、权重、根运动和约束方面拥有明确的控制范围。

这一轮已完成真实源码静态核对与官方 API 文档研究，尚未进行 Unity 运行时验证。

按照我们的既定路线，下一轮将进入 第七轮：Animation Events + TransitionLibrary 源码深挖，重点研究动画事件语义、持续事件窗口、动作中断时的事件失效、技能取消和过渡规则矩阵，为你的 ARPG 连段系统和动画时间轴编辑器提供架构依据。

