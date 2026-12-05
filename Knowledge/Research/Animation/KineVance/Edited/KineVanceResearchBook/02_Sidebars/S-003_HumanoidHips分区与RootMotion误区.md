---
uid: "KV-S-003"
kind: "sidebar"
status: "Proposed"
body_mode: "edited"
editorial_status: "needs_review"
parent: "01_Book/02_动画Runtime与姿态/02-06_动画LayerHips与逐骨骼Mask"
source_ids:
  - "KV-QA-011"
tags:
  - "kv/sidebar"
  - "kv/source-note"
---
# S-003 · Humanoid Hips 分区与 RootMotion 误区

> [!note] 原研究标签：专题 / 插播 / 追问
> 旁注不会打断主线阅读；保留历史讨论的特殊问题与修订线索。

## 原始问题与技术解释

AvatarMask 的 Body 分区与骨盆控制可能造成上半身覆盖牵动下半身。Root Motion 不必强制启用；X/Y/Z MotionProfile 与 KCC 可以继续控制角色真实位移。

## 对主线的意义

这一补充提醒我们：完整动画系统需要明确数据与决策的所有权，历史研究中的探索性观点必须由 Unity 验证，而不能把一个专项讨论简单升级为全局规范。

## 来源与返回

- 原始问答：[[80_Conversation/TurnFiles/KV-QA-011|KV-QA-011]]
- 对应正文：[[01_Book/02_动画Runtime与姿态/02-06_动画LayerHips与逐骨骼Mask|02.06 · 动画 Layer、Hips 与逐骨骼 Mask]]
