---
id: ACTION-00-PROVIDER
title: Action 提供方基线与最小生命周期契约
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: PendingManualValidation
source_agent: Codex
---

# ACTION-00 · 提供方基线与最小生命周期契约

以现有 Action、FSM 和战斗研究为证据，先确认源码落位基线与可批准的最小范围，再确定接口。当前 KV 侧已有合成输入和真实引擎验收，正式提供方是下一次接线前置。

- 确认动作实例、逻辑时间与终态的唯一所有者，记录正常结束、取消和替换优先级。
- 明确暂停、相同帧更新、非法倒退、迟到旧消息、域重载与角色销毁时的调用顺序。
- 给出最小可复验输出。以一个动作及两个实例覆盖开始、暂停、继续、取消、结束，不引入命中结算或角色位移。
- 契约通过审核且提供方具有真实回归证据后，使用双方明确 SHA 替换 KV 测试中的脚本化输入，再更新下一张任务卡。

[Action × KineVance 接线候选](../../Blueprints/Integration/ActionKineVanceIntegration.md) · [提供方验收跟踪](../Animation/KV-05-ProviderAcceptance.md)

## 本轮落位

基于 Unity 基础设施候选的独立分支，实现单角色逻辑时钟、动作实例快照与显式替换。生产 Action 程序集无 UnityEngine 引用，也没有 KV 依赖。候选接口保留待审状态。两个共享文件夹沿用 KV 的 .meta，Git 试算与 KV 候选组合无文本冲突。

[生命周期施工蓝图](../../Blueprints/Code/Action/ActionLifetime.md) · [下一张任务卡 ACTION-01](ActionKineVancePairing.md)

干净检出 `db83503` 已通过真实 Unity EditMode 10/10、PlayMode 1/1、.NET 8/8 和目录检查。后续在配对验收中观察真实出站快照，正式接线契约仍待审。

[代码 PR #18](https://github.com/anna1577623417/3D-ARPG-Template/pull/18) · [验证证据与测试报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/d51a36c0e0859b8b53376ebee2529bf0a33c723e/Docs/Testing/ACTION-00/README.md)
