---
id: ACTION-CHARACTER-BATCH
title: Action × KV 单角色接线五周期队列
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: Blocked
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

## 批次交接（2026-12-08）

草稿 [PR #23](https://github.com/anna1577623417/3D-ARPG-Template/pull/23) 以 PR #22 为 base。周期 1、2、4 的三个定向 PlayMode 均通过。周期 3 完成资源审查，未发现正式角色 Prefab 或 Clip，故周期 4 使用事先规划的隔离替代项。周期 5 真机之外的原生自动化证据齐全，Unity 干净导入和编译通过，EditMode 31/31、PlayMode 27/27、.NET 20/20、99 个资产文件无违规。正式角色施工继续等待 [ACTION-05 的资源和接线契约](ActionKineVanceCharacterSlice.md)。[批次验证证据](https://github.com/anna1577623417/3D-ARPG-Template/blob/d7e15d3aacc9f91e012a5d80a3cbf4f867badc79/Docs/Testing/ActionKineVanceHandoff/README.md)

## 下一批候选

若正式角色资源与契约已确认，重排最小角色装配及其回归。若仍缺输入，按路线图从 [KNOW-001](../Infrastructure/KnowledgeIntegration.md) 选择可独立执行的连续周期：核对基础设施 PR 基线 → 盘点旧 Docs 与证据 → 对照 Knowledge 生成路径映射 → 检查 Agent 入口及工具引用 → 提交迁移审核计划。迁移施工沿用 KNOW-001 的审批边界。
