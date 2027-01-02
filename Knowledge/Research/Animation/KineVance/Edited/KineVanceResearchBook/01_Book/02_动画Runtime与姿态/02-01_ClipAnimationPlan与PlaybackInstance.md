---
uid: "KV-N-0017"
book: "KineVance"
chapter_no: "02.01"
order: 40
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "状态实例与复用"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_第十轮_源码生命周期性能商品化与验收方案.md"
source_ids:
  - "KV-QA-003"
  - "KV-QA-020"
previous: "01_Book/01_架构起点/01-03_动画插件架构与Graph所有权"
next: "01_Book/02_动画Runtime与姿态/02-02_CrossFade权重与连续中断"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 02.01 · Clip、AnimationPlan 与 PlaybackInstance

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]] · [[80_Conversation/TurnFiles/KV-QA-020|KV-QA-020]]

## 问题、结论与技术逻辑

单个 `AnimationClip` 可以被多个动作、多个角色乃至不同 ClipRange 和 TimeWarp 配置共享，但这些绑定不能互相覆盖。推荐将原始资产、不可变编译方案 `AnimationPlan`、角色图上的 Playable State 和每次执行的 `PlaybackInstance` 拆开。

每次播放需拥有独立的时间、权重、事件游标和安全句柄。上一段同名 Clip 仍在淡出时又执行一次同名技能，必须明确“复用状态”“从头播放”“克隆播放实例”的不同语义。Handle 引入 Generation，避免旧动作失效后晚到的回调操作新实例。

可以缓存稳定的数据和少量播放节点，但不能把 MotionProfile、取消窗口、命中效果放进可共享的 Clip 缓存键而缺少实例隔离。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 四层生命周期：避免“复用”成为状态串扰

#### 2.1 Clip Asset（共享）
- `AnimationClip` 是 Unity 资产，多个角色/Action 可引用。
- 不把可变播放速度、当前时间、当前事件回调写回到 Asset 上。

#### 2.2 AnimationPlan（不可变/可缓存）
- 表达从独立 `AnimationBinding` 编译得到的 ClipRange、TimeWarp 解析积分、Marker 数据、过渡默认值。
- **共享键不是 Clip 本身**，至少还需要 Binding 标识 + 内容版本/哈希 + 适用 Rig 约束。
- 修改 Editor 字段时将旧 Plan 置为过期；正在运行的实例如何切换 Plan 需明确契约（通常下一次播放生效）。

#### 2.3 Graph State / Playable（按角色或 Graph 作用域）
- 同一角色上可缓存常见 Idle/Walk/Run State。
- **同 Clip 两个并行实例**（旧技能在淡出，新技能已重新起播）必须有允许同时存在的策略；强制共享一个时间字段会覆盖旧姿态。
- `OnePerBindingSlot`、`ReuseIfIdle`、`AllocateSecondaryForOverlap` 三种复用策略由编译器/调度层选择，而不是新增一个“按每次攻击创建完整 Graph”模式。
- 角色 A 与角色 B 的 PlayableState 不能共享内部时间或 Graph 节点，尽管两者可引用同一个静态 Plan。

#### 2.4 PlaybackInstance（每次执行）
- 含 `HandleId + Generation`、ActionClock 输入、事件游标、是否已经完成、Fade 状态。
- 运行时播放实例的结束与 GraphState 的销毁不是一回事。
- 不把 Combat ExecutionId 错认为 KineVance GraphState ID；前者仅在外部适配层绑定。

#### 2.5 反例
- 共享 Clip→共享整个运行时 State，ActionA 淡出尚未完成时 ActionB 从 0 开始，旧状态被抢时间。
- 在播放请求里每次添加 UnityEvent/委托却不移除，导致第二次攻击回调两次。
- 将完整 AnimationBinding 可变类作为缓存值，编辑器修改配置后已有实例值不一致。

## 工程验证与开放问题


- **待验收**：验收：同 Clip 两种绑定交替播放、旧实例 FadeOut 时重播、场景重载后旧 Handle 不可操作新实例。

- **开放问题**：缓存策略需根据用户角色规模实测，不能凭类数量推断性能。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_第十轮_源码生命周期性能商品化与验收方案|KineVance_第十轮_源码生命周期性能商品化与验收方案.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]] · [[80_Conversation/TurnFiles/KV-QA-020|KV-QA-020]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/01_架构起点/01-03_动画插件架构与Graph所有权|01.03 · 动画插件架构与 Graph 所有权]]
　·　
下一章：[[01_Book/02_动画Runtime与姿态/02-02_CrossFade权重与连续中断|02.02 · CrossFade、权重与连续中断]]

