---
id: BP-INT-ACTION-KV-BINDING
title: Action × KV 独立运行时组装
type: IntegrationBlueprint
topic: Animation
status: Proposed
source_agent: Codex
---

# ACTION-02 · Action × KV 独立运行时组装

从通过真实配对的 `feature/action-kv-pairing@638456d` 执行。依据 `STD-ARCH-INTEGRITY-001@8845da7`，依赖只进入 Integration。Action 定义时钟与终态，KV 负责姿态和 Marker。本轮验证候选组件并保持正式场景的接线待审。

| 设计项 | 候选行为 |
|---|---|
| ACTION-02-OWNER | 每个 Animator 由一份绑定负责自有播放图。动作 ID 按绑定实例作用域解释。禁用由组件取消动作并释放图，重新启用后分配更大的 ID。 |
| ACTION-02-START | 先验证逻辑时长、Clip、时间映射、Marker 和 Animator。配置失败保留原动作和姿态。启动结果在采样成功后交付。 |
| ACTION-02-ORDER | 同步返回替换时的旧取消、新开始快照与起点 Marker。调用方按此顺序处理。推进结果中的末端 Marker 应先于完成快照处理。提供只读数据供调用方消费。 |
| ACTION-02-EVENT | 此候选使用显式 Marker，含有原生 AnimationEvent 的 Clip 在准备期拒绝。避免同一提示进入两条事件路径。 |

新增原生 PlayMode 用例覆盖配置失败后继续旧动作、替换与终点回执、禁用后重新绑定，并观察实际姿态与图连接。格式错误和角色生命周期纳入本轮范围。项目正式 AnimationEvent 迁移和角色装配仍需审核。

[执行任务](../../Tasks/Action/ActionKineVanceRuntimeBinding.md)

## 调用入口

在扩展 Lab 或测试的 Animator 对象上添加 `ActionKineVanceBinding`。调用 `StartOrReplace` 提供非循环 Clip、动作总时长、归一化裁剪范围、速率点和 Marker。出站结果先处理 `Replaced`，再处理 `Snapshot` 的开始状态，最后消费起点 Marker。推进时用当前绑定分配的 ID 调用 `TryAdvance`，当状态为 Completed 时先消费返回的 Marker 再发布完成。返回的 Span 在本次同步调用内读取。

暂停与取消由 `TrySetPaused`、`TryCancel` 显式控制。取消停止播放图，正常完成保留末端姿态，禁用或销毁释放图。候选的配置预检保持旧动作，底层引擎故障回滚及跨角色 ID 路由留待后续契约与测试。
