---
uid: "KV-N-0022"
book: "KineVance"
chapter_no: "04.02"
order: 170
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第七轮 ActionTimeline"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审.md"
source_ids:
  - "KV-QA-013"
  - "KV-QA-018"
previous: "01_Book/04_战斗动作协作/04-01_SkillRouteSkillStage与CFG的流程权威"
next: "01_Book/04_战斗动作协作/04-03_AnimationMarker脚步音效与混合去重"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 04.02 · ActionTimeline、Cancel Window 与动画事件

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-013|KV-QA-013]] · [[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]]

## 问题、结论与技术逻辑

Gameplay 的取消窗口属于动作合法性，动画事件属于姿态或表现时机。二者可以都放在同一个可视化时间轴查看，却不能因为 UI 统一就把职责合并。

例如攻击有效帧与 CancelWindow 定义在 Action 0–1 轴上；FootContact Marker 则可定义在 Clip 源时间内。前者依据 ActionSession 合法性判定，后者由 KineVance 随 Clip 进度读取。攻速增益改变的是 ActionClock 推进，ClipRange/TimeWarp 保证动画仍能按比例播放完整。

对移动取消普攻后摇、释放蓄力全身接管等动作而言，ActionRuntime 决定能否取消，Animation Runtime 决定怎样播放并降低姿态跳变。不能把动画末尾事件当作技能结束的唯一依据。

### 统一时间轴上的两类权限

**Analysis**　同一编辑器游标可以投影 Action 进度和 Clip 采样位置。改攻速时先看 [[01_Book/03_动作时间与角色运动/03-03_ActionClock积分TimeWarp与事件跨越|03.03]] 的 Action 推进，再观察 ClipRange 的映射位移。合法取消一旦结束旧实例，旧阶段剩余的 Gameplay 事件不应再按正常推进处理。动画仍可在 [[01_Book/02_动画Runtime与姿态/02-02_CrossFade权重与连续中断|02.02]] 的过渡中采样旧姿态，表现 Marker 的消费规则另见 [[01_Book/04_战斗动作协作/04-03_AnimationMarker脚步音效与混合去重|04.03]]。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 四种时间与严格映射

变量：原始 Clip 长 `L` 秒；裁剪起终点 `a,b` 为源 Clip 归一化位置；Action 作者持续时长 `D0` 秒；战斗速率 `r_action(t)`；实际播放倍率 `r_clip`。

```math
T_{segment}=L(b-a),\quad T_{visual}=T_{segment}/r_{clip}
```

**FitToAction**，战斗速率常量时：

```math
r_{fit}=L(b-a)/D_0,\qquad
r_{clip}=r_{fit} r_{action},\qquad
D_{effective}=D_0/r_{action}
```

速度为变量时，使用作者时间 `τ`：

```math
\frac{d\tau}{dt}=r_{action}(t),\quad u=\operatorname{clamp}(\tau/D_0,0,1),\quad
c(u)=a+(b-a)F(u)
```

`F(u)=u` 是整段等比映射；`F` 也可以是按 Marker 分段的时间映射曲线。**严禁对已按动态 Duration 自动匹配的倍率再次乘攻速，以免重复缩放。**

#### 动画时间策略
- **FitToAction**：确保片段的表现进度和动作逻辑进度一致。
- **IndependentRate**：动画独立推进；需要超时保持/恢复规则。
- **FitToPhase**：前摇、挥刀、后摇分别映射；动作与 Clip 关键 Marker 要一致；必要时保持映射的一阶导数连续。
- **ManualTimeWarp**：用单调映射曲线控制采样位置；禁止意外倒放；特殊效果可显式启用倒放。

#### 片段边界策略
- ClampHold: 保持片段末尾姿态；易出现僵硬后摇。
- FadeToFallback: 在到达末端前过渡至恢复姿态。
- ContinueSource: 允许继续源片段末端后的动画，仅在有效范围内。
- LoopSegment: 适用于蓄力循环等有合格循环首尾姿态的片段。
- StopPlayback: 停止播放并由动作/层选择器接手。绝不能无声地把角色送到 Bind Pose。

#### 事件时间域
- **ActionNormalized（推荐 Gameplay 默认）**：`u∈[0,1]`，攻速变化后事件仍与逻辑阶段一致。
- **SourceClipNormalized**：用于美术标记与足部接触等源素材时间；依赖映射转至 Action 进度。
- **SegmentNormalized**：`s=(c-a)/(b-a)`；仅对非循环单调裁剪有效。
- **RealSeconds**：VFX、音效系统可以要求与现实时间绑定；必须显式标注。

例如原始 Clip 标记 `c=0.55`、片段 `[0.20,0.90]`：对应段内位置 `s=(0.55-0.20)/0.70=0.5`；FitToAction 且线性映射时，对应 Action 归一化时间也为 `0.5`。若改成 FitToPhase，则不再简单相等。


### 5. Cancel Window 设计

原用户结构：ActionData 中以归一化时间轨道定义 `0.70–1.00` 的取消区间，并可按目标动作标签 Movement/Offense/Defense/Interact 放行。

推荐结构：

```text
ActionData
├── ActionTags: Offense.Melee.Light, Weapon.Sword
├── CancelWindows
│   ├── [0.70, 1.00): allow Movement.* | Defense.*
│   ├── [0.82, 1.00): allow Offense.Combo.*
│   └── OnHitConfirmed window (conditional)
└── InterruptPolicy
    ├── CommitPoint (是否允许取消已产生的攻击结果)
    ├── QueueWindow / BufferExpiry
    ├── AnimationTransitionHint
    └── OnCancelMotionPolicy
```

`ActionTags` 是目标分类，不应把 `None` 定义为“通配所有分类”：
- None = 无分类；可用于未标记动作（是否允许由显式规则决定）。
- Any = 显式通配；建议使用独立枚举/标记而不是 None。
- 可多标签组合，允许用 AnyOf/AllOf/Exclude 做查询。
- 还有被动受击、击退、强制控制、空中动作、硬直、死亡等**强制打断**，不能仅以 Movement/Offense/Defense 四类覆盖。

**战斗取消检查顺序**：输入入队 → 候选 Action 分类与前置条件 → 查询当前 ActionClock.u 的窗口 → 检查优先级/不可取消保护/技能成本/冷却 → 执行取消事务 → 更新 Gameplay 状态与运动所有权 → 向动画播放器请求过渡。若攻击结果已 commit，不随视觉后摇淡出撤销。

**取消需要 3 个独立结果**：`GameplayLifetime`（旧动作何时不再合法）、`PresentationLifetime`（旧姿态何时完全退出）、`MotionLifetime`（旧 MotionProfile 是否立即停止、完成或转向）。

## 工程验证与开放问题


- **待验收**：验收：CancelWindow 0.7–1.0，HitStop、倍速、低帧率跨事件后不会发生旧动作幽灵命中。

- **开放问题**：具体标签根及最终分类由独立 GameplayTag 规范维护，不在 KV 内冻结。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审|Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-013|KV-QA-013]] · [[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/04_战斗动作协作/04-01_SkillRouteSkillStage与CFG的流程权威|04.01 · SkillRoute、SkillStage 与 CFG 的流程权威]]
　·　
下一章：[[01_Book/04_战斗动作协作/04-03_AnimationMarker脚步音效与混合去重|04.03 · Animation Marker、脚步音效与混合去重]]

