---
uid: "KV-QA-002"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 274
source_line_end: 1105
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-002 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：274–1105。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：
==如何进行升级设计呢，我已经有了package包，是否可以逆向得到源码设计==  
==再就是如何改造成更现代性能更好的代码，再就是我没有深入使用过动画系统，可能需要开启多智能体讨论功能==  
==我需要你作为资深动画编辑器软件工程师，来进行一次大型的讨论，你觉得哪些命题和技术问题需要讨论，首先罗列完整的需要讨论的问题，常见的过渡 融合 切换 还有ik 分层 骨骼等等方面是我可以想到的，但是还有哪些呢==

==就是一套需要讨论的技术点，需要你统筹规划，之后启用多智能体展开讨论，定下每个问题的实际开发方案，并估算codex plus套餐可能会用掉多少==

	A：
	思考了 4m 23s

### Unity 动画系统重构：商业级插件架构评审总纲

第一轮 · 技术命题盘点 / 多智能体评审准备 / Unity 6 / Codex Plus

这次我建议采用\*\*大型软件架构评审（Architecture Review）\*\*的方式，而不是直接让 Codex 开始重写动画系统。

你现在需要解决的，其实是三个不同层级的问题：

* 技术研究：Animancer、Unity Mecanim、Playables、Animation Rigging 等现有技术分别解决了什么问题，它们有什么缺陷？

* 产品架构：如何设计一套自己的动画运行时、动画编辑器和动作开发工具，并且做到性能、扩展性、易用性兼顾？

* 工程实施：如何用 Codex 多智能体进行技术争论、方案选型、原型验证、代码审查与持续开发，避免又经历数百次迭代后出现架构混乱？

我的初步判断是：

你应该开发的是一套面向 Unity 6、以 Playables 为基础的模块化角色动画开发框架。

它可以为 ARPG 提供高级动画能力，但不能被 ARPG 的特定业务逻辑绑定。这样才能服务于第三人称动作游戏、格斗游戏、射击游戏甚至普通角色控制项目。

而且我们必须承认一个事实：目前你对动画系统的使用还不算深入，因此第一轮讨论的任务不仅是定架构，还需要识别哪些技术已经理解充分，哪些技术必须通过实验才能决策。

### 一、现有 Animancer Package 能否反向得到源码和设计？

技术上需要区分包中实际存在的内容；法律上则需要区分能否分析与是否有权这样做。

| 你持有的内容                           | 能得到什么          | 建议                 |
| -------------------------------- | -------------- | ------------------ |
| .unitypackage 中包含 .cs 源码         | 可直接查看原始 C# 文件  | 仅在许可允许的范围内阅读、使用    |
| UPM Package，包含 Runtime/Editor 源码 | 可分析其模块、依赖、API  | 可对自有或获授权项目进行结构审计   |
| 只有 .dll                          | 通常含程序集元数据和中间语言 | 不应未经许可反编译受限制的商业资产  |
| Animancer Pro 正版源码               | 可直接阅读产品源代码     | 授权使用不等于可以制作衍生替代品出售 |
| Animancer Lite 的部分源码及 DLL        | 能查看公开部分及授权文档   | 以公开 API 和文档研究功能    |

Animancer 官方说明 Lite 不包含核心系统的完整源码，而 Pro 包含完整源码。Unity Asset Store 的 EULA 也明确限制未经许可的反编译、逆向和从资产中提取源码。具体法定例外取决于法律和授权范围。kybernetik.com.au +1

所以，如果你手上已经有完整 `.cs`，通常无需用 REA 还原源码；如果只有 DLL，不能简单因为已经获得 Package 就认为可以用 REA 反编译并据此制作商业替代品。

### 更适合你的技术分析方法

对自己的旧框架、MIT 开源代码和其他明确授权可分析的程序集，可以使用：

现有系统分析与重构路线

资产与许可证审计

确认来源、版本、源码和授权范围

实现分析

自有源码、获授权程序集、REA、调用关系、性能分析

行为分析

公开文档、合法测试、功能矩阵、边界条件

独立的架构设计与技术选型

重新定义 API、数据模型、Runtime 和 Editor

原型验证 → 性能对照 → 工程实现

我们的目标不是复制出 Animancer 的内部类关系，而是研究它解决了哪些问题，再判断有没有更好的解决方案。

特别注意：较新版本、更多 Burst 或 Jobs、更复杂的数据结构，不自动意味着动画性能更好。 Unity 底层动画采样、混合、骨骼求解本身就有成本。任何性能升级都需要用相同角色、动画和设备进行基准测试。

### 二、总技术地图：16 个领域，112 项核心议题

我把议题分为 16 个领域。它们不是 112 个都要开发的功能，而是 112 个必须作出决定或明确暂缓的技术问题。

优先级定义：

* P0：必须在架构冻结或基础 Runtime 开发前解决。

* P1：首个完整动画插件版本应考虑的能力。

* P2：高级能力，先保留扩展接口，暂不承诺实现。

技术领域总览

01

产品边界与底层架构

P0

02

动画播放与生命周期

P0

03

过渡、切换与中断

P0

04

混合、分层与 Mask

P0

05

Locomotion 与动作连续性

P0

06

Root Motion 与角色移动

P0

07

骨骼、Avatar 与重定向

P1

08

IK、Rigging 与约束

P1

09

程序化动画与运动修正

P1

10

动画事件与战斗语义

P0

11

动画图与可视化编辑器

P1

12

资源导入与数据流水线

P1

13

性能、内存与并行计算

P0

14

时间、物理与网络同步

P1

15

测试、调试与兼容性

P0

16

API、UX 与商业交付

P0

### 01\. 产品边界与底层架构（P0）

首先决定我们究竟是在做播放器、动画框架，还是完整角色动画创作工具。

1\. 技术底座选择：Unity Playables、AnimatorController、Animation C# Jobs 各自承担什么职责？是否需要混合使用？

2\. Animator 的角色：彻底不使用 AnimatorController，但仍使用 Animator 输出骨骼动画，是否是合理的默认方式？

3\. 架构分层：Gameplay、Animation Runtime、Pose Processing、Editor Authoring、Unity Adapter 如何解耦？

4\. 状态机职责：动画状态机与游戏逻辑 FSM 是合并、协作还是完全独立？

5\. 数据驱动：AnimationClip、Transition、State、Graph、AnimationProfile 分别应该如何定义和关联？

6\. 扩展机制：使用接口、继承、组合、节点处理器还是注册式扩展，避免出现庞大的基类体系？

7\. 运行时编排：单角色一个 PlayableGraph，还是支持多 Graph？谁负责创建、连接、重用、释放？

8\. 商业边界：基础动画功能、Locomotion 高级模块、Motion Authoring 和战斗扩展分别属于什么产品？

核心争议： 要不要开发一个类似 UE Animation Blueprint 的完整姿态图，还是先实现 Animancer 式直接动画控制，再逐步提供图编辑能力？

我的倾向是后者。底层小而稳定，上层可配置、可扩展。

### 02\. 动画播放与状态生命周期（P0）

9\. State 身份：同一个 AnimationClip 被多个技能使用，是共享状态还是创建独立状态实例？

10\. 播放句柄：动画 API 返回什么？State Handle、播放实例 ID、可取消的 Transition Handle？

11\. 重复播放语义：播放已经运行的动画时，是重置、继续、复用还是新建实例？

12\. 时间模型：绝对时间、归一化时间、循环次数、播放方向、速度、暂停如何统一？

13\. 生命周期管理：ClipPlayable、Mixer、State、Graph 谁持有谁？中断、禁用、销毁时如何清理？

14\. 动态加载：运行中替换 Clip、换装、换角色、异步加载资源时如何保护状态有效性？

15\. 确定性更新：固定时间步、手动 Evaluate、时间跳转、倒放和编辑器逐帧预览的行为如何定义？

这里需要特别重视 State 与 Playable 的生命周期不能直接画等号。业务上的一个动画状态未必始终对应一个固定 Playable 节点。

### 03\. 过渡、切换、中断与姿态连续性（P0）

这是整套插件最重要的竞争力之一。

16\. CrossFade：线性、SmoothStep、Ease 曲线、可编辑 AnimationCurve 各如何支持？

17\. 混合数学：权重如何归一化？旋转用什么插值方式？层级混合与姿态混合有什么区别？

18\. 中断过渡：A→B 进行到一半又切 C，应该从 A、B 的当前混合姿态过渡，还是直接使用 B→C？

19\. 过渡堆叠：允许同时保留几个历史状态？如何限制活跃 Clip 数量？

20\. 快切问题：快速 AD 切换、攻击取消、短时间反复播放时如何避免抖动与闪姿态？

21\. 惯性过渡（Inertialization）：能否通过历史姿态和速度推算连续过渡，而不是总让两个 Clip 同时采样？

22\. 过渡规则：过渡能否被拒绝、排队、替换？优先级和打断策略由谁决定？

23\. 特殊过渡：从暂停、倒放、不同循环相位、不同骨骼 Mask 的状态切换时如何处理？

其中第 21 项值得单独深入。UE 已经提供 Inertialization 和 Dead Blending 等姿态连续性技术，它们与传统 CrossFade 的目标相似，但求解方法不同。Epic Developer Community

为什么必须研究过渡中断

概念示意：新目标 C 到来时，旧过渡尚未结束。需要定义过渡源是当前混合姿态、历史状态集合，还是单个目标状态。

建议把过渡测试排在最前面：这类缺陷往往不是编译错误，而是人物动作偶尔抽搐、不自然或突然失去连续性。

### 04\. 动画混合、分层与骨骼 Mask（P0）

24\. BlendSpace 1D：速度混合如何插值，如何处理稀疏样本和非均匀采样点？

25\. BlendSpace 2D：使用三角剖分、RBF 还是其他权重插值？如何限制外推？

26\. Layer 模型：基础层、上半身层、受击层等是否动态创建？顺序怎么控制？

27\. Override / Additive：覆盖式与加法式动画有什么不同？加法动画的参考姿态如何定义？

28\. AvatarMask：Humanoid 与 Generic 骨骼的遮罩如何统一？如何处理子骨骼继承？

29\. 权重与冲突：多个 Layer 修改同一骨骼时，权重、归一化和优先顺序怎么计算？

30\. 同步组：走路和跑步混合时，如何让脚步相位保持同步？

31\. 动态混合：奔跑时瞄准、挥刀时转头、举盾时受击能否同时作用，并且自然恢复？

Unity 的 AnimationLayerMixerPlayable 已提供 AvatarMask 以及 Layer 混合能力，不应在不了解现成能力的情况下自行重新实现全部骨骼混合。docs.unity3d.com

### 05\. Locomotion 与动作连续性（P0）

这是你之前在 Unity 框架中没有彻底解决、但在 UE 示例中感受到明显差距的部分。

32\. 移动输入与实际速度：动画应该根据输入、速度、加速度还是预测轨迹驱动？

33\. Strafe：前后左右移动时，如何保持角色面向不变，又让下肢运动自然？

34\. Start / Stop / Pivot：起步、刹车、急转身是否需要独立动作？怎样选择？

35\. 步态同步：Idle、Walk、Jog、Sprint 之间如何保持腿部动作和落脚时机一致？

36\. Stride Warping：如何自动缩放步长，避免角色实际移动速度与动画步速不一致？

37\. Orientation Warping：如何让运动方向变化时腿部调整，而不是强行旋转整个角色？

38\. Distance Matching：停止、起步和落地动画是否应该依据剩余距离而不是播放时间推进？

39\. Turn in Place：原地转向、移动中转向、根骨旋转如何协调？

40\. 空中运动：Jump、Fall、Landing、空中攻击与落地恢复如何同步？

41\. 高级动作匹配：Motion Matching、Pose Search、Trajectory Prediction 是否需要，还是作为可选独立模块？

UE 的 Lyra、Locomotion 与 Pose Warping 文档非常值得成为这一轮讨论的对照研究材料。它们提供了 Stride Warping、Distance Matching 和运动方向修正等不同方法。Epic Developer Community +2

但不要直接从 Motion Matching 开始。没有成熟动画库、轨迹特征定义和性能基准时，这个方向很容易把项目扩大成另一个大型研发工程。

### 06\. Root Motion、位移曲线与 KCC（P0）

这个领域必须结合你的三轴 MotionProfile 和现有 KCC 设计来讨论。

* 位移权威来源：角色位置由 KCC 决定、Root Motion 决定，还是混合控制？

* Root Motion 提取：如何正确提取位移与旋转增量？循环、重定向、动画混合后如何计算？

* MotionProfile 表达：X/Y/Z 曲线分别代表绝对位移、速度还是归一化形状？坐标系如何定义？

* 复合运动：动画自身 Root Motion、额外技能冲刺和外部击退如何叠加或竞争？

* 运动修正（Motion Warping）：攻击追踪目标时，如何将动画运动调整至期望位置而不破坏姿态？

* 碰撞协调：Root Motion 的期望位移被 KCC 碰撞阻断后，动画如何反馈并防止滑步？

* 时间同步：攻击前摇、有效帧、后摇、动画播放速度和实际移动曲线如何保证一致？

* 离线提取工具：采样、关键帧压缩、全局曲线拟合、误差检测、轨迹可视化怎样设计？

这一模块的争论应该围绕一个统一模型：

```text
动画期望运动
      +
技能附加运动
      +
外部运动影响
      ↓
运动请求组合器
      ↓
角色运动求解（KCC / Physics）
      ↓
实际位移与碰撞结果
      ↓
姿态、脚步与运动修正
```

这只是建议的职责模型，还不是已经验证的 Unity 执行顺序。动画图 Evaluate、Root Motion 获取、KCC 更新、地面探测和 IK 求解的真实先后顺序，需要专门做实验验证。

### 07\. 骨骼系统、Avatar 与动画重定向（P1）

* Humanoid / Generic：是全覆盖还是优先支持一种？不同类型带来什么能力与成本差异？

* 骨骼语义：如何表示 Root、Hips、Spine、Foot、Hand、Weapon Socket 等语义骨骼？

* Avatar 与 Retarget：不同身高、体型、骨长和默认姿态的角色如何复用动作？

* 骨骼空间：Local、Parent、Model、World Space 如何统一，避免坐标变换错误？

* 骨骼拓扑：可否支持非人形、四足、尾巴、多手臂或缺少特定骨骼的模型？

* 动画资源有效性：如何检测缺失骨骼、错误轴向、异常缩放和不兼容 Avatar？

* 运行时绑定：换角色、换骨架时怎样安全重建 AnimationStream Handle，避免无效引用？

需要注意，你不需要重写 Unity 的蒙皮、骨骼压缩和完整 Humanoid Retargeting。优先利用 Unity 已有能力，同时为自定义骨骼处理提供扩展接口。

### 08\. IK、Animation Rigging 与约束系统（P1）

* IK 算法选择：Two-Bone IK、CCD、FABRIK 和解析求解分别适用于哪些需求？

* 脚部 IK：斜坡、楼梯、台阶、不同脚长和不平地形如何放置脚掌？

* 脚步锁定：脚掌接地后怎样避免脚滑，同时处理移动平台与突然转向？

* 手部 IK：双手持武器、攀爬、抓取和换枪动作如何协调？

* LookAt / Aim：头部、脊柱、上肢的瞄准权重如何分配并限制扭转角度？

* 约束系统：Position、Rotation、MultiAim、Parent、TwoBone 等约束如何配置、排序和混合？

* IK 执行位置：应该在基础姿态混合前、混合后、Root Motion 修正后还是最终输出前执行？

* Animation Rigging 集成：直接兼容 Unity 官方 RigBuilder，还是自己开发全部约束框架？

Unity 官方 Animation Rigging 已基于 Animation C# Jobs 提供约束工具链。Unity 6 的相应稳定包版本中包含 1.4.1。Unity Editor +1

我强烈倾向于先兼容现有 Animation Rigging，再验证是否有必要开发自己的 IK Solver。这能大幅降低研发成本和出错风险。

### 09\. 程序化动画与高级运动修正（P1/P2）

65\. 程序化姿态：呼吸、身体倾斜、重心偏移、受击后仰等如何叠加在基础动画上？

66\. 骨骼空间修正：修改单根骨骼、多骨链和整个人体姿态时，如何保持数学一致性？

67\. 姿态惯性：位置、旋转、角速度的姿态缓冲与平滑如何实现？

68\. 运动适配：Motion Warping、Stride Warping、Orientation Warping 是复用一套 Solver，还是独立处理器？

69\. 骨骼弹性与次级运动：头发、披风、尾巴、胸部装备等是否纳入动画插件，还是交给物理/其他插件？

70\. Pose Cache：哪些姿态可以缓存复用？缓存键如何包含时间、参数、Avatar 和混合权重？

71\. 高级姿态工具：姿态保存、镜像、Pose Search、Motion Matching 是否值得建立统一的 Pose 数据接口？

这部分很容易陷入过度设计。首版只需要让开发者能够插入自定义 Animation Job，不必立即实现完整程序化动画套件。

### 10\. 动画事件与 Gameplay 语义（P0）

72\. 事件时间轴：事件基于秒、Normalized Time、Frame、循环次数还是特定动作阶段？

73\. 事件类型：瞬时事件、持续窗口、事件区间的进入/退出应怎样表达？

74\. 事件执行语义：暂停、倒放、跳过时间、中断动画时，事件是否触发或补发？

75\. 动画混合期间的事件：低权重动画是否仍触发攻击判定、脚步声或 VFX？

76\. Gameplay 与 Animation 分离：事件负责发通知，还是允许直接控制技能状态、Hitbox 和角色运动？

77\. 取消窗口：Combos、Cancel、Branch、输入缓冲与动画事件怎样配合？

78\. 事件来源：Clip 内事件、独立事件轨道、SO 配置和 Timeline Marker 如何合并、去重并处理冲突？

我建议为普通动画事件与战斗语义事件建立明确边界。例如脚步声、表情、普通 VFX 与攻击有效帧，不应拥有完全相同的权威级别。

### 11\. Animation Graph 与可视化编辑器（P1）

79\. 图模型定位：State Graph、Blend Graph、Pose Graph、Transition Graph 是独立图还是统一图？

80\. 图执行方式：编辑器节点直接映射运行时节点，还是先编译为轻量运行时结构？

81\. 节点类型：Clip、Blend、Layer、Mask、Pose Modifier、IK、Output、SubGraph 各需要什么输入输出？

82\. 参数系统：强类型参数、参数黑板、表达式、条件、默认值和动态绑定如何实现？

83\. Graph 嵌套：子图、可复用节点组合和跨角色模板如何设计，避免无限复杂的巨型 Graph？

84\. 过渡编辑器：如何可视化 A→B→C 的混合权重、姿态差异和中断效果？

85\. 编辑器交互：GraphView、Graph Tools Foundation、UI Toolkit 或自研画布该如何选择？分别有什么版本风险？

86\. 实时预览：如何在编辑模式中手动控制 PlayableGraph，并预览混合、IK、运动轨迹和事件？

87\. 多人协作与版本管理：节点数据如何序列化，防止顺序变动产生大量无意义 Git Diff？

88\. 编辑器 UX：统一搜索、撤销重做、复制粘贴、节点分组、错误提示、资源引用选择和快捷键如何规划？

对于编辑器，我建议先做 Preview + Timeline + State Inspector + Debugger，再做完整的 Graph。

否则容易花大量时间画出漂亮的节点，却迟迟没有稳定的底层动画行为。

### 12\. 动画资源导入、转换与制作流水线（P1）

89\. 导入支持：FBX、外部动画 Clip、Humanoid、Generic、外部 DCC 工具导出的资源如何管理？

90\. 动画数据分析：如何自动提取 Root Motion、速度、加速度、方向、足部接触点和循环周期？

91\. 曲线处理：如何进行滤波、关键帧简化、样条拟合、切线计算和误差约束？

92\. 动画编辑能力：支持剪切、重定时、Loop 编辑、Offset、Mirror、Root Motion 修正到什么程度？

93\. 离线烘焙：哪些昂贵计算应在导入时完成，而不在运行时重复执行？

94\. 数据依赖与更新：源 FBX 更新后，派生 SO、事件、MotionProfile、图资源如何安全重新生成？

这部分可以直接利用你原来的 X/Y/Z 三轴 MotionProfile 系统。但需要先重新定义曲线的数学语义，再讨论改进曲线拟合算法；不要只改 Inspector 外观。

### 13\. 性能、内存与并行计算（P0）

95\. 性能基线：AnimatorController、纯 Playables、自研 Runtime、Animancer 在同一测试场景中如何公平比较？

96\. 性能目标：单角色耗时、100 个角色耗时、GC Alloc、峰值内存、CPU 主线程和 Worker Thread 成本如何设定？

97\. PlayableGraph 拓扑：动态图重建与持久节点重用，哪种在不同负载下更高效？

98\. Blend 成本：多层、多 Clip、多骨骼 Mask 的真实代价是什么？权重为零是否能可靠跳过无效计算？

99\. Animation C# Jobs / Burst：哪些数学或骨骼修正工作适合并行？哪些调用受 Unity 主线程限制？

100\. 内存分配：对象池、状态缓存、无 GC 热路径、NativeArray、数据局部性如何设计？

101\. 大量角色优化：LOD、Culling、低频更新、共享动画数据和远距离角色动画简化如何实现？

102\. 蒙皮瓶颈：动画采样、骨骼处理、Skinned Mesh CPU/GPU 工作应如何分别衡量，避免优化错地方？

Unity Profiler 已有包括 `Animator.ProcessAnimations` 在内的动画性能标记，可用于区分动画系统各阶段成本。手册: 性能分析器标记参考

关键原则：先测量，再决定是否需要 DOTS、Burst、Native 容器或自定义内存管理。 不应为了所谓现代化，把一个可以稳定运行的 Playables 系统改造成复杂的 ECS 架构。

### 14\. 时间系统、物理与网络同步（P1）

103\. 更新时钟：Update、FixedUpdate、Animator 更新与手动 Evaluate 如何统一？

104\. 物理耦合：Root Motion、KCC、Rigidbody、地形探测和 IK 的计算顺序如何确定？

105\. 暂停与慢动作：全局 TimeScale、角色局部速度、HitStop、子弹时间如何兼容？

106\. 网络同步：同步状态、动画参数、播放时间，还是同步最终姿态？远端角色如何平滑显示？

107\. 回滚与重放：状态、时间、Root Motion 和事件能否恢复到历史时刻？哪些 Unity 动画计算不能保证确定性？

### 15\. 测试、调试、质量与兼容性（P0）

108\. 测试体系：EditMode、PlayMode、运行时集成测试、性能回归分别覆盖什么？

109\. Golden Tests：能否保存标准角色姿态、根运动轨迹和事件序列，用于自动比较回归？

110\. 极端测试：高频动画中断、反向播放、相同 Clip 重入、资源卸载、角色销毁、无效 Avatar 如何处理？

111\. 调试器：实时查看 Graph 节点、权重、速度、时间、事件、状态和骨骼修正结果如何实现？

112\. 质量门禁：Unity 版本、平台、IL2CPP、Mono、Domain Reload、Assembly Reload 和包升级如何验证？

首版不需要所有测试都自动化，但任何会影响整个框架的数据模型与生命周期，都必须尽早建立自动测试。

### 16\. API、UX 一致性与商业交付（P0）

这一领域不单独增加运行时算法议题，而是对前面全部 112 项施加产品约束：

* 公共 API：新用户能否用三到五行代码播放动画？高级用户能否完全自定义？

* 一致性：组件、菜单、SO、参数、节点、Inspector 的命名和交互规则是否统一？

* 包结构：Runtime、Editor、Samples、Tests、Documentation、Optional Integrations 是否独立？

* 版本管理：API 废弃策略、Semantic Versioning、迁移工具、自动更新测试如何规划？

* 可售卖性：许可证、源码权属、依赖声明、兼容矩阵、示例、文档、错误诊断和用户支持是否完整？

这正是你重启项目时最应该纠正的地方：不允许为了完成眼前一个功能，随意增加新的 Inspector 设计范式、新菜单分类或新配置类型。

### 三、从 112 项议题中，优先组织哪些重大技术辩论？

不是所有问题都值得启动多智能体。大多数实现细节可以由一个工程师根据既定架构完成。

真正值得投入多智能体的，是那些存在多个合理方案、会影响其他模块，并且重构代价较高的决策。

| 决策编号    | 架构争论                                 | 我的初步倾向                       |
| ------- | ------------------------------------ | ---------------------------- |
| ADR-001 | 纯 Playables vs AnimatorController 混合 | Playables 核心，Controller 可选适配 |
| ADR-002 | 一个 Graph vs 多个 Graph                 | 单角色统一 Owner，允许扩展             |
| ADR-003 | State Graph vs Pose Graph            | 基础独立，按需组合                    |
| ADR-004 | State 与 Playable 一一绑定吗               | 不应强制绑定                       |
| ADR-005 | CrossFade vs Inertialization         | 先可靠 CrossFade，再验证惯性方案        |
| ADR-006 | 过渡中断是快照还是堆叠                          | 实验比较，不先定结论                   |
| ADR-007 | 2D BlendSpace 使用什么算法                 | 三角剖分作为候选基线                   |
| ADR-008 | 复杂 Locomotion 如何构建                   | BlendSpace + 相位 + 高级运动修正     |
| ADR-009 | Root Motion 与 KCC 谁拥有最终位移            | KCC 管最终位移，动画提供期望运动           |
| ADR-010 | IK 自研还是集成                            | 首选官方 Animation Rigging       |
| ADR-011 | 动画事件与战斗事件关系                          | 分离语义、统一时间接口                  |
| ADR-012 | 图实时执行还是编译后执行                         | 倾向编译后数据模型                    |
| ADR-013 | 自定义动画 Jobs 的边界                       | 插件式支持，不重造整个骨骼引擎              |
| ADR-014 | 何时使用 Burst / Jobs                    | 由测量决定                        |
| ADR-015 | Editor 与 Runtime 数据如何统一              | 单一规范化数据模型                    |
| ADR-016 | Humanoid / Generic 支持策略              | 核心兼容，复杂功能分阶段                 |
| ADR-017 | Graph 资源如何保证可迁移                      | 稳定 ID、版本化数据、迁移器              |
| ADR-018 | 如何对比 UE 的高级 Locomotion               | 使用固定动画集和动作测试场景               |

每一份 ADR（Architecture Decision Record）最终应该包含：候选方案、技术原理、原型证据、性能结果、优缺点、工程成本、最终选择、拒绝其他方案的原因，以及未来重新评估的触发条件。

尤其是 ADR-005、006、008、009、012，我不会允许它们只靠 AI 互相辩论就定案。 必须有最小可运行实验，否则多个模型可能只是用不同措辞重复同一个未经验证的假设。

### 四、多智能体讨论应该如何组织？

你提到还没有深入使用过动画系统。我认为这里最重要的不是让更多 AI 同时写代码，而是让不同智能体从不同专业立场提出设计、反驳、验证。

我建议建立一个 Animation Architecture Council（动画架构评审组）。

### 1\. 智能体分工

主架构师 / 决策协调者

统一架构原则、组织讨论、裁定冲突、维护 ADR

Runtime Engineer

Playables、State、Graph、生命周期

Animation Engineer

混合、过渡、Locomotion、姿态数学

Rigging Engineer

骨骼、IK、Retargeting、Animation Jobs

Editor Engineer

UI Toolkit、Timeline、Graph、UX

Performance Engineer

Profiler、Burst、GC、基准测试

QA / Reviewer

反例设计、测试、API 破坏性、风险

开发者最终审批

审核范围、演示效果、测试结果、架构取舍和成本

这不需要七个 Agent 每次全部出动。例如研究动画过渡，只需要动画算法、Runtime、性能、QA 四个专业角色。

Codex CLI 目前有多智能体工具、Agent View 和 Worktree 支持，因此可以组织有隔离工作区的并行研究；是否能按预期运行还取决于客户端版本和账户配置。OpenAI Help Center

### 2\. 每个重大命题采用五轮讨论

* 理论研究

    从 Unity 官方文档、相关论文、开源项目和现有实现出发，确认技术原理与适用边界。

* 独立方案设计

    不同智能体分别提出 A、B、C 方案，先避免共享结论导致相互迎合。

* 对抗性评审

    专门寻找性能陷阱、姿态错误、时间同步问题、扩展性问题以及隐藏的业务耦合。

* 最小实验验证

    在单独的 Unity Animation Lab 中实现候选方案，记录真实表现和 Profiler 数据。

* 决策冻结

    由主架构师汇总 ADR，给出采用方案、保留方案、拒绝方案、验收条件和未来升级路径。

这里有一个重要制度：智能体只能提出建议，测试结果决定技术事实，最终设计由统一架构负责人批准。

这样可以减少你之前遇到的 AI 逐渐陷入局部最优、连续修补造成框架不一致的问题。

### 五、先建设 Animation Lab，再重建正式插件

我不建议直接在正式的 ARPG 模板里面验证所有技术。

先建立独立 Unity 6 Animation Lab，里面有固定角色、固定动画集合和标准测试场景。

| 验证场景                  | 必须验证的效果             |
| --------------------- | ------------------- |
| Test 01 — Playback    | 播放、循环、倒放、暂停、跳转      |
| Test 02 — Transition  | A→B→C 快速打断，无异常姿态    |
| Test 03 — Locomotion  | 八方向移动、起步、停止、180° 转向 |
| Test 04 — Layer       | 下半身跑步，上半身攻击或瞄准      |
| Test 05 — IK          | 楼梯、斜坡、双脚贴合、持武器      |
| Test 06 — Motion      | Root Motion、冲刺、碰撞阻断 |
| Test 07 — Performance | 1、10、50、100 个角色的负载  |
| Test 08 — Editor      | 拖动时间、循环预览、撤销和重载     |

每个场景保留视频、Profiler 截图、测试数据、复现步骤。

尤其在性能方面，要把 Runtime C# 管理成本、底层动画采样、Animation Jobs、骨骼变换更新和渲染蒙皮分开衡量。

我们追求的不是在毫无性能证据时宣称“比 Animancer 快 30%”，而是能够指出具体改进发生在哪一层，以及在什么测试条件下成立。

### 六、Codex Plus 额度：这项工程会消耗多少？

我核查了 OpenAI 当前的官方说明。截至 2026 年 11 月 23 日，Plus 的 Codex 工作量并不是固定的“一个任务扣一次”。

根据模型、推理强度、输入代码体积、工具调用和任务长度，实际消耗差异很大。

Plus 官方五小时本地消息参考范围

不同模型的官方估计，非保证数量，也不是每周额度。

GPT-6 Astra

5–45

GPT-6.1 Sol

15–160

GPT-6 Luna

350–3,000

横条仅用于示意不同模型的相对额度数量级，不是可直接相加的资源容量。还可能受每周限制。OpenAI Help Center

官方也说明，从 2026 年 12 月开始，Plus、Pro、Business 的 ChatGPT 与 Codex 将逐步共享按 token 衡量的使用额度，届时需要按账户实际用量重新校准。OpenAI Help Center

### 按我们的项目规模估算

我会用“独立 Codex 工作包”估算，而不是把每条聊天消息当成一个任务。一个工作包可能包括阅读若干文件、提出方案、编写代码、执行测试和修复。

| 阶段            | 估计工作包    | 内容                                  |
| ------------- | -------- | ----------------------------------- |
| 完整架构评审        | 25–50    | 研究 18 项 ADR、对抗评审、技术规范               |
| 核心原型验证        | 25–55    | Playables、混合、中断、IK、Editor 预览        |
| Runtime Alpha | 70–140   | API、State、Layer、Events、Tests        |
| Editor Alpha  | 60–130   | Inspector、Timeline、Preview、Graph 初版 |
| 高级功能及商业化      | 150–350+ | Locomotion、Warper、优化、兼容、文档          |

这些是工程规划估算，不是 OpenAI 官方任务数，也不能直接换算为固定 token、美元或订阅重置次数。

如果所有工作都经过多智能体讨论，同一问题可能有 3–5 个 Agent 分别阅读资料和推理，再加上一轮汇总，消耗会明显增加。

因此我建议只对 18 项重大 ADR 使用多智能体，而不是对每个 C# 类都进行一次完整辩论。

### 三种实际使用策略

| 策略    | 模型与用法                      | 适合程度   |
| ----- | -------------------------- | ------ |
| 节省额度  | 低成本模型做资料整理和普通任务，高能力模型审查    | 适合长期项目 |
| 均衡方案  | Sol 负责常规开发，Astra 负责复杂设计与难题 | 最建议    |
| 高强度方案 | 多个高能力 Agent 同时研究和开发        | 额度压力较大 |

如果想真正知道 Plus 能承担多少，我们应当在正式编码前做一次额度标定实验。

具体做法是：先测量五项真实工作——一次架构研究、一次多 Agent 评审、一次 Runtime 编码、一次 Unity 测试修复、一次代码审查。记录前后使用额度，然后按计划的工作包数量外推。

这比单纯估算“需要几百万 token”可靠得多。

在不增加订阅费用的前提下，我认为 Plus 可以用于启动完整的架构评审和基础原型，但不应预设能够在一个月内完成 112 项议题对应的全部商业功能。

### 七、我建议的实施阶段

### 阶段路线

规划建议

| Phase 0 | Package 审计、需求冻结、架构研究、重大 ADR不正式开发复杂功能                         |
| ------- | ------------------------------------------------------------ |
| Phase 1 | 可运行的 Animation Kernel：Playback、Transition、Mixer、Layer、Events |
| Phase 2 | Editor Preview、Timeline、Graph 初版、运行时 Debugger                |
| Phase 3 | 高级 Locomotion、IK 集成、Root Motion 与 MotionProfile              |
| Phase 4 | 压力测试、兼容性、文档、示例、商业发行                                          |

对应的代码结构，我建议先从这种模块化划分出发：

```text
Packages/com.yourstudio.animation/
│
├── Runtime/
│   ├── Core/
│   ├── Playables/
│   ├── States/
│   ├── Transitions/
│   ├── Mixing/
│   ├── Layers/
│   ├── Events/
│   └── Diagnostics/
│
├── Editor/
│   ├── Inspectors/
│   ├── Preview/
│   ├── Timeline/
│   └── Graph/
│
├── Integrations/
│   ├── AnimationRigging/
│   └── CharacterMotion/
│
├── Tests/
├── Samples~/
└── Documentation~
```

这只是初始模块边界，不是最终类设计。是否每个目录独立 `asmdef`，要依据实际依赖关系和编译成本决定。

### 架构评审需要留下的文档

建议把全部讨论结果保存在仓库内，避免长期只依赖 AI 聊天历史。

```text
Architecture/
├── 00_Product_Scope.md
├── 01_System_Architecture.md
├── 02_Animation_Concepts.md
├── 03_Runtime_Contracts.md
├── 04_Editor_UX_Standards.md
├── 05_Performance_Baselines.md
├── 06_Test_Strategy.md
├── 07_Roadmap.md
│
├── ADR/
│   ├── ADR-001-Playables-Architecture.md
│   ├── ADR-002-Graph-Ownership.md
│   └── ...
│
├── Experiments/
│   └── ...
│
└── Agent_Reviews/
    └── ...
```

每个技术实验都必须指向某一项 ADR，代码实现必须能追溯到已批准的设计决定。这样后续 Codex 才不会在缺乏上下文时随意重构已经稳定的模块。

### 八、最终优先级：先研究这 6 个决定整个系统上限的问题

虽然我们整理了 112 项议题，但我认为第一批真正值得集中资源研究的，是下面六项。

01

Unity Playables 能提供什么，边界在哪里？

决定我们有没有必要自行开发姿态计算引擎。

02

怎样设计真正可靠的动画过渡系统？

决定快速切换、战斗取消和自然动作连接的基础。

03

如何实现 UE 级别的自然 Locomotion？

决定动画系统的视觉表现与先进程度。

04

Animation Layer、IK 和程序化姿态应该如何构成处理流水线？

决定后续高级动画能力能否自然扩展。

05

Root Motion、KCC 与自定义 MotionProfile 怎样协作？

决定你的动画插件与战斗系统能否真正融合。

06

怎样设计 Runtime 数据模型与可视化 Authoring？

决定能否避免再次出现编辑器、SO 和运行时设计不一致。

我的总体判断：现在不应该进入大规模编码阶段。

你已经经历过一次十万行级别、持续数百次 AI 任务的工程迭代。这次最大的升级，不是某个新算法、新的 Graph Editor 或更激进地使用 Burst，而是让整个研发过程从“需求驱动的连续补丁”升级成“架构决策驱动的可验证工程”。

下一步最合理的是先进行 ADR-001：Unity 动画技术底座与职责边界评审。由 Runtime、动画算法、性能和编辑器四个技术立场分别提出候选架构，比较它们对播放、混合、IK、预览、可扩展性和性能的影响，再决定我们的 Animation Kernel 应该长什么样。

等这项决定有了充分依据，再逐一推进其他 ADR。多智能体可以通过 Codex 的相应能力组织，现阶段我还没有实际启动这些子智能体，也没有对你本地的 Package 进行扫描。

