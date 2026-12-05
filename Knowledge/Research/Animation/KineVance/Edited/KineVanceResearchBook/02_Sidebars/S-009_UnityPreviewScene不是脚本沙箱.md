---
uid: "KV-S-009"
kind: "sidebar"
status: "Proposed"
body_mode: "edited"
editorial_status: "needs_review"
parent: "01_Book/05_编辑器与可视化/05-02_隔离PreviewScene手动采样与资源释放"
source_ids:
  - "KV-QA-020"
tags:
  - "kv/sidebar"
  - "kv/source-note"
---
# S-009 · Unity Preview Scene 不是脚本沙箱

> [!note] 原研究标签：专题 / 插播 / 追问
> 旁注不会打断主线阅读；保留历史讨论的特殊问题与修订线索。

## 原始问题与技术解释

PreviewRenderUtility 的隐藏 Scene 只隔离 Scene 组织，不阻止 ExecuteAlways 等脚本副作用。Prefab 不安全脚本在正式预览工具中必须审查。

## 对主线的意义

这一补充提醒我们：完整动画系统需要明确数据与决策的所有权，历史研究中的探索性观点必须由 Unity 验证，而不能把一个专项讨论简单升级为全局规范。

## 来源与返回

- 原始问答：[[80_Conversation/TurnFiles/KV-QA-020|KV-QA-020]]
- 对应正文：[[01_Book/05_编辑器与可视化/05-02_隔离PreviewScene手动采样与资源释放|05.02 · 隔离 Preview Scene、手动采样与资源释放]]
