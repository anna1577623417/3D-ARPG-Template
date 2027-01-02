---
id: ACTION-01-KV-PAIR
title: 真实 ActionClock × KineVance 配对验收
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: PendingManualValidation
source_agent: Codex
---

# ACTION-01 · ActionClock × KineVance 配对验收

用 [ACTION-00 的动作时钟](../../Blueprints/Code/Action/ActionLifetime.md) 接入 [Action × KV 候选蓝图](../../Blueprints/Integration/ActionKineVanceIntegration.md)。开工核对双方候选 SHA 和契约审查状态。优先在独立测试分支和现有测试组装中接入，正式场景接线由契约确认后单独实施。

1. 将 KV 配对测试中的脚本化进度替换为真实 `ActionClock` 输出。建立 Action ID 与 KV 游标实例的对应关系，绑定限定同一角色生命周期。
2. 验证开始、暂停、恢复和完成。终点最后一个 Marker 先消费，再观察完成回执。旧实例迟到消息在触及 PlayableGraph 之前被拒绝。
3. 以显式替换同时取得旧取消与新开始，验证通知顺序、旧 Marker 截断及重复取消或结束。确认角色根位置与玩法结算仍由各自模块持有。
4. 运行双方独立回归及组合 Unity EditMode/PlayMode，保留实际 SHA、日志和 XML。用新的证据更新配对矩阵和下一张任务卡。

[上一任务 ACTION-00](ActionProviderBaseline.md)

## 候选基线

Action 来自 `feature/action-lifetime@d51a36c`，KV 来自 `feature/kv-action-provider-probe@606f73f`。配对在独立测试分支组合两者。原脚本化用例保留，新增真实 ActionClock 输入用例。跨模块引用仅添加到 PlayMode 测试程序集，避免提前在 Runtime 固化尚未批准的接口。候选验收后进入 ACTION-02。

[下一张任务卡 ACTION-02](ActionKineVanceRuntimeBinding.md)

## 实测结果

源码候选 `1dce3b6` 使用真实 ActionClock 和 Unity PlayableGraph。干净检出 EditMode 31/31、PlayMode 19/19、.NET 20/20，静态治理 0 项违规。其中特别验证末端 Marker 在完成回执之前，以及替换后旧快照不会改变新姿态。正式场景组装走 ACTION-02。

[配对 PR #19](https://github.com/anna1577623417/3D-ARPG-Template/pull/19) · [测试报告与证据](https://github.com/anna1577623417/3D-ARPG-Template/blob/638456d834136e974a040447b6867c8eba1254dd/Docs/Testing/ACTION-01/README.md)
