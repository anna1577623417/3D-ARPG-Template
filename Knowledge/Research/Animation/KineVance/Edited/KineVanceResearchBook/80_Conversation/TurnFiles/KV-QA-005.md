---
uid: "KV-QA-005"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 1519
source_line_end: 2187
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-005 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：1519–2187。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：
	先继续进行8.0pro源码剖析，适当引入CrossFade 与 Inertialization 的具体数学原理，以及如何在 Unity PlayableGraph 中实现与中断。这会直接关系到我们自己的动画插件是否能够获得真正自然的动作衔接。
	A
思考了 8m 32s

### Animancer Pro 8.0 源码深度剖析 · 第三轮

主题：CrossFade 数学机制、连续中断、Inertialization 与 Unity PlayableGraph 设计

这次继续从你上传的 Animancer Pro 8.0.0 原始 Package 出发，深入研究动画过渡的实际实现，并为我们未来的 Unity 6 动画插件提出独立设计方案。

先给出源码检查中最重要的结论：

* Animancer 8.0 的常规 CrossFade，本质上是多个动画节点的权重插值，而不是直接对每根骨骼的姿态做插值。 骨骼姿态的采样与融合交给 Unity Playables。

* 连续中断时，它会重新读取当前动画节点的权重，建立新的 FadeGroup。 因此 A→B 尚未完成时可以继续向 C 融合，并保留 A、B 的剩余贡献。

* FadeGroup 处理的是权重随时间的变化，不是骨骼运动惯性。 在本次检查的核心过渡实现中，没有发现它对每根骨骼进行角速度估算和惯性修正的机制。

* Animancer 已经存在可插入 Animation C# Job 的扩展点。 因此从 Unity Playables 的能力来看，构建独立的姿态惯性处理器是可行的研究方向，不必重写整个动画采样系统。

还有一个容易忽略的事实：Animancer 8.0 对 CrossFade 已经实现了大量优化和边界处理。我们的目标不应只是把现有算法改写一遍，而是判断哪些设计已经足够成熟、哪些限制值得通过新架构解决。

### 一、先看真正的 CrossFade 源码调用链

我在源码中确认了以下关键文件：

| 源码文件                     | 实际职责                    |
| ------------------------ | ----------------------- |
| AnimancerLayer.cs        | 接收播放请求，决定是否淡入淡出         |
| FadeMode.cs              | 定义过渡速度、时长、从头播放等策略       |
| FadeGroup.cs             | 管理一组动画节点的过渡进度和权重        |
| NodeWeight.cs            | 保存动画节点及其开始过渡时的权重        |
| AnimancerNode.cs         | 维护节点权重、状态及 FadeGroup 关联 |
| AnimancerGraph.cs        | 管理 PlayableGraph 及更新调度  |
| UpdatableListPlayable.cs | 将自定义更新逻辑接入 Graph 的执行过程  |

### 1.1 玩家发起一次 CrossFade 时发生什么？

以 `AnimancerLayer.Play(state, fadeDuration, mode)` 为入口，主要过程是：

Play(Attack, 0.25s)

动画播放请求

EvaluateFadeMode

处理过渡时长、速度及 FromStart

判断是否需要创建新的 Fade

已在以更快速度淡入时，可以保持现有过渡

FadeGroup.SetNodes

记录 FadeIn、FadeOut 列表与起始权重

FadeGroup.StartFade

注册 PreUpdate，开始时间推进

每帧更新权重 → Unity 动画混合 → 输出姿态

对应源码位置：

* `AnimancerLayer.cs:951–1005`

* `AnimancerLayer.cs:1010–1045`

* `FadeGroup.cs:147–225`

* `FadeGroup.cs:272–368`

### 1.2 FadeGroup 的数学本质

假设新目标动画为 C，它的起始权重是 ，目标权重为 。

过渡归一化进度：

u=\\operatorname{clamp}\\left(\\frac{t}{T},0,1\\right)

其中 是过渡持续时间， 是经过时间。

假设采用默认线性进度，C 的权重：

\\boxed{w_C(u)=(1-u)w_{C0}+u\\,w_{CT}}

其他要淡出的动画 ，各自从记录的起始权重衰减到 0：

\\boxed{w_i(u)=(1-u)w_{i0}}

这两个公式就是我在 `FadeGroup.ApplyWeights()` 中确认的主要计算关系。Animancer 使用 Unity 的 `Mathf.LerpUnclamped` 完成目标节点插值，对淡出节点则应用剩余比例。

如果启用了自定义 Easing，则用 替代原来的 。

例如 SmoothStep：

f(u)=3u^2-2u^3

这样改变的是权重曲线形状，而不是直接改变动画片段内部的骨骼运动曲线。

特别注意： 上面写出的 是用于教学的有效过渡时长。实际代码还有 `FixedSpeed`、`FixedDuration`、归一化模式，以及父节点速度对进度的影响；不能认为所有 FadeMode 都严格按照传入的秒数完成。

### 二、连续中断：A → B → C 究竟怎样工作？

先把问题具体化：

角色从站立 A 向奔跑 B 过渡，尚未完成就开始攻击 C。

假设切换到 C 的瞬间，已有权重为：

w_A=0.3,\\qquad w_B=0.7,\\qquad w_C=0

如果新的过渡耗时 0.25 秒，且使用线性权重插值，那么可以得到：

交互式权重模拟

125 ms / 250 ms

A · 站立

15.0%

B · 奔跑

35.0%

C · 攻击

50.0%

切换 C 的瞬间C 完全接管

这是一组满足总权重为 1 的理想化示例，不代表所有 FadeMode 的实际耗时与归一化行为。

现在可以准确理解：

Animancer 没有把 A+B 计算出来的那一帧姿态保存成一个新的动画，而是继续让 A、B、C 三个播放实例参与混合，同时改变它们的权重。

并且 A、B 本身通常仍在推进播放时间。

### 2.1 新过渡是否会取消旧过渡？

会，但需要准确理解“取消”。

源码中的关键关系是：

* `AnimancerNode.FadeGroup`：节点当前所属的过渡组。

* `NodeWeight.StartingWeight`：参与这次过渡时记录的起始权重。

* `FadeGroup.SetNodes()`：建立新的淡入、淡出节点集合。

* `AnimancerLayer.GetFade()`：在满足条件时清理并复用现有过渡组，否则从对象池取得一个过渡组。

* `FadeGroup.Cancel()`：取消过渡调度并释放过渡组。

因此旧的过渡控制任务可以被取消或替换，但旧的动画播放实例不一定马上被停止。

这是两个完全不同的生命周期：

| 对象            | A→B 被 C 中断后   |
| ------------- | ------------- |
| A 的动画状态       | 可能继续以剩余权重参与混合 |
| B 的动画状态       | 可能继续以剩余权重参与混合 |
| 原来的 Fade 控制过程 | 被替换、清理或结束     |
| 新的 Fade 控制过程  | 根据当前权重重新建立    |
| C 的动画状态       | 开始或继续向目标权重变化  |

这里还存在一个特殊处理：如果目标状态已经在以更短的剩余时间淡入，Animancer 可能保留原过渡，而不是无条件重新启动。

对应 `AnimancerLayer.IsAlreadyFadingIn()`，源码位置 `1010–1025`。

这能避免游戏逻辑每帧重复请求同一动画时，不断重置过渡进度。

### 2.2 过渡进行时，A、B 是否还在消耗动画采样开销？

一般仍然可能消耗。

只要旧状态继续参与 Graph 混合，就可能需要采样它们在当前时间的动画姿态。

所以一次：

```text
A → B → C → D → E
```

如果每次过渡都很快被打断，就可能暂时保留多个正在淡出的动画实例。

Animancer 在完成 Fade 后，会停止或断开不再需要的状态；是否保持连接受 `KeepChildrenConnected` 等设置影响。

源码位置：`FadeGroup.cs:296–323`、`AnimancerState.cs:513–534`。

这也是为什么我们需要研究姿态惯性技术：在适合的实现中，它允许从历史输出姿态向新动画过渡，而不必在整个过渡期间持续采样所有旧 Clip。

不过究竟能节约多少 CPU，要实际测量，不能只根据概念推断。

### 三、CrossFade 为什么仍然可能产生抽搐？

核心问题是：

权重连续，不代表姿态的一阶导数连续。

我们先考虑简单的一维骨骼角度。

例如手臂摆动角度：

\\theta_A(t),\\quad \\theta_B(t)

使用线性权重进行概念推导：

\\theta(t)=(1-w(t))\\theta_A(t)+w(t)\\theta_B(t)

对时间求导：

\\boxed{
\\dot{\\theta}(t)
=
(1-w)\\dot{\\theta}_A
+w\\dot{\\theta}_B
+\\dot{w}(\\theta_B-\\theta_A)
}

注意最后这一项：

\\dot{w}(\\theta_B-\\theta_A)

它说明了一个很重要的事实：

过渡的速度不仅取决于两个动画本身的运动速度，也取决于混合权重变化的速度，以及两段动画当前姿态的差距。

假设：

* A 中手臂为 0°。

* B 中手臂为 90°。

* 两个动作本身暂时不动。

* 0.1 秒内从 A 完全过渡到 B。

那么在线性角度模型下：

\\dot{w}=10/s\\dot{\\theta}=10\\times90^\\circ=900^\\circ/s

即使使用了 CrossFade，手臂仍然可能显得突然甩过去。

而如果游戏逻辑此时又打断 B、改为 C，权重变化率再次发生突变，关节速度就可能骤然变化。

上述是单轴角度的教学模型。真实骨骼旋转使用四元数及对应的混合规则，不能直接套用普通角度的线性加法；但“姿态差异 + 权重变化率会影响视觉运动”的结论依然成立。

### 3.1 SmoothStep 能否彻底解决？

不能。

SmoothStep 在起点与终点具有零斜率，因此能够改善两段静态姿态之间过渡的起止速度。

但是如果你在运动中间突然启动新过渡，其初始权重导数被设为零，并不代表原有手臂角速度自然延续。

换句话说：

* SmoothStep 约束的是权重曲线的导数。

* Inertialization 尝试处理的是最终骨骼姿态的历史运动及其连续性。

这是两种不同层面的平滑。

### 四、Inertialization：数学上如何保留运动惯性？

这一部分开始引入外部动画技术研究，不属于 Animancer 8.0 FadeGroup 的已确认实现。

很重要的参考资料是 David Bollo 在 GDC 2018 分享的 [High Performance Animation Transitions in Gears of War](https://cdn.gearsofwar.com/thecoalition/publications/GDC%202018%20-%20Inertialization%20-%20High%20Performance%20Animation%20Transitions%20in%20Gears%20of%20War.pdf?utm_source=chatgpt.com)。

![Creating Looping Animations from Motion Capture](https://images.openai.com/static-rsc-4/zrIsylz7B3G_oe69mVS-UBs099f2NRcY7rk32zU7ehmlSWvCb1b--DMmXbnNoyRO9xsTu5u3kQ4glbCwzHgCOhBx6gqF4QV0IuIysaxH0XZFdcmi-qCDw_Tnfkf9PA5iJIlkHtiFRZUxdv5s3dkqt5P8zgwcDmTHr5rMVSqd8lkRkozglaVDx17rrVfSUJlv?purpose=fullsize)

### 4.1 与 CrossFade 的根本区别

CrossFade 是：

P_{\\text{final}}=\\operatorname{Blend}(P_A,P_C,w)

而姿态偏差式惯性过渡可以理解为：

\\boxed{P_{\\text{final}}=P_C\\oplus\\Delta P(t)}

其中：

* ：新动画 C 在当前时刻的目标姿态。

* ：为了继承旧姿态及其运动趋势而施加的修正。

* ：依据位置或旋转类型执行的正确姿态组合操作。

随着时间推进：

\\Delta P(t)\\longrightarrow 0

最终只剩下 C 自身的姿态。

这样我们就不一定需要每帧继续计算完整的旧动画姿态，而是利用切换时保存的历史运动信息来生成过渡修正。Epic Developer Community +1

### 4.2 第一版可以使用三次 Hermite

先从单根骨骼的局部位置开始。

假设：

* 旧动画输出位置为 。

* 新动画目标位置为 。

* 旧输出与新目标的位置差为 。

* 旧输出与新目标的速度差为 。

* 希望在 秒后完全接入 C。

我们要求偏差函数 满足：

x(0)=x_0,\\qquad x'(0)=v_0x(T)=0,\\qquad x'(T)=0

也就是：

过渡开始时保留位置和速度偏差，过渡结束时两者都归零。

令归一化时间 ，可以用三次 Hermite 构造：

\\boxed{
x(t)=(2u^3-3u^2+1)x_0
+(u^3-2u^2+u)Tv_0
}

这很重要，因为它不是简单地给位置差乘一个 SmoothStep。

它多了一项：

(u^3-2u^2+u)Tv_0

用于考虑初始速度。

例如一个手臂正在快速挥动，在突然切换新动画时，系统可以在短暂的过渡区间内继续保留相应的运动趋势，而不是只按照位置差做插值。

这不保证任何情况下都不抽搐，但它比单纯依赖权重曲线多考虑了一个关键量：原有运动速度。

### 4.3 商业级候选：五次多项式

三次 Hermite 可以约束位置和速度，但无法同时任意约束两端的加速度。

GDC 2018 的公开技术分享展示了五次多项式：

\\boxed{
x(t)=At^5+Bt^4+Ct^3+\\frac{a_0}{2}t^2+v_0t+x_0
}

其中 是初始加速度。

在结束时间 要求：

x(T)=0,\\qquad x'(T)=0,\\qquad x''(T)=0

解出：

A=-\\frac{a_0T^2+6v_0T+12x_0}{2T^5}B=\\frac{3a_0T^2+16v_0T+30x_0}{2T^4}C=-\\frac{3a_0T^2+12v_0T+20x_0}{2T^3}

这样就能构造一个具有明确位置、速度、加速度边界条件的偏差衰减函数。GDC 资料也讨论了过冲与过渡时长限制问题。cdn.gearsofwar.com

但五次多项式绝不是越复杂越好。高速度、极短过渡时间或不准确的历史数据，反而可能产生明显过冲。

我的建议是先用三次 Hermite 建立数学正确性和测试体系，再决定是否引入五次方案及动态时长限制。

### 4.4 骨骼旋转不能简单做 Vector3 差值

这是未来实现时最容易出现数学错误的地方之一。

骨骼通常以 Quaternion 表达局部旋转。

设：

* ：切换前最终可见的骨骼局部旋转。

* ：新动画 C 当前目标旋转。

采用左乘旋转修正的约定，可以计算：

q_\\Delta=q_{\\text{old}}q_C^{-1}

再把四元数映射到旋转向量空间：

r_0=\\log(q_\\Delta)

对旋转向量进行惯性衰减，得到 ，最后重建：

\\boxed{
q_{\\text{final}}(t)=\\exp(r(t))q_C(t)
}

这里的 `log` 和 `exp` 是旋转空间的对数、指数映射，不是普通数值取对数或指数。

还必须处理四元数正负等价、最短旋转路径、接近 180° 的旋转、骨骼局部坐标空间与角速度估算。

这部分我建议交给专门的 Animation Math Agent 审核，不应让普通业务代码生成任务顺手实现。

### 五、如何在 Unity PlayableGraph 中实现？

这一部分非常关键。

因为 Unity 本身提供了 Animation C# Jobs，我们不必重新编写 AnimationClip 采样器或骨骼动画混合器。

Unity 6 文档确认，`AnimationScriptPlayable` 可以在 Graph 动画处理阶段调用 `IAnimationJob`，访问和修改 `AnimationStream`。骨骼可通过 `TransformStreamHandle` 进行绑定和操作。Unity Docs +1

### 5.1 我建议的新 Graph 结构

Animation Source Layer

AnimationClipPlayable / BlendSpace / State

A

Clip

B

Clip

C

Clip

Animation Mixer

基础姿态采样和权重混合

Inertialization Processor

读取新目标姿态，应用历史姿态修正

Pose Processing / IK

瞄准、手部约束、脚部落地修正等

AnimationPlayableOutput → Animator

输出最终骨骼姿态

这是一种可扩展的候选架构，而不是已经验证的最终 Graph 拓扑。

尤其要注意：姿态历史缓存放在 IK 之前还是之后，会影响下一次中断时系统认为“旧姿态”是什么。Root Motion 的处理也需要单独设计。

### 5.2 Playables API 是否支持这种插入方式？

支持基本的图连接能力。

而且 Animancer 8.0 自己已经提供了：

`AnimancerGraph.InsertOutputJob<T>()`

源码位置：`AnimancerGraph.cs:537–562`。

它会创建一个 `AnimationScriptPlayable`，将它接到现有输出链路上，使自定义 Job 有机会处理最终输出前的动画数据。

我们独立开发时可以直接使用 Unity 官方 Playables API，按照自己的管线顺序建立 Graph。

概念性示例：

```csharp

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

// 假定 graph、mixer、output 已创建。
// InertializationJob 是我们自行设计的 IAnimationJob。
var inertial = AnimationScriptPlayable.Create(
    graph,
    new InertializationJob(),
    1
);

graph.Connect(mixer, 0, inertial, 0);
inertial.SetInputWeight(0, 1f);

output.SetSourcePlayable(inertial);
```

这段代码仅展示连接方式，不是完整可编译的惯性动画系统。`InertializationJob` 还需要自行实现，并管理骨骼 Handle、历史姿态和过渡参数。

真正的难点不是把 Job 接到 Graph 上，而是下面三个问题：

* 如何可靠地获取前两帧最终姿态？

* 怎样在播放目标动画 C 的同时获得 C 当前的目标姿态？

* 怎样在第二次、第三次中断时保持最终输出连续？

这些问题决定了整个方案是否实用。

### 六、最难的问题：惯性过渡过程中再次中断

假设：

```text
Idle A
  ↓  开始惯性过渡
Run B
  ↓  过渡完成前发生攻击
Attack C
  ↓  过渡完成前又发生闪避
Dodge D
```

不能每中断一次就简单叠加一个新的 Inertialization Job。

否则它可能形成多层残留修正，增加计算成本，也让最终姿态越来越难解释。

### 6.1 推荐的重基准机制：Rebase

核心思想是：

每次发生新的中断，都以角色当前最终输出的姿态与运动速度为新起点，重新构造一次惯性衰减。

例如 B→C 的中途切换到 D：

* 获取上一阶段实际输出的骨骼姿态 。

* 从连续的历史姿态中估算骨骼速度 。

* 读取新目标 D 的当前姿态 ，必要时估计其目标速度。

* 建立新的位置、旋转和速度差异。

* 终止或替换上一组惯性参数。

* 使用同一个惯性处理器向 D 过渡。

于是新过渡的起点是之前实际显示出来的姿态，而不是裸 B、裸 C 或最早的 A。

连续中断的推荐数据流

最终输出历史

Pose\[t−2\] · Pose\[t−1\] · DeltaTime

旧运动

位置、旋转、速度

新目标 D

目标姿态与速度

Rebase

重新计算初始偏差和速度参数

复用一个 Inertialization Processor

这里有两个尚未解决的技术难点：

第一，目标动画当前姿态的采样时机。 如果请求发生在 Unity `Update` 中，但 Graph 尚未 Evaluate，我们不能假设能够立刻得到本帧完整的目标姿态。应建立一个等待动画求值的 Pending Transition 阶段。

第二，历史速度必须来自定义明确的姿态输出阶段。 比如历史来自 IK 前，而新起点使用 IK 后的姿态，就可能出现坐标和运动语义不一致。

我建议将这两项列为新架构的 P0 技术实验。

### 七、源码里额外发现的一项值得验证的问题

这一项是本次继续审查的新发现。

Animancer 的 `FadeMode` 有：

* `FixedSpeed`

* `FixedDuration`

* `FromStart`

* `NormalizedSpeed`

* `NormalizedDuration`

* `NormalizedFromStart`

其中 `FixedSpeed` 与 `FixedDuration` 的语义应该特别关注。

查看：

`AnimancerLayer.cs:1190–1251`

以及：

`FadeGroup.cs:272–291, 347–368`

发现8.0.0 源码中的速度参数计算，与 `FadeMode.cs` 中关于非零起始权重的示例说明，按静态公式推导可能存在不一致。

例如一个动画已经有 0.5 权重，希望在传入的 0.25 秒过渡时长下达到 1：

| 模式            | 按已检查源码计算的 Fade 完成时间 | 源码注释表达的预期 |
| ------------- | ------------------- | --------- |
| FixedSpeed    | 0.25 秒              | 0.125 秒   |
| FixedDuration | 0.50 秒              | 0.25 秒    |

这份对比基于最简单的状态：父级有效速度为 1、没有缓动、没有复用已有过渡、目标状态初始权重为 0.5。

目前不能据此断言 Animancer 有 Bug。 因为我们还没有在 Unity 中测量完整的实际执行路径。但它是一个足够明确、可以单独复现的源码级疑点。

我建议在 Animation Lab 中将它作为首批自动化测试。

这也是阅读源码的真正价值之一：不仅知道功能存在，还能用数学和实际行为验证 API 是否符合其声明的语义。

### 八、我们的插件是否应该同时拥有 CrossFade 和 Inertialization？

我的建议是：应该，而且必须让它们可以独立使用。

| 维度           | CrossFade  | Inertialization |
| ------------ | ---------- | --------------- |
| 基本机制         | 混合多个动画姿态   | 在目标姿态上应用衰减修正    |
| 旧动画持续采样      | 通常需要       | 某些实现可不再需要       |
| 位置连续性        | 常见情况下可实现   | 设计目标之一          |
| 速度连续性        | 不自动保证      | 可显式约束           |
| 数学难度         | 中等         | 较高              |
| 反复中断         | 需要管理多个播放权重 | 需要正确重基准         |
| IK / Mask 集成 | 相对直接       | 需定义姿态处理阶段       |
| 性能优势         | 取决于采样数量    | 取决于骨骼数和 Job 成本  |

还可以研究第三种方法：Dead Blending，它通过外推旧动画运动，再与目标动画融合；UE 已将其作为另一种惯性过渡方案提供。Epic Developer Community

### 对于 ARPG，我初步建议

普通 Idle→Walk、Walk→Run，以及需要长期同时保留多个动画的运动混合，优先使用 CrossFade 或 BlendSpace。

攻击取消、闪避中断、快速换姿态、部分反应动作，可以优先实验 Inertialization。

但这不是固定规则。某些攻击动作需要明确的起手姿态和武器轨迹，使用惯性衰减反而可能使刀路偏离预期。这时必须让动作作者指定过渡模式。

更进一步的现代化，不是让系统自动套用一种“最先进”的算法，而是让编辑器能显示不同过渡算法的姿态、角速度、消耗和结果，帮助开发者做选择。

### 九、接下来的实际开发决策

基于第三轮源码审查，我建议把开发分为四个可验证里程碑。

| 实验     | 要解决的问题           | 验收结果                |
| ------ | ---------------- | ------------------- |
| EXP-01 | 多动画 CrossFade 中断 | 权重变化、活动节点和姿态输出可视化   |
| EXP-02 | FadeMode 行为      | 六种模式的实际完成时间及重复请求处理  |
| EXP-03 | 单骨骼惯性过渡          | 验证位置、角速度与衰减函数       |
| EXP-04 | 完整骨架反复中断         | A→B→C→D 重基准，无明显姿态跳变 |

其中 EXP-03 我建议首先只处理骨骼局部旋转，使用一个固定角色和三段对比动画。

不要一开始就把 IK、Root Motion、KCC、Animation Layers、BlendSpace 全部塞进实验，否则很难知道最终问题来自哪个环节。

等基本数学和处理顺序验证完成，再推进多骨骼、Mask、IK 和根运动处理。

### 十、完整技术评审报告

我已经把本轮对 8.0.0 原始源码的定位、数学推导、架构候选、中断机制、源码疑点和十项实验整理成独立 Markdown 文件。

Animancer v8.0 第三轮技术评审

CrossFade / Inertialization / PlayableGraph / Rebase / ADR / 实验规划

下载完整 Markdown 技术报告

本轮结论： Animancer 8.0 已经提供了值得借鉴的权重过渡管理机制，而我们未来真正有机会提升动画衔接表现的方向，是建立独立的姿态历史、速度估计与可中断的 Inertialization 管线。

但我暂时不会决定“用惯性过渡替代 CrossFade”。下一轮应先实现 Animation Lab 的最小实验，对比数学连续性、视觉质量、采样开销和连续中断行为，再冻结最终技术方案。

本次已经完成源码静态分析与外部技术资料核验；尚未在 Unity 中实际运行或测量，也未启动多智能体代码开发。

