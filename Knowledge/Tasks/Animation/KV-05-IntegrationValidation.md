---
id: KV-05-VERIFY
title: 动作时间采样验收与 Action 契约复核
type: DevelopmentTask
topic: Animation
status: Proposed
implementation_status: PendingManualValidation
source_agent: Codex
---

# KV-05 下一次执行 · 时间采样与契约验收

在已验证的 Unity 6.7 工程上基于 KV-05 候选提交复跑，再检查 Action 提供方是否已有批准的时钟、取消和完成回执契约。

- 以 AnimationLab 比较恒速和分段曲线，复核实际 Clip 秒数、姿态和 Marker 顺序。保留真实 Editor 日志、NUnit XML、退出码和提交 SHA。
- 分别验收预览 Seek、重复进度、取消后旧回执与动作重新开始。确认播放层不会驱动角色位移或结算命中。
- 若真实提供方可用，另提最小的 Action × KV 接线切片，记录双方已批准契约与候选提交。若 Unity 或契约仍受阻，记录准确的解除条件与可继续验证的独立项。
- 完成本次执行后，将真实证据和门禁状态回填到模块追溯表，再依据未通过项更新下一任务卡。

先对独立组合候选复跑实际 Unity，并同时验证循环淡出和预览单输入 Seek。该分支已解决 Lab 与测试的交叉改动，保留原始失败与修复证据。[组合候选](https://github.com/anna1577623417/3D-ARPG-Template/tree/feature/integration-kv-playback-time) · [架构自审](../../Testing/Animation/KineVanceArchitectureReview.md)

## 提供方核查

在主分支 `ff8f925`、Unity 基础设施候选和已发布的 KV 候选中，尚无可联调的正式 Action 提供方或已批准的时钟、取消及完成回执契约。已用合成进度增加三项消费端测试，覆盖跨帧划分、非法更新的状态保持，以及新实例拒绝旧取消和完成。

[下一张任务卡](KV-05-ProviderAcceptance.md) · [验收 PR #16](https://github.com/anna1577623417/3D-ARPG-Template/pull/16)

## 实测结果

组合候选 `60660a8` 从干净检出执行 Unity 6000.7.0b11，EditMode 26/26、PlayMode 15/15、.NET 15/15，目录治理 0 项违规。首次隔离用例暴露 Rig 创建位置问题，现经专用 Prefab 的直接实例化修复并复跑通过。消费端按此 SHA 通过独立验证。真实 Action 提供方的验收仍由下一任务跟踪。

[测试报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/a4ec7dfcbdf3237de840fb2760fe771a52bb02f8/Docs/Testing/KV-05-Provider/README.md)
