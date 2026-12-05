---
uid: "KV-N-0009"
book: "KineVance"
chapter_no: "03.02"
order: 110
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "专题03 / 第八轮 API"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审.md"
source_ids:
  - "KV-QA-013"
  - "KV-QA-015"
previous: "01_Book/03_动作时间与角色运动/03-01_跳跃离散起落与连续空中参数"
next: "01_Book/03_动作时间与角色运动/03-03_ActionClock积分TimeWarp与事件跨越"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 03.02 · ActionData、AnimationBinding 与外部 API

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-013|KV-QA-013]] · [[80_Conversation/TurnFiles/KV-QA-015|KV-QA-015]]

## 问题、结论与技术逻辑

用户原工程的 ActionData 已包含 Duration、ClipRange、Speed 等动画配置。重制版可将动画字段抽象为 `AnimationBinding` 语义对象，但不要求每个动作都新建一个独立 SO。是否需要共享资产取决于真实复用需求，而不是为了架构整洁制造繁琐文件。

**四种时间不可混同：** 原始 ClipLength、选取片段 ClipRange、动作逻辑 ActionDuration 与实际播放倍率 PlaybackSpeed。Duration 与 BasePlaybackSpeed 不可能同时独立作为绝对权威；需明确 FitActionDuration、FixedBaseSpeed 或受约束匹配策略。

公开 API 应分为数据作者层、已校验不可变 Plan 层和单次播放实例控制层。`Play` 返回带 Generation 的 Handle；`AdvanceAction` 接受逻辑归一化区间并派发跨越事件；`SeekPose` 只负责编辑器取姿态，不能在拖动时造成攻击命中或瞬移副作用。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 1. 动画绑定应成为独立可编辑对象，不必一律是独立资产

```text
ActionDataSO  (Gameplay Owner)
├── ActionId / ActionTags / Gameplay Rules
├── BaseDuration + SpeedPolicy
├── AnimationBinding (内嵌 [Serializable]，独立 Inspector/Editor)
│   ├── SourceClip, SourceRange, LoopPolicy
│   ├── SyncPolicy, RatePolicy, CompletionPolicy
│   ├── FadeIn / FadeOut / TransitionHint
│   ├── Layer/Mask/PoseTransitionHints
│   └── Optional PresentationMarkers
├── ActionTimeline (Gameplay 语义化轨道)
│   ├── Commit / Hit / Active / Recovery
│   ├── CancelWindows / MovementRules
│   └── VFX/SFX requests
├── MotionBinding (MotionProfile / MotionPolicy)
└── ActionRuntimeInstance
    ├── Clock + PlaybackHandle + LifetimeToken
    ├── ResolvedSpeed/Duration
    ├── EventDispatchState
    └── MotionRequestState
```

采用两层数据模型：定义（Authoring Data）可序列化；播放中实例状态不写回 SO。

#### 不同粒度配置建议
- **嵌入字段**：95% 只服务于一个动作的 AnimationBinding。
- **独立 Clip/Segment Asset**：跨多个动作共享同一段采样范围、Marker、节奏信息时。
- **独立 TransitionProfile Asset**：跨动作共享淡入淡出风格/惯性、Mask、入场姿态时。
- **ActionData 不应依赖动画插件内部类**：经由独立接口/适配器对接；可为纯技术美术工具提供 AnimationBinding Editor。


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

## 工程验证与开放问题


- **待验收**：验收：0.8s Action / 1.2s Clip / 任意 ClipRange 的精准结束，预览 Seek 不触发 Gameplay。

- **开放问题**：最终字段名称和配置对象形态约定为开发期微调，不应在本资料包写成冻结 API。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审|Animancer_v8_专题03_ActionTimeline_攻速_取消与第七轮源码评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-013|KV-QA-013]] · [[80_Conversation/TurnFiles/KV-QA-015|KV-QA-015]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/03_动作时间与角色运动/03-01_跳跃离散起落与连续空中参数|03.01 · 跳跃：离散起落与连续空中参数]]
　·　
下一章：[[01_Book/03_动作时间与角色运动/03-03_ActionClock积分TimeWarp与事件跨越|03.03 · ActionClock、积分 TimeWarp 与事件跨越]]

