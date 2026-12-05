# ARPG Contact System — 04 动态碰撞与高速攻击判定

状态：设计草案，未在 Unity 6.7 编译、运行或基准测试。继承第 01–03.6 章的 AD/ADTL、KV、Motion/KCC、Attack Volume 专项页、唯一 Action NT、NT Event 与完整三维线框规范。本章不定义伤害、格挡、弹反、硬直、命中次数或 AI 派生结果。

## 1. 权威与职责

- 每个 ActionInstance 的 ActionClock/TimeMapper 唯一推进 Action NT；编辑器由 PreviewClock 提供同一套时间语义。专项页不另建动作时钟。
- WindowBound 体积由半开 NT 区间 [start,end) 管理；无窗口关闭。独立 Projectile/AoE 由 Spawn Marker 创建，再由自己的时钟与有效窗口管理。
- AttackVolumeDefinition 分离 Geometry、Placement、Motion、GeometryEvolution、Lifetime；查询策略是独立的 QueryProfile。窗口引用定义，运行时窗口实例拥有独立历史，不写回 SO。
- KV 提供姿态，Motion/KCC 提供实际已实现的根姿态及连续/非连续位移；不能拿未经碰撞约束的理想 Motion 曲线当真实轨迹。
- CombatRig 提供 HurtboxRegion 和代理映射。Contact Runtime 只产出接触候选；后续 Combat Resolution 决定合法攻击结果。Body Collider 与 Hurtbox 不混用。
- NT Event 负责离散跨系统操作，不能代替窗口或直接伪造命中结果；暂不做 Animation Event 导入。

## 2. 查询技术与选择

| 查询 | 适用 | 局限 |
|---|---|---|
| OverlapSphere/Capsule/Box | 当前姿态、初始重叠、静态区域 | 离散采样有穿透风险 |
| Sphere/Capsule/Box Cast | 固定尺寸/姿态的线性扫掠 | 不能完整描述旋转、变形、移动目标 |
| Substep + Overlap | 旋转、径向几何、变化尺寸 | 有限采样仍可能漏判 |
| Multi-point Sphere Sweep | 剑刃、手臂、尾部 | 点间距、弦线近似、目标时间对齐 |
| Analytic Relative Sweep | 两个线性运动球体等可解问题 | 不适用于所有形状、曲线、变形 |
| Rigidbody CCD | 真实物理投射物 | 不替代数据驱动近战；线性 CCD 有角运动局限 |

首版采用 PhysicsScene 查询后端 + Hurtbox Collider 代理；径向几何使用保守 Broad Phase + 几何 Narrow Phase。使用显式 LayerMask、QueryTriggerInteraction.Collide（当代理是 trigger）；禁止依赖全局配置。Cast 起点额外 Overlap，零位移退化为 Overlap。缓冲区满时扩容重试或记录明确失败，不静默丢弃。注意 CastAll 初始重叠可能返回零距离、非真实接触点；Overlap 不自带接触点/法线。ClosestPoint/ComputePenetration 是辅助数据，不等于精确历史 TOI。

## 3. 时间区间与窗口边界

正向连续推进时，计算实际可查询区间 [max(prev,start), min(curr,end)]，但严格排除窗口 end；仅在 start 处允许首次重叠，若 curr==start 也须处理，若已经到 end 且未经过有效区间则关闭。查询覆盖的是经过的有效时间，不是仅检查 curr。窗口内固定体积需要在 start 姿态捕获锚点。窗口端点的纯几何求值可用于构造扫掠，但只在 end 时刻发生的接触必须排除；不能确认时记录边界近似。动作自然结束先处理有效区间，随后清理；中断只处理已提交的时间段。NT=0 启动特殊处理。窗口 start/end、NT Event、瞬移、动作切换及独立生成均作为分段边界。事件同一时刻的执行阶段与优先级由协调层明确定义；中断后不能继续执行旧动作的未来事件。

时间轴采样与目标历史需要共同的世界 simulation time，不可将不同角色的 NT 直接对齐。Action NT 冻结时默认不推进攻击采样（包含命中停顿中的连续接触策略，后续按游戏规则明确）；独立飞行物是否受 Hitstop 由时间域配置决定。反向 Seek、回放重建不执行真实战斗结算。

例：NT 从 .28 到 .46，窗口 [.32,.38)，须检测 .32 到 .38 的有效路径，而非整个 .28 到 .46。若 .30 瞬移，不扫过瞬移前后之间的空间，目标的非连续运动同样处理。主动在起点或终点是否有攻击，依据各自窗口规则。

## 4. 旋转与自适应子步

- CapsuleCast/BoxCast 使用固定姿态沿直线运动；旋转不能只看中心位移。
- 多点 Sphere Sweep：沿胶囊中心线/武器轴布点，记录每个点的时间一致世界位置，按相邻子步执行起点 Overlap + SphereCast。若点半径为胶囊半径，有限球链不完全覆盖原胶囊，需补充完整胶囊 Overlap 或明确近似误差；不把弦路径当真实圆弧。
- 建议三档姿态采样 Endpoint、Interpolated、Resampled。优先验证 KV 的纯姿态采样能力，重采样不能推进正式 Action NT、KCC 或发出 NT Event；根运动使用实际世界路径的历史，而不是理想动画。
- 估算采样距离 D=|ΔP|+R|Δθ|+ΔG（角度弧度），N=max(1,ceil(D/s))。R 是旋转参考点到最远边界的距离；ΔG 是几何变化估计。首尾差无法约束任意非单调中间路径；高精度使用真实中间姿态或预计算路径界限。也可结合最大角步长及最大时间步长。设置预算，记录超限/降级，禁止默默扩大伤害体积。
- 若旋转半径 R、角步长 θ，弧与弦最大偏差 e=R(1-cos(θ/2))，可作为刚性圆弧的误差估计。骨骼非刚性路径不适用此保证。

## 5. 形状查询策略

| 体积 | 默认策略 |
|---|---|
| 静态/慢速 Sphere/Capsule/Box | Overlap，必要时目标历史 |
| 直线移动 Sphere | 起点 Overlap + SphereCast + 终点检查 |
| 旋转 Capsule/Box | 自适应姿态子步；胶囊可附加多点 Sweep，盒体优先子步 Overlap |
| Circle/Ring/Sector/AnnularSector | 保守包围盒/球找候选 + 径向几何 Narrow Phase |
| Traveling Sector | 分段采样 Placement/Motion，径向 Narrow Phase |
| Expanding Circle/Ring/Annular Sector | 同时采样 GeometryEvolution 与目标运动；单调特例可解析 |
| Persistent Rectangle/Circle | 持续窗口内空间检测；伤害间隔另章 |
| Projectile | 自身时钟，分段 Cast；真实 Rigidbody 物理另设策略 |
| Special MultiTargetSequence | 特殊机制获取目标集合，产生操作请求，不能伪装成通用 Shape |

径向体积局部 +Z 为前方，Y 为高度，底面圆心为 Pivot；r∈[inner,outer]，角度在扇区内，y∈[0,h]。Circle/ Ring 是全角 360°。Broad Phase 用保守 AABB 或包围球取候选（整段扫掠的包围体也必须覆盖中间路径）。Narrow Phase 初期针对球形目标：求球心到有限二维环扇区域的最短距离 dXZ，再结合 y 到 [0,h] 的距离 dy，判断 dXZ²+dy²≤rTarget²。二维最短距离：若点在区域内为 0，否则检查内/外圆弧（角度投影夹到允许区间）和两条径向线段；全圆省略径向边，内半径为零时包含原点。此算法适用于刚性正交坐标、常量尺寸的瞬时球与径向柱体。不能仅用目标中心是否在扇形内代替体积相交。Capsule/Box 目标后续可用解析最短距离或保守凸分片/代理近似，必须显式记录误差和几何支持矩阵；不能把宽相候选当精确命中。

## 6. 扩散圆环连续性

Outer(u)=curve(u)，Inner=max(0,Outer-thickness) 或独立 Inner 曲线，二选一。对于中心固定、水平目标球（垂直完全满足或使用有效截面半径）、恒定厚度、单调外扩且目标静止的简单情况，存在径向接触 iff [Inner(t0),Outer(t1)] 与目标的径向区间 [max(0,d-r),d+r] 相交，并且接触时间落在有效窗口内。更通用情形必须求时间相关交集或子步；不能只对比最终半径。非单调曲线、移动中心、目标运动、角度变化都超出上述简化公式。

## 7. 移动目标

固定世界时间内 A、B 两个球线性运动：q=A0-B0，v=(A1-A0)-(B1-B0)，s=clamp(-dot(q,v)/dot(v,v),0,1)，|q+s*v|²≤(rA+rB)² 即存在接触；v≈0 单独检查初始重叠。最接近时刻不是 TOI，若需要首次接触时刻需解二次方程并取有效最小根。该算法仅适用于恒定半径、线性路径。非连续运动拆分。

分级：L1 攻击路径 vs 当前目标快照（便宜、近似）；L2 同一世界子步的双方历史姿态 + 保守候选查询（推荐重点战斗验证）；L3 对支持形状做相对运动连续检测。单独将攻击体积重采样而目标停在帧末不等于连续检测。目标历史的宽相必须覆盖其扫掠路径，否则已离开当前查询区域的目标仍会漏掉；可用历史代理空间索引或保守移动包围盒。无须首版自研通用 3D CCD。

## 8. 推荐执行顺序

建议先用 60Hz Combat Simulation Tick 作实验基线，不是既定硬性帧率。渲染与逻辑时间分离。所有角色以共同的世界时间参与同批次更新，先确定连续时间分段和时序边界，再对每段：
1. ActionClock/TimeMapper 规划本段 NT 范围（不提前提交未来事件）。
2. Motion/KCC 推进实际根姿态，KV 求值逻辑姿态，记录双方历史。
3. 更新 Hurtbox 代理并集中物理同步；若用历史数学查询则使用同一时间快照而非当前 Collider 姿态。
4. 求值 AttackVolume 活跃区间、锚点、几何演化和查询计划。
5. 执行 Broad/Narrow Phase、Overlap/Sweep，收集 ContactCandidate。
6. 将同一时间段候选交给结算/调度层；确定中断后再推进余下时间。边界处的 NT Event/激活/采样按明确顺序处理，先应用必要的空间变化，再捕获激活锚点与起始姿态。

批次收集避免不同角色 Update 顺序直接造成先后偏差。同步调用只在代理变动且即时查询依赖新姿态时集中执行，不每个 Shape 调一次。手动 PlayableGraph.Evaluate 是可用能力，不代表可以无代价或无副作用重采样；需要实测。

## 9. 数据/API 草案（非最终 C# 接口）

```csharp
public enum ContactQueryMode {
    Auto, DiscreteOverlap, LinearSweep,
    PoseSubsteps, MultiPointSweep, Custom
}
public enum TargetHistoryMode { CurrentSnapshot, SynchronizedHistory }
[System.Serializable]
public struct ContactQueryProfile {
    public ContactQueryMode mode;
    public TargetHistoryMode targetHistory;
    public float maxSpatialStep;
    public float maxAngularStepDeg;
    public int maxSubsteps;
    public int maxAxisSamples;
}
```

建议结构：ResolvedVolumeSample（世界时间、NT、形状、姿态、实例 ID、连续性）；ActiveVolumeInterval；ContactQueryPlan；HurtboxSnapshot；ContactCandidate（ActionInstanceId/ProjectileInstanceId, WindowInstanceId, ShapeId, TargetId, HurtboxRegionId, 时间区间, 可选 TOI/point/normal, QueryMethod, AccuracyKind）。无精确接触点时字段为空或标明估算，不使用 Vector3.zero 伪装。查询策略不能默默退化为不支持的形状组合；Validator 报错或明确近似。采样层、候选查询和结算职责分离。ContactGroup 与 HitRegistry 在第 05 章正式设计。

## 10. 编辑器与 Debug

Attack Volume Inspector 增加 Query Profile：Auto、Overlap、Linear Sweep、Pose Substeps、Multi-point Sweep、Custom；高级项 maxSpatialStep/角步长/预算/历史策略。显示实际启用算法与支持矩阵。保持唯一 Action NT 和既定世界 XYZ 平移、局部 Y 球体极轴、无额外视觉旋转、完整三角线框。默认黄色实际体积、青色选中、灰色历史/关闭、紫色 Hurtbox；实际查询形状可用虚线或不同色，不能将包围盒或轨迹美术填充误作真实命中范围。Debug 显示采样时刻、每次真实查询、候选、结果精度、预算降级、缓冲区饱和、目标快照年龄、非连续标记。Trace 记录窗口跨越、起点重叠、Cast 与候选过滤原因。普通 Scrub 只展示空间状态；Query Preview 在隔离场景或记录快照上模拟，不改正式游戏数据。

## 11. 性能与测试

缓存定义、绑定、数组、几何拓扑；使用非分配缓冲查询（PhysicsScene 的调用者缓冲重载），检查饱和；避免每个攻击体积单独 SyncTransforms；只在活跃窗口计算；集中 Profile 查询次数、子步、候选、GC、CPU P50/P95/P99。先用 1v1、10v10、复杂 Boss 做测试，之后再考虑批处理、Jobs/Burst、自定义空间索引。不要声称 Unity PhysX 完全跨平台确定性。

验收：初始重叠、零位移、短窗口整段跨过、窗口结束点排除、旋转中心不动但末端命中、两端姿态相同中间挥动、目标反向穿过、目标和攻击同速、瞬移断开、扩散圆环跨越目标、内孔/扇形角度/高度边界、目标半径触边、无效层与自身过滤、多个目标查询缓冲饱和、Hitstop/变速、同 NT 事件顺序、投射物超过动作生命周期、正向播放与 Seek 重建、不同渲染帧率下固定逻辑步结果一致、不同逻辑步长精度收敛（不是强制完全一致）。基准参考可使用高密度采样，但也不是一般几何精确真值；球体解析例可作独立真值。

## 12. 公开技术参考

- Unity 6.7 Physics API: https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/physics
- Unity 6.7 CCD selection: https://docs.unity.com/en-us/engine/6000.7/manual/physics-section/physics-overview/collision-section/collision-detection/choose-collision-detection-mode
- Unity Sweep-based CCD (6.3): https://docs.unity.com/en-us/engine/6000.3/manual/physics-section/physics-overview/collision-section/collision-detection/continuous/sweep-based-ccd
- Unity transform synchronization (6.6): https://docs.unity.com/en-us/engine/6000.6/manual/physics-section/physics-overview/physics-optimization/cpu/transform-sync
- Unity 6.7 DirectorUpdateMode: https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/playables/directorupdatemode
- SphereCast caveats: https://docs.unity3d.com/ja/current/ScriptReference/Physics.SphereCast.html
- MeleeTrace (UE, README approach, not runtime validation): https://github.com/rlewicki/MeleeTrace
- Unity Boss Room MeleeAction (public sample): https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop/blob/main/Assets/Scripts/Gameplay/Action/ConcreteActions/MeleeAction.cs
- Unity CharacterControllerSamples projectile documentation: https://github.com/unity-technologies/charactercontrollersamples/blob/master/_Documentation/Samples/OnlineFPSSample/weapons.md

## 13. 本轮新增决议（建议，待验证）

CQ-01 几何定义和查询策略分离。CQ-02 NT 有效区间裁剪，短窗口不得仅以帧末判断。CQ-03 初始重叠必须有明确定义。CQ-04 旋转/变形自适应子步，多点 Sweep 为可选近似。CQ-05 目标历史使用世界时间对齐。CQ-06 瞬移/Seek 重置连续路径。CQ-07 径向几何使用宽相+窄相，禁止中心点默认为整个 Hurtbox。CQ-08 独立投射物自身生命周期，统一候选接口。CQ-09 真实查询可视化，明确精度及降级。CQ-10 先验证小规模闭环，再进入命中记录与结算。

本轮未生成概念图片（图像生成失败）；正文中的几何示意不等于 Unity 实际运行截图。采样频率、预算、精度档位、目标历史后端、径向形状支持矩阵均是本轮提出的技术路线，不是已经验证的最终决定。
