# ARPG Combat 06 — 防御、格挡、弹反、闪避与武器相接

版本：0.1 设计草案 | 日期：2026-12-02 | 状态：待实验，不代表已实现

## 0. 继承约束与范围

- KV/PlayableGraph、MotionProfile、KCC、ActionScheduler、Gameplay Tags；ActionInstance 唯一 NT，PreviewSession 唯一预览 NT。60 FPS 编辑参考，Frame/ms/NT 同时显示，默认帧吸附，支持亚帧；60 Hz 战斗实验基线，不依赖渲染 FPS。
- Timeline / Common、Attack Volume、VFX、SFX，以及本章新增 Defense 专项页。Common 仅编辑自身轨道，专项摘要派生只读。NT Event 是跨系统离散请求，不替代 Window，也不伪造 Gameplay Event。旧 Animation Event 导入暂缓。
- ContactCandidate、ContactGroup、HitRegistry、HitRequest、HitResult 分离。普通窗口 [start,end)，支持区间跨越、初始接触、Sweep/Substep 与几何演化；所有角色在共同世界逻辑时间比较。
- 默认完整三维三角线框；Sphere 极轴 Local Y，不额外旋转；Move 固定世界 XYZ，Rotate/Bounds 局部语义。本文扩展防御与武器相接，不确定伤害公式、完整韧性/受击系统或商业游戏内部实现。

## 1. 公开机制参考

| 来源 | 已支持的事实 | 本项目借鉴 |
|---|---|---|
| Activision 只狼官方机制说明 https://support.activision.com/uk/en/sekiro/articles/sekiro-shadows-die-twice-game-mechanics | 临击前防御可弹刀，攻击与弹刀可打破敌人架势 | 攻守均能推进架势交互 |
| Activision 官方策略 https://blog.activision.com/sekiro/2019-03/Sekiro-Shadows-Die-Twice-Strategies-Surviving-Your-First-Few-Hours-as-the-One-Armed-Wolf | 连续弹刀用于处理攻击串 | 成功后重新开放下一防御机会 |
| 社区/模组研究 https://www.youtube.com/watch?v=d4zsm63x730 、https://gaming.stackexchange.com/questions/387925/how-precise-is-the-deflect-mechanic-in-sekiro 、https://www.reddit.com/r/Sekiro/comments/19b9b8z/ | 连按空弹衰减；具体帧数、恢复条件与计量口径存在分歧 | 可配置衰减档位与恢复策略，不宣称原作精确实现 |
| Dead Cells 社区 Wiki https://deadcells.wiki.gg/wiki/Shields | 空弹约 0.6 秒不能再格挡/弹反，成功后可立即再防御；盾牌例外 | 失败锁定与成功重置分别配置 |
| Team Ninja 官方 https://teamninja-studio.com/ng4/sch/system/ | 相击后可用虎搏追击畏缩敌人 | 攻击对攻击交互、结果派生 |
| PlatinumGames 开发博客 https://www.platinumgames.com/official-blog/article/14063 | 精准虎搏及武器间判定时间、攻击范围差异 | 相击后独立精准输入窗口、武器预设 |
| 黑神话公开技能资料 https://www.gamerguides.com/black-myth-wukong/database/upgrades/staff-stances/resolute-counterflow | 识破攻击过程中可化解来袭伤害 | 攻击动作本身可以携带防御窗口 |
| Unity 6.7 https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/physics/computepenetration | 指定姿态 Collider 重叠与分离方向/距离 | 代理几何诊断；非连续检测、非精确接触点 |

资料为公开玩法与 API，未运行原作或逆向验证，以下均为自主实现。12/6/4/0、36f 等除明确标注外都是实验值。

## 2. 统一交互模型

AttackVolume：伤害触达；Hurtbox：身体/部位接触；GuardVolume：盾牌/防御代理；WeaponContactVolume：刀刃/武器接触代理；ThreatVolume：可选的近失判定，不产生直接伤害。

支持三种不同的空间接纳方式：Semantic（攻击与身体接触后查询防御方向和窗口）；Physical（攻击必须接触防御代理，且在身体之前或同桶符合优先规则）；Hybrid（代理或语义，具体覆盖规则可配置）。武器视觉相交不自动阻挡身体伤害。

防御时间与身体姿态、朝向、武器接触均以共同 world simulation timestamp 查询，绝不直接比较攻防双方 NT 数值。各自 NT 由自己的 ActionInstance 时钟映射到共同世界时刻。Hitstop 的局部/全局时域由系统指定，冷却不得绕过既定时域。

AttackDefenseProfile 示例：AllowedResponses bitmask (Block, Deflect, Parry, DodgeIFrame, Clash, Counter, Reflect, SpecialCounter)，AttackKind (Slash, Thrust, Sweep, Projectile, Grab, Shockwave, Magic...)，GuardPressure、ParryReward、ClashPower、ContactRoleMask。类别不强制决定反制方式；每个攻击段显式配置。无敌允许抵消的通道独立于普通防御。Grab 可走专用请求，不伪造几何。

DefenseCapability：Mode、WindowRef、DirectionRule、SpatialRequirement、DefenseChannelMask、Priority、ResourceRule、PolicyRef。DefenseDefinition 可复用，Window 绑定动作实例；持续长按 Guard 属于状态/租约，进入和退出动作的 TL 仅决定准入、起落过程。动作打断/死亡/换装备撤销所属能力租约，不能清理其他动作/状态拥有的同类能力。

## 3. 方向性防御

在接触时间 t，读取防御者世界姿态；投影至其局部 XZ 或使用 world up（配置明确）。forward 与来源方向（通常 defender->攻击者/入射速度反方向）归一化点乘，dot >= cos(halfAngle)；360° 特判，近零水平向量使用明确 fallback；角度是总开角。也支持独立俯仰范围。远程攻击通常使用入射方向而非施法者根节点，绕后弹道不能被错误认定为正面；大范围/扩散攻击可用中心->目标的局部波前方向反向作为来源方向；不可确定时显式选择策略。使用接触点方向需考虑穿透/中心重合。

GuardArc 是逻辑角域，不等于一个有限距离的攻击扇形 Collider。可视化用蓝色环扇；实际盾牌用几何代理并记录空间覆盖。支持 Front、Omni、Physical、Hybrid，按武器/技能设置。防御朝向可为瞬时 Root、锁定朝向或装备局部前向。接触时刻取样，不使用最终帧替代历史。

## 4. 时间窗口与输入

示例动作 Parry 24f/400ms：Startup [0,2)，Perfect [2,5)，NormalParry [2,10)，GuardFallback [10,18)（若仍持有防御），Recovery [18,24)。Perfect 是 Parry 的质量级，重叠时先选质量，不重复结算。持续 Guard 按持有状态续期，不通过反复创建 TL Window 产生新弹反资格。Dodge 30f：Startup [0,3)，IFrame [3,15)，Recovery [15,30)；实际移动由 KCC，IFrame 与取消窗口独立。数值为实验。

InputReader 只发出按下/松开边沿及输入时间戳，InputBuffer 允许预输入；Scheduler 接受动作才创建 DefenseAttempt（attemptId、acceptedAt、window、policy state）。输入时间与动作开始时间不可混同，默认拒绝的输入不刷新资格；可选将被拒绝的真实按键边沿计入防抖计数，但不创建窗口。OS repeat、持续 Held、多个设备重复映射不计新边沿。一次有效 press 只能创建一次 attempt。使用共享 simulation time，禁止在每个查询 substep 消费输入。

## 5. Anti-Spam 与连续成功

ParryPolicy 组合：WindowScaleByMissStreak（示例 12/6/4/0f），MissRecoveryFrames（0 或 36f），ResetOnSuccess，QuietResetFrames（示例 30f），RearmPolicy（NewPress / BufferedNewPress / AutoWithinWindow），FallbackGuard，MaxSuccessPerAttempt，FailureClassification，RetryPolicy，RecoveryCancelRules。两种预设独立可选，不默认叠加双重惩罚。

状态：Ready -> AttemptActive -> Success / Miss / Cancelled -> Recovery or Ready。再次被接纳的 press 替换尚未成功的 attempt 时先将旧 attempt 记为 Miss（具体规则可配置），再确定新有效窗口。窗口自然结束且无成功同样计 Miss；一次 attempt 只记一次。普通格挡、不可弹攻击接触、被外力中断分别配置是否为失败，不能一律当空弹。0f 窗口不产生弹反能力，但可存在普通格挡或惩罚。成功即重置 miss streak、清除该策略产生的失败锁定、开放新的防御请求；不自动触发下一次弹反，不删除其他来源锁定。持有防御不会反复生成 perfect。

实现可将动作定义的最大 ParryWindow 与 attempt 动态有效时长相交。不要修改源 SO 或改变 Action NT；默认按动作时间缩短窗口（以 60f 参考换算 NT），若政策选择世界时间则额外比较世界 deadline，明确 Hitstop 影响。多个同时间桶攻击：可配置 single-use 或 per-opportunity multi-accept；首版建议同桶允许多个独立攻击机会共享一次成功（资源仍各自仲裁），下一时间桶需重新 press（可缓冲）。同一攻击的多 hurtbox、采样和刀刃代理不能消耗多次。按 (attemptId, incomingHitOpportunityId, defenderId) 去重防御事实，继续遵守 HitRegistry。

例：连续空弹使下一有效宽度减小；成功连续弹反恢复至正常。Dead Cells 风格预设失败锁定 36f，从实际失败时刻计，成功立即 rearm；可配置禁用 Guard 或只禁 Parry；角色受击导致的其它锁定不会被成功清除。注意不声称还原原作。

## 6. 资源、结果与优先级

GuardPressure/GuardCost（耐力消耗）与 PostureDelta（架势增加）及 HPDamage（削血）独立；GuardMeter/Health/Status 系统拥有真实数据。示例 HP 100、GuardCost 30、BlockChipRatio .1：Block HP 10、资源消耗 30；Deflect HP 0、守方架势+5、攻方架势+20。资源不足：首版 FullBlockThenBreak 或 BreakAndPassDamage 二选一显式配置；PerfectCanBreakGuard 独立开关。格挡破防是 Blocked + GuardBroken（本次完全/部分承伤由策略决定），不是抹去格挡事实。重击击退/受击与资源结算分开。

Resolver：先身份/攻击资格，再按接触时间桶建立攻击机会及武器/盾牌/身体候选；同一攻击机会的更早有效拦截可抑制对应身体候选（按目标或整个攻击机会的显式范围）；同桶默认显式 Counter/Clash > IFrame > PerfectParry > NormalParry > Guard > Landed，但仅在攻击允许该反应、匹配窗口/几何/方向/资源后。免疫按伤害通道处理，不能让无敌被无条件绕过。若先前已有身体命中，后续相击不能回滚。不同时间桶按先后，已中断动作后续普通攻击失效。TradeAllowed 同桶快照和资源仲裁，不以角色遍历顺序决定。候选不足/截断不宣称无接触。

HitResult 维持 Landed/Blocked/Parried/Immune/Evaded；增加 DefenseKind、Quality、GuardBroken、HP/Shield/Guard/PostureDelta、DefenseAttemptId、ContactTime、ResultId、OptionalGeometry，精确闪避需要近失证据或 IFrame 接触，不把 Whiff 当作 Evaded。武器相击另发 WeaponInteractionResult（双边）并按规则写入对应攻击机会的 suppressed/consumed 记录，避免伪造两个 HP hit。一次武器拦截不是一定阻止该攻击打到其他人。HitRegistry 预留→计算→提交→额度完成→发布；防御结果消费由 ConsumePolicy 决定，成功重置策略只执行一次每 attempt。GuardBreak、ClashWin、Perfect 等是可组合字段/事件，而不是全挤入互斥枚举。

## 7. 武器相接：三个层级

L1 Semantic Clash：防御/攻击的 CounterWindow 与敌方可相击攻击机会相交，方向/距离/威胁接触符合条件即可；适合忍龙式主动反击体验。并不要求真实刀刃相碰。
L2 Geometric Clash：双方 WeaponContactVolume 在共同世界时刻相交；独立于伤害盒；武器 proxy 可覆盖前端/中部/刀根，角色身体 hurtbox 仍单独检测。先 broad phase (swept bounds) 再窄相，胶囊中心线最短距离 <= rA+rB；第04章同步历史、相对运动、子步、瞬移分段适用。单个刀刃可有多个代理，按无序 pair (A action instance + opportunity, B action instance + opportunity) 去重，保留代表接触；多个交锋需显式新机会或 rearm。相击条件包括攻击两方可交互、至少一方 Counter/ClashWindow、武器角色/强度/时机/方向以及同一时间桶。双方普通攻击相遇可配置 trade/no clash，避免无意中每刀互抵消。
L3 Blade Bind：由合法 L1/L2 结果开启短时双角色交互会话，不是每帧 collider overlap 驱动。BindSession (id, actorA/B, sourceResults, sharedAnchor, start/deadline, phase, token, constraints, cancelPolicy)。Anchor 从近似接触点或双方挂点求值，双方动作通过 Scheduler 原子式准入（任一失败回退为普通反弹/相击），KV 选择配对动画，KCC 校验可达空间，不强行瞬移穿墙；IK 可对齐武器但不作为判定权威。Session 统一同步时刻，双方 Action NT 仍各自唯一，映射自共享交互时间或共同启动约定；不由两个脚本互相写 NT。开始时锁定双方相关攻击机会，结束/超时/死亡/第三方攻击/地形失败可释放，明确第三方是否可介入。不必真实物理求解；首版配对动画+受限对齐即可。独立可选扩展，不声称忍龙原作有持续拼刀状态。

相击结果可为 BounceBoth、CounterWinA/B、PowerBreak、BindStarted、Ignore。Power/rank 与 timing 是游戏规则，不由刚体质量决定。通常相击先产生交锋/畏缩结果，再生成派生 token；虎搏式派生是一段新 Action，拥有自己的攻击组和伤害规则，不复用旧刀的 HitRegistry 额度。

## 8. 派生、AI、反馈

FollowUpToken: resultId、owner、sourceActionInstance、target、incomingOpportunity、allowedAction/route、expireClock/expireAt、quality、consumed。只在已提交战斗结果后生成；Scheduler 校验当前状态、取消窗口、距离、目标存活、资源、token 未消费。成功开放普通追击 [0,18f)，其中精准子区间 [5,8f)（示例），同一 token 消费一次，精准只改变新动作的属性。可配置敌人被相击后的畏缩时间。攻击键触发相击不等于自动发动虎搏。

AI Context 消费 Blocked、Parried、GuardBroken、ClashOccurred、ClashLost、BindEntered、PerfectEvade、DefenseAttemptFailed（仅感知规则允许时）、Whiff 等。动作 A 有效命中、被弹反、被格挡、相击分别允许不同路由。事件含来源/目标/时间/实例，过期清除；感知层不读取玩家未被公开的原始输入。AI 与玩家共用防御政策、Scheduler 和 Resolver，只是输入来源不同；可配置 AI 反应延迟、预测误差、难度。防御成功不直接修改 AI 决策状态，发出事实后仲裁。

反馈从提交结果触发：Blocked 金属闷响、小火花、格挡震动；Perfect 强火花、清晰音、短 Hitstop；Clash 在武器接触位置反馈，双边反弹或畏缩；Bind 持续摩擦音，退出时清理。表现事件不能改变命中额度。Hitstop 可按本地/全局政策暂停动作，不因暂停重复派发；反馈位置若无真实点则标注估算。

## 9. Defense 编辑器

Timeline 二级标签 Common / Attack Volume / Defense / VFX / SFX；共享时间尺 Frame/ms/NT、缩放与播放头、60 FPS authoring；Common 仅防御摘要。左树 Defense Definitions / Guard Windows / Parry / IFrames / Clash / Counter Routes；中央 Scene 完整网格（Attack 黄、Hurtbox 紫、Guard 蓝、WeaponContact 青、选中加高亮/标签，颜色非唯一语义）；世界 XYZ Move、局部 Bounds。右 Inspector：方向总角、空间匹配、允许反应、窗口、资源、AntiSpam/Success/Failure、派生配置。底部独立防御轨，Perfect 为子窗、IFrame 独立、Clash 不是实际结果轨，实际交锋来自 Preview/Runtime。跨模块可只读显示 Attack Volume 参照，双击跳转。

Defense Lab 双角色：共同世界帧尺（各自动作时间映射），输入按下/松开标记、攻击实际接触记录、动态有效弹反宽度、惩罚档位、冷却、武器 pair、结果 trace。Scrub 通过重建输入与结果历史，不从当前静态 NT 猜 miss streak；预览只写 Sandbox，正常运行才提交。支持冻结两角色姿态、逐帧、亚帧、历史采样、碰撞证据和反制失败原因。

## 10. 接口草案（非可直接编译）

```csharp
[Flags] public enum DefenseResponse { None=0, Block=1, Parry=2, Evade=4, Clash=8, SpecialCounter=16, Reflect=32 }
public enum DefenseSpatialMode { Semantic, Physical, Hybrid }
public enum WeaponInteractionKind { Ignored, BounceBoth, CounterWinA, CounterWinB, PowerBreak, BindStarted }
public interface IDefenseResolver {
    DefenseDecision Evaluate(in HitRequest request, in DefenseSnapshot snapshot, in InteractionEvidence evidence);
}
public interface IWeaponInteractionResolver {
    WeaponInteractionDecision Evaluate(in WeaponContactPair pair, in CombatTimeBucket snapshot);
}
public interface IParryAttemptPolicy {
    ParryAttemptPlan OnAcceptedPress(in DefenseInput input, in ParryPolicyState state);
    void OnCommittedOutcome(in DefenseAttemptOutcome outcome);
}
```

实现需为 OnAcceptedPress/OnCommittedOutcome 设计明确 state ownership（由 DefenseRuntime 写回），支持纯求值与事务提交。Weapon pair 由 Contact Query 产生，但不能直接套用 HitRequest 单向攻击语义；DefenseResolver 仅规划，提交由 Combat Resolution Coordinator 负责。Editor 独立程序集，runtime 不依赖 UI Toolkit。

## 11. 实验与验收

1. Direction：前/侧/后攻击、入射方向、角度边界、360°、竖直来源、旋转中接触。
2. Timing：过早/过晚、精确边界、低渲染帧率、短窗口整段跨越、同桶多攻击、不同 NT 同世界时间；Hold 不刷新。
3. AntiSpam：12/6/4/0 实验档、成功恢复、安静恢复、空弹仅一次、按键重复/被拒绝、失败锁定、Hitstop、取消/死亡。
4. Defense：普通格挡、削血、资源不足、完美弹反、无敌通道、不可格挡但可闪避、不可闪避的特例；成功未扣 HP 仍有结果。
5. Weapon：刀根/刀尖、快速旋转、双方移动、早于身体接触/晚于身体接触、同桶仲裁、同一 pair 多子步去重、群战第三者、瞬移。
6. Follow-up：相击后可派生/过期/距离不足/被中断/目标死亡、精准二次输入、配对会话失败回退、AI token 不跨实例滥用。
7. Debug：显示真实查询、失败原因、各自 NT 与共同世界帧、Preview 不修改真实资产/资源、Seek 重建一致。

## 12. 施工顺序与决议

D1 先做语义防御+资源结果+时间桶；D2 做 AntiSpam/成功重置实验；D3 独立武器 proxy 与双向相击；D4 派生 token 与多段连续防御；D5 Defense 专项页与 Debug；D6 可选 Blade Bind 双角色会话。先以静态几何和可重复脚本输入测试，再接真实动画。预算不足应显式报告，不扩大伤害范围来掩盖漏判。尚未在 Unity 6.7 实际编译/测量；具体窗口、资源公式、同桶规则需用户测试决定。源游戏未做逐帧独立复测。本文只读公开资料，不是原作复刻规格。
