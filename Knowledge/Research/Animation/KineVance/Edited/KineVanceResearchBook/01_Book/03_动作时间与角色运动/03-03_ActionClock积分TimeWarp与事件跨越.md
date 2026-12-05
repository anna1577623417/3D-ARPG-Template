---
uid: "KV-N-0010"
book: "KineVance"
chapter_no: "03.03"
order: 120
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "专题04 TimeWarp"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_专题04_动画速率积分归一化与事件边界.md"
source_ids:
  - "KV-QA-014"
  - "KV-QA-015"
previous: "01_Book/03_动作时间与角色运动/03-02_ActionDataAnimationBinding与外部API"
next: "01_Book/03_动作时间与角色运动/03-04_MotionProfileRootMotion与PhysXKCC"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 03.03 · ActionClock、积分 TimeWarp 与事件跨越

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-014|KV-QA-014]] · [[80_Conversation/TurnFiles/KV-QA-015|KV-QA-015]]

## 问题、结论与技术逻辑

Action 的逻辑时间 `u∈[0,1]` 与 Clip 的采样时间属于不同坐标域。若作者用 `m(u)>0` 描述“先慢后快”且不改变动作总体完成时长，可令

$$F(u)=\frac{\int_0^u m(s)ds}{\int_0^1 m(s)ds},\quad t_{clip}(u)=La+L(b-a)F(u).$$

从而保证 `F(0)=0`、`F(1)=1`。例如分段线性曲线点 `(0,.8),(.5,.8),(.8,1.2),(1,1.2)`，总面积 `0.94`，归一化后保留快慢比例，不再需要尾部临时提速补偿。

如果速率定义在 Clip 进度而不是 Action 进度，就应求 `∫1/m(x)` 型关系；编辑器必须标出时间域，不能混用。Marker 采用 `Advance(prevU,currU)` 的区间跨越逻辑处理低帧率与循环；Seek 不派发事件。

### 时间域落到事件游标

**Analysis**　同一个推进区间会得到两套坐标。动作事件检查 Action 的前后进度，Clip Marker 则检查映射后的采样前后时间。低帧率时帧末的一个采样点不足以发现被跨越的多个 Marker。循环折回要把尾段和下一圈头段按原顺序处理，具体端点规则及倒放仍需实验。播放器拖动只重新取样，跨越事件由正常 Advance 处理。动作取消后的时间区间归属见 [[01_Book/04_战斗动作协作/04-02_ActionTimelineCancelWindow与动画事件|04.02]]。

**SourceFact · 附图**　用户截图记录了积分归一化的原讨论。图里的 `t_start` 与 `t_end` 对应正文的 `La` 与 `Lb`。  
![积分 TimeWarp 的原始讨论截图](../../90_Sources/Attachments/1000037502.jpg)

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 1. 基准语义

- `D_base`：ActionData 基础逻辑时长（秒），不强制等于动画 ClipLength。
- `a,b`：非破坏性采样区间，原 Clip 归一化起点与终点，`0<=a<b<=1`。
- `L`：完整 Clip 时长（秒）；`S=L*(b-a)` 为被选动画片段长度（Clip seconds）。
- `u`：Action 逻辑归一化时间（0→1），由 ActionClock 根据 Gameplay 速率推进。
- `m(u)`：作者绘制的相对动画速率曲线，定义域是 **Action 归一化时间**，不是 Clip 归一化时间；要求有限、非负，建议严格正。
- `A(u)=∫_0^u m(s) ds`；`I=A(1)>0`。
- `F(u)=A(u)/I`：单调非降的 *源动画完成度*；`F(0)=0,F(1)=1`。
- `ClipTimeSeconds(u)=L*a + S*F(u)`：每一帧直接求采样位置。动作倍率变化时只改变 `u` 推进速度，不需要重新矫正曲线尾部。
- `dClipTime/dRealTime=(S/D_base)*(dτ/dt)*m(u)/I`，其中 `u=τ/D_base`，`dτ/dt` 是 Gameplay 速率倍率。

> 对比：如果速率曲线是 Clip 进度 `x` 的函数，则 `dx/dt = (k/D)m(x)`，完成条件为 `k=∫_0^1[1/m(x)]dx`，不是 `1/∫m`。两种定义必须在编辑器中禁止混用。

#### 数学核对示例

Clip 片段长 `S=1.2s`，ActionDuration=`D=0.8s`，匀速匹配为 `1.5×`。

速率曲线关键点 `(0,0.8),(0.5,0.8),(0.8,1.2),(1,1.2)`，线性插值：

- `I = 0.5*0.8 + 0.3*(0.8+1.2)/2 + 0.2*1.2 = 0.94`。
- 全局归一化 `k=1/I=1.063829787`。
- 速率范围：`1.5 * 0.8 / .94 ≈ 1.2766×` 至 `1.5 * 1.2 / .94 ≈ 1.9149×`。
- `u=.5` 时实际完成度 `F=.4/.94≈.42553`；`u=.8` 时 `F=.7/.94≈.74468`；`u=1` 时 `F=1`。
- 保留节奏比例 `1.2/0.8=1.5`；无尾部特殊补帧。


### 3. 时间求值实现策略

建议烘焙只读 `RateIntegralTable`（各节点累计面积、段斜率、总面积），每个 `ActionRuntimeInstance` 单独持有 `ActionClock`、Clip 片段及播放句柄；每帧二分段落求 `A(u)`，不在热路径做数值积分或分配对象。可以通过独立适配层对 `AnimationClipPlayable.SetTime(clipTimeSeconds)` 进行确定性采样，并手动控制对应 PlayableGraph 求值，或者在自动播放方案下由积分得到目标播放速率；两种方案须分别实验验证时间对齐、Root Motion 和同步组兼容性。

**特别注意**：上传 Animancer v8 `AnimancerEvent.Dispatcher.OnSetTime()` 会将上次归一化时间标记设为 NaN，随后第一次更新重新捕获时间基准。如果每帧 `SetTime`，不能假定内建 Animancer Event Dispatcher 会可靠触发所有跨越 Marker。Gameplay 事件必须由 ActionClock 自己的 `[u_prev,u_curr]` 越过检测驱动；Clip 级视觉 Marker 若使用独立曲线时间也应从实际 Clip 进度显式调度。

#### 动态攻速

`dτ/dt = attackRate(t)`；`u=τ/D_base`。无论动作中途 buff 增减如何，`F(u)` 映射仍可保证在 `u=1` 时完成 Clip 片段。若 Timeline 事件按 Action 归一化时间定义，不受 Clip 长度与速率变化影响。暂停或 HitStop 需要显式冻结哪个时钟。避免使用已缩短的 `D_eff` 后重复乘 `attackRate`。

## 工程验证与开放问题


- **待验收**：验收：端点精确、曲线正值和有限性、极小面积拒绝、跳帧跨 Marker、暂停/倒放/循环边界。

- **开放问题**：分段线性解析积分可作为基线；Hermite 切线曲线不能直接当作分段直线处理。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_专题04_动画速率积分归一化与事件边界|Animancer_专题04_动画速率积分归一化与事件边界.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-014|KV-QA-014]] · [[80_Conversation/TurnFiles/KV-QA-015|KV-QA-015]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/03_动作时间与角色运动/03-02_ActionDataAnimationBinding与外部API|03.02 · ActionData、AnimationBinding 与外部 API]]
　·　
下一章：[[01_Book/03_动作时间与角色运动/03-04_MotionProfileRootMotion与PhysXKCC|03.04 · MotionProfile、Root Motion 与 PhysX KCC]]

