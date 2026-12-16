# LMX-04　一次切换需要解析哪些规则

同一段 Run 从 Walk 平滑接入，换成 HeavyStop 却从错误的一只脚迈出。目标素材没变，来源身份和入口要求变了。LMX-03 决定哪些时间具有相同语义，本章把这些信息交给一次可追溯的过渡解析。

## 证据范围

[LMX.md](../../Original/LMX.md#L3228-L4505) 第 3228–4505 行 · HISTORICAL · 可见正文，未恢复交互组件。2026-12-16 按问题与依赖重编，公式符号以本章定义为准。示例仅作计算说明。

## 机制与边界

要把当前权重 $w_0$ 变到 1，固定秒数用 $w=w_0+(1-w_0)F(t/T)$，恒定线性权重速率用 $w=\min(1,w_0+t/T)$。$w_0=0.7,T=120$ ms，两者完成分别用 120 和 36 ms。目标归一化时长依赖有效区间与倍率，动态变速时须约定是起始快照还是随时调整。HitStop 前明确淡变使用游戏秒、动作秒或独立表现秒。

在原稿 3481–3528，进度 25% 时线性、平方 Ease In、二次 Ease Out、SmoothStep、SmootherStep 各得 25%、6.25%、43.75%、15.625%、10.35% 左右。端点权重导数为零无法保证任意中断处的骨骼速度连续。

## 技术路线与取舍

1800 种素材排除自连接仍有 3,238,200 个有向组合。先用默认规则与目标配置，小部分按来源和目标语义匹配，再设精确组合和显式请求覆盖。A→B 可不同于 B→A。按优先级、具体程度和显式冲突策略解析，同级冲突报告并退到无歧义规则。整条覆盖会意外抹掉已有入口，字段级覆盖应有存在标记，显式零秒必须有效。最后重新校验组合，非法入口不得覆盖外部动作时间。

原稿 3768–3826 的 HeavyStop_01→RunForward_02 从 120 ms 默认到 110 ms 目标、100 ms 运动组、90 ms 接触入口。精确组合改为 180 ms 和 0.25 固定偏移。3565 将 FixedOffset 定义为素材或片段进度，例中未指明 0.25 属于 Clip 还是 Segment 域。裁剪后两者常不重合，恢复配置时要指明参考区间。

## 数据与执行顺序

先由外部批准切换，再按素材、播放定义、语义和实例代次解析。入口从区间起点、固定偏移、继续、同步相位、接触或有限姿态候选选取。旧来源可继续采样、冻结或跟随外部时钟，已退出的玩法事件不能随残留权重再发。遮罩定义允许影响哪些骨骼，Blend Profile 单独描述各骨骼变化速率。下列历史接口展示字段分工，尚需校验时间域和缺省值。

原稿第 4014–4024 行的候选 C# 示例，需结合上下文，未作为生产接口核定。

```csharp
[Serializable]
public struct TransitionSettings
{
    public FadeSettings Fade;
    public EntrySettings Entry;
    public SyncSettings Synchronization;
    public RestartSettings Restart;
    public SourceTimeSettings SourceTime;
}
```

原稿第 4028–4041 行的候选 C# 示例，需结合上下文，未作为生产接口核定。

```csharp
[Serializable]
public sealed class TransitionRule
{
    public TransitionRuleId Id;

    public TransitionSelector Source;
    public TransitionSelector Target;

    public int Priority;

    public TransitionOverrides Overrides;
}
```

原稿第 4045–4053 行的候选 C# 示例，需结合上下文，未作为生产接口核定。

```csharp
public interface ITransitionResolver
{
    bool TryResolve(
        in TransitionContext context,
        in PlaybackRequest request,
        out ResolvedTransitionPlan plan);
}
```

## 工程对照

当前 `ClipPlayback.cs` 168–259 提供姿态交接，`CharacterActionPlayer.ConfigureTransitions` 55 行起提供进出与取消配置。这些入口可以先接受外部解析结果，不能据此推断已具备完整规则库。

源码定位采用 [工程盘点](../06_Engineering_Audit/Capability_Inventory.md) 的版本，历史回放与本轮验收分列。

## 策划制作与排查

固定同一骨架，给轻型剑士、重甲骑士、高速忍者试配移动/攻击淡变 100/80、160/120、70/50 ms。前两者试 SmoothStep，后者试 Ease Out。检查精确规则关闭后的字段来源和中断姿态。硬直仍由 ADS 设定。

### DCS-LMX04 制作能力

|局部编号|策划操作|要解决的问题|原行|
|---|---|---|---:|
|DC01|为不同动画组合设置过渡时间|所有动作共用固定 CrossFade|4225|
|DC02|配置不同的淡变曲线|过渡响应与视觉风格不可调|4226|
|DC03|指定目标动画合法入口|每次都从第0秒开始|4227|
|DC04|设置步态相位交接|走跑切换时腿部跳变|4228|
|DC05|配置同动作重播方式|连续攻击突然跳回初始姿态|4229|
|DC06|配置旧动画退出策略|收势中断时姿态异常|4230|
|DC07|为整类动作建立通用规则|动画数量增长导致配置爆炸|4231|
|DC08|对少数动画组合精确覆盖|特殊衔接无法单独调整|4232|
|DC09|复用共享过渡配置|多角色重复制作|4233|
|DC10|检查过渡规则来源|不知道哪个参数实际生效|4234|
|DC11|可视化比较不同衔接方案|只能进入游戏反复试错|4235|
|DC12|让战斗、移动、装备共用过渡底层|多系统重复开发动画播放器|4236|

## 实验与验收

把默认值、语义命中、冲突、最终配置和过渡曲线随播放实例导出。重点复验同一 Clip 用不同区间、同操作重播以及切换途中再切换。

以下沿用原编号，在本章内定位。状态均为 **NotRun**，表中列出预期和观察点。

|编号|复验项目|原行|
|---|---|---:|
|TR-AT01|默认回退。不存在专用规则时仍可正常播放。|4263|
|TR-AT02|精确组合。A→B与B→A允许使用不同配置。|4267|
|TR-AT03|身份区分。同一Clip的不同播放定义可以匹配不同规则。|4271|
|TR-AT04|稀疏匹配。语义规则可以覆盖多个动画素材。|4275|
|TR-AT05|冲突处理。相同优先级的冲突规则产生明确诊断。|4279|
|TR-AT06|字段覆盖。单独修改时长不影响未覆盖的入口及曲线。|4283|
|TR-AT07|淡变曲线。曲线端点合法，普通混合权重非负且归一。|4287|
|TR-AT08|入口时间。正确区分素材、片段、相位及动作时间。|4291|
|TR-AT09|重复请求。持续请求同一个目标不会无意义重启。|4295|
|TR-AT10|过渡中断。从当前有效混合结果交接到新目标。|4299|
|TR-AT11|动作隔离。视觉淡出的旧攻击不继续拥有Gameplay事件权威。|4303|
|TR-AT12|遮罩协作。测试移动过渡过程中启动和退出上半身攻击。|4307|
|TR-AT13|性能测试。大量规则与高频切换不产生无控制的节点增长。|4311|
|TR-AT14|策划验收。无需修改C#，配置三类动作的通用规则和特例覆盖。|4315|

## 决议与下一问题

[候选决议 LMX-R127–156](../05_Decisions/LMX_Decision_Ledger.md) · [REF-LMX-04](../04_References/Reference_Links.md#ref-lmx-04)

一个规则只能描述怎样过渡。要在连续改目标时保证图不泄漏，还要追踪每次实际播放的寿命。

[LMX-03 同一相位，为什么要采不同的帧](LMX-03_Time_Gait_Sync.md)　[卷目录](README.md)　[LMX-05 中断、重播与图的寿命](LMX-05_Interruption_Lifecycle.md)
