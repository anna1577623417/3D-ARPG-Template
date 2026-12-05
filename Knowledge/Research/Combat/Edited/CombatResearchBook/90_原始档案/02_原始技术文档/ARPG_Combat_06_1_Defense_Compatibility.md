# 06.1 攻防兼容规则与可配置弹反机制

状态：设计草案；补充第06章，不代表Unity 6.7已实现。继承Action NT、60 FPS编辑参考、ContactGroup、HitRegistry、DefenseAttempt、Combat Resolver与FollowUpToken。数值均为项目实验样板，不是原作拆包数据。

## 1. 研究依据及限制

- 《只狼》危险突刺可精确弹刀或识破，普通格挡不行；危险下段横扫不能用普通刀剑弹刀，应跳跃规避。参考 https://www.trueachievements.com/game/sekiro-shadows-die-twice/walkthrough/2 与 https://www.gamespot.com/gallery/sekiro-shadows-die-twice-guide-14-tips-to-help-you-live-longer/2900-2656/ 。特殊义手或技能可另设规则。
- 神之飞雪消除对应Spirit Damage的弹刀残余伤害：社区数据 https://sekirothegame.wikidot.com/divine-confetti 。不死斩的多重攻击盒和具体招式差异参见 https://www.reddit.com/r/Sekiro/comments/1byywhm/ 与 https://www.reddit.com/r/Sekiro/comments/1gy7eia/ 。没有验证每一种不死斩。背后一般投射物弹反来自用户观察，未取得明确的官方角度规则；作为自主实现样板。
- GAS 的条件标签、数值修饰器和自定义执行扩展是设计参考，不代表原作实现： https://dev.epicgames.com/documentation/en-us/unreal-engine/gameplay-effects-for-the-gameplay-ability-system-in-unreal-engine 。

## 2. 四层契约

1. 攻击资格：ContactGroup引用AttackInteractionProfile，按DefenseMethod定义Allowed/Denied/Conditional。条件可引用防御能力和上下文。默认无匹配拒绝，通用普通攻击通过明确预设提供允许规则。硬拒绝不可被普通Buff隐式覆盖；特殊破解采用独立Method或显式Conditional规则。
2. 防御能力：DefenseDefinition提供能力ID、Method、支持攻击标签、方向规则、空间模式、资源条件、基础响应；ADTL的窗口提供时间资格，DefenseAttempt提供运行时有效窗口及连续弹反资格。
3. 条件验证：使用同一世界逻辑时刻的双方姿态、装备、Buff、攻击实例、Contact/WeaponContact事实。方向不满足、时间不满足、能力不匹配或资源不足分别记录原因；失败时允许按既定仲裁尝试其他能力。
4. 结果：交互Outcome与Quality、伤害通道残余、资源、反应、投射物操作、Token等独立。成功弹反不等于HP=0，也不等于攻击者被打断。

## 3. 数据归属

- AD / Attack Volume / ContactGroup：攻击语义标签、伤害包、可反制规则及攻击侧结果限制。相同几何可复用不同攻击规则，独立投射物继承生成时明确冻结的攻击配置。
- AD / Defense：Guard、Deflect、Perfect、Counter等能力窗口与方向配置；同一动作可拥有多个能力。Perfect默认是Deflect的质量，不重复处理同一个攻击机会。
- Equipment / Status：装备、附魔提供能力或受约束的响应修饰。附魔作用于实际执行防御的武器，不是全角色永久无敌。通过来源ID及失效时间管理，不修改原始SO。
- Combat Resolver：匹配、效果计划、事务提交与结果发布。HitRegistry保持第05章规则，成功弹反削血也只消费一次额度。
- Projectile：接收Destroy/Reflect/Absorb/Continue请求，负责归属和运动变更。普通弹反不默认将投射物反射回敌人。Reflect建立新的攻击身份/作用域或明确重置策略，防止重复命中和无限反射。

## 4. 攻击方向独立配置

Guard Arc不是碰撞体。方向规则属于具体防御能力，可按攻击标签覆盖，而非全角色共用一个角度。

- Default melee: FacingCone 120°；Projectile.Basic: Omnidirectional；ShieldPhysical: 需要真实防御代理拦截；Sweep: 普通Deflect拒绝。
- 方向来源：AttackerOrigin、IncomingVelocity（负速度方向）、WaveOrigin、ContactNormal（仅可信时）、ExplicitDirection；根据攻击定义选择。默认水平投影；投影退化或来源缺失时显式Fallback，不隐式允许所有攻击。
- 角度为总开角，半角用于点乘。360°直接允许方向条件；仍需要其他资格。武器几何拦截不被全向逻辑规则自动取代。
- 如需转身反馈，结果发布后由表现/动作系统请求转身，不应先旋转角色再用新朝向验证同一次攻击。

## 5. 伤害通道与条件效果

DamagePacket使用稳定的DamageChannel ID（例如Physical、Spirit、Fire），分别计算残余比例。状态累积、架势、GuardCost、Knockback、Reaction另有独立效果字段。避免把所有效果当HP倍率。

示例：普通弹刀对Physical剩余0%，Spirit剩余20%；武器附有Blessing.Spirit且成功弹刀时将Spirit剩余改为0%。对普通受击不适用。数字是假设。若基础伤害Physical=80，Spirit=40，则普通受击120、普通完美弹刀8、对应附魔完美弹刀0。架势等独立计算。

若某攻击的特殊灵体伤害不可被普通附魔消除，应通过攻击规则限制该修饰适用范围，而非根据技能名称写分支。

## 6. 规则匹配与冲突

采用有限的强类型条件集合（攻击标签、方法、质量、武器/装备标签、状态标签、方向、资源、接触种类），支持All/Any/None，首版不做任意脚本表达式。

- DefenseMethod是稳定注册ID或核心枚举+扩展ID；标签描述分类而非承担执行行为。具体机制的状态由相应系统拥有。
- 方向/资格等排他配置：每个槽位按显式优先级选定规则；同优先级冲突报错；基础预设必须明确。效果通道按明确阶段执行；Set、Multiply、Add的顺序和上下限固定。禁止不透明的任意优先级叠加。
- 攻击侧确定允许的方法及不可化解限制，防御侧选择具体响应，装备/状态只能在授权范围内修饰。若同一属性存在多个Set规则则验证冲突；不要按Inspector排列偶然决定。
- 规则求值只读，无实际扣血、生成对象和切动作；返回ResolutionPlan，统一提交；预览使用相同规则但独立沙箱。

## 7. 编辑器及测试

Attack Volume / ContactGroup Inspector：Attack Tags、Allowed Defense Methods、Conditional Requirements、Damage Packet、Outcome Constraints、Projectile Response Permissions。
Defense页：Capability、Effective Window、Direction Overrides、Spatial Mode、Accepted Attack Tags、Outcome Profile；Common只读摘要。装备/状态资产：Conditional Defense Modifiers。共享60 FPS参考、Frame/ms/NT时间尺及固定世界XYZ空间编辑。

新增Defense Compatibility Lab：攻击预设、攻防双方、来袭角度、时间、武器附魔、资源、接触类型；逐条显示资格、实际窗口、方向、匹配规则ID、伤害通道、结果、反应、Token。只读规则追踪与跳转原始资源。不能把派生结果存成重复权威数据。

## 8. 实施顺序与边界

- P1: 常规方向、时机、AttackInteractionProfile方法矩阵、伤害通道响应、结果结构。
- P2: 装备/状态条件修饰、优先级验证、预设与规则调试、反射等现有子系统操作。
- P3: C#注册ID的特殊Resolver/Handler。仅用于新增行为流程或状态机（识破踩武器、雷电奉还式接收储存释放、持续拼刀、复杂双角色对齐等）；核心仍走统一仲裁/提交/事件链，禁止直接绕过HitRegistry和Scheduler。
- 验收：下段完美时机仍拒绝；危险突刺格挡拒绝但弹反通过；投射物背后全向通过而近战背后拒绝；普通完美弹反可有残伤；附魔只消除对应通道；附魔过期及换武器正确；同一攻击多个代理只结算一次；连续弹反成功按既有策略重置；多次真实攻击机会分别结算；无方向数据时按明确降级规则处理；预览与运行时规则一致；规则冲突可诊断。

## 9. 决议

DF-17 攻击可反制资格与结果效果分离。DF-18 方向按防御能力和攻击类别匹配。DF-19 成功弹反与零伤害无必然关系。DF-20 支持条件化伤害通道与独立资源/反应效果。DF-21 装备和状态以有来源的修饰贡献参与，不修改SO。DF-22 规则冲突显式诊断。DF-23 常见差异配置化，新流程C#扩展。DF-24 所有结果统一提交及Trace。
