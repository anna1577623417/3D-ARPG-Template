---
id: ACTION-04-KV-ADMISSION
title: Action × KV 正式接线前审核与原生验收
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: NotStarted
source_agent: Codex
---

# ACTION-04 · 正式接线前审核

从 [ACTION-03 Lab 候选](ActionKineVanceLabAcceptance.md) 开始。若许可证仍阻塞，先补跑独立绑定和 Lab 的真实 Unity 验收，再根据失败结果决定需要的修复。

- 评审每个角色的运行时 Animator 所有权、启动与回执顺序、实例 ID 路由和禁用/销毁交接。用实际目标角色 Prefab 检查原生 AnimationEvent 资源政策。
- 核对前置条件通过后提出一份正式角色装配切片。验收普通播放、Locomotion 与 Action 的所有权交接，确认原有播放与位移、结算边界。
- 待批准的正式契约和场景变更保留在审查阶段。实际施工、集成回归和交付证据完成后再更新下一张任务卡。
