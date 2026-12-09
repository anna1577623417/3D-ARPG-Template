---
id: BP-ACTION-CHARACTER-DELIVERY
title: ACTION-05 单角色移动与动作交接施工计划
type: Blueprint
topic: Action
status: Proposed
source_agent: Codex
created: 2026-12-09
---

# ACTION-05 单角色移动与动作交接施工计划

阶段交付物是一名有明确使用权的角色，在同一个 Animator 上完成移动、动作、完成或取消后恢复移动，并在停用时交付可追踪的终态。规划基线见[角色任务卡](../../Tasks/Action/ActionKineVanceCharacterSlice.md)。代码从 [21bd5cb](https://github.com/anna1577623417/3D-ARPG-Template/tree/21bd5cb39b2cc366682b39e0407ee62239dbeb8b) 对照，动工前复核远端差异。KV 研究书 01.03、02.01、03.02–03.03、04.03 分别提供图所有权、实例、时间和标记的设计依据，决策状态沿用原记录。[研究决策台账](https://github.com/anna1577623417/3D-ARPG-Template/blob/34971d30b4b18f55bcbd2ecb87c2680323b0250e/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook/03_Decisions/DecisionLedger.md)

## 待审的责任分工

沿用 ActionClock 产生逻辑进度，ActionClipTimeMap 映射采样时间，KV 写姿态。建议由角色装配入口串行交接 Animator，记录绑定身份与 Action ID，并作为终态的唯一发布方。调用者消费末端标记后再发布完成。当前 TryCancel 会返回快照，而 OnDisable 丢弃取消快照；角色停用及销毁的通知责任需先明确。正常结束时绑定保留末帧，何时显式释放、谁恢复移动同样需要决定。首个角色优先匹配现有专用 Animator、Root Motion 关闭、动作 Clip 无原生事件的约束；如素材依赖 Controller、根运动或已有事件消费者，登记冲突供选择，不自动改动源资产。

## 下一批队列

| 周期 | 可写范围与前置 | 独立验收 |
| --- | --- | --- |
| 1 · 核对终态契约 | 现在可做。任务卡及本蓝图；从实际调用方逐行确认开始、替换、自然完成、取消、停用、销毁与迟到命令。提交候选时序表供批准。 | 每条路径有前态、写入方、Marker 与回执顺序、图释放点。明确停用后再销毁只产生一次终态；自然结束后停用不再补发取消。 |
| 2 · 角色资产准入 | 与周期 1 可并行。接收角色 Prefab、移动 Clip、动作 Clip、来源及允许公开范围，按任务卡只读检查。 | 记录固定资产版本和路径，在锁定 Editor 上核对 Rig/Avatar、采样绑定、循环、事件、Controller 和根运动。若缺素材，记录 BLOCKED。 |
| 3 · 最小正式装配 | 待 1 获批且 2 通过。在代码候选的独立分支，只写批准的集成目录、一个目标角色装配及必要元数据。 | 由真实角色入口驱动一次移动→动作→移动；记录拥有 Animator 的对象、动作 ID、末端标记、完成回执及恢复相位。 |
| 4 · 生命周期反例 | 依赖 3。在现有 PlayMode 动画测试下覆盖正式装配边界。既有 Lab 用例作基线。 | 自然完成、主动取消、停用随后销毁、重新装配后迟到命令、启动被拒各有断言。检查终态次数、目标角色、恢复姿态或停用时释放，以及旧命令不影响新实例。 |
| 5 · 批次验收 | 在实际代码 SHA 上干净检出，归档到现有测试证据目录并交接。 | Unity 6000.7.0b11 编译、EditMode、PlayMode、纯 C#、目录治理和报告比对。保留 NUnit XML、TRX、命令与退出码；未验的真实角色过渡、脚滑及动作手感列为 PENDING MANUAL VALIDATION。 |

上次全量基线为 31 项 EditMode、28 项 PlayMode、20 项 .NET；审查时按既有用例身份比对，新增用例另列。摄像机、KCC、通用 GraphOwner、UPM、Motion Matching 另行立项。若本批只有契约或资产盘点就绪，交付可审查结果并保留后续周期，不用重复已有 Sandbox 演练充抵正式验收。按[批次协议](../../Standards/BatchedDevelopmentWorkflow.md)执行，单周期最多两次修复重跑、单次 Editor 最长 12 分钟、整批施工验证 90 分钟。

## 手机交接输入

提交素材时提供能定位到资产的分支或 SHA、Prefab 和 Clip 路径、使用权范围，以及是否允许将源文件放入公开仓库。专有素材可在获准的私有环境验收。契约批准应指向具体时序表版本；届时将决定与尚待本地体验的项目分别记录。

## 周期 1 交付 · 单角色交接时序（提请批准）

审查对象为候选 21bd5cb。下表左侧描述该提交的调用行为，右侧是对首个正式角色的候选契约。ActionClock 持有逻辑终态，角色装配入口对外发布回执。以「绑定实例、Action ID」识别动作，外部延迟命令在交给绑定前先匹配两者。Animator 的当前写入方在移动和动作之间串行切换。终态先在装配入口登记为已交付，再通知消费者，避免回调造成重复通知；恢复移动前重新确认角色仍启用、且没有新的动作接管。

| 前态与请求 | 当前实现及证据边界 | 正式装配建议、顺序与验收断言 |
| --- | --- | --- |
| 移动中启动动作 | Lab 先 Stop 移动图，再 StartOrReplace；成功后记录 Start 与零点 Marker。 | 先只读检查素材与绑定条件，保存移动相位，再释放移动输出并绑定动作。成功仅发一次开始及对应零点 Marker。 |
| 启动被拒 | Lab 对带原生事件的 Clip 恢复已有步态；独占检查会拒绝已被其他图占用的 Animator。 | 可预知的拒绝保持旧输出和动作 ID；释放后创建引擎图失败则恢复相位。若恢复本身失败，显式报告角色动画故障并停止推进，不能发动作开始或恢复成功。 |
| 动作中暂停、恢复 | 时钟在 Paused 接受推进但保持进度，恢复沿用当前 ID。 | 图仍由该动作持有；暂停期间不重复交付 Marker，不发终态。 |
| 运行或暂停中替换 | StartOrReplace 返回旧 Cancelled、新 Running 及新零点 Marker；图中已采样新动作。 | 对外顺序为旧取消 → 新开始 → 新零点 Marker。交接期间保留动作写入权，中间不恢复移动；准备失败保留旧动作。 |
| 推进至自然完成 | TryAdvance 更新时钟、采样并返回 Marker 与 Completed；末帧及图仍保留。Lab 通过显式恢复操作释放图。 | 同步消费本次跨越的 Marker → 唯一完成回执 → 显式释放动作输出 → 若角色仍有效则按原相位恢复移动。完成后停用只清理资源。 |
| 主动取消 | TryCancel 关闭 Marker 会话并 Stop，再向调用者返回 Cancelled。 | 交付一次取消回执；角色继续活动时才恢复移动。重复取消或迟到推进均不新增回执。 |
| 活动中外部停用或直接销毁 | Lab 主动停用路径先 Cancel；绑定 OnDisable 会尝试取消并丢弃快照，随后 Dispose。Lab.Dispose 直接停用 Rig。 | 装配入口在生命周期清理时保证可观察到唯一取消；若绑定先被停用，仍须按本次动作核对已形成的终态。停用、销毁连续触发时只释放、不恢复移动；两种回调次序均需测试。 |
| 重建角色后到达旧命令 | 重建的绑定可重用数值 ID；绑定 API 只接收本绑定内 ID。 | 入口先比对绑定实例再核对 ID。旧命令即使 ID 与新动作相同也拒绝，新角色的时钟、姿态、回执计数均保持原值。 |

实现验收时分别记录命令、绑定身份、动作 ID、Marker 顺序、终态计数及 Animator 写入方。回调内启动下一动作时，旧动作的恢复步骤不得覆盖新输出。公开 API 的具体签名留至契约获批后的最小实现。[ActionClock](https://github.com/anna1577623417/3D-ARPG-Template/blob/21bd5cb39b2cc366682b39e0407ee62239dbeb8b/Assets/Arpg/Code/Runtime/Gameplay/Action/ActionClock.cs) · [绑定及 OnDisable](https://github.com/anna1577623417/3D-ARPG-Template/blob/21bd5cb39b2cc366682b39e0407ee62239dbeb8b/Assets/Arpg/Code/Runtime/Integration/Animation/ActionKineVanceBinding.cs) · [Lab 调用方](https://github.com/anna1577623417/3D-ARPG-Template/blob/21bd5cb39b2cc366682b39e0407ee62239dbeb8b/Assets/Arpg/Sandbox/AnimationLab/ActionBindingLab.cs)

本次逐项读取已归档 PlayMode XML，找到并核对 7 个 RuntimeBinding_When 用例与 1 个 LabRuntimeBinding_WhenAnimatorChangesOwner 用例，历史结果均为 Passed。它们覆盖图占用、相位恢复、末帧释放、绑定重建、准备失败、替换完成、停用与双角色隔离。正式发布者、销毁回执和回调重入为待实现及待验收行为。本次 Unity 执行为 NOT RUN。[原始 NUnit XML](https://github.com/anna1577623417/3D-ARPG-Template/blob/21bd5cb39b2cc366682b39e0407ee62239dbeb8b/Docs/Testing/LiveRegressionHandoff/PlayMode.xml)

## 周期 2 只读预检 · BLOCKED

核对远端 Unity 候选 21bd5cb 的跟踪资源。唯一 Prefab 是编辑器预览 PF_KineVancePreviewRig，其 Animator 的 Avatar 和 Controller 引用均为 0，Root Motion 关闭。两份 ANIM_MarkerDrop 与 ANIM_MarkerRise 位于 Sandbox，两者的 m_LoopTime 均为 0、m_Events 均为空。上述值来自序列化文件。本轮没有可做正式导入验收的目标素材。提供正式 Prefab、移动与动作 Clip 的提交和路径，以及使用权和可公开范围后，恢复周期 2。周期 3 还需上表批准记录。
