---
uid: "KV-N-0011"
book: "KineVance"
chapter_no: "03.04"
order: 130
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "RootMotion / MP / KCC"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_ADR045-049_第八轮_时间_API_MotionProfile_KCC.md"
source_ids:
  - "KV-QA-012"
  - "KV-QA-015"
previous: "01_Book/03_动作时间与角色运动/03-03_ActionClock积分TimeWarp与事件跨越"
next: "01_Book/03_动作时间与角色运动/03-05_Flash穿墙和地形安全落点"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 03.04 · MotionProfile、Root Motion 与 PhysX KCC

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-012|KV-QA-012]] · [[80_Conversation/TurnFiles/KV-QA-015|KV-QA-015]]

## 问题、结论与技术逻辑

MotionProfile 的 X/Y/Z 曲线建议采用局部累计位移 `D(u)`，单 Tick 请求增量为 `D(u1)−D(u0)`。它表达“希望移动多少”，不等于真实位置。KCC 结合 Sweep、Slide、Grounding、StepUp/Down 与穿透恢复计算最终位移。

Root Motion 可以提供额外运动来源，也可以仅用于观察诊断，但不得与 MotionProfile 和 Transform 直接位移重复应用。动画层的视觉权重不自动获得 Actor 位移权限。

Unity PhysX 提供 CapsuleCast/Overlap/ComputePenetration 等几何查询；KCC 负责决定墙边滑动、坡度限制、上台阶、贴地、重力以及运动源的仲裁。技能是否允许穿墙则由外部 Gameplay 规则配置，KCC 只按策略执行。

### 运动请求如何成为技能执行结果

**Analysis**　先用前后进度对应的累计位移求差，再让 Motor 解算可执行的位移。混合后的 Root Motion 如由规则选作运动来源，也要经过同一职责边界。调试时同时记录请求增量和实际增量，就能判断偏差源于曲线采样还是碰撞裁决。[[01_Book/03_动作时间与角色运动/03-05_Flash穿墙和地形安全落点|03.05]] 处理区间内突发的离散 Flash，[[01_Book/03_动作时间与角色运动/03-06_撞墙结束冲刺与技能阶段衔接|03.06]] 处理 KCC 拒绝推进时技能是否转段。

**SourceFact · 附件**　[三轴 MotionProfile 曲线笔记](../../90_Sources/Attachments/XZY三轴MotionProfile位移曲线.txt) 保留上传时的文件名与内容。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 统一数学

定义 `L` 为原 Clip 秒数，`a,b` 为 0..1 范围且 `a<b`，选定时长 `S=L(b-a)`；`D` 是基础 Action 逻辑持续秒数；`u` 是 ActionNormalizedTime，范围为 `[0,1]`。

作者速率形状 `m(u)>0`，积分 `A(u)=∫_0^u m(s)ds`，`I=A(1)>0`。定义 `F(u)=A(u)/I`，则 `F(0)=0`、`F(1)=1` 且单调递增。Clip 采样位置（以秒计）为 `tclip(u) = La + S F(u)`。由链式法则：

`dtclip/dtreal = (S/D) × (m(u)/I) × r_action(t)`，其中 `du/dtreal = r_action/D`。

- `FitActionDuration`：`D` 与 `S` 决定平均播放速度，不能再无条件独立乘 `BasePlaybackSpeed`，否则会改变终点。
- `FixedBasePlaybackSpeed`：`BasePlaybackSpeed` 权威，Clip 的完成时刻由它和速率曲线决定；动作逻辑 Duration 独立，必须给出片段结束策略。
- `ConstrainedFit`：保留基础倍率偏好和约束，尝试优化；如限制不能共同满足则明确报错。

与 `m(u)` 索引不同，若速率函数是**Clip 相位** `m(x)` 的函数，归一化常数涉及 `∫(1/m(x))dx`，不能用上述 `1/I` 规则。

#### 分段线性曲线解析积分

每段点 `(u0,m0),(u1,m1)`，面积 `Aseg = (m0+m1)(u1-u0)/2`，段内偏移 `d` 时累积面积 `m0*d + (m1-m0)d²/[2(u1-u0)]`。存储每段前缀和；每帧二分定位片段并用解析公式，避免热路径分配与数值求积误差。

**关键数据检验**：时间严格升序、两端覆盖、速率有限且正常模式大于最小值、积分大于零、片段有效；严格匹配 `F(1)` 的误差与作者速率范围/坡度约束分开检验。


### 6. 第八轮：运动管线

**默认路径（外部 MotionProfile 权威）**：

```text
Input/AI -> Combat FSM -> ActionClock (u0,u1)
    -> MotionProfile Sample D(u1)-D(u0)
    -> MovementIntent (Z/X/Y, heading, additive/override)
    -> Motion Arbitration (Locomotion, Skill, Knockback, Gravity)
    -> KCC Sweep / Slide / Grounding -> Actual Delta
    -> KineVance ClipTime = SegmentStart + SegmentDuration*F(u1)
    -> Animation Layers -> Inertialization -> Foot IK -> Final Pose
```

三轴累计位移轨道：`Δp_local = D(u1)-D(u0)`；在声明了朝向策略后转换到世界坐标；碰撞后 `Δp_actual` 可小于期望；定义 `e = Δp_desired - Δp_actual` 作为表现纠正/调试输入。注意 XZ 碰撞与 Y 重力、技能上升权威冲突等规则。

**Root Motion 作为可选源**：动画采样得到 `deltaPosition/deltaRotation` 后提交给 MotionArbitration，最终仍通过 KCC 执行；不可同时让 Animator 自动移动 Actor，避免双重位移。与默认的先 KCC 后姿态不同，此模式可能需要分阶段动画预求值/单独根运动提取。避免在没有原型验证的情况下宣称一次 Graph Evaluate 就可以同时得到全部早期 Root Motion 和晚期 Foot IK。

## 工程验证与开放问题


- **待验收**：验收：2m 突进撞墙 0.6m，ActualDelta 不超过合法边界；动作中断后无回弹或双倍 Root Motion。

- **开放问题**：MotionProfile 原始曲线文档只反映用户既有设计概念，并非完整可编译 MotionProfile 源码。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_ADR045-049_第八轮_时间_API_MotionProfile_KCC|KineVance_ADR045-049_第八轮_时间_API_MotionProfile_KCC.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-012|KV-QA-012]] · [[80_Conversation/TurnFiles/KV-QA-015|KV-QA-015]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/03_动作时间与角色运动/03-03_ActionClock积分TimeWarp与事件跨越|03.03 · ActionClock、积分 TimeWarp 与事件跨越]]
　·　
下一章：[[01_Book/03_动作时间与角色运动/03-05_Flash穿墙和地形安全落点|03.05 · Flash、穿墙和地形安全落点]]

