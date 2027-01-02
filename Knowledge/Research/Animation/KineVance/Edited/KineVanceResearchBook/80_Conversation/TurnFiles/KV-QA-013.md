---
uid: "KV-QA-013"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 5927
source_line_end: 6796
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-013 · 再者，aninmancer或者我们改造的插件如何看待我arpg项目中的Actiondata的duration（不一定等于clipLength），可选自动匹配调整动画速率（等比例缩放，不缩放可能导致播放不完整或者静止后摇和滑步），还支持剪辑clip(调整clip的start和end片段，并与duration和animspeed机制平行) 也就是说早期我的…

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：5927–6796。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：再者，aninmancer或者我们改造的插件如何看待我arpg项目中的Actiondata的duration（不一定等于clipLength），可选自动匹配调整动画速率（等比例缩放，不缩放可能导致播放不完整或者静止后摇和滑步），还支持剪辑clip(调整clip的start和end片段，并与duration和animspeed机制平行)  
也就是说早期我的项目中Actiondata其实包含了一些动画配置我在想有没有在后期单独开一份动画配置，可问题是动画配置几乎完全绑定动作，不具备复用性。只是单独的动画配置具备可单独操作和与其他动画配置隔离互不影响。

这个方面更全面的思考和定义

还有就是我想做那种雨中冒险2构建位移增长和动画速率，lol也存在攻速越快释放速度越快的机制

（这里提一嘴lol动画系统，在lol你完全看不到角色的动画崩坏的情况，在任何起下发起任何技能都是不会晃眼的，哪怕反复扭头，虽然几乎没有过渡，但是就是不会出现生硬的插帧的那种效果，我称之为插帧是因为某些动作衔接就是可以看到角色突然闪了一下，类似瞬移那种闪一下）

那么LOL是如何做到任何动作衔接自然不瞬闪并且衔接自然（还存在很多打断，例如移动取消攻击后摇，诺手aw取消平A后摇等等）

而打断机制也是存放在AD的基于归一化时间的TL，打断窗口在时间轨道上定义一段区间，例如0.7-1.0，然后在选定可以被哪种类型动作打断（先定位movement，offense，defense，interact其他暂时想不起来，总之是标签化，这些标签还要定义当前动作属于哪一种，可以组合可以选择None）

以上有些可能不属于插件的职责，但是确实需要动画系统协同处理的部分

完成以上论述继续主线

思考了 5m 59s

### Animancer 8.0 专题 03：ActionData、动画时间、攻速、动作取消与自然衔接

专项架构评审 + 第七轮源码深挖 · Unity 6 / ARPG Combat / 动画 Authoring

这次你提出的问题，比前几轮更接近整个 ARPG 动画框架的核心：一个战斗动作究竟应该怎样组织动画、时间、位移、事件和取消规则，而且不让这些系统彼此绑死？

我认为需要做一项重要的架构调整：

保留 `ActionData` 作为战斗动作的定义，但把 Animation Binding（动画绑定配置）独立成一个可编辑、可测试的数据对象。

这里的“独立”指的是数据职责和运行时实例隔离，不一定意味着每个动作都要额外创建一个 ScriptableObject 资产。

同时，我们需要将以下四种时间明确区分：

| 概念             | 代表什么            | 举例          |
| -------------- | --------------- | ----------- |
| ClipLength     | 原始动画资源长度        | 1.2 秒       |
| ClipRange      | 选取原始 Clip 的哪一段  | 0.2–0.9     |
| ActionDuration | 战斗动作在游戏逻辑中的持续时间 | 0.8 秒       |
| PlaybackSpeed  | 动画采样时间推进倍率      | 1.0×、1.5× 等 |

它们不应该再用一个 AnimationSpeed 或 Duration 字段相互推导、隐式覆盖。

### 一、先论证 ActionData 的动画配置应不应该拆分

你担心：

> 动画配置几乎完全绑定某个动作，根本没有复用价值。单独建立资产有什么意义？

这个判断有道理。可复用性不是拆分数据的唯一理由，更不是所有配置都必须单独建 SO 的理由。

拆分还可以解决这些问题：

* ActionData 的 Inspector 不再塞满 Clip、Trim、Fade、Speed、Mask、Events 等字段。

* 动画编辑器可以独立预览某个动作绑定，不需要加载完整技能系统。

* 同一个角色的不同动作能持有相互隔离的动画参数。

* 更换动画系统时，不必重做动作的伤害、资源和取消规则。

* 动画配置可以拥有自己的验证器和数据版本。

* 允许一个 Action 使用多个动画片段，如起手、循环、释放和恢复。

但将所有字段搬进一个新 `AnimationConfigSO`，也可能导致资产数量暴涨、引用关系复杂，而且几乎没有复用收益。

### 推荐的数据组织

ActionData 的建议职责划分

ActionDataSO

动作身份 · Gameplay Tag · 逻辑持续时间

AnimationBinding

Clip、Trim、Speed、Fade、Layer、姿态过渡

MotionBinding

MotionProfile、三轴轨迹、位移策略

ActionTimeline

有效帧、取消窗口、动作阶段

ActionRules

中断类型、优先级、资源与状态限制

ActionRuntimeInstance

持有本次动作时钟、播放句柄、事件状态和运动上下文

这里的 `AnimationBinding` 我建议默认采用 `[Serializable]` 内嵌对象，由 `ActionDataSO` 独占。

等遇到确实值得复用的动画配置，比如多个技能使用同一套 ChargeHold 或通用 HitReaction，再选择将它提升为独立 SO 资产。

这是组合优先、按需资产化，可以避免重复以前工程里“一种功能对应一大堆 SO”的问题。

### 二、Duration、Clip 裁剪和 AnimationSpeed 怎样做到真正独立？

需要先统一数学定义。

假设原始 `AnimationClip` 长度为 ，裁剪的归一化起点和终点为 。

0\\le a<b\\le1

选中片段的原始时长：

\\boxed{T_{\\text{segment}}=L(b-a)}

如果动画以倍率 播放，播放这一片段实际需要：

\\boxed{T_{\\text{visual}}=\\frac{L(b-a)}{r}}

但它不必等于 `ActionDuration`。

### 一个具体例子

原始攻击动画长度 1.2 秒。

* `ClipStart = 0.20`

* `ClipEnd = 0.90`

* `ActionDuration = 0.80s`

选中的动画长度为：

1.2(0.9-0.2)=0.84s

如果希望动画片段恰好在 Action 结束时播放完毕：

\\boxed{r_{\\text{auto}}=\\frac{0.84}{0.80}=1.05}

也就是自动将动画调整为 1.05 倍速。

### 交互演示：三种参数如何相互作用

Action / Clip 时间计算器

数学模型

原始 ClipLength

1.80s

裁剪起点

20%

裁剪终点

90%

ActionDuration

0.80s

自动匹配手动倍率

手动播放倍率

1.20×

选中片段

### 1.26s

播放倍率

### 1.20×

片段耗时

### 1.05s

动作持续时间会先于动画片段结束。需要明确是截断、继续淡出还是允许动作独立结束。

建议所有配置字段彼此独立，但运行时可以通过明确的 Playback Policy 建立派生关系。 独立并不意味着互不关联，而是关系必须可控、可查看、可解释。

这也是你原来设计中最值得保留的思想。

### 三、需要定义四种“动画时间匹配策略”

我不建议只有一个 `AutoMatchDuration` 布尔值。因为关闭自动匹配后，系统仍然需要知道：动画早播完、晚播完或者受到打断时应该怎么办。

| 策略              | 行为                   | 适用场景            |
| --------------- | -------------------- | --------------- |
| FitToAction     | 根据片段长度和动作时长自动计算速度    | 大多数普通攻击         |
| IndependentRate | 使用独立动画倍率，不强求与动作结束同步  | 蓄力循环、特殊表现       |
| FitToPhase      | 根据前摇、命中、恢复等多个标记分别重定时 | 高精度动作游戏         |
| ManualTimeWarp  | 用可编辑的时间映射曲线控制动画采样位置  | 特殊攻击、慢起快收、风格化动作 |

当动画播放提前到达末尾时，还需要独立的 `CompletionPolicy`：

* `HoldLastPose`：保持最后一帧姿态。

* `FadeToFallback`：过渡到指定的备用姿态。

* `ContinueSource`：允许继续采样原 Clip 的后续内容，前提是尚未越界。

* `LoopSegment`：仅对循环片段有效，且需要保证循环端点兼容。

这两个策略是正交的：一个控制动画时间怎样推进，另一个控制到达片段边界后怎样表现。

### 3.1 为什么我更推荐 FitToPhase？

因为动作的核心事件并不一定发生在动画的固定时间百分比上。

例如你有一段 1.2 秒的挥刀动画：

示例：攻击动画的三阶段时间线

示例时间轴，非你的原始 ActionData 配置。上方为动作逻辑归一化时间，标记表示一次命中事件和后摇取消区间。

如果只是把整段动画等比例加速，挥刀、命中、后摇全部一起缩短，这往往已经足够。

但如果希望达到某些 MOBA 或动作游戏的体验：

* 前摇必须清楚可辨。

* 命中时刻与挥刀姿态精确对齐。

* 攻速提升主要加快起手。

* 后摇可以被移动取消。

* 角色仍需要一段自然的姿态恢复。

那么就值得把动画时间拆成多个语义区间。

例如：

| 阶段       | 源 Clip 的区间 | 动作语义     |
| -------- | ---------- | -------- |
| Startup  | 0.00–0.43  | 攻击承诺前的准备 |
| Active   | 0.43–0.58  | 攻击释放及命中  |
| Recovery | 0.58–1.00  | 姿态回收     |

`FitToPhase` 可以独立调整这些区间的播放时间，同时让 Gameplay Marker 在正确的阶段触发。

它比给整个 Clip 乘一个固定速率表达能力更强，但也有缺点：在区间交界处，如果时间映射的导数突然变化，就可能看到骨骼动作突然加速或减速。因此它必须提供曲线速度预览和边界连续性检查。

### 3.2 非破坏性 Clip 裁剪和真实截断是两回事

这一点也必须在编辑器里说清楚。

Unity FBX Importer 允许按起止帧将导入动画划分成不同 Clip。Unity 手册

但对于我们开发的运行时插件，更推荐先采用非破坏性的片段视图：

```text
OriginalClip
  0.0 ────────────────────── 1.0
         │              │
         a              b
         └─ Playback Window ─┘
```

运行时只在选定时间区间采样，而不直接修改原始 AnimationClip。

需要注意：设置 `AnimationClipPlayable.SetTime()` 可以控制采样位置，但它本身并不会创建一个新的、真正经过裁剪的动画资源。片段结束、循环、事件过滤、Root Motion 提取及超出范围的处理，都需要我们自己的 Segment Player 明确定义。手册: 可播放项示例

另外，裁剪不等于让动作更短。裁剪改变采用的姿态内容，速率改变这些内容花多久播完，Duration 则定义战斗动作何时完成。三者应该可以分别编辑。

### 四、攻速增长：参考《雨中冒险2》与《英雄联盟》

![16 Best Roguelite Games: Top Picks for Action in 2026](https://images.openai.com/static-rsc-4/KZkiHR-XErP8lswIaJHo4oUIdDKca1ydcGqRW2dkFn82gVwguv6PEXSQ3MseRTzBIaLgtPNKLdveYmTDa_HcqIZU_ATL0nPuJPLIJP9W_cuqjB-3FGhmj6E6tDUa294vbUF6nLtx0NiSB8-ePHXgbolloYBilWGlDlRbldqkLqbKJTcfoTgXS8fmmU3Wda8c?purpose=fullsize)

Risk of Rain 2

较高攻击速度会显著压缩部分攻击动作的执行时间，并影响技能释放节奏。

![League of Legends Darius](https://images.openai.com/static-rsc-4/jVfULwwbFG8-njMJsGvcGIQ_v5wlo2q9WGv0xFDmc4rbhb1CF4YeDhI77RSXD4QDwD9iyjYd3Avra0aCN6NhNN2YI-l6l4KSObec1nZrXyG5SaF7X5ZuKjTd7AV3xbcP_2EARGQiCTmPqfyYT52oxgfpBTsW6Dms-mOr_wpC6ZIm4PkVGBGWve6z0mnjsL1Y?purpose=fullsize)

League of Legends

普攻具有起手、攻击生效和后续恢复等时间概念，攻速、重置和动画取消并不是同一机制。

《雨中冒险2》确实存在攻速影响部分技能动画时间的机制，而并非所有角色的全部技能都必须严格按同一个倍率缩放。游戏更新说明甚至提到过近战技能 Hitpause 需要随攻速调整，否则实际收益会被固定的停顿时间抵消。Risk of Rain 2 Wiki +1

《英雄联盟》则把普攻的攻击间隔、Windup（攻击生效前的起手时间）和 Winddown（攻击之后的恢复）区分开来。部分英雄的起手会受到独立修正，而不是所有动画阶段机械地一起缩放。Riot 的 13.22 版本说明就专门调整过多个英雄的攻击起手比例。League of Legends Wiki +1

### 4.1 推荐采用两层速度倍率

第一层是动作逻辑速率：

r_{\\text{action}}=F(\\text{AttackSpeed},\\text{Buffs},\\text{Rules})

第二层是动画为了匹配动作而需要的倍率：

r_{\\text{fit}}=\\frac{T_{\\text{segment}}}{D_{\\text{base}}}

对于全程同步策略：

\\boxed{r_{\\text{animation}}=r_{\\text{fit}}\\cdot r_{\\text{action}}}

其中 是作者配置的基础动作时长。

假设：

* ActionData 基础时长为 1 秒。

* 选中动画片段的自然时长为 0.9 秒。

* 当前攻速倍率为 1.5。

那么：

r_{\\text{fit}}=0.9r_{\\text{animation}}=0.9\\times1.5=1.35

动作实际执行时间：

D_{\\text{effective}}=\\frac{1}{1.5}\\approx0.667s

片段实际播放时间：

T_{\\text{visual}}=\\frac{0.9}{1.35}\\approx0.667s

两者一致。

最重要的是防止重复缩放。 不要先将 Duration 除以攻速，再把以新 Duration 自动计算的动画倍率额外乘一次攻速，否则可能使攻速效果翻倍。

如果攻速 Buff 在动作进行途中改变，不能只在动作开始时计算一次固定的 `EffectiveDuration`。更通用的设计是维护一个动作内部时间：

\\frac{d\\tau}{dt}=r_{\\text{action}}(t)u=\\operatorname{clamp}\\left(\\frac{\\tau}{D_{\\text{base}}},0,1\\right)

这样可以明确规定：攻速变化是即时影响当前动作，还是仅影响下一次攻击。

### 4.2 攻速增长时，MotionProfile 怎么办？

这正是你现有三轴 MotionProfile 的优势。

如果累计位移曲线为：

\\mathbf D(u)=
\\begin{bmatrix}
D_x(u)\\\\D_y(u)\\\\D_z(u)
\\end{bmatrix}

在固定总位移、动作加速的策略下，攻速提升只会让 推进得更快。

因此：

* 技能总位移保持不变。

* 动作完成时间缩短。

* 单位时间内的移动速度提高。

举例：原先 1 秒突进 3 米，攻击倍率提高到 1.5，动作缩短至约 0.667 秒，那么平均突进速度变成 4.5 m/s，但仍移动 3 米。

如果你希望像某些高速技能那样，攻速或移速越高，突进距离也越远，则应该增加独立的距离缩放，而不是让动画速率暗中决定距离。

可以把运动策略分成：

| 运动模式              | 时间随攻速变化          | 总位移随属性变化 | 用途           |
| ----------------- | ---------------- | -------- | ------------ |
| FixedDistance     | 是                | 否        | 固定距离突刺       |
| ScaleDistance     | 是                | 是        | 可成长冲刺技能      |
| FixedTravelSpeed  | 由运动距离和速度决定       | 可变       | 需要保证移动速度的技能  |
| IndependentMotion | 动画与运动拥有独立的进度协调规则 | 由技能决定    | 击飞、受控运动、特殊蓄力 |

我的建议是：动作速率、动画播放速率和技能位移距离使用三项独立配置，通过 ActionClock 和 MotionPolicy 建立显式关系。

这样以后增加攻速、移速、加速 Buff、蓄力等级以及技能强化时，不需要重新修改 AnimationPlayer。

### 五、为什么《英雄联盟》反复取消动作，却不容易看到你说的“瞬闪”？

这是我认为应该单独提升为 Pose Continuity（姿态连续性） 研究课题的问题。

先区分已知事实与工程推断。

《英雄联盟》公开存在普攻 Windup、Winddown、攻击计时器重置和技能取消规则。以诺手 W 为例，它能够重置普通攻击计时器，但其强化攻击自身也有不可取消的起手规则。League of Legends Wiki +1

然而，我没有找到能够证实 LoL 当前内部骨骼混合器、惯性过渡算法或逐帧姿态匹配机制的官方技术资料。因此不能断言 Riot 一定采用 Inertialization、某种特殊 CrossFade 或 Motion Matching。

你观察到的结果可以成为我们的目标，但具体实现需要通过自己的实验解决。

### 5.1 你描述的“瞬闪”在技术上可能来自哪里？

假设旧动作 A 的手臂位于 80°，新动作 B 的初始姿态是 −30°。

如果直接硬切：

\\Delta\\theta=-30^\\circ-80^\\circ=-110^\\circ

手臂在单帧内改变 110°，自然会看到类似瞬移的跳闪。

但你之前项目中的瞬闪，也可能来自这些因素：

| 问题来源                | 表现          | 解决方向                     |
| ------------------- | ----------- | ------------------------ |
| 新 Clip 每次从第 0 帧重启   | 重复攻击时手臂突然弹回 | 状态复用、入口姿态选择              |
| 新动画权重瞬间为 1          | 新旧姿态差距过大    | CrossFade 或姿态校正          |
| Fade 被重复创建          | 连续输入导致权重异常  | 幂等播放请求与过渡重基准             |
| Hips 或 Root 突然改变    | 角色整个身体跳一下   | 骨盆权重与 Root 权威检查          |
| 朝向立即转 180°          | 人物仿佛突然翻面    | 转向策略、Orientation Warping |
| AnimationSpeed 瞬间变化 | 动画突然加速或减速   | 速率连续性或相位策略               |
| KCC 和动画根骨不同步        | 模型相对胶囊瞬移    | MotionProfile 与姿态协调      |

所以不要一发现瞬闪就把 FadeDuration 加到 0.3 秒。

过长的 CrossFade 可能让一个动作看起来软绵绵，甚至让两个完全不兼容的攻击姿态融合成不合理的中间姿态。

### 5.2 一个关键机制：Gameplay 已经取消，但旧动画未必立即消失

比如：

```text
普通攻击 A
   ↓
命中已经成立
   ↓
玩家发出移动请求
   ↓
Gameplay：取消 A 的后摇锁定
   ↓
Movement：立即开始移动
   ↓
Animation：A 的剩余姿态逐渐淡出
             同时淡入 Walk / Run
```

动画可以在短时间里继续贡献旧姿态，但旧动作的 Gameplay 生命周期已经结束。

我建议明确维护三个生命周期：

同一次取消的三个独立结果

概念性时间关系：动作取消后，旧伤害、旧技能运动可立即失效，旧动画仍短暂参与姿态融合。具体 Motion 是否立即结束应由技能规则决定。

这不是要求所有动作都保留旧姿态，而是把取消执行权限和消除旧姿态影响分开。

例如受到强制击飞，可能需要快速全身接管；普通攻击后摇取消，则适合让运动响应立即恢复，但姿态使用很短的过渡。

### 5.3 比单纯 CrossFade 更值得研究的四种技术

| 技术                        | 主要收益              | 需要警惕            |
| ------------------------- | ----------------- | --------------- |
| 短 CrossFade               | 控制简单，快速遮蔽单帧姿态差    | 大姿态差会形成不自然的中间姿态 |
| Inertialization           | 利用历史姿态和速度，减轻突兀变化  | 极短时长可能产生过冲      |
| Pose-Matched Entry        | 选择与当前姿态更相近的目标动画入口 | 需要入口样本或额外动画数据   |
| Direction/Turn Correction | 避免角色转向与骨骼方向同时跳变   | 容易与 KCC 朝向控制冲突  |

我会首先选择短 CrossFade + 入口姿态对照 + 受控转向作为低成本基线，再尝试 Inertialization。

至于《英雄联盟》那种清晰、快速的动作表现，还需要注意一个美术层面：角色动画本身的起手、命中瞬间、恢复姿态以及技能特效，都直接影响视觉感受。动画求解器不能弥补所有动作素材不兼容的问题。

Riot 的公开资料显示，其客户端与游戏系统有自己的动画组件以及统一时间体系，但这并不证明使用了哪一种骨骼过渡算法。Riot Games Technology +1

### 5.4 我建议开发一个“瞬闪检测器”

不要再完全靠肉眼辨认。

至少记录：

* 当前帧和上帧的 Hips、Spine、Head、Hands、Feet 局部姿态差。

* 每根重要骨骼的角速度变化。

* 根骨相对于 Actor 的局部位移变化。

* 固定相机下，重要骨骼在屏幕空间中移动了多少像素。

例如对某个骨骼：

\\Delta\\theta_b
=
2\\arccos\\left(
|\\mathbf q_{b,t}\\cdot\\mathbf q_{b,t-1}|
\\right)

这是单位四元数之间的最短旋转角差。

它可以用于找出真正发生大幅旋转的骨骼，但必须结合帧间隔、正常动作速度和相机视角判定，不能把所有高速挥刀都当成异常。

最终编辑器应该能在 Timeline 上标出发生较大姿态突变的帧，并允许逐帧查看切换前后的人物骨架。

### 六、你的 Cancel Window 应该怎样升级？

你原来的设计方向是对的：

* ActionData 自己有动作类别标签。

* 时间轴上配置允许被打断的区间。

* 每个窗口规定能够由哪些动作类别打断。

* Movement、Offense、Defense、Interact 等标签可以组合。

我建议保留它，并将其升级为数据驱动的 Action Cancel Policy。

### 6.1 Cancel Window 不应该由 Animancer 决定

Animancer 应当知道如何播放动画、如何过渡、如何派发视觉事件。

但能否取消攻击，还要考虑：

* 动作是否已经命中或完成不可撤销的效果。

* 是否有足够体力释放下一个动作。

* 角色是否被眩晕或处于霸体。

* 是否允许取消到闪避、连段、移动等动作。

* 玩家输入是否仍在缓冲时间内。

* 新动作是否满足优先级与资源条件。

这些属于战斗动作框架。

所以建议：

```text
Action Timeline
      │
      ▼
Cancel Window Query
      │
      ▼
Target Action Tags
      │
      ▼
Combat Rule Validation
      │
      ├── Rejected / Buffered
      │
      └── Accepted
             │
             ▼
       Action Transition
         ├── Gameplay 状态变更
         ├── MotionProfile 所有权转移
         └── Animation Transition Request
```

### 6.2 标签系统需要允许组合，但要定义清楚查询语义

建议分类：

```text
Action
├── Movement
│   ├── Walk
│   ├── Run
│   └── Sprint
├── Offense
│   ├── NormalAttack
│   ├── HeavyAttack
│   ├── Combo
│   └── Skill
├── Defense
│   ├── Dodge
│   ├── Block
│   └── Parry
├── Interact
└── Reaction
    ├── Hit
    ├── Knockback
    └── Knockdown
```

其中 `Reaction` 以及死亡、强制控制等状态，可能采用特殊强制打断规则，不应该和玩家主动操作的取消窗口混为一谈。

还要特别定义：

`None` 不等于 `Any`。

* `None`：没有动作类别。

* `Any`：明确匹配所有候选类别。

* `AnyOf`：匹配任一指定标签。

* `AllOf`：必须同时拥有指定标签。

* `Exclude`：明确排除部分目标。

例如一段攻击可以同时具有：

`Offense.NormalAttack` 和 `Offense.Melee`。

如果窗口允许 `Offense.Combo`，但不允许 `Offense.HeavyAttack`，就必须能够正确判断具体候选动作。

### 6.3 你的 0.7–1.0 取消区间应使用哪个时间？

我建议使用 ActionNormalized Time，而不是原始 ClipNormalized Time。

因为 Clip 可以替换、裁剪、调整速率；Gameplay 的取消规则不应该随着原始动画文件的结构改变而自动漂移。

示例：轻攻击的取消时间轴

示例：Movement 从 0.70 开始，Defense 从 0.60 开始，Combo 从 0.82 开始。窗口只是资格条件之一，其他资源和优先级检查仍然有效。

举个很现实的问题：

你把动作动画前 20% 裁剪掉了，但取消窗口原本设置在 Clip 的 70%。

如果取消窗口直接依赖 Clip 时间，裁剪之后它相对整个动作的位置就改变了。

而如果它定义在 Action 时间轴上，就可以让动画绑定自己处理 ClipTime 映射，Gameplay 规则仍保持稳定。

这才是让动画配置独立，而不是让 ActionData 与动画配置失去联系。

当然，如果作者明确希望某个取消窗口跟随实际的挥刀命中姿态变化，可以提供 Marker Binding，让 Gameplay 窗口关联到语义 Marker，例如 `Impact` 或 `RecoveryStart`，并在编辑器里显示映射结果，而不是简单共用一组数字。

### 第七轮：Animancer 8.0 的 Animation Events 与 TransitionLibrary 深度剖析

继续既定主线 · 本轮已检查上传包内的事件、Transition 和过渡库源码

这轮源码研究与刚才的 ActionData 专题高度相关，因此我把它们放在同一份架构报告中。

### 七、Animancer 的事件系统到底能替你做什么？

实际检查的核心文件：

| 源码文件                                    | 本轮确认的机制                   |
| --------------------------------------- | ------------------------- |
| AnimancerEvent.Sequence.cs              | 时间事件序列、命名事件和结束事件          |
| AnimancerEvent.Sequence.Serializable.cs | 归一化时间和回调的序列化              |
| AnimancerEvent.Dispatcher.cs            | 时间越过检测、循环、倒放及事件调度         |
| AnimancerState.Events.cs                | 状态事件所有权、共享和淡出期间事件策略       |
| ClipTransition.cs                       | Clip、开始时间、速度和事件配置         |
| TransitionLibrary.cs                    | 过渡配置查找与来源/目标关联            |
| TransitionModifierGroup.cs              | 按来源动作修改目标过渡的 FadeDuration |

### 7.1 Event Dispatcher 的机制很值得研究

它并不是简单比较：

```csharp
if (normalizedTime == eventTime)
    Invoke();
```

源码会记录上一次的动画时间，再判断本次播放是否越过事件时间点。

而且还处理：

* 循环动画跨越多个周期。

* 动画倒放。

* 时间被手动设置。

* 事件序列在运行时发生修改。

* 普通事件与结束事件具有不同语义。

`AnimancerEvent.Dispatcher.cs:103–152, 199–365` 可以确认这些机制。

有一个细节非常重要：当外部显式设置动画时间，Dispatcher 会使原有时间记录失效，在后续更新时重新建立基准，而不是无条件补发跳过的全部事件。

对于我们的 ActionTimeline，这个行为不能照搬成唯一规则。因为纯表现事件可以选择跳过，但攻击命中、资源扣除等 Gameplay 事务，需要自己的触发和去重语义。

### 7.2 End Event 不是“一次性 Action 完成事件”

Animancer 的 End Event 在越过结束时间后，可以持续触发，而不会自动停止动画。官方文档也明确说明必须由调用者决定何时停止或切换。kybernetik.com.au

所以自己的战斗系统绝不能写成：

```csharp
// 不建议作为唯一生命周期机制
animation.OnEnd += CompleteAction;
```

如果这样使用，很容易因为播放状态、循环和事件重入导致重复完成。

更合适的是让 ActionRuntime 持有自己的生命周期状态：

```text
ActionRuntime
├── CurrentProgress
├── HasCommitted
├── HasCompleted
├── HasBeenCancelled
├── AppliedEventIds
└── ExecutionId
```

`ExecutionId` 用来区分同一个 ActionData 的不同执行实例。

这对连续普攻、同一段动画重复播放以及技能高频取消非常重要。

### 7.3 动画淡出时，事件还会继续生效吗？

源码 `AnimancerState.Events.cs:229–242` 定义了：

`RaiseEventsDuringFadeOut`

默认值为 `false`。

也就是说，Animancer 已经考虑过“动画还在播放，但它正在淡出，因此未必应该继续触发事件”的问题。

不过这里我不建议直接把这个规则当作战斗系统的权威。

例如普通攻击已经命中，玩家开始移动取消：

* 旧攻击的视觉姿态可以淡出。

* 已产生的伤害不应被撤销。

* 尚未生效的后续攻击窗口应根据取消规则失效。

* 普通挥刀残影或音效可以按表现策略继续存在。

所以我们需要让事件至少分为：

| 轨道类型                  | 控制权威                    |
| --------------------- | ----------------------- |
| Animation Marker      | 动画播放与姿态系统               |
| Gameplay Commit / Hit | ActionRuntime           |
| Cancel Window         | Combat Action Resolver  |
| VFX / SFX Event       | 表现事件系统                  |
| Motion Window         | MotionProfile / KCC 协调层 |

动画事件可以是 Gameplay 的时间参考，但不应该是所有 Gameplay 事务的唯一执行者。

### 八、TransitionLibrary 对你的动作框架有什么价值？

我发现 Animancer 8.0 的 `TransitionLibrary` 和你需要的打断规则系统有一个非常值得借鉴、但不能混同的思想：

不同来源动作切向同一个目标动作，可以使用不同的动画过渡参数。

例如：

| From → To            | 动画过渡方案           |
| -------------------- | ---------------- |
| Idle → Attack        | 0.08 秒 CrossFade |
| Run → Attack         | 0.12 秒 CrossFade |
| Attack → Dodge       | 0.05 秒 CrossFade |
| Attack → HitReaction | 快速接管或特殊姿态修正      |

这些时间只是待实验的示例值。

源码 `TransitionModifierGroup.cs` 维护的是一套来源 Key 到 FadeDuration 的映射，`TransitionLibrary.GetFadeDuration()` 根据来源与目标找到对应值。

但请注意：

它不是 Gameplay Cancel Window 系统。

它解决的是“已经决定切换动画后，过渡时长应该是多少”，而不是“当前是否允许玩家取消攻击”。

### 8.1 我建议升级为更通用的 TransitionPolicyLibrary

Combat Action Resolver

允许或拒绝取消请求

Accepted Transition Request

From · To · 上下文 · 目标姿态

TransitionPolicyLibrary

Fade Duration

Transition Strategy

Entry Pose / StartTime

Layer / Mask Policy

Animation Runtime → PlayableGraph

这样将来就可以出现：

* Idle → Attack 采用短 CrossFade。

* Run → Attack 采用姿态惯性过渡。

* Turn → Attack 先协调角色朝向再过渡。

* Attack → Dodge 根据动作取消阶段采用不同 Fade。

* Jump → AerialAttack 采用专门的空中入口姿态。

这些都属于动画表达的技术策略，不会反过来修改 Gameplay 是否允许打断的判断。

### 九、这轮最值得冻结的设计原则

我建议将 ActionData 与动画系统的职责界限定义为：

| 责任                 | ActionData / Combat | Animation Plugin |
| ------------------ | ------------------- | ---------------- |
| 动作逻辑 Duration      | 权威                  | 读取               |
| 攻速、Buff、动作速率规则     | 权威                  | 接收有效速率           |
| 原始 AnimationClip   | 引用绑定                | 管理播放和采样          |
| Clip 裁剪、速度匹配       | 可配置绑定               | 执行及可视化           |
| 动作取消是否合法           | 权威                  | 接收结果             |
| 打断后的姿态过渡           | 提供需求                | 权威               |
| MotionProfile 三轴位移 | Motion/KCC 权威       | 同步播放进度           |
| 命中与伤害结算            | 权威                  | 可发送表现 Marker     |
| 姿态连续性与瞬闪诊断         | 触发动作切换              | 负责测量和修正          |

这里我还建议建立一个统一的编辑器，但不需要把底层数据全部合并。

例如在 `ActionData` Inspector 内点击 Edit Animation，进入统一 Action Timeline：

```text
Action Timeline
│
├── Gameplay
│   ├── Action Duration
│   ├── Startup / Active / Recovery
│   ├── Cancel Windows
│   └── Commit / Hit
│
├── Animation
│   ├── Source Clip + Trim
│   ├── Fit / Rate / TimeWarp
│   ├── Fade / Transition Policy
│   └── Preview / Pose Diagnostics
│
├── Motion
│   ├── X / Y / Z Curves
│   ├── Distance Scale
│   └── KCC Motion Policy
│
└── Presentation
    ├── VFX
    ├── SFX
    ├── Camera
    └── HitStop
```

一个编辑器统一观察，多套数据对象各自负责。

这能够满足你现在提出的“动画配置独立操作、互不干扰”，同时让动作作者仍然可以看到动画、命中、移动和取消窗口在时间上的关联。

### 十、本轮新增的七项 ADR

| 编号      | 设计命题                                | 初步决定                                |
| ------- | ----------------------------------- | ----------------------------------- |
| ADR-033 | ActionData 与 AnimationBinding 关系    | 内嵌配置优先，按需资产化                        |
| ADR-034 | Duration、ClipRange、Speed 和 TimeWarp | 独立字段，显式时间映射                         |
| ADR-035 | 攻速与 MotionProfile 位移成长              | 动作速率与距离倍率分离                         |
| ADR-036 | Cancel Window、标签和优先级                | Gameplay 统一判定                       |
| ADR-037 | 动作取消与旧动画淡出                          | Gameplay/Presentation/Motion 生命周期分离 |
| ADR-038 | TransitionLibrary 的职责               | 只处理获准切换后的视觉过渡                       |
| ADR-039 | 事件补发、重复与时间跳转                        | 独立事件语义与执行实例去重                       |

这些是待原型验证的架构决定。我还没有读取到你现有 `ActionDataSO` 的完整实际 C# 实现，因此以上设计是根据你描述的字段与行为提出的，不能当作已经完成的旧代码迁移映射。

### 十一、完整专题 + 第七轮报告

已经将本次论述整理成一份 Markdown 技术文档，包括时间公式、数据职责、动画与位移缩放、LoL 公开机制及工程假设、CancelWindow 标签设计、第七轮 Animancer 源码定位、实验验收清单和七项 ADR。

专题 03 + 第七轮：Action Timeline、攻速、取消与动画事件

Markdown · 源码证据、数学定义、架构草案、16 项测试案例

下载完整技术评审报告

### 下一步回到主线

第七轮的静态源码研究与架构评审已完成，尚未进行 Unity 运行时实验。

按计划，下一轮应是 第八轮：Root Motion / MotionProfile / KCC 与统一时间系统。

这轮我建议重点研究你的 X/Y/Z 累计位移曲线、动作时间加速与取消后的运动中止、动画根骨偏移和 Actor 实际位移之间的关系，以及如何用可视化工具同时诊断动画滑步、位移超调和姿态跳闪。

本次最重要的架构结论是：ActionData 依然应该是动作语义和战斗规则的核心；AnimationBinding 管理这个动作如何呈现，MotionProfile 管理这个动作如何移动，而 Animation Runtime 必须负责让这些表现按正确的时间平滑连接。

这比把所有内容合并成一个巨大的 ActionData，或者反过来把 Gameplay 规则全塞进动画插件，都更利于你长期维护并最终将动画插件独立商业化。

