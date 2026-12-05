---
uid: "KV-N-0008"
book: "KineVance"
chapter_no: "02.06"
order: 90
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第六轮 Bone Mask"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_第六轮_Layer_WeightedMask_AnimationJobs_技术评审.md"
source_ids:
  - "KV-QA-007"
  - "KV-QA-012"
previous: "01_Book/02_动画Runtime与姿态/02-05_步态相位同步停止与脚滑诊断"
next: "01_Book/03_动作时间与角色运动/03-01_跳跃离散起落与连续空中参数"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 02.06 · 动画 Layer、Hips 与逐骨骼 Mask

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-007|KV-QA-007]] · [[80_Conversation/TurnFiles/KV-QA-012|KV-QA-012]]

## 问题、结论与技术逻辑

蓄力移动场景应该允许下半身继续 Locomotion、上半身保持蓄力姿态；松手释放时则可以渐变为全身攻击。普通 AvatarMask 的人体分区可能把 Hips 与身体覆盖区绑定，使脚与骨盆的控制权难以细调。

逐骨骼 Mask 对每个骨骼提供局部覆盖系数 `m_b`：`α_b=w_layer·m_b`。局部位置可线性混合，旋转需采用合适的四元数插值。Mask 必须显示骨骼树、父子继承、权重热力图、运行时叠加来源。

首版优先使用 Unity 的 LayerMixer/AvatarMask；只有软权重、骨盆精细控制确有需求时，才引入自研 Animation Job。不要默认逐骨骼 Jobs 比官方实现更快，需真实 Profiler 对照。**Root Motion 权威不随同一 Mask 系数自动转移。**

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 3. 游戏场景 A：Walk/Run 时双手蓄力→全身释放

#### 3.1 阶段契约

| 阶段 | Base | Upper Overlay | 骨骼控制 | KCC/Gameplay |
|---|---|---|---|---|
| Charge Enter | Walk/Run | 进入蓄力 Clip | 上身逐渐接管；骨盆低权重 | 继续允许移动 |
| Charge Hold | Walk/Run BlendSpace | Charge Hold/Loop | 腿/骨盆保留步态；手臂完全蓄力 | 运动规则、方向/速度由 Gameplay/KCC 控制 |
| Release | Release Attack FullBody | 可选同步 Release Upper | 腿/骨盆交给 Attack；上半身保持姿态连续 | Gameplay 禁止新的移动意图，不强迫瞬间清零真实速度 |
| Recovery | Idle/Move/Run | Overlay Fade Out | 姿态交回 Locomotion | 允许依据战斗窗口恢复输入 |

**失效模式**：只让 Mask 从 Upper 扩大到 FullBody，但上层仍播放 ChargeHold —— 腿部会收到错误的 ChargeHold 腿姿态；只让 Layer 整体淡出，再让 Base 淡入 Release，可能导致手臂双重淡化并突跳。

#### 3.2 两条实现路线

**路线 A（首版）**：内置 LayerMixer + 基础层 CrossFade 到 Release；上层同步播放/保留对应的 Release Upper 并淡出；对齐时间和中断规则。优点是成熟、可复用 Unity 实现；缺点是可能需要双轨道播放同类 Clip，时间同步更重要。

**路线 B（高级）**：一个 Action Pose 来源 + 动态权重分布，骨骼从 ChargeHold 的上身覆盖逐步迁移到 FullBody Release，支持每根骨骼独立的 Easing。优点是表达能力更强；代价是自研骨骼混合器、过渡优先级和 Root Motion policy。

**建议**：先交付 A 的完整链路，验证场景后再实现 B。不可把 A+B 同时作为强制基础层架构。

---

## 工程验证与开放问题


- **待验收**：验收：Run+Charge 全身覆盖切换，Hips 权重 0/0.5/1 比较；验证 Root Motion 仍由 KCC 或策略统一处理。

- **开放问题**：Additive 与 Override 的混合顺序及 Generic/Humanoid Mask 不同路径待验证。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-003_HumanoidHips分区与RootMotion误区|S-003 · HumanoidHips分区与RootMotion误区]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_第六轮_Layer_WeightedMask_AnimationJobs_技术评审|Animancer_v8_第六轮_Layer_WeightedMask_AnimationJobs_技术评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-007|KV-QA-007]] · [[80_Conversation/TurnFiles/KV-QA-012|KV-QA-012]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/02_动画Runtime与姿态/02-05_步态相位同步停止与脚滑诊断|02.05 · 步态相位同步、停止与脚滑诊断]]
　·　
下一章：[[01_Book/03_动作时间与角色运动/03-01_跳跃离散起落与连续空中参数|03.01 · 跳跃：离散起落与连续空中参数]]

