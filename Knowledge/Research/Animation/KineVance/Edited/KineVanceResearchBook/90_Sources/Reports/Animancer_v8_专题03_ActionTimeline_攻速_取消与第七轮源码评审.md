# Animancer Pro 8.0 · 专题03 + 第七轮源码评审

**研究日期：2026-11-24**  
**研究范围**：ActionData.Duration、Clip 区间裁剪与速率、攻速与位移倍率、取消窗口标签、动画姿态衔接；继而检查 Animancer v8.0 中的 Event/TransitionLibrary。  
**性质**：源码静态审查 + 公开技术研究 + 独立架构方案。未在 Unity 运行、未实测 LoL 内部动画管线。本文的 C# 结构为独立方案草图，不能视为 Animancer 代码。

## 0. 关键结论

1. `ActionData` 继续管理战斗动作生命周期、行为规则和 **基础动作时间**；`AnimationBinding` 作为内嵌的可编辑配置对象单独管理，只有真实复用需求才提升为独立 SO。
2. Clip 长度、Clip 非破坏性采样窗口、动画倍率、Action 基础 Duration、当前实际有效 Duration 是不同变量。不要用 `End Event` 代替严格的片段边界裁剪。
3. 建立统一 ActionClock，以“作者时间（Authoring Time）”推进 Gameplay Timeline；动画姿态/Clip 片段、MotionProfile、事件通过映射连接。
4. 取消窗口合法性属于战斗规则；动画插件仅负责时间追踪、姿态过渡和可视化。**打断 Gameplay 不代表必须把旧姿态立即硬切掉**。
5. LoL 确实存在 attack windup / winddown、取消/重置和不同攻速效果；但没有足够的公开证据证明它的每次切换都采用某一种特定的姿态过渡算法。不要把观察到的“少闪姿态”归功于某一未经证实的引擎实现。
6. 对 RoR2 式可成长技能，区分 **动作时间缩放**、**视觉速率**、**总位移距离**、**运动峰值速度**；它们不应隐藏在单个 `attackSpeed` 字段里。

## 1. 动画绑定应成为独立可编辑对象，不必一律是独立资产

```text
ActionDataSO  (Gameplay Owner)
├── ActionId / ActionTags / Gameplay Rules
├── BaseDuration + SpeedPolicy
├── AnimationBinding (内嵌 [Serializable]，独立 Inspector/Editor)
│   ├── SourceClip, SourceRange, LoopPolicy
│   ├── SyncPolicy, RatePolicy, CompletionPolicy
│   ├── FadeIn / FadeOut / TransitionHint
│   ├── Layer/Mask/PoseTransitionHints
│   └── Optional PresentationMarkers
├── ActionTimeline (Gameplay 语义化轨道)
│   ├── Commit / Hit / Active / Recovery
│   ├── CancelWindows / MovementRules
│   └── VFX/SFX requests
├── MotionBinding (MotionProfile / MotionPolicy)
└── ActionRuntimeInstance
    ├── Clock + PlaybackHandle + LifetimeToken
    ├── ResolvedSpeed/Duration
    ├── EventDispatchState
    └── MotionRequestState
```

采用两层数据模型：定义（Authoring Data）可序列化；播放中实例状态不写回 SO。

### 不同粒度配置建议
- **嵌入字段**：95% 只服务于一个动作的 AnimationBinding。
- **独立 Clip/Segment Asset**：跨多个动作共享同一段采样范围、Marker、节奏信息时。
- **独立 TransitionProfile Asset**：跨动作共享淡入淡出风格/惯性、Mask、入场姿态时。
- **ActionData 不应依赖动画插件内部类**：经由独立接口/适配器对接；可为纯技术美术工具提供 AnimationBinding Editor。

## 2. 四种时间与严格映射

变量：原始 Clip 长 `L` 秒；裁剪起终点 `a,b` 为源 Clip 归一化位置；Action 作者持续时长 `D0` 秒；战斗速率 `r_action(t)`；实际播放倍率 `r_clip`。

```math
T_{segment}=L(b-a),\quad T_{visual}=T_{segment}/r_{clip}
```

**FitToAction**，战斗速率常量时：

```math
r_{fit}=L(b-a)/D_0,\qquad
r_{clip}=r_{fit} r_{action},\qquad
D_{effective}=D_0/r_{action}
```

速度为变量时，使用作者时间 `τ`：

```math
\frac{d\tau}{dt}=r_{action}(t),\quad u=\operatorname{clamp}(\tau/D_0,0,1),\quad
c(u)=a+(b-a)F(u)
```

`F(u)=u` 是整段等比映射；`F` 也可以是按 Marker 分段的时间映射曲线。**严禁对已按动态 Duration 自动匹配的倍率再次乘攻速，以免重复缩放。**

### 动画时间策略
- **FitToAction**：确保片段的表现进度和动作逻辑进度一致。
- **IndependentRate**：动画独立推进；需要超时保持/恢复规则。
- **FitToPhase**：前摇、挥刀、后摇分别映射；动作与 Clip 关键 Marker 要一致；必要时保持映射的一阶导数连续。
- **ManualTimeWarp**：用单调映射曲线控制采样位置；禁止意外倒放；特殊效果可显式启用倒放。

### 片段边界策略
- ClampHold: 保持片段末尾姿态；易出现僵硬后摇。
- FadeToFallback: 在到达末端前过渡至恢复姿态。
- ContinueSource: 允许继续源片段末端后的动画，仅在有效范围内。
- LoopSegment: 适用于蓄力循环等有合格循环首尾姿态的片段。
- StopPlayback: 停止播放并由动作/层选择器接手。绝不能无声地把角色送到 Bind Pose。

### 事件时间域
- **ActionNormalized（推荐 Gameplay 默认）**：`u∈[0,1]`，攻速变化后事件仍与逻辑阶段一致。
- **SourceClipNormalized**：用于美术标记与足部接触等源素材时间；依赖映射转至 Action 进度。
- **SegmentNormalized**：`s=(c-a)/(b-a)`；仅对非循环单调裁剪有效。
- **RealSeconds**：VFX、音效系统可以要求与现实时间绑定；必须显式标注。

例如原始 Clip 标记 `c=0.55`、片段 `[0.20,0.90]`：对应段内位置 `s=(0.55-0.20)/0.70=0.5`；FitToAction 且线性映射时，对应 Action 归一化时间也为 `0.5`。若改成 FitToPhase，则不再简单相等。

## 3. RoR2 式动作速度成长与三轴 MotionProfile

动作速度、距离、位移曲线与碰撞分别负责：

```text
Character Stats / Buffs
    ├─ ActionRateMultiplier  -> ActionClock dτ/dt
    ├─ ClipRatePolicy        -> ClipTimeMapping
    └─ MotionScalePolicy     -> MotionProfile Scale
                                     ↓
                       Desired ΔX/ΔY/ΔZ (Action Progress)
                                     ↓
                          Motion Arbitration -> KCC
                                     ↓
                       Actual Transform / Pose Correction
```

若 `D(u)` 为累计局部位移，`S` 为位移系数：

```math
\Delta p=R\,S\,[D(u_1)-D(u_0)]
```

固定距离、只加速：`S=1`，随攻速缩短时间，平均速度上升但总距离不变。  
固定时间、成长距离：`S` 随属性增长，总距离更远。  
距离与动作时间都成长：高攻速会使平均运动速度更快且突进更远，需要限制碰撞/追踪稳定性。  
固定旅行速度：重新根据目标距离与给定运动速度计算移动时长，并与动作表现协调。

禁止让 Root Motion、KCC 和 MotionProfile 同时隐式控制同一位移轴。技能离开后 MotionProfile 的未消费残余位移必须按取消策略截断或重定向。

## 4. 为什么 LoL 通常看不到大规模闪姿态：可观察结论 vs 未公开推断

公开可核实的事实：
- 普通攻击有 windup（攻击生效前）与 winddown/recovery（攻击后），攻击速度和不同技能可改变这些时间。
- 德莱厄斯 W（Crippling Strike）可重置基本攻击计时器；其攻击和其他动作的取消行为有独立 Gameplay 规则，不是简单“所有 W 都取消一切前后摇”。
- Riot 工程博客《Determinism in League of Legends: Unified Clock》介绍统一游戏时间的工程实践，但**没有公开证明角色动画采用特定 Blend 核心算法**。

值得我们实验的视觉工程假设（不能视为 Riot 源码事实）：
1. 在 Gameplay 允许中断以后，仍短时间保留旧姿态参与融合；两种“生命周期”独立。
2. 不将新 Clip 永远从第一帧硬切入，必要时选取兼容的起始姿态或动画变体。
3. 对高频重入请求进行幂等管理，避免每帧重复归零同一动画。
4. 控制骨盆/朝向的权威，防止同帧动画姿态、Actor 转向与 MotionProfile 三方突变。
5. 更优的动作素材、中间姿态、轮廓和美术特效能掩盖一定过渡代价；这并不能代替检查 Pose Snap。
6. 对普攻生效前后的 Gameplay 规则分段，允许后摇视觉继续衰减，但禁止重复结算攻击命中。

**推荐三个不同指标**：角度位置突变量 `PoseJump`，角速度变化 `VelocityJump`，屏幕空间关节最大移动距离 `ScreenSpacePop`（方便对俯视/锁定相机进行分析）。

## 5. Cancel Window 设计

原用户结构：ActionData 中以归一化时间轨道定义 `0.70–1.00` 的取消区间，并可按目标动作标签 Movement/Offense/Defense/Interact 放行。

推荐结构：

```text
ActionData
├── ActionTags: Offense.Melee.Light, Weapon.Sword
├── CancelWindows
│   ├── [0.70, 1.00): allow Movement.* | Defense.*
│   ├── [0.82, 1.00): allow Offense.Combo.*
│   └── OnHitConfirmed window (conditional)
└── InterruptPolicy
    ├── CommitPoint (是否允许取消已产生的攻击结果)
    ├── QueueWindow / BufferExpiry
    ├── AnimationTransitionHint
    └── OnCancelMotionPolicy
```

`ActionTags` 是目标分类，不应把 `None` 定义为“通配所有分类”：
- None = 无分类；可用于未标记动作（是否允许由显式规则决定）。
- Any = 显式通配；建议使用独立枚举/标记而不是 None。
- 可多标签组合，允许用 AnyOf/AllOf/Exclude 做查询。
- 还有被动受击、击退、强制控制、空中动作、硬直、死亡等**强制打断**，不能仅以 Movement/Offense/Defense 四类覆盖。

**战斗取消检查顺序**：输入入队 → 候选 Action 分类与前置条件 → 查询当前 ActionClock.u 的窗口 → 检查优先级/不可取消保护/技能成本/冷却 → 执行取消事务 → 更新 Gameplay 状态与运动所有权 → 向动画播放器请求过渡。若攻击结果已 commit，不随视觉后摇淡出撤销。

**取消需要 3 个独立结果**：`GameplayLifetime`（旧动作何时不再合法）、`PresentationLifetime`（旧姿态何时完全退出）、`MotionLifetime`（旧 MotionProfile 是否立即停止、完成或转向）。

## 6. 本轮 Animancer v8 源码事实

从用户上传的 `Animancer Pro v8.0.0.unitypackage` 实际读取：

- `Runtime/Utilities/Transitions/Transition Types/ClipTransition.cs:44–89`：存在 `_NormalizedStartTime` 和 `Length`；`Length` 综合 Start Time、事件序列的 End Time 与 Clip 长度，但**不考虑 Speed**。这不是一个完整的独立运行时片段裁剪系统。
- `Runtime/Utilities/Transitions/Transition.cs:30–100,195–216`：FadeDuration、Speed、Events、StartTime 等分别配置；Apply 会设置速度，条件设置起始归一化时间。
- `Runtime/Core/Events/AnimancerEvent.Sequence.Serializable.cs:34–62,125–160`：将多个归一化时间、回调与名称序列化成事件数据；没有证据显示其原生序列直接实现了 ActionData 的区间式取消事务。
- `Runtime/Core/Events/AnimancerEvent.Dispatcher.cs:103–152`：手动 SetTime 时重置前一时间标记，更新时追踪前后时间，并区分普通事件与 End 事件。
- `Runtime/Core/Events/AnimancerEvent.Dispatcher.cs:199–255,262–365`：普通事件考虑前进/倒放和循环越过；循环计算采用端点规则，不等于普通“当前时间 == 事件时间”。
- `Runtime/Core/Events/AnimancerEvent.Dispatcher.cs:369–402`：过快循环有单帧全循环事件处理上限，默认是三次。
- `Runtime/Core/Events/AnimancerEvent.Dispatcher.cs:422–450`：End Event 在到达时间后每帧具备再次触发条件，**并不自动停止动画**。战斗逻辑严禁依赖它作为唯一的一次性 commit。
- `Runtime/Core/Events/AnimancerState.Events.cs:229–242`：淡出时触发事件的默认开关为 false（`RaiseEventsDuringFadeOut`），不应把动画可见权重等同于 Gameplay 能否继续命中。
- `Runtime/Utilities/Transitions/Transition Libraries/TransitionModifierGroup.cs:39–86`：每个目标 Transition 可按来源 Key 覆盖 FadeDuration，未实现通用 CancelWindow 规则引擎。
- `Runtime/Utilities/Transitions/Transition Libraries/TransitionLibraryDefinition.cs` 和 `TransitionLibrary.cs:116–163,183–230`：TransitionDefinition + Modifiers + Aliases 组成可查找的过渡配置库；适合作为我们视觉衔接规则表的研究参考，与 Gameplay Cancel Graph 必须分离。

所有引用均针对当前上传的 **8.0.0**；不得代替其他版本事实。研究过程中不需要也不应重分发第三方源码。

## 7. 第七轮建议的独立架构

```text
Player Input / AI
       │
       ▼
Combat Action Resolver (Gameplay Authority)
       ├── ActionClock
       ├── ActionTL (Commit, Hit, CancelWindows)
       ├── GameplayTag Query
       ├── ActionLifetimeToken / EventOnceGuard
       └── MotionOwner -> MotionProfile / KCC
                        │ accepted transition request
                        ▼
             Animation Presentation Bridge
             ├── AnimationBinding (ClipRange, RatePolicy)
             ├── TransitionPolicyLibrary (from, to, context)
             ├── AnimationSegmentPlayer
             ├── CrossFade / Inertialization / HardCut
             └── AnimEventDispatcher (visual markers)
                        │
                        ▼
             Unity PlayableGraph → Animator
```

### TransitionPolicyLibrary 与 Gameplay Cancel 的区别

- **CancelRules** 决定“能不能换动作”与“旧动作何时失效”。
- **TransitionPolicyLibrary** 决定“已经获准后，新旧姿态如何自然连接”，支持 from/to 标签、目标速度、入场时间、Fade Duration、Mask、Inertialization/HardCut。
- 同一个 `Offense.Light -> Defense.Dodge`，在取消窗口内合法；而过渡策略仍可按相机距离、武器、角色配置决定 Fade 与姿态修正。
- 错误做法：让 `FadeDuration` 决定可否取消 Gameplay；Fade 只是视觉手段。

### 审批后可采用的接口草案

```csharp
public enum ClipTimePolicy { FitToAction, IndependentRate, FitToPhase, ManualTimeWarp }
public enum SegmentCompletion { HoldLastPose, FadeToFallback, ContinueSource, LoopSegment, StopPlayback }
public enum CancelRequirement { AnyTag, AllTags }

[Serializable]
public sealed class AnimationBinding
{
    public AnimationClip Clip;
    public Vector2 SourceNormalizedRange; // e.g. (0.2, 0.9)
    public ClipTimePolicy TimePolicy;
    public SegmentCompletion Completion;
    public float ManualRate = 1f;
    public float FadeInSeconds = 0.12f;
    // Optional phase markers, layers, masks and presentation-only events.
}

[Serializable]
public sealed class ActionCancelWindow
{
    public Vector2 ActionNormalizedRange; // [begin, end)
    public GameplayTagContainer AllowedTargetTags;
    public GameplayTagContainer ExcludedTargetTags;
    public CancelRequirement MatchMode;
    // Priority, cost, resource, buffering, hit-confirm constraints live in Gameplay.
}
```

正式工程必须给 Action/Animation 配置分配稳定 ID，进行 `[Serializable]` 数据校验并定义版本迁移；这里为职责示意，不是能直接贴进项目的最终源码。

## 8. 风险：必须先测量的“闪一下”

- 源时间不连续：新 Clip 从不兼容姿态起步或重复 SetTime(0)。
- 权重不连续：旧 State 过早 Disconnect 或多次 Fade 叠加。
- 运动权威突变：KCC 世界位置、根骨局部偏移、姿态校正不同步。
- 骨架不同：Retarget / Avatar / Mask 导致 Hips、Spine 跳变。
- 角度偏移：面朝方向瞬间翻转，Actor Yaw 与动画姿态不一致。
- TimeWarp 梯度跳变：姿态位置连续，但角速度不连续。
- VFX 视觉误判：hit flash、motion blur、相机快速旋转表现为跳闪。

调试器应输出：当前 Clip、源时间/片段时间/动作时间、从哪里打断、权重历史、动画层、Hips/Feet 世界姿态、Actor/MotionProfile 位移及相机屏幕空间差异。

## 9. 实验验收清单

| 测试 | 输入 | 期望 |
| --- | --- | --- |
| TIME-01 | 1.2s Clip，[.2,.9]，0.8s 动作 | 自动倍率 1.05，无越界 |
| TIME-02 | 手动倍率 0.5×，动作更早结束 | CompletionPolicy 明确生效，非隐式冻结 |
| TIME-03 | 中途攻速从 1 改为 2 | 按 ActionClock 积分改变进度，无重复速度乘法 |
| TIME-04 | Clip 标记跨越 Trim 边界 | 未选中区间的视觉事件不触发 |
| TIME-05 | 非线性 PhaseTimeWarp | 每个 Gameplay 事件保持 ActionNormalized 语义；观测速度连续 |
| CANCEL-01 | .69 Movement 请求 | 拒绝或入队（按配置） |
| CANCEL-02 | .71 Movement 请求 | 允许，旧 Gameplay token 失效，旧姿态可以渐退 |
| CANCEL-03 | .85 Offense Combo 请求 | 标签、优先级与资源校验全部通过才允许 |
| CANCEL-04 | 反复输入同一个动作 | 无重复状态初始化、无异常权重跳变 |
| CANCEL-05 | 已造成伤害后移动取消 | 伤害恰好一次，旧动作视觉渐退不再产生命中 |
| EVT-01 | 一帧跨多个时间标记 | 按显式端点与补发策略处理，不遗漏 Gameplay 事务 |
| EVT-02 | 手动快进、倒放与 HitStop | 不重复伤害、不错误回滚 Gameplay 状态 |
| MOTION-01 | 动作加速但位移不增长 | 总位移不变、运动平均速度增加 |
| MOTION-02 | 距离随攻速或移速增长 | 位移增长公式可重现并正确经 KCC 处理 |
| POSE-01 | AAA → Movement → AAA 高频取消 | 记录 PoseJump、VelocityJump、ScreenSpacePop |
| POSE-02 | 180° 回头同时攻击 | 骨盆和 Actor Yaw 无重复更新、无可见瞬移 |

**交付门槛**：统一时钟在 Unity PlayMode 通过时间/事件单元测试；取消规则无双重命中；同角色/素材在相同回放输入下可重现实测帧与运动曲线；使用的动画/插件许可证允许分发自己的独立实现。

## 10. 本轮 ADR（待 Unity 实验）

- **ADR-033** ActionData 与 AnimationBinding 的组合边界：内嵌对象优先，资产化按需。
- **ADR-034** ActionClock 归一化时间与 Clip Segment 时间的映射。
- **ADR-035** 运行时攻速变化、动作速率与 MotionProfile 距离倍率的策略。
- **ADR-036** CancelWindow 的标签和资源/优先级判定权威归 Gameplay。
- **ADR-037** PresentationLifetime 与 GameplayLifetime 分离，允许旧姿态渐退而旧伤害无效。
- **ADR-038** TransitionLibrary 只描述允许后的视觉过渡；From/To 条件与上下文可扩展。
- **ADR-039** 时间跳变、结束事件、补发与去重语义显式定义。

## 11. 外部资料（与静态源码证据严格区分）

- Animancer Transition 文档：https://kybernetik.com.au/animancer/docs/manual/transitions/
- Animancer End Events 文档：https://kybernetik.com.au/animancer/docs/manual/events/end/
- Unity AnimationClipImporter Start/End：https://docs.unity3d.com/cn/2022.3/Manual/class-AnimationClip.html
- Unity Playables 示例：https://docs.unity3d.com/cn/current/Manual/Playables-Examples.html
- Riot Gameplay Unified Clock：https://technology.riotgames.com/node/73
- LoL 攻速与 Windup（社区资料，非官方引擎源码）：https://wiki.leagueoflegends.com/en-us/Attack_speed
- Riot 13.22 风up 调整：https://www.leagueoflegends.com/en-ph/news/game-updates/patch-13-22-notes/
- RoR2 攻速与暂停行为：https://riskofrain2.wiki.gg/wiki/Attack_Speed

**下一研究路线**：第八轮 Root Motion / MotionProfile / KCC 与时间同步，但在实施前建议先对 TIME-01、CANCEL-02、POSE-01 做最小原型；第七轮目前仅完成静态源码审查及设计，不代表 Unity 实现已经完成。
