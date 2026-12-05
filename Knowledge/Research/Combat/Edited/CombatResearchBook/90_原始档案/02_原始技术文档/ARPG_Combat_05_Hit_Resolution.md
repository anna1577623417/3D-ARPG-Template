# ARPG Combat Resolution — 05 完整命中处理流程

状态：设计草案 v0.1；未在 Unity 6.7 编译、运行或性能验证。继承 Contact 01–04、03.5 Timeline Workspaces、03.6 NT Event、60 FPS 编辑参考规范。本章定义命中接纳、额度、结果和上下文，不最终规定伤害公式、防御优先级、弹反或硬直算法。概念图生成失败，本文以 Mermaid、表格和调试布局替代真实截图。

## 1. 目标与边界

攻击体积数量、几何接触次数、攻击段数、实际命中次数、生命值损失是不同概念。Contact Runtime 只报告窄相接触候选；宽相候选不得作为伤害请求。攻击体积不直接调用 TakeDamage。统一 Resolver 接管防御、伤害、状态与反应的提交。玩家和 AI 使用同一执行链路。独立 Projectile、Area、Status 实例可拥有各自生命周期，但不为普通 Action 内模块创造第二个动作时钟。

```mermaid
flowchart TD
 A[Action NT / Volume Windows / Spawn] --> B[Contact Query Runtime]
 B --> C[ContactCandidate]
 C --> D[Target Filter]
 D --> E[Aggregation / ContactGroup Policy]
 E --> F[HitRegistry TryReserve]
 F --> G[HitRequest]
 G --> H[Combat Resolver / Commit]
 H --> I[HitResult]
 I --> J[Registry Finalize]
 J --> K[Gameplay Events / Action Outcome]
 K --> L[AI Combat Context / Scheduler]
 K --> M[VFX SFX Camera UI]
```

## 2. 继承的时间及空间契约

- ActionInstance 唯一 Action NT；PreviewClock 为编辑态权威。60 FPS 编辑参考（Frame、ms、NT 同时显示），60 Hz Combat Tick 为实验基线；不要求真实渲染恒定 60 FPS。Frame 不是运行时结算次数。
- 普通体积窗口 [start,end)，窗口外无效；必须处理短窗口跨越、初始重叠与瞬移分段。Query Substep 提供精度，不增加命中额度。相同世界 simulation time 对齐双方姿态，不用不同角色 NT 直接对齐。
- 完整三维三角线框、球体局部 Y 极轴、无额外视觉旋转、固定世界 XYZ Move 均继续有效。查询 Debug 显示实际采样，不把包围体当伤害范围。
- NT Event 是跨系统离散操作请求，不得伪造实际 HitConfirmed。Animation Event Importer 暂缓。Common 可编辑自己的共通轨道，专项摘要只读；Attack Volume 是详细配置权威。
- Hitstop 默认冻结 Action NT 与其派生窗口运动、ActionTime 周期。CombatWorld 时钟、Projectile/Area/Status 时钟是否冻结由各自时间域策略决定；逻辑 Tick 不等于每个时钟都推进。

## 3. 核心数据与身份

ContactCandidate：来源 ActionInstanceId、VolumeInstanceId、WindowActivationId、目标 CombatantId、HurtboxId、世界采样时间/有效接触区间、源 NT（若有）、QueryMethod、Accuracy、可选接触点/法线/TOI。ID 必须带生命周期代次，不能用 GameObject 名称或池对象引用作为长期身份。记录 Exact / Approximate；BroadPhaseOnly 不得提交。若 TOI 未知，使用 SampleTime 并标明近似，不假装精确。

ContactGroupDefinition：稳定 GroupId、DamageProfile 引用、TargetFilterProfile、HitPolicy、ScopePolicy、ConsumePolicy、RegionSelectionPolicy、TargetSelectionPolicy。它是逻辑结算规则，不是 Geometry 或查询算法。Window/Spawn 引用 Group；共享几何不等于共享次数。一个 group 默认使用一致的 damage/profile；若某体积有不同伤害，明确选择 group 内代表配置或使用独立 group，不叠加所有接触伤害。

HitRequest：唯一 AttemptId、来源作用域、GroupId、目标、选出的代表 Contact、全部关联部位（需要时）、DamageProfile / source stat capture policy、时间与攻击方向、DeliveryKind（SpatialContact / TargetedMechanic / StatusTick 等）。特殊锁定攻击不伪造 ContactCandidate。

HitResult：不可变已提交结果，ResultId、AttemptId、来源/目标、Outcome、实际 HP/Shield/Poise Delta、是否造成反应/死亡、是否消费命中额度、可选位置和接触精度、时间、攻击段与标签。结果不能用伤害数值替代；过滤拒绝/重复抑制属于 Query/Admission Trace，而非面向 AI 的 HitResult。结果 ID 在每个实例生命周期唯一。

## 4. ContactGroup 与 HitRegistry 作用域

默认 Registry Key = (HitScopeId, GroupId, TargetKey)。TargetKey 默认 CombatantId；独立可破坏部位可显式用独立 damage receiver / (CombatantId, PartId)，不可默认按每个 Hurtbox 计数。GroupId 只在所属定义内唯一，ScopeId 带运行时身份。窗口与定义 ID 分离。

| ScopePolicy | ScopeId | 用途 |
|---|---|---|
| PerAction | ActionInstanceId | 多窗口仍共享次数；默认普通近战 |
| PerActivation | 明确的 GroupActivationId | 每次重新激活可命中；多个同步窗口须共享 activation token 而不是各自 window ID |
| PerSpawnedInstance | Projectile/AreaInstanceId | 独立投射物、地面范围 |
| SharedEmission | EmissionBatchId | 一次散射、多枚弹体共享额度，可跨多个实例 |

GroupActivation 不依赖窗口列表顺序；若组内所有窗口关闭后重新打开是否产生新激活，需明确策略，建议首版显式段 token；多个重叠窗口共享 token。不要通过清空全局 HashSet 重置其他组。跨实例共享时，额度所有者需在最后一个引用实例结束后释放，不能在施法结束时删除仍飞行的投射物额度。不同施法者、不同施法实例自然独立。若多 group 需要共享总额度，可另设 BudgetChannel，首版用同 group 表达相同攻击规则。

HitRegistry Entry：ConsumedCount、LastConsumedTime、NextEligibleTime、ReservedAttemptId（或 reservation 集）、LastConsumedPulseId；可选记录 LastAttemptTime、ContactEpisodeId、PerTargetMax、GroupMax。注册表是运行状态，不写回 SO。仅持有稳定 ID，清理于作用域结束。单线程 first version；如未来并行查询，统一在提交阶段串行仲裁。

## 5. 两层去重及代表接触选择

第一层：同一次命中机会内聚合原始候选（scope, group, target, opportunity）；来自多个攻击体积、Hurtbox、Sweep、Overlap、Substep 的接触只生成一个候选请求。保留 provenance 用于 Debug。按世界时间/可信 TOI 排序，同一时间桶内按可配置 RegionPriority、代表来源、稳定 ID 决定；不能用 Physics 返回顺序。先按时间机会处理，不可把整个 Tick 的未来接触一并吞掉（例如一次 Tick 内跨越两个合法 pulse）。如果多部位伤害接收器独立，显式选择分区策略。

第二层：HitRegistry 跨 Tick/窗口持有已消费额度。一次攻击持续 6f，6 个 Tick、多个子步不自动变成 6 次伤害。重新进入同一个动作窗口也不会自动重置 PerAction scope。去重不等于目标数量限制；MaxTargets 与 MaxHitsPerTarget 分开，按真实有效接纳规则消费。

代表规则默认 EarliestContact；若 TOI 不可信则使用采样时刻并记 Approximate。同一时刻或容差桶内，使用明确 RegionPriority 决定（例如头与胸同时接触可优先弱点，但不能用稍后头部接触覆盖早先已提交的胸部命中）。防御不能被 RegionPriority 绕过：防御阶段依据攻击方向、目标防御姿态和规则判断。最终防御细节见 CH06。是否遮挡/先击中盾另设 defense/interception 语义。

## 6. HitPolicy 与持续伤害

| Policy | 资格 | 例子 |
|---|---|---|
| OncePerTarget | scope/group/target 消费次数 < 1 | 普通刀剑 |
| LimitedCount | 次数 < N，配合最短间隔或明确机会 | 多段攻击上限 |
| CooldownPerTarget | now >= nextEligibleTime，接纳后更新，且可有上限 | 旋转刀刃 |
| ScheduledPulse | 每个 pulseId 对目标最多一次，检查该时刻是否接触 | 持续地面火焰 |
| OnEnter | 新 contact episode，需可靠 Enter/Exit | 穿越触发区域 |
| Custom | 注册专用接纳规则 | 特殊连锁攻击 |

LimitedCount 单独使用不应默认为每个子步都可消费；首版要求同时指定明确机会或间隔。OnEnter 需要聚合后的 group occupancy，不能用单个 collider Exit 当作离开；完整扫描或连续几何区间才能可靠判定，查询缓冲溢出/漏采样不等于 Exit。首版推迟 OnEnter 到几何历史稳定。

固定脉冲 vs 个人冷却：Area 在 t=0 生成，period=.25s，持续 1s，立即 pulse 则 t=0,.25,.5,.75，end=1 不含；如果 first pulse 延迟 .25，则 t=.25,.5,.75。两名目标分别于 .10,.40 入场，共享全局 pulse 时在 .25/.50 等时刻检查各自占用；个人 cooldown 可在首次接触 .10/.40 立即命中，再按各自时间 .35/.65 等允许下一次接触。Cooldown 是资格限制，不承诺每隔 .25 必命中。目标离开范围，是否保留个人冷却默认保留，防止出入刷伤害；是否重置显式配置。区域再入、刚好起止边界、目标运动必须测试。

PulseSchedule 使用 origin + n*period（优先整数时间单位/逻辑 tick，或双精度且避免累计漂移），跨 Tick 枚举实际经过的 pulse，不用当前占用替代历史占用；只有在 pulse 时刻仍在有效区间且真实接触才提交。预算不足记录失败/降级，禁止默默丢 pulse 或将所有历史 pulse 堆在当前目标位置上。目标不在范围时不消费该目标 pulse。Pulse 可以使用 ActionLocalTime/NT、WorldCombatTime、AreaInstanceTime，明确时域、首脉冲、周期、上限及 Hitstop 策略。变速动作下 ActionLocalTime 周期随 Action 推进；不希望随动作变速的持续区域使用独立时域。

**Area damage ≠ attached DoT**：地面火焰每次 pulse 重新检查空间；命中后施加燃烧/中毒属于 StatusSystem，离开地面可继续，拥有独立 StatusInstanceId、持续时间、period、stack/refresh/replace/independent 策略。StatusTick 统一提交 HitRequest 或 EffectRequest，但默认不重复触发普通挥砍受击、Hitstop、吸血等，按标签与策略定义。不要依靠残留攻击盒模拟中毒。

## 7. ConsumePolicy：接触、防御结果与额度

建议首版默认：Landed（即使 HP 因护盾为 0）/Blocked/Parried 消费本段对该目标的次数；Immune/Evaded 不消费永久额度，但同一机会禁止重复尝试，可配置短 RetryInterval；Rejected/Duplicate 不消费，不发正常 HitResult。是否免疫也消耗整个攻击机会是玩法选择（如某种一次性投射物），必须显式配置。结果默认的定义只适用于本项目，不是所有商业游戏规则。

Registry 两阶段：TryReserve -> Resolver -> Finalize(consumed or release)。先预留可避免重入重复提交；失败释放 reservation，但保留本机会已尝试的去重记录。事件只在结算和额度提交后发布，不允许回调重入半提交状态。业务失败 vs 合法免疫区分。若 Resolver 抛异常，不能把部分写入当成功或无条件重试；首版通过 Plan/Commit 分离及错误隔离保证一次提交。外部反馈不得回滚已提交战斗事实。

## 8. TargetFilter 与 Defense 的分工

筛选顺序：Layer/trigger 查询粗筛 -> 代理映射实体与 Hurtbox -> 生命周期/可攻击资格 -> Source/Owner/Self -> Faction/Team（友伤、阵营关系、召唤物所有者）-> Required/Blocked Tags（目标种类/能力资格）-> 可选 LOS、距离或锁定目标 -> Group 目标上限与排序。资格随真实接触时间评估，提交时需复查失效目标。拒绝理由结构化记录。

无敌、格挡、弹反、闪避等是交互结果，通常不能在粗筛阶段静默剔除，否则无法为 AI 区分落空与防御。真正不可选的目标（例如脱离战斗、特殊阶段禁选）可在规则中排除；若其状态应有战斗语义，走 Resolver。死亡默认拒绝；尸体可被攻击、可破坏部位由显式策略允许。LOS 并非所有近战的默认规则，按技能和地形策略决定；不能以角色中心单条射线代替所有遮挡语义。

Target cap 默认不限制 AoE；若限制 N，采用明确排序（锁定优先/首次接触/距离/稳定 ID）及消费定义（例如有效接纳目标数），不能依赖查询返回顺序。需考虑同一时间桶内并行命中目标。NonAlloc 缓冲满须扩容重试或记录无法保证完整，不能把截断后的第一 N 当真实最近 N。

## 9. Resolver / HitResult / 同时接触

Resolver 读取攻击上下文、目标状态、标签、属性，生成 ResolutionPlan；由授权系统提交 Health、Shield、Poise、Status、Reaction 请求，再构造不可变 HitResult。Damage、Block、Parry、Stagger 的具体算法留 CH06–08。至少 Outcome={Landed,Blocked,Parried,Immune,Evaded}；Killed、Staggered、Critical、Absorbed 等是独立结果字段而非互斥主 Outcome。格挡可以造成 chip damage；Landed 可以 HP=0；避免用 damage>0 判 Hit。Result 的 HP delta 是真实提交值而非理论伤害。重复抑制/过滤拒绝是内部 Trace，不向外冒充命中。

时间分段：在同一世界时间下按 NT Event、窗口边界、实际运动不连续、周期边界拆分。先收集当前时间桶的候选，排序/聚合、预留额度、计算/提交结果，再执行由此产生的 Scheduler 请求。若前一个时刻的弹反使攻击中断，禁止继续处理旧动作后续时间段的候选。不能先推进整 Tick 的未来事件再处理早先攻击。对于同一时间桶的双方互击，建议首版显式 TradeAllowed 规则：基于桶起始的防御/动作快照评估双方，提交时用确定的资源/生命值合并规则并在桶末仲裁反应；也可选择 PriorityInterrupt 规则，但必须明确优先级和 tie break。防御资源冲突、死亡与多个同时攻击的实际扣减属于后续规则实验。查询顺序和实例 ID 不应暗中决定谁打赢。若接触时间只有近似采样，明确桶粒度，不能声称严格亚帧先后。

## 10. Combat Event 与 AI Context

NT Event 是计划中的请求；Gameplay Event 是已发生事实。Resolver 提交完毕后发布 HitResolved(ResultId, source, target, outcome...)；按需派生 DamageApplied、AttackBlocked、AttackParried、TargetKilled、ReactionRequested 等。一次结果可以派生多个事件，消费者以 ResultId + event kind 去重。同步热路径使用显式调度/队列，不必所有碰撞都广播全局消息；表现与 AI 可使用非热路径通知。

ActionOutcomeAccumulator 按 ActionInstance + Group/AttackStep 记录 unique targets、landed/blocked/parried/immune/evaded count、damage、last time、last target、是否中断、是否执行过机会。ActionEnded/GroupClosed 时生成摘要，不用 '最后一次结果' 覆盖多目标结果。Whiff 只在窗口真正经过、没有有效目标接触结果、没有查询失败且按玩法规则完成时发布；被取消、尚未出招、无敌、格挡、弹反、查询截断分别表达。没有发生接触不能推断为闪避成功。闪避可来自有证据的 invulnerability/dodge state 与专用规则，或来自明确的 DodgeSucceeded gameplay event。

独立 Projectile/Area 可在 ActionEnded 后产生结果，保留来源 action id 但不自动重启已结束的招式链。若技能需要等待后续结果，显式使用能力级 OutcomeScope/订阅期限/目标 token。AI 使用有 TTL 的上下文事实与决策条件（Source/Target、ActionInstance、Group、Phase、Time、ResultId）；不把 AttackHit 标签永久挂在角色上。反应由 ActionScheduler 仲裁，不让事件回调直接切 FSM。

例：A 横扫命中玩家 -> 产生 FollowUpToken(A实例,目标,过期时间) -> AI 在合法 Cancel 窗口内请求 B；若 Parried 则请求对应受挫/硬直，具体处理下一章；Whiff 只在攻击机会结束后产生。多目标结果可能同时有 Landed 与 Blocked，条件要说明 any/all/primary target，不能单一全局 bool。玩家和 AI 共用结果系统，仅决策层不同。

## 11. 编辑器与 Debug

Attack Volume 子页增加 Contact Groups 面板，与 Definitions、Tracks 并列；无需新建第二张时钟。选择窗口时 Inspector 显示 Definition、Group、Scope、HitPolicy、DamageProfile、Filter、ConsumePolicy；共享 group 可查看引用和 Make Unique。Common 的 Attack Summary 由窗口并集及 marker 派生，保留空档。高级命中策略折叠，默认 OncePerTarget/PerAction/Combatant。几何查询 Profile 不与 HitPolicy 混在一起。

Debug 视图：左侧 group 树及作用域，中央完整黄色攻击网格、紫色 Hurtbox、青色实际 sweep、橙色接触，右侧 target ledger（raw contacts、aggregated、consumed/max、next time、last outcome），底部共享 NT/Frame/ms 刻度 + Query Trace。可切换 Raw/Eligible/Resolved；结果色与选中色区分。Debug 标签仅显示诊断，不能改变正式数据。Trace 包含 contact source IDs、rejection reason、representative selection、reserve、commit、consume、ResultId。Preview 使用模拟 HP/状态/Registry，Seek 重建不触发真实伤害；Preview Play 与 Runtime 共用规则但隔离副作用。

示例：60f 动作，剑身与剑尖均引用 G1，窗口 [18f,24f)，剑气引用 G2，[24f,36f)；T1 在 f19 有 8 个 raw contacts -> 1 请求 -> Landed 100；f20 再接触 -> Duplicate；f28 剑气 -> Landed 60。T2 可各自命中。若 G2 与 G1 使用同一额度，则 T1 剑气被抑制（如需不同 damage profile 而共享次数，未来 BudgetChannel）。

## 12. C# 接口草案（非可直接编译实现）

```csharp
public enum HitScopePolicy { PerAction, PerActivation, PerSpawnedInstance, SharedEmission }
public enum HitPolicyKind { OncePerTarget, LimitedCount, CooldownPerTarget, ScheduledPulse, OnEnter, Custom }
public enum HitOutcome { Landed, Blocked, Parried, Immune, Evaded }
public readonly record struct HitKey(ulong ScopeId, int GroupId, ulong TargetId);
public interface IHitRegistry {
    bool TryReserve(in HitKey key, in HitOpportunity opportunity,
        in HitPolicy policy, out HitReservation reservation);
    void Finalize(in HitReservation reservation, in HitResult result);
    void Release(in HitReservation reservation);
}
public interface ICombatResolver {
    ResolutionPlan Evaluate(in HitRequest request, in CombatSnapshot snapshot);
    HitResult Commit(in ResolutionPlan plan);
}
```

record struct 仅为表达值语义，实际 Unity C# 语言版本需验证，可替换 readonly struct + IEquatable。HitOpportunity 包含世界时间、pulse/segment id 等。TryReserve 检查机会去重、额度、时间、总目标限制；Finalize 根据明确 ConsumePolicy 更新，不依赖 damage>0。外层 coordinator 控制执行阶段和异常处理。不要直接 foreach 每个 Collider 调用 TakeDamage。避免全局事件总线承担热路径的命中仲裁。数据所有权：定义 SO 只读，实例运行数据独立、可池化；Editor 程序集引用 Runtime 而非反向。

## 13. 开发阶段与验收

M1：固定目标/多个 Collider/多个 Attack Volume；同 group 同 target 一次，不同 target 各一次；跨 Tick、跨窗口 PerAction 不重置；不同施法实例独立；代表部位稳定；buffer 满可诊断。
M2：多段攻击、PerActivation、独立弹体、共享散射额度；动作结束不清理仍在飞行的独立对象；对象池代次安全；LimitedCount 必有机会语义。
M3：Cooldown 和 ScheduledPulse；在 .25s 边界入场/离开；跨两个 pulse；60/30/144 渲染帧率与 60 Hz 逻辑一致；Hitstop/变速时间域；地面火焰 vs 挂载 DoT；重入不刷冷却。
M4：过滤理由；无敌不消费 vs 配置消费；格挡/弹反占位结果；合法 0 HP damage；资源不足/提交失败不重复；同一时间双方互击与不同时刻中断；多个候选顺序打乱后结果一致（在指定模型下，不声称 PhysX 跨平台确定性）。
M5：AI context TTL、group/action summary、whiff/cancel/immune 区分、延迟弹体结果、任意事件订阅不重复；Editor Preview 不修改真实 HP；Trace 可复现漏判原因。压测 1v1、10v10、大 Boss 多体积，记录 raw candidate / unique request / result 数量、每 tick 耗时、GC、registry high-water mark；目标指标由实测确定。

## 14. 设计决议

HR-01 ContactCandidate 不等于 HitResult；HR-02 Window/Spawn 引用 ContactGroup；HR-03 两级去重（机会聚合与作用域 Registry）；HR-04 默认 Combatant 级、PerAction、OncePerTarget；HR-05 允许显式段/激活/独立生成额度；HR-06 持续范围区分 pulse、cooldown、附着 DoT；HR-07 消费依据 Outcome 与策略，不按伤害数值；HR-08 过滤拒绝与防御结果区分；HR-09 统一世界时间仲裁；HR-10 结果提交后通知 AI/表现/Scheduler；HR-11 特殊机制可提交有来源的非几何 HitRequest；HR-12 预览/运行时副作用隔离；HR-13 记录真实查询与去重过程。

开放问题：CH06 确定防御/弹反优先级、方向与盾体拦截；CH07 确定 Poise、Reaction 和死亡冲突；CH08 确定反馈规则；精确同时间桶资源仲裁、全局预算、ID 类型和序列化实现待实验。建议默认防御消费规则、TradeAllowed、60 Hz 均为本轮设计选择，非已实现或业界统一标准。

## 15. 公开参考（已查阅网页，未运行项目）

- Epic, [Abilities in Lyra](https://dev.epicgames.com/documentation/unreal-engine/abilities-in-lyra-in-unreal-engine)：EffectContext、Damage Execution、友伤过滤及 Gameplay Cue 反馈。
- Epic, [Gameplay Effects](https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine)：Instant/Duration/Infinite、Periodic、Stacking。
- Unity, [Boss Room MeleeAction.cs](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.coop/blob/main/Assets/Scripts/Gameplay/Action/ConcreteActions/MeleeAction.cs)：攻击时重新检测目标、目标提示与优先级。它是单目标近战示例，不是本章 group registry 的原样实现。
- [MeleeTrace](https://github.com/rlewicki/MeleeTrace)：Socket 前后位置间 Sphere Trace，几何检测思路。
- Unity, [OverlapSphereNonAlloc](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/physics/overlapspherenonalloc)：固定缓冲满时返回缓冲长度，调用方处理容量。

本章设计为自主架构推导，不声称掌握只狼、黑神话、忍龙或 LOL 的内部实现。Unity 6.7、KV 和现有工程的接口兼容性尚未验证。
