---
uid: "KV-N-0020"
book: "KineVance"
chapter_no: "03.05"
order: 140
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "专题05 Flash"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_专题05_KCC_Flash_地形安全落点_设计评审.md"
source_ids:
  - "KV-QA-016"
previous: "01_Book/03_动作时间与角色运动/03-04_MotionProfileRootMotion与PhysXKCC"
next: "01_Book/03_动作时间与角色运动/03-06_撞墙结束冲刺与技能阶段衔接"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 03.05 · Flash、穿墙和地形安全落点

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-016|KV-QA-016]]

## 问题、结论与技术逻辑

Flash 与普通连续运动不能先合并为一个 Sweep 请求。若原动作位移 2m，在累计 1m 时瞬移 0.5m，正确的求值顺序是 `MP 前段 → Flash 落点验证与提交 → MP 剩余段`；在无遮挡且方向恒定时总移动 2.5m。

墙体内部落点由 `TeleportLandingResolver` 生成候选：墙前、墙后和必要的侧向位置；每个候选需通过胶囊占位、Ground Probe、坡度、空间高度和技能策略检查。可选择 BlockAtWall、NearestValidSide、RequireFullCrossing 和 IgnorePathValidateEnd 等模式，但**修正距离上限**与**是否允许跨墙**必须独立。

不要先把角色放进 Mesh 再期待 ComputePenetration 给出游戏设计上正确的墙侧；它主要是局部几何分离工具。通常已有 Collider 足以做基础撞墙与 Flash，复杂多层地形才考虑可站立面和语义标记。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 3. 连续位移 + Flash 的有序求值

一次动作由累计位移 `D(u)` 和 Timeline 闪现事件 `E(u_f)` 组成。在一次更新跨越闪现时间 `u_0 < u_f <= u_1` 时必须拆段：

1. `Move( D(u_f)-D(u_0) )`：按连续移动碰撞策略计算实际位置 `P_1`。
2. `Relocate(P_1, flashRequest)`：生成期望位置 `P_target = P_1 + ΔFlash`，根据技能 Terrain Policy 计算合法位置 `P_2`，原子提交。
3. `Move( D(u_1)-D(u_f) )`：从 `P_2` 开始执行本帧剩余连续位移，得到 `P_3`。

示例：动作累计位移 2m，`D(0.5)=1m`；`u=0.5` 闪现 0.5m，随后连续移动余下 1m；无遮挡时最终位移 2.5m。实际遇墙时 P2/P3 由 KCC 裁决。**千万不要下一帧直接把 `P = ActionStartPosition + D(u)` 赋值，否则会抹去 Flash 调整并瞬间回弹。**

同一帧多个 Timeline 事件：按 `(normalizedTime, stableSequenceId)` 稳定排序；取消、死亡、地图迁移等命令具有明确先后政策；闪现事件必须按 `(ActionExecutionId, EventId)` 去重。显式 SeekPose/编辑器拖动不得提交 KCC 位移或触发 Flash。

#### 时间轴与朝向

- Flash 触发时间是 ActionNormalizedTime，而不是 ClipSamplePhase，避免动画 Trim/Speed/TimeWarp 改变逻辑位置。
- 连续曲线和 Flash 可以分别指定动作开始朝向、当前朝向或锁定目标方向；朝向来源必须由调用方明确声明。
- 动作被取消：后续未经过的 Flash 节点不执行；已经完成的 Flash 不自动回滚；旧视觉动画仍可淡出。


### 4. TeleportLandingResolver 原则

空间函数：`ResolveRelocation(origin, intended, characterCapsule, terrainPolicy) -> Resolved/Clamped/Rejected + actualPosition + metadata`。

推荐顺序：
1. 原点合法性与当前位置：存在初始轻微穿透时先恢复到可确认位置，不跨越无限距离。
2. 检查期望终点胶囊是否与 solid colliders 重叠。过滤 self / trigger / policy-ignore。
3. 若不合法，从目标沿运动方向两侧搜索最短合法候选；必要时有限宽度横向扇形搜索，限制最大样本数和距离。
4. 在候选位置检查站立高度/坡度/脚下支持/顶部空间/禁止区/楼层关系。
5. 用硬约束验证是否准许跨越障碍：`BlockAtWall` / `NearestValidSide` / `RequireFullCrossing` / `IgnorePathValidateEnd`。额外考虑最大延长距离和技能范围限制。
6. 在合格候选中选评分最低者。评分包括到目标的距离、修正高度、偏移角度；硬规则不能仅用软分罚分代替。
7. 原子提交 KCC 位置，刷新接地/碰撞/平台缓存，并保证随后连续移动从**真实落点**开始。
8. 无合法候选则明确拒绝/截停/退回合法起点，不在墙内生成角色。

#### 简化平面墙公式

墙从 `x=a` 到 `x=b`，角色水平胶囊半径 `r`，安全距离 `ε`：

`x_left=a-r-ε`, `x_right=b+r+ε`。若目标 `x_target` 在墙内，比较 `|x_target-x_left|` 与 `|x_target-x_right|`。这里只说明**平面墙的单轴情况**；3D 场景要考虑角、凹面、多障碍和地形层次，不能仅用 `ClosestPoint` 直接得出全局最近合法 capsule center。

#### 关键物理陷阱

- `CapsuleCast` 不会报告初始重叠。
- `OverlapCapsule` 用来发现可能重叠的邻居；对容差内接触需 `ComputePenetration` 验证，不要简单把接触视为深度穿透。
- `ComputePenetration` 给局部最小位移，不保证逃出复杂封闭地形后最理想的游戏落点；对非凸网格忽略背向三角形。
- 仅一个向下 Raycast/一次 NavMesh.SamplePosition，不能可靠处理多层、洞穴、薄片、桥梁及天花板。
- 大范围全图寻找最近合法落点会引起“技能距离 0.5m 却被挤出墙外 5m”，必须约束修正范围与策略。
- 角色高度、CapsuleCollider.center、rotation、scale、接地偏移要进入同一候选检查模型。
- `Physics.SyncTransforms()` 只用于必要的变换同步场景；更推荐用 `ComputePenetration` 的候选姿态参数实现无场景副作用检查，避免反复移动真实 Transform 探测。

## 工程验证与开放问题


- **待验收**：验收：薄墙/厚墙/凹墙/坡道/两层桥梁 Flash，非法终点拒绝；没有穿地、无限坠落与下一帧位置回弹。

- **开放问题**：LoL 位移交互是玩法参考，不等于获得其内部地形求解代码。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_专题05_KCC_Flash_地形安全落点_设计评审|KineVance_专题05_KCC_Flash_地形安全落点_设计评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-016|KV-QA-016]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/03_动作时间与角色运动/03-04_MotionProfileRootMotion与PhysXKCC|03.04 · MotionProfile、Root Motion 与 PhysX KCC]]
　·　
下一章：[[01_Book/03_动作时间与角色运动/03-06_撞墙结束冲刺与技能阶段衔接|03.06 · 撞墙结束冲刺与技能阶段衔接]]

