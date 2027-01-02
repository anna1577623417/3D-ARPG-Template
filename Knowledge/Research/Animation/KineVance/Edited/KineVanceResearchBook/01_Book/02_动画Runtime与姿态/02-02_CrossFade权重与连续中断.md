---
uid: "KV-N-0003"
book: "KineVance"
chapter_no: "02.02"
order: 50
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第三轮 CrossFade"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_第三轮_CrossFade_惯性过渡与中断_技术评审.md"
source_ids:
  - "KV-QA-004"
  - "KV-QA-005"
previous: "01_Book/02_动画Runtime与姿态/02-01_ClipAnimationPlan与PlaybackInstance"
next: "01_Book/02_动画Runtime与姿态/02-03_InertializationRebase与姿态历史"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 02.02 · CrossFade、权重与连续中断

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-004|KV-QA-004]] · [[80_Conversation/TurnFiles/KV-QA-005|KV-QA-005]]

## 问题、结论与技术逻辑

**混合**回答本帧多个动画如何共同生成姿态；**过渡**回答这些权重怎样随时间改变；**过渡请求**是外部控制命令，不等于 Blend 算法。

A→B 过程中请求 C，如果 A、B 当下权重为 0.3 和 0.7，则可记录这组起始权重并随新 Fade 各自衰减，C 从零提高。这样不需要一瞬间移除旧动画，因此骨骼姿态可能连续；但旧 Clip 通常仍继续采样，不是冻结当前骨骼“截图”。

线性 Fade 的教学模型：`w_C(u)=u`，`w_A(u)=0.3(1-u)`，`w_B(u)=0.7(1-u)`。这只解释权重，真实旋转由 Unity 的姿态混合处理。**权重连续不等于骨骼速度连续**，因此仍需研究 Inertialization。

这也说明为什么过渡请求要包含“同名动画重复请求”策略：如果外部在每一帧重复 `CrossFade(Run)` 而播放器每次都把 Fade 从 0 重新计算，实际权重可能永远无法接近目标值。应识别目标是否已经在更快完成的 Fade 中，决定忽略、延续或重启。

对多层叠加还必须区分父层权重和子 Clip 权重。基础层 Walk 80% 并不直接代表最终骨骼贡献 80%，因为局部 AvatarMask 与层合成也会影响最终姿态。

### 从权重连续过渡到姿态连续

**Analysis**　把 A→B 被 C 打断时的权重快照作为切换前后的共同基点，可以从日志判断是否发生权重跳变。快照没有记录骨骼速度，所以还应在同一时间点附近比较输出姿态的变化。对于 [[01_Book/05_编辑器与可视化/05-04_AnimationTransitionLab与图预览调试|05.04]] 中同一条切换序列，若权重已连续而姿态速度仍突变，再用 [[01_Book/02_动画Runtime与姿态/02-03_InertializationRebase与姿态历史|02.03]] 的 Rebase 候选对照。单靠提高采样频率会掩盖部分症状，决策依据应使用同一套输入与采样点。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 源码调用与确切定位

包内源码根目录：`Packages/com.kybernetik.animancer/`。

| 机制 | 源码位置 | 源码能证明的事实 |
|---|---|---|
| 过渡入口 | `Runtime/Core/Nodes/AnimancerLayer.cs:951-1005` | 处理零时长、FadeMode、状态选择、FadeGroup 的建立和复用 |
| 相同目标重复请求 | `Runtime/Core/Nodes/AnimancerLayer.cs:1010-1025` | 当前目标正在更快淡入时可保留其过渡 |
| 过渡组复用 | `Runtime/Core/Nodes/AnimancerLayer.cs:1030-1045` | 优先清理并复用当前状态关联的 FadeGroup，必要时从池中取得 |
| 保存起始权重 | `Runtime/Core/Fades/NodeWeight.cs:9-25` | 保存 `AnimancerNode` 及 `Weight`，**不保存骨骼 Pose** |
| 成组淡入淡出 | `Runtime/Core/Fades/FadeGroup.cs:147-175` | 记录目标节点与所有要淡出的活动节点 |
| 更新时钟 | `Runtime/Core/Fades/FadeGroup.cs:272-291` | 增加 `NormalizedTime`，使用 Graph DeltaTime、父级 EffectiveSpeed 和 FadeSpeed |
| 数学权重计算 | `Runtime/Core/Fades/FadeGroup.cs:328-368` | 新目标从起始权重插到目标权重，其他状态乘以剩余进度 |
| Fade 完成处理 | `Runtime/Core/Fades/FadeGroup.cs:296-324` | 完成后停止/断开淡出的状态（取决于连接策略） |
| Fade 取消与池化 | `Runtime/Core/Fades/FadeGroup.cs:379-405` | 注销 PreUpdate，并清理关联后释放对象到池 |
| Clip 重入 | `Runtime/Core/Nodes/AnimancerLayer.cs:678-765` | 为 FromStart 寻找权重较低的实例，或创建克隆；限制克隆数 |
| 播放模式计算 | `Runtime/Core/Nodes/AnimancerLayer.cs:1190-1251` | 对 Fixed/Normalized/FromStart 模式计算速度和层级时长 |
| 主 Graph 预/后更新 | `Runtime/Core/AnimancerGraph.cs:374-391,1272-1295` | 通过 ScriptPlayable 前后更新；后更新涉及事件 |
| 更新回调入口 | `Runtime/Core/UpdatableListPlayable.cs:32-55` | PlayableBehaviour.PrepareFrame 调用自定义更新列表 |
| 输出动画 Job 插入点 | `Runtime/Core/AnimancerGraph.cs:537-562` | 在最终 Graph 输出之前插入 AnimationScriptPlayable |

#### 2.1 CrossFade 的数学抽象

设目标状态 C 在新过渡开始时权重为 `c0`，目标权重 `c1`，原状态 i 的起始权重为 `wi0`，fade 进度为 `u ∈ [0,1]`，缓动函数 `f(u)`，未指定时为 `u`：

- `w_C(u) = (1-f(u))·c0 + f(u)·c1`
- `w_i(u) = (1-f(u))·wi0`

示例：切换瞬间 `A=.3, B=.7, C=0`，进度 `.5` 时为 `A=.15, B=.35, C=.5`。只有同层权重和原来是 1、目标是 1 等条件成立时，才可推出权重和保持为 1。不要把动画姿态误解为直接对 Euler 角度逐骨骼线性相加。

#### 2.2 过渡中断：取消的是 Fade 控制，不一定是动画节点

当 A→B 未完成而请求 C 时，新 Fade 会读取各活动状态 **当前**权重作为新起点，淡入 C 并淡出其余活动状态。旧过渡控制组可以被清理或复用，但旧 A/B 仍可能继续采样并提供权重，直至结束。另有 `IsAlreadyFadingIn` 特殊规则避免重复目标的无意义重启。

`FadeGroup` 表达的是 **weight-space transition**，不是 **pose-space inertial transition**。前者关心输出贡献比例，后者关心输出姿态及其导数的连续性。

#### 2.3 需要验证的源码级疑点：FixedSpeed 与 FixedDuration

**[T] 静态公式推导与注释之间出现疑似语义不一致，不能在 Unity 未实测前断言是产品缺陷。**

在 `AnimancerLayer.cs:1203-1210,1250` 中，`FixedSpeed` 提供的 `fadeDistance=1`，`FixedDuration` 提供的 `fadeDistance=abs(1-state.Weight)`，`stateFadeSpeed=fadeDistance/fadeDuration`。`FadeGroup.cs:282,351` 中又通过 `u += dt * FadeSpeed` 并将 `StartingWeight` 插向目标。

例如 state.Weight=0.5、传入 duration=0.25、父级速度=1、没有特殊回退时，按这一路径计算：

- FixedSpeed 的 FadeGroup 进度在 0.25 秒到 1。
- FixedDuration 的 FadeGroup 进度在 0.5 秒到 1。

而 `FadeMode.cs:25-75` 中的文字说明对这两个模式给出相反的预期。必须在 Unity 6 中构建精确实验，分别记录 `FadeGroup.NormalizedTime`、`state.Weight`、`RemainingFadeDuration`、帧号和最后完成时间，并排除已有过渡保留、层权重、父级速度影响；再决定是否确有实现或注释问题。这个案例也说明：**不能仅凭命名/注释定义我们自己的 API 合同**。

此外，自定义 `Easing` 使用 `LerpUnclamped`，边界限制是检查而不是自动强行 Clamp；自定义过冲曲线要单独测试负权重与超额权重的行为。源码：`FadeGroup.cs:130-137,331-360,477-490`。

## 工程验证与开放问题


- **待验收**：验收：A→B 在 30%/70% 被 C 打断；记录三条权重、骨骼旋转速度与节点存活。

- **开放问题**：FixedSpeed 与 FixedDuration 的具体行为存在原始源码级疑点，应经 Unity 实测后才能判断。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-001_源研究中全中到权重概念的纠正|S-001 · 源研究中全中到权重概念的纠正]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_第三轮_CrossFade_惯性过渡与中断_技术评审|Animancer_v8_第三轮_CrossFade_惯性过渡与中断_技术评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-004|KV-QA-004]] · [[80_Conversation/TurnFiles/KV-QA-005|KV-QA-005]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/02_动画Runtime与姿态/02-01_ClipAnimationPlan与PlaybackInstance|02.01 · Clip、AnimationPlan 与 PlaybackInstance]]
　·　
下一章：[[01_Book/02_动画Runtime与姿态/02-03_InertializationRebase与姿态历史|02.03 · Inertialization、Rebase 与姿态历史]]

