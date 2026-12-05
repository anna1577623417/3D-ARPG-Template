---
uid: "KV-QA-007"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 2809
source_line_end: 3770
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-007 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：2809–3770。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：
	Animancer或者这类工具能否很好的搭建动画分层，例如蓄力的同时向前走跑，松开时无法移动此时整体身体完全按蓄力攻击播放  
还有步态和脚相位问题，例如左脚落地并进入idle，我希望采用左脚稍息的idle，右脚落地则取idle镜像。  
同理还有walk-end-idle，左脚落地就用左脚支撑右脚前放缓存【如果描述不过合理请指出，总之要调整步态脚步问题】  
还有跑速与角色步调问题，之前做过步调匹配，不过我完全看不出来角色是否是在跑步过程滑步了。就是跑步动画与跑步产生的位移不匹配的问题

还有就是闪白动画（硬过渡）和原地转向和pivot问题

Walk与run的播放速度与位移速度，以及以上两个速度在walk与run的比例问题，还有就是sprin与run状态的设计问题（此处似乎不是纯工具问题，不过可以提到工具该提供怎样的帮助而不是越界干扰状态机和属性设计）

在之前的拆解和深挖源码到基础上适当的单开一篇这样的讲解，之后继续按照规划大纲进行

	A：
	思考了 13m 56s

### Animancer Pro 8.0 专题研究 01

### 从蓄力移动到脚步相位：构建自然、可控的 3D 角色 Locomotion

源码研究补充篇 · 动画分层 / 步态同步 / 起停衔接 / 速度匹配 / Pivot / Turn in Place

你列举的这些问题非常有价值，因为它们已经不属于简单的“播放动画、设置 CrossFade”，而是进入了\*\*高级角色运动动画系统（Advanced Character Locomotion）\*\*的核心。

先回答最关键的问题：

Animancer Pro 8.0 能很好地完成蓄力与移动的分层、全身动作接管、基础 Walk/Run 混合和动画时间同步，但它不会自动解决脚步落地选择、Walk→Stop→Idle、滑步消除、急转 Pivot 和真实步态相位匹配。

这些能力需要在动画播放器上面构建更专业的 Locomotion 系统。值得注意的是，Animancer 官方也明确区分普通 Mixer 的归一化时间同步与真正的 Foot Phase Synchronization。kybernetik.com.au +1

为了避免继续陷入“一发现动作不自然就增加一个特殊判断”，我建议将你的全部问题归纳成五个相互关联、但不能混为一谈的技术层次：

自然角色运动的五层模型

Gameplay Intent

蓄力 / 释放 / 闪避 / 允许移动 / 奔跑意图

Locomotion Selection

Idle / Start / Walk / Run / Sprint / Stop / Pivot

Animation Composition

BlendSpace · CrossFade · Layer · Mask · Phase

Motion Coordination

移动速度 · Root Motion · KCC · 步长匹配

Pose Correction

Foot Lock · IK · Stride Warping · Orientation Warping

这五层不是五个固定的 `MonoBehaviour`，而是五组应当独立定义契约的职责。

### 一、蓄力时能移动，释放时完全由攻击接管身体

这是比较典型的 Dynamic Layering（动态动画分层）+ Full-Body Override（全身覆盖） 场景。

![『テイルズ オブ アライズ』体験版の評価とプレイレビュー！ - ゲームウィズ](https://images.openai.com/static-rsc-4/PipxDGzSQ0eSyR1X_B_eTj6TjX9k8YGkoWN6HF300ffNbfTHyPzaheLa81BeVzU-RvLmn8oetb_euN4s28tLverJuZmTpLbQg-RJLsbmTokmiNseL4u215Txhjt0HETAfQQEOZYwMBKQ_bH0Ek3RgkGxdzMdrmVFLrZnLYniW_3UhKqSLbwd2f61Geqi5BU3?purpose=fullsize)

阶段 A：移动中蓄力

下半身跑步，上半身维持蓄力姿态。

![Morbid Metal Demo on Steam](https://images.openai.com/static-rsc-4/XoFWHOoSIHbOLeiTU1tbu9xyJChEJJtD8ZthuciHZHxT4aID1Z4I2ZV6JOWUxGhvBC_O9eRpAiCFiHk46VRgFRwNEI9kkhw-HzBszdkck6fwGBoimbA58euh0e7U-B_7VOidXvO0AYYaBh_u_AnvUv-yy_m3_JGsdV1clgrAyBxkCN44torgKqxKCQN6KHHW?purpose=fullsize)

阶段 B：释放重攻击

攻击动画接管骨盆、腿部、躯干和手臂。

以上是场景概念参考，不代表 Animancer 官方效果或实际测试截图。

### 1.1 Animancer 8.0 本身能不能做到？

能，而且这次在你上传的 Package 里，找到了非常直接的实例。

`Samples~/04 Layers/02 Dynamic Layers/LayeredAnimationManager.cs`

它通过两个 `AnimancerLayer` 管理基础动作和 Action。需要让动作控制全身时，会将 Action 对应的动画状态在 Base Layer 上另行播放，并对齐两者的播放时间。

关键源码位置：

* `LayeredAnimationManager.cs:39–46`：建立基础层和 Action 层，并设置 AvatarMask。

* `LayeredAnimationManager.cs:50–81`：根据条件决定 Action 是否控制全身。

* `LayeredAnimationManager.cs:85–88`：结束 Action Layer 的影响。

官方还有对应的 [Dynamic Layers 示例](https://kybernetik.com.au/animancer/docs/samples/layers/dynamic/?utm_source=chatgpt.com)。04-02 Dynamic Layers

也就是说，动态从局部动画转为全身动画，不需要发明全新的动画引擎。

### 1.2 你的蓄力系统应该怎样设计？

我建议你不要简单地将 `ActionLayer.Weight` 从 1 调成 0，然后在基础层直接播放攻击。

更好的思路是明确区分三个动作阶段：

| 阶段             | 下半身        | 上半身       | 移动权限    |
| -------------- | ---------- | --------- | ------- |
| Charge Enter   | Locomotion | 蓄力进入动画    | 根据战斗规则  |
| Charge Hold    | Walk/Run   | 蓄力循环/持续姿态 | 允许移动    |
| Charge Release | 攻击全身动画     | 攻击全身动画    | 由战斗系统限制 |

注意，释放重攻击时，不允许继续接受移动输入，与角色实际速度必须瞬间归零不是一回事。

玩家不能再控制方向，不代表已有速度、重力、碰撞响应或攻击自带位移全部消失。

对于 ARPG，我会倾向于让战斗系统决定移动权限，而 KCC 决定如何处理已有速度。

### 1.3 动态骨骼覆盖应该怎样变化？

蓄力期间：

P_{\\text{final}}=
\\operatorname{LayerBlend}
(P_{\\text{Locomotion}},P_{\\text{Charge}},M)

其中 是骨骼 Mask。

可以为不同骨骼设置不同权重：

| 骨骼区域 | 蓄力期间 | 释放攻击 |
| ---- | ---- | ---- |
| 双腿   | 0%   | 100% |
| 骨盆   | 0%   | 100% |
| 腰部   | 25%  | 100% |
| 上脊柱  | 80%  | 100% |
| 双臂   | 100% | 100% |

这里的百分比表示 Action 对对应骨骼的影响程度，而非播放进度。

我们的目标是：

释放时让下半身逐步从 Locomotion 转为 Attack，但上半身尽量继承已有蓄力姿态，不发生突然跳变。

这可以通过动态 Weighted Mask 或全身动作播放实例的协调来实现。

Animancer Pro 8.0 的 `WeightedMaskLayers` 已支持逐骨骼权重及权重组渐变，但官方文档说明它当前只支持 Override，不支持 Additive。kybernetik.com.au +1

### 1.4 对我们独立插件的选型建议

优先支持两种模式：

方案 A：双层接管

* Base Layer 从 Locomotion CrossFade 到 FullBody Attack。

* Upper Layer 保留 Charge/Release 上半身动作。

* 随着 Base 进入攻击姿态，逐步降低 Upper 的覆盖权重。

* 需要保证 Base 与 Upper 使用一致或兼容的攻击动画时间。

优点是能复用 Unity `AnimationLayerMixerPlayable`，实现相对简单。

方案 B：骨骼 Mask 渐变

* 同一个 Action 姿态从上半身覆盖逐步扩展至全身。

* 在过渡期间对骨盆、双腿分别调节权重。

* 不必仅靠一个统一的 Layer Weight 控制全身。

优点是表达能力更强，特别适合你这种复杂攻击前摇、蓄力、取消窗口和全身释放场景。

我的倾向是 A 作为默认实现，B 作为高级 Authoring 能力。

这也为后续与 Inertialization 结合创造条件：当 Charge → Release 姿态差距较大时，可以单独比较 CrossFade 和惯性姿态修正。

### 二、脚步相位：为什么 Walk、Run 和 Idle 经常衔接得不自然？

这部分我认为值得作为我们自己动画插件的一个独立高级模块：Gait Phase & Foot Contact System。

因为你描述的需求，比“两个动画归一化播放时间相同”更进一步。

### 2.1 先纠正一个容易混淆的概念

你说：

> 左脚落地并进入 Idle，就选择左脚稍息的 Idle；右脚落地则镜像。

这个方向合理，但要把三个不同概念分开：

* 触地（Contact）：脚刚刚接触地面。

* 支撑（Stance/Plant）：脚已经承受身体重量，通常应该相对地面保持稳定。

* 摆动（Swing）：脚离地，向下一次落脚位置移动。

另外，左脚在前不意味着左脚一定正在承担主要体重。走路时存在重心转移和双脚同时接地的阶段。

所以我会把你提出的规则修改成：

角色停止时，根据当前步态相位、足部接触状态、预期停止位置与剩余运动距离，选择合适的 Stop 动画，再衔接姿态兼容的 Idle 变体。

这比“最后哪只脚落地就播放哪种 Idle”更准确。

### 2.2 一次完整步行周期是什么样的？

![04. Animating a walk cycle – CAVE Academy](https://images.openai.com/static-rsc-4/eea-fjFYFs1_y5KzWXH34J8NdppWHw1A7unRZQj1qXxgKfVgHUNSNpoG9DLszL8u-knhQ19QJVEYNi8aK4x1T2tSlRhkrHfoMp8K-EAGLI8ZS1O8maEGjjqrpbduz_WtGIhsSM6pgpj-wZ9sZtFXyOwiGOKsjEQQ4Yhdk97ykR6uGsTL9u6zn7_ITi5U_MbM?purpose=fullsize)

行走循环的关键姿态参考：Contact（触地）、Down（承重下降）、Passing（另一只脚经过）、Up（抬升）。图源：CAVE Academy。

一个常见的步行循环包含左右两侧交替的触地、支撑和摆动。

但每只脚实际的接地时间比例，并不一定严格占半个循环。跑步甚至存在双脚同时腾空的阶段。

我们可以定义一个周期相位：

\\phi=\\operatorname{frac}\\left(\\frac{t}{T}+\\phi_0\\right)

其中：

* ：动画播放时间。

* ：完整步态周期的时长。

* ：动画样本的相位偏移。

* ：0 到 1 的循环相位。

为了让这个相位有实际意义，我们应该在动画资产上标记足部接触点，而不是假设所有动画的第 0 帧都对应左脚落地。

示例：步态相位轨道

仅用于理解足部接触轨道。实际左右脚支撑区间必须根据每段动画标定，不能统一写死为 0.0 和 0.5。

### 2.3 Animancer 8.0 源码实际做到了哪一步？

这里需要明确区分两种同步技术。

第一种：Normalized Time Synchronization

这是 Animancer 已经实现的能力。

我检查了：

`Runtime/Mixer States/ManualMixerState.cs:1120–1233`

它的 `ApplySynchronizeChildren()` 会：

* 根据子动画权重计算加权归一化时间。

* 考虑各动画的长度与播放速度。

* 得到一个共同的目标归一化时间。

* 修改各个子 Playable 的实际速度，使它们在下一次更新后趋于相同的归一化时间。

注意，源码使用了内部 Playable 的 `SetSpeed`，并不简单地覆盖开发者配置的 `AnimancerState.Speed`。

这是一个很有价值的设计。

例如 Walk 长 1.2 秒、Run 长 0.7 秒，如果二者都按播放倍率 1 运行，就无法始终维持相同的归一化周期位置。Animancer 会调整参与同步的子动画实际速度。

其核心收益是：当两个动作已经在动画制作阶段对齐左右脚关键帧后，混合时可以保持一致的步态节奏。 官方文档也明确提醒，Idle 通常不应该加入这种同步组，因为它没有对应的循环步态相位。kybernetik.com.au

第二种：Foot Phase Synchronization

这是我们想进一步开发的能力。

它不能只看：

t_{\\text{Walk}}/T_{\\text{Walk}}
=
t_{\\text{Run}}/T_{\\text{Run}}

因为两个动画的左脚接地时刻可能不一样。

假设：

* Walk 的左脚着地在 0.10。

* Run 的左脚着地在 0.25。

即使两个动画的 `NormalizedTime` 都是 0.20，实际足部运动阶段也不一致。

因此需要将原始时间映射到语义化步态相位。

例如每个 Clip 都配置：

```text
Walk
├── LeftContact       0.10
├── LeftToeOff        0.42
├── RightContact      0.60
└── RightToeOff       0.91

Run
├── LeftContact       0.25
├── LeftToeOff        0.39
├── RightContact      0.75
└── RightToeOff       0.89
```

这些是为了演示数据模型而设定的时间，不是实际动画的测量值。

然后根据共同相位，将各自的动画时间重映射到正确位置。

数学上可以表达为：

\\tau_i=F_i^{-1}(\\phi)

其中 是 Clip 的原始归一化时间到语义步态相位的映射。

为了保证时间连续前进，映射需要保持单调，尤其要处理循环边界。

这比单纯修改动画播放速度难，但也更适合你追求的自然 Locomotion。

### 三、Walk → Stop → Idle：怎样解决你说的左右脚选择？

我建议把这个设计叫做 Foot-Aware Stop Selection（足部感知的停止动作选择）。

不要把它理解为多做两个 Idle 就完事。

真正需要解决的有三个问题：

* 停止请求到来时，角色正处于哪一步？

* 角色什么时候实际停下来，以及哪只脚适合完成最后一步？

* 停止动画结束时，怎样衔接姿态兼容的 Idle？

### 3.1 推荐的停止动作结构

Stop 选择与 Idle 衔接

Walk / Run / Sprint 循环

收到停止意图

当前速度、减速度、脚步相位、地面接触

Stop_L

左脚为最终主要支撑脚

Stop_R

右脚为最终主要支撑脚

Idle_L

与 Stop_L 终点姿态匹配

Idle_R

与 Stop_R 终点姿态匹配

这里的 `L` 和 `R` 应该统一定义为最终支撑脚，而不是一会儿代表前脚，一会儿代表刚触地的脚。

例如 `Stop_L` 结束时角色左脚支撑、右脚在前，那么 `Idle_L` 也应该从相同或十分接近的姿态开始。

如果你的 Idle 是左右完全对称的站姿，则可以只用一种 Idle；如果是有明显重心偏移的稍息姿势，左右变体就很有价值。

### 3.2 停止动画应该立即播放吗？

不一定。

假设角色右脚正在向前摆动，玩家突然松开移动键。

如果你立即播放一个要求右脚已经落地的 Stop 动画，脚掌可能直接被拉到地面，产生明显滑动。

更合适的策略是：

* 低速：可以快速过渡到停止姿态。

* 正常行走：结合当前步态和接下来可达的触地点选择停止动作。

* 高速奔跑：可能需要一个明显的减速、跨步或制动动作。

* 紧急硬停止：优先保证操作响应，容许更强的姿态修正。

对于可预测的运动，可以估计停止距离：

d_{\\text{stop}}\\approx\\frac{v^2}{2a}

其中 为当前速度、 为减速度大小，假定减速度恒定。

假设速度 4 m/s，减速度 8 m/s²：

d_{\\text{stop}}=1\\text{ m}

这意味着人物需要约 1 米的距离才能平滑停下。

如果游戏要求角色立刻停止，动画系统就必须使用另一套匹配方案，而不能强行播放原本为 1 米制动距离制作的停止动画。

### 3.3 是否能只制作一个 Stop，再镜像？

对于对称的人形角色，可以优先尝试。

Unity 的 Humanoid 动画导入与 Animator 状态系统支持左右镜像。但如果你的插件直接使用 Playables，就不能假定 `AnimationClipPlayable` 自带一个通用的运行时镜像开关。Manual: Additional Blend Tree Options +1

我们有三种候选路线：

| 技术方案             | 好处             | 限制                          |
| ---------------- | -------------- | --------------------------- |
| 两套独立 Stop/Idle   | 动画作者控制精确       | 动作资源数量增加                    |
| Humanoid 镜像导入/烘焙 | 复用已有动作，容易验证    | 对 Humanoid 有依赖              |
| 自定义骨骼镜像处理        | 可运行时切换，适配更复杂骨架 | 左右骨骼映射、武器、Root Motion 处理更复杂 |

我建议首版支持两个显式动画变体，并提供镜像烘焙工具。

不要通过直接设置角色 `Transform.localScale.x = -1` 来替代真正的 3D 骨骼镜像。 这可能影响坐标系、武器朝向、碰撞与渲染。

### 3.4 不要在 Idle 切换时忘记 Foot Lock

即使 Stop_L 和 Idle_L 姿态接近，CrossFade 仍可能让已经种在地面上的脚轻微移动。

因此应该记录脚的世界空间接地点，过渡期间使用 IK 或骨骼修正尽量保持它稳定。

这也意味着 `Stop → Idle` 的成功标准不只是“看着没抽搐”，还应该是：

支撑脚保持稳定、重心转移合理、最终姿态匹配、移动速度按预期收敛。

### 四、跑步速度与动画步调：怎样真正检测和解决滑步？

这可能是你提出的所有问题里，最值得优先做可视化工具的一项。

因为你说以前已经做过步调匹配，却分辨不清角色到底有没有滑步。

这种情况下不应该继续凭感觉调系数，而是建立可测量的 Foot Sliding Diagnostics。

### 4.1 首先分清三个速度

| 量   | 含义               | 由谁提供                      |
| --- | ---------------- | ------------------------- |
|     | 玩家或 AI 希望角色移动多快  | Gameplay / Movement       |
|     | KCC 实际算出的移动速度    | Character Controller      |
|     | 动画当前步态所隐含的自然移动速度 | Animation / Clip Metadata |

比如：

* 角色实际速度：4 m/s。

* 跑步动画自然速度：3 m/s。

* 动画仍以正常倍率播放。

此时脚掌在地面支撑阶段，通常会以错误的速度相对地面移动，表现为滑步。

### 4.2 动画速度和位移速度到底如何匹配？

假设跑步动画每循环一次：

* 位移长度 米。

* 原始循环时长 秒。

动画原始的自然运动速度：

v_{\\text{anim}}=\\frac{D}{T}=3\\text{ m/s}

如果播放倍率为 ：

\\boxed{v_{\\text{anim}}(r)=r\\frac{D}{T}}

想匹配 4.2 m/s 的角色速度，在不改变步长的简化模型下：

r=\\frac{4.2}{3}=1.4

也就是把跑步动画调整到 1.4 倍速。

交互实验：速度与步调匹配

教学模型

KCC 实际速度

4.2 m/s

动画播放倍率

1.00×

动画自然速度

### 3.00 m/s

速度差值

### 1.20 m/s

角色移动比动画步调更快，存在脚掌被向前拖动的风险。

 按速度自动匹配播放倍率假设动画步长固定、支撑脚局部速度与根运动速度对应。真实滑步还受到方向、步态相位、动画重定向、IK、旋转和混合的影响。

### 4.3 为什么不能只靠提高播放速度？

因为播放倍率和步长是不同变量。

例如角色速度从 3 m/s 增加到 6 m/s：

* 如果只把动画播放速度翻倍，脚步频率也会翻倍。

* 角色可能变得像高速小碎步。

* 但现实中更自然的加速，通常既包括步频提高，也包括步长增加，具体比例取决于步态。

因此更完整的模型是：

\\boxed{v\\approx f_{\\text{cycle}}\\cdot L_{\\text{cycle}}}

其中：

* ：每秒完整左右步态循环次数。

* ：每个循环对应的位移距离。

这揭示了两项不同技术：

Cadence Matching（步频匹配）：调整动画时间和播放速度。

Stride Warping（步长修正）：调整腿部姿态和落脚距离，以适应当前角色速度。

UE 的 Stride Warping 正是通过调整相关骨骼与足部目标，改变动作的实际步距。Epic Developer Community

我建议我们的插件同时提供这两种能力，但分阶段开发：先保证步频正确，再引入有约束的步长修正。

### 4.4 Walk 和 Run 同时混合时，播放速度怎么计算？

这是比单个 Run Clip 更深一层的问题。

假设：

| 动画   | 自然速度    | 循环时长  |
| ---- | ------- | ----- |
| Walk | 1.6 m/s | 1.2 s |
| Run  | 3.8 m/s | 0.7 s |

角色实际速度为 2.7 m/s，线性混合权重可以是：

w_W=0.5,\\quad w_R=0.5

但绝对不能因为两个动画各占 50%，就让两个动画都固定按 1 倍速播放，然后认为一定不会滑步。

首先应该保证 Walk 和 Run 的步态相位一致。

其次，要定义共同的步态循环频率 。

两个动画的实际播放倍率可以表示为：

r_W=cT_W,\\qquad r_R=cT_R

这样它们在单位时间内推进相同的完整步态周期比例。

假设通过标定得到当前混合姿态的有效步长 ，可以把：

c\\approx\\frac{v_{\\text{actual}}}{L_{\\text{blend}}}

作为一种候选步频计算方式。

但注意，这只是数学模型。真实 BlendSpace 形成的足部轨迹与根运动并不保证等于各 Clip 位移的简单加权平均。我们需要通过实验标定 与速度之间的关系。

Animancer 8.0 解决了不同子动画归一化时间同步的问题，但并没有自动知道你的 KCC 实际移动速度应该对应什么步长。

这正是我们可以在它的基础理念上进一步完善的地方。

### 4.5 怎样在 Unity 中看出滑步？

不要只看人物整体运动。

你需要看支撑脚相对于地面的移动。

建议的 Foot Sliding Debugger

应让支撑脚在世界空间留下一条轨迹，直接观察它是否在地面上滑动。

具体建议开发以下调试功能：

* 在角色脚底绘制左、右脚世界空间接地点。

* 支撑阶段使用绿色，摆动阶段使用灰色，异常滑动显示橙红色。

* 绘制脚掌最近 0.5 秒的世界空间轨迹。

* 同时显示 KCC 速度、动画自然速度、播放倍率、步态相位。

* 支持正交侧视、固定相机、网格地面、0.25× 慢放和逐帧观察。

可以定义滑动指标：

E_{\\text{slide}}
=
\\int_{t_0}^{t_1}
\\chi_{\\text{contact}}(t)
\\left\\|
\\mathbf v_{\\text{foot,world}}^{XZ}(t)
\\right\\|dt

其中 表示当前脚是否处于需要保持稳定的支撑阶段。

这个积分的单位是米，直观上可以理解为一个支撑阶段中，脚掌在地面上累计滑动了多少距离。

相比“看起来好像不滑了”，它可以让我们明确比较：

* 原始动画。

* 步频匹配。

* 步频 + 相位同步。

* 步频 + Stride Warping。

* 再加入 Foot Lock/IK 的结果。

这组工具的价值甚至可能高于首版实现一个复杂的 Motion Matching 系统。

### 五、Run 和 Sprint 应该是两个状态吗？

这是一个典型的 Gameplay 与 Animation 系统边界问题。

我的建议是：

Animation 系统把 Walk、Run、Sprint 看成可选择的运动步态（Gait）；Gameplay 决定当前允许哪种步态，以及希望角色实际达到什么速度。

二者既相关，又不等价。

例如：

| 运动形式      | 示例速度（仅供讨论） | 动画表现        |
| --------- | ---------- | ----------- |
| Walk      | 1.5 m/s    | 正常步行        |
| Run / Jog | 3.5 m/s    | 慢跑、普通奔跑     |
| Sprint    | 6.5 m/s    | 冲刺跑、更大前倾和摆臂 |

这里的数字不是固定游戏标准。不同角色、武器、游戏节奏都可能有不同数值。

### 5.1 为什么不建议只做一个 Walk/Run BlendSpace？

因为 Run → Sprint 可能不仅是速度变化，还是步态类型的变化。

例如 Sprint 可能具有：

* 更明显的躯干前倾。

* 更大的上下摆动和腾空幅度。

* 不同的摆臂方式。

* 更宽的转弯半径。

* 特别的起跑、刹车和急转动画。

如果全部通过对 Run 动画提高倍率实现，角色可能呈现不自然的高频小碎步。

### 5.2 我建议怎样组织？

Gameplay Movement Policy

想 Sprint 吗？体力允许吗？攻击中可以 Sprint 吗？

Gait Selection

Walk / Run / Sprint 目标模式与实际速度

Walk Set

不同动画样本

Run Set

不同动画样本

Sprint Set

不同动画样本

Blend + Phase Sync + Speed Matching

不需要强制把这三个 Gait 都做成独立 Gameplay FSM 状态。比如你可以让 Gameplay 的 Locomotion 状态一直存在，而 `Gait` 是内部参数；也可以由现有状态机明确管理 Sprint。

动画插件只需要兼容这两种组织方式。

### 5.3 还有一个更深的问题

速度并不能唯一决定应该播放哪个步态。

例如速度都是 3 m/s：

* 角色可能正在从 Run 减速。

* 角色可能正在从 Walk 加速。

* 角色可能准备进入 Sprint。

* 角色可能正在倒退移动。

* 角色可能受到减速效果。

所以我建议高级 Locomotion Selector 至少能够考虑：

\\text{GaitSelection}
=
F(v,a,\\text{Intent},\\text{CurrentGait},\\text{FacingMode})

这里的 是实际加速度。

例如同样是 3 m/s，加速时可以选择偏跑步的姿态，减速时则可能开始播放制动过渡。

技术收益是将动画表现与运动趋势联系起来，而不是只用一个 Speed 参数驱动所有动作。

### 六、原地转向、Pivot 和 Strafe：三个必须区分的系统

这三种动作在视觉上都包含方向变化，但运动逻辑完全不同。

![Kai Locomotion System Download - Asset Unreal](https://images.openai.com/static-rsc-4/qL8cleKi6_nqRo7Ym9x1ErV_kDXoOeJRa88h4iUthNgxXedVtDFe07jD1ymarru-Rfq00FsLKMb5EhCrh8oSlFgh2cYHZFkFiJhkWoS0lrNNJx_OA6cuFKrGr7Xn4JuS7_Ox3CrvlJHTfopDS2mAtIX9hVayjQVoAtRZF17x4toj1eTkb0WH6x80YlGEeEn8?purpose=fullsize)

Turn in Place — 原地转向

角色位置基本不变，但需要改变朝向。重点是脚步换位、骨盆转动和避免脚底原地打滑。

![Distance Matching Locomotion : Giving it a shot! - Page 13 - Character & Animation - Epic Developer Community Forums](https://images.openai.com/static-rsc-4/HifIE1qSmSCKOmFcVCzCBqysq4a8BWomzirSfrXVVqcRX2eKt96JXaraTvMBQ2YuBNEPDB4hftaG0OD6HX7fcDm1C1em0gPzBsSaoDMdCi6rTVIwRawP3jox19IzWRUcj9d2RfrqBwJQwBMqfMtgnA5Ysos5iZeRV4bHqhLCEqoDUeMcDHWpsm456yt_yFB_?purpose=fullsize)

Pivot — 运动中急转

角色正在奔跑，突然需要向相反方向移动。通常需要制动、重心转移、蹬地，然后重新加速。

![Female Movement Rifle Additional in Animations - UE Marketplace](https://images.openai.com/static-rsc-4/1ovl6DiHQc2weRd9Xbp1ssGEFCpaYYP2JfRB0ILbEv26F0IMOweSR9JPTVPggZR2h885_D_IF2BDi1fB5TizDxAh0gsbkvujBBm0z5eWZS3MiB9QsPcGSqxgsmtTUzDaFlmDRJqjUCqJF9FZ4zVVpbt_DbJR5HqUThhuV0Sxga3IzIB7w2glWjzkS6C1yXpY?purpose=fullsize)

Strafe — 面向与移动方向分离

角色面向敌人，同时向左、右或后方移动。它不一定要执行 Pivot，也不一定要改变面朝方向。

### 6.1 Turn in Place 应该怎么做？

当角色平移速度很低，但希望改变朝向时：

|\\mathbf v| \\approx 0

此时可根据朝向差判断是否选择转身动画：

\\Delta\\psi
=
\\operatorname{atan2}
\\left(
\\sin(\\psi_{\\text{target}}-\\psi_{\\text{current}}),
\\cos(\\psi_{\\text{target}}-\\psi_{\\text{current}})
\\right)

这个表达式能把角度误差约束在 到 的范围内，避免简单相减时跨越 360° 边界的问题。

我们可以设计以下几种方案：

| 方案                         | 优点                  | 局限                        |
| -------------------------- | ------------------- | ------------------------- |
| 直接旋转角色 Transform           | 响应最快、实现简单           | 脚掌容易在原地旋转滑动               |
| Turn 90/180 动画             | 转身姿态和重心更自然          | 需要动作资源与转向时长管理             |
| Root Yaw Offset            | 可以延迟下半身转向，保持上半身瞄准方向 | 需要积累角度、释放规则和恢复机制          |
| Turn Animation + Foot Lock | 可显著改善脚部观感           | 需要精确协调 Root Motion 与足部 IK |

我的倾向是：小角度优先使用有限姿态偏移，大角度使用专门的 Turn 动画。

但是不是所有角色都应该采用同样策略。快节奏 ARPG 可能更强调即时转向，偏写实的第三人称游戏则可能愿意牺牲一些响应速度以保持自然姿态。

### 6.2 Pivot 比原地转向复杂在哪里？

假设玩家正在以 5 m/s 向前奔跑，突然按下后退键。

场景：高速奔跑 → 180° 急转

图为概念性运动阶段示意，不是物理轨迹。实际游戏中可能选择不完全停止的连续转向。

如果我们立即把角色旋转 180°，再保持原有跑步动画循环，就会出现：

* 脚还在做向前跑的动作，角色已经朝反方向运动。

* 根骨与实际移动方向突然不一致。

* 支撑脚滑动。

* 重心和加速度明显不合理。

Pivot 应该考虑：

\\text{PivotSelection}
=
F(v,\\Delta\\psi,a,\\text{GaitPhase},\\text{FacingMode})

其中还要区分角色锁定敌人与自由移动两种朝向模式。

例如角色锁定敌人时，突然从向前 Strafe 改为向后 Strafe，可能更适合切换前后移动动画，而不是让角色整个人掉头。

### 6.3 技术选型建议

我建议先实现：

* Turn in Place：45° / 90° / 180° 的动作选择与角度适配。

* Pivot：90° / 180° 左右转向的动作选择与制动阶段。

* Foot Lock：在支持腿保持落地时使用 IK。

* Orientation Warping：作为后续扩展，而不是立即替代专门动作。

对于自由奔跑与锁定目标 Strafe，需要明确两套不同的方向输入定义。

另外，动画转向角度和 KCC/角色真实朝向必须保持统一权威，不能动画改一次角度，角色控制器又独立改一次，造成重复旋转。

### 七、闪白、硬过渡与闪避：这些需要区别对待

你提到的“闪白动画（硬过渡）”，我把它分别按两种技术含义讨论。

### 7.1 闪白是一种视觉反馈

如果指角色受到攻击时突然变白、发光或者闪一下，这一般属于材质或渲染特效，而不是骨骼动画融合算法。

比如：

```text
受到攻击
   ├── Gameplay：生命值变化 / 受击状态
   ├── Animation：受击姿态 / Hit Reaction
   ├── VFX：角色材质闪白
   ├── Camera：镜头震动
   └── Time：HitStop
```

动画工具应该提供同步 Marker 或效果轨道，让这些系统可以对齐时间。

但它不需要自己管理角色受伤后的伤害结算，也不需要把 Shader 闪白实现成一个 Animation Layer。

### 7.2 硬过渡（Hard Cut）并不一定是坏设计

以前我们讨论如何减少姿态突变，但这里必须补充：

动作游戏有时就是故意使用瞬间切换。

例如：

* 角色被强制击飞。

* 闪现或瞬移。

* 非常强调打击瞬间的受击动画。

* 某些闪避、弹反和处决动作。

* 经过闪白、残影、HitStop 等效果遮蔽的姿态切换。

可以将动画过渡分成：

| 模式                       | 动作变化        | 主要用途                |
| ------------------------ | ----------- | ------------------- |
| Hard Cut                 | 立即替换姿态      | 瞬移、强制动作、风格化反馈       |
| CrossFade                | 同时混合旧新姿态    | 常规动作连接              |
| Inertialization          | 目标姿态加历史运动修正 | 高频打断、自然运动连续性        |
| Phase-Matched Transition | 根据运动相位选择入口  | 步态、Start/Stop、Pivot |

这里最重要的是：选择哪一种方法应该由动作资源的配置决定，而不是写死成“所有动画必须平滑过渡”。

如果你所说的其实是“闪避动画”，那又是另一种情况：闪避可以采用短过渡甚至硬切，但位移执行、无敌帧、碰撞和打断权限仍应由战斗与运动系统负责。

### 八、这意味着我们的动画插件需要增加什么模块？

我建议不要把这些逻辑全部写进基础 `AnimationPlayer`。

否则未来插件会变得像一个绑定你个人 ARPG 框架的巨型角色控制器。

更合适的结构是：

建议的代码模块职责图

额外的 Authoring 与 Diagnostics 工具可以观察各阶段，但不应替代 Gameplay 和 KCC 对实际移动的控制。

对于基础数据接口，可以先有这样一个独立设计：

```csharp

public enum GaitId
{
    Idle,
    Walk,
    Run,
    Sprint
}

public enum SupportFoot
{
    Unknown,
    Left,
    Right,
    Both
}

// 由运动系统和步态分析模块提供观测数据。
public struct LocomotionObservation
{
    public Vector3 ActualLocalVelocity;
    public float ActualTurnRate;
    public float GaitPhase;
    public SupportFoot Support;
}

// 动画播放系统不决定玩家能不能 Sprint。
public interface ILocomotionAnimationPresenter
{
    void SetLocomotion(
        LocomotionObservation observation,
        GaitId selectedGait);

    void PlayFullBodyAction(
        AnimationClip clip,
        float fadeDuration);
}
```

这是我们的原创 API 概念草案，不是 Animancer 的源码。正式实现还需要处理 AnimationClock、无效相位、动作中断、资源句柄和分层配置等问题。

其中最重要的一点是，`GaitPhase` 与 `SupportFoot` 应该允许“数据不可用”。如果某段动画没有足部相位元数据，系统要能够退回到普通归一化时间同步，而不是让整个动画无法播放。

### 九、我建议做的八个验证实验

| 实验              | 主要验证内容                                 | 优先级 |
| --------------- | -------------------------------------- | --- |
| L01 蓄力分层        | 行走中蓄力、松手全身攻击、上半身是否跳姿态                  | P0  |
| L02 Walk/Run 同步 | 不同步、Normalized Sync、Foot Phase Sync 对比 | P0  |
| L03 左右脚停止       | Stop_L/Stop_R 到 Idle_L/Idle_R 的姿态与脚锁   | P0  |
| L04 足部滑步        | 建立世界空间脚掌轨迹及定量误差                        | P0  |
| L05 动态步速        | 不同速度下播放倍率、步长与 BlendSpace 的协调           | P0  |
| L06 Run/Sprint  | 独立 Sprint 动画集是否比 Run 加速播放更自然           | P1  |
| L07 Pivot/Turn  | 原地转身、奔跑急转、Strafe 方向反转                  | P1  |
| L08 Hard Cut    | 硬切、闪白、HitStop、惯性过渡的视觉比较                | P1  |

我尤其希望 L02、L03、L04 使用同一角色和同一批 Walk/Run/Idle 动画。这样我们可以控制变量，判断自然程度的改善究竟来自相位同步、停止动作选择，还是 Foot IK。

### 十、专题报告与后续源码研究

我把本次的源码定位、技术选型、公式、模块边界与实验安排另外整理成一篇可长期保留的 Markdown 文档。

Animancer Pro 8.0 · 专题 01

高级 Locomotion 与动画分层设计

源码定位 · Gait Phase · Foot Contact · 滑步数学模型 · 技术选型 · 9 项验收实验

下载完整专题技术文档

这篇作为第四轮之后的独立应用专题，不替代我们之前制定的源码深挖大纲。

下一正式轮仍然是：

第五轮：Mixer + Synchronization 深度剖析。

会继续深入 `ManualMixerState`、`MixerStateT`、`LinearMixerState` 和 `TimeSynchronizer`，重点解决：

* Animancer 究竟如何计算同步组的加权时间与播放速度。

* 父子 Mixer、播放倍率、BlendSpace 权重变化怎样共同影响动作相位。

* 为什么归一化时间同步仍然可能导致脚步不同步。

* 怎样设计足部语义相位、同步组、动作入口点和相位重映射。

* 如何建立可视化的 Gait Timeline，让左右脚接触、动画速度和滑步一目了然。

我的阶段性判断：对于你想制作的动画开发插件，优先级应该是「分层可靠性 → 相位同步 → 脚步停止与滑步诊断 → Turn/Pivot → 高级 Warping」。

先拥有一套能解释、观察和验证角色如何运动的系统，再追求更复杂的自动运动修正算法。这会让后续每项技术升级都有可测量的收益，而不仅仅是视觉上的主观改善。

