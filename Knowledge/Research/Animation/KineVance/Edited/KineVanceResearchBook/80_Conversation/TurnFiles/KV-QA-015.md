---
uid: "KV-QA-015"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 7292
source_line_end: 7968
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-015 · 采用这个机制，不过到时这个机制放在MP还是AD上， 进一步精讲这个机制的可行性和优点 以及如何了理解 此外还有另一个问题，动画系统（我们的插件，下一个回答命名我们的插件，如何简历一套可以向外部提供api的机制，例如之前提到的AD关于duration，基础playbackspeed， clip range）

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：7292–7968。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：采用这个机制，不过到时这个机制放在MP还是AD上，  
进一步精讲这个机制的可行性和优点  
以及如何了理解  
此外还有另一个问题，动画系统（我们的插件，下一个回答命名我们的插件，如何简历一套可以向外部提供api的机制，例如之前提到的AD关于duration，基础playbackspeed， clip range）

然后给我们的改造插件取一个响亮的名字，并继续主线内容的挖掘

思考了 21m 15s

### KineVance · 动势动画系统

独立 Unity 动画插件命名、外部 API 设计，以及第八轮 MotionProfile / Root Motion / KCC 源码研究

我建议把我们准备独立开发的动画插件命名为：

### KineVance

动势 · Animation Framework

Control the Time. Shape the Motion.

Kinetic（运动） + Advance（进阶）

Unity Playables · Animation Layers · Pose Transitions · Timeline · Diagnostics

选择这个名字有三个原因。

首先，它不像 `ARPG Animation System` 那样限制用途。未来不仅能服务战斗动作，还能服务第三人称移动、NPC、交互动画和其他游戏。

其次，它强调的是运动控制能力，而不只是播放 AnimationClip。这符合我们现在研究的时间重映射、骨骼分层、惯性过渡和脚步相位。

第三，它方便统一工程命名，例如 `KineVance.Runtime`、`KineVance.Editor`、`KineVance.AnimationLab`。

这是一个暂定产品名称，不代表已经完成商标、域名或 Unity Asset Store 品牌冲突审查；公开售卖前仍需正式检索。

### 一、积分归一化机制究竟放在 MP 还是 AD？

我的决定：算法属于 KineVance 的 Timing 模块；配置默认内嵌在 ActionData 的 AnimationBinding 中；MotionProfile 可以引用同一个 ActionClock，但不拥有这套动画采样规则。

这里要区分三种所有权。

| 内容                       | 应该由谁负责                     | 原因        |
| ------------------------ | -------------------------- | --------- |
| 积分计算、累计面积、采样位置           | KineVance.Timing           | 独立于任何战斗框架 |
| 动画速率曲线、ClipRange、匹配策略    | AnimationBinding           | 属于动画的表现配置 |
| ActionDuration、攻速倍率、动作取消 | ActionData / ActionRuntime | 属于战斗逻辑    |
| X/Y/Z 位移曲线、位移距离          | MotionProfile              | 属于实际运动控制  |
| 最终碰撞后的角色位置               | KCC                        | 属于运动求解结果  |

你过去把动画速率曲线做在 MP 编辑器里，是可以理解的：动作位移和动画姿态常常需要同步调整。

但编辑界面放在一起，不等于数据职责必须绑定在一起。

我建议保留原来的联动编辑体验，甚至进一步升级为一个统一 Action Timeline，让位移、动画速度、命中和取消窗口在同一时间轴上显示，但底层配置各自独立。

KineVance 与 ARPG 的数据关系

ActionDataSO

Duration · Action Tags · Cancel Windows · Combat Rules

AnimationBinding

Clip / Range / RateCurve / TimingMode

MotionProfile

X / Y / Z / Rotation / Distance

统一 ActionClock

当前动作进度 u = 0…1

KineVance

F(u) → Clip Pose

Motion Runtime

D(u) → KCC

这套架构的收益，是未来可以独立复用 KineVance：

* 在你的 ARPG 里，ActionClock 来自 ActionRuntime。

* 在一个 NPC 动画系统里，时间可以来自普通状态播放器。

* 在编辑器预览里，时间由 Timeline 滑块控制。

* 在过场演出里，时间可以来自外部 Timeline 或手动时钟。

动画插件不需要知道 `ActionDataSO` 是什么，也不需要直接引用你自己的 MotionProfile 类型。

### 二、怎样真正理解“速率积分”？

可以把 AnimationClip 想成一条长度固定的跑道。

速率曲线告诉我们每个时刻跑得多快；积分告诉我们已经沿跑道跑了多远。

例如一段动作持续 0.8 秒，而选择的动画片段长 1.2 秒。

匀速时需要：

r_{\\text{base}}=\\frac{1.2}{0.8}=1.5

也就是每经过 1 秒现实时间，动画采样时间推进 1.5 秒。

但你希望动画先慢后快，就要引入一条相对速率函数 。

我们之前已经决定采用：

F(u)=\\frac{\\int_0^u m(s)\\,ds}{\\int_0^1m(s)\\,ds}

这里真正关键的是分母。

它不是在修改先慢后快的节奏，而是在计算：原曲线一共能让我们走多少路，再把整段路程按比例拉伸到恰好 100%。

为了让它可视化，下面给出一条最简单的连续加速曲线：

m(u)=0.8+0.4u

原始速率曲线与累计播放进度

速率 m(u)

累计进度 F(u)

左边是播放速率逐渐提高，右边是动画累计播放进度逐渐加快，最终准确到达片段终点。虚线是匀速参考。

对于这个特例，原始速率积分恰好为 1，因此无须整体校正：

\\int_0^1(0.8+0.4u)\\,du=1

最终：

F(u)=0.8u+0.2u^2

例如动作进行到一半：

F(0.5)=0.45

也就是说：

Action 已经完成 50%，但动画只播放到了选定片段的 45%。

这是符合你设计目标的：前半段慢一些，后半段再追回进度。

等 Action 到达 100%，Clip 也会严格到达选定片段的 100%。

### 这个方案的几个重要优点

* 保留原有节奏。 如果曲线前慢后快，归一化后仍然前慢后快。

* 不需要尾部补偿。 整条曲线一起调整，不容易产生最后一瞬间突然加速的问题。

* 可以随机访问任意时间。 只根据 就能计算 Clip 的采样位置，特别适合编辑器逐帧预览。

* 容易进行合法性检查。 能提前判断曲线积分、速率范围和片段完整度。

* 与动态攻速兼容。 攻速改变 ActionClock 的推进，映射函数仍保持端点一致。

* 容易自动化测试。 可以对 `F(0)=0`、`F(1)=1`、单调性以及采样误差建立直接的测试。

但它仍有两项局限：速率曲线必须满足有效的非负、非零积分条件；如果要求每个阶段的绝对播放速度固定不变，那么全局缩放可能不满足要求，此时应使用受约束修正或者直接判定配置不可行。

### 三、KineVance 应该怎样向外部提供 API？

这是插件能否真正独立于 ARPG 框架的决定性问题。

我建议遵循一个原则：

外部系统提供动作意图、时间、参数和规则；KineVance 负责将这些输入转换为动画播放、混合、姿态过渡与输出结果。

不能让 KineVance 直接读取 `ActionDataSO.Duration`，更不应该让它引用你的 `PlayerController`、战斗 FSM 或技能系统。

### 3.1 公共接口的三层设计

KineVance 对外 API 结构

外部系统

ARPG ActionData / NPC / Timeline / Custom FSM

KineVance.Public API

Play Request

Time Input

Parameter Input

Marker Sink

Playback Handle

Diagnostics

KineVance Runtime

AnimationPlan · TimeMapper · GraphOwner · LayerMixer · Transition

Unity PlayableGraph / Animation Jobs

我建议公开的数据分为三类：

| 类型                   | 内容                                | 生命周期     |
| -------------------- | --------------------------------- | -------- |
| AnimationBinding     | Clip、Range、TimingMode、速率曲线、Mask 等 | 作者编辑、持久化 |
| AnimationPlayRequest | 本次播放使用的参数和外部时间约束                  | 发起播放时    |
| AnimationHandle      | 标识本次实际播放实例，支持停止、查询和过渡             | 运行期间     |

这里我尤其建议让 `AnimationBinding` 可以独立预览，却不要求必须建立独立 SO。

例如在 `ActionData` 内：

```csharp
[Serializable]
public sealed class ActionAnimationBinding
{
    public AnimationClip Clip;

    [Range(0f, 1f)]
    public float ClipStart = 0f;

    [Range(0f, 1f)]
    public float ClipEnd = 1f;

    public PlaybackTimingMode TimingMode;

    public float BasePlaybackSpeed = 1f;

    public RateProfile RateShape;
}
```

这是我们自己的数据模型草案。`RateProfile` 等类型需要另行定义，并非已存在的 KineVance 代码。

### 3.2 Duration 与 BasePlaybackSpeed 不能同时无条件拥有最终决定权

这是 API 设计中必须正面解决的约束问题。

例如：

ClipRange 时长

### 0.84s

ActionDuration

### 0.80s

基础播放倍率

### 1.20×

如果速率曲线已经归一化，那么：

* 想在 0.8 秒内恰好播放 0.84 秒的动画，需要平均 1.05×。

* 如果坚持 1.20×，动画实际上只需要 0.70 秒。

因此不可能同时要求“严格保持 1.20×”和“0.80 秒时恰好播完”，除非允许额外修改时间映射策略。

KineVance 应通过 `TimingMode` 明确解析：

| 模式                | 优先满足                          | 其他参数                     |
| ----------------- | ----------------------------- | ------------------------ |
| FitActionDuration | Duration + ClipRange          | 播放速度自动推导                 |
| FixedBaseSpeed    | BasePlaybackSpeed + ClipRange | 播放终点与 ActionDuration 可不同 |
| ConstrainedFit    | 尝试满足指定速度区间与 Duration          | 不可满足则报错                  |

我不建议默默让一个参数覆盖另一个。编辑器应该展示实际速率、片段预计完成时间与目标 Duration 的差异。

### 3.3 推荐的公开 C# 接口

```csharp

namespace KineVance
{
    public interface IKineVancePlayer
    {
        // 播放请求与运行时播放实例分离。
        AnimationHandle Play(
            in AnimationPlayRequest request);

        // 由 ActionRuntime 提供动作时间。
        void AdvanceAction(
            AnimationHandle handle,
            float previousNormalizedTime,
            float currentNormalizedTime);

        // 供编辑器或调试器随机访问姿态。
        void SeekPose(
            AnimationHandle handle,
            float normalizedTime);

        // 停止、淡出或者强制终止。
        void Stop(
            AnimationHandle handle,
            in AnimationStopRequest request);
    }
}
```

注意这里的 `AdvanceAction()` 和 `SeekPose()` 是两个不同的 API。

`AdvanceAction` 代表真正经过了这一段时间，允许系统调度跨越的动画 Marker。

`SeekPose` 只代表我要查看某个时刻的姿态，不应该因为拖动 Timeline 而触发伤害、播放音效或者产生实际位移。

这是我认为我们应该比简单 AnimationPlayer 更严格的地方。

### 3.4 对应你的 ActionData，调用方式是什么样？

概念上：

```csharp

public void BeginAction(ActionDataSO action)
{
    // Combat 负责动作逻辑，不由动画插件计算。
    float duration = action.Duration;

    // 将内嵌动画配置编译为播放请求。
    AnimationPlayRequest request =
        BuildAnimationRequest(
            action.AnimationBinding,
            duration);

    _animationHandle =
        _animationPlayer.Play(request);
}

public void TickAction(
    float previousProgress,
    float currentProgress)
{
    // 同一动作时间供多个独立系统消费。
    _animationPlayer.AdvanceAction(
        _animationHandle,
        previousProgress,
        currentProgress);

    _motionRuntime.Advance(
        previousProgress,
        currentProgress);

    _actionTimeline.Evaluate(
        previousProgress,
        currentProgress);
}
```

这是一段表达职责的伪集成代码，`BuildAnimationRequest` 等仍需我们实现，真实运行时还要指定各系统的求值顺序。

这里的核心不是这四个方法怎么命名，而是动作进度只有一个明确的来源。

动画系统不再自己猜测 Action 应该什么时候完成。

### 3.5 数据应如何流转？

我建议：

```text
ActionDataSO / AnimationBinding
               │
               ▼
       AnimationPlan Compiler
               │
               ▼
        Immutable Plan
        ├─ ClipSegment
        ├─ Timing Mapping
        ├─ Fade Policy
        └─ Marker Metadata
               │
               ▼
       AnimationPlaybackInstance
        ├─ Playable Handle
        ├─ Current Progress
        ├─ Current Weights
        └─ Event Cursor
```

把静态配置预先编译成只读 `AnimationPlan`，让不同角色共享可复用的数学缓存；每个角色和每次播放，则拥有各自独立的播放实例。

这样既隔离了运行状态，也能避免在热路径中重复积分、验证关键点或构造数据。

另外，`AnimationHandle` 最好包含世代信息，避免旧动作结束后句柄被复用，异步到达的表现事件误操作新播放实例。

### 四、第八轮源码深挖：Root Motion、MotionProfile 与 KCC

这一部分继续既定研究主线，并补充了刚才的外部 API 设计。

### 4.1 Animancer 8.0 如何控制 Root Motion？

这次从上传的 Pro 8.0.0 源码中确认：

`Runtime/Utilities/Redirect Root Motion/RedirectRootMotion.cs`

该工具在 `OnAnimatorMove()` 中读取 `Animator.deltaPosition` 和 `Animator.deltaRotation`，然后交给指定目标。

它的 CharacterController 版本则使用 `CharacterController.Move()` 消费动画位移。

这意味着 Animancer 并没有强制所有动作必须由 Root Motion 驱动。它提供的是一个可选的运动转发方案。

Unity 6 官方也允许通过 Animator 的 Root Motion 设置、`OnAnimatorMove` 和动画导入配置控制根运动的使用方式。Unity Editor +1

对于 KineVance，我建议把运动策略定义为：

| 模式                  | 动画根运动如何处理      | 适用场景      |
| ------------------- | -------------- | --------- |
| Ignore              | 不用于移动角色        | 你的默认 ARPG |
| ObserveOnly         | 记录根运动，用于对照与调试  | 滑步、位移标定   |
| OfferAsMotionSource | 向外部运动系统提供根运动增量 | 特定动画驱动动作  |

最后一种也不意味着由插件直接修改角色 `Transform`。

最终是否执行位移，仍由调用方及 KCC 决定。

### 4.2 三轴 MotionProfile 的正确数学关系

继续采用你原来控制 X/Y/Z 的方案。

定义动作的累计局部位移曲线：

\\mathbf D(u)=
\\begin{bmatrix}
D_x(u)\\\\
D_y(u)\\\\
D_z(u)
\\end{bmatrix}

本次动作时间由 推进到 ，则理论位移增量：

\\boxed{
\\Delta\\mathbf p_{\\text{local}}
=
\\mathbf D(u_1)-\\mathbf D(u_0)
}

再经过朝向变换：

\\Delta\\mathbf p_{\\text{desired}}
=
R(\\psi)\\Delta\\mathbf p_{\\text{local}}

送入 KCC 进行 Sweep、Slide、接地与碰撞求解。

实际结果：

\\Delta\\mathbf p_{\\text{actual}}
=
\\operatorname{KCCSolve}(
\\Delta\\mathbf p_{\\text{desired}})

如果发生碰撞，两者可以不同。

场景：突刺攻击被墙壁挡住

角色动画可以完整挥刀，但实际位移受碰撞限制。后续姿态修正可使用期望与实际位移差来辅助调整。

这个结构最大的收益是：

你可以独立调整攻击移动距离，而不用重新制作动画。

甚至可以让同一个攻击动作拥有短距离、长距离以及特殊追踪版本。

但不同版本是否需要调整脚步，需要由 Stride Warping、Root Offset 或其他姿态处理模块进一步解决。

MotionProfile 解决的是位移的权威与可配置性，不是所有脚部滑动问题。

### 4.3 时间积分与位移曲线能否共用？

可以共用 ActionClock，但不建议强制共用同一个 TimeWarp。

我们现在有：

动画采样相位：

x=F(u)

技能累计位移：

\\mathbf D(u)

这里的 `F(u)` 与 `D(u)` 是两个独立函数。

这是有意设计的。

例如一个蓄力突刺动作：

* 前 30% 动画已经开始明显做准备动作。

* 前 30% 位移几乎为 0。

* 30%–65% 快速突进。

* 后半段继续挥刀与恢复。

* MotionProfile 在 65% 后已经没有进一步前移。

如果强迫位移曲线与动画采样曲线完全一致，反而失去了独立控制突进节奏的能力。

当然，对于某些动画高度绑定脚步推进的技能，我们可以允许 MotionProfile 显式使用 `AnimationSamplePhase`，即以 而不是 作为曲线输入。

但它必须是作者选择的一种模式。

### 4.4 动作取消时，剩余位移怎么办？

这是第八轮必须解决的情况。

假设攻击 MotionProfile 总前进距离是 3 米，当前动作只执行到 60%，玩家通过 Dodge 取消后摇。

此时不能因为旧动画还在 FadeOut，就让旧 MotionProfile 继续执行。

我建议将运动取消策略明确区分为：

| 策略                      | 行为               | 场景         |
| ----------------------- | ---------------- | ---------- |
| StopImmediately         | 停止旧动作新增的位移请求     | 普通攻击后摇取消   |
| PreserveMomentum        | 取消后保留部分运动速度并逐渐衰减 | 冲刺、滑行      |
| CompleteCommittedMotion | 已进入承诺阶段，允许剩余运动继续 | 特定不可中断突进   |
| TransferToNewAction     | 由新动作接管运动状态       | 特殊连段、冲刺接攻击 |

这些是战斗 Motion Policy，不是动画 CrossFade 的附带行为。

KineVance 只负责让旧动画在视觉上自然退出。

### 五、第八轮最重要的源码发现：时间跳转和时间推进不是同一个操作

我查到了一个非常值得吸收到 KineVance API 中的细节。

在你上传的 Animancer 8.0 中：

`Runtime/Core/Nodes/AnimancerState.cs`

| 源码位置                         | 机制                                                   |
| ---------------------------- | ---------------------------------------------------- |
| 585–655                      | Time/TimeD 设置播放时间并通知事件调度器                            |
| 660–702                      | 直接设置 RawTime 或 NormalizedTime 会跳过区间内的事件及 Root Motion |
| 744–797                      | MoveTime() 提供另一种时间推进方式，使相关处理留到下一次动画求值                |
| 1008–1025（AnimancerGraph.cs） | Evaluate() / Evaluate(deltaTime) 触发 Graph 求值和事件回调执行  |

其中 `MoveTime()` 的注释还指出，不应在同一帧对同一状态多次使用这类推进方式，否则受 Playables 底层行为影响，可能出现事件或根运动丢失。

这会直接影响我们采用 后如何控制动画。

### 我建议把运行时分成两种明确模式

模式 A：正常游戏运行

使用上一动作时间 和当前时间 得到新的 Clip 采样位置，并根据进度差更新动画状态。

动画 Marker 依据跨越的时间区间调度，而不能只检查当前 Clip 时间是否等于事件时间。

模式 B：编辑器随机访问

拖动 Timeline 到任意进度，直接采样：

t_{\\text{clip}}=t_{\\text{start}}+S\\,F(u)

只改变姿态，不触发 Gameplay、音效、实际 KCC 位移。

Unity 6 支持手动设置 PlayableGraph 的时间更新模式，并通过 `Evaluate(deltaTime)` 进行求值。docs.unity.cn +2

不过这一点还需要通过 Unity 实验确定具体的底层执行策略：究竟是每帧设置 Clip 时间并固定其自动速度为 0，还是通过目标采样时间差计算内部 Playable 速度。

这两种方案对动画 Marker、Root Motion、Animation Job 和循环同步的影响并不完全相同。

我不会在没有运行测试前宣称其中一种已经全面正确。

### 六、我们最终应该采用哪种求值顺序？

对于你默认的 MotionProfile + KCC 权威模式，我建议采用以下候选顺序。

KineVance + ARPG 单帧更新阶段

01

Input / Action Resolver

输入、FSM、战斗规则决定本帧动作

02

ActionClock

根据攻速、HitStop 计算 u₀ → u₁

03

Action Timeline

求解命中、取消、运动窗口的跨越

04

MotionProfile

计算 X/Y/Z 的期望位移

05

Motion Composer + KCC

综合其他运动来源，求解实际世界位移

06

KineVance Animation

计算 F(u₁)，更新 Clip 时间、权重和姿态

07

IK / Pose Correction

根据最终角色位置、地面和骨骼姿态修正手脚

08

Presentation / Message Bus

转发音效、VFX、UI 等非关键通知

这里有一个架构限制需要提前说明。

当 Root Motion 是运动来源时，动画图可能必须先求出本帧根运动，再让 KCC 消费它。 之后才适合做依赖最终角色位置的 Foot IK。

所以，根运动模式与纯 MotionProfile 模式可能不能完全复用相同的一次性求值顺序。

这就是为什么我们将 Root Motion 设计为明确的可选输入来源，而不是在 Layer Weight 变化时自动切换移动权威。

### 七、本轮新增 ADR 与实验验收

| ADR     | 设计决策                               | 状态              |
| ------- | ---------------------------------- | --------------- |
| ADR-045 | KineVance 对外 API、运行时实例与数据编译        | 提案              |
| ADR-046 | Duration、ClipRange、BaseSpeed 的约束解析 | 提案              |
| ADR-047 | 积分归一化 TimeMapper 与 Runtime/Seek 区分 | 数学明确，待 Unity 验证 |
| ADR-048 | MotionProfile 为 ARPG 默认位移权威        | 建议采用            |
| ADR-049 | ActionClock、Motion、KCC、Graph 更新阶段  | 待实验             |

我认为最先值得真正动手验证的三个实验是：

TIME-01： 同一段 Clip 使用不同 Range、ActionDuration 和先慢后快曲线，检查最终采样误差、事件次数与播放倍率。

MOTION-01： 使用三轴 MotionProfile 执行突刺，同时以 KCC 处理墙壁碰撞，验证角色世界位移、动画根骨和 Foot IK 是否出现冲突。

INTERRUPT-01： 攻击执行到 60% 时取消到闪避，检查旧 MotionProfile 是否按照策略失效、旧动画是否仍能自然淡出，以及是否出现你之前描述的姿态瞬闪。

### 八、完整第八轮技术文档

已将插件命名、架构职责、数学定义、公共接口、实际 Animancer 源码定位、MotionProfile/KCC 流程，以及 ADR-045～049 和测试矩阵整理为独立文件。

KineVance · 第八轮技术评审

外部 API / 时间映射 / Root Motion / MotionProfile / KCC

Markdown · 源码证据、数学约束、架构草案及 12 项测试

下载第八轮完整技术评审

### 本轮最终结论

KineVance 应该是一套有自己的时间求值器、姿态混合器和过渡系统，同时允许外部完全控制动作时间的动画框架。

它不是第二个战斗状态机，也不是第二个角色运动控制器。

你的 `ActionData` 应该继续决定动作规则和 Duration；`MotionProfile` 继续决定技能位移；KineVance 决定这些时间和动作参数最终如何生成连续、自然、可编辑的动画姿态。

而对于我们接下来要做的商业级编辑器，我会把 Animation Time Warp 曲线、MotionProfile 三轴曲线、ClipRange、ActionTimeline 和 Pose Diagnostics 作为可以在同一视图中对齐、却拥有不同数据职责的五条核心轨道。

第八轮已经完成源码静态审查和架构论证，尚未完成 Unity 6 的运行实测。按照既定路线，下一轮是第九轮：Preview、Inspector、Graph Editor 与完整可视化工作流。这会直接关系到你此前提出的商业插件目标：不再堆叠难以理解的 SO Inspector，而是让动作、时间、骨骼、权重和运动关系都可以直观编辑与验证。


