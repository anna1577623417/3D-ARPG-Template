---
id: BP-KV-001
title: KineVance 首份代码施工蓝图 · 单 Clip 播放
type: CodeBlueprint
topic: Animation
status: Proposed
implementation_status: PendingManualValidation
source_agent: Codex
created: 2026-12-05
updated: 2026-12-05
related: [DES-KV-001, KV-01]
---

# BP-KV-001 · 单 Clip 播放施工看图

先落位一个自有 PlayableGraph，绑定一个专用 Animator，播放非循环 Clip。这个切片给替换、释放和后续 CrossFade 提供基准。实际引擎测试使用合成子物体局部位置曲线，真实玩法角色验收另行进行。

```mermaid
flowchart LR
    Lab["AnimationLab<br/>录制或人工触发输入"] -->|"Play / Advance / Stop"| Player["ClipPlayback<br/>创建、替换、停止、释放"]
    Tests["PlayMode 测试<br/>固定 dt 与姿态断言"] --> Player
    Player -->|"自有，手动评估"| Graph["PlayableGraph"]
    Clip["AnimationClip"] --> ClipPlayable["AnimationClipPlayable"]
    Graph --> ClipPlayable
    ClipPlayable --> Output["AnimationPlayableOutput"]
    Output --> Animator["专用 Animator 与子层级"]
```

## 类型和落位

| 路径 | 类型或资产 |
|---|---|
| `Assets/Arpg/Code/Runtime/Presentation/Animation/KV/` | `ClipPlayback.cs`、`Arpg.Presentation.Animation.asmdef`，namespace `Arpg.Presentation.Animation` |
| `Assets/Arpg/Sandbox/AnimationLab/` | 驱动、`SC_AnimationLab.unity`、两份独立合成动画 Clip 与独立 Lab 程序集 |
| `Assets/Arpg/Tests/EditMode/Animation/` | 参数约束和未开始状态 |
| `Assets/Arpg/Tests/PlayMode/Animation/` | 实际姿态、替换和释放测试 |

`Arpg.Presentation.Animation` 为切片私有边界，不引用项目内其他程序集。专用程序集方便复核 Runtime 不依赖 Sandbox 或编辑器代码，并为将来是否独立发布保留选择。使用新目录、新资源和 Unity 生成的 .meta。现有基础设施目录、命名与 GUID 保持。

## 行为契约

| 入口或状态 | 首切片行为 |
|---|---|
| 创建 | 需要存在的 Animator，宿主专用且关闭 Root Motion、没有 Animator Controller 或现存 Playable 绑定。宿主调用方负责单一所有者及释放。 |
| `Play(AnimationClip)` | 验证 Clip 存在、非空、非 Legacy、非循环且长度大于零；首次连接自有图，替换时连接新 Clip 后释放旧节点。从零采样。同一 Clip 重新请求也从零开始。 |
| `Advance(float)` | 仅主线程显式调用，单位秒。检查有限非负输入，手动求值并夹在源 Clip 时长内。无 Clip 时保持原状态，停在末姿态直到停止或替换。 |
| `HasClip`、`TimeSeconds`、`DurationSeconds` | 只读快照。结束后仍保留绑定；停止后分别为 false、0、0。 |
| `Stop()`、`Dispose()` | Stop 销毁自有 Graph 并允许再次播放。Dispose 是终态且可重复调用。两者不强制重置视觉姿态；Disposed 后播放/推进拒绝。 |
| 时序与数据 | 宿主提供单一手动时钟并负责 Unity 生命周期。KV 本轮仅决定 Clip 采样，调用方检查输入错误。实验驱动无 Action/KCC 假实现和完成事件。 |

首轮动画时间用源 Clip 秒数。外部动作逻辑时间、跨帧 Marker、CrossFade、循环、借用 Graph、Root Motion、模型重定向、共享跨系统类型留待独立切片。每次失败先保留日志和测试结果，再进行有限轮修复，以完整回归收尾。

## 本轮验收

- 真实 Unity Graph 导入编译，合成曲线的初始、中间和终点局部姿态可断言。A→B 替换和同 Clip 重放归零可观测。停止、重复 Stop/Dispose、宿主禁用释放可验证。
- AnimationLab 可直接打开并进入 Play，按钮控制两段动画、暂停、步进、停止，并显示采样时间及姿态。项目构建场景清单保持原基线。
- 全量 EditMode、PlayMode、既有纯 C# 和静态目录回归。C# 独立套件验证原有纯逻辑，KV 的 Playables 结果依据 Unity 报告。
- 任务卡登记上下文、授权、写入范围和回退；PR 提供 XML、退出码、SHA、测试统计及阻塞项。[任务卡](../../../Tasks/Animation/KV-01.md)

[总规划](../../../Architecture/Animation/KineVanceDevelopmentPlan.md) · [研究书](https://github.com/anna1577623417/3D-ARPG-Template/tree/34971d30b4b18f55bcbd2ecb87c2680323b0250e/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook)
