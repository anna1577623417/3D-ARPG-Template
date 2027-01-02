---
uid: "KV-QA-012"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 5420
source_line_end: 5926
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-012 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：5420–5926。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

	Q：
我似乎没有看到我感兴趣的点，就是如何编辑骨骼到分层，有人说unity定义大腿根部还是臀部属于上半身，导致了很多动画分层非常的别扭  
此外，是否动画必须启用root motion  
我原来的arpg框架中，动画的位移总是外包给motion profile以控制位移大小方向（zxy三轴）

思考了 2m 23s

你指出了第六轮评审里一个很重要的遗漏：我们讨论了 Animation Layer 和 WeightedMask 的计算原理，却没有深入解决骨骼到底如何划分到不同动画层，以及怎样在编辑器里直观地修改每根骨骼的控制权重。

而且你对 Root Motion 的疑问也很关键。

我重新检查了你上传的 Animancer Pro 8.0.0 中的 Mask 编辑器、骨骼绑定和 Root Motion 相关源码，并核对了 Unity 6 的官方文档。

先给出三个结论：

* Unity 的 Humanoid AvatarMask 确实存在骨盆归属容易引起问题的情况。 它把 `Hips`、`Spine`、`Chest` 归在 `Body` 这一组，而不是将骨盆单独划归下半身。

* Animancer Pro 8.0 已经提供逐根骨骼编辑权重的窗口。 可以不受 Humanoid 简化身体分区的限制，分别设置骨盆、脊柱、双腿和双臂的影响权重。

* 你的 ARPG 不需要启用 Root Motion 来驱动角色位移。 保留 MotionProfile 控制 X/Y/Z 位移、KCC 处理实际运动，是完全合理的设计。我甚至倾向于继续把它作为你战斗模板的默认方案。

下面具体解释。

### 一、为什么 Unity 的上半身动画层会影响臀部和大腿？

### 1\. Unity 的 Humanoid 身体分区确实比较粗

![【Unity动画分层】Avatar Mask实现上本身挥刀，下半身走路_unity animator mask-CSDN博客](https://images.openai.com/static-rsc-4/Nz8RjCvBM3epvzP6NrPkoif6kXuiZ6TjydWQN3vmS0RX6XtrFEwBEk0wjBaTsiaLx-Sj3KKlwqnRIsN4ciBIzuK5V-jVNwwqtDftWFhKvzAhMp5a8xM4XNF9bBtiqQDvYxDevwojzjOPTVhg2acp8Vaa3Y1SkE0ntCLiAacnmjRb2YD4LOOpVrCzbOTQaHpf?purpose=fullsize)

Unity AvatarMask 的 Humanoid 模式

这张图中的绿色部分允许覆盖动画控制，红色部分则排除对应动画的影响。

它很适合快速设置上半身挥剑、下半身走路，但不能在人体图形里对每根腰椎、骨盆和大腿骨骼分别设置权重。

我核对了 Unity 官方 `AvatarMaskBodyPart` 定义：

| Unity 身体分组         | 包含的骨骼                                 |
| ------------------ | ------------------------------------- |
| Root               | 根运动对应部分                               |
| Body               | Hips、Spine、Chest                      |
| LeftLeg            | LeftUpperLeg、LeftLowerLeg、LeftFoot    |
| RightLeg           | RightUpperLeg、RightLowerLeg、RightFoot |
| LeftArm / RightArm | 肩、上臂、前臂、手等                            |

这并不是社区的猜测，而是 Unity 官方源码对 `AvatarMaskBodyPart` 的明确说明。GitHub

所以你听到的说法需要稍作修正：

并非 Unity 把大腿骨 `UpperLeg` 算成上半身，而是骨盆 `Hips` 与脊柱被放进同一个 Body 分区。

问题就出在 Hips。

### 2\. 为什么 Hips 会严重影响上下半身分层？

看一下常见的人形骨架结构：

人形骨骼层级关系

这是简化的骨骼拓扑，实际人物还存在 Chest、UpperChest、肩、脚掌及更多骨骼。

问题是：Hips 往往是躯干和双腿共同的父节点。

假设：

* Base Layer 播放 Run。

* Upper Layer 播放 ChargeHold。

* Upper Layer 控制整个 Body，包括 Hips。

* LeftLeg 和 RightLeg 仍由 Run 控制。

那么即使腿骨自身使用 Run 的局部旋转，Hips 的变化仍然会影响两条腿的世界空间位置。

数学上：

M_{\\text{Foot}}^{world}
=
M_{\\text{Root}}
M_{\\text{Hips}}
M_{\\text{Leg}}
M_{\\text{Foot}}

如果覆盖动画修改了 ，后续所有子骨骼都会受到影响。

所以可能出现：

* 奔跑时骨盆突然向前倾斜，双腿跟着改变位置。

* 上半身蓄力导致人物整体重心下降。

* 脚部 IK 不得不补偿较大的骨盆位移。

* 腿部看似仍在播放 Run，但脚掌出现滑动或穿地。

这也是为什么不能简单用“胸部以上属于上半身、以下属于下半身”来设计高级动画系统。

骨盆需要被视为一个独立的姿态控制区域。

### 二、Animancer 8.0 到底怎样逐根骨骼编辑？

这个功能在你上传的 Package 中已经存在。

官方功能说明：[Animancer Weighted Mask Layers](https://kybernetik.com.au/animancer/docs/manual/blending/layers/weighted/?utm_source=chatgpt.com)

![Animancer - Weighted Mask Layers](https://images.openai.com/static-rsc-4/ulixXp5Fk6A6gB1qtWch-p-vr1zQeslRi1cI2CWWROOYNUACGyK4d9Moes44dq3K0e6pVrASNxF7f-SMdlpgb1KZFRW-xuN8GFXlhG27H_aI2XOQnL8QvUw1mnmJr6EWe8nxuK6oAVY_H1fyl8r9_zp5kN2_oPg1-G5KL08-3gB4xSV92TguACcFgXhKPMgd?purpose=fullsize)

### 1\. 你可以直接在 Animancer 里尝试

按照官方操作方式：

* 给拥有 Animancer 的角色添加 `WeightedMaskLayers` 组件，并关联正确的 `AnimancerComponent`。

* 在 Inspector 中找到该组件的 Definition，点击 Edit。

* 编辑器会展示角色的 `Transform` 骨骼树。

* 使用 `?` 列选中需要配置的骨骼。

* 使用 `Add Group` 创建多组骨骼权重。

* 每组分别为骨骼输入 `0–1` 的权重。

其中：

* `0`：完全使用 Base Layer。

* `1`：完全使用覆盖层。

* `0.5`：Base 与覆盖层各占一半。

* 组与组之间可以使用 `FadeWeights()` 进行渐变。Weighted Mask Layers

我核对了你包内的三个具体源码：

| 文件                                    | 核心作用                         |
| ------------------------------------- | ---------------------------- |
| WeightedMaskLayersDefinitionWindow.cs | 骨骼树、权重表格、增加和删除 Group         |
| WeightedMaskLayersDefinition.cs       | 保存 Transform 列表及每个 Group 的权重 |
| WeightedMaskLayers.cs                 | 将配置写入运行时，并支持组间渐变             |

编辑窗口确实使用 `TreeView`，而且支持添加骨骼、编辑浮点权重与 Undo。

所以你希望的“编辑哪些骨骼属于哪一个动画层”，Animancer 8.0 已经解决了基础问题，只是它使用的是列表式权重编辑器，不是你设想的直接在三维角色骨架上涂抹、着色的可视化工具。

另外，这个 v8.0 实现只支持 Base + 一个覆盖层，不能把它误认为任意数量的逐骨骼动画层系统。

### 三、怎样正确划分骨盆、脊柱和双腿？

我建议先建立几组标准的骨骼权重预设，然后在实际动画中调整。

示例：UpperBody Charge Mask

覆盖层影响权重

Hips / 骨盆

0%

Spine / 下脊柱

20%

Chest / 胸椎

85%

Left/Right UpperLeg、LowerLeg、Foot

0%

UpperChest、双肩、双臂、双手

100%

当前预设：骨盆由 基础移动层完全控制，胸椎由蓄力层影响 85%。这种设置通常更有利于维持下半身的奔跑运动。

交互值用于说明权重配置，不是真实播放中的姿态模拟。最终应通过骨骼可视化和 Foot Sliding Debugger 验证。

这套方案的设计思想是：

不要给“上半身”一个粗糙的开关，而是让影响强度沿着骨骼链逐渐变化。

例如蓄力挥剑：

* 骨盆优先保留跑步动作。

* 下脊柱接受少量蓄力旋转。

* 上脊柱逐渐更多地接受蓄力姿态。

* 双臂完全使用蓄力动作。

这样人物就不会突然从腰部被硬生生分成两半。

不过有两个限制必须说明。

第一，骨盆保持 Base Layer 并不意味着上半身可以任意扭转。大幅度蓄力动作仍可能需要腿部配合或者全身姿态修正。

第二，我在 Animancer 8.0 源码中发现了一个值得特别注意的默认行为：

`WeightedMaskLayerList.cs:74–82` 初始化时，会把所有绑定骨骼的权重设置为 `1`。而 `WeightedMaskLayers.SetWeights()` 只会覆盖 Definition 中明确列出的骨骼。

这意味着：没有列入 Definition 的骨骼，不应被理解为默认权重为 0。

所以你要在这个版本中创建真正的上半身覆盖配置，应明确检查 Hips、双腿和其他不希望被覆盖的骨骼是否都被设置为 0。否则可能出现意料之外的全身覆盖。

这比仅仅讨论“骨盆属于哪个分组”更直接地影响实际编辑效果。

### 对我们自己的插件，应该怎样升级编辑器？

我建议提供两种并行的编辑方式。

Bone Mask Authoring Editor — 建议界面结构

骨骼树

搜索、批量选择、设置子骨骼

Root

Hips

Spine

Chest

UpperChest

LeftUpperLeg

RightUpperLeg

骨架预览

按权重着色、点击骨骼编辑

Presets

UpperBody / FullBody / Aim / LeftArm / RightArm / Custom

概念示意。真正实现时，预览应绑定实际角色骨架，而不是固定的人形图。

还应该具备这些关键功能：按照骨骼链批量设权重、设置父骨骼但排除指定子骨骼、复制镜像左右骨骼配置、显示原始与最终姿态差异、在过渡中实时查看有效权重。

并且一定要区分三层概念：

* 分层控制权重：谁拥有这根骨骼的控制权。

* 骨骼层级继承：父骨骼发生变换时，子骨骼世界姿态如何变化。

* IK 约束：最终手脚能否满足实际空间位置要求。

一个合格的 Mask Editor 应该同时帮助用户观察这三个因素，而不是只显示浮点数字。

### 四、Root Motion 必须启用吗？

完全不需要。

即使你使用：

* Animancer

* Unity Playables

* AnimationMixerPlayable

* AnimationLayerMixerPlayable

* AnimationScriptPlayable

* Animation Rigging

也不意味着必须让动画驱动角色 GameObject 的位移。

Unity 官方把 Root Motion 定义为由动画数据驱动角色对象位移的机制，并允许通过 `Animator.applyRootMotion` 控制是否自动应用。Unity Editor

你过去的设计：

```text
AnimationClip
    ↓
负责骨骼姿态
    ↓
AnimationMixer / Layers
    ↓
Animator / Skeleton

MotionProfile
    ↓
负责技能位移轨迹
    ↓
KCC Sweep + Slide
    ↓
Character World Position
```

这是一种合理且清晰的分工。

对于动作游戏，尤其是你需要精确控制攻击距离、突进速度、闪避位移、击退和碰撞的 ARPG，我更推荐继续采用这种设计。

### 1\. Root Motion、In-Place 和 MotionProfile 的区别

| 方式               | 动画负责        | 角色移动负责                         |
| ---------------- | ----------- | ------------------------------ |
| Root Motion 驱动   | 骨骼姿态 + 移动增量 | 消费动画位移并处理碰撞                    |
| In-Place 动画      | 骨骼姿态        | Gameplay / CharacterController |
| MotionProfile 驱动 | 骨骼姿态        | MotionProfile + KCC            |

你的系统属于后两者的组合。

这里需要特别说明：

关闭 Root Motion 不意味着角色必然变成正确的 In-Place 动画。

如果原始攻击 Clip 包含很大的根骨位移，即使 Animator 不再驱动角色 GameObject，骨架也可能相对碰撞胶囊产生明显偏移，具体取决于动画导入和骨骼结构。

因此需要正确设置 Unity 动画导入中的 Root Transform Rotation、Position Y、Position XZ，以及必要时提取并去除动画中的整体运动。

![2.5 Setting the Root Motion of imported Animation Clips - Unity Learn](https://images.openai.com/static-rsc-4/4jrgGgUpFzOhUyiaAXPNI4b4JYh0MtMB_1NC65jog_rts8G9vkeopiMR0qOe7yITwfiOJT2Z1b_ffMphR4lUgdtnkxIxSOM4XTP_Jo99zEWKOwJNXPegKOP4r_r-ikyqfPVAJIbxcUprWn0ck_XCHSkmp4BJWlwdr2eN3Nk4e_cIUeQ4ZgT4ch0iGEYvfnMF?purpose=fullsize)

Unity 的 `Bake Into Pose` 决定部分运动信息保留在姿态中还是用于 Root Transform，具体行为取决于通道和 Humanoid/Generic 类型。Unity Editor

### 五、你的 X/Y/Z MotionProfile 应当怎样保留并升级？

我重新查看了你上传的三轴 MotionProfile 资料。它主要讨论如何从动画位移采样数据中提取、简化和拟合连续曲线，并强调避免过多关键帧导致曲线像多个小型 EaseInOut 拼接。

这份资料没有包含完整运行时代码或曲线字段定义，因此下面属于结合你描述的现有架构提出的升级方案，不是声称原始源码已经如此实现。

### 1\. 我建议继续让 MotionProfile 做位移权威

独立运动来源与动画姿态结构

Animation Runtime

Clip / Fade / Layer / Mask

MotionProfile

X / Y / Z 曲线与运动幅度

Action Timeline / Shared Time Source

动画时间、运动时间、事件时间协调

Motion Composer → KCC

生成期望位移 · 碰撞求解 · 得到实际位移

Character Transform + Pose Correction

必要时修正脚部、Root Offset、姿态

重点不是某条曲线使用 `AnimationCurve` 还是自己实现样条，而是三轴曲线到底代表速度、位移还是加速度。

这必须在重制版里有唯一、明确的定义。

例如如果曲线表示累计位移，设三个函数：

D_x(u),\\quad D_y(u),\\quad D_z(u)

其中 是统一的动作时间。

本帧局部位移增量为：

\\Delta\\mathbf p_{\\text{local}}
=
\\begin{bmatrix}
D_x(u_1)-D_x(u_0)\\\\
D_y(u_1)-D_y(u_0)\\\\
D_z(u_1)-D_z(u_0)
\\end{bmatrix}

再根据需要使用角色朝向或动作锁定方向旋转：

\\Delta\\mathbf p_{\\text{world}}
=
R(\\psi)\\Delta\\mathbf p_{\\text{local}}

最后交给 KCC，计算真实可以执行的运动。

这里的优点非常明显：

* MotionProfile 可以独立放大或缩小攻击距离。

* 可以调整技能的横移、前冲、上升和下降曲线。

* 动作播放速度改变时，可以同步推进位移时间。

* KCC 可以在角色撞墙时限制运动。

* 不需要让 Root Motion 决定攻击距离。

但有三个技术细节值得特别注意。

### 2\. 不能让同一轴出现两个位移权威

比如跳跃时：

* KCC 根据重力计算 Y 速度。

* MotionProfile 也在计算 Y 位移。

如果无条件把二者相加，可能使角色腾空距离异常。

所以每个运动来源应当声明自己的轴控制策略，如 `Override`、`Additive`、`Ignored`，并明确适用时段。

例如普通 Jump 的 Y 轴交给重力与跳跃速度；特殊升龙攻击的 Y 轴可以在指定时间窗口由技能 MotionProfile 接管。

### 3\. 动画时间与位移时间必须一致

例如攻击由 1 秒加速到 0.5 秒播放完成。

如果动画加速了，但 MotionProfile 仍然按照独立的 1 秒计时，可能出现：

* 挥剑已经结束，人物仍在前冲。

* 动作已经进入后摇，位移还处于起始阶段。

* 取消攻击时，残留位移继续执行。

因此我建议引入统一的 `ActionClock`，使姿态、事件、技能位移共用明确的动作时间语义。

但不要直接把所有动画状态都绑定到一个全局时间值。Locomotion 的步态循环和攻击动作可以拥有不同的时钟，通过动作控制层协调。

### 4\. 三轴位移之外，还需要考虑旋转

你的 X/Y/Z 曲线能够表达平移，但像：

* 原地转身。

* 180° Pivot。

* 带追踪修正的突刺。

* 转体挥剑。

还可能需要独立的 Yaw 旋转控制。

因此可以考虑可选的 `RotationProfile` 或 `OrientationPolicy`，而不是强制所有动画使用根骨旋转。

### 六、我对重制版的技术选择

我建议重新定义两项彼此独立的策略。

Bone Mask Policy 负责骨骼控制权：

```text
Base Locomotion
    +
UpperBody Charge
    +
Bone Mask Profile
    ↓
Layered Pose
```

Motion Source Policy 负责角色位移权：

```text
Locomotion Velocity
Skill MotionProfile
Optional Extracted Root Motion
External Impulse
    ↓
Motion Arbitration
    ↓
KCC
```

这样即使角色进行全身攻击，全身动画覆盖率为 100% 也不意味着必须使用 Root Motion。

反过来，上半身动画层也不意味着一定不能提供位移请求；它可以包含特殊运动数据，只是是否接受这些运动必须由运动控制策略决定。

这正好避免一个容易出错的设计：

> 动画层权重越高，就自动拥有越大的 Root Motion 控制权。

对于你的框架，这种隐式规则不合适。

### 建议先验证的三个实验

| 实验        | 测试内容                            | 期望结果                      |
| --------- | ------------------------------- | ------------------------- |
| MASK-01   | Run + Charge，比较 Hips 权重 0、0.5、1 | 清楚观察骨盆与支撑脚如何变化            |
| MASK-02   | UpperBody → FullBody Attack     | 全身骨骼接管时保持合理姿态，而不自动改变位移权威  |
| MOTION-01 | 攻击动画 + MotionProfile + KCC      | 动画不自动驱动角色移动，位移精确服从曲线与碰撞结果 |

我还建议在 MASK-01 中加入骨骼调试 Gizmo，分别显示 Hips、脚掌和胸椎的世界坐标。这样能直观看到为什么骨盆权重会影响脚，即使双腿没有切换动画。

### 最终架构判断

对你准备独立开发的商业插件，我建议：

骨骼编辑层面：

采用自研 Bone Mask Editor，支持逐骨骼权重、骨骼链渐变、预设复用和实时姿态预览；底层默认优先使用 Unity 的 Layer Mixer，高级柔性 Mask 通过自定义 Animation Job 实现。

运动控制层面：

继续采用 Animation Pose 与 MotionProfile 分离的架构。把 Root Motion 设为可选运动来源，而不是动画系统的强制依赖；由 MotionProfile/KCC 继续控制你的 ARPG 技能位移。

后续源码评审需要追加一项 ADR：骨盆控制权与 Root Motion 权威分离。 我认为它应该在后续第八轮 Root Motion 深挖前先完成原型验证，因为这两个问题会直接影响蓄力、冲刺、跳跃、Pivot、攻击接管和 Foot IK 的最终表现。

你原来的 MotionProfile 不需要因为采用 Animancer 式动画架构而被淘汰。需要升级的是它与动画层、时间轴、角色运动和姿态修正之间的契约。

