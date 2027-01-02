---
id: BP-INT-ACTION-KV
title: Action × KineVance 最小接线候选
type: IntegrationBlueprint
topic: Animation
status: Proposed
source_agent: Codex
---

# Action × KineVance 最小接线候选

基于 KV-05 的单次动作时间与 Marker 消费能力，以及研究书 03.02、03.03、04.02 的时间和取消边界。仓库主线 `ff8f925` 和当前可检查的工程分支缺正式 Action 提供方。本蓝图提出验收语义，签名、事件部署与合并需双方共同审定。

| 步骤 | Action 提供方语义 | KV 消费方验收 |
|---|---|---|
| 开始 | 在当前角色生命周期内分配可判别的动作实例身份，提交已接受动作与绑定。 | 为该实例建立新采样和 Marker 游标，验证绑定失败不提交启动回执。 |
| 推进 | 提交同一实例的有限、归一化且不回退的进度。暂停保持原进度。 | 同一逻辑进度采样同一姿态，区间内表现 Marker 依序向消费端交付，重复帧不重复触发。 |
| 结束 | 明确结束进度与结束回执的顺序，同一实例只能进入一次终态。 | 处理最后一个有效区间和末端 Marker，拒绝后续同一实例的写入。 |
| 取消与替换 | Action 裁决取消并决定替换实例，声明迟到事件的处理方式。 | 在修改播放图前核对实例，旧取消和旧结束不得触及新实例的采样或 Marker。 |
| 清理 | 定义禁用、角色销毁和动作退出的通知顺序。 | 丢弃实例状态并回收自有图。实际位移和战斗结算由各自模块保有。 |

Marker 与原生 AnimationEvent 的关系仍待正式契约指定。当前自动化以合成 Clip 和测试内脚本化进度验证 KV 侧路径。调用真实的时间映射、游标和 PlayableGraph，在暂停、跳帧、取消和重播时检查姿态及 Marker。正式接线验收需将合成输入替换为批准的提供方，并保留这些反例。

[KV-05 代码蓝图](../Code/Animation/KineVanceActionTime.md) · [Action 提供方立项任务](../../Tasks/Action/ActionProviderBaseline.md)
