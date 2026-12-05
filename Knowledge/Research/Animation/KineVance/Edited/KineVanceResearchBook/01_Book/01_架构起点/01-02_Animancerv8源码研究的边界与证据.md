---
uid: "KV-N-0001"
book: "KineVance"
chapter_no: "01.02"
order: 20
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "源码初审"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_核心架构深度评审_ADR001-005.md"
source_ids:
  - "KV-QA-003"
previous: "01_Book/01_架构起点/01-01_产品边界与历史起点"
next: "01_Book/01_架构起点/01-03_动画插件架构与Graph所有权"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 01.02 · Animancer v8 源码研究的边界与证据

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]]

## 问题、结论与技术逻辑

Pro 8.0.0 包的静态审计确立了多级职责：`AnimancerComponent` 接收请求，`AnimancerGraph` 管理图与调度，`AnimancerLayer` 管理活动动画，`FadeGroup` 推进权重过渡，Unity Playables 实际采样骨骼。

静态源码能证明类之间如何调用、状态如何注册和边界如何处理，却不能凭此推断运行时姿态一定自然、某方案一定比另一方案快。反编译工具 REA 也不是商业源码复刻的合法开发捷径。

从这一起点，技术研究逐步转向以**行为契约**为中心：确定 Play、CrossFade、SetTime、Stop、Mask、Layer、Event 的可观察行为，用独立 Unity 实验验证，再决定自研数据模型。

技术证据还需要分为三层：第三方源码静态事实、由事实推导出的架构分析、我们将来准备采用的设计建议。比如知道 `FadeGroup` 存在，只能说明 Animancer 用它管理过渡；并不能推出 KV 必须复用同样的类层级。研究中出现的源码行号与说明需归属到特定包版本，版本变更后只能作为检索线索。

对后续 AI 执行而言，每个行为都应配一条可运行的独立实验：最小 PlayableGraph、重复播放同名 Clip、双层混合与异常停止。源码事实为这些实验提供假设，真正结果由 Unity 测试给出。

### 源码观察如何复核

**SourceFact · 史料范围**　收录的《核心架构深度评审》记录了 Component、Graph、Layer 和 FadeGroup 的调用关系。公开版可以定位报告和相应问答。原始商业包不随书提供，本次复核限于公开报告记录。

**Analysis · 核验顺序**　先把报告中的类名和调用点当作历史观察，再把独立实现要验证的行为写成能够测试的输入与输出。例如两次切换之间主动打断，先观察可见权重，再记录姿态。后续 [[01_Book/02_动画Runtime与姿态/02-02_CrossFade权重与连续中断|02.02]] 讨论这两个观测为什么会给出不同结论。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 1. 已验证的调用与数据关系

#### 1.1 对外播放调用链

```text
AnimancerComponent.Play(clip, duration, mode)
    ↓
Graph.Layers[0].Play(States.GetOrCreate(clip), duration, mode)
    ↓
AnimancerLayer.Play(state, duration, mode)
    ├─ 确定 FadeMode、所需状态/克隆、层权重
    ├─ 检查是否已经在较快地 FadeIn
    ├─ 更新 CurrentState / ActiveStates
    └─ FadeGroup: 新建或复用，记录 FadeIn 与 FadeOut 起始权重
         ↓
PlayableGraph 前更新回调：FadeGroup.Update()
         ↓
更新各状态在 Parent Playable 上的权重
         ↓
AnimationMixerPlayable / Layer Mixer → Animator
         ↓
Graph 后更新逻辑：层级事件检查与调度
```

该顺序表达**代码目的与连接关系**；复杂图拓扑下的实际 Unity 内部调度顺序仍需以 PlayMode 测试确认。

**源码定位**（相对 `Packages/com.kybernetik.animancer/`）：
- `Runtime/AnimancerComponent.cs:532-565, 582-583`：外部 Play 转发。
- `Runtime/Core/Nodes/AnimancerLayer.cs:951-1045`：状态选择、重复 Fade 策略、FadeGroup 复用。
- `Runtime/Core/Fades/FadeGroup.cs:147-175, 272-323, 347-368`：目标与权重更新。
- `Runtime/Core/UpdatableListPlayable.cs:32-55`：PlayableBehaviour.Update 调度入口（实际重载为 `PrepareFrame`）。
- `Runtime/Core/AnimancerGraph.cs:1272-1295`：Graph 前后更新列表与事件处理。

#### 1.2 Graph 所有权与销毁

- 可以在外部已有 `PlayableGraph` 内创建包装对象，或创建自己的 Graph。
- 创建时配置前更新/后更新 `ScriptPlayable`，并设置 States 注册表。
- 输出到 Animator 的流程建立 Layer Mixer 并连接到动画输出；不需要 AnimatorController 作为必选状态图。
- 对自有 Graph：可调用 `Destroy()`；对外部持有的 Graph：提供 `DestroyPlayables()` 以只销毁自有子图。这两种清理语义很重要。
- `AnimancerComponent.OnDisable()` 根据策略 Stop / Pause / Continue / Reset / Destroy 处理；`OnDestroy()` 负责 Graph 释放。
- 还有需要释放的 `IDisposable` 列表，主要用于 Animation Jobs 所需原生资源。

**源码定位**：`Runtime/Core/AnimancerGraph.cs:374-423, 477-532, 637-752, 975-1025`；`Runtime/AnimancerComponent.cs:308-380, 477-485`。

**设计启示（非原代码）**：我们应建立显式 `GraphOwnership = Owned | Borrowed`、幂等 Dispose、统一 Job 资源注册及 Editor Preview Graph 独立所有权，避免外部 RigBuilder 等系统被误销毁。

#### 1.3 State、Key、Active 与 Current 不是同一概念

- Graph 层维护按 `Key` 查找状态的全局注册表。
- Layer 另维护其持有的 States 与 ActiveStates，以及最近一次 `Play` 指令指定的 `CurrentState`。
- State 是否活跃并不只由 IsPlaying 决定，还可能因 Weight > 0 或存在 FadeGroup 而活跃。
- State 保存/恢复播放时间、速度、播放状态、父节点；跨 Graph 迁移需要注销旧 Key、销毁旧 Playable、在新 Graph 注册并重新建立 Playable。
- State 时间使用 double，并按 Graph FrameID 缓存读取；`TimeD` 赋值和 `MoveTime` 的事件/Root Motion 语义不同。

**源码定位**：`Runtime/Core/AnimancerStateDictionary.cs:214-323`；`Runtime/Core/Nodes/AnimancerLayer.cs:70-135`；`Runtime/Core/Nodes/AnimancerState.cs:47-105, 304-354, 433-480, 565-656, 742-797`。

**设计启示**：我们应该区别：
- `ClipAssetId`：资源身份；
- `PlaybackInstanceId`：播放实例身份；
- `PlaybackHandle`：生命周期安全的控制句柄；
- `LayerSlot`：混合归属；
- `CurrentCommand`：最新播放请求；
- `ActivePlaybackSet`：当前参与时间推进或姿态混合的实例。

这样能更清楚地支持一段 Clip 同时被两个动作、两层或重入播放使用，而不会把「Clip = 一个 State」变成隐含限制。

#### 1.4 Fade 的真实语义

FadeGroup 记录一个主要 FadeIn 目标、若干 FadeOut 参与者及其各自的**起始权重**。预更新中推进归一化进度，随后计算新权重。常规插值中，目标向指定权重移动，淡出状态按开始时权重衰减；结束时可停止/断开不再需要的状态。

值得注意的边界：

1. **过渡中断**：新过渡可以包含仍有权重的多个旧状态，因此 A→B→C 不等价于「只用 B、C 混合」。
2. **重复请求**：如果目标已经在播放并且更快完成 FadeIn，可能继续已有过渡，而不是重新变慢。
3. **FromStart**：当旧目标还有较大权重时，可使用低权重克隆实例。源码中默认低权重阈值是 0.1，最大克隆计数是 3；到达限额时尝试复用最低权重副本。
4. **Fade 时间**：推进量考虑 Graph deltaTime 与父节点 EffectiveSpeed，并使用绝对值。这是此实现的既有时间语义，不能直接假定符合所有游戏需要。
5. **可配置 Easing**：进度可被自定义函数改变，且权重计算含不钳制插值路径；对越界曲线必须专门测试数值和视觉结果。
6. **连接策略**：默认可能断开权重为 0 的节点；也支持始终保持连接。两者都需要跑 Unity Profiler 比较重建成本与常驻求值成本。
7. **FadeGroup 池**：有对象池与复用逻辑，因此不能将每次 Fade 都理解成固定的无条件新分配。

**源码定位**：`Runtime/Core/Nodes/AnimancerLayer.cs:651-802, 951-1045, 1190-1251`；`Runtime/Core/Fades/FadeGroup.cs:53-137, 147-225, 272-405, 685-724`；`Runtime/Core/Nodes/AnimancerNode.cs:331-414`。

**重要限定**：权重连续 ≠ 姿态速度连续；权重合法 ≠ 动作好看；目前没有 Unity 实测，不能断言快速 AD 变化时一定无抖动。


### 2. 不应该简单沿用到我们产品里的耦合点

这些是**值得重新设计的工程边界**，不是对原库的质量判决。

| 现有实现呈现的耦合 | 我们的独立设计方向 | 需要验证的风险 |
|---|---|---|
| State 与具体 Playable 的生命周期接近 | 播放状态数据与 Unity 适配 Handle 分离 | 状态和 Playable 映射成本 |
| Graph 同时容纳参数、事件、层与更新时间 | 统一 GraphOwner + 可插拔 Scheduler/Services | 过度拆分带来的维护成本 |
| State Key 可来自 Clip 或任意对象 | 资产身份与播放实例身份显式区分 | 对开发者 API 是否足够简单 |
| FadeGroup 同时掌握参与者、进度、权重写入 | TransitionPlan（纯数据）和 BlendExecutor（对接 Playables）分开 | 每帧额外迭代与缓存开销 |
| Playable 内预/后更新处理逻辑 | 明确 `Tick` 阶段和手动更新模式；自动模式用适配器 | Unity 真实评估时序，IK/事件一致性 |
| 过渡融合主要由权重控制 | 先实现可靠 Weight Blend，再引入可选 Inertialization | 动作速度突变，快切姿态 |
| 编辑器展示依赖 Runtime 图状态 | 共享配置 Schema，Preview 使用隔离 Graph | 编辑态场景污染、撤销、Domain Reload |

## 工程验证与开放问题


- **待验收**：验收：每个源码事实配确切文件与位置，所有性能陈述注明测试条件及测试是否实际执行。

- **开放问题**：源码行号会随版本变化；不可将 v8.0 静态结论当作 Unity 6.6 的已实测结论。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_核心架构深度评审_ADR001-005|Animancer_v8_核心架构深度评审_ADR001-005.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/01_架构起点/01-01_产品边界与历史起点|01.01 · 产品边界与历史起点]]
　·　
下一章：[[01_Book/01_架构起点/01-03_动画插件架构与Graph所有权|01.03 · 动画插件架构与 Graph 所有权]]

