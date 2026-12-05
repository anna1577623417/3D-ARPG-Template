---
uid: "KV-QA-008"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 3771
source_line_end: 4228
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-008 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：3771–4228。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：
	Animancer又是如何看待跳跃状态之间的衔接呢  
起跳和落地都离散的，但是向上和向下滞空又是循连续的

	A：
	思考了 4m 42s

### Animancer Pro 8.0 专题 02：跳跃动画的离散与连续衔接

你的判断非常准确：跳跃不是一串全部连续的动作，也不是一串全部离散的状态，而是一个典型的混合式动画系统。

* 起跳（Takeoff）：具有明确开始时刻的一次性动作。

* 上升（Ascending）：受垂直速度驱动的连续姿态变化。

* 最高点（Apex）：上升与下降之间的连续过渡区域。

* 下降（Descending）：根据下落速度持续改变姿态。

* 落地（Landing）：由实际地面接触触发的一次性动作。

* 恢复（Recovery）：从落地衔接回 Idle、Walk 或 Run。

![デザイナーの仕事 ゲームCGデザイン | デザイン系 | 職種紹介｜Nintendo - uknmr](https://images.openai.com/static-rsc-4/iJjd1M_mEElZZNGQ2ayeLjMq-0unQTSiy5I4ui3DufvYonCMG1BESQttZfvcRKciXXnCjNKEE0Id2CBEZvSdFbgOEK4oHoSlwQgd_c4NZlkon_cBSBaI3OPyNK7nxJFjR3-DH4TwvSf3ozxbZhxGkb1NXG1KG5DFEJVCHO2_0b7uXwZ_TlfeKb7GhY50PsQJ?purpose=fullsize)

![Jumping | Jump animation, Animation tutorial, Animation](https://images.openai.com/static-rsc-4/26YyxxS-wpz5tGwIZLl7_GcmcedmuvCElQFWW9haZQsdOqvHC6S1DZFa7pjztG-4z2PWtiQiE7AqET0BKzjYqn3TkYwP8zVDm5k3haznwhOnAk9aJTYMqeenizBZ9MvD9lm_0ORkf2tVlaTZc6iGBh4WsADelmN386NCo_MsCASOCaceqckc1GG-qzy3YoA5?purpose=fullsize)

跳跃关键姿态参考。上升和下降可以连续插值，但蹬地、撞击地面等动作通常具有明确的事件边界。

### 一、Animancer 8.0 实际采用了什么方案？

我重新读取了你上传的 Pro 8.0.0 Package，找到了专门处理这个问题的源码：

`Samples~/08 Animator Controllers/02 3D Game Kit/States/`

核心是两个文件：

* `AirborneState.cs`：跳跃与空中下落。

* `LandingState.cs`：着陆判定、软着陆和硬着陆。

它的实现思路很有代表性：

空中使用一个由垂直速度驱动的 LinearMixer，落地则切换到独立 LandingState。 Airborne +1

Animancer 3D Game Kit 示例状态结构

Idle / Locomotion

AirborneState — 连续空中混合

LinearMixer 参数：VerticalSpeed

上升姿态最高点姿态下降姿态

LandingState — 离散落地选择

SoftLanding

2D Mixer

HardLanding

独立 Clip

Idle / Locomotion

但有一个特别重要的源码细节：

这个示例没有将 JumpStart 单独实现成一次性状态。

它在玩家按下跳跃键时，直接进入 `AirborneState`、设置向上的初速度，随后通过 Mixer 选取空中姿态。

因此，它并不是完整的 `JumpStart → AirLoop → Land` 动作架构，而是一种更简洁、更偏重操作响应的实现。

这并非错误。它牺牲了一部分专门的起跳动画控制，换来较少的状态切换和更直接的跳跃响应。

### 二、为什么空中动画特别适合用垂直速度驱动？

因为跳跃姿态和垂直运动速度具有很强的联系。

假设角色起跳瞬间的速度为 ，重力加速度为 ，忽略空气阻力：

v_y(t)=v_0-gt

当：

* ：角色上升。

* ：角色到达最高点。

* ：角色下降。

空中动画参数如何随跳跃变化

理想抛体运动的垂直速度随时间变化。真实游戏可存在可变重力、提前松开跳跃、碰撞和二段跳，因此曲线未必始终是直线。

关键在于：即使你改变重力、起跳速度或者角色在空中的停留时间，也不用强迫某一段固定长度的动画精确对应整个跳跃过程。

这也是 Animancer 官方示例采用 `VerticalSpeed` 驱动 Mixer 的理由。

### 2.1 空中 Mixer 如何工作？

假设准备三种空中姿态样本：

| 样本      | 阈值（仅示例） | 表现         |
| ------- | ------- | ---------- |
| Ascend  | +6 m/s  | 向上跃起、身体伸展  |
| Apex    | 0 m/s   | 最高点、姿态相对收敛 |
| Descend | −8 m/s  | 下坠、准备迎接冲击  |

Animancer 的 `LinearMixerState` 会根据当前参数计算相邻样本的混合权重。

例如当前垂直速度为 +3 m/s：

w_{\\text{Ascend}}=\\frac{3-0}{6-0}=0.5w_{\\text{Apex}}=0.5

这时角色的姿态为上升与最高点姿态各贡献 50%。

交互实验：垂直速度驱动空中姿态

### +3.0 m/s

Ascend

50%

Apex

50%

Descend

0%

角色正在上升，逐渐向最高点姿态融合。

这是为解释 LinearMixer 而设计的三个姿态样本。Animancer 示例中的实际动画数量、阈值和资源配置应以 Inspector 为准。

这与我们上一专题研究的 Walk/Run BlendSpace 使用的是同一种基础思想：

将一个连续的运动参数，映射成多个动画样本的混合权重。

但空中动画与地面步态有一个明显区别：空中没有持续交替的左右脚支撑循环，因此不一定需要 Walk/Run 那样严格的脚步相位同步。

### 2.2 一个容易忽略的限制

LinearMixer 连续改变的是权重，不代表它自动控制了每个子动画的播放时间。

如果 Ascend、Apex、Descend 都是长时间运行的动画片段，各自可能在时间轴上不断推进，产生与速度混合不匹配的姿态变化。

我们自己的插件应该明确支持三种表达方式：

* Pose Sample：固定或保持某个代表性空中姿态，只根据速度改变混合权重。

* Airborne Loop：有意识设计的空中循环动画，可以持续运行。

* Time / Phase Controlled Clip：根据跳跃进度、速度或其他参数控制片段采样位置。

我最建议先使用 Pose Sample 或具有明确持续语义的空中动画，避免空中停留时间较长时，角色意外播放完下降动作又循环回起始姿态。

### 三、实际源码：Animancer 怎样进入 Airborne，又怎样退出？

### 3.1 进入空中

`AirborneState.TryJump()` 的基本行为是：

```text
收到跳跃输入
      ↓
检查 Grounded
      ↓
尝试切换到 AirborneState
      ↓
设置向上初速度
      ↓
触发起跳音效
```

而 `OnEnable()` 则负责播放空中 Mixer。

之后每次更新，核心操作是：

```csharp
// 关键操作的摘录性说明
_Animations.State.Parameter =
    Character.Parameters.VerticalSpeed;
```

所以它不需要等到上升动画播放结束，才开始播放下降动画。

随着垂直速度由正变负，Mixer 自然地从上升姿态经过最高点姿态转向下降姿态。

还有一个设计值得借鉴：

从平台边缘直接走下去，也能进入同一个 AirborneState。

`TryJump()` 对主动起跳进行 Grounded 检查，但 `AirborneState` 本身并不要求必须从地面才能进入。

因此不必额外制作一个与空中下落逻辑完全重复的 `WalkOffLedgeState`。

### 3.2 提前松开跳跃键会怎样？

源码中还存在 `CancelJump()`。

当玩家提前松开跳跃键，上升阶段会被施加额外向下加速度。

结果就是：

* 长按跳跃，跳得更高。

* 轻点跳跃，提前减速，更快开始下降。

* 空中 Mixer 根据新的垂直速度自然调整姿态。

这一设计的好处是跳跃控制手感与视觉姿态之间没有固定的时长绑定。

但如果你希望游戏具有非常明确的“蹬地、腾空、舒展、收腿”表演节奏，单靠速度 Mixer 还不够，需要一个独立的起跳动作。

### 3.3 落地如何处理？

这次源码中最值得注意的是：

`LandingState` 不是只根据“落地了没有”播放同一段动作，而是同时考虑垂直和水平运动速度。

它有两条路线：

Soft Landing

使用二维 Mixer，将水平速度和落地冲击速度映射到不同着陆姿态。

Hard Landing

当水平速度与向下冲击速度均达到设定阈值时，播放单独的翻滚着陆动画。

在源码里，硬着陆使用的是两个条件同时成立：

v_y\\leq -10\\ \\mathrm{m/s}v_{\\text{forward}}\\geq5\\ \\mathrm{m/s}

这是该示例的默认序列化字段值，不是所有动作游戏都应该采用的通用标准。

所以它并非“跌落越高就一定翻滚”，而是组合了下落冲击与水平运动。

更有意思的是：

进入软着陆时，垂直速度参数被保留下来，水平速度参数则允许继续更新。

这样角色着地瞬间可以根据冲击程度选择动作，同时仍可以根据玩家移动输入调整着陆后的运动姿态。

此外，官方示例把 Landing 的结束事件设置在约 75% 的归一化时间，让角色在动画尚未完全结束前就开始 CrossFade 回 Idle/Locomotion，而不是僵硬地等待整段落地动画播完。Landing

这解决了两个不同问题：

* 落地冲击有明确的一次性动作表现。

* 落地恢复不必阻塞角色重新开始行走或奔跑。

### 四、我们自己的插件应该采用更完整的 Hybrid Jump 设计

Animancer 的例子已经提供了非常好的基础，但对于你希望开发的商业级 ARPG 动画插件，我建议进一步支持离散动作片段 + 连续姿态混合 + 物理事件驱动的组合。

推荐的 Hybrid Jump Animation Graph

Grounded Locomotion

Idle / Walk / Run

JumpStart / Takeoff

可选一次性起跳动作

Airborne Pose Mixer

持续使用垂直速度驱动

Ascend

Apex

Descend

Ground Contact

KCC 确认接地，携带着地前速度

Soft Landing

可继续移动

Hard Landing

可能需要制动或翻滚

Idle / Walk / Run

这里的 `JumpStart` 需要特别讨论。

### 4.1 起跳动作是否必须播完才能让角色离地？

不应该强制如此。

有两种不同的游戏设计：

| 策略     | 做法                              | 适合场景          |
| ------ | ------------------------------- | ------------- |
| 即时起跳   | 接受跳跃输入后立即施加垂直速度，同时播放起跳动画        | 操作响应要求高的 ARPG |
| 动画驱动起跳 | 先播放屈膝准备，在 Takeoff Marker 施加起跳速度 | 强调重量感、预备动作的游戏 |

如果是你的第三人称战斗框架，我建议默认采用即时起跳，但允许动作作者配置后一种策略。

这样既能支持操作灵敏的角色，也能支持动作更加厚重的角色。

### 4.2 空中姿态与 JumpStart 怎样衔接？

建议让 Airborne Mixer 尽早准备好，根据当前垂直速度持续更新目标姿态。

JumpStart 可以通过 CrossFade 逐步让出控制，而不是在某个固定时间点突然替换。

例如：

```text
t = 0.00    接受跳跃，施加速度
t = 0.00    JumpStart 权重 1.0
t = 0.08    JumpStart 权重 0.7，Airborne 0.3
t = 0.16    JumpStart 权重 0.0，Airborne 1.0
```

这些时间只是设计示例，不应写死为所有角色的规则。

尤其要允许 JumpStart 被特殊情况打断，例如：

* 跳起来立即撞到低矮天花板。

* 起跳后遭受击飞。

* 从平台边缘下落，没有主动 JumpStart。

* 执行二段跳，重新触发一次空中动作。

### 4.3 落地可以提前预测，但接地事实必须由 KCC 确认

这方面我们还可以比基础示例做得更好。

当角色处于下降阶段，可以向下探测地面，并预测剩余触地时间。

如果假定地面水平、加速度恒定，距离地面还有 ，当前垂直速度为 ，那么：

h=-v_yT+\\frac12gT^2

求得正的预测时间：

\\boxed{T_{\\text{impact}}=
\\frac{v_y+\\sqrt{v_y^2+2gh}}{g}}

注意这个公式使用向上为正、 表示重力大小。对于斜坡、移动平台和非恒定重力，必须使用更合适的预测方法。

它可以帮助动画系统提前进入准备落地的姿态，例如收腿、伸脚或调整身体前倾。

但预测着地不等于已经着地。

如果下方平台移动了，或者角色在空中被击飞，落地动画不应该仅因为预测计时结束就自动触发。

实际接触仍要以 KCC 的碰撞结果为准。

### 五、建议新增的技术模块

这些能力不需要全部内置进 `AnimationPlayer`，可以作为可选的跳跃呈现模块。

```text

Character Movement / KCC
│
├── Grounding
├── Vertical Velocity
├── Jump Impulse
├── Gravity
├── Collision
└── Landing Detection
          │
          ▼
Airborne Animation Presenter
│
├── Takeoff Presenter
│   └── One-Shot Clip
│
├── Airborne Mixer
│   ├── Ascend Pose
│   ├── Apex Pose
│   └── Descend Pose
│
├── Landing Selector
│   ├── Soft Landing
│   ├── Hard Landing
│   └── Landing Recovery
│
└── Optional Extensions
    ├── Landing Prediction
    ├── Foot Contact / IK
    ├── Mid-Air Action Layer
    └── Pose Inertialization
```

例如为插件设计这样的接口，而不是直接依赖某一套 KCC：

```csharp

public readonly struct AirborneMotionSample
{
    public readonly float VerticalSpeed;
    public readonly Vector3 PlanarVelocity;
    public readonly bool IsGrounded;
    public readonly float DistanceToGround;
}

public interface IAirborneAnimationPresenter
{
    void OnTakeoff();

    void UpdateAirborne(
        in AirborneMotionSample sample);

    void OnLanded(
        float impactVerticalSpeed,
        Vector3 impactPlanarVelocity);
}
```

这里 `OnLanded` 的冲击速度必须是接地瞬间减速或重置前的速度，否则拿到的可能只是接地后被修正的零速度。

动画插件根据这些运动数据选择动画，但不应该自己改变跳跃高度、角色重力或者碰撞结果。

### 六、值得重点讨论的三个架构决策

| 命题                 | 我的建议                                                 |
| ------------------ | ---------------------------------------------------- |
| 起跳需要独立动作吗？         | 可选。即时起跳为默认，专门 Takeoff 适用于重动作表现                       |
| 上升与下降需要独立 FSM 状态吗？ | 通常不需要。一个 Airborne 状态内采用速度驱动的连续 Mixer                 |
| 落地如何接回地面移动？        | 依据冲击和速度选择 Landing，允许提前进入 Idle/Locomotion 的 CrossFade |

还要防止垂直速度在零附近轻微波动造成控制状态抖动。姿态可以在 Apex 附近连续融合，但 Gameplay 不应仅根据 的符号每帧反复切换状态。 需要区分状态事件与连续参数。

### 七、下一步需要验证的四个场景

* Jump 01：普通跳跃。Idle → Takeoff → Ascend → Apex → Descend → Landing → Idle，观察连续性和跳跃响应延迟。

* Jump 02：跑步跳跃。Run → Takeoff → Airborne → Landing → Run，检查水平速度、脚步落地姿态与 Root Motion。

* Jump 03：提前松开跳跃。不同按键持续时间下，空中姿态是否仍然匹配真实运动。

* Jump 04：平台边缘跌落。没有起跳指令，直接进入下降姿态，最后正常触发落地。

本专题的结论： Animancer 8.0 示例已经证明，跳跃空中阶段适合使用连续参数混合，而落地适合使用明确的状态事件和动作选择。但它没有自动提供完整的起跳预备、着地预测或脚步接触修正。

我们自己的商业插件值得采用 One-Shot Takeoff + Velocity-Driven Airborne Mixer + Event-Driven Landing，同时保持这些能力可选，而不是让每个项目都必须搭建复杂的跳跃状态图。

这一篇作为独立的跳跃专题补充。后续仍按照原计划继续第五轮 `Mixer + Synchronization` 源码剖析，把这里的空中速度混合与此前的地面步态相位同步放到同一套可扩展框架中研究。


