---
id: DES-KV-001
title: KineVance 动画系统开发总规划
type: Architecture
topic: Animation
status: Proposed
implementation_status: InProgress
source_agent: Codex
created: 2026-12-05
updated: 2026-12-05
---

# KineVance 动画系统开发总规划

KineVance（KV）负责角色动画的播放、混合、采样及诊断。首条施工线用 Unity Playables 完成单 Clip 最小闭环，以可重复的姿态采样和生命周期测试确定运行时基础。编修后的研究书是技术来源，方案细节按切片审查。

## 本次基线

| 项目 | 本次核对结果 |
|---|---|
| 知识库 | `main`，`36eabec2326bc47335af4172ad182ee3a1c2053f`。其中包含 ARPG-PD-001 v1.0.0，文件 SHA-256 与上传附件一致。 |
| Unity 工程 | `infra/unity-6-7`，`d838733dda28ff4109142ed3a6aee5175c1ac6c4`。ProjectVersion 为 `6000.7.0b11` revision `9a8d8be46479`，Test Framework 为 `1.9.0`。 |
| 实际资产根 | `Assets/Arpg`。沿用已经存在的根和 GUID，目标树大小写迁移留给基础设施治理。 |
| 研究书 | PR #5 的公开 Vault，`34971d30b4b18f55bcbd2ecb87c2680323b0250e`。保留历史 Unity 6.6 语境，宿主 API 以锁定 Editor 实测。 |
| 分支 | 总规划和代码蓝图以 `main` 为文档 PR 基线。首个代码 PR 使用 `infra/unity-6-7` 作为依赖基线。 |

[工程方法 ARPG-PD-001](../../Standards/ModularParallelDevelopmentSkill.md) · [KV 研究书与决策边界](https://github.com/anna1577623417/3D-ARPG-Template/tree/34971d30b4b18f55bcbd2ecb87c2680323b0250e/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook) · [Unity 基线 ADR](https://github.com/anna1577623417/3D-ARPG-Template/blob/d838733dda28ff4109142ed3a6aee5175c1ac6c4/Docs/ADR/002-unity-6-7.md)

## 系统边界和后续接线

下面的箭头表示数据流。阶段推进、位移裁决、命中结算分别由各模块负责。后续真实调用通过各自的公开契约在 Integration 组装。

```mermaid
flowchart LR
    Input["Input 或 EnemyAI"] -->|"意图"| Action["FSM / Action<br/>阶段、取消与玩法时间"]
    Combat["Combat<br/>命中与结算"] -->|"命中事实"| Action
    Action -->|"候选动画请求"| Composition["Integration<br/>真实契约适配"]
    Movement["Movement / KCC<br/>实际速度、位置、接地"] -->|"运动快照"| Composition
    Composition --> KV["KV Runtime<br/>动画图、时间与采样"]
    Motion["MotionProfile<br/>请求位移"] --> Movement
    KV -->|"姿态"| Animator["Unity Animator"]
    Lab["AnimationLab<br/>先以合成 Clip 独立验证"] --> KV
    Authoring["Authoring / Preview<br/>后续单独验证"] --> KV
```

首切片中 `Arpg.Presentation.Animation → UnityEngine`，测试和 Lab 各自引用动画模块。D0 是模块局部的播放与生命周期设计，D3 是真实 Playables 求值。Action、Movement 和 Combat 的接口与时钟映射属于 D2，等各方最小契约确定后登记。根运动进入实际位移裁决属于 D4，需单独评审写入权和碰撞反馈。

## 切片顺序

| 切片 | 依赖 | 独立验收 | 研究基线 |
|---|---|---|---|
| KV-00 基线与边界 | Unity 6.7 候选工程 | 基线、写入路径、依赖图和适用门禁可复验 | 01.01、01.03、07.01 |
| KV-01 单 Clip 与生命周期 | KV-00 | 实际采样、重放、替换、停止、结束端点、释放，配置可操作的 AnimationLab | 01.03、02.01、07.01 |
| KV-02 CrossFade 与打断 | KV-01 | 零时长、权重和连续性、A→B 中途请求 C、重复目标策略；记录姿态，惯性过渡另有实验 | 02.02、02.03、05.04 |
| KV-03 Locomotion | KV-01 的受审公开边界 | 合成速度及方向输入驱动静止/起停/转向；对齐相位和世界空间脚滑分别验证 | 02.04、02.05、02.06 |
| KV-04 隔离预览 | KV-01 的可控采样，过渡诊断另依赖 KV-02 | 独立 Preview Scene、Seek、清理和污染检查；UI 交互待人工验收 | 05.01–05.04 |
| KV-05 动作接口、时钟与 Marker | KV-01、Action 侧契约协调 | ActionClock 与 ClipTime 分域，核对跨区间、结束、取消、Seek 和实例去重 | 03.02、03.03、04.01–04.03 |
| KV-06 独立包评估 | 上述可公开组件及许可审查 | 若用户批准 UPM，另验干净宿主安装、示例、测试和依赖方向 | 07.02、07.03 |

Motion Matching 等在可重放的 Locomotion 基线后单独立项。优先验证纯 C# 参考搜索与真实 Unity 采样。模块独立验收后，按 Action × KV、Movement × KV 的顺序分别验证正常、拒绝、取消、暂停、销毁与无旧事件串扰，再决定 Combat 接入。每次真实接线使用双方候选 SHA 和专用 IntegrationLab。

## 并行工作与门禁

- 本轮只开启 KV-01 施工线。下一轮可在播放公开边界稳定后并行推进 Locomotion 与 Preview 的独立工作包。工程版本、包、共享设置、公共场景及共享契约继续单人写入。
- G0 记录实际基线；G1 审查路径、GUID、程序集和纯 C#；G2 运行全量 Unity EditMode/PlayMode；G3 审查生产到 Lab/Tests 的资源及代码隔离。后续真实接线单独 G4；正式场景和出包属于未来 G5。
- 独立 Unity CI 仍为后续优化。当前使用真实 Codex Cloud Editor、退出码、NUnit XML、.NET TRX 与 Git SHA。Windows 视觉和手感留待人工验证。
- 每次执行完成后，按本轮测试证据更新下一张任务卡，写清实际依赖、范围、验收条件和阻塞。遇到阻塞时，下一张任务卡优先记录可复现条件和需要补齐的前置。
- 合并由用户裁决。基础设施合入之后，核对 ancestry 和 PR 差异及最终候选 SHA 的回归，再考虑将代码 PR 改投 `main`。

[首份代码施工蓝图](../../Blueprints/Code/Animation/KineVancePlayback.md) · [任务卡](../../Tasks/Animation/KV-01.md)
