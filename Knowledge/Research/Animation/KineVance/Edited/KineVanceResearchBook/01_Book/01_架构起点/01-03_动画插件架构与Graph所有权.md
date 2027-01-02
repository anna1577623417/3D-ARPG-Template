---
uid: "KV-N-0002"
book: "KineVance"
chapter_no: "01.03"
order: 30
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第二轮 ADR001-005"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_核心架构深度评审_ADR001-005.md"
source_ids:
  - "KV-QA-002"
  - "KV-QA-003"
previous: "01_Book/01_架构起点/01-02_Animancerv8源码研究的边界与证据"
next: "01_Book/02_动画Runtime与姿态/02-01_ClipAnimationPlan与PlaybackInstance"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 01.03 · 动画插件架构与 Graph 所有权

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-002|KV-QA-002]] · [[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]]

## 问题、结论与技术逻辑

一名角色的 PlayableGraph 应有明确的唯一 Owner。Owner 负责创建、更新、连接、停用、销毁；动作定义和单次播放 Handle 不应该随意销毁整张图。需要考虑两类宿主：默认由 KV 创建并拥有 Graph；高级场景由 Animation Rigging 等外部系统拥有 Graph，KV 只能释放自己创建的子节点。

动画**资源、播放方案、图节点、播放实例**不能混为一谈。前两者可共享并缓存，后两者包含特定角色或特定时刻的可变状态。禁用角色不一定等于销毁动画图；但是编辑器窗口关闭和角色真正销毁必须完成对应资源回收。

特别需要区别 `Graph.Destroy()` 与仅销毁属于本插件的 Playables：在外借图中，误销毁整个 Graph 可能把 RigBuilder 等外部系统一同破坏；在自有图中，如果只停止动画不释放 Graph，则角色销毁后可能留下原生资源。

编辑器预览的生命周期比游戏角色更不稳定，窗口关闭、脚本重新编译和进入 Play Mode 都可能中断执行。GraphOwner 因此要具备可重复调用且安全的 Dispose，并在错误创建一半时完成回滚。

### 所有权如何传到播放实例

**Analysis**　Graph 所有权解决谁有权回收容器，播放实例所有权解决谁有权改变一次播放。默认自有图的角色销毁时可以销毁整张图；外借图释放时只回收 KV 创建的节点及其连接。两类宿主都应使本次释放涉及的句柄失效。先在 [[01_Book/02_动画Runtime与姿态/02-01_ClipAnimationPlan与PlaybackInstance|02.01]] 分清可共享的 Plan 和带游标的实例，才能在 [[01_Book/07_工程化与执行/07-01_Graph生命周期池化DomainReload|07.01]] 讨论复用和重载。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


本议题目前主要来自原始问答；没有可以安全提取的对应独立报告章节。参见下方来源链接，技术细节以原文为准。

## 工程验证与开放问题


- **待验收**：验收：Owned/Borrowed 分别经 Play→Disable→Enable→Destroy 和异常路径测试；Graph 未泄漏、外借宿主正常。

- **开放问题**：Borrowed Graph 输出连接及销毁边界需 Unity 6.6 原型验证。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_核心架构深度评审_ADR001-005|Animancer_v8_核心架构深度评审_ADR001-005.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-002|KV-QA-002]] · [[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/01_架构起点/01-02_Animancerv8源码研究的边界与证据|01.02 · Animancer v8 源码研究的边界与证据]]
　·　
下一章：[[01_Book/02_动画Runtime与姿态/02-01_ClipAnimationPlan与PlaybackInstance|02.01 · Clip、AnimationPlan 与 PlaybackInstance]]

