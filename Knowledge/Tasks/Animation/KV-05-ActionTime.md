---
id: KV-05-TIME
title: 动作时钟映射与 Marker 越过测试
type: DevelopmentTask
topic: Animation
status: Proposed
implementation_status: NotStarted
source_agent: Codex
---

# KV-05 下一次执行 · 动作时钟与 Marker

基于已验证的 KV-01 播放边界及 KV-04 的显式 Seek 候选，按研究书 03.02、03.03 和 04.02 执行。开工确认实际 Git 基线、Action 侧契约状态与 Editor 许可。

| 项目 | 验收约定 |
|---|---|
| 时间映射 | 用 Action 的逻辑进度、ClipRange 和速率曲线得到 Clip 采样秒数。以常速映射和积分归一化端点作为确定性测试。 |
| 触发窗口 | 用上次至当前的区间判断跨过的 Marker。定义起点、终点和同刻排序。预览 Seek 只采样，无事件消费。 |
| 实例边界 | 重播、取消及切换各自拥有独立游标。验证低帧率跨过多个 Marker 及同一实例事件去重。 |
| 交付 | 先用合成输入验证纯逻辑，再用真实 Editor 验证时间采样。正式 Action 接线等双方契约与测试完成后独立执行。 |

每次执行结尾将结果回填任务卡，并根据失败证据或通过条件更新下一次施工计划。
