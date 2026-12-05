# 06.2 AD 攻击侧反制配置与结果派生

> 状态：设计草案，未在 Unity 工程编译验证。补充 06、06.1；不改变 ADTL 的唯一 Action NT 权威。

## 1. 数据归属

玩家与敌人均使用 ActionDefinition (AD) 作为动作单位。攻击侧权威配置位置为 AD > Timeline > Attack Volume > Contact Groups > Interaction Profile。Window/Spawn 引用 ContactGroup；几何 Definition 可复用，不保存反制权限。AD 可提供默认 Profile，Group 可继承或显式覆盖；禁止重复存储可独立修改的同一规则。Common/Tags & Rules 可提供只读摘要和跳转。Defense 专项页只编辑当前动作作为防御方提供的能力。

## 2. 攻击侧配置

- Permissions：Guard、Parry、IFrame、Clash、注册的特殊反制方法，各自 Allowed/Denied/Conditional。IFrame 权限不限制空间躲避。
- Responses：OnBlocked、OnParried、OnEvaded、OnClashed 等；未配置时走共享预设。普通和精准弹反可有不同响应。
- OnParried：伤害通道残余约束、攻击者架势/资源效果、当前攻击机会抑制范围、动作反应请求、FollowUpToken、表现配置引用。
- 攻击者 Reaction：Continue、RequestInterrupt、RequestReactionAction（引用另一个 AD）；条件可包括连续被弹反次数或架势达到阈值。具体硬直和霸体仲裁由后续 Reaction 系统负责，不能绕过 Scheduler。
- 抑制范围：默认仅当前目标的命中机会；可选整个当前 Group activation、当前动作或明确的生成物实例。独立生成物不随动作取消而默认销毁。
- 触发粒度：PerResolvedHit、OncePerOpportunity、OncePerAction 等按效果独立配置。多个玩家同时弹反不得重复请求同一动作切换；同一结果不得重复提交。

## 3. 示例（非原作参数）

```yaml
ContactGroup: G_HeavySlash
InteractionProfile:
  Guard: Allowed
  Parry: Allowed
  IFrame: Allowed
  Clash: Denied
  OnParried:
    ConsumeHitQuota: true
    Suppression: CurrentTargetOpportunity
    AttackerPostureDamage: 25
    Reaction:
      Default: Continue
      Rules:
        - If: AttackerPostureBrokenAfterCommit
          RequestAction: AD_PostureBreak
    DamageResponse:
      PhysicalResidual: 0
      SpiritResidual: 0.20
      AllowSpiritMitigation: true
    FollowUp: None
```

防御方武器附魔可在允许的范围内将 Spirit 残余降为 0，不可无条件覆盖攻击侧硬性 Denied。攻击侧残余约束与防御侧基础减免的合成需定义唯一契约，区分默认值、最低残余和可修饰残余；不重复乘算或隐式覆盖。例中 0.20 为可修饰的响应默认值。

## 4. 运行时流程

ContactCandidate -> Group/HitRegistry -> Attack Interaction Profile + DefenseSnapshot -> Compatibility -> ResolutionPlan -> Commit/Registry -> HitResult -> Reaction/Scheduler/AI/Feedback。以接触的共同世界时间读取双方 NT、姿态和状态。攻击方 AD 提供反制许可及响应策略；防御方 DefenseCapability 提供实际能力；附魔/状态参与允许的修饰。成功弹反不等于零 HP 损失，也不等于攻击者动作中断。

同一时间桶内先收集候选、按确定的仲裁策略处理；较晚相击不得撤销较早已提交命中。打断后尚未发生的动作绑定攻击和 NT Event 停止；独立 Spawn 依自己的生命周期继续，除非明确配置停止。已提交结果不可撤销。任何动作请求应包含来源实例和目标作用域，避免旧事件影响新动作。

## 5. 编辑器

Attack Volume 中选中 Group 后 Inspector 展示 Interaction / On Blocked / On Parried / On Evaded / On Clashed。提供 preset、继承来源、覆盖标记、响应条件、结果预览与跳转 AD。Common 可展示只读摘要。Defense 页仅管理己方 Guard/Parry/IFrame/Clash 能力窗口。所有页共享 NT，60 FPS 编辑参考，Frame/ms/NT 同显，完整三维线框与世界 XYZ Move 保持不变。

## 6. 扩展边界

已有反制权限、残余伤害、架势变化、反应 AD、派生 Token、反射等通过强类型配置；引入新生命周期或多实体协作的机制（持续兵刃相持、雷电奉还等）通过注册 C# 模块提供可配置参数，不为每个敌人招式写独立处理器。

## 7. 验收

1. 同一 AD 的普通斩、下段、重斩有不同反制规则。
2. 同组多个几何体不会重复触发反应或扣血。
3. 弹反第一刀不打断后续连击；指定末刀可请求畏缩 AD。
4. 普通防御能力无法覆盖 Denied；允许的附魔只修饰匹配通道。
5. 单目标弹反默认不抹去其他目标的攻击机会；全组抑制必须显式配置。
6. 反应 AD 被 Scheduler 拒绝时可追踪原因，不伪造已执行结果。
7. 打断前后 NT Event 与独立生成物的生命周期正确。
8. Debug 显示规则来源、权限匹配、结果与反应请求/接纳结果。

待验证：伤害修饰组合、同时间桶仲裁、姿态资源阈值与 Scheduler 实际 API；首版配置默认值为建议而非已实现功能。
