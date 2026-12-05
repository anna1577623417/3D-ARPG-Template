# 第 07 章：受击反应、硬直、韧性、霸体与打断机制

状态：设计草案，未编译、未进行 Unity 6.7 性能测试。承接第 04–06.2 章、统一 AD/ADTL、KV、MotionProfile、KCC、ActionScheduler、60 FPS 编辑标准。所有示例数值为项目实验参数，不是商业游戏原版数据。

## 1. 目标与边界

HitResult 是已经提交的战斗事实；ReactionRequest 是对行动变化的请求；ReactionResult 是 Scheduler 和运动系统实际接纳的结果。不可用 HPDamage > 0 推导硬直，不可将霸体当成免伤，不可将 Hitstop 当成硬直。后续第 08 章负责详细表现反馈；本章只定义接口。

公开参考：
- Activision《Sekiro: Shadows Die Twice Game Mechanics》：攻击与弹刀均能破坏架势。https://support.activision.com/uk/en/sekiro/articles/sekiro-shadows-die-twice-game-mechanics
- Eldenpedia（社区资料）：Poise、Hyper Armor 与攻击阶段抗打断。https://eldenring.wiki.gg/wiki/Stance 和 https://eldenring.wiki.gg/wiki/Hyper_Armor
- Kiranico（社区数据库）：部位伤害可导致畏缩，特定状态抑制畏缩。https://mhworld.kiranico.com/en/guide/understanding-monster
- Epic GAS：受击反应可作为 Ability，Gameplay Events 携带数据。https://dev.epicgames.com/documentation/en-us/unreal-engine/understanding-the-unreal-engine-gameplay-ability-system
以上只用于机制借鉴，不推断商业游戏内部源码。

## 2. 数据所有权

| 层 | 数据 |
|---|---|
| AD / ContactGroup | ImpactProfile、InteractionProfile（OnParried 等） |
| AD / Timeline / Defense | Armor、ReactionResistance 窗口，时间 NT |
| AD / State & Interaction | 反应动作的准入、退出、可打断性、动作恢复规则 |
| Combatant / ReactionSet | 受击 AD 路由、骨架兼容、方向与部位变体 |
| Attribute System | HP、护盾、Poise、Posture、Guard |
| Reaction Runtime | 受击实例、连击保护、反应计划 |
| ActionScheduler | 动作替换、优先级、强制中断仲裁 |
| KCC / Motion | 击退、击飞、接地与实际位移 |
| KV | 基础动作、可选叠加反应姿态 |
| AI / Combat Context | 消费已提交的战斗和反应事实 |

首版不新增单独 Timeline Reaction 标签；Attack Volume 编辑输出冲击性质，Defense 编辑自身抗打断能力，State & Interaction 编辑动作级反应约束。角色资产统一 ReactionSet。Common 只读摘要无重复数据。所有窗口左闭右开；60f/s 编辑参考，NT 唯一动作时间权威。

## 3. 攻击输出：ImpactProfile

ContactGroup 独立配置：PoiseDamage、PostureDamage、ImpactLevel、RequestedReaction、DisplacementProfile、ReactionTags、ProtectionChannel、ForceRule（首版避免通用无条件 Force）。伤害通道与冲击通道相互独立。普通命中和 OnParried 可以引用不同 ImpactProfile；OnParried 的目标是原攻击者，而非原防御者；保留原因和原结果 ID，避免递归触发新攻击。

示例：
```yaml
ContactGroup: G_HeavySlash
Impact:
  PoiseDamage: 35
  PostureDamage: 20
  ImpactLevel: Heavy
  RequestedReaction: Knockback
  DisplacementProfile: DP_HeavyBack
OnParried:
  AttackerImpact:
    PostureDamage: 25
    RequestedReaction: Stagger
  AttackerActionResponse: ConditionalOnPostureBreak
```
默认 ReactionKind 只是候选意图，不保证实际播放该反应，也不保证中断。特殊反应只在明确准入条件下允许覆盖霸体，死亡、阶段转换等由专用规则处理。

## 4. 防御侧稳定性模型

本项目术语：Poise 是抗打断资源（剩余值下降）；Posture 是累积失衡压力（值上升）；Guard 是格挡耐力（第 06 章）。首版允许角色选择单独 Poise 或 Posture、两者并用，不强制每个角色三个独立资源。两者同时越阈值只选择一个主要反应，副作用独立记录。

Poise 基础示例：P_after=max(0,P_before-effectivePoiseDamage)。未破韧且受保护时抑制普通反应；达到零触发一次 PoiseBroken（边沿，不每次命中都产生），破韧期间按状态规则处理，恢复时重新武装。Poise 资源的刷新时机、延迟恢复、回满、最短破韧间隔配置于 StabilityProfile。Posture: S_after=min(S_max,S_before+effectivePostureDamage)，越阈触发 PostureBroken，恢复期间禁止重复破架势。允许阈值处的特殊防御规则（例如精确弹反防止自身破架势），应归防御策略，不写成全局特例。

推荐首版：小怪无韧性门槛，轻攻击能触发 Flinch；精英具备可消耗韧性；Boss 具备姿态保护与阶段性破架势。不是固定分类。

## 5. 霸体是能力窗口，不是角色全局 bool

ArmorProfile：允许/拒绝的 ReactionKind，最小击穿冲击等级，PoiseDamageMultiplier，是否在破韧后失效，DisplacementPolicy，HP Damage Modifier（默认无减免）。保护动作、空间位移、伤害是独立维度。SuperArmor/HyperArmor 仅为预设，不是硬编码等级。

60f 动作示例：0–12f 前摇；12–38f 霸体；22–32f 攻击；38–60f 恢复。受击判定使用接触时刻对应的防御者 NT，非当前渲染帧。多个 Armor 窗口冲突按明确优先级，禁止依列表顺序叠加。动态效果由 Status / Equipment 提供，最终形成 ResistanceSnapshot；不修改 AD。

示例规则：霸体窗口内普通 Flinch/Hitstun 被抑制；PoiseDamage 仍然结算；破韧可突破该预设；Knockback 另行处理；死亡总由生命与终止规则仲裁。保护不等于取消免疫，也不等于防御无敌。

## 6. 受击求值流程

1. 按世界时间桶读取攻击者与受击者快照，确认防御及伤害结果。
2. 计算 HP、Poise、Posture、Guard 等变化以及越阈边沿；合并同桶多个请求的资源写入，限制过量消耗。
3. 从 ImpactProfile、OnParried、资源破坏和特殊机制提取 ReactionIntent。
4. 按防御能力、Armor、当前状态、空中/倒地条件、连击保护过滤候选；记录抑制原因。
5. 选择主要反应（同一角色同一行动通道在同桶最多一个主动作请求），另行汇总位移/反馈等允许的效果。
6. 提交已结算资源和命中额度，再将已仲裁的动作请求交给 Scheduler；若请求无法接纳，使用确定的 fallback 或保留动作，并发布实际结果，不撤销已经合法提交的伤害。
7. 发布 HitResult / ReactionResult / ActionInterrupted 等事实，避免订阅者在结算过程重入。后续时段旧动作失效，清理对应窗口、位移租约、Tag 来源；独立投射物遵照其独立生命周期。

同桶默认候选优先级示例：Death > 明确不可取消的系统状态处理（如阶段过渡策略） > PostureBreak/GuardBreak > Knockdown/Launch > Heavy Stagger > Light Hitstun > Additive Flinch。死亡优先；同级按配置和稳定键打破平局；不同世界时间仍按时间顺序。不以角色遍历顺序或物理查询返回顺序决定。阶段过渡是否允许抢占须由 Boss 生命周期契约确定。TradeAllowed 批次先使用共享快照，资源合并与阈值归因要明确。反应优先级与动作取消许可不是同一个概念。

## 7. ReactionSet：目标选择自己的受击 AD

攻击方通常请求语义（Light/Heavy/Launch/PostureBreak）而不是引用任意目标的具体动画；目标 ReactionSet 根据语义、方向、部位、地面/空中、武器姿态与骨架路由到自己的 AD。第06.2章 OnParried 引用攻击者自己的 AD 合理，仍由 Scheduler 验证。角色资产支持基础集合 + 角色覆盖，缺少方向变体可退回通用同类 AD，不应任意把 Launch 回退成 Light 而破坏空中状态。

方向：以接触时刻目标局部空间为准，明确输入为来袭来源向量还是运动冲量。首版水平角四区 Front/Back/Left/Right，边界固定，零向量用确定 fallback；上/下可选。攻击从左侧来不等于位移向左；击退通常沿冲量方向。允许受击部位优先级，遵守第05章聚合规则，不产生额外 HP 命中。

反应层：FullBody Action（替换主动作）；Additive/Masked Reaction（轻微姿态变化，不修改主 Action NT、不得干扰关键骨骼查询的权威姿态，若参与游戏姿态则显式纳入 KV 同步求值）；Feedback Only（无动作改变）。

## 8. 硬直、Hitstop 与 Scheduler

Hitstun 是行动受限的时间/状态，可由 Reaction AD 的能力/取消窗口表示；Hitstop 是暂停或减速指定时钟的请求，是否冻结硬直计时由 TimePolicy 明确。不要用 WaitForSeconds 写死所有硬直，也不要用动画播放结束作为唯一恢复依据。

Scheduler 接收 ReactionRequest：sourceResultId、target、expectedActionInstance、kind、priority、requestedAD、interruptMode、worldTime、fallback。普通反应尊重抗打断规则；强制反应仅对明确策略开放。请求过期或旧实例不匹配时重新验证，不能打断新动作。清理一次且仅一次；不能直接 Stop KV 而跳过 Action 生命周期。ReactionResult 包含 RequestedKind、AcceptedKind、ActionInstance、Interrupted、SuppressionReason；同一个 HitResult 不代表必然执行相同反应。

## 9. 击退、击飞与倒地

击退可使用现有 XYZ MotionProfile 的累计位移曲线，局部 +Z 映射到实际击退方向（必要时独立于角色朝向），每步请求 delta=C(u1)-C(u0)，KCC 提供真实受限位移；碰墙时不可令攻击/受击代理穿墙。不得直接修改 Transform，不把每帧累计位移反复相加。击退可独立于主反应动作执行，但位移通道冲突须仲裁。

击飞：由 LaunchRequest 请求初速度或受控轨迹；重力、空中控制、地面检测由运动系统负责。首版选择一种 Y 轴权威（弹道速度/重力或受控曲线），禁止动画 Root Motion 与重力同时控制同一分量。Landing 由 KCC 实际接地事实产生；超时和异常地形需要回退。

```text
Grounded → LaunchStart → AirborneHit → Fall → Land
   → Downed → GetUp → Grounded
```
并非每次击飞都必须倒地。AirHit 可增加浮空时长/改变速度，但有上限；Downed 配置可否被追击、受击方向、地面恢复或起身无敌；GetUp 是 AD，I-Frame 仍由 Defense 配置。落地不等于立即可控。

## 10. 连击保护与受击重复

HitRegistry 只决定合法命中，不负责防止无限硬直。新增 ReactionProtectionPolicy：MaxContinuousControlTime、MaxAirHits、MaxRelaunch、RepeatReactionMode（Ignore / RefreshCapped / Upgrade / Replace）、RecoveryGrace、ResetCondition。记录受控会话起点（world/game clock 由配置声明），单次硬直不能通过刷新无限延长；保护触发后的普通命中仍可扣血。保护不要默认作用于所有 Boss 或所有处决。持续受控的硬上限和恢复机会需联合设计，单纯限制每次反应时间不足以防止无限连。Hitstop 是否计入上限独立约定。

示例：首次硬直 18f，后续命中每次刷新到 18f，但从首次受控起点算最多 42f；触顶后进入 12f 抗普通硬直保护。该数值仅用于实验。若保护期间出现死亡/明确强制机制则按高优先级处理；退出战斗/足够长无受控后重置会话。

## 11. AI 与阶段机制

AI 消费真实事实：HitLanded、ReactionSuppressed、PoiseBroken、PostureBroken、ReactionStarted、ActionInterrupted、LandedOnGround、RecoveryStarted、Recovered。状态和标签是当前可查询视图，事件携带 ResultId、Source/Target、ActionInstance、WorldTime、Reason、Expiry。防止把一次命中自动等同于攻击打断；防止反应请求被拒绝后 AI 误判已经畏缩。Boss 处决或追击资格使用 Token，和第05–06章一致。部位破坏可独立维护计量器与阈值，复用 ReactionIntent；不要把每个 Hurtbox 自动变为独立 HP 实体。阶段机制独立，不应由普通攻击组直接修改 Boss phase。

## 12. 编辑器规范

Attack Volume / ContactGroup / Impact：冲击等级、Poise/Posture、请求反应、位移 Profile；OnParried 可复用 Impact。
Defense：Armor 窗口，原始和实际有效窗；显示 Frame/ms/NT，支持缩放与默认60f/s吸附，NT 不变。
State & Interaction：当前动作反应准入、硬直恢复窗口、可取消性；ReactionSet 资源从角色配置进入编辑。
Preview / Debug：双角色同世界时间，展示接触事实、伤害、前后韧性、保护规则、反应候选、Scheduler 接纳/拒绝、KCC 实际位移和历史。编辑预览应在沙盒重建状态，不写入真实游戏资源。

## 13. 接口草案

```csharp
public enum ReactionKind { None, Flinch, LightHitstun, HeavyStagger, Launch, Knockdown, GuardBreak, PostureBreak, Death }
public struct ImpactSpec {
    public float PoiseDamage, PostureDamage;
    public ReactionKind RequestedReaction;
    public int ImpactLevel;
    public int DisplacementProfileId;
}
public interface IReactionResolver {
    ReactionPlan Evaluate(in ReactionContext context);
}
public interface IReactionScheduler {
    ReactionReceipt Submit(in ReactionRequest request);
}
```
以上仅概念签名，未定义全部依赖；正式实现应统一项目 ID、资源引用、时间、事务、错误处理。可选 C# 扩展为新状态机（抓取、处决、配对等），不构造任意万能节点语言。

## 14. 实验与验收

- M1：普通受击、叠加畏缩与全身反应，伤害不依赖反应，零 HP 弹反触发反应。
- M2：Poise/Posture 越阈只触发一次；窗口前后与 Hitstop 变速；同桶多攻击累计资源与优先级。
- M3：Scheduler 接纳/拒绝、替换实例、清理窗口、独立投射物存续；OnParried Continue / Interrupt / Conditional。
- M4：方向路由、不同体型 ReactionSet、KCC 撞墙、空中击飞、实际落地、倒地追击、起身窗口。
- M5：持续攻击不会无限刷新硬直、空中再击飞上限、保护期间仍扣血、死亡优先。
- M6：Debug 追踪实际提交结果，AI Token 只在真实条件成立时生成，预览重建不污染运行数据，固定步长下重复实验及不同渲染帧率对比。

## 15. 决议

HRX-01 伤害、稳定性、反应、位移、表现分离；HRX-02 ContactGroup 配置 Impact，Defense 配置抗打断窗口；HRX-03 反应语义与目标 ReactionSet 解耦；HRX-04 动作打断由 Scheduler 权威执行；HRX-05 Poise/Posture 可选、阈值边沿唯一；HRX-06 霸体不等于无敌；HRX-07 Hitstun/Hitstop 不共用隐式时钟；HRX-08 Motion/KCC 权威位移；HRX-09 击飞/倒地/起身由事实驱动；HRX-10 独立连击保护；HRX-11 ReactionResult 与 HitResult 分开；HRX-12 AI 仅消费真实结果。所有数值、优先级和标签页归属为设计建议，待 Unity 6.7 实验验证。
