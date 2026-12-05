---
uid: "KV-N-0018"
book: "KineVance"
chapter_no: "02.03"
order: 60
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "惯性过渡专题"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/Animancer_v8_第三轮_CrossFade_惯性过渡与中断_技术评审.md"
source_ids:
  - "KV-QA-005"
previous: "01_Book/02_动画Runtime与姿态/02-02_CrossFade权重与连续中断"
next: "01_Book/02_动画Runtime与姿态/02-04_1DMixer与2DBlendSpace的算法"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 02.03 · Inertialization、Rebase 与姿态历史

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-005|KV-QA-005]]

## 问题、结论与技术逻辑

惯性过渡在目标动画姿态上施加随时间归零的偏差，而不是长期采样一堆旧动画：`P_final(t)=P_target(t)⊕ΔP(t)`。偏差的初始值来自切换瞬间的旧输出与新目标的姿态差、速度差，不能直接把两个四元数相减。

用于单骨骼局部平移的三次 Hermite 偏差可写为：

$$x(t)=(2u^3-3u^2+1)x_0+(u^3-2u^2+u)Tv_0,\quad u=t/T.$$

它满足起点偏差 `x0`、速度差 `v0`，并在 `T` 时回到零偏差、零速度。旋转建议采用四元数 `log/exp` 映射，但必须处理符号等价、接近 180° 和骨骼局部空间。

A→B→C→D 连续中断时的关键是 **Rebase**：用最近真实输出姿态与速度重新建立下一次衰减，不简单叠加旧 Job。实际动画图是否能在请求帧获得目标姿态，需要明确求值时序。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 4. 惯性过渡的数学：姿态差异的衰减

**[W]** 参考 David Bollo 在 GDC 2018《Inertialization: High Performance Animation Transitions in Gears of War》的公开资料。核心思想是只采样新目标动作，把旧输出姿态与目标姿态之间的差异转化为随时间衰减的补偿。

#### 4.1 三次 Hermite 初版（开发原型）

令 `x0 = oldPose - newPose`，`v0 = oldOutputVelocity - newTargetVelocity`，`T = transition duration`，`u=t/T`。姿态差值衰减为：

`offset(t) = (2u³ - 3u² + 1) x0 + (u³ - 2u² + u) T v0`。

此公式满足 `offset(0)=x0`、`offset'(0)=v0`、`offset(T)=0`、`offset'(T)=0`，但不必然让加速度连续。位置与旋转应分别在正确的空间运算，旋转用四元数对数映射到旋转向量后再衰减。

#### 4.2 五次多项式（高级候选）

要进一步约束起点与终点加速度，可使用五次多项式：

`x(t)=A t⁵+B t⁴+C t³+(a0/2)t²+v0 t+x0`

要求 `x(T)=0, x'(T)=0, x''(T)=0`；`A, B, C` 来自这些边界条件。GDC 文档展示了系数及避免 Overshoot 的讨论；实现中还必须考虑异常速度、T 太短、180°附近旋转、非均匀采样等情况。

#### 4.3 旋转如何实现

设目标骨骼局部旋转 `q_target`、旧最终局部旋转 `q_old`，约定左乘修正：`q_delta=q_old * inverse(q_target)`，令 `r0=log(q_delta)`，按 Hermite / Quintic 在旋转向量空间衰减 `r(t)`，然后输出 `q_final=exp(r(t))*q_target(t)`。

必须对四元数符号、最短路径、旋转向量幅度和顺序作统一约定；切换时需要参考 **最终已应用修正的输出姿态**，不能只读取上次采样的原始 Clip。

#### 4.4 惯性不等于物理

这是计算骨骼 pose 偏差的衰减，不给角色的 KCC / Rigidbody 施加运动冲量。Root Motion、地形碰撞和技能位移继续由单独的角色移动权威模块处理。

## 工程验证与开放问题


- **待验收**：验收：单骨骼边界条件数值测试；完整骨架 A→B→C→D 反复打断，测量速度跳变和过冲。

- **开放问题**：历史采样位于 IK 前后、Animation Job 的准确接入时机尚待实验。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/Animancer_v8_第三轮_CrossFade_惯性过渡与中断_技术评审|Animancer_v8_第三轮_CrossFade_惯性过渡与中断_技术评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-005|KV-QA-005]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/02_动画Runtime与姿态/02-02_CrossFade权重与连续中断|02.02 · CrossFade、权重与连续中断]]
　·　
下一章：[[01_Book/02_动画Runtime与姿态/02-04_1DMixer与2DBlendSpace的算法|02.04 · 1D Mixer 与 2D BlendSpace 的算法]]

