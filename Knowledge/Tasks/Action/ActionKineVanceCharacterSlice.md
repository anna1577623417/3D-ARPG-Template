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

## 单 Animator 接线复核（2026-12-08）

复核 PR #22 候选源码 `d21dadc7ddf8b58e504f92d530d59bfa6db46751` 时确认，`ClipPlayback.CreateGraph` 已拒绝绑定到 `hasBoundPlayables == true` 的 Animator。需要施工的是写入权交接。这个守卫可以拦下把 Action 直接叠加到还在运行的 KV Locomotion 上的误用。

| 场景 | 必须验证的顺序和观测 |
| --- | --- |
| Action 准备失败 | Clip 缺失、空、Legacy、循环或含 AnimationEvent，或时间映射、Marker 配置非法时，Locomotion 保持写入权、速度参数与相位，且无新动作开始回执。现有 `StartOrReplace` 没有独立的只读预检入口，设计审核时明确由谁调用或共享预检。 |
| Locomotion → Action | 先完成只读准备并保存 Locomotion 的参数及相位，再解除其输出，最后让 Action 绑定同一 Animator。确认已有图时绑定拒绝且原姿态保持。若释放后引擎图创建失败，必须验证能恢复原 Locomotion 或明确进入可观测故障态。 |
| 自然完成 → Locomotion | 先消费末端 Marker，再交付一次完成回执，随后释放 Action 输出并在同一 Animator 恢复 Locomotion。当前绑定的自然完成保留最后姿态，完成后 `TryCancel` 不再受理，必须显式定义完成后的释放点。 |
| 取消、停用及销毁 | 已运行的 Action 正常取消时必须只交付一次终态。主动关闭流程应在禁用组件之前交付回执。外部停用、销毁与迟到命令分别验证，覆盖解绑后重新装配可能复用数值 ID 的情况。 |

以上顺序是候选验收输入。Prep/Release 入口的签名、终态过渡与失败恢复仍待审定。候选分支当前仅包含编辑器预览 Prefab、Sandbox 场景和两段无原生事件的 Sandbox Clip。正式验收需要目标 Prefab 和 Clip 的仓库路径，再用 Unity 导入确认 Animator、Avatar、根运动和事件。

## 原生回归完成

2026-12-08，Unity Personal 在 Codex Cloud 成功激活，Unity `6000.7.0b11` 真实干净导入及脚本编译通过。EditMode 31/31、PlayMode 24/24、.NET 20/20。PR #22 的双角色同 ID 以及 ACTION-02、ACTION-03 的关键用例均在 NUnit 中通过。正式装配继续标记 Blocked，当前阻塞为目标 Prefab、Clip 与交接契约的确认。[候选 SHA、退出码及测试报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/f52333b1dee3bc7906158d6dd4ff6661b11b9c99/Docs/Testing/ACTION-05/Personal20261208/README.md)

## 正式资产前置核对

在 PR #22 基线 `f52333b` 的跟踪文件中，Prefab 仅有 `Assets/Arpg/Code/Editor/Animation/PF_KineVancePreviewRig.prefab`。该预览对象与 `SC_AnimationLab` 的 Animator 均无 Avatar、无运行时 Controller，根运动关闭。两份 Sandbox Clip 的序列化事件列表为空。当前未找到生产 Content、正式角色 Prefab、FBX 或 Animator Controller。仅据跟踪路径和序列化数据得出此结论。

开始正式接线需要可用的 Prefab 与 Clip 路径、目标骨架或 Avatar、实际 Animator Controller 与根运动策略，以及审批过的终态回执和图交接契约。现有实验可先验证单 Animator 守卫和接力顺序。

## 正式角色输入单

使用 `SC_AnimationLab` 单 Animator 交接演练确认第一份装配的操作顺序。正式推进时在任务卡登记以下输入，字段以实际导入资产和批准记录填写。

| 输入 | 核实方式 |
| --- | --- |
| 目标角色 Prefab、Locomotion Clips、首个 Action Clip | 给出仓库路径、分支或提交。Unity 导入后核对 Animator、Avatar、Rig 绑定、Clip 长度和循环状态。 |
| Animator 写入权 | 确定由哪个角色装配入口接管。记录 Locomotion 释放、Action 接管、自然完成或取消、以及恢复 Locomotion 的顺序。 |
| 时间、根位移与回执归属 | 确认逻辑推进来源、唯一根位移写入方及终态发布者。明确角色禁用和销毁时怎样只交付一次终态，并拒绝旧绑定的命令。 |
| AnimationEvent 与合规范围 | 枚举首个 Action Clip 的实际事件和已有消费者。确认 Clip 资源可用于此项目，决定原生事件的保留或迁移。 |

本批仅推进 Lab 和自动化回归。既有测试使用的 Sandbox Clip 无正式角色 Avatar，其姿态结果不可用于给正式资产判定混合手感。

[草稿 PR #26](https://github.com/anna1577623417/3D-ARPG-Template/pull/26) 已落位可操作接线演练。全量 Unity 结果为 EditMode 31/31、PlayMode 28/28，.NET 20/20。下一次从上表核对正式资产和契约。若条件仍缺，按批次协议从路线图中选择有就绪输入的工作。[演练步骤与实际证据](https://github.com/anna1577623417/3D-ARPG-Template/blob/d220331380311c94333edc2568caf81f651183b8/Docs/Testing/ActionKineVanceHandoffLab/README.md)

下一批使用[单角色正式交接施工计划](../../Blueprints/Integration/ActionCharacterDelivery.md)，先审终态与 Animator 责任分工，并行核对角色素材。

周期 1 的八条交接路径已写入[待批时序表及周期 2 素材盘点](../../Blueprints/Integration/ActionCharacterDelivery.md)。当前等待负责人确认发布者与生命周期语义；角色素材准入为 BLOCKED。后续从正式素材导入检查开始。

## 2026-12-10 · 周期 2 角色准入通过

使用可公开再分发的 CC0 RobotExpressive。Unity 6000.7.0b11 实测提交 803c952，导入的 FBX Model Prefab 带有效 Generic Avatar；Walking/Running 循环，Punch 单次且无原生事件。测试实例化角色，添加已有绑定，验证出拳时真实骨骼姿态变化、末端 Marker、完成后拒绝旧推进和原步态相位的姿态恢复。EditMode 31/31，PlayMode 29/29（新增角色用例），两种模式均退出 0，失败与跳过均为 0。关联 .NET TRX 20/20，静态治理 106 个资产文件、0 违规。[许可及完整验证证据](https://github.com/anna1577623417/3D-ARPG-Template/tree/257377db2f2dceb8bfa52246f35975c8260982f6/Docs/Testing/ActionRobotAdmission) · [角色分支 PR #31](https://github.com/anna1577623417/3D-ARPG-Template/pull/31)

下一周期可沿用该角色。待确认 090f810 中有关终态唯一发布方及外部停用、销毁、回调重入的契约，再实现正式入口。当前由测试夹具驱动交接；画面、步态接触相位与手感待人工验证。

## 角色终态入口与 KV 能力基线

[PR #33](https://github.com/anna1577623417/3D-ARPG-Template/pull/33) 已在 CC0 机器人角色 Prefab 上挂接 CharacterActionPlayer。实测源码 0b9c438，新增真实角色回调中启动下一拳、停用并销毁只取消一次的回归。EditMode 31/31、PlayMode 32/32、.NET 20/20。[验证报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/644a520c04475152a4305da9a75f2190b846682c/Docs/Testing/CharacterActionPlayer/README.md)

[动画系统基础与高级能力矩阵](https://github.com/anna1577623417/3D-ARPG-Template/blob/644a520c04475152a4305da9a75f2190b846682c/Docs/Testing/CharacterActionPlayer/KineVanceCapabilityAudit.md) 对照用户提供的 Animancer Pro 8.0.0 与整理版 KV 研究书。下一切片将正式入口接回移动输出，通过角色入口验证恢复与重入，然后为第二个动作建立可复用配置资产。
