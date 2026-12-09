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
