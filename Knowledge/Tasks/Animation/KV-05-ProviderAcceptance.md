---
id: KV-05-PROVIDER
title: Action × KV 提供方契约复核
type: DevelopmentTask
topic: Animation
status: Proposed
implementation_status: Blocked
source_agent: Codex
---

# KV-05 下一次执行 · Action 提供方契约复核

本轮 GitHub 主线 `ff8f925` 只有知识库。核对远程分支列表和 Unity 基础设施的实际源码，当前可检查范围内缺少可用于配对测试的正式 Action 实现与已批准的时间、取消及完成回执契约。KV 侧已具备动作进度映射、单写入采样和表现 Marker 游标。下一次执行以正式提供方和契约同时可取为触发条件。

| 待确认边界 | 需要提供方和消费方共同验收的行为 |
|---|---|
| 逻辑时钟 | 手动输入变为真实 Action 进度，重播产生新实例，暂停重复进度，恢复从原进度继续。比较同一动作的不同帧划分。 |
| 取消与完成 | 确认取消裁决归属、完成回执的提交顺序及接收端对迟到旧消息的处理。 |
| 表现输出 | Marker 的消费者与部署边界，明确原生 AnimationEvent 的使用，防止同一事件进入两个通道。 |
| 验收方式 | 用双方已批准候选 SHA，先跑现有模块回归，再在独立测试分支替换合成输入为真实提供方，保留 XML、退出码和影响范围。 |

当前测试中的固定进度序列只是消费端输入模型。真实配对通过后更新能力消费矩阵和下一任务卡。KV-06 的独立包评估属于总规划中需要另行确认的可选工作。

[上一任务卡](KV-05-IntegrationValidation.md) · [施工蓝图](../../Blueprints/Code/Animation/KineVanceActionTime.md)

## 本轮推进

可检查的 GitHub 分支尚无正式 Action 提供方。补充了两组引擎侧消费端配对用例，直接驱动实际时间映射、Marker 和 PlayableGraph。最小接线语义已写入候选蓝图，并生成提供方立项任务。供应端状态等待后续确认。

[接线候选蓝图](../../Blueprints/Integration/ActionKineVanceIntegration.md) · [下一张任务卡 ACTION-00](../Action/ActionProviderBaseline.md)
