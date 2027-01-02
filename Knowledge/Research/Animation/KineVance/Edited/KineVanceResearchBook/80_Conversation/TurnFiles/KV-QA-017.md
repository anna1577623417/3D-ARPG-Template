---
uid: "KV-QA-017"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 8559
source_line_end: 9029
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-017 · LOL存在这样否机智，撞墙+位移伤害技能，例如凯隐的Q向前冲刺然后旋转，两段伤害，如果第一段唯一贴墙并且墙很厚不能穿过去，就会撞墙，撞墙会使得一段立即结束然后立即接二段旋转斩，这样就达到了快速打出伤害效果，这种机制在3D游戏中如何做，是否还需要地形烘焙或者网格

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：8559–9029。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：LOL存在这样否机智，撞墙+位移伤害技能，例如凯隐的Q向前冲刺然后旋转，两段伤害，如果第一段唯一贴墙并且墙很厚不能穿过去，就会撞墙，撞墙会使得一段立即结束然后立即接二段旋转斩，这样就达到了快速打出伤害效果，这种机制在3D游戏中如何做，是否还需要地形烘焙或者网格

此外与墙体有关的机制要放在kcc还是放在哪里，这种机制是不是很难在游戏设计阶段敲定呢，还涉及技能动作系统

A：思考了 1m 2s

### KineVance × ARPG 专题 06：碰撞驱动的技能阶段切换

你举的凯隐 Q 是一个非常好的架构案例，因为它揭示了此前讨论 KCC 时尚未深入的一种机制：

碰撞不只是限制角色位移，还可以成为推动技能进入下一阶段的条件。

例如：

```text
凯隐 Q
  第一阶段：向前冲刺 + 第一段伤害
                 │
          ┌──────┴────────┐
          │               │
      正常完成         撞到不可穿越墙壁
          │               │
          └──────┬────────┘
                 ▼
  第二阶段：旋转斩 + 第二段伤害
                 ▼
              后摇结束
```

这不是传统意义上玩家输入触发的 Animation Cancel，而是 Collision-Driven Phase Transition（碰撞驱动的技能阶段切换）。

### 一、先确认《英雄联盟》凯隐 Q 的实际表现

![League of Legends Kayn](https://images.openai.com/static-rsc-4/oAtAOzwNBCOBXimbzkNUUpc2p2tpJrW-M1Fr_gNDzdnG_6aW8NmlrkkVy_QD_zve0NPIjlneihyFWR-904tgPr95UXzhrv_0mz5WyXT-CtG3PyLbPRFPC85ic85OOerTJ9fYYK33CO15alOG05E344Z7R-75Lz5TuM0eXMDrcu3knFRrQTj0RR_U3HUZLAl8?purpose=fullsize)

League of Legends · 凯隐 Q（Reaping Slash）

Q 包含向前冲刺与随后旋转攻击两个阶段。玩家社区长期使用贴墙 Q 的技巧，缩短冲刺阶段，使旋转斩更早发生，从而更快打出两段伤害。mobafire.com +2

不过有个重要细节：不能把它理解成碰到墙就无条件在同一帧结算两段伤害。 实际阶段仍可能存在最短动画锁定、命中时序和服务器判定规则。LoL 不同版本也可能调整相关行为；公开资料不足以证明其内部具体实现。

我们应该借鉴的是这种设计思想：

> 当第一阶段因世界环境而无法继续执行时，不必让角色原地等待整个冲刺动画结束，而可以提前进入下一个合法阶段。

这不仅适用于凯隐 Q，还适用于贴墙冲刺、撞墙重击、被阻挡的突刺、冲锋接横扫等动作。

### 二、最重要的职责划分：KCC 只报告碰撞，Action 决定后果

这个机制不应该完整地放在 KCC 内。

原因很简单：KCC 不知道角色正在使用凯隐 Q、普通 Dash、闪避还是盾牌冲锋。

同一堵墙，可能触发四种完全不同的结果：

| 动作    | 碰到墙后的设计         |
| ----- | --------------- |
| 普通移动  | 停止法向运动，允许沿墙滑动   |
| 凯隐式 Q | 提前结束冲刺，进入旋转斩    |
| 盾牌冲锋  | 停止冲锋，触发撞击特效或眩晕  |
| 可穿墙技能 | 根据穿越规则继续移动或调整终点 |

因此应建立这样的调用关系：

碰撞驱动技能切换的系统职责

ActionRuntime — Dash 阶段

当前处于哪个技能阶段、该阶段有哪些规则

MotionProfile

生成本帧期望的三轴位移

KCC + PhysX

Sweep / Slide / Grounding / Collision

MotionResult：Blocked

实际移动、碰撞法线、碰撞类型、受阻比例

Action Phase Resolver

查当前技能配置：Blocked → Spin

Combat

开启旋转斩伤害阶段

KineVance

Dash → Spin 姿态过渡

我建议明确两条规则：

规则一：KCC 不引用 ActionData。 它只返回运动结果，不负责修改战斗状态机。

规则二：ActionRuntime 不自己重新计算墙体碰撞。 它消费 KCC 已经求解的结果，决定技能如何响应。

这能避免未来同时维护两套碰撞判断，产生“角色已经撞墙，技能却认为还没撞”的问题。

### 三、在 3D ARPG 中，怎样实现撞墙立即进入下一阶段？

假设我们制作一套类似凯隐 Q 的技能：

| 阶段       | 正常时长   | 行为                 |
| -------- | ------ | ------------------ |
| Dash     | 0.35 秒 | 向前突进 2 米，沿途产生第一段伤害 |
| Spin     | 0.25 秒 | 原地旋转攻击，产生第二段伤害     |
| Recovery | 0.20 秒 | 姿态回收，逐渐开放取消权限      |

正常情况下：

正常释放

Dash · 0.35s

Spin · 0.25s

Recovery

撞墙提前切换

Dash

Spin · 0.25s

Recovery

假设 0.12 秒时撞墙，Dash 立即结束，总动作时长由 0.80 秒缩短至 0.57 秒。这是一种候选技能规则，不是凯隐的官方数值。

最关键的就是：

碰撞可以结束当前 Phase，而不必结束整个 Action。

### 3.1 原先的归一化 Action Timeline 怎么办？

你之前已经确定了 ActionData 使用 0–1 归一化时间轴。

这个设计可以保留，但加入一个概念：Phase-local Timeline（阶段局部时间轴）。

例如：

```text
Action: ReapingSlash
│
├── Phase 01: Dash
│   ├── MotionProfile: ForwardDash
│   ├── Animation: DashClip
│   ├── DamageTrack: DashHit
│   └── Transitions
│       ├── OnDurationEnd → Spin
│       └── OnMovementBlocked → Spin
│
├── Phase 02: Spin
│   ├── MotionProfile: None
│   ├── Animation: SpinClip
│   ├── DamageTrack: SpinHit
│   └── OnDurationEnd → Recovery
│
└── Phase 03: Recovery
    ├── Animation: RecoveryClip
    ├── CancelWindows
    └── OnDurationEnd → Complete
```

这不意味着以后所有技能必须分成多个 ActionDataSO。

一个 ActionData 内部可以包含多个语义阶段，每个阶段拥有自己的 0–1 时间轴，外部依然可以使用统一的 Action Timeline 编辑器。

当第一阶段提前结束时，只结束 Dash，进入 Spin。

这样做的好处是不会因为阶段切换而必须强行跳过整个 Action 的大量时间点。

### 3.2 特别注意：不能直接把 Action 进度从 0.15 改成 0.45

假设 Dash 占全局 Action Timeline 的 `0.0–0.45`。

角色在 0.15 撞墙。

如果直接执行：

```csharp
action.NormalizedTime = 0.45f;
```

就会产生一个危险问题：

系统可能认为动作已经经历了 0.15–0.45 之间的全部事件。

其中可能包含尚未执行的伤害、Flash、音效以及运动节点。

你之前设计的跨时间区间事件检测，本来是为了避免跳帧漏事件；在这里反而可能错误补发被跳过阶段的内容。

因此需要区分：

* `AdvanceTime`：动作真实经历了一段时间，需要检测区间事件。

* `SkipPhaseRemainder`：因碰撞提前终止该阶段，丢弃未发生的阶段事件。

* `EnterNextPhase`：建立新阶段的事件游标与时间起点。

这三种语义不能由一个 `SetNormalizedTime` 代替。

### 四、KCC 怎样判断“真的撞墙，应该提前结束冲刺”？

不能简单依靠：

```csharp
if (hit.collider != null)
    EndDash();
```

因为角色冲刺时可能触碰到：

* 斜坡。

* 楼梯。

* 地面。

* 墙体边缘。

* 可滑动的墙面。

* 敌人的碰撞体。

这些接触不一定应该终止冲刺。

### 4.1 建议 KCC 返回完整的运动结果

例如：

```csharp

public readonly struct MotionResult
{
    public readonly Vector3 RequestedDelta;
    public readonly Vector3 ActualDelta;

    public readonly bool HasBlockingContact;
    public readonly Vector3 BlockingNormal;

    public readonly Collider BlockingCollider;

    public readonly bool IsGrounded;
}
```

这是 API 方向示意，不是要现在冻结字段。

对于一次位移，可以计算沿期望运动方向的推进比例：

\\rho=
\\frac{
\\max(0,\\Delta\\mathbf p_{\\text{actual}}\\cdot\\hat{\\mathbf d})
}{
\\|\\Delta\\mathbf p_{\\text{requested}}\\|
}

其中 是期望位移的单位方向。分母接近零时，应该跳过该判定。

例如：

| 请求前移 | 实际前移  | 比例   | 解释    |
| ---- | ----- | ---- | ----- |
| 0.2m | 0.2m  | 1.00 | 正常    |
| 0.2m | 0.17m | 0.85 | 轻微受阻  |
| 0.2m | 0.04m | 0.20 | 明显受阻  |
| 0.2m | 0m    | 0.00 | 完全被阻挡 |

但仅有 还不够。

例如角色主动向墙边斜向冲刺，虽然有法向碰撞，但 KCC 通过 Slide 仍能沿墙移动。这时是否提前结束冲刺，属于技能规则。

我建议 KCC 首先完成 Step、Slide 等正常运动求解，然后向上层提供实际受阻情况。

对于凯隐式技能，阶段规则可以是：

> 当角色碰到属于阻挡地形的 Collider，且无法在期望冲刺方向获得足够推进时，结束 Dash 并进入 Spin。

在实际实现中，还需考虑碰撞法线、地面坡度、最小位移量以及微小接触误差，避免角色经过地面缝隙时错误触发旋转斩。

### 4.2 这一层需不需要自行烘焙地形？

普通的撞墙结束冲刺，不需要。

Unity PhysX 的 CapsuleCast、Overlap 和 Collider 就可以提供所需的基础碰撞信息。你现有的 Sweep + Slide KCC 已经拥有主要基础。Unity 官方的角色控制器示例也采用类似的碰撞法线和滑动求解思路。Scripting API: Physics.CapsuleCast +1

场景：冲刺被墙阻挡

只有当你需要实现“薄墙允许穿过、厚墙不允许穿过”“墙内目标自动调整到正确一侧”等行为时，才需要进一步研究障碍厚度、落点搜索和地形语义。

这属于我们上一轮的 `Terrain-Aware Landing Resolver`，不是凯隐式撞墙切阶段的最低前置条件。

### 五、如何保证碰撞后两段伤害都正确触发？

这个机制有一个容易忽略的陷阱：

冲刺被墙挡住，不代表第一段伤害应该自动命中敌人。

应将 Dash 伤害与 Spin 伤害分别处理。

例如：

DashDamage

根据 Dash 阶段实际扫过的攻击判定区域命中目标，并记录已命中的对象。

Blocked → Phase Change

结束第一阶段的剩余位移，不凭空补发未发生的伤害。

SpinDamage

使用第二阶段独立的近战判定区域，同一敌人可以再次被命中。

因此建议把 Hit Registry 按动作执行实例与伤害阶段管理。

例如：

```text
ActionExecution #125
├── DashDamage
│   ├── Enemy A : Hit
│   └── Enemy B : Hit
│
└── SpinDamage
    ├── Enemy A : Hit
    └── Enemy B : Hit
```

这样 Enemy A 可以分别承受 Dash 和 Spin 的伤害，但不会由于同一阶段发生多次碰撞求解而重复受到 DashDamage。

如果设计上希望贴墙 Q 在没有实际冲刺距离时也拥有第一段伤害，应当明确配置 Dash 开始时的攻击判定，而不是让 KCC 的墙体碰撞自动制造伤害。

### 同一帧完成阶段切换怎么办？

假设一帧对应的动作时间为 16.7 毫秒，角色在其中第 5 毫秒撞墙。

理想情况下：

* 前约 5 毫秒执行 Dash 运动与攻击检测。

* 碰撞发生时结束 Dash。

* 剩余时间由新 Spin 阶段根据自身规则推进。

但这要求运动求解器能够报告足够准确的碰撞发生比例，并允许 ActionRuntime 在同一个逻辑 Tick 中处理多个有序阶段。

第一版也可以选择碰撞后本帧结束 Dash、下一帧开始 Spin，只是会增加最多一个逻辑 Tick 的响应延迟。

对于高性能动作游戏，我建议最终支持同 Tick 阶段切换，并限制单帧最大阶段跳转次数，防止错误配置造成无限循环。

### 六、动画会不会因为提前切换而“瞬闪”？

这与你之前特别关心的动画姿态连续性直接相关。

角色正常 Dash 时，可能处于明显前倾、身体展开的姿态；Spin 动画的第 0 帧则可能是站直、准备旋转的姿态。

如果碰撞后立刻执行：

```csharp
DashAnimation.Stop();
SpinAnimation.Play();
```

就可能出现你说的身体突然闪一下。

正确的分层处理是：

Gameplay 阶段可以立即切换，但视觉姿态仍由 KineVance 决定如何衔接。

例如：

一次碰撞，不同系统的变化时序

| 系统            | 碰撞瞬间         | 后续处理                |
| ------------- | ------------ | ------------------- |
| MotionProfile | 立即停止 Dash 位移 | Spin 运动策略接管         |
| ActionRuntime | 进入 Spin      | 按 Spin 时间轨道执行       |
| KineVance     | 接收过渡请求       | 短 CrossFade 或姿态惯性修正 |
| Hit System    | 结束 Dash 判定   | 独立启动 Spin 判定        |

我们甚至可以为 `Dash → Spin` 配置一组专用过渡策略，而不是使用通用的攻击 CrossFade。

例如让角色在保持前倾的同时开始旋转，上半身先接入新姿态，骨盆与腿部稍后接管。

但这种分层过渡也要小心：如果武器旋转依赖骨盆，过度拆分反而会造成武器轨迹异常。

因此需要通过实际动作素材验证，而不是默认分层越复杂越好。

### 七、这些技能机制在游戏设计阶段很难一次确定吗？

确实很难，而且我不建议在框架阶段提前把所有技能碰撞行为定死。

例如，贴墙缩短动作会带来一个值得讨论的设计后果：玩家可能主动寻找墙壁，把原本需要 0.8 秒的技能压缩成更短时间，从而提高瞬间伤害。

这可能是一种很有趣的高级技巧，也可能是一种破坏平衡的漏洞。

你完全可以选择不同的规则：

| 碰撞后规则                   | 玩法结果                 |
| ----------------------- | -------------------- |
| ContinueTime            | 位移停止，但仍等到原 Dash 时间结束 |
| AdvanceImmediately      | 直接进入下一个阶段，鼓励贴墙技巧     |
| AdvanceAfterMinimumTime | 提前切换，但保证最短起手时间       |
| CancelAction            | 整个技能中断，作为碰撞惩罚        |
| BounceOrRebound         | 撞墙后反弹或触发另一段动作        |

框架要确定的是这些机制如何表达，而不是替游戏设计者决定哪一种最合理。

我建议采取三级设计。

第一层是稳定的通用事件语义，例如 `MovementBlocked`、`GroundContact`、`ReachedDestination`、`MovementCompleted`。

第二层是技能阶段的转换规则，例如“受到 MovementBlocked 后进入 Spin”。

第三层是具体角色的手感配置，例如最短冲刺时间、允许的提前切换时机、伤害是否保留，以及视觉过渡怎样处理。

这三层一旦分开，以后添加新技能就不必改写 KCC。

### 八、对 ActionData、MP、KCC 的最终建议

我建议把这个功能归入 ActionData 的阶段过渡规则，而不是塞进 MotionProfile。

```text
ActionData
├── Phase: Dash
│   ├── AnimationBinding
│   ├── MotionProfile
│   ├── DamageTrack
│   └── PhaseTransitions
│       ├── DurationEnd → Spin
│       └── MovementBlocked → Spin
│
├── Phase: Spin
│   ├── AnimationBinding
│   ├── DamageTrack
│   └── DurationEnd → Recovery
│
└── Phase: Recovery
    ├── AnimationBinding
    ├── CancelWindows
    └── DurationEnd → Complete
```

而 KCC 对外提供的是标准运动结果；MotionProfile 只负责生成期望位移；KineVance 只负责姿态播放、速度和过渡。

这四种能力都需要对外 API，但具体结构体和字段现在不必定案。

### 最值得先做的四个 Unity 实验

| 实验     | 场景           | 验收重点                  |
| ------ | ------------ | --------------------- |
| ACT-01 | 开阔区域正常 Q     | 完成 Dash→Spin→Recovery |
| ACT-02 | 紧贴厚墙释放 Q     | Dash 迅速结束，Spin 正常发生   |
| ACT-03 | 斜向墙壁释放 Q     | 区分滑动与真正受阻             |
| ACT-04 | 上坡、楼梯、墙角释放 Q | 不误判地面为墙、不穿地、姿态不闪      |

完成这些测试，再讨论是否加入薄墙穿越、特殊 Terrain Tag、落点烘焙和多层地形就更稳妥。

本次的核心架构结论：

> KCC 决定角色能否移动；MotionProfile 决定角色想怎样移动；ActionRuntime 决定移动被阻挡后技能发生什么；KineVance 决定技能变化怎样表现得自然。

这正是你重启 ARPG 框架时值得保留的一条边界。它使复杂动作系统能够拥有凯隐 Q 这样的环境交互机制，同时避免让 KCC 逐渐变成一个包含所有技能特殊规则的巨大类。

后续可以把这一专题的 `Collision-Driven Phase Transition` 正式纳入 Action Timeline 架构评审；既定的第九轮动画编辑器主线仍然保留。

