---
uid: "KV-QA-018"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 9030
source_line_end: 9604
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-018 · 多个阶段语义在skillroute上实现过了，具体参考另一个gpt聊天项目（3D core drive） Skillroute包括skillsatge，每个stage持有一个ad，但是对于单阶段技能这样配置有些过于繁琐，并且之后有了Combat Flow Graph，我可以实现单键单阶段技能，连段 派生，多阶段技能（触发首段自动衔接的连段，一般连段需要…

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：9030–9604。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：多个阶段语义在skillroute上实现过了，具体参考另一个gpt聊天项目（3D core drive）  
Skillroute包括skillsatge，每个stage持有一个ad，但是对于单阶段技能这样配置有些过于繁琐，并且之后有了Combat Flow Graph，我可以实现单键单阶段技能，连段 派生，多阶段技能（触发首段自动衔接的连段，一般连段需要前置战斗上下文和按键，在CFG中这样也能实现。我又有一个构想，就是有事件通知CFG一阶段结束，那么他就能自动的衔接下一段了啊，不过这些是构想，具体还需要结合CFG是重做，暂时不做过多结论）

可见战斗动作和动画紧密联动。对以上展开必要的开放性讨论后，继续KV插件设计和开发与pro v8.0源码研究

思考了 4m 17s

### KineVance · SkillRoute / Combat Flow Graph 协作评审与第九轮源码研究

你这次补充纠正了前面讨论中的一个重要偏差：我们不应该为了“撞墙后提前进入下一动作”，再设计一套独立于 SkillRoute 和 Combat Flow Graph（CFG）的技能阶段系统。

重新查阅「3D core drive」相关架构资料后，可以确认，你此前已经建立了以下设计基础：

* `SkillEntry → SkillRoute → SkillStage → ActionData`，每个 Stage 持有 ActionData。

* `SkillRouteRuntime` 已设计了 `Auto`、`OnInput`、`OnHit`、`OnRelease`、`OnTimer` 等推进触发方式。

* `CombatGraphRunner` 已被纳入旧工程的架构清单，CFG 用于表达动作之间的关系。

* `ActionTimeline` 负责动作归一化时间、事件和取消窗口，MotionProfile 负责位移。

旧架构文档还明确记录了 `NextStage` 和 `NextRoute` 两种推进方向。

因此，“一段动作结束后通知 CFG 自动进入下一段”并不是从零开始的新机制，而是值得在现有 `Auto` 转换逻辑上进一步统一的一种事件驱动方式。

不过，当前资料不足以证明你后来版本的 CFG 已完整支持全部自动衔接、碰撞触发与跨阶段状态迁移。下面会把它们作为重制版的候选设计，而不是已经实现的功能。

### 一、先解决 SkillRoute 和 CFG 的职责重叠

你面临的真实问题，不是功能不足，而是多个系统可能都在回答同一个问题：

> 当前 Action 结束后，下一步应该执行什么？

需要避免的双重流程控制

SkillRouteRuntime

Stage 推进、Transition、CD

CombatGraphRunner

动作节点、分支与连接

同一个 ActionComplete 事件

如果两个系统都独立提交下一动作，可能出现双重推进

我建议先保留两项核心原则：

第一：ActionRuntime 负责报告自身结束的事实，不负责决定下一动作是谁。

第二：同一时刻的下一动作，必须由一个确定的流程仲裁者统一提交。

这个仲裁者将来可能是 CFG Runner，也可能是 Route/CFG 共用的执行服务。现在不必冻结具体类型名，但必须避免 Route 和 CFG 同时执行 `EnterNextAction()`。

### 二、单阶段技能不应强制创建 SkillStage 和 SkillRoute

你现在不喜欢单阶段技能的配置负担，这个问题值得解决。但解决方式应该优先发生在资产编辑层，而不是急着废除已存在的运行时抽象。

| 使用场景      | 作者最直观的配置                | 运行时可以怎样处理       |
| --------- | ----------------------- | --------------- |
| 单键单阶段攻击   | 直接指定一个 ActionData       | 生成统一的单动作执行入口    |
| 普通连段      | CFG 连接 Action A、B、C     | 输入窗口和战斗上下文控制转移  |
| 自动多阶段技能   | CFG 连接多个 Action         | 前一动作完成后自动触发下一动作 |
| 盲僧式二段技能   | Route / CFG 加命中、输入和时间条件 | 保持跨阶段上下文与冷却语义   |
| 复杂蓄力、派生技能 | Route 与 CFG 的组合         | 使用统一流程仲裁，不重复执行  |

注意，表格中的“生成统一入口”并不要求烘焙出额外 SO。它可以是运行时适配对象，或者 CFG 的一个直接引用 ActionData 的节点。

从你旧项目的记录看，CFG 曾经采用过引用已有 Route/Action 资源，而不是生成新动作资产的设计。这个方向值得保留。

### 对自动衔接构想，我建议采用事件事实 + CFG 条件边

候选 CFG：一套图表达四种不同动作关系

例如，`Dash` 完成时发布一个内部执行事实：

```csharp
ActionFinished(
    executionId,
    actionId,
    completionReason);
```

`completionReason` 可以区分正常完成、受阻提前结束、玩家取消等情况。

CFG 接收这一事实后，评估是否存在合法的后继连接，并非接到消息就无条件自动切换。

这样一条边可以表达 `OnCompleted → Spin`，另一条边可以表达 `OnBlocked → Spin`。

但应注意：旧架构已经有 `Auto` 和 `OnHit` 等触发方式，新设计应当先复用已有 Transition Evaluator，避免仅仅换个名字又新建一套规则引擎。

还有一个重要边界：动作真正完成不等于动画 Clip 播完。 Action 的 Duration 可以独立于 ClipLength，动画甚至能在 Gameplay 切换后短暂淡出。因此自动衔接应由 ActionRuntime 的完成事实驱动，而不是由 KineVance 的 Animation End Event 直接驱动。

### 三、阶段结束通知应是同步执行事实，不是普通消息广播

你原来已经有用于 UI、音效等非热路径的消息分发机制。我不建议让 CFG 依赖这条通用消息总线推进战斗动作。

对于阶段切换，建议采用：

```text
ActionRuntime
   │
   ├─ 正常完成
   ├─ 撞墙提前完成
   ├─ 被外部动作取消
   └─ 执行失败
           │
           ▼
    Execution Fact
    ├─ ExecutionId
    ├─ ActionId
    ├─ CompletionReason
    └─ CombatContext
           │
           ▼
      Flow Resolver
    ├─ 时间窗口
    ├─ 输入缓冲
    ├─ 命中条件
    ├─ GameplayTags
    └─ 优先级
           │
           ▼
    唯一的转移提交
           │
           ├─ 下一 ActionRuntime
           ├─ MotionProfile 切换
           └─ KineVance 过渡请求
```

这里有三个值得提前规定的约束。

事件只能报告事实，不能替流程决策者做选择。 比如 `OnBlocked` 可以成为一条 CFG 边的触发条件，但不意味着所有受阻技能都自动进入下一阶段。

流程提交必须有防重入保护。 同一 Tick 中可能同时出现动作时间结束、撞墙和玩家输入。应先收集候选转换，再按明确的优先级选择一次，而不是每收到一个事件就立即改状态。

自动推进与玩家取消必须区分。 例如 Dash 撞墙正常进入 Spin，这是技能自身设计的内部转换；玩家闪避取消 Dash，则是外部动作抢占。它们的伤害、CD、资源和旧 MotionProfile 结算规则可能不同。

至于 CFG 是否完全替代 `SkillRouteRuntime` 的阶段推进，现阶段我倾向于统一执行权威，但暂不决定删掉哪一个模块。先通过三个场景验证：普通单动作、自动多段、需要输入与命中条件的派生动作。

### 第九轮：Animancer Pro 8.0 编辑器与预览源码剖析

这轮的主要问题是：

KineVance 应该先开发什么样的编辑器，才能真正达到你希望的商业插件质量，同时避免早期 ARPG 工程里 Inspector、SO 和 Graph 各自重复实现相同功能？

### 四、重新检查源码后的四个关键发现

| Animancer v8.0 文件                | 实际实现                                   | KineVance 应借鉴什么    |
| -------------------------------- | -------------------------------------- | ------------------ |
| TransitionPreviewWindow.cs       | 预览窗口继承 SceneView                       | 完整 Scene 交互和角色预览   |
| TransitionPreviewWindow.Scene.cs | 使用独立 Preview Scene                     | 不污染实际游戏场景          |
| TransitionPreviewPlayer.cs       | 播放 From/To Transition，手动计算过渡并 Evaluate | 可随机跳转的动作过渡实验室      |
| AnimancerPreviewRenderer.cs      | 使用 PreviewRenderUtility                | 轻量级 Inspector 模型预览 |
| TimelineGUI.cs                   | 显示事件标记、Fade 区间、时间刻度，支持拖动               | 动画时间轴编辑的基础交互       |
| TransitionLibraryWindow.cs       | 独立编辑过渡资产与修正配置                          | 过渡策略的集中可视化         |

这些都是重新从你上传的 v8.0.0 Package 中读取的文件。

其中有两个之前没有讲透的地方。

### 4.1 Animancer 实际使用两种预览路径

第一种是基于 SceneView 的 Transition Preview。 它使用独立的 `EditorSceneManager.NewPreviewScene()`，在自己的 Scene 中实例化角色。适合需要移动相机、查看场景对象的预览工具。

第二种是基于 PreviewRenderUtility 的紧凑预览。 它可以把一个角色渲染在 Inspector 或其他小型区域中，不需要为每个预览都打开完整 SceneView。

这是两种可以并存的方案，不需要只选择一种。

### 4.2 Animancer 的过渡预览不是简单等待真实时间播放

`TransitionPreviewPlayer.cs` 会根据用户所选的预览时间，重建当前应该出现的 From/To 状态、动画时间以及 Fade 权重，然后调用 `Graph.Evaluate()`。

这非常适合做编辑器拖动预览。

但是它也揭示了一项限制：

一个能够随机访问姿态的预览器，不自动等同于能准确模拟任意历史依赖系统的预览器。

例如 Inertialization 依赖上一段姿态和速度；Foot Lock 依赖历史接地点；Flash、KCC 和事件又依赖有序执行过程。

对于这些情况，直接把时间滑块从 0.2 拖到 0.8，不一定能得到与真实连续播放相同的结果。

所以 KineVance 不能只提供一种 Preview。

### 五、KineVance 的编辑器应该怎样组织？

我建议我们不再把动画编辑器设计成一个个彼此孤立的 Inspector，而是提供一个统一的 Animation Workspace。

KineVance Animation Workspace

界面布局概念

Character Preview

Pose / Simulate

Properties

Animation

Attack_Heavy

Clip Range

0.15 – 0.92

Timing

Fit to Duration

Transition

CrossFade

Unified Timeline

0.00 — 1.00

Clip

Rate

Markers

Motion

布局概念图：不同轨道可以统一预览，但具体内容来自各自的资产数据，不意味着由 KineVance 接管 Gameplay Timeline 或 MotionProfile。

与旧工程不同，我希望编辑器有三个清晰的工作模式。

| 模式             | 核心任务                                | 关键价值                      |
| -------------- | ----------------------------------- | ------------------------- |
| Pose Preview   | 拖动时间、查看骨骼和姿态                        | 快速编辑 ClipRange、时间曲线和 Mask |
| Transition Lab | 对比 A→B、硬切、CrossFade、Inertialization | 专门解决你关心的动作瞬闪              |
| Simulation Lab | 按真实顺序执行时间、事件、位移和碰撞                  | 检验 Dash 撞墙、自动衔接及 KCC 协同   |

这里我比较坚定的一点是：不要让 CFG 的开发进度阻挡 KineVance 编辑器的开发。

KineVance 应当能在没有 CFG、ActionData、MotionProfile 的普通 Unity 工程中独立完成动画预览和过渡测试。之后通过适配层读取 ActionData 中的 AnimationBinding，就可以自然接入 ARPG。

### 编辑器底层技术选型

* UI Toolkit：主窗口、Inspector、资产导航和布局。

* PreviewRenderUtility / 独立 Preview Scene：角色模型与动画预览。

* 专用 Timeline：Clip 裁剪、速率曲线、事件和骨骼相位标记。

* Graph Toolkit：作为后续节点编辑器候选，不让 Runtime 依赖它。

Unity 官方确认 Graph Toolkit 在 Unity 6.2 开始以实验性工具包推出，之后不同 Unity 6 版本仍存在较大演进。因此，建议先固定最小支持的 Unity 6 小版本，再决定具体 Graph Toolkit 适配方式。Unity Discussions +1

### 六、本轮还实际建立了一个原创开发原型

这次不只停留在架构讨论。我制作了一份独立的 KineVance Preview Lab 0.1 原型源码包，不依赖 Animancer，也不包含其商业源码。

KineVance Preview Lab — Prototype 0.1

Unity 6 · UPM 结构 · Runtime / Editor asmdef · 原创 C# 源码

下载 Unity 原型源码 ZIP

原型目前包含：

* `PiecewiseRateMap`：我们确定的分段线性速率曲线、解析积分、归一化时间映射。

* `KineVancePreviewLabWindow`：选择模型 Prefab 和 AnimationClip，通过 Unity Playables 手动采样姿态。

* 独立 Runtime / Editor 程序集定义。

* 曲线端点、单调性和非法倍率的 NUnit 测试草案。

可以作为 Unity 6 的本地 Package 导入。打开路径为 Window → KineVance → Preview Lab (Prototype)。当前仅支持单 Clip 和固定示例速率曲线。

我用离线数学检查验证了这条示例速率曲线的积分结果：

I=0.94,\\qquad F(0)=0,\\qquad F(1)=1

并验证了归一化后的时间映射保持单调、ZIP 文件结构完整。

但这里必须明确区分：源码已经生成，数学已离线验证；尚未在 Unity 6 中编译或运行预览窗口。 因此它是供后续集成与修正的研究原型，不是已经完成验收的产品功能。

这恰恰符合我们重启工程时应采取的节奏：每次增加一个独立、可以验证的小模块，而不是一口气扩展数万行框架代码。

### 七、第九轮的架构决策与开发优先级

| 决策               | 当前建议                                   | 状态     |
| ---------------- | -------------------------------------- | ------ |
| 单阶段技能入口          | 允许直接引用 ActionData，不强制创建 Route/Stage 资产 | 原则建议   |
| SkillRoute 与 CFG | 统一流程提交权威，保留已有机制直到迁移验证                  | 开放     |
| Action 完成通知      | 同步执行事实，由流程仲裁者评估                        | 原则建议   |
| KineVance 与 CFG  | Runtime 完全解耦，通过外部适配接口协作                | 建议确定   |
| 动画编辑器            | 优先 Pose Preview、Transition Lab         | 开始原型   |
| 复杂节点编辑器          | 推迟到基础 Runtime/Preview 稳定之后             | 待版本选型  |
| 自定义 Time Warp    | 使用积分归一化，保留独立 SeekPose 语义               | 数学验证完成 |

### 完整源码评审与架构报告

KineVance · 第九轮技术评审

SkillRoute / CFG 协同、Animancer Editor 源码、预览架构、API 边界、开发计划及测试矩阵

下载第九轮完整 Markdown 报告

### 八、下一步应该怎样推进？

本轮实际上让我们的研究方向更加明确了。

你的旧 ARPG 已经有相当完整的战斗动作编排经验，因此在重制时，不必急着让 KineVance 成为第二套 Combat Flow Graph，也不需要替旧 SkillRoute 再开发一套 Stage Runtime。

KineVance 应先把独立动画领域做好：Clip 播放、Time Warping、混合、过渡、骨骼分层、姿态诊断和高质量编辑器。

等这些基础稳定，再通过独立的 ARPG Adapter，把 ActionData 和 CFG 的动作请求转换为 KineVance 能理解的播放与过渡请求。

这样将来无论 CFG 选择重构、合并 SkillRoute，还是继续保留两者的协同，KineVance 都不需要跟着大规模重写。

第九轮已经完成静态源码研究和第一版预览原型交付。下一轮应进入既定的第十轮：运行时性能、Graph 生命周期、资源管理、UPM 商业插件结构与自动化测试。 但在大规模开发前，首要实践任务仍然是把本轮 Preview Lab 在实际 Unity 6 工程中编译、运行和修正。

之前项目开发使用节点处理器这个插件，nodeprocessor，大概是这个  
与graph toolkit相比哪个更好，反正之前的开发体验让我感觉不是很好

思考了 1m 22s

### 结论：KineVance 倾向选择 Graph Toolkit，但不能直接认定它比 NodeGraphProcessor 更好用

你说的应该是 [NodeGraphProcessor](https://github.com/alelievr/NodeGraphProcessor?utm_source=chatgpt.com)，作者是 Antoine Lelievre。它是基于 Unity UI Toolkit 和旧版 `GraphView` 的开源节点编辑框架，采用 MIT 许可证。GitHub

在你准备重制的 Unity 6 动画插件里，我的技术选择是：

优先验证 Unity Graph Toolkit；如果它无法满足动画缩略图节点、复杂自定义节点外观和运行时可视化调试的要求，再选择自研节点视图层，而不是直接回到 NodeGraphProcessor。

原因不是 NodeGraphProcessor 不好，而是 KineVance 的需求已经超过普通数据处理节点编辑器：你希望直接在节点中显示动作画面、预览混合过程、编辑 ClipRange 与过渡，还要支持姿态诊断。

不过我也要纠正一个可能的预期：Graph Toolkit 是新的官方框架，不代表它自动提供更好的 UX。 如果节点布局、资产选择、信息密度和调试工作流没有设计好，换底层框架仍然可能重复旧项目的问题。

### 一、先看两者的实际界面

![GitHub - alelievr/NodeGraphProcessor: Node graph editor framework focused on data processing using Unity UIElements and C# 4.6 · GitHub](https://images.openai.com/static-rsc-4/KMKt4aP3dcpugq6wxKEXexL8xX-d8k9rt7lJwXuYGje4a_CmPtd6Ju6hKJgnj37jamEbAbea1mFoiPPKbVgOWGFW3yQO27Vsdv8gt74hus_jTZI-iha2z1Xj_wzpWWy4IKRNuYhwGn8BVN_Ba6EsdJy8FJ2hp-EolduiGAXowo_xwB9Mk5QelLwhBw-6K54f?purpose=fullsize)

NodeGraphProcessor

成熟的通用节点连接界面，典型示例以数据端口、连线和字段为主。

![Unity’s Graph Toolkit (Experimental), AVAILABLE TODAY in Unity 6.2! - Page 21 - Visual Scripting - Unity Discussions](https://images.openai.com/static-rsc-4/1CoGMezHgXrM15L7IYgTdZ2YA1sLv4MyfwytaxA9xvOiSbb79FKuwD-E1zMiVjpY-N_wh6ZElnZNw7Xxs2JM7cAtA18olZnROi1UTi4uxRCfo6bey07K99atuH4nyjF2xtvX_ii5BKxVR-P9DZHmghdEmv_-C5Mj2ts14H04WJr-4g4LAdBriNHUwJOMi_M5?purpose=fullsize)

Unity Graph Toolkit

官方图编辑框架，具有图属性面板、搜索菜单、节点和其他组织工具。

这两者本质上都是提供节点编辑器的基础能力，而不是已经完成的动画编辑器。

它们都不会因为你给某个节点绑定 `AnimationClip`，就自动生成该动作的动态缩略图、与目标姿态的对比，以及动画播放进度显示。

那些才是 KineVance 真正需要设计的产品功能。

### 二、关键能力对比

| 比较维度                | NodeGraphProcessor       | Graph Toolkit               |
| ------------------- | ------------------------ | --------------------------- |
| 技术基础                | 旧 GraphView + UI Toolkit | Unity 官方新图框架                |
| 节点和连线               | 成熟，可高度自定义                | 官方统一模型与交互                   |
| 自定义节点 UI            | 比较直接，BaseNodeView 等扩展点   | 新版本大幅改善，尤其 6.7              |
| 序列化                 | 自带图资产与数据序列化              | 官方图模型和资产管理                  |
| Undo / Copy / Paste | 已有实现                     | 官方框架内置支持                    |
| 状态机式图               | 需要自己开发                   | 6.7 新增专门的 State Machine API |
| 动画缩略图节点             | 需要自行实现                   | 同样需要自行实现                    |
| Runtime 执行          | 提供图处理机制，但战斗逻辑仍需定制        | 不提供执行后端，需要自己实现              |
| Unity 版本跨度          | 旧版本兼容范围更宽                | 功能随 Unity 6 小版本快速变化         |
| 长期维护                | 依赖开源项目及自行适配              | 官方持续演进，但存在 API 迁移成本         |

两者最大的实际区别是：NodeGraphProcessor 给你较自由的节点视图扩展能力；Graph Toolkit 正在提供更完整的官方图数据模型和编辑工作流。GitHub +2

### 需要特别注意的版本差异

Unity 6.2–6.3

Graph Toolkit 仍主要作为实验性 Package 使用，节点外观深度定制受限。

Unity 6.4–6.6

成为 Editor 内置模块，逐步增加节点样式、工具栏、端口和图形自定义能力。

Unity 6.7 Beta

新增专门的 State Machine 模型和 NodeView<T>，允许向节点直接注入自定义 VisualElement。

尤其是 2026 年 9 月公布的 Unity 6.7 Beta，新增的 `NodeView<T>` 很值得关注。它开放节点根 `VisualElement`，使我们能够添加动画预览、滑块、按钮等自定义界面。Unity Discussions +1

这就意味着，你以前很想要的这种节点不再只是一个比较困难的绕行方案：

KineVance 理想的动画动作节点

Heavy Attack

Animated Pose Preview

0.43

Clip · Attack_Heavy

CrossFade

这是 KineVance 的 UI 目标示意，而不是 Graph Toolkit 已经提供的动画节点控件。

但是，6.7 目前是 Beta，不能为了 `NodeView<T>` 就要求所有购买插件的 Unity 开发者升级到测试版本。

这恰好是当前两种方案最大的取舍。

### 三、为什么你以前使用 NodeGraphProcessor 体验不好？

我认为需要把“框架不好用”和“编辑器产品设计不好用”分开判断。

结合你之前 ARPG 的可视化工具开发经历，主要有四种可能。

### 1\. 它更偏向数据处理图，而你需要的是动作编排图

NodeGraphProcessor 最初主要面向数据处理、节点依赖和条件计算。GitHub

但你的 Combat Flow Graph 更接近：

* 一段动作是什么。

* 在什么条件下能进入另一段。

* 从哪里开始播放目标动画。

* 哪些取消条件当前成立。

* 当前实际执行到哪个动作。

这并不需要每个节点都暴露大量数据输入输出端口。

比如：

```text
不理想：
AttackNode
  ├─ Duration Input
  ├─ Clip Input
  ├─ Speed Input
  ├─ Motion Input
  ├─ Damage Input
  ├─ Cancel Input
  └─ Next Output

更理想：
┌────────────────┐
│ Attack_Heavy   │
│ [动画预览图]    │
│ Duration 0.82s │
└────────────────┘
         │
    [OnCompleted]
         ▼
    Next Action
```

核心数据应该在 ActionData 和 AnimationBinding 中。图节点主要表达动作之间的关系，不应成为第二套完整 Inspector。

### 2\. 把所有东西都做成节点，反而增加编辑成本

对于 KineVance，我不建议以下功能默认采用节点图：

| 功能                   | 更适合的编辑器       |
| -------------------- | ------------- |
| Clip 裁剪、动画速度曲线       | Timeline      |
| 1D/2D BlendSpace     | 参数平面与权重预览     |
| 骨骼 Mask              | 骨骼树 + 三维角色热力图 |
| MotionProfile 三轴位移   | 曲线编辑器 + 运动轨迹  |
| Animation Transition | 过渡矩阵或小型节点图    |
| Combat Flow Graph    | 专门的流程图编辑器     |

你之前想要统一的，是视觉语言、资产操作、预览与调试体验，而不是强制所有功能使用同一种节点图。

### 3\. 运行时模型与图编辑器可能绑定得太紧

我认为这是重制时最应避免的问题。

应当采用：

```text
          Graph Editor
        (Graph Toolkit)
                │
                ▼
         Graph Authoring
         ├─ Node IDs
         ├─ Connections
         └─ Visual Layout
                │
                ▼
         Graph Compiler
                │
                ▼
        Runtime Graph Data
                │
                ▼
        CombatGraphRunner
```

Graph Toolkit 只是一种编辑前端，不应该成为 CombatGraphRunner 的运行时依赖。

实际上，Unity 官方也明确要求开发者自己实现 Runtime 执行逻辑；Graph Toolkit 只提供 Authoring 框架。Unity Editor

这样即使未来 Graph Toolkit API 发生变化，只要保持 Authoring 到 Runtime 的编译契约，我们也不必重写战斗系统。

### 4\. 旧 GraphView 技术本身存在长期维护风险

NodeGraphProcessor 基于 `UnityEditor.Experimental.GraphView`。Unity 的官方 API 文档仍将 GraphView 标注为实验性，并提醒未来可能发生变化或移除。Scripting API: GraphView

这不意味着 NodeGraphProcessor 现在不能正常工作，但对于计划商业化、需要长期适配 Unity 新版本的插件，需要把风险算进去。

同样，Graph Toolkit 也不是没有风险。它在 2025–2026 年持续增加新功能和调整接口，特别是自定义节点视图的能力。官方维护优势与版本迁移成本是同时存在的。

### 四、对 KineVance，我建议这样做技术选型

推荐：三层架构，不让图编辑框架决定 Runtime

KineVance.Runtime

PlayableGraph · Layer · Transition · Time Warp · Sync

KineVance.Authoring Model

稳定资产格式 · 验证规则 · 编译器 · GUID

KineVance.Editor

UI Toolkit

Timeline / Preview / Inspector

Graph Adapter

Graph Toolkit 候选

### 不急于决定最终方案，先做三个小型验证

| 原型        | 要求                      | 判断标准               |
| --------- | ----------------------- | ------------------ |
| G01 动画节点  | 在节点中显示动画缩略图、播放进度、选中状态   | 能否使用稳定公开 API 实现    |
| G02 自定义过渡 | 两个动作之间配置过渡策略和条件         | 连线操作是否直观，Undo 是否可靠 |
| G03 运行时调试 | Play Mode 高亮当前节点与刚发生的过渡 | 能否快速定位执行问题         |

建议使用同一批资产分别实现 G01，必要时再把 NodeGraphProcessor 作为对照组。

还要关注性能：20–50 个动画节点不能全部无条件实时播放动态预览。应先缓存代表性姿态缩略图，只有选中或悬停时才开启有限数量的动态预览，否则大量 RenderTexture 和 Graph 更新可能拖慢 Editor。

### 五、针对你的 Unity 6 重制计划，最终选择是什么？

我会根据目标最低 Unity 版本来决定：

| 目标                         | 我的选择                                               |
| -------------------------- | -------------------------------------------------- |
| 需要尽快发布、兼容 Unity 6.3 LTS    | 不强制依赖新 Graph Toolkit；先完成 UI Toolkit 专用编辑器，图形方案单独验证 |
| 允许要求较新的 Unity 6 版本         | 优先 Graph Toolkit                                   |
| 动画图片节点是硬性需求                | 优先验证 Unity 6.7 NodeView<T>                         |
| 必须近期在旧版 Unity 上实现高度自由的节点视图 | NodeGraphProcessor 仍有现实价值，但应隔离依赖                   |
| 面向长期商业插件                   | 自有稳定数据模型 + 可更换的 Graph 编辑适配层                        |

对你而言，我不建议因为 NodeGraphProcessor 的开发体验不好，就立即用 Graph Toolkit 重写整个 CFG。

更值得优先投入的是 KineVance 的 Animation Preview、Transition Lab、ClipRange/TimeWarp 编辑器，以及能实际显示动画姿态的节点原型。

等这套编辑体验经过验证，我们再决定 CFG 是否迁移到 Graph Toolkit；之前 SkillRoute 的数据模型和战斗运行时可以继续独立演进。

相关技术资料：

[NodeGraphProcessor GitHub 项目](https://github.com/alelievr/NodeGraphProcessor?utm_source=chatgpt.com)[Unity Graph Toolkit 官方文档](https://docs.unity.com/en-us/engine/6000.7/manual/extending-the-editor/gtk-index?utm_source=chatgpt.com)[Unity 6.7：State Machine 与 NodeView 更新](https://discussions.unity.com/t/graph-toolkit-update-in-unity-6-7-beta/1735612?utm_source=chatgpt.com)

一句话总结：NodeGraphProcessor 更自由，Graph Toolkit 的长期方向更值得关注；但真正能改善你旧项目开发体验的，是把动画、时间轴、节点图与 Runtime 的职责重新分开。


