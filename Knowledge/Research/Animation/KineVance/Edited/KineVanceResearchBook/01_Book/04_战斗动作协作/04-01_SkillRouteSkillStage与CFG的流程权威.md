---
uid: "KV-N-0012"
book: "KineVance"
chapter_no: "04.01"
order: 160
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "SkillRoute/CFG"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_第九轮_CFG协同与编辑器预览架构评审.md"
source_ids:
  - "KV-QA-018"
previous: "01_Book/03_动作时间与角色运动/03-06_撞墙结束冲刺与技能阶段衔接"
next: "01_Book/04_战斗动作协作/04-02_ActionTimelineCancelWindow与动画事件"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 04.01 · SkillRoute、SkillStage 与 CFG 的流程权威

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]]

## 问题、结论与技术逻辑

原项目已经有 `SkillRoute → SkillStage → ActionData` 的多阶段技能描述，不应为“Dash 撞墙后 Spin”再创造一套平行的 Stage FSM。问题在于：SkillRouteRuntime 与 Combat Flow Graph 若同时监听阶段完成并直接切换，就可能重复推进。

**ActionRuntime 只发布执行事实**，如 NormalComplete、MovementBlocked、Cancelled；CFG/Route 的统一流程仲裁者评估下一段所需的输入、命中、上下文和优先级，最终每个 Tick 只提交一次合法转换。

单键单阶段技能在编辑层应允许直接放一个 ActionData 节点，而不强制作者显式创建 Route/Stage 两层资产。运行时可保持兼容的统一执行接口。CFG 是否完全取代 Route 的推进职责仍待重制实验，不能现在把历史资源模型一刀切废除。

### 撞墙和正常完成发生在同一帧

**Proposal · 编者核验场景**　把 [[01_Book/03_动作时间与角色运动/03-06_撞墙结束冲刺与技能阶段衔接|03.06]] 的撞墙提前结束与正常到时设计成同一 Tick 的两种候选结果。记录 KCC 事实、当时 Action 实例、选中的转换条件及最终提交后的阶段。若同一旧实例产生了两次阶段提交，说明 Route 与 CFG 的提交边界仍不清楚。两个条件的优先级需由技能规则明确，历史材料未给出统一顺序。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 事件触发与流程事务

推荐：`ActionRuntime` 产出事实 → `FlowResolver` 获取候选 `Auto/OnInput/OnHit/OnBlocked/...` 边 → 条件与优先级求值 → 唯一事务提交 → 停止旧 Motion → 开始新 Action → 请求 KineVance 视觉过渡。

必要保护：
- 同 Tick 同时 `ActionComplete`、`MovementBlocked`、`BufferedInput` 时，只允许一次有效 Commit。
- ExecutionId/Generation 防止重复回调、旧实例污染新动作。
- Auto 链可能同 Tick 连续推进，必须设置上限并报错，防止配置成环。
- 阶段剩余时间跳过不能“补发”其未经历的 Gameplay Timeline 事件。
- 禁止动画 EndEvent 直接决定技能成功/下一阶段；动画事件仅为表现 Marker 或同步输入。
- 旧 Animator Clip FadeOut 可以晚于 Gameplay 结束；旧伤害与位移权威必须按规则终止。

可测试用例：Single AD direct; A→B Auto; A→B with input; Q1 Hit→Q2 with input window; Dash Blocked→Spin; Blocked + Input same tick; Forced reaction preempt; Old event after exit; Cycle guard; Cost/CD exactly once.

## 工程验证与开放问题


- **待验收**：验收：单动作、自动两段、命中+再次输入派生动作，不重复进入 Stage。

- **开放问题**：另一个「3D core drive」项目的最新 CFG 源码不在本包，不应以本整理稿代替代码审计。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-005_SkillRouteCFG的历史纠偏|S-005 · SkillRouteCFG的历史纠偏]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_第九轮_CFG协同与编辑器预览架构评审|KineVance_第九轮_CFG协同与编辑器预览架构评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/03_动作时间与角色运动/03-06_撞墙结束冲刺与技能阶段衔接|03.06 · 撞墙结束冲刺与技能阶段衔接]]
　·　
下一章：[[01_Book/04_战斗动作协作/04-02_ActionTimelineCancelWindow与动画事件|04.02 · ActionTimeline、Cancel Window 与动画事件]]

