---
uid: "KV-QA-006"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 2188
source_line_end: 2808
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-006 · 继续规划源码挖掘，并且在盘点和论述中引用更多的技术选型的好处，并结合场景画面说明，并保持目前必要的代码结构图，数学讲解等

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：2188–2808。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：继续规划源码挖掘，并且在盘点和论述中引用更多的技术选型的好处，并结合场景画面说明，并保持目前必要的代码结构图，数学讲解等

	A：
思考了 9m 12s

### Animancer Pro 8.0 源码剖析 · 第四轮

动画混合、分层、骨骼 Mask、事件、Root Motion 与编辑器架构

这次我们把研究范围从上一轮的 `Graph + State + FadeGroup`，扩展到角色最终动作是怎样由多个动画、多个骨骼处理阶段共同构成的。

我重新解包并检查了你上传的 Animancer Pro 8.0.0。这次重点查看了 `LinearMixerState`、`CartesianMixerState`、`DirectionalMixerState`、`WeightedMaskMixerJob`、`AnimancerEvent.Dispatcher`、`TransitionLibrary`、Root Motion 工具以及 Editor Preview 代码。

先明确一个很重要的设计方向：

我们不需要重写 Unity 的动画引擎，而是需要打造一个能够组织、控制、修正和调试动画姿态的高级系统。

Unity 负责底层 Clip 采样、骨骼流处理与动画输出；我们的插件负责播放策略、混合算法、姿态修正、时间语义、动作开发工具以及统一的编辑器体验。

### 一、这轮源码中确认的六个重要事实

| 技术点              | Animancer 8.0 实际机制                                             | 对我们的价值                 |
| ---------------- | -------------------------------------------------------------- | ---------------------- |
| 1D Mixer         | 根据相邻阈值做线性插值                                                    | Walk/Run 可以用很小的运行时成本实现 |
| 2D Mixer         | Cartesian 和 Directional 使用不同的 Gradient Band Interpolation      | 移动方向与二维位置参数不应混用同一种算法   |
| Weighted Mask    | 利用 IAnimationJob、TransformStreamHandle、NativeArray 对骨骼分别赋权     | 可以突破普通二值骨骼 Mask 的局限    |
| Animation Events | 根据前后归一化时间检测事件越过、循环和倒放                                          | 事件系统必须解决跳帧、跳时间和重播      |
| Root Motion      | 可通过 OnAnimatorMove 把 Animator 的运动增量转交给 CharacterController 等组件 | 动画运动与实际角色移动需要明确接口      |
| Editor Preview   | 已使用独立的 Preview Renderer、Preview Player 和手动 Graph Evaluate      | 可视化预览不需要先开发完整的动画状态图    |

其中一个尤其值得注意的细节：

Animancer 8.0 的 2D 混合并不是简单地“找到最近三个动画，再做三角形插值”。它拥有分别面向笛卡尔参数与方向参数的算法。

这意味着我们在设计 BlendSpace 时，应先讨论输入参数代表什么，再决定数学算法。 不能只做一个通用的二维节点，把所有移动情况交给同一种权重计算。

### 二、下一步源码挖掘的总体结构

之前研究的是动画播放与切换，现在开始研究从参数到最终姿态的完整计算链路。

建议的独立插件姿态流水线

Gameplay / Animation Parameters

移动速度 · 方向 · 攻击状态 · 目标位置

Locomotion Mixer

Idle / Walk / Run / Strafe

Action Playback

Attack / Dodge / Hit

Layer Mixer + Per-Bone Mask

基础层、覆盖层、Additive、骨骼权重

Pose Transition Processor

CrossFade / 可选 Inertialization

Pose Modifiers / Rigging

LookAt · Aim · Hand IK · Foot IK

AnimationPlayableOutput → Animator

旁路：事件调度、Root Motion/KCC 协调、姿态历史和调试数据；这些不应全部塞入骨骼姿态处理链。

这是下一阶段的候选设计图，不是 Animancer 8.0 原样拓扑，也不是最终冻结的技术方案。

尤其是 Per-Layer Inertialization、全身 Inertialization、IK 与姿态历史缓存的先后位置，尚需通过实验比较。我们应当让这些层次具备明确契约，而不是一开始就把图的每个节点固定死。

### 三、重点剖析：1D / 2D Mixer 为什么是下一轮核心？

### 3.1 先从最简单的 Walk → Run 理解

假设我们为角色准备两段动画：

* Walk：动画作者标定速度 2 m/s。

* Run：动画作者标定速度 4 m/s。

当角色实际速度为 3 m/s 时，线性 BlendSpace 的参数比例为：

u=\\frac{v-v_0}{v_1-v_0}
=\\frac{3-2}{4-2}=0.5

因此：

w_{\\text{Walk}}=1-u=0.5w_{\\text{Run}}=u=0.5

交互实验：1D 速度混合

角色目标速度

### 3.8 m/s

Walk

10%

Run

90%

本演示对应最基本的相邻样本线性混合，不包含播放相位同步与步长调整。

源码证据：

`Runtime/Mixer States/LinearMixerState.cs:224–289`

它根据输入参数和相邻阈值确定两个动画的权重，其他样本权重设为零，并可选择在样本速度范围外进行播放速度外推。

这套技术的好处： 不必为每个速度制作单独的动作，可以连续地控制角色的移动状态，而且运行时权重求解非常简单。

但这里有一个容易忽略的缺陷。

假如 Walk 的第 0.5 秒是左脚落地，而 Run 的第 0.5 秒是右脚落地，即使两者权重均为 50%，也可能出现双脚运动不协调。

这就引出了下一项独立课题：

Blend Weight 正确，不代表步态相位正确。

我们需要继续研究 `MixerStateT`、子动画同步机制、Normalized Time 和动画速度调整。对于自然 Locomotion，这些内容的实际价值可能不低于更复杂的混合算法。

### 3.2 八方向 Strafe：为什么需要两种 2D Mixer？

考虑一个 ARPG 角色锁定敌人、始终面向前方的场景。

场景 A：锁定目标的八方向移动

角色可以面向敌人，同时向斜前方移动。动画混合需要表达“移动方向”和“移动速度”，而不能简单使用角色朝向。

我们可以把角色局部速度定义为：

\\mathbf v=(v_x,v_z)

它也可以转换成极坐标：

s=\\sqrt{v_x^2+v_z^2}\\phi=\\operatorname{atan2}(v_x,v_z)

其中 是速度大小， 是移动方向。

现在就出现两种技术选择。

方案 A：Cartesian Mixer（笛卡尔混合）

直接使用 ，适合把二维参数看作平面上不同的运动样本位置。

方案 B：Directional Mixer（方向混合）

更加明确地区分方向角与距离，适合八方向移动之类的参数语义。

Animancer 8.0 的 `CartesianMixerState` 和 `DirectionalMixerState` 都使用 Gradient Band Interpolation，但后者会考虑角度差和速度大小差，具有不同的权重计算方式。

源码位置：

* `CartesianMixerState.cs:47–141`

* `DirectionalMixerState.cs:53–204`

### 3.3 Gradient Band 的数学原理

对于二维空间里的动画样本 ，可以构造两个样本之间的方向因子：

\\mathbf k_{ij}
=
\\frac{\\mathbf p_j-\\mathbf p_i}
{\\|\\mathbf p_j-\\mathbf p_i\\|^2}

然后根据当前输入 ，为每个动画样本求候选权重：

\\widetilde w_i(p)
=
\\max\\left(
0,\\,
\\min_{j\\ne i}
\\left\[
1-(p-p_i)\\cdot\\mathbf k_{ij}
\\right\]
\\right)

最后进行归一化：

w_i=\\frac{\\widetilde w_i}{\\sum_j\\widetilde w_j}

这是 Cartesian Gradient Band 的简化数学表达。源码还包含很小权重归零、参数检查及边界处理。

其特点是样本点与其他所有样本之间的关系参与权重计算，而不是只选一个三角形的三个顶点。

因此，参数变化时的朴素权重求解复杂度约为 。不过 Animancer 已经缓存样本之间的因子，并通过 Dirty Flag 延迟重新计算，不能误解为每一帧都无条件进行全部计算。

### 3.4 我们应该选择哪种 2D 混合算法？

| 算法                     | 主要优点                   | 代价与风险              |
| ---------------------- | ---------------------- | ------------------ |
| Gradient Band          | 能处理非均匀分布的样本，不要求人工创建三角网 | 权重计算涉及多个样本对        |
| Delaunay + Barycentric | 局部几何直观，权重与三角区域容易可视化    | 需要处理三角剖分、退化样本和边界外推 |
| RBF 径向基函数              | 适合非规则样本分布，可调节平滑程度      | 参数、权重正性与求解成本更复杂    |
| Grid Bilinear          | 完整规则网格下非常简单，运行时高效      | 对样本排布要求较高，稀疏动作库不方便 |

UE 的 BlendSpace 采用样本区域和三角化等机制，并在编辑器里提供三角形可视化。这一点值得借鉴，因为它能让动作作者理解当前输入由哪些动画共同构成。Epic Developer Community +1

我的倾向是：统一 BlendSpace 资产和编辑器，但允许切换不同权重求解器。

也就是说，游戏逻辑永远提供同样的二维参数，而具体数学算法可由资产配置决定。

不过第一版不需要四种算法全部实现。先让 Gradient Band 与三角剖分进行实验对比，重点观察：

* 八方向移动时，权重是否连续；

* 速度接近零时，方向是否异常跳变；

* 由右前快速切换左后时，腿部姿态是否协调；

* 样本不均匀或缺少某个方向动作时，是否出现不合理混合。

### 四、逐骨骼 Mask：为什么对 ARPG 尤其重要？

![【Unity】Unity Animator Controller入門：アニメーション状態を自在に制御する | ういやまラボ](https://images.openai.com/static-rsc-4/GiDiwpvn02LPmmf3ZTUlV6jXVLVaroCfv5_2mmpSwEWmEydJlmVekaK05G8Th8n05KjbBNBdcyQ7gEZYZyu3ielK1eTspTFgCDJbyK1Hk2dioxNqy3vz_tBX74iqDoniJ63jCT-P6afLmIoiYjIQUR-6nO4DzGFz1DfGVXPK7UtD137OKdXdwf93RLW0lMoh?purpose=fullsize)

场景 B：边移动边攻击

上半身播放攻击或射击动作，下半身维持移动循环。示意图，非 Animancer 实际截图。

![Predictive Foot IK | Fab](https://images.openai.com/static-rsc-4/RPs_9iFAkMFnKnRXwVOqMC6Lvd9_J2KJFoyGY6xSJRXhRm8OM8VhiBlu_eC1gGKBESnql-QLtGZwiEa83RbIYGIt6d_9UI9kf2COK9kqcFjG42DxWN27n1u4nMkK3nlhWXTh35MepPrSU54ChGC-uPKoQqgE8d6Xz-Y7J-Y0JDmS7hCbsNVdiaYC9U6DRoJW?purpose=fullsize)

场景 C：上台阶

角色移动与脚部 IK 需要共同作用，单靠动画层融合不能解决落脚问题。示意图。

### 4.1 AvatarMask 和 WeightedMask 的区别

普通 AvatarMask 可以决定哪些身体部分受到某一动画层影响。

但我们还需要一种更精细的控制：

* 腰部几乎不受到上半身攻击影响；

* 下脊柱受到少量影响；

* 上脊柱受到较大影响；

* 肩膀和手臂几乎完全播放攻击姿态。

这就是 Per-Bone Weighted Mask 的价值。

本轮源码确认，Animancer 8.0 的 `WeightedMaskMixerJob` 使用 `IAnimationJob` 实现逐骨骼局部位置与旋转混合。

数学上，对于某个骨骼 ：

\\alpha_b=w_{\\text{layer}}\\cdot m_b

其中 是该骨骼的 Mask 权重。

位置：

p_b=(1-\\alpha_b)p_{\\text{base}}
+\\alpha_b p_{\\text{overlay}}

旋转：

q_b=\\operatorname{Slerp}
(q_{\\text{base}},q_{\\text{overlay}},\\alpha_b)

这样可以避免整个上半身只使用一个开关式权重。

### 4.2 为什么这个实现值得学习？

在源码中，`WeightedMaskLayerList` 会预先绑定 `TransformStreamHandle`，并用 `NativeArray` 保存骨骼信息和权重。

随后 `WeightedMaskMixerJob` 在动画流阶段处理骨骼，而不是在普通 `LateUpdate` 中逐根修改 Unity Transform。

这有几个重要的工程收益：

* 让骨骼处理进入 Unity 的 Animation Job 流水线。

* 更明确地控制相同骨骼受到多个输入姿态影响的方式。

* 避免把全部骨骼处理逻辑写成大量 MonoBehaviour 回调。

* 能通过原生数组与预绑定句柄组织数据。

Unity 官方 Animation C# Jobs 也正是为自定义骨骼动画处理提供这种能力。unity.com

不过这不代表 Per-Bone Job 一定比 Unity 内置 Layer Mixer 更快。它的骨骼遍历、Native 内存、输入流处理和 Job 调度都有代价。

首个实验应该比较硬 AvatarMask 与柔性 WeightedMask 的视觉改善是否值得额外成本。

还发现一个重要细节：Animancer 8.0 该 Job 的 Root Motion 处理采用输入流的层权重，而不是逐骨骼 Mask 的公式。我们未来的 Root Motion Policy 必须单独设计，不能自动认为根运动和所有骨骼使用完全相同的混合规则。

### 五、事件系统：不仅要知道什么时候触发，还要知道为什么触发

下一轮还需要深入：

`Runtime/Core/Events/AnimancerEvent.Dispatcher.cs`

这里存在一些很有价值的边界处理。

我确认了它会维护上一次的归一化播放时间，并处理时间跨越、循环、倒放、事件序列修改及结束事件。

### 场景 D：攻击有效帧刚好被跳过

假设一个攻击动作长 1 秒，命中事件设置在第 0.4 秒。

但由于低帧率，动画更新发生如下变化：

事件时间轴示意

如果只比较动画当前时间是否等于 0.4 秒，事件就可能完全漏掉。

一个合理的解决方案是检测“前一次时间和当前时间之间是否跨过了事件”。

对于循环动画，还需要统计跨过了多少次事件。

设事件发生在归一化时间 ，动画从绝对归一化时间 前进到 。如果我们定义触发区间为 ，那么事件次数可以表示为：

N=\\lfloor b-e\\rfloor-\\lfloor a-e\\rfloor

例如从 0.2 播放到 2.6，事件位于 0.4：

N=\\lfloor2.2\\rfloor-\\lfloor-0.2\\rfloor=3

分别经过 0.4、1.4、2.4。

这是我们独立设计时可以采用的一套明确规则，并非断言 Animancer 在所有端点条件下都使用相同公式。

技术选型收益： 事件不会轻易因为帧率变化而漏触发，而且能够为自动化测试、技能连段和动画重播提供清晰语义。

但这里还有一个更大的设计决定：

攻击命中不能简单等同于普通动画事件。

例如一段攻击动画因为 CrossFade 已经只剩下 10% 权重，但它的时间轴仍在推进。此时攻击事件是否还应该生效？

我们至少需要区分：

* 动画表现事件：脚步声、音效、普通 VFX。

* Gameplay 事件：攻击有效期、取消窗口、碰撞判定。

* 动画时间控制事件：Loop、End、Transition Marker。

我倾向于让动画时间轴提供时间与 Marker 信息，由战斗系统根据当前合法状态决定是否启用命中判定。

这样才不会出现“动画已经被闪避打断，但旧攻击仍然击中敌人”的问题。

### 六、Root Motion 与 IK：两个不能被 CrossFade 替代的问题

### 6.1 Root Motion 的源码观察

Animancer 8.0 的 `RedirectRootMotion` 工具会读取 `Animator.deltaPosition` 和 `deltaRotation`，再把它们应用到指定目标。

其中针对 `CharacterController` 的实现，会使用 `CharacterController.Move()` 接收位移。

源码：

`Runtime/Utilities/Redirect Root Motion/RedirectRootMotionToCharacterController.cs:43–50`

这是一个实用的适配方式，但还不足以直接满足你之前开发的 Sweep + Slide KCC 和 MotionProfile 系统。

考虑一个实际场景：

角色播放突刺动画，期望前进 2 米，但前方 0.6 米处有墙壁。

场景 E：Root Motion 被墙体阻挡

我们应该把系统设计成：

```text
Animation Root Motion
           │
Skill MotionProfile
           │
Other Motion Sources
           ▼
    Motion Composer
           │
           ▼
      KCC Solver
      ├─ Sweep
      ├─ Slide
      ├─ Grounding
      └─ Collision
           │
           ▼
  Actual Movement Result
           │
           ▼
  Animation Correction
  ├─ Stride Warping
  ├─ Foot Lock
  └─ Pose Adjustment
```

这里最重要的数学量是：

\\Delta\\mathbf x_{\\text{error}}
=
\\Delta\\mathbf x_{\\text{desired}}
-
\\Delta\\mathbf x_{\\text{actual}}

但不同来源的位移不应该无条件直接相加。技能位移、动画位移、击退和碰撞响应必须先约定优先级与坐标空间。

技术收益： 无论角色在地面移动、突刺、贴墙攻击还是楼梯移动，动画系统与角色控制器都有明确职责。

### 6.2 IK 应该自研吗？

我当前倾向于先接入 Unity Animation Rigging，而不是一上来自己重写 Two-Bone IK、FABRIK 和全部约束。

Unity Animation Rigging 已经具备由 RigBuilder 组织多个 Animation Job 的机制，并且支持与 PlayableGraph 集成。6.6.0 +1

但有一个必须提前解决的问题：Graph 的所有权和 Job 顺序。

假如我们自己持有角色 PlayableGraph，而 RigBuilder 又希望管理对应动画图，双方必须明确谁创建、谁接入、谁释放。

同时要比较以下两种顺序：

```text
A:
Animation Blend
      ↓
Inertialization
      ↓
IK
      ↓
Output

B:
Animation Blend
      ↓
IK
      ↓
Inertialization
      ↓
Output
```

A 有利于让 IK 在过渡修正后重新约束脚或手的位置；B 可能让惯性化修正破坏刚求出的 IK 约束。

但若 A 的历史姿态采集位置不正确，也可能引入新的姿态跳变。

因此这里不能单凭推理就冻结方案，必须建立楼梯脚锁定、双手握剑、快速转向三个测试场景。

### 七、编辑器源码挖掘：应该怎样改造为现代化工具？

本轮确认了 Animancer 8.0 的预览架构大致如下：

```text
TransitionPreviewWindow
           │
           ▼
TransitionPreviewPlayer
  ├─ FromTransition
  ├─ ToTransition
  ├─ CurrentTime
  ├─ PlaybackSpeed
  └─ Graph.Evaluate()
           │
           ▼
AnimancerPreviewRenderer
  ├─ PreviewRenderUtility
  ├─ Camera
  ├─ Lighting
  └─ Preview Character
```

相关源码：

* `Editor/Previews/TransitionPreviewPlayer.cs`

* `Editor/Previews/AnimancerPreviewRenderer.cs`

* `Editor/Transition Previews/TransitionPreviewWindow.cs`

这其实给了我们一个重要启示：

预览系统应该先于复杂 Graph Editor 建设。

因为动画预览和节点编辑是两个独立问题。

一个好的 Animation Preview 应该支持：

* 拖动动画时间，立刻看到骨骼姿态。

* 显示多动画当前权重。

* 查看 Root Motion 轨迹。

* 对比 CrossFade 与 Inertialization。

* 在模型上显示 IK 目标和脚部接触点。

* 在时间轴显示动画事件与取消窗口。

* 保存固定机位和动作对比场景。

### 技术选型

| 编辑器技术                                | 建议职责                  | 理由                      |
| ------------------------------------ | --------------------- | ----------------------- |
| UI Toolkit                           | 主窗口、Inspector、配置、工具栏  | 样式系统、界面一致性、现代 Editor 支持 |
| PreviewRenderUtility / Preview Scene | 角色和动作预览               | 与正式游戏 Scene 隔离          |
| Graph Toolkit                        | 动画节点图的候选框架            | 有官方图形交互与调试基础            |
| 自定义 Timeline / 曲线 UI                 | MotionProfile、事件、过渡权重 | 专门处理时间轴与曲线的交互需求         |

Unity 6 官方推荐 UI Toolkit 用于复杂 Editor 工具；Graph Toolkit 也已有官方文档，但必须根据插件最低支持的 Unity 6 小版本确认可用性和 API 稳定性。Unity Editor +1

我还建议把预览分成两种模式：

Pose Preview：跳转到某个时间，尽量获得可复现的姿态。

Simulation Preview：真实模拟播放、事件、中断、惯性和物理相关行为。

这两种模式不应该混用。尤其是 Inertialization 需要历史姿态和速度，直接拖动时间轴与顺序播放所得到的状态不一定相同。

### 八、接下来的六轮源码挖掘路线

按当前已经掌握的技术信息，我建议顺序如下。

| 轮次  | 核心研究对象                            | 关键技术选择                              | 直接收益           |
| --- | --------------------------------- | ----------------------------------- | -------------- |
| 05  | Mixer、Parameter、同步机制              | Gradient Band、三角剖分、相位同步             | 八方向 Locomotion |
| 06  | Layer、WeightedMask、Animation Jobs | AvatarMask、柔性骨骼 Mask、Job 顺序         | 边跑边攻击、双手持武器    |
| 07  | Event、TransitionLibrary           | 时间事件语义、from→to 过渡矩阵                 | 连段、取消、技能事件     |
| 08  | Root Motion、时间控制                  | KCC 权威、Motion 组合、手动 Evaluate        | 突刺、闪避、碰撞协调     |
| 09  | Preview、Inspector、Graph Editor    | UI Toolkit、Graph Toolkit、独立 Preview | 商业级编辑器         |
| 10  | 全局性能与工程化                          | 图缓存、Job、资源生命周期、UPM                  | 稳定、可测试、可交付     |

下一轮的重点不只是挖出代码结构，还应该在每项技术评审中统一回答六个问题：它解决什么真实问题、Animancer 怎么做、还存在哪些可改进空间、我们的候选技术是什么、各自有什么收益与风险、如何实验验证。

### 建议的独立插件模块结构

```text

Animation.Runtime/
├── Core/
│   ├── GraphOwner
│   ├── AnimationClock
│   └── PlaybackInstance
│
├── Mixing/
│   ├── IBlendWeightSolver
│   ├── LinearBlend1D
│   ├── CartesianBlend2D
│   ├── DirectionalBlend2D
│   ├── TriangulatedBlend2D
│   └── PhaseSynchronization
│
├── Layers/
│   ├── LayerStack
│   ├── BoneMaskAsset
│   └── PerBoneBlendJob
│
├── Pose/
│   ├── PoseHistory
│   ├── Inertializer
│   └── RiggingBridge
│
├── Events/
│   ├── EventTrack
│   ├── EventDispatcher
│   └── EventPolicy
│
└── Motion/
    ├── RootMotionSource
    ├── MovementIntent
    └── CharacterMotionAdapter

Animation.Editor/
├── Preview/
├── BlendSpace/
├── BoneMask/
├── Timeline/
├── Graph/
└── Diagnostics/
```

这是候选职责结构，不意味着现在需要为每个类建立单独程序集，也不意味着必须把全部模块一次性开发完成。

### 九、下一轮多智能体应该讨论什么？

我建议下一轮只启动四个专业角色围绕 ADR-019：2D BlendSpace 的数学模型与运行时实现 进行争论。

动画算法工程师

独立提出 Cartesian、Directional、Triangulation、RBF 的数学模型和适用运动类型。

Runtime 工程师

评估参数更新、缓存、数值稳定性、Graph 连接及状态生命周期。

动画技术美术工程师

建立八方向、低速转向、动作缺失、脚步相位等视觉验收案例。

性能与 QA 工程师

设计同数据集、同角色数的测量方法，并寻找重复样本、零向量、退化三角形等反例。

随后产出四项可以落实到代码的成果：数学规格、参数与数据模型、Unity Animation Lab 实验场景、最终 ADR 决议。不要让不同 Agent 在没有统一数据和验证标准的情况下各写一个实现，然后由主智能体凭印象挑选。

### 十、完整报告已整理

Animancer Pro 8.0 · 第四轮源码挖掘与技术选型

Markdown · 源码定位、数学模型、方案优劣、6 轮研究路线、10 项实验、模块结构

下载第四轮完整技术报告

这一轮的核心结论是：动画插件的先进性，不能只用“过渡是否丝滑”衡量。

一套真正优秀的 3D 动画系统还需要保证移动方向、步态相位、骨骼分层、姿态修正、Root Motion、碰撞、IK 和动画事件在同一时间体系下协同工作。

下一轮应当正式深入 Mixer + Synchronization。先解决“角色向哪个方向、以什么速度移动时，应该如何混合，以及双脚为什么不会乱”，再把 Inertialization、Mask 和 IK 逐步叠加进去。

这样研究，每一轮都能沉淀成我们自己的数学模型、软件模块、可视化工具和自动化测试，而不是再次陷入针对单个现象不断修补的开发方式。

