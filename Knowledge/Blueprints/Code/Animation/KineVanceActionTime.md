---
id: BP-KV-005
title: KineVance 动作进度映射与 Marker 越过
type: CodeBlueprint
topic: Animation
status: Proposed
source_agent: Codex
---

# KV-05 · 动作进度映射与 Marker

施工基于 KV-04 的可控采样 API。Action 将来拥有逻辑时钟与取消裁决；本轮用 AnimationLab 的显式输入代替正式接线。KV 消费动作进度，产出 Clip 采样秒数与被跨过的表现 Marker。预览和 Runtime 使用同一绝对时间采样入口。

| 设计 ID | 行为与边界 | 来源 |
|---|---|---|
| KV-TIME-01 | 根据归一化 Action 进度、源 Clip 裁剪区间和分段线性速率计算秒数。先积分再除以总面积，准确贴合两端。全零、非法点位、非有限数据应拒绝。 | 研究 03.03「基准语义」「数学核对示例」 |
| KV-TIME-02 | 首次推进消费位于 0 的 Marker，之后采用左开右闭区间。同一时刻保留配置顺序，重复采样一次进度不重复输出。 | 03.03「时间求值实现策略」，04.02 时间窗口 |
| KV-TIME-03 | 重播发放新的实例 ID，取消或完成终止该实例。旧 ID 不消费新实例事件。Seek 只计算姿态，游标由实际 Advance 推进。 | 02.01 生命周期，03.03 Seek 与事件跨越 |
| KV-TIME-04 | 本切片验证单次动作。循环、反向时间、HitStop 和 Gameplay 命中权威留待接口协调。 | 03.03 开放问题，04.01 流程权威 |

## 实现和验收

配置期计算累计积分和归一化端点速率，采样期查找相应分段并解析求值。`ActionMarkerCursor` 按实例记录下一个 Marker 的位置，向调用者返回只读片段。ActionLab 演示时间进度、无事件拖动、低帧率跳过多个 Marker、取消和重播。

先通过纯 C# 验证历史曲线样例、裁剪和非法数据、首尾事件、同刻顺序和旧实例隔离。真实 Unity 验收用已知曲线断言采样姿态和 Marker 区间，独立接线再由 Action 和 KV 的契约共同验证。

[执行任务卡](../../../Tasks/Animation/KV-05-ActionTime.md) · [后续验收](../../../Tasks/Animation/KV-05-IntegrationValidation.md)
