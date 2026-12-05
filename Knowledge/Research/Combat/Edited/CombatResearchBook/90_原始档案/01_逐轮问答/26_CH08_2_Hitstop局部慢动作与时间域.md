# 26 · CH08_2_Hitstop局部慢动作与时间域

> 归档状态：原始技术文档完整附录 + 问答整理。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

继续主线

## AI 回答整理

相机已独立，继续 08.2。Hitstop 控制时间推进，Hitstun 控制行动资格；普通局部卡肉不使用全局 Time.timeScale=0。建立 Real/Host、Session、CombatWorld、Actor、Action、Object、Presentation、Audio、Preview 时间域，明确父子缩放与到期时钟。冻结效果的计时不能被自身冻结。60FPS 是编辑参考，6f=100ms，不等待六次 Update。

HitstopProfile 位于 ContactGroup/Feedback；支持 AttackerOnly/DefenderOnly/Symmetric/Asymmetric/Global/Freeze+Recovery。以攻击者4f、受击者6f、恢复从0.35到1用6f为例，后者等效损失7.95f=132.5ms。取最强 envelope 或 ExtendMax，独立 Handle；结果 ID 去重与多目标表现合并独立。示例预算 MaxContinuousFreeze8f、MinimumRecovery4f、BudgetWindow60f、MaxFreezeInWindow12f，待实测。

真实命中→提交→Scheduler/Reaction→求值冲击姿态→TimeEffectRequest。KV 手动 Evaluate 增量或绝对采样二选一，禁止双推进。Motion 累计位移在 NT 停止时无增量，KCC 安全维护、移动平台、外部推力与重力单独策略。冻结不关闭/重新激活攻击窗口、不重置 HitRegistry；新目标接触 Allow/Suspend 待实验。无敌/弹反/霸体仍按 NT 与次数资格处理，不能无限弹反。

输入采集/缓存/执行分离，行动机会年龄 + 会话最大年龄；相机反馈、粒子、音效有独立时钟。CameraFeedbackRequest 不直接修改 Main Camera。时间效果服务拥有独立 Handle/ExpiryClock，释放自己的效果而不是重设为1。ADTL Authoring 维持原动作轴，InteractionPreview/RuntimeTrace 记录世界时间和不同 Actor NT，Seek 需要重建时间效果。HitstopLab 与 TimeDomainDebugger、HS-01–14 详细见原文；HTML 实验为单文件数学模拟，不是 Unity 实机。

## 本轮实验原件

[ARPG_Hitstop_Lab.html](../04_交互实验/ARPG_Hitstop_Lab.html) — 原始单文件交互实验，保留原样。

下一章预告：08.3 闪白、材质反馈与 Shader 表现系统；截至本次归档尚未开始。

---

## 当时生成的技术文档（完整内容）

独立原文件：[ ARPG_Combat_08_2_Hitstop_Time_Domains.md ](../02_原始技术文档/ARPG_Combat_08_2_Hitstop_Time_Domains.md)。以下为该文件原有 Markdown 文本，不是聊天气泡逐字副本；内部研究链接与设计草案状态按原文保留，本次未重新核验。

# ARPG Combat 08.2 — Hitstop、局部慢动作与时间域管理

状态：设计提案，未在 Unity 工程编译或实测。延续 CH01–07、CH06.1/06.2、CH08.0。相机实现已独立至 CAM 主线；本文只规定请求契约。

## 1. 研究依据与范围
- PlayStation 官方博客的开发者分析描述 God of War 2018 将目标切至初始受击姿态并短暂保持双方姿态：https://blog.playstation.com/2022/10/04/game-developers-explain-what-makes-god-of-war-2018s-combat-tick/
- Dead Cells 开发者早期访谈描述暴击的一帧冻结、短暂减速、血液粒子与专用音效：https://www.gamedeveloper.com/design/designing-each-of-the-50-weapons-in-i-dead-cells-i-to-feel-distinctive
- 不把上述描述转换成未经验证的商业游戏精确参数；只狼和忍龙4作为高频攻防节奏实验对象，未独立测量。
- Unity 6.7 时间管理：https://docs.unity.com/en-us/engine/6000.7/manual/scripting/managing-time-and-frame-rate/time-handling-variations
- Unity timeScale：https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/time/timescale （零值停止常规 FixedUpdate 与 WaitForSeconds）
- DirectorUpdateMode：https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/playables/directorupdatemode
- ParticleSystem.MainModule.useUnscaledTime：https://docs.unity3d.com/ScriptReference/ParticleSystem.MainModule-useUnscaledTime.html
- Input System 更新模式参考（旧包版本，目标安装版本待验证）：https://docs.unity3d.com/Packages/com.unity.inputsystem@1.4/api/UnityEngine.InputSystem.InputSettings.UpdateMode.html

## 2. 不变量
1. Hitstop 控制时间；Hitstun 控制行动资格；Armor 控制反应准入；互不等价。
2. ADTL 仍只有 Action NT 权威；一个 ActionInstance 一个 ActionClock；KV clip NT 通过 TimeMapper 获得。
3. 60 FPS 为编辑参考；Frame/ms/NT 同时显示。6f=100ms（参考帧），不等待六个渲染 Update。Combat Tick 可先实验 60Hz，渲染 30/60/120 Hz 独立。
4. Hitstop 默认由已提交 HitResult 或 WeaponInteractionResult 触发，不由原始 Collider、NT Marker 假造命中。纯演出停顿可由单独的 NT Event 请求，区分来源。
5. 时间域变化不能回溯已提交结果，不能重复执行 NT Event，不能自动重置 HitRegistry，不能用冻结替代无敌。

## 3. 时间域
Host/Real（单调宿主时钟）→ Session（排除菜单/失焦暂停）→ Combat World（世界慢动作）→ Actor（局部冻结）→ Action（动作速度）；独立 Object/Status 可选明确父域；Presentation、Audio、Input、Preview 各自明确时钟。Host/Session 不等于墙上日历时间。
- deltaWorld=deltaSession*worldScale；deltaActor=deltaWorld*actorScale；deltaAction=deltaActor*actionScale；NT=actionElapsed/baseDuration。
- 事件内部以 double 时间和稳定 ID 管理，输入帧数可转换为秒；固定逻辑步用整数 tick index，子步使用时间偏移。不要同时乘 Unity timeScale 与自研 worldScale 造成二次缩放。
- 初期保持 Unity timeScale=1，局部冻结由统一服务求值；全局暂停/慢动作由同一管理器协调。若以后引入 Unity 全局 timeScale，明确物理、计时、粒子和输入桥接，不允许分散脚本写入。FixedUpdate 不适合作为 timeScale=0 时的唯一恢复机制。
- 冻结持续时间必须使用不会被自身冻结的父域：Actor Hitstop 可选 Combat World 或 Session；建议普通卡肉用 Session（菜单暂停时也暂停），全局效果过期亦用 Session；不能用被冻结的 ActionTime 倒计时。全局菜单暂停为更高层门控，不可由一次 Hitstop 结束解除。
- 独立的时钟并非任意修改时间：中央 TimeCoordinator 发放 TimeSample，单一推进权威。

## 4. HitstopProfile
可内联或共享 SO，按需复用，禁止每个 Marker 强制建立 SO。由 ContactGroup 的 Feedback Profile 引用，按 HitOutcome、Quality、Impact、材质/目标类型匹配；默认按 committed result，不按原始 ContactCandidate。OnParried/OnClashed 可使用专用预设。防御者可提供响应修饰（霸体可能减少视觉停顿、非免疫）。

```yaml
id: HS_Heavy
trigger: CommittedHitResult
outcome: Landed
scope: Participants
expiryClock: Session
attacker: { freezeFrames: 4, recoveryFrames: 0 }
defender: { freezeFrames: 6, recoveryFrames: 6, recoveryStartScale: 0.35, curve: Linear }
posePolicy: AcceptedReactionInitialPose
contactPolicy: KeepEligibleForOtherSources
merge: StrongestEnvelope
maxDurationPerBurstFrames: 8
sourceDedup: ResultId
```
示例而非默认标准。4f=66.67ms,6f=100ms；线性恢复从 0.35 到 1 的平均倍率 0.675。冻结+恢复的额外延迟为 F+R*(1-s0)/2（单位相同），此例防御方 7.95f 等效延迟。该式仅适用单一线性包络且基线倍率为1，无重叠/全局缩放。恢复时间取父域，不取 Action NT。

可用类型：AttackerOnly、DefenderOnly、Both、Asymmetric、Global、FreezeThenRecover、SlowOnly。局部时间冻结改变真实动作时序与攻防优势；纯 PoseHold 可选择表现层但不得让逻辑武器与画面严重偏离。

## 5. 冻结姿态与时间切分
- 当前时间桶先生成候选，结算并提交 HP/资源、Registry、Reaction/Scheduler；在已定义的仲裁协议内完成旧实例清理、新实例 NT=0 进入。若 Reaction AD 被拒绝，不强行播放其姿态。
- 新 Reaction AD 初始姿态可按 KV 过渡策略求值；普通默认保留已接纳的姿态，特殊可制作初始冲击 pose。不能跳过动作 NT 的事件/位移来伪造先前逻辑；纯表现 pose offset 必须明确不驱动逻辑代理或以实际姿态更新代理。
- 冻结从接触提交时间或已明确的时间桶边界生效。若接触有精确可信 TOI，切分当前步；否则采用明确的离散桶边界，记录精度。不要回写同一桶中已提交结果。
- Freeze：Action NT、KV 逻辑动画及绑定 Motion 曲线停止；子步仍可比较未冻结目标/外部运动。Resume：从当前逻辑状态继续，而非补算被冻结时间；到期发生在步中则切分。
- 采用 PlayableGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual) 及 Evaluate(deltaAction) 作为候选桥接；若 KV 已绝对采样，则由 ActionClock 映射并求值，不额外用 delta 重复推进。Evaluate(0) 可用于特定 pose 求值但需实测 mixer、PlayableBehaviour、动画事件、IK、根运动。冻结期间不反复派发进入事件。
- Motion 仍使用累计 C(u1)-C(u0)，冻结时 u1=u0，无增量；不要重置曲线起点或恢复后追补。KCC 仍处理必要的碰撞、支撑平台、外力（独立策略）。当前实现建议停止主动/反应运动，平台携带与安全解穿透可继续；重力/外部推移须显式配置。禁止直接 Transform 移动绕开 KCC。

## 6. 攻击、防御与登记契约
- 窗口 [start,end) 在 NT 冻结时保持原始有效状态；默认冻结角色的动作绑定攻击仍可对移动进入的合法新目标产生接触，但已有攻击机会/目标按 HitRegistry 去重；是否允许新目标为显式策略（AllowNewContact / SuspendOutgoing），第一版试验两者。Suspend 不关闭/重开窗口，不刷新 activation ID；恢复后检查初始重叠。
- 不能因为攻击者不动就跳过所有查询：目标可能向其移动；第04章同步历史仍适用。两边都静止时可缓存几何事实，但不得跳过世界时域脉冲、状态变化或合法重试。
- 无敌/弹反/霸体窗口默认随所属 Action NT 停止，不自动赋予额外免疫。局部冻结延长其世界时间覆盖，须测试高频弹反与第三方介入；可加世界机会次数限制、禁止新防御机会等策略，不能隐式修改原始 NT。
- DoT / Pulse / cooldown 按已有明确时钟推进；Actor freeze 不必冻结独立区域或状态。若 ScheduledPulse 属于 WorldTime，继续其机会；若属于 ActionTime，则暂停。不能按渲染 Update 生成 pulse。
- 命中额度记录在发布结果前完成；feedback 对 ResultId 幂等。多攻击盒接触不产生多个停顿；多目标同一攻击机会合并攻击者停顿，受击者各自处理；同一时间桶先收集再统一应用，不因枚举顺序改变结果。

## 7. 叠加与防止永久卡肉
每个 TimeEffect 实例包含 handle、source result/opportunity、target generation、scope、envelope、start/end、expiry domain、priority、cancel policy。服务返回 handle，释放只影响自身；不直接写回 scale=1。
- 默认候选：同一类局部 Hitstop 用最小倍率包络（最强约束）；相同时间开始、纯冻结 3f+5f 等于5f而非8f。后到达请求可以延长绝对截止时间，但不得无界延长。
- 区分 Replace / ExtendMax / AddCapped / IgnoreWhileActive / StrongestEnvelope；不能混淆刷新与延长。纯冻结推荐 ExtendMax 或最小包络；恢复包络重叠需要逐段求值，不能简单用剩余帧最大值替代。
- 连续命中：按连续冻结 burst 的开始时刻设绝对上限，达到上限后最小恢复推进间隔；并可配置预算窗口（例如最近 60f 内冻结最多 12f，实验值），超出可降级至非时间反馈。慢动作积分损失可纳入单独预算。必须验证连段节奏，不将保护作为所有敌人的强制常量。
- 同时存在菜单暂停、剧情冻结、状态减速、Hitstop 时按类别组合：世界层乘积，局部 Hitstop 最强包络，状态慢速层再乘；同类排他请求由明确优先级/规则选取。死亡/销毁/换角/场景卸载清理句柄；是否随来源动作取消而结束由生命周期策略决定，已提交的默认短反馈可独立存活。

## 8. Input、AI、Camera、VFX、SFX、UI
- InputReader 继续采集边沿、时间戳和序列号；InputBuffer 可用 Actor opportunity age + Session 最大保留时间（防止极长暂停后执行过期操作）；菜单暂停禁用战斗输入，恢复时按策略丢弃。冻结期间是否允许转向、切换目标、取消或执行新 AD 由 Scheduler 明确决定，默认缓冲不执行；不能自动获得新防御窗口。
- AI 可继续感知并缓存上下文，动作执行受同样局部时钟/准入门控；世界时间的 Token 可能在冻结期间过期，需明确 domain（默认连招/反击机会用参与者行动机会时间，设置实际保留上限）。
- Camera Request：sourceResultId、impactPoint/direction（可选）、profileId、intensity、presentationClock、local player relevance、merge key。CAM 主线实现 impulse、FOV、framing；不从震动姿态反推攻击方向。默认相机反馈继续，基础跟随读取实际KCC/渲染锚点。相机响应独立于物理时间。
- VFX：命中火花可以继续，绑定刀光可随 Actor 暂停；ParticleSystem useUnscaledTime 只忽略 Unity timeScale，不自动理解自研角色时间。局部模拟暂停/推进通过适配器验证，Trail 与 GPU VFX 单独测试。
- SFX：命中音播放；不能假设 timeScale 自动改变所有音频播放速度，音频 DSP 独立管理。不要普通 Hitstop 使用 AudioListener.pause。若要音频减速或 ducking，显式请求音频系统。
- UI：伤害跳字、生命条动画可独立推进，读真实已提交资源。用户关闭相机震动/闪白不能影响真实战斗时间；若提供减少卡肉选项，须先区分纯视觉与实际玩法时间变化。

## 9. ADTL / 编辑器归属
AD→Timeline→Attack Volume→ContactGroup→Feedback Profile→Hitstop（结果驱动，非预定攻击时间）。可引用 shared preset 与局部 override；OnParried 等匹配特定结果。Common NT Event→TimeEffectRequest 可制作独立演出冻结/慢动作，明确是演出，不冒充命中。Defense 不另存第二套同义时间参数；防御能力可以选择其结果反馈预设或贡献修饰器。优先保留现有 Common/Attack Volume/Defense/VFX/SFX；Feedback 专项工作区是否晋升待 08.8/08.9。
- Preview 使用共同 PreviewClock，结果注入在明确的 sandbox world time；Action NT 因冻结出现平台，不能只用 NT 区分停顿中的多个时刻。提供 dual ruler: World/Session time vs selected Action NT；切换标签不改变权威。
- Scrub 重建 TimeEffect 状态、历史事件与已注入结果；正向预览与 Seek 一致；不触发真实伤害、音频副作用或场景状态。非可逆历史用 replay/checkpoint。普通编辑 AD 时可禁用命中停顿，仅在 Interaction Preview 启用。
- Debug：World tick、Actor/Action elapsed、NT before/after、scale contributors、expiry clock、剩余时长、source result、合并原因、冻结预算、压制原因、实际接纳 pose、输入缓存及第三方接触轨迹。

## 10. Runtime 接口草案
```csharp
public enum TimeScope { Actor, Participants, CombatWorld, Presentation }
public enum ExpiryClock { Session, CombatWorld }
public enum MergeMode { StrongestEnvelope, ExtendMax, IgnoreWhileActive, AddCapped, Replace }
public struct TimeEffectRequest {
    public ulong sourceResultId;
    public ulong opportunityId;
    public ulong targetEntityGenerationKey;
    public TimeScope scope;
    public ExpiryClock expiryClock;
    public double freezeSeconds, recoverySeconds;
    public float recoveryStartScale;
    public MergeMode merge;
    public int priority;
}
// 概念接口，未绑定实际项目 ID、容器或曲线资产
public interface ICombatTimeService {
    ulong Request(in TimeEffectRequest request);
    void Release(ulong handle);
    float GetEffectiveActorScale(ulong entityGenerationKey);
}
```
集中求值、句柄生命周期、时间采样/边界拆分由具体 coordinator 实现；禁止各系统自行累计 clock。MonoBehaviour Update 驱动会话时间采集，固定步 accumulator 上限、过载诊断、暂停与恢复清理策略需要实验。FixedUpdate 与自研 tick 不重复执行逻辑。

## 11. 实验计划与初始参数
轻击 1–2f、普通 2–4f、重击 4–6f、特殊终结 6–10f 为起始 A/B 候选，不是原作参数。高速弹反先短停顿或无停顿，测试连续三次不同间隔输入；重击测试冻结姿态与恢复曲线。对照组关闭卡肉，保持 VFX/SFX/动画/相机不变；再进行逐项组合。
- M1: 单角色/双方/非对称、全局；60参考帧转ms；30/60/120渲染下同逻辑结果；步内到期。
- M2: KV/Motion/KCC一致；冻结前后位移连续；初始受击姿态；平台与外部推动；不重复Marker。
- M3: 已命中目标不重复；第三方进入冻结攻击范围；冻结防御窗口；独立投射物/区域/DoT；同时攻防结算。
- M4: 多攻击盒、多目标、多结果合并；重叠请求取消；连续冻结预算；菜单暂停/死亡/池化清理；世界慢动作嵌套。
- M5: InputBuffer、成功弹反重置、派生Token过期；相机继续、命中音正常、刀光冻结策略；Seek重建；完整Debug trace。
- 测量：累计冻结时间/积分时间损失、输入至合法动作开始延迟、帧率、逻辑耗时 P50/P95/P99、GC、活跃时间效果数量、连续攻击吞吐、主观冲击与可读性评分。先正确性再优化。

## 12. 阶段性决议
HS-01 Hitstop/Hitstun分离；HS-02 60参考帧与逻辑/渲染区分；HS-03 统一时间域；HS-04 由不受自身冻结的时钟到期；HS-05 局部冻结优先；HS-06 Action NT 不推进时 KV/Motion一致；HS-07 已提交结果触发且幂等；HS-08 保留真实接触与登记身份；HS-09 时间效果句柄与显式合并；HS-10 连续冻结预算；HS-11 输入采集与执行分离；HS-12 相机等反馈独立请求；HS-13 ADTL ContactGroup 引用反馈配置；HS-14 双时间坐标预览与诊断。

未决：Unity实际6.7包与KV实现、KCC支持平台/外力细节、真实接触精度、默认对第三方接触的抑制策略、冻结到期时钟选型、连段预算、同桶仲裁、局部粒子控制、是否晋升Feedback标签。均需通过独立 HitstopLab 验证。
下一专题：08.3 Hit Flash 与材质反馈系统（URP、闪白、Emission、局部受击、高亮、材质所有权与性能）。

