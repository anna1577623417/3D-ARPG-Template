---
id: ACTION-02-KV-BINDING
title: Action × KV 运行时组装候选
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: Blocked
source_agent: Codex
---

# ACTION-02 · Action × KV 运行时组装候选

依据 [ACTION-01 配对任务](ActionKineVancePairing.md) 和 [接线蓝图](../../Blueprints/Integration/ActionKineVanceIntegration.md)。开工锁定双方提交及审查状态，正式契约批准前仅在独立 Lab 或测试中演练。

- 由 Integration 拥有一角色一绑定及资源释放。Action 发布成功快照，KV 消费对应实例并采样。按角色生命周期分配身份，处理重载、禁用、销毁及旧会话消息。
- 先验收 Clip/Map/Marker 配置失败。准备失败时保留现有绑定，启动确认只在配置与播放图成功后发布。核对同一实例的倒序进度拒绝方式。
- 同一更新中的替换先向旧绑定交付取消，再启动新绑定。验证末端 Marker 先于表现完成，重入和迟到事件无法改动新实例。
- 确定原生 AnimationEvent 与显式 Marker 各自的部署范围。运行全量 EditMode、PlayMode、.NET，记录可复现的 Lab 操作与原始证据，再更新后续任务卡。

正式角色、移动和命中结算仍由相应模块拥有，配对验收以各自真实调用路径为准。

## 本轮结果

独立运行时绑定已提交到 PR #20。代码对照 Unity 引用程序集编译通过，.NET 20/20，静态治理 0 项违规。真实 Editor 首次因许可证退出 198，新增 PlayMode 要求重新执行。正式场景和共享契约仍待审。

[验收报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/6701937ccee3b2ffdc7767b5cd86c963d486d064/Docs/Testing/ACTION-02/README.md) · [运行时蓝图](../../Blueprints/Integration/ActionKineVanceRuntimeBinding.md) · [下一张任务卡 ACTION-03](ActionKineVanceLabAcceptance.md)
