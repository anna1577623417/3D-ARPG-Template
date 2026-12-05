---
uid: "KV-N-0027"
book: "KineVance"
chapter_no: "06.01"
order: 230
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "专题07 Motion Matching"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_专题07_MotionMatching与FSM统一动画架构_2026-11-29.md"
source_ids:
  - "KV-QA-021"
previous: "01_Book/05_编辑器与可视化/05-04_AnimationTransitionLab与图预览调试"
next: "01_Book/06_MotionMatching高级算法/06-02_MM特征烘焙搜索与AI施工路线"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 06.01 · Motion Matching 解决什么问题

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-021|KV-QA-021]]

## 问题、结论与技术逻辑

Motion Matching 基于动画数据库查询当前最适合的姿态和未来运动片段，主要改善起步、急停、Pivot、方向反转与任意 Strafe 的自然衔接。它不是 Foot Lock 或 KCC，也不能凭空创造素材库中没有的姿态。

典型 Pose Search 对每个样本比较骨盆/脚部姿态、骨骼速度、未来轨迹和朝向等特征，添加切换成本防止每帧换 Clip。对于角色朝向不变、向左移动，查询应在角色局部运动坐标下表达“左向速度”，而非简单旋转角色正面。

Gameplay FSM 管行为权限，ActionSession 管攻击/闪避，Motor/KCC 决定真实运动，MM 只是 KineVance Locomotion 的可替换 PoseSelector。它不能绕过 ActionData 的取消合法性替换攻击动作。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 3. Strafe 脚步异常的五类根因

1. **方向素材不覆盖**：后退/左移/右移靠前进动作强行旋转；MM 能选择素材但不能创造缺失动作。
2. **脚步相位不一致**：当前左脚落地时切到右脚落地的循环；Phase Matching/Pose Matching 是更轻量的专门方案。
3. **角色速度与动画步幅不匹配**：KCC 的真实速度不同于动画原始速度；Stride Warping（必要时调播放速率）解决。
4. **触地后脚掌仍平移**：Foot Lock 将触地脚绑定到世界空间并用腿 IK 调整；MM 不能严格保证。
5. **ActorYaw 瞬时变化**：Strafe FacingYaw 与 Movement Heading 混同，导致脚拧、骨盆跳；Orientation Warping / Turn-in-Place / RootYawOffset + 角色朝向策略解决。

UE 官方 Lyra 示例还组合了 Distance Matching（起步停止）、Stride Warping（速度匹配）、Orientation Warping（四方向 Strafe 补角度）、Turn-in-Place、Mask 与 Animation Layers，而不是一种 MM 算法通吃。


### 4. 核心数学：Pose Search

将当前查询特征记为：

`q = [p_current, v_current, feet_contact, future_position_offsets, future_facing, gait_tags]`

离线动画数据库条目 `i`：

`f_i = [p_i, v_i, contact_i, future_trajectory_i, facing_i, tags_i]`

概念性评分：

`Cost(i) = wp ||p-p_i||² + wv ||v-v_i||² + wt Σ||trajectory(tk)-trajectory_i(tk)||² + wf FacingError + wc ContactMismatch + ws SwitchPenalty`

查询前应进行**硬性过滤**：骨架兼容、步态标签、武器姿态、当前 Grounding、跳跃/攻击许可等。代价最低并不代表可执行 Gameplay Action。

关键点：当前姿态约束让切换更连续；未来轨迹约束让动作符合意图；二者冲突时需要可解释的权重策略和切换门槛。

**避免每帧无意义换 Clip**：持续播放候选有继续播放偏置，设最小切换收益 `min_gain`、搜索节流、滞回及相位门槛；并对真正方向反转允许更高响应优先级。

#### 4.1 Strafe 预测轨迹

- 当前前向 `F = ActorFacingYaw` 与水平速度 `v` **分别保存**。
- 输入方向转换到角色朝向空间：`v_local = inverse(F) * v_world`，例如左移可为 `(-1,0)`。
- 对过去速度、当前真实速度与未来短期轨迹分别编码，不要简单用当前输入代替过去运动。
- 未来轨迹应来自 Motor/移动意图、加减速约束；在靠墙时依据最近碰撞及可行走速度作约束，不能始终预测冲进墙体。
- KCC 为最终实际位移权威。与数据库中的 root 轨迹不一致需要 Stride/FootIK/根视觉偏移修正。

## 工程验证与开放问题


- **待验收**：验收：同一批 Strafe 测试动画比较 BlendSpace、PhaseMatch 与 MM，记录姿态连续性及足部滑动。

- **开放问题**：完整 MM 是高级模块候选，不承诺立即替代现有 BlendSpace。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-008_MotionMatching不是防滑万能算法|S-008 · MotionMatching不是防滑万能算法]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_专题07_MotionMatching与FSM统一动画架构_2026-11-29|KineVance_专题07_MotionMatching与FSM统一动画架构_2026-11-29.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-021|KV-QA-021]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/05_编辑器与可视化/05-04_AnimationTransitionLab与图预览调试|05.04 · Animation Transition Lab 与图预览调试]]
　·　
下一章：[[01_Book/06_MotionMatching高级算法/06-02_MM特征烘焙搜索与AI施工路线|06.02 · MM 特征烘焙、搜索与 AI 施工路线]]

