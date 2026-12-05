---
uid: "KV-QA-016"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 7969
source_line_end: 8558
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-016 · 对外暴露的api先确定设计思路，具体字段还有后期真正开发时做微调

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：7969–8558。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：对外暴露的api先确定设计思路，具体字段还有后期真正开发时做微调

另外精讲一下以unity的CS物理系统为碰撞检测基础，此时KCC的职责该做什么

MP还支持flash闪现机制，并支持叠加例如向前唯一2米，中间一米时闪现0.5米，然后继续剩下的位移和动作，tp时间点由AD的0-1 timeline中轨道编辑节点定义

如果闪现到进入墙中如何处理，如何避免角色陷入地面无线坠落

此外，是否要结合初步探讨地形mesh，就比如LOL闪现过墙和撞墙机制，就是闪现或位移落点距离墙哪边更近，就落到那边，并且唯一会稍微快一些，例如石头人大招撞向墙里，但是落点使得他落点靠近墙远点，迅速被挤出墙，挤出这个过程比较短，并且保持石头人的大招姿势，最后就形成快速的大招释放

思考了 3m 3s

### KineVance 技术专题 05：KCC、Flash 闪现与地形碰撞

延续第八轮 MotionProfile / KCC 研究 · Unity 6 PhysX · 位移仲裁 · 安全落点 · 地形穿越

先确定一个重要的架构原则：

KineVance 负责动画表现，MotionProfile 负责生成位移意图，KCC 负责决定角色最终能到达哪里。

你原来支持的 X/Y/Z 三轴位移曲线、Timeline 闪现节点、连续位移与瞬时位移叠加，都可以保留。这里不需要因为使用 Unity PhysX 而推倒重做。

不过我建议对 KCC 做一项重要升级：不再把所有运动统称为 `Move`，而是明确区分 连续运动、瞬间重定位和碰撞恢复。

### 一、先澄清：使用 Unity PhysX，KCC 还需要做什么？

Unity PhysX 已经能够提供碰撞体、碰撞查询、接触信息和穿透计算，但它并不自动知道你的角色应该怎样响应这些结果。

例如玩家希望向前移动 3 米：

* PhysX 可以告诉你前方有墙、墙在哪里、法线是什么。

* KCC 决定碰到墙后停止、沿墙滑动、尝试上台阶，还是允许技能穿越墙壁。

它们不是重复造轮子，而是上下两层。

PhysX 与 KCC 的职责划分

Gameplay + MotionProfile

希望向哪里移动、移动多少、当前允许怎样碰撞

KCC — 运动决策层

Sweep / Slide / Step / Ground / Teleport / Recovery

Unity PhysX — 几何与碰撞查询

CapsuleCast · OverlapCapsule · ComputePenetration · Raycast

KCC 确定最终位置和运动状态

### 我建议 KCC 至少保留这些职责

| KCC 子模块             | 需要解决的问题            |
| ------------------- | ------------------ |
| Sweep & Slide       | 不穿墙，撞墙后沿合法方向继续运动   |
| Grounding           | 判断是否接地、地面法线、坡度是否合法 |
| Step Up / Step Down | 上楼梯、下台阶、贴地运动       |
| Depenetration       | 初始已与碰撞体重叠时恢复合法位置   |
| Motion Arbitration  | 合并普通移动、技能位移、重力、击退  |
| Teleport Resolution | 闪现落点是否合法，是否跨墙，如何调整 |
| Platform Handling   | 移动平台、动态碰撞体及平台速度    |
| Recovery & Safety   | 穿地、深度重叠、异常位置的安全恢复  |

例如 Unity 的 `Physics.CapsuleCast` 可以检测胶囊沿方向移动时会撞到什么，但官方文档明确指出：它不会检测到起始胶囊已经与其重叠的碰撞体。因此不能只依赖 CapsuleCast 实现完整 KCC。Scripting API: Physics.CapsuleCast

需要配合 `OverlapCapsule`、`ComputePenetration` 等能力。后者可以计算将两个重叠碰撞体分开的最小平移向量，而且可以在不移动实际对象的情况下，测试候选位置。Scripting API: Physics.ComputePenetration +1

### KCC 不应该负责什么？

它不应判断一个技能是否具有无敌帧，也不应自行决定闪现距离、攻速、动作取消是否合法。

这些规则应由 Gameplay 提供，KCC 只负责执行相应的运动和碰撞策略。

同样，动画层权重为 100%，不意味着它获得了角色位移控制权。这与我们之前确立的 MotionProfile 权威完全一致。

### 二、你的 Flash 设计是合理的，而且值得单独成为运动原语

你描述的例子：

> MotionProfile 向前移动 2 米，在累计移动到 1 米时闪现 0.5 米，然后继续剩余的 1 米。

这不是普通的位移曲线突然增大，而是一次明确的空间重定位事件（Spatial Relocation）。

我建议保留这个区别。

连续位移中插入一次 Flash

示意图假设没有障碍物，三段方向均向前。实际 Flash 若落点被修正，后续连续位移应从修正后的真实位置继续。

在无遮挡、方向固定时：

D_{\\text{continuous}}=2mD_{\\text{flash}}=0.5mD_{\\text{total}}=2.5m

但是这里有一个比总位移更重要的要求：

闪现后，MotionProfile 必须在新的实际位置上继续累计剩余的位移，而不是重新使用动作起点计算角色的绝对世界坐标。

否则就可能出现：

* 第 0.5 秒角色正常前移 1 米。

* Flash 将角色再向前移动 0.5 米。

* 下一帧 MotionProfile 重新计算绝对位置。

* 角色被拉回没有 Flash 的原始运动轨迹。

这就是一种典型的位移回弹错误。

### 正确的数学组织

连续位移仍按累计曲线计算：

\\Delta\\mathbf p_{\\text{MP}}
=
\\mathbf D(u_1)-\\mathbf D(u_0)

Flash 则是在明确的事件时刻附加一次空间位移：

\\Delta\\mathbf p_{\\text{flash}}
=
\\mathbf F_{\\text{requested}}

然后由 KCC 分别处理两种运动请求。

不要简单把它们先相加，再整体交给一次 CapsuleCast。

因为 Flash 允许跳过起点和终点之间的部分障碍，而普通连续移动不允许。把它们合并成同一种位移，就会丢失这种语义区别。

### 三、闪现到墙里：究竟应该落在墙的哪一边？

你描述的规则：

> 目标点落在墙内部时，判断哪一侧合法落点更近，就落到那边。

这是很有价值的方案，而且确实有《英雄联盟》中的类似表现。

这里找到了一条特别值得参考的技术资料：2019 年 10 月 15 日，Riot 游戏工程师在 Reddit 的 AMA 中专门讨论过技能位移与墙体交互。

工程师说明，不同技能可以选择不同的落点规则：有的完全不能穿墙，有的沿运动直线寻找可通行落点，有的必须真正抵达墙后才能穿过去。这些行为由技能设计者决定，而不是统一由物理引擎决定。reddit.com

这基本支持了我们之前确立的方向：墙体交互应该是一项独立的、可配置的运动策略。

但不能由此推断所有 LoL 技能都使用同一套“离哪边近就推出去”的实现。

### 3.1 用墙体横截面理解最近合法侧

闪现终点位于墙体内部

假设角色胶囊半径为 ，额外安全间隙为 。

对于理想的平面墙壁，我们应当把可放置区域计算到角色中心，而不是简单寻找墙体表面：

x_{\\text{left}}=x_{\\text{wall,left}}-r-\\varepsilonx_{\\text{right}}=x_{\\text{wall,right}}+r+\\varepsilon

如果目标点为 ，可以比较：

d_L=|x_T-x_{\\text{left}}|d_R=|x_{\\text{right}}-x_T|

哪个更近，优先选择哪一边。

但这是平面墙壁的一维示例。真实 3D 地形可能有斜墙、墙角、凹陷、洞口、多个碰撞体和上下不同楼层，不能直接套用一个水平坐标判断。

### 3.2 建议提供四种地形交互模式

| 模式                    | 行为                      | 适用动作            |
| --------------------- | ----------------------- | --------------- |
| BlockAtWall           | 遇到墙壁停在墙前                | 普通冲刺、无法穿墙的位移    |
| NearestValidSide      | 目标落在墙内，选择附近最合适的合法位置，可跨墙 | LoL 式特定闪现、技能    |
| RequireFullCrossing   | 只有位移长度足以抵达障碍另一侧才允许通过    | 强调位移距离的穿墙技能     |
| IgnorePathValidateEnd | 不检查沿途障碍，但必须保证终点合法       | 传送、Blink、部分特殊位移 |

最重要的是把沿途能否穿墙和终点可以修正多少距离分别配置。

不然一个原本只有 0.5 米的 Flash，如果碰到很厚的墙，却因为搜索到另一边最近的合法点而突然移动 5 米，就违背了技能距离规则。

### 3.3 建议的落点搜索机制

Teleport Landing Resolver

01

生成期望落点

从当前位置、方向和 Flash 距离得到目标 T

02

检查胶囊占位

先判断终点是否与实体障碍重叠

03

生成候选落点

沿运动方向搜索墙前/墙后，必要时搜索周边

04

检测地面合法性

地面高度、坡度、头顶空间和落差

05

应用技能地形策略

是否准许跨墙、修正距离上限

06

选择最优合法候选

按距离、方向、地形偏好综合评分

07

原子提交重定位

更新位置、接地状态、历史缓存

08

继续剩余 MP 位移

以新位置为基准计算本帧剩余连续运动

候选落点可以使用一个可解释的评分函数：

J(p)=
w_d\\|p-T\\|
+w_h|p_y-T_y|
+w_\\theta E_{\\text{direction}}(p)
+P_{\\text{policy}}(p)

其中 对违反硬规则的候选直接判定不可接受，而不是仅仅给它一个有限罚分。

还应加入硬性约束：

\\begin{aligned}
&\\text{CapsuleClear}(p)=\\text{true}\\\\
&\\text{GroundValid}(p)=\\text{true}\\\\
&\\text{CorrectionDistance}(p)\\leq d_{\\max}\\\\
&\\text{TerrainPolicyAllows}(p)=\\text{true}
\\end{aligned}

这样结果既可以保证碰撞合法，也可以受动画作者配置的技能手感影响。

### 四、如何避免闪现到地下、卡入墙中或者无限坠落？

这里我不建议“先闪进去，再让 PhysX 把人物挤出来”作为常规设计。

更可靠的做法是闪现前先找到合法落点，再一次性提交位置。

`Physics.ComputePenetration` 可以作为处理少量数值重叠和异常恢复的工具，但不应该负责决定一整次跨墙位移。它计算的是当前两个碰撞体的局部最小分离向量，不是全局最优传送落点。对于凹面 MeshCollider，Unity 还明确说明了背面三角形的限制。Scripting API: Physics.ComputePenetration

### 4.1 终点必须通过三层验证

第一层：空间占用

使用角色实际尺寸的胶囊体检查终点是否与墙、地面、天花板或其他实心障碍重叠。

不能只检查角色脚底的一个点。

第二层：地面支撑

使用地面查询确定：

* 地面是否存在。

* 地面高度是否合理。

* 坡度是否满足角色的最大可行走坡度。

* 是否有足够的头顶空间。

* 是否处于允许的高度差范围内。

如果技能是空中 Flash，可以允许无支撑的空中位置；但仍然要检测空间占用，并定义继续下落的规则。

第三层：技能地形规则

例如正常地面闪现，禁止落到悬崖外侧没有支撑的区域；而一个明确允许空中传送的技能，可以使用不同验证策略。

### 4.2 禁止用一次向下 Raycast 决定所有落点

尤其是复杂地形：

场景：两层地形与桥梁

如果直接向下查询或全局寻找最近地面，很可能选择了错误楼层。

对于具备上下层的地图，必须使用起始区域、目标高度、运动方向、允许落差和地形区域信息进行约束。

### 4.3 NavMesh 能解决这个问题吗？

能辅助，但不能单独解决。

Unity 的 `NavMesh.SamplePosition()` 能寻找附近导航表面，但官方明确指出，它不会检查物理世界中的遮挡。比如两层建筑中，最近的 NavMesh 点可能落到另一层。Scripting API: AI.NavMesh.SamplePosition

因此我们最好使用：

地形可通行性数据（可选 NavMesh） + PhysX 胶囊检测 + Gameplay 地形规则。

NavMesh 是辅助判断“哪里适合站立或通行”，PhysX 是判断当前胶囊是否与实际 Collider 冲突。

二者不是替代关系。

### 4.4 如果所有候选落点都不合法？

我的建议是绝对不要提交一个没有验证通过的位置。

应根据技能配置处理：

* 保持原位置，Flash 失败。

* 退回到最近的合法位置。

* 仅移动到墙前安全点。

* 取消剩余 Flash，继续其他动作。

* 特殊技能选择另一个允许的落点策略。

还应该记录最近一个合法站立点，作为异常恢复备份，而不是正常每次 Flash 都依赖它。

这样可以显著降低角色因为一帧错误重定位而持续卡墙、穿地、无限下落的风险。

### 五、石头人大招撞墙后迅速出现：怎样实现这种手感？

你举的《英雄联盟》石头人 R 非常适合研究，因为它包含两个不同效果：

* 角色高速移动到目标区域。

* 若目标点与地形冲突，技能仍然尝试保持预期的释放手感。

![Malphite](https://images.openai.com/static-rsc-4/Hm8jtqYa15qjkbI1pfL-ENug428jGJjb_-BnM16RYllhJNkvV0CexLZeoxtUIVbNk0r0yv9nOpFKoMQEH9XUiBoW7OBTZFK2pfSGu76j1Q_l7oJXhy7mUl0wk0UUoRdKhot0bqaqE6G1X340Q9qkxzJtu4lSXm1Ruz8XCjVwFeeMaoDQYWSxOdlDz6E7K8_Y?purpose=fullsize)

League of Legends · 石头人 R

大招是高速突进类技能，可以跨越地形。社区技术资料还记录了朝墙体中间释放时，受最终落点调整影响，位移距离和速度表现可能发生变化的情况。League of Legends Wiki

但必须强调：公开资料并不足以证明石头人 R 的内部实现就是“先进入墙体，再由物理引擎连续推出”。它的实际代码结构没有公开供我们核实。

而且 LoL 的游戏逻辑主要是在二维平面上完成，角色高度与视觉表现并不完全对应真实三维碰撞；Riot 工程师在上述 AMA 中也谈到了这种二维逻辑与三维表现的差别。reddit.com

你要做的是真正的 3D ARPG，因此必须额外考虑：

* 角色胶囊高度。

* 墙体的真实厚度。

* 上下层地形。

* 空中位移。

* 斜坡、楼梯与悬崖。

* 凹形 MeshCollider。

* 动态平台。

### 5.1 我们可以实现类似体验，但不必照搬其可能的内部机制

我推荐以下方案：

第一阶段：高速冲刺

MotionProfile 按 ActionClock 推进，KCC 根据技能策略允许跨越指定的地形障碍。

第二阶段：终点解析

如果目标落在墙内，由 `TeleportLandingResolver` 计算一个附近合法落点。此时允许出现少量距离修正，修正上限由技能配置。

第三阶段：动画连续

即使最终落点发生修正，也不要重置大招动画的播放时间。角色应继续保持原来的突进或冲击姿态。

第四阶段：视觉表现

如果最终位置修正较小，可以使用几帧短暂的视觉偏移恢复、残影或冲击特效，减轻用户对位置调整的感知。

这时我们应明确区分：

P_{\\text{Actor}} = P_{\\text{KCC}}P_{\\text{Visual}} = P_{\\text{Actor}} + O_{\\text{visual}}

其中 是短暂的视觉修正偏移。

物理角色位置应该立即处于合法位置。 如果你希望表现“撞进墙后迅速挤出来”，优先让视觉层制造这种感觉，而不是让真实碰撞胶囊持续停留在墙里。

需要注意视觉偏移也有上限，不能让人物模型长期穿墙，或者使攻击判定、受击盒、相机位置和可见模型严重分离。

### 5.2 为什么这比直接使用 ComputePenetration 更好？

举一个厚墙场景：

角色从左边突进，结束时身体中心位于厚墙内部。

`ComputePenetration` 给出的可能只是某个局部接触的最小分离方向。

但游戏设计上希望：

* 如果已经冲过墙体中线，允许出现在右侧。

* 如果还没超过中线，留在左侧。

* 不能凭空把角色推到不相关的房间。

* 不能为了脱离墙体把角色推上天花板或地板下面。

这是游戏规则和空间搜索，而不只是接触物理。

我会将其称为：

Terrain-Aware Landing Resolution（地形感知落点求解）。

它既可服务 Flash，也可以服务高速 Dash、突刺、处决位移、击退与特殊传送。

### 六、如何保证 Flash 与连续 MotionProfile 在同一帧正确执行？

这里建议建立一个明确的 Ordered Motion Pipeline（有序运动命令管线）。

因为一帧的动作进度可能直接从 0.45 跳到 0.65，而闪现事件恰好位于 0.50。

如果先计算整帧的 MP 位移，再执行 Flash，最后结果在简单直线场景中可能一样，但遇到墙壁、旋转、不同碰撞策略时，结果就可能完全不同。

### 正确的处理顺序

假设：

u_0=0.45,\\qquad u_f=0.50,\\qquad u_1=0.65

则必须按时间顺序执行：

\\Delta D_1=D(0.50)-D(0.45)

然后执行 Flash，取得 KCC 的合法落点 。

最后：

\\Delta D_2=D(0.65)-D(0.50)

从 继续执行剩余运动。

```csharp

void AdvanceMotion(
    float previousAction01,
    float currentAction01)
{
    float cursor = previousAction01;

    foreach (var flash in GetFlashEvents(
        previousAction01,
        currentAction01))
    {
        // 先执行闪现前的连续位移。
        MoveContinuous(
            _motionProfile.Sample(flash.Time01)
            - _motionProfile.Sample(cursor));

        // KCC 计算合法终点并提交。
        ResolveAndCommitFlash(flash);

        cursor = flash.Time01;
    }

    // 继续执行闪现后的剩余位移。
    MoveContinuous(
        _motionProfile.Sample(currentAction01)
        - _motionProfile.Sample(cursor));
}
```

这是简化的算法结构，实际还需要事件去重、稳定排序、取消处理、朝向变换以及大位移分段处理。

Flash 应有执行实例标识，防止同一个时间节点因为帧率、重新求值或动画过渡重复触发。

你原来在 AD 的 0–1 Timeline 中放置 Flash 节点，我建议完全保留。MP 可以继续保存 Flash 的运动定义和参数，而 AD Timeline 决定它何时触发。

### 七、KineVance、MP 和 KCC 的 API 现在先确定职责，不冻结具体字段

我们之前已经确定 KineVance 的动画播放 API，没必要让它额外获得物理世界的管理权限。

目前建议的模块结构为：

独立插件与 ARPG 的协作边界

ActionData / Gameplay

Duration · Timeline · Flash 节点 · Cancel Rules

KineVance API

Play / Advance / Seek / Pose

Motion Runtime

MP 曲线 / Flash / 位移事件

Motion Coordinator

生成有序的连续运动、重定位命令

KCC / Terrain Resolver

物理查询、落点选择、实际位置权威

Motion Feedback → KineVance

实际速度、是否接地、是否闪现、姿态纠正上下文

KCC 可以向外部公开两类核心操作，但现阶段不必冻结方法签名。

```csharp

public interface ICharacterMotionExecutor
{
    // 连续运动：允许碰撞、滑动与地形响应。
    MotionResult SolveContinuous(
        in MotionRequest request);

    // 空间重定位：验证落点、应用地形策略。
    RelocationResult ResolveRelocation(
        in RelocationRequest request);
}
```

以后 `MotionResult` 可以提供实际移动距离、碰撞法线、Grounded 状态；`RelocationResult` 则可以提供请求位置、最终位置以及成功、修正或拒绝等结果。

KineVance 可以消费这些反馈来处理脚步、Root Offset、姿态恢复和特效同步，但不应该直接决定技能能否闪现穿墙。

### 八、是否需要额外开发地形 Mesh 系统？

需要研究地形数据，但第一版没必要重新开发一套地形碰撞引擎。

我建议分成三个层次：

| 层次     | 数据来源                                        | 作用                    |
| ------ | ------------------------------------------- | --------------------- |
| 物理碰撞层  | Unity Collider、MeshCollider、TerrainCollider | 人物能否占据某个 3D 空间        |
| 可站立表面层 | Ground Probe、可选 NavMesh                     | 高度、坡度、地形支持、楼层         |
| 地形语义层  | 可选的自定义 Terrain Profile                      | 特定墙体是否可被闪现穿越、禁止区、特殊落点 |

这些数据可以通过一个 Terrain Resolver 访问，但不必全部做成新的 Mesh 资产。

例如一堵普通的城墙，现有的 MeshCollider 已经足以进行基础碰撞和候选落点检测。

只有当我们需要大量地形边界查询、跨墙许可区域、空间加速或自动生成导航候选点时，才值得进一步研究预烘焙边界、导航网格或距离场等结构。

另外建议区别处理地形墙壁和动态角色、敌人。玩家 Flash 穿过敌人与 Flash 穿过墙壁，通常应采用不同的碰撞过滤及重定位规则。

### 九、首批 Unity 实验

| 实验                 | 目标                                  |
| ------------------ | ----------------------------------- |
| FL-01 连续位移叠加 Flash | 2m MP + 0.5m Flash，无遮挡时终点为 2.5m，无回弹 |
| FL-02 闪现到薄墙内部      | 自动选择最近合法侧，符合胶囊尺寸                    |
| FL-03 闪现到厚墙内部      | 超出修正上限时拒绝跨越或落墙前                     |
| FL-04 坡道和台阶        | 落点满足坡度、地面和头顶空间条件                    |
| FL-05 两层地图         | 不错误地把角色送到桥下或楼上                      |
| FL-06 高速技能撞墙       | 姿态时间持续，角色位置合法，不出现无限坠落               |
| FL-07 闪现后取消动作      | 旧 MP 按规则停止，新动作与当前真实位置保持一致           |
| FL-08 时间轴拖动预览      | 只预览位置和姿态，不真实提交物理重定位                 |

未来编辑器里应当支持红色显示非法 Flash 目标点、绿色显示合法落点，并在场景中绘制搜索候选、胶囊体、地面法线和修正位移。这会让你直接观察到底为什么角色被送到了墙的哪一侧。

### 十、技术报告与本轮决定

本轮已单独整理完整的 KCC / Flash / 地形落点架构评审，包含运动分段、地形搜索策略、Unity API 边界、LoL 工程师公开讨论、代码结构以及 14 项测试。

KineVance · 专题 05 技术评审

Unity PhysX KCC / Flash / Terrain-Aware Landing

Markdown · 架构决策、数学模型、地形策略、API 草案、测试矩阵

下载专题 05 完整技术报告

这次可以先确定的结论是：

连续位移使用 KCC 的 Sweep/Slide，瞬间重定位使用独立的安全落点求解，地形穿越规则由技能配置，KineVance 始终不直接管理角色物理位置。

尤其建议保留你最初的设计：MotionProfile 按归一化时间控制 X/Y/Z，Flash 作为时间轴中的独立空间事件叠加执行。 需要升级的是 KCC 对瞬间重定位的支持和合法性验证，而不是修改原有连续位移曲线来模拟闪现。

这些是基于 Unity 6 API 和公开资料形成的设计提案，尚未在 Unity 6 中执行实际碰撞测试。下一正式主线仍是第九轮：Preview、Inspector、Graph Editor 与可视化工作流，届时尤其值得把 Flash 落点、三轴位移、骨骼姿态和墙体碰撞放进同一个可调试预览窗口。

