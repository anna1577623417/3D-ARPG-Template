---
id: ACTION-05-KV-CHARACTER
title: Action × KV 单角色正式装配切片
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: Blocked
source_agent: Codex
---

# ACTION-05 · 单角色正式装配切片

从 [ACTION-04 的审查与施工候选](../../Testing/Action/ActionKineVanceAdmission/README.md) 继续，代码以 PR #21 当前候选为准。

1. 官方 Unity CLI 登录并激活已批准的 Personal，先在锁定 Editor 的干净检出上补跑 ACTION-02、ACTION-03 原生 EditMode 与 PlayMode。归档日志、退出码、NUnit XML 和源码 SHA。每轮最多两次针对已复现编译或测试问题的修复复跑，每次 Editor 运行限 12 分钟。许可证或磁盘阻塞则停止 Editor 循环并记录现状。
2. 确认目标角色 Prefab 和 Clip，审定同一 Animator 的写入权、外部禁用/销毁回执、路由作用域及实际 AnimationEvent 兼容策略。正式施工前确定允许修改的单角色资产与调用入口。
3. 获批并通过原生回归后，在独立任务分支落实单角色最薄装配，验证 普通播放 → Locomotion → Action → Locomotion。增加双角色 ID 与重建绑定的隔离反例、释放时的单次终态回执检查，以及 Clip 导入和事件拒绝检查。游戏手感登记为人工验收。

## 本轮独立验证切片

草稿 [PR #22](https://github.com/anna1577623417/3D-ARPG-Template/pull/22) 增加双角色同 ID 的 PlayMode 用例。它需要真实 Unity 实测，而且仅覆盖明确指定绑定的调用。正式路由仍需处理接收者身份和绑定重建。当前候选仅找到编辑器预览 Rig 与 Sandbox Clip，正式资产路径待确认。 [本轮验证证据](https://github.com/anna1577623417/3D-ARPG-Template/blob/644dc8b2222dfd33ac39b46a1cd4ae6e3f5c514c/Docs/Testing/ACTION-05/README.md)

## 接线审核输入

| 决策 | 建议默认行为 | 正式验收证据 |
| --- | --- | --- |
| Animator 输出归属 | 由角色组装入口独占同一个 Animator 的输出调度。准备并验证 Action 配置后，按明确顺序将姿态写入权交给 Action，终态回执后恢复 Locomotion。 | 单骨架上不同阶段各自只有一个输出写入，恢复不会重放结束 Marker。 |
| 目标与生命周期 | 角色接收方绑定组件引用及该次装配生命周期，ID 仅在对应绑定内解释。统一的角色关闭入口先交付取消再释放图。 | 双角色采用同一数值 ID 时无串线。重建绑定后丢弃旧命令。外部停用与销毁只交付一次有效终态。 |
| AnimationEvent | 第一切片选择可公开且无原生 AnimationEvent 的实际 Clip。遇到原生事件时报告资源路径与事件名，迁移规则在确认实际资产后另审。 | 实际导入后通过编辑器检查，拒绝带事件的输入且保留原 Locomotion 姿态。 |

下一轮先完成 Personal 授权与原生回归，依据测试结果处理失败。正式装配前确认上述候选契约，以及要使用的角色 Prefab 和 Clip 路径。首轮施工只进入选定角色的装配入口和对应测试。
