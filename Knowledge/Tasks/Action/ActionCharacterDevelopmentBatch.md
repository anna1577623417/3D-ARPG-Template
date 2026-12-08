---
id: ACTION-CHARACTER-BATCH
title: Action × KV 单角色接线五周期队列
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: NotStarted
source_agent: Codex
created: 2026-12-08
---

# Action × KV 单角色接线批次

调用 `执行 ACTION 下一批 5 个小周期`。以 [批次协议](../../Standards/BatchedDevelopmentWorkflow.md) 和 [ACTION-05 任务卡](ActionKineVanceCharacterSlice.md) 为入口。开工重新核对草稿 [PR #22](https://github.com/anna1577623417/3D-ARPG-Template/pull/22) 的远端 head 和差异。历史已验证源码为 `aafc23c`，证据提交为 `f52333b`。该候选已通过真实 Unity EditMode 31/31、PlayMode 24/24、.NET 20/20。正式角色 Prefab、Clip 路径及接线契约需要确认。新会话重新检查 Unity 许可证及磁盘余量。[本次排程使用的原生证据](https://github.com/anna1577623417/3D-ARPG-Template/blob/f52333b1dee3bc7906158d6dd4ff6661b11b9c99/Docs/Testing/ACTION-05/Personal20261208/README.md)

| 周期 | 工作与允许范围 | 前置与验收 |
| --- | --- | --- |
| 1 · 基线与反例 | 在现有 Unity 测试目录补上同 Animator 已绑定的接管拒绝用例。 | 从远端已验证候选开任务分支。验证接管被拒后，原有输出仍可推进并保持预期姿态，且 Action 没消耗新实例。 |
| 2 · 同 Animator 隔离实验 | 在现有 Sandbox 或 PlayMode 测试内接通 Locomotion → Action → Locomotion 的顺序。沿用当前接口，限定实验层。 | 依赖周期 1 的守卫证据。检查角色姿态、最后一个 Marker、完成回执和输出恢复顺序。 |
| 3 · 正式接线审核 | 把实际角色资源、Animator/Avatar 约束和接线入口登记到现有任务。逐项核对生命周期和 AnimationEvent 的待批规则。 | 资源盘点可与周期 1、2 独立。正式接线前需要确认真实 Prefab 与 Clip，并取得适用契约批准。 |
| 4 · 最薄正式落位 | 通过周期 3 后，在批准的集成位置和选定角色上落位单角色交接，补生命周期与迟到命令的回归。 | 依赖周期 2、3。资源或批准仍缺时，周期记 BLOCKED，可改为隔离测试中验证自然完成后显式释放及角色重建的边界。替代项须另记，正式落位仍待办。 |
| 5 · 批次验收与交接 | 对最终可交付候选跑全量受影响回归，校验发现数与关键用例，归档日志、NUnit XML、TRX 和退出码，并更新草稿 PR。 | 依赖本批实际提交。正式施工受阻时，对已交付的实验切片验收，记录未完成的正式装配与下一批。 |

周期 1、2 和替代项限现有测试或 Sandbox。周期 3 的资料归入现有 ACTION-05 任务与证据。一个已验证候选可作为下一项基线。生产资产及接线改动等到周期 3 条件满足后进入独立施工分支。批次执行时按协议追加实际状态和证据。
