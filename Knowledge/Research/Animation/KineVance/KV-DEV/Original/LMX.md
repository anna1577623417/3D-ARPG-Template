思考了 56s

### LMX-00 · Animancer 移动动画架构与源码研究

KineVance Locomotion Mixer & Transition System

本轮正式建立 KV-LMX 独立研究主线，不占用 ACD 的后续章节编号。

研究 Animancer 的目的不是复制它的源码，而是理解一个已经商业化的 Unity 动画插件如何组织动画播放、连续混合、参数驱动、状态切换和移动表现，再判断 KV 应当继承哪些设计思想，以及在哪些方面进行扩展。

KV-LMX 专项研究进度

### 1 / 12

### 8.3%

LMX-00 · Animancer 架构与源码分析

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · Time / Gait Synchronization

ACD 主线保留在 8/12，后续从 ACD-08 恢复。

### 一、Animancer 究竟有没有独立的 Locomotion 系统？

重新检查你上传的 Animancer Pro v8.0.0 源码后，我发现一个非常值得注意的设计。

Animancer 有专门服务于 Locomotion 的动画技术，但没有强制所有使用者采用一套固定的 Locomotion Controller。

其官方 3D Game Kit 示例，通过 `LocomotionState` 将 Mixer、角色移动参数、快速转身动画以及脚步反馈组织起来。这个状态属于示例业务代码，而不是动画播放器的核心逻辑。kybernetik.com.au +1

这正是 KV 商业插件定位需要参考的地方。

Animancer 3D Game Kit 的职责关系

CharacterBrain

玩家或 AI 的移动意图

LocomotionState / CharacterMovement

速度控制、转向判断、移动规则、状态管理

Mixer

持续走跑混合

Transition

快速转身等过渡动作

Animancer Runtime / PlayableGraph

实际动画播放与姿态输出

因此，我们未来应该区分三种产品能力。

| 层次                    | KV 应该建设什么                 |
| --------------------- | ------------------------- |
| Core                  | 通用动画节点、播放状态、混合、过渡         |
| Locomotion Extension  | 步态同步、运动动画选择辅助、距离匹配等专用表现能力 |
| Locomotion Controller | 可选的开箱即用移动演示组件，允许用户替换      |

第三层尤其重要。

商业插件既需要给予开发者足够自由，也需要让普通使用者能够通过示例快速实现一个可用角色。

不能为了追求底层解耦，最后只交付一堆 API，却让购买插件的用户必须从零编写整个移动表现系统。

### 二、源码研究：Animancer 的六大基础设施

本轮重新打开了你上传的 `Animancer Pro v8.0.0.unitypackage`，读取了以下实际源码。

| 源码                              | 研究价值           |
| ------------------------------- | -------------- |
| AnimancerLayer.cs               | 动画状态切换与过渡管理    |
| FadeGroup.cs                    | 淡变过程中多个动画节点的组织 |
| ManualMixerState.cs             | 混合器基础与子动画同步    |
| LinearMixerState.cs             | 一维参数与权重计算      |
| DirectionalMixerState.cs        | 方向混合           |
| CartesianMixerState.cs          | 二维参数混合         |
| SmoothedFloatParameter.cs       | 浮点参数平滑         |
| SmoothedVector2Parameter.cs     | 二维参数平滑         |
| TransitionModifierDefinition.cs | 特定动画组合的过渡覆盖    |
| LocomotionState.cs              | 实际角色移动状态示例     |
| CharacterMovement.cs            | 加速、制动、旋转与根运动处理 |

从这些代码中，可以将 Animancer 的移动动画能力归纳为六个相互协作的系统。

根据实际源码职责归纳的概念图，不代表 Animancer 内部严格的类继承关系或调用顺序。

其中最重要的设计是：混合权重、动画时间、过渡进度与外部驱动参数，不是同一个概念。

我认为这是目前 KV 需要重点强化的地方。

### 三、第一项技术：可组合的 Animation Node

### 3.1 Animancer 不只播放 Clip

对于商业级动画系统，播放对象不一定是一段动画。

也可能是一个混合器，而混合器内部又包含其他动画节点。

例如以下结构：

嵌套混合示意：Locomotion 本身可以作为一个完整的动画播放对象参与外部淡变。

这个设计非常有价值。

当角色从移动进入攻击时，不应该由攻击系统负责逐一停止 Idle、Walk、Run、Forward、Backward 等动画。

它只需要让整个 Locomotion Mixer 与 Attack 进行过渡。

### 对 KV 的架构启发

建议未来建立统一的可播放节点概念。

```text
AnimationNode
├── ClipNode
├── MixerNode
│   ├── LinearMixer
│   ├── DirectionalMixer
│   └── CartesianMixer
└── Layer / Composition
```

这里是逻辑模型，不代表必须使用上述 C# 继承结构。

ACD 继续描述单个动画素材，而多个 ACD 可以组合成 MixerDefinition。

不要让 ACD 为了支持混合器而变成同时持有多个 Clip 的巨型资产。

建议采用独立的 MixerDefinition 数据类型。

### 四、第二项技术：Mixer 的定义与运行状态分离

Animancer 中存在 MixerTransition，也存在 MixerState。

两者具有不同的作用。

| 类型              | 职责              |
| --------------- | --------------- |
| MixerTransition | 描述如何创建、配置并进入混合器 |
| MixerState      | 实际存在于动画图中的运行状态  |
| Mixer 参数        | 当前角色使用的混合输入     |
| 子状态权重           | 根据混合算法计算的运行结果   |

这与我们此前 ACD、AnimationPlan、PlaybackInstance 的分离原则高度一致。

KV 可以进一步扩展为：

```text
静态资产
├── ActionClipDefinition
├── MixerDefinition
└── TransitionProfile

解析计划
├── ClipPlan
└── MixerPlan

运行实例
├── ClipInstance
└── MixerInstance
```

### 4.1 策划实际配置案例

假设策划制作一个基础三维角色。

```text
Mixer_HumanLocomotion
├── Type: Linear
├── Parameter: MoveSpeed
├── Samples
│   ├── 0 m/s : ACD_Idle
│   ├── 2 m/s : ACD_Walk
│   ├── 4 m/s : ACD_Run
│   └── 7 m/s : ACD_Sprint
└── Synchronization
    ├── Idle: Independent
    ├── Walk: Gait
    ├── Run: Gait
    └── Sprint: Gait
```

这个 MixerDefinition 可以被十个不同角色共享。

但每个角色拥有独立的：

* 当前移动参数。

* 动画采样位置。

* 步态相位。

* 混合权重。

* 过渡状态。

* 参数平滑状态。

不能直接在 MixerDefinition 的 ScriptableObject 上修改这些运行时字段。

### 五、第三项技术：Linear Mixer 的真实工作原理

在上传包的 `LinearMixerState.cs` 中，Animancer 根据当前参数找到相邻两个采样阈值，再对两者进行线性插值。

例如移动速度介于 Walk 与 Run 之间时，主要由这两个动画贡献姿态权重。

数学形式为：

t=\\frac{v-v_a}{v_b-v_a}w_a=1-t,\\quad w_b=t

其中 是相邻动画的速度阈值。

### Linear Mixer · 权重计算实验

移动参数

### 3.0 m/s

Idle

0.0%

Walk

50.0%

Run

50.0%

Sprint

0.0%

启用最高速度之外的倍率扩展

最高阈值外的速度倍率

1.00×

根据相邻阈值线性混合的数学原型。倍率扩展不代表自动实现无滑步运动。

Animancer 的 LinearMixer 还支持 `ExtrapolateSpeed`。

当参数超过最高阈值时，可以调整内部播放速度，而不是继续寻找不存在的动画样本。

这个能力值得 KV 参考，但用于 Locomotion 时应该附带最大允许倍率和回退限制。

否则角色速度从7m/s增加至14m/s时，系统可能直接让 Sprint 动画以2倍速播放，破坏原本的动作风格。

### 六、第四项技术：Animancer 的时间同步算法

这是本轮源码研究中最有技术价值的部分之一。

我实际读取了 `ManualMixerState.cs` 中的 `ApplySynchronizeChildren()` 方法。

它并不是简单地让所有子动画以同样的 Speed 播放。

而是根据子动画的权重、当前归一化时间、动画长度和播放速度，计算共同的目标归一化时间，再调整各内部 Playable 的速度，使它们在下一次求值时趋向该目标。

### 6.1 为什么播放倍率相同还会不同步？

假设存在两段动画。

| 动画   | 周期时长 | 原始倍率 | 每秒周期数 |
| ---- | ---- | ---- | ----- |
| Walk | 1.2s | 1×   | 0.833 |
| Run  | 0.8s | 1×   | 1.250 |

即使两段动画都以1倍速播放，它们完成一个周期的时间也不相同。

因此混合时需要协调周期频率。

### 6.2 基于权重计算共同频率

设动画权重为 ，动画时长为 ，基础播放倍率为 。

共同归一化推进速度可以表示为：

f=\\frac{\\sum_i w_i r_i/T_i}{\\sum_i w_i}

如果 Walk 和 Run 均为50%权重，则：

f=\\frac{0.5}{1.2}+\\frac{0.5}{0.8}
\\approx1.0417

共同周期约为0.96秒。

### Time Synchronization 实验台

Run 权重

50%

Walk 权重

### 50%

Run 权重

### 50%

共同周期频率

1.042 Hz

共同周期时长

0.960s

Walk

1.250×

Run

0.833×

假设两个动画已同步到相同归一化时间，展示维持共同周期所需的播放倍率。实际 Animancer 算法还会校正当前时间差。

Animancer 官方文档也说明，同步通过改变内部 Playable 的有效速度实现，并不直接覆盖用户设置的基础 Speed。kybernetik.com.au

这是一个非常好的设计。

否则系统一旦调整动画速度，就会丢失原始播放倍率，下一次同步计算又会基于错误的速度继续修改。

### 6.3 但 KV 应该直接采用这一算法吗？

我建议保留两种同步模式，而不是用 Animancer 的时间同步替代现有 GaitCycle。

| 同步模式                 | 原理             | 适用场景      |
| -------------------- | -------------- | --------- |
| Normalized Time Sync | 协调归一化播放时间      | 一般循环动画    |
| Semantic Gait Sync   | 根据左右脚触地等语义映射相位 | 双足走跑及方向移动 |

前者不需要素材具有完整足部语义。

后者则需要 ACD 提供相位映射数据，但更适合触地时刻不一致的动画。

这两种模式应当作为 Mixer 的可选同步策略。

### 七、第五项技术：重新播放、继续播放与过渡中断

这部分与视频中的急停重启问题关系最直接。

在 Animancer 的 `AnimancerLayer.cs` 中，播放请求不会总是从头开始一个全新的淡变。

它首先判断目标动画是否已经在播放，或者是否已经处于一个足够快的淡入过程中。

如果满足条件，就允许继续已有淡变，避免不断重复启动。

而 `FadeMode.FromStart` 则允许为仍有权重的动画创建或取得另一个无权重状态，使同一个 Clip 可以从头播放，同时旧实例继续淡出。官方文档明确介绍了这一行为。kybernetik.com.au +1

### 7.1 同一个动画为什么可能需要两个运行实例？

例如一个0.6秒的 RunStart 正在播放到0.3秒。

玩家再次输入移动，系统收到重新起步请求。

如果直接把原实例的采样时间改成0秒，即使它仍然拥有100%的动画权重，也会立刻跳回初始姿态。

更合理的方法是：

双实例能够避免直接重置仍然参与混合的动画时间，但仍需要验证骨骼姿态与速度连续性。

这项能力不仅用于 Locomotion。

连续轻击、重复受击、连续闪避、反复播放装备动作，都可能需要同样的重启机制。

### 7.2 KV 应当明确的播放语义

| 播放策略            | 行为              |
| --------------- | --------------- |
| Continue        | 已经存在的目标状态继续推进   |
| Restart         | 从指定入口重新开始       |
| RestartWithFade | 创建或复用独立实例进行重启过渡 |
| PreservePhase   | 保留当前逻辑步态相位      |
| MatchEntry      | 寻找兼容的目标动画入口     |
| Seek            | 静默改变采样时间        |

第一阶段优先实现或核实现有 Continue、Restart、RestartWithFade、Seek。

PreservePhase 属于步态同步扩展，MatchEntry 则属于未来姿态匹配专项。

### 八、第六项技术：移动速度平滑不等于 Mixer 参数平滑

这也是本次源码研究发现的重要区别。

在 Animancer 的 3D Game Kit 示例中，`CharacterMovement.UpdateSpeedControl()` 首先根据输入和最大移速计算期望速度，再通过加速度或减速度逐步改变 ForwardSpeed。

随后，`LocomotionState.FixedUpdate()` 将 ForwardSpeed 传给 LocomotionMixer。

所以该示例并不是简单地将原始输入直接作为 Mixer 参数。

而是在移动逻辑层已经建立了一个速度渐变过程。

同时，Animancer Core 还另外提供 `SmoothedFloatParameter` 和 `SmoothedVector2Parameter`，用于通用动画参数平滑。

两者职责不同。

| 平滑位置                | 目的         |
| ------------------- | ---------- |
| Input Filtering     | 过滤输入噪声     |
| Motion Acceleration | 改变实际计划移动速度 |
| Parameter Smoothing | 改善动画参数连续性  |
| Weight Transition   | 改善动画权重交接   |
| Pose Processing     | 修正最终骨骼姿态   |

我们不能在这五个层次同时叠加很长的平滑时间，否则角色很容易变得迟钝。

### 8.1 动画参数到底应该依据什么速度？

我建议 KV 接受外部参数，不擅自决定速度的来源。

由 ARPG Locomotion 适配器根据具体用途选择：

| 参数来源     | 适合用途        |
| -------- | ----------- |
| 原始输入     | 移动意图、快速起步判断 |
| 期望速度     | 下一段动画预测     |
| 计划速度     | 正常移动混合      |
| KCC 实际速度 | 脚滑与运动适配     |
| 表现速度     | 特定视觉调整      |

Animancer 的示例 ForwardSpeed 是由代码推进的速度控制参数，而非直接测量的碰撞后实际速度。因此我们不能将其误认为已经完整解决了 KCC 实际速度反馈问题。

对于 KV 插件，最重要的是提供清晰的参数接口和可配置的处理机制。

### 九、与现有 KV 实际实现对照

本轮还重新读取了 GitHub 中的 [ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com)。

现有 KV 已经具有相当多可以继承的基础。

| 能力                 | KV 当前源码情况             | 推荐演进               |
| ------------------ | --------------------- | ------------------ |
| 单动画播放              | 已有                    | 保留                 |
| 多速度采样混合            | SetSpeedBlend         | 抽象为 LinearMixer 能力 |
| 四方向混合              | SetDirectionalBlend   | 扩展通用方向混合           |
| 左右脚相位映射            | GaitCycle             | 继续发展               |
| 外部相位采样             | SampleSpeedBlendPhase | 纳入同步策略             |
| 从当前姿态交接            | PlayFromCurrentPose   | 保留并验证中断            |
| 多来源淡变              | AdvancePoseFade       | 强化生命周期及诊断          |
| 参数驱动机制             | 当前主要为方法参数             | 建立可复用参数绑定          |
| 独立 MixerDefinition | 本次审查入口未见统一实现          | 后续专项               |
| Transition Library | 尚未建立统一证据              | 后续专项               |

### 9.1 当前方向混合存在的具体问题

现有 `SetDirectionalBlend()` 根据局部速度的 X、Z 分量绝对值之和计算移动权重。

对于速度模长相同的两种输入：

* 正前方半速：移动权重为50%。

* 右前方45°半速：移动权重约70.7%。

这就是此前 KV-MOVE 实验已经发现的斜向权重偏差。

第一阶段应把方向混合的两个问题分别解决：

* 方向分布：应该由哪些方向样本参与混合。

* 速度权重：应该有多少 Idle 与移动姿态参与混合。

不应使用同一个未经区分的量同时决定两者。

### 9.2 当前 KV 有必要推倒重做吗？

没有必要。

现有 `ClipPlayback` 中已经具有动画交接、来源权重衰减、多速度混合和手动相位采样机制。

更合理的方向是：

先抽离纯计算策略，再逐步提炼正式 Mixer 与 Transition 接口，最后补齐商业插件的独立配置工具。

而不是把 Animancer 的完整类型体系原样复制到 KV。

### 十、重新理解视频中的急停重启问题

经过本轮研究，我建议将急停后重新启动分成四种情况。

| 场景                | 推荐动画处理                |
| ----------------- | --------------------- |
| 完全停止后重新移动         | Start 或 Idle→Mixer 过渡 |
| 正在 Stop，尚未完全停止    | Stop→Run 或专用 Restart  |
| 已进入 Idle，但旧淡变尚未结束 | 从当前混合结果重新定向权重         |
| Run 仍然存在于混合图中     | 根据策略继续、恢复相位或重新选择入口    |

最后一种情况尤其值得研究。

如果 Run 状态仍然存在于动画图中，并不一定意味着应该继续原来的采样时间。

因为角色可能已经发生重心变化，旧 Run 的步态相位不再与当前身体姿态相容。

因此未来需要同时具有：

* 保留播放状态的能力。

* 选择新动画入口的能力。

* 从当前混合姿态平滑交接的能力。

不能只实现一种固定策略。

### 10.1 过渡中断数学原型

假设 Idle、Run、Stop 三个动画正在混合。

在停止过程中，当前权重为：

W=(0.2,\\ 0.3,\\ 0.5)

此时玩家重新输入移动。

新目标是：

W^\*=(0,\\ 1,\\ 0)

我们不应该先强制恢复成 Stop 100%，再从 Stop 淡入 Run。

而应该直接从当前权重向新目标过渡。

W(t)=(1-\\alpha)W_0+\\alpha W^\*

### Stop → Run · 过渡中断实验台

中断时 Stop 权重

50

%

重新启动过渡时间

120ms

中断后经过时间

40ms

Idle

13.3%

Run

53.3%

Stop

33.3%

理想化权重连续模型。动画采样时间、骨骼姿态及速度仍需要额外验证。

这套方法只能确保混合权重连续，不能自动确保姿态变化速度连续。

不过它应该成为高级过渡系统的基础要求。

### 十一、商业级 KV 的资产体系需要如何演进？

我建议在保留 ACD 定位的基础上，逐步形成五种不同的配置对象。

| 配置对象                 | 职责                |
| -------------------- | ----------------- |
| ActionClipDefinition | 描述一段动画素材及分析数据     |
| PlaybackPreset       | 定义独立播放的时长、速度和使用范围 |
| MixerDefinition      | 定义多个动画如何组合        |
| TransitionProfile    | 定义动画节点如何过渡        |
| TransitionLibrary    | 管理特定来源与目标组合的过渡覆盖  |

未来还可以拥有 LocomotionPresentationProfile。

它负责将 Mixer、Start、Stop、Pivot 和相关表现策略组织成可供角色使用的整体配置。

但不持有完整 ARPG 玩法规则。

KineVance Assets

ACD_Idle.asset

单动画素材

ACD_Walk.asset

单动画素材

ACD_Run.asset

单动画素材

ACD_RunStop.asset

停止动画素材

Mixer_Locomotion.asset

速度与方向混合

Transition_Default.asset

通用过渡设置

TransitionLibrary_Human.asset

动画组合覆盖规则

LocomotionPresentation_Human.asset

移动表现配置组合

候选资产组织示例。并不要求每个简单角色都创建全部类型的资产。

简单用户应该仍然可以直接选择一个 AnimationClip 并播放。

高级用户再逐步使用 ACD、Mixer、TransitionLibrary 和分析工具。

这才符合商业插件的使用门槛设计。

### 十二、KV 与 Animancer 的技术路线差异

我们不需要在所有领域超过 Animancer。

更应该选择具有明确使用价值的差异化能力。

| 技术领域       | Animancer 参考方向       | KV 推荐方向              |
| ---------- | -------------------- | -------------------- |
| 播放接口       | 简洁直接                 | 同样保持简洁               |
| 混合器        | 通用一维、二维混合            | 独立实现通用混合与语义扩展        |
| 参数         | 参数绑定及平滑              | 继承设计思想               |
| 同步         | 归一化时间协调              | 普通时间与足部语义双策略         |
| Transition | 淡变配置及组合覆盖            | 增加明确入口和时间策略          |
| 动画素材       | Clip 与 Transition 配置 | ACD 统一素材语义及分析        |
| 动作节奏       | 速度与起始时间配置            | 强化积分 TimeWarp        |
| 运动分析       | Root Motion 使用能力     | 强化 XYZ、Yaw 与曲线提取     |
| 步态分析       | 时间同步及示例              | 专门的接触、步幅和相位工具        |
| 制作工具       | Inspector 与运行时调试     | 强化策划生产流程             |
| 高级检索       | 本轮未证实完整 MM           | 后续独立 Motion Matching |

我认为 KV 最值得建立差异化的三个方向是：

动画素材分析、精确时间控制、面向策划的高级动画制作工具。

这些能力与我们的 ARPG 工程需求高度一致，同时也具有通用商业插件价值。

### 十三、商业插件必须注意的源码许可边界

我们可以研究 Animancer 的公开文档、行为特征、算法原理以及你持有的合法资源。

但 KV 如果未来准备独立商业发布，就不应该将 Animancer 的专有源码直接复制、改名或者轻微修改后作为自己的产品出售。

建议正式建立独立实现规则。

| 行为                      | 建议           |
| ----------------------- | ------------ |
| 阅读官方技术文档                | 采用           |
| 研究数学原理与架构思想             | 采用           |
| 独立实现 Mixer 和同步算法        | 采用           |
| 使用黑盒对照验证行为              | 采用           |
| 直接复制 Animancer 源码       | 禁止纳入 KV 发布代码 |
| 将 Animancer 私有素材随 KV 分发 | 未确认许可前禁止     |

具体商业授权仍需以实际购买许可及适用条款为准，本轮没有完成法律许可专项审查。

这一点最好现在就确立，不要等 KV 准备出售时才清理历史代码来源。

### 十四、策划向能力总结

### DCS-LMX00 · 通用移动动画与过渡基础设施

这轮研究完成后，未来使用 KV 的开发者与策划应该获得以下能力。

| 编号   | 制作能力                 | 解决的问题                  |
| ---- | -------------------- | ---------------------- |
| DC01 | 创建可复用的动画混合资产         | 每个角色重复编写走跑混合           |
| DC02 | 独立配置速度与方向参数          | 移动表现无法灵活调整             |
| DC03 | 控制动画参数平滑             | 起停时出现硬切                |
| DC04 | 配置普通时间同步             | 不同长度动画混合不协调            |
| DC05 | 配置足部语义同步             | 左右脚接触时刻不一致             |
| DC06 | 设置不同动画组合的过渡          | 所有动作共用同一个 FadeDuration |
| DC07 | 配置重播与继续播放策略          | 同一动作重复播放时跳帧            |
| DC08 | 让过渡途中接受新请求           | Stop→Run 时产生姿态弹跳       |
| DC09 | 将 Mixer 作为完整节点参与攻击混合 | 移动与战斗衔接逻辑复杂            |
| DC10 | 实时查看参数、权重与采样时间       | 无法定位动画异常               |
| DC11 | 不依赖 ARPG 使用 KV       | 商业插件与项目业务耦合            |

这些能力不是只为 Locomotion 服务。

例如瞄准混合、骑乘表现、飞行姿态、上半身攻击、装备动画以及角色演出，也可以复用这些基础设施。

### 十五、建议立即开展的受控实验

本轮不建议立即开发完整的 MixerDefinition 和 TransitionLibrary 资产系统。

应该先针对视频问题建立最小实验。

KV-LMX · 第一轮实验清单

尚未执行的新实验

### 0/8

LMX-E01 · 中断连续性

在淡出过程中重新播放目标动画，记录中断前后的权重与姿态。

LMX-E02 · 重复请求

每帧持续请求同一个 Run，验证动画不会无意义重启。

LMX-E03 · 同素材重播

同一攻击动画尚未淡出时重新播放，验证独立实例行为。

LMX-E04 · 参数跳变

对照原始速度、加速后的速度及表现平滑速度。

LMX-E05 · 步态恢复

停止后分别测试相位重置、相位保留及入口匹配。

LMX-E06 · 图节点生命周期

连续反向和中断时记录节点创建、销毁与峰值数量。

LMX-E07 · 独立待机

长时间停止时保持 Idle 正常呼吸，重新起步。

LMX-E08 · 真实移动

接入实际位移后记录脚滑及运动响应，而非只测试原地姿态。

复制实验任务清单

其中 E01、E02、E04、E05 的优先级最高。

因为它们最有可能帮助我们排除或定位视频中的急停重启异常。

### 十六、本轮新增候选决议

继承此前 LMX-R001—R012，本轮新增24项。

### LMX-R013—R024 · 产品与基础架构

| 编号   | 候选决议                           |
| ---- | ------------------------------ |
| R013 | KV 提供通用 Locomotion 表现扩展及可选示例组件 |
| R014 | KV 不强制用户使用特定角色控制器              |
| R015 | Mixer 与 Clip 均可作为播放节点          |
| R016 | 支持合理的动画节点组合与嵌套                 |
| R017 | ACD 保持单素材定义职责                  |
| R018 | MixerDefinition 作为独立配置概念       |
| R019 | Mixer 静态定义与运行实例分离              |
| R020 | 多角色共享定义但不共享运行状态                |
| R021 | 参数、权重、采样时间与淡变进度分离              |
| R022 | 混合方向分布与整体移动权重分离                |
| R023 | 速度倍率扩展必须具有合理限制                 |
| R024 | 同步修正后的有效速度不覆盖基础速度              |

### LMX-R025—R036 · 同步、过渡与商业工程

| 编号   | 候选决议                                   |
| ---- | -------------------------------------- |
| R025 | 支持普通归一化时间同步                            |
| R026 | 支持基于 ACD 语义的步态同步                       |
| R027 | 同步策略能够按子动画独立配置                         |
| R028 | 重复播放请求不应无条件重启淡变                        |
| R029 | 同一素材允许存在独立重播实例                         |
| R030 | 过渡中断从当前有效混合状态交接                        |
| R031 | 参数平滑与实际运动加速分离                          |
| R032 | 参数来源由外部消费者明确选择                         |
| R033 | 动画节点生命周期纳入性能及回归测试                      |
| R034 | PlaybackPreset、Mixer、Transition 具有独立职责 |
| R035 | 高级资产采用渐进式配置，保留简单播放入口                   |
| R036 | 商业化 KV 采用独立实现与明确的代码来源管理                |

此前累计

### 12

本轮新增

### 24

LMX 累计

### 36

这些决议暂时仍为候选方案，不自动扩大 ACD Foundation 的施工授权。

### 十七、后续 KV-LMX 研究路线

LMX-00 · Animancer 架构与源码研究

LMX-01 · 通用 Mixer 与动画节点组合

LMX-02 · Parameter System 与参数平滑

LMX-03 · 时间同步与足部语义同步

LMX-04 · Transition Library 与过渡配置

LMX-05 · 过渡中断、重播与生命周期

LMX-06 · Start、Stop、Restart

LMX-07 · Quick Turn、Pivot、Turn In Place

LMX-08 · Distance Matching

LMX-09 · Pose Matching 与 Inertialization

LMX-10 · Stride Warping 与 Foot Lock

LMX-11 · 移动动画编辑器、性能与验收

### 下一轮：LMX-01 · 通用 Mixer 系统精讲

下一轮将进入真正的 Mixer 技术选型。

重点不只是传统的 Linear、Directional、Cartesian Mixer，还包括：

| 研究内容              | 要解决的问题        |
| ----------------- | ------------- |
| 1D Mixer          | 多档速度如何连续混合    |
| Directional Mixer | 四向、八向及不规则方向采样 |
| Cartesian Mixer   | 任意二维参数如何计算权重  |
| Nested Mixer      | 速度与方向是否应该分别组织 |
| Idle Weight       | 如何正确分配待机权重    |
| Sparse Samples    | 动画包缺少部分方向怎么办  |
| Weight Solver     | 不同混合算法的数学原理   |
| Mixer Transition  | 混合器之间如何切换     |
| Persistent Nodes  | 是否应该让动画节点常驻   |
| Mixer Editor      | 策划如何可视化编辑混合空间 |

尤其是二维 Locomotion 混合，存在多种值得比较的技术路线：

* 四向权重分配。

* 八向相邻扇区插值。

* 速度与方向分层混合。

* 二维三角剖分与重心坐标插值。

* Gradient Band Interpolation。

* 多速度环方向混合。

我们需要分别判断它们的精度、连续性、资源要求、运行成本与编辑难度，最终选择 KV 自身的 Mixer 算法体系。

本轮研究限制： 已重新读取上传的 Animancer 8.0.0 相关源码、官方技术文档以及 KV 的历史源码快照，但没有运行新的 Unity 实验，也没有测得视频中急停重启的真实权重日志。新增资产类型、同步策略和节点组合方案是独立设计建议，并非 Animancer 的现有接口，也不是已完成的 KV 功能。

本轮的核心结论是：商业级动画插件不仅需要能够播放一段动画，更需要能够把多个动画组织成连续、可控制、可中断、可复用的表现系统。KV 接下来的重点，应当从单 Clip 播放能力逐渐扩展至完整的动画组合能力。

思考了 37s

### LMX-02 · Parameter System 与动态参数控制

Animation Parameters · Signal Processing · Damping · Response Budget

本章研究一个看起来简单，但实际上会影响整个动画系统品质的问题：

外部游戏逻辑产生的数据，应该经过怎样的处理，才能成为稳定、准确且响应及时的动画驱动参数？

此前我们已经确定 Mixer 的权重求解算法，但即使拥有非常优秀的 Mixer，如果输入参数不断突变、被多个系统同时修改，或者在一帧内重复推进，最终动画仍然可能表现得很糟糕。

这也是之前视频中急停后重新启动出现硬切感的一个重要排查方向。

KV-LMX 研究进度 · 本轮目标

### 3 / 12

### 25%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · Time / Gait Synchronization

继承 LMX-R001—R066。本轮新增决议从 R067 开始，ACD 主线暂不改变。

### 一、Parameter System 应该解决哪些实际问题？

| 实际问题               | 所需能力      |
| ------------------ | --------- |
| 起步时直接进入最大跑步权重      | 参数平滑      |
| 急停时突然切回 Idle       | 非对称响应控制   |
| A/D 交替输入导致表现抖动     | 方向参数处理    |
| 359°转向1°时旋转一整圈     | 周期角度处理    |
| 跑步转弯时身体没有惯性        | 角速度与加速度驱动 |
| 多个 Mixer 需要同一个移动速度 | 参数绑定      |
| 多个角色共享配置导致状态污染     | 参数实例隔离    |
| 攻击结束时移动参数已经过期      | 参数生命周期管理  |
| 不同帧率下手感不同          | 时间稳定的滤波算法 |
| 动画播放过程中多个系统争抢参数    | 参数所有权     |
| 动画平滑后角色反应迟钝        | 响应预算      |
| 策划无法知道动画为什么异常      | 参数实时诊断    |

KV 的 Parameter System 不应该只是一个 `Dictionary<string, float>`。

它应该是一套能够连接外部数据、动态信号处理与动画消费节点的通用基础设施。

### 第二部分：公开技术资料与实际工程证据

### 二、工业界已经有哪些成熟的处理方式？

本轮继续采用独立研究规范，不以商业源码作为施工模板。

| 公开资料                                      | 研究价值            |
| ----------------------------------------- | --------------- |
| Unity Mathf.SmoothDamp                    | 带速度状态的平滑响应      |
| Frame Rate Independent Damping Using Lerp | 指数衰减与帧率无关的插值    |
| Unreal Engine Blend Spaces                | 混合空间输入平滑、样本权重平滑 |
| Animancer Parameters                      | 通用参数绑定与平滑参数组件   |

其中 UE 的 BlendSpace 有一项特别值得我们注意的设计：它既支持输入轴平滑，也支持直接平滑动画样本权重。这两者是不同的机制。Epic Developer Community +2

Animancer 的公开文档则提供命名参数、多个消费者绑定同一参数以及平滑参数的机制。kybernetik.com.au

这些都支持我们上一轮的研究判断：

普通 CrossFade 并不能解决所有连续动画参数变化的问题。

### 三、现有 KV 参数驱动能力审查

本轮重新读取了 GitHub 中的实际代码：

[CharacterActionPlayer.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Integration/Animation/CharacterActionPlayer.cs?utm_source=chatgpt.com)、[ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com) 和 [MotionIntegration 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/MotionIntegration/README.md?utm_source=chatgpt.com)。

现有 `CharacterActionPlayer` 已经支持以下接口：

```csharp
SampleLocomotion(float blend, double phase);

SampleLocomotionSpeed(
    float metresPerSecond,
    double phase,
    double deltaSeconds);
```

当前实现的基本流程是：

```text
外部传入速度参数
        ↓
SetSpeedBlend
        ↓
立即计算动画权重
        ↓
SampleSpeedBlendPhase
        ↓
按照外部相位采样动画
        ↓
AdvancePoseFade
```

通过源码可以确定几个值得继续研究的问题。

| 当前源码行为                         | 潜在影响                     |
| ------------------------------ | ------------------------ |
| 速度参数直接传入 Mixer                 | 参数突变可以立即改变权重             |
| SetSpeedBlend 内部调用 Evaluate(0) | 权重更新与时间采样分别求值            |
| 步态相位由外部传入                      | 已具备外部时间控制基础              |
| 无 deltaSeconds 的采样入口完成当前姿态淡变   | 调用不同重载可能产生不同过渡表现         |
| 全身动作期间拒绝移动采样                   | 移动恢复时需要注意旧参数快照           |
| 每次设置速度时重新验证样本                  | 后续可将静态验证迁入 MixerCompiler |

其中最值得排查的是：

目前速度参数变化与姿态淡变，并没有通过一套统一的参数处理机制进行协调。

不过这只是当前源码能够说明的潜在问题，尚不能证明它就是你上传视频中硬切现象的根因。

### 第三部分：Parameter System 的基础模型

### 四、什么是动画参数？

动画参数是一种由外部系统或内部表现模块提供、用于控制动画状态的动态数据。

它不局限于速度。

| 参数             | 数据类型    | 使用场景   |
| -------------- | ------- | ------ |
| MoveSpeed      | Float   | 走跑混合   |
| LocalVelocity  | Vector2 | 八方向移动  |
| TurnRate       | Float   | 转弯倾斜   |
| AimYaw         | Angle   | 左右瞄准   |
| AimPitch       | Float   | 上下瞄准   |
| Grounded       | Bool    | 接地状态   |
| GaitPhase      | Phase   | 步态同步   |
| Fatigue        | Float   | 疲劳动画   |
| Stance         | Enum    | 战斗姿态   |
| WeaponWeight   | Float   | 负重表现   |
| DistanceToStop | Float   | 急停动画   |
| ActionProgress | Float   | 外部动作时间 |

但是并不是所有参数都适合放进同一个处理机制。

例如 Grounded 属于离散状态，不应该通过 SmoothDamp 从 False 平滑到 True。

ActionProgress 属于外部时间权威，也不应该为了动画看起来平滑而修改其逻辑推进速度。

### 五、参数需要区分五个层次

这是本轮最重要的数据模型之一。

Raw Value · 原始输入值

例如玩家按下W，输入强度立即变为1

Source Value · 业务数据值

例如期望速度6m/s，实际速度2m/s

Target Value · 动画目标参数

根据绑定与映射规则得到动画目标

Processed Value · 处理后参数

经过限速、阻尼或其他处理

Resolved Output · 动画消费结果

最终的Mixer权重、姿态或其他表现控制

例如角色重新开始跑步：

| 数据         | 假设数值   |
| ---------- | ------ |
| 原始输入强度     | 1.0    |
| 期望移动速度     | 6.0m/s |
| KCC 实际速度   | 2.4m/s |
| Mixer 目标速度 | 2.4m/s |
| 平滑后表现速度    | 2.2m/s |

这些数据可以同时存在。

不能使用一个名为 Speed 的变量，在不同阶段不断覆盖其含义。

对于商业级 KV，参数还应该具有明确的单位、坐标空间和数据语义。

例如 `MoveSpeed` 使用 m/s，而 `TurnRate` 使用 deg/s。不能默认所有 Float 都是0—1的归一化数值。

### 第四部分：Parameter System 的架构设计

### 六、参数定义与实例分离

延续 ACD 和 Mixer 的架构原则，Parameter System 也应该区分静态配置与运行状态。

| 类型                  | 职责                  |
| ------------------- | ------------------- |
| ParameterDefinition | 参数名称、稳定身份、类型、单位、默认值 |
| ParameterBinding    | 将某个参数绑定至动画消费对象      |
| ParameterProcessor  | 参数处理算法及配置           |
| ParameterInstance   | 当前值、目标值、滤波内部状态      |
| ParameterStore      | 当前动画角色的参数集合         |
| ParameterSnapshot   | 某个更新时刻的一致数据视图       |

例如：

```csharp
public struct FloatParameterDefinition
{
    public ParameterId Id;
    public string DisplayName;
    public float DefaultValue;
    public ParameterUnit Unit;
}
```

独立运行实例则可能具有：

```csharp
public struct FloatParameterState
{
    public float Target;
    public float Current;
    public float Velocity;
}
```

上述代码只是候选契约，不是最终 API。

这里需要注意：

`Velocity` 对于弹簧阻尼算法很重要，但对于即时参数或普通指数滤波未必必要。因此最终不应强迫所有参数都持有相同的运行数据。

### 七、是否应该为每个参数创建 ScriptableObject？

不建议。

如果一个角色有几十个参数，每个参数都创建独立 SO，整个项目的资源组织很容易变得混乱。

我更倾向以下方式：

| 使用方式          | 推荐配置                 |
| ------------- | -------------------- |
| 简单动画播放        | 直接 API 参数            |
| 普通 Mixer      | 内联参数定义               |
| 多个 Mixer 共享参数 | ParameterSchema      |
| 多角色共享表现配置     | 可复用 ParameterProfile |
| 外部业务系统接入      | 运行时参数绑定              |

商业级插件必须同时照顾简单使用和高级使用场景。

用户应该可以直接写：

```csharp
mixer.SetParameter(3.5f);
```

也可以进一步使用：

```csharp
parameters.Set(MoveSpeedId, 3.5f);
```

让多个动画节点消费同一个参数。

不能因为我们希望建设统一参数系统，就禁止原有的简洁调用方式。

### 第五部分：六种参数处理算法

### 八、方案 A：Instant，即时更新

最基础的方式：

x_{new}=x_{target}

不进行任何时间平滑。

适合以下场景：受击标志、死亡状态、接地状态、动作时间、强制姿态控制，以及已经由外部系统处理好的速度参数。

即时更新不是一种落后的实现。

如果输入数据本身已经足够稳定，就不应该为了架构统一而增加额外延迟。

### 九、方案 B：Rate Limit，变化速率限制

例如限制表现速度每秒最多增加20m/s。

x_{new}=x+
\\operatorname{clamp}(x_{target}-x,-r\\Delta t,r\\Delta t)

在 Unity 中可以通过 `Mathf.MoveTowards` 表达这类行为。

```csharp
float next = Mathf.MoveTowards(
    current,
    target,
    maxRate * deltaTime);
```

优点是容易理解、能够在有限时间内准确到达目标，并且策划可以直接使用具有实际单位的变化速率。

缺点是目标改变时，参数变化速度可能立即改变，导致一阶导数不连续。

### 非对称速率控制

我们还可以分别配置上升与下降速度。

例如：

| 参数          | 候选值    |
| ----------- | ------ |
| RiseRate    | 30m/s² |
| FallRate    | 50m/s² |
| TargetSpeed | 6m/s   |

从0加速至6m/s需要200ms，而从6m/s降低至0只需要120ms。

这可以用于制作起步略有重量感、松开输入又能快速停止的表现。

注意，这里的变化速率属于表现参数处理，不自动改变 KCC 实际加速度。

### 十、方案 C：Exponential Damping，指数阻尼

这是我最推荐作为 KV 第一版通用参数平滑算法的方案。

很多开发者使用：

```csharp
current = Mathf.Lerp(current, target, 0.1f);
```

这会产生帧率依赖。

因为每秒执行30次与每秒执行120次，最终接近目标的速度明显不同。

更合适的指数衰减形式是：

\\alpha=1-e^{-\\lambda\\Delta t}x_{new}=x+(x_{target}-x)\\alpha

Rory Driscoll 的公开技术文章系统介绍了这种与时间步长关联的阻尼插值方法。CodeItNow

### 使用半衰期作为编辑参数

我建议 KV 提供 HalfLife，而不是要求策划直接编辑数学常量 。

\\lambda=\\frac{\\ln 2}{h}

其中 为半衰期。

每经过一个半衰期，当前值与目标值之间的差距缩小一半。

例如半衰期为40ms：

| 时间    | 接近目标的程度 |
| ----- | ------- |
| 40ms  | 50%     |
| 80ms  | 75%     |
| 120ms | 87.5%   |
| 160ms | 93.75%  |
| 200ms | 96.875% |

这个参数具有非常明确的数学语义。

对应的独立实现也很简单：

```csharp
public static float Damp(
    float current,
    float target,
    float halfLife,
    float dt)
{
    if (dt <= 0f)
        return current;

    if (halfLife <= 0f)
        return target;

    float alpha = 1f - Mathf.Exp(
        -0.69314718f * dt / halfLife);

    return current + (target - current) * alpha;
}
```

正式实现仍需要对非有限数值、合法范围及初始化状态进行检查。

这里的时间步长稳定性成立于目标值在更新区间内保持不变等条件下。如果不同帧率采集到不同的输入轨迹，仍然可能出现差异。

### 十一、方案 D：Critical Damping，临界阻尼

指数阻尼是一阶系统。

它可以让参数值连续变化，但当目标值突然改变时，参数变化速度也可能突然改变。

如果我们希望角色转弯时具有更加自然的惯性，则可以研究二阶弹簧阻尼系统。

\\ddot x+2\\zeta\\omega\\dot x+
\\omega^2(x-x_{target})=0

其中：

| 参数  | 含义     |
| --- | ------ |
|     | 当前值    |
|     | 参数变化速度 |
|     | 系统响应频率 |
|     | 阻尼比    |

当 时，为临界阻尼。

欠阻尼

临界阻尼

过阻尼

相同自然频率、相同初始条件下的理论阶跃响应。

欠阻尼可能产生回弹和超调。临界阻尼在这类初始条件下能够快速、无振荡地接近目标。过阻尼则更加缓慢。

Unity 的 `Mathf.SmoothDamp` 提供了类似弹簧阻尼的平滑响应，并维护当前速度状态及最大速度约束。Scripting API: Mathf.SmoothDamp

### KV 的建议

| 使用场景       | 推荐处理          |
| ---------- | ------------- |
| 基础速度 Mixer | Instant 或指数阻尼 |
| 身体前后倾斜     | 临界阻尼          |
| 转弯时的身体侧倾   | 临界阻尼          |
| 武器惯性表现     | 可控弹簧          |
| 装饰物轻微晃动    | 可选欠阻尼         |
| 动作逻辑进度     | 不使用弹簧         |

弹簧系统可以成为通用高级表现工具，但不能用于所有参数。

### 十二、方案 E：有限时间过渡

例如要求参数在120ms内准确到达目标。

这与指数阻尼的渐近接近不同。

可以定义：

u=\\operatorname{clamp}(t/T,0,1)

再使用不同曲线。

| 曲线           | 数学形式    |
| ------------ | ------- |
| Linear       |         |
| SmoothStep   |         |
| SmootherStep |         |
| Custom Curve | 策划定义的曲线 |

其中 SmoothStep 和 SmootherStep 可以改善固定起止条件下的端点导数连续性。

但是如果过渡途中突然更换目标，就需要重新处理当前速度及新曲线的初始条件。

不能认为使用 SmoothStep 就自动保证任意中断时刻的速度连续性。

我建议这种有限时间过渡主要用于：

动画权重过渡、状态切换、姿态渐入渐出、明确持续时间的表现控制。

不建议把它作为所有连续变化参数的默认滤波器。

### 十三、方案 F：One Euro Filter，自适应滤波

这是本轮补充的学术研究方向。

2012年，Casiez、Roussel 和 Vogel 在 CHI 学术会议发表：

[1 € Filter: A Simple Speed-Based Low-Pass Filter for Noisy Input in Interactive Systems](https://doi.org/10.1145/2207676.2208639?utm_source=chatgpt.com)。

该方法使用根据输入变化速度动态调整截止频率的一阶低通滤波器，试图同时降低静止时的抖动和快速运动时的延迟。doi.org +1

基本思想可以概括为：

f_c=f_{min}+\\beta|\\widehat{\\dot x}|

* 输入变化较慢时，使用较强的平滑。

* 输入变化较快时，降低平滑带来的延迟。

这项技术可能适用于 KV 的高级姿态驱动，例如体感输入、实时动作捕捉、程序化瞄准和带噪声的 IK 目标。

但是它不一定适合处理键盘 A/D 狂按。

因为键盘的快速反向并不是随机噪声，而可能是玩家真实的操作意图。自适应滤波甚至可能让快速反向更容易通过。

因此，我建议将其纳入后续高级信号处理实验，不进入第一期 Parameter System 的核心实现。

### 第六部分：算法交互对照实验

### 十四、不同平滑方式究竟差多少？

以下实验采用同一个从0变化至目标值的阶跃输入。

### KV Parameter Benchmark · 阶跃响应

起步 0→目标急停 目标→0

目标速度幅度

6.0m/s

响应预算

120ms

观察时刻

80ms

即时

6.00m/s

速率限制

3.60m/s

指数阻尼

4.71m/s

临界阻尼

4.39m/s

SmoothStep

4.44m/s

理论模型：速率限制、指数阻尼和临界阻尼均按照同一 T90 预算标定，SmoothStep 按完整过渡时间标定。临界阻尼假设初始变化速度为零，不是 Unity 实机测试。

这个实验告诉我们一个非常重要的事情：

不同算法中的 Time 参数不能直接进行比较。

120ms HalfLife、120ms SmoothTime、120ms FadeDuration，完全不是一回事。

假设策划希望参数在120ms内达到目标值的90%，采用指数阻尼时：

T_{90}=\\frac{\\ln10}{\\ln2}h

因此：

h\\approx36.1ms

如果误将120ms直接填写为 HalfLife，那么达到90%目标值需要约399ms。

这会严重影响实际操作手感。

我建议未来 KV Inspector 同时展示配置参数和换算后的预期响应指标。

### 第七部分：方向参数的特殊处理

### 十五、为什么不能直接对 Velocity Vector 进行普通平滑？

假设角色正在以4m/s向前移动。

当前局部速度：

v_a=(0,4)

玩家要求立即向后移动：

v_b=(0,-4)

如果直接进行向量线性插值，那么在过渡中点：

v_{mid}=(0,0)

这意味着动画 Mixer 可能经过 Idle。

对于真实需要制动再反向的角色，这可能是正确的。

但是对于一个正在进行原地动画方向混合的实验，或者已经由 Motion 系统处理了制动的角色，这可能是不必要的二次减速表现。

因此需要区分三种方案。

向量插值

反向时可以穿过零速度。

角度插值

速度模长与方向分别处理。

权重插值

直接过渡两个方向动画。

| 方案               | 主要适用场景     | 风险           |
| ---------------- | ---------- | ------------ |
| Vector Smoothing | 表示真实运动速度变化 | 可能出现额外 Idle  |
| Polar Smoothing  | 连续转向与朝向控制  | 可能经过未输入的中间方向 |
| Weight Smoothing | 动画方向直接交接   | 相反腿部姿态可能互相抵消 |

UE 官方 BlendSpace 文档同样指出，直接调整样本权重可以避免必须经过混合空间中的中间状态，并建议通常不要再同时叠加输入平滑。Epic Developer Community +1

这进一步支持我们将参数平滑和权重平滑独立设计的路线。

### 十六、A/D 反向时，哪种方法最好？

没有一种方法适合所有情况。

我的推荐是：

| 移动场景         | KV 推荐方案            |
| ------------ | ------------------ |
| 自由移动的小角度转弯   | 角度与速度分别处理          |
| 锁敌时快速左右侧移    | 权重平滑作为优先实验         |
| 真实高速制动反向     | 读取 Motion/KCC 速度反馈 |
| 静止时连续乱按      | 表现方向迟滞与保留上次有效方向    |
| 已经进入专用 Pivot | 由转向过渡策略处理新参数       |

这里有一个重要的边界条件。

当速度模长接近零时，方向本身就失去明确意义。此时应该保留最后一个有效方向，或者由 FacingPolicy 提供明确朝向。

不要对零向量直接计算方向并覆盖角色当前朝向。

对于359°和1°这样的周期角度，需要采用最短角度差，而不能直接将两个数值做普通线性插值。

对于恰好180°的情况，则必须有确定的左右选择规则。

### 第八部分：参数平滑与权重平滑的独立选型

### 十七、参数连续不代表动画连续

假设存在三个动画：

```text
Walk → Run → Sprint
```

参数从 Walk 逐渐增加到 Sprint，必然经过 Run 的参数区域。

但假如我们要实现的是两个特殊姿态之间的直接切换，就不一定希望经过中间样本。

例如方向混合中的前跑→后跑。

这时候可以直接对权重向量进行平滑。

W_{new}=(1-\\alpha)W_{current}+
\\alpha W_{target}

当 位于0—1之间，且起始与目标权重均为合法归一化权重时，新权重也保持非负且总和为1。

这种方式比独立平滑每一个权重更容易保持整体合法性。

如果不同动画采用不同的权重变化速率，则还需要重新解决归一化和目标收敛问题。

### 正式建议的处理管线

Parameter Target

Parameter Processor

可选：即时、限速、指数、弹簧

Mixer Weight Solver

Weight Processor

可选：当前权重向目标权重过渡

Synchronization & Pose Output

同步采样并输出最终骨骼姿态

本期默认不同时开启强参数平滑和强权重平滑。

只有在真实实验表明两者需要组合时，才允许显式配置，并检查整体响应预算。

### 第九部分：为什么多重平滑会损害操作手感？

### 十八、响应预算叠加

假设游戏已经在实际运动层设置加速过程，动画参数层又进行平滑，Mixer 权重层继续淡变，最后还叠加姿态过渡。

这些机制不一定同时完成，也不一定只是简单地把各自时长相加。

整个系统的响应取决于各阶段的组合。

以两个相同的一阶指数滤波器串联为例。

单个滤波器的响应：

y_1(t)=1-e^{-\\lambda t}

两个滤波器串联后的响应：

y_2(t)=1-(1+\\lambda t)e^{-\\lambda t}

假设每个滤波器单独达到90%目标值都需要120ms。

| 时间    | 单层滤波  | 双层串联  |
| ----- | ----- | ----- |
| 80ms  | 78.5% | 45.4% |
| 120ms | 90.0% | 67.0% |
| 200ms | 97.8% | 89.6% |

双层滤波达到90%的时间约为203ms。

这意味着每个模块单独测试时都可能具有合理响应速度，但组合到一起后，整体角色却明显变得迟钝。

商业级动画插件必须允许使用者清楚地知道平滑究竟发生在哪一层。

### 第十部分：参数所有权与更新时序

### 十九、不能允许所有系统任意修改同一个参数

未来 ARPG 可能同时拥有：

* Locomotion。

* Lock-on System。

* ADS。

* Hit Reaction。

* Equipment。

* Motion Matching。

* AI。

如果这些模块全部可以直接覆盖 MoveSpeed、Facing 或 ActionProgress，就容易出现最后执行的模块覆盖其他系统结果的问题。

因此参数需要区分来源与最终所有者。

| 参数              | 推荐权威来源          |
| --------------- | --------------- |
| MoveIntent      | Input / AI      |
| DesiredVelocity | Locomotion      |
| ActualVelocity  | KCC             |
| AimYaw          | 瞄准或锁敌系统         |
| ActionProgress  | ADS ActionClock |
| GaitPhase       | 当前步态时间权威        |
| MixerWeight     | KV Mixer        |
| VisualLean      | KV 表现扩展         |

KV 不应该内置这些 ARPG 专属参数名称。

它只需要提供通用的参数定义、写入和绑定能力。具体参数表由项目适配层决定。

### 本期选型：单写入者优先

每个参数默认拥有一个明确的写入者，允许多个读取者。

当确实需要多个来源共同产生结果时，由上层 Resolver 完成仲裁，再将结果传给 KV。

暂不建设复杂的参数优先级栈、通用权限框架或多来源竞价系统。

### 二十、更新时序设计

现有 `ClipPlayback` 在设置权重和设置相位时分别调用 `Evaluate(0)`。

这提示我们未来可以研究统一的参数提交与动画求值阶段。

推荐流程：

```mermaid
flowchart TD
    A[输入与业务逻辑更新] --> B[Motion 与 KCC 更新]
    B --> C[采集运动及逻辑快照]
    C --> D[参数绑定与处理]
    D --> E[Mixer 权重求解]
    E --> F[步态或动作时间采样]
    F --> G[提交权重与时间]
    G --> H[PlayableGraph 姿态求值]
    H --> I[姿态修正与诊断]
```

这个流程是针对当前以代码驱动运动、手动采样为主的 ARPG 所提出的候选调度顺序。

对于使用 Root Motion 的其他游戏，可能需要先采样动画运动，再交给控制器处理实际位移，因此不能将上述顺序强制规定为所有 KV 用户唯一合法的更新模式。

### 二十一、参数一帧只能推进一次吗？

更准确的说法是：

同一个逻辑更新时间片不能被意外重复推进。

假设一个 Float 参数同时被三个 Mixer 消费。

不能因为三个 Mixer 分别读取该参数，就执行三次 SmoothDamp。

否则同一个参数绑定的消费者越多，参数就会越快接近目标。

推荐机制：

| 操作                    | 行为               |
| --------------------- | ---------------- |
| SetTarget             | 更新目标，不推进时间       |
| Advance               | 按明确时间步长推进处理器     |
| Read                  | 读取当前结果，不修改状态     |
| Snap                  | 立即设置状态并按规则重置内部速度 |
| Preview / Evaluate(0) | 不推进参数时间          |
| Reset                 | 恢复默认值及内部状态       |

如果一个逻辑帧中包含多个真实物理子步，则可以多次推进，但这些子步必须拥有明确、不重复的时间区间。

未来运行时可以利用 TickId 或更新时间记录辅助诊断。

### 第十一部分：重新研究视频中的急停重启问题

### 二十二、现在可以提出更加精确的排查假设

假设角色正在从 Run 停止。

```text
Run 权重：65%
Idle 权重：35%
当前表现速度：2.6m/s
当前步态相位：0.73
```

玩家再次输入移动。

这时候可能出现五种不同的错误。

| 错误位置          | 可能发生的行为         |
| ------------- | --------------- |
| Parameter     | 2.6m/s 立即跳到满速   |
| Weight Solver | 直接改变 Run 权重     |
| Phase         | 步态相位突然从0.73重置为0 |
| Fade          | 原有过渡被强制完成       |
| Graph         | 旧姿态尚未退出就重建节点    |

从本轮源码可以确认，现有无 `deltaSeconds` 的 `SampleLocomotion` 重载会调用 `CompletePoseFade()`。

因此，如果某个运行时恢复流程意外使用了这个重载，就值得检查是否导致本应持续的姿态过渡提前完成。

但这需要结合实际调用点和视频对应日志验证。

### 二十三、最有价值的实验对照

不要同时修改参数、权重、相位和 IK。

应该每次只改变一个因素。

| 实验组      | 参数处理   | 权重处理       | 相位     |
| -------- | ------ | ---------- | ------ |
| A · 原始基线 | 即时     | 即时         | 保持现状   |
| B · 参数实验 | 指数阻尼   | 即时         | 与A相同   |
| C · 权重实验 | 即时     | 80/120ms过渡 | 与A相同   |
| D · 相位实验 | 即时     | 即时         | 保留或匹配  |
| E · 中断实验 | 与最佳组相同 | 从当前权重交接    | 保持     |
| F · 组合实验 | 根据结果选择 | 根据结果选择     | 根据结果选择 |

这一组实验应优先使用与原视频相同的素材。

如果没有专用 Stop 动画，那么应将它明确标记为 Idle/Run 混合起停实验，而不能宣称已经完成专用起停动画验证。

### 第十二部分：Parameter Debugger 可视化设计

### 二十四、策划应该如何定位参数问题？

未来的 KV Runtime Inspector 需要让使用者同时看到目标值和实际处理值。

KV · Parameter Debugger

设计原型

Parameter

MoveSpeed

Source

KCC.ActualVelocity

Processor

Exponential Damping

HalfLife

36ms

期望运动速度

### 6.0m/s

实际运动速度

### 4.2m/s

Mixer 目标参数

### 4.2m/s

处理后参数

### 3.6m/s

期望

实际

表现

当前消费者

LocomotionMixer

Float Binding

BodyLean

Derived Value

参数推进次数 / 当前逻辑步

1

假设数据，仅用于展示调试工具的目标信息。

除了参数曲线，还应该能够查看：

参数由谁写入、最后更新时间、绑定至哪些动画节点、使用了哪种处理器、参数是否超出合法范围，以及是否发生重复推进。

这对于后续制作复杂 Locomotion、Aim Offset 和姿态调整非常重要。

### 第十三部分：技术选型与施工优先级

### 二十五、我建议 KV 采用哪些参数处理技术？

| 技术                      | 选型      | 建设阶段 |
| ----------------------- | ------- | ---- |
| Instant                 | 采用      | P0   |
| Rate Limit              | 采用      | P0   |
| Asymmetric Rate Limit   | 采用      | P0   |
| Exponential Damping     | 优先推荐    | P0   |
| Float / Vector2 Binding | 采用      | P0   |
| Circular Angle          | 采用      | P0   |
| Weight Retargeting      | 采用      | P0   |
| Critical Damping        | 采用      | P1   |
| Finite-Time Curve       | 采用      | P1   |
| Derived Parameter       | 轻量实现    | P1   |
| Underdamped Spring      | 按需求扩展   | P2   |
| One Euro Filter         | 保留研究    | P2   |
| 通用参数节点图                 | 暂缓      | 后续   |
| 任意多层滤波组合                | 不作为默认模式 | —    |

我建议第一版 Parameter System 尽量保持轻量。

不需要为几个 Float 参数建立完整的数据流编程语言，也不需要立即开发一套类似 Blueprint 的参数节点图编辑器。

### 推荐默认策略

对于已经由业务层平滑的实际移动速度，默认直接绑定。

对于一般连续表现参数，可选择指数阻尼。

对于要求在指定时间内完成的动画权重变化，使用有限时间过渡。

对于具有惯性需求的身体倾斜，使用临界阻尼。

这四项已经能够覆盖相当大一部分实际制作需求。

### 第十四部分：策划向能力总结

### DCS-LMX02 · 动画参数与动态表现控制

| 能力编号 | 策划制作能力             | 解决的问题        |
| ---- | ------------------ | ------------ |
| DC01 | 自定义动画驱动参数          | 不受固定移动参数限制   |
| DC02 | 多个 Mixer 共享参数      | 减少重复配置       |
| DC03 | 配置独立的上升下降速率        | 起步与停止风格不一致   |
| DC04 | 配置指数平滑与响应预算        | 参数突变或反应迟钝    |
| DC05 | 配置连续方向参数           | 角度跨界及方向突变    |
| DC06 | 独立控制样本权重过渡         | 反向时错误经过 Idle |
| DC07 | 制作加速身体前倾           | 移动缺乏发力感      |
| DC08 | 制作转弯身体侧倾           | 角色运动缺乏惯性     |
| DC09 | 绑定不同数据来源           | 表现与实际运动不一致   |
| DC10 | 实时检查参数处理曲线         | 无法确定动画异常原因   |
| DC11 | 为不同角色共享参数配置        | 多角色制作成本过高    |
| DC12 | 在无需 ADS 的项目中使用参数系统 | 通用商业插件独立性    |

### 二十六、实际制作案例：奔跑转弯时的身体倾斜

假设策划希望制作角色高速奔跑时向转弯内侧倾斜的效果。

可以使用转向角速度与运动速度，估算角色转弯时的侧向加速度：

a_{lateral}\\approx v\\omega

其中 使用 rad/s。

然后通过一个可编辑的映射关系计算目标倾斜角，再由弹簧阻尼处理表现变化。

例如：

```text
实际速度 + 运动方向变化率
              ↓
       侧向加速度估计
              ↓
      Lean Mapping Curve
              ↓
       Critical Damping
              ↓
       Additive Lean Mixer
```

策划可以配置最大倾斜角、倾斜强度曲线、响应时间和低速禁用条件。

这就是通用 Parameter System 的价值。

它不仅能够平滑跑步速度，还能成为未来许多程序化动画表现能力的共同基础。

### 第十五部分：工程与策划验收标准

LMX-02 · 验收矩阵

未来专项施工验证清单

### 0/12

PARAM-AT01 · 即时参数

合法输入可立即到达目标值。

PARAM-AT02 · 时间步长

固定目标下，对照30、60、120Hz指数阻尼结果。

PARAM-AT03 · 非对称响应

分别验证上升与下降变化速率。

PARAM-AT04 · 临界阻尼

验证初始静止条件、目标改变与内部速度状态。

PARAM-AT05 · 角度边界

测试359°→1°、180°反向及零方向。

PARAM-AT06 · 实例隔离

两个共享配置的角色拥有独立运行参数。

PARAM-AT07 · 多消费者

增加参数绑定数量不会加快参数推进。

PARAM-AT08 · 重复更新

读取、零时间求值和静默采样不会重复推进处理器。

PARAM-AT09 · 权重连续

反向重定向时权重非负且总和为1。

PARAM-AT10 · 生命周期

攻击接管与恢复时使用明确的有效参数快照。

PARAM-AT11 · 响应预算

同时记录运动响应、参数T90、权重T90及姿态变化。

PARAM-AT12 · 策划制作

无需修改C#，完成速度平滑、方向控制和倾斜表现配置。

复制验收清单

数学参数测试、动画姿态测试和真实 KCC 移动测试需要分别进行，不能只依赖最终视频判断。

### 第十六部分：本轮候选技术决议

### LMX-R067—R076 · 参数基础架构

| 编号   | 候选决议                          |
| ---- | ----------------------------- |
| R067 | Parameter System 属于 KV 通用基础设施 |
| R068 | 参数定义与运行状态分离                   |
| R069 | 参数具有明确的数据类型、单位及语义             |
| R070 | 原始输入、目标参数、处理值和消费结果分离          |
| R071 | 支持直接参数调用与共享参数绑定               |
| R072 | 参数定义不强制创建独立 SO                |
| R073 | ParameterProcessor 采用可选组合方式   |
| R074 | 多角色共享配置但不共享滤波状态               |
| R075 | 参数默认采用单写入者、多读取者               |
| R076 | ARPG 专属参数由外部适配层定义             |

### LMX-R077—R086 · 动态参数算法

| 编号   | 候选决议                  |
| ---- | --------------------- |
| R077 | Instant 作为合法的基础处理策略   |
| R078 | 支持变化速率限制              |
| R079 | 支持非对称上升与下降速率          |
| R080 | 指数阻尼作为第一版通用平滑算法       |
| R081 | 指数阻尼采用明确的 HalfLife 语义 |
| R082 | 编辑器展示配置参数与响应时间的对应关系   |
| R083 | 临界阻尼用于具有速度状态的表现控制     |
| R084 | 有限时间过渡与渐近滤波明确区分       |
| R085 | 自适应滤波作为后续高级研究方向       |
| R086 | 不对动作逻辑时间与离散状态执行普通平滑   |

### LMX-R087—R096 · 方向、时序与工程验收

| 编号   | 候选决议                             |
| ---- | -------------------------------- |
| R087 | 向量、极坐标和权重平滑分别提供                  |
| R088 | 周期角度采用明确的环形计算                    |
| R089 | 零速度时保留有效方向或使用外部朝向                |
| R090 | 参数平滑与样本权重平滑独立                    |
| R091 | 默认避免多层强平滑无条件叠加                   |
| R092 | SetTarget、Advance、Read、Snap 语义分离 |
| R093 | 多个消费者不得重复推进同一参数                  |
| R094 | 研究统一权重、采样时间提交与求值机制               |
| R095 | 提供参数来源、处理状态及响应曲线诊断               |
| R096 | 以真实运动反馈和策划响应预算进行最终验收             |

此前累计

### 66

本轮新增

### 30

累计候选决议

### 96

### 第十七部分：后续系统研究进度

KV-LMX 专项研究

### 3 / 12

### 25%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · Time / Gait Synchronization

LMX-04 · Transition Library

LMX-05 · 过渡中断与生命周期

LMX-06 · Start、Stop、Restart

LMX-07 · Quick Turn、Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器、性能与验收

### 下一轮：LMX-03 · 时间同步与步态语义同步

下一章将进一步研究 KV 潜在的核心差异化技术。

| 研究主题                        | 要解决的问题                  |
| --------------------------- | ----------------------- |
| Normalized Time Sync        | 不同长度动画的周期协调             |
| Semantic Phase Sync         | 左右脚触地语义对齐               |
| Marker Sync                 | 多种关键姿态的时间对应             |
| Piecewise Phase Mapping     | 不同支撑阶段的非线性映射            |
| Shared Phase Clock          | 多 Mixer 共享步态时间          |
| Cadence Solver              | 混合后的步频如何计算              |
| Phase Entry                 | 从 Idle、Stop、Attack 恢复移动 |
| Phase Discontinuity         | 避免重新起步时腿部突然跳变           |
| Independent Idle Clock      | 停止移动后待机继续播放             |
| Contact-aware Blending      | 混合中的支撑脚状态               |
| Sync Group                  | 不同动画节点之间的同步组织           |
| Cross-Mixer Synchronization | 自由移动与锁敌移动之间的衔接          |

本章参考了 Unity、UE、Animancer 的公开文档、时间阻尼技术文章以及 CHI 2012 的自适应滤波研究，并重新核查了 KV 的相关历史源码。没有使用 Animancer 专有源码作为实现模板，也没有执行新的 Unity 测试。本文数学实验、参数默认值和架构接口均为候选设计；视频中的实际硬切根因仍未证实，原有 ACD Foundation 施工授权保持不变。

本轮最重要的结论：参数平滑的目的不是让角色变慢，而是消除不必要的表现突变。一个优秀的动画系统，应当保留玩家真实意图的响应速度，同时让动画以合理、连续且可解释的方式表达这个意图。

思考了 53s

### LMX-03 · 时间同步与步态语义同步

Time Synchronization · Semantic Phase · Cadence · Sync Group

本章将进一步研究 KV 的一项核心差异化能力：如何让多段动画不只是按照权重混合，而且在时间、步态、支撑脚和运动节奏上相互协调。

LMX-01 解决了每段动画应该贡献多少权重，LMX-02 解决了怎样稳定地驱动这些权重。

但仍然存在一个关键问题：

参与混合的每段动画，此刻究竟应该播放到哪个位置？

KV-LMX 专项研究进度 · 本轮目标

### 4 / 12

### 33.3%

LMX-00 · 动画架构

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

继承 LMX-R001—R096。本轮新增决议从 R097 开始，ACD Foundation 施工范围保持不变。

### 一、本轮要解决的实际问题

| 实际表现问题                | 对应研究技术                               |
| --------------------- | ------------------------------------ |
| Walk 与 Run 混合时左右腿互相干扰 | Semantic Phase Sync                  |
| 不同长度动画逐渐失去同步          | Normalized Time Sync                 |
| 跑步切换冲刺时突然迈错脚          | Cross-Mixer Synchronization          |
| 角色停止后待机呼吸也停止          | Independent Clock                    |
| 急停后再次起步出现硬切           | Phase Entry                          |
| 角色修改移速后步频不合理          | Cadence Solver                       |
| 动画切换时重复播放脚步音效         | Sync Group Event Arbitration         |
| 转向时腿部相位突然重新开始         | Phase Preservation                   |
| 左右脚触地一致但仍然脚滑          | Contact-aware Blending               |
| 攻击结束后突然恢复旧跑步姿态        | Phase Recovery                       |
| 非人形角色无法使用双足同步         | Generalized Semantic Synchronization |

ACD-06 已经研究了如何定义与提取素材的步态数据。本章重点是这些数据在 KV Runtime 中怎样发挥作用。

### 二、公开技术研究与业界依据

本轮继续采用多来源独立研究方式。

| 研究资料                                             | 对 KV 的技术价值                  |
| ------------------------------------------------ | --------------------------- |
| Unity Animation Blend Trees                      | 动画归一化时间与左右脚落点对齐             |
| UE Animation Sync Groups                         | Leader/Follower、同步标记、起停动画协调 |
| Animancer Synchronization                        | 普通归一化时间同步与基础播放速率分离          |
| Johansen · Locomotion System，2009                | 步态周期分析、足部接触、不同移动样本的协调       |
| Holden 等 · Phase-Functioned Neural Networks，2017 | 周期相位作为高级角色运动生成的输入条件         |

Unity 官方文档强调，走跑动画应当尽可能在相同的归一化时间对应相同的左右脚接触时刻。UE 则进一步提供基于共同语义标记的同步机制。Manual: Animation Blend Trees +1

Animancer 的公开文档区分了普通时间同步与足部相位同步，并说明前者通过调整内部 Playable 的有效速度实现。kybernetik.com.au

Johansen 的研究覆盖了速度、方向以及足部落地、离地时间的自动分析。Holden 等人的 PFNN 则将相位引入神经网络角色运动控制。runevision +1

这些研究说明，相位不是某个商业动画插件独有的设计，而是角色动画领域一项非常基础且重要的技术概念。

### 第二部分：现有 KV 的真实能力审查

### 三、KV 已经实现了什么？

本轮重新读取了实际工程快照中的三个文件：

[GaitCycle.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/GaitCycle.cs?utm_source=chatgpt.com)、[CharacterGaitSamples 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/CharacterGaitSamples/README.md?utm_source=chatgpt.com)、[GaitCost 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/GaitCost/README.md?utm_source=chatgpt.com)。

现有 KV 并不是只有普通的 NormalizedTime 同步，而是已经具有初步的语义步态相位映射。

`GaitCycle` 目前实现了三个核心查询：

```csharp
double ToClipTime(double phase);

bool IsLeftSupporting(double phase);

bool IsRightSupporting(double phase);
```

其中逻辑相位0对应左脚落地，0.5对应右脚落地。

| 能力             | 现有实现               |
| -------------- | ------------------ |
| 左右脚落点标定        | 已有                 |
| 左右脚离地点标定       | 已有                 |
| 跨循环接触区间        | 已有                 |
| 逻辑相位到素材时间映射    | 已有                 |
| 支撑脚状态查询        | 已有                 |
| 根据外部相位采样多个动画   | 已有                 |
| 根据实际速度自动计算步频   | 尚未在该模块实现           |
| 多 Mixer 同步组    | 尚未建立正式契约           |
| 任意语义 Marker 同步 | 尚未在该模块实现           |
| 根据当前姿态自动寻找起步相位 | 尚未验证               |
| 完整 Foot Lock   | 不属于现有 GaitCycle 能力 |

因此，本章不应要求 Codex 废弃 GaitCycle，再开发一个普通时间同步系统替代它。

正确方向是保留 GaitCycle，将其逐步扩展为 KV 通用同步机制中的一种专门策略。

### 四、真实起步实验给出的重要启示

KV MOVE-21—25 已经进行了三种起步相位的对照实验。

使用相同素材，分别从逻辑相位0、0.5和0.25进入移动状态。

### 不同起步相位的腿部姿态变化峰值

历史 KV 实测 · 30Hz · 六处腿脚关节最大单帧局部旋转差

实验中，中间相位配合8帧过渡获得了较低的腿部旋转峰值。

但8帧过渡需要约267ms才能达到完整移动权重，而且该实验是原地动画采样，没有测量真实世界空间脚滑或玩家移动响应。

这揭示了两个非常值得研究的问题：

第一，起步入口相位本身会显著影响过渡质量。

第二，通过无限延长混合时间改善姿态指标，并不一定能够获得更好的游戏手感。

这也是本轮需要研究 Phase Entry 和 Cadence Solver，而不仅仅继续调整 CrossFade 的原因。

### 五、补充一篇非常重要的学术论文

Flexible Automatic Motion Blending with Registration Curves（2003）

作者：Lucas Kovar、Michael Gleicher。

[威斯康星大学原始研究页面](https://graphics.cs.wisc.edu/Papers/2003/KG03/?utm_source=chatgpt.com) · [研究原理与演示](https://research.cs.wisc.edu/graphics/Gallery/kovar.vol/RegistrationCurves/?utm_source=chatgpt.com)

这项研究指出，正确的动画混合不仅涉及时间对应关系，还涉及局部坐标对齐与运动约束。Registration Curves 可以建立不同动画之间的对应帧关系，并记录相应的空间对齐信息。graphics.cs.wisc.edu +1

它对 KV 的启发是：

| 对齐维度    | 对应 KV 的技术                 |
| ------- | ------------------------- |
| 时间对应关系  | Semantic Phase Mapping    |
| 局部坐标对应  | Root Trajectory Alignment |
| 接触与运动约束 | Contact-aware Blending    |
| 对应姿态查找  | Pose Matching             |

这也说明，单独实现步态时间同步并不能解决所有混合问题。空间运动和接触约束同样需要研究。

另外，Animancer 的公开同步文档还引用了《DOOM》的 GDC 技术演讲，作为 Foot Phase Synchronization 的参考。

[Bringing Hell to Life: AI and Full Body Animation in DOOM · GDC 2017](https://www.gdcvault.com/play/1024186/Bringing-Hell-to-Life-AI?utm_source=chatgpt.com)。Mixer Synchronization +1

建议将其加入后续非人形角色、怪物步态以及不规则运动周期的研究资料库。本轮核实了演讲出处，但未完整逐帧分析其视频内容。

### 第三部分：动画同步的五个技术层次

### 六、普通时间同步与语义同步有什么区别？

Level 0 · Independent Playback

每段动画使用独立时间，不保证周期一致。

Level 1 · Normalized Time Sync

统一归一化进度，但不保证实际足部姿态相同。

Level 2 · Semantic Marker Sync

不同素材时间对应相同语义事件，例如左脚落地。

Level 3 · Contact Phase Sync

进一步考虑完整接触区间、离地及腾空阶段。

Level 4 · Spatial Constraint Synchronization

在时间与接触语义协调的基础上，结合运动轨迹、Foot Lock、IK 等空间约束进一步改善姿态。

我建议 KV 明确支持不同同步层级，而不是将所有动画都强制纳入最高级同步策略。

例如水面漂浮动画不需要双足同步，双足奔跑也不应该使用与四足生物完全相同的语义模型。

### 第四部分：现有 GaitCycle 的数学模型

### 七、逻辑步态相位与素材时间

当前 KV 的 GaitCycle 使用两个主要同步锚点：

\\phi=0 \\Rightarrow LeftStrike\\phi=0.5 \\Rightarrow RightStrike\\phi=1 \\Rightarrow NextLeftStrike

完整循环使用逻辑相位 ，而不是直接使用某个 Clip 的归一化时间。

现有 RobotExpressive 素材实验中，Walking 与 Running 的左右脚接触帧并不相同。

| 标记   | Walking | Running |
| ---- | ------- | ------- |
| 左脚触地 | 第1帧     | 第8帧     |
| 右脚触地 | 第12帧    | 第20帧    |
| 左脚离地 | 第12帧    | 第10帧    |
| 右脚离地 | 第20帧    | 第21帧    |

这些是根据足骨低位及离地趋势得到的初始估计，不是经过地面接触传感或完整人工审核的真实接触标签。

按照历史报告采用的归一化方式：

u=\\frac{frame-1}{23}

我们可以复现当前 GaitCycle 的逻辑映射。

### 现有 GaitCycle · 真实历史标记映射

共享逻辑步态相位

### 0.25

Walking

23.91%

左脚支撑

右脚非支撑

Running

56.52%

左脚非支撑

右脚非支撑

使用已读取的 GaitCycle 算法及历史素材标记进行数学复现，不是重新运行 Unity 得到的骨骼姿态。

这已经能够证明当前 KV 的步态同步与普通 NormalizedTime 同步具有实质区别。

即使 Walking 与 Running 的素材时间相差很大，也可以将它们采样至同一个逻辑落脚时刻。

### 八、当前两锚点映射有哪些不足？

现有 GaitCycle 对齐了左右脚落地，但没有进一步强制对齐每一次离地事件。

这意味着在相同的逻辑相位下：

* Walking 可能仍然保持左脚支撑。

* Running 可能已经进入腾空阶段。

这并不是现有算法出错，而是因为行走与奔跑具有不同的运动结构。

### 典型行走与奔跑的接触结构

典型运动结构示意：行走通常存在双脚支撑阶段，奔跑通常存在腾空阶段。此图不是前述 RobotExpressive 的测量数据。

如果我们强制要求 Walk 与 Run 的所有左右脚触地、离地事件完全对齐，就可能产生相互矛盾的时间顺序。

例如行走的右脚落地可能早于左脚离地，而奔跑则相反。

因此我的技术选型是：

不能简单地认为语义锚点越多，动画同步质量就一定越高。

必须首先判断不同动画是否具有兼容的运动拓扑和事件顺序。

### 第五部分：高级 Semantic Phase Mapping

### 九、从双锚点扩展到通用多锚点映射

假设两段动作具有相同顺序的四个语义锚点，我们可以建立如下映射。

| 语义锚点            | 逻辑相位 | Clip A | Clip B |
| --------------- | ---- | ------ | ------ |
| LeftContact     | 0.00 | 0.00   | 0.10   |
| LeftRelease     | 0.30 | 0.40   | 0.25   |
| RightContact    | 0.50 | 0.55   | 0.60   |
| RightRelease    | 0.80 | 0.85   | 0.90   |
| NextLeftContact | 1.00 | 1.00   | 1.10   |

将每个逻辑区间映射到对应的素材区间。

t=\\frac{\\phi-\\phi_k}{\\phi_{k+1}-\\phi_k}u=u_k+t(u_{k+1}-u_k)

其中素材时间先在展开的循环域中计算，再进行循环取模。

### Piecewise Semantic Phase Mapping

逻辑相位

0.35

Clip A 素材进度

### 43.8%

Clip B 素材进度（展开）

### 33.8%

假设性四锚点素材。相同语义对应不同素材进度；超过100%的位置在循环采样时取模。

### 9.1 多锚点映射的限制

分段线性映射可以保证时间位置连续，但在不同分段之间，动画采样速度可能突然改变。

对于第 个区间：

\\frac{du}{d\\phi}=
\\frac{u_{k+1}-u_k}{\\phi_{k+1}-\\phi_k}

如果相邻区间的斜率差异很大，即使时间位置不跳变，腿部运动速度仍然可能出现明显变化。

因此后续可以研究单调 Hermite 插值等保形平滑方案。

但是第一阶段建议保留简单、可验证的分段线性模型，并对极端时间拉伸发出警告。

### 十、同步模式的最终推荐

| 模式                   | 使用条件            |
| -------------------- | --------------- |
| NormalizedTime       | 动画本身已具有对应姿态     |
| TwoStrikePhase       | 普通双足走跑，允许接触时长不同 |
| MultiMarkerPhase     | 语义事件数量与顺序兼容     |
| LocalSegmentSync     | 特定片段或过渡阶段之间同步   |
| Independent          | 不具备有效同步关系       |
| AdvancedRegistration | 后续研究姿态、时间与空间对应  |

现有 GaitCycle 对应 TwoStrikePhase。

我建议继承该算法，而不是急于用复杂的通用多锚点系统替换它。

### 第六部分：Shared Phase Clock

### 十一、谁应该推进步态相位？

我们此前已经确定，同一个 ADS 动作只允许存在一个 ActionClock。

步态系统同样需要类似原则。

同一个同步组只能存在一个逻辑步态时间权威。

假设一个角色同时拥有 Walk、Run、Sprint、Forward、Backward 等动画。如果每个动画都独立计算自己的逻辑相位，那么权重变化与播放速率变化都会逐渐造成不同步。

应该采用以下运行方式。

Shared Phase Clock

### Φ = 12.35

已完成12个周期，当前相位0.35

Walk

### 0.33

素材进度

Run

### 0.57

素材进度

Sprint

### 0.42

素材进度

示意数据：各子动画具有不同采样时间，但共享一个逻辑步态时钟。

建议时钟内部保存展开相位 ，而不是只保存0—1的循环小数。

\\Phi_{new}=\\Phi_{old}+f\\Delta tcycle=\\lfloor\\Phi\\rfloor\\phi=\\Phi-\\lfloor\\Phi\\rfloor

这样做有一个很重要的好处：

系统可以明确知道当前处于第几个周期，后续脚步事件可以进行跨周期识别和去重。

实际工程中，建议使用双精度或周期序号加局部相位的表示，并处理长时间运行及溢出边界。

### 第七部分：Cadence Solver 步频求解

### 十二、步态时钟应该以什么速度推进？

仅仅拥有共享时钟还不够。

例如角色从2m/s走路加速至4m/s奔跑时，逻辑步态时钟应该逐渐改变推进频率。

这里至少存在四种技术方案。

| 方案                      | 步态频率来源     |
| ----------------------- | ---------- |
| Fixed Cadence           | 策划直接配置     |
| Leader Cadence          | 当前主动画的周期频率 |
| Weighted Cadence        | 多动画的加权周期频率 |
| Distance-driven Cadence | 实际运动距离与步幅  |

首先统一术语。

一个完整双足步态周期通常包含两次交替迈步。因此周期频率1Hz，在规则双足周期中对应每分钟约120步，而不是60步。

KV Inspector 应明确区分 Cycle Frequency 和 Step Cadence，避免步频单位出现两倍误差。

### 十三、方案 A：加权动画频率

假设 Walk 周期为1.2秒，Run 周期为0.8秒。

f=\\sum_i\\hat w_i\\frac{r_i}{T_i}

其中 为参与同步的有效动画归一化权重， 为各自基础播放倍率。

例如各50%权重、倍率均为1：

f=\\frac{0.5}{1.2}+\\frac{0.5}{0.8}
=1.0417Hz

这是比较适合通用时间同步的方案。

但是对移动动画而言，它没有直接考虑 KCC 的实际运动速度。

### 十四、方案 B：加权步幅与实际速度

如果各动画都拥有可信的原生步幅，可以先计算混合步幅：

L_{blend}=\\sum_i\\hat w_i L_i

再根据实际速度计算周期频率：

f=\\frac{v_{actual}}{L_{blend}}

假设：

| 素材   | 周期长度 | 每周期位移 | 原生速度 |
| ---- | ---- | ----- | ---- |
| Walk | 1.2s | 2.4m  | 2m/s |
| Run  | 0.8s | 3.2m  | 4m/s |

两者各占50%时，估计混合步幅为2.8米。如果实际速度为3m/s，则周期频率约为1.071Hz。

但这个模型只是把原生步幅进行线性加权。真实骨骼混合后的脚部轨迹未必满足线性关系，所以仍需要用实际脚滑指标验证。

### 十五、步频选型交互实验

### KV Cadence Solver · 步频实验台

动画频率驱动实际速度驱动

实际移动速度

3.0m/s

Run 权重

50

%

Walk 50%

Run 50%

估计混合步幅

### 2.80m

周期频率

### 1.071Hz

完整周期时长

### 0.933s

双足步数估计

### 129 步/分钟

Walk 等效周期倍率

1.29×

Run 等效周期倍率

0.86×

估计动画运动速度

3.00m/s

所有步幅及周期均为假设值。等效倍率指完整周期平均倍率，不包含多锚点映射造成的局部速率变化。

### 我的技术选型

普通循环动画使用固定或加权频率。

Locomotion 可以进一步使用实际距离或速度驱动的 Cadence Solver，但必须存在倍率上限、有效速度区间和低速停止策略。

例如角色撞墙后实际速度降为零，不应该继续以最大步频原地奔跑；但也不能强制将整个身体冻结在撞墙时的任意跑步姿态。

这需要 Stop、Idle 或其他回退表现接管。

### 第八部分：Idle 不应该与 Gait 共用同一个时钟

### 十六、为什么之前的视频中待机呼吸会停止？

KV 历史 MotionIntegration 实验已经明确记录，停止后步态相位冻结，待机呼吸也随之停止。

这说明一个重要问题：为了实现步态同步，不能让所有参与 Mixer 的动画都使用同一个周期时钟。

正确的设计应当是：

概念时间线：步态时钟可以在稳定停止时冻结，而待机时钟继续推进。步态相位此处以展开形式表示。

| 动画         | 推荐时钟                    |
| ---------- | ----------------------- |
| Idle       | Independent Local Clock |
| Walk / Run | Shared Gait Clock       |
| Sprint     | Shared Gait Clock       |
| 上半身攻击      | ActionClock 或独立动作时钟     |
| 呼吸与装饰动作    | 独立表现时间                  |
| Aim Offset | 参数采样，不一定需要推进时间          |

商业级 Mixer 必须允许每一个子动画选择是否加入同步组。

不是所有 Clip 都必须同步。

### 第九部分：Sync Group 通用同步组织

### 十七、为什么需要 Sync Group，而不是每个 Mixer 一个时钟？

假设角色拥有两套移动 Mixer。

```text
Free Locomotion Mixer
├── Walk
├── Run
└── Sprint

Lock-on Locomotion Mixer
├── Forward
├── Backward
├── Left
└── Right
```

如果每个 Mixer 都拥有完全独立的步态时间，玩家按下锁敌键时，就可能发生以下情况：

自由移动处于左脚支撑，而锁敌 Mixer 正处于右脚支撑。

即使两套 Mixer 都已经实现了内部同步，它们之间仍然可能发生姿态冲突。

因此需要更高一级的 Sync Group。

Sync Group: Humanoid.MainGait

共享逻辑相位、周期编号与语义协议

Free Mixer

Idle：独立Walk：同步Run：同步Sprint：同步

Lock-on Mixer

Idle：独立Forward：同步Backward：同步Strafe：同步

不同 Mixer 可以共享相位，但前提是它们具有兼容的语义协议。

UE 的 Sync Group 已经提供了按组组织动画、选择 Leader/Follower 和 Marker-based Sync 的公开技术方案。其文档也指出，当主动画变化时，播放速率可能发生突变。Epic Developer Community

这是 KV 非常值得参考的工业级设计。

### 十八、Leader 驱动还是统一时钟驱动？

存在两条主要路线。

| 技术路线            | 优点                       | 缺点                 |
| --------------- | ------------------------ | ------------------ |
| Leader/Follower | 优先保持主动画原本的运动节奏           | Leader 变化时可能发生速率突变 |
| Shared Clock    | 多动画拥有稳定共同相位，容易跨 Mixer 复用 | 需要额外的频率求解机制        |

对于我们的系统，我更推荐：

普通走跑循环优先 Shared Clock。

对于 Start、Stop、Pivot 等非循环演出，可以由明确的过渡动画暂时提供时间参考，再将出口相位交接给循环同步组。

但不应让多个 Leader 同时争夺同一个时钟。

### 同步角色建议

| Sync Role       | 职责               |
| --------------- | ---------------- |
| Independent     | 不参与同步            |
| Follower        | 读取同步相位           |
| LeaderCandidate | 可以成为时间参考         |
| ExplicitLeader  | 当前由明确指定的动画提供时间参考 |
| ExternalClock   | 整个同步组由外部时间权威驱动   |

这些角色是候选设计，并不要求初版全部实现。

第一版只需要 Shared Clock、Follower 和 Independent，就能覆盖大量常规 Locomotion 场景。

### 第十部分：Phase Entry 与重新起步

### 十九、完全停止后，应该从哪个相位重新开始 Run？

这是本章与之前视频问题关系最直接的部分。

假设角色停止前的逻辑相位为0.73。

经过一秒 Idle 后重新启动，我们是否应该直接恢复0.73？

不一定。

因为在这段时间内，身体重心和足部姿态可能已经恢复至另一种状态。

我们至少有四种起步入口策略。

| 策略               | 工作原理           | 适用场景       |
| ---------------- | -------------- | ---------- |
| Reset Phase      | 固定从指定相位开始      | 简单角色或可预测演出 |
| Preserve Phase   | 保留停止前的相位       | 短暂中断且姿态仍相容 |
| Contact Entry    | 根据支撑状态选择入口     | 步态语义较完整    |
| Pose Match Entry | 根据当前骨骼姿态查找最佳入口 | 高级连续动画     |

建议不要给整个系统写死一种默认行为。

### 二十、建立有限候选入口选择器

即使没有 Motion Matching，我们也可以先在少量候选相位中进行选择。

例如：

\\phi\\in\\{0,0.25,0.5,0.75\\}

为每个入口预先分析关键骨骼位置、旋转和足部接触状态。

然后计算：

C(\\phi)=
w_p E_{pose}+
w_f E_{foot}+
w_v E_{velocity}+
w_r E_{restart}

选择代价较低且符合使用条件的入口。

### 有限相位入口选择器

假设当前角色以左脚支撑，准备重新起步。

Phase 0.00

左脚落地

0.22

Phase 0.25

左脚支撑中段

0.11

Phase 0.50

右脚落地

0.65

Phase 0.75

右脚支撑中段

0.48

选择结果：Phase 0.25

示例评分，非实际测量。代价最低不代表必然需要选择该入口，还应考虑合法性、运动趋势和后续姿态。

与完整 Motion Matching 相比，这个算法只搜索少量经过标定的合法入口。

它具有较低的资源需求和更容易调试的行为，可以成为正式 Motion Matching 之前的一项独立高级能力。

未来 LMX-09 将专门研究姿态距离如何计算。

### 二十一、不同中断场景的时钟策略

| 场景           | 推荐行为           |
| ------------ | -------------- |
| Idle 已稳定     | 重新选择合法起步入口     |
| Stop 尚未完成    | 优先根据当前姿态重新规划   |
| 极短移动中断       | 可保留相位          |
| Walk→Run     | 同步组内继续相位       |
| Run→Sprint   | 保持相位，改变周期频率    |
| Free→Lock-on | 兼容时共享原相位       |
| 全身攻击结束       | 根据当前姿态和运动状态恢复  |
| 上半身攻击结束      | 若下半身一直移动，继续原步态 |
| Pivot 结束     | 使用专门的出口相位交接    |

这里最重要的是区分表现状态中断和逻辑时钟销毁。

停止播放某个 Mixer，不一定意味着应该删除它所属的步态相位；反过来，保留时钟也不意味着可以无条件恢复旧姿态。

### 第十一部分：脚步事件与同步组仲裁

### 二十二、为什么会重复播放脚步音效？

假设 Walking 和 Running 各有50%权重，并且两者的左脚落地时间已经通过相位映射对齐。

如果两个动画都独立触发脚步事件，就可能在同一个逻辑落脚点播放两次音效。

UE 同步组具有 Leader/Follower 的事件控制机制，默认情况下由 Leader 触发相应的通知，Follower 可通过配置参与。Epic Developer Community

KV 可以采用自己的结构化语义事件方案。

建议同步落脚候选具有以下身份信息：

```text
SyncGroupInstanceId
CycleIndex
ContactChannel
SemanticOccurrence
```

例如：

```text
HumanoidGait_01
Cycle 125
Foot.Left
Contact 0
```

这样同一个同步组中的多个 Clip，可以对应到同一次逻辑落脚事件。

但需要注意：

动画语义落脚不一定意味着真实足部已经接触地面。

例如角色被击飞后，某个旧动画仍然参与淡出，虽然其素材中经过了落脚标记，也不应该无条件播放脚步音效。

因此建议分成三个层次。

| 层次                     | 职责               |
| ---------------------- | ---------------- |
| Semantic Contact Event | 动画中发生了接触语义       |
| Contact Arbitration    | 多个动画的接触候选统一仲裁    |
| Footstep Presenter     | 根据真实接地、位置和材质产生反馈 |

KV 可以提供前两层的通用能力，具体音效、地表材质和 Gameplay 行为由使用者决定。

### 第十二部分：非人形与不规则步态研究

### 二十三、商业级 KV 不能只服务于双足人形角色

考虑未来 ARPG 中可能出现：

| 角色类型 | 动画同步需求     |
| ---- | ---------- |
| 人类战士 | 双足交替步态     |
| 跛脚敌人 | 不对称支撑与摆动时间 |
| 狼、马  | 四足步态       |
| 蜘蛛   | 多足接触周期     |
| 飞龙   | 翅膀振动周期     |
| 机械怪物 | 特定部件运动周期   |
| 漂浮生物 | 独立呼吸及浮动周期  |

因此，我不建议让 KV 所有的同步数据类型都直接继承一个写死 LeftFoot 和 RightFoot 的基类。

长期可以区分：

```text
Semantic Synchronization
├── Normalized Cycle
├── Biped Gait
├── Multi-contact Cycle
├── Custom Marker Sequence
└── Non-cyclic Transition
```

现有 GaitCycle 仍然作为双足专用实现保留。

后续通用同步协议可以使用语义通道：

```text
Foot.FrontLeft.Contact
Foot.FrontRight.Contact
Foot.RearLeft.Contact
Foot.RearRight.Contact

Wing.Left.Upstroke
Wing.Left.Downstroke
```

但是支持通用语义通道，不等于已经支持完整四足或多足步态算法。

对于不同拓扑的步态，例如马的慢走与疾驰，单一标量相位也可能不足以描述所有关节之间的关系。这些能力需要独立专项研究，不能现在就承诺全面支持。

### 第十三部分：KV Runtime 架构候选

### 二十四、同步系统应该如何接入现有 Mixer？

```mermaid
flowchart TD
    A[外部动画参数] --> B[Mixer Weight Solver]
    B --> C[有效样本权重]
    C --> D[Sync Group Resolver]
    E[外部速度与位移反馈] --> F[Cadence Solver]
    F --> G[Shared Phase Clock]
    D --> G
    G --> H[各样本 Phase Mapping]
    H --> I[采样时间]
    C --> J[KV Playable Runtime]
    I --> J
    J --> K[最终姿态]
    G --> L[语义事件仲裁]
```

其中需要明确三个核心计算过程。

| 模块             | 输入           | 输出        |
| -------------- | ------------ | --------- |
| Weight Solver  | 速度、方向、其他参数   | 动画权重      |
| Cadence Solver | 有效权重、周期、运动反馈 | 逻辑周期频率    |
| Phase Mapping  | 逻辑相位、素材语义锚点  | Clip 采样时间 |

它们不能相互覆盖对方的运行结果。

### 候选数据结构

```csharp
public struct PhaseSnapshot
{
    public long CycleIndex;
    public double Phase;
    public double Frequency;
}
```

```csharp
public interface IPhaseMapping
{
    double Evaluate(double phase);
}
```

实际 PhaseMapping 应明确返回单位和合法范围，例如素材归一化进度，并根据循环或非循环模式制定边界契约。

对于 KV 第一版，甚至可以先提供 `GaitCycleAdapter`，让现有算法在同步组机制中工作，而不必立即实现全部多锚点映射。

### 二十五、同步时钟的更新规则

推荐在一个有效动画更新时间片中：

* 更新并读取一致的参数快照。

* 计算 Mixer 权重。

* 确定参与同步的动画集合。

* 求解共同周期频率。

* 推进同步组时钟一次。

* 为每个动画计算采样时间。

* 提交权重、时间和姿态求值。

* 根据独立语义跨越记录进行表现事件处理。

读取相位、预览姿态和 `Evaluate(0)` 不应该意外推进同步组时钟。

这与 LMX-02 参数系统的设计原则一致。

### 第十四部分：策划工具设计

### 二十六、Sync Group Editor 应该让策划看到什么？

KV · Synchronization Editor

设计原型

Group

Humanoid.MainGait

Mode

Two Strike Phase

Clock

Shared Cadence

左脚支撑

右脚支撑

| Sample | Sync Mode   | Weight |
| ------ | ----------- | ------ |
| Idle   | Independent | 0%     |
| Walk   | Gait        | 35%    |
| Run    | Gait        | 65%    |
| Sprint | Gait        | 0%     |

假设性编辑器数据，尚未连接真实 Unity 工程。

这个编辑器至少应该提供六种实际制作功能：相位拖动预览、足部接触轨道对照、同步锚点编辑、周期频率调节、起步入口比较，以及时间拉伸异常诊断。

同时应提供一键切换同步策略的对照预览，让策划判断不使用同步、普通时间同步与语义步态同步之间的真实差异。

### 第十五部分：技术路线选择

### 二十七、哪些能力值得优先开发？

| 能力                             | 建议选型 | 阶段     |
| ------------------------------ | ---- | ------ |
| Independent Clock              | 采用   | P0     |
| Normalized Time Sync           | 采用   | P0     |
| 现有 TwoStrike GaitCycle         | 继承   | P0     |
| Shared Phase Clock             | 采用   | P0     |
| Sync Group 基础组织                | 采用   | P0     |
| Weighted Cadence               | 采用   | P0     |
| Cross-Mixer Phase Preservation | 采用   | P1     |
| 多锚点语义映射                        | 采用   | P1     |
| 有限相位入口选择                       | 采用   | P1     |
| 真实速度驱动步频                       | 专项验证 | P1     |
| Leader/Follower 动态交接           | 后续完善 | P2     |
| 自动 Registration Curves         | 学术研究 | P2     |
| 多足步态与通用运动相位                    | 后续专项 | P2     |
| Foot Lock / Stride Warping     | 独立章节 | LMX-10 |

我不建议现阶段立即开发完全通用的同步图编辑器。

先用真实走跑素材证明共享相位、独立待机、步频控制和跨 Mixer 同步能够稳定运行，再扩展到其他复杂角色。

### 第十六部分：策划向能力总结

### DCS-LMX03 · 动画同步与步态控制

| 编号   | 策划制作能力             | 解决的实际问题       |
| ---- | ------------------ | ------------- |
| DC01 | 同步不同长度的循环动画        | 不同动画逐渐错位      |
| DC02 | 标定左右脚逻辑落点          | 走跑混合迈错脚       |
| DC03 | 配置不同同步层级           | 不同素材被强制采用同一算法 |
| DC04 | 配置独立待机动画           | 停止后呼吸冻结       |
| DC05 | 编辑步频和步幅适配策略        | 移速改变后步态不自然    |
| DC06 | 在不同移动 Mixer 之间共享相位 | 锁敌切换时腿部跳变     |
| DC07 | 配置重新起步入口           | 急停重启出现硬切      |
| DC08 | 配置同步组成员及时间来源       | 多动画各自推进导致失步   |
| DC09 | 统一脚步事件候选           | 多动画混合时重复反馈    |
| DC10 | 检查素材同步兼容性          | 错误接触顺序导致姿态异常  |
| DC11 | 预览不同相位的混合结果        | 缺少有效品质调试工具    |
| DC12 | 为不规则角色预留自定义同步语义    | 双足规则限制其他角色    |

### 二十八、实际制作案例

假设策划希望制作三种移动风格完全不同的角色。

| 配置   | 轻型刺客    | 重甲骑士      | 跛脚怪物      |
| ---- | ------- | --------- | --------- |
| 同步策略 | 双落点同步   | 双落点或兼容多锚点 | 不对称多锚点候选  |
| 步频   | 偏快      | 偏慢        | 根据素材不对称节奏 |
| Idle | 独立呼吸    | 独立负重呼吸    | 独立异常姿态    |
| 起步入口 | 响应优先    | 支撑姿态优先    | 特定入口      |
| 停止恢复 | 短时可保留相位 | 倾向完整收势    | 依据实际姿态    |

这些角色不需要三套不同的 KV 播放器。

它们共享同步基础设施，但使用不同的动画素材、时间策略和表现配置。

### 第十七部分：工程与策划验收标准

LMX-03 · 验收清单

未来工程验证项目

### 0/14

SYNC-AT01 · 普通时间同步

不同长度循环动画保持规定的归一化时间关系。

SYNC-AT02 · 双落点映射

左脚和右脚落点正确映射至逻辑相位0与0.5。

SYNC-AT03 · 循环边界

覆盖跨零点的接触区间与完整周期。

SYNC-AT04 · 多锚点校验

拒绝无法保持语义顺序的错误映射。

SYNC-AT05 · 独立待机

移动相位冻结时Idle继续正常推进。

SYNC-AT06 · 步频控制

检查固定、加权及距离驱动频率的合法性。

SYNC-AT07 · 单时钟权威

多个消费者不会重复推进同一相位。

SYNC-AT08 · 跨Mixer切换

自由移动与锁敌移动切换时维持兼容相位。

SYNC-AT09 · 急停重启

比较固定相位、保留相位及入口匹配。

SYNC-AT10 · 脚步仲裁

同一次逻辑接触不会因多个动画而重复派发。

SYNC-AT11 · 真实运动

结合KCC实际位移测量接触期间世界空间脚滑。

SYNC-AT12 · 帧率对照

30、60、120Hz重放同一时间定义的输入序列。

SYNC-AT13 · 战斗接管

全身与遮罩动作结束时按照明确策略恢复同步。

SYNC-AT14 · 策划独立操作

无需修改C#，完成两套不同步态同步配置。

复制验收清单

特别需要保留两个独立的评价标准。

同步精度不等于脚滑精度，姿态连续性也不等于操作响应。

一个同步算法必须经过真实素材、真实位移和实际操控测试，才能认为它具有商业级使用价值。

### 第十八部分：本轮候选技术决议

### LMX-R097—R106 · 同步基础

| 编号   | 候选决议                 |
| ---- | -------------------- |
| R097 | 同步系统独立于具体 Mixer 权重算法 |
| R098 | 支持普通时间同步与语义同步        |
| R099 | 保留现有 GaitCycle 核心映射  |
| R100 | 逻辑相位与素材时间明确分离        |
| R101 | 多锚点同步必须校验语义顺序        |
| R102 | 不强制不同步态拓扑的全部接触事件对齐   |
| R103 | 分段映射检查极端局部播放速率       |
| R104 | 同步数据具有明确的循环边界        |
| R105 | 支持不同动画采用独立时间策略       |
| R106 | Idle 不默认受移动步态时钟控制    |

### LMX-R107—R116 · 相位时钟与步频

| 编号   | 候选决议                     |
| ---- | ------------------------ |
| R107 | 同步组具有唯一的逻辑相位权威           |
| R108 | 相位运行状态保留周期编号             |
| R109 | 区分周期频率与实际迈步频率            |
| R110 | Cadence Solver 独立于素材相位映射 |
| R111 | 支持固定频率与加权频率              |
| R112 | 研究基于实际运动距离的步频控制          |
| R113 | 有效同步样本权重独立归一化            |
| R114 | 步频与播放速率需要合理边界            |
| R115 | 多个 Mixer 可以共享兼容的同步组      |
| R116 | Leader 交接不得无条件重置逻辑相位     |

### LMX-R117—R126 · 入口、事件与扩展

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R117 | 区分重置、保留、接触匹配和姿态匹配入口       |
| R118 | 短暂中断与长期停止采用不同恢复策略         |
| R119 | 优先研究有限候选相位选择器             |
| R120 | Start、Stop、Pivot 具有明确相位交接 |
| R121 | 足部语义事件与真实地面接触分离           |
| R122 | 同步组使用结构化接触事件身份            |
| R123 | 动画采样和逻辑相位推进相互独立           |
| R124 | 保留非人形及自定义语义同步的扩展能力        |
| R125 | 同步编辑器支持多素材接触轨道对照          |
| R126 | 同步验收同时覆盖时间、姿态、脚滑及实际响应     |

此前累计

### 96

本轮新增

### 30

累计候选决议

### 126

### 第十九部分：LMX 总体研究进度

KV-LMX 专项研究

### 4 / 12

### 33.3%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · Time / Gait Synchronization

LMX-04 · Transition Library

LMX-05 · 过渡中断与生命周期

LMX-06 · Start、Stop、Restart

LMX-07 · Quick Turn、Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器、性能与验收

### 下一章 · LMX-04：Transition Library 与高级动画过渡配置

下一章将研究如何让策划真正掌握动画之间的衔接关系。

| 研究主题                     | 实际用途            |
| ------------------------ | --------------- |
| Transition Identity      | 明确过渡的来源和目标      |
| Transition Profile       | 复用通用淡变策略        |
| Pair-specific Transition | 为特定动画组合配置衔接     |
| Entry Time Override      | 指定目标动画的合法入口     |
| Fade Curve               | 控制过渡权重变化形状      |
| Sync Policy              | 决定过渡是否保留步态相位    |
| Transition Priority      | 处理精确规则与默认规则冲突   |
| Sparse Transition Matrix | 避免大量素材产生庞大的配置矩阵 |
| Semantic Transition      | 按动画语义组织衔接规则     |
| Transition Preview       | 可视化预览两个动作之间的过渡  |
| Transition Diagnostics   | 识别权重跳变、错误入口及重启  |
| AD Integration           | 战斗动作使用同一套通用过渡能力 |

届时尤其需要研究一个问题：如果未来有1800段 GASP 动画，显然不能为每两个动画之间的组合都手动配置过渡。

因此 KV 的 Transition Library 必须具有默认规则、分组规则、语义匹配和精确覆盖能力，同时保留足够简单的制作流程。

本轮研究说明： 已重新核查 KV 的 GaitCycle 源码及两份历史实验报告，并检索 Unity、UE、Animancer 公开文档、学术研究和 GDC 资料。本轮没有使用商业插件专有源码作为实现模板，也没有运行新的 Unity 测试。所有新模型、接口、交互实验和决议仍属于候选设计，尚未修改工程或扩大施工授权。

本章的核心结论是：高级动画混合需要同时解决权重、时间、语义与空间四种对应关系。共享相位解决的是动画何时采样，真正自然的角色运动还需要合理的步频、姿态入口、运动反馈和足部约束。

思考了 47s

### LMX-04 · Transition Library 与高级动画过渡系统

Transition Profile · Rule Resolution · Entry Policy · Sparse Transition Library

KV-LMX 专项研究进度 · 本轮目标

### 5 / 12

### 41.7%

继承 LMX-R001—R126，本轮从 R127 开始。ACD 主线仍保留在 8/12。

此前三章已经分别解决了动画混合权重、驱动参数和同步时间的问题。

本章研究的是它们之间的衔接机制：当角色需要从一个动画表现切换至另一个动画表现时，应该如何确定过渡方式？

我认为这是 KV 从基础动画播放器发展为商业级动画插件的关键环节。

因为对于实际游戏来说，播放一个动作和从当前动作自然地进入另一个动作，是两个不同的技术问题。

### 一、为什么仅仅配置 FadeDuration 不够？

假设角色拥有 Idle、Walk、Run、Stop、Pivot 和 Attack 六种动画。

如果我们只为 Run 配置一个默认淡入时间，那么不论角色从哪里进入 Run，都会采用相同的过渡方式。

但实际需求并不是这样。

| 来源 → 目标      | 真正需要处理的问题    |
| ------------ | ------------ |
| Idle → Run   | 起步发力、选择合适入口  |
| Walk → Run   | 保持步态相位       |
| Stop → Run   | 从当前收步姿态重新发力  |
| Pivot → Run  | 保持新运动方向及支撑状态 |
| Attack → Run | 从攻击收势恢复移动    |
| Land → Run   | 保持落地后的姿态连续性  |
| Run → Run    | 判断继续播放还是重新开始 |

这些过渡可能使用相同的目标动画，却需要完全不同的处理策略。

因此我建议正式区分三个概念：

* \*\*Playback：\*\*目标动画如何播放。

* \*\*Transition：\*\*当前姿态如何过渡至目标姿态。

* \*\*Transition Library：\*\*在不同来源、目标和表现上下文下，应该选择怎样的过渡配置。

Transition Library 不是另一个动画状态机，也不是 ADS 的动作取消系统。

它应当是 KV 的通用动画表现规则库，可以被 Locomotion、战斗、装备、交互、AI 演出等不同系统使用。

### 二、本轮需要解决的策划问题

| 编号  | 制作问题            | 对应技术                      |
| --- | --------------- | ------------------------- |
| P01 | 所有动作共用一个淡变时间    | Pair-specific Transition  |
| P02 | 同一动作在不同场景下衔接不自然 | Contextual Transition     |
| P03 | 切换走跑时步态突然重置     | Sync Policy               |
| P04 | 目标动画总是从第0秒开始    | Entry Policy              |
| P05 | 快速连续攻击出现姿态回弹    | Restart Policy            |
| P06 | 急停后重新跑步出现硬切     | Transition Retargeting    |
| P07 | 上半身和下半身过渡需求不同   | Blend Profile             |
| P08 | 大量动画导致过渡配置爆炸    | Sparse Transition Library |
| P09 | 多条过渡规则相互冲突      | Deterministic Resolution  |
| P10 | 策划无法确定实际生效的规则   | Transition Diagnostics    |

### 第二部分：公开技术资料与现有工程审查

### 三、工业界的动画过渡是怎样设计的？

本轮继续采用独立技术研究路线，参考多个公开系统，而不以某个商业插件的专有源码作为实现模板。

| 公开技术资料                                       | 对 KV 的启发                         |
| -------------------------------------------- | -------------------------------- |
| Unity Animation Transitions                  | Transition Offset、过渡时长、中断来源及优先顺序 |
| UE Transition Rules                          | 普通过渡、Inertialization、自定义过渡       |
| UE Blend Masks and Blend Profiles            | 不同骨骼区域使用不同过渡速率                   |
| Animancer Transition Libraries               | 根据来源和目标动画覆盖过渡配置                  |
| Registration Curves · Kovar & Gleicher, 2003 | 时间对应、空间对齐及动画混合                   |

Unity 的过渡模型已经考虑目标状态的入口偏移和过渡中断；UE 则提供普通混合、惯性混合及自定义混合，并允许针对不同骨骼设置过渡配置。Manual: Animation transitions +2

Animancer 的公开文档中，Transition Library 可以覆盖特定动画组合的淡变时长和入口时间。值得注意的是，组合级入口时间覆盖是在 v8.3 增加的能力，不能将其误认为此前研究的 v8.0.0 已经具有的功能。kybernetik.com.au +1

而 Kovar 与 Gleicher 的 Registration Curves 研究进一步表明，高质量动画混合需要考虑对应姿态之间的时间与空间关系，而不是仅仅对骨骼姿态进行加权。research.cs.wisc.edu

KV 可以综合这些公开原理，建立自己的过渡配置和解析机制。

### 四、现有 KV 已经具备哪些过渡能力？

本轮重新读取了实际工程快照中的：

* [ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com)

* [ActionKineVanceBinding.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Integration/Animation/ActionKineVanceBinding.cs?utm_source=chatgpt.com)

* [GaitCost 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/GaitCost/README.md?utm_source=chatgpt.com)

其中已有以下能力。

| 现有接口                | 实际作用          |
| ------------------- | ------------- |
| CrossFade           | 普通 Clip 淡变    |
| PlayFromCurrentPose | 保留当前输出并绑定新动画  |
| BeginPoseFade       | 建立姿态交接        |
| AdvancePoseFade     | 推进旧来源权重衰减     |
| CompletePoseFade    | 立即完成交接        |
| PlayMasked          | 遮罩层动画播放       |
| ReleaseMasked       | 遮罩层退出         |
| StartOrReplace      | 动作动画替换及时间映射准备 |

尤其值得肯定的是，现有 `BeginPoseFade` 已经考虑过渡中断。

它会依据当前实际权重重新组织淡出来源，而不是每次都从旧目标动画100%权重重新开始。源码还明确避免不断建立嵌套的过渡 Mixer 链。

现有实现的部分数学行为可以概括为：

w_i(t)=w_i(0)\\max\\left(0,1-\\frac{t}{T_i}\\right)

新的目标权重则为：

w_{\\text{target}}=1-\\sum_i w_i(t)

这说明我们已经拥有一个值得继续发展的多来源线性过渡基础。

### 当前不足

| 问题                    | 源码审查结果                        |
| --------------------- | ----------------------------- |
| 自定义淡变曲线               | 已检查的姿态淡变实现采用线性衰减              |
| 同一 Clip 重播            | CrossFade 存在相同目标 Clip 的提前返回逻辑 |
| 来源与目标组合规则             | 已检查接口主要由调用方传入时长               |
| 遮罩切换                  | 不同 Mask 之间存在明确限制              |
| 遮罩接入                  | 新建遮罩层时会先完成现有姿态淡变              |
| 时间映射与过渡               | 动作绑定分别处理时间采样和过渡推进             |
| 统一 Transition Library | 已检查入口中未发现正式规则解析机制             |

其中遮罩接入时的 `CompletePoseFade()` 非常值得后续检查：如果角色正处于移动过渡，同时启动上半身攻击，这种处理是否会使基础层姿态突然完成交接？

这是一个可以直接建立复现测试的具体技术问题，但尚未证明会在实际游戏中造成可见缺陷。

本章不建议重写现有过渡底层，而是为已有机制建立更完整的配置契约、规则解析和使用入口。

### 第三部分：Transition 的核心技术模型

### 五、一次完整的动画过渡应该包含什么？

我建议将 Transition 拆分为六个相互独立的控制维度。

Target · 目标动画节点

Clip、Mixer 或其他可播放节点

Entry · 目标入口

从头、指定时间、语义锚点、同步相位

Blend · 姿态混合

时长、权重曲线、骨骼区域

Timing · 时间策略

旧动画是否推进、新动画如何推进

Restart · 重播策略

继续、重新开始、独立实例

Interruption · 表现中断

新请求如何接管尚未完成的过渡

这六个维度不应该压缩成一个巨大的 FadeMode 枚举。

否则未来每增加一种入口策略或中断策略，就需要新增大量组合枚举。

例如：

```text
LinearFadeFromStart
LinearFadePreservePhase
SmoothFadeFromStart
SmoothFadePreservePhase
SmoothFadeMatchPose
...
```

随着功能增长，这种设计会迅速失控。

更合理的方式是采用正交配置：

```text
TransitionProfile
├── BlendSettings
├── EntryPolicy
├── SynchronizationPolicy
├── RestartPolicy
├── SourceTimePolicy
└── InterruptionPolicy
```

策划可以根据实际需求自由组合，而不必为每种组合编写新的播放逻辑。

### 第四部分：Fade Duration 与 Fade Curve

### 六、过渡时间究竟应该使用什么单位？

商业级动画系统至少需要区分三种时长语义。

| 模式                       | 含义                   |
| ------------------------ | -------------------- |
| FixedSeconds             | 指定实际过渡秒数             |
| TargetNormalizedDuration | 以目标动画有效播放时长的比例确定过渡时间 |
| ConstantWeightRate       | 根据剩余权重距离决定过渡时长       |

例如从当前 Run 权重70%继续过渡至100%，配置120ms。

如果使用 FixedSeconds，则剩余30%的权重变化仍需120ms。

如果采用 ConstantWeightRate，并定义从0到1需要120ms，那么剩余30%的变化只需要36ms。

这两种行为各有价值。

### Fade Duration · 不同过渡时长语义

固定时长恒定权重速率

目标动画当前权重

70%

配置时长

120ms

到达完整目标权重所需时间

### 120.0ms

虚线为固定时长对照。数学示意假设线性权重变化。

我的建议是：

第一版优先提供 FixedSeconds 和 ConstantWeightRate。归一化时长作为后续可选扩展，因为外部时间驱动及动态变速会影响它的实际秒数定义。

同时还要明确过渡时钟使用游戏时间、动作逻辑时间，还是调用方提供的独立表现时间。

这会直接影响未来 HitStop、慢动作和动态攻速表现。

### 七、不同 Fade Curve 对实际动画有什么影响？

设过渡归一化进度为：

u=\\operatorname{clamp}\\left(\\frac{t}{T},0,1\\right)

我们可以使用不同的函数计算目标权重。

### Fade Curve · 五种动画权重曲线

当前过渡进度

25

%

Linear

25.0%

Ease In

6.2%

Ease Out

43.8%

SmoothStep

15.6%

SmootherStep

10.4%

| 曲线           | 视觉特点       | 候选应用        |
| ------------ | ---------- | ----------- |
| Linear       | 权重变化速度恒定   | 基础通用过渡      |
| Ease In      | 初期缓慢、后期加快  | 渐进姿态接管      |
| Ease Out     | 初期响应快、后期柔和 | 闪避、快速移动响应   |
| SmoothStep   | 起止权重导数为零   | 普通自然过渡      |
| SmootherStep | 起止一、二阶导数为零 | 强调柔和的固定时长过渡 |

这些只是初始制作策略，不是适用于所有动画的固定规律。

例如 Ease Out 虽然能够快速表现目标动作，却可能由于目标入口姿态差异过大而造成明显的单帧关节变化。

### 八、为什么曲线平滑不等于骨骼平滑？

以一维姿态量为例：

P(t)=(1-w(t))A(t)+w(t)B(t)

对时间求导：

\\dot P=
(1-w)\\dot A+w\\dot B+\\dot w(B-A)

最后一项尤其重要。

当两个动画的姿态差异很大，同时混合权重变化很快时，最终姿态就可能产生很高的变化速度。

因此即使两个动画本身都播放得很自然，混合结果仍然可能出现异常。

解决这种问题至少有三个方向：降低权重变化率、减小目标入口姿态差异、增加短时姿态补偿。

这分别对应 Fade Curve、Pose Matching 和 Inertialization。

单独调节 FadeDuration，只是在解决其中一部分问题。

### 第五部分：Entry Policy · 目标动画入口策略

### 九、为什么目标动画不一定应该从第0秒播放？

例如一个角色已经进入 RunStop 的后半段，此时玩家重新按下移动键。

如果目标 Run 动画固定从左脚落地开始，但角色当前正处于右脚支撑，就可能产生明显的腿部跳变。

我们应该允许根据具体需求选择目标动画入口。

| Entry Policy        | 行为            |
| ------------------- | ------------- |
| RangeStart          | 从有效素材区间起点开始   |
| FixedOffset         | 从指定的素材或片段进度开始 |
| ContinueExisting    | 继续现有播放实例      |
| MatchNormalizedTime | 对齐归一化周期进度     |
| MatchSemanticMarker | 对齐指定语义标记      |
| PreserveGaitPhase   | 根据共享步态相位采样    |
| MatchPose           | 搜索姿态兼容的合法入口   |
| ExternalTime        | 由外部时间权威提供采样位置 |

现有 ACD 中的 Marker、SourceRange、GaitData 和 TimeMap 都可以服务于这些策略。

也就是说，前面的 ACD 研究并没有脱离实际动画播放问题。

它们最终都会成为高级 Transition 的数据基础。

### 十、入口时间必须区分时间域

假设某个 Clip 的原始时长为2秒。

ACD 裁剪范围为20%—80%。

如果 Transition 的入口配置为50%，这个50%究竟代表什么？

| 时间域                       | 解析结果                     |
| ------------------------- | ------------------------ |
| ClipNormalized            | 原始 Clip 的50%             |
| ACDNormalized             | ACD 有效区间的50%，本例恰好也是原始50% |
| ResolvedSegmentNormalized | 本次进一步裁剪后的片段50%           |
| ActionProgress            | 经过 AD TimeMap 解析后的素材位置   |
| GaitPhase                 | 经过步态语义映射后的素材位置           |

这些时间域在某些配置下可能恰好产生相同结果，但不能混用。

因此入口偏移必须带有明确的时间域。

尤其是 ADS 模式：

Transition Library 不得悄悄覆盖已经确定的 AD TimeMap。

如果一个战斗动作规定在动作进度0时采样原始 Clip 的20%，过渡规则擅自从原始 Clip 的40%开始，就可能使攻击判定、运动曲线和实际挥刀姿态产生错位。

正式选型应该是：

* Locomotion 等独立播放消费者可以授权 Transition 自主选择合法入口。

* ADS 需要的入口变化必须在动作计划建立时参与统一解析和校验。

* 外部 ActionClock 已经拥有时间权威时，Transition 只能执行兼容的表现过渡，不能自行重启或改变动作时间。

### 第六部分：Transition Identity · 过渡身份

### 十一、为什么不能只根据 AnimationClip 判断两个动画是否相同？

此前我们已经确定同一个 Clip 可以被多个 ACD、多个播放配置和多个动作使用。

例如：

```text
ACD_SwordSlash
├── QuickSlash  · 0.35s
├── HeavySlash  · 1.20s
└── Counter     · 0.55s
```

这三个播放节点可能引用完全相同的原始动画。

但它们在播放时长、有效范围和过渡需求上都可能不同。

如果 Transition Library 只使用 `AnimationClip` 作为身份键，就无法区分快刀和重刀。

同样，如果系统发现目标 Clip 与当前 Clip 相同就无条件拒绝重播，也会妨碍重复攻击、连续受击等行为。

我建议区分以下四种身份。

| 身份                           | 用途                                 |
| ---------------------------- | ---------------------------------- |
| Asset Identity               | 原始 ACD 或 MixerDefinition 身份        |
| Playable Definition Identity | 具有具体播放语义的配置身份                      |
| Playback Instance Identity   | 某一次实际播放的运行实例                       |
| Semantic Identity            | Locomotion.Run、Combat.Attack 等表现语义 |

其中 Playable Definition Identity 是精确过渡匹配的主要候选。

Playback Instance Identity 则用于判断继续播放、取消旧实例和重复请求。

不能使用每次重新创建的实例编号作为静态规则库中的过渡键。

### 第七部分：1800 段动画如何配置过渡？

### 十二、完整 Transition Matrix 的规模问题

如果每两段不同动画之间都需要配置一条有方向的过渡规则，那么数量为：

N(N-1)

### 动画数量与过渡配置规模

动画素材数量

不同素材之间的有向组合

### 3,238,200

包括自身重播组合

### 3,240,000

20段动画

380 条

100段动画

9,900 条

500段动画

249,500 条

1800段动画

3,238,200 条

理论上的全量组合数，不代表项目真的需要允许所有动画相互切换。

如果未来导入1800段 GASP 动画，理论上不同素材之间就有3,238,200种有向组合。

显然，我们不可能逐条人工维护。

更重要的是，大多数动画组合根本没有必要建立专属配置。

因此我建议 KV 使用 Sparse Transition Library（稀疏过渡规则库）。

其核心思想是：

默认规则覆盖绝大部分普通情况，语义分组处理共性需求，精确覆盖处理少量特殊情况。

### 十三、稀疏过渡规则的分层设计

L4 · 最高覆盖层

Request Override

调用者明确指定的合法播放覆盖

L3 · 规则层

Exact Pair

特定来源 → 特定目标

L2 · 规则层

Semantic Pair

来源语义组 → 目标语义组

L1 · 规则层

Target Profile

目标节点默认过渡配置

L0 · 基础回退层

Library Default

规则库全局默认配置

规则解析从基础配置逐级覆盖。任何规则都必须遵守消费者授权范围与合法性约束。

例如我们可以为普通移动统一定义：

```text
Locomotion.* → Locomotion.*
```

默认保持步态同步，并使用100ms的过渡。

然后为 Stop → Run 定义更加具体的规则。

最后只有少数特殊素材需要精确配置。

### 示例规则库

| 来源               | 目标                | 淡变    | 入口策略              |
| ---------------- | ----------------- | ----- | ----------------- |
| 任意               | 任意                | 120ms | RangeStart        |
| Locomotion.*     | Locomotion.*      | 100ms | 按目标类型解析           |
| Locomotion.Cycle | Locomotion.Cycle  | 80ms  | PreserveGaitPhase |
| Locomotion.Stop  | Locomotion.Run    | 90ms  | Contact Entry     |
| Combat.Attack    | Locomotion.*      | 140ms | MatchEntry        |
| ACD_HeavyStop_01 | ACD_RunForward_02 | 180ms | 特定合法入口            |

以上数值只是配置示例。

我们可以用少量规则覆盖大量普通动画，同时允许策划处理少数品质较差的衔接组合。

但有一个重要区别：

一条过渡配置能够匹配某个动画组合，不代表 Gameplay 允许这个组合发生。

哪些动作能够相互切换，仍由外部状态机、Locomotion 或 ADS 决定。

### 十四、交互实验：Transition Resolver

下面演示 KV 候选规则解析过程。

### KV Transition Library · 规则解析实验台

来源动画HeavyStop_01目标动画RunForward_02

启用 HeavyStop → RunForward 精确覆盖

调用者显式覆盖淡变时长

匹配记录

L0 · Library Default

120ms · RangeStart

L1 · Run Target Profile

110ms · RangeStart

L2 · Locomotion Pair

100ms · RangeStart

L2 · Cycle → Cycle

不匹配当前组合

L2 · Stop → Run

90ms · Contact Entry

L2 · Attack → Locomotion

不匹配当前组合

L3 · Exact Pair

180ms · FixedOffset 0.25

时长生效

L4 · Request Override

不匹配当前组合

最终淡变时间

### 180ms

最终入口策略

### FixedOffset 0.25

独立规则解析原型。只演示匹配和字段覆盖，不执行真实动画，也不判断 Gameplay 切换是否合法。

这种设计比简单地提供一张巨型过渡矩阵更加适合商业级动画插件。

### 第八部分：如何解决规则冲突？

### 十五、规则优先级不能依赖资源加载顺序

假设两个规则同时匹配：

```text
Locomotion.* → Locomotion.Run
Locomotion.Stop → Locomotion.*
```

当 Stop 切换至 Run 时，两者都合法匹配。

如果系统直接选择最后加载的规则，那么策划移动资源文件或修改数组顺序，都可能在无意中改变动画表现。

这是不可接受的。

建议采用确定性的规则解析顺序：

* 首先判断规则所属覆盖层。

* 在同一覆盖层内比较匹配精确程度。

* 精确程度相同，比较显式 Priority。

* 对同级且互相冲突的配置产生诊断，而不是静默选择。

例如具体语义匹配可以优先于通配语义匹配。

但对于来源更加具体和目标更加具体的交叉情况，如果无法明确判断哪条规则更具体，就由策划设置 Priority 消除歧义。

### 十六、覆盖规则应当采用整条替换，还是字段级覆盖？

假设默认配置为：

```text
FadeDuration: 120ms
FadeCurve: SmoothStep
Entry: RangeStart
```

精确组合只想修改 FadeDuration。

如果采用整条替换，那么策划就需要重复填写其他所有配置。

如果采用字段级覆盖，则只需要标记：

```text
Override FadeDuration: 80ms
```

其余字段继承已有配置。

我建议采用显式字段级覆盖，但需要限制层数，并在最终解析后进行统一合法性检查。

特别是 EntryPolicy、TimingPolicy 和 RestartPolicy 之间可能互相依赖。

不能因为每个字段独立合法，就认为最终组合一定合法。

例如：

```text
RestartPolicy = ContinueExisting
EntryPolicy = ForceRangeStart
```

这两个配置可能产生矛盾。

应该由 Resolver 拒绝不兼容组合，而不是让运行时自行猜测。

### 第九部分：SourceTimePolicy · 旧动画如何退出？

### 十七、旧动画在淡出期间是否继续播放？

这个问题此前的研究尚未充分展开。

假设当前攻击动作正在挥刀，玩家通过合法取消进入闪避。

攻击动画在视觉淡出期间可以采用多种时间策略。

| 策略                 | 行为              | 特点                  |
| ------------------ | --------------- | ------------------- |
| ContinueSampling   | 旧动画继续推进采样       | 保留原有运动趋势            |
| HoldLastSample     | 保持退出时的旧动画采样位置   | 简单、可控，但可能出现静止姿态参与混合 |
| HoldCompositePose  | 捕获当前最终混合姿态      | 不依赖旧动画继续运行，需要姿态缓存机制 |
| InertialTransition | 根据历史姿态及速度进行衰减补偿 | 高级过渡，减少持续旧动画采样需求    |

这里有一个必须冻结的原则：

视觉淡出生命周期与 Gameplay 动作生命周期相互独立。

旧攻击虽然仍然具有20%的动画权重，却不应该因此继续拥有攻击判定。

同理，旧移动 Mixer 仍然参与淡出，也不代表它能够继续改变角色的真实运动方向。

KV 只需要负责旧姿态如何退出。

ADS 则负责旧动作的攻击判定、资源和业务生命周期如何结束。

本期只推荐正式研究 ContinueSampling 和 HoldLastSample 的明确契约，并核实当前实现实际采用哪种来源时间策略。

复合姿态快照与 Inertialization 留到后续专项。

### 第十部分：Blend Profile 与分骨骼过渡

### 十八、为什么不同身体区域可能需要不同的过渡速度？

考虑一种很典型的 ARPG 场景：

角色奔跑时使用上半身攻击动画。

策划希望：

* 持剑手快速进入攻击姿态。

* 躯干略微延迟完成转动。

* 下半身继续保持跑步周期。

普通全身 CrossFade 很难同时满足这些要求。

需要区分两个概念。

| 概念                      | 职责                   |
| ----------------------- | -------------------- |
| AvatarMask / Blend Mask | 哪些骨骼受到某一动画层影响        |
| Blend Profile           | 参与过渡的骨骼以怎样的速度或权重进行交接 |

Epic 的公开技术文档明确提供了这种区分：Blend Mask 控制影响范围，Blend Profile 可以让不同骨骼以不同速率完成混合。Epic Developer Community

分身体区域过渡的概念示意。时长均为假设配置。

### KV 是否应该立即开发分骨骼 Blend Profile？

暂时不建议。

现有 Unity PlayableGraph 可以通过 AnimationLayerMixerPlayable 和 AvatarMask 实现部分区域混合，但任意逐骨骼过渡速率并不是简单设置一个 Mixer 权重就能得到的能力。

要实现更加通用的 Blend Profile，可能需要自定义 Animation Job、骨骼绑定数据以及专门的姿态混合过程。

这部分应该进入高级 Pose Processing 专项。

当前先让 TransitionProfile 能够使用已有的遮罩层能力，并明确遮罩切换与基础层过渡的生命周期规则。

### 第十一部分：Transition Library 的独立数据结构

### 十九、KV 未来资产之间应该是什么关系？

```mermaid
flowchart TD
    A[ACD] --> C[Playback Definition]
    B[MixerDefinition] --> C
    D[TransitionProfile] --> E[TransitionLibrary]
    F[Exact / Semantic Rules] --> E
    C --> G[TransitionResolver]
    E --> G
    H[External PlayRequest] --> G
    I[Current Playback Context] --> G
    G --> J[ResolvedTransitionPlan]
    J --> K[KV Playback Runtime]
```

其中 ACD 仍然负责动画素材，TransitionLibrary 不直接修改 ACD。

### 推荐的资产职责

| 类型                     | 职责             |
| ---------------------- | -------------- |
| ACD                    | 动画素材、语义、分析     |
| MixerDefinition        | 多动画组合方式        |
| PlaybackPreset         | 播放时长、倍率、有效使用范围 |
| TransitionProfile      | 可复用的过渡处理配置     |
| TransitionLibrary      | 特定来源与目标的规则覆盖   |
| ResolvedTransitionPlan | 本次解析完成后的有效过渡计划 |
| TransitionInstance     | 当前正在执行的过渡状态    |

这些类型不一定都需要独立 ScriptableObject。

例如简单的 TransitionProfile 可以直接内联在 PlaybackPreset 中；只有需要多个动作复用时，才创建共享资产。

商业插件应当允许简单用户只配置一个淡变时间，而高级用户可以使用完整规则库。

### 二十、最小配置契约示意

以下是我们自己的候选接口，不是第三方插件源码。

```csharp
[Serializable]
public struct TransitionSettings
{
    public FadeSettings Fade;
    public EntrySettings Entry;
    public SyncSettings Synchronization;
    public RestartSettings Restart;
    public SourceTimeSettings SourceTime;
}
```

稀疏规则：

```csharp
[Serializable]
public sealed class TransitionRule
{
    public TransitionRuleId Id;

    public TransitionSelector Source;
    public TransitionSelector Target;

    public int Priority;

    public TransitionOverrides Overrides;
}
```

运行时解析：

```csharp
public interface ITransitionResolver
{
    bool TryResolve(
        in TransitionContext context,
        in PlaybackRequest request,
        out ResolvedTransitionPlan plan);
}
```

实际工程需要额外提供结构化诊断，而不仅仅返回 `false`。

我建议最初使用简单的精确匹配表和少量语义规则，不需要提前开发支持任意表达式的通用规则语言。

### 第十二部分：Transition Library 如何与 ADS 协作？

### 二十一、KV 不能代替 ADS 的取消窗口

这是未来最容易发生职责混乱的地方。

假设角色正在进行重攻击。

AD 规定动作进度达到70%后才能通过普通闪避取消。

TransitionLibrary 中可能存在：

```text
HeavyAttack → Dodge
FadeDuration: 80ms
EntryPolicy: RangeStart
```

但这条配置只说明：

如果重攻击已经被合法地切换为闪避，应该怎样表现。

它不能决定重攻击是否允许在动作进度30%时取消。

| 判断事项         | 权威系统                           |
| ------------ | ------------------------------ |
| 重攻击能否取消      | ADS                            |
| 是否满足闪避条件     | Gameplay                       |
| 新动作是否成功启动    | ADS                            |
| 新动作从哪个逻辑时间开始 | ActionClock / AnimationBinding |
| 旧姿态与新姿态如何混合  | KV                             |
| 旧表现何时完全退出    | KV                             |

同样，Locomotion 的 Start、Stop、Pivot 选择由移动表现控制器负责，TransitionLibrary 负责具体动画交接。

这样 KV 即使被安装到另一个完全没有 ADS 的 Unity 工程，TransitionLibrary 也能通过普通播放请求独立工作。

### 第十三部分：从真实游戏中寻找过渡需求

### 二十二、实际游戏值得观察哪些衔接？

本轮不根据游戏画面反推未经证实的内部算法，而是将以下场景作为功能需求参考。

| 游戏       | 推荐观察场景        | KV 对应研究     |
| -------- | ------------- | ----------- |
| 《只狼》     | 挥刀、格挡、识破、反击   | 快速姿态接管、合法入口 |
| 《艾尔登法环》  | 重攻击收势、翻滚、恢复移动 | 动作退出与视觉淡出分离 |
| 《战神》     | 近身攻击、转向与双人演出  | 入口匹配、空间对齐   |
| 《最后生还者》  | 奔跑急停、变向、贴近障碍  | 支撑状态与过渡姿态   |
| 《黑神话：悟空》 | 棍法连击、移动恢复、变身  | 多套姿态集合的过渡   |

这些游戏所表现出的动作效果，可以帮助我们制定目标。

但它们是否具体采用某种 Fade Curve、Transition Matrix 或姿态快照机制，需要开发者公开资料才能确认。

对于 KV 来说，我们可以先选定四个实际场景建立实验。

| Demo     | 对照内容           |
| -------- | -------------- |
| 急停重启     | 固定入口 vs 相位入口   |
| 奔跑攻击     | 整体过渡 vs 遮罩层交接  |
| 同一攻击重复释放 | 直接重置 vs 独立实例重播 |
| 重攻击取消闪避  | 逻辑结束与视觉淡出独立    |

这些场景比单独制作一个能在两个动画之间淡变的演示更能体现商业级动画系统的技术价值。

### 第十四部分：策划可视化编辑器

### 二十三、未来 Transition Studio 应该具备什么？

我建议它不是一个必须填写所有组合的巨大矩阵，而是一个支持稀疏规则、单独预览和运行时诊断的过渡工作台。

KineVance · Transition Studio

设计原型

Source

ACD_RunStop

入口采样前状态：65%

Target

ACD_Run

Entry Phase：0.25

| Fade Duration  | 120ms         |
| -------------- | ------------- |
| Fade Curve     | SmoothStep    |
| Entry Policy   | Contact Entry |
| Restart Policy | Retarget      |
| Source Time    | Continue      |
| Matched Rule   | Stop → Run    |

品质诊断目标

权重连续性

待测试

入口姿态距离

待计算

支撑脚兼容性

待验证

本面板为设计示例，不连接 Unity，不包含真实品质检测结果。

正式工具建议提供以下能力：

| 编辑能力   | 策划操作           |
| ------ | -------------- |
| 双动画预览  | 选择来源和目标动画      |
| 来源时间定位 | 从任意合法姿态启动过渡    |
| 目标入口编辑 | 调整目标动画开始位置     |
| 曲线编辑   | 实时调整混合曲线       |
| 同步对照   | 开启或关闭相位保持      |
| 规则来源追踪 | 查看最终生效配置来自哪条规则 |
| 中断模拟   | 过渡途中插入第三个动作    |
| 姿态差异检测 | 检查关节跳变与骨盆位移    |
| 批量配置   | 为多个语义组设置通用规则   |
| 特例覆盖   | 对少量衔接不佳的组合单独调整 |

这项工具对战斗策划特别有价值。

制作人员不应该每次发现攻击接闪避不自然，就只能进入 C# 修改 CrossFade 时间。

### 第十五部分：技术选型与施工优先级

### 二十四、哪些能力应该优先确定？

| 技术                            | 推荐选型      | 阶段  |
| ----------------------------- | --------- | --- |
| TransitionProfile             | 采用        | P0  |
| FixedSeconds                  | 采用        | P0  |
| Linear / SmoothStep / EaseOut | 采用        | P0  |
| 明确重播与继续策略                     | 采用        | P0  |
| Exact Pair 规则                 | 采用        | P0  |
| 默认过渡配置                        | 采用        | P0  |
| 显式字段覆盖                        | 采用        | P0  |
| 稳定规则身份                        | 采用        | P0  |
| Semantic Pair 规则              | 采用        | P1  |
| ConstantWeightRate            | 采用        | P1  |
| 自定义 Fade Curve                | 采用        | P1  |
| 相位入口交接                        | 结合 LMX-03 | P1  |
| 多来源中断优化                       | 结合 LMX-05 | P1  |
| Pose Matching                 | 后续专项      | P2  |
| Inertialization               | 后续专项      | P2  |
| Per-bone Blend Profile        | 后续专项      | P2  |

本期不建议建设任意条件表达式、复杂动画规则图或全自动过渡生成器。

先让普通开发者能够用最少的配置完成 Idle→Run、Run→Attack、Attack→Run 等实际场景。

然后再逐步扩大规则表达能力。

### 第十六部分：策划向能力总结

### DCS-LMX04 · 高级动画过渡制作能力

| 编号   | 策划能够制作什么        | 解决的问题              |
| ---- | --------------- | ------------------ |
| DC01 | 为不同动画组合设置过渡时间   | 所有动作共用固定 CrossFade |
| DC02 | 配置不同的淡变曲线       | 过渡响应与视觉风格不可调       |
| DC03 | 指定目标动画合法入口      | 每次都从第0秒开始          |
| DC04 | 设置步态相位交接        | 走跑切换时腿部跳变          |
| DC05 | 配置同动作重播方式       | 连续攻击突然跳回初始姿态       |
| DC06 | 配置旧动画退出策略       | 收势中断时姿态异常          |
| DC07 | 为整类动作建立通用规则     | 动画数量增长导致配置爆炸       |
| DC08 | 对少数动画组合精确覆盖     | 特殊衔接无法单独调整         |
| DC09 | 复用共享过渡配置        | 多角色重复制作            |
| DC10 | 检查过渡规则来源        | 不知道哪个参数实际生效        |
| DC11 | 可视化比较不同衔接方案     | 只能进入游戏反复试错         |
| DC12 | 让战斗、移动、装备共用过渡底层 | 多系统重复开发动画播放器       |

### 二十五、实际策划制作案例：三种战斗风格

假设我们拥有一批相同骨架的剑术动画，可以通过不同 Transition Library 制作三种角色表现风格。

| 配置维度   | 轻型剑士       | 重剑骑士       | 高速忍者    |
| ------ | ---------- | ---------- | ------- |
| 普通移动淡变 | 100ms      | 160ms      | 70ms    |
| 攻击视觉接管 | 80ms       | 120ms      | 50ms    |
| 移动恢复   | 相位匹配       | 注重收势       | 快速入口匹配  |
| 混合曲线   | SmoothStep | SmoothStep | EaseOut |
| 同动作重播  | 独立实例       | 独立实例       | 独立实例    |
| 专用规则   | 少量         | 负重动作覆盖     | 快速衔接覆盖  |

这些数值是制作示例，不是实际游戏手感测试结论。

需要注意，重剑骑士的真正动作承诺时间仍然由 ADS 配置。不能仅通过增加动画淡变时间，来制造玩法上的攻击硬直。

### 第十七部分：工程与策划验收标准

LMX-04 · 验收矩阵

未来正式施工时使用，当前尚未执行

### 0/14

TR-AT01 · 默认回退

不存在专用规则时仍可正常播放。

TR-AT02 · 精确组合

A→B与B→A允许使用不同配置。

TR-AT03 · 身份区分

同一Clip的不同播放定义可以匹配不同规则。

TR-AT04 · 稀疏匹配

语义规则可以覆盖多个动画素材。

TR-AT05 · 冲突处理

相同优先级的冲突规则产生明确诊断。

TR-AT06 · 字段覆盖

单独修改时长不影响未覆盖的入口及曲线。

TR-AT07 · 淡变曲线

曲线端点合法，普通混合权重非负且归一。

TR-AT08 · 入口时间

正确区分素材、片段、相位及动作时间。

TR-AT09 · 重复请求

持续请求同一个目标不会无意义重启。

TR-AT10 · 过渡中断

从当前有效混合结果交接到新目标。

TR-AT11 · 动作隔离

视觉淡出的旧攻击不继续拥有Gameplay事件权威。

TR-AT12 · 遮罩协作

测试移动过渡过程中启动和退出上半身攻击。

TR-AT13 · 性能测试

大量规则与高频切换不产生无控制的节点增长。

TR-AT14 · 策划验收

无需修改C#，配置三类动作的通用规则和特例覆盖。

复制验收清单

### 第十八部分：本轮候选技术决议

### LMX-R127—R136 · 过渡基础架构

| 编号   | 候选决议                                 |
| ---- | ------------------------------------ |
| R127 | Transition 是 KV 通用能力，不限定于 Locomotion |
| R128 | Playback 与 Transition 的配置职责分离        |
| R129 | 淡变、入口、同步、重播及中断策略正交组织                 |
| R130 | TransitionProfile 支持内联配置与共享复用        |
| R131 | Clip 与 Mixer 均可作为过渡节点                |
| R132 | 明确固定时长及恒定权重速率的不同语义                   |
| R133 | 淡变时间拥有明确的时间域                         |
| R134 | 普通淡变曲线保持合法权重范围                       |
| R135 | 区分权重平滑、姿态连续及姿态速度连续                   |
| R136 | Transition 不拥有 Gameplay 动作切换权威       |

### LMX-R137—R146 · 入口与稀疏规则库

| 编号   | 候选决议                    |
| ---- | ----------------------- |
| R137 | 目标动画允许多种合法入口策略          |
| R138 | 入口偏移必须具有明确时间域           |
| R139 | ADS 外部时间权威不得被过渡配置擅自覆盖   |
| R140 | 区分素材、播放定义、运行实例及语义身份     |
| R141 | 支持具有方向性的精确过渡组合          |
| R142 | 采用稀疏 Transition Library |
| R143 | 支持默认、目标及精确组合覆盖          |
| R144 | 支持基于动画语义的分组匹配           |
| R145 | 规则解析具有确定性优先级            |
| R146 | 相同优先级的冲突规则需要明确诊断        |

### LMX-R147—R156 · 生命周期、工具与验收

| 编号   | 候选决议                           |
| ---- | ------------------------------ |
| R147 | 规则采用显式字段级覆盖                    |
| R148 | 最终解析结果必须进行组合合法性验证              |
| R149 | 过渡配置与运行实例状态分离                  |
| R150 | 旧动画淡出期间具有明确的时间策略               |
| R151 | 视觉退出与 Gameplay 退出生命周期分离        |
| R152 | 遮罩范围与逐骨骼过渡速率分离                 |
| R153 | 保留现有多来源姿态过渡实现并渐进扩展             |
| R154 | Transition Studio 支持单组合预览及中断模拟 |
| R155 | 提供最终规则及字段来源追踪                  |
| R156 | 独立验证过渡品质、响应时间及运行成本             |

此前累计

### 126

本轮新增

### 30

累计候选决议

### 156

### 第十九部分：KV 商业插件能力架构更新

经过 LMX-00—LMX-04 的研究，现在 KV 的整体产品形态开始逐渐清晰。

L4 · Project Integration

用户自己的游戏业务

ADS

KCC

Locomotion Controller

Equipment

L3 · Advanced Animation

高级动画表现扩展

Gait Synchronization

Distance Matching

Pose Matching

IK / Warping

Motion Matching

Inertialization

L2 · Animation Composition

当前 LMX 研究重点

Mixer System

Parameter System

Sync Groups

Transition Library

L1 · KineVance Core

ACD / Asset Definition

AnimationPlan

PlaybackInstance

TimeMap / Marker

PlayableGraph

Layer Composition

逻辑产品架构，不代表所有模块已经实现，也不强制拆分为对应的程序集。

我认为 L2 的四项基础设施非常值得作为 KV 下一次正式迭代的主体。

即使暂时不开发 Motion Matching，完成这一层也能够形成一个相当完整的通用动画组合系统。

### 第二十部分：研究进度与下一章节

KV-LMX 专项研究

### 5 / 12

### 41.7%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · Time / Gait Synchronization

LMX-04 · Transition Library

LMX-05 · 过渡中断、重播与生命周期

LMX-06 · Start、Stop、Restart

LMX-07 · Quick Turn、Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器、性能与验收

### 下一章 · LMX-05：过渡中断、重播与运行时生命周期

这一章将进入商业动画播放器非常核心、也非常容易出现隐蔽 Bug 的领域。

| 研究主题                   | 解决的问题               |
| ---------------------- | ------------------- |
| Playback Handle        | 如何精确控制某一次播放         |
| Same Clip Replay       | 同一个动画如何连续重播         |
| Transition Retargeting | 正在淡变时如何接受第三个目标      |
| Composite Pose         | 如何从当前混合姿态继续过渡       |
| Source Lifetime        | 旧动画应该存活多久           |
| Node Pooling           | 如何避免高频创建销毁 Playable |
| Graph Ownership        | 谁负责管理动画节点资源         |
| Event Ownership        | 淡出状态是否允许派发事件        |
| Reentrancy             | 动画结束回调中立即播放新动画      |
| Layer Interruption     | 上下半身过渡相互影响          |
| Weight Continuity      | 如何保证中断前后权重连续        |
| Velocity Continuity    | 如何进一步改善姿态速度突变       |
| Stress Testing         | 连续乱按、重播及高频取消压力测试    |

其中最值得深入研究的是一个非常具体的问题：

当角色正在从 A 向 B 过渡，玩家又请求 C，随后立即请求 D 时，KV 应该如何管理 A、B、C、D 的动画实例，既保持姿态连续，又防止 PlayableGraph 的节点数量无限增长？

这不仅关系到 Locomotion 的操作手感，也关系到未来高频连击、受击、闪避和 Motion Matching 的稳定性。

本轮研究说明： 已重新读取 KV 历史工程中的实际过渡源码及实验报告，并核查 Unity、UE、Animancer 的公开技术文档及 Registration Curves 研究页面。未读取商业插件专有源码作为实现模板，未执行新的 Unity 测试，也未修改任何工程资产。本轮选定的稀疏规则层级、字段覆盖、身份体系及编辑器形态均为候选设计，当前 ACD Foundation 施工授权保持不变。

本轮核心结论：商业级动画系统不能只告诉用户怎样播放动画，还应该允许用户精确设计动画之间怎样衔接。Transition Library 正是将这种衔接能力从程序代码转化为可复用、可配置、可验证的策划生产能力。

思考了 57s

### LMX-05 · 动画中断、运行时生命周期与可见性优化

Playback Lifecycle · Transition Retargeting · Visibility Culling · Pose Recovery

KV-LMX 专项研究进度 · 本轮目标

### 6 / 12

### 50%

继承 LMX-R001—R156，本轮从 R157 开始。

这次研究与云端正在进行的开发工作高度重合。

我已经重新检查了 GitHub 的分支列表，发现云端确实进行了多轮关于隐藏期间动作执行、相机视锥、延迟停采、姿态恢复、支撑脚保护和重复求值优化的实验。

因此，本章不应该再停留在理论设计阶段，而应该同时承担一次现有实验成果的架构归纳与正式接入评审。

本轮重点解决两个不同但相互关联的问题：

* \*\*Transition Interruption：\*\*正在播放的动画被新的动画请求打断，如何保持姿态连续、事件正确及资源稳定？

* \*\*Evaluation Interruption：\*\*角色暂时不可见，不再进行骨骼动画求值时，如何保证动作正常运行，并在重新可见时恢复正确姿态？

这两种中断都不应该简单理解为停止播放动画。

### 一、云端 KV 目前已经研究到什么程度？

本轮找到了以下实际实验分支。

| GitHub 实验分支                   | 研究内容         |
| ----------------------------- | ------------ |
| experiment/kv-hidden-actions  | 隐藏期间动作时钟与事件  |
| experiment/kv-action-recovery | 多次换招及可见性恢复   |
| experiment/kv-frustum         | 相机视锥检测及提前采样  |
| experiment/kv-grace           | 视锥边缘延迟停采     |
| experiment/kv-return          | 直接、全身、双腿姿态恢复 |
| experiment/kv-support         | 近地支撑腿保护      |
| experiment/kv-resident        | 正式角色入口及批量开销  |
| experiment/kv-evaluation      | 减少重复动画图求值    |

我进一步读取了 `experiment/kv-evaluation` 分支提交 `3b8f407` 中保存的八份实验报告。

这一分支的最新实验报告已经达到 MOVE-75。

PlayMode

### 130/130

EditMode

### 32/32

.NET

### 20/20

来自 MOVE-71—75 历史报告，Unity 6000.7.0b11，复用 Linux 云端工程，并非本轮重新执行的测试。

不过，有一个非常重要的区别：

目前这些报告中的大部分优化仍属于隔离实验。正式角色的运行入口仍以常驻求值为对照，报告明确指出尚未将停采恢复策略全局接入生产代码。

因此，我们已经积累了大量可用于技术选型的实验依据，但尚不能认为可见性优化已经作为商业插件能力完成交付。

### 二、云端实验成果汇总

以下是本轮实际读取的研究报告及其主要贡献。

| 研究批次       | 已验证或研究的能力               |
| ---------- | ----------------------- |
| MOVE-36—40 | 离屏期间动作完成、取消、换招与暂停       |
| MOVE-41—45 | 多次动作替换、最新代次恢复、提前采样      |
| MOVE-46—50 | 视锥相交、相机运动预测             |
| MOVE-51—55 | 延迟停采、短暂出界保护             |
| MOVE-56—60 | 全身恢复、双腿恢复与批量求值          |
| MOVE-61—65 | 不等间隔更新、正式角色性能基准         |
| MOVE-66—70 | 支撑腿保护与集中完成压力测试          |
| MOVE-71—75 | 同速采样、重复 Evaluate、完成回调安全 |

我认为云端目前的研究方向是正确的，而且已经开始涉及商业级动画插件真正困难的部分：正确性、生命周期和性能之间的协调，而不只是动画能否播放。

### 第三部分：工业界技术参考

### 三、Unity 和 UE 如何处理动画可见性优化？

### 3.1 Unity Animator Culling

Unity 原生 Animator 提供三种裁剪模式。

| 模式                   | 行为                             |
| -------------------- | ------------------------------ |
| AlwaysAnimate        | 不因不可见而停止动画更新                   |
| CullUpdateTransforms | 不可见时停止重定向、IK 和 Transform 写入等处理 |
| CullCompletely       | 不可见时完全停止动画更新                   |

这是 Unity 已经提供的动画裁剪基础设施。Unity Editor

但我们的 KV 使用自行管理的 PlayableGraph、外部动作时钟以及结构化 Marker，因此不能直接假定设置 Animator 的 CullingMode 就能满足全部生命周期要求。

尤其需要验证手动 `Evaluate()`、动画事件、骨骼挂点、Root Motion 和外部采样之间的实际行为。

### 3.2 UE Visibility Based Anim Tick

UE 对动画更新与骨骼刷新进行了更加细致的划分。

| UE 模式                           | 不可见时的处理           |
| ------------------------------- | ----------------- |
| AlwaysTickPoseAndRefreshBones   | 正常更新              |
| AlwaysTickPose                  | 推进姿态逻辑，但不刷新骨骼     |
| OnlyTickMontagesWhenNotRendered | 仅推进 Montage 等指定部分 |
| OnlyTickPoseWhenRendered        | 停止普通姿态更新          |

此外还有播放 Montage 时继续刷新骨骼的模式。Epic Developer Community

这与我们当前 KV 研究的思想高度一致：

动画时间推进与骨骼姿态求值，可以具有不同的更新策略。

### 3.3 UE Animation Budget Allocator

UE 还有专门用于多角色动画性能控制的 Animation Budget Allocator。

它根据角色的重要程度和动画计算预算，动态调整动画更新频率与质量，而不是仅仅判断角色是否位于视野内。Epic Developer Community

这意味着 KV 的长期优化目标可以进一步发展为：

```text
Always Evaluate
        ↓
Visibility-based Evaluation
        ↓
Animation LOD
        ↓
Significance-based Scheduling
        ↓
Animation Budget Management
```

不过当前不需要立即实现全局动画预算调度器。

先证明单角色停采恢复正确，再验证多个角色集中恢复的性能，最后才适合进入全局预算管理。

### 第四部分：动画中断的分类

### 四、不能将所有中断都叫作 Stop

我建议 KV 正式区分以下八类行为。

| 中断类型               | 典型场景        | 是否结束播放实例 |
| ------------------ | ----------- | -------- |
| Pause              | 游戏暂停、独立动画暂停 | 否        |
| Cancel             | 攻击被闪避取消     | 是        |
| Replace            | 攻击替换为受击     | 旧实例结束    |
| Retarget           | 淡变过程中更换目标   | 取决于实例策略  |
| Restart            | 同一个动作重新开始   | 创建新播放代次  |
| Suspend Evaluation | 离屏暂停姿态求值    | 否        |
| Seek               | 外部定位动画时间    | 否        |
| Dispose            | 角色销毁、播放器释放  | 是        |

此前很多动画问题，本质上都是因为这些行为没有被明确区分。

例如角色离开摄像机视野，如果直接调用 `Stop()`，那么原本只需要暂停骨骼计算的优化，就变成了动作取消。

角色重新可见时，系统不得不重新创建动画实例、重置采样时间，甚至重复触发事件。

这显然不合理。

### 五、建立四种相互独立的生命周期

Gameplay Lifecycle

动作是否正在执行、完成或取消

Running / Completed / Cancelled

Playback Lifecycle

动画实例是否仍然拥有播放身份

Active / Fading / Released

Evaluation Lifecycle

当前是否进行姿态计算

Full / Reduced / Suspended

Resource Lifecycle

Playable 节点及图是否存在

Bound / Retained / Disposed

四类状态可以同时存在，不应使用一个巨型状态枚举描述所有组合。

例如一个离屏角色可以同时处于：

```text
Gameplay: Running
Playback: Active
Evaluation: Suspended
Resource: Bound
```

如果离屏期间攻击完成，则可以变为：

```text
Gameplay: Completed
Playback: Released
Evaluation: Suspended
Resource: Retained
```

重新入镜时，它应当显示当前待机、移动或新动作，而不是重新启动已经完成的攻击。

### 第五部分：动画过渡中断

### 六、A → B → C → D 的连续过渡问题

假设角色正在从跑步 A 切换至攻击 B。

B 尚未完全接管姿态时，角色受到攻击，立即进入受击 C；随后又进入倒地 D。

如果每次切换都建立一个新的嵌套 Mixer，就会逐渐形成这样的结构：

不断嵌套

高频中断可能导致图深度持续增长。

扁平化交接

保留实际权重，重新组织贡献节点。

我重新读取了 `experiment/kv-evaluation` 中的 [ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com)。

好消息是：现有 `BeginPoseFade()` 已经采用了第二种思路的基础实现。

它通过重新读取当前权重、压缩贡献节点以及限制旧来源剩余存活时间来处理过渡中断。

因此，KV 不需要为了实现高级中断而从零开发整个过渡执行器。

### 七、现有实现值得保留的一个重要策略

在新的过渡发生时，现有代码会限制旧来源的剩余生命周期：

T_{\\text{new}}=
\\min(T_{\\text{requested}},T_{\\text{remaining}})

也就是说，新的过渡可以缩短旧动画的剩余淡出时间，但不会无条件重新延长旧动画的生命周期。

这非常重要。

否则玩家每隔30ms切换一次动作，而淡出时间为120ms，每次又重新将所有旧动画延长至120ms，旧动画就可能长期无法退出。

### 交互实验：连续中断后的来源生命周期

### 高频动画中断 · 节点生命周期

限制旧来源寿命反复延长寿命

新动作请求间隔

30ms

过渡时长

120ms

观察时刻

120ms

当前示意存活节点数

### 5

简化生命周期模型，不是现有 ClipPlayback 的逐行仿真。实际节点还可能因零权重、所有权转移及其他条件提前释放。

不过现有策略仍然不能自动保证节点数量具有严格上限。

如果请求频率非常高，仍然可能在一次淡变期间引入很多有效贡献者。

因此，商业化 KV 后续还需要明确：

* 重复请求合并。

* 无贡献节点清理。

* 有效来源数量限制。

* 达到限制时的安全回退。

* 角色销毁时的完整资源释放。

### 第六部分：Playback Handle 与播放实例身份

### 八、同一个 ACD 不等于同一次动画播放

考虑连续两次播放同一攻击动画。

```text
ACD_QuickSlash

第一次播放：Instance 101
第二次播放：Instance 102
```

虽然两次播放引用同一个 ACD，但它们具有独立的采样时间、事件游标、取消状态和视觉生命周期。

如果某个延迟回调仍然持有 Instance 101 的控制权，就不能允许它停止 Instance 102。

这也是为什么商业级动画系统需要 Playback Handle。

### 候选句柄模型

```csharp
public readonly struct PlaybackHandle
{
    public readonly int OwnerId;
    public readonly uint Slot;
    public readonly ulong Generation;
}
```

这里的 `OwnerId` 用于区分播放器或图的所有权，`Slot` 用于定位运行实例，`Generation` 用于识别实例是否已经被替换。

实际工程未必需要采用这三个字段，但必须解决它们对应的问题。

| 情况          | 正确行为      |
| ----------- | --------- |
| 操作当前有效句柄    | 允许        |
| 操作已经取消的旧句柄  | 拒绝        |
| 操作已经被复用的节点  | 拒绝旧代次     |
| 操作另一个角色的句柄  | 拒绝        |
| 操作已销毁播放器的句柄 | 拒绝        |
| 重复取消        | 不重复产生终止事件 |

KV 现有 ActionClock 和 MarkedClipPlayer 已经具备部分代次管理思想。下一步应该提炼共同的生命周期约束，而不是再建设一套与现有机制无关的全新身份系统。

### 九、回调重入是非常重要的商业级能力

下面是一种真实的高频场景。

```csharp
player.Finished += result =>
{
    player.Play(nextAnimation);
};
```

旧动画完成回调正在执行时，用户立即启动新动画。

如果旧动画回调返回后，系统还按照原本的流程清理所有播放状态，就可能误删刚刚启动的新动画。

我重新核查了现有 `CharacterActionPlayer.Finish()`。

它确实已经考虑订阅者在 Finished 回调中启动另一个动作，或者直接销毁角色的情况。

旧终态先释放，然后派发完成通知，最后检查当前播放器是否仍然有效、是否已经有新动作接管，再决定是否恢复移动。

这项已有能力应该成为未来 KV 的正式回归契约。

尤其是 MOVE-71—75 的求值优化，不能为了减少 `Evaluate()` 次数，就跨越回调边界合并旧状态与新状态。

### 第七部分：Visibility Optimization 的核心设计

### 十、不可见时究竟可以停止什么？

我建议将动画更新进一步拆解。

| 更新环节                     | 离屏时是否可以跳过            |
| ------------------------ | -------------------- |
| ActionClock              | 通常不可以                |
| Gameplay 事件跨越            | 通常不可以                |
| 逻辑 Marker Cursor         | 通常不可以                |
| 动作完成与取消                  | 不可以                  |
| 外部 Motion / KCC          | 不应由 KV 可见性决定         |
| 最新播放计划与代次                | 必须保留                 |
| Mixer 姿态求值               | 可以按策略跳过              |
| 骨骼 Transform 写入          | 可以按策略跳过              |
| Foot IK                  | 无关键依赖时可以             |
| Cloth / Secondary Motion | 需要独立恢复策略             |
| 骨骼驱动碰撞体                  | 有 Gameplay 依赖时不能随意跳过 |

最后一项尤其值得注意。

假设未来 ARPG 的武器攻击判定依赖剑刃骨骼的世界坐标。

如果敌人离屏后停止骨骼求值，虽然 ActionClock 正常推进，但剑刃位置可能仍然停留在旧姿态。

这会导致攻击轨迹错误。

因此，不可见不等于不重要。

可见性优化必须考虑这个动画节点是否仍然被其他业务系统消费。

### 十一、推荐建立 Pose Demand

除了 Visibility Provider，我建议 KV 额外提供姿态需求机制。

例如：

```text
Pose Demand
├── Rendering
├── Weapon Attachment
├── Gameplay Hit Detection
├── Root Motion
├── IK Target
├── Interaction Alignment
└── External Consumer
```

当某个系统正在消费实时骨骼姿态时，它可以向 KV 声明对应需求。

KV 再综合决定是否允许暂停姿态求值。

这里不需要让 KV 知道 ARPG 的攻击系统究竟如何工作。

它只需要提供通用的姿态需求接口。

### 实际场景判定

| 场景         | 推荐处理            |
| ---------- | --------------- |
| 离屏待机 NPC   | 允许停采            |
| 离屏普通移动敌人   | 允许停采，但保留运动与必要逻辑 |
| 正在执行骨骼驱动攻击 | 保持所需姿态计算        |
| 正在进行双人演出   | 默认保持关键姿态        |
| 纯装饰性远处生物   | 可以降频            |
| 可见性来源不可靠   | 保持正常求值          |

如果未来能够直接通过 ACD 烘焙攻击轨迹，使 Gameplay 不依赖每帧完整骨骼姿态，那么还可以进一步释放优化空间。

但这属于运动数据和攻击判定的独立研究，不能直接认为所有动作都已满足这个条件。

### 第八部分：云端离屏实验分析

### 十二、离屏期间继续推进逻辑时间

MOVE-36—40 已经通过实际实验验证了一条非常重要的技术路线。

角色在96个采样帧中离屏24帧。

### 隐藏期间跳过姿态求值

持续求值

### 96

离屏停采

### 72

求值次数减少

### 25%

姿态求值

仅继续逻辑

实验中不同策略的事件时间线逐帧一致。25%是求值次数的减少比例，不是实际整帧CPU耗时的下降比例。

这证明了在受控条件下，我们确实可以：

继续推进动作时间、处理 Marker、完成攻击或替换动作，同时跳过隐藏期间的骨骼姿态求值。

我建议将这一点升级为未来 KV 的核心架构方向。

但当前正式 `ActionKineVanceBinding.TryAdvance()` 仍然同时承担逻辑推进与姿态采样。因此，不能只是让外部在不可见时停止调用 `Advance()`。

必须建立明确的逻辑推进与求值分离机制。

### 第九部分：可见性检测策略

### 十三、Renderer.isVisible 是否足够？

Unity 的 `Renderer.isVisible` 可以作为一种可见性来源，但它可能受到其他摄像机、编辑器 Scene View 及渲染需求影响，不一定等同于玩家当前是否能够看见角色。Scripting API: Renderer.isVisible

而 `GeometryUtility.TestPlanesAABB()` 可以直接检测角色包围盒是否与相机视锥相交，但它属于保守检测，可能产生假阳性，也不等同于遮挡检测。Scripting API: GeometryUtility.TestPlanesAABB

因此我建议 KV 不写死某一种检测方式，而是允许项目提供自己的可见性策略。

| 可见性来源               | 建议用途         |
| ------------------- | ------------ |
| Renderer Visibility | 简单项目和快速接入    |
| Camera Frustum      | 可控的视锥实验与正式检测 |
| Distance            | 动画 LOD       |
| Occlusion           | 后续独立优化       |
| External Provider   | 项目自定义        |
| Always Evaluate     | 安全默认与回退      |

还必须考虑多摄像机、分屏、反射、阴影以及武器和服装超出角色本体包围盒的情况。

例如角色本体已经位于视锥外，但手中的长枪仍然出现在画面边缘。

如果包围盒只使用角色胶囊体范围，就可能过早停止求值。

### 十四、提前采样是否值得采用？

MOVE-46—50 已经研究了相机运动预测。

其中基于前两帧位置进行匀速外推，在构造的四次入镜中：

正确预测

### 1 次

漏判

### 3 次

额外误报

### 2 次

这些数字不能用于推断真实游戏的预测准确率，但足以说明简单匀速预测并不可靠。

特别是玩家瞬间转动摄像机、锁敌切换视角、镜头拉近拉远时，下一帧的可见性很难根据前两帧位置准确推算。

我的建议是：

优先采用保守范围与短暂宽限，再将预测作为可选增强。

可以考虑在实际相机视锥之外，建立一个略微扩大的动画预采样范围。

A：可见，正常采样；B：预采样区域，允许提前恢复；C：离屏，满足条件后停采。为候选空间策略示意，尚未进行云端对照实验。

这样即使无法准确预测下一帧，也有机会在角色真正进入画面前更新它的姿态。

### 第十部分：Grace Period · 延迟停采

### 十五、为什么不应该一出视野就立即停止求值？

角色位于视锥边缘时，可能连续发生：

```text
可见 → 不可见 → 可见 → 不可见 → 可见
```

如果每次不可见都立即停止求值，每次重新可见都启动姿态恢复过渡，就可能比持续播放更加突兀。

MOVE-51—55 已经对此进行了实际测试。

| 策略   | 求值次数减少 | 短暂离屏后的最大角差 |
| ---- | ------ | ---------- |
| 立即停采 | 21.9%  | 14.24°     |
| 宽限1帧 | 15.6%  | 0°         |
| 宽限2帧 | 12.5%  | 0°         |
| 宽限4帧 | 8.3%   | 0°         |

这里的角差取报告中第73帧、短暂离屏后的观测值，并不代表整个测试过程中所有姿态误差均为零。

从这组实验来看，短暂宽限具有非常明确的价值。

### 十六、宽限应该按帧配置还是按时间配置？

后续 MOVE-56—60 又进一步比较了两种方式。

| 采样频率  | 1帧宽限实际时长 |
| ----- | -------- |
| 30Hz  | 33.33ms  |
| 60Hz  | 16.67ms  |
| 120Hz | 8.33ms   |

如果使用固定帧数，那么不同设备上的动画优化行为会产生变化。

实际实验中，对于约33ms的离屏时间，固定一帧宽限在30、60、120Hz下，全身恢复组的最大角差分别为0°、12°、12.73°；固定1/30秒宽限则均为0°。

因此我建议正式选型：

使用明确的实际时间宽限，不采用固定帧数作为默认配置。

候选宽限值为33ms，正式产品仍需允许调整。

另外，宽限时间应具有独立、单调的时间来源。即使游戏进入暂停，摄像机仍可能移动，所以可见性状态与动作逻辑时间不能完全绑定。

### 第十一部分：离屏恢复的真正难题

### 十七、为什么恢复时不一定需要 CrossFade？

直觉上，角色离屏时间越长，重新出现时就越应该使用平滑过渡。

但实际云端数据给出了不同的结论。

假设角色离屏时正在准备攻击。

当角色重新可见时，动作逻辑已经进入挥刀阶段。

如果此时仍然从离屏前保存的准备姿态缓慢过渡，就会发生：

* 攻击逻辑已经命中。

* 手部姿态尚未到达挥刀位置。

* 武器、特效和敌人受击反馈出现错位。

也就是说：

为了避免视觉跳变而保留过期姿态，可能比直接同步当前姿态更加错误。

这是目前云端研究中我认为最重要的发现之一。

### 十八、直接同步、全身恢复与双腿恢复

MOVE-56—60 的实际报告比较了三种方案。

离屏267ms · 全身混合最大角差

### 99.07°

离屏400ms · 全身混合最大角差

### 107.05°

30Hz实验，第二次入镜首帧相对于持续求值参考姿态的最大局部骨骼角差。直接同步的相邻记录仍可能出现较大位置变化。

进一步的 MOVE-61—65 实验还测量了攻击手部世界位置误差。

| 采样频率  | 全身恢复右手偏差 | 仅双腿恢复右手偏差 |
| ----- | -------- | --------- |
| 30Hz  | 84.22cm  | 0.00cm    |
| 60Hz  | 81.81cm  | 0.00cm    |
| 120Hz | 84.16cm  | 0.00cm    |

在这组测试中，角色根固定，骨盆和上身直接同步，仅双腿执行恢复过渡。

实验说明，全身恢复可能严重影响攻击手的位置，而分身体区域恢复能够降低这种影响。

但是，仅双腿恢复也并非最终答案。

### 十九、支撑腿应该优先保持正确状态

MOVE-66—70 又继续研究了近地脚的恢复误差。

双腿恢复策略下，目标近地脚趾相对于持续组的最大水平位置偏差。实验使用固定根移动速度，并未建立真实物理接触判定。

实验发现，如果采用近地腿直接同步、另一条腿继续短过渡的方式，目标近地脚趾可以保持在持续采样参考位置1mm以内。

这一结果非常有价值，但需要避免过度解读。

它证明的是：让关键支撑腿直接同步可以减少相对于正确参考姿态的偏差。

它尚未证明真实地面上的脚底完全不会滑动，也没有证明自动识别支撑腿一定可靠。

### 推荐恢复策略

概念示意。上身保持当前动作时序，可信支撑腿直接同步，只有满足条件的非支撑腿允许短时过渡。

我建议暂时将支撑腿保护设为实验性增强，而不是默认恢复策略。

### 第十二部分：正式恢复策略选型

### 二十、Visibility Recovery Resolver

基于目前的实验结果，我建议使用以下决策流程。

```mermaid
flowchart TD
    A[角色重新可见] --> B{是否真正停止过求值}
    B -->|否| C[继续正常采样]
    B -->|是| D{是否跨代次、取消或暂停}
    D -->|是| E[直接同步最新合法状态]
    D -->|否| F{是否存在关键姿态需求}
    F -->|是| E
    F -->|否| G{是否允许局部恢复}
    G -->|否| E
    G -->|是| H{是否具有可信接触信息}
    H -->|否| E
    H -->|是| I[支撑腿直接同步并尝试局部过渡]
```

正式策略优先级如下。

| 优先级 | 恢复策略                           | 采用建议  |
| --- | ------------------------------ | ----- |
| 1   | Latest State Direct Sync       | 默认候选  |
| 2   | Pre-sampled Direct Sync        | 可选优化  |
| 3   | Same-generation Regional Blend | 受控实验  |
| 4   | Support-aware Regional Blend   | 后续实验  |
| 5   | Full-body Stale Pose Blend     | 不作为默认 |

其中 Latest State 指当前有效播放计划、当前动作进度、当前 Mixer 参数、当前相位及当前遮罩状态。

不能只保存一个旧 ClipTime，然后在角色重新可见时恢复旧时间。

### 二十一、恢复过程不能补播所有隐藏姿态

假设角色离屏1秒，正常动画采样频率为60Hz。

重新入镜时不应该一次性补做此前跳过的60次姿态求值。

否则大量敌人重新可见时，就会产生严重的 CPU 峰值。

正确思路是：

在离屏期间维护最新逻辑状态；重新可见时直接按照当前有效状态采样一次。

对于依赖历史姿态的程序化 IK、布料和惯性求解器，则需要提供独立的 Reset、Warm-up 或历史失效处理策略。

### 第十三部分：Evaluation 优化与重复求值

### 二十二、云端最新 MOVE-71—75 到底解决了什么？

这是目前非常值得继续开发的一项优化。

现有 `CharacterActionPlayer.SampleMovement()` 在正常速度模式中，先调用：

```csharp
SetSpeedBlend(...);
```

随后又调用：

```csharp
SampleSpeedBlendPhase(...);
```

两者都可能执行一次 `PlayableGraph.Evaluate(0)`。

而 Unity 的 `PlayableGraph.Evaluate()` 会求值图中的输出及相连的 Playable，因此零时间增量并不代表零计算成本。Unity Docs

### 云端实验结果

| 操作场景       | 原有求值次数 | 同速优化实验 |
| ---------- | ------ | ------ |
| 自然完成后恢复移动  | 3      | 2      |
| 取消后恢复移动    | 3      | 2      |
| 完成回调中接招后恢复 | 2      | 1      |
| 同相位重新采样    | 2      | 1      |
| 改变相位、速度不变  | 2      | 1      |
| 速度发生变化     | 2      | 2      |

这些结果已经说明，现有播放器存在可以减少的重复求值。

但有一个非常重要的反例：

速度不变，绝不代表动画姿态不变。

因为步态相位仍然在推进。

云端故障注入实验故意降低相位更新时间，结果出现了非常明显的足部误差。

而在合并权重与时间更新、只进行一次求值的实验中，与分步求值相比，双手及双脚偏差均小于1mm。

这给出了下一阶段的明确优化方向。

### 二十三、推荐采用 Dirty Tracking，而不是简单检查速度是否变化

不同类型的动画更新应该拥有独立的变更标记。

| Dirty Flag          | 触发原因           |
| ------------------- | -------------- |
| TopologyDirty       | 图结构、节点或连接变化    |
| WeightDirty         | Mixer 权重改变     |
| TimeDirty           | Clip 采样时间或相位改变 |
| LayerDirty          | 遮罩及层权重变化       |
| TransitionDirty     | 淡变进度改变         |
| PoseProcessorDirty  | IK 等后处理输入变化    |
| ExternalDemandDirty | 外部系统要求刷新姿态     |

例如角色恒定速度向前奔跑：

```text
TopologyDirty   = false
WeightDirty     = false
TimeDirty       = true
TransitionDirty = false
```

这时可以避免重复计算静态权重，但必须更新动画采样时间。

最终只需要提交本次变化并执行必要的求值。

### 二十四、建立明确的动画更新事务

Prepare

读取有效参数与播放计划

Resolve

计算目标权重、相位与采样时间

Commit

将变更统一写入 PlayableGraph

Evaluate

执行必要姿态求值

Publish

更新姿态版本及消费结果

但是这里不能规定所有 KV API 都必须延迟到帧末才能生效。

商业插件应保留两种明确的调用语义。

| API 模式    | 行为            |
| --------- | ------------- |
| Immediate | 调用后立即得到更新姿态   |
| Batched   | 批量提交若干变化后统一求值 |

例如已有 `SetSpeedBlend()` 的立即生效行为，应当保持兼容。

未来可以额外提供批量更新入口，而不是悄悄修改所有现有 API 的语义。

### 第十四部分：性能优化到底还能深入到什么程度？

### 二十五、当前多角色实验数据

MOVE-56—60 对多个独立 Animator 的常驻图进行了批量采样。

这个结果表明，在隔离图采样场景下，20个角色一次批量采样的中位耗时约为1.01ms。

但 MOVE-66—70 测量真实 RobotExpressive 入口的集中动作完成及移动恢复时，得到另一组数据。

| 角色数量 | 总耗时中位数  | 峰值       |
| ---- | ------- | -------- |
| 1    | 0.225ms | 1.266ms  |
| 10   | 2.919ms | 4.545ms  |
| 20   | 7.334ms | 10.064ms |

两组测量范围不同，不能直接比较为某个优化的提升倍数。

不过它们共同揭示出：

真正需要关注的不只是单次动画求值成本，还有动作集中完成、回调、移动恢复、图绑定和多角色同时入镜产生的性能长尾。

### 二十六、为什么不能只优化平均帧耗时？

假设100个敌人位于一个战斗区域。

玩家转动摄像机，50个角色同时重新可见。如果所有角色在同一帧执行姿态恢复、节点重新绑定和 IK 初始化，就可能产生单帧 CPU 峰值。

因此未来建议记录：

| 性能指标                 | 意义      |
| -------------------- | ------- |
| Median               | 常规开销    |
| P95 / P99            | 高负载帧及长尾 |
| Max                  | 极端性能峰值  |
| Evaluation Count     | 实际求值次数  |
| Active Playables     | 活跃图节点   |
| Graph Mutation Count | 图结构修改次数 |
| GC Alloc             | 托管内存分配  |
| Native Memory        | 原生资源成本  |

值得注意的是，云端报告已经发现 `GC.GetAllocatedBytesForCurrentThread()` 在主动分配64KiB的校准实验中仍然返回零。

因此此前的零分配读数不能作为 KV 已经实现零 GC 的证据。

这项测试方法需要修正，正式性能验收应使用能够可靠记录分配的 Profiler 环境。

### 第十五部分：动画预算系统的未来设计

### 二十七、从可见性优化升级为 Animation LOD

我建议 KV 将未来动画质量级别设计为可选策略，而不是固定的角色等级。

| 级别    | 候选求值策略        |
| ----- | ------------- |
| LOD 0 | 正常每帧求值、完整姿态处理 |
| LOD 1 | 正常求值，减少可选后处理  |
| LOD 2 | 降低姿态采样频率      |
| LOD 3 | 离屏停采，保持必要逻辑   |
| LOD 4 | 极低成本表现代理或外部管理 |

实际是否使用60Hz、30Hz或15Hz，应该由游戏需求、动作重要性和目标平台决定。

不能直接认为远处角色一定可以降频。

一个距离较远、正在释放大范围攻击的 Boss，可能比玩家身旁的一名待机 NPC 更需要高质量动画。

### 二十八、候选性能预算估算工具

MOVE-51—55 报告给出了隔离实验的三个阶段耗时中位数：

* 可见性检测：0.64μs。

* 姿态采样：59.03μs。

* 骨骼恢复插值：7.49μs。

我们可以用这些历史数据建立简单的成本估算模型。

C\\approx N(C_v+SC_s+FC_r)

其中 是角色数量， 是当帧实际采样比例， 是恢复插值比例。

### KV Animation Budget · 成本估算台

角色数量

50

本帧姿态采样比例

40

%

恢复插值角色比例

10

%

单角色采样成本假设

59.03μs

持续求值估算

### 2.95ms

选择性求值估算

### 1.25ms

可见性检测

0.032ms

姿态求值

1.181ms

恢复插值

0.037ms

理论串行成本估算，采用历史隔离实验数据。未包含真实游戏逻辑、事件、图重建、蒙皮渲染、其他线程及性能长尾，不能作为实际平台性能承诺。

未来 KV 可以进一步拥有可视化动画预算监控窗口。

但当前阶段最重要的仍然是消除重复计算和验证停采恢复，而不是过早建设复杂的全局调度框架。

### 第十六部分：高级中断技术 Inertialization

### 二十九、还有没有比不断混合旧动画更好的方式？

有。

《Gears of War 4》的开发团队在 GDC 2018 分享了 Inertialization 动画过渡技术。

传统 CrossFade 需要继续计算旧动画和新动画，而 Inertialization 将部分过渡处理转化为姿态差异的衰减补偿，从而减少持续求值旧动画的必要性。gdcvault.com

其基本思想是：

P_{output}(t)=P_{target}(t)+Offset(t)

过渡发生时，记录当前姿态与目标姿态之间的差异，并结合速度信息构造逐渐消失的补偿。

对于旋转，需要采用适合四元数及旋转空间的处理，不能简单进行欧拉角相减。

| 技术              | 旧动画持续求值    | 需要姿态历史      |
| --------------- | ---------- | ----------- |
| CrossFade       | 通常需要       | 不一定         |
| Hold Pose Blend | 不需要持续推进旧动画 | 需要保存姿态      |
| Inertialization | 可以不再求值旧动画  | 需要可靠姿态及速度信息 |

这项技术非常适合 KV 未来的高级过渡研究，也可能帮助解决频繁中断时的节点数量和计算成本问题。

但是它并不天然适合所有离屏恢复。

如果角色已经很久没有求值，保存的骨骼姿态与速度历史已经过期，此时直接使用惯性补偿，可能会重新引入陈旧运动趋势。

因此未来必须有 Pose History Validity（姿态历史有效性）判断。

真正的 Inertialization 数学推导及实现比较，留在 LMX-09 深入展开。

### 第十七部分：KV 运行时架构更新

### 三十、我建议逐步形成以下运行时结构

Playback Control

Play、Cancel、Replace、Restart、Handle

Logical Playback State

有效代次、动作时间、事件游标、Mixer 参数及相位

Evaluation Policy

可见性、重要性、姿态需求与宽限

Transition Runtime

当前权重、有效来源与恢复策略

Graph Commit & Evaluation

更新合并、Dirty Tracking、图求值

Pose Processing & Output

IK、局部恢复、惯性补偿、骨骼输出

逻辑职责图。现在不要求为每一个模块新建独立管理器、程序集或框架。

我尤其建议保持：

同一个 Animator 的正式动画输出由明确的图所有者管理。

因为 Unity 的 `DestroySubgraph()` 会递归销毁对应输入子图，错误地共享和释放图节点可能产生隐蔽的所有权问题。Unity Docs

未来即使加入节点池，也应该先验证所有权、复用代次、连接关系以及资源释放，再追求节点创建次数的减少。

### 第十八部分：下一阶段云端开发选型

### 三十一、我认为现在应该停止无休止增加隔离实验

从 MOVE-36 到 MOVE-75，已经进行了40个编号的相关研究与开发任务。

这些实验覆盖范围相当广泛。

现在最有价值的工作，不是继续增加十几种不同的恢复方式，而是从现有证据中选择一套保守、可验证、可回退的生产方案。

### 建议新增正式施工专项：KV-EVAL Foundation

| 工作包   | 开发内容                 |
| ----- | -------------------- |
| EV-01 | 逻辑推进与姿态求值解耦          |
| EV-02 | 批量提交与重复 Evaluate 优化  |
| EV-03 | 播放代次与恢复快照            |
| EV-04 | 可见性 Provider 与实际时间宽限 |
| EV-05 | 最新状态直接恢复             |
| EV-06 | 姿态需求与强制求值机制          |
| EV-07 | 多角色回归及真实性能验证         |
| EV-08 | 可选局部恢复策略             |

其中 EV-01—EV-07 可以构成第一版完整能力。

EV-08 不应该成为第一版生产接入的阻塞条件。

### 三十二、正式选型判定

| 功能              | 我的推荐           |
| --------------- | -------------- |
| 默认常驻求值          | 保留             |
| 同速重复求值优化        | 优先接入验证         |
| 离屏继续动作逻辑        | 采用             |
| 时间宽限            | 采用，33ms作为初始实验值 |
| 最新状态直接同步        | 优先采用           |
| 全身旧姿态恢复         | 不作为默认          |
| 双腿恢复            | 可选实验           |
| 近地支撑腿保护         | 可选实验           |
| 相机线性预测          | 暂不作为默认         |
| 动画 LOD          | 后续建设           |
| 全局动画预算管理        | 后续建设           |
| Inertialization | LMX-09专项       |

这与目前云端仓库中的 [MOVE-65 接入契约草案](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Docs/Testing/ResidentEntry/Contract.md?utm_source=chatgpt.com) 的保守接入路线基本一致。

我进一步强调姿态消费者需求、批量更新契约和性能长尾验收。

### 第十九部分：策划向能力总结

### DCS-LMX05 · 动画生命周期与性能控制

| 编号   | 策划及插件使用者能力        | 解决的问题          |
| ---- | ----------------- | -------------- |
| DC01 | 动画过渡途中切换其他动作      | 连续操作产生硬切       |
| DC02 | 同一动画独立重播          | 重复攻击姿态回弹       |
| DC03 | 角色离屏仍正常完成动作       | 离开摄像机导致行为冻结    |
| DC04 | 离屏期间正常取消及替换动作     | 入镜后错误播放旧动作     |
| DC05 | 配置动画可见性优化         | 大量角色增加 CPU 开销  |
| DC06 | 配置短暂离屏宽限          | 视锥边缘反复恢复       |
| DC07 | 配置关键角色强制求值        | Boss、演出、攻击姿态失真 |
| DC08 | 查看动画求值频率          | 无法定位性能问题       |
| DC09 | 查看旧播放实例的退出状态      | 动作残留、节点持续增长    |
| DC10 | 配置独立动画质量策略        | 所有角色使用同等更新成本   |
| DC11 | 实时查看恢复策略及原因       | 入镜姿态异常无法定位     |
| DC12 | 兼容 Gameplay 暂停及恢复 | 暂停和可见性相互冲突     |

### 三十三、商业插件用户的实际制作案例

未来使用者可以针对不同角色配置优化策略。

| 角色类型    | 推荐配置            |
| ------- | --------------- |
| 玩家角色    | 默认完整求值          |
| 近战 Boss | 高优先级，关键动作强制姿态刷新 |
| 普通敌人    | 可见性优化与短暂宽限      |
| 远处 NPC  | 可选降低采样频率        |
| 剧情双人演出  | 强制关键姿态，禁止不安全停采  |
| 环境装饰生物  | 激进程度可配置的表现优化    |

所有这些角色都使用同一套 KV Runtime。

无需因为远处 NPC 和玩家角色的动画性能需求不同，就为它们分别开发不同的动画播放器。

### 第二十部分：未来 Runtime Debugger

KineVance · Evaluation Monitor

概念原型

已注册角色

### 48

当帧求值

### 21

离屏停采

### 23

强制姿态需求

### 4

选中角色：Enemy_017

| Visibility        | Hidden            |
| ----------------- | ----------------- |
| Evaluation        | Suspended         |
| Action Generation | 125               |
| Action Progress   | 68%               |
| Last Pose Age     | 420ms             |
| Recovery Policy   | Direct Sync       |
| Graph Ownership   | Valid             |
| Pending Pose      | Latest Generation |

所有面板数据均为假设性的设计示例，并非当前云端实时性能数据。

这个监控器的价值不仅是显示 FPS。

它应该能够告诉开发者：

为什么某个角色没有进行姿态求值，为什么另一个角色即使离屏仍然必须计算骨骼，以及当角色重新可见时系统最终采用了哪种恢复策略。

### 第二十一部分：工程验收标准

LMX-05 · 生产接入验收矩阵

本次没有重新执行这些生产级验收。

### 0/18

LIFE-AT01 · 重复播放

同一个播放请求不会无意义重置时间。

LIFE-AT02 · 旧句柄隔离

旧实例不能控制新代次。

LIFE-AT03 · 连续中断

高频A→B→C→D切换不会产生无控制的图增长。

LIFE-AT04 · 回调重入

Finished回调启动新动作后，旧清理不会覆盖新动作。

LIFE-AT05 · 所有权释放

销毁、停用及重绑后不存在残留图。

VIS-AT01 · 离屏完成

动作逻辑、Marker与完成事件正常交付。

VIS-AT02 · 离屏换招

重新入镜时只显示最新有效动作。

VIS-AT03 · 暂停重叠

游戏暂停与可见性变化不会重复推进时钟。

VIS-AT04 · 时间宽限

30、60、120Hz使用相同时间语义。

VIS-AT05 · 关键姿态需求

骨骼消费者可以阻止不安全停采。

VIS-AT06 · 多相机

多相机可见性及不可靠数据正确回退。

VIS-AT07 · 恢复品质

攻击手、支撑脚及动作时间误差满足约定指标。

PERF-AT01 · 合并求值

权重与时间合并后姿态与原路径等价。

PERF-AT02 · 恒速推进

恒定速度下步态相位不会停止更新。

PERF-AT03 · 性能长尾

多角色同时完成动作及入镜时测量P95、P99和峰值。

PERF-AT04 · 真实分配

使用经过校准的工具测量托管与原生资源成本。

PERF-AT05 · 回退开关

关闭优化后能够恢复正常常驻求值。

PERF-AT06 · 设备验收

在正式构建及目标设备上验证实际收益。

复制生产验收清单

历史实验已经提供了其中若干项目的局部证据，但必须在正式生产入口重新验证，才能将对应验收项标记为完成。

### 第二十二部分：本轮候选技术决议

### LMX-R157—R166 · 生命周期与中断

| 编号   | 候选决议                                         |
| ---- | -------------------------------------------- |
| R157 | 区分暂停、取消、替换、重播与停采                             |
| R158 | Gameplay、Playback、Evaluation、Resource 生命周期分离 |
| R159 | 播放实例具有独立身份                                   |
| R160 | 旧代次不得修改新实例                                   |
| R161 | 过渡中断保留实际有效权重                                 |
| R162 | 避免无控制的嵌套过渡图                                  |
| R163 | 新过渡不无条件延长旧来源寿命                               |
| R164 | 活跃来源具有资源约束及释放策略                              |
| R165 | 回调返回后重新验证当前所有权                               |
| R166 | 播放图释放及节点复用必须遵守所有权契约                          |

### LMX-R167—R176 · 可见性与恢复

| 编号   | 候选决议                    |
| ---- | ----------------------- |
| R167 | 可见性不能决定 Gameplay 动作是否结束 |
| R168 | 逻辑时间与姿态求值允许独立推进         |
| R169 | 可见性优化采用外部 Provider      |
| R170 | 支持关键姿态需求及强制求值           |
| R171 | 多相机及不可靠可见性使用保守策略        |
| R172 | 停采宽限使用明确时间单位            |
| R173 | 保存最新有效播放与采样快照           |
| R174 | 跨代次、取消、暂停优先直接同步         |
| R175 | 不补播离屏期间全部骨骼姿态           |
| R176 | 局部恢复与支撑腿保护作为可选增强        |

### LMX-R177—R186 · 求值优化与工程质量

| 编号   | 候选决议                  |
| ---- | --------------------- |
| R177 | 权重、采样时间、遮罩与过渡具有独立变更检测 |
| R178 | 恒定速度不能作为停止相位更新的依据     |
| R179 | 支持显式批量提交与统一求值         |
| R180 | 保留已有立即生效API的行为契约      |
| R181 | 求值合并不得跨越不安全的回调边界      |
| R182 | 姿态历史具有有效性判断           |
| R183 | 性能优化必须测量多角色及极端帧长尾     |
| R184 | 分配测量工具必须经过有效性校准       |
| R185 | 可见性优化具备关闭及安全回退能力      |
| R186 | 正式启用优化前完成生产入口及设备验收    |

此前累计

### 156

本轮新增

### 30

LMX累计决议

### 186

### 第二十三部分：研究总体进度

KV-LMX 专项研究

### 6 / 12

### 50%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 中断、生命周期与可见性优化

LMX-06 · Start、Stop、Restart

LMX-07 · Quick Turn、Pivot、Turn In Place

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器、性能与验收

### 下一章 · LMX-06：Start、Stop、Restart 专用动画处理

下一章将正式回到高级 Locomotion 的实际表现问题，研究：

| 技术                    | 实际解决的问题       |
| --------------------- | ------------- |
| Start Animation       | 从静止进入走跑       |
| Stop Animation        | 自然制动与收步       |
| Restart Animation     | 尚未停止时重新发力     |
| Entry Selection       | 选择当前姿态兼容的入口   |
| Acceleration Matching | 起步动作与加速过程协调   |
| Braking Matching      | 停止动画与真实制动协调   |
| Transition Commitment | 避免每帧反复重启起停    |
| Cycle Handoff         | 起步结束后自然接入循环   |
| No-asset Fallback     | 缺少专用起停素材时正常工作 |
| Interrupted Stop      | 急停过程中再次输入移动   |

届时将重点结合已有的 MOVE-21—25 起步相位实验，而不是继续单纯通过延长 CrossFade 解决急停重启问题。

### 本轮最终判断

我认为目前云端进行的可见性、动作中断和重复求值研究，已经不仅仅是针对 ARPG 的局部性能优化。

它们可以进一步独立为商业级 KV 插件的重要基础能力：

KineVance Evaluation & Lifecycle System（KV-ELS）

建议暂时将其作为 KV Core 的运行时专项，而不是另起一条庞大的理论研究主线。

现阶段最值得做的是将已有实验成果收敛成可选的正式生产路径：

默认常驻求值 → 合并重复求值 → 安全停采 → 最新状态恢复 → 可选高级优化。

本轮实际读取了 GitHub 中八份 MOVE-36—75 实验报告、正式接入契约草案及相关 Runtime 源码，并参考 Unity、UE 官方文档与 GDC 技术资料。没有访问尚未推送的云端工作区，也没有重新执行测试或修改代码。当前仍存在正式停采路径未充分验收、目标设备性能未知、内存测量口径不足，以及真实地面接触验证不完整等问题。

另外，修正此前 LMX-03 的一处表述：独立 Idle 时钟是合理的技术方向，但此前读取的历史记录不足以证明你视频中的待机呼吸冻结现象已经被准确复现和定位，不应将其当作已确认的生产 Bug。

本章的核心工程原则可以正式概括为：

允许动画姿态计算暂时停止，但不能因此破坏动画时间、事件、播放所有权和当前动作的正确性。

思考了 50s

### LMX-06 · Start、Run、Stop、Restart 与连续移动动画

Locomotion Transition · Movement Response · Gait Handoff

KV-LMX 主线研究进度 · 本轮目标

### 7 / 12

### 58.3%

继承 LMX-R001—R186，本轮新增决议从 R187 开始。KV-ELS 可见性与求值优化专项暂时悬置，不阻塞主线研究。

我赞成现在将研究重心重新放回动画表现。

云端已经积累了大量关于动画稳定性、生命周期、可见性及求值效率的实验。接下来，我们需要更加关注玩家真正能够感受到的东西：

角色如何起步、发力、奔跑、转身、制动、重新发力，以及这些动作如何在玩家持续改变操作意图时自然地连接起来。

不能让 KV 最终成为一个性能优秀、测试充分，却只能生硬切换 Idle 和 Run 的动画播放器。

### 一、我们最终希望实现怎样的 Locomotion？

运动过程示意：起停需要表达真实的重心变化，而不是仅仅逐渐增加或减少跑步动画的权重。

完整的高级移动表现应该包含以下动作族。

| 动作族             | 表现功能                 |
| --------------- | -------------------- |
| Idle            | 稳定站立、呼吸、重心调整         |
| Start           | 从静止进入运动              |
| Cycle           | 持续走路、奔跑、冲刺           |
| Moving Turn     | 移动中的连续弧线转向           |
| Quick Turn      | 较快速的大角度改向            |
| Pivot           | 支撑、制动、蹬地并改变运动方向      |
| Stop            | 收步、减速、恢复平衡           |
| Restart         | 尚未完全停止时重新发力          |
| Turn In Place   | 静止状态下调整朝向            |
| Gait Transition | Walk、Run、Sprint之间的衔接 |

这些动作族不要求每个角色全部具备。

轻型忍者、重甲骑士、四足怪物以及漂浮生物，可以拥有完全不同的移动表现能力集合。

### 第二部分：值得直接观看的 Locomotion 动画演示

### 二、公开技术演示与实际游戏参考

这次我专门寻找了包含起步、停止、转向及连续动作衔接的演示，而不仅是静态技术文档。

![REPLIK - DEMO by Goeddy](https://images.openai.com/static-rsc-4/2JFF-Bqwbtf8nQyQxXjiEi2GaIjjZstdWcourtfyK4CfVsBom8nYTf_5cyxtqV9ZerxUuv2syC63KdVHKoPBd_pF4CYXhRbzJ84rHQqWYd23FXJkdjVolucAU6ZWvEOsjm5RsFPx-v_4CavKCvUsxDwZ4kuaO5tHpLg2P1EonOP85_Te5PzF_ybnuWGgql2L?purpose=fullsize)

01 · RPG Locomotion + Sword Combat

非常贴合我们当前 ARPG 的研究方向。作者明确展示了起步、原地转身、停止与剑术动作的结合。

[观看完整技术演示](https://vimeo.com/768551320?utm_source=chatgpt.com) · [技术作品说明](https://vborovik.artstation.com/projects/29Q80J?utm_source=chatgpt.com) Videos & Movies on Vimeo +1

![Adapting Lyra animation to your UE5 game - Unreal Engine](https://images.openai.com/static-rsc-4/dHGrc5Wjjygd0NWjkBE7GVueFLBGabufzAyA40Ot0UhhaoEQQNt-Mf0rURA7eX8l8UTe_a0ZOA3pjdt9eCIVuQe0C86my2Hih4uwD7UsJ8Wj0EvF8_rpPqJazHkXROr2rmSLiwdBnM-P6vW8FGXdqP1bP2OQSra1ot6BThur-5Vxluf36hEvF8MG-ZGOszTT?purpose=fullsize)

02 · Lyra Starts & Stops

重点研究非 Motion Matching 路线。观察起步距离匹配、停止距离匹配，以及如何进入 Jog 循环。

[观看技术讲解](https://www.youtube.com/watch?v=N7vs1tSlEkk&utm_source=chatgpt.com)（24:31 有起停示例） · [官方中文文档](https://dev.epicgames.com/documentation/zh-cn/unreal-engine/animation-in-lyra-sample-game-in-unreal-engine?utm_source=chatgpt.com) UE5 - YouTube +1

![Game Animation Sample | Fab](https://images.openai.com/static-rsc-4/oGPxvLiZpmWVeZfybTI1zzHG5l23UrddaHG35AlfhF7lzYliH0GTNwsrjfD8KTMBNlxhj0ucog2YL4rksaQ2aZ-6Xf2d4QzzgBXlzquzWr1Yxif7zBn79rU8AgAhyCaA7W15hrqZne81WS7SNK1aNOUr9FGDqy4bUKIxxvLWR49mchTl0A4PiHYgrzOq9S2g?purpose=fullsize)

03 · Game Animation Sample

观察高速移动、连续改向、Pivot、停止、重新起步，以及角色模型与碰撞胶囊之间的表现修正。

[官方演示与项目介绍](https://www.unrealengine.com/blog/game-animation-sample?utm_source=chatgpt.com) · [技术文档](https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine?utm_source=chatgpt.com) Unreal Engine +2

![Melee Walk Locomotion: Animation Sample | Fab](https://images.openai.com/static-rsc-4/qIJORCyrpzEzPpTbyLzBfCw9GtrK1FVU8nSuK6PNqQC6QMcHk2itbHl7_gk8iXptHSf48Zyi3dA_PAkpufBZRrelDqDaR0s0j6NfK2pkQBiXaE-dnRUkBhsVhd2AVFa09F0t9DhkVNKsAUnIQ4YLc-DR6nJ7Wpov9yhkaiXie7IQQCYtRrtkdlulFblrXSku?purpose=fullsize)

04 · Melee Walk Locomotion

一套包含 Walk Loop、Start、Reface、Stop、Pivot 和 Turn 的近战移动素材演示。

特别适合研究完整的动画资源分类，以及持武器状态下的移动衔接。

[观看素材演示](https://www.youtube.com/watch?v=XSY_LOBJ2Do&utm_source=chatgpt.com) YouTube +1

![Ubisoft working on “Motion Matching,” new animation | GameWatcher](https://images.openai.com/static-rsc-4/kw6XJvWQZypBUTgu_CW5jYrNbjOf_WKcAju30TGi8Nk4pp9D_y75qn4FEPM5ODnyFimBKyaW40vsC-2yk0-0ZZq4dXPT2zQFOMrxVbW4m-CcmktGCPQIpwFU6JGhti3UQIcQhiGH6Rz7wExmTEF7gyFktc_NlL966wEIVdAajEx95xBt5dsUINQf5MjDFjk3?purpose=fullsize)

05 · Ubisoft Motion Matching

Simon Clavet 在 GDC 2016 分享的技术路线，不再手动组织所有起停和转向片段，而是在连续动作数据库中搜索符合当前姿态及未来运动需求的采样位置。

[观看 GDC 技术分享](https://www.gdcvault.com/play/1023280/Motion-Matching-and-The-Road?utm_source=chatgpt.com) gdcvault.com

我尤其建议先观察第01、02、03项。

Lyra 与 GASP 非常适合形成技术对照：前者具有显式起停状态及距离匹配，后者以 Motion Matching 为核心。我们可以先实现前者类型的高级移动能力，再逐步引入后者的自动姿态检索技术。

以上视频链接与主题已经核查，但本轮没有逐帧观看和测量全部视频，因此不将演示效果描述成已经验证的具体内部算法。

### 三、再补充三个值得长期研究的技术来源

| 资料                                              | 研究重点                     |
| ----------------------------------------------- | ------------------------ |
| Motion Matching in The Last of Us Part II · GDC | Naughty Dog 的工业级连续移动动画系统 |
| Locomotion System Demo · Rune Johansen          | 不依赖大量专用素材，通过混合和程序化修正改善移动 |
| Balance Control During Gait Initiation · 2017   | 人体从静止进入运动时的重心、支撑面及预备姿态变化 |

gdcvault.com +2

最后一篇属于人体生物力学研究，而不是游戏开发论文。

我认为以后 KV 的研究可以适当引入这个领域。理解人体为什么需要提前转移重心、为什么需要支撑腿、为什么高速转向需要制动，有助于我们设计更合理的动画选择及过渡算法。

但游戏角色不需要完全模拟真实人体。现实中的准备动作可能持续较长时间，而游戏必须考虑玩家的即时操作需求。

### 第三部分：现有 KV 移动表现的实际问题

### 四、云端已经验证了什么？

本轮重新读取了以下四份实验报告，均来自 GitHub 提交 `3b8f407`：

| 实验         | 主要研究内容           |
| ---------- | ---------------- |
| MOVE-01—05 | 四向移动、连续方向、上层动作打断 |
| MOVE-06—10 | 反向权重过渡、快速反向输入    |
| MOVE-21—25 | 八方向混合、不同起步相位     |
| MOVE-31—35 | 独立待机时钟、播放恢复      |

其中 MOVE-21—25 给出了很重要的起步实验结果。

历史30Hz实验：六处腿脚关节最大单帧局部旋转差，数值越低表示该项姿态变化指标越小。

可以直接观看你自己工程中的历史回放：

[KV · 三种相位重新起跑](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Docs/Testing/GaitCost/KV-FootPhase-RunStarts.mp4?utm_source=chatgpt.com)

但这里存在一个根本性局限。

这组实验是从 Idle 进入 Run 循环，并没有真正使用专门的 RunStart 动画。

它能够证明不同入口和淡变时间会影响起步效果，却不能证明 KV 已经解决了自然起步。

### 五、为什么单纯混合走跑动画有上限？

普通 Idle → Run

将站立姿态逐渐混入循环跑步姿态。

Idle → Start → Run

先完成重心转移和蹬地，再进入持续步态。

假设 Idle 和 Run 两段素材都没有包含明显的蹬地准备姿态，那么普通加权混合无法可靠地创造出完整的起步发力过程。

CrossFade 能够改善姿态交接，但不等于能够合成任意缺失的运动。

因此，高质量 Locomotion 至少存在三条技术路线：

| 路线     | 核心技术                        | 资源要求 |
| ------ | --------------------------- | ---- |
| 基础移动   | Idle、Cycle、Mixer            | 较低   |
| 高级移动   | Start、Stop、Pivot、同步、Warping | 中等   |
| 数据驱动移动 | Motion Matching、姿态及轨迹搜索     | 较高   |

我建议 KV 当前重点建设第二条路线，并让第三条路线将来能够复用现有的动画素材、过渡和播放基础设施。

### 第四部分：Locomotion 应该具备专门的动画控制模块

### 六、Locomotion Presentation Controller

之前我们已经讨论过，商业插件不应该强制用户使用自己的角色控制器。

但这并不意味着 KV 只能提供 Mixer 等底层工具。

我建议正式建立一个可选的 Locomotion Presentation Controller（移动动画表现控制器）。

它只负责动画表现选择，不负责角色实际移动。

Input / AI / Gameplay

产生移动意图与角色行为限制

Motion / KCC

加速、制动、碰撞、实际位移

Movement Intent

目标速度、方向、步态及预测

KV Locomotion Presentation

Start

Cycle

Stop

Turn

Pivot

Restart

根据运动状态与素材能力选择合理的动画表现。

KV Core

ACD、Mixer、Transition、Sync、Playback

这样做可以让购买插件的普通 Unity 开发者快速实现高级移动，而我们的 ARPG 也可以使用自己的 KCC、Motion 和 ADS。

### 七、完整的移动动画状态关系

候选表现状态关系，两个 Idle 表示同一状态的入口与出口。实际中断还应考虑空中、受击、攻击及其他外部接管。

值得注意的是，我们不能设计成一个必须等待动画播放完毕才能切换的传统状态机。

玩家可能刚进入 Start 就松开输入，也可能正在 Stop 时再次按下 W。

因此这个控制器应该具备重新规划能力。

### 第五部分：Start Animation · 起步动画

### 八、一次完整的起步包含哪些运动阶段？

人体起步概念示意，橙色点表示重心变化趋势，并非真实生物力学测量。

从动画制作角度，可以将起步片段进一步标定为：

| 语义阶段         | 表现要求          |
| ------------ | ------------- |
| Preparation  | 重心调整、准备发力     |
| Push Off     | 支撑脚蹬地         |
| First Step   | 第一次迈步         |
| Acceleration | 身体进入持续运动趋势    |
| Cycle Entry  | 与目标循环动画形成兼容姿态 |

这些语义阶段比简单的 StartDuration 更有价值。

例如角色刚进入 Preparation 时松开输入，可以快速返回 Idle；如果已经进入 First Step，则可能更适合收步或者进入短 Stop。

### 九、Start 需要多少段动画？

一个高级人形角色可能需要以下素材分类。

| 起步变体              | 用途      |
| ----------------- | ------- |
| WalkStart_L / R   | 左右脚起步走路 |
| RunStart_L / R    | 左右脚起步跑步 |
| SprintStart_L / R | 高速发力起步  |
| TurnStart_45      | 斜向起步    |
| TurnStart_90      | 大角度转向起步 |
| TurnStart_180     | 背向转身起步  |
| StrafeStart       | 锁敌侧移起步  |
| BackwardStart     | 后退起步    |

但我们不应该将所有方向、速度与左右脚进行完整笛卡尔组合，再强制每个角色拥有全部素材。

对于第一批实验，一段正向 Start、一段 Run Cycle、一段 Stop，已经足够建立完整基础链路。

随后再加入左右脚变体与转向起步。

### 十、起步速度如何匹配真实移动？

这是最容易出现滑步的问题。

假设一段 Start 动画：

* 时长：0.6秒。

* 原始运动距离：1.2米。

* 原始结束速度：4m/s。

而游戏角色被设定为0.2秒加速至4m/s。

那么动画中的发力节奏和游戏的实际加速过程就不一致。

可能出现角色已经高速移动，但身体仍在做准备起步动作的现象。

### 三种候选控制方式

| 方式               | 原理                | 适用场景     |
| ---------------- | ----------------- | -------- |
| Animation-driven | 动画根运动驱动角色         | 强调演出与重量感 |
| Movement-driven  | 角色运动驱动动画采样        | 强调操作响应   |
| Hybrid           | 运动保持权威，动画提供受约束的调整 | 高品质动作游戏  |

对于我们的 ARPG，我建议默认采用 Movement-driven。

KV 可以分析起步素材的累计距离：

D_{\\text{clip}}(u)

再读取外部 Motion/KCC 已经发生的实际位移：

D_{\\text{actual}}

在合法的单调片段内求解：

u=D_{\\text{clip}}^{-1}(D_{\\text{actual}})

这就是后续 Distance Matching 的基础。

它可以让起步动画根据真实运动进度进行采样，而不是只根据固定的播放秒数推进。

### 第六部分：加速度匹配实验

### 十一、为什么相同终点速度不代表相同起步表现？

### Start Animation · 起步距离对照

目标移动速度

4.0m/s

实际加速度

12m/s²

素材加速阶段时长

0.60s

实际移动模型

动画原生运动模型

观察时刻

0.20s

实际移动距离

### 0.240m

素材累计距离

### 0.133m

运动距离差异

0.107m

数学模型假定匀加速、达到目标速度后匀速。动画模型的终点速度固定为4m/s，超过起步区间后的曲线是假设的持续运动。不是实际动画提取数据，也不能将距离差直接视为脚滑距离。

这个实验说明，起步动画和真实加速度需要具有某种协调关系。

单纯调整 CrossFade，不会消除运动距离上的不一致。

但是也不能为追求距离完全匹配而无限提高动画播放速度。

未来的 Distance Matching 需要允许合理的播放倍率范围，配合步幅修正以及必要的回退策略。

### 第七部分：Start → Run 的真正衔接

### 十二、起步播放完成后，不应该无条件从 Run 第0帧开始

假设 Start 最后一帧是右脚落地，而 Run 第0帧是左脚落地。

即使 Start 动画本身很自然，两个动作的交接仍可能很突兀。

因此需要增加 Cycle Handoff（循环步态交接）。

起步素材应该具有一个或多个合法出口。

例如：

```text
ExitWindow:
    SourceRange: 0.72 – 0.95
    TargetGait: Run
    CompatibleContact: RightFoot
    TargetPhase: 0.5
```

这里的数值是候选配置示例。

真正的出口不必只有一个固定采样点。通过出口区间，可以根据当前速度、输入方向与姿态条件寻找合理的交接位置。

### 十三、判断 Start 是否可以退出

不能只使用：

```csharp
if (progress >= 1f)
    PlayRun();
```

建议同时考虑：

| 判断维度   | 目的         |
| ------ | ---------- |
| 当前素材进度 | 是否到达合法出口   |
| 实际移动速度 | 是否接近目标步态速度 |
| 运动方向   | 是否仍符合目标循环  |
| 支撑脚    | 是否与目标相位相容  |
| 姿态距离   | 是否存在严重姿态差异 |
| 剩余响应预算 | 是否已经等待过久   |

如果因为碰撞阻挡，角色无法达到目标速度，就不能无限停留在 Start。

系统应重新选择低速移动、停止、受阻表现或其他合法回退。

### 第八部分：Run Cycle · 持续运动

### 十四、持续奔跑不只是循环播放 Run

一个优秀的 Run Cycle 至少需要协调：

* 当前实际速度与素材原生速度。

* 步态周期与支撑脚相位。

* 实际运动方向与角色朝向。

* 身体倾斜及转弯趋势。

* 地面高度与足部接触。

* 即将进入的 Stop、Pivot 或其他动作。

因此 Cycle 不应该是一个完全封闭的循环播放器，而应该持续提供可用于选择后续动画的上下文。

### 当前步态上下文

```text
CurrentGait: Run
ActualSpeed: 4.0m/s
CyclePhase: 0.37
SupportFoot: Left
MovementDirection: 35°
FacingDirection: 20°
DesiredDirection: 90°
```

这些数据将成为下一步选择转向、制动和起停衔接的依据。

其中支撑脚如果只是来自素材接触标记，应标识为估计状态，不应直接视为经过物理检测的真实接触。

### 第九部分：Stop Animation · 制动与停止

### 十五、停止动作到底需要表现什么？

停止过程中，角色需要制动、控制前冲趋势、重新建立稳定支撑，而不是将奔跑姿态简单混合成待机。

停止动画可以进一步划分为：

| 阶段                | 表现        |
| ----------------- | --------- |
| Brake Preparation | 准备制动      |
| Brake Contact     | 制动脚着地     |
| Deceleration      | 重心和身体速度降低 |
| Recovery Step     | 必要的收步动作   |
| Stable Idle       | 恢复稳定姿态    |

例如玩家只松开移动键50ms，又立即按下，显然不应该强迫角色完成所有停止阶段。

这就涉及 Restart。

### 十六、Stop 需要提前选择吗？

需要尽早根据停止意图与实际运动状态选择，而不是等到 KCC 速度已经完全归零才播放整个停止动画。

假设角色正在以4m/s奔跑，制动减速度为8m/s²。

在理想匀减速模型下：

t_{\\text{stop}}=\\frac{v}{a}d_{\\text{stop}}=\\frac{v^2}{2a}

结果是：

* 停止时间0.5秒。

* 停止距离1米。

如果 Stop 动画恰好具有0.5秒的制动阶段和1米原生运动距离，那么二者比较容易匹配。

如果角色只需要0.15米就能停下，却选择了一个需要2米收步距离的重型 SprintStop，那么表现就很容易出问题。

### 十七、制动距离交互实验

### Stop Animation · 真实制动与素材运动

停止前实际速度

4.0m/s

制动减速度

8m/s²

Stop 素材原生距离

1.2m

预计停止距离

### 1.00m

预计停止时间

### 0.50s

真实距离 / 素材距离

0.83×

可以作为匹配候选，但仍须检查速度、支撑脚及姿态。 上述判断阈值为演示假设，并非正式品质标准。

这也是为什么未来的 StopSelector 不能只根据当前状态是否为 Run 来选择动画。

它至少需要知道实际速度、支撑状态和预测制动距离。

### 第十部分：Stop → Restart · 急停重启

### 十八、这可能是我们当前最值得做的视频实验

假设玩家正在向前奔跑，突然松开 W，随后又迅速按下 W。

传统的处理方式可能是：

```text
Run → Stop → Idle → Start → Run
```

即使玩家只松开了几十毫秒，系统也执行完整的停止及起步过程。

这会导致非常明显的动作迟滞。

更好的方案应根据当前停止阶段进行重新规划。

场景 A · 刚开始减速

实际速度仍较高，尚未进入明显收步。

Run

Stop

Run

优先继续循环或中断停止表现。

场景 B · 已完成制动落脚

支撑脚与身体重心已经发生变化。

Run

Stop

Restart

Run

优先专用重新发力动画，或选择兼容循环入口。

场景 C · 已完全停止

角色已经回到稳定站姿。

Run

Stop

Idle

Start

Run

执行正常起步流程。

场景 D · 重新输入反方向

仍有明显速度，但目标运动方向反转。

Run

Stop

Pivot

Run

进入下一章的 Pivot 候选选择。

这里的核心不是增加一个名为 Restart 的状态就结束了。

而是识别角色当前处于怎样的运动姿态，从而判断是否真的需要重新执行完整起步。

### 十九、Restart 没有专用素材怎么办？

可以提供分层回退。

| 优先级 | 处理方式               |
| --- | ------------------ |
| 1   | 使用专用 Restart 动画    |
| 2   | 使用兼容的短 Start 片段    |
| 3   | 根据当前姿态选择 Run 的合法入口 |
| 4   | 保留兼容步态相位并重新定向当前权重  |
| 5   | 普通过渡至目标 Mixer      |

如果角色只是非常短暂地停止输入，第四种方法可能已经足够。

如果角色已经完成明显的收势，那么第三种或第二种方法可能更加合适。

这需要通过真实动画实验确定，不能全局写死。

### 第十一部分：完整连续移动交互原型

### 二十、同样的输入，为什么会产生不同的移动动画序列？

下面是一个简化的移动表现选择器。你可以调整玩家松开 W 后重新按下的时间，观察候选状态如何变化。

### Locomotion Transition Lab

松开移动键的时间

120ms

重新向前重新向后

具有专用 Restart 素材

具有专用 Pivot 素材

重新输入时剩余速度

### 3.04m/s

候选表现选择

### Restart

演示使用4m/s初速、8m/s²制动减速度及假设性100ms分界。只用于理解动画状态选择，不是完整物理模拟，尤其没有模拟反向时真实速度向量的连续变化。

未来我们真正需要的，就是让策划能够通过类似工具预览不同输入序列下的动画选择结果。

### 第十二部分：Start、Stop、Pivot 的中断承诺

### 二十一、为什么不能每帧重新选择起步动画？

假设玩家按住 W，并在很短的时间内改变移动方向。

如果每次方向改变都重新启动一个 Start，那么角色可能永远停留在起步动作的前几帧。

同样，如果正在播放 Pivot，又因为当前速度降低而被误判为普通 Start，那么 Pivot 的后半段会被错误打断。

GASP 官方文档中就提到，系统会避免将 Pivot 后半段误识别为 Start，从而防止不合理的中断。Epic Developer Community

这对我们自己的系统非常有启发。

建议建立 Transition Commitment（过渡动作承诺）。

但这里的承诺是动画选择的稳定性规则，不是 Gameplay 操作锁定。

| 机制                   | 职责               |
| -------------------- | ---------------- |
| Minimum Dwell        | 防止同一表现状态每帧反复重启   |
| Replan Threshold     | 只有意图发生明显变化才重新规划  |
| Interruptible Window | 标定适合表现交接的素材区间    |
| Direction Hysteresis | 防止方向分类边界反复跳动     |
| Emergency Override   | 外部受击、死亡、强制动作优先接管 |
| Exit Condition       | 允许合理提前进入后续动画     |

例如 Start 播放期间出现5°方向变化，不必更换 Start；出现明显反向意图，则应该重新评估。

不能因为设置了100ms的最短表现承诺，就将玩家输入强制延迟100ms。

### 第十三部分：为下一章预先区分 Turn 与 Pivot

### 二十二、这两种动作并不相同

Moving Turn

保持运动趋势，通过连续弧线逐渐改变方向。

Pivot

制动、建立支撑、改变运动趋势，再向新方向发力。

| 场景          | 合理表现                                  |
| ----------- | ------------------------------------- |
| 奔跑中小角度改变方向  | Moving Turn                           |
| 高速奔跑突然大幅改向  | Quick Turn 或 Pivot                    |
| 静止时改变角色朝向   | Turn In Place                         |
| 静止时转身并移动    | Turn Start                            |
| 锁敌状态下左右移动   | Directional Mixer 或 Strafe Transition |
| 锁敌状态下高速反向侧移 | 可能需要专用 Strafe Pivot                   |

一个角色朝向发生180°变化，不一定意味着需要 Pivot。

一个角色运动方向发生180°变化，也不一定意味着角色朝向必须旋转180°。

这两个问题将成为 LMX-07 的重点。

### 第十四部分：ACD 与移动动画素材的结合

### 二十三、ACD 应该提供什么数据？

结合此前 ACD 研究，我建议为移动素材提供可选的 Locomotion Analysis 数据。

| 数据类别             | 内容                      |
| ---------------- | ----------------------- |
| Motion Family    | Start、Cycle、Stop、Pivot等 |
| Entry Speed      | 素材入口运动速度                |
| Exit Speed       | 素材出口运动速度                |
| Entry Direction  | 入口运动方向                  |
| Exit Direction   | 出口运动方向                  |
| Root Trajectory  | 原始根运动轨迹                 |
| Distance Curve   | 累计运动距离                  |
| Contact Markers  | 左右脚接触及释放                |
| Entry Windows    | 合法进入区间                  |
| Exit Windows     | 合法退出区间                  |
| Gait Handoff     | 与循环步态的对应关系              |
| Analysis Quality | 数据来源、可信度及人工复核           |

这些数据描述的是动画素材本身的性质。

至于玩家角色最大跑步速度是多少、是否允许高速 Pivot、停止距离是否需要限制，则由外部运动系统或移动表现配置决定。

不能将所有角色规则塞进 ACD。

### 二十四、角色能力配置与素材分析分离

```text
ACD_RunStart_Left
    Clip
    MotionAnalysis
    ContactMarkers
    CycleExit

LocomotionPresentationProfile
    StartCandidates
    CycleMixer
    StopCandidates
    RestartCandidates
    PivotCandidates
    SelectionSettings
    FallbackSettings
```

这样同一个 Start ACD 可以被多个角色使用，而每个角色具有不同的加速风格与动画选择策略。

### 第十五部分：真正值得制作的 Locomotion Demo

### 二十五、建议云端下一阶段以完整动态演示为目标

我们此前的大量实验主要使用原地采样和姿态数据对照。

下一阶段应该逐渐增加真实运动轨迹、根节点移动、角色朝向变化以及玩家操作。

我建议建立一个独立的 KV Locomotion Showcase。

候选测试场地俯视图。不同区域用于独立测试真实移动、转弯、Pivot 和急停重启。

第一批不需要制作复杂场景。

一个带有网格地面、距离标识、速度显示、角色轨迹和动画名称的测试场地，就已经足够展示大量高级 Locomotion 技术。

### 二十六、建议制作的十二段演示

| Demo   | 动画表现                      | 重点观察    |
| ------ | ------------------------- | ------- |
| LM-D01 | Idle → WalkStart → Walk   | 重心转移    |
| LM-D02 | Idle → RunStart → Run     | 发力与实际加速 |
| LM-D03 | Walk → Run → Sprint       | 连续步频变化  |
| LM-D04 | Sprint → Stop → Idle      | 高速制动与收势 |
| LM-D05 | Run → Stop → Restart      | 中途重新发力  |
| LM-D06 | Run → 45° Turn → Run      | 连续转向    |
| LM-D07 | Run → 90° QuickTurn → Run | 大角度改向   |
| LM-D08 | Run → 180° Pivot → Run    | 支撑与反向发力 |
| LM-D09 | Idle → TurnInPlace        | 静止朝向调整  |
| LM-D10 | Lock-on Strafe → Reverse  | 锁敌侧移    |
| LM-D11 | Run → Attack → Run        | 战斗与移动交接 |
| LM-D12 | 连续随机方向与起停                 | 实际操作稳定性 |

每段建议采用统一的三路对照：

### A · 基础版

普通 Mixer 与 CrossFade

### B · 专用动画版

Start、Stop、Pivot 与相位交接

### C · 高级版

进一步使用距离匹配与姿态修正

这样才能直观确定每一项技术到底为最终动画表现增加了什么价值。

### 第十六部分：Locomotion 品质验收标准

### 二十七、流畅不能只通过肉眼判断

建议采用六个独立评价维度。

| 维度                 | 测量指标               |
| ------------------ | ------------------ |
| Responsiveness     | 输入到实际运动、输入到视觉响应的时间 |
| Pose Continuity    | 单帧关节角变化及骨骼速度突变     |
| Foot Stability     | 支撑期间相对于地面的脚部位移     |
| Motion Agreement   | 实际运动与素材运动的差异       |
| State Stability    | 重复选择、重启和无效切换次数     |
| Animation Fidelity | 动画原有风格及发力表现是否被保留   |

此前云端使用脚踝相对于骨盆的位置差测量姿态变化，这个指标仍然有用。

但随着真实移动测试的加入，我们应该额外记录世界空间或移动平台局部空间下的足部接触误差。

不能把每次脚部移动都视为脚滑，因为摆动腿本来就需要移动。

### 二十八、实际策划验收任务

| 编号           | 验收任务                      |
| ------------ | ------------------------- |
| START-AT01   | 使用真实起步素材完成 Idle→Start→Run |
| START-AT02   | 对比无起步素材与专用素材的表现           |
| START-AT03   | 起步时突然松开移动键                |
| START-AT04   | 左右脚起步及不同出口相位              |
| STOP-AT01    | 对比不同实际制动距离的停止表现           |
| STOP-AT02    | 角色碰墙后不会继续高速滑步             |
| STOP-AT03    | 不同速度能够选择兼容停止素材            |
| RESTART-AT01 | 松开输入50、100、200、500ms后重新起步 |
| RESTART-AT02 | 停止过程中改变运动方向               |
| RESTART-AT03 | 缺少Restart素材时正常回退          |
| MOVE-AT01    | 多次起停不发生无意义动画重启            |
| MOVE-AT02    | 真实操控与30/60/120Hz对照        |

这些是新增的候选验收任务，尚未执行。

### 第十七部分：策划向能力总结

### DCS-LMX06 · 高级起停与连续移动表现

| 编号   | 策划制作能力        | 解决的问题             |
| ---- | ------------- | ----------------- |
| DC01 | 配置专用起步动画      | 从站立突然进入跑步         |
| DC02 | 配置不同速度档起步     | Walk与Sprint缺少表现差异 |
| DC03 | 配置左右脚起步变体     | 每次都用同一只脚          |
| DC04 | 配置循环动画出口和入口   | Start→Run出现腿部跳变   |
| DC05 | 配置停止及收步动画     | Run→Idle缺少制动表现    |
| DC06 | 依据实际速度选择停止素材  | 低速使用高速收势          |
| DC07 | 配置急停重启行为      | 反复按键造成硬切          |
| DC08 | 配置动画表现承诺      | 每帧重新启动过渡动画        |
| DC09 | 配置缺失素材回退      | 动画包不完整就无法使用       |
| DC10 | 为不同角色建立移动能力集合 | 所有角色共用固定规则        |
| DC11 | 预览连续起停与移动序列   | 只能单独检查动画Clip      |
| DC12 | 实时检查姿态与运动误差   | 无法定位滑步及响应问题       |

### 实际制作案例

| 配置      | 轻型忍者  | 普通战士   | 重甲骑士     |
| ------- | ----- | ------ | -------- |
| 起步风格    | 快速发力  | 自然迈步   | 明显重心调整   |
| 停止风格    | 短距离制动 | 普通收步   | 较重的制动与恢复 |
| Restart | 响应优先  | 姿态兼容优先 | 注重支撑与重量  |
| Turn    | 灵活    | 常规     | 有限转向速度   |
| Pivot   | 快速反向  | 根据速度选择 | 更强调制动阶段  |

这些风格应该能够通过动画资源、表现选择配置以及外部运动参数的组合实现，而不是修改 KV 的底层代码。

### 第十八部分：本轮技术选型

### 二十九、施工顺序建议

| 阶段  | 建设内容                         |
| --- | ---------------------------- |
| P0  | Start、Cycle、Stop基础状态组织       |
| P0  | 普通过渡与步态出口交接                  |
| P0  | 缺失专用素材的回退                    |
| P1  | 左右脚及不同速度变体选择                 |
| P1  | Stop中断与Restart               |
| P1  | 表现承诺及重新规划                    |
| P1  | 真实Motion/KCC运动对照             |
| P2  | Moving Turn、Quick Turn、Pivot |
| P2  | Distance Matching            |
| P2  | Pose Matching、Stride Warping |
| P3  | Motion Matching              |

这里的阶段表示候选开发顺序，不代表立即授权修改当前云端工程。

我们应该优先形成一条完整且可实际操控的移动动画链路。

不必等到所有高级动画数学研究结束，才开始实现自然的 Idle→Start→Run→Stop。

### 第十九部分：本轮新增候选决议

### LMX-R187—R196 · 移动表现基础

| 编号   | 候选决议                                       |
| ---- | ------------------------------------------ |
| R187 | KV 提供可选 Locomotion Presentation Controller |
| R188 | 移动表现控制不拥有角色物理运动权威                          |
| R189 | Start、Cycle、Stop作为基础移动动作族                  |
| R190 | Turn、Pivot、Restart作为可选能力扩展                 |
| R191 | 不强制所有角色拥有全部移动素材                            |
| R192 | 移动素材分析与角色表现配置分离                            |
| R193 | ACD 支持入口、出口及运动语义数据                         |
| R194 | 普通混合不能替代所有缺失的专用动作                          |
| R195 | 支持代码驱动、动画驱动与受约束混合运动                        |
| R196 | 当前ARPG优先采用外部运动权威                           |

### LMX-R197—R206 · 起步与停止

| 编号   | 候选决议                  |
| ---- | --------------------- |
| R197 | Start 可以具有多种合法起步变体    |
| R198 | 起步素材支持发力及步态交接语义       |
| R199 | Start→Cycle 不默认重置循环相位 |
| R200 | 根据合法出口选择兼容循环入口        |
| R201 | Start 的退出同时考虑运动与动画状态  |
| R202 | Stop 根据实际运动及停止意图选择    |
| R203 | 制动距离预测服务于动画选择         |
| R204 | 素材原生距离与实际移动距离明确分离     |
| R205 | 起停支持后续距离匹配            |
| R206 | 碰撞阻挡时不得无限等待目标速度       |

### LMX-R207—R216 · 连续过渡与验收

| 编号   | 候选决议                         |
| ---- | ---------------------------- |
| R207 | 区分短暂中断、部分制动与完全停止             |
| R208 | Restart 不强制经过完整 Idle 和 Start |
| R209 | 缺少Restart素材时提供分层回退           |
| R210 | 表现承诺与Gameplay操作限制分离          |
| R211 | 移动动画选择采用明确重新规划条件             |
| R212 | 防止微小输入变化反复重启动画               |
| R213 | 区分朝向变化与实际运动方向变化              |
| R214 | 建立完整连续移动Showcase             |
| R215 | 真实运动测试不得仅依赖原地姿态采样            |
| R216 | 同时验收响应、姿态、接触与运动一致性           |

此前累计

### 186

本轮新增

### 30

累计候选决议

### 216

### 第二十部分：后续研究路线

KV-LMX 主线

7 / 12

LMX-00 · 动画架构

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 生命周期与中断

LMX-06 · Start、Stop、Restart

LMX-07 · Turn、QuickTurn、Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器与综合验收

KV-ELS · 可见性与求值优化

专项研究暂时悬置，保留历史成果。

### 下一章 · LMX-07：高级转向与 Pivot 系统

下一章将重点研究我认为最影响第三人称动作游戏 Locomotion 品质的几个问题。

| 技术                     | 实际效果             |
| ---------------------- | ---------------- |
| Turn In Place          | 原地自然转身           |
| Turn Start             | 转身同时起步           |
| Moving Turn            | 奔跑中的弧线转向         |
| Quick Turn             | 快速90°改向          |
| Pivot                  | 高速180°反向与蹬地      |
| Direction Commitment   | 防止AD乱按导致疯狂摆头     |
| Orientation Warping    | 使用有限方向素材实现连续方向移动 |
| Turn Lean              | 高速转弯身体倾斜         |
| Root Yaw Alignment     | 动画旋转与角色实体朝向协调    |
| Support Foot Selection | 根据当前支撑状态选择转向动画   |

后续章节也会继续增加真实游戏演示、公开技术视频和动态交互模型，而不只是源码分析及静态架构表格。

\*\*本轮研究说明：\*\*实际核查了四份 KV 历史实验报告、Epic 官方文档、公开技术演示及人体步态研究。没有访问尚未提交的云端代码，没有重新运行 Unity，也没有确认真实专用 Start、Stop、Pivot 素材已经完成生产接入。交互模型和配置阈值均为独立设计示例。KV-ELS 暂时悬置，原有施工授权不变。

我希望 KV 下一阶段形成的第一个真正高级的动画展示，不是复杂的性能监控面板，而是一个角色能够自然完成：

站立 → 转向起步 → 奔跑 → 弧线转向 → 急反向 Pivot → 继续奔跑 → 制动收步 → 再次起步。

这条连续运动链路本身，就是一个非常有价值的动画系统技术 Demo。

思考了 56s

### LMX-07 · 高级转向、Pivot 与方向适配系统

Moving Turn · Quick Turn · Pivot · Turn In Place · Orientation Warping

KV-LMX 主线研究进度 · 本轮目标

### 8 / 12

### 66.7%

继承 LMX-R001—R216，本轮从 R217 开始。KV-ELS 可见性优化专项继续悬置。

这一章是我认为最能拉开普通 Unity 第三人称控制器与高级动作游戏 Locomotion 品质差距的部分。

此前我们已经研究了起步、循环奔跑、停止与重新起步，但真正的游戏操作不是一条直线。

玩家会不断改变移动方向、转动摄像机、切换锁敌、快速反向，甚至在一秒之内多次改变自己的操作意图。

优秀的移动动画系统需要在这种不确定性下，依然能够自然地表现重心变化、支撑脚、身体旋转和重新发力。

高级转向不是简单地让 Transform 旋转得更加平滑，而是让角色的朝向、运动轨迹和身体动作形成合理的协调关系。

### 一、首先区分六种不同的转向动画

Moving Turn · 移动转向

在保持运动的情况下，沿弧线改变方向。适合连续跑动、绕圈、较小角度改向。

Quick Turn · 快速转向

较短时间内完成较大角度的方向改变，可以包含明显的制动、跨步及躯干旋转。

Pivot · 支撑反向

明显改变原有运动趋势，通过制动、支撑、旋转及重新蹬地进入新的运动方向。

Turn In Place · 原地转身

实际平移速度接近零，角色通过换脚及身体旋转调整朝向。

Turn Start · 转向起步

角色从静止出发，同时朝新的移动方向调整身体姿态。

Strafe Turn / Pivot · 侧移转向

角色面向目标，但运动方向发生变化。特别适合锁敌战斗、持盾移动及射击游戏。

以上为运动轨迹与朝向示意。Quick Turn 和 Pivot 在不同游戏及动画包中的命名可能重叠，KV 应以素材实际运动语义分类，而不是只根据文件名判断。

这六类动画不应该被统一归入一个简单的 `Turn` 状态。

尤其是 Pivot，它不仅是旋转问题，还涉及原有速度如何消失、新方向速度如何建立。

### 二、值得观看的高级转向技术演示

这一章建议结合以下公开视频学习。重点观察角色的脚、骨盆、肩膀、实际移动轨迹，而不仅是身体朝向。

![Advanced Locomotion System V3 - UE Marketplace - Epic Developer Community Forums](https://images.openai.com/static-rsc-4/XlCSjvpD6T5Sv_N4KLD53Ul3yfZzSw3tEIH_xVoLpzTDyI-zOp7fQThF2BEMRbBA7w6VrR10Rx6YRXi0pLDtmgioqxkKCSy-MMFQfDhOxsz7Wu5A6QjOyqzINNUJ8pvEFKpvzX4donviNH3zNe39Zv0vZLwOx0C-Neu3BsjdKVvru-oUtyKSZRwXuaEiTiCr?purpose=fullsize)

01 · Advanced Movement System

专门展示和研究 Start、Stop、Pivot、Turn In Place 等高级移动技术，适合作为非 MM 路线的参考。

[观看系列演示](https://www.youtube.com/watch?v=M9mEWr4cD00&utm_source=chatgpt.com) Series Intro - YouTube

![Steam Community :: Video :: Unreal Engine 5 - Turn In Place (Matt Aspland's video, but for UE5)](https://images.openai.com/static-rsc-4/0UE1AC3tVE9zxf9mfhHWiccV-xsfHBWxNmBuILh_jXrFp1wEb4RP4Q8mhg2aXQMdX0Hu8lJ6CmF5wYCYWdcm4ZRKtcvMYRjBbRoMLHCU18B4Lf588UvtleNM0aIcTHgQwGfVQLFJ-6I1RGlcbn214i2zlLOhU1QnNech0tb_SwTOePAySFxpIdDHMMFt9xNN?purpose=fullsize)

02 · Turn In Place / Root Yaw Offset

重点观察实体旋转与模型旋转分离，以及静止时如何避免双脚跟随实体直接滑动。

[观看技术教程](https://www.youtube.com/watch?v=J0x79eyD6IU&utm_source=chatgpt.com) YouTube

![The Last of Us Part 2 : permadeath et difficulté réaliste avec la MAJ 1.04 - Actu - Gamekult](https://images.openai.com/static-rsc-4/oSdTcLK3tybrwuqRc8L7qA5LouNVl5zK-UJwIz3qBgbZvY0T-KW1kGn_WDI5SJ_JW6wcSEbA2NeuVUYjAjuj2mTFMMKROxm98N1OJS_77pKN0qrpvQe31IVnC-zLKjrLZEuNAxQMZE79Hlgg-06MtnzW7rMw4QLcsps8CbWAZ1YhyjNPdn9doRJCqDiFrO-O?purpose=fullsize)

03 · 最后生还者 Part II

Naughty Dog 的运动匹配技术分享。研究连续运动选择、姿态衔接以及高级动画系统的生产经验。

[观看 GDC 技术分享](https://www.gdcvault.com/play/1027118/Motion-Matching-in-The?utm_source=chatgpt.com) · [动画师作品集](https://vimeo.com/432669552?utm_source=chatgpt.com) gdcvault.com +1

![Pose Warping in Unreal Engine | Unreal Engine 5.7 Documentation | Epic Developer Community](https://images.openai.com/static-rsc-4/LbUYIEh41bD-jz6OOjFAMZZpJvDlT_hKNIDTIxvqPY-YnJCJZGNdmo3AqAPUTopbfbEma_H06-AkQwmjwasOigZWepF8tmmEdNYwgl8SsSqmRI0i4xhCAK3TxV8CxwN7MmGctykYWlLfK8FK2HpGdjh__qJGFLZM5SjCag_zltHOBCkMah43h9cr7Q2TWH2N?purpose=fullsize)

04 · Lyra 方向适配

研究只有四方向动画素材时，如何通过 Orientation Warping 扩展连续移动方向。

[官方技术说明与动态图示](https://dev.epicgames.com/documentation/zh-cn/unreal-engine/animation-in-lyra-sample-game-in-unreal-engine?utm_source=chatgpt.com) Epic Developer Community

![Epic Games releases Game Animation Sample Project with over 500 free animations | Computer Graphics World](https://images.openai.com/static-rsc-4/YQsM4QzX5JpsdXQi_fP3g3ExSTt3vnApEKJXZ8a1WoD6pHHXtcYnmd89JBkh2KLJPkDk7DZOPUaSTcM3lZMgUjd40SB62lo0-0NiV5b_oc_JnL-MjDbJ2Qw3OmAe4WixeEYt39hFE6LWx4ySJkNV3PmZJyp--5AK9szcH8rB7_vp2gxMvQTe8DhHcMVDTTUN?purpose=fullsize)

05 · GASP 高级转向

重点研究运动轨迹预测、Pivot 分类、模型根节点偏移，以及自由移动和锁敌移动之间的转向衔接。

[官方项目技术文档](https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine?utm_source=chatgpt.com) Epic Developer Community

本轮核查了这些演示的主题与公开技术说明，但没有对视频逐帧进行运动测量。它们是表现目标和研究参考，并非 KV 已实现的效果。

### 三、人体运动科学能为 Pivot 提供什么依据？

这次继续引入运动生物力学研究。

| 论文                                                                           | 对 KV 的启发              |
| ---------------------------------------------------------------------------- | --------------------- |
| Turning Strategies During Human Walking，1999                                 | 转向策略与当前支撑腿有关          |
| A Three-dimensional Biomechanical Comparison Between Turning Strategies，2005 | 跨步转向与支撑脚旋转具有不同的稳定性要求  |
| Individual Muscle Contributions to Circular Turning Mechanics，2015           | 弧线转向涉及重心侧向加速与骨盆旋转     |
| Consequences of Changing Planned Foot Placement，2024                         | 临时修改落脚位置可能影响身体平衡与前进趋势 |

其中第一篇尤其有价值。研究者观察到，人类会根据转向时前方支撑腿的不同，采用跨步转向或围绕支撑腿旋转等策略。pubmed.ncbi.nlm.nih.gov

这为我们的 Pivot 变体选择提供了合理依据。

但必须强调，这些论文主要研究真实人类的步行及平衡控制，而不是高速 ARPG 战斗。我们应该借鉴其运动规律，不能直接照搬实验中的时间和角度参数。

### 第四部分：为什么旧项目的转向容易出现问题？

### 四、首先解决五种方向之间的关系

这是整个高级 Locomotion 最重要的基础模型。

我们不能继续使用一个 `MoveDirection` 变量表示所有方向。

| 方向                         | 推荐数据来源               |
| -------------------------- | -------------------- |
| Entity Facing              | 实体 Transform / 角色控制器 |
| Visual Facing              | KV 最终视觉模型            |
| Actual Movement Direction  | KCC 实际位移             |
| Desired Movement Direction | Locomotion 移动意图      |
| Aim Direction              | 摄像机、锁敌或瞄准系统          |

这五种方向可以一致，也可以完全不同。

例如角色锁定前方 Boss，向右侧移动时：

* 实体面向 Boss。

* 上半身面向 Boss。

* 实际运动向右。

* 下半身表现为侧向移动。

* 玩家突然按 A 时，期望运动向左。

此时如果我们使用以下代码：

```csharp
transform.forward = moveDirection;
```

角色就会错误地转过身体，失去锁敌战斗姿态。

因此，KV 的高级 Locomotion 必须建立明确的 Facing Policy（朝向策略）。

### 五、四种基础朝向模式

| Facing Mode         | 行为        | 典型用途       |
| ------------------- | --------- | ---------- |
| OrientToMovement    | 面向运动方向    | 自由探索、普通跑动  |
| OrientToTarget      | 面向指定目标    | ARPG 锁敌战斗  |
| OrientToCamera      | 跟随摄像机控制朝向 | 第三人称射击     |
| ExternalOrientation | 由外部明确控制   | 攻击、演出、强制位移 |

同一角色允许在这些模式之间切换。

不过切换模式本身也可能产生动画问题。

例如角色正面向镜头奔跑，此时玩家锁定角色背后的敌人：

* 实际移动方向可能保持不变。

* 角色身体需要旋转180°。

* 新状态可能变成背向敌人移动。

这属于一种 Refacing / Spin Transition（运动中重新面向），而不是普通的运动反向 Pivot。

GASP 官方文档也明确讨论了这一类运动中切换朝向模式的场景，并指出可以使用 Spin Transition 表现这种变化；文档中的示例暂以重新面向的起步动画替代专用 Spin 素材。Epic Developer Community

这意味着我们的高级移动动画分类还应当为 Refacing 预留位置。

### 第五部分：转向角度与运动趋势计算

### 六、系统究竟应该计算哪个转向角？

至少需要两个独立角度。

运动方向变化角：

\\theta_m=\\operatorname{SignedAngle}(v_{actual},v_{desired})

它用于判断角色是否需要改变真实运动方向。

朝向误差角：

\\theta_f=\\operatorname{SignedAngle}(f_{visual},f_{target})

它用于判断角色身体是否需要转身。

在水平面上，可以使用：

\\theta=\\operatorname{atan2}
\\left(
\\mathbf{up}\\cdot(\\mathbf a\\times\\mathbf b),
\\mathbf a\\cdot\\mathbf b
\\right)

具体正负方向取决于坐标约定。对于 Unity，我们可以统一使用正 Z 向前、正 X 向右，并通过测试确定右转对应的符号。

不过，当实际速度接近零时，运动方向变化角就不再具有可靠意义。

此时应该转向判断朝向误差和起步方向，而不是强行计算速度向量的夹角。

### 七、交互实验：自由移动与锁敌移动

### KV Turn Classification Lab

自由移动锁敌移动

当前速度

目标运动

目标朝向

当前实际速度

4.0m/s

目标方向

150°

目标身体旋转量

### 150°

候选动画族

### Pivot

这是简化的动画分类原型，采用假设速度和角度阈值。正式选择器还需要结合支撑脚、加速度、素材能力和预测轨迹。

这个实验最重要的结果是：

即使玩家执行同样的180°运动反向，自由移动与锁敌移动也应该选择不同的动画表现。

前者可能需要整个身体完成反向 Pivot，后者可能只需要完成侧移或前后移动方向的转换。

### 第六部分：Moving Turn · 连续弧线转向

### 八、普通奔跑中的转向如何自然实现？

对于小角度、持续变化的运动方向，我不建议不断播放专用转身动画。

例如角色沿圆形路线奔跑，每帧运动方向都在变化。

如果每次发生角度变化就触发 Quick Turn，那么整个 Locomotion 将无法稳定进入 Run Cycle。

更合理的方案是组合以下技术：

| 技术                   | 作用          |
| -------------------- | ----------- |
| Steering             | 连续调整运动方向    |
| Facing Smoothing     | 平滑身体朝向      |
| Gait Synchronization | 保留步态周期      |
| Turn Lean            | 身体向转弯内侧倾斜   |
| Curved Run Mixer     | 混合专用弧线奔跑素材  |
| Orientation Warping  | 补偿素材与真实方向差异 |
| Foot Placement       | 改善转弯时足部位置   |

这里存在两个不同等级的实现。

### Level 1：直跑动画 + 程序化转向

这种方案成本低，素材需求少。

但转向半径较小时，容易出现双腿仍然做直跑动作，整个人却沿弧线滑动的效果。

### Level 2：专用转弯循环 + 姿态适配

策划提供以下动画：

```text
Run_ArcLeft_Strong
Run_ArcLeft
Run_Forward
Run_ArcRight
Run_ArcRight_Strong
```

以角速度、曲率或侧向加速度作为驱动参数，再使用 Linear Mixer 或二维 Mixer。

相比仅仅旋转模型，它能够表现更真实的倾斜、不同步幅及腿部运动。

### 九、转弯速度、半径与角速度之间的关系

对于理想化的恒速圆弧运动：

\\omega=\\frac{v}{R}a_c=\\frac{v^2}{R}=v\\omega

其中：

* ：运动速度。

* ：转弯半径。

* ：运动方向变化角速度。

* ：侧向加速度。

如果速度不变，却希望角色瞬间以极小半径转弯，就意味着需要非常大的侧向加速度。

这也是高速角色更适合提前制动、侧倾或者使用专用 Pivot 的原因。

### Moving Turn · 转弯运动模型

移动速度

4.0m/s

转弯半径

2.0m

轨迹转向角速度

### 114.6°/s

侧向加速度

### 8.00m/s²

完成90°弧线所需时间

### 0.79s

理想化平衡倾角

### 39.2°

倾角使用简化的准静态平衡模型 atan(a/g)，并不等于真实人体关节倾斜角。图中倾斜限制为60°以便展示。正式游戏应通过素材和表现曲线限制倾斜幅度。

### 对 KV 的技术启发

Turn Lean 不应该简单依据玩家按了 A 还是 D。

它更应该依据实际运动中的侧向加速度或者轨迹曲率。

因为角色可能向左移动，但保持身体面向前方；也可能转动摄像机，却根本没有发生真实运动转弯。

### 第七部分：Quick Turn 与 Pivot

### 十、Pivot 到底需要表达什么？

我建议把完整的 Pivot 分成五个语义阶段。

180° Pivot 的概念性分解，并非要求所有 Pivot 都必须完全停到零速，也不是实际动画序列。

| 阶段        | 需要表达的运动语义    |
| --------- | ------------ |
| Approach  | 保留进入转向时的运动趋势 |
| Brake     | 减少原方向动量      |
| Plant     | 建立适合改向的支撑    |
| Push Off  | 朝新方向重新发力     |
| Departure | 恢复持续移动步态     |

其中 Plant 是一个特别重要的阶段。

普通转向可能通过连续改变方向完成，而较剧烈的 Pivot 通常需要能够表现身体制动与重新发力的姿态。

这正是单纯将 Forward Run 淡变至 Backward Run 难以解决的部分。

### 十一、180°反向为什么不能只做旋转？

假设角色当前速度为：

v_0=(0,4)

目标速度为：

v_1=(0,-4)

速度变化量的模长是：

|\\Delta v|=8m/s

如果角色可用的加速度上限为 ，则在这个简化约束下：

T_{\\min}=\\frac{8}{12}\\approx0.667s

注意，这只是限定加速度模长时的理论速度变化时间，不是人体真实反向耗时，也不是我们必须采用的游戏参数。

但它揭示了一个设计矛盾：

如果我们让角色在80ms内直接从全速向前变成全速向后，就意味着游戏实际运动非常激进。即使动画很自然，也很难完全匹配这样的运动变化。

因此，制作高级 Locomotion 时，应该同时调整两个方面：

| 运动系统   | 动画系统       |
| ------ | ---------- |
| 制动能力   | Pivot 制动姿态 |
| 反向加速能力 | 蹬地与重新起步    |
| 旋转速度   | 动画根旋转      |
| 实际位移轨迹 | 素材运动及适配    |
| 碰撞反馈   | 支撑和回退策略    |

不是只有动画系统需要为不合理的运动参数兜底。

### 十二、不同转向角度下的速度变化需求

对于初始速度和目标速度模长均为 的情况：

|\\Delta v|=2v\\sin\\frac{\\theta}{2}

### Quick Turn / Pivot · 改向需求实验

进入转向的速度

4.0m/s

可用加速度上限

12m/s²

转向角度

135°

所需速度变化量

### 7.39m/s

理论时间下界

### 616ms

假设速度模长相同，且加速度向量受到统一上限约束。真实轨迹、制动与推进分离时，所需时间可能不同。

由此我们可以得到一个重要的独立设计方向：

Pivot 的选择不应该只依据转向角度，还应该依据当前速度与完成改向的运动需求。

低速180°转向和高速180°反向，虽然角度相同，却是完全不同的运动问题。

### 第八部分：Pivot 动画变体与支撑脚选择

### 十三、为什么需要左右脚 Pivot？

假设角色当前正在向前奔跑，左脚处于支撑阶段。

如果播放一段要求右脚已经稳定支撑的 Pivot 动画，那么动画一开始就可能出现腿部交叉、脚底位置跳变或者身体重心不合理的问题。

因此不能仅根据转向方向选择：

```text
PivotLeft
PivotRight
```

还应该考虑进入动作时的脚部状态。

候选 A

从左脚支撑状态进入转向。

候选 B

从右脚支撑状态进入转向。

这两个示意图并不规定左脚支撑只能左转，或者右脚支撑只能右转。

真实素材可能使用跨步、同侧支撑旋转或其他运动策略。最终应该通过 ACD 素材语义与轨迹分析确定兼容关系。

### 十四、推荐 Pivot 素材组织

| 素材属性                   | 示例               |
| ---------------------- | ---------------- |
| Entry Gait             | Run              |
| Entry Speed            | 4m/s             |
| Entry Contact          | Left Support     |
| Turn Side              | Right            |
| Motion Direction Delta | 135°             |
| Facing Delta           | 150°             |
| Braking Distance       | 0.8m             |
| Exit Speed             | 3.2m/s           |
| Exit Contact           | Right Contact    |
| Exit Gait Phase        | 0.5              |
| Supported Facing Mode  | OrientToMovement |

这里最重要的一点是，动画根旋转角度不一定等于运动方向改变角度。

所以我们应该分别分析这两个数值。

同时，对原地动画如果没有可信的根运动轨迹，就必须通过人工标注、外部动画数据或独立估计获取运动语义，不能假装知道它真实的制动距离。

### 十五、Pivot 需要多少种动画？

对于第一版高品质自由移动，我建议按照实际素材逐步建立能力。

| 建设等级 | 建议素材                   |
| ---- | ---------------------- |
| 基础   | 普通 Run、Start、Stop      |
| 一级   | 左右90°移动转向              |
| 二级   | 左右180° Pivot           |
| 三级   | 45°、90°、135°、180°变体    |
| 四级   | 不同步态、不同支撑脚的变体          |
| 五级   | 锁敌侧移、持武器、负重姿态          |
| 扩展   | 数据库检索与 Motion Matching |

不能要求每个角色都拥有全套排列组合。

一段左 Pivot 是否能够镜像生成右 Pivot，还需要考虑武器位置、骨架、装备、接触标记和根运动旋转的镜像正确性。

对于持盾、单手剑等明显不对称的动画，镜像未必适用。

### 第九部分：Pivot Selector 技术设计

### 十六、从规则判断升级为有限候选选择

我建议 KV 的 Locomotion Presentation Extension 提供两层选择机制。

第一层负责分类：当前需要 Moving Turn、Quick Turn、Pivot，还是 Turn In Place。

第二层负责在该动作族内部选择最适合的动画。

### 第一层：硬性过滤

| 条件                 | 判断内容            |
| ------------------ | --------------- |
| Capability         | 当前角色是否支持该动作族    |
| Ground State       | 是否满足地面移动条件      |
| Facing Mode        | 自由移动或锁敌         |
| Gait               | Walk、Run、Sprint |
| Rig Compatibility  | 骨架与素材是否兼容       |
| Motion Coverage    | 动画能否覆盖需求        |
| External Ownership | 是否被攻击、受击等外部动作接管 |

硬性条件不满足的动画，直接从候选集中排除。

### 第二层：连续代价评分

C_i =
w_\\theta E_{\\theta,i}
+w_v E_{v,i}
+w_f E_{foot,i}
+w_p E_{pose,i}
+w_d E_{distance,i}
+w_r E_{restart,i}

其中：

| 代价项 | 含义            |
| --- | ------------- |
|     | 素材转向角与目标角差异   |
|     | 素材入口速度与实际速度差异 |
|     | 支撑脚兼容程度       |
|     | 当前姿态与候选入口差异   |
|     | 制动及改向距离差异     |
|     | 不必要地重新启动动画的惩罚 |

各项需要进行归一化，否则以角度表示的误差和以米表示的误差无法合理比较。

这种设计已经具有一点 Motion Matching 的思想，但不需要建立完整的大规模逐帧数据库。

它只是针对有限数量的专用转向素材进行选择。

### 十七、交互实验：Pivot 候选选择器

### Pivot Candidate Resolver

目标转向角度

150°

实际入口速度

4.0m/s

当前语义支撑脚

左脚右脚

支撑脚不兼容惩罚

0.60

Pivot135_L

0.075

135° · 4m/s · 左脚入口

Pivot180_L

0.230

180° · 5m/s · 左脚入口

QuickTurn90

0.380

90° · 3m/s · 左脚入口

Pivot135_R

0.675

135° · 4m/s · 右脚入口

Pivot180_R

0.830

180° · 5m/s · 右脚入口

当前最低代价候选

### Pivot135_L

使用虚构动画素材及简化权重，只展示角度、入口速度和支撑脚如何影响选择。未加入真实姿态与轨迹，也未判定候选是否达到最低品质要求。

正式系统不能无条件选择代价最低的动画。

如果所有候选都不合适，就应该执行回退策略，而不是挑选一个相对没那么差、但仍然明显不合理的动作。

### 第十部分：Turn In Place 与 Root Yaw Offset

### 十八、原地转身为什么容易产生滑步？

这是第三人称控制器中非常常见的问题。

假设角色正在 Idle。

玩家转动摄像机或锁定另一个敌人，实体立即旋转90°。

如果角色的脚已经稳定接触地面，直接旋转整个 GameObject，就会使两只脚围绕实体中心产生滑动。

我们需要将实体朝向和视觉朝向适度分离。

这种视觉模型与实体朝向暂时不一致的机制，就是 Root Yaw Offset 一类技术所要解决的问题。

Lyra 的公开方案中，实体跟随控制器朝向，而 Idle 时根骨骼通过反向旋转维持原有表现；随后通过原地转身动画逐渐消除偏移。Epic Developer Community

### 十九、KV 如何独立设计 Root Yaw Offset？

设：

* ：实体朝向。

* ：视觉根偏移。

* ：视觉模型朝向。

则：

\\theta_v=\\theta_e+\\theta_o

如果实体从0°变为90°，为了暂时保留原本的视觉姿态，可以令：

\\theta_o=-90^\\circ

此时视觉模型仍然面向0°。

随后播放一段90° Turn In Place 动画，并根据动画实际转身曲线逐渐消除视觉偏移。

### 交互演示：Root Yaw Offset 的消除过程

### Root Yaw Offset · 原地转身模型

实体目标旋转角度

90°

转身动画进度

40

%

实体朝向

### 90°

视觉朝向

### 31.7°

剩余偏移

### -58.3°

使用 SmoothStep 模拟素材累计旋转曲线，展示角度关系。真实 Turn In Place 还需要动画中的换脚动作及支撑约束，本图不能模拟实际脚底运动。

### 二十、真实转身曲线应该从哪里来？

不是所有原地转身动画都以恒定速度完成旋转。

有些动作前半段准备发力，后半段快速旋转；有些动作先旋转上半身，随后下半身换脚。

因此 KV 应当优先使用 ACD 提取或人工制作的累计 Yaw 曲线。

Q(u)=\\text{素材从起点至 }u\\text{ 的累计偏转角}

每次更新计算：

\\Delta\\theta=Q(u_1)-Q(u_0)

再将这部分旋转交给明确的权威系统。

这里有两种不同实现路径。

| 路径              | 行为                    |
| --------------- | --------------------- |
| Entity Rotation | 使用动画旋转曲线驱动实体朝向        |
| Visual Offset   | 实体由外部控制，动画旋转曲线消除视觉根偏移 |

两者不能同时无条件应用。

如果一段动画保留了根节点旋转，又使用提取出来的 Yaw 曲线旋转实体，再额外旋转模型，就可能重复施加同一份旋转。

这与此前 ACD-05 三轴运动分析中的位移权威问题完全一致。

### 第十一部分：Orientation Warping · 动画方向适配

### 二十一、只有四方向素材如何实现任意方向移动？

这是一个非常重要的商业插件能力。

很多动画包只提供：

```text
Run_Forward
Run_Backward
Run_Left
Run_Right
```

如果角色需要向右前方30°移动，我们通常有两种处理方式。

第一种，混合前跑和右跑。

第二种，选择更接近的前跑动画，然后程序化调整下半身的运动方向。

第二种就是 Orientation Warping 的研究方向。

原始前向动画

上半身和下半身方向基本一致。

方向适配后的姿态

下半身适应运动方向，上身保留目标朝向。

Epic 的 Pose Warping 技术文档介绍了相关节点如何根据素材运动方向与角色实际运动方向调整姿态，并利用脊柱和足部骨骼配置保持合理的朝向及脚部位置。Epic Developer Community +1

### 二十二、KV 的独立实现思路

我建议分成以下五个步骤研究。

| 步骤  | 操作                  |
| --- | ------------------- |
| 1   | 选择原生运动方向最接近的动画样本    |
| 2   | 计算素材方向与目标运动方向的差值    |
| 3   | 在骨盆或下半身分配受限旋转       |
| 4   | 通过脊柱逐步补偿，使上半身保持目标朝向 |
| 5   | 调整足部目标，并执行必要的腿部 IK  |

基本方向误差为：

\\theta_w =
\\operatorname{SignedAngle}
(d_{source},d_{actual})

随后对 进行限制。

但限制角度不能只根据一个全局数值确定。它还需要考虑当前素材姿态、腿部伸展程度、支撑脚、武器持握及骨架结构。

### 二十三、方向适配能节省多少素材？

如果拥有完整四向素材，相邻素材夹角为90°。

选择最近方向时，需要的最大角度补偿为45°。

| 方向素材数量 | 均匀分布时最大最近方向误差 |
| ------ | ------------- |
| 1      | 180°          |
| 2      | 90°           |
| 4      | 45°           |
| 8      | 22.5°         |
| 16     | 11.25°        |

这只是几何覆盖误差，并不代表任何骨架都能接受45°的姿态扭曲。

我建议 KV 未来允许用户在三种策略之间选择。

* 纯 Mixer：通过相邻方向素材混合。

* 纯近邻加 Warping：选择最接近的素材后进行有限方向适配。

* Hybrid：混合邻近素材，再使用小幅 Warping 修正剩余误差。

第一阶段仍然优先使用现有 Mixer 与专用素材。Orientation Warping 需要骨骼姿态处理和 IK 基础，应该作为独立增强，而不是高级转向系统的前置阻塞条件。

### 第十二部分：A/D 狂按与方向稳定性

### 二十四、为什么旧项目容易出现疯狂摆头？

典型的错误流程是：

```text
按 A → 目标朝向左
按 D → 目标朝向右
按 A → 目标朝向左
按 D → 目标朝向右
```

每次输入都直接决定模型朝向，并触发新的转向动画。

如果再不断重置旋转插值或者 Pivot 播放时间，角色就可能在很短时间内反复改变姿态，却始终无法完成任何一次自然转向。

单纯降低旋转速度也不能彻底解决这个问题。

它只能让摆动幅度变小，但不会解决动画重复选择。

### 二十五、我建议建立三个方向层次

Raw Intent

原始玩家输入，立即提供给实际运动逻辑。

Motion Intent

考虑移动加速、制动、碰撞以及业务约束后的运动目标。

Committed Visual Direction

用于稳定选择当前动画及表现方向，允许在合理条件下重新规划。

视觉选择的短暂稳定性，不应该变成玩家输入延迟。

例如玩家突然反向，KCC 可以立即开始制动；但 KV 不必在同一瞬间重新启动一段完全不同的 Pivot。

它可以根据实际运动趋势、当前姿态和方向承诺规则决定接下来如何表现。

### 二十六、Hysteresis · 转向迟滞机制

假设我们规定运动方向差超过120°就进入 Pivot。

如果玩家输入在119°和121°之间不断变化，就可能造成：

```text
Moving Turn → Pivot → Moving Turn → Pivot
```

解决方式之一是采用不同的进入和退出阈值。

例如：

| 条件          | 示例角度 |
| ----------- | ---- |
| 进入 Pivot    | 125° |
| 退出 Pivot 候选 | 100° |

在100°—125°之间，系统保留原有分类，而不是每次重新判断。

假设性阈值示意。迟滞只用于稳定候选分类，不替代动作出口条件和紧急中断规则。

需要进一步组合以下机制：

| 机制                       | 作用               |
| ------------------------ | ---------------- |
| Angular Dead Zone        | 忽略很小的无意义方向变化     |
| Speed Dead Zone          | 防止低速方向不稳定        |
| Angular Hysteresis       | 防止分类阈值反复切换       |
| Minimum Dwell            | 限制表现状态无意义重启      |
| Candidate Switch Penalty | 优先保留已有合适候选       |
| Replan                   | 意图出现实质变化时重新选择    |
| Forced Override          | 允许受击、死亡等外部动作立即接管 |

### 二十七、恰好180°时如何判断左转还是右转？

这是另一个常被忽略的问题。

目标方向正好与当前方向相反时，左转180°和右转180°具有相同的几何距离。

如果直接依赖浮点计算的正负号，极小的输入噪声就可能让转身方向不断变化。

我建议优先依据以下信息确定转向方向：

* 当前已经承诺的转向侧。

* 当前实际角速度方向。

* 合适的支撑脚及可用 Pivot 素材。

* 明确的输入侧向趋势。

* 最后的确定性默认规则。

180°不能每次重新随机选择左右。

### 第十三部分：Pivot 如何处理新的移动请求？

### 二十八、转向中断应当根据运动阶段处理

| 当前 Pivot 阶段 | 玩家新输入  | 推荐候选行为          |
| ----------- | ------ | --------------- |
| 尚未明显制动      | 恢复原方向  | 取消 Pivot，继续原有循环 |
| 正在制动        | 保持目标方向 | 继续当前 Pivot      |
| 正在制动        | 改变目标方向 | 根据预测轨迹重新选择      |
| 支撑阶段        | 小幅调整方向 | 保留动作，有限适配       |
| 支撑阶段        | 强烈反向   | 重新规划或安全回退       |
| 正在重新蹬地      | 保持方向   | 完成步态交接          |
| 已进入新循环      | 再次反向   | 根据新速度重新判断 Pivot |

尤其需要防止一个隐蔽问题。

Pivot 的后半段，通常具有类似 Start 的重新加速过程。

如果 StartSelector 只判断当前速度较低且目标速度较高，就可能在 Pivot 尚未结束时错误地启动另一个 Start。

GASP 已明确针对这一情况加入了判断，同时为自由移动与侧移配置不同的 Pivot 分类条件。Epic Developer Community

我们应该独立实现同样的工程约束：当前过渡阶段拥有明确的退出和重新规划条件，不能被普通低速起步分类无条件覆盖。

### 第十四部分：与 KV 已有实验对照

### 二十九、现有技术是否已经解决高级 Pivot？

还没有。

上一轮读取的云端报告提供了很好的基础证据，尤其是 [MOVE-06—10 · TurnResponse](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Docs/Testing/TurnResponse/README.md?utm_source=chatgpt.com)。

历史30Hz实验：反向操作后300ms内，脚踝相对骨盆的最大单帧位置变化。包含摆动脚，不是世界空间滑步距离。

实验中，120ms线性权重过渡已经明显降低前后反向时的姿态变化峰值。

但是：

* 角色在原地播放。

* 实体朝向固定。

* 没有真实世界平移或旋转。

* 没有使用专用 Pivot 动画。

* 没有实际 KCC 制动与重新加速。

* 没有玩家实际操控验收。

所以严格来说，这组实验研究的是方向动画混合的连续性，还不是完整的高级转向系统。

现有基础非常值得保留，但下一阶段应该改变实验目标，而不是继续只调节80ms、120ms或160ms的淡变时长。

### 三十、可以直接比较的三段现有回放

| KV 历史演示   | 观察重点      |
| --------- | --------- |
| 前后反向权重过渡  | 不同淡变时间的效果 |
| 快速反向与动作中断 | 高频切换及中断   |
| 三种入口相位起步  | 入口姿态与步态关系 |

这些视频路径来自此前已读取的仓库实验报告。本轮没有重新下载视频或分析每一帧。

建议下一批实验就使用相同测试场景，加入真实专用转向素材，形成明确对照。

### 第十五部分：KV 高级转向系统架构

### 三十一、完整技术链路

```mermaid
flowchart TD
    A[Input / AI] --> B[Motion Intent]
    B --> C[Motion / KCC]
    B --> D[Movement Prediction]
    C --> E[Actual Movement Snapshot]
    D --> F[Turn Classifier]
    E --> F
    G[Facing Policy] --> F
    H[Current Pose / Gait] --> I[Turn Candidate Selector]
    F --> I
    J[ACD Motion Analysis] --> I
    K[Locomotion Profile] --> I
    I --> L[Transition Resolver]
    L --> M[KV Playback / Mixer]
    M --> N[Optional Orientation Warping]
    N --> O[Foot IK / Final Pose]
```

这只是一个逻辑职责图，不代表现在就需要创建十几个管理器。

第一版可以通过一个小型 Locomotion Presentation Controller 组织这些策略，并调用已有 KV Core。

### 三十二、推荐运行时上下文

```csharp
public struct LocomotionSnapshot
{
    public Vector3 ActualVelocity;
    public Vector3 DesiredVelocity;

    public float EntityYaw;
    public float VisualYaw;
    public float DesiredFacingYaw;

    public float TurnRate;
    public float DeltaTime;

    public double GaitPhase;

    public FacingMode FacingMode;
    public ContactState Contact;
    public bool IsGrounded;
}
```

这是候选数据契约，不是最终 API。

其中向量坐标空间、角度单位、真实接触与动画估计接触的区别，都必须在正式实现中明确。

表现控制器的输出则可以是：

```csharp
public struct TurnDecision
{
    public TurnFamily Family;
    public AnimationCandidateId Candidate;
    public EntryPolicy Entry;
    public TransitionSettings Transition;
    public float TargetVisualYaw;
}
```

需要再次强调：

TurnDecision 不应该直接修改角色实际位置。

如果某段 Pivot 需要以动画根运动驱动旋转和位移，必须由外部 Motion Adapter 明确接受对应运动请求，再交给 KCC 执行。

### 第十六部分：不同角色的转向能力配置

### 三十三、Locomotion Profile 应该允许怎样的自由度？

![Hoshizora Shuriken - Character Life Simulation by Jabali AI](https://images.openai.com/static-rsc-4/ogwT92ip84oV8t9EJtbgdbFGKfX8Kvxrwjt6dUgaPSITmzaMGM3xvvLGgC1OuT24wOmaKGD7ZdE94Yu1y1VDxfwHKDO7eePqxweovxtsgb31umKYi0xoceu6v_zYZBkC1QuZ1PlupFNbNkcol7ZBx2XWXMGTcN2GgptyIkijkTdj-BaoW9S4TzUOfTdqzfqc?purpose=fullsize)

轻型忍者

快速制动、灵活 Pivot、较短的表现承诺。

![Knight with a Huge Sword | Epic Battle Gear | AI Art Generator | Easy-Peasy.AI](https://images.openai.com/static-rsc-4/YQh6G3W67h4CpBtrTgrx5KNGeYLmnqakz3D-2kgJnD-PKE3ulUJjUE6sUo454EgSkqK0F696b-T-f-MMHTg9HU-HUmw8llpwMxChMzZxvRxogO_pZZ-WEgOrQhH1x42W9xvXxiqZ6K8lxRJnRKVvFqBZcyCwkCrykVtY0V7octHdja42lZp1d3KldoIqyRAF?purpose=fullsize)

重甲骑士

较大转弯半径、强调制动和支撑阶段。

![Scenario | The Creative AI Infrastructure](https://images.openai.com/static-rsc-4/FCNYdRSq9ytnVDN84gE2SDt5xVWTiphK9dltot54wfJ_ZqlV26eVHAFOl8koncY0g021M0Ecw9PNZIxlyxlNBSElFfEJjIEHGymZlruCEFo3zfNkVDvwMhFKsQouFkPavLXhtzlch9JRPQCE4yneXrIsk9Y0EImluTcK-_5kRK0CmaUQp9AUyZBqGRJ5gnhm?purpose=fullsize)

大型石像

低速转向、明显跨步，可能不支持快速180° Pivot。

![Risk of Rain 2: Alloyed Collective — Precio  en Switch | Historial de precios | PSprices](https://images.openai.com/static-rsc-4/6Iy_Fvr1bbRuXgc7lrTDIDFj0Y9jLwrYezU0Q7LTJwIlp9SzV_vZAMy7FzWJ26Dwq_XxY8RPWaOIkDGqREtWbHqOD_5Xad-CbQhLQnCZZij3B7vrNkZq8oor4rlIVBzdH3vI5gG7rrRkCu9F-rcX5B3Ygp8vBG8YXAGbxb6kzss60XQ6s8bmhSu_ofbXpR_a?purpose=fullsize)

漂浮机械体

不具有双足支撑机制，使用独立旋转及惯性策略。

| 配置            | 忍者  | 重甲骑士 | 石像     | 漂浮体  |
| ------------- | --- | ---- | ------ | ---- |
| Moving Turn   | 支持  | 支持   | 受限     | 支持   |
| Quick Turn    | 支持  | 受限   | 可禁用    | 可选   |
| Pivot         | 支持  | 支持   | 可禁用    | 不适用  |
| Turn In Place | 支持  | 支持   | 支持     | 独立旋转 |
| Foot Sync     | 双足  | 双足   | 双足或自定义 | 无    |
| Turn Lean     | 灵活  | 较小   | 素材驱动   | 可选   |

这才符合商业级动画插件的扩展性。

不能因为开发 KV 时主要使用人形角色，就让所有未来角色必须遵守双足 Pivot 的技术规则。

### 第十七部分：面向策划的高级转向编辑器

### 三十四、Turn Studio 设计

KV · Locomotion Turn Studio

设计原型

Profile

Human_Sword_Locomotion

Facing Mode

Orient To Movement

Current Candidate

Pivot135_Right_LFoot

素材轨迹

实际轨迹

支撑脚

| Entry Speed          | 4.0m/s       |
| -------------------- | ------------ |
| Requested Turn       | 150°         |
| Source Motion Turn   | 135°         |
| Direction Adaptation | 15°          |
| Entry Contact        | Left Support |
| Exit Phase           | 0.50         |
| Replan Count         | 1            |

设计示例，数据与轨迹均为假设，不连接当前 Unity 工程。

我希望未来策划能够在这个编辑器中直接完成以下工作：

| 制作操作         | 目的        |
| ------------ | --------- |
| 导入 Pivot ACD | 建立素材候选    |
| 标定进入速度与支撑脚   | 配置适用条件    |
| 预览根旋转及轨迹     | 检查素材运动性质  |
| 设置合法入口与出口    | 控制动作之间的衔接 |
| 配置转向分类阈值     | 制作角色移动风格  |
| 调整迟滞和重新规划条件  | 减少乱按引发的抖动 |
| 播放连续输入序列     | 检查实际表现    |
| 查看候选评分和拒绝原因  | 定位错误动画选择  |

其中最后一项非常重要。

如果角色向后转身却错误地选择了90° Pivot，策划需要知道这是因为入口速度、转向角度、支撑脚还是素材覆盖不足。

### 第十八部分：下一批真正值得制作的转向 Demo

### 三十五、KV Advanced Locomotion Showcase · Turn Edition

六个独立测试场景的设计示意，正式 Demo 应使用真实模型、动画、运动轨迹和操控输入。

每一个场景建议保留三种对照版本。

| 版本  | 技术                 |
| --- | ------------------ |
| A   | 基础 Mixer + 程序化旋转   |
| B   | 专用转向素材 + 步态入口选择    |
| C   | 专用素材 + 距离匹配 / 方向适配 |

我认为最值得优先完成的是以下四个：

| Demo     | 建议展示内容             |
| -------- | ------------------ |
| TURN-D01 | 高速奔跑连续绕圈，身体自然侧倾    |
| TURN-D02 | 前跑突然反向，Pivot后恢复奔跑  |
| TURN-D03 | 静止状态下连续左右转身        |
| TURN-D04 | 快速 A/D 交替，避免模型疯狂摆头 |

这四个场景分别验证弧线运动、专用转向、实体与视觉对齐、真实操作稳定性。

比继续制作只有固定视角、角色原地切换方向的测试视频，更接近你真正想要的商业级 Locomotion 展示。

### 第十九部分：工程验收

### 三十六、测试矩阵

LMX-07 · 高级转向验收

未来施工任务，尚未执行

### 0/14

TURN-AT01 · 角度计算

验证0°、±90°、180°、359°跨界及零速度输入。

TURN-AT02 · 自由移动

面向移动方向完成连续弧线转向。

TURN-AT03 · 锁敌移动

反向侧移时保持正确的目标朝向。

TURN-AT04 · 转向分类

不同速度和角度选择合理动画族。

TURN-AT05 · Pivot入口

根据真实素材兼容性选择支撑脚及入口。

TURN-AT06 · Pivot出口

自然交接至新方向的循环步态。

TURN-AT07 · 转向中断

制动、支撑及重新加速阶段分别测试新输入。

TURN-AT08 · 原地转身

实体和视觉根旋转不存在重复施加。

TURN-AT09 · 方向适配

有限角度修正后检查膝关节、足部及瞄准姿态。

TURN-AT10 · A/D压力

连续交替输入不会无限重启动画。

TURN-AT11 · 真实KCC

测量真实轨迹、支撑期间脚滑和碰撞反馈。

TURN-AT12 · 角色差异

缺少Pivot或非双足角色能够正常回退。

TURN-AT13 · 战斗接管

转向期间攻击、受击和闪避能够合法接管。

TURN-AT14 · 策划验收

无需修改C#即可配置两套不同转向风格。

复制验收清单

特别注意：TURN-AT11 必须与原地动画姿态测试分开。

我们需要测量真实支撑期间的足部世界空间位移，而不只是脚踝相对骨盆的变化。

### 第二十部分：策划向能力总结

### DCS-LMX07 · 高级转向与运动改向制作能力

| 编号   | 策划制作能力          | 解决的问题              |
| ---- | --------------- | ------------------ |
| DC01 | 配置自由移动与锁敌朝向模式   | 所有移动共用同一种朝向逻辑      |
| DC02 | 配置连续移动转向        | 小角度变化反复触发转身        |
| DC03 | 制作不同强度的身体转弯倾斜   | 跑步转弯缺乏惯性           |
| DC04 | 配置专用 Quick Turn | 大角度改向姿态生硬          |
| DC05 | 配置左右脚 Pivot 变体  | 反向时支撑脚不匹配          |
| DC06 | 配置不同速度的转向能力     | 低速和高速采用同一种表现       |
| DC07 | 制作自然原地转身        | 双脚随实体旋转滑动          |
| DC08 | 制作转向同时起步        | 背向起步直接旋转模型         |
| DC09 | 配置方向适配范围        | 动画素材方向覆盖不足         |
| DC10 | 调整方向迟滞与重新规划     | A/D 狂按造成摆头         |
| DC11 | 配置 Pivot 的进入与退出 | 转向与循环动画无法自然衔接      |
| DC12 | 配置不同角色的转向能力集合   | 全部角色被固定移动规则限制      |
| DC13 | 查看动画选择评分及失败原因   | 转向异常难以诊断           |
| DC14 | 可视化预览连续转向轨迹     | 单独预览 Clip 无法判断实际效果 |

最终，策划应当能够使用同一套 KV Runtime，制作具有完全不同运动特征的轻型刺客、普通战士、重甲骑士和大型怪物。

### 第二十一部分：技术选型与施工优先级

### 三十七、我建议选择的正式技术路线

| 阶段  | 推荐技术                       |
| --- | -------------------------- |
| P0  | 运动方向、实体朝向、视觉朝向分离           |
| P0  | Facing Policy              |
| P0  | 普通连续转向与合法回退                |
| P0  | 转向迟滞与重复请求保护                |
| P1  | 专用 Quick Turn / Pivot 选择   |
| P1  | 支撑脚入口和循环出口                 |
| P1  | Turn In Place              |
| P1  | 根旋转曲线与视觉偏移                 |
| P1  | 真实运动轨迹实验                   |
| P2  | Curved Run Mixer           |
| P2  | Turn Lean                  |
| P2  | Orientation Warping        |
| P2  | Refacing / Spin Transition |
| P3  | 预测轨迹检索与 Motion Matching    |

我不建议现在就为了高级转向而立即开发完整 Motion Matching。

首先应当证明，使用有限的 Start、Run、Turn、Pivot、Stop 素材，加上合理的选择、过渡、同步和运动控制，就能够制作一套高品质移动表现。

之后再让 MM 负责更加自动化的动画检索。

### 第二十二部分：本轮新增候选技术决议

### LMX-R217—R226 · 转向基础模型

| 编号   | 候选决议                                                     |
| ---- | -------------------------------------------------------- |
| R217 | 区分 Moving Turn、Quick Turn、Pivot、Turn In Place、Turn Start |
| R218 | 运动方向与实体朝向分离                                              |
| R219 | 实体朝向与视觉模型朝向允许受控分离                                        |
| R220 | Facing Policy 支持自由移动、目标、摄像机及外部朝向                         |
| R221 | 转向分类同时考虑速度和方向变化                                          |
| R222 | 低速时不使用无效速度方向进行分类                                         |
| R223 | 180°转向具有确定性的左右选择                                         |
| R224 | 普通连续转向优先保持循环步态                                           |
| R225 | 身体倾斜优先依据实际运动趋势                                           |
| R226 | 预留运动方向不变但身体重新面向的动画族                                      |

### LMX-R227—R236 · Pivot 与候选选择

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R227 | Pivot 具有制动、支撑、蹬地及离开语义     |
| R228 | ACD 分别记录运动改向与素材根旋转        |
| R229 | 转向素材支持入口速度和支撑状态           |
| R230 | 转向候选先进行合法性过滤              |
| R231 | 合法候选采用可解释的连续代价评价          |
| R232 | 不强制选择品质不合格的最低代价候选         |
| R233 | Pivot 出口与目标循环相位交接         |
| R234 | Pivot 后半段不被普通 Start 无条件覆盖 |
| R235 | 转向支持受控重新规划与紧急接管           |
| R236 | 素材镜像必须验证武器、骨架及运动语义        |

### LMX-R237—R246 · 方向适配、操作与工具

| 编号   | 候选决议                         |
| ---- | ---------------------------- |
| R237 | 原地转身采用明确的旋转权威                |
| R238 | 根旋转曲线避免被重复应用                 |
| R239 | 研究受限的 Root Yaw Offset        |
| R240 | Orientation Warping 作为独立高级增强 |
| R241 | Warping 需要骨架、脊柱及足部约束         |
| R242 | 原始输入与表现方向承诺分离                |
| R243 | 采用迟滞机制稳定转向候选分类               |
| R244 | 不为全部角色强制配置相同转向能力             |
| R245 | Turn Studio 提供轨迹、入口及候选诊断     |
| R246 | 真实运动 Demo 同时验收响应、姿态及足部稳定性    |

此前累计

### 216

本轮新增

### 30

累计候选决议

### 246

### 第二十三部分：总体研究进度

KV-LMX 专项研究

8 / 12 · 66.7%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 生命周期与中断

LMX-06 · Start、Stop、Restart

LMX-07 · 高级转向与 Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器与综合验收

### 下一章 · LMX-08：Distance Matching 距离匹配

下一章会正式研究如何将此前所有起停、Pivot 和落地动画与真实运动轨迹结合起来。

| 技术                        | 解决的问题                   |
| ------------------------- | ----------------------- |
| Distance Curve Extraction | 从动画提取累计距离曲线             |
| Distance-to-Time Mapping  | 根据运动距离反求素材时间            |
| Start Distance Matching   | 起步节奏与实际加速协调             |
| Stop Distance Matching    | 收步位置与实际停止位置协调           |
| Pivot Distance Matching   | 制动及反向发力与轨迹协调            |
| Landing Distance Matching | 落地动画与接地时刻协调             |
| Stop Prediction           | 预测真实制动距离                |
| Playback Rate Limits      | 防止动画出现极端变速              |
| Collision Recovery        | 碰墙后重新调整动画表现             |
| Distance + Gait Handoff   | 距离驱动与循环步态的交接            |
| Distance Curve Editor     | 策划可视化分析及编辑运动数据          |
| ACD / Motion Integration  | 与此前三轴 MotionProfile 的关系 |

我认为 Distance Matching 是目前 KV 非常值得重点研究的一项技术。

因为我们现在已经有：

* ACD 素材分析研究。

* XYZ 和 Yaw 运动曲线方案。

* TimeMap 时间映射。

* 步态同步。

* Start、Stop、Pivot 专用动作分类。

距离匹配能够将这些此前相对独立的研究成果连接起来。

\*\*本轮研究边界：\*\*本次重新检索了 Epic、Animancer 的公开技术资料、游戏技术演示和人体转向研究，并沿用上一轮已经读取的 KV 云端实验报告。没有重新运行 Unity、检查未提交代码或验证真实 Pivot 素材。角度阈值、候选评分、转弯模型及编辑器均属于独立设计方案，不是已经通过生产验收的实现。可见性专项继续悬置，所有新增决议保持候选状态。

本轮最重要的结论是：真正自然的转向，不是将一个正在奔跑的角色旋转180°，而是让角色合理地结束旧方向的运动，并以合适的身体姿态建立新方向的运动。

思考了 57s

### LMX-08 · Distance Matching 距离匹配与运动驱动动画

Distance-to-Time Mapping · Motion Analysis · Start / Stop / Pivot / Landing

KV-LMX 主线研究进度 · 本轮目标

### 9 / 12

### 75%

继承 LMX-R001—R246，本轮新增决议从 R247 开始。KV-ELS 可见性优化专项继续悬置。

这一章将把此前的 ACD 三轴运动分析、TimeMap、步态同步、Start、Stop 和 Pivot 真正连接起来。

我认为 Distance Matching 是 KV 在引入完整 Motion Matching 之前，最值得实现的高级 Locomotion 技术之一。

它解决的是一个普通动画系统很少认真处理的问题：

动画正在表现的运动进度，是否与角色在游戏中实际发生的运动进度一致？

例如角色已经完成制动，但 Stop 动画还在迈步；角色已经跑出一米，但 Start 动画仍然处于蹬地准备阶段；角色已经接触地面，但落地动画仍未伸出双腿。

这些问题不能单纯依靠 CrossFade 解决。

### 一、Distance Matching 到底改变了什么？

传统时间驱动动画

距离驱动动画

普通动画播放解决的是：

Time\\rightarrow Pose

Distance Matching 解决的是：

Distance\\rightarrow Time\\rightarrow Pose

它没有创造新的动画姿态，也没有直接修改骨骼，而是改变了选择动画姿态的依据。

这使得它能够与我们此前设计的 TimeMap、ACD 和 KV 手动采样机制自然结合。

### 二、本轮需要解决的实际问题

| 场景            | 距离匹配的作用           |
| ------------- | ----------------- |
| Start         | 起步动画与实际加速过程协调     |
| Stop          | 收步姿态与剩余制动距离协调     |
| Pivot         | 制动、反向支撑和重新发力协调    |
| Landing       | 根据距离地面的高度选择预落地姿态  |
| Walk / Run    | 在适用条件下协调移动速度与周期推进 |
| Turn In Place | 使用类似思想按剩余旋转角度采样   |
| Vault         | 根据障碍物及相对运动进度协调动作  |
| Interaction   | 使接近目标的表现与空间距离协调   |

最后两项属于后续扩展。距离匹配本身并不能完成完整的障碍跨越或双人空间对齐。

### 第二部分：公开技术资料与游戏演示

### 三、UE 已经提供了哪些距离匹配能力？

本轮重新查阅了 Epic 的 Distance Matching 官方文档及相关 API。

UE 将距离匹配区分为三种主要操作：

| 公开技术                              | 职责                  |
| --------------------------------- | ------------------- |
| Distance Match to Target          | 根据距离目标还有多远，查找对应素材时间 |
| Advance Time By Distance Matching | 根据本次实际移动距离，推进动画     |
| Set Playrate to Match Speed       | 根据移动速度调整动画播放倍率      |

Epic Developer Community +2

尤其值得注意的是，Epic 的 API 文档明确指出：根据剩余距离直接定位 Stop 动画时间，并不会自动保持之前 Jog 循环的步态相位。

这意味着 Distance Matching 不能取代我们此前研究的 Semantic Phase Sync 和 Pose Entry Selection。

它们解决的是不同问题。

### 四、建议观看的 Locomotion 技术演示

![Distance Matching in Unreal Engine | Unreal Engine 5.7 Documentation | Epic Developer Community](https://images.openai.com/static-rsc-4/mKs4oMDFwBnjLaCoIlt91bdjjwkE23B3_iCR8AhD0-FiggJJHVYdsLzkbrUnk8mXut08EFGFNt2g9kVdmbkoZ3GPnC7Zpy9cnbJrKQr3N67dn27GRU8FJOBRQEgVzkzMlP4FvVupGgRh6imMXn81KDYRULa2Ctu2hJLYy_FXXhEfWQ6zR6D2uBqyigN7vVuB?purpose=fullsize)

01 · Epic Distance Matching 官方演示

通过改变角色与地面的距离，观察腿部提前伸展及落地准备姿态。

[查看官方动态图示及技术文档](https://dev.epicgames.com/documentation/zh-cn/unreal-engine/distance-matching-in-unreal-engine?utm_source=chatgpt.com)

![Adapting Lyra animation to your UE5 game - Unreal Engine](https://images.openai.com/static-rsc-4/dHGrc5Wjjygd0NWjkBE7GVueFLBGabufzAyA40Ot0UhhaoEQQNt-Mf0rURA7eX8l8UTe_a0ZOA3pjdt9eCIVuQe0C86my2Hih4uwD7UsJ8Wj0EvF8_rpPqJazHkXROr2rmSLiwdBnM-P6vW8FGXdqP1bP2OQSra1ot6BThur-5Vxluf36hEvF8MG-ZGOszTT?purpose=fullsize)

02 · Lyra 起步与步幅适配

Lyra 在起步阶段优先使用距离匹配，接近持续慢跑状态时，逐渐引入步幅适配。

[查看官方技术说明](https://dev.epicgames.com/documentation/zh-cn/unreal-engine/animation-in-lyra-sample-game-in-unreal-engine?utm_source=chatgpt.com) Epic Developer Community

![Distance Curve Modifier generate flat line even in example Lyra start project in UE 5.6 - Character & Animation - Epic Developer Community Forums](https://images.openai.com/static-rsc-4/yTozXBjmXAl1qCW3V29PYX9ArQ4EuMpMiU5qRKorlm80R-x-X6l67AWOvL7AZ-1gxbT8wJbLOxlgVFbZQCy90O0hOYhO3m4x7kzPz0IJ6CnIlmG_gQFlWKA0wyWXFu1FW3aO5Cdb-OYMfKA-QZPNIvFm_wM1XN0i4_C7vq2WHH3ym4qa9B4xc1F0-6uGZOd3?purpose=fullsize)

03 · Smooth Start Animations

重点观察 Idle → Start → Run 的完整动画链路。

[观看起步技术演示](https://www.youtube.com/watch?v=AmwiPpD5aSw&utm_source=chatgpt.com) Episode 23 - YouTube

![Distance matching Stop animations - Character & Animation - Epic Developer Community Forums](https://images.openai.com/static-rsc-4/ODx3JRllQCJo9VEKdLTvzNwNhzJh25eBDNkLKg57P8lG3m-wTmMFyk8RJnnBZt1r-_gps-WSyrnqtUON4UNWq4cGOn_QbkYi_cDU98t7J5YgvRsc3_uUanKtq4sYxQm6To-5C7MSDqFUJlWOzuw7kX20O-puhQh4th3XjM44v6yV20nMkAVqDd93gYjxc4ee?purpose=fullsize)

04 · Distance Matching & Sync Markers

将停止距离预测、脚步同步及惯性过渡结合。视频约52分钟处进入停止距离匹配的实现部分。

[观看技术课程](https://www.youtube.com/watch?v=sEwj3nuc0uE&t=3120s&utm_source=chatgpt.com) YouTube

这里最值得学习的是 Lyra 的技术组合，而不是某个孤立的动画节点。

起步阶段优先保证正确的发力姿态，持续运动阶段再通过步频和步幅适配保持运动一致性。

这是一条不依赖完整 Motion Matching，也能够逐步提高 Locomotion 品质的路线。

本轮核查了上述视频的公开标题、内容说明及官方技术资料，未逐帧观看和测量全部视频。

### 第三部分：Distance Matching 与现有 KV 的关系

### 五、我们是否需要重新开发动画播放器？

不需要。

本轮重新读取了云端历史提交 `3b8f407` 中的两个核心文件：

* [ActionClipTimeMap.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ActionClipTimeMap.cs?utm_source=chatgpt.com)

* [ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com)

现有 KV 已经具备相当重要的技术基础。

| 现有能力                              | 对距离匹配的价值            |
| --------------------------------- | ------------------- |
| ActionClipTimeMap.SampleSeconds() | 外部参数到素材时间的映射思想      |
| ClipPlayback.Seek()               | 单动画的显式时间采样          |
| SeekTarget()                      | 设置目标 Playable 时间并求值 |
| SampleSpeedBlendPhase()           | 使用外部步态相位控制多个动画的采样位置 |
| GaitCycle                         | 距离匹配结束后的循环步态交接      |
| PlayableGraph 手动求值                | 支持非线性动画时间控制         |

但是现有 `ActionClipTimeMap` 主要解决的是动作逻辑进度经过积分速率曲线后，如何映射至素材时间。

它不是距离曲线，也没有提供通用距离反查接口。

因此我建议新增独立的 `DistanceTimeMap`，复用现有播放底层，而不是修改 `ActionClipTimeMap` 的原有语义。

Action Time Mapping

ActionProgress → ClipTime

Gait Phase Mapping

GaitPhase → ClipTime

Distance Time Mapping

MotionDistance → ClipTime

KV Playback Runtime

统一消费解析完成的素材采样时间

多种时间映射策略，共用一个动画播放系统。

这应该成为 KV 长期架构的核心原则。

### 第四部分：从 XYZ 三轴 MotionProfile 到距离曲线

### 六、Distance Curve 究竟是什么？

我重新阅读了此前保存的《XZY三轴MotionProfile位移曲线.txt》。

其中已经讨论过一条运动提取流程：

```text
Root Motion
    ↓
采样
    ↓
平滑
    ↓
关键点提取
    ↓
曲线拟合
    ↓
AnimationCurve
```

这条流程可以进一步服务于距离匹配。

但需要区分：

三轴运动曲线描述角色怎样移动，距离匹配曲线描述某种运动进度对应哪个动画时间。

假设 ACD 已经提取素材根节点的位置：

P(t)=(X(t),Y(t),Z(t))

则可以从这份原始轨迹派生出不同的距离曲线。

| 曲线类型               | 数学语义            | 适用场景          |
| ------------------ | --------------- | ------------- |
| Forward Distance   | 沿参考前方的投影位移      | 正向起步          |
| Planar Travel      | 水平运动累计路程        | 弧线移动、起步       |
| Remaining Distance | 距离指定停止位置的剩余运动距离 | Stop          |
| Signed Distance    | 相对于指定位置的有符号进度   | Pivot         |
| Vertical Distance  | 相对于目标高度的垂直距离    | Landing       |
| Angular Distance   | 累计或剩余旋转角度       | Turn In Place |

其中 Unity 使用 XZ 作为默认水平面、Y 作为竖直轴，与 UE 的坐标约定不同。

KV 应明确保存坐标空间、参考方向和单位，而不是直接照搬 UE 的轴命名。

### 七、累计路程不等于起点与终点之间的距离

例如角色向前跑2米，再向后跑2米。

| 指标     | 数值  |
| ------ | --- |
| 累计运动路程 | 4m  |
| 起终点净位移 | 0m  |
| 最大前进距离 | 2m  |

如果我们将净位移直接用作整个 Pivot 动画的时间驱动参数，就可能无法区分反向前与反向后的姿态。

因此 `DistanceCurve` 不能只包含一个 AnimationCurve，还必须明确它的距离计算语义。

### 八、建议使用累计采样构建距离曲线

对于水平累计路程：

D_0=0D_i=D_{i-1}+
\\sqrt{(X_i-X_{i-1})^2+(Z_i-Z_{i-1})^2}

这种方法具有一个很好的数学性质：累计路程不会减少。

但它也可能失去一些信息，例如角色当前是向前还是向后移动。

所以 ACD 必须继续保留原始 XYZ 轨迹，而不能提取距离之后就删除原始运动数据。

### 推荐的数据派生关系

ACD · Raw Motion Samples

Source Time、XYZ、Root Rotation

MotionProfile

可编辑的运动位移方案

Distance Curve

距离与素材时间关系

Trajectory

空间路径及旋转信息

三者可以来源于同一份素材分析数据，但具有不同职责。

如果策划为了战斗手感将 MotionProfile 的前进距离从1米修改为3米，ACD 中的原始运动距离不应该因此自动变成3米。

### 第五部分：Distance-to-Time 的数学原理

### 九、如何根据距离反求动画时间？

假设我们有一段起步素材，其累计运动距离为：

| 素材时间 | 累计运动距离 |
| ---- | ------ |
| 0.0s | 0.00m  |
| 0.1s | 0.05m  |
| 0.2s | 0.18m  |
| 0.3s | 0.38m  |
| 0.4s | 0.65m  |
| 0.5s | 0.96m  |
| 0.6s | 1.34m  |

当角色实际向前移动了0.5米时，我们需要找到：

D(t)=0.5

0.5米位于0.38米和0.65米之间。

因此可以进行局部线性反插值：

\\alpha=\\frac{0.5-0.38}{0.65-0.38}t=0.3+\\alpha(0.4-0.3)

结果约为0.344秒。

这意味着即使游戏中的实际经过时间只有0.25秒，动画也可以采样至素材的0.344秒位置。

### 十、交互实验：距离反查动画时间

### KV Distance Time Map · 反向查找实验

角色已移动距离

0.50m

反求素材时间

### 0.344s

素材进度

### 57.4%

使用假设性的单调距离采样进行分段线性反查，不包含骨骼姿态、变速限制或实际物理模拟。

从实现角度看，如果离线阶段已经构建单调采样数组，那么运行时只需要二分查找与局部插值。

时间复杂度为：

O(\\log N)

没有必要第一版就使用复杂的数值优化算法。

### 第六部分：距离曲线最容易出现的三个问题

### 十一、问题一：曲线有平台区间怎么办？

假设 Start 动画前100ms正在进行重心调整，还没有发生明显根位移。

```text
时间：0.00  0.05  0.10  0.15  0.20
距离：0.00  0.00  0.00  0.08  0.18
```

此时查询距离0米，可能对应多个时间。

因此距离反查不一定是唯一解。

建议提供以下平台处理策略：

| 策略               | 行为             |
| ---------------- | -------------- |
| FirstArrival     | 返回第一次到达该距离的时间  |
| LastExit         | 返回该距离区间的最后时间   |
| ClosestToCurrent | 选择最接近当前播放位置的解  |
| ReturnInterval   | 返回完整合法时间区间     |
| TimeDriven       | 在该平台区间按照时间正常推进 |

对于起步动画，我更推荐使用混合时间策略：

准备阶段按时间推进，产生明显位移后切换距离驱动。

否则角色可能因为没有移动而永远停留在 Start 的第一帧。

### 十二、问题二：非单调距离不能直接反查

尤其是 Pivot。

角色向前运动到支撑点，然后向后移动。

如果仅根据某个轴向位置查找动画时间，系统可能突然从制动阶段跳到重新加速阶段。

解决方案有三种。

| 方案      | 特点              |
| ------- | --------------- |
| 累计路程    | 保持非递减，但丢失方向信息   |
| 有符号事件距离 | 用支撑点作为零点，区分前后阶段 |
| 分段单调映射  | 每个运动阶段单独进行距离反查  |

对于正式 Pivot，我推荐第三种作为主要研究路线。

这样可以明确限制反查只能发生在当前合法运动阶段内。

### 十三、问题三：曲线拟合破坏单调性

这与我们此前的 XYZ MotionProfile 研究直接相关。

普通 Catmull-Rom 或 Hermite 曲线可以改善插值表现，但不能保证曲线始终单调，也不能仅凭采用这些样条就保证二阶导数连续。

如果拟合过程中产生过冲，原本应该持续增加的距离曲线可能出现局部下降。

那么二分查找的数学前提就被破坏了。

普通样条示意

保形单调拟合

因此应当区别两种拟合需求。

| 用途              | 曲线要求                |
| --------------- | ------------------- |
| MotionProfile   | 轨迹质量、速度连续性、符合原有运动趋势 |
| DistanceTimeMap | 可反查、单调、误差受控、边界正确    |

第一版 DistanceTimeMap 建议使用分段线性采样。

后续如果需要更加平滑的采样速度，再研究 PCHIP 等单调三次插值方法。

不能为了让曲线在 Inspector 中看起来更加漂亮，就损害它的数学可靠性。

### 第七部分：Start Distance Matching

### 十四、起步动画如何跟随实际加速？

假设 Start 动画的原始速度逐渐从0增加到4m/s。

现在玩家使用不同角色，具有不同加速能力。

同一段动画应该可以适配这些角色，但不能无限拉伸。

快速加速的角色，需要更快进入动画中对应高速移动的姿态。

慢速加速的角色，则应该在素材中停留更长时间。

但如果二者差异太大，说明可能需要不同的起步素材或步幅修正。

### 十五、增量式距离匹配

与每帧使用起点累计距离重新查询相比，还可以使用增量式求解。

设当前素材时间为 ，本次 KCC 实际移动距离为 。

则：

d^\*=D(t_n)+\\Delta dt^\*=D^{-1}(d^\*)

这个方法的价值是，它直接从当前动画采样位置开始推进。

如果此前为了避免极端变速而限制了采样进度，就不必无条件在下一帧追赶所有历史距离误差。

两种方法的区别如下：

| 方法       | 特点                    |
| -------- | --------------------- |
| 累计绝对距离匹配 | 长期进度一致性较强，但可能积累较大追赶需求 |
| 增量距离匹配   | 更容易局部限制变速，但可能积累运动进度误差 |

KV 应明确提供相应误差处理策略，而不是在两个方法之间隐式切换。

### 第八部分：Stop Distance Matching

### 十六、为什么 Stop 应该按剩余距离驱动？

起步关心已经移动了多远。

停止更关心：距离完全停止还有多远。

假设一段停止动画具有以下运动曲线。

| 素材时间 | 已移动距离 | 剩余距离  |
| ---- | ----- | ----- |
| 0.0s | 0.00m | 1.20m |
| 0.1s | 0.40m | 0.80m |
| 0.2s | 0.72m | 0.48m |
| 0.3s | 0.96m | 0.24m |
| 0.4s | 1.12m | 0.08m |
| 0.5s | 1.20m | 0.00m |

如果当前角色预计只需要0.48米就能停止，那么从运动距离角度看，Stop 动画的0.2秒附近就是一个匹配候选。

但它不一定是最合适的入口。

因为当前角色的支撑脚、身体姿态可能与该时间点不兼容。

因此 Stop 的完整选择应该是：

```text
预测停止距离
        ↓
筛选合适的 Stop 素材
        ↓
查找距离匹配的入口
        ↓
检查支撑脚与姿态兼容性
        ↓
受限过渡并继续距离匹配
```

### 十七、停止距离动态实验

### Stop Distance Matching Lab

初始跑步速度

4.0m/s

制动减速度

8m/s²

已经制动时间

0.00s

当前实际速度

### 4.00m/s

预计剩余停止距离

### 1.000m

距离匹配采样时间

### 0.050s

素材匹配状态

距离范围内

使用假设的0.5秒Stop素材及理想匀减速模型。超过素材范围时这里只展示边界值；正式系统需要重新选择素材或执行回退，不能直接认为匹配成功。

### 十八、真实游戏中的停止距离怎么预测？

理想匀减速模型是：

d=\\frac{v^2}{2a}

但真实 KCC 可能同时具有：

摩擦力、不同地表的移动参数、速度相关减速、坡度、碰撞、外部击退和动态加速度。

所以最终不应该只依赖上述公式。

我建议提供两种预测接口。

| 预测策略                  | 应用                        |
| --------------------- | ------------------------- |
| Analytical Prediction | 已知简单运动模型，直接计算             |
| Simulation Prediction | 复制或近似真实运动积分规则，预测短时间内的制动轨迹 |

KV 通用插件负责消费预测结果。具体的 ARPG 停止距离预测算法由 Motion/KCC 适配层提供。

### 第九部分：播放速率限制

### 十九、Distance Matching 最容易造成什么新问题？

它可以让动画时间突然向前跳跃。

例如：

```text
上一帧素材时间：0.200s
距离匹配目标：  0.350s
实际帧时间：    0.0167s
```

那么这一帧的等效播放倍率约为：

r=\\frac{0.350-0.200}{0.0167}\\approx9

这可能产生比普通 CrossFade 更明显的姿态跳变。

因此距离匹配必须具备受约束的采样推进。

r_{required}=\\frac{t^\*-t_n}{\\Delta t}r_{applied}=
\\operatorname{clamp}(r_{required},r_{min},r_{max})t_{n+1}=t_n+r_{applied}\\Delta t

Epic 的增量距离匹配 API 同样提供有效播放倍率限制。Epic Developer Community

### 二十、交互实验：匹配精度与动画品质的取舍

### Distance Matching · Play Rate Clamp

当前素材时间

0.20s

距离匹配目标时间

0.35s

最大允许播放倍率

1.50×

30Hz60Hz120Hz

理想匹配所需倍率

### 9.00×

实际采用倍率

### 1.50×

本帧采样时间

### 0.225s

剩余时间误差

### 125ms

简化的单帧前向推进模型。最大倍率限制保护姿态连续性，但会产生剩余匹配误差；本实验未模拟误差后续处理。

这里存在一个不可回避的取舍：

* 严格匹配距离，可能产生极端变速。

* 严格限制播放倍率，可能产生运动与姿态误差。

因此系统需要进一步选择如何处理剩余误差。

| 误差情况    | 推荐处理    |
| ------- | ------- |
| 小误差     | 接受或有限追赶 |
| 持续误差    | 使用步幅适配  |
| 大误差     | 更换兼容素材  |
| 目标突然变化  | 重新规划    |
| 动作已不再适用 | 退出距离驱动  |

绝不能保证在所有情况下既完全匹配距离，又完全保持动画原生节奏。

### 第十部分：Pivot Distance Matching

### 二十一、Pivot 为什么不能只使用一条 Stop 曲线？

Pivot 同时包含停止趋势与新的起步趋势。

因此可以以关键支撑点为中心，将动作划分为多个阶段。

| 阶段                   | 推荐驱动方式       |
| -------------------- | ------------ |
| Approach / Brake     | 剩余制动距离       |
| Plant / Rotate       | 时间、接触语义、角度进度 |
| Push Off / Departure | 新方向累计移动距离    |
| Cycle Handoff        | 共享步态相位       |

其中 Plant 阶段尤其重要。

如果角色在此阶段几乎不发生平移，却需要完成脚部支撑和身体旋转，纯平移距离驱动就可能失效。

此时应该切换到时间或角度驱动。

### 二十二、将距离匹配推广为分阶段运动映射

这可能成为 KV 相当有价值的独立技术方向。

我暂时将它称为 Segmented Motion Mapping（分段运动映射）。

```text
Pivot ACD
├── Segment A：Remaining Distance
├── Segment B：Angular / Time
├── Segment C：Accumulated Distance
└── Exit：Gait Phase
```

它并不是一个新动画播放器，而是一套对现有采样时间解析方式的组合。

不过第一版不需要立即开发通用节点图。

先为 Start、Stop 和 Pivot 分别提供明确策略，等公共需求稳定之后，再决定是否将它们统一为通用的分段映射配置。

### 第十一部分：Landing Distance Matching

### 二十三、落地动画为什么不应该只根据 Grounded 播放？

传统跳跃动画状态可能是：

```text
Jump → Fall → Grounded → Land
```

即只有角色已经接触地面，才开始播放 Land 动画。

但自然的落地表现通常包含接触之前的准备动作。

落地动作的概念分解：接触之前准备，接触之后承受冲击并恢复姿态。

我建议将 Landing 分为两个不同的时间控制阶段。

| 阶段       | 控制方式               |
| -------- | ------------------ |
| Pre-Land | 根据预计地面距离匹配动画准备姿态   |
| Impact   | 由 KCC 真实接地事件确认     |
| Recovery | 根据落地强度、动作时间及退出条件播放 |

例如一段落地动画在素材进度60%时发生脚部触地。

那么真实角色接近地面时，可以逐渐推进至60%附近。

但只有 KCC 确认真实接地后，才允许逻辑进入已经落地的状态。

这可以避免角色仍然处于空中，却因为距离估计错误提前播放落地冲击反馈。

### 二十四、不同高度的跳跃如何共享落地素材？

可以进一步结合预计落地速度与距离。

h(t)=h_0+v_{y0}t-\\frac12gt^2

在简单重力模型下，可以求解预计接地时间。

但对于实际地形，必须考虑斜坡、台阶、移动平台及其他地面变化。

因此通用 KV 最好消费以下外部数据：

| 参数                      | 用途          |
| ----------------------- | ----------- |
| GroundDistance          | 当前与候选接触面的距离 |
| PredictedImpactTime     | 预计接地时间      |
| PredictedImpactVelocity | 预计撞击速度      |
| GroundNormal            | 接触面法线       |
| IsGrounded              | 权威接地结果      |

策划可以进一步根据预计撞击速度选择 SoftLand、NormalLand 和 HeavyLand，而不必仅仅根据角色从多高的位置跳下来。

同样，Landing 动画不能反过来决定角色是否已经真实接地。

### 第十二部分：Distance Matching 与其他高级动画技术的关系

### 二十五、这几个技术到底有什么区别？

这是本章需要彻底明确的问题。

| 技术                  | 主要改变什么      | 实际用途           |
| ------------------- | ----------- | -------------- |
| Distance Matching   | 动画采样时间      | 运动进度与动画姿态对应    |
| Speed Matching      | 整体播放倍率      | 稳定移速下减少步频失配    |
| Semantic Phase Sync | 动画间的时间对应关系  | 左右脚步态协调        |
| Pose Matching       | 动画入口位置或候选素材 | 减少姿态交接差异       |
| Orientation Warping | 身体各区域的方向    | 扩展有限方向素材       |
| Stride Warping      | 步幅和足部运动范围   | 适配实际移动速度       |
| Motion Warping      | 根运动空间轨迹     | 对齐目标位置及方向      |
| Foot Lock           | 支撑脚空间约束     | 减少接触期间脚滑       |
| Motion Matching     | 动画数据库中的候选选择 | 自动选择符合姿态与轨迹的运动 |

逻辑职责示意，不表示所有技术必须按固定顺序串联，也不表示每个角色都需要启用所有能力。

其中 Distance Matching 可以独立存在，也可以成为其他高级技术的一部分。

不必等待 Motion Matching 完成之后才开发它。

### 第十三部分：Motion/KCC 运动反馈

### 二十六、距离匹配到底应该使用哪一种位移？

假设 MotionProfile 本帧请求角色移动0.1米，但是 KCC 检测到墙壁，实际上只允许移动0.02米。

KV 应该使用哪个距离？

对于当前 Movement-driven ARPG，我建议优先使用经过分类的实际自主运动位移。

| 数据               | 含义             |
| ---------------- | -------------- |
| Requested Delta  | Motion 希望发生的位移 |
| Actual Delta     | KCC 最终允许的位移    |
| Locomotion Delta | 由自主移动产生的有效位移   |
| External Delta   | 击退、强制移动等外部位移   |
| Platform Delta   | 移动平台造成的位移      |
| Correction Delta | 穿透修正、网络校正、瞬移等  |

不能直接使用所有世界空间位移的模长。

例如角色站在移动的平台上，虽然世界位置每秒移动3米，但角色本身并没有迈步。

如果将平台移动也计入累计起步距离，就可能错误推进跑步动画。

同样，网络位置校正、穿透修复和传送也不应该被解释为角色正常迈步。

### 二十七、碰墙后动画应该如何恢复？

假设角色正在 RunStart，突然撞墙。

此时实际位移接近零，纯距离驱动可能让动画停止在身体前倾、单脚抬起的姿态。

这并不是合理的最终表现。

推荐处理流程：

```mermaid
flowchart TD
    A[Start 或 Pivot 正在执行] --> B{实际运动是否受阻}
    B -->|否| C[继续距离匹配]
    B -->|是| D{仍有有效自主运动}
    D -->|是| E[根据有效位移受限推进]
    D -->|否| F{是否持续受阻}
    F -->|否| G[短暂保持或有限时间推进]
    F -->|是| H[退出当前运动匹配]
    H --> I[Blocked Pose / Stop / Idle]
```

如果没有专用的撞墙动画，也应具备普通停止或待机回退。

关键是防止无限冻结在不稳定的运动姿态。

### 第十四部分：Distance Matching 与事件系统

### 二十八、距离匹配导致时间跳跃，Marker 怎么处理？

此前我们已经研究过 ActionMarkerCursor、语义事件跨越和 Seek。

距离匹配必须继续遵守这些边界。

假设某个落脚 Marker 位于素材时间0.3秒。

本次距离匹配将动画从0.28秒推进至0.34秒。

虽然没有精确采样0.3秒，语义事件依然发生了跨越。

但是有必要区分三种不同操作。

| 操作                     | 事件处理               |
| ---------------------- | ------------------ |
| Preview Seek           | 静默预览，不派发事件         |
| Runtime Advance        | 按合法时间区间处理事件跨越      |
| Recovery / Replan Seek | 根据明确策略重建游标，避免补播旧事件 |

对于 Locomotion 的脚步事件，还必须检查同步组去重与实际接触条件。

对于 ADS，则不能因为 KV 改变素材时间而擅自改变 ActionClock。

Distance Matching 可以控制移动动画和获得明确授权的表现时间，但不能隐式改变攻击判定、动作硬直或取消窗口。

未来如果确实需要让某个战斗动作采用距离驱动的逻辑时间，那应该作为 ADS 自己的一种明确执行模式进行设计。

### 第十五部分：ACD 数据结构与 KV 独立实现

### 二十九、建议新增 DistanceAnalysis 数据

```csharp
public enum DistanceMetric
{
    PlanarTravel,
    AxisProjection,
    RemainingTravel,
    VerticalDistance,
    AngularDistance
}
```

```csharp
public struct DistanceSample
{
    public double SourceSeconds;
    public float Distance;
}
```

候选分析结构：

```text
DistanceAnalysis
├── Metric
├── ReferenceSpace
├── ReferenceAxis
├── SourceRange
├── ReferenceMarker
├── DistanceSamples
├── MonotonicSegments
├── PlateauIntervals
├── ValidDistanceRange
└── AnalysisProvenance
```

上述结构仅表示需要明确的数据契约，不代表每项都需要建立独立 SO。

尤其是 AngularDistance，其单位应明确为角度或弧度，不能与其他以米计量的距离数据混用。

### 三十、推荐的运行时映射接口

```csharp
public interface IDistanceTimeMap
{
    double DistanceAt(double sourceSeconds);

    bool TryFindTime(
        double distance,
        double currentSourceSeconds,
        out double sourceSeconds);
}
```

这只是最小接口示意。

正式接口需要进一步表达：

当前合法区间、平台区间处理、超界状态、查询失败原因、允许的推进方向及结果精度。

核心数学模块应该可以脱离 Unity PlayableGraph 单独进行测试。

### 三十一、KV 整体接入架构

```mermaid
flowchart TD
    A[ACD Root Motion Samples] --> B[Distance Curve Baker]
    B --> C[Validated DistanceTimeMap]
    D[External Motion / KCC] --> E[Movement Snapshot]
    E --> F[Distance Matching Controller]
    C --> F
    G[Locomotion Candidate Selection] --> F
    F --> H[Time Constraint / Rate Clamp]
    H --> I[KV Playback Runtime]
    I --> J[Optional Warping / IK]
    H --> K[Semantic Marker Crossing]
```

我建议将 DistanceTimeMap、Distance Curve Baker 和距离驱动播放策略设计成 KV 的通用能力。

而角色具体何时起步、何时停止、何时 Pivot，则继续由可选 Locomotion Presentation Controller 或外部系统决定。

这样 KV 作为商业动画插件，仍然可以在没有我们 ARPG 工程的情况下独立使用。

### 第十六部分：Distance Studio 策划工具

### 三十二、策划不应该手动计算距离与素材时间

我建议未来 ACD 编辑器增加 Motion Analysis 和 Distance Matching 两个关联视图。

KineVance · Distance Studio

编辑器概念原型 · RunStop_Forward_L

素材时长

### 0.60s

原生停止距离

### 1.20m

匹配模式

Remaining Travel

有效映射区间

0.08–0.48s

原始距离

编译曲线

当前采样

| 曲线类型 | 单调递减           |
| ---- | -------------- |
| 反查策略 | Segment Lookup |
| 倍率范围 | 0.75–1.50×     |
| 距离越界 | 重新选择           |
| 平台区间 | Time Driven    |

所有数据均为设计示例。实际工具需要连接 ACD 素材分析、姿态预览和 Motion/KCC 运动反馈。

编辑器应具备以下制作能力。

| 功能        | 实际操作              |
| --------- | ----------------- |
| 自动提取      | 从根运动生成距离曲线        |
| 参考轴配置     | 选择前进、水平、竖直或旋转进度   |
| Marker 绑定 | 以停止点、支撑点作为距离参考    |
| 曲线检查      | 检测非单调、平台及异常采样     |
| 距离拖动预览    | 按移动距离而非时间检查姿态     |
| 分段编辑      | 为 Pivot 的不同阶段配置映射 |
| 变速预览      | 检查倍率限制对动作的影响      |
| 真实运动录制    | 对照 KCC 轨迹与素材轨迹    |
| 数据导出      | 生成编译后的运行时映射       |
| 误差分析      | 检查反查精度与运动匹配误差     |

我特别希望加入一个功能：双角色实时对照预览。

左侧角色采用普通时间驱动，右侧角色采用距离匹配，两者执行完全相同的实际运动轨迹。

这样策划能够直接看到这一项技术为动画品质带来了什么改善。

### 第十七部分：下一阶段应该制作的动画 Demo

### 三十三、KV Locomotion Showcase · Distance Edition

既然我们的目标是看到更多真正流畅的 Locomotion 动画，我建议将此前的起停、转向研究与距离匹配整合成一套完整演示。

DM-D01 · 不同加速度下的起步

两个角色使用同一段 Start，分别以不同加速度进入 Run。

DM-D02 · 连续走跑与冲刺

从 WalkStart 到 Run、Sprint，观察距离驱动如何交接给步态同步。

DM-D03 · 高速奔跑与精准制动

不同初始速度下，在不同预测距离内完成收步。

DM-D04 · 180° Pivot 连续运动

制动、支撑、旋转、重新加速，再进入Run。

DM-D05 · 急停与重新发力

停止动画中途重新输入移动，取消旧距离目标。

DM-D06 · 撞墙与运动受阻

实际位移骤减时，动画合理减速、收步和回退。

DM-D07 · 不同高度落地

观察接触前准备、真实接地及接触后缓冲。

每段演示应保留三路版本。

| 版本  | 技术组合                           |
| --- | ------------------------------ |
| A   | 固定时间播放、普通 CrossFade            |
| B   | 专用动画、语义入口、Distance Matching    |
| C   | B + Stride Warping / Foot Lock |

三组使用一致的素材候选和实际运动输入，尽可能控制其他变量。

这样我们可以验证：到底是专用动画本身改善了品质，还是距离匹配、步幅适配进一步提供了价值。

### 第十八部分：技术选型与施工优先级

### 三十四、哪些距离匹配能力应该最先开发？

| 阶段  | 建设内容                |
| --- | ------------------- |
| P0  | 从 ACD 原始运动数据生成单调距离表 |
| P0  | 距离正向查询与反向查询         |
| P0  | 平台区间、非法曲线及越界诊断      |
| P0  | Start 增量距离驱动        |
| P0  | Stop 剩余距离驱动         |
| P0  | 播放倍率限制              |
| P1  | 真实运动反馈及碰撞回退         |
| P1  | 步态相位交接              |
| P1  | 距离匹配与语义事件协调         |
| P1  | Pivot 分段距离匹配        |
| P1  | Distance Studio     |
| P2  | Landing 高度匹配        |
| P2  | Angular Matching    |
| P2  | 多维轨迹匹配              |
| P2  | Stride Warping 联合修正 |

我认为第一版不需要为所有类型的移动动画设计一个万能距离映射器。

先把 Start 和 Stop 做好。

这两种动作能够直接使用此前的 ACD MotionAnalysis 和现有 KV 显式时间采样接口，技术风险相对可控，也非常容易通过对比视频展示价值。

### 第十九部分：策划向能力总结

### DCS-LMX08 · 运动距离驱动动画能力

| 编号   | 策划能够制作什么         | 解决的问题          |
| ---- | ---------------- | -------------- |
| DC01 | 自动生成素材距离曲线       | 不必手工计算根运动距离    |
| DC02 | 按距离预览动画姿态        | 只能按时间检查动作      |
| DC03 | 配置不同加速度的起步表现     | 所有角色共用固定起步节奏   |
| DC04 | 配置不同制动距离的停止表现    | 角色停下后仍在迈步      |
| DC05 | 配置 Pivot 多阶段驱动   | 反向动画进度错乱       |
| DC06 | 制作接触前的落地准备       | 接地后才开始落地动画     |
| DC07 | 限制动画播放倍率         | 距离匹配造成极端变速     |
| DC08 | 配置无位移阶段          | 动画停在发力准备姿态     |
| DC09 | 设置距离越界回退         | 不合适的素材被强行使用    |
| DC10 | 配置距离驱动与步态交接      | Start→Run 突然跳变 |
| DC11 | 查看运动匹配误差         | 无法定位滑步来源       |
| DC12 | 复用相同动画适配不同角色     | 每种移速都需要重新制作素材  |
| DC13 | 比较实际轨迹与原始动画轨迹    | 运动数据缺少可视化      |
| DC14 | 配置独立于 ARPG 的距离播放 | 商业插件与具体业务耦合    |

### 实际角色制作案例

| 配置       | 轻型刺客     | 重甲骑士      |
| -------- | -------- | --------- |
| Start    | 短准备、快速发力 | 较明显的重心调整  |
| Stop     | 较短制动距离   | 更长制动及收步   |
| Pivot    | 快速重新发力   | 强调支撑阶段    |
| 距离匹配倍率限制 | 允许适度快速推进 | 更强调原生动画节奏 |
| 回退       | 优先操作响应   | 优先兼容运动趋势  |

策划可以复用 ACD 中相同的分析数据，并结合不同角色的移动能力配置，制作不同的运动风格。

但如果两个角色实际运动能力差异过大，仍然需要不同素材，而不是要求 Distance Matching 无限适配。

### 第二十部分：工程验收标准

LMX-08 · 验收矩阵

未来开发验收，尚未执行

### 0/16

DIST-AT01 · 基础曲线提取

验证原始XYZ轨迹、水平累计路程及轴向投影。

DIST-AT02 · 时间反查

验证锚点、插值位置及有效区间边界。

DIST-AT03 · 平台区间

零位移阶段能够按明确策略继续推进。

DIST-AT04 · 单调性

拒绝不符合反查条件的曲线。

DIST-AT05 · Pivot 分段

相同位置不会导致跨运动阶段错误跳转。

DIST-AT06 · 起步匹配

使用真实素材对照不同加速度。

DIST-AT07 · 停止匹配

验证不同速度和预测制动距离。

DIST-AT08 · 倍率限制

运动需求突变时不产生无约束的采样跳跃。

DIST-AT09 · 碰撞回退

撞墙后不会无限冻结在起步姿态。

DIST-AT10 · 运动来源

移动平台、传送及外部击退不会被错误计入自主移动。

DIST-AT11 · 步态交接

Start及Pivot自然进入兼容的循环相位。

DIST-AT12 · 语义事件

正确区分推进、静默采样及重新规划。

DIST-AT13 · 真实脚滑

测量支撑期间相对地面的足部漂移。

DIST-AT14 · 动作权威

距离匹配不擅自改变ADS逻辑时间。

DIST-AT15 · 落地匹配

实际接地前后采用合法表现阶段。

DIST-AT16 · 策划验收

无需修改C#，完成两种加速和制动风格的配置。

复制验收清单

距离匹配验收时，尤其不能把运动距离误差直接等同于足部滑动距离。

前者测量根运动的一致性，后者还受到骨骼姿态、步态接触、地面、IK 等因素影响。

### 第二十一部分：本轮候选技术决议

### LMX-R247—R256 · 距离数据与映射

| 编号   | 候选决议                             |
| ---- | -------------------------------- |
| R247 | Distance Matching 作为 KV 通用高级采样能力 |
| R248 | 距离映射与 ActionClipTimeMap 分离       |
| R249 | 距离匹配复用现有 Playable 采样底层           |
| R250 | ACD 保留原始 XYZ 及旋转轨迹               |
| R251 | 原始素材运动、MotionProfile、实际运动分离      |
| R252 | 距离曲线具有明确的计算语义及单位                 |
| R253 | 区分累计路程、净位移、剩余距离与轴向投影             |
| R254 | 距离反查优先使用经过验证的单调采样表               |
| R255 | 平台区间具有明确的多解处理策略                  |
| R256 | 曲线拟合不得破坏距离映射合法性                  |

### LMX-R257—R266 · 运动驱动与阶段交接

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R257 | Start 支持累计及增量距离驱动         |
| R258 | Stop 支持预测剩余距离驱动           |
| R259 | 停止距离预测由明确的外部运动接口提供        |
| R260 | 距离匹配采用可配置播放倍率限制           |
| R261 | 显式处理匹配误差及超界情况             |
| R262 | Pivot 采用分阶段距离及时间映射        |
| R263 | 支撑旋转阶段不强制使用平移距离驱动         |
| R264 | Landing 区分接触前准备与真实接地      |
| R265 | Angular Matching 作为独立扩展策略 |
| R266 | 距离匹配与循环步态具有明确交接契约         |

### LMX-R267—R276 · 工程集成与制作工具

| 编号   | 候选决议                           |
| ---- | ------------------------------ |
| R267 | 区分自主位移、平台位移及外部修正               |
| R268 | 碰撞阻挡触发受控重新规划或回退                |
| R269 | 不因零位移无限冻结运动动画                  |
| R270 | 距离驱动不隐式修改 ADS ActionClock      |
| R271 | 距离推进与静默 Seek 的事件语义分离           |
| R272 | Distance Curve Baker 支持来源及质量记录 |
| R273 | 距离求解模块能够独立于 PlayableGraph 测试   |
| R274 | Distance Studio 提供曲线与姿态关联预览    |
| R275 | 建立固定时间与距离匹配的真实运动对照             |
| R276 | 同时验收运动误差、姿态、脚滑及响应速度            |

此前累计

### 246

本轮新增

### 30

累计候选决议

### 276

### 第二十二部分：高级 Locomotion 技术建设全景

经过 LMX-00—LMX-08，目前我们已经逐渐建立了一条不依赖 Motion Matching 的高级移动动画技术路线。

01 · Animation Assets

ACD、运动轨迹、接触语义、起停及转向素材

02 · Movement Intent

当前速度、期望速度、朝向、预测运动

03 · Animation Selection

Start、Cycle、Stop、Pivot、Turn

04 · Transition Resolution

过渡规则、合法入口、生命周期及中断

05 · Time Control

Distance Matching、Gait Phase、Playback Rate

06 · Pose Composition

Mixer、CrossFade、Layer、Mask

07 · Pose Correction

Orientation / Stride Warping、Foot Lock、IK

候选逻辑架构，不代表当前代码已经实现全部模块。

这套体系即使未来引入 MM，也不会因此失去价值。

MM 可以逐步增强 Animation Selection，而动画资产组织、播放实例、同步、过渡、中断和姿态处理等基础设施，仍然需要继续存在。

### 第二十三部分：总体研究进度

KV-LMX 专项研究

### 9 / 12

### 75%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 生命周期与中断

LMX-06 · Start、Stop、Restart

LMX-07 · 高级转向与 Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器与综合验收

### 下一章 · LMX-09：Pose Matching 与 Inertialization

下一章将研究真正影响动画衔接品质的两项高级技术。

| 研究主题                       | 解决的问题               |
| -------------------------- | ------------------- |
| Pose Feature Extraction    | 如何描述当前骨骼姿态          |
| Pose Distance              | 如何计算两个姿态的差异         |
| Bone Weighting             | 为什么腿部、骨盆等骨骼需要不同权重   |
| Velocity Feature           | 姿态相同但运动趋势不同         |
| Entry Pose Search          | 从哪里进入目标动画最自然        |
| Transition Pose Matching   | 如何自动寻找合理的衔接位置       |
| Pose History               | 如何保存可靠的历史姿态及速度      |
| Inertialization            | 如何通过衰减姿态差异改善过渡      |
| Quaternion Offset          | 如何正确处理旋转差异          |
| Dead Blending              | 不持续求值旧动画的高级过渡研究     |
| Repeated Interruption      | 连续攻击和高频转向时的姿态连续性    |
| Motion Matching Foundation | 为未来 MM 特征提取与候选检索打基础 |

届时将深入研究 Naughty Dog 的公开技术分享、Kovar 与 Gleicher 的动画对应研究，以及《Gears of War 4》的 Inertialization 技术。

尤其值得解决一个问题：

当角色正在停止、Pivot 或攻击收势时，系统能否自动从目标 Run 动画中找到与当前身体姿态和运动趋势最接近的入口，而不需要策划逐一指定？

这将使 KV 从规则驱动的高级动画系统，进一步迈向具备自动姿态选择能力的动画系统。

\*\*本轮研究说明：\*\*实际重新读取了 KV 历史提交中的 `ActionClipTimeMap`、`ClipPlayback`，以及此前的三轴 MotionProfile 曲线研究文件，并查阅了 Epic Distance Matching、Lyra 和相关公开 API 文档。未运行新的 Unity 实验，也未验证最新未提交的云端代码。距离曲线、倍率限制、分段映射及编辑器均为候选设计，历史曲线文件中关于样条连续性的表述已在本章作出技术修正。可见性优化专项继续悬置，未扩大工程施工授权。

本章最重要的结论是：

普通动画系统让角色按照动画时间表演运动；Distance Matching 则让动画根据角色实际发生的运动选择姿态。再结合姿态匹配、步态同步与空间修正，才能真正形成自然、连续且具有操作响应的高级 Locomotion。

思考了 1m 27s

### LMX-09 · Pose Matching 与 Inertialization 高级姿态过渡

Pose Search · Entry Matching · Pose History · Inertial Blending · Dead Blending

KV-LMX 主线研究进度 · 本轮目标

### 10 / 12

### 83.3%

继承 LMX-R001—R276，本轮从 R277 开始。KV-ELS 可见性优化专项继续悬置。

此前几章已经解决了移动动画的分类、选择规则、时间同步以及距离匹配。

但是，即使我们准确地选择了一个 Pivot 或 Run 动画，也仍然面临两个问题：

* 应该从目标动画的哪个时间点开始播放？

* 如果当前姿态与目标姿态存在差异，应该如何自然地消除这些差异？

这正是 Pose Matching 和 Inertialization 要解决的问题。

我认为这两项技术是 KV 从传统规则驱动动画系统迈向高级数据驱动动画系统的重要桥梁，而且它们都不需要完整的 Motion Matching 才能独立工作。

### 一、三种动画衔接技术的根本区别

CrossFade · 普通动画混合

主要解决两个姿态之间如何混合的问题。

Pose Matching · 姿态入口匹配

在合法候选中找到与当前姿态、速度和接触状态最兼容的入口。

Inertialization · 惯性过渡

停止依赖旧动画持续播放，利用历史姿态和运动趋势对新动画进行短时补偿。

| 技术              | 主要解决的问题             |
| --------------- | ------------------- |
| Pose Matching   | 尽可能减少切换前后的原始姿态差异    |
| CrossFade       | 通过两段动画的共同贡献完成过渡     |
| Inertialization | 通过衰减姿态及速度差异改善连续性    |
| Motion Matching | 根据当前姿态与未来运动需求检索动画片段 |

这四项技术不是互斥关系。

我们可以先通过 Pose Matching 选择合适的 Run 入口，再使用普通 CrossFade 或 Inertialization 完成交接。

### 二、值得直接观看的游戏技术演示

本轮优先选取开发团队公开分享和具有可视化实验的技术研究。

| 研究资料                                              | 推荐观察内容                                    |
| ------------------------------------------------- | ----------------------------------------- |
| Gears of War · Inertialization，GDC 2018           | The Coalition 如何减少传统过渡对旧动画的持续求值，保持运动趋势    |
| The Last of Us Part II · Motion Matching，GDC 2021 | 大规模动画检索的生产实践，以及算法引入后遇到的制作问题               |
| Registration Curves，2003                          | 不同动作之间的时间对应、空间对齐及混合                       |
| Inertialization Transition Cost，Daniel Holden     | 姿态距离不一定能准确代表过渡难度                          |
| Dead Blending，Daniel Holden                       | 通过外推旧姿态的运动趋势，再与新动画混合                      |
| UE 动画混合节点官方文档                                     | Inertialization、Dead Blending、骨骼区域混合的实际应用 |

gdcvault.com +5

我尤其推荐第一项和第四项。

第一项帮助理解惯性过渡为什么值得开发；第四项则进一步研究如何衡量一个动画入口是否真的容易过渡。

值得注意的是，Epic 的公开文档目前仍将 Dead Blending 节点标注为实验性功能，并指出频繁中断惯性混合也可能降低动画品质。Epic Developer Community

因此，我们不应该把 Inertialization 或 Dead Blending 当作能够无条件修复所有动画衔接问题的万能算法。

### 三、现有 KV 已经具备哪些基础？

本轮重新读取了历史提交 `3b8f407` 中的 [ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com) 和 [MOVE-21—25 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Docs/Testing/GaitCost/README.md?utm_source=chatgpt.com)。

| 技术能力        | 当前历史源码情况             |
| ----------- | -------------------- |
| 从当前混合权重重新过渡 | 已有 BeginPoseFade()   |
| 多来源过渡       | 已有扁平化交接机制            |
| 指定素材时间采样    | 已有 Seek()            |
| 线性过渡        | 已有 AdvancePoseFade() |
| 步态语义相位      | 已有 GaitCycle 基础      |
| 自动寻找最佳目标姿态  | 已检查的入口未提供            |
| 骨骼姿态历史缓冲    | 已检查的接口未提供            |
| 骨骼速度特征分析    | 尚未在这些资料中验证           |
| 惯性姿态补偿      | 尚未在这些资料中验证           |

此前的起步实验具有非常直接的参考价值。

历史30Hz实验：起步后六处腿脚关节最大单帧局部旋转差。相位由实验指定，并非自动匹配结果。

使用同样的133ms过渡时间，仅仅改变目标 Run 的入口相位，腿部旋转变化峰值就可以从56.11°降低到21.78°。

但这个实验同时揭示了一个更深层的问题：

相位0.25瞬切时的角差高达72.23°，比相位0.5还大；采用过渡后，相位0.25反而表现更好。

这说明单帧姿态距离最小的入口，不一定具有最好的完整过渡表现。

除了当前姿态，还需要研究骨骼速度、后续运动趋势，以及具体采用的过渡算法。

### 第四部分：Pose Matching 姿态匹配

### 四、什么叫两个姿态相似？

考虑下面三种候选跑步姿态。

姿态相似性的概念示意。实际匹配必须使用真实骨骼位置、旋转和速度数据。

人能够直观判断姿态是否相似，但程序需要把这种直觉转换为可计算的特征。

最基本的 Pose Feature 可以包括：

| 特征              | 用途          |
| --------------- | ----------- |
| Pelvis Position | 判断重心及骨盆高度   |
| Pelvis Rotation | 判断身体转动趋势    |
| Foot Position   | 判断步幅和左右脚位置  |
| Knee Rotation   | 判断腿部弯曲程度    |
| Foot Velocity   | 判断脚正在前摆还是后摆 |
| Hip Velocity    | 判断身体运动趋势    |
| Contact State   | 判断支撑脚、腾空状态  |
| Hand Position   | 判断战斗姿态及武器交接 |
| Gait Phase      | 辅助周期动画入口匹配  |

不需要第一版就为人体所有骨骼建立完整匹配特征。

对于 Locomotion，优先使用骨盆、双脚位置和速度，以及少量腿部特征，就可以开始有效实验。

### 五、为什么不能直接比较世界坐标？

假设两个完全相同姿态的角色，分别站在世界原点和100米之外。

如果直接比较骨骼世界坐标，程序会认为两个姿态差异极大。

同样，面向北方跑步与面向南方跑步，也不一定代表它们具有不同的局部运动姿态。

因此需要建立统一的特征参考空间。

设参考根位置为 ，参考朝向旋转为 ，骨骼世界位置为 。

则骨骼在角色参考空间中的位置为：

p_b^{local}=R_r^{-1}(p_b-p_r)

参考空间建议采用明确的角色根坐标系，并按需求消除世界平移和整体 Yaw。

但不能把所有骨骼都分别转换到自己的局部空间后，仅比较局部位置，因为那样可能丢失骨骼之间的重要空间关系。

例如腿骨的局部平移通常接近固定骨骼长度，但脚相对于骨盆的位置却会随动作明显变化。

### 六、Pose Feature 与 Pose Snapshot 应该分离

| 数据            | 职责                 |
| ------------- | ------------------ |
| Pose Snapshot | 保存指定采样时刻的完整或选定骨骼姿态 |
| Pose Feature  | 用于匹配的低维特征          |
| Pose Schema   | 定义提取哪些骨骼、使用什么空间及权重 |
| Pose Database | 保存预计算的候选特征与素材时间索引  |

例如，对于一个拥有70根骨骼的角色，不需要每次搜索都比较70根骨骼的全部位置、旋转和缩放。

可以只提取：

* 左右脚位置：6个浮点值。

* 左右脚速度：6个浮点值。

* 骨盆位置与速度：6个浮点值。

* 骨盆朝向：2个水平朝向分量。

这样就形成一个20维的候选基础特征，再附加独立的接触及素材语义。

这只是 KV 第一批 Locomotion 实验的建议，并不是固定的商业插件特征格式。

UE 的 Pose Search 同样允许通过 Schema 和不同特征通道组织姿态、骨骼速度与运动轨迹信息。Epic Developer Community +1

我们可以独立实现自己的轻量 Schema，先服务于有限入口搜索，未来再扩展完整 MM。

### 第五部分：Pose Distance 姿态距离算法

### 七、如何计算两个姿态之间的差异？

第一版可以采用加权平方距离。

E_p=\\sum_{i=1}^{N}
w_i\\|p_i^{current}-p_i^{candidate}\\|^2

其中：

| 参数  | 含义                 |
| --- | ------------------ |
|     | 第 i 根骨骼在统一参考空间中的位置 |
|     | 该骨骼的重要程度           |
|     | 参与匹配的骨骼数量          |
|     | 位置匹配代价             |

但是不同动画类型需要不同的特征权重。

| 骨骼区域 | Locomotion | 上半身攻击   | 全身攻击 |
| ---- | ---------- | ------- | ---- |
| 骨盆   | 高          | 低或继承基础层 | 高    |
| 双脚   | 高          | 不参与或低   | 中高   |
| 膝盖   | 高          | 低       | 中    |
| 脊柱   | 中          | 高       | 高    |
| 双手   | 低          | 高       | 高    |
| 头颈   | 低          | 中       | 中    |

我建议将这些权重组织成可复用的 `PoseSearchProfile`。

策划可以为 Locomotion、双手武器、单手武器和受击恢复分别使用不同的匹配配置，而不是全局使用同一套骨骼权重。

### 八、旋转差异如何计算？

不能直接比较欧拉角。

例如0°与360°本质上表示相同的旋转，359°与1°也只相差2°。

对于两个单位四元数 ，可以计算最短旋转角：

\\theta=2\\arccos
\\left(
\\operatorname{clamp}(|q_a\\cdot q_b|,0,1)
\\right)

进一步构建旋转代价：

E_r=\\sum_i w_i\\theta_i^2

使用绝对值是因为四元数 和 表示相同的空间旋转。

需要注意，位置误差使用米，旋转误差使用弧度，速度误差使用米每秒。这些数值不能未经归一化就直接相加。

第一版可通过明确的参考误差尺度进行归一化，后续大规模数据库再研究统计标准化。

### 第六部分：Velocity Matching 运动趋势匹配

### 九、为什么相同姿态不代表相同运动？

这是 Pose Matching 最容易被低估的问题。

姿态 A · 正在向前摆腿

下一时刻脚将继续向前运动。

姿态 B · 正在向后摆腿

当前骨骼位置相同，下一时刻的运动方向却相反。

如果我们仅仅比较骨骼位置，这两个姿态的距离可以为零。

但从 A 切换到 B，脚的运动方向会突然反转。

这正是动画中的速度不连续。

因此，需要进一步计算速度特征。

E_v=\\sum_i w_i
\\|v_i^{current}-v_i^{candidate}\\|^2

最终的基础姿态代价可以写成：

C=w_pE_p+w_vE_v+w_rE_r+w_cE_c

其中各项均应先进行合理归一化。

表示接触状态不兼容带来的代价。对于必须保持支撑的场景，它甚至可以作为硬性过滤条件，而不仅仅是评分项。

### 十、交互实验：姿态距离与速度距离

下面使用四个假设性的 Run 入口，模拟角色从 Stop 中途重新进入 Run。

### KV Pose Entry Search

从当前停止姿态进入持续跑步动画当前支撑脚

左脚右脚

速度特征权重

65%

严格排除支撑脚不兼容的候选

候选 B · Phase 0.25

0.144

位置代价 0.19 · 速度代价 0.12 · 左脚支撑

候选 D · Phase 0.75

0.388

位置代价 0.32 · 速度代价 0.04 · 右脚支撑

候选 C · Phase 0.50

0.426

位置代价 0.04 · 速度代价 0.25 · 右脚支撑

候选 A · Phase 0.05

0.581

位置代价 0.08 · 速度代价 0.85 · 左脚支撑

当前最低代价合法入口

### Phase 0.25

假设性归一化特征数据。这里只演示特征权重对候选选择的影响，不代表真实动画品质。

你可以将速度特征权重调至0，再逐渐提高。

会发现某些静态姿态非常相似的候选，可能因为运动趋势不兼容而失去优势。

这就是为什么我不建议 KV 只开发一个简单的 `FindClosestPose()`，然后就认为已经拥有完整姿态匹配能力。

### 第七部分：三种连续性的区别

### 十一、动画流畅究竟意味着什么？

从数学上，可以将连续性分为三个主要层次。

C0 · 位置连续

姿态位置没有跳跃，但运动方向可以瞬间发生变化。

C1 · 速度连续

姿态及其一阶变化趋势保持连续。

C2 · 加速度连续

进一步约束运动变化率本身的连续性。图形仅用于概念说明。

普通 CrossFade 通常能够避免明显的位置硬切，但不能无条件保证速度连续。

特别是正在过渡时再次更换目标，权重变化趋势会发生改变，仍然可能产生抽动。

而 Inertialization 的核心价值之一，就是显式处理姿态及速度的边界条件。

### 第八部分：Inertialization 惯性过渡

### 十二、传统 CrossFade 的根本成本

假设角色从 Run 切换到 Attack。

普通 CrossFade 的概念模型是：

P(t)=(1-w(t))A(t)+w(t)B(t)

过渡期间，旧动画 A 和新动画 B 通常都需要参与姿态计算。

但如果我们已经确定不再需要旧动画的后续动作，只需要保留它在切换瞬间的姿态和运动趋势呢？

这就是惯性过渡的另一条技术路线。

P_{output}(t)=P_{target}(t)+Offset(t)

不再持续依赖旧动画，而是记录旧姿态与目标姿态之间的差异，并让这种差异逐渐消失。

Gears of War 团队在 GDC 2018 公开介绍了这种高性能过渡方法，并讨论了向量和四元数的处理。gdcvault.com

CrossFade

Old Animation

New Animation

Pose Mixer

Output Pose

Inertialization

Pose History

New Animation

Offset Decay

Output Pose

两种方法并不保证产生相同的动画结果。

CrossFade 保留了旧动画真实的后续运动，而 Inertialization 只保留并延续切换时的运动趋势。

### 十三、最基础的数学模型

设切换发生在 。

此时当前输出姿态的位置和速度为：

p_s,\\quad v_s

目标动画在合法入口的初始位置与速度为：

p_d,\\quad v_d

我们定义初始补偿：

x_0=p_s-p_dv_0=v_s-v_d

接下来构造一个衰减函数 ，满足：

x(0)=x_0,\\qquad \\dot x(0)=v_0x(T)=0,\\qquad \\dot x(T)=0

其中 T 是指定的惯性过渡时长。

于是：

p_{out}(t)=p_d(t)+x(t)

在切换瞬间，输出位置和速度与原运动相符；在过渡结束时，补偿消失，恢复为目标动画本身。

以上结论成立于位置、速度和坐标空间的定义一致，且目标轨迹连续的条件下。

对于四元数旋转，还需要额外处理旋转空间的数学关系。

### 第九部分：三种惯性补偿算法

### 十四、方案 A：三次多项式衰减

我认为这是 KV 最适合作为首个数学实验的方案。

令：

u=\\frac{t}{T}

在合法区间内，可以构造：

x(u)=x_0(2u^3-3u^2+1)
+Tv_0(u^3-2u^2+u)

这是一个满足上述四个边界条件的三次多项式。

对应的独立数学函数可以写成：

```csharp
public static Vector3 EvaluateCubicOffset(
    Vector3 initialOffset,
    Vector3 initialVelocity,
    float duration,
    float elapsed)
{
    if (duration <= 0f || elapsed >= duration)
        return Vector3.zero;

    float u = Mathf.Clamp01(elapsed / duration);
    float u2 = u * u;
    float u3 = u2 * u;

    return initialOffset * (2f * u3 - 3f * u2 + 1f)
         + initialVelocity * duration
         * (u3 - 2f * u2 + u);
}
```

这是候选数学实现，仅处理平移补偿，正式代码仍需数值验证与边界检查。

Daniel Holden 的公开技术文章也给出了三次惯性补偿及其过渡代价分析，可以用于交叉验证数学结果。theorangeduck.com

### 十五、方案 B：临界阻尼弹簧

此前 LMX-02 已经研究过临界阻尼。

将它应用于惯性偏移，假设目标偏移为零：

\\ddot x+2\\omega\\dot x+\\omega^2x=0

则解析解为：

x(t)=
\[x_0+(v_0+\\omega x_0)t\]e^{-\\omega t}

这种方法可以自然处理已有偏移及速度状态。

优点是适合持续更新与多次目标变化；缺点是理论上渐近接近零，不能直接保证在指定120ms时完全结束。

因此需要明确误差阈值和终止策略。

### 十六、方案 C：五次多项式衰减

如果希望进一步控制补偿的加速度，可以采用五次多项式。

它可以满足六个边界条件：

x(0)=x_0,\\quad \\dot x(0)=v_0,
\\quad \\ddot x(0)=a_0x(T)=0,\\quad \\dot x(T)=0,
\\quad \\ddot x(T)=0

但初始加速度本身必须可靠，才能使这些条件真正对应当前动画运动。

通过少量骨骼历史样本估计加速度可能产生较大噪声。

因此我建议先建立稳定的三次补偿实验，再研究五次模型及其单调性、过冲限制和加速度估计。

### 十七、惯性补偿交互实验

### Inertialization · 骨骼位置补偿实验

初始位置差

12cm

初始速度差

-0.30m/s

候选过渡时长

150ms

观察时刻

75ms

线性偏移衰减

6.00cm

三次惯性补偿

5.44cm

临界阻尼

3.57cm

一维数学实验。弹簧频率按初始速度为零时在 T 附近剩余约5%偏移标定；有初始速度时不保证该终点误差。三次及弹簧补偿都可能出现过冲。

特别建议将初始速度差调整为较大的正值。

你会发现惯性补偿并不一定立即向零收敛，可能先延续原来的运动趋势，然后再逐渐返回。

这既是它自然的原因，也是可能产生异常姿态的原因。

### 第十部分：旋转惯性补偿

### 十八、如何处理骨骼旋转？

人体动画中，大部分运动来自骨骼旋转，而不是骨骼局部平移。

因此，能够平滑 Vector3 并不意味着已经完成真正的人形 Inertialization。

设切换时当前局部旋转为 ，目标局部旋转为 。

可以定义右乘形式的相对旋转：

q_{\\Delta}=q_d^{-1}q_s

于是：

q_s=q_dq_{\\Delta}

接下来将相对旋转转换至旋转向量空间：

r_0=\\operatorname{Log}_{SO(3)}(q_{\\Delta})

对这个旋转向量进行受限衰减，最终再恢复为四元数：

q_{out}(t)=q_d(t)
\\operatorname{Exp}_{SO(3)}(r(t))

正式实现必须解决：

| 数学问题    | 处理要求              |
| ------- | ----------------- |
| 四元数双重表示 | 保持相邻样本符号一致        |
| 接近180°  | 明确旋转分支，避免不稳定切换    |
| 角速度单位   | 统一弧度每秒            |
| 旋转乘法顺序  | 明确使用左乘还是右乘补偿      |
| 相对旋转速度  | 在一致的参考空间计算        |
| 旋转向量速度  | 不直接等同于任意坐标系下的角速度差 |

最后一项尤其重要。

对于较大的三维旋转，旋转向量的导数与真实角速度之间存在非线性关系。

第一版可以通过一致参考空间中的相对旋转历史，估计旋转向量的变化速度；后续再研究 SO(3) Jacobian 等更精确的转换。

不能直接将两个骨骼的欧拉角速度相减，然后声称实现了完整旋转惯性过渡。

### 第十一部分：Pose History 姿态历史系统

### 十九、为什么需要独立的姿态历史？

要估计骨骼速度，至少需要知道两个不同时刻的姿态。

对于位置，可以使用：

v_n\\approx\\frac{p_n-p_{n-1}}{t_n-t_{n-1}}

但 KV 本身存在很多 `Evaluate(0)`、静默采样、编辑器预览和手动时间控制接口。

不能每执行一次 Evaluate 就将其无条件视为新的时间样本。

例如同一帧分别设置 Mixer 权重和动画相位，可能发生两次零时间求值。如果我们用这两次结果计算骨骼速度，就会遇到零时间间隔或虚假速度。

因此姿态历史必须具有明确的记录契约。

| 数据               | 用途           |
| ---------------- | ------------ |
| Timestamp        | 真实样本时间       |
| TickId           | 对应逻辑更新时间     |
| RigId            | 骨架兼容性        |
| PoseVersion      | 有效姿态输出版本     |
| ReferenceRoot    | 特征参考空间       |
| Local Transforms | 骨骼局部姿态       |
| HistoryValidity  | 历史是否能够用于速度估计 |

### 姿态历史应该记录在哪一层？

我建议区分两个逻辑采样位置。

```mermaid
flowchart TD
    A[Clip / Mixer / Layer] --> B[基础混合姿态]
    B --> C[惯性补偿]
    C --> D[过渡后的姿态]
    D --> E[Warping / IK / Foot Lock]
    E --> F[最终显示姿态]
    B --> G[基础姿态历史]
    D --> H[连续过渡历史]
    F --> I[最终姿态诊断]
```

Pose Matching 可以使用与离线特征定义一致的基础姿态数据。

Inertialization 中途再次被打断时，则应该获取当前经过补偿的实际输出，而不是未经补偿的目标 Clip 姿态。

最终 IK 姿态是否参与匹配，需要另行研究，不能直接与未经 IK 修正的离线素材特征混合比较。

第一版也不必真的维护三个完整骨架缓冲区。可以根据功能需要选择最少的记录通道。

### 二十、姿态历史与可见性优化的边界

虽然 KV-ELS 已经暂时悬置，这里仍需保留一个重要的兼容性约束。

如果角色离屏期间停止姿态求值500ms，那么恢复时不能把离屏前的两个姿态样本当作当前运动速度。

| 情况         | 历史处理         |
| ---------- | ------------ |
| 正常连续求值     | 保持历史有效       |
| 同一逻辑时刻重复求值 | 不重复推进历史时间    |
| 暂停         | 不制造虚假速度      |
| 静默 Seek    | 使不连续的历史失效    |
| 瞬移、换骨架     | 重置相关历史       |
| 长时间未求值     | 禁用不可信速度补偿    |
| 离屏直接恢复     | 根据最新姿态重新建立历史 |

这样既不会扩展当前可见性专项的开发范围，又能够避免未来两套技术产生架构冲突。

### 第十二部分：Repeated Interruption 高频过渡中断

### 二十一、正在惯性过渡时又播放另一个动画怎么办？

假设角色连续发生：

```text
Run → Stop → Restart → Pivot → Run
```

如果每次开始新的惯性过渡，都简单叠加一个新的补偿层，那么偏移可能不断积累。

正确思路是重新建立当前输出与新目标之间的差异。

示意图：绿色为过渡后的输出。第二次切换不是重新使用最初的 Run 姿态，也不是无条件累加两个完整补偿层。

在第二次中断发生时：

x_{new}=p_{currentOutput}-p_{newTarget}v_{new}=v_{currentOutput}-v_{newTarget}

旧的补偿状态被重新归纳到新的初始条件中。

这与此前 KV `BeginPoseFade()` 从实际权重重新组织交接的思想非常接近。

区别在于：

| 已有过渡基础    | 惯性过渡         |
| --------- | ------------ |
| 从当前实际权重交接 | 从当前实际姿态与速度交接 |
| 保留多个贡献节点  | 可以释放旧动画计算节点  |
| 权重随时间衰减   | 骨骼偏移随时间衰减    |

但即使能不断重新建立偏移，也不能保证每次中断都具有良好表现。过高的中断频率可能使补偿一直无法消失。

因此仍需设置候选切换稳定性、最大偏移限制和必要的强制回退。

### 第十三部分：Dead Blending · 旧姿态运动外推

### 二十二、另一条值得研究的技术路线

Inertialization 主要衰减源姿态与目标姿态之间的差异。

Dead Blending 则尝试利用源姿态的位置、速度等历史数据，预测它短时间内可能如何继续运动，再与目标动画进行混合。theorangeduck.com

假设旧动画在切换时的某个骨骼位置为 ，速度为 。

可以先研究最简单的外推：

p_{predicted}(t)=p_0+v_0t

为了防止运动一直无限延伸，可以引入速度衰减：

v(t)=v_0e^{-kt}

积分后得到：

p_{predicted}(t)=p_0+
\\frac{v_0}{k}(1-e^{-kt})

随后将外推姿态与真实目标姿态进行有限时间混合。

P(t)=(1-w(t))P_{predicted}(t)
+w(t)P_{target}(t)

这是简化的平移模型，不是 UE Dead Blending 节点的完整实现。

| 方法              | 旧姿态处理方式          |
| --------------- | ---------------- |
| Hold Pose       | 保持最后姿态           |
| CrossFade       | 继续采样真实旧动画        |
| Inertialization | 衰减当前输出与新姿态的差异    |
| Dead Blending   | 预测旧姿态的后续运动，再进行混合 |

### 二十三、是否应该将 Dead Blending 作为 KV 核心能力？

暂时不建议。

它可能在某些较大姿态差异的过渡中表现优秀，但源动画的真实动作趋势并不能总是通过短期外推准确重建。

例如旧动画正在挥剑，剑即将改变方向。仅依据当前速度外推，有可能继续沿着错误方向运动。

我建议将 Dead Blending 作为独立算法实验，与 CrossFade、三次惯性补偿进行对照，而不进入第一版默认过渡方式。

### 第十四部分：Pose Matching 与 Inertialization 联合选型

### 二十四、最佳匹配姿态不一定是最容易过渡的姿态

Daniel Holden 的 Inertialization Transition Cost 研究提出了一个非常值得借鉴的方向：根据惯性补偿过程中产生的偏移量评价过渡难度，而不仅仅独立比较位置和速度差。作者也指出其近似方法存在局限。theorangeduck.com

我们可以为 KV 独立设计一个小规模候选重排序算法。

对于每个已经通过合法性检查的候选，预测它在未来过渡时间内需要承担多大的惯性补偿：

E_{\\text{transition}}=
\\int_0^T\\|x(t)\\|^2dt

离散近似：

E_{\\text{transition}}\\approx
\\sum_{j=1}^{M}\\|x(t_j)\\|^2\\Delta t

这里采用的是 KV 候选平方偏移代价，不是复现上述文章的具体成本函数。

我们可以先使用普通 Pose Distance 获取最优的少量候选，再用这个成本进行二次排序。

```mermaid
flowchart TD
    A[合法动画候选] --> B[姿态与速度距离]
    B --> C[Top K 候选]
    C --> D[预测惯性补偿代价]
    D --> E[接触及后续运动检查]
    E --> F[选定入口]
    F --> G[执行实际过渡]
```

这项技术有一个实际优势。

我们不需要在第一版为几十万帧动画全部计算复杂的惯性过渡成本，只需要对少量优质候选进行进一步比较。

### 第十五部分：完整 Locomotion 连续动画案例

### 二十五、这些技术如何真正用于 Start、Run、Turn、Pivot、Stop？

假设我们已经拥有以下几段合法素材。

01

Idle → Turn Start

根据站立姿态、目标朝向和支撑脚选择起步入口。

Pose Entry Matching

02

Start → Run

根据累计位移推进起步，并匹配跑步循环入口。

Distance Matching + Gait Handoff

03

Run → Moving Turn

保持步态相位，逐渐改变运动方向及姿态。

Mixer + Orientation Warping

04

Run → Pivot

根据当前姿态、速度和改向需求选择兼容反向动作。

Candidate Search + Inertialization

05

Pivot → Run

按出口支撑状态与运动趋势恢复新方向跑步。

Semantic Phase + Pose Matching

06

Run → Stop

根据实际速度与剩余制动距离选择收步动画。

Stop Distance Matching

07

Stop → Restart

直接寻找重新发力的合适入口，不强制经过Idle。

Pose Matching + Inertialization

08

Stop → Idle

完成收势并逐渐消除剩余姿态差异。

Transition + Independent Idle Clock

这就是此前九章研究逐渐形成的完整技术链路。

我们不需要把所有动作都交给 Motion Matching 才能够自然衔接。可以先根据已知的动作语义缩小搜索范围，再使用局部姿态搜索和高质量过渡。

这也更便于动作策划控制具体的运动风格。

### 第十六部分：Unity 中的实际技术实现路线

### 二十六、PlayableGraph 如何执行骨骼惯性补偿？

Unity 提供 `AnimationScriptPlayable`、`IAnimationJob` 和 `AnimationStream`，允许开发者在动画处理过程中读取和修改骨骼姿态。docs.unity.cn +2

这是 KV 值得优先研究的原生技术入口。

Animation Clips

Animation Mixers

Base Pose / Layer Composition

AnimationScriptPlayable

候选 Inertialization Job

Optional IK / Pose Processors

AnimationPlayableOutput

建议采用三个实现阶段。

| 实现路线          | 目的                      |
| ------------- | ----------------------- |
| 普通 C# 数学模块    | 单独验证偏移、速度及旋转衰减          |
| Transform 原型  | 用简单骨架快速检查视觉效果           |
| Animation Job | 正式接入 PlayableGraph 和动画流 |

不建议直接从复杂的多角色 Job、Burst、NativeArray 内存布局入手。

先证明算法正确，再优化运行时实现。

### 二十七、建议的数据契约

```csharp
public struct PoseMatchResult
{
    public int CandidateId;
    public double SourceSeconds;

    public float PoseCost;
    public float VelocityCost;
    public float ContactCost;
    public float TotalCost;
}
```

```csharp
public struct InertialBlendSettings
{
    public float Duration;

    public float MaxPositionOffset;
    public float MaxRotationOffset;
    public float MaxLinearVelocity;
    public float MaxAngularVelocity;

    public bool PreserveVelocity;
}
```

这些只是候选契约。

实际工程应进一步区分平移和旋转数据、骨骼过滤、缓冲区所有权、不同时间来源及失败回退。

对于 ADS 已经确定的动作时间映射，Pose Matching 也不能擅自从攻击动作中间开始播放，跳过原本有意义的攻击准备阶段。

合法入口的选择权必须由消费者明确授权。

### 第十七部分：为未来 Motion Matching 打基础

### 二十八、有限入口搜索与完整 MM 有什么区别？

假设我们只研究 Stop → Run 的重新起步。

目标已经明确，就是 Run。

我们只需要从 Run 中几个合法相位寻找合适的入口。

而 Motion Matching 通常需要从更大的动画数据库中，同时考虑当前姿态及未来运动轨迹，再选择合适的片段。

| 技术                      | 搜索范围      | 搜索触发    | 复杂度    |
| ----------------------- | --------- | ------- | ------ |
| 固定入口                    | 一个时间点     | 播放时     | 最低     |
| Marker Entry            | 少量语义锚点    | 切换时     | 低      |
| Pose Entry Matching     | 合法入口集合    | 切换时     | 较低     |
| Motion Matching         | 大量素材采样帧   | 周期或条件触发 | 较高     |
| Learned Motion Matching | 学习得到的运动表示 | 运行时推理   | 独立高级专项 |

我建议 KV 将有限入口搜索作为 MM 之前的重要里程碑。

### 假设未来确实获得1800段合法动画素材

### Pose Feature Database · 数据规模估算

动画素材数

1800

平均动画时长

1.5s

特征烘焙采样频率

15Hz30Hz60Hz

特征向量维度

24

候选采样点

### 81,000

Float32特征内存

### 7.42 MiB

全量搜索特征比较项

### 1,944,000

每段仅8个合法入口

### 14,400

理论容量估算，不含动画文件本身、元数据、索引、端点额外采样、对齐填充与运行时缓冲。实际1800段素材的时长及合法可用性仍需核查。

这个实验可以说明，Pose Feature 数据本身未必是最大的内存问题。

真正值得关注的是搜索频率、角色数量、特征维度、动画资源加载以及每次搜索的计算成本。

因此第一版先采用纯 C# 线性搜索作为正确性基准，之后才考虑 SIMD、Burst、分组索引及其他搜索加速算法。

### 第十八部分：策划可视化编辑工具

### 二十九、KV Pose Transition Studio

我希望最终策划能够直接选择两段动画，查看不同入口的姿态差异和完整过渡效果。

KineVance · Pose Transition Studio

候选编辑器原型

Source

RunStop_L

当前停止姿态

Target

Run_Forward

候选循环入口

Target Entry Candidates

| Pose Cost             | 0.12                  |
| --------------------- | --------------------- |
| Velocity Cost         | 0.08                  |
| Contact Compatibility | Left Support          |
| Entry Phase           | 0.25                  |
| Transition Method     | Cubic Inertialization |
| Duration              | 120ms                 |

示意骨架、假设候选和假设评分，并非当前 Unity 工具的实时数据。

正式工具应该支持：

| 制作功能   | 实际用途                         |
| ------ | ---------------------------- |
| 骨骼姿态叠加 | 直接观察两段动作的差异                  |
| 特征骨骼选择 | 决定哪些骨骼参与匹配                   |
| 特征权重配置 | 调整位置、旋转、速度的重要程度              |
| 入口区间编辑 | 排除不适合进入的动作阶段                 |
| 候选代价分解 | 解释为什么选中某个入口                  |
| 多算法对照  | 比较 CrossFade、Inertialization |
| 骨骼速度显示 | 判断运动方向是否发生突变                 |
| 中断序列预览 | 模拟连续起停、改向和换招                 |
| 支撑脚显示  | 检查接触语义及真实接触误差                |
| 偏移曲线显示 | 定位异常补偿及过冲                    |

UE 的 Motion Matching 调试工具也提供候选代价分解、姿态和轨迹可视化。Epic Developer Community 这说明搜索算法的可解释性本身就是重要的生产能力，而不仅是内部算法细节。

### 第十九部分：真正值得制作的动态演示

### 三十、KV Locomotion Showcase · Continuous Transition Edition

结合你希望看到更多流畅移动动画的要求，我建议下一批实验不要再只制作单独的 Idle 与 Run 切换。

应该包含完整运动序列，并采用同屏对照。

| Demo   | 连续动作序列                      | 主要观察点     |
| ------ | --------------------------- | --------- |
| PM-D01 | Idle → Start → Run          | 自动入口匹配    |
| PM-D02 | Run → Stop → Restart        | 尚未停止时重新发力 |
| PM-D03 | Run → Pivot → Run           | 支撑与反向运动衔接 |
| PM-D04 | Run → Lock-on Strafe        | 朝向模式切换    |
| PM-D05 | Run → Attack → Run          | 战斗姿态与步态恢复 |
| PM-D06 | Run → Pivot → Stop → Start  | 高频重新规划    |
| PM-D07 | Attack A → Attack B → Dodge | 连续全身动画过渡  |

同一输入序列建议设置四个实验组。

A · 基准

固定入口 + CrossFade

B · 姿态匹配

自动入口 + CrossFade

C · 惯性过渡

固定入口 + Inertialization

D · 联合技术

自动入口 + Inertialization

这样才能真正判断，是入口选择改善了表现，还是惯性过渡改善了表现，以及二者组合后是否具有额外收益。

每段回放建议保留侧视、俯视及第三人称操控视角。尤其需要观察脚底与地面的关系，而不是仅展示上半身动画看起来是否柔和。

### 第二十部分：正式技术选型

### 三十一、建议施工优先级

| 技术                         | 推荐阶段 |
| -------------------------- | ---- |
| Pose Schema                | P0   |
| 角色参考空间及特征提取                | P0   |
| 少量合法入口烘焙                   | P0   |
| 加权姿态与速度距离                  | P0   |
| 入口候选过滤与搜索                  | P0   |
| Pose History               | P0   |
| 三次平移惯性补偿                   | P1   |
| 四元数旋转惯性补偿                  | P1   |
| 连续中断重新建立偏移                 | P1   |
| AnimationScriptPlayable 接入 | P1   |
| 骨骼区域补偿配置                   | P1   |
| 惯性过渡代价重排序                  | P2   |
| 临界阻尼及五次多项式对照               | P2   |
| Dead Blending              | P2实验 |
| 完整 Motion Matching         | 后续专项 |

我最推荐的正式路线是：

先通过 Pose Matching 减少原始姿态差异，再通过 Inertialization 消除剩余的不连续。

而不是首先开发一个极强的姿态补偿器，要求它把任何两个毫不相关的动画自然地连接起来。

### 第二十一部分：策划向能力总结

### DCS-LMX09 · 智能姿态匹配与惯性过渡

| 编号   | 策划制作能力        | 解决的问题                 |
| ---- | ------------- | --------------------- |
| DC01 | 为目标动画标定合法入口   | 动画总是从第一帧开始            |
| DC02 | 自动寻找兼容的循环相位   | 起步及重新奔跑时腿部跳变          |
| DC03 | 配置骨骼匹配权重      | 不同动作使用相同匹配规则          |
| DC04 | 检查骨骼运动趋势      | 静态姿态相似但运动突然反向         |
| DC05 | 根据支撑状态筛选候选    | Pivot 入口支撑脚错误         |
| DC06 | 使用惯性过渡改善衔接    | 普通 CrossFade 无法充分改善突变 |
| DC07 | 独立配置过渡时长和偏移限制 | 动画补偿过强或响应迟滞           |
| DC08 | 配置不同身体区域的补偿   | 上身攻击影响下身步态            |
| DC09 | 在过渡中途重新切换动作   | 高频起停与换招姿态回弹           |
| DC10 | 可视化检查候选评分     | 不知道为什么选择某一动画入口        |
| DC11 | 比较不同过渡算法      | 无法评价高级算法实际收益          |
| DC12 | 复用匹配数据支持后续 MM | 重复建设姿态分析工具            |

### 实际制作工作流

策划导入一段 RunStop 和两段 Run 循环，标定合法入口与接触语义，选择 Locomotion PoseSearchProfile，生成姿态特征，再在 Transition Studio 中配置入口匹配和惯性补偿。

最终通过连续起停的实际操控测试验收，而不需要为每一种动画组合手工编写 C# 逻辑。

### 第二十二部分：工程验收标准

LMX-09 · 工程验收矩阵

候选施工验收任务

### 0/16

POSE-AT01 · 参考空间

相同局部姿态在不同世界位置和朝向下具有一致特征。

POSE-AT02 · 旋转比较

q与-q具有相同旋转代价。

POSE-AT03 · 速度匹配

区分姿态相同但速度方向相反的候选。

POSE-AT04 · 候选合法性

不会选择禁止进入的动画时间区间。

POSE-AT05 · 接触筛选

正确区分左右脚支撑与未知接触。

POSE-AT06 · 搜索确定性

相同快照和候选集得到稳定结果。

INERT-AT01 · 位置边界

三次补偿满足初始偏移及终点零偏移。

INERT-AT02 · 速度边界

验证初始与终点补偿速度。

INERT-AT03 · 旋转补偿

测试小角度、大角度及接近180°的旋转。

INERT-AT04 · 时间步长

对照30、60、120Hz的共同采样时刻。

INERT-AT05 · 重复中断

从当前实际输出重新建立补偿。

INERT-AT06 · 历史有效性

暂停、Seek、瞬移后不使用错误速度。

INERT-AT07 · 偏移限制

极端姿态差异触发合理限制或回退。

INERT-AT08 · 事件隔离

旧视觉实例释放不改变ADS动作事件权威。

INERT-AT09 · 真实操控

测量实际支撑脚漂移、响应及姿态速度突变。

INERT-AT10 · 策划制作

无需修改C#，完成起停、Pivot及攻击恢复三类过渡。

复制验收清单

需要特别注意，惯性补偿即使改善了骨骼速度连续性，也可能改变支撑脚的世界位置。

所以不能仅凭 C0、C1 数学边界验证通过，就认为真实动画已经没有滑步。

### 第二十三部分：本轮候选技术决议

### LMX-R277—R286 · 姿态分析与特征匹配

| 编号   | 候选决议                            |
| ---- | ------------------------------- |
| R277 | Pose Matching 作为独立于 MM 的通用动画能力  |
| R278 | Pose Snapshot 与 Pose Feature 分离 |
| R279 | Pose Schema 定义骨骼、特征及参考空间        |
| R280 | 匹配特征消除不相关的世界平移及整体朝向             |
| R281 | 支持位置、旋转及运动速度特征                  |
| R282 | 使用明确单位及误差尺度进行归一化                |
| R283 | 不同动作族允许使用不同匹配权重                 |
| R284 | 候选入口先经过语义及合法性过滤                 |
| R285 | 接触状态支持硬过滤或软代价                   |
| R286 | 优先实现有限入口搜索，再扩展完整 MM             |

### LMX-R287—R296 · 惯性过渡与姿态历史

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R287 | Inertialization 作为可选过渡策略  |
| R288 | 区分姿态位置、速度及加速度连续性          |
| R289 | 惯性补偿记录源输出与目标姿态的差异         |
| R290 | 优先验证具有明确终止时间的三次补偿         |
| R291 | 弹簧及五次补偿作为后续对照算法           |
| R292 | 旋转补偿采用明确的四元数及旋转空间约定       |
| R293 | Pose History 记录有效时间戳及姿态版本 |
| R294 | 零时间求值不得生成虚假速度历史           |
| R295 | 非连续采样及陈旧历史需要失效处理          |
| R296 | 重复中断从当前实际输出重新建立补偿         |

### LMX-R297—R306 · 集成、优化与策划工具

| 编号   | 候选决议                                |
| ---- | ----------------------------------- |
| R297 | 惯性补偿具有合理偏移限制及回退策略                   |
| R298 | 区分惯性补偿与真实旧动画持续采样                    |
| R299 | Dead Blending 保留为独立实验策略             |
| R300 | 研究惯性过渡预测代价用于候选重排序                   |
| R301 | Pose Matching 不擅自覆盖 ADS 合法时间映射      |
| R302 | Pose Feature 数据支持后续 MM 复用           |
| R303 | 研究 AnimationScriptPlayable 正式姿态处理路径 |
| R304 | Transition Studio 支持姿态叠加及代价分解       |
| R305 | 使用四组受控实验验证入口匹配与惯性补偿的收益              |
| R306 | 最终验收同时考虑连续性、运动趋势、接触及响应              |

此前累计

### 276

本轮新增

### 30

累计候选决议

### 306

### 第二十四部分：总体研究进度

KV-LMX 专项研究

### 10 / 12

### 83.3%

LMX-00 · 动画架构

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 生命周期与中断

LMX-06 · Start、Stop、Restart

LMX-07 · 高级转向与 Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器与综合验收

### 下一章 · LMX-10：Stride Warping、Foot Lock 与空间姿态修正

下一章将进入高级 Locomotion 最后一个核心技术领域。

| 研究主题                  | 解决的问题               |
| --------------------- | ------------------- |
| Stride Warping        | 实际移速与动画原生步幅不一致      |
| Foot Lock             | 支撑脚在地面滑动            |
| Foot Placement        | 足部与斜坡、楼梯接触          |
| Two Bone IK           | 调整腿部以到达正确足部位置       |
| Pelvis Adjustment     | 骨盆高度与双腿伸展协调         |
| Contact Arbitration   | 混合中的支撑状态判定          |
| Step Prediction       | 预测下一次落脚位置           |
| Dynamic Ground        | 移动平台上的足部约束          |
| Orientation Warping   | 下半身适应不同运动方向         |
| Pose Processing Order | 惯性补偿、步幅修正与 IK 的执行顺序 |

届时，我们将重点解决即使已经有了优秀动画素材、正确的播放时间和自然过渡，却仍然可能发生的脚滑、穿地、浮空及膝关节异常。

\*\*本轮研究说明：\*\*实际重新读取了 KV 历史提交中的 `ClipPlayback.cs` 和 MOVE-21—25 实验报告，并核查了 GDC、Epic、Unity 官方文档及公开动画技术研究。未运行新的 Unity 测试，未确认未提交的云端开发进度，也未逐帧测量推荐视频。特征维度、评分权重、过渡算法选型及编辑器均为候选设计；三次补偿不能直接保证旋转连续性或足部接触正确。KV-ELS 继续悬置，未扩大原有施工授权。

本轮最重要的结论是：

高级动画衔接应该依次解决三个问题：选对动画，找到合适的入口，最后消除剩余的姿态与运动不连续。

Pose Matching 负责减少过渡难度，Inertialization 负责改善剩余连续性，而下一章的 Warping 与 Foot Lock 则进一步解决角色和真实运动空间之间的协调。


思考了 1m 25s

### LMX-10 · Stride Warping、Foot Lock 与空间姿态修正

Stride Adaptation · Contact Constraints · Foot Placement · IK · Pelvis Adjustment

KV-LMX 主线研究进度 · 本轮目标

### 11 / 12

### 91.7%

继承 LMX-R001—R306，本轮从 R307 开始。KV-ELS 可见性优化专项继续悬置。

经过此前的研究，我们已经能够在架构上描述一条完整的高级移动动画链路：

Start → Run → Turn → Pivot → Run → Stop → Restart。

但是，即使选择了正确的动画、正确的入口、正确的播放速率，并且具有非常自然的惯性过渡，角色仍然可能出现以下问题：

* 脚已经接触地面，却继续向后滑动。

* 角色移动速度增加，但步幅没有随之增加。

* 上楼梯时脚穿进台阶，下楼梯时脚悬空。

* Pivot 时支撑脚没有固定，整个角色像在冰面上旋转。

* 为了让脚接触地面，膝盖发生异常弯曲或拉伸。

此前我们研究的大部分技术都在解决动画选择与时间连续性。

本章则进入另一个重要领域：动画姿态与真实空间之间的一致性。

### 一、六种空间姿态修正技术的职责

| 技术                  | 主要解决的问题           |
| ------------------- | ----------------- |
| Stride Warping      | 实际速度与原生动画步幅不匹配    |
| Orientation Warping | 实际移动方向与素材方向不匹配    |
| Foot Lock           | 支撑期间脚底在地面滑动       |
| Foot Placement      | 脚部与斜坡、台阶及不同高度地面接触 |
| Pelvis Adjustment   | 骨盆与双腿可达范围不协调      |
| Two Bone IK         | 计算大腿、小腿如何到达目标足部位置 |

其中 IK 是一种求解工具，而不是完整的脚部动画系统。

Foot Lock 决定脚应该保持在哪里，Foot Placement 决定脚应该落在哪里，Stride Warping 决定步幅应该如何改变，IK 则负责让骨骼尽可能达到这些目标。

它们可以共用同一个腿部求解器，而不是分别修改整套腿部骨骼。

### 二、值得研究的公开技术资料与动态演示

01 · Epic Pose Warping

[官方文档与动态效果演示](https://dev.epicgames.com/documentation/zh-cn/unreal-engine/pose-warping-in-unreal-engine?utm_source=chatgpt.com)

重点观察 Stride Warping、Orientation Warping 和 Slope Warping 如何改变原始动画姿态。Epic 将移动速度及足部骨骼配置用于动态步幅适配。Epic Developer Community +1

02 · Lyra 高级移动动画

[官方动画技术说明](https://dev.epicgames.com/documentation/zh-cn/unreal-engine/animation-in-lyra-sample-game-in-unreal-engine?utm_source=chatgpt.com)

Lyra 在起步阶段使用 Distance Matching，接近持续跑步时逐渐引入 Stride Warping。这正好对应我们 LMX-08 与本章的技术衔接。Epic Developer Community

03 · Rune Skovbo Johansen：半程序化角色移动，2009

[研究主页、完整论文与多段技术视频](https://runevision.com/thesis/?utm_source=chatgpt.com)

这是特别值得 Unity 开发者研究的资料，涵盖运动分析、自动足部接触识别、动画混合及不平坦地形上的程序化移动。runevision

04 · Footskate Cleanup for Motion Capture Editing，2002

[论文主页](https://graphics.cs.wisc.edu/Papers/2002/KSG02/?utm_source=chatgpt.com) · [脚滑修正对照视频](https://research.cs.wisc.edu/graphics/Gallery/kovar.vol/Cleanup/?utm_source=chatgpt.com)

Kovar、Schreiner 与 Gleicher 的经典研究。虽然主要面向动作捕捉编辑，而非完整实时游戏控制器，但对于理解足部约束及脚滑修正非常有价值。graphics.cs.wisc.edu +1

05 · Unity Animation Rigging — Two Bone IK

[Unity 官方技术文档](https://docs.unity.cn/Packages/com.unity.animation.rigging%401.3/manual/constraints/TwoBoneIKConstraint.html?utm_source=chatgpt.com)

研究 Unity 中如何通过目标位置、旋转及 Hint 控制两段骨骼链，为 KV 的姿态求解层提供技术参考。1.3.0

其中第三项尤其值得重视。它说明半程序化的高质量 Locomotion 并非必须依赖 Motion Matching，也不是近年来才出现的研究方向。

KV 可以在这些公开原理的基础上进行独立设计，同时保持自己的 ACD、时间映射、运动权威和插件 API。

### 三、现有 KV 的足部处理能力到底达到什么程度？

本轮重新读取了云端历史提交 `3b8f407` 中的三个实际文件。

| 源码或实验                      | 已有能力                  |
| -------------------------- | --------------------- |
| GaitCycle.cs               | 左右脚落地、离地及周期支撑区间查询     |
| FootSlipAccumulator.cs     | 连续支撑采样之间的世界空间 XZ 累计位移 |
| MOVE-66—70 · SupportReturn | 入镜恢复时的近地腿保护实验         |

目前已经有步态语义与脚滑测量的基础，但还不能认为拥有完整的 Foot Lock。

尤其值得注意的是 MOVE-66—70 的一组实验数据。

双腿恢复策略下，近地脚趾相对于持续采样参考姿态的最大水平偏差。历史30Hz实验，并非真实地面脚滑测量。

采用近地腿直接同步后，目标脚趾与持续采样参考之间的偏差降低至1mm以内。

但原始报告同时指出，参考脚趾本身在三个采样帧中的水平运动路程仍然约为10cm。

也就是说，恢复至正确动画姿态，与让脚真正固定在地面，是两件不同的事情。

这给本章提供了一个明确的研究起点：

KV 已经开始解决动画之间的姿态一致性，接下来应该解决姿态与物理空间之间的一致性。

### 第三部分：Stride Warping 步幅适配

### 四、为什么正确的播放速度仍然可能造成滑步？

假设一段 Run 动画的原生运动参数为：

| 参数        | 数值   |
| --------- | ---- |
| 完整步态周期    | 0.8s |
| 一个周期的运动距离 | 3.2m |
| 原生移动速度    | 4m/s |
| 游戏实际移动速度  | 6m/s |

如果直接以1倍速播放，角色每经过一个步态周期，游戏实体移动4.8米，而素材原生运动只对应3.2米。

此时存在1.6米的周期运动距离差异。

这并不意味着脚滑距离恰好为1.6米，但说明原有动画步幅与实际移动速度已经明显失配。

我们有三种处理方式。

脚印为概念性运动示意，不是实际角色骨骼采样。

| 适配方式           | 处理结果      | 可能的问题    |
| -------------- | --------- | -------- |
| Playback Rate  | 播放1.5倍速   | 动作节奏过快   |
| Stride Warping | 步幅扩大1.5倍  | 腿部可能过度伸展 |
| Hybrid         | 同时调整步频与步幅 | 需要协调两个参数 |

商业级动画系统应该允许用户选择这三种策略，并控制各自的适配范围。

### 五、步频与步幅的数学关系

设原生移动速度为 ，播放速率倍率为 ，步幅缩放倍率为 。

在稳定周期运动的简化模型下：

v_{\\text{matched}}\\approx v_0rs

例如，原生4m/s的 Run 动画适配6m/s：

| 播放倍率 | 步幅倍率 | 理论适配速度 |
| ---- | ---- | ------ |
| 1.50 | 1.00 | 6m/s   |
| 1.00 | 1.50 | 6m/s   |
| 1.25 | 1.20 | 6m/s   |
| 1.20 | 1.25 | 6m/s   |

我更倾向于最后两种混合方案。

因为它们不会将全部运动差异都交给某一种技术处理。

### 交互实验：步频与步幅的联合适配

### KV · Stride Adaptation Lab

素材原生速度

4.0m/s

实际移动速度

6.0m/s

动画播放倍率

1.20×

最大步幅倍率

1.30×

理想步幅倍率

### 1.25×

受限后步幅倍率

### 1.25×

理论剩余速度误差

### 0.00m/s

适配状态

范围内

周期运动的简化运动学模型，未计算真实骨骼及地面接触。步幅上下限为演示参数，不代表所有骨架均可接受该范围。

如果实际速度与原生速度差异过大，正确处理方式不一定是继续扩大步幅，而可能是选择另一种步态。

例如 Walk 动画不应该通过极端加速和拉伸，强行变成 Sprint 动画。

### 六、Stride Warping 到底怎样修改骨骼？

Stride Warping 不是将整个角色沿前进方向缩放。

那样会连身体、武器、碰撞体甚至角色高度一起改变。

更合理的做法是修改足部目标相对于骨盆或其他明确参考点的位置，再通过 IK 调整腿部。

设足部位置为 ，参考位置为 ，单位移动方向为 。

将相对位置分解为平行和垂直于移动方向的分量：

r=p_f-p_hr_{\\parallel}=(r\\cdot d)dr_{\\perp}=r-r_{\\parallel}

对平行分量进行步幅适配：

p_f'=p_h+sr_{\\parallel}+r_{\\perp}

足部目标重新定位示意。实际求解应保持骨骼长度，并检查膝关节及骨盆的可达范围。

上述公式可以作为第一版目标生成实验，但不是完整的 Stride Warping 算法。

真正用于游戏时还必须考虑足部接触阶段。

已经锁定在地面的支撑脚，不能因为步幅倍率发生变化就跟着重新定位。

因此 Stride Warping 应该优先调整摆动脚、未来落脚目标以及未受硬约束的足部位置，并与 Foot Lock 共同工作。

### 第四部分：Foot Contact 与 Foot Lock

### 七、什么时候脚才应该被锁定？

这是整个足部修正系统最重要的问题。

如果角色正在奔跑，脚接近地面就立即锁定，可能出现摆动脚突然被吸附至地面的现象。

如果完全依赖动画 Marker，又可能出现动画认为脚已经着地，但角色实际上正在下落的情况。

因此必须区分四种状态。

| 状态                | 含义                   |
| ----------------- | -------------------- |
| Authored Contact  | 素材中标记的接触区间           |
| Estimated Contact | 根据脚部高度、速度推断的接触       |
| Physical Contact  | 根据角色运动与环境查询得到的实际接触信息 |
| Foot Lock         | 系统最终施加的足部空间约束        |

注意，KCC 的 `IsGrounded` 只说明角色实体满足接地条件，并不代表左右脚都真实接触地面。

例如跑步时角色胶囊体保持接地，但人体动画可能存在双脚腾空阶段。

### 八、完整的足部接触周期

初级 Foot Lock 往往直接锁定脚踝 Transform。

但高级系统应该进一步考虑：

* 脚跟先着地。

* 脚掌完全接触地面。

* 脚跟抬起，脚尖仍然保持支撑。

* 脚尖释放，进入摆动阶段。

如果始终冻结整个脚踝的位置和旋转，就会破坏自然的 Heel-to-Toe Roll（脚跟到脚尖的滚动过程）。

Kovar 等人的脚滑修正研究也专门讨论了脚跟、前脚掌之间的约束转换，以及逐帧独立 IK 容易造成的连续性问题。research.cs.wisc.edu

因此我建议 KV 第一版支持整脚或指定足部参考点锁定，之后再扩展 Heel Lock、Toe Lock 和 Foot Roll。

### 九、Foot Lock 的运行时生命周期

```mermaid
stateDiagram-v2
    [*] --> Free
    Free --> Candidate: 检测到接触候选
    Candidate --> Locked: 接触条件成立
    Candidate --> Free: 候选失效
    Locked --> Releasing: 离地或约束不可达
    Releasing --> Free: 释放完成
    Releasing --> Candidate: 新接触
```

| 状态        | 运行时行为         |
| --------- | ------------- |
| Free      | 使用原始动画及步幅适配结果 |
| Candidate | 判断是否具备可靠锁定条件  |
| Locked    | 保持接触锚点，求解腿部   |
| Releasing | 平滑减少约束权重      |

这个生命周期应当独立于角色的 Locomotion 状态。

因为即使一直处于 Run，左右脚也会不断经历 Free、Locked、Releasing。

而从 Run 进入 Pivot 时，已有的支撑约束也可能继续存在，不应该仅因动画状态变化就自动销毁。

### 第五部分：空间锚点与脚底锁定

### 十、Foot Lock 最基本的实现原理

假设角色左脚在时刻 确认接触地面。

保存它的接触位置：

A_L=P_{\\text{contact}}(t_0)

此后，即使实体继续向前移动，左脚的目标位置也保持在该锚点。

为了自然进入和退出锁定，还可以使用约束权重：

p_{\\text{target}}=
(1-w_{\\text{lock}})p_{\\text{animation}}
+w_{\\text{lock}}A_L

其中 在0到1之间变化。

但只有在权重达到1且目标可达、求解正确时，才能期望足部严格保持锚点。

部分权重本身就允许残余滑动。

### 十一、移动平台上的 Foot Lock 如何处理？

假设角色站在一艘移动船只上。

如果将脚锁定在绝对世界坐标，船继续向前移动，角色的腿就会被错误地留在原地。

正确方案是保存相对于支撑物体的接触锚点。

锁定时：

A_{\\text{local}}=M_{\\text{ground}}^{-1}A_{\\text{world}}

后续每次更新：

A_{\\text{world}}(t)=M_{\\text{ground}}(t)A_{\\text{local}}

这样即使平台发生平移和旋转，脚也能够跟随对应接触点。

还应保存平台身份及接触法线，并在平台销毁、瞬移或者不再有效时释放约束。

这项能力对于未来 ARPG 的移动机关、升降台和动态地形都非常重要。

### 第六部分：Contact Arbitration 接触仲裁

### 十二、多段动画混合时，究竟听谁的接触标记？

假设 Walk 和 Run 正在进行同步混合。

当前权重：

| 动画   | 权重  | 左脚状态 |
| ---- | --- | ---- |
| Walk | 40% | 支撑   |
| Run  | 60% | 摆动   |

这时不能简单规定任何一个动画处于支撑状态，脚就必须锁定。

也不适合每帧只听权重最高的动画，否则在50%附近可能发生频繁切换。

我建议采用统一的接触仲裁机制。

首先将接触状态表达为连续置信度，再结合实际地面信息和已有锁定状态。

C_{\\text{blend}}=\\sum_iw_iC_i

然后通过进入与退出阈值、最短有效接触时间，以及足部运动趋势判断是否建立或释放锁定。

### 接触仲裁示意

### Foot Contact Arbitration

Walk 权重 · 左脚支撑

40

%

Run 权重 · 左脚摆动

60

%

当前左脚已经锁定

环境接触条件有效

当前素材接触置信度

0.40

### 保持自由

独立仲裁原型。0.3和0.7是演示阈值；真实接触还需要足部位置、速度、接触阶段及环境数据。

需要强调，混合接触置信度也只是候选信息，不能证明混合后的脚真正接触了地面。

最终必须检查实际输出姿态，并允许在数据不可信时禁用锁定。

### 第七部分：Two Bone IK 两段骨骼求解

### 十三、IK 为什么能够让脚到达指定位置？

普通骨骼动画采用 FK（Forward Kinematics，正向运动学）。

给定大腿和小腿的旋转，计算脚的位置。

而 IK（Inverse Kinematics，逆向运动学）执行相反的过程：给定脚的目标位置，反求大腿与小腿应该怎样旋转。

两段骨骼的几何关系。大腿、小腿长度保持不变，通过调整关节旋转到达足部目标。

根据余弦定理，膝关节处三角形的内角为：

\\theta=\\arccos\\left(
\\frac{L_1^2+L_2^2-d^2}{2L_1L_2}
\\right)

这里的 是三角形内角，不是 Unity 骨骼的局部欧拉旋转角。

真正求解时还需要确定膝盖弯曲平面，这就是 Knee Hint 或 Pole Vector 的作用。

### 十四、IK 最重要的限制：可达范围

一个长度固定的两段骨骼链，其目标距离必须满足：

|L_1-L_2|\\leq d\\leq L_1+L_2

如果大腿0.45米，小腿0.45米，脚最多只能到达距髋关节0.9米的位置。

不能为了严格 Foot Lock 就强行将腿拉长到1.2米。

### 交互实验：Two Bone IK

### KV · Two Bone IK Solver

目标水平位置

0.38m

目标垂直距离

0.66m

大腿长度

0.45m

小腿长度

0.45m

请求目标距离

### 0.762m

膝盖弯曲量

### 64.4°

最大伸展长度

### 0.90m

目标残余误差

### 0.0cm

二维解析求解示意，包含可达距离限制。正式三维求解还需骨骼轴向、旋转约束、Hint、足部旋转及数值稳定性处理。

这个实验也能说明一个高级动画中的常见问题：Knee Popping（膝盖突然弹动）。

当腿接近完全伸直时，即使脚部目标只发生很小变化，也可能需要膝盖产生较大的角度变化。

因此不能只限制最大腿长，还需要设置伸展安全余量、膝关节稳定策略以及目标连续性。

### 第八部分：Pelvis Adjustment 骨盆适配

### 十五、为什么只修正双脚还不够？

假设角色的一只脚站在较高台阶上，另一只脚站在较低地面。

如果骨盆始终保持原有动画高度，那么一条腿可能过度弯曲，另一条腿可能根本无法到达地面。

固定骨盆高度

低处的脚可能无法到达地面。

调整骨盆高度

为双腿提供更合理的可达空间。

第一版可以将骨盆修正限制为角色局部竖直方向上的一个有界偏移。

假设骨盆偏移为 ，两条腿的目标残余误差为 、。

可以构造一个简单的目标函数：

C(h)=w_LE_L(h)^2+w_RE_R(h)^2+\\lambda h^2

其中最后一项用于限制不必要的骨盆移动。

正式实现不一定需要复杂优化器。

第一版完全可以根据双腿可达范围，计算候选骨盆高度，再进行平滑与限幅。

骨盆修正属于视觉姿态调整，不应该直接改变 KCC 胶囊体的高度和世界位置。

如果需要改变实体高度，应由独立的角色运动或碰撞系统明确执行。

### 第九部分：Foot Placement 与真实地形

### 十六、脚应该怎样适应斜坡？

Foot Placement 主要负责计算：

| 数据                   | 含义          |
| -------------------- | ----------- |
| Ground Point         | 候选脚部接触点     |
| Ground Normal        | 接触面法线       |
| Ground Identity      | 支撑物体身份      |
| Surface Confidence   | 接触信息可靠性     |
| Foot Target Rotation | 足部与接触面相符的旋转 |

第一版可以使用 Raycast 或 SphereCast，得到脚下的地面候选。

但是对于台阶边缘、复杂碰撞体和脚掌跨越多个高度的情况，单射线可能出现不稳定。

因此可以进一步比较以下方案。

| 检测方式                  | 特点                 |
| --------------------- | ------------------ |
| Single Ray            | 简单、成本低             |
| Heel + Toe Rays       | 能感知脚掌两端的高度差异       |
| SphereCast            | 对地形细小变化具有一定容忍度     |
| Multi-point Footprint | 估计更完整的脚底支撑面        |
| Predicted Step Query  | 查询未来落脚位置，而不只查询当前脚下 |

我建议第一版采用脚跟与脚尖双点检测作为重点实验之一，同时保留单点检测基准。

### 十七、楼梯表现为什么尤其困难？

楼梯是此前 ARPG 项目中非常值得重视的场景。

它包含两个互相关联但不相同的问题。

| 系统                      | 解决的问题         |
| ----------------------- | ------------- |
| KCC Step Up / Step Down | 实体能否稳定跨越台阶    |
| Foot Placement          | 脚应该踩在哪一级台阶    |
| Pelvis Adjustment       | 角色视觉高度如何平滑变化  |
| Step Prediction         | 下一次摆腿应该落到哪里   |
| Stair Locomotion        | 是否需要专门的上下楼梯动画 |

旧项目即使修好了 KCC 的楼梯接地，也不意味着楼梯动画会自动变得自然。

反过来，即使脚部 IK 能正确踩到台阶，如果 KCC 本身一直上下抖动，最终表现仍然不会理想。

这两个专项应该通过明确的运动反馈接口协作。

### 第十部分：Step Prediction 下一步落脚预测

### 十八、为什么仅修正当前脚下位置是不够的？

假设角色正在向前奔跑，即将走上一个台阶。

当前摆动脚仍然处于角色后方。

如果系统只查询当前摆动脚正下方的地面，那么它可能直到即将落脚时才发现前方存在台阶。

表现上就会出现脚在最后一刻突然抬高。

更自然的处理方式是提前预测下一次落脚位置。

一个简单的候选模型：

P_{\\text{landing}}=
P_{\\text{root,predicted}}+
R_{\\text{predicted}}P_{\\text{foot,source}}

其中：

| 输入     | 职责              |
| ------ | --------------- |
| 预测根位置  | 下一次落脚时角色可能到达的位置 |
| 预测朝向   | 下一次落脚时角色可能具有的方向 |
| 素材足部位置 | 动画在落地语义时的原生足部目标 |
| 环境查询   | 检查目标地面的实际高度与可用性 |

Rune Johansen 的公开 Locomotion 研究中，脚步位置和足部轨迹就是非常重要的半程序化动画组成部分，其研究主页提供了 Footbase 与足部轨迹的演示。runevision.com

### 十九、摆动脚轨迹应该怎样修正？

这里不能简单对整个脚的世界坐标进行插值，因为可能破坏原本的抬脚节奏。

更适合研究的是保留原动画足部轨迹，并在摆动期逐渐叠加空间修正。

例如：

p_{\\text{corrected}}(u)
=p_{\\text{source}}(u)+w(u)\\Delta p

其中 是摆动阶段的修正权重曲线。

如果玩家突然改变方向，下一次落脚目标也可以重新规划，但需要避免高频目标变化引起腿部抖动。

这一部分已经接近程序化步态生成的领域。

我建议将 Step Prediction 放在第一版 Foot Lock 和 Foot Placement 完成之后，而不是同时开发所有功能。

### 第十一部分：Orientation Warping 与 Foot Lock 的冲突

### 二十、方向适配不能破坏已有支撑

LMX-07 中，我们讨论过利用有限方向素材表现连续移动方向。

但如果下半身正在进行 Orientation Warping，同时某只脚已经锁定地面，就会出现多个系统试图控制同一部位的问题。

例如：

| 模块                  | 对左脚的要求        |
| ------------------- | ------------- |
| Orientation Warping | 将下半身旋转30°     |
| Stride Warping      | 将落脚位置向前延长20cm |
| Foot Placement      | 将脚抬高至台阶       |
| Foot Lock           | 保持脚在原地        |
| Inertialization     | 延续此前的足部运动趋势   |

如果五个模块分别修改骨骼，最后执行的模块可能覆盖前面所有结果。

这是一种非常危险的系统架构。

### 二十一、不要让所有模块直接操作骨骼

我建议引入统一的足部目标生成与约束解析阶段。

```mermaid
flowchart TD
    A[Base Animation Pose] --> B[Orientation Adaptation]
    B --> C[Stride Target Generation]
    C --> D[Terrain Placement]
    D --> E[Foot Constraint Resolver]
    F[Contact Arbitration] --> E
    G[Existing Lock Anchor] --> E
    E --> H[Pelvis Adjustment]
    H --> I[Leg IK Solver]
    I --> J[Final Pose]
```

大部分模块负责生成候选目标，而不是直接执行完整腿部 IK。

最后由 `FootConstraintResolver` 决定有效目标，再由统一求解器输出骨骼姿态。

推荐的约束顺序如下。

| 优先级   | 约束               |
| ----- | ---------------- |
| 基础合法性 | 骨架可达范围、有效骨骼及有限数值 |
| 业务接管  | 外部全身动作、强制姿态、明确禁用 |
| 稳定接触  | 已确认的有效支撑锚点       |
| 环境约束  | 地面高度及方向          |
| 运动表现  | 步幅、移动方向及原生足部轨迹   |
| 视觉柔和  | 平滑及有限补偿          |

这个优先级并非要求无条件满足所有上级约束。

例如当支撑锚点已经超出腿部可达范围，就应该释放或调整约束，而不是破坏骨骼。

### 第十二部分：Pose Processing Pipeline

### 二十二、KV 最终动画执行顺序应该是什么？

这是本章最重要的架构决议之一。

01

Animation Selection

Start / Run / Pivot / Stop / Pose Search

02

Time Resolution

Action Time / Distance Matching / Gait Phase

03

Base Animation Evaluation

Clip / Mixer / Transition

04

Inertialization

改善切换时的姿态及速度连续性

05

Layer Composition

按照遮罩组织上半身及其他动作层

06

Orientation / Stride Adaptation

修正运动方向与候选步幅

07

Contact & Terrain Resolution

支撑约束、地形、足部目标仲裁

08

Pelvis & Leg IK

可达范围协调与最终腿部求解

09

Final Pose Output

最终骨骼姿态与品质诊断

这是一条推荐的基础层 Locomotion 求值顺序，不是所有动画系统都必须遵循的固定图结构。

例如上半身攻击也可能具有自己的独立 Inertialization；全身动作可能要求直接禁用某些 Warping；装备、手部 IK、瞄准等处理也可能具有不同的依赖顺序。

对于商业级 KV，我建议允许注册有限、明确的姿态处理阶段，而不是允许任意组件在 LateUpdate 中竞争修改骨骼。

### 第十三部分：与 ADS 战斗动作的协作

### 二十三、不能让 Foot Lock 破坏攻击动作

假设角色执行一段向前突进3米的斩击动画。

如果 Locomotion 的 Foot Lock 仍然试图把左脚保持在攻击开始前的位置，最终可能发生：

* 腿部被强行拉向后方。

* 身体姿态变形。

* 攻击动画中的蹬地动作被破坏。

* 实际运动和挥刀姿态产生冲突。

因此姿态处理器需要明确的动作级控制权。

| 动作类型   | 默认候选处理                 |
| ------ | ---------------------- |
| 普通 Run | 启用步幅适配及足部锁定            |
| 原地攻击   | 保留明确授权的接触约束            |
| 突进攻击   | 使用动作专用接触策略             |
| 闪避翻滚   | 通常禁用普通 Locomotion 足部约束 |
| 空中攻击   | 禁用普通地面 Foot Lock       |
| Pivot  | 保留合法支撑脚，允许旋转或释放        |
| 双人演出   | 根据空间对齐及演出约束控制          |
| 死亡、倒地  | 交给对应表现系统               |

对于 ADS，可以在 AnimationBinding 或独立的姿态处理配置中引用相应策略。

但 KV Core 不能直接依赖 `ActionData` 或 `GameplayTagContainer`。

这是我们此前坚持商业插件独立性的直接体现。

### 第十四部分：Unity 实现路线

### 二十四、使用 Unity Animation Rigging，还是自行开发 IK？

这是一个值得认真选型的问题。

Unity Animation Rigging 已经提供 Two Bone IK、目标权重、旋转权重以及 Hint 等能力。

其 `RigBuilder` API 也支持向外部 PlayableGraph 构建 Rig 节点，以及在手动求值前同步约束数据。1.3.0 +1

而 Unity 原生的 `AnimationScriptPlayable` 与 `AnimationStream` 则允许我们通过自定义 Animation Job 读写动画流中的姿态。Unity Docs +1

| 实现路线                    | 优点                 | 局限              |
| ----------------------- | ------------------ | --------------- |
| Transform 原型            | 调试简单，适合验证算法        | 执行顺序和正式集成容易出现问题 |
| Unity Animation Rigging | 现有求解器和可视化工具        | 增加可选依赖，需要验证图集成  |
| 自定义 Animation Job       | 更容易统一 KV 生命周期与数据契约 | 开发和测试成本较高       |
| 全自研 IK 框架               | 最大控制能力             | 当前阶段没有必要一次完成    |

我的推荐是：

先复用 Unity Animation Rigging 验证目标生成与约束仲裁，再根据正式集成和性能结果决定是否自行实现求解器。

不需要为了证明 KV 是独立开发的商业动画插件，就把所有已经成熟的数学求解工具重新写一遍。

不过，官方 API 支持外部图不等于它已经与我们当前的 ClipPlayback 完全兼容。正式接入前仍需验证 Animator 输出所有权、约束排序、手动 `Evaluate(0)` 以及节点释放行为。

还可以观看 Unity 开发者的公开分享：[Extending the Animation Rigging Package with C#](https://www.youtube.com/watch?v=xwwK0lAlSyY&utm_source=chatgpt.com)。YouTube

### 二十五、建议的插件模块划分

```text
KineVance
├── Core
│   ├── ACD
│   ├── Playback
│   ├── Mixer
│   ├── TimeMapping
│   └── Transition
│
├── PoseProcessing
│   ├── Pose History
│   ├── Inertialization
│   ├── Bone Binding
│   └── Processor Pipeline
│
├── Locomotion
│   ├── Gait Synchronization
│   ├── Distance Matching
│   ├── Stride Warping
│   ├── Orientation Warping
│   ├── Contact Resolver
│   ├── Foot Lock
│   └── Foot Placement
│
└── IK
    ├── Limb Solver
    ├── Pelvis Adjustment
    └── Rigging Adapter
```

以上是产品层面的逻辑组织，不意味着需要立即创建对应数量的程序集。

### 二十六、候选数据契约

```csharp
public struct FootTarget
{
    public Vector3 Position;
    public Quaternion Rotation;

    public float PositionWeight;
    public float RotationWeight;

    public float ContactConfidence;
    public bool IsLocked;
}
```

```csharp
public struct LimbRigDefinition
{
    public Transform Upper;
    public Transform Lower;
    public Transform Foot;

    public Transform Heel;
    public Transform Toe;

    public Vector3 PreferredBendDirection;
}
```

正式实现中，静态骨架定义、运行时骨骼绑定句柄以及可变约束状态应该分离。

特别是不同角色拥有不同骨骼比例时，Foot Contact 的时间语义可能可以复用，但具体空间目标和可达范围必须根据目标骨架重新计算。

### 第十五部分：真正值得制作的 Locomotion Showcase

### 二十七、连续运动动画综合 Demo

这一阶段不应该只制作一个站在斜坡上的 Foot IK 展示。

我们需要证明这些技术能够真正改善完整的移动过程。

候选测试场地设计。需要真实角色动画、物理运动及连续操作，而不是仅使用静态姿态展示。

### 二十八、建议制作八段实际演示

| Demo   | 内容                         | 主要观察点       |
| ------ | -------------------------- | ----------- |
| SW-D01 | 同一 Run 对应不同实际速度            | 步频与步幅适配     |
| SW-D02 | Walk → Run → Sprint → Stop | 不同步态之间的自然衔接 |
| FL-D01 | 奔跑急停                       | 制动脚是否稳定     |
| FL-D02 | 高速180° Pivot               | 支撑、旋转及重新蹬地  |
| FL-D03 | 原地90°及180°转身               | 足部约束与旋转权威   |
| FP-D01 | 上坡、下坡及楼梯                   | 落脚与骨盆协调     |
| FP-D02 | 移动及旋转平台                    | 支撑物局部空间锁定   |
| FP-D03 | 奔跑 → 攻击 → 奔跑               | 战斗接管及约束释放   |

建议同一测试输入保留四组对照：

A · 基准动画

专用素材、同步、过渡

B · 步幅适配

A + Stride Warping

C · 支撑修正

B + Foot Lock

D · 空间适配

C + Terrain / Pelvis IK

先使用相同的素材和运动输入隔离变量，再比较完整方案的实际操作手感。

### 第十六部分：高级动画品质评价

### 二十九、Foot Slip Accumulator 还需要怎样扩展？

当前源码中的 `FootSlipAccumulator` 已经能够测量连续支撑采样之间的水平位移。

下一阶段建议扩展以下评价维度。

| 指标                 | 意义                 |
| ------------------ | ------------------ |
| Support Travel     | 支撑期间累计滑动路程         |
| Anchor Drift       | 相对于初始锚点的最大漂移       |
| Peak Slip Speed    | 最大瞬时滑动速度           |
| Penetration Depth  | 脚底穿入地面的程度          |
| Hover Height       | 支撑脚悬空高度            |
| IK Residual        | 目标位置与实际求解位置的差异     |
| Knee Angular Spike | 膝盖旋转突变             |
| Pelvis Correction  | 骨盆修正量及变化速度         |
| Contact Accuracy   | 接触判断与人工复核的符合程度     |
| Response Latency   | 输入与实际运动、视觉响应之间的时间差 |

累计滑动路程：

E_{\\text{travel}}=
\\sum_i\\|p_i-p_{i-1}\\|

相对锚点的最大漂移：

E_{\\text{drift}}=
\\max_i\\|p_i-A\\|

二者不能相互替代。

例如一只脚在接触点附近反复左右摆动，每次只移动1cm，但累计移动距离可能达到20cm。

它的最大漂移不大，却仍然具有明显抖动。

另外，移动平台上的评价应优先使用相对于支撑物体的坐标；Pivot 中允许的脚掌滚动或旋转也需要采用对应接触参考点，而不是无条件将脚踝移动认定为滑步。

### 第十七部分：策划可视化编辑能力

### 三十、KV Locomotion Pose Studio

KineVance · Pose Studio

设计原型 · Run Pivot 180

左脚状态

Locked

右脚状态Free / Swing

步幅倍率

### 1.18×

骨盆偏移

### -4.2cm

| Contact Source     | ACD + Ground Query |
| ------------------ | ------------------ |
| Left Anchor Drift  | 0.3cm              |
| Stride Range       | 0.75–1.30×         |
| IK Residual        | 0.2cm              |
| Terrain Adaptation | Heel + Toe         |

虚构数据及骨骼示意，仅用于表达未来工具形态，不是当前工程实时运行结果。

正式编辑器应当允许策划直接完成：

| 编辑能力          | 制作价值            |
| ------------- | --------------- |
| 骨骼绑定          | 让不同角色复用空间修正系统   |
| 接触区间编辑        | 手工修正自动识别的落脚及离地  |
| 步幅范围配置        | 制作不同移动风格        |
| 足部锚点显示        | 检查脚滑原因          |
| Heel / Toe 预览 | 检查脚掌滚动          |
| IK 可达范围显示     | 防止过度伸展          |
| 地形测试          | 预览斜坡和楼梯         |
| 动作级处理配置       | 决定哪些攻击使用或禁用足部修正 |
| 处理前后对照        | 验证某个姿态处理器是否有效   |

### 第十八部分：技术选型与施工优先级

### 三十一、哪些技术应该优先开发？

| 阶段  | 建设内容                     |
| --- | ------------------------ |
| P0  | 骨骼绑定与统一足部目标              |
| P0  | 接触语义及可信度                 |
| P0  | 真实足部滑动诊断                 |
| P0  | Two Bone IK 对照验证         |
| P1  | Foot Lock 生命周期           |
| P1  | Stride Warping           |
| P1  | 步频与步幅联合适配                |
| P1  | 接触仲裁及姿态处理顺序              |
| P1  | 真实起停、Pivot 连续操控实验        |
| P2  | Foot Placement           |
| P2  | Pelvis Adjustment        |
| P2  | Orientation Warping 联合修正 |
| P2  | 动态平台支持                   |
| P3  | Heel / Toe 独立约束          |
| P3  | Step Prediction          |
| P3  | 高级地形及多足生物扩展              |

我不建议第一阶段就开发复杂的全身 IK 或任意地形上的程序化步态系统。

先在平坦地面上证明角色可以自然完成起步、跑步、反向 Pivot、停止以及重新起步，并且不会发生明显的脚滑和膝部异常。

这已经是一项具有实际产品价值的成果。

### 第十九部分：策划向能力总结

### DCS-LMX10 · 空间姿态修正与地形移动能力

| 编号   | 策划制作能力         | 解决的问题                |
| ---- | -------------- | -------------------- |
| DC01 | 配置角色原生步态速度及步幅  | 所有素材无法适配实际移速         |
| DC02 | 调整步频与步幅适配比例    | 播放过快或腿部过度伸展          |
| DC03 | 标定左右脚接触区间      | 系统不知道何时固定脚部          |
| DC04 | 制作自然奔跑支撑       | 持续移动出现脚滑             |
| DC05 | 制作具有支撑感的 Pivot | 反向过程中脚底滑动            |
| DC06 | 配置足部锁定与释放      | 接触状态突变导致脚部抽动         |
| DC07 | 配置角色腿部 IK      | 不同骨架难以适配             |
| DC08 | 制作斜坡和楼梯移动      | 脚穿地或悬空               |
| DC09 | 配置骨盆高度修正       | 腿部不可达或异常弯曲           |
| DC10 | 配置动态平台上的足部约束   | 平台移动时脚被留在原地          |
| DC11 | 为攻击配置独立姿态处理策略  | Locomotion IK 破坏战斗动画 |
| DC12 | 检查足部滑动及 IK 误差  | 动画品质只能凭肉眼判断          |
| DC13 | 比较修正前后的完整运动    | 无法评价技术收益             |
| DC14 | 复用骨架适配和姿态处理工具  | 每个角色重复开发             |

最终策划可以使用同一批动画资源，配合不同的步态速度、姿态约束和运动参数，制作不同体型及移动风格的角色。

同时保留原始动画的表演质量，而不是无条件通过程序化手段覆盖动画师制作的姿态。

### 第二十部分：工程验收标准

LMX-10 · 工程验收矩阵

候选施工任务，尚未执行

### 0/18

SW-AT01 · 步幅适配

不同实际速度下验证步频与步幅的协调关系。

SW-AT02 · 范围限制

超过适配能力时选择其他步态或安全回退。

SW-AT03 · 支撑保护

步幅变化不直接移动已有有效锁定锚点。

FL-AT01 · 接触生命周期

正确建立、维持及释放足部约束。

FL-AT02 · 混合接触

Walk、Run混合时不反复建立和解除锁定。

FL-AT03 · 世界空间漂移

测量真实运动期间的支撑脚滑动。

FL-AT04 · Pivot支撑

转向过程中保持合法接触点，不强制冻结整脚旋转。

FL-AT05 · 动态平台

平移、旋转及失效平台上的锚点行为正确。

IK-AT01 · 骨骼可达性

所有目标均遵循可达范围及有限数值约束。

IK-AT02 · 膝盖稳定

接近完全伸直时避免异常膝部突变。

IK-AT03 · 骨架复用

不同腿长角色能够独立解析骨架能力。

FP-AT01 · 斜坡

检查足部高度、法线和穿地情况。

FP-AT02 · 楼梯

上下台阶时协调KCC、落脚和骨盆。

FP-AT03 · 双脚冲突

目标不可同时满足时具有明确回退。

POSE-AT01 · 战斗接管

攻击、闪避和空中动作不受错误足部约束。

POSE-AT02 · 处理顺序

各模块不会无控制地覆盖同一骨骼目标。

POSE-AT03 · 真实操控

连续起停、转向和Pivot下验证品质与响应。

POSE-AT04 · 策划验收

无需修改C#即可配置两个不同骨架角色。

复制验收清单

### 第二十一部分：本轮候选技术决议

### LMX-R307—R316 · 步幅与接触

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R307 | Stride Warping 作为独立姿态适配能力 |
| R308 | 支持步频及步幅联合适配               |
| R309 | 步幅适配具有素材及骨架相关范围           |
| R310 | 步幅适配不直接缩放整个角色             |
| R311 | 区分素材接触、估计接触及环境接触          |
| R312 | Foot Lock 使用独立运行时生命周期     |
| R313 | 已有支撑锚点优先于普通步幅目标           |
| R314 | 接触仲裁支持连续置信度及迟滞            |
| R315 | 区分整脚、脚跟及脚尖约束              |
| R316 | 动态支撑物使用相对空间锚点             |

### LMX-R317—R326 · IK 与空间约束

| 编号   | 候选决议                       |
| ---- | -------------------------- |
| R317 | 足部目标生成与 IK 求解分离            |
| R318 | 两段骨骼求解必须满足可达范围             |
| R319 | 保留膝关节弯曲方向及稳定性约束            |
| R320 | Pelvis Adjustment 协调双腿可达范围 |
| R321 | 视觉骨盆修正不直接改变 KCC            |
| R322 | Foot Placement 消费环境接触信息    |
| R323 | 支持不同足部地面查询策略               |
| R324 | Step Prediction 作为独立增强能力   |
| R325 | 多种姿态处理统一进行足部目标仲裁           |
| R326 | 支撑约束不可达时允许安全释放             |

### LMX-R327—R336 · 系统集成与工具

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R327 | 建立明确的姿态处理阶段及顺序            |
| R328 | Inertialization 与最终足部约束协调 |
| R329 | 外部动作可以配置姿态处理权限            |
| R330 | KV Core 不直接依赖 ADS 业务类型    |
| R331 | 优先验证现有 Unity IK 作为可选求解后端  |
| R332 | 骨架定义、运行时绑定及约束状态分离         |
| R333 | 接触诊断支持世界及支撑物参考空间          |
| R334 | 区分累计脚滑、最大漂移及求解残差          |
| R335 | 建立多组可控连续运动演示              |
| R336 | 姿态修正同时验收品质、接触及输入响应        |

此前累计

### 306

本轮新增

### 30

累计候选决议

### 336

### 第二十二部分：高级 Locomotion 技术全景

经过 LMX-00—LMX-10 的研究，KV 已经在候选架构层面形成了比较完整的非 MM 高级移动技术路线。

L1 · 素材数据

ACD、Marker、Root Motion、Pose Features

L2 · 基础播放

Playback、Mixer、Layer、Parameter

L3 · 动画选择

Start、Stop、Turn、Pivot、Restart

L4 · 时间解析

TimeMap、Gait Sync、Distance Matching

L5 · 姿态过渡

Transition Library、Pose Matching、Inertialization

L6 · 空间适配

Orientation Warping、Stride Warping

L7 · 接触约束

Foot Lock、Foot Placement、Pelvis、IK

逻辑能力分层，不代表实际求值必须严格按照编号排列，也不表示这些能力已经完成开发。

未来 Motion Matching 主要增强动画选择和预测能力，但不会让这些底层技术全部失去价值。

素材分析、生命周期、时间映射、姿态过渡以及足部空间修正，仍然具有各自独立的职责。

### 第二十三部分：研究总体进度

KV-LMX 专项研究

### 11 / 12

### 91.7%

LMX-00 · 动画架构

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 生命周期与中断

LMX-06 · Start、Stop、Restart

LMX-07 · 高级转向与 Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 编辑器与综合验收

### 下一章 · LMX-11：综合架构、编辑器与商业插件交付能力

这是整个 LMX 专项的最后一章。

届时我建议不再继续单纯增加动画算法，而是进行一次全面的技术收敛。

| 研究板块                | 最终需要确定的问题              |
| ------------------- | ---------------------- |
| 产品定位                | KV 商业插件最终提供哪些独立能力      |
| 架构整合                | ACD 与 LMX 的研究成果如何合并    |
| 技术决议                | 哪些候选决议采用、修订或延后         |
| Locomotion Studio   | 如何可视化制作完整移动动画          |
| Animation Debugger  | 如何诊断时间、姿态、轨迹及接触        |
| Runtime API         | 普通用户如何快速接入，高级用户如何扩展    |
| Demo Production     | 如何制作真正具有说服力的完整动画演示     |
| Development Roadmap | 如何将研究成果转化为 Codex 的施工任务 |
| Quality Gate        | 如何验收商业插件而非仅验证数学算法      |
| Motion Matching     | 哪些基础设施能够直接服务后续 MM      |

尤其是目前累计的336条 LMX 候选决议，不宜直接全部作为施工要求。需要进一步与 ACD 决议去重，核对现有实现，然后形成一套规模合理的正式建设基线。

\*\*本轮研究边界：\*\*实际重新读取了 KV 历史源码中的 `GaitCycle`、`FootSlipAccumulator` 及 MOVE-66—70 实验报告，并查阅了 Epic、Unity 官方文档和公开动画研究主页。未重新运行 Unity、逐帧测量公开视频或核查未提交的云端工程。本轮的步幅公式、接触仲裁、IK 交互实验及处理顺序均属于候选设计，尚未证明完整真实 Locomotion 品质。可见性优化专项继续悬置，未扩大原有施工授权。

本轮核心结论：

高质量 Locomotion 不仅要求动作之间衔接自然，还要求角色真正像踩在地面上运动。

Start、Run、Turn、Pivot、Stop 负责表现运动过程；Distance Matching 与 Pose Matching 负责选择正确姿态；Inertialization 负责改善连续性；Stride Warping 与 Foot Lock 则进一步让身体、脚步和真实运动空间形成协调关系。

这套完整的技术组合，才是我希望 KV 最终能够展示出来的高级动画能力。


思考了 49s

### LMX-11 · 综合架构、可视化编辑器与商业插件交付

Architecture Baseline · Locomotion Studio · Production Roadmap · Quality Gate

KV-LMX 主线研究进度 · 本章完成后

### 12 / 12

### 100%

继承 LMX-R001—R336，本轮从 R337 开始。研究完成不等于工程开发完成。KV-ELS 可见性优化专项继续悬置。

这是 LMX 高级移动动画专项的最后一章。

我认为现在不应该继续无限增加动画算法，而应该进行一次技术收敛，将此前研究转化为一套真正能够开发、使用、编辑、测试和展示的商业级动画插件。

尤其需要避免一个问题：每研究一种技术就增加一个独立 System，最后拥有几十个管理器、数百项配置，却无法让一个角色自然地完成起步、奔跑和停止。

本章需要回答三个核心问题：

* 程序员如何开发和维护 KV？

* 动作策划如何使用 KV 制作高品质角色动画？

* 我们如何证明 KV 最终具备商业级动画系统的实际能力？

### 一、重新确定 KineVance 的产品定位

KV 不应该只是 ARPG 项目的动画子系统，也不应该仅仅成为 Unity Animator Controller 的代码替代品。

我建议将其定位为：

KineVance — 面向 Unity 的数据驱动、可扩展、高级实时角色动画系统。

它需要支持三个层次的用户。

| 用户类型       | 使用方式                                |
| ---------- | ----------------------------------- |
| 普通开发者      | 直接播放 Clip、配置混合和淡变                   |
| 动作策划、技术动画师 | 通过 ACD 和 Locomotion Studio 制作高级动画表现 |
| 高级程序员      | 接入自研角色控制器、动作系统、网络同步及姿态算法            |

其中 ARPG 是 KV 的重要应用场景，但不是它的唯一应用场景。

我们的 ADS、Motion、KCC 都可以接入 KV，却不应该成为 KV 运行所必需的依赖。

### 二、先核查现有工程，避免重复建设

本轮重新读取了 GitHub 历史提交 `3b8f407` 中的 ACD 源码、Inspector 和两份实验报告。

| 实际资料                          | 当前可以确认的能力                         |
| ----------------------------- | --------------------------------- |
| ActionClipDefinition.cs       | Clip、裁剪区间、动作时长、速率曲线、Marker        |
| ActionClipDefinitionEditor.cs | Inspector 配置、动作进度拖动、实际素材时间显示及模型预览 |
| CharacterGaitSamples          | 正式角色三点速度混合、脚步相位、攻击完成后的移动恢复        |
| MOVE-71—75                    | 同速重复求值、相位更新、回调重入的隔离对照实验           |

这里有一个重要的架构迁移问题。

目前历史源码中的 ACD：

* 仍然直接保存 Duration 和 RateCurve。

* Marker 仍然使用动作进度。

* `CreatePreviewMap()` 明确拒绝循环动画。

* Inspector 仍然以单个非循环动作的预览为主。

这说明此前 ACD 研究提出的通用素材定义与消费者时间配置分离，尚不能直接视为这个历史版本已经实现的功能。

如果我们现在跳过 Foundation，直接在这个 ACD 上继续增加 Start、Run、Pivot、Foot Lock、MM 数据，很可能将 ACD 变成一个职责过重的大型资产。

应该先完善素材契约，再建设高级 Locomotion，而不是把全部研究成果直接堆进现有类中。

### 三、技术能力成熟度盘点

| 能力                           | 已掌握的工程证据 |
| ---------------------------- | -------- |
| Clip 播放、动作时间映射               | 历史实现     |
| 动作 Marker 与终态交接              | 历史实现     |
| ACD Inspector 与预览            | 历史实现     |
| 三点速度混合及步态同步                  | 历史实现     |
| 多方向混合与连续反向                   | 历史实验     |
| 可见性停采、姿态恢复                   | 历史实验，悬置  |
| 重复求值优化                       | 历史实验，悬置  |
| 通用 Start / Stop / Restart 选择 | 候选设计     |
| 专用 Pivot 与 Turn In Place     | 候选设计     |
| Distance Matching            | 候选设计     |
| Pose Matching                | 候选设计     |
| Inertialization              | 候选设计     |
| Stride / Orientation Warping | 候选设计     |
| Foot Lock、地形 IK              | 候选设计     |
| 综合 Locomotion Studio         | 候选设计     |

最新读取的历史报告记录了 PlayMode 130/130、EditMode 32/32、.NET 20/20 的结果，但这些测试不能证明上述所有候选能力已经实现，也不代表完成了目标设备验收。

本轮没有检查尚未推送的云端工作区。因此，这份成熟度盘点是指定历史版本的证据基线，而不是对当前所有分支的最终审计。

### 四、从成熟动画系统中借鉴哪些产品能力？

本轮进一步核查了 Animancer、Lyra、GASP 以及 UE 的动画调试工具。相比继续研究单一算法，现在更值得研究它们如何将技术转化为可使用的产品。

| 参考系统                     | 值得 KV 借鉴的能力                      |
| ------------------------ | -------------------------------- |
| Animancer                | 轻量播放 API、实时 Inspector、Mixer、过渡预览 |
| Lyra                     | 有限素材下的高级起停、距离匹配、步幅适配             |
| GASP                     | 连续运动、轨迹预测、姿态检索                   |
| UE Rewind Debugger       | 录制实际操作、回溯动画异常                    |
| Rune Johansen Locomotion | 半程序化步态、足部轨迹及地形适配                 |
| Unity Animation Rigging  | 可复用骨架约束及姿态求解                     |

Animancer 已经提供在非 PlayMode 下预览动画过渡的工具，也能够通过 Transition Library 编辑动画之间的过渡配置。kybernetik.com.au +1

UE 的 Rewind Debugger 则允许开发者录制 Gameplay 片段，再通过时间轴回溯变量、过渡和姿态选择结果。Epic Developer Community +1

这两种工具思想值得结合：

制作动画时使用预览工具，出现实际操作问题时使用录制回溯工具。

这比单纯建立一个类似 Animator Controller 的节点编辑器更有价值。

### 第二部分：KV 最终产品架构

### 五、KineVance Architecture Baseline V2.0

以下为综合 ACD 与 LMX 研究形成的候选架构基线。

Application Layer · 游戏应用层

ADS

KCC / Motion

AI

Equipment

Interaction

Networking

KV Extensions · 高级动画扩展

Locomotion

Start / Stop / Turn / Pivot / Gait

Motion Analysis

Root Motion / Distance / Trajectory

Pose Processing

Inertialization / Warping / IK

Motion Matching

Pose Features / Search / Prediction

KV Core · 通用动画基础设施

ACD / Clip

Playback Instance

Time Mapping

Mixer

Parameter

Transition

Layer / Mask

Marker

Graph Ownership

Playback Handle

Unity Animation Infrastructure

AnimationClip · Animator · PlayableGraph · Animation Job

KV Editor & Diagnostics

Asset Studio · Locomotion Studio · Transition Studio · Runtime Debugger · Trace Recorder

这个架构有三个关键约束。

第一，KV Core 不依赖任何 ARPG 游戏业务系统。

第二，Locomotion、Motion Matching、IK 等高级模块可以依赖 KV Core，但 Core 不依赖这些扩展。

第三，编辑器使用与 Runtime 一致的解析规则，但运行时不依赖 UnityEditor。

这些是逻辑职责边界，不意味着需要立即创建大量独立程序集或 Package。

### 六、哪些东西属于 KV，哪些不属于？

| 系统能力        | KV 职责              | 外部系统职责           |
| ----------- | ------------------ | ---------------- |
| 动画播放        | 播放、混合、过渡           | 请求播放什么           |
| 动作时间        | 素材时间解析             | ADS 逻辑时钟         |
| 移动动画        | Start、Run、Pivot 选择 | 实际移动能力           |
| 转向表现        | 视觉朝向、转身动画          | 实体朝向权威           |
| Root Motion | 提取、输出、分析           | 碰撞及实际执行          |
| Foot Lock   | 视觉足部约束             | 地面及实体运动          |
| 动画 Marker   | 语义标记查询、通知          | 攻击判定、Gameplay 事务 |
| 双人动画        | 多实例同步播放基础          | 参与者管理及空间对齐规则     |
| 装备动画        | 分层播放、语义锚点          | 装备归属及装卸事务        |
| 服装动画        | 可选姿态处理接口           | 布料、特效及装备表现模块     |

这意味着 KV 未来可以支持双人演出、装备装卸、攻击、受击等复杂场景，但不必将所有游戏玩法逻辑全部纳入自己的 Runtime。

### 第三部分：资产组织最终收敛

### 七、不要再为每一项技术都创建一个 ScriptableObject

此前研究中出现了大量候选数据结构。

如果全部独立资产化，那么制作一个普通角色可能需要创建几十个 SO，并在它们之间不断跳转。

我建议从策划操作角度，将资产组织收敛为七类主要资产。

| 资产                   | 职责                       |
| -------------------- | ------------------------ |
| ActionClipDefinition | 动画素材、片段、语义及分析入口          |
| PlaybackPreset       | 独立动画播放参数                 |
| MixerDefinition      | 混合样本及参数空间                |
| TransitionLibrary    | 动画之间的特殊过渡规则              |
| LocomotionProfile    | 角色移动动画能力集合               |
| RigProfile           | 骨骼绑定及姿态处理能力              |
| MotionDatabase       | 后续 Motion Matching 检索数据库 |

其他细小的配置优先作为内部可序列化数据存在，只有具备独立复用价值时，才拆分为单独资产。

### 八、ACD 的最终职责

ACD 依然是 KV 商业动画插件的一部分，并不是 ADS 专属资产。

```text
ActionClipDefinition
├── Source
│   ├── AnimationClip
│   ├── SourceRange
│   └── RigCompatibility
│
├── Semantics
│   ├── PointMarkers
│   ├── WindowMarkers
│   └── MotionClassification
│
└── Optional Analysis
    ├── RootMotion
    ├── Gait
    ├── Distance
    ├── Entry / Exit
    └── PoseFeatures
```

这里的 Optional Analysis 是逻辑组织。

高密度的逐帧骨骼数据、运动轨迹和搜索特征，可以保存为独立的生成数据，而不是全部序列化进 ACD 主资产。

普通用户只需要绑定 AnimationClip，设置合法范围，即可使用基础播放功能。

高级用户则可以进一步生成运动轨迹、接触标记和距离匹配数据。

### 九、手工数据与生成数据必须分离

这会直接决定未来动画工具链是否可靠。

| 数据来源          | 更新规则       |
| ------------- | ---------- |
| 原始 FBX / Clip | 保留来源，不随意改写 |
| 自动提取的运动数据     | 可重新生成      |
| 自动识别的接触标记     | 可重新分析      |
| 策划手工修正        | 默认保留       |
| 角色级移动配置       | 独立于素材重新导入  |
| 编译后的运行数据      | 可删除并重建     |

例如一段 Run 动画自动识别出的左脚触地时间为0.15秒，而动作策划检查后修正为0.18秒。

下一次重新分析 FBX 时，系统不能悄悄覆盖人工修正。

建议明确支持 Generated、Authored 和 Override 三种数据来源，并记录分析工具版本、素材版本及目标骨架。

### 第四部分：LocomotionProfile 的最终形态

### 十、怎样才能真正配置一个角色的 Locomotion？

一个角色需要的不是孤立的 WalkSpeed、RunSpeed 或某个巨大状态机，而是一套可组合的移动动画能力。

LocomotionProfile · Human_Sword

Movement Families

Idle

Walk

Run

Sprint

Transient Motions

Start

Stop

Restart

Pivot

Turn

Facing Policies

Free Movement

Lock-on

External

Transition Policies

Entry Selection

Commitment

Hysteresis

Time Adaptation

Phase Sync

Distance Matching

Rate Limits

Pose Processing

Inertialization

Stride

Foot Lock

IK

高级能力可以选择启用，也可以缺省。

例如某个怪物只有 Idle、Walk、Run，没有 Pivot 素材。

它应该依然能够移动，只是转向时使用普通 Steering 或 Mixer 回退，而不是整个角色无法工作。

### 十一、角色能力应当具有明显差异

### Locomotion Profile · 角色差异化配置

轻型刺客

普通战士

重甲骑士

漂浮机械体

最大移动速度

5 m/s

加速能力

12 m/s²

制动能力

14 m/s²

目标转向速度上限

420 °/s

基础过渡时长

120 ms

普通战士 · 表现能力

完整起停

左右 Pivot

距离匹配

Foot Lock

独立设计示例，所有数值均为假设参数。速度、加速度及制动能力实际由外部 Motion Profile 持有，KV 消费这些运动参数，而不是重新建立另一份物理权威。

这一设计对于 ARPG 尤其重要。

我们最终不仅要制作玩家，还要制作普通敌人、精英敌人、Boss、大型生物，甚至不遵循人类双足步态的角色。

### 第五部分：策划可视化编辑器

### 十二、KV 不应该有十几个彼此独立的 Studio

此前章节分别提出了 Distance Studio、Turn Studio、Pose Studio、Transition Studio。

它们更适合作为统一工作台中的不同功能视图，而不是十几个必须分别打开的编辑器窗口。

我建议最终保留四个主要工具。

| 工作台               | 主要职责           |
| ----------------- | -------------- |
| Asset Studio      | 素材导入、标记、分析、裁剪  |
| Locomotion Studio | 移动能力、混合、起停、转向  |
| Transition Studio | 两段或多段动画的过渡制作   |
| Runtime Debugger  | 实际游戏录制、分析、故障回溯 |

### 十三、Locomotion Studio 应该长什么样？

下面是一套可切换功能页的编辑器设计原型。它重点表达策划制作流程，不是已经连接 Unity Runtime 的工具。

KineVance · Locomotion Studio

Human_Sword_Locomotion

素材Mixer起停转向姿态

速度参数

4.0m/s

方向参数

45°

本原型只展示配置逻辑与工具布局，不执行真实动画、物理求解或素材搜索。正式编辑器应使用真实 KV Runtime 预览适配器。

### 十四、编辑器真正需要解决的是连续操作预览

我认为现有动画编辑工具最容易忽视一个问题。

单独预览 RunStart 动画，可能完全正常。

单独预览 RunStop 动画，也可能完全正常。

但玩家连续操作时：

```text
Idle
  → Start
  → Run
  → Stop 120ms
  → Restart
  → Run
  → Pivot
  → Run
```

整个表现却可能充满跳变。

所以 Locomotion Studio 应当增加一种特殊的测试资产：Input Sequence（输入序列）。

策划可以提前制作一段可重复执行的操作，然后对照修改动画配置前后的效果。

| 时间    | 移动输入  | 操作    |
| ----- | ----- | ----- |
| 0.0s  | 无     | 待机    |
| 0.5s  | W     | 起步    |
| 2.0s  | W + D | 连续转向  |
| 3.0s  | S     | 大角度反向 |
| 4.0s  | 无     | 制动    |
| 4.12s | W     | 急停重启  |
| 5.5s  | 无     | 完整停止  |

这个输入序列应当能够被保存、分享、回归测试和重新播放。

它比手动点击不同的动画状态更接近真实游戏开发。

Unity 2022.3 已提供 `AnimationMode.SamplePlayableGraph()` 以及 `AnimationScriptPlayable` 等底层入口，可以作为编辑预览及姿态扩展的候选技术基础。Unity 脚本 API +1

但仍然需要验证预览图与正式运行图的语义一致性，不能直接使用一套独立的编辑器近似算法冒充真实 Runtime。

### 第六部分：KV Runtime Debugger

### 十五、建立可回溯的动画调试器

相比继续增加编辑器配置项，我认为 Runtime Debugger 是 KV 最值得投入的产品能力之一。

以后当你看到视频中的角色急停后硬切，不应该只能凭肉眼猜测是 Fade 时间太短。

我们应该能够回到发生问题的那一帧，查看：

* 玩家什么时候重新输入移动？

* 实体速度是否已经归零？

* Stop 当前采样时间是多少？

* 系统为什么选择了 Start，而没有选择 Restart？

* Run 从哪个步态相位进入？

* 旧动画的贡献权重还有多少？

* 足部接触约束是否错误释放？

### 十六、动画时间轴回溯原型

KV Animation Trace

回溯原型

回溯时间

1.260s

当前动画族

### Stop

当前运动速度

### 2.72m/s

状态已持续

### 110ms

当前片段区间进度

### 92%

所有时间、速度、Marker 及状态切换均为虚构演示数据。区间进度不等于实际 ClipTime；正式工具需要分别记录。

UE 已经证明动画录制回溯具有实际制作价值，其 Animation Insights 还能跟踪混合数据和动画运行状态。Epic Developer Community +1

KV 不需要立即复刻一个完整的 UE Insights。

第一版只需要能够记录有限时间内的关键数据，并将同一角色的输入、实际运动、状态、素材时间和过渡权重放在同一个时间轴上。

这就能显著改善动画问题的定位效率。

### 第七部分：Runtime API 设计

### 十七、普通用户的使用成本必须足够低

商业插件如果播放一个动画就需要配置大量资产和 Context，那么它的使用门槛会非常高。

我建议 KV 提供三个复杂度层次的调用方式。

### Level 1 · 直接播放

```csharp
player.Play(idleClip);

player.Play(runClip, fadeDuration: 0.12f);

player.Play(attackACD);
```

适合普通开发者，不要求用户理解高级 Locomotion。

### Level 2 · 数据驱动播放

```csharp
player.Play(new PlaybackRequest
{
    Source = attackACD,
    TimeMode = TimeMode.FitDuration,
    Duration = 0.65f,
    Transition = attackTransition
});
```

适合需要精细控制动作节奏的用户。

### Level 3 · 高级移动表现

```csharp
locomotion.Submit(new LocomotionInput
{
    DesiredVelocity = desiredVelocity,
    ActualVelocity = actualVelocity,
    DesiredFacing = desiredFacing,
    IsGrounded = grounded,
    DeltaTime = deltaTime
});

locomotion.UpdatePresentation();
```

由高级 Locomotion 扩展处理起停、转向、步态、选择与采样。

以上全部是候选 API 示例，并不是当前 KV 已经存在的可编译接口。

最重要的原则是：三个层次最终共用相同的 Runtime，而不是分别开发三个动画播放器。

### 第八部分：真正的 Locomotion 演示目标

### 十八、我们究竟应该制作怎样的 Demo？

此前已经提出很多独立测试场景。

现在我建议将它们统一成一个真正可以操作的 KineVance Advanced Locomotion Showcase。

建议的 Unity 测试场地俯视设计。并非已经创建的场景。

这个 Demo 应该首先是一个好用的第三人称角色控制展示，其次才是算法实验环境。

### 十九、最终展示的六条连续动画链路

01 · 自由探索

Idle → WalkStart → Walk → Run → Sprint → Stop

重点观察：起步发力、走跑过渡、制动收势

02 · 高速转向

Run → MovingTurn → QuickTurn → Pivot → Run

重点观察：身体倾斜、支撑脚、反向蹬地

03 · 急停重启

Run → Stop → Restart → Run

重点观察：连续操作、不必要的动画重启

04 · 锁敌战斗

Run → Refacing → Strafe → StrafePivot

重点观察：实体朝向与运动方向分离

05 · 地形移动

Walk → StairUp → Run → SlopeDown → Land

重点观察：足部地形适配、骨盆及真实接地

06 · 战斗接管

Run → Attack → Combo → Dodge → Run

重点观察：动作生命周期、步态恢复及姿态连续性

其中第一、二、三条应该成为最优先制作的实际视频。

因为它们最能直接检验我们这十二章研究是否真的解决了 Locomotion 表现问题。

### 二十、建议参考的实际动态演示

这里保留四组具有长期研究价值的公开资料。

| 参考                            | 用途                      |
| ----------------------------- | ----------------------- |
| Rune Johansen Locomotion 视频合集 | 半程序化动画、连续方向及地形适配        |
| Lyra Starts & Stops 技术演示      | 不依赖完整 MM 的高级起停          |
| Epic：将 Lyra 动画系统适配至其他游戏       | 真实素材迁移及动画品质取舍           |
| GASP 官方项目与技术说明                | Motion Matching 与高级连续移动 |

runevision +3

Epic 的 Lyra 适配文章尤其值得再次阅读。它明确讨论了过度距离匹配可能带来的播放倍率异常，以及过度步幅适配造成的姿态拉伸。Unreal Engine

这说明商业级动画品质并不是简单追求所有数学误差全部归零，而是需要平衡原生动画品质、真实运动以及玩家操作响应。

### 第九部分：动画素材建设路线

### 二十一、不必等1800段动画全部准备好才开发

我们之前讨论过大规模动画包和未来 Motion Matching。

但当前阶段真正缺少的，不是动画文件总数量，而是能够组成连续运动链路的兼容素材。

我建议先建立一个独立的黄金测试动画集：Golden Locomotion Set。

| 素材族              | 第一批建议数量 |
| ---------------- | ------- |
| Idle             | 2       |
| Walk Cycle       | 1       |
| Run Cycle        | 1       |
| Sprint Cycle     | 1       |
| Walk / Run Start | 4       |
| Walk / Run Stop  | 4       |
| Restart          | 2       |
| Moving Turn      | 2       |
| Quick Turn 90°   | 2       |
| Pivot 180°       | 2       |
| Turn In Place    | 4       |
| 合计               | 25      |

这些是候选目标，不是强制资源门槛。

先使用25段左右相互兼容的高质量素材，证明自由移动完整链路可以运行。

随后再增加四向和八向侧移、不同持武器姿态、左右脚变体、跳跃落地以及上下楼梯。

相比直接导入1800段素材，这种方式更容易定位问题。

### 二十二、素材准入检查

每个进入正式测试集的动画需要具有以下信息。

| 检查项目  | 通过条件              |
| ----- | ----------------- |
| 来源及授权 | 明确允许目标引擎使用和对应分发方式 |
| 骨架    | 能够正确映射至测试角色       |
| 根运动   | 坐标轴、比例、旋转及距离可解释   |
| 循环品质  | 循环动作不存在明显接缝       |
| 起停语义  | 合法入口、出口及运动趋势可标注   |
| 足部接触  | 自动分析后经过必要人工复核     |
| 重定向   | 不出现明显抽搐、关节翻转及骨骼异常 |
| 版本    | 可以追踪原始素材及生成过程     |

尤其是 GASP、UE 模型和其他商业动画包，必须分别检查其具体授权条件。

允许用于某个游戏工程，不一定意味着允许将原始动画作为商业插件的示例资源再次分发。

KV 应建立独立的素材准入记录，避免未来整个插件被某一批不合适的资源阻塞。

### 第十部分：技术决议收敛

### 二十三、336条候选决议如何转化为工程？

我不建议把所有研究决议直接交给 Codex，然后要求它一次性实现。

其中很多属于同一个技术原则的不同展开，也有部分与 ACD 研究重复。

现阶段先归纳成十六项产品级基线。

| 基线编号    | 核心技术原则                   |
| ------- | ------------------------ |
| LMX-B01 | KV 作为独立商业动画插件            |
| LMX-B02 | Core 与高级扩展解耦             |
| LMX-B03 | 保留直接 Clip 播放与 ACD 数据驱动播放 |
| LMX-B04 | 素材、使用配置、播放实例相互独立         |
| LMX-B05 | 共用 Runtime 与明确图所有权       |
| LMX-B06 | 游戏逻辑、动画时间及实际运动权威分离       |
| LMX-B07 | Mixer、参数、同步及过渡是通用基础能力    |
| LMX-B08 | Locomotion 是可选的移动表现扩展    |
| LMX-B09 | 不同角色使用不同能力集合             |
| LMX-B10 | 专用起停、转向优先建立真实表现          |
| LMX-B11 | 距离映射与姿态入口匹配逐步增强          |
| LMX-B12 | 高级过渡与空间修正可选启用            |
| LMX-B13 | 所有高级能力具有明确回退             |
| LMX-B14 | 编辑器与 Runtime 解析语义一致      |
| LMX-B15 | 实际操作录制、回放及品质验收           |
| LMX-B16 | 渐进式实现，不强制重写现有工程          |

这些基线是本轮综合研究提出的新索引。

目前尚未逐条重新核对全部历史 R001—R336 原始决议，也没有完成与全部 ACD 决议的精确交叉索引。因此不能声称已经完成逐项冻结、废弃或替换判定。

这一步应该留给正式的 Decision Consolidation 施工前审计。

### 第十一部分：正式开发路线

### 二十四、不要按照研究章节顺序直接开发

研究顺序与工程施工顺序并不完全相同。

例如 Inertialization 在 LMX-09 才研究，但某些姿态历史接口可以提前预留；Foot Lock 在 LMX-10 才研究，但接触语义必须在素材基础阶段建立。

我建议最终组织成七个里程碑。

M0

Foundation Audit

确认云端真实工程状态

核查 ACD、播放实例、时钟、图所有权、现有测试与资产迁移。

M1

General Animation Core

通用动画插件基础

ACD Foundation、Playback、Mixer、Parameter、Transition、Marker。

M2

Advanced Locomotion V1

第一个完整高级移动 Demo

Start、Cycle、Stop、Restart、Turn、Pivot、独立步态与真实运动。

M3

Adaptive Animation Timing

动画节奏与实际运动协调

Root Motion Analysis、Distance Matching、倍率限制、入口及出口。

M4

Pose Continuity

更自然的动作衔接

Pose Matching、Pose History、Inertialization、多次中断。

M5

Spatial Adaptation

真实空间中的自然运动

Stride、Orientation、Foot Lock、IK、Pelvis 与地形。

M6

Motion Matching

自动化高级动画选择

轨迹预测、Pose Database、搜索、成本及资源优化。

编辑器与测试工具不是最后才做。

每个里程碑都应该同时交付对应的制作入口、自动测试、实际动画回放和使用说明。

### 二十五、我最建议优先达到 M2

M2 完成时，哪怕还没有 Distance Matching、Inertialization 和完整 Foot Lock，我们也应该拥有一套真正能够操作的高级移动动画。

至少能够展示：

* 自然起步并进入跑步。

* 奔跑中进行连续转向。

* 大角度反向时选择专用 Pivot。

* 松开移动输入后进行制动收步。

* 尚未停止时再次输入，进行合理恢复。

* 攻击结束后自然返回移动。

这是当前最重要的可见成果。

如果继续进行几十轮原地动画实验，却没有完成上述完整链路，那么开发方向就需要重新调整。

### 第十二部分：与 Motion Matching 的关系

### 二十六、完成这些技术之后，还需要 MM 吗？

需要根据目标判断。

传统高级 Locomotion 的优势在于具有明确的动作语义、制作规则和可控性；MM 的优势在于能够从更大的运动数据库中自动选择复杂的连续运动。

未来 KV 可以允许不同角色采用不同动画选择策略。

| 角色类型            | 推荐路线               |
| --------------- | ------------------ |
| 素材丰富的玩家角色       | 可选 Motion Matching |
| 招式明确的 ARPG Boss | 规则驱动与局部姿态匹配        |
| 普通小怪            | 基础 Mixer 与少量专用过渡   |
| 大型或特殊骨架生物       | 定制 Locomotion 策略   |
| 动画素材稀少的独立游戏     | 半程序化移动与空间适配        |

不应该为了使用 Motion Matching，就强制把所有角色动画制作方式统一为数据库检索。

### 第十三部分：商业级品质验收

### 二十七、不能只以测试通过数量作为完成标准

我建议建立四个相互独立的验收维度。

| 维度                  | 验收内容              |
| ------------------- | ----------------- |
| Runtime Correctness | 时间、实例、事件、资源和数学正确性 |
| Animation Quality   | 姿态连续、脚步稳定、自然起停    |
| Authoring Usability | 策划能够独立制作和诊断       |
| Product Readiness   | 安装、文档、兼容、性能、资源授权  |

它们必须分别验收。

例如所有数学单元测试通过，但实际 Pivot 仍然非常僵硬，那么 Animation Quality 就不能通过。

### 二十八、建立第一版量化品质指标

下表是建议用于第一批测试的暂定目标，并非行业统一标准。

| 指标          | 初始实验目标             |
| ----------- | ------------------ |
| 实际移动响应      | 不被视觉过渡额外阻塞         |
| 动画选择响应      | 常规条件下下一次有效表现更新开始响应 |
| 可靠平地接触最大漂移  | 目标控制在2cm以内         |
| 足部 IK 求解残差  | 可达目标争取控制在1cm以内     |
| 旧实例误操作      | 0次                 |
| 重复动作完成通知    | 0次                 |
| 无效数值        | 0次 NaN / Infinity  |
| 高频输入后的图节点   | 具有可验证的稳定资源边界       |
| 30/60/120Hz | 逻辑语义一致，姿态误差单独测量    |

足部漂移和 IK 残差需要限定测试骨架、地形、动作、接触区间和参考空间。

而且这些数值必须通过真实素材实验调整，不能直接成为全部角色的全局强制参数。

### 第十四部分：产品交付形态

### 二十九、KV 第一版应该包含什么？

```text
KineVance Package
├── Runtime
│   ├── Core
│   ├── Locomotion
│   └── Optional Extensions
├── Editor
│   ├── Asset Tools
│   ├── Animation Preview
│   └── Runtime Debugging
├── Tests
│   ├── EditMode
│   └── PlayMode
├── Samples~
│   ├── Basic Playback
│   ├── Mixer & Transition
│   ├── Advanced Locomotion
│   └── Action Integration
├── Documentation~
├── package.json
├── CHANGELOG.md
└── Third Party Notices
```

这是最终产品目录的候选方向，不要求当前 ARPG 工程立即迁移为这一目录结构。

还应该提供一个完全不依赖 ADS、KCC 和项目其他业务代码的独立示例。

否则我们无法证明 KV 真的是一个独立商业动画插件。

### 三十、技术研究与独立开发的来源管理

你此前担心研究其他商业动画系统是否会造成抄袭。

在最终产品阶段，这个问题应该转化为明确的工程治理要求。

我建议每项高级功能建立技术来源记录，包含：

| 字段             | 内容             |
| -------------- | -------------- |
| Problem        | 需要解决的实际问题      |
| References     | 公开论文、官方文档、公开演示 |
| Principle      | 学习到的通用技术原理     |
| KV Design      | 自己选择的架构和算法     |
| Implementation | 自己编写的实现        |
| Experiments    | 自己设计的对照实验      |
| License        | 使用的外部代码及资源许可   |

研究通用算法、公开技术原理和实际游戏表现，与复制其他商业插件的受保护代码、专有资源和具体表达不是同一件事。

不过仅凭当前研究过程，不能保证未来产品一定不存在知识产权问题。尤其是已经接触过的商业插件源码，应当避免复制其实现，并在正式发布前核查实际代码、第三方依赖及分发许可。

KV 的独立价值最终应该体现在自己的数据契约、运行时架构、算法实现、制作工作流和实验结果上，而不是简单模仿某一个现有插件。

### 第十五部分：策划向能力总结

### DCS-LMX11 · 商业级动画制作工作流

| 编号   | 最终策划能力                  | 实际解决的问题          |
| ---- | ----------------------- | ---------------- |
| DC01 | 批量建立及管理 ACD             | 动画资源缺少统一组织       |
| DC02 | 自动分析运动与接触数据             | 每段动画需要手工计算       |
| DC03 | 配置角色 Locomotion Profile | 每个角色都要修改控制器代码    |
| DC04 | 制作一维及二维 Mixer           | 速度和方向过渡难以配置      |
| DC05 | 配置专用起停和转向               | 普通循环动画表现生硬       |
| DC06 | 编辑合法入口及出口               | 动画始终从第一帧播放       |
| DC07 | 配置高级时间与姿态适配             | 运动和动画不一致         |
| DC08 | 可选启用 Foot Lock 和 IK     | 滑步、穿地和悬空         |
| DC09 | 配置角色差异化能力               | 所有角色运动风格相同       |
| DC10 | 制作可重复输入序列               | 操作异常难以复现         |
| DC11 | 实时比较不同过渡方案              | 不知道技术是否有效        |
| DC12 | 回溯实际动画运行状态              | 无法定位硬切及错误选择      |
| DC13 | 使用独立插件接入游戏              | KV 与 ARPG 业务过度耦合 |
| DC14 | 验证角色动画制作结果              | 只能依赖程序员主观判断      |

### 最终策划验收任务

假设给动作策划一批合法的人形动画素材和一个已经绑定骨骼的角色。

他应该能够在不修改 KV 核心 C# 代码的情况下，完成两套不同风格的角色移动配置，并分别实现起步、走跑、转向、Pivot、急停重启、锁敌及战斗恢复。

出现问题时，可以通过素材预览和 Runtime Debugger 找到原因。

这才是我们应该追求的商业级制作能力。

### 第十六部分：整个 LMX 专项的最终验收清单

LMX · 产品级验收矩阵

正式验收状态尚未核定，默认全部待复核。

### 0/21

CORE-01 · 插件独立性

不依赖ADS及ARPG业务代码即可运行。

CORE-02 · 素材兼容

Clip与ACD入口共用播放Runtime。

CORE-03 · 播放生命周期

重复播放、取消、替换和回调重入正确。

MIX-01 · 混合能力

一维及二维Mixer参数连续变化。

GAIT-01 · 步态同步

循环相位与足部语义兼容。

LOCO-01 · 自然起步

Idle→Start→Run连续表现。

LOCO-02 · 自然停止

Run→Stop→Idle具有制动收势。

LOCO-03 · 急停重启

中断Stop后自然恢复移动。

LOCO-04 · 高级转向

Moving Turn、Quick Turn及Pivot。

LOCO-05 · 原地转身

视觉与实体旋转权威明确。

LOCO-06 · 锁敌移动

保持目标朝向并自由侧移。

LOCO-07 · 乱按压力

高频输入不造成无效重启及摆头。

DM-01 · 距离匹配

真实加速、制动及动画时间协调。

PM-01 · 姿态匹配

自动选择合法且兼容的动画入口。

IN-01 · 惯性过渡

中断时保持受控姿态及速度连续。

IK-01 · 空间修正

足部约束、步幅及腿部可达性。

IK-02 · 地形适配

斜坡、楼梯及动态平台。

EDIT-01 · 可视化制作

策划独立完成移动配置。

DEBUG-01 · 问题回溯

录制输入并定位动画选择及接触问题。

DEMO-01 · 真实演示

完成完整连续移动操作视频。

PRODUCT-01 · 工程交付

文档、版本兼容、资源授权及设备测试。

复制全部验收任务

### 第十七部分：本轮新增技术决议

### LMX-R337—R346 · 产品架构与资产

| 编号   | 候选决议                       |
| ---- | -------------------------- |
| R337 | KV 支持普通开发者、策划及高级扩展开发者      |
| R338 | KV Core 与高级动画扩展维持单向依赖      |
| R339 | ARPG 集成层不进入通用动画核心          |
| R340 | 资产数量根据独立复用价值决定             |
| R341 | ACD 继续作为正式通用动画素材定义         |
| R342 | 高密度分析数据允许独立存储              |
| R343 | 自动生成数据与手工修正分离              |
| R344 | 素材重新导入不得无条件覆盖策划配置          |
| R345 | LocomotionProfile 提供可选能力集合 |
| R346 | 高级能力缺失时允许合法降级              |

### LMX-R347—R356 · 编辑器与开发路线

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R347 | 编辑器优先按制作工作流组织             |
| R348 | 素材、移动、过渡及调试形成主要工作台        |
| R349 | 预览尽可能复用正式 Runtime 解析语义    |
| R350 | 支持可重复输入序列                 |
| R351 | Runtime Debugger 支持动画状态回溯 |
| R352 | 调试数据能够解释候选选择及失败原因         |
| R353 | 提供不同复杂度的播放 API            |
| R354 | 先建立小规模黄金测试动画集             |
| R355 | 素材准入需要骨架、运动及授权验证          |
| R356 | 优先完成真实可操控的高级移动链路          |

### LMX-R357—R366 · 质量与商业交付

| 编号   | 候选决议                     |
| ---- | ------------------------ |
| R357 | 研究进度与工程实施状态独立管理          |
| R358 | 正式施工前核对并归并历史决议           |
| R359 | 按完整能力里程碑逐步交付             |
| R360 | 编辑器与自动测试随 Runtime 同步建设   |
| R361 | Motion Matching 复用通用播放基础 |
| R362 | 允许不同角色采用不同动画选择策略         |
| R363 | 运行正确性与实际动画品质分别验收         |
| R364 | 建立独立于 ARPG 的插件示例工程       |
| R365 | 保留外部研究来源与独立实现记录          |
| R366 | 商业发布前完成兼容、性能及授权验收        |

此前累计

### 336

本轮新增

### 30

累计候选决议

### 366

### 第十八部分：LMX 研究正式收官

KV-LMX 高级移动动画研究

### 12 / 12

### 100%

LMX-00 · 动画架构研究

LMX-01 · 通用 Mixer

LMX-02 · Parameter System

LMX-03 · 时间与步态同步

LMX-04 · Transition Library

LMX-05 · 生命周期与中断

LMX-06 · Start、Stop、Restart

LMX-07 · Turn、QuickTurn、Pivot

LMX-08 · Distance Matching

LMX-09 · Pose Matching、Inertialization

LMX-10 · Stride Warping、Foot Lock

LMX-11 · 综合架构、工具与商业交付

KV-ELS · 可见性与求值优化

继续悬置，保留全部历史实验成果。

### 三十一、下一阶段应该研究什么？

我建议先不立即开启新的大型算法研究主线，而是进入一次施工前技术决议收敛。

### KV-DEV · KineVance 正式开发专项

| 章节        | 研究及施工准备内容                |
| --------- | ------------------------ |
| KV-DEV-00 | 云端源码、资产及测试状态完整审计         |
| KV-DEV-01 | ACD 与 LMX 技术决议合并         |
| KV-DEV-02 | 产品级核心架构及 API 确定          |
| KV-DEV-03 | Golden Locomotion 素材准入   |
| KV-DEV-04 | 高级 Locomotion V1 施工规范    |
| KV-DEV-05 | Codex 工作包及回归验收协议         |
| KV-DEV-06 | Locomotion Showcase 实际交付 |

其中 DEV-00、DEV-01 最为重要。

因为现在云端工程也在持续开发。如果不先重新检查真实代码状态，就直接将研究文档全部转化为施工任务，很可能重复建设，甚至破坏已经通过验证的功能。

\*\*本轮研究边界：\*\*实际读取了指定历史提交中的 ACD 源码、Inspector、CharacterGaitSamples 和 Evaluation 报告，并核查了 Animancer、Unity、Epic 及公开 Locomotion 研究资料。未修改仓库、未执行新的 Unity 测试，也未逐条审计全部历史候选决议。V2.0 架构、七类资产、25段黄金测试素材、量化指标及七个开发里程碑均为本轮提出的候选方案，尚未正式冻结。

### 最终结论

经过 ACD 和 LMX 的系统研究，我们已经拥有一条相对完整的高级动画系统建设路线。

但接下来最重要的成果，不是再积累几百条理论决议。

而是尽快让一个真实角色，在玩家连续操作下，自然完成：

Idle → Turn Start → Run → Moving Turn → Pivot → Run → Stop → Restart → Attack → Run。

当这条链路真正流畅、响应及时、脚步稳定，并且能够由策划独立配置时，KV 才真正从一个动画播放框架，成长为具有商业价值的高级动画系统。
