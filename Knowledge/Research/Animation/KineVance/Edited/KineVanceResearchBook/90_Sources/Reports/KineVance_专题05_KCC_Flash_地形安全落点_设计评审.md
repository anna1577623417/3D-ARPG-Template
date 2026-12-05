# KineVance · 专题 05：Unity PhysX KCC / MotionProfile Flash / 地形感知落点求解

**状态**：架构提案（尚未执行 Unity 6 场景测试）  
**日期**：2026-11-24  
**范围**：保留原 ActionData 归一化 Timeline、MotionProfile 三轴累计位移、Flash 离散事件、已有 KCC Sweep/Slide/Substep。此次仅锁定职责原则，不冻结具体字段。

## 0. 证据边界

- 当前上传的 `XZY三轴MotionProfile位移曲线.txt` 是位移曲线拟合、关键点和连续性的讨论材料，**没有** Flash 节点实际源码；下述 Flash 行为依据用户本轮描述。
- 上一轮 `KineVance_ADR045-049_第八轮_时间_API_MotionProfile_KCC.md` 已将 Root Motion 设置为可选运动来源，将最终物理位移权威交给 KCC，Action Clock 提供归一化动作时间。
- Unity 6 PhysX API：`Physics.CapsuleCast` 初始重叠不检测；`Physics.ComputePenetration` 为两个给定姿态求最小平移，使用 CapsuleCollider 时可与非凸 MeshCollider 配合，但存在背面三角形限制；`PhysicsScene.OverlapCapsule` 可使用填充缓冲区版本。`NavMesh.SamplePosition` 不检查物理遮挡，也可能跳楼层。
- Riot 工程师 2019 Reddit AMA 明确说明不同技能有不同落点规则：有的不能越墙，有的寻找直线附近可通行区域，有的必须完全跨过墙才行。这是**公开设计原则**，不是证实 Flash/石头人 R 的专有源码实现。

官方/公开参考：
- https://docs.unity3d.com/ja/6000.0/ScriptReference/Physics.CapsuleCast.html
- https://docs.unity3d.com/ja/6000.0/ScriptReference/Physics.ComputePenetration.html
- https://docs.unity3d.com/ja/6000.0/ScriptReference/PhysicsScene.OverlapCapsule.html
- https://docs.unity3d.com/kr/current/ScriptReference/AI.NavMesh.SamplePosition.html
- https://www.reddit.com/r/leagueoflegends/comments/dib488
- https://www.leagueoflegends.com/en-ph/news/dev/dev-wasds-ranked-release/

## 1. 核心 ADR 提案

1. **KineVance**：姿态、Clip、Animation Timing、Markers 和动画过渡。**不**依赖具体 ActionData、MotionProfile、KCC、地形数据结构。
2. **ActionData / ActionRuntime**：规定归一化 Timeline、Flash 节点时间、技能类型、取消规则、目标参数、Flash 是否跨墙及最大修正距离。
3. **MotionProfile / MotionRuntime**：独立于插件，拥有连续 `D_x(u),D_y(u),D_z(u)` 曲线；Flash 是外部时间轴在特定 `u_f` 触发的离散 `RelocationRequest`，不是在连续曲线中突然增加非常大的速度。
4. **Motion Coordinator**：按时间顺序将 ContinuousMotion 和 Flash/Teleport 拆成有序命令，允许产生 `MoveResult` 和 `RelocationResult`。
5. **KCC**：利用 UnityEngine.Physics/PhysX 的碰撞查询，实现 Sweep/Slide/Ground/Step、合法性判定、碰撞恢复、候选落点搜索及位置提交，最终 Actor 坐标为权威。
6. **TerrainSurface Provider（可选）**：可来自 MeshCollider/静态简化碰撞网/导航表面/手工跨墙许可区，但不强制依赖 NavMesh。
7. 不要把物理“穿透恢复”当成常规传送算法；优先**预先求合法终点 + 原子提交**，视觉表现可以有短暂偏移/特效。

## 2. PhysX 与 KCC 分工

PhysX 提供 `CapsuleCast`, `OverlapCapsule`, `ComputePenetration`, `Raycast`, `PhysicsScene` 等查询；它不会为一个通过 Transform/自写 motor 管理的 Kinematic Character 决定如何滑墙、上台阶、贴地、支持何种技能跨墙和最终落点。

KCC 必须明确：
- 移动：扫掠体查询、先处理初始重叠、接触法线、多平面滑动、最大坡度、Step Up/Down、Substep、运动平台和动态障碍。
- Grounding：地面存在、可行走法线、足下间隙、边沿、与地面的高度关系、接地速度和接地状态变化。
- Relocation：终点可占用性、落地地形、头顶空间、修正允许距离、起点到终点的跨越规则、提交位置与历史缓存刷新。
- Recovery：已知最后合法站立点、禁止无限迭代的穿透恢复、非法结果不提交、错误日志及可视化。

**当采用 Unity 内建 CharacterController.Move 时，它已提供部分滑动和碰撞功能；若使用用户自研 Sweep/Slide KCC，就由自研层主动组织 PhysX 查询，二者不能当成等价 API。**

## 3. 连续位移 + Flash 的有序求值

一次动作由累计位移 `D(u)` 和 Timeline 闪现事件 `E(u_f)` 组成。在一次更新跨越闪现时间 `u_0 < u_f <= u_1` 时必须拆段：

1. `Move( D(u_f)-D(u_0) )`：按连续移动碰撞策略计算实际位置 `P_1`。
2. `Relocate(P_1, flashRequest)`：生成期望位置 `P_target = P_1 + ΔFlash`，根据技能 Terrain Policy 计算合法位置 `P_2`，原子提交。
3. `Move( D(u_1)-D(u_f) )`：从 `P_2` 开始执行本帧剩余连续位移，得到 `P_3`。

示例：动作累计位移 2m，`D(0.5)=1m`；`u=0.5` 闪现 0.5m，随后连续移动余下 1m；无遮挡时最终位移 2.5m。实际遇墙时 P2/P3 由 KCC 裁决。**千万不要下一帧直接把 `P = ActionStartPosition + D(u)` 赋值，否则会抹去 Flash 调整并瞬间回弹。**

同一帧多个 Timeline 事件：按 `(normalizedTime, stableSequenceId)` 稳定排序；取消、死亡、地图迁移等命令具有明确先后政策；闪现事件必须按 `(ActionExecutionId, EventId)` 去重。显式 SeekPose/编辑器拖动不得提交 KCC 位移或触发 Flash。

### 时间轴与朝向

- Flash 触发时间是 ActionNormalizedTime，而不是 ClipSamplePhase，避免动画 Trim/Speed/TimeWarp 改变逻辑位置。
- 连续曲线和 Flash 可以分别指定动作开始朝向、当前朝向或锁定目标方向；朝向来源必须由调用方明确声明。
- 动作被取消：后续未经过的 Flash 节点不执行；已经完成的 Flash 不自动回滚；旧视觉动画仍可淡出。

## 4. TeleportLandingResolver 原则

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

### 简化平面墙公式

墙从 `x=a` 到 `x=b`，角色水平胶囊半径 `r`，安全距离 `ε`：

`x_left=a-r-ε`, `x_right=b+r+ε`。若目标 `x_target` 在墙内，比较 `|x_target-x_left|` 与 `|x_target-x_right|`。这里只说明**平面墙的单轴情况**；3D 场景要考虑角、凹面、多障碍和地形层次，不能仅用 `ClosestPoint` 直接得出全局最近合法 capsule center。

### 关键物理陷阱

- `CapsuleCast` 不会报告初始重叠。
- `OverlapCapsule` 用来发现可能重叠的邻居；对容差内接触需 `ComputePenetration` 验证，不要简单把接触视为深度穿透。
- `ComputePenetration` 给局部最小位移，不保证逃出复杂封闭地形后最理想的游戏落点；对非凸网格忽略背向三角形。
- 仅一个向下 Raycast/一次 NavMesh.SamplePosition，不能可靠处理多层、洞穴、薄片、桥梁及天花板。
- 大范围全图寻找最近合法落点会引起“技能距离 0.5m 却被挤出墙外 5m”，必须约束修正范围与策略。
- 角色高度、CapsuleCollider.center、rotation、scale、接地偏移要进入同一候选检查模型。
- `Physics.SyncTransforms()` 只用于必要的变换同步场景；更推荐用 `ComputePenetration` 的候选姿态参数实现无场景副作用检查，避免反复移动真实 Transform 探测。

## 5. 地形 Mesh 的职责

建议建立三层可选数据：

1. **物理碰撞几何**：静态 TerrainCollider / MeshCollider（必要时简化 proxy），动态墙或实体 Collider，决定角色胶囊可占用性。
2. **可落地点表面**：地面检测、可站立法线、边沿、跨层、动态平台。NavMesh 可提供 walkable 面候选，但仍需物理碰撞与高度层校验。
3. **Gameplay 地形语义**：是否禁止穿墙、可 Flash 跨墙区域、传送出口、特殊边界/禁区，与物理几何可以同源烘焙，但不等于所有 MeshCollider 都应自动认为可跨越。

MVP 不必自研完整导航烘焙器。先用 BoxCollider 墙 + 坡面 + 双层地面 + 真实 MeshCollider 场景证明算法，再决定需不需要加速结构（2D 投影、多边形边界、SDF、NavMesh 等）。

## 6. 与 LoL 技能位移的关系

Riot 工程师在 2019 年 10 月 15 日 AMA 说明不同技能使用不同地形交互：完全阻挡、沿直线找到最近合法区域、必须完全到达墙后等；这是**可靠的公开设计层面依据**。不要声称获得了 League 闪现或石头人 R 的内部碰撞源码；LoL 的逻辑地图也以二维为主，3D ARPG 必须处理高度和体积。

要表现“高速技能撞到墙内后迅速挤出，并保持冲刺姿态”，优先设计：
- 事先确定合法终点和期望跨越方式；撞墙时可补偿少量位移/高速终点修正。
- Actor/KCC 在任何正式提交后的时刻都位于合法区域；冲刺动画保持当前 ActionClock 相位，不因位置修正重新播放。
- 使用短时**视觉层** RenderOffset / 残影 / 爆发特效减轻突兀位置变化；视觉层调整不能使 hitbox 与可见模型长期严重背离。
- 若真要允许几帧临时墙内状态，必须定义特殊 GhostCollision 许可窗口和确定的退出点；不推荐默认这样做。

## 7. 对外 API 草案（只固定边界，不冻结字段）

```text
ActionData Timeline (normalized)
     ├── ContinuousMotionProfile reference ────┐
     └── FlashEvent (time, displacement intent) │
                │                               │
                ▼                               ▼
        Motion Event Scheduler → Ordered Motion Commands
                                            │
                                            ▼
                         ICharacterMotionExecutor (Integration)
                             ├── SolveContinuous(...)
                             └── ResolveRelocation(...)
                                            │
                                            ▼
                               PhysX / Collider / Ground
                                            │
                                            ▼
                                    KCC Pose Authority
                                            │
                                            ▼
                           KineVance Animation Presentation
```

KineVance 不需要引用 MotionProfileSO、Timeline 具体标签或 Collider；它通过外部时间和姿态修正上下文工作。如果需要移动与动画协作，对外只暴露与业务无关的 `MotionFeedback`（实际速度、朝向变化、是否重定位、地面姿态等），由集成层传入。

不要在本阶段冻结 `enum`、字段名称和类之间一对一关系，保留未来开发时根据真实场景调整的空间。

## 8. 需要 Unity 实验验证的测试

| Case | 输入 | 预期 |
|---|---|---|
| FL-01 | 2m 累计 MP + 0.5m Flash at u=.5 | 无障碍时最终 2.5m；无位置回弹 |
| FL-02 | 一帧从 u=.45 跳到 .65 | 分成 Flash 前连续位移、Flash、Flash 后剩余位移 |
| FL-03 | Flash 终点在薄墙前 40% 厚度 | NearestValidSide 使用墙前候选，考虑胶囊半径 |
| FL-04 | 终点超过墙体中线 | Policy 允许时墙后可成为最优候选 |
| FL-05 | 墙厚超过允许修正距离 | 不异常延长 Flash 范围；拒绝或落在墙前 |
| FL-06 | 终点为两层建筑夹层 | 不得仅靠 NavMesh 返回另一层 |
| FL-07 | 终点在悬崖外 | GroundedOnly 拒绝；AirBlink 可按规则允许 |
| FL-08 | 墙角交叠两块 BoxCollider | 搜索合法胶囊位置，不靠单次 ComputePenetration |
| FL-09 | 动态墙、移动平台、旋转 Collider | 按查询时的有效几何和平台状态处理 |
| FL-10 | 闪现动作在 u<.5 取消 | 不触发未来 Flash；旧动画可淡出 |
| FL-11 | Editor Seek 从 u=.1 到 .9 | 只预览姿态，不真实位移或执行 Flash |
| FL-12 | 同帧多个 Flash / 标签事件 | 稳定排序且使用 ActionExecutionId/EventId 去重 |
| FL-13 | 短时 VisualOffset | Actor、碰撞体保持合法；模型在短窗口内归零偏移 |
| FL-14 | 初始有轻微重叠或地下异常 | 有界恢复、回退最近合法点，不无限坠落/死循环 |

**后续建议**：先定好运动语义与落点策略，再做 `TeleportLandingResolver` 的最小原型；第九轮编辑器研究可给 Flash 节点提供墙前/墙后候选、碰撞胶囊和最终落点可视化。下一次主线仍为第九轮 Preview / Inspector / Graph Editor；本专题不抢先完成第九轮。
