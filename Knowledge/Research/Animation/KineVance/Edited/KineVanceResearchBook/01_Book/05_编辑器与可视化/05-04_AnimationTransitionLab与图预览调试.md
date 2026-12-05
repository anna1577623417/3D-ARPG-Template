---
uid: "KV-N-0026"
book: "KineVance"
chapter_no: "05.04"
order: 220
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第九轮预览"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_第九轮_CFG协同与编辑器预览架构评审.md"
source_ids:
  - "KV-QA-018"
  - "KV-QA-019"
previous: "01_Book/05_编辑器与可视化/05-03_动作缩略图节点与事件轨道UX"
next: "01_Book/06_MotionMatching高级算法/06-01_MotionMatching解决什么问题"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 05.04 · Animation Transition Lab 与图预览调试

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]] · [[80_Conversation/TurnFiles/KV-QA-019|KV-QA-019]]

## 问题、结论与技术逻辑

一套商业级动画工具不只是能播放 Clip，还要解释为什么它在 A→B→C 的快速切换中抖动。Transition Lab 至少要能显示当前 Clip、权重、过渡剩余时间、骨骼姿态差与角速度，能在同一场景按真实时序比较 CrossFade 与 Inertialization。

Graph 编辑器负责资源引用和过渡关系，不一定参与运行时图执行；经过 Authoring Compiler 转成稳定 Runtime 数据。避免把复杂 GraphView 类型传进 KineVance 的 Kernel。

诊断窗口应支持固定机位、标准照明、慢放、暂停、分段录制和最短复现脚本。只有将验证过程标准化，才能区分“看着比较丝滑”与可重复的性能和视觉变化。

例如编辑者选择一个 AttackClip 和 DodgeClip，设置第一次 0.15 秒 Fade，但在 0.04 秒又切回 Attack。预览器应该记录每个 Clip 的实时权重、骨骼朝向变化、过渡请求接收时间和实际生效的帧。仅凭最终截图很难判断是否出现速度突变。

预览时间必须有两种求值语义：Pose Preview 允许无副作用随机拖动；Simulation Preview 按照真实 Tick 重放历史。脚部锁定、惯性过渡和 CFG 自动衔接依赖上一帧结果，不能通过一次 `SetTime(0.8)` 断言其表现正确。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


本议题目前主要来自原始问答；没有可以安全提取的对应独立报告章节。参见下方来源链接，技术细节以原文为准。

## 工程验证与开放问题


- **待验收**：验收：一键复现 Attack→Dodge→Attack，保存权重曲线/骨骼轨迹和版本信息；渲染结果可横向比较。

- **开放问题**：惯性化的 PoseHistory 求值节点仍是待验证候选顺序。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_第九轮_CFG协同与编辑器预览架构评审|KineVance_第九轮_CFG协同与编辑器预览架构评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]] · [[80_Conversation/TurnFiles/KV-QA-019|KV-QA-019]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/05_编辑器与可视化/05-03_动作缩略图节点与事件轨道UX|05.03 · 动作缩略图节点与事件轨道 UX]]
　·　
下一章：[[01_Book/06_MotionMatching高级算法/06-01_MotionMatching解决什么问题|06.01 · Motion Matching 解决什么问题]]

