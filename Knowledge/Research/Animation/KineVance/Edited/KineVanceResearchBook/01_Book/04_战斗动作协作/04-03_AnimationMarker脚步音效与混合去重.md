---
uid: "KV-N-0023"
book: "KineVance"
chapter_no: "04.03"
order: 180
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "脚步 Marker"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审.md"
source_ids:
  - "KV-QA-019"
previous: "01_Book/04_战斗动作协作/04-02_ActionTimelineCancelWindow与动画事件"
next: "01_Book/05_编辑器与可视化/05-01_编辑器技术路线UIToolkit与节点图"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 04.03 · Animation Marker、脚步音效与混合去重

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-019|KV-QA-019]]

## 问题、结论与技术逻辑

`AnimationBinding` 应能引用独立的 Clip Marker Track：LeftFootContact、RightFootContact、ToeOff、SwingWhoosh、TrailOn/Off、ObjectGrab 等是可复用的“动画语义时刻”。Clip 标记应避免因 FBX 重导入而被改坏，可以外置为 Metadata。

脚步声不应由 Marker 直接固定为某个音频文件。Marker 报告触地时刻，Footstep Presenter 再检查哪只脚接触、真实地面材质、速度与足部实际接地点，然后选择音频/VFX。

Walk/Run 两个 Clip 混合时不能两条 Marker 无条件同时派发脚步声。应由 GaitSyncGroup 或独立 ContactCoordinator 去重。时间轴拖动 `SeekPose` 不能触发脚步、伤害或动作状态更改，`Advance` 才有事件跨越语义。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


本议题目前主要来自原始问答；没有可以安全提取的对应独立报告章节。参见下方来源链接，技术细节以原文为准。

## 工程验证与开放问题


- **待验收**：验收：Walk/Run 交叠 50% 时一次落脚只播放一次声；播放倒退、循环、淡出与 Seek 后事件计数正确。

- **开放问题**：全局 FootContact 轨道与动作局部 Marker 的编辑器 UI 尚需实践。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-007_ClipMarker与GameplayHitbox不共享权威|S-007 · ClipMarker与GameplayHitbox不共享权威]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审|Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-019|KV-QA-019]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/04_战斗动作协作/04-02_ActionTimelineCancelWindow与动画事件|04.02 · ActionTimeline、Cancel Window 与动画事件]]
　·　
下一章：[[01_Book/05_编辑器与可视化/05-01_编辑器技术路线UIToolkit与节点图|05.01 · 编辑器技术路线：UI Toolkit 与节点图]]

