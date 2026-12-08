---
id: VAL-ACTION-04
title: Action × KV 正式接入审查与验证
type: Verification
topic: Action
source_agent: Codex
review_mode: SelfReview
---

# ACTION-04 · 正式接入审查

源码候选 `1d41f8f8701621d825b8c301f982f19874fe61cf`（PR #21）。知识基线 `807fb479895957d1be8b5e21e6d08e7b81c10443`，main 对照 `ff8f9255550600b119d6cf04c9dd3f4cadb6b221`。按 GitHub 当前 [STD-ARCH-INTEGRITY-001](https://github.com/anna1577623417/3D-ARPG-Template/blob/8845da7a1aefc809be5fd99826db721779c6856f/Knowledge/Standards/GlobalArchitectureAndDesignIntegritySkill.md)、知识库治理及模块化并行开发规范执行定向双向复核。引擎锁版本由 ADR 002 批准。对照现有 [Action 时间契约](../../../Blueprints/Code/Action/ActionLifetime.md)、[接线蓝图](../../../Blueprints/Integration/ActionKineVanceIntegration.md)、[绑定蓝图](../../../Blueprints/Integration/ActionKineVanceRuntimeBinding.md) 及 [Lab 任务](../../../Tasks/Action/ActionKineVanceLabAcceptance.md)。跨模块装配契约仍为 Proposed，无正式角色资产或正式运行时调用方。本轮写入限知识库审查、证据和任务。

## 代码与候选设计追溯

| 项目 | 已核对的实现与现有覆盖 | 正式准入缺口 |
| --- | --- | --- |
| ACTION-02-OWNER | `ActionKineVanceBinding` 对单对象禁用重复组件，并拒绝有运行时 Animator Controller 或 Root Motion 的 Animator。Lab 给绑定创建独立 Animator。 | `ClipPlayback.CreateGraph` 已检查 `Animator.hasBoundPlayables`，因此本组件拒绝接管已有图。该检查不负责调度 Locomotion 的释放与恢复，也不能约束后续绕开 `ClipPlayback` 直接写入 Animator 的调用者。 |
| ACTION-02-START | 绑定预校验时长、Clip、映射及 Marker。`RuntimeBinding_WhenPreparationFails_PreservesActiveActionAndPose` 覆盖非法输入。 | 已有用例针对配置错误。图创建或采样发生引擎异常时，组件没有事务回滚保证。正式配置导入及引擎异常策略待确认。 |
| ACTION-02-ORDER | 替换携带旧取消、新开始及起点 Marker。推进携带末端 Marker 与完成快照。Lab 调用者同步按顺序消费。 | `OnDisable` 调用 `TryCancel(..., out _)`，外部禁用、销毁时订阅方拿不到该回执。Lab 按钮显式先调 `Cancel()`，绕过了正式调用方将遇到的路径。 |
| ACTION-00-INST / TERM | `ActionClock` 对单实例递增并拒绝迟到 ID。`RuntimeBinding_WhenDisabled_ReleasesGraphAndRejectsPriorIdAfterEnable` 覆盖同组件禁用、重启和释放图。 | 独立角色及重建绑定的数值 ID 可以重复。命令必须路由到原绑定实例或有生命周期标识的对象，不能用裸 ID 全局分发。 |
| ACTION-02-EVENT | 组件拒绝含 AnimationEvent 的 Clip。PlayMode 候选使用合成事件验证拒绝。 | 追踪的资源只有编辑器预览 Rig、实验场景和两段实验 Clip。正式 Prefab、导入 Clip 或 Controller 不在当前候选，无法评估实际事件迁移。 |

审查中的反例由代码路径推导。本轮 Unity 授权阻塞，未在运行时重现。工作树中的动作时钟仍是逻辑进度的唯一权威，KV 采样姿态，动画 Marker 无正式玩法结算通路。没有发现本候选新增的正式资源或额外写入入口。

## 正式接线施工候选

优先在一个角色 Prefab 上由唯一的组装者集中驱动普通播放、Locomotion 和 Action。沿用手动播放图及 ActionClock。接管前确认 Clip 与身份，释放当前输出后再切换写入权，取消或完成后由组装者恢复 Locomotion。由同一组装者在角色释放前同步交付终态，清理剩余命令与图。保留未决项供审查，包括完成后的首帧姿态衔接和引擎侧采样故障处置。

单图混合可支持更平滑的切换，但会引入尚未批准的混合与时间语义。独立 Animator 继续适用于 Lab 隔离，无法证明正式角色的单骨架交接。第一份 Prefab 切片只验证一个骨架上的普通播放 → Locomotion → Action → Locomotion。验收包含同 Action ID 的双角色串线反例、被销毁角色的迟到消息、外部禁用与销毁只发布一次取消、末端 Marker 先于完成，以及实际导入 Clip 的原生事件拒绝。根位移和玩法结算独立于姿态采样。

## A0–A6 门禁

| 门禁 | 状态 | 说明 |
| --- | --- | --- |
| A0 上下文 | PASS | 已固定源码及知识版本，审查范围限现有 Action × KV 候选。 |
| A1 追溯 | PASS | 已把候选接口、现有测试和正式缺口逐项对应。全系统历史覆盖不在本轮范围。 |
| A2 架构 | BLOCKED | 正式输出写入、回执路由及资源政策需明确审批与目标 Prefab。 |
| A3 施工 | NOT RUN | 正式候选待契约审批及真实编辑器验收。 |
| A4 验证 | BLOCKED | .NET 与静态检查通过，真实 Editor 在导入前退出。 |
| A5 复核 | PASS | Codex 自查。双 AI 独立复核未运行。 |
| A6 交接 | PASS | 以本报告及下一任务卡交接，正式准入待验收。 |

## 本轮验证

| 项目 | 状态 | 证据 |
| --- | --- | --- |
| .NET 锁定恢复与测试 | PASS | `git archive` 干净目录。恢复与测试退出均为 0。20/20。[TRX](Dotnet.trx) · [命令输出](Commands.txt) |
| 目录、命名与 meta 治理 | PASS | `python3 Scripts/validate-layout.py`，退出 0，99 个资产文件、0 项违规。[命令输出](Commands.txt) |
| 真实 Unity 导入、脚本编译及 EditMode | BLOCKED | 以 Unity `6000.7.0b11` 在干净目录发起 EditMode，Editor 因缺有效许可证提前退出 198。没有执行用例或生成 NUnit XML。[日志节选](EditorLicense.txt) |
| 真实 PlayMode 及正式装配回归 | NOT RUN | 等待 Editor 激活。 |
| 正式角色操作体验 | PENDING MANUAL VALIDATION | 需要确认用于集成的实际 Prefab。 |

首次尝试受沙箱套接字限制，.NET 测试宿主无法通信，Unity 授权客户端初始化失败并退出 199。取得运行套接字所需权限后，.NET 通过且 Unity 授权客户端返回无有效授权。云盘起始 100%，删除两个闲置副本中的 Bee 和 Burst 可再生缓存后恢复了约 86 MiB 可用空间，导入前还需确认空间余量。本轮核实 CLI 未登录，已有授权流程需要用户参与。平台打包与额外模块为 N/A。

[PR #21](https://github.com/anna1577623417/3D-ARPG-Template/pull/21) · [ACTION-04 任务](../../../Tasks/Action/ActionKineVanceAdmission.md) · [ACTION-05 任务](../../../Tasks/Action/ActionKineVanceCharacterSlice.md)
