思考了 1m 48s

### AD × KV 专题研究：AnimationProfile 动画描述资产与系统边界

本次研究建议独立于 AD 主线进行，暂定专题编号 AD-KV-SP01。

它不只是研究如何给 ActionDefinition 增加一个 AnimationClip 引用，而是研究未来整个 ARPG 工程应该如何组织、描述、分析、编辑和消费动画资产。

尤其是随着 GASP 动画库的引入，以及未来 Pivot、步态同步、Motion Matching、动画裁剪、变速播放、三轴 MotionProfile 等功能的建设，动画资产的组织形式已经成为一个基础架构问题。

我已经在 GitHub 仓库 `3D-ARPG-Template` 的多个开发分支中找到了 KV 的研究文档、实际 C# 源码和开发验收记录。

有一个非常重要的发现：

我们实际上已经开发过 AnimationProfile 的早期形态，只是目前它被命名为 `ActionClipDefinition`，功能和适用范围仍然偏向单次动作播放。

因此，这次不应该直接从零创建一个 AnimationProfile SO，而应该先研究现有实现如何演进。

### 一、现有 KV 动画系统的实际资产与功能

在 `infra/kv-migration-snapshot` 分支中，已经找到了以下核心类型。

| 现有类型                       | 实际职责                   |
| -------------------------- | ---------------------- |
| ActionClipDefinition       | 动作动画配置 SO              |
| ActionClipTimeMap          | 动作进度与动画采样时间的积分映射       |
| ActionMarkerCursor         | 单次动作的 Marker 跨越检测      |
| MarkedClipPlayer           | 带 Marker、句柄和速度控制的底层播放  |
| ClipPlayback               | PlayableGraph 动画播放与混合  |
| GaitCycle                  | 步态相位映射与支撑脚判断           |
| FootSlipAccumulator        | 脚滑距离统计                 |
| ActionKineVanceBinding     | Action Clock 与 KV 播放绑定 |
| CharacterActionPlayer      | 角色侧动作播放入口              |
| ActionClipDefinitionEditor | 动作动画资产编辑器              |
| ClipPreviewSession         | 隔离动画预览                 |

### 1\. 已经存在的 AnimationProfile 雏形

现有 [ActionClipDefinition.cs 源码](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ActionClipDefinition.cs?utm_source=chatgpt.com) 已经具有如下序列化字段：

```csharp
[SerializeField] private AnimationClip _clip;
[SerializeField, Min(0)] private float _duration = 1f;
[SerializeField, Range(0, 1)] private float _from;
[SerializeField, Range(0, 1)] private float _to = 1f;
[SerializeField] private Knot[] _rates;
[SerializeField] private Cue[] _markers;
```

这意味着我们已经具备：

* 动画 Clip 引用

* 动作逻辑时长

* 归一化裁剪区间

* 分段速率曲线

* 自定义 Marker

* 动画预览映射

* 基础资产合法性检查

不过，它目前明确限制为非循环、非 Legacy、无原生 AnimationEvent 的动作动画，尚不能作为整个动画系统的通用描述资产。

### 2\. 现有资产已经通过复用场景的验证

在 [正式角色动作制作与验收记录](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/AuthoredCharacterActions/README.md?utm_source=chatgpt.com) 中，已经存在这样的实际案例：

Punch AnimationClip

共享同一份骨骼动画数据

SO_Punch

普通拳击配置

SO_QuickJab

快速刺拳配置

裁剪：10%–65%

时长：0.35s

速率权重：1 → 2

Marker：0.5

两个资产调用相同的运行时代码，无需复制骨骼动画。

该批次开发记录还报告了以下回归测试结果：

EditMode

### 32/32

PlayMode

### 35/35

.NET

### 20/20

这些是仓库历史验收结果，并非本次重新运行的测试。

这证明 AnimationProfile 的基本思想已经有了工程实践基础，而不是完全没有验证过的新架构。

### 二、回顾 KV 与 AD 原来的研究决议

我进一步查阅了 KV 研究书中的几个重要章节：

| 研究章节     | 与本专题的关系                               |
| -------- | ------------------------------------- |
| KV 02.01 | Clip、AnimationPlan 与 PlaybackInstance |
| KV 02.05 | 步态相位同步与脚滑诊断                           |
| KV 03.02 | AnimationBinding 与外部 API              |
| KV 03.03 | ActionClock 与积分 TimeWarp              |
| KV 03.04 | MotionProfile、Root Motion 与 KCC       |
| KV 04.03 | AnimationMarker 与混合去重                 |
| KV 06.02 | Motion Matching 特征烘焙                  |

[查看 GitHub KV 完整研究书](https://github.com/anna1577623417/3D-ARPG-Template/tree/docs/kinevance-research-book/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook?utm_source=chatgpt.com)

其中，原来的 KV 03.02 已经提出过三个不同粒度的配置对象：

* AnimationBinding：动作内嵌的动画绑定配置。

* Clip / Segment Asset：跨动作共享的动画片段配置。

* TransitionProfile：跨动作共享的过渡配置。

而 AD 主线已经建立了以下基础原则：

* AD 是静态动作定义，ActionInstance 是运行时动作实例。

* ActionClock 是动作域唯一逻辑时间权威。

* AnimationBinding 描述动作如何使用动画。

* AnimationPlan 是解析和编译后的动画执行方案。

* KV 负责动画采样、姿态、混合和表现。

* ADTL 统一创作视图，但不意味着统一所有运行时模块的所有权。

因此，引入 AnimationProfile 并不会与 AD 原有研究方向发生根本冲突。

但必须避免一个问题：AnimationProfile 和 AnimationBinding 职责重叠。

### 三、重新认识动画资产的六个层次

我建议不要只研究一个 SO，而是将整个动画资产体系划分成六个层次。

01

AnimationClip

原始骨骼动画素材

02

AnimationProfile

可复用的动画描述与特征

03

AnimationBinding

某个动作或模块如何使用动画

04

AnimationPlan

解析、校验、编译后的执行方案

05

PlaybackInstance

一次独立的动画播放实例

06

PlayableGraph

最终采样、混合与骨骼姿态输出

这六个层次分别解决不同的问题。

| 类型               | 回答的问题       |
| ---------------- | ----------- |
| AnimationClip    | 原始动画是什么？    |
| AnimationProfile | 这段动画有什么特征？  |
| AnimationBinding | 我希望怎样使用它？   |
| AnimationPlan    | 这次播放应当怎样执行？ |
| PlaybackInstance | 当前播放到了什么状态？ |
| PlayableGraph    | 如何生成最终骨骼姿态？ |

其中最值得研究的是第二层和第三层的边界。

### 四、AnimationProfile 与 AnimationBinding 的本质区别

举一个简单的例子。

我们拥有一段 K125 挥刀动画。

假设原始时长为 1.5 秒，在原始动画的 42% 位置经过挥刀关键姿态。

那么：

AnimationProfile 描述的是这段动画本身。

AnimationBinding 描述的是某一个具体动作对这段动画的使用方式。

![Bubble Tea! Bubble Tea!: Animating a Two Handed Sword Attack - The Vertical Slash](https://images.openai.com/static-rsc-4/WcHglB_VAc5DJ8C278oafEYKHL0aeatuoADBVmrlbwsOUSWi9xPIbh2iBXnT88NAnQq5d_4obZ8DhAJQQ3sAEBEw8tuS35xJEsYwFZtQKT-UZBIBaARdffiNaBn7FDJYCxTt85b545VoWVMgiibj7BMBSOTHRekKih9NJOuFch3mVGvTwuMFgc6NrC_yinfg?purpose=fullsize)

AP_K125

假设性动画资产示例

原始时长：1.5s

挥刀 Marker：42%

类型：近战攻击

AD_LightAttack

0.8s

使用区间：0%–100%

AD_HeavyAttack

1.6s

使用区间：0%–100%

AD_QuickCounter

0.4s

使用区间：20%–75%

三个 AD 都可以使用同一个 AnimationProfile。

但它们拥有不同的：

* 动作逻辑时长

* 动画裁剪范围

* 攻击节奏

* 淡入淡出

* 动作取消窗口

* MotionProfile

* 攻击判定与伤害

因此不能把这些具体动作的所有配置都写入共享的 AnimationProfile。

否则修改普通攻击时，强化攻击和反击也会受到不必要的影响。

### 五、AnimationProfile 候选数据架构 V0.1

我建议将 AnimationProfile 定义为 KV 所属的通用动画描述资产，而不是 ADS 所属的战斗动作资产。

AnimationProfile.asset

Source · 源动画

AnimationClip、默认片段范围

Semantic · 动画语义

Run、Pivot、Attack、Landing 等

Timing Defaults · 默认播放配置

循环建议、默认节奏

Marker Track · 动画语义标记

脚部接触、挥刀、抓握

Motion Analysis · 原始运动分析

位移、速度、旋转、轨迹

Gait Analysis · 步态分析

支撑脚、步态相位、接触窗口

Rig Compatibility · 骨架兼容性

骨架类型、适用约束

Derived Data · 派生数据引用

分析版本、烘焙数据引用

这不意味着每一个 AnimationProfile 都必须包含八个模块的完整数据。

应当根据动画用途按需提供。

### 5.1 动画语义分类

未来导入 GASP 动画库之后，不能单纯依赖文件名称来判断动画用途。

| 动画类别          | 可描述的特征        |
| ------------- | ------------- |
| Idle          | 姿态类型、循环属性     |
| Walk / Run    | 速度、方向、步态      |
| Sprint        | 冲刺速度、步幅       |
| Start         | 起始姿态、进入步态     |
| Stop          | 入场速度、最后支撑脚    |
| Pivot         | 转向角、入场方向、出场方向 |
| Turn In Place | 旋转方向、旋转角度     |
| Jump          | 起跳姿态、离地时刻     |
| Land          | 落地姿态、触地时刻     |
| Attack        | 动画阶段、挥刀姿态     |
| Dodge         | 动画方向、原始运动轨迹   |
| HitReaction   | 受击方向、表现类别     |
| Death         | 结束姿态、倒地方向     |

但这些标签描述的是动画素材，不是 GameplayTag。

例如 `Animation.Attack.Heavy` 可以描述一段重型挥刀动画，却不意味着使用它的实体当前一定具有重攻击状态。

### 5.2 可选的步态分析数据

现有 KV 已经实现了 `GaitCycle`。

它的构造参数为：

```csharp
GaitCycle(
    leftStrike,
    rightStrike,
    leftToeOff,
    rightToeOff
);
```

可以将不同动画的步态统一映射到逻辑相位。

### 步态分析数据示意

以下接触区间为虚构示例，用于解释未来资产编辑器。相位 0 对应左脚触地，相位 0.5 对应右脚触地。

目前在 [CharacterActionPlayer.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Integration/Animation/CharacterActionPlayer.cs?utm_source=chatgpt.com) 中，步态样本与接触时刻仍然配置在角色组件内部。

这会产生复用问题。

同一段 Run 动画被十个角色使用时，如果每个角色都需要重新配置四个接触时刻，数据维护成本会很高。

未来可以将其拆分为：

```text
AnimationProfile
    └── GaitData
        ├── LeftStrike
        ├── RightStrike
        ├── LeftToeOff
        └── RightToeOff

LocomotionProfile
    └── GaitSamples
        ├── AP_Walk
        ├── AP_Run
        └── AP_Sprint
```

角色的移动速度阈值仍应允许在 Locomotion 配置中独立调整。

因为同一个动画素材并不意味着所有角色都必须具有相同的移动能力。

### 六、一个必须重视的问题：时间映射

现有的 KV 并不是简单调用 `AnimationClipPlayable.SetSpeed()` 完成动作变速。

它已经实现了 `ActionClipTimeMap`。

这个类型采用归一化积分计算，将动作逻辑进度映射到动画采样位置。

F(u)=\\frac{\\int_0^u m(s)\\,ds}{\\int_0^1m(s)\\,ds}t_{clip}=L\[a+(b-a)F(u)\]

其中：

| 参数  | 含义          |
| --- | ----------- |
|     | Action 逻辑进度 |
|     | 相对速率曲线      |
|     | 原始 Clip 时长  |
|     | 动画裁剪起终点     |
|     | 映射后的片段完成度   |

这套机制可以保证，无论怎样调整前后摇的相对播放速度，只要动作正常执行到终点，动画都能精准采样到指定片段末尾。

下面可以直观体验现有积分映射的核心思想。

### KV 动画时间映射实验台

采用两个速率节点之间的线性插值，对应现有积分算法的简化情况。

原始 Clip 时长

1.50s

AD 动作时长

0.80s

裁剪起点

10

%

裁剪终点

90

%

起始速率权重

0.5

结束速率权重

2.0

实际片段进度

匀速映射

拖动 Action 时间轴

50%

动作逻辑时间

### 0.400s

Clip 实际采样时间

### 0.570s

所选动画片段长度

### 1.200s

片段实际完成度

### 35.0%

恢复默认参数

### 这对 AnimationProfile 的设计有什么影响？

不能简单地把 `Duration`、`Speed`、`SpeedCurve` 都设置成独立的权威字段。

应当明确时间策略。

| TimingMode        | 适用场景     | 时间权威        |
| ----------------- | -------- | ----------- |
| NaturalPlayback   | 普通动画播放   | Clip 时长     |
| FixedRate         | 固定倍率播放   | 播放倍率        |
| FitActionDuration | 大部分战斗动作  | ActionClock |
| FitPhase          | 分阶段攻击、蓄力 | Action 阶段时间 |
| GaitPhase         | 走跑同步     | 步态相位        |
| ExternalSample    | MM、编辑器预览 | 外部采样请求      |

这些模式是后续研究候选，并非当前全部已经实现。

对于普通战斗动作，我倾向默认使用 FitActionDuration。

对于 Locomotion，则不应该强行套用 AD 的 ActionClock。

### 七、AnimationMarker 与 ADTL 的关系

AnimationProfile 最有价值的功能之一，是能够保存与原始动画绑定的语义时刻。

例如：

### 同一动作的双时间域

以下数值仅用于解释架构。

这里存在两种不同性质的事件。

| AnimationProfile Marker | ADTL Event |
| ----------------------- | ---------- |
| 左脚触地                    | 开启攻击判定     |
| 右脚离地                    | 关闭攻击判定     |
| 挥刀姿态                    | 扣除体力       |
| 武器抓握                    | 技能资源消耗     |
| 落地姿态                    | 无敌窗口       |
| 动画表现提示                  | 动作取消窗口     |

AnimationProfile 可以向 ADTL 提供参考、吸附点和时间映射，但不能直接取得 Gameplay 权威。

例如，把挥刀 Marker 拖动到 0.45，并不应该自动改变攻击伤害的生效时间，除非 ADTL 明确配置了对该 Marker 的绑定。

还需要特别注意当前代码的限制：

* `ActionMarkerCursor` 使用动作进度。

* `MarkedClipPlayer` 使用播放归一化进度。

* 两者目前已经存在不同的时间域和循环边界规则。

所以未来不能简单将两个 Marker 数组合并，必须明确 Marker 的时间域。

### 八、AnimationProfile 与三轴 MotionProfile

这是另一个容易出现架构混乱的地方。

假设我们导入一段原本具有 Root Motion 的跳跃攻击动画。

### 原始动画轨迹提取示意

X 横移

Y 高度

Z 前进

这时应该存在两种数据。

原始运动分析数据

保存从动画素材提取的原始轨迹、原始朝向、原始速度。

它描述素材实际表现了什么。

MotionProfile

保存经过设计师编辑的计划运动，包括运动距离、三轴曲线、朝向变化、时间映射等。

它描述游戏实体应该如何移动。

两者并不必然一致。

```mermaid
flowchart TD
    A[AnimationClip] --> B[离线运动提取]
    B --> C[AnimationMotionData]
    C --> D[自动生成或人工调整]
    D --> E[MotionProfile]
    E --> F[Motion Runtime]
    F --> G[Motion Authority / Composer]
    G --> H[KCC]
    H --> I[实体实际位移]
```

你此前的三轴 MotionProfile 曲线研究已经涉及 Root Motion 采样、关键帧精简和平滑拟合。

这些功能适合沉淀到离线动画分析与 Motion Authoring 工具链中，而不是在 AD 执行动作时临时进行。

不过，曲线拟合还需进行误差控制、峰值保持和过冲检查。普通 Catmull-Rom 或 Hermite 插值也并不天然保证二阶导连续，不能仅凭视觉平滑判定提取正确。

AnimationProfile 可以成为 MotionProfile 的生成来源，但不能因此成为第二套运动权威。

### 九、面向未来 Motion Matching 的资产设计

GASP 拥有大量动画文件，我们不应该为每一帧动画建立一个 ScriptableObject，也不应该把所有 Motion Matching 特征强行塞进 AnimationProfile。

建议将动画数据分为三个层次。

Animation Library

源动画资源库

AnimationClips、可选 AnimationProfiles

Animation Analysis

可重新生成的离线分析数据

原始轨迹、脚部接触、姿态特征、骨骼速度

Motion Matching Database

运行时搜索数据

Feature Schema、Pose Rows、索引、过滤信息

例如一个 Run 动画可以被多种功能共同使用。

| 功能              | 使用的数据                  |
| --------------- | ---------------------- |
| 基础动画播放          | Clip                   |
| BlendSpace      | Clip + Locomotion 样本参数 |
| 步态同步            | GaitData               |
| 步幅匹配            | 原始运动速度及轨迹              |
| Pivot 选择        | 朝向、支撑脚、入出场语义           |
| Motion Matching | 烘焙后的 PoseDatabase      |
| 脚滑诊断            | 脚部接触和姿态采样              |

这样，我们现在设计的 AnimationProfile 不会因为未来引入 MM 而被完全推翻。

MM 数据库应允许针对不同特征 Schema 重新烘焙，而不要求手动修改全部动画资产。

### 十、未来 AD 编辑器应该如何使用 AnimationProfile？

以下是我建议的 AD Studio 中动画绑定模块的初步布局。

### AD · Animation Binding

概念交互原型 · 非实际 Unity Inspector

Direct ClipProfileKV Plan

AP_K125.asset

AnimationProfile

Clip Start

0.00

Clip End

1.00

Timing ModeFitActionDuration

Fade In

0.08 s

Fade Out

0.12 s

时间权威

由 ActionClock 驱动动画采样。

Profile 分析信息

只读摘要

Animation Type

Attack

Source Duration

1.500 s

Markers

3

Gait Data

N/A

Motion Analysis

我认为这里应当保留三种不同复杂度的动画绑定来源：

| 来源               | 使用场景            |
| ---------------- | --------------- |
| Direct Clip      | 简单动作、临时测试       |
| AnimationProfile | 常规正式动画、带分析数据的动画 |
| KV Plan Asset    | 多片段、复杂组合动画的候选入口 |

最终全部解析成统一的运行时 AnimationPlan。

未来甚至可以扩展到随机动作变体、连续片段、方向动画集合、动画叠加等高级播放形式，而不必重写 AD 的核心生命周期。

### 十一、现有 ActionClipDefinition 应该如何演进？

这里我暂时不建议直接重命名。

因为现有 `ActionClipDefinition` 同时承载了：

| 现有字段               | 建议未来归属                            |
| ------------------ | --------------------------------- |
| _clip              | AnimationProfile 或直接 Clip 引用      |
| _duration          | AD 动作时长；独立播放模式可有自身时长              |
| _from / _to        | AnimationBinding，可继承 Profile 默认范围 |
| _rates             | AnimationBinding，可继承默认节奏          |
| _markers           | 保留动作域 Marker，另建 Clip 域 Marker     |
| CreatePreviewMap() | AnimationPlan 编译或预览工具             |

也就是说：

现有 ActionClipDefinition 更像是 AnimationProfile 与 AnimationBinding 的早期混合体。

未来应该逐步拆分职责，而不是简单增加大量字段。

迁移过程中需要保留原有 SO、GUID、Inspector 和调用接口，建立兼容适配器，确保已经验收的拳击、快速刺拳、取消、动作替换、移动恢复等能力不被破坏。

尤其是现有 `ActionKineVanceBinding` 内部持有自己的 `ActionClock`。

这一设计在当前独立实验阶段是合理的，但正式 ADS 接入后，需要确保每个动作只有一个逻辑时间权威，不能让 AD 和 KV 各自推进一套动作时钟。

### 十二、AnimationProfile 后续研究路线

建议作为 AD 与 KV 的独立协同研究专题，暂时不占用现有 AD-R 系列编号。

专题研究进度（建议立项）

### 1 / 12

### 8.3%

AP-00 · 系统导论与现有代码审查

本次初步完成

AP-01 · 资产分类与静态数据结构

待研究

AP-02 · AnimationBinding 与 Profile 复用机制

待研究

AP-03 · 时间域、裁剪、变速与 TimeWarp

待研究

AP-04 · AnimationMarker 与 ADTL 协作

待研究

AP-05 · Root Motion 提取与三轴运动分析

待研究

AP-06 · 步态、支撑脚与足部接触分析

待研究

AP-07 · Start、Stop、Pivot 动画语义

待研究

AP-08 · 骨骼重定向与 GASP 导入工具链

待研究

AP-09 · AnimationProfile 可视化编辑器

待研究

AP-10 · Motion Matching 特征数据与索引

待研究

AP-11 · 资产迁移、编译、缓存与运行时验收

待研究

### 十三、本轮候选研究决议

以下采用临时 AP-R 编号，与 AD 主线的已有决议保持隔离。

| 编号      | 候选决议                                     |
| ------- | ---------------------------------------- |
| AP-R001 | 引入通用 AnimationProfile 描述资产               |
| AP-R002 | AnimationProfile 属于 KV 动画资产体系            |
| AP-R003 | 保留直接绑定 AnimationClip 的能力                 |
| AP-R004 | AnimationProfile 与 AnimationBinding 职责分离 |
| AP-R005 | AD 保留动作逻辑时间权威                            |
| AP-R006 | 所有动画来源统一解析为 AnimationPlan                |
| AP-R007 | 区分 Clip Marker 与 Action Timeline Event   |
| AP-R008 | 原始运动分析与程序化 MotionProfile 分离              |
| AP-R009 | 步态分析数据可跨角色复用                             |
| AP-R010 | Motion Matching 数据库独立烘焙                  |
| AP-R011 | 高级分析数据按需生成与加载                            |
| AP-R012 | 优先兼容迁移 ActionClipDefinition，禁止重复建设       |

以上均为候选决议，不是已经冻结的正式接口。

### 十四、当前研究的限制与下一步

本次实际读取了 GitHub 中的 KV 源码、历史研究书和开发验收记录，也结合了能够恢复的 AD 主线研究内容。

但仍有几个限制：

* 尚未完整审阅 AD-R001 之后的全部原始决议文本。

* GitHub 中的 `infra/kv-migration-snapshot` 不一定等同于你目前本地或云端最新工作区。

* 没有重新运行 Unity，也没有修改源码或创建任何新资产。

* 本文中的 AnimationProfile 数据结构、编辑器原型和 AP 专题编号是新提出的研究方案。

我认为这个专题的优先级很高。

它实际上处于 GASP 动画素材库、KV 动画系统、AD 动作系统、Locomotion、MotionProfile 与未来 Motion Matching 的共同交汇处。

下一轮应当正式进入 AP-01：动画资产分类与静态数据结构研究，进一步精确划分：

AnimationClip、AnimationProfile、AnimationSegment、AnimationBinding、AnimationAnalysisData、TransitionProfile、AnimationPlan 究竟哪些需要成为独立资产，哪些应该仅仅是可序列化对象，哪些只应该存在于运行时。

先把动画资产的组织架构设计清楚，再让 Codex 大规模处理 GASP 动画库。否则随着素材数量和高级功能不断增加，很可能需要反复迁移资产和重构接口。


思考了 29s

### ACD-01 · 动画资产分类与静态数据结构研究

研究主线：ActionClipDefinition（ACD）

本轮正式沿用现有 KV 系统中的 `ActionClipDefinition` 命名，不再引入 AnimationProfile 作为同级资产类型。上一轮 AP 专题编号也相应调整为 ACD。

但是，沿用命名不代表完全沿用现有数据结构。我们需要从目前只服务于单次动作播放的 ACD，逐渐研究出能够支持高级动画功能的正式资产体系。

本轮先不进入代码施工，也不急于冻结 C# 字段，而是研究以下三个问题：

* 我们遇到了什么问题？ 为什么原生 AnimationClip 和现有 ACD 无法完全满足未来需求？

* 我们如何解决？ 怎样组织动画素材、动画描述、播放配置、分析数据和运行时实例？

* 我们需要作出哪些决策？ 哪些类型应该独立成资产，哪些应该内嵌，哪些应该在运行时生成？

ACD 专题研究进度 · 本轮目标

### 2 / 12

### 16.7%

ACD-00 · 系统导论与现有代码审查

ACD-01 · 动画资产分类与静态数据结构

ACD-02 · AnimationBinding 与 ACD 复用机制

ACD-03 — ACD-11 · 后续专题

### 第一部分：我们当前究竟遇到了什么问题？

### 问题 01：现有 ACD 是一个动作播放配置，而不是完整的动画描述资产

我重新读取了 GitHub 中的 [ActionClipDefinition.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ActionClipDefinition.cs?utm_source=chatgpt.com)、[CharacterActionPlayer.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Integration/Animation/CharacterActionPlayer.cs?utm_source=chatgpt.com) 和实际序列化资产。

现有 ACD 的结构相当简单。

ActionClipDefinition.asset

当前实现

_clip

AnimationClip

_duration

动作逻辑时长

_from

裁剪起点

_to

裁剪终点

_rates

相对播放速率节点

_markers

动作进度标记

在现有源码中，`CharacterActionPlayer.StartAction()` 接收 ACD 后，会直接读取这些字段并启动动作。

```csharp
public long StartAction(ActionClipDefinition definition)
{
    if (!definition)
        throw new ArgumentNullException(nameof(definition));

    return StartClip(
        definition.Clip,
        definition.Duration,
        definition.From,
        definition.To,
        definition.ReadRates(),
        definition.ReadMarkers()
    );
}
```

这在当前 KV 独立开发阶段没有问题。

但随着 ADS 正式接入，一个明显的问题就会出现：ACD 已经提前承担了一部分未来 AD 的职责。

| 数据            | 当前所有者  | 未来建议所有者          |
| ------------- | ------ | ---------------- |
| 原始动画          | ACD    | ACD / Clip       |
| 动画默认裁剪区间      | ACD    | ACD              |
| 本次动作实际裁剪区间    | ACD    | AnimationBinding |
| 动作逻辑时长        | ACD    | AD               |
| 默认动画节奏        | ACD    | ACD              |
| 当前动作节奏覆盖      | ACD    | AnimationBinding |
| 原始动画语义 Marker | 尚未独立   | ACD / Analysis   |
| Gameplay 事件   | 尚未正式分离 | ADTL             |

### 解决思路

保留 ACD 的独立播放能力，但将其内部字段重新划分为：

素材描述数据、默认播放配置、可选高级分析数据。

当 ACD 独立使用时，可以使用自己的默认播放配置；当 ACD 被 AD 引用时，由 AnimationBinding 解析实际播放参数。

这样 KV 仍然能够作为独立动画系统存在，不需要依赖 ADS 才能播放 ACD。

### 问题 02：一个 AnimationClip 是否只能对应一个 ACD？

假设我们拥有一段长达 3 秒的攻击动画，其中包含完整的蓄势、挥刀和恢复动作。

设计师可能只想复用其中的一部分。

### 同一动画素材的多种片段定义

假设 K125 原始动画长度为 3 秒三份 ACD 可以引用同一个 AnimationClip，无须生成三份骨骼动画文件。

实际上，现有 KV 已经验证过这种情况。

GitHub 中的 [SO_QuickJab.asset](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Content/Characters/RobotExpressive/SO_QuickJab.asset?utm_source=chatgpt.com) 保存了以下数据：

```yaml
_duration: 0.35
_from: 0.1
_to: 0.65

_rates:
- Progress: 0
  Rate: 1
- Progress: 1
  Rate: 2

_markers:
- Progress: 0.5
  Id: jab
```

它和普通 Punch 共享同一份动画素材。

### 解决思路

允许以下三种资产关系同时存在。

关系 A：直接使用

Clip

KV

关系 B：标准封装

Clip

ACD

KV

关系 C：复用片段

K125.anim

ACD_K125

ACD_Counter

ACD_Charge

不过，也不能为了每一次简单的速度或裁剪调整，就创建新的 ACD。

| 使用场景             | 是否创建新 ACD |
| ---------------- | --------- |
| 临时测试动画           | 不需要       |
| 正式 Run 动画，需要步态分析 | 建议        |
| 普通攻击与强化攻击仅伤害不同   | 不需要       |
| 不同 AD 使用不同动作时长   | 不需要       |
| 多个 AD 共用某个特殊裁剪片段 | 建议        |
| 某次攻击临时调整动画速率     | 不需要       |
| 独立定义蓄力循环片段       | 建议        |

ACD 应当服务于复用，而不是强制为所有动画增加一层资产。

### 问题 03：ACD 是否应该支持循环动画？

当前 `ActionClipDefinition.CreatePreviewMap()` 会拒绝循环 Clip。

但未来我们的动画系统将包含：

| 类型         | 播放特征     |
| ---------- | -------- |
| Attack     | 通常单次     |
| Dodge      | 通常单次     |
| Pivot      | 通常单次     |
| Idle       | 循环       |
| Walk / Run | 循环       |
| Charge     | 起始、循环、释放 |
| Airborne   | 可能循环     |
| Stun       | 可能持续循环   |
| Death      | 单次播放后保持  |

如果继续将 ACD 限制为单次动作，那么 Run、Idle、Sprint 等动画就必须另外设计一套描述资产。

这会重新导致资产体系碎片化。

### 解决思路：将循环属性设计成播放策略

不要仅仅使用一个 `bool Loop`，因为动画自身的导入属性和实际使用方式并不完全相同。

Inherit

继承 Clip 循环属性

Once

播放一次并结束

Loop

重复播放完整区间

LoopSegment

重复播放指定片段

Hold

播放完成后保持末帧

ExternalSample

由外部系统控制采样

例如，一段蓄力动作可以具有以下结构。

三个片段可以分别定义 ACD，但什么时候进入蓄力循环、什么时候退出、是否允许取消，则仍然由 AD 或技能流程系统决定。

这里需要区分：

ACD 定义动画片段具备怎样的播放能力，AD 决定什么时候使用这种能力。

目前 KV 已有部分通用循环播放能力，但裁剪区间循环、跨圈 Marker、循环首尾姿态质量仍需要专项验收，不能仅仅增加枚举就认为已经实现。

### 问题 04：高级动画分析数据存放在哪里？

当前我们准备处理约 1800 个 GASP 动画。

随着高级动画功能的增加，每个动画可能涉及大量额外数据。

| 数据                    | 粒度          | 相对数据量 |
| --------------------- | ----------- | ----- |
| 动画语义标签                | 每个 Clip 或片段 | 很小    |
| 裁剪配置                  | 每个 ACD      | 很小    |
| 默认速率曲线                | 每个 ACD      | 小     |
| Marker                | 每个 Clip 或片段 | 小     |
| Foot Contact          | 每个步态周期      | 小     |
| Root Position         | 逐采样点        | 中等    |
| Root Rotation         | 逐采样点        | 中等    |
| Bone Velocity         | 多骨骼逐帧       | 大     |
| Pose Feature          | 每个 MM 搜索样本  | 大     |
| Motion Matching Index | 数据库级        | 大     |

如果全部内嵌到 ACD 中，将产生几个问题。

同一个 Clip 的多个 ACD 会重复保存分析结果；修改采样算法后需要重新处理全部资产；普通攻击也可能间接加载与自己无关的大量 MM 特征数据。

### 解决思路：区分人工配置和派生分析数据

ACD

人工创作数据

语义、片段、默认节奏、播放配置

AnalysisData

派生分析数据

轨迹、骨骼速度、接触信息、采样结果

AnimationPlanCompiler

按本次播放需求解析相关数据

这里应该建立一个原则：

> 可以通过工具重新生成的数据，不应该与不可替代的人工创作数据混合保存。

例如，原始骨骼采样得到的足部轨迹可以重新生成，但设计师人工修正过的触地时刻不能在重新烘焙时被直接覆盖。

因此分析数据还应当具有两个层次。

| 类型               | 示例           |
| ---------------- | ------------ |
| GeneratedData    | 算法检测出的左脚触地帧  |
| AuthoredOverride | 设计师修正后的左脚触地帧 |

最终消费者读取经过解析的有效数据，而不是直接读取任意一个未经确认的检测结果。

### 同一个 Clip 的分析数据可以共享吗？

可以，但必须满足分析条件兼容。

例如，同一个 Humanoid 动画重定向到两个不同身材的角色时，原始动画时间与 Marker 可能能够共享，而真实足部高度、步幅、骨骼位置分析不一定能够完全共享。

因此分析数据的身份不能只由 AnimationClip 决定，还需要考虑骨架、采样率、分析算法及版本。

### 问题 05：ACD 不应该强制采用统一的巨型数据结构

如果我们设计出这样一个类型：

```csharp
public class ActionClipDefinition : ScriptableObject
{
    public AnimationClip Clip;

    public AttackData Attack;
    public GaitData Gait;
    public PivotData Pivot;
    public JumpData Jump;
    public LandingData Landing;
    public MotionMatchingData MotionMatching;

    // 未来不断增加……
}
```

那么每增加一种动画功能，都需要修改 ACD 核心结构。

最终 ACD 将成为一个包含大量无效字段、特殊判断和系统耦合的巨型资产。

### 解决思路：核心数据与可选能力模块分离

ACD Core

所有 ACD 共享的最小描述

Clip · Segment · Semantic · PlaybackDefaults

MarkerData

语义时间标记

MotionData

原始运动分析

GaitData

步态与足部接触

TurnData

旋转与转向特征

AirborneData

离地与落地分析

PoseData

姿态分析

SyncData

同步标记

QualityData

动画质量检测

各模块为候选能力，不代表当前必须各自创建一个 SO。

不同 ACD 根据实际需要拥有不同能力。

### ACD 能力配置示意

Idle

Run

Pivot

Attack

Jump

Landing

ACD_Run

建议模块：6/8

MarkerData

建议启用

MotionData

建议启用

GaitData

建议启用

TurnData

非必需

AirborneData

非必需

PoseData

建议启用

SyncData

建议启用

QualityData

建议启用

仅用于说明不同动画类别的能力组合，不是固定的模块准入规则。

第一版本不必立即开发复杂的插件式模块注册机制。

优先采用明确的、可选的数据结构和引用。只有当扩展数量、团队开发边界和真实需求足以证明必要性时，再引入多态模块、序列化注册和插件扩展机制。

### 第二部分：ACD 正式资产体系设计

### 6\. 哪些对象应该成为独立资产？

这是本轮最核心的架构研究。

我们不能看到一个概念，就为它创建一个 ScriptableObject。

是否成为独立资产，应取决于复用需求、生命周期、数据体积、编辑需求和加载边界。

| 类型                     | 推荐存储形式        | 核心理由          |
| ---------------------- | ------------- | ------------- |
| AnimationClip          | Unity 原生资产    | 保存完整骨骼动画      |
| ActionClipDefinition   | SO            | 可编辑、共享的动画定义   |
| AnimationSegment       | 内嵌结构          | 描述起止范围        |
| AnimationBinding       | 内嵌对象          | 描述消费者如何使用 ACD |
| PlaybackDefaults       | 内嵌对象          | 保存默认播放参数      |
| MarkerTrack            | 小型内嵌数据或共享分析引用 | 根据复用需求决定      |
| GaitData               | 分析数据中的可选模块    | 支持跨角色、跨配置复用   |
| AnimationAnalysisData  | 可选独立派生资产      | 支持重新烘焙和共享     |
| TransitionProfile      | 可选共享 SO       | 复用过渡策略        |
| LocomotionProfile      | 独立 SO         | 描述角色移动动画集合    |
| MotionProfile          | 独立 SO         | 描述计划运动        |
| MotionMatchingDatabase | 独立数据库资产       | 集中存储大量搜索数据    |
| AnimationPlan          | 不可变运行时对象      | 保存解析后的执行方案    |
| PlaybackInstance       | 运行时实例         | 保存单次播放状态      |

值得注意的是，AnimationPlan 不应该默认成为一个需要设计师手动创建的 SO。

未来如果确实需要配置多片段组合、动画序列或混合图，可以设计对应的作者资产，再由编译器生成 AnimationPlan。

这比直接让设计师编辑运行时 Plan 更合理。

### 7\. 完整静态资产关系

实线表示概念上的数据解析方向，虚线表示可选关联。并非 C# 程序集的直接依赖关系。

这样 ACD 不只是服务于 AD。

它还能够被 Locomotion、AI 表现系统、过场动画、角色预览工具和未来 Motion Matching Provider 使用。

### 8\. ACD V1 候选结构

以下是本轮提出的概念性静态结构，尚不作为正式施工代码。

```csharp
public sealed class ActionClipDefinition
    : ScriptableObject
{
    // 资产结构版本
    public int SchemaVersion;

    // 原始动画及默认片段
    public AnimationClip Clip;
    public AnimationSegment Segment;

    // 动画语义描述
    public AnimationSemanticData Semantics;

    // 独立播放时的默认配置
    public PlaybackDefaults Defaults;

    // 人工动画标记
    public AnimationMarkerTrack Markers;

    // 可选分析数据
    public AnimationAnalysisData Analysis;
}
```

其中值得进一步拆解的是 Segment、Semantics 和 Defaults。

### 8.1 AnimationSegment

```csharp
[Serializable]
public struct AnimationSegment
{
    public float From;
    public float To;
}
```

建议继续沿用现有 ACD 的归一化裁剪机制。

不重复保存 `ClipLength`，而是在解析时通过 Clip 获得实际长度。编辑器可以同时显示秒数、帧号和百分比，但内部需要明确唯一存储口径。

### 8.2 AnimationSemanticData

```csharp
[Serializable]
public class AnimationSemanticData
{
    public string[] Tags;
    public string Variant;
}
```

这里暂时只表达素材语义。

例如：

```text
Animation.Locomotion.Run
Animation.Direction.Forward
Animation.Style.Combat
Animation.Weapon.Sword
```

不要在这里保存攻击伤害、体力消耗、技能等级等 Gameplay 数据。

具体标签系统是否复用工程已有的 GameplayTag 基础设施，可以留待后续研究，但即使复用底层容器，也必须保持动画素材标签和实体运行时状态的语义隔离。

### 8.3 PlaybackDefaults

```csharp
[Serializable]
public class PlaybackDefaults
{
    public PlaybackMode Mode;
    public TimingMode Timing;

    public float DefaultDuration;
    public float DefaultSpeed;

    public RateKnot[] RateCurve;
}
```

这里有一个特别重要的约束：

`DefaultDuration` 和 `DefaultSpeed` 并非同时生效，而是由 `TimingMode` 决定哪一个具有实际意义。

例如 FitDuration 模式只读取默认时长，FixedRate 模式才使用固定倍率。

现有 KV 的 `RateKnot` 分段线性积分实现应该优先继承，不必为了统一字段形式立即改成 Unity AnimationCurve。

### 第三部分：静态数据设计中的关键工程问题

### 9\. 多层参数覆盖如何处理？

这是以后 AD、ACD、Locomotion 互相协作时一定会遇到的问题。

假设 ACD 默认播放时长是 1 秒，但普通攻击的 AD 要求 0.8 秒，强化攻击要求 1.4 秒，而角色又具有动态攻速加成。

那么最终应该以谁为准？

Clip Native

原始素材属性

ACD Defaults

资产默认配置

AnimationBinding

消费者显式覆盖

AnimationPlan

经过校验的最终配置

Runtime Modifiers

攻速、HitStop 等运行时控制

建议使用显式覆盖机制，而不是简单地判断字段是否为零。

例如不能写成：

```csharp
float speed = overrideSpeed == 0
    ? acd.DefaultSpeed
    : overrideSpeed;
```

因为零速率可能是合法的冻结操作。

正确的设计思路是明确区分：

`Inherit`：继承默认值。

`Override`：使用显式配置值。

`Disabled`：明确关闭对应功能（适用于可以关闭的能力）。

最终由解析器一次性生成不可变 AnimationPlan，避免运行时各个模块反复读取不同来源并重新计算。

### 10\. ACD 的 Marker 到底采用哪一种时间坐标？

这是本轮发现的一个实际历史兼容问题。

现有 `SO_QuickJab.asset` 中：

```yaml
_from: 0.1
_to: 0.65

_rates:
- Progress: 0
  Rate: 1
- Progress: 1
  Rate: 2

_markers:
- Progress: 0.5
  Id: jab
```

这里的 Marker 0.5 并不是原始 Clip 的 50%。

根据现有 `ActionKineVanceBinding` 的实现，它使用的是 ActionProgress。

同时，速率曲线通过积分计算，将 ActionProgress 映射到 ClipProgress。

### 现有 SO_QuickJab 时间域复现

参数来自真实 GitHub 资产，计算复现现有分段线性积分逻辑。

动作逻辑进度

50.0%

Action Time

0.1750s / 0.35s

Segment Time

41.67%

Source Clip Time

32.92%

动作逻辑进度

### 50.0%

原始动画采样位置

### 32.92%

定位到现有 jab Marker

当动作执行到 50% 时：

| 时间域                | 实际位置   |
| ------------------ | ------ |
| ActionTime         | 0.175s |
| ActionProgress     | 50%    |
| SegmentProgress    | 41.67% |
| SourceClipProgress | 32.92% |

这四个数据完全不同。

如果我们将旧 ACD 的 Marker 直接迁移为 Clip Marker，就会改变原有触发时间。

因此，本轮建议至少明确以下时间域。

| TimeDomain           | 适用对象          |
| -------------------- | ------------- |
| SourceClipNormalized | 原始素材 Marker   |
| SegmentNormalized    | 裁剪片段局部 Marker |
| ActionNormalized     | ADTL 与动作局部事件  |
| GaitPhase            | 循环步态同步        |
| RealSeconds          | 明确要求现实时间的事件   |

未来新增的 ACD 素材语义 Marker，优先采用 SourceClipNormalized；而旧版动作 Marker 必须保留现有时间语义，不能静默转换。

### 11\. 动画素材缺失高级数据时怎么办？

1800 个动画不可能在同一天全部完成分析。

假设某个 Run 动画没有标定左右脚接触时刻。

系统可能有三种处理方式。

| 策略           | 后果              |
| ------------ | --------------- |
| 强制拒绝所有播放     | 基础功能也无法使用       |
| 自动假设接触时刻     | 可能产生错误同步和脚滑     |
| 按能力降级或拒绝特定功能 | 保留基础播放，同时避免虚假分析 |

我建议选择第三种。

ACD_RunForward

假设性能力检测

基础播放

可用

循环播放

可用

CrossFade

可用

普通 BlendSpace

可用

步态相位同步

缺少 GaitData

步幅匹配

缺少有效运动分析

Motion Matching

尚未烘焙数据库

关键是建立 Capability Validation（能力校验），而不是单一的 `IsValid`。

一个 ACD 可以通过基础播放校验，却不具备步态同步所需的数据。

对于不同消费者，应当分别定义其最低能力需求。例如 MM 数据库构建器可以拒绝缺少必要姿态特征的动画，而普通 KV Player 仍然允许播放该 Clip。

### 12\. 大规模动画导入时如何避免资产失控？

未来 GASP 工具链应当具有明确的增量处理机制。

```mermaid
flowchart TD
    A[FBX 动画素材] --> B[Unity 导入与骨骼重定向]
    B --> C[AnimationClip]
    C --> D[动画分类与基础检查]
    D --> E[动画素材库登记]
    E --> F{需要正式描述?}
    F -->|是| G[生成或更新 ACD]
    F -->|否| H[保留原始 Clip]
    G --> I{需要高级分析?}
    I -->|是| J[按需烘焙 AnalysisData]
    I -->|否| K[可直接使用]
    J --> L[人工检查与修正]
    L --> M[能力验证]
```

例如，以下只是一个数据组织示例。

```text
Animations/
├── Source/
│   ├── RunForward.fbx
│   ├── RunBackward.fbx
│   └── Pivot180_L.fbx
│
├── Definitions/
│   ├── ACD_RunForward.asset
│   ├── ACD_RunBackward.asset
│   └── ACD_Pivot180_L.asset
│
├── Analysis/
│   ├── ANA_RunForward.asset
│   └── ANA_Pivot180_L.asset
│
├── Databases/
│   └── MM_Locomotion.asset
│
└── TransitionProfiles/
    └── TP_Locomotion.asset
```

需要特别注意，源动画只有一份。

ACD 与 AnalysisData 都通过引用组织资源，不复制完整的骨骼动画曲线。

同时应区分源资源、人工创作资源、生成资源，避免工具每次重新执行时覆盖设计师已经完成的修改。

### 第四部分：静态数据与运行时状态的边界

### 13\. ACD 可以保存当前播放时间吗？

不可以。

这是 KV 以前研究 `AnimationPlan` 与 `PlaybackInstance` 时已经明确讨论过的原则。

假设三个实体正在播放同一个 ACD。

ACD_K125.asset

共享静态数据

Player A

### 20%

独立实例

Enemy B

### 60%

独立实例

Enemy C

### 90%

独立实例

三个实体可以共享 ACD，也可以共享完全兼容的不可变 AnimationPlan，但不能共享运行时播放状态。

| 数据           | 应当存放的位置               |
| ------------ | --------------------- |
| 原始 Clip      | ACD                   |
| 默认裁剪区间       | ACD                   |
| 默认 Marker    | ACD                   |
| 解析后的采样方案     | AnimationPlan         |
| 当前播放时间       | PlaybackInstance      |
| 当前混合权重       | Graph State           |
| 当前 Marker 游标 | PlaybackInstance      |
| 动态攻速         | ActionInstance 或播放控制器 |
| 当前支撑脚        | Gait Runtime          |
| 本次动作是否取消     | ActionInstance        |

尤其是同一角色连续释放同一个动作时，旧动作可能仍然处于淡出阶段，新动作已经开始播放。

同一个 ACD 不等于同一个播放实例。

这也是我们未来做连续中断、惯性化、上半身叠加和多动画混合时的重要前提。

### 第五部分：本轮候选决议

上一轮的 AP-R001—AP-R012 建议统一迁移为 ACD-R001—ACD-R012，并将原本的 AnimationProfile 命名替换为 ACD。

本轮从 ACD-R013 开始继续编号。

除你已经确定的 ACD 正式命名之外，以下仍然属于候选研究决议。

### ACD-R013—R022：资产与职责

| 编号   | 决议内容                                  |
| ---- | ------------------------------------- |
| R013 | 保留现有 ActionClipDefinition 类型名称与资产兼容性  |
| R014 | ACD 是 KV 的动画定义资产，不是 Gameplay 动作定义     |
| R015 | ACD 不强制与 AnimationClip 一一对应           |
| R016 | 一个 Clip 允许被多个 ACD 以不同片段方式引用           |
| R017 | 简单动画允许绕过 ACD 直接使用 Clip                |
| R018 | ACD 支持独立播放所需的默认配置                     |
| R019 | AnimationBinding 描述具体消费者对 ACD 的使用方式   |
| R020 | AnimationSegment 优先采用内嵌可序列化结构         |
| R021 | AnimationPlan 优先作为解析后的不可变对象，而非手工配置 SO |
| R022 | ACD 不保存任何单次播放的可变运行时状态                 |

### ACD-R023—R032：高级功能与分析数据

| 编号   | 决议内容                                 |
| ---- | ------------------------------------ |
| R023 | ACD 的长期能力不局限于非循环动画                   |
| R024 | 循环、单次、片段循环和外部采样采用明确播放策略              |
| R025 | 高级分析数据与 ACD 核心人工配置分离                 |
| R026 | 多个 ACD 允许共享兼容的 AnimationAnalysisData |
| R027 | 分析数据需要记录分析算法、采样条件及版本                 |
| R028 | 自动生成数据不得静默覆盖人工标定结果                   |
| R029 | 按实际需求启用高级分析模块，避免巨型 ACD               |
| R030 | 通过能力校验判定能否使用高级功能                     |
| R031 | 数据缺失时允许基础播放，高级能力显式降级或拒绝              |
| R032 | Motion Matching 特征数据库独立于 ACD 核心资产    |

### ACD-R033—R042：解析、迁移与工程治理

| 编号   | 决议内容                                   |
| ---- | -------------------------------------- |
| R033 | 素材语义标签与实体 Gameplay 状态标签隔离              |
| R034 | 默认播放时长和固定倍率通过时间策略决定权威                  |
| R035 | 绑定参数采用显式覆盖机制，不以零值判断是否继承                |
| R036 | 明确区分 Clip、Segment、Action 与 Gait 时间域    |
| R037 | 保留旧 ACD Marker 的原始 ActionProgress 语义   |
| R038 | 新增素材语义 Marker 优先使用 SourceClip 时间域      |
| R039 | ACD 应具有静态数据结构版本及迁移机制                   |
| R040 | 批量导入与分析应支持重复执行和增量更新                    |
| R041 | ACD、Clip 与分析数据通过引用复用，不复制骨骼动画           |
| R042 | 正式 ADS 接入时，不允许 AD 和 KV 同时拥有同一动作的逻辑时间权威 |

继承候选决议

### 12

本轮新增

### 30

累计候选决议

### 42

### 第六部分：后续研究路线

| 章节     | 核心研究问题                      | 进度   |
| ------ | --------------------------- | ---- |
| ACD-00 | 系统导论与现有源码审查                 | 初步完成 |
| ACD-01 | 动画资产分类与静态数据结构               | 本轮完成 |
| ACD-02 | AnimationBinding 与 ACD 复用机制 | 下一轮  |
| ACD-03 | 时间域、裁剪、变速与 TimeWarp         | 待研究  |
| ACD-04 | AnimationMarker 与 ADTL 协作   | 待研究  |
| ACD-05 | Root Motion 与三轴运动分析         | 待研究  |
| ACD-06 | 步态、支撑脚与足部接触                 | 待研究  |
| ACD-07 | Start、Stop、Pivot 动画语义       | 待研究  |
| ACD-08 | 骨骼重定向与 GASP 工具链             | 待研究  |
| ACD-09 | ACD 可视化编辑器                  | 待研究  |
| ACD-10 | Motion Matching 特征与索引       | 待研究  |
| ACD-11 | 编译、缓存、迁移与运行时验收              | 待研究  |

### 本轮证据与研究限制

本轮继续读取了 GitHub 中的实际 C# 源码、QuickJab 序列化资产及两个程序集的依赖配置。现有 `Arpg.Integration.ActionAnimation` 同时引用 Gameplay.Action 和 Presentation.Animation，而动画程序集本身没有反向引用动作程序集，这为后续保持 KV 独立性提供了良好基础。

本轮仍以 `infra/kv-migration-snapshot` 为源码基线，尚未确认云端最新工作区是否存在更新，也没有完整核查 AD-R001—AD-R800 的所有原始决议。提出的数据结构、能力模块、覆盖策略和决议编号均为研究候选，没有修改 GitHub 仓库，没有进行 Unity 编译或测试。

### 下一轮 · ACD-02 研究导论

AnimationBinding 与 ACD 的复用、解析及覆盖机制。

下一轮需要深入研究一个更加复杂的问题：AD 究竟应该如何引用动画？

现在我们可能只有一个 ACD，但未来可能需要随机攻击变体、八方向闪避、上下半身动画叠加、蓄力三阶段播放、武器类型差异、受击方向选择，以及根据当前姿态选择最佳动画起始帧。

这些能力显然已经超出了一个简单的 `ActionClipDefinition` 引用字段能够表达的范围。

因此 ACD-01 解决的是如何定义一份可复用的动画资产。

ACD-02 要解决的是如何将一份或多份动画资产组织成某个具体动作的表现方案，同时不让 AD 侵入 KV 的内部实现。

这将是整个 ADS 与 KV 正式对接过程中最关键的接口设计之一。

### ACD-02 · AD 与 ACD 解耦、动画绑定及配置权威研究

你提出的这个问题，实际上是对上一轮 ACD 设计的一次重要修正。

我们不应该仅仅在 AD 与 AnimationClip 之间增加一层 ACD 引用，而应该借此机会，重新审查 AD 原有静态数据中哪些属于动作定义，哪些属于动画素材定义，哪些属于动画使用配置。

此前 AD 研究中的部分动画字段，是在 ACD 尚未正式确立的情况下设计的。因此，随着 KV 动画系统逐渐成熟，AD 的静态数据结构也需要进行相应迭代。

本轮先确定一个新的架构方向：

* AD 不再直接持有 AnimationClip。

* ACD 持有 AnimationClip 及与动画素材本身相关的数据。

* AD 继续持有动作 Duration、动画播放速率曲线，以及该动作独有的动画使用配置。

* KV 负责解析、采样、混合与执行，而不是替代 AD 制定动作节奏。

这里最重要的判断标准不是一个字段是否与动画有关，而是谁拥有修改该字段的权利，以及修改后应该影响哪些对象。

### 一、重新理解 AD 与 ACD 的关系

此前的 AD 数据组织方式

ActionDefinition

动作身份、生命周期、战斗规则

AnimationClip

动画裁剪区间

动画素材标记

Duration

SpeedCurve

ADTL · MotionBinding

引入 ACD 后的候选组织方式

AD · 动作定义

Duration SpeedCurve AnimationBinding ADTL MotionBinding Gameplay Rules

ACD · 动画定义

AnimationClip SourceRange Clip Markers Motion Analysis Gait Analysis Rig Compatibility

AD 通过 AnimationBinding 引用 ACD

KV Resolver

解析 AD 的使用需求与 ACD 的素材信息

AnimationPlan → KV Runtime

从这里开始，我们应该建立三个独立的概念。

| 对象               | 核心问题            |
| ---------------- | --------------- |
| AD               | 游戏角色正在执行什么动作？   |
| ACD              | 可供播放的动画素材是什么？   |
| AnimationBinding | 这个动作希望如何使用动画素材？ |

AnimationBinding 可以内嵌在 AD 中，不需要额外创建一个独立 SO。

这样从设计师的角度看，仍然是在 AD Inspector 中配置完整动作；但是从数据所有权和代码实现来看，动画素材已经与动作定义分离。

### 二、问题一：为什么 Duration 和 SpeedCurve 必须继续属于 AD？

假设我们使用同一段 K125 攻击动画制作三个不同的战斗动作。

ACD_K125.asset

引用 K125.anim · 假设原始时长 1.5s

普通攻击

### 0.8s

均衡节奏

重型攻击

### 1.8s

慢蓄力、快挥刀

快速反击

### 0.4s

快速启动

它们使用的是同一个 ACD，却具有完全不同的动作手感。

如果将 Duration 和 SpeedCurve 放在 ACD 中，那么修改重型攻击的前摇，就可能影响普通攻击。

为了避免这种影响，设计师只能不断复制 ACD。

最终就会出现：

```text
ACD_K125_Normal
ACD_K125_Heavy
ACD_K125_Heavy_Faster
ACD_K125_Counter
ACD_K125_Counter_Buff
```

这些资产之间并没有真正的动画素材差异，只是动作使用方式不同。

这是不合理的资产膨胀。

### 解决思路

将时长区分为三个概念：

| 时长               | 所有者           | 是否可编辑    |
| ---------------- | ------------- | -------- |
| SourceClipLength | AnimationClip | 原始素材属性   |
| SegmentLength    | ACD 片段范围计算    | 通过裁剪间接改变 |
| ActionDuration   | AD            | 动作设计师配置  |

同时，将速度划分为三个概念：

| 速度                   | 所有者                   | 含义         |
| -------------------- | --------------------- | ---------- |
| NativeMotionSpeed    | ACD 分析数据              | 原始动画运动速度   |
| PlaybackRateCurve    | AD 的 AnimationBinding | 动画表现节奏     |
| ActionRateMultiplier | ActionInstance        | 动态攻速等运行时倍率 |

这三个速度不能混为一谈。

### 交互实验：同一 ACD，不同 AD 的动作节奏

ACD_K125

固定源动画时长 1.5s · 完整片段

AD.Duration

### 1.00s

AD.AnimationBinding.PlaybackRateCurve

均匀播放

慢蓄力、快挥刀

快起手、慢恢复

当前动作进度

40%

ActionTime

### 0.400s

ClipTime

### 0.210s

实际动画完成度

### 14.0%

瞬时动画播放倍率

### 1.69×

采用现有 KV 的速率积分归一化思想。修改 AD 时长和速率曲线不会改变 ACD 源数据。

这里既保留了之前 KV 已经实现的积分映射能力，也明确了这部分配置数据应由 AD 持有。

### 三、问题二：AD 持有动画速率曲线，是否依旧与动画系统耦合？

这是一个需要区分的问题。

拥有动画使用配置，不等于拥有动画执行实现。

AD 本身就是一个动作定义系统，必然需要描述动作表现需求。如果为了追求绝对解耦，连动画播放节奏、动画绑定关系都不允许 AD 描述，那么 AD 就失去了作为完整动作创作入口的意义。

真正需要解除的是实现耦合。

| AD 的行为                     | 是否合理 |
| -------------------------- | ---- |
| 引用 ACD                     | 合理   |
| 配置动作时长                     | 合理   |
| 配置动画播放节奏                   | 合理   |
| 配置动作的动画过渡需求                | 合理   |
| 查询 ACD 的可用能力摘要             | 合理   |
| 请求 KV 播放动画                 | 合理   |
| 直接访问 AnimationClip 进行采样    | 不建议  |
| 直接操作 AnimationClipPlayable | 不允许  |
| 自己实现动画混合算法                 | 不允许  |
| 自己进行骨骼重定向                  | 不允许  |
| 自己管理 PlayableGraph         | 不允许  |
| 直接计算 Motion Matching 特征距离  | 不允许  |

因此，未来 AD 应该是一套动画需求的声明者，而不是动画算法的实现者。

例如 AD 配置：

```text
Duration = 0.8s

AnimationBinding
├── Source = ACD_K125
├── TimingMode = FitActionDuration
├── RateCurve = 慢起手、快挥刀
├── FadeIn = 0.08s
└── Layer = FullBody
```

AD 不需要知道 KV 内部使用的是手动采样、AnimationMixerPlayable，还是未来的 Inertialization。

只要 KV 满足约定的播放契约即可。

### 四、问题三：动画裁剪区间应该属于 AD 还是 ACD？

这个问题不像 Duration 那么容易判断。

因为裁剪具有两种不同的含义。

### 4.1 素材级裁剪

例如一个原始动画文件包含了多余的准备姿态和无效帧，我们需要将有效素材区间固定下来。

这是 ACD 的职责。

### 4.2 使用级裁剪

例如一个特殊反击动作，只想使用正常攻击动画的挥刀阶段。

这是 AnimationBinding 的使用需求。

### 双层裁剪机制

假设：

* ACD 的有效范围为源动画 10%—90%。

* AD 使用 ACD 有效范围中的 25%—75%。

那么最终的原始 Clip 采样区间为：

a=0.1+(0.9-0.1)\\times0.25=0.3b=0.1+(0.9-0.1)\\times0.75=0.7

这种方式能够支持更高级的素材复用。

不过我建议第一阶段 AD 默认使用完整 ACD 范围，只有真正需要时才启用二次裁剪。不能让每个普通动作的 Inspector 都出现大量重复的裁剪字段。

### 五、问题四：ACD 与 AD 字段的完整归属审查

下面这张表可以作为后续重新审查 AD-02 静态数据结构的重要依据。

| 配置项                  | 建议归属                                    |
| -------------------- | --------------------------------------- |
| AnimationClip 引用     | ACD                                     |
| 原始 Clip 时长           | Clip，ACD 提供查询                           |
| 原始采样帧率               | Clip                                    |
| 素材有效裁剪区间             | ACD                                     |
| 动画语义标签               | ACD                                     |
| 原生循环属性               | Clip                                    |
| 片段循环适用性              | ACD                                     |
| 原始 Root Motion 数据    | ACD Analysis                            |
| 原始运动速度               | ACD Analysis                            |
| 动画逐帧运动轨迹             | ACD Analysis                            |
| 左右脚接触区间              | ACD Analysis                            |
| Gait Phase           | ACD Analysis                            |
| Pivot 转向特征           | ACD Analysis                            |
| 起跳、腾空、落地标记           | ACD                                     |
| 骨架兼容性信息              | ACD                                     |
| 素材质量检查结果             | ACD Analysis                            |
| 动作基础 Duration        | AD                                      |
| 动画播放速率曲线             | AD.AnimationBinding                     |
| 本次动作动画裁剪             | AD.AnimationBinding                     |
| 本次循环播放策略             | AD.AnimationBinding                     |
| 本次播放完成策略             | AD.AnimationBinding                     |
| 动画层级、Mask 使用策略       | AD.AnimationBinding                     |
| 淡入淡出配置               | AD.AnimationBinding / TransitionProfile |
| 动作阶段定义               | AD / ADTL                               |
| 动作取消窗口               | AD / ADTL                               |
| 攻击判定窗口               | ADTL                                    |
| MotionProfile 引用     | AD.MotionBinding                        |
| Motion Matching 特征索引 | MM Database                             |
| 动态攻速                 | ActionInstance                          |
| 实际动画采样时间             | KV Runtime                              |
| 当前动画混合权重             | KV Runtime                              |

这里还有一个原则：有些配置可以来自多个地方，但最终只能有一个解析结果。

例如过渡配置可能来自全局默认值、共享 TransitionProfile 或具体 AD 的局部覆盖。但不能三个系统同时执行各自的淡入淡出。

### 六、问题五：ACD 的 Marker 与 ADTL 如何进一步解耦？

这个问题以后在 AD Studio 的可视化时间轴中尤其重要。

假设 ACD 保存以下动画标记：

```text
ACD_K125

Source Clip Markers
├── 0.12  WeaponRaise
├── 0.42  WeaponSwing
├── 0.58  SwingEnd
└── 0.85  RecoveryPose
```

这些 Marker 描述的是动画中真实发生的姿态变化。

而 ADTL 中保存的是动作规则。

### 素材时间轴与动作时间轴

示例数值。ACD 标记经过 TimeWarp 映射后，可在 ADTL 中显示对应的动作时间。

我建议未来 ADTL 支持两种创作方式。

\*\*独立时间配置：\*\*设计师直接设置攻击判定窗口，不依赖动画 Marker。

\*\*Marker 锚定配置：\*\*设计师明确选择某个 ACD Marker 作为时间参考，并设置偏移量。

例如攻击判定可以锚定在 WeaponSwing 对应的动作时间上，也可以提前若干动作时间单位开启。

但是这仍然是 ADTL 的配置决议，而不是 ACD 主动触发攻击判定。

这意味着未来替换 ACD 时：

* 独立配置的 ADTL 时间不自动改变。

* 锚定 Marker 的 ADTL 可以根据规则重新解析。

* 如果新 ACD 缺少对应 Marker，需要显式报告绑定错误。

这样既能够保证动画与战斗表现同步，又不破坏 Gameplay 权威。

### 七、ACD 的正式迭代方向

结合前面的研究，我认为上一轮提出的 ACD 结构还需要进一步精简。

ACD 不应该继续保存面向具体动作的 `DefaultDuration` 与 `RateCurve` 作为长期核心字段。

现有实现中的这些字段，是 KV 独立验证动作播放能力时形成的历史结构。

### 7.1 ACD V2 候选结构

```csharp
public sealed class ActionClipDefinition
    : ScriptableObject
{
    public int SchemaVersion;

    // 素材来源
    public AnimationClip Clip;

    // 素材有效区间
    public AnimationSegment SourceRange;

    // 动画语义
    public AnimationSemanticData Semantics;

    // 素材时间域标记
    public AnimationMarkerTrack ClipMarkers;

    // 骨架与重定向约束
    public RigCompatibilityData RigCompatibility;

    // 可选高级分析
    public AnimationAnalysisData Analysis;
}
```

这是概念结构，并非可以直接替换现有代码的正式实现。

ACD 的长期建设重点应该转向以下方向：

ACD Core

动画引用、有效片段、语义分类

ACD Marker

动画语义时刻与时间标记

ACD Motion Analysis

XYZ 位移、旋转、速度、累计轨迹

ACD Gait Analysis

步态相位、支撑脚、脚部接触

ACD Turn Analysis

Pivot、旋转角、入场及出场方向

ACD Pose Analysis

骨骼姿态及可搜索特征来源

ACD Validation

素材质量、兼容性及能力检查

ACD Authoring

隔离预览、分析、可视化编辑

这些能力都在加强 ACD 对动画素材的描述能力，而不是让 ACD 逐渐变成另一个 AD。

### 7.2 ACD 是否还能脱离 AD 独立播放？

可以。

但需要明确，一个动画资产可以独立播放，不代表它必须拥有动作逻辑时长。

KV 可以提供独立的播放请求，显式指定播放倍率、裁剪、过渡等参数。

概念示例：

```csharp
kv.Play(acd);
```

默认使用素材有效区间和自然播放速度。

也可以：

```csharp
kv.Play(acd, playbackOptions);
```

由调用者指定额外的播放参数。

因此，ACD 即使不持有 AD 的 Duration 和 SpeedCurve，KV 依旧能够独立作为完整的动画系统存在。

Direct Clip 模式也可以继续保留在 KV 底层，用于实验、预览及其他非 AD 消费者。

但正式 AD 不再提供 Direct Clip 绑定选项。 这是对上一轮候选决议的重要修改。

### 八、AD 的静态数据结构如何调整？

下面是仅用于研究 AD 与动画相关部分的候选结构，不代表重写完整的 AD-02。

```csharp
public sealed class ActionDefinition
    : ScriptableObject
{
    // 动作身份
    public ActionIdentity Identity;

    // 动作基础时长
    public float Duration;

    // 动画使用配置
    public AnimationBinding Animation;

    // 动作时间轴
    public ActionTimeline Timeline;

    // 运动绑定
    public MotionBinding Motion;

    // 其他 Gameplay 配置
}
```

AnimationBinding 作为 AD 内部的独立可序列化对象。

```csharp
[Serializable]
public sealed class AnimationBinding
{
    // 不再直接引用 AnimationClip
    public ActionClipDefinition Source;

    // 可选的使用范围覆盖
    public SegmentOverride Range;

    // 动画时间映射策略
    public AnimationTimingPolicy Timing;

    // 本动作独有的速率曲线
    public RateKnot[] RateCurve;

    // 动画层级使用策略
    public AnimationLayerBinding Layer;

    // 动画过渡需求
    public TransitionBinding Transition;

    // 本次播放结束策略
    public AnimationCompletionPolicy Completion;
}
```

这里有两个重要细节。

第一，Duration 不应当再在 AnimationBinding 中重复定义。整个动作的基础时长由 AD 持有，动画映射时引用这个时长。

第二，速率曲线虽然由 AD 持有，但曲线的积分、校验、采样和求值逻辑仍然由 KV 或双方约定的时间映射组件负责。

AD 可以拥有数据，而不拥有对应算法。

对于蓄力、持续施法、无限循环等没有预先确定结束时间的动作，则需要额外的生命周期与阶段时间策略，不能强制所有 AD 都依靠固定 Duration 完成。

### 九、问题六：AD 引用 ACD，程序集是否仍然存在依赖？

存在，但这是正常的数据契约依赖。

我们需要避免的是 AD 与 KV Runtime 互相引用。

现有 GitHub 源码已经拥有三个程序集边界：

```text
Arpg.Gameplay.Action

Arpg.Presentation.Animation

Arpg.Integration.ActionAnimation
```

未来随着 AD 正式引用 ACD，可以进一步研究动画数据契约与 KV Runtime 是否需要分离。

箭头表示候选代码依赖方向。最终程序集拆分需要依据真实代码规模决定。

这样，ACD 虽然从产品职责上属于 KV 动画体系，但它的数据类型不必依赖 PlayableGraph、Animator 控制器或任何动画执行实现。

不过目前没有必要仅仅为了这个架构图立即拆分 asmdef。优先确定契约，再根据实际依赖关系判断是否需要增加独立程序集。

### 十、未来 AD 与 KV 的运行时调用方式

之前读取的 `ActionKineVanceBinding` 内部持有 ActionClock。

正式 ADS 接入后，这个结构需要进行调整。

因为 AD 已经有自己的 ActionInstance 和 ActionClock，不能再由 KV 创建另一个动作逻辑时间权威。

ActionDefinition

读取动作配置与 ACD 引用

ActionInstance

生成本次动作独立实例

ActionClock

推进唯一动作逻辑时间

AD-KV Adapter

提交动画绑定与时间信息

AnimationPlan

解析 ACD、裁剪、速率、过渡配置

KV PlaybackInstance

管理播放句柄、姿态权重和 Marker 游标

PlayableGraph

输出最终骨骼姿态

在实际运行中，ActionClock 提供逻辑进度，KV 根据 AnimationPlan 将逻辑进度映射为 ClipTime。

但是 KV 不需要理解：

* 这个动作为什么被执行。

* 角色是否消耗了体力。

* 这个动作属于哪个技能。

* 当前攻击是否能够取消。

* 是否命中敌人。

反过来，AD 也不需要了解 KV 使用几个 Playable 节点实现混合。

这才是我们需要实现的双向解耦。

### 十一、MotionProfile 是否也应该通过 ACD 引用？

我建议不要这么做。

MotionProfile 和动画之间确实存在紧密的对应关系，但它们依旧属于不同性质的数据。

AD_K125

AnimationBinding

ACD_K125

KV

输出骨骼姿态

MotionBinding

MP_K125

Motion / KCC

输出实体位移

同一个 ACD 可以用来制作：

| 动作   | MotionProfile |
| ---- | ------------- |
| 原地攻击 | 无前进位移         |
| 普通攻击 | 前进 0.8m       |
| 强化攻击 | 前进 2m         |
| 突进攻击 | 目标匹配位移        |
| 空中攻击 | 独立 XYZ 曲线     |

ACD 可以提供原始运动分析，并作为自动生成 MotionProfile 的依据。

但真正生效的 MotionProfile 应该由 AD 的 MotionBinding 或相应运动策略选择。

否则动画素材一旦绑定 MotionProfile，就会重新限制动作复用能力。

### 十二、现有 KV 源码应该如何迁移？

根据前两轮实际读取的源代码，现有 ACD 字段可以按以下方向演进。

| 当前字段               | 未来处理                          |
| ------------------ | ----------------------------- |
| _clip              | 保留在 ACD                       |
| _duration          | 迁移至 AD 或独立 KV 播放请求            |
| _from              | 保留为 ACD 有效范围                  |
| _to                | 保留为 ACD 有效范围                  |
| _rates             | 迁移至 AnimationBinding 或独立播放请求  |
| _markers           | 按原始语义迁移，不能直接改为 Clip Marker    |
| CreatePreviewMap() | 转移或委托给 AnimationPlan Compiler |

其中旧 Marker 是最容易出现迁移错误的地方。

现有 `SO_QuickJab` 中的 Marker 0.5，表示动作执行至 50%，并不表示原始动画播放至 50%。

如果直接把它迁入 ACD 的 SourceClip Marker，原有事件时刻就会发生变化。

因此迁移不能简单通过字段重命名完成。

### 建议施工阶段

| 阶段     | 目标                            |
| ------ | ----------------------------- |
| MIG-01 | 建立旧 ACD 字段与消费者清单              |
| MIG-02 | 确定 ACD V2 数据契约                |
| MIG-03 | 建立 AnimationBinding 结构        |
| MIG-04 | 建立兼容旧 ACD 的解析适配器              |
| MIG-05 | 迁移动作时长、速率曲线和旧 Marker          |
| MIG-06 | 迁移 CharacterActionPlayer 播放入口 |
| MIG-07 | 接入正式 ADS 外部时钟                 |
| MIG-08 | 更新 Inspector、预览工具和资产创建流程      |
| MIG-09 | 完整回归及序列化兼容性验证                 |

迁移期间应保留已有资产 GUID 和原始数据备份。不要直接删除 `_duration`、`_rates` 等字段，否则现有资产可能丢失配置。

### 十三、本轮研究决议

本轮从 ACD-R043 开始，继续累积候选决议。

其中你已经明确提出的 ACD 正式命名、AD 不再直接持有 Clip、Duration 与动画速率曲线继续属于 AD，作为本轮设计约束继承。

### ACD-R043—R052 · AD 与 ACD 职责解耦

| 编号   | 决议                                 |
| ---- | ---------------------------------- |
| R043 | 正式 AD 不再直接持有 AnimationClip         |
| R044 | AD 通过 AnimationBinding 引用 ACD      |
| R045 | ACD 持有动画源素材引用                      |
| R046 | ActionDuration 继续由 AD 持有           |
| R047 | 动作专属动画速率曲线由 AD 持有                  |
| R048 | ACD 不负责定义 Gameplay 动作节奏            |
| R049 | AD 负责声明动画使用需求，不负责动画执行算法            |
| R050 | KV 独立播放不要求存在 AD                    |
| R051 | Direct Clip 保留在 KV 层，不作为正式 AD 绑定入口 |
| R052 | AnimationBinding 默认作为 AD 内嵌配置对象    |

### ACD-R053—R062 · 数据所有权

| 编号   | 决议                                     |
| ---- | -------------------------------------- |
| R053 | 区分原始 ClipLength、有效片段长度和 ActionDuration |
| R054 | 区分原始运动速度、动画节奏曲线和动态动作倍率                 |
| R055 | ACD 持有素材级有效裁剪范围                        |
| R056 | AnimationBinding 可选支持使用级二次裁剪           |
| R057 | 二次裁剪默认继承完整 ACD 有效范围                    |
| R058 | ACD Marker 描述动画素材语义                    |
| R059 | ADTL 保持 Gameplay 时间轴权威                 |
| R060 | ADTL 可显式配置 Marker 锚定关系                 |
| R061 | MotionProfile 由动作运动绑定选择，而不是 ACD 决定     |
| R062 | ACD 可以提供 MotionProfile 生成所需的分析数据       |

### ACD-R063—R072 · 运行时与迁移

| 编号   | 决议                                             |
| ---- | ---------------------------------------------- |
| R063 | AD 不直接操作 PlayableGraph 或 AnimationClipPlayable |
| R064 | ACD 不依赖 ADS Runtime                            |
| R065 | AD 与 KV 通过明确的数据契约及集成层协作                        |
| R066 | AnimationPlan 统一解析素材定义及动作使用配置                  |
| R067 | 同一动作只允许一个逻辑 ActionClock                        |
| R068 | KV 接受 ADS 提供的动作时间，不重复推进逻辑动作时钟                  |
| R069 | 旧版 ACD 的动作域 Marker 必须保持原有时间语义                  |
| R070 | 旧版 ACD 的 Duration 和 RateCurve 逐步迁移             |
| R071 | ACD 核心结构长期向素材描述和分析能力演进                         |
| R072 | ACD 迭代应触发 AD-02 动画相关静态字段的专项复审                  |

### 对此前决议的修正

| 原决议       | 修正方向                                 |
| --------- | ------------------------------------ |
| R003、R017 | Direct Clip 仅在 KV 层保留                |
| R018      | 独立播放通过 KV 播放请求实现，不要求 ACD 持有动作时长和速率曲线 |
| R019      | 明确 AnimationBinding 是 AD 的动画使用配置     |
| R034      | AD 模式下由 AD 决定动作时长，独立 KV 模式采用独立时间策略   |

此前候选决议

### 42

本轮新增

### 30

累计编号

### 72

### 十四、研究进度与后续路线调整

ACD 专题研究进度

### 3 / 12

### 25%

ACD-00 · 系统导论与源码审查

ACD-01 · 动画资产与静态数据结构

ACD-02 · AD 解耦与 AnimationBinding

ACD-03 · 多时间域、裁剪、变速与 TimeWarp

ACD-04 · AnimationMarker 与 ADTL

ACD-05 · Root Motion 与三轴运动分析

ACD-06 · 步态与足部接触

ACD-07 · Start、Stop、Pivot

ACD-08 · 骨骼重定向与 GASP

ACD-09 · 可视化编辑器

ACD-10 · Motion Matching

ACD-11 · 编译、缓存、迁移与验收

我建议在 ACD 专题全部完成之后，额外安排一次 AD-02-REV01 · 动画静态数据结构专项修订。

不必推翻已经完成的 AD 静态数据研究，而是针对其中与动画系统相关的字段、数据所有权、资源引用、时间映射及运行时契约进行定向修订。

本轮基于前两轮已经读取的 KV 源码与验收记录展开架构推演，尚未完整逐条核对 AD-R001—R800，也没有修改工程、迁移资产或运行 Unity 测试。二次裁剪、Marker 锚定和程序集拆分均属于新增候选方案。

最终我们希望建立的系统边界是：

AD 定义动作，ACD 定义动画，AnimationBinding 定义动作如何使用动画，KV 实现动画，Motion 与 KCC 实现运动。

这些系统可以密切协作，但不能互相侵占数据权威和运行时职责。


思考了 2m 56s

### ACD-03 · 多时间域、动画裁剪、变速与 TimeWarp 深度研究

本轮正式研究 AD 与 ACD 解耦之后，动作时间与动画时间如何重新建立联系。

上一轮已经明确：

* ACD 持有 AnimationClip、素材有效区间、素材标记与高级分析数据。

* AD 持有 Duration、动画播放速率曲线、ADTL 与运动绑定。

* AnimationBinding 描述 AD 对 ACD 的使用方式。

* KV 负责动画时间映射、采样与姿态输出。

* 同一个动作只能存在一个逻辑 ActionClock。

但这样拆分之后，还有一个极其重要的问题没有解决：

当动作时长、动画时长、动画播放速率、三轴位移曲线、攻击判定窗口同时存在时，如何确保它们始终协调一致？

尤其是快慢刀、动态攻速、HitStop、蓄力、动画提前结束、动作中断以及未来 Motion Warping，都依赖这一基础架构。

ACD 研究进度 · 本轮目标

### 4 / 12

### 33.3%

ACD-00 · 系统导论

ACD-01 · 静态数据结构

ACD-02 · AD 与 ACD 解耦

ACD-03 · 时间域与 TimeWarp

ACD-04 · Marker 与 ADTL

累计已有 72 项编号决议，本轮从 ACD-R073 开始。

### 一、我们究竟遇到了哪些问题？

| 编号  | 核心问题                   | 可能造成的后果           |
| --- | ---------------------- | ----------------- |
| P01 | 动作时长与动画时长不一致           | 动画提前结束或动作结束时仍未播完  |
| P02 | 速率曲线改变动画节奏             | 动画末尾无法精准对齐        |
| P03 | 攻速在动作中途发生变化            | 重复加速、事件错位         |
| P04 | 动画经过多次裁剪               | 采样范围和 Marker 坐标错误 |
| P05 | ADTL 与动画姿态不同步          | 刀还没挥出去就造成伤害       |
| P06 | MotionProfile 与动画变速不同步 | 滑步、腾空和落地错位        |
| P07 | HitStop 与暂停机制          | 姿态冻结但攻击判定仍在推进     |
| P08 | 低帧率或单帧跨越多个阶段           | 漏判定、漏事件           |
| P09 | 动作被取消或替换               | 旧动画继续触发事件         |
| P10 | 蓄力、循环与无限持续动作           | 固定 Duration 模型失效  |
| P11 | 动画倒放、Seek 和编辑器预览       | 错误触发 Gameplay 副作用 |
| P12 | 多个动画层使用不同时间源           | 上下半身动作互相干扰        |

这些问题不能单靠 AnimationClip 的播放速度解决。

我们需要将时间本身设计为一个明确的数据契约。

### 第二部分：现有 KV 时间系统源码审查

本轮重新读取了四份核心源码及测试文件。

| 源码                    | 已有能力                  |
| --------------------- | --------------------- |
| ActionClipTimeMap.cs  | 裁剪、分段线性速率积分、精确端点映射    |
| ActionMarkerCursor.cs | 单次动作事件跨越、取消、会话隔离      |
| ActionTimeTests.cs    | 时间映射及 Marker 边界测试     |
| ActionClockTests.cs   | 暂停、取消、替换、精确完成、分帧一致性测试 |

### 2.1 当前已有能力与缺口

动画区间裁剪

已有实现

分段速率积分

已有实现

动画末帧精确对齐

已有测试

局部零速率保持姿态

已有测试

动作暂停与恢复

已有测试

动作取消与旧句柄失效

已有测试

不同 Tick 划分的一致性

已有基础测试

正式 ADS 外部时钟接入

需要集成

动态攻速统一解析

尚需实现契约

Clip Marker 反向时间映射

当前映射类未提供

分阶段时间映射

尚需建设

MotionProfile 多时间域协作

尚需建设

无限持续与片段循环映射

尚需建设

完整 HitStop 时间治理

尚需建设

这里有一个值得肯定的技术基础：当前 `ActionClipTimeMap` 已经不是普通的速度控制器，而是一个相对成熟的数学时间映射器。

它在构造时完成速率曲线积分表的计算，运行时通过二分查找定位区间，再计算当前采样时间。

因此本轮的研究方向应该是继承已有实现，扩展时间契约，而不是重新开发一套变速系统。

### 第三部分：多时间域研究

### 三、问题一：一个动作究竟存在多少种时间？

在简单的动画系统中，我们可能只有：

```csharp
float normalizedTime;
```

但在正式 ARPG 中，这个字段的含义远远不够明确。

假设角色正在执行一个基础时长为 0.8 秒的攻击，攻击使用一段 2 秒动画的局部区间，并且具有动态攻速和变速曲线。

至少会同时存在以下时间域。

| 时间域                | 含义            | 权威来源        |
| ------------------ | ------------- | ----------- |
| RealTime           | 现实经过的时间       | 时间服务        |
| SimulationTime     | 游戏模拟经过的时间     | 游戏循环        |
| ActionTime         | 当前动作累计逻辑时间    | ActionClock |
| ActionProgress     | 动作归一化进度       | ActionClock |
| SegmentProgress    | 有效动画片段完成度     | KV TimeMap  |
| SourceClipTime     | 原始 Clip 采样秒数  | KV TimeMap  |
| SourceClipProgress | 原始 Clip 归一化位置 | KV TimeMap  |
| PhaseTime          | 当前动作阶段的局部时间   | AD 阶段执行器    |
| GaitPhase          | 循环步态逻辑相位      | Locomotion  |
| TransitionTime     | 动画过渡累计时间      | KV 过渡控制器    |

这些时间域是相关的，但不是相同的。

SimulationTime

本帧模拟时间增量

ActionClock

应用攻速、暂停等逻辑时间规则

ActionProgress

动作逻辑进度 u

ADTL

动作事件

TimeMap

动画采样映射

ClipTime

骨骼姿态

Motion

运动进度解析

### 解决思路：禁止使用含义模糊的时间字段

例如：

```csharp
float Time;
float Speed;
float Progress;
```

这些字段如果在跨系统契约中使用，很容易让开发者误以为它们拥有相同含义。

建议跨系统接口明确表达：

```csharp
double ActionElapsedSeconds;
double ActionNormalizedProgress;

double SourceClipSeconds;
double SegmentNormalizedProgress;

double ActionRateMultiplier;
double VisualPlaybackRate;
```

内部局部变量可以简洁，但跨模块的数据契约必须明确。

未来如果时间域误用确实频繁发生，可以考虑使用轻量值类型封装，而不只是依靠字段命名。

### 第四部分：动画裁剪与速率映射

### 四、问题二：为什么动画不能直接按照 Duration 除以 ClipLength 播放？

首先研究最简单的情况。

原始动画长度为 2 秒，ACD 选择其中的 20%—80%。

有效动画片段长度为：

S=2\\times(0.8-0.2)=1.2s

AD 动作时长为 0.8 秒。

那么均匀播放时的基础倍率为：

r_{base}=\\frac{1.2}{0.8}=1.5

这种方式能够让动画精准在动作结束时完成。

但如果我们希望制作快慢刀，就不能始终使用 1.5 倍速。

例如前摇减慢、挥刀加速、后摇恢复正常。

如果直接把 1.5 倍速与速率曲线相乘，而不进行积分归一化，动画可能提前结束，也可能播放不完。

### 4.1 继承现有 KV 的积分归一化方案

设动作进度为 ，AD 配置的相对动画速率曲线为 。

归一化映射函数为：

F(u)=\\frac{\\int_0^u m(x)\\,dx}
{\\int_0^1 m(x)\\,dx}

最终动画采样时间：

t_{clip}(u)=La+L(b-a)F(u)

其中 为最终解析后的源 Clip 裁剪区间。

这样可以保证：

F(0)=0,\\qquad F(1)=1

也就是说：

速率曲线改变的是动画在动作内部的节奏，而不是动作总时长。

这是 AD 持有 Duration 和 RateCurve 之后，最适合继续继承的默认机制。

### 4.2 快慢刀实际时间映射实验

### TimeWarp · 快慢刀实验台

原始 Clip 2s，ACD 有效范围 20%—80%。所有速率配置均位于 AD。

前摇相对速率

0.30

挥刀相对速率

2.80

后摇相对速率

0.60

AD.Duration

0.80s

① 相对速率曲线 m(u)

② 积分后的动画完成度 F(u)

虚线：均匀映射。实线：实际动画完成度。

拖动动作时间轴

50%

ActionTime

### 0.400s

SourceClipTime

### 0.905s

有效片段完成度

### 42.06%

瞬时播放倍率（攻速1×）

### 5.23×

检查动画结束时刻无论如何修改速率曲线，只要动作正常完成，最终采样位置都是原始 Clip 的 1.6 秒。

### 五、问题三：相对速率曲线与绝对倍率曲线不能混用

这一点对于未来 AD Studio 的曲线编辑器非常重要。

假设设计师画出两条曲线。

曲线 A

速率权重 1 → 3 → 1

曲线 B

速率权重 2 → 6 → 2

如果使用现有 KV 的归一化积分方案，这两条曲线的实际动画播放结果相同。

因为曲线整体乘以一个常数后，分子和分母会同时乘以这个常数。

\\frac{\\int_0^u km(x)\\,dx}
{\\int_0^1 km(x)\\,dx}
=
F(u)

这意味着，在 FitActionDuration 模式中，将所有速率节点乘以 2，并不会让动作整体加快。

如果设计师想让整个攻击快一倍，应当改变 AD.Duration，或者应用运行时 ActionRateMultiplier。

### 解决思路

未来 AD Studio 应明确区分：

| 参数                   | 实际作用         |
| -------------------- | ------------ |
| Duration             | 决定动作基础时长     |
| RateWeightCurve      | 调整动画内部节奏     |
| ActionRateMultiplier | 调整动作逻辑时间推进速度 |
| AbsolutePlaybackRate | 独立播放模式下的实际倍率 |

我建议内部可以继续兼容现有 `RateCurve` 命名，但在编辑器中显示为 Relative Rate Curve / 相对速率曲线。

并额外显示由 KV 计算出的真实瞬时播放倍率。

这样设计师不会误以为曲线中的 2 代表固定的两倍速。

### 第五部分：动态攻速与时间权威

### 六、问题四：动作执行到一半，攻速突然发生变化怎么办？

在 ARPG 中，动态攻速可能来自：

* 装备属性与角色属性。

* 临时 Buff 和 Debuff。

* 狂暴状态。

* 蓄力强化。

* 时间减速效果。

* 特殊动作阶段的速度修正。

假设 AD.Duration = 1 秒。

角色在动作执行过程中获得了 100% 攻速加成。

如果系统直接修改动画播放速度，ADTL、MotionProfile 和动作结束时间就可能不同步。

如果系统重新计算 Duration，又可能导致当前动作进度突然跳跃。

### 解决思路：不修改 AD.Duration，而是改变 ActionClock 的推进速度

定义动作作者时间为 ，实时动作倍率为 。

\\frac{d\\tau}{dt}=r(t)u=\\operatorname{clamp}\\left(\\frac{\\tau}{D},0,1\\right)

其中 是 AD 的基础 Duration。

ACD 不参与攻速决策。

KV 也不再对已经推进过的 ActionProgress 额外乘一次攻速。

### 动作中途攻速翻倍

基础 Duration = 1s，在现实时间 0.3s 获得 2× 动作倍率。

正常速度

动态攻速

正常情况下，动作在 1 秒结束。

攻速变化之后，动作在 0.65 秒结束。

但 AD 的原始 Duration 仍为 1 秒，动作进度没有发生跳跃。

动画、ADTL 和选择跟随 ActionProgress 的 MotionProfile 都可以同步推进。

### 与当前源码的差异

现有 `ActionClock.TryAdvance()` 接收已经确定的时间增量，并负责累计、暂停和终点截断。

它并未完整定义 Buff、攻速属性或多种速度修正的计算方式。

因此未来 ADS 应当明确增加动作时间倍率的解析环节，而不是在 ACD 或 `ActionClipTimeMap` 内部增加攻速逻辑。

此外，不能先根据攻速缩短 Duration，再对 ActionClock 的增量乘以攻速，否则会产生重复加速。

### 七、问题五：视觉冻结与动作暂停是不是一回事？

不是。

目前至少需要区分四种冻结场景。

| 场景             | ActionClock | 动画采样  | ADTL | 计划运动      |
| -------------- | ----------- | ----- | ---- | --------- |
| RateCurve 局部为零 | 推进          | 保持    | 推进   | 依赖运动时间策略  |
| 动作暂停           | 冻结          | 保持    | 不推进  | 通常冻结动作位移  |
| HitStop        | 依规则冻结       | 依规则冻结 | 通常冻结 | 按受影响运动源决定 |
| 编辑器 Seek       | 不推进         | 直接采样  | 不派发  | 仅预览       |

例如快慢刀的前摇阶段，可以让动画保持某个蓄势姿态一小段时间，但逻辑动作仍然向攻击阶段推进。

这不是 HitStop。

HitStop 则是运行时的一种临时控制效果，并不属于 ACD 的素材描述，也不应该通过修改 AD 的速率曲线来实现。

### 不同冻结方式的时间推进

示例为动作时钟与动画采样同步冻结的 HitStop 策略。

### 进一步的工程问题：哪些东西应该继续运行？

在 HitStop 期间，以下系统未必全部冻结：

* 相机震动。

* 部分粒子效果。

* UI 动画。

* 输入缓冲。

* 网络通信。

* 其他未受到 HitStop 影响的实体。

* 重力、击退等独立运动源。

因此不建议将 HitStop 简单实现为整个游戏的 `Time.timeScale = 0`。

未来应该由统一的时间控制机制定义影响范围，包括实体级、动作级、动画层级和运动源级。

尤其需要处理多个暂停来源叠加的情况。例如菜单暂停尚未解除时，即使 HitStop 已经结束，动作也不能擅自恢复。

### 第六部分：从整体 TimeWarp 到分阶段 TimeWarp

### 八、问题六：只有一条速率曲线，能否精确对齐前摇、激活和后摇？

这是当前积分映射机制的一个重要局限。

它能够保证动作整体结束时，动画精准到达指定片段末尾。

但不能天然保证中间的每一个关键姿态都与 ADTL 的阶段边界一致。

例如：

| 阶段   | AD 逻辑进度 | ACD 素材进度 |
| ---- | ------- | -------- |
| 动作开始 | 0%      | 0%       |
| 开始挥刀 | 60%     | 40%      |
| 挥刀结束 | 75%     | 65%      |
| 动作结束 | 100%    | 100%     |

如果只使用整体积分曲线，虽然可以通过反复调整速率节点来近似实现这种效果，但创作过程会相当繁琐。

### 解决思路：引入 Phase TimeWarp

由设计师指定若干个时间锚点。

### 分阶段时间映射

每个动作阶段可以映射到不同长度的动画片段，并在阶段内部独立调整速率曲线。

假设某个动作阶段的起止进度为 ，对应动画片段位置为 。

阶段内部进度：

q=\\frac{u-u_i}{u_{i+1}-u_i}

动画映射：

c(u)=c_i+(c_{i+1}-c_i)F_i(q)

这样就能实现：

* 精确控制前摇持续时间。

* 保证攻击激活阶段与挥刀姿态对齐。

* 独立调整挥刀内部节奏。

* 独立控制后摇恢复速度。

* 保证整体动作和各个阶段的端点都能对齐。

### 8.1 但分段 TimeWarp 又会产生新的问题

虽然阶段之间的动画采样位置连续，但动画播放速度不一定连续。

例如前摇最后一刻播放倍率为 0.2 倍，挥刀开始的第一刻突然变成 4 倍。

这可能是设计师有意创造的快慢刀效果，也可能产生不自然的速度突变。

因此未来应当提供至少两种边界策略。

| 策略             | 特征                  |
| -------------- | ------------------- |
| HardBoundary   | 保证时间位置连续，允许速度突变     |
| SmoothBoundary | 在满足阶段锚点的前提下尽量保持速度连续 |

第一阶段优先实现精确锚点，不必立即建设复杂的连续约束曲线求解器。

同时，阶段边界必须保持单调顺序。不能将某个阶段的结束素材位置放在起点之前，除非未来明确支持反向播放。

### 九、问题七：是否需要更多动画时间策略？

需要。

但我们不应该把所有行为混合到一个巨型 `TimingMode` 枚举中。

上一轮提出的 TimingMode 实际上可以进一步拆解为三个正交的配置维度。

| 配置维度           | 候选值                                             |
| -------------- | ----------------------------------------------- |
| TimeSource     | ActionClock、LocalClock、GaitClock、ExternalSample |
| TimeMapping    | LinearFit、IntegralWarp、PhaseWarp、FixedRate      |
| BoundaryPolicy | Once、Loop、LoopSegment、Hold、Release              |

例如：

| 使用场景    | 时间源               | 映射方式         | 边界策略        |
| ------- | ----------------- | ------------ | ----------- |
| 普通攻击    | ActionClock       | IntegralWarp | Once        |
| 精细快慢刀   | ActionClock       | PhaseWarp    | Once        |
| 待机动画    | LocalClock        | FixedRate    | Loop        |
| 跑步动画    | GaitClock         | 步态映射         | Loop        |
| 持续蓄力    | 阶段或局部时钟           | FixedRate    | LoopSegment |
| 死亡动画    | ActionClock 或局部时钟 | LinearFit    | Hold        |
| MM 姿态查询 | ExternalSample    | 外部指定         | 外部控制        |
| 编辑器预览   | ExternalSample    | 任意合法映射       | 静默采样        |

这些维度不能任意组合，Resolver 必须校验组合是否合法。例如 ExternalSample 模式不能默认产生正常播放过程中的完成事件。

这样设计比为每种动画场景增加一个枚举项更容易扩展。

### 第七部分：动画时间反向映射

### 十、问题八：ACD 的 Marker 如何显示在 AD 时间轴上？

目前 `ActionClipTimeMap` 提供的是：

```csharp
SampleSeconds(actionProgress);
```

也就是说，它能够完成：

ActionProgress \\rightarrow ClipTime

但对于 AD Studio 来说，我们还需要反向查询。

例如 ACD 标记了挥刀姿态位于原始动画的 50% 位置。

当 AD 使用非线性 TimeWarp 后，这个标记可能对应动作时间轴上的 61.8%，而不再是 50%。

未来我们需要：

ClipTime \\rightarrow ActionProgress

### 解决思路：为 AnimationTimeMap 建立逆向查询能力

设一个有效片段的相对速率曲线从 0.5 线性增长至 1.5。

则：

F(u)=0.5u+0.5u^2

它是单调递增的。

通过求逆可以找到任何素材位置对应的动作进度。

### Marker 反向映射实验

示例使用完整片段，相对速率由0.5线性增长至1.5。

ACD Marker 位置

50.0%

素材 Marker

### 50.00%

对应动作时间

### 61.80%

对于现有 KV 的分段线性速率积分模型，可以使用累计积分表定位区间，然后进行解析求根或可靠的数值求解。

无需在每一帧重新搜索整个动画时间轴。

### 10.1 零速率区间造成逆映射不唯一

现有源码明确允许一段速率为零的曲线。

这意味着，在某个动作时间区间中，动画姿态始终停留在同一个素材位置。

例如：

在动作进度约29%—58%之间，动画完成度保持不变。

此时给定一个素材位置，无法找到唯一的动作时间。

因此逆映射需要定义策略：

| 策略             | 含义            |
| -------------- | ------------- |
| FirstArrival   | 第一次到达该素材位置    |
| LastExit       | 最后一次处于该素材位置   |
| ReturnInterval | 返回对应的整个动作时间区间 |

对于普通 Clip Marker，我建议默认使用 FirstArrival 作为到达语义，并避免冻结期间重复派发。

对于 ADTL 编辑器，应当能够显示整个反向映射区间，并允许设计师明确选择锚点策略。

这会是下一轮 ACD-04 的重点问题之一。

### 第八部分：TimeWarp 与三轴 MotionProfile 的同步

### 十一、问题九：动画变速之后，MotionProfile 应不应该一起变速？

这是我认为本轮对于你的 ARPG 战斗系统最有实际价值的问题之一。

因为旧项目中的滑步问题，并不一定只来源于移动速度与动画步幅不匹配，还可能来源于位移曲线与动画使用了不同的时间进度。

假设我们有一个突进攻击：

* 前摇期间角色基本不动。

* 挥刀期间向前突进。

* 后摇期间停止移动。

如果我们把动画前摇减慢、挥刀加快，但 MotionProfile 仍然均匀按照原来的进度执行，角色就可能在刀还没挥出去之前已经移动到了敌人面前。

这会直接破坏动作表现。

### 11.1 MotionProfile 应当支持不同时间域

建议至少研究以下三种运动时间策略。

| MotionTimeDomain  | 运动依据                |
| ----------------- | ------------------- |
| ActionProgress    | AD 逻辑动作进度           |
| AnimationProgress | TimeWarp 后的有效动画片段进度 |
| PhaseProgress     | 指定动作阶段的局部进度         |

这三种方式各有用途，不能强制统一。

### 动作位移与动画变速对照

假设攻击的累计前进距离为2米，主要位移发生在素材进度40%—70%。

启用慢起手、快挥刀 TimeWarp

动作进度驱动

动画进度驱动

动作时间轴

50%

按动作进度累计位移

### 0.52m

按动画进度累计位移

### 0.00m

两条曲线最终都完成2米计划位移，但开始突进的时机不同。实际位移仍受 KCC 碰撞裁决。

### 11.2 哪些动作应该采用哪种时间策略？

| 动作           | 推荐候选策略                |
| ------------ | --------------------- |
| 根据动画提取的近战突进  | AnimationProgress     |
| 固定持续时间的程序化冲刺 | ActionProgress        |
| 分阶段突刺攻击      | PhaseProgress         |
| 脚步匹配型闪避      | AnimationProgress     |
| 独立弹道或物理击飞    | 独立运动时间策略              |
| 重力跳跃         | 物理模拟时间                |
| 目标位置匹配       | 专门的 Motion Warping 策略 |

注意：这里的 TimeWarp 是时间映射，Motion Warping 是运动轨迹或目标匹配，两者不是同一个功能。

### 11.3 三轴位移曲线的求值方式

延续此前 XYZ 三轴 MotionProfile 的研究，如果 MotionProfile 保存的是累计位移曲线：

P(s)=
\\begin{bmatrix}
X(s)\\\\
Y(s)\\\\
Z(s)
\\end{bmatrix}

那么某一帧的计划位移应由前后采样位置的差值计算：

\\Delta P=P(s_{curr})-P(s_{prev})

其中 可以由 ActionProgress 或 AnimationProgress 映射得到。

这样，当攻速发生变化时，不需要对曲线差值再额外乘一次攻速。

如果曲线使用动画进度驱动，那么 TimeWarp 已经反映在 和 的变化之中。

需要额外明确的是坐标空间、朝向变化和 Root Rotation 的组合方式；上述公式仅代表同一参考坐标系中的累计平移曲线。

KCC 仍然保留实际碰撞移动的最终裁决权。撞墙后没有执行成功的计划位移，不能因为动画进度继续推进而被无条件累积到后续帧。

### 第九部分：时间推进与事件一致性

### 十二、问题十：低帧率时，为什么会漏掉攻击判定？

假设某一攻击判定窗口非常短。

如果运行时只检查当前动作进度是否位于攻击窗口内，那么这一帧之前和之后都不处于攻击窗口。

攻击可能完全没有发生。

现有 `ActionMarkerCursor` 已经解决了单次动作 Marker 的跨越检测。

它不是只判断当前位置，而是按顺序返回所有尚未处理且已经被跨过的标记。

未来 ADTL 应继承类似的区间推进思想。

但这里还需要进一步区分：

没有漏掉事件，并不代表没有漏掉攻击碰撞。

如果在同一帧内先开启 Hitbox，再立即关闭，而物理系统没有在期间进行任何有效查询，仍然可能漏判。

因此后续 ADTL 与碰撞系统需要研究：

| 层次                  | 解决的问题           |
| ------------------- | --------------- |
| Event Crossing      | 确保开启、关闭事件不会遗漏   |
| Timeline Substep    | 在关键时间边界拆分模拟区间   |
| Pose Sampling       | 获取关键时刻的武器姿态     |
| Swept Hit Detection | 检查武器在有效窗口内扫过的空间 |
| Hit Deduplication   | 避免同一攻击重复命中目标    |

这部分不能仅由 ACD 解决。

ACD 提供动画素材和关键姿态信息，ADTL 决定有效窗口，战斗碰撞系统负责真正的攻击检测。

### 十三、问题十一：动作被取消后，旧动画还在淡出怎么办？

这是之前 KV 研究已经涉及的生命周期问题。

假设角色执行攻击 A，随后被受击动作 B 中断。

为了保证姿态连续，KV 可能需要保留攻击 A 的部分动画权重，并逐渐淡出。

但攻击 A 在逻辑上已经结束。

### 逻辑生命周期与动画淡出生命周期

旧动作

新动作

在混合期间：

* 旧动作可以继续提供姿态贡献。

* 旧动作不能继续产生新的攻击判定。

* 旧动作不能继续提交动作位移。

* 旧动作不能发送成功完成回执。

* 旧动作的播放句柄不能控制新动作。

由此得出一个重要原则：

逻辑时间终止，不意味着动画姿态必须立刻消失。

动作执行实例与动画播放实例必须拥有各自的生命周期。

### 第十部分：ACD 与 AD 的时间数据结构迭代

### 十四、ACD V3 候选结构

经过本轮研究，ACD 不需要重新加入动作 Duration 和速率曲线。

它应该继续保持素材描述资产的定位。

```csharp
public sealed class ActionClipDefinition
    : ScriptableObject
{
    public int SchemaVersion;

    public AnimationClip Clip;

    public AnimationSegment SourceRange;

    public AnimationSemanticData Semantics;

    public AnimationMarkerTrack ClipMarkers;

    public RigCompatibilityData RigCompatibility;

    public AnimationAnalysisData Analysis;
}
```

需要增加的是对动画素材时间的明确查询契约，例如：

```csharp
SourceDuration
SegmentDuration

SourceToSegmentProgress(...)
SegmentToSourceProgress(...)

FindMarker(...)
TryGetContactData(...)
TryGetMotionAnalysis(...)
```

这些查询可以由独立的 ACD Resolver 或只读数据视图提供，不要求全部成为 SO 的实例方法。

ACD 不应该直接实现 ActionClock，也不应该知道当前角色的攻速。

### 十五、AD 的时间配置候选结构

```csharp
public sealed class ActionDefinition
    : ScriptableObject
{
    public float Duration;

    public ActionLifetimePolicy Lifetime;

    public AnimationBinding Animation;

    public ActionTimeline Timeline;

    public MotionBinding Motion;
}
```

动画绑定中保存具体动作的表现节奏：

```csharp
[Serializable]
public sealed class AnimationBinding
{
    public ActionClipDefinition Source;

    public SegmentOverride Range;

    public AnimationTimeSource TimeSource;

    public AnimationTimeMapping Mapping;

    public AnimationBoundaryPolicy Boundary;

    public RateKnot[] RelativeRateCurve;

    public PhaseTimeWarp[] PhaseWarps;

    public TransitionBinding Transition;
}
```

MotionBinding 则明确运动使用什么时间域。

```csharp
[Serializable]
public sealed class MotionBinding
{
    public MotionProfile Profile;

    public MotionTimeDomain TimeDomain;
}
```

以上是本轮概念性接口，并不代表要求立即新增这些字段或类型。实际施工时还需要与 AD-02 的完整结构合并。

### 十六、AnimationTimeMap 的能力演进

当前 `ActionClipTimeMap` 可以继续作为基础的单调积分映射实现。

未来的时间映射契约可以考虑：

```csharp
public interface IAnimationTimeMap
{
    double SampleSeconds(double actionProgress);

    bool TryInverse(
        double clipSeconds,
        InversePolicy policy,
        out double actionProgress
    );
}
```

若需要返回零速率对应的完整区间，则应使用另一个能够表达区间结果的查询接口。

不同映射实现可以拥有不同能力：

| 时间映射实现              | 功能         |
| ------------------- | ---------- |
| LinearTimeMap       | 均匀动作时长匹配   |
| ActionClipTimeMap   | 现有积分归一化映射  |
| PhaseTimeMap        | 多阶段精确锚定    |
| FixedRateTimeMap    | 固定倍率播放     |
| GaitTimeMap         | 逻辑步态相位映射   |
| ExternalTimeSampler | 外部直接指定采样位置 |

不建议强行让所有映射器都实现 ActionProgress 求逆。

例如循环步态映射和 MM 外部采样就不一定拥有唯一的动作进度。

更适合在实际实现中按能力拆分接口。

### 第十一部分：AD Studio 时间编辑器设计

### 十七、未来可视化编辑需要解决什么问题？

以前仅仅显示一个动画速率曲线已经不够了。

设计师需要同时观察：

* ACD 的原始动画素材时间轴。

* AD 的逻辑动作时间轴。

* 动画相对速率曲线。

* 实际动画完成度曲线。

* 三轴 MotionProfile。

* 攻击判定、取消及其他 ADTL 轨道。

它们应当在一个动作创作界面中协同显示。

AD Studio · Time Inspector

概念原型

Action

AD_HeavySlash

Animation Source

ACD_K125

Duration

1.2s

TimeMapping

IntegralWarp

动作逻辑时间

### 0.744s

动画素材进度

### 50.22%

所有轨道均为概念示例。素材轨道游标和动作轨道游标使用不同时间域。

这个编辑器虽然把各个系统的时间轴放在一起，但并不意味着所有数据都保存到 AD 中。

| 编辑轨道         | 实际数据所有者       |
| ------------ | ------------- |
| Source Clip  | ACD           |
| Clip Marker  | ACD           |
| Rate Curve   | AD            |
| Action Phase | AD / ADTL     |
| TimeWarp     | KV 计算结果       |
| Motion XYZ   | MotionProfile |
| Hitbox       | ADTL / 战斗配置   |
| Cancel       | AD / ADTL     |

编辑界面统一，数据所有权分离。

这是未来 AD Studio 一个重要的产品设计原则。

### 第十二部分：工程验收方案

### 十八、不能仅凭动画看起来正确，就认为时间系统已经正确

本轮建议建立以下专项测试。

| 编号      | 测试场景           | 验收目标              |
| ------- | -------------- | ----------------- |
| TIME-01 | 均匀映射           | 精确匹配起止位置          |
| TIME-02 | 非均匀速率曲线        | 动作结束时精准到达指定末帧     |
| TIME-03 | 整体缩放速率权重       | 归一化映射结果不变         |
| TIME-04 | 动态攻速变化         | 不出现进度跳跃、重复加速      |
| TIME-05 | ACD 与 AD 二次裁剪  | 最终采样区间正确          |
| TIME-06 | 零速率区间          | 动画保持，动作继续         |
| TIME-07 | HitStop 叠加     | 正确冻结与恢复，不提前解除暂停   |
| TIME-08 | Phase TimeWarp | 所有阶段锚点精准匹配        |
| TIME-09 | 反向时间查询         | Marker 映射误差在规定容差内 |
| TIME-10 | 非唯一逆映射         | 正确返回区间或指定端点       |
| TIME-11 | Motion 同步      | 动画变速后计划位移时机正确     |
| TIME-12 | 低帧率推进          | 关键事件顺序完整且不重复      |
| TIME-13 | 动作取消与替换        | 旧实例不再推进 Gameplay  |
| TIME-14 | 循环时间边界         | 正确处理跨圈及多圈事件       |
| TIME-15 | Seek 与编辑器预览    | 不触发 Gameplay 副作用  |
| TIME-16 | 多实体共享 ACD      | 所有时间与游标互相独立       |

现有 KV 测试已经覆盖 TIME-01、TIME-02、TIME-06 及部分 TIME-12、TIME-13 和 TIME-15 的基础数学或游标行为。

但完整 ADS、Motion、KCC 联动，仍然需要实际工程测试才能确认。

### 第十三部分：本轮候选研究决议

### ACD-R073—R082 · 时间域与权威

| 编号   | 决议                               |
| ---- | -------------------------------- |
| R073 | 跨模块契约必须明确区分不同时间域                 |
| R074 | AD.Duration 是有限时长动作的基础逻辑时长       |
| R075 | ACD 不保存具体动作的累计逻辑时间               |
| R076 | ActionClock 是动作逻辑时间唯一权威          |
| R077 | 动态攻速通过调整 ActionClock 推进增量实现      |
| R078 | 动态攻速不直接修改共享 AD 或 ACD 资产          |
| R079 | KV 不得对已经缩放的动作时间重复应用攻速            |
| R080 | 动画采样时间与动画过渡时间分离                  |
| R081 | Locomotion 步态时钟不强制依赖 ActionClock |
| R082 | 编辑器预览时间不参与 Gameplay 时间推进         |

### ACD-R083—R092 · TimeWarp 与动画节奏

| 编号   | 决议                          |
| ---- | --------------------------- |
| R083 | 默认继承现有 KV 积分归一化时间映射         |
| R084 | 相对速率曲线在 Fit 模式中不改变动作总时长     |
| R085 | 相对速率权重与绝对播放倍率严格区分           |
| R086 | 默认战斗动作映射保持单调非降              |
| R087 | 保留局部零速率保持姿态的能力              |
| R088 | 全零速率曲线及非法数值应在解析时拒绝          |
| R089 | 研究 Phase TimeWarp 以支持精确阶段锚定 |
| R090 | 阶段锚点连续性与速度连续性分别校验           |
| R091 | 时间源、映射策略、边界策略分别建模           |
| R092 | 不合法的时间策略组合在运行前显式拒绝          |

### ACD-R093—R102 · 逆映射、运动与事件

| 编号   | 决议                              |
| ---- | ------------------------------- |
| R093 | 支持可逆时间映射的动画计划应提供反向查询能力          |
| R094 | 零速率区间需要明确逆映射选择策略                |
| R095 | ACD 素材 Marker 在 ADTL 中通过时间映射展示  |
| R096 | MotionBinding 显式声明使用的运动时间域      |
| R097 | 累计位移曲线按前后采样差值生成计划位移             |
| R098 | 已映射的运动曲线差值不得重复乘以攻速              |
| R099 | HitStop 与视觉零速率保持是不同概念           |
| R100 | 暂停效果应支持多来源及明确影响范围               |
| R101 | 时间区间跨越检测与有效碰撞检测必须分开验收           |
| R102 | 旧动作逻辑终止后允许姿态淡出，但不得继续执行 Gameplay |

此前累计编号

### 72

本轮新增

### 30

累计编号

### 102

以上仍为候选研究决议。具体时间域枚举、PhaseWarp 数据结构、逆映射策略、Motion 时间绑定均尚未冻结。

### 第十四部分：研究路线与下一轮导论

ACD 专题研究进度

### 4 / 12

### 33.3%

ACD-00 · 系统导论与源码审查

ACD-01 · 静态资产与数据结构

ACD-02 · AD 与 ACD 解耦

ACD-03 · 时间域、裁剪、变速与 TimeWarp

ACD-04 · AnimationMarker 与 ADTL 协作

下一轮

ACD-05 · Root Motion 与 XYZ 三轴运动分析

ACD-06 · 步态与足部接触

ACD-07 · Start、Stop、Pivot

ACD-08 · 骨骼重定向与 GASP 工具链

ACD-09 · ACD 可视化编辑器

ACD-10 · Motion Matching

ACD-11 · 编译、缓存、迁移与验收

### 下一轮：ACD-04 · AnimationMarker 与 ADTL 深度协作

下一轮将解决动画语义标记与动作事件之间的关系。

尤其是以下尚未解决的问题：

| 研究对象             | 核心问题                         |
| ---------------- | ---------------------------- |
| Marker Identity  | Marker 应采用名称、枚举、Tag 还是稳定 ID？ |
| Marker Point     | 如何描述单个动画关键时刻？                |
| Marker Window    | 如何描述脚部接触、挥刀等持续区间？            |
| Marker Track     | 如何组织多种语义轨道？                  |
| Marker Anchor    | ADTL 如何绑定动画关键姿态？             |
| Marker Offset    | 时间偏移使用动作时间还是素材时间？            |
| Marker Migration | 重新裁剪和替换动画后如何保持绑定？            |
| Event Dispatcher | 如何处理循环、淡出、低帧率和重复事件？          |
| Event Authority  | 如何隔离动画表现事件与 Gameplay 事件？     |
| Marker Authoring | 如何进行自动提取、人工修正及可视化编辑？         |

我认为下一轮需要特别研究一种高级能力：动画素材替换之后，ADTL 是否可以依据语义标记自动重新适配。

例如同一个 AD 从 K125 换成另一段挥刀动画，攻击判定、刀光、挥刀音效、前进位移和恢复阶段是否能够重新映射，而不是全部从头手动配置。

这将决定未来 AD、ACD、KV 与大量 GASP 动画资源能否真正形成高效率的动作生产工具链。

\*\*本轮研究限制：\*\*已重新读取 GitHub 中的实际时间映射源码、Marker 游标与相关测试，但未运行 Unity 测试，也未修改任何代码。当前源码仍以 `infra/kv-migration-snapshot` 为审查基线，尚未确认更新的云端工作区。分阶段 TimeWarp、三轴位移时间域绑定及编辑器交互原型均为本轮新增研究设计，而非现有功能。

思考了 19s

### ACD-04 · AnimationMarker 与 ADTL 深度协作研究

本轮研究的是动画素材中的语义标记、动作时间轴中的事件，以及两者之间的绑定、解析和执行机制。

前面几轮已经完成了 ACD 与 AD 的职责划分，也确定了动画时间与动作时间之间的 TimeWarp 映射关系。

但我们仍然面临一个非常实际的问题：

如果设计师修改了动画速率曲线、裁剪区间，甚至直接替换了 ACD，攻击判定、刀光、音效、武器挂接、脚步声等内容应该如何重新对齐？

如果每次修改动画都需要重新调整整个 ADTL，那么即使我们的动画系统拥有非常先进的播放算法，动作生产效率依然不会很高。

因此，本轮不仅研究事件派发机制，也研究未来 AD Studio 与 ACD Editor 的协同创作能力。

ACD 专题研究进度 · 本轮目标

### 5 / 12

### 41.7%

ACD-00 · 系统导论

ACD-01 · 静态数据结构

ACD-02 · AD 与 ACD 解耦

ACD-03 · 时间域与 TimeWarp

ACD-04 · Marker 与 ADTL

ACD-05 · Root Motion 与三轴运动分析

继承 ACD-R001—R102，本轮从 R103 开始。

### 一、本轮需要解决的问题

| 编号  | 问题                  | 实际影响                 |
| --- | ------------------- | -------------------- |
| P01 | Marker 与 Event 职责不清 | 动画系统侵入战斗逻辑           |
| P02 | Marker 只有字符串名称      | 重命名后绑定失效             |
| P03 | 只有时间点，没有时间区间        | 无法表达脚部接触等持续特征        |
| P04 | 动画裁剪和变速             | 语义时刻与 ADTL 错位        |
| P05 | 替换动画素材              | 攻击判定与表现需要重新制作        |
| P06 | 同名 Marker 多次出现      | 双脚步、多段挥刀难以区分         |
| P07 | 多动画混合               | 脚步、音效重复触发            |
| P08 | 低帧率与高速播放            | 事件、攻击窗口遗漏            |
| P09 | 动作中断                | 旧动作遗留特效、Hitbox 或武器状态 |
| P10 | 循环动画                | 跨圈事件遗漏或重复            |
| P11 | 自动提取与人工标定冲突         | 重新烘焙覆盖创作成果           |
| P12 | ACD 与 ADTL 编辑器分离    | 反复切换资产，难以直观调试        |

### 第二部分：现有 KV 事件系统源码审查

本轮重新读取了 GitHub 中的三个运行时类型，以及 KV 原研究书的 04.02、04.03 章节。

| 现有类型                   | 已实现的能力                              |
| ---------------------- | ----------------------------------- |
| ActionMarkerCursor     | 单次动作 Marker、区间跨越、顺序派发、会话隔离          |
| MarkedClipPlayer       | 通用动画 Marker、循环跨越、播放句柄、静默 Seek       |
| ActionKineVanceBinding | ActionClock、动画采样、Marker 游标与动作生命周期绑定 |

### 2.1 当前存在两套不同的 Marker 机制

| 特性        | ActionMarkerCursor | MarkedClipPlayer   |
| --------- | ------------------ | ------------------ |
| 时间域       | ActionProgress     | Clip 播放进度          |
| 标记范围      | [0, 1]             | (0, 1]             |
| 起点 Marker | 支持                 | 不由当前 Marker 列表直接支持 |
| 循环跨越      | 不支持                | 支持                 |
| 取消隔离      | Session ID         | Playback Handle    |
| Seek      | 不负责姿态采样            | 静默定位               |
| Marker 类型 | 字符串 ID             | 字符串 ID             |
| 持续区间      | 未提供                | 未提供                |

当前两套机制各自解决了不同场景的问题。

但它们还没有形成一套统一的动画语义数据体系。

例如现在的 Marker 基本都采用以下形式：

```csharp
(double Progress, string Id)
```

这对于测试出拳时刻、音效触发和基础动画播放已经足够，但未来想要构建 ACD 的自动分析、语义查询、时间轴绑定以及动画替换工具，就明显不够了。

单次动作标记

已有实现

低帧率事件跨越

已有实现

播放实例隔离

已有实现

循环 Marker

已有基础实现

Seek 不派发事件

已有基础实现

稳定 Marker 身份

尚需设计

Marker 持续区间

尚需设计

动画语义查询

尚需设计

ADTL Marker 锚定

尚需设计

混合动画事件仲裁

尚需建设

动画替换自动适配

尚需建设

自动提取与人工标定

尚需建设

这里的研究目标仍然是继承现有 KV 播放和事件游标机制，而不是推翻已经完成的代码。

### 第三部分：Marker 的本质与职责

### 三、问题一：Marker 是否就是 AnimationEvent？

我建议在正式架构中将两者严格区分。

Marker 描述某个时刻发生了什么动画语义变化；Event 描述系统在某个时刻应该执行什么操作。

例如角色的右脚接触地面：

* Marker：右脚在动画 32% 位置触地。

* Event：播放脚步音效。

* Event：在地面生成灰尘。

* Event：向足部 IK 系统提供接触约束。

一个 Marker 可以成为多个系统的输入，但它本身不负责执行这些操作。

ACD · FootContact.Right

动画语义：右脚触地

KV Contact / Marker Signal

Audio

脚步音效

VFX

地面灰尘

Foot IK

接触约束

这样 ACD 不需要持有具体的 AudioClip、粒子 Prefab 或 Gameplay 执行函数。

例如同一段 Run 动画在木板、草地、雪地和金属地板上运行时，脚步 Marker 始终相同，而声音与粒子效果应该由实际环境决定。

这也延续了 KV 原研究书 04.03 的设计方向。

### 四、建议建立四种不同的时间轴数据

| 类型                 | 描述内容          | 所有者                   |
| ------------------ | ------------- | --------------------- |
| Semantic Marker    | 动画关键姿态时刻      | ACD                   |
| Semantic Window    | 动画持续语义区间      | ACD                   |
| Presentation Event | 音效、特效、表现请求    | ADTL 或独立表现配置          |
| Gameplay Event     | 攻击、资源、状态、取消规则 | ADTL / 对应 Gameplay 模块 |

例如：

| 动画或动作语义 | 类型                 |
| ------- | ------------------ |
| 左脚触地    | Semantic Marker    |
| 左脚持续支撑  | Semantic Window    |
| 挥刀关键姿态  | Semantic Marker    |
| 武器挥动过程  | Semantic Window    |
| 播放挥刀音效  | Presentation Event |
| 开启刀光    | Presentation Event |
| 开启攻击判定  | Gameplay Event     |
| 消耗体力    | Gameplay Event     |
| 允许闪避取消  | Gameplay Window    |

其中，即使刀光窗口和攻击判定窗口在时间上完全一致，它们也仍然是两份性质不同的数据。

例如一次攻击落空，刀光仍然应该播放；一次攻击被格挡，刀光和伤害结果也可能采用不同的处理方式。

### 第四部分：Marker Point 与 Marker Window

### 五、问题二：为什么单个时间点不够？

很多高级动画功能需要的不只是关键帧，而是一个持续时间区间。

例如走路动画。

### ACD_WalkForward · 足部语义轨道

![FlexiTrace | AI-Powered Posture & Gait Analysis App](https://images.openai.com/static-rsc-4/WnvhshBz7G3iF3Sum9nhPjKSpPdCIDqnSRDZfaxZFSfKWtPq_tKJaqfE2zo_HRqjy90zpD6Bh4tXSuhPAbtF-QeR1OKnk7iCLnqJf5rytvQ-IMcb30ZustvJOUf3i4k_buY_fg6t0nBbtbNmqdIfYqTQANlWXpREn_V2tK7LAYdUfA5Hmglmb-JpUs1XE23N?purpose=fullsize)

示意步态：左脚支撑0%—60%，右脚支撑50%—下一周期10%。两侧存在双脚同时支撑的区间。

这里至少存在两种数据。

### 5.1 MarkerPoint

用于描述瞬间发生的动画语义。

```csharp
[Serializable]
public struct MarkerPoint
{
    public MarkerId Id;
    public string Semantic;
    public float SourceProgress;
}
```

适合：

左脚触地、右脚离地、挥刀开始、武器接触手掌、弓箭释放姿态、起跳瞬间。

### 5.2 MarkerWindow

用于描述一段持续的动画语义。

```csharp
[Serializable]
public struct MarkerWindow
{
    public MarkerId Id;
    public string Semantic;

    public float Start;
    public float End;
}
```

适合：

脚部支撑、腾空、武器挥动、双手握持、身体接触、特殊姿态保持区间。

不过对于循环动画，还需要处理跨越周期边界的区间。

例如右脚支撑区间：

```text
Start = 0.50
End   = 0.10
Wrap  = true
```

其实际含义是：

从当前循环的 50% 持续至下一循环的 10%。

不能简单地因为 End 小于 Start 就判定为非法区间。

### 5.3 MarkerWindow 不等于两个独立 MarkerPoint

假设设计师配置了两个点：

```text
FootContact.Begin
FootContact.End
```

如果动画从区间中途开始采样、从其他动画过渡进来，或者在区间尚未结束时被中断，仅依赖这两个事件就难以判断当前状态。

MarkerWindow 应当能够直接回答：

当前动画采样位置是否处于这个语义区间内？

因此未来 KV 应同时支持区间查询和区间边界跨越检测。

### 第五部分：Marker 身份与语义系统

### 六、问题三：使用字符串、枚举、Tag 还是 GUID？

现有 KV 使用字符串 ID。

例如：

```csharp
(0.5, "jab")
```

随着动画资产数量增加，这会暴露出一些问题。

假设我们将 `WeaponSwing` 重命名为 `WeaponSwingStart`，所有依赖旧名称的 ADTL 绑定可能立即失效。

如果使用枚举，那么每增加一种项目专属 Marker，都可能需要修改 KV 源码。

如果全部使用 GUID，又很难根据语义查找另一段动画中对应的标记。

### 解决思路：将身份与语义分离

| 字段          | 职责                |
| ----------- | ----------------- |
| MarkerId    | 当前 Marker 实例的稳定身份 |
| SemanticTag | 该 Marker 所表达的语义   |
| DisplayName | 编辑器中的显示名称         |
| SourceTime  | 原始动画时间位置          |
| Metadata    | 可选辅助信息            |

例如：

Animation Marker

MarkerId

8c2a…e741

SemanticTag

Weapon.Swing.Begin

DisplayName

开始挥刀

SourceProgress

42%

Provenance

人工标定

MarkerId 应在同一个 ACD 内保持稳定。

SemanticTag 则用于跨 ACD 的语义匹配。

需要特别注意，稳定 ID 主要解决同一个资产内的长期引用问题，而语义标签解决不同动画资产之间的替换问题。

两者不可互相取代。

### 七、问题四：同一段动画出现多个相同 Marker 怎么办？

例如一个双连斩动画。

两个 Marker 都可能具有：

```text
Animation.Weapon.Swing
```

但它们必须拥有不同的 MarkerId。

ADTL 未来可以提供以下绑定策略。

| 绑定方式            | 含义            |
| --------------- | ------------- |
| ById            | 精确绑定某个 Marker |
| BySemantic      | 要求语义匹配唯一结果    |
| FirstOccurrence | 匹配第一次出现       |
| LastOccurrence  | 匹配最后一次出现      |
| NthOccurrence   | 匹配第 N 次出现     |
| AllOccurrences  | 明确允许多次触发      |

例如：

普通单次攻击可以采用唯一语义匹配。

双连斩可以明确绑定 Swing 的第一次和第二次出现。

对于多结果的情况，系统不能默认随意选择一个 Marker。

特别是 Gameplay 事件的绑定，必须确保匹配结果明确、可审查。

### 第六部分：Marker Anchor 与 ADTL

### 八、问题五：ADTL 如何引用 ACD 中的 Marker？

这是本轮最重要的研究内容。

未来 ADTL 中的事件时间不必全部采用写死的归一化数值。

我们可以研究一种 TimeAnchor 时间锚定机制。

### 8.1 三种基础锚定方式

| AnchorType           | 含义                 |
| -------------------- | ------------------ |
| AbsoluteActionTime   | 动作逻辑秒数             |
| NormalizedActionTime | 动作归一化进度            |
| AnimationMarker      | ACD 素材 Marker 映射位置 |

例如：

```text
Hitbox.Begin
    Anchor = AnimationMarker
    Semantic = Weapon.Swing.Begin
    Offset = -0.025 ActionSeconds

Hitbox.End
    Anchor = AnimationMarker
    Semantic = Weapon.Swing.End
    Offset = +0.020 ActionSeconds
```

这意味着攻击判定窗口不是由 ACD 直接控制，而是 ADTL 明确选择某些动画语义作为时间依据。

两者之间依旧保持了权威分离。

### 九、Marker Offset 应该采用什么时间单位？

假设设计师想在挥刀姿态到达之前提前开启刀光。

提前 0.05 秒究竟是指哪一种时间？

| OffsetDomain         | 实际含义          |
| -------------------- | ------------- |
| SourceClipSeconds    | 原始动画提前0.05秒   |
| SourceClipNormalized | 原始动画提前指定比例    |
| ActionSeconds        | 动作作者时间提前0.05秒 |
| ActionNormalized     | 动作进度提前指定比例    |
| RealSeconds          | 现实时间提前0.05秒   |

这些效果在变速之后并不相同。

### ADTL Marker Anchor 实验台

假设 ACD 源动画1.5秒，完整片段播放。

ACD 挥刀 Marker

50%

AD.Duration

1.00s

启用非线性 TimeWarp

Offset 时间域

SourceClipSeconds · 原始动画秒数

ActionSeconds · 动作作者秒数

ActionNormalized · 动作归一化进度

事件时间偏移

\*\*

-0.05

s

Marker 对应动作进度

### 61.80%

最终 Event 进度

### 56.80%

Marker 动作时间

### 0.618s

Event 动作时间

### 0.568s

我建议第一阶段优先支持：

* ActionNormalized。

* ActionSeconds。

* SourceClipSeconds。

RealSeconds 偏移涉及动态攻速和暂停，无法总是在静态编译阶段准确解析，暂时不应作为普通 Gameplay Marker 锚定的默认能力。

### 十、自动适配与手动配置应当如何共存？

对于攻击判定、取消窗口、音效等配置，我建议支持三种不同的绑定关系。

| 模式           | 修改 ACD 或 TimeWarp 后 |
| ------------ | ------------------- |
| Manual       | ADTL 时间保持不变         |
| SnapToMarker | 编辑时吸附一次，保存独立时间      |
| FollowMarker | 保持绑定关系，重新解析时间       |

这三个模式解决不同的设计需求。

### Manual

适合严格按照战斗数值设计的规则。

例如某个技能规定前摇必须为 0.4 秒，无论替换什么动画，都不能自动改变。

### SnapToMarker

适合首次制作动作时快速对齐。

例如将攻击判定吸附至挥刀姿态，然后由设计师继续手动微调。

此后即使 Marker 改变，ADTL 也不会自动改变。

### FollowMarker

适合需要长期跟随动画关键姿态的配置。

例如挥刀音效、武器抓握表现，以及设计师明确授权跟随动画的攻击判定窗口。

不能默认所有事件都采用 FollowMarker。

否则动画系统的调整将间接改变战斗数值和动作公平性。

### 第七部分：替换 ACD 后的动作自动适配

### 十一、问题六：能否替换动画而不重新制作整个 AD？

这是未来 ACD 最大的生产力价值之一。

假设有一个 AD：

```text
AD_SwordAttack

Duration = 1.0s
ACD = ACD_K125

ADTL
├── SwingSound
├── TrailWindow
├── HitboxWindow
└── CancelWindow
```

现在我们希望将其动画替换为 K103。

### ACD 素材替换实验

以下 Marker 数值为假设性样例，非 K125、K103 的真实分析结果。

ACD_K125ACD_K103

| 挥刀音效   | 42%      |
| ------ | -------- |
| 攻击判定窗口 | 42%—58%  |
| 取消窗口   | 80%—100% |
| 动作总时长  | 1.0s     |

为便于理解，本例采用线性时间映射，假设攻击判定和刀光已显式授权跟随 Marker。

可以看到，当我们切换 ACD 时：

挥刀音效、刀光和攻击窗口重新解析，而取消窗口和动作总时长仍然保持不变。

这种机制可以大幅降低动作变体的制作成本。

但自动适配不代表动画之间可以无条件互换。

### 十二、需要建立 Animation Semantic Contract

假设某个 AD 明确要求：

```text
Required Markers
├── Weapon.Swing.Begin
├── Weapon.Swing.End
└── Recovery.Begin
```

那么替换 ACD 时，编辑器首先应该验证新资产是否具有这些语义。

ACD Replacement Validator

存在冲突

Weapon.Swing.Begin

匹配成功

Weapon.Swing.End

匹配成功

Recovery.Begin

缺失标记

Rig Compatibility

兼容

MotionProfile

需要重新检查

CancelWindow

保持原配置

示例：缺失必要语义时，不允许静默完成正式战斗资产的替换。

还需要检查：

动画是否具有正确的武器类型、骨架适配性、挥刀次数、动作方向以及必要的运动数据。

即使两个动画都有挥刀 Marker，也不意味着它们的攻击范围、根位移、武器轨迹完全一致。

自动适配只能解决时间语义对齐，不能自动证明战斗行为等价。

### 第八部分：事件派发与运行时架构

### 十三、问题七：是否需要一个统一的 EventDispatcher？

我认为需要统一的跨越检测数学与信号契约，但不需要一个负责所有 Gameplay 和动画事件的万能派发器。

推荐的运行时架构如下。

ActionClock

上一逻辑进度 → 当前逻辑进度

ADTL Runtime

Action 时间域

Action Events

Gameplay Windows

Cancel Rules

Gameplay Modules

执行与裁决

KV Runtime

TimeMap → Clip 时间域

Clip Marker Cursor

Semantic Windows

Signal Arbitration

Presentation Modules

音效、IK 等消费者

需要强调的是：如果 ADTL 使用 FollowMarker 模式，那么相关 Marker 应优先在 AnimationPlan 编译阶段解析为 Action 时间域事件。

不必让 ADTL 在运行时订阅 KV 的挥刀通知来开启攻击判定。

这样即使是无动画的服务端模拟、关闭角色渲染、远距离动画降频等场景，Gameplay 仍然能够正常推进。

对于未来联机系统，这一点尤其重要。

### 十四、问题八：事件应该采用什么触发区间？

设上一帧进度为 ，当前帧进度为 ，Marker 位置为 。

正常正向播放时，推荐跨越条件为：

p_0 < m \\le p_1

动作开始时的零点事件则采用独立的 Start 规则。

这样能够避免相邻帧在边界重复触发同一个 Marker。

### Marker Crossing 实验台

上一帧进度

20

%

当前帧进度

75

%

本次跨越的 Marker 数量

### 4

派发顺序

25% → 40% → 40% → 60%

即使两个不同 Marker 位于同一个时间点，也应分别保留其身份与稳定派发顺序。

同一时间发生多个事件时，还需要建立确定性的排序规则。

例如攻击开始和攻击结束恰好位于同一个时间点，这种零长度 Gameplay 窗口原则上应该在验证阶段被拒绝，而不是依靠执行顺序掩盖配置错误。

对于不同窗口的交界处，可以采用先退出旧窗口、再进入新窗口的基础约定，并由 ADTL 进一步定义同帧事件的执行优先级。

### 第九部分：持续事件与生命周期清理

### 十五、问题九：为什么开启刀光之后，角色被打断，刀光可能永远不关闭？

这是传统 AnimationEvent 方案经常遇到的问题。

例如：

```text
0.30 → TrailOn
0.70 → TrailOff
```

如果角色在 0.50 时被敌人打断，那么 TrailOff 永远不会正常触发。

同样的问题还可能出现在：

无敌状态、Hitbox、武器挂接、蓄力特效、重力控制、移动限制等持续功能上。

### 解决思路：从成对事件升级为有生命周期的 Window

持续效果不能只依赖未来某个结束 Marker 进行清理。

未来 ADTL 中的持续效果可以拥有这样的生命周期契约：

```csharp
public interface IWindowExecution
{
    void Enter(WindowContext context);

    void Exit(WindowContext context);

    void Cancel(WindowContext context);
}
```

这只是概念接口。

更重要的是，Enter 所创建的运行时效果应该属于当前 ActionInstance，拥有独立的资源句柄。

例如一次动作可能持有：

```text
ActionInstance #1024
├── HitboxLease
├── TrailLease
├── MovementLockLease
└── InvulnerabilityLease
```

动作取消时，根据各效果的终止策略统一清理。

但并不是所有效果都应该被无条件撤销。

例如已经发射的投射物、已经造成的伤害、已经正式提交的装备变更，可能拥有独立生命周期。

因此应区分：

| 类型        | 取消后的策略    |
| --------- | --------- |
| 动作拥有的持续刀光 | 停止或淡出     |
| 尚未关闭的攻击判定 | 立即撤销      |
| 动作临时无敌    | 释放当前动作的授权 |
| 已发射投射物    | 按自身生命周期继续 |
| 已结算伤害     | 不因动画取消而撤销 |
| 已提交装备状态   | 由装备事务规则决定 |

这一点对于你之后准备开发的装备、卸下武器以及双人演出系统也很重要。

武器抓握的 ACD Marker 可以作为装备事务的时间锚点，但 Marker 本身不能直接决定角色是否成功装备武器。

### 第十部分：循环动画与混合事件去重

### 十六、问题十：Walk 和 Run 混合时为什么会发出两次脚步声？

假设 Walk 和 Run 都拥有 LeftFootContact Marker。

当它们以 50% 权重同时播放时，如果两个动画分别派发脚步事件，就可能出现一次落脚播放两次音效的问题。

### 16.1 四种事件仲裁方案

| 方案                  | 原理          | 评价             |
| ------------------- | ----------- | -------------- |
| All Sources         | 所有动画独立派发    | 容易重复           |
| Dominant Source     | 只允许最高权重动画派发 | 权重变化时可能漏事件     |
| Active Target       | 只允许当前目标动画派发 | 适合普通动作淡变       |
| Semantic Sync Group | 根据统一步态相位派发  | 更适合 Locomotion |

对于现有 `MarkedClipPlayer`，只允许当前目标交付 Marker，是一种合理的初始方案。

但对于高级 Locomotion，单纯选择当前权重最大的动画仍然不够。

因为 Walk 与 Run 的主导权可能恰好在落脚瞬间切换。

未来应当由 GaitSyncGroup 或 ContactCoordinator 根据统一相位、左右脚语义和实际接触状态生成脚步信号。

例如：

```text
GaitSession = 17
Cycle       = 23
Foot        = Left
Contact     = Begin
```

这个组合可以作为当前脚步发生实例的身份，从而避免多个源动画重复提交同一次落脚。

同时还需要考虑角色实际是否接触地面。角色突然悬空时，不能只因动画进入 FootContact 窗口就必然播放脚步声。

### 十七、循环 Marker 应使用展开时间

对于循环动画，单纯保存 0—1 的归一化进度是不够的。

例如：

```text
PreviousProgress = 0.90
CurrentProgress  = 0.15
```

仅看这两个值，很难判断动画发生了正常循环、倒放，还是 Seek。

因此运行时可以保留不折返的累计相位，或者明确保存周期编号。

### 循环 Marker 跨越实验

从展开相位0.85开始推进，每个周期包含0.2和0.7两个 Marker。

当前周期

### 2

圈内进度

### 35%

跨越事件

### 3

事件顺序：1.20 → 1.70 → 2.20

现有 `MarkedClipPlayer` 已经具备基础多圈跨越计算，但未来需要补充能够携带周期身份、Marker 身份与语义的结构化信号。

而不是只向调用者返回字符串列表。

### 第十一部分：Marker 自动提取与人工修正

### 十八、哪些 Marker 可以自动分析？

随着 GASP 动画库的导入，我们不可能完全依靠手工标注每一个动画。

因此 ACD 应当建立离线语义分析工具链。

| Marker 类型     | 自动提取思路         | 自动化可行性    |
| ------------- | -------------- | --------- |
| FootContact   | 足部高度、速度、相对地面位置 | 较高        |
| ToeOff        | 足部高度与速度变化      | 较高        |
| Airborne      | 左右脚接触状态        | 较高，依赖接触检测 |
| RootTurn      | Root 朝向变化      | 较高        |
| Pivot         | 朝向、速度、支撑脚变化    | 中等        |
| Jump Apex     | 根轨迹或身体高度峰值     | 较高，依赖轨迹来源 |
| WeaponSwing   | 手部及武器轨迹速度      | 中等        |
| WeaponGrab    | 手与武器接触关系       | 中等或较低     |
| Hitbox Window | 游戏设计规则         | 不应完全自动决定  |
| Cancel Window | 动作平衡与玩法设计      | 人工决定      |

自动提取只能提供候选标记。

例如武器速度达到峰值，不一定就是设计师希望开始攻击判定的位置。

因此每份生成数据应记录来源：

```text
Manual
AutoGenerated
Imported
ManuallyCorrected
```

还可以保存算法版本、源动画版本、分析骨架与置信度信息。

### 自动更新流程

```mermaid
flowchart TD
    A[AnimationClip] --> B[离线采样]
    B --> C[语义分析算法]
    C --> D[生成候选 Marker]
    D --> E[人工预览与修正]
    E --> F[保存人工 Override]
    D --> G[Generated Marker Data]
    F --> H[Effective Marker Data]
    G --> H
    H --> I[ACD 消费者]
```

重新执行分析算法时，只更新 Generated Marker Data。

人工标定结果应保留，并在源素材变化后进入待复核状态，而不是静默覆盖。

### 第十二部分：ACD Marker 静态数据结构

### 十九、ACD V4 候选模型

经过本轮研究，ACD 可以继续保留之前的核心结构，但进一步扩展 Marker 相关数据。

```csharp
public sealed class ActionClipDefinition
    : ScriptableObject
{
    public int SchemaVersion;

    public AnimationClip Clip;

    public AnimationSegment SourceRange;

    public AnimationSemanticData Semantics;

    public AnimationMarkerTrack[] MarkerTracks;

    public RigCompatibilityData RigCompatibility;

    public AnimationAnalysisData Analysis;
}
```

其中 MarkerTrack 可以组织不同类型的语义。

```csharp
[Serializable]
public sealed class AnimationMarkerTrack
{
    public string TrackSemantic;

    public MarkerPoint[] Points;

    public MarkerWindow[] Windows;
}
```

可能存在的轨道包括：

```text
ACD_K125
├── Body Motion
├── Foot Contact
├── Weapon Motion
├── Hand Interaction
├── Pose Semantics
└── Custom Markers
```

不同动画可根据需求创建不同轨道，不需要每个 ACD 都配置完整的轨道集合。

### 二十、ADTL 的 TimeAnchor 候选结构

```csharp
[Serializable]
public struct TimelineTimeAnchor
{
    public AnchorMode Mode;

    public float ActionTime;

    public MarkerSelector Marker;

    public float Offset;

    public OffsetTimeDomain OffsetDomain;

    public MissingMarkerPolicy MissingPolicy;
}
```

解析过程应该发生在正式执行之前。

```text
ADTL Definition
    ↓
读取 ACD Marker
    ↓
解析 MarkerSelector
    ↓
TimeMap 逆向映射
    ↓
应用 Offset
    ↓
校验事件顺序与时间范围
    ↓
ResolvedActionTimeline
```

这样运行时只需要消费已经解析好的时间点和时间区间。

不必每帧根据名称重新搜索 Marker，也不必每帧执行逆向时间映射。

对于动画变体动态选择的情况，可以在选择完成后解析对应的 Timeline，并按 ACD、Binding 与数据版本进行缓存。

### 第十三部分：ACD Editor 与 AD Studio 协同设计

### 二十一、未来的动画语义编辑器应该是什么样的？

ACD Editor 主要负责素材时间轴。

AD Studio 主要负责动作时间轴。

但是两个编辑器应该具有互相预览和定位的能力。

KineVance · ACD Marker Editor

概念原型

![Insane Aircombo AnimSet](https://images.openai.com/static-rsc-4/-B-Gcrz-Ichigdk80M5ioZvR6i7e9hPysBT53u93ftmIcBVuenMxugH7cRmMOfQlvM1W2tDOh6KzSIWVnDqk_4BV0_xI2Xe0UPzT5q02Ttg8aUc3VuSEEwxqyI-8YuWNthzAHyV3YjOTc-LOzXdxyAy0PkS6vKjU4-ewNr-xEiq6ig2biTjo_AyH7oTco_PW?purpose=fullsize)

Source

ACD_K125

素材采样时间（假设1.5s）

### 0.630s

素材归一化进度

### 42%

拖动游标只演示时间轴位置。此处的角色图片不是实际工程的动画预览，也不会随游标重新采样。

ACD Editor 后续需要支持帧级吸附、骨骼轨迹查看、Marker 添加与拖动、Window 区间编辑、自动检测建议、人工修正和数据验证。

而 AD Studio 中，应当显示这些 Marker 经过 TimeWarp 后对应的动作位置，并允许直接建立 TimeAnchor。

这样可以减少设计师不断打开不同资产进行手工同步的操作。

### 第十四部分：工程验收

### 二十二、Marker 专项测试清单

| 编号    | 测试场景                  | 验收目标                 |
| ----- | --------------------- | -------------------- |
| MK-01 | Marker 重命名            | 稳定 ID 引用不失效          |
| MK-02 | 同名多个 Marker           | 按选择规则正确匹配            |
| MK-03 | Clip 裁剪               | 区间外 Marker 不被错误派发    |
| MK-04 | 非线性 TimeWarp          | 逆向映射位置准确             |
| MK-05 | 零速率区间                 | 不重复派发同一到达信号          |
| MK-06 | 不同 Offset 时间域         | 解析结果符合各自语义           |
| MK-07 | ACD 替换                | 必要语义缺失时显式报错          |
| MK-08 | Manual / FollowMarker | 正确保持或更新事件时间          |
| MK-09 | 单帧跨多个 Marker          | 顺序稳定且无遗漏             |
| MK-10 | 单帧跨整个 Hitbox 窗口       | 有效区间得到碰撞检测           |
| MK-11 | 动作取消                  | 所属持续效果正确清理           |
| MK-12 | 从 Window 中途开始播放       | 正确识别初始区间状态           |
| MK-13 | 循环跨多圈                 | Marker 按发生实例正确计数     |
| MK-14 | Walk / Run 混合         | 一次有效落脚只产生一次脚步信号      |
| MK-15 | 动画 Seek               | 不触发实际 Gameplay       |
| MK-16 | 多角色共享 ACD             | Marker 游标互不影响        |
| MK-17 | 自动分析重新烘焙              | 人工标定不被覆盖             |
| MK-18 | 关闭动画渲染                | ADTL Gameplay 仍能独立执行 |

其中 MK-09、MK-13、MK-15、MK-16 可以继承现有 KV 的部分测试基础。

其余测试需要随新功能逐步建立。

### 第十五部分：本轮候选研究决议

### ACD-R103—R112 · Marker 数据与职责

| 编号   | 决议                                         |
| ---- | ------------------------------------------ |
| R103 | Marker 描述动画语义，不直接执行 Gameplay               |
| R104 | 区分 Semantic Marker、Semantic Window 与 Event |
| R105 | ACD 支持 MarkerPoint 与 MarkerWindow          |
| R106 | MarkerWindow 支持直接状态查询                      |
| R107 | 循环区间需要显式跨周期语义                              |
| R108 | Marker 稳定身份与语义标签分离                         |
| R109 | MarkerId 在所属资产内保持稳定                        |
| R110 | SemanticTag 用于跨动画语义匹配                      |
| R111 | 允许同语义 Marker 多次出现                          |
| R112 | 多结果匹配需要显式选择策略                              |

### ACD-R113—R122 · ADTL 锚定与自动适配

| 编号   | 决议                                  |
| ---- | ----------------------------------- |
| R113 | ADTL 支持独立时间与动画语义锚定                  |
| R114 | 时间锚定不改变 ADTL Gameplay 权威            |
| R115 | Marker Offset 必须明确时间域               |
| R116 | 支持 Manual、SnapToMarker、FollowMarker |
| R117 | Gameplay 事件不默认自动跟随 Marker           |
| R118 | ACD 替换前检查必要语义契约                     |
| R119 | 必要 Marker 缺失时禁止静默回退                 |
| R120 | 自动时间适配不代表战斗行为等价                     |
| R121 | 优先在执行前解析 Marker 锚定                  |
| R122 | Gameplay 不依赖实际动画渲染与采样回调推进           |

### ACD-R123—R132 · 事件执行与工具链

| 编号   | 决议                                |
| ---- | --------------------------------- |
| R123 | 正向事件采用明确的半开半闭跨越规则                 |
| R124 | 同时刻事件必须具有确定性执行顺序                  |
| R125 | 持续效果具有独立生命周期与清理策略                 |
| R126 | 动作取消时释放由该动作拥有的持续资源                |
| R127 | 已提交 Gameplay 结果不随视觉淡出自动撤销         |
| R128 | 混合动画 Marker 需要统一仲裁                |
| R129 | Locomotion 脚步优先研究步态同步组仲裁          |
| R130 | 循环事件需要周期及发生实例身份                   |
| R131 | 自动生成 Marker 与人工修正数据分离             |
| R132 | ACD Editor 与 AD Studio 提供跨时间域协同编辑 |

此前累计

### 102

本轮新增

### 30

累计编号

### 132

### 第十六部分：ACD 研究总进度

研究章节

### 5 / 12

### 41.7%

ACD-00 · 系统导论与源码审查

ACD-01 · 动画资产与静态数据结构

ACD-02 · AD 与 ACD 解耦

ACD-03 · 时间域、裁剪、变速与 TimeWarp

ACD-04 · AnimationMarker 与 ADTL

ACD-05 · Root Motion 与 XYZ 三轴运动分析

下一轮

ACD-06 · 步态、支撑脚与足部接触

ACD-07 · Start、Stop、Pivot

ACD-08 · 骨骼重定向与 GASP 工具链

ACD-09 · ACD 可视化编辑器

ACD-10 · Motion Matching

ACD-11 · 编译、缓存、迁移与验收

### 下一轮 · ACD-05：Root Motion 提取与 XYZ 三轴运动分析

下一轮将进入与你旧工程 MotionProfile 系统直接相关的研究。

| 研究对象                    | 需要解决的问题                      |
| ----------------------- | ---------------------------- |
| Root Motion Extraction  | 如何准确提取原始动画位移                 |
| Root Rotation           | 如何提取朝向变化                     |
| In-place Conversion     | 如何制作原地动画                     |
| XYZ Motion Curves       | 三轴累计位移如何表达                   |
| Motion Coordinate Space | 局部空间、初始朝向、动态朝向               |
| Curve Fitting           | 如何避免密集 Key 造成的微小速度波动         |
| Key Reduction           | 如何精简曲线且保留运动特征                |
| Motion Retargeting      | 不同身材角色如何适配位移                 |
| MotionProfile Generator | 如何从 ACD 分析数据生成 MotionProfile |
| TimeWarp Integration    | 动画变速如何同步三轴运动                 |
| Motion Validation       | 如何检测滑步、过冲和轨迹误差               |
| Motion Preview          | 如何同时预览动画、轨迹与实际角色移动           |

这里需要继承此前上传的《XZY三轴MotionProfile位移曲线》研究，但进一步建立可测量的拟合误差与运动质量标准，而不仅仅追求曲线视觉上的平滑。

\*\*本轮研究边界：\*\*本次重新读取了 GitHub 中的 Marker 播放器、游标、Action-KV 绑定源码以及 KV 04.02、04.03 研究章节。Marker 稳定身份、Window 生命周期、TimeAnchor、自动适配和语义仲裁均是新增候选设计，尚未实现或验证。没有修改工程，也尚未逐条核查全部 AD 主线历史决议。

最终，本轮最重要的原则可以概括为：

ACD 提供动画语义事实，ADTL 决定动作执行规则，KV 提供时间映射与表现信号，具体 Gameplay 和表现模块负责各自的执行与裁决。

思考了 34s

### ACD-05 · Root Motion 提取与 XYZ 三轴运动分析

本轮新增：策划向能力总结（Design Capability Summary）。

从本章开始，技术研究不只回答程序应该如何实现，还要回答战斗策划在系统完成后能够制作什么样的动作、解决什么表现问题、能够调整哪些参数，以及如何验收制作结果。

以后每一章都应该形成这样的闭环：

| 研究层次 | 回答的问题           |
| ---- | --------------- |
| 问题研究 | 当前系统存在哪些不足？     |
| 技术原理 | 为什么会出现这些问题？     |
| 架构设计 | 各个系统如何协作解决？     |
| 策划能力 | 系统完成后，策划可以制作什么？ |
| 验收标准 | 如何证明这项能力真正可用？   |
| 候选决议 | 哪些设计需要纳入正式规范？   |

ACD-05 的核心目标是：让任意具有有效运动信息的动画素材，能够被分析、提取、编辑，并转化为可由 AD 和 KCC 控制的角色运动。

ACD 专题研究进度 · 本轮目标

### 6 / 12

### 50%

ACD-00 — ACD-04 · 基础架构、时间与事件

ACD-05 · Root Motion 与三轴运动分析

ACD-06 · 步态与足部接触

ACD-07 — ACD-11 · 后续研究

继承 ACD-R001—R132，本轮从 R133 开始。

### 一、策划向能力预览

这一章完成施工并通过验收后，策划应该能够利用已有动画资源，制作以下动作，而不必每次都要求程序员单独编写位移逻辑。

![\[INTRO\] Sou - Vindictus](https://images.openai.com/static-rsc-4/fzmdZA1L9olPaInfRENhGgmxmWS6W2U2YqeUIIiTyIWZ03Tmb5YQ3vPau4ElJU5IwEOYBTRYsFp9HESYY6mryyymw-iniYCr2zlagg5vMjOXZ550b2UTzb1e2L5tpVHCEoZZq6K312oMrWKeavhgKAxStNsYZV6uYVFRJYCPiKC4RQFanUZXPT_hQkre2BEt?purpose=fullsize)

突进攻击与追击斩

从攻击动画提取前进轨迹，调整突进距离、起步时机、制动节奏，并保持挥刀姿态与移动同步。

![Neues Mittelalter Third-Person Action RPG angekündigt - Fantasy-Erlebnis Arise of Awakener kommt 2023](https://images.openai.com/static-rsc-4/jTaoR9rTrBYvFLXf8lb7BC9r5X6G8Lq4GNYosgTXAW5-gyBMXXhFLdZbfJ_je59vKz-O8tQoB_BRryamfw3Aax3SosN0W2Lw9rDqa2A7W0GPGXqnpAa3PhWoR83k18cnp_JPgNlHJAbNcvNGvanN5aetB76gJFAs6cHYF2Bm59_Udh92cl_Yb2pkxCb88_Xi?purpose=fullsize)

跳劈、升龙斩、空中下砸

分别编辑水平位移与垂直高度，控制起跳、滞空、最高点和下降过程。

![9/1に発売する台湾のOverBorder Studioによる注目の3D ARPG 《Thymesia》のゲームシステムを公開！ | Game Source Entertainment](https://images.openai.com/static-rsc-4/3LxYZw_ru995BV5bp1Kzx0gFApa0O1bBfs0npEVCVWlZMVMGh7U1-D1WowPDGXtgiK_Xdq8cr74Xngj2-CNFvPcOI229ju6oMeABLLtWyRLYhRJneWX5JxxmHtaK6K6mv_4lzrXtyIxAqyXcaAl9_XqWDHpMd2d8SOPJDTKs_N8md_kTDnwEU3WOkC63sN5M?purpose=fullsize)

侧闪、后撤与位移型闪避

保留原始动作的移动节奏，调整闪避方向、距离及速度变化。

![Unreal Engine - Procedural Turn in Place System Download for UE (5.0-5.4)](https://images.openai.com/static-rsc-4/47tMJG_nr8ILfdmS61Tr71EOo1IO4txz_opVCoSQP0W9m433YGT8DFtp9Ye8lFeZZyLZ4Y9NAlJ1K1srRMIhAsKS1j4wS6S1ggI0FfTojRpw8qHKW1ES7yz3ZAOZZhZN9ZBnf_M_YCYad2XgLNwZygxKIk-6O-dOVfC2td9zJC0TO8-G-rHHHbrTFpbqfQIy?purpose=fullsize)

转身攻击与 Pivot

分析动画自身的旋转轨迹，使角色朝向变化与身体转向动作保持协调。

![RPG_Animations - Torch,Lantern,Enemy Attack,Hit,Magic](https://images.openai.com/static-rsc-4/UaxzUgB2FExiPV45JMF6RvKsk2A8pWkEkrzG10M-L01KzH7X7oBcIkKu8UkNlNFhNK-NRZ4UPD2Yh9NxLVs4E8pbtkuoP4j2TmLfvNgNHrpM7SBjCH5x56zVvVhXHMYM6hUi7klmNtYvEYFNJquwHa4N2sYGO97ycRLyfR2IMQIrK7-0pnxVrFZElm3ptPHA?purpose=fullsize)

受击后退与击飞表现

利用素材轨迹建立受击运动模板，再根据攻击强度、碰撞和角色状态进行调整。

这些是本章的目标能力，不代表当前 KV 已经实现，也不代表仅凭 ACD 就可以完整实现所有相关 Gameplay。它们需要 ACD、Motion、AD 和 KCC 共同配合。

### 第二部分：现有工程问题与技术基础

### 二、当前 KV 是否已经具备完整的 Root Motion 能力？

本轮重新检查了 GitHub 中的 [ClipPlayback.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs?utm_source=chatgpt.com) 和 [MotionIntegration 实验记录](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/MotionIntegration/README.md?utm_source=chatgpt.com)。

现有 KV 使用手动推进的 PlayableGraph，要求专用 Animator 关闭自动 Root Motion，并通过 `SetTime()` 和 `Evaluate(0)` 完成姿态采样。

这个架构与我们未来自主控制角色运动的目标是一致的。

但现有运动实验记录也明确指出，尚未完成世界空间位移、专用 Pivot、真实足部接触标注与实机操控验收。

| 技术能力               | 当前审查结果 |
| ------------------ | ------ |
| 手动动画采样             | 已实现    |
| 禁止 Animator 自动移动实体 | 已实现    |
| 动作进度与动画时间映射        | 已实现    |
| 八方向动画混合            | 已有实验   |
| 不同采样频率的一致性         | 已有局部实验 |
| ACD 原始根轨迹提取        | 尚未确认实现 |
| XYZ 曲线自动生成         | 尚需建设   |
| 曲线拟合与关键点精简         | 尚需建设   |
| MotionProfile 自动生成 | 尚需建设   |
| KCC 与动画运动完整协作      | 尚需验收   |
| 真实世界空间脚滑检测         | 尚需验收   |

因此，本轮不是简单地打开 Animator 的 Apply Root Motion，而是要建立一套独立于动画播放器的运动数据生产机制。

### 第三部分：Root Motion 的数据所有权

### 三、问题一：Root Motion、MotionProfile 与 KCC 有什么区别？

这三个概念如果没有明确区分，未来一定会出现重复位移、运动失控和动作无法复用的问题。

ACD · Source Motion

原始动画实际上包含怎样的运动？

原始位移、旋转、步幅、速度、轨迹特征

MotionProfile · Authored Motion

策划希望角色怎样运动？

计划距离、高度、方向、加减速节奏

KCC · Resolved Motion

在当前环境中，角色实际上能够怎样运动？

墙体碰撞、坡面、接地、障碍物、实际位移

例如一个攻击动画本身向前移动了1.2米。

策划希望强化版攻击移动3米。

但是角色前方0.8米处有墙。

| 数据层                | 距离       |
| ------------------ | -------- |
| ACD 原始运动           | 1.2m     |
| MotionProfile 计划运动 | 3.0m     |
| KCC 实际运动           | 约0.8m或更少 |

三者都可能是正确的数据。

它们只是描述了不同层面的事实。

### 解决思路

ACD 保存动画原始运动信息，MotionProfile 保存可编辑的运动设计，AD 决定采用哪一种运动策略，KCC 负责最终运动裁决。

不能让 ACD 直接决定实体最终的 Transform。

### 四、问题二：为什么不能直接依赖 Unity Root Motion？

Unity 的 Root Motion 是一种有效的动画运动机制，但不能简单等同于我们的完整角色运动系统。

Unity 官方文档说明，Humanoid 的根运动涉及 Body Transform 与 Root Transform 的计算；Generic 动画则使用指定的根节点作为运动来源。Rotation、Position Y、Position XZ 的导入设置也会影响运动提取结果。Unity Manual +2

这意味着，即使两个动画看起来相同，它们经过不同导入配置后，能够获取的 Root Motion 也可能不同。

直接依赖 Animator 自动应用运动，会给我们的系统带来以下问题。

| 场景     | 需要额外解决的问题         |
| ------ | ----------------- |
| 撞墙     | 动画计划位移如何被碰撞系统限制   |
| 攻击突进   | 如何独立调整攻击距离        |
| 空中攻击   | 动画 Y 轴位移与重力如何协调   |
| 动态攻速   | 位移如何与动作时间同步       |
| 动作取消   | 未完成的根位移如何终止       |
| 多动画混合  | 谁拥有最终运动权威         |
| 联机     | 服务端如何计算不依赖渲染的运动   |
| 低频动画更新 | Gameplay 位移能否稳定执行 |

这些问题并不是 Unity Root Motion 无法解决，而是需要额外的控制层。

对于当前 KV、ADS、KCC 的整体架构，我更推荐采用：

离线提取动画运动，运行时由 Motion 系统计算计划位移，再交给 KCC 执行。

### 第四部分：Root Motion 提取工具链

### 五、问题三：如何准确获取动画的原始运动？

首先需要区分三个容易混淆的对象。

| 对象            | 含义        |
| ------------- | --------- |
| Entity Root   | 游戏实体运动参考点 |
| Motion Root   | 动画运动提取参考  |
| Hips / Pelvis | 骨盆骨骼及身体姿态 |

不能直接将骨盆的全部位移当作角色运动。

例如待机动画中的呼吸、身体摇摆、下蹲和骨盆高度变化，都可能产生骨骼位移，但并不意味着角色实体应该移动。

### 5.1 推荐提取方式

建议研究两种提取后端。

| 方案                      | 使用条件                            |
| ----------------------- | ------------------------------- |
| 骨架根节点采样                 | 原始素材具有明确的运动根节点                  |
| Animator Root Motion 评估 | 需要获得 Unity 导入、Avatar 重定向后的实际根运动 |

第一种适合结构明确的原始 FBX 数据。

第二种适合验证经过 Unity Humanoid 重定向后，动画实际产生的根运动。

Unity 提供 `Animator.deltaPosition`、`Animator.deltaRotation` 以及 `OnAnimatorMove` 等接口，可以作为专用提取工具的候选基础。Unity 脚本 API +2

不过，提取环境与现有 KV Player 应当分离。

不能假设现有 `SetTime()` 加 `Evaluate(0)` 的姿态预览流程，自然就能够产生正确的连续根运动增量。

需要专门验证：

* 顺序时间推进和随机采样是否得到一致的累计轨迹。

* Humanoid 与 Generic 的提取差异。

* Root Transform 导入选项的影响。

* Avatar 重定向后的位移尺度。

* 循环动画首尾的运动增量。

* 非零初始位置与初始朝向。

### 5.2 完整提取流程

```mermaid
flowchart TD
    A[原始 AnimationClip] --> B[验证骨架与导入配置]
    B --> C[独立预览角色]
    C --> D[连续采样 Root Position 和 Rotation]
    D --> E[统一初始坐标系]
    E --> F[保存原始运动采样]
    F --> G[轨迹与速度分析]
    G --> H[拟合及关键点精简]
    H --> I[生成 ACD AnalysisData]
    I --> J[按需生成 MotionProfile]
    J --> K[策划调整及预览]
    K --> L[AD 绑定并交给 KCC]
```

这里的关键点是：原始采样必须保留。

后续即使拟合算法出现问题，也可以重新生成曲线，而不必反复导入原始动画。

### 第五部分：XYZ 三轴位移曲线

### 六、问题四：为什么需要分别编辑三个轴？

对于我们的 Unity 工程，建议统一采用以下坐标语义。

| 轴向       | 典型用途        |
| -------- | ----------- |
| X        | 侧闪、横向攻击、侧移  |
| Y        | 跳跃、升龙、下砸、击飞 |
| Z        | 突进、后撤、追击    |
| Rotation | 转身、回旋、Pivot |

这里不再将 MotionProfile 局限为单一方向上的距离曲线。

例如一个右侧跳劈动作，可以同时拥有 X、Y、Z 三轴位移。

### 6.1 策划交互实验：三轴运动编辑

MotionProfile · 侧向跳劈

策划编辑原型

X · 侧向距离

1.0m

Y · 最大高度

1.8m

Z · 前进距离

3.0m

最高点时机

40

%

空间轨迹预览

动作预览进度

40%

X

### 0.35m

Y

### 1.80m

Z

### 1.06m

恢复默认跳劈配置程序化轨迹示例，用于演示策划可调参数，并非来自真实动画提取或物理模拟。

这意味着策划可以保留同一套跳劈动画，但制作出不同的技能变体。

| 动作    | X    | Y 峰值 | Z     |
| ----- | ---- | ---- | ----- |
| 普通跳劈  | 0m   | 1.2m | 1.5m  |
| 远距离跳劈 | 0m   | 2.0m | 4.0m  |
| 右侧跳劈  | 2.0m | 1.5m | 2.0m  |
| 后撤跳斩  | 0m   | 1.0m | -2.0m |
| 原地升龙斩 | 0m   | 3.0m | 0m    |

这些参数只是示例。实际可调整范围仍然受到动画姿态、脚部接触和游戏平衡的限制。

### 七、问题五：累计位移曲线应该如何保存？

我建议正式 MotionProfile 优先采用累计位置曲线，而不是将每一帧的位移增量直接保存为 AnimationCurve。

P(u)=(X(u),Y(u),Z(u))

每一帧需要提交的计划位移为：

\\Delta P=P(u_1)-P(u_0)

这样，不论动作以30Hz、60Hz还是120Hz推进，都可以通过同一条累计曲线计算对应的运动区间。

对于一段被裁剪的动画，设最终素材范围为 ，应当重新建立局部零点：

P_{segment}(s)=P(a+(b-a)s)-P(a)

这里假设所有位置已经表达在同一个参考坐标系中。

因此，动画从中间开始播放时，不能直接将原始曲线当前位置作为实体位移，否则角色可能在动作开始瞬间发生位置跳跃。

### 一个重要细节：净位移不等于峰值，也不等于总路程

例如跳跃动作结束时：

Y(1)=0

但角色在中间可能达到2米高度。

如果用最终位移作为 Y 轴归一化分母，就会出现除零错误。

因此需要分别记录：

| 运动参数            | 含义     |
| --------------- | ------ |
| NetDisplacement | 最终净位移  |
| PathLength      | 累计运动路程 |
| MinDisplacement | 各轴最小位置 |
| MaxDisplacement | 各轴最大位置 |
| PeakHeight      | 最大垂直高度 |
| AverageVelocity | 平均速度   |
| PeakSpeed       | 最大瞬时速度 |

这对于升龙斩、原地跳跃、先前进再后撤、回旋攻击等动作尤其重要。

### 第六部分：曲线拟合与关键点精简

### 八、问题六：为什么之前提取的曲线明明很平滑，运动还是不自然？

我重新阅读了项目中上传的《XZY三轴MotionProfile位移曲线.txt》。

原研究指出一个重要现象：原始运动采样拥有大量密集 Key，相邻关键点经过局部切线处理后，可能产生许多微小的加速与减速，看上去是一条连续曲线，但整体运动缺乏自然的速度趋势。

原文建议的路线是：

```text
Root Motion
    ↓
原始采样
    ↓
平滑处理
    ↓
关键点提取
    ↓
重新拟合
    ↓
AnimationCurve
```

这个方向值得继承，但其中的数学判断需要修正。

普通 Catmull-Rom 和 Hermite Spline 并不自动保证二阶导数连续。

三次样条可以构造为 C2 连续，而 PCHIP 主要提供 C1 连续和保形能力，避免单调数据在插值时产生额外的过冲。SciPy v1.18.0 Manual +2

另外，Key 数量多并不必然导致运动异常。如果原始采样和插值切线正确，密集关键点也可以忠实表现自然运动。

因此我们需要研究的不是单纯减少 Key，而是如何保持轨迹准确、速度自然，并控制拟合误差。

### 8.1 位置、速度、加速度是三种不同的观察对象

| 数据   | 数学表达 | 策划感受到的效果   |
| ---- | ---- | ---------- |
| 位置   |      | 角色移动到哪里    |
| 速度   |      | 动作快慢       |
| 加速度  |      | 起步、制动、冲击变化 |
| Jerk |      | 加速度变化是否突兀  |

### 为什么位置曲线平滑还不够？

整体平滑曲线

含微小位置波动

数学示意：位置中的微小波动，在求导后可能变成明显的速度和加速度振荡。

策划看到的是角色在向前移动。

但真正影响运动质感的，往往是速度与加速度如何变化。

### 九、不同曲线算法应该服务不同的动作需求

不建议所有动画都使用同一种全局平滑算法。

| 拟合方式            | 适用场景          | 注意事项       |
| --------------- | ------------- | ---------- |
| Raw             | 原始运动复现        | 保留全部采样特征   |
| Linear          | 简单轨迹、基准测试     | 速度可能在节点突变  |
| Cubic Hermite   | 人工编辑关键点及切线    | 需要控制过冲     |
| PCHIP / 保形插值    | 单向突进、制动       | 不保证加速度连续   |
| C2 Cubic Spline | 连续腾空轨迹        | 可能产生不希望的过冲 |
| Constrained Fit | 有严格位置与极值要求的运动 | 实现成本较高     |

例如：

* 向前突进不能因为平滑算法而突然出现向后移动。

* 跳跃曲线不能因为拟合过冲而穿入地面。

* 落地动作不应被平滑成缓慢降落，丢失原本的冲击感。

* Pivot 过程中真实存在的停顿不应被强行消除。

平滑是工具，而不是最终设计目标。

### 十、建议建立四级拟合策略

继承原研究中的 Raw、Smooth、AggressiveSmooth 思路，但增加保形与关键动作约束。

| 模式              | 策划用途          |
| --------------- | ------------- |
| Raw             | 最大限度复现原始动画运动  |
| ShapePreserving | 保持原始运动方向和峰值   |
| Smooth          | 消除不必要的微小速度波动  |
| Custom          | 人工指定关键点、切线及约束 |

### 曲线精简实验

### Key Reduction · 关键点精简

5 Keys7 Keys11 Keys

原始采样

### 31

控制点

### 7

点数减少

### 77%

示意使用已知平滑抛物线比较密集采样和稀疏控制点。不是实际运行的自适应拟合算法，也不代表真实动画必然能达到该压缩率。

实际工具应该允许策划设定误差容限，而不是仅仅设定最终 Key 数量。

### 十一、如何判断拟合后的曲线合格？

以下是建议的初始质量指标，并非行业统一标准。

| 指标         | 初始候选标准      |
| ---------- | ----------- |
| 起止位置误差     | 小于或等于1mm    |
| 普通动作最大轨迹误差 | 1—2cm以内     |
| 重要脚步接触区间误差 | 根据脚滑验收进一步收紧 |
| 跳跃最高点      | 保留原始或人工指定高度 |
| 最高点时间误差    | 不超过一个约定采样间隔 |
| 单向位移       | 不产生额外反向运动   |
| 旋转终点误差     | 小于或等于0.5°   |
| 关键 Marker  | 不因拟合而被随意删除  |

轨迹最大误差可以表示为：

E_{max}=\\max_t\\|P_{raw}(t)-P_{fit}(t)\\|

还应检测速度误差，以及采样点之间是否出现过冲。

最终的生产工具应输出一份拟合报告，让策划能够知道为了减少关键点，系统究竟改变了多少原始运动。

### 第七部分：Root Rotation 与空间坐标

### 十二、问题七：旋转运动应该如何提取？

之前我们讨论的 XYZ 三轴主要针对位移。

但真正的动作游戏还需要处理大量旋转运动。

例如：

| 动作         | 旋转需求       |
| ---------- | ---------- |
| 90°侧向转身    | 改变角色朝向90°  |
| 180° Pivot | 原地或小范围转身   |
| 回旋斩        | 连续旋转360°   |
| 转身反击       | 一边移动一边改变朝向 |
| 空中翻滚       | 多轴姿态旋转     |

这里需要区分：

角色实体朝向的旋转，与动画骨骼姿态自身的旋转。

角色在执行翻滚动画时，不一定需要让 KCC 胶囊体绕横轴翻转。

普通 ARPG 角色通常主要控制实体 Yaw，而 Pitch、Roll 交给骨骼姿态表现，除非有专门的运动需求。

### 旋转数据建议

ACD Analysis 保存原始根旋转采样。

MotionProfile 可以保存策划计划使用的连续 Yaw 旋转曲线。

这里不能简单使用最终 Quaternion 表示整个过程。

因为0°与360°可以对应相同的最终朝向，却表示完全不同的运动过程。

因此完整回旋攻击需要能够保留连续展开角度。

### 十三、问题八：位移曲线应该采用哪个坐标系？

假设角色正在执行一个向前突进的动作，但动作过程中旋转了90°。

那么原本的 Z 轴位移应该跟随角色旋转吗？

这取决于运动空间策略。

初始朝向锁定

转身不改变原本的运动路线。

动态朝向跟随

运动方向随角色转向改变。

建议 MotionBinding 可以逐步研究以下运动空间策略。

| MotionSpace        | 用途            |
| ------------------ | ------------- |
| ActionStartLocal   | 普通突进攻击、固定方向闪避 |
| CurrentFacingLocal | 可控方向的移动攻击     |
| WorldSpace         | 固定世界方向的外部运动   |
| TargetRelative     | 朝目标突进或绕目标运动   |

其中，原始动画提取的轨迹如果已经在初始参考系中包含了转弯，就不能再将它逐帧按照当前朝向旋转一次。

否则会产生重复转向，改变原始运动轨迹。

目标相对运动也只是为未来 Motion Warping 预留的方向，不代表本章实现后就拥有自动追踪与目标匹配能力。

### 第八部分：In-place 动画与运动分离

### 十四、问题九：如何避免角色实体移动一次，模型又移动一次？

假设原始动画带有2米前进位移，而 MotionProfile 同样驱动角色前进2米。

如果骨骼动画中仍然保留导致模型整体偏移的运动，就可能出现视觉模型与 KCC 胶囊体分离的问题。

### 解决思路

建立原始运动与原地姿态的对应关系。

原始运动动画

骨骼姿态 + 整体运动

In-place Pose

保留身体动作，移除指定整体运动分量

KV

Motion Analysis

保存原始位移和旋转信息

Motion / KCC

不能简单地认为 Unity 中将所有 Root Transform 设置为 Bake Into Pose，就能够自动得到适合我们系统的 In-place 动画。

Bake Into Pose 会改变运动与姿态之间的归属，需要针对具体骨架和导入设置验证。Unity Manual +1

特别是跳跃动画，必须保留角色真实的屈膝、伸展和骨盆运动，同时将应该由实体承担的腾空高度正确分离出来。

对于 GASP 动画资源，建议保留原始素材，并根据需要生成或配置对应的运行时姿态资源，而不是破坏性地修改唯一源文件。

### 第九部分：MotionProfile 与 AD 的正式协作

### 十五、MotionProfile 是否只能手工制作？

不应该。

本轮建议 ACD Editor 最终具备一键生成 MotionProfile 的能力。

ACD_HeavySlash

假设已完成 Root Motion 分析

提取运动分量

X · 侧向位移

Y · 垂直位移

Z · 前后位移

Yaw · 朝向旋转

拟合模式

Raw · 原始数据

ShapePreserving · 保形拟合

Smooth · 平滑拟合

生成资产名称

配置结果预览

MP_HeavySlash.asset

Source: ACD_HeavySlashChannels: X, Y, ZFit Mode: shapeTime Domain: SegmentNormalized

这是生成器交互设计原型，仅展示配置结果，不会实际创建 Unity 资产。

生成后的 MotionProfile 应当是独立资产。

策划修改它时，不会反过来修改 ACD 的原始运动分析结果。

当源动画重新导入时，也不能直接覆盖已经人工调整过的 MotionProfile。

建议保存生成来源、原始数据版本、拟合模式、人工修改状态，并提供显式重新生成或差异对比能力。

### 十六、策划如何选择不同运动方式？

AD 的 MotionBinding 可以考虑以下候选策略。

| 策略              | 含义                    | 适用动作     |
| --------------- | --------------------- | -------- |
| None            | 不提供主动动作位移             | 原地攻击     |
| Profile         | 使用策划编辑的 MotionProfile | 闪避、突进、跳劈 |
| ExtractedMotion | 使用 ACD 已烘焙的运动数据       | 高保真动作复现  |
| Procedural      | 根据参数动态计算运动            | 冲刺、程序化跳跃 |
| TargetWarp      | 根据目标匹配调整运动            | 后续追击、处决  |

注意这里的 `None` 仅表示不产生该动作自身的主动位移，不代表角色免受重力、外部击退、平台运动等影响。

对于跳跃、空中攻击和下砸，还需要显式选择垂直运动权威。

| 垂直策略                | 策划用途              |
| ------------------- | ----------------- |
| GravityDriven       | 自然重力跳跃            |
| CurveDriven         | 严格按照动作高度曲线腾空      |
| GravityPlusAuthored | 允许经过明确组合规则的附加升降运动 |
| Suspended           | 特殊空中攻击或短暂滞空       |

不能既完整应用 Y 轴累计位移曲线，又无条件叠加原本的重力积分。

否则原本设计为最高2米的跳劈，实际可能远远达不到目标高度。

所有运动策略都必须经过 KCC 和相应运动仲裁规则。

### 第十部分：ACD V5 静态结构迭代

### 十七、ACD Motion Analysis 候选数据结构

经过本轮研究，不需要改变此前 AD、ACD 的基础职责，而是增强 ACD 的运动分析模块。

```csharp
public sealed class ActionClipDefinition
    : ScriptableObject
{
    public int SchemaVersion;

    public AnimationClip Clip;

    public AnimationSegment SourceRange;

    public AnimationSemanticData Semantics;

    public AnimationMarkerTrack[] MarkerTracks;

    public RigCompatibilityData RigCompatibility;

    public AnimationAnalysisData Analysis;
}
```

运动分析数据可以进一步拆分。

```csharp
[Serializable]
public sealed class RootMotionAnalysis
{
    public MotionSourceDescriptor Source;

    public MotionSamplingInfo Sampling;

    public RootMotionSample[] RawSamples;

    public MotionStatistics Statistics;

    public FittedMotionCurves FittedCurves;

    public MotionQualityReport Quality;
}
```

原始采样点：

```csharp
[Serializable]
public struct RootMotionSample
{
    public float SourceSeconds;

    public Vector3 Position;

    public Quaternion Rotation;
}
```

拟合曲线：

```csharp
[Serializable]
public sealed class FittedMotionCurves
{
    public AnimationCurve X;

    public AnimationCurve Y;

    public AnimationCurve Z;

    public AnimationCurve UnwrappedYaw;
}
```

以上是概念性数据结构，不是冻结后的工程代码。

需要特别注意，大规模原始采样数据未必适合全部内嵌到 SO 中。未来需要结合实际数据规模决定采用独立资产、压缩数组还是专用二进制数据。

ACD 的职责仍然是描述素材。

AD 的 Duration、RateCurve、MotionBinding 不会因此重新迁回 ACD。

### 第十一部分：策划向能力总结

这是本轮新增的正式研究板块。后续 ACD、ADS、KV、KCC 等技术文档也建议统一采用这种方式说明系统的最终产出。

### DCS-ACD05 · 战斗动作运动设计能力

Design Capability Summary

### 动作运动提取、编辑与复用

目标使用者：战斗策划、技能策划、技术策划、动画设计师

目标能力项

### 12

建议施工阶段

### 3

以下均为待施工、待验收的目标能力，不是当前功能交付清单。

### DC-01 · 从动画自动提取运动

解决的问题： 获得一个攻击或闪避动画之后，策划不知道角色应该移动多少距离，只能反复手调速度。

系统能力： 自动分析原始动画的位移、旋转、速度、峰值、运动方向及时间分布。

策划收益： 使用动画原始运动作为设计起点，减少盲目调整。

### DC-02 · 自动生成 MotionProfile

解决的问题： 每一个技能都需要手工绘制复杂的运动曲线。

系统能力： 从 ACD 一键生成包含 XYZ 与 Yaw 的独立 MotionProfile。

策划收益： 将运动制作流程从完全手工创作变为自动生成后局部调整。

### DC-03 · 独立调整攻击突进距离

解决的问题： 同一攻击动画无法方便地制作普通版、强化版和追击版。

系统能力： 保留动画姿态和运动节奏，独立调整计划突进距离。

策划收益： 同一套美术资源可以制作多个技能变体。

### DC-04 · 制作复杂三轴空中动作

解决的问题： 传统单轴位移无法表达侧向腾空、跳劈、升龙斩和空中后撤。

系统能力： 分别编辑 XYZ 累计位移、最高点、滞空时机与下降节奏。

策划收益： 可以在统一运动编辑器中制作复杂空间动作。

### DC-05 · 精细控制起步、加速、制动

解决的问题： 角色总是匀速滑向目标，缺少发力感、重量感和制动感。

系统能力： 编辑运动关键点、速度趋势和加减速曲线，并进行自动保形拟合。

策划收益： 轻攻击可以更加干脆，重攻击可以拥有明显的发力和收势。

### DC-06 · 支持快慢刀与运动同步

解决的问题： 修改攻击前摇之后，角色已经提前滑到了敌人面前。

系统能力： MotionProfile 可选择跟随 TimeWarp 后的动画进度。

策划收益： 前摇、挥刀、突进和恢复可以维持预期的同步关系。

### DC-07 · 制作转身与旋转型攻击

解决的问题： 动画身体已经转身，但实体朝向仍然停留在原方向。

系统能力： 提取并编辑连续旋转轨迹，支持朝向变化与位移组合。

策划收益： 可以制作转身反击、回旋斩和带有旋转运动的攻击。

完整 Locomotion Pivot 选择与输入响应仍需 ACD-07 及 Locomotion 系统配合。

### DC-08 · 制作不同方向的位移型闪避

解决的问题： 闪避系统只有固定的向前翻滚，其他方向需要独立代码。

系统能力： 将位移曲线、方向策略与动画绑定分离。

策划收益： 通过选择方向与合适的动画素材，制作前闪、后撤、侧闪和斜向闪避。

### DC-09 · 自定义空中动作的重力行为

解决的问题： 跳劈和空中连击总是受普通跳跃重力约束，无法准确表现设计意图。

系统能力： 选择重力驱动、曲线驱动或经过明确规则组合的垂直运动。

策划收益： 可以配置自然跳跃、特殊腾空、短暂滞空和快速下砸。

### DC-10 · 动画运动受环境约束

解决的问题： 角色攻击时穿墙、进入障碍物或模型与碰撞体分离。

系统能力： 动画生成的计划运动经过 KCC 裁决，而不是直接修改实体 Transform。

策划收益： 不必为每一个攻击单独编写基础碰撞移动逻辑。

至于撞墙后是否终止技能、进入撞墙硬直或继续原地挥刀，仍需由 AD 和战斗规则配置。

### DC-11 · 可视化预览运动轨迹

解决的问题： 策划只能通过反复进入 PlayMode 判断位移效果。

系统能力： 在编辑器内预览角色姿态、计划轨迹、XYZ 曲线、运动方向、最高点和速度。

策划收益： 在制作阶段就能发现过冲、异常移动、运动时机错位等问题。

### DC-12 · 大规模动画运动资源复用

解决的问题： 大量外部动画资源难以批量整理，每增加一个动作都需要重新分析。

系统能力： 批量提取、自动分类、缓存分析结果，保留人工修正并生成可复用的运动资产。

策划收益： 从单个动作制作逐渐转向规模化动作资产生产。

### 第十二部分：策划制作案例

### 十八、使用同一 ACD 制作四种战斗技能

假设策划拥有一段向前挥刀动画。

不需要修改原始 Clip，也不需要为每个变体复制 ACD。

ACD_ForwardSlash

共享动画素材

轻攻击

0.65s · 0.6m

短前摇、快速收刀

重攻击

1.40s · 1.5m

长蓄势、集中发力

追击斩

0.85s · 3.5m

快速接近目标

原地反击

0.45s · 0.0m

快速反应、不主动前进

| 配置项    | 策划编辑位置              |
| ------ | ------------------- |
| 原始动画素材 | ACD                 |
| 动作总时长  | AD                  |
| 动画播放节奏 | AD.AnimationBinding |
| 攻击突进距离 | MotionProfile       |
| 攻击激活窗口 | ADTL                |
| 攻击伤害   | Gameplay 攻击配置       |
| 环境碰撞限制 | KCC / Motion 策略     |

这就是 AD、ACD、MotionProfile 解耦后真正带来的生产价值。

一份动画素材不再等于一个固定动作，而是可以成为多个战斗动作的共同表现基础。

不过位移放大过多可能产生脚滑，攻击距离扩大也不意味着攻击判定自动扩大，这些仍需专门检查。

### 第十三部分：策划向验收标准

### 十九、不是程序说功能完成，而是策划能够完成指定任务

建议未来每项技术能力都配套一份策划验收用例。

ACD-05 · 策划验收清单

可用于未来实际施工验收

### 0/12

AT-01 · 自动提取

导入带根运动的攻击动画，获得可核对的位移、速度与旋转曲线。

AT-02 · 技能变体

使用同一 ACD 创建三个不同突进距离的 AD，不复制动画素材。

AT-03 · 三轴动作

制作侧向跳劈，能够分别调整横移、前进距离和最大高度。

AT-04 · 快慢刀

修改动画速率曲线后，突进发生时机仍与挥刀姿态协调。

AT-05 · 曲线质量

精简运动关键点后，位置误差满足配置的容差且不产生额外过冲。

AT-06 · 旋转攻击

制作180°转身攻击和360°回旋攻击，连续旋转方向正确。

AT-07 · 环境碰撞

分别在空地、墙边及斜坡执行突进，不发生不可接受的穿透或重复位移。

AT-08 · 动作中断

在突进或腾空过程中取消动作，旧运动源按终止规则释放。

AT-09 · 帧率一致性

在无碰撞条件下对比30/60/120Hz，计划累计位移满足误差标准。

AT-10 · 资产更新

重新分析源动画后，人工调整过的 MotionProfile 不被静默覆盖。

AT-11 · 重力策略

同一空中动画分别配置自然重力和指定腾空曲线，行为符合预期。

AT-12 · 策划独立操作

从素材导入到创建动作变体的完整流程，无须修改 C#。

复制验收清单

这种验收方式未来也可以作为 Codex 的施工任务最终交付标准。

不能只检查类是否创建、代码是否编译成功、测试数量是否增加。

还要检查策划是否能够使用系统完成实际的动作制作任务。

### 第十四部分：施工优先级

### 二十、哪些功能应该先做？

没有必要第一阶段就实现所有高级运动功能。

| 阶段        | 建设内容                               | 可交付的策划能力         |
| --------- | ---------------------------------- | ---------------- |
| P0 · 基础闭环 | 根运动提取、XYZ 曲线、MotionProfile 生成、时间同步 | 基础突进、闪避、跳劈       |
| P1 · 品质增强 | 保形拟合、关键点精简、Yaw、轨迹预览、质量报告           | 精细动作节奏、转身攻击、自然运动 |
| P2 · 高级扩展 | 批量分析、重定向适配、高级垂直策略、目标运动匹配           | 大规模动作制作与高级战斗运动   |

建议优先完成的最小生产闭环

1

导入一段真实攻击动画

2

生成 ACD 并提取原始 Root Motion

3

生成可编辑的 XYZ MotionProfile

4

在 AD 中引用 ACD 和 MotionProfile

5

修改 Duration、RateCurve 和突进距离

6

通过 KV 与 KCC 实际运行

7

完成碰撞、同步及动作取消验收

这一闭环比一次性编写几十个分析模块更重要。

### 第十五部分：本轮候选研究决议

### ACD-R133—R142 · 运动数据与职责

| 编号   | 决议                                    |
| ---- | ------------------------------------- |
| R133 | 区分原始运动、策划计划运动与实际裁决运动                  |
| R134 | ACD 保存原始动画运动分析                        |
| R135 | MotionProfile 保存可独立编辑的计划运动            |
| R136 | AD 决定具体动作采用的运动策略                      |
| R137 | KCC 保留实际位移裁决权                         |
| R138 | 不以 Animator 自动位移作为唯一运动入口              |
| R139 | 运动分析区分 Motion Root、Hips 与 Entity Root |
| R140 | 离线运动提取环境与运行时 KV Player 分离             |
| R141 | 保存运动分析来源、骨架及导入配置                      |
| R142 | 原始运动采样与拟合数据分离                         |

### ACD-R143—R152 · 三轴曲线与运动质量

| 编号   | 决议                            |
| ---- | ----------------------------- |
| R143 | MotionProfile 支持 XYZ 独立累计位移曲线 |
| R144 | 按前后累计采样值差计算运动增量               |
| R145 | 裁剪后的运动片段重新建立运动参考零点            |
| R146 | 区分最终净位移、轨迹长度和峰值               |
| R147 | 曲线拟合必须具有明确误差容限                |
| R148 | 不将 Key 数量作为唯一曲线质量指标           |
| R149 | 区分保形拟合与高阶连续平滑拟合               |
| R150 | 关键姿态、峰值和真实停顿需要保留              |
| R151 | 支持连续展开的 Yaw 旋转数据              |
| R152 | MotionBinding 明确运动坐标空间        |

### ACD-R153—R162 · 资产工具与策划生产

| 编号   | 决议                                 |
| ---- | ---------------------------------- |
| R153 | 建立原始运动与运行时姿态的对应关系                  |
| R154 | 防止根骨骼运动与实体位移重复应用                   |
| R155 | 支持从 ACD 生成独立 MotionProfile         |
| R156 | 已人工编辑的运动资产不被自动分析覆盖                 |
| R157 | MotionBinding 支持明确的垂直运动策略          |
| R158 | 运动曲线可选择跟随动画映射时间                    |
| R159 | 运动预览同时提供姿态、轨迹与速度信息                 |
| R160 | 批量运动分析支持增量更新与质量报告                  |
| R161 | 技术研究章节新增 Design Capability Summary |
| R162 | 施工验收必须包含策划实际制作能力验证                 |

此前累计

### 132

本轮新增

### 30

累计编号

### 162

### 第十六部分：ACD 总体研究进度

研究章节

### 6 / 12

### 50%

ACD-00 · 系统导论与源码审查

ACD-01 · 动画资产与静态数据结构

ACD-02 · AD 与 ACD 解耦

ACD-03 · 时间域、裁剪、变速与 TimeWarp

ACD-04 · AnimationMarker 与 ADTL

ACD-05 · Root Motion 与三轴运动分析

ACD-06 · 步态、支撑脚与足部接触

ACD-07 · Start、Stop、Pivot

ACD-08 · 骨骼重定向与 GASP 工具链

ACD-09 · ACD 可视化编辑器

ACD-10 · Motion Matching

ACD-11 · 编译、缓存、迁移与验收

### 下一轮 · ACD-06：步态、支撑脚与足部接触

这一轮将直接针对你之前对 Locomotion 表现不满意的问题展开研究。

| 策划遇到的问题           | 下一轮目标能力          |
| ----------------- | ---------------- |
| 角色移动时脚底滑动         | 步幅与实际移速匹配        |
| Walk 切换 Run 时腿部跳变 | 步态相位同步           |
| 不同角色体型导致步伐不协调     | 骨架与步幅适配          |
| 攻击突进时支撑脚滑动        | 接触区间约束           |
| 动画脚步声重复播放         | 左右脚接触信号仲裁        |
| 停步时脚的位置不正确        | 支撑脚识别与停步衔接       |
| 上下坡和楼梯悬脚          | 为 Foot IK 提供接触数据 |
| 大量动画难以人工标定        | 自动步态分析工具         |

本轮研究限制： 已重新读取上传的三轴曲线研究文件、GitHub 的 ClipPlayback 源码和 MotionIntegration 实验记录，并核查 Unity Root Motion 与曲线插值技术资料。未修改工程，未实际提取动画或运行 Unity 测试。拟合误差阈值、数据结构、运动策略和策划验收标准均是本轮提出的候选方案，后续应通过真实素材校准。

从本轮开始，我们的技术研究将同时维护两类成果：

Technical Decision Ledger（技术决议表），指导程序员和 Codex 如何建设系统。

Design Capability Catalog（策划能力目录），说明系统建设完成后，战斗策划能够解决哪些实际制作问题。

最终不仅要拥有一套高级动画系统，还要拥有一套能够让策划独立制作、调整、测试和迭代战斗动作的生产工具体系。

建议现在就让 KV 系统开始开发一部分，但不建议将 ACD-00—ACD-06 的全部研究决议一次性交给 Codex 施工。

目前累计的192项候选决议，实际上已经涉及动画资产、动作系统、运动系统、Locomotion、IK、编辑器及未来 Motion Matching 等多个领域。

如果全部交给 KV 开发，很容易让 KV 再次演变成一个职责过重的巨型系统，这与我们之前研究解耦的初衷相违背。

我建议采用研究与施工双轨推进的方式。

### 一、目前哪些内容可以直接开发？

P0 · 立即开发

基础数据契约已经相对明确

ACD 核心资产结构迭代

AnimationClip 引用与素材有效区间

MarkerPoint 与 MarkerWindow

稳定 Marker ID 与语义标签

AnimationBinding 数据契约

现有 TimeMap 的继承与扩展

时间正向及反向映射

步态分析数据从角色配置迁入 ACD

原始资产兼容与迁移工具

P1 · 完成基础闭环后开发

具有实际需求，但仍需素材验证

Root Motion 离线提取

XYZ 与 Yaw 运动曲线分析

曲线拟合及 Key Reduction

MotionProfile 生成器

自动足部接触分析

步态原生速度分析

步频与步幅匹配

ACD 可视化分析编辑器

P2 · 暂缓正式开发

需要后续研究或其他系统协作

完整 ADS 与 KV 联动

Phase TimeWarp 高级阶段映射

ADTL Marker 自动适配

Stride Warping

Foot Lock 与完整 Foot IK

Start / Stop / Pivot 决策系统

Motion Warping

Motion Matching

双人同步演出

### 二、不能将所有研究成果都归入 KV

这是目前最需要注意的架构问题。

| 研究能力                  | 推荐建设归属             |
| --------------------- | ------------------ |
| ACD 静态资产              | KV                 |
| 动画 Marker 数据          | KV                 |
| 动画时间映射                | KV                 |
| 动画采样与混合               | KV                 |
| Root Motion 提取        | KV 工具链             |
| 步态与姿态分析               | KV 工具链             |
| Stride Warping        | KV 姿态扩展            |
| Foot IK               | KV 姿态扩展            |
| MotionProfile 生成      | KV 与 Motion 的编辑器集成 |
| MotionProfile 运行时求值   | Motion System      |
| Start、Stop、Pivot 动画选择 | Locomotion         |
| 角色移动能力配置              | Locomotion         |
| 输入防抖与方向决策             | Locomotion         |
| 实际位移和碰撞               | KCC                |
| ActionClock           | ADS                |
| 攻击判定与取消窗口             | ADS / ADTL         |
| 双人演出的姿态播放             | KV                 |
| 双人演出的空间对齐与事务管理        | 独立协作层              |

尤其是 ACD-06 研究中提到的很多功能，并不是 KV 单独负责的。

KV 提供步态分析和姿态处理能力，Locomotion 决定如何使用这些能力。

例如轻甲角色拥有180° Pivot，而重甲角色不拥有 Pivot，这是角色移动能力的差异，不应该写死在 KV Runtime 中。

### 三、建议立即建立 ACD 正式迭代专项

我建议将本次开发任务命名为：

KV-ACD-V2 · Animation Asset Foundation

它不是完整高级动画系统的开发任务，而是一次动画资产基础设施升级。

建议建设范围

这次施工最重要的不是增加多少功能，而是确保未来所有动画消费者都能够建立在统一的 ACD 数据契约上。

### 四、具体开发批次

建议不要一次性给 Codex 一个过大的任务，而是拆成六个可以独立验收的开发批次。

| 批次        | 开发内容        | 交付目标              |
| --------- | ----------- | ----------------- |
| KV-ACD-01 | 现有源码与资产审计   | 确定所有 ACD 消费者及迁移影响 |
| KV-ACD-02 | ACD V2 数据结构 | 建立统一动画定义资产        |
| KV-ACD-03 | Marker 数据结构 | 支持稳定身份、时间点和区间     |
| KV-ACD-04 | TimeMap 扩展  | 正反向查询、裁剪及边界验证     |
| KV-ACD-05 | GaitData 迁移 | 让现有步态系统消费 ACD     |
| KV-ACD-06 | 基础编辑器与验收    | 完成资产创建、预览、迁移和回归   |

### 特别注意：不要等待 ADS 全部开发完成

当前 KV 可以通过独立的 PlaybackRequest 测试动画播放。

```text
ACD
  +
PlaybackRequest
  ↓
AnimationPlan
  ↓
KV Runtime
```

未来 ADS 开发完成后：

```text
AD
├── Duration
├── RateCurve
└── AnimationBinding
    └── ACD
        ↓
AD-KV Integration
        ↓
AnimationPlan
        ↓
KV Runtime
```

两个入口最终使用同一套解析与播放机制。

这样，当前 KV 不需要等待 ADS，未来 ADS 也不需要为了接入 KV 而重新开发动画播放系统。

但是旧 ACD 中的 Duration 和 RateCurve 暂时需要通过兼容适配器保存原有语义，不能直接删除字段，导致已经制作好的资产和测试失效。

### 五、研究主线是否需要暂停？

不需要。我反而建议两条路线同时推进。

研究主线 · ChatGPT

ACD-07 起停与 Pivot

ACD-08 GASP 与重定向

ACD-09 可视化编辑器

ACD-10 Motion Matching

ACD-11 编译与验收

AD-02 专项修订

施工主线 · Codex

现有资产与源码审计

ACD V2 核心结构

Marker 能力升级

TimeMap 能力扩展

GaitData 迁移

基础工具及回归

研究决议与实际施工结果交叉复审

根据实际实现成本和素材表现修订设计

此前 KV 的开发已经为我们提供了很多真实反馈，例如现有 GaitCycle、ActionClipTimeMap，以及移动停止后 Idle 呼吸也停止的问题。

这些问题仅靠理论研究很难全部提前发现。

因此施工本身也应该成为研究的一部分。

### 六、第一阶段的策划交付目标

完成 KV-ACD-V2 基础专项后，策划应该至少能够完成以下操作。

KV-ACD-V2 策划验收清单

建议施工目标，尚未交付

### 0/10

导入 AnimationClip 并创建 ACD

配置动画有效裁剪范围

在时间轴中添加动画语义 Marker

标定左右脚支撑与接触区间

独立配置播放时长与变速曲线

使用同一 ACD 制作不同播放变体

使用 ACD 配置基础走跑混合

替换动画素材并获得兼容性诊断

预览动画与逻辑时间的映射关系

无需修改 C# 完成上述操作

复制策划验收标准

### 七、哪些研究决议现在应该冻结？

我建议今后为技术决议增加状态管理，不再将所有候选决议直接视为施工要求。

| 决议状态        | 含义          |
| ----------- | ----------- |
| Proposed    | 候选研究方案      |
| Accepted    | 已批准的设计      |
| Frozen      | 当前施工必须遵循的契约 |
| Implemented | 已经完成代码实现    |
| Verified    | 已通过技术与策划验收  |
| Deferred    | 暂缓开发        |
| Superseded  | 被后续决议替代     |

目前的 ACD-R001—R192 需要进行一次决议筛选，特别是前几轮已经被后续研究修正的内容。

不能直接要求 Codex 执行全部192项，否则容易将相互冲突的历史方案同时实现。

### 八、总体建议

ACD 基础设施

立即启动

KV 动画基础能力

继续迭代

运动与步态分析

分批开发

高级 Locomotion

继续研究

ADS 正式集成

预留接口

Motion Matching

暂缓正式施工

条形长度表示建议启动优先程度，不代表实际开发进度。

我尤其建议暂时克制对 Motion Matching、Foot IK、Motion Warping 等高级功能的开发冲动。

目前最有价值的事情，是让 ACD 成为一个真正可靠、可编辑、可分析、可复用的动画资产基础设施。

这样后续高级动画功能就有了统一的数据入口，而不需要每开发一项功能就重新改造资产体系。

以上施工建议基于此前已审查的 KV 源码快照和实验记录，尚未核查最新云端工作区。因此正式施工前仍需让 Codex 做一次实际源码审计。

下一步我建议先进行 ACD-DEV-00 · 192项研究决议筛选与第一阶段施工规划。

将已经明确的设计转换为可执行的 Codex 开发规范，明确允许修改的范围、禁止提前实现的功能、资产迁移方案、测试要求及策划验收标准。与此同时，ACD-07 研究主线可以继续推进。

思考了 2m 14s

### ACD-DEV-00 · 第一轮技术决议确定与施工范围冻结

审查范围：ACD-00 — ACD-06，累计 ACD-R001 — R192。

本轮暂时不继续增加新的研究功能，而是对已经积累的设计进行一次收敛，确定哪些内容应当成为正式架构规范，哪些允许 KV 立即开发，哪些只保留设计方向，哪些旧决议已经失效。

我认为这次决议确定非常必要。因为前六轮研究中，我们实际上经历了三次重要的架构认知变化：

* 从新建 AnimationProfile，转变为沿用现有 ACD。

* 从 ACD 持有部分动作播放配置，转变为 AD 持有动作时长及速率曲线。

* 从单纯的动画播放资产，转变为能够提供语义、运动、步态和姿态分析的统一动画资产基础设施。

如果不进行一次正式的决议收敛，Codex 很可能同时实现几个不同历史阶段的方案。

### 一、决议状态管理

本轮采用四种设计状态。

| 状态             | 含义                |
| -------------- | ----------------- |
| F · Frozen     | 确定为架构契约，相关施工必须遵守  |
| A · Accepted   | 确定技术方向，后续分批开发     |
| D · Deferred   | 暂不冻结具体方案，需要进一步研究  |
| S · Superseded | 旧决议被替代，不得按原方案继续施工 |

需要特别强调：Frozen 不等于立即实现，Accepted 也不等于已完成。

例如，确定 KCC 拥有实际运动裁决权，是当前就应该冻结的架构规则，但并不意味着本期 KV 开发要把完整 KCC 一起实现。

工程实现状态仍然需要另外记录为 NotStarted、InProgress、Implemented、Verified，不能和设计决议状态混用。

本轮将形成第一版架构基线 ACD Architecture Baseline V1.0。

### 二、首先确定十项最高级架构决议

这些规则优先于此前研究中与其冲突的具体方案。

| 编号      | 正式架构基线                                                          |
| ------- | --------------------------------------------------------------- |
| BASE-01 | 沿用 ActionClipDefinition（ACD）作为正式类型名称，不再新建职责重叠的 AnimationProfile |
| BASE-02 | 正式 AD 不直接引用 AnimationClip，而是通过 AnimationBinding 引用 ACD          |
| BASE-03 | ACD 负责动画素材定义、语义及分析，不持有具体动作的逻辑 Duration 和专属 RateCurve            |
| BASE-04 | AD 负责动作逻辑、时间规则、动画使用需求和战斗行为                                      |
| BASE-05 | KV 负责动画解析、时间映射、采样、混合及姿态处理，不拥有 Gameplay 决策权                      |
| BASE-06 | 同一次 ADS 动作执行只有一个逻辑 ActionClock                                  |
| BASE-07 | 原始动画运动、计划运动和 KCC 实际运动必须分离                                       |
| BASE-08 | Locomotion 独立负责移动动画选择、输入响应和角色移动能力配置                             |
| BASE-09 | 静态资产与运行时实例分离，禁止将角色运行状态写入共享 ACD                                  |
| BASE-10 | 兼容迁移、真实素材验证和策划制作能力，是正式施工的必要验收条件                                 |

这十项是本轮建议确定的最高级设计约束。其中 ACD 命名、AD 不直接持有 Clip、Duration 和 RateCurve 归属 AD，是你此前已经明确提出的要求。

其他规则属于本轮综合研究后作出的架构确定。

### 三、192 项决议筛选总览

Frozen · 冻结架构契约

### 136 项

70.8%

Accepted · 确定后续方向

### 45 项

23.4%

Deferred · 暂缓确定

### 6 项

3.1%

Superseded · 已被替代

### 5 项

2.6%

已核对编号覆盖范围，共192项，无遗漏或重复归类。比例代表设计决议状态，不代表工程进度。

以下是本轮完整的决议状态索引，保留原始编号，不因为决议失效而删除历史记录。

### ACD Decision Ledger V1.0

全部研究章节

全部状态

Frozen · 架构冻结

Accepted · 后续开发

Deferred · 暂缓确定

Superseded · 已被替代

ACD-00 / 01

R001—R042

Frozen

33项

R001、R002、R004、R005、R006、R007、R008、R010、R012、R013、R014、R015、R016、R019、R020、R021、R022、R023、R025、R027、R028、R029、R030、R031、R032、R033、R035、R036、R037、R038、R039、R041、R042

Accepted

4项

R009、R011、R026、R040

Deferred

0项

无

Superseded

5项

R003、R017、R018、R024、R034

ACD-02

R043—R072

Frozen

27项

R043、R044、R045、R046、R047、R048、R049、R050、R051、R052、R053、R054、R055、R056、R057、R058、R059、R061、R063、R064、R065、R066、R067、R068、R069、R070、R071

Accepted

3项

R060、R062、R072

Deferred

0项

无

Superseded

0项

无

ACD-03

R073—R102

Frozen

24项

R073、R074、R075、R076、R077、R078、R079、R080、R081、R082、R083、R084、R085、R086、R087、R088、R091、R092、R093、R094、R098、R099、R101、R102

Accepted

4项

R095、R096、R097、R100

Deferred

2项

R089、R090

Superseded

0项

无

ACD-04

R103—R132

Frozen

21项

R103、R104、R105、R106、R107、R108、R109、R110、R111、R112、R114、R115、R117、R119、R120、R122、R123、R124、R126、R127、R131

Accepted

9项

R113、R116、R118、R121、R125、R128、R129、R130、R132

Deferred

0项

无

Superseded

0项

无

ACD-05

R133—R162

Frozen

14项

R133、R134、R135、R136、R137、R138、R139、R140、R141、R142、R154、R156、R161、R162

Accepted

15项

R143、R144、R145、R146、R147、R148、R149、R150、R151、R152、R153、R155、R158、R159、R160

Deferred

1项

R157

Superseded

0项

无

ACD-06

R163—R192

Frozen

17项

R163、R164、R165、R166、R167、R168、R169、R170、R171、R173、R176、R178、R181、R182、R184、R189、R192

Accepted

10项

R172、R174、R177、R183、R185、R186、R187、R188、R190、R191

Deferred

3项

R175、R179、R180

Superseded

0项

无

复制完整192项决议状态索引

本轮没有为凑数量而增加新的 R 编号，而是对已有决议进行状态收敛和必要修订。

### 四、ACD-00 / ACD-01：资产基础决议确定

范围：R001—R042。

冻结 33

接受 4

替代 5

### 4.1 确定 ACD 的正式定位

ACD 是 KV 动画体系中的统一动画素材定义资产。

它可以同时服务于：

| 消费者             | ACD 的作用      |
| --------------- | ------------ |
| ADS / AD        | 战斗动作的动画素材    |
| Locomotion      | 移动、起停、转向动画素材 |
| KV 独立播放器        | 通用动画播放       |
| Motion 工具链      | 原始运动提取依据     |
| IK 与姿态处理        | 接触及姿态分析依据    |
| 双人演出            | 单个参与者的动画素材   |
| Motion Matching | 特征烘焙的数据来源    |
| ACD Editor      | 动画预览与素材标定    |

但 ACD 不负责这些系统的具体业务执行逻辑。

### 4.2 确定 ACD 的数据组织方式

ActionClipDefinition.asset

Core

Clip 引用、SchemaVersion、素材有效范围

核心

Semantics

动画用途及素材语义

核心

MarkerTracks

语义时间点与持续区间

可选

RigCompatibility

骨架与分析兼容性信息

基础

RootMotionAnalysis

原始位移与旋转分析

后续扩展

GaitAnalysis

步态、周期及足部接触

可选

TurnAnalysis

起停、转向与 Pivot 特征

后续扩展

PoseAnalysis

姿态及高级特征分析来源

后续扩展

确定采用核心数据与可选分析模块组合的方式。

不要求所有 ACD 具备完整分析数据。例如一个待机动画可以没有有效的步态周期；一个空中攻击动画可以没有任何循环标记。

第一阶段也不必提前创建大量尚未使用的模块类和空资产。

### 4.3 正式取消五项旧决议

这是本轮最重要的历史决议修订。

| 原编号  | 问题                                | 替代决议                             |
| ---- | --------------------------------- | -------------------------------- |
| R003 | Direct Clip 与定义资产作为通用平级入口的原始表述过宽  | R043、R051                        |
| R017 | AD 仍可能直接使用 Clip                   | R051：仅 KV 等非 AD 入口保留 Direct Clip |
| R018 | ACD 保存独立播放默认 Duration 和 RateCurve | R046、R047、R050                   |
| R024 | 将循环、保持、外部采样等行为混合建模                | R091：拆分时间源、映射与边界策略               |
| R034 | 播放时长和速率权威尚未充分区分 AD 与独立播放模式        | R074、R083—R085                   |

原编号永久保留，但施工时不得再按照已替代版本实现。

### 4.4 ACD 不强制一对一包装 AnimationClip

继续确定以下规则：

* 一个 Clip 可以对应多个具有不同素材语义或有效片段的 ACD。

* 多个 AD 可以引用同一个 ACD。

* 不因为动作 Duration、伤害、突进距离或速率曲线不同而创建新的 ACD。

* 不要求为所有导入的动画立即生成完整分析资产。

例如同一个挥刀动画制作轻攻击、重攻击和快速反击，应该由三个 AD 引用同一个 ACD，而不是复制三份 ACD。

只有素材自身的有效片段或语义发生实质差异时，才考虑创建新的 ACD。

### 五、ACD-02：AD 与 ACD 解耦决议确定

范围：R043—R072。

冻结 27

接受 3

这一章是当前最值得立即施工的架构基础。

### 5.1 正式冻结字段归属

| 字段或数据                   | 正式所有者               |
| ----------------------- | ------------------- |
| AnimationClip           | ACD                 |
| SourceRange             | ACD                 |
| 原始动画长度与采样帧率             | Clip，由 ACD 暴露查询     |
| 动画语义 Marker             | ACD                 |
| 原始运动分析                  | ACD Analysis        |
| 步态及足部接触分析               | ACD Analysis        |
| Duration                | AD                  |
| RelativeRateCurve       | AD.AnimationBinding |
| 本次使用裁剪区间                | AD.AnimationBinding |
| 本次播放策略                  | AD.AnimationBinding |
| Transition / Layer 使用需求 | AD.AnimationBinding |
| 攻击判定与取消窗口               | AD / ADTL           |
| MotionProfile 引用        | AD.MotionBinding    |
| 动态攻速倍率                  | Action Runtime      |
| 动画计划与采样时间               | KV Runtime          |
| 实际实体位移                  | KCC                 |

这里的所有权规定不仅涉及 Inspector 字段放置，也涉及资产引用方向、运行时依赖和修改影响范围。

### 5.2 确定 ACD 的长期结构

以下是冻结的数据职责示意，不要求 Codex 逐字采用字段名和类型名。

```csharp
public sealed class ActionClipDefinition : ScriptableObject
{
    public int SchemaVersion;

    public AnimationClip Clip;

    public AnimationSegment SourceRange;

    public AnimationSemanticData Semantics;

    public AnimationMarkerTrack[] MarkerTracks;

    public RigCompatibilityData RigCompatibility;

    // 按实际开发阶段扩展分析能力
}
```

明确禁止将以下字段作为新版 ACD 的正式动作配置：

```csharp
ActionDuration
ActionRateCurve
Damage
CancelWindows
HitboxWindows
ActionClock
CurrentPlaybackTime
```

但旧版 ACD 的 `_duration`、`_rates`、`_markers` 暂时不能直接删除。

这些历史数据必须经过兼容迁移。

### 5.3 确定双入口、单运行时架构

当前 KV 独立模式

ACD

+

PlaybackRequest

由独立调用者指定时长、节奏或自然播放方式。

未来 ADS 模式

AD.Duration AD.AnimationBinding

AnimationBinding 引用 ACD，并由 ADS 提供动作时间。

Animation Resolver / Compiler

统一数据解析与合法性检查

Immutable AnimationPlan

不可变的动画执行计划

PlaybackInstance → KV Runtime

每次播放拥有独立运行状态

这条架构确定之后，KV 就可以先独立开发。

无需等待 ADS 完成，也不需要现在创建一套临时 AD 系统。

但未来 ADS 模式不能继续由 KV 内部的 ActionClock 与 ADS 同时驱动。

独立播放可以拥有局部时钟；正式动作执行只允许一个逻辑动作时间权威。

### 六、ACD-03：时间映射决议确定

范围：R073—R102。

冻结 24

接受 4

暂缓 2

### 6.1 冻结现有积分归一化方案

不重写已有 `ActionClipTimeMap` 的核心数学模型。

正式保留：

F(u)=\\frac{\\int_0^u m(x)\\,dx}
{\\int_0^1m(x)\\,dx}

其中 AD 的 Duration 决定基础动作时长，相对速率曲线决定动画内部节奏。

以下语义正式确定。

| 参数                   | 确定含义          |
| -------------------- | ------------- |
| Duration             | 动作基础逻辑时长      |
| RelativeRateCurve    | 调整动作内部动画节奏    |
| ActionRateMultiplier | 动态调整动作逻辑推进速度  |
| AbsolutePlaybackRate | 独立播放模式的实际播放倍率 |
| ClipTime             | 最终动画采样位置      |

禁止在已经应用攻速的 ActionProgress 上重复乘一次攻速。

### 6.2 冻结正反向时间映射契约

当前 TimeMap 继续提供正向映射：

u\\longrightarrow t_{clip}

本期增加对于有限、单调时间映射的反向查询：

t_{clip}\\longrightarrow u

如果相对速率曲线存在零速率区间，则逆映射可能不唯一。

因此需要支持：

| 查询策略         | 返回内容             |
| ------------ | ---------------- |
| FirstArrival | 首次到达该素材位置的动作时间   |
| LastExit     | 最后处于该素材位置的动作时间   |
| Interval     | 对应该素材位置的完整动作时间区间 |

这是未来 ADTL Marker 锚定的必要数学基础，当前即可独立实现与测试。

### 6.3 暂缓 Phase TimeWarp

| 编号   | 状态       | 原因                     |
| ---- | -------- | ---------------------- |
| R089 | Deferred | 分阶段时间映射需要进一步确定 AD 阶段模型 |
| R090 | Deferred | 阶段间速度连续性涉及额外曲线约束       |

不建议 Codex 现在建设完整的 PhaseWarp 编辑器和多阶段曲线求解系统。

第一阶段继续采用可靠的整体积分映射，先确保正向采样、裁剪、速率曲线、端点与逆向查询正确。

时间源、映射方式和边界行为采用分离建模的原则已经冻结，但具体枚举集合以及每种组合的完整运行行为不在本期全部实现。

### 七、ACD-04：Marker 与 ADTL 决议确定

范围：R103—R132。

冻结 21

接受 9

### 7.1 正式确定 Marker 不是 Gameplay Event

ACD Marker

左脚触地

右脚离地

挥刀姿态

武器抓握姿态

描述素材事实

ADTL Event

开启攻击判定

消耗资源

开放取消窗口

提交装备状态

定义动作执行规则

TimeAnchor / 时间映射

可以建立时间联系，但不转移 Gameplay 权威。

ACD 不应该直接持有攻击伤害、无敌状态、装备事务、音效播放函数或其他业务执行对象。

### 7.2 正式确定 Marker 数据结构

第一阶段支持以下数据。

| 字段                 | 是否纳入本期       |
| ------------------ | ------------ |
| Stable MarkerId    | 是            |
| SemanticTag        | 是            |
| DisplayName        | 是            |
| SourceProgress     | 是            |
| MarkerPoint        | 是            |
| MarkerWindow       | 是            |
| 循环区间 Wrap          | 是，先完成静态表达与查询 |
| AnalysisProvenance | 最小版本         |
| 自动提取置信度            | 后续           |
| 跨资产语义自动替换          | 后续           |

稳定身份与语义标签分离。

例如两个挥刀 Marker 可以都属于 `Weapon.Swing`，但必须拥有不同的 MarkerId。

同一个 ACD 内的 Marker 重命名后，精确 ID 绑定不应该失效。

初版语义标签可以采用经过校验的字符串或轻量标识，不要求现在引入完整 GameplayTag 系统。

### 7.3 ADTL 锚定暂不进入本期施工

已经接受但暂不实现：

| 决议        | 后续方向                                 |
| --------- | ------------------------------------ |
| R113、R116 | Manual / SnapToMarker / FollowMarker |
| R118、R121 | ACD 替换校验与事件预解析                       |
| R125      | 持续效果生命周期执行                           |
| R128、R129 | 动画混合事件仲裁                             |
| R130      | 结构化循环发生实例                            |
| R132      | ACD Editor 与 AD Studio 协同编辑          |

第一阶段的 KV 只需要让 Marker 成为可供查询和映射的可靠动画语义数据。

未来 ADS 负责真正实现 TimeAnchor、攻击窗口、持续资源管理等动作规则。

### 八、ACD-05：Root Motion 与三轴运动决议确定

范围：R133—R162。

冻结 14

接受 15

暂缓 1

本章需要严格控制当前开发范围。

### 8.1 正式冻结运动权威

| 层次             | 正式职责       |
| -------------- | ---------- |
| ACD            | 保存动画原始运动信息 |
| MotionProfile  | 保存策划计划运动   |
| AD             | 选择具体运动策略   |
| Motion Runtime | 计算计划位移     |
| KCC            | 裁决真实位移     |
| KV             | 输出动画姿态     |

禁止将根运动提取与实体移动执行混合为一个不可分割的接口。

也不允许 ACD 或 KV 在 ADS/KCC 运动模式下私自修改实体位置。

### 8.2 接受以下后续开发方向

| 编号        | 开发内容               |
| --------- | ------------------ |
| R143—R146 | XYZ 累计位移、裁剪零点、运动统计 |
| R147—R150 | 误差控制、曲线拟合、关键点精简    |
| R151—R152 | 连续 Yaw 与坐标空间       |
| R153      | 原始运动与运行时姿态对应       |
| R155      | MotionProfile 生成器  |
| R158      | 运动时间映射             |
| R159—R160 | 轨迹预览、批量分析          |

这些能力具有明确的策划价值，但不应该拖延本期 ACD 核心资产迁移。

建议在 ACD Foundation 验收之后单独建立 KV Motion Analysis 专项。

### 8.3 暂缓垂直运动策略

R157 暂不确定完整实现。

原因是 CurveDriven、GravityDriven、Suspended 等模式涉及 KCC、重力、接地、空中动作以及运动源之间的仲裁。

这一部分应该进入 Motion / KCC 联合研究，而不是由 KV 独自决定。

可以现在确定不重复应用根位移、不无条件叠加多个垂直运动源，但不能直接冻结一套尚未经过 KCC 审查的重力状态模型。

### 九、ACD-06：步态与足部接触决议确定

范围：R163—R192。

冻结 17

接受 10

暂缓 3

### 9.1 本期最重要的开发内容：GaitData 迁移

现有 KV 的 `CharacterActionPlayer.GaitSample` 中，同时保存 AnimationClip、Speed 和左右脚接触标记。

正式架构不应该继续采用这种数据组织方式。

旧版 · 角色配置

GaitSample

Speed

AnimationClip

LeftStrike / RightStrike

LeftToeOff / RightToeOff

新版 · 分离数据所有权

LocomotionSample

TargetSpeed

ACD Reference

角色使用配置

ACD

AnimationClip

FootContact Data

Gait Analysis

素材定义

正式确定：

* 角色移动速度阈值继续由角色配置持有。

* 足部接触语义迁入 ACD。

* 保留现有 GaitCycle 算法。

* 不重新开发现有速度混合系统。

* Idle 不强制拥有左右脚周期数据。

最后一点非常重要。不能为了满足统一数据结构，给待机动画伪造一套左右脚触地标记。

### 9.2 接受后续步态建设方向

| 决议        | 内容                  |
| --------- | ------------------- |
| R172      | 原地动画原生速度估计          |
| R174      | 动画倍率适配              |
| R177      | 输入意图与实际速度分离         |
| R183、R185 | 自动接触分析及置信度复核        |
| R186、R187 | 更完整的脚滑与姿态质量检测       |
| R188      | 混合脚步仲裁              |
| R190      | 步态分析编辑器             |
| R191      | 为起停、Pivot、MM 提供分析基础 |

### 9.3 暂缓三项高级步态方案

| 编号   | 暂缓内容                | 原因                      |
| ---- | ------------------- | ----------------------- |
| R175 | Stride Warping 具体实现 | 需要目标骨架及真实素材验证           |
| R179 | 距离驱动步态时钟            | 需要 Locomotion 起停与实际位移模型 |
| R180 | Foot Lock 完整状态机     | 需要 IK、接地、骨架约束及中断策略      |

暂缓并不是不做。

而是应该先证明基础相位同步和数据迁移正确，再进入实时姿态修正。

### 十、最终确定的 KV 与其他系统职责边界

这张表应该成为后续 Codex 施工时的重要约束，避免不同系统重复建设相同能力。

| 功能模块                | 主责系统         | 当前 KV 是否建设 |
| ------------------- | ------------ | ---------- |
| ACD 动画资产定义          | KV           | 本期         |
| 动画语义 Marker         | KV           | 本期         |
| AnimationPlan       | KV           | 本期最小版本     |
| TimeMap             | KV           | 本期         |
| PlaybackInstance    | KV           | 继承现有实现     |
| GaitData            | KV           | 本期迁移       |
| GaitCycle           | KV           | 保留与适配      |
| Root Motion 提取      | KV 工具链       | 下期         |
| 自动足部分析              | KV 工具链       | 下期         |
| MotionProfile 生成    | KV-Motion 集成 | 下期         |
| MotionProfile 执行    | Motion       | 不归 KV      |
| 动作逻辑时钟              | ADS          | 不归 KV      |
| ADTL                | ADS          | 不归 KV      |
| 角色移动策略              | Locomotion   | 不归 KV      |
| 输入稳定与转向决策           | Locomotion   | 不归 KV      |
| 实体位移与碰撞             | KCC          | 不归 KV      |
| Stride Warping      | KV 姿态扩展      | 暂缓         |
| Foot Lock / Foot IK | KV 姿态扩展      | 暂缓         |
| Motion Matching     | KV 高级动画模块    | 继续研究       |
| 双人演出空间对齐            | 独立演出协调层      | 不归 KV 核心   |
| 武器装备事务              | Equipment    | 不归 KV      |

ACD 的功能范围可以不断扩展，但不能因为 ACD 是动画资产入口，就让 KV 接管所有使用动画的业务系统。

### 十一、第一期正式施工白名单

### KV-ACD-V2 Foundation

本轮确定第一期施工范围为以下八个工作包。

1

WP-01

现有工程审计

盘点 ACD、Clip、GaitSample、Playback 与现有测试的全部消费者。

2

WP-02

ACD 核心升级

统一素材定义、有效范围、语义、版本与基础合法性验证。

3

WP-03

动画使用契约

建立独立 PlaybackRequest 与未来 AnimationBinding 的兼容数据契约。

4

WP-04

Marker 基础设施

稳定 ID、语义标签、时间点、时间区间、循环区间查询。

5

WP-05

TimeMap 扩展

保留现有算法，新增逆向映射及二次裁剪解析。

6

WP-06

GaitData 迁移

将已有足部语义从角色配置迁入 ACD，并保持现有混合效果。

7

WP-07

基础编辑工具

资产创建、动画预览、Marker 编辑、步态标定、配置诊断。

8

WP-08

兼容迁移与验收

保留历史资产语义，完成回归测试与策划独立操作验证。

### 第一阶段施工禁止事项

| 禁止事项                     | 原因                  |
| ------------------------ | ------------------- |
| 重写整个 KV Runtime          | 现有采样、混合和时间映射具有可继承基础 |
| 创建第二套 AnimationProfile   | 与正式 ACD 定位冲突        |
| 提前实现完整 ADS               | 当前研究与施工边界不允许        |
| 删除旧 ACD 序列化字段            | 可能造成资产配置丢失          |
| 将旧 Marker 直接解释成素材 Marker | 会改变事件时间语义           |
| 强制所有动画具备步态数据             | 不符合不同动画类型的实际需求      |
| 创建大量未使用的高级模块空壳           | 产生过度设计与维护负担         |
| 一次性处理全部 GASP 动画          | 尚未完成素材分析闭环验证        |
| 修改 KCC、Motion 等无关系统      | 避免施工范围失控            |
| 实现 Motion Matching、完整 IK | 相关技术方案尚未冻结          |

施工白名单优先于 Accepted 状态。

即使某项功能已经确定后续开发方向，只要没有进入本期工作包，就不能擅自扩大施工范围。

### 十二、现有资产迁移决议

我认为这是本期施工风险最高的部分，而不是新增几个 C# 类。

之前真实工程中的 `SO_QuickJab` 已经具有以下配置：

| 现有字段          | 值            |
| ------------- | ------------ |
| Duration      | 0.35s        |
| From          | 0.10         |
| To            | 0.65         |
| Relative Rate | 1 → 2        |
| Marker        | jab，动作进度0.50 |

新版 ACD 不再正式保存动作时长和动作专属速率曲线，但旧资产必须继续产生相同的结果。

迁移前

SO_QuickJab

Clip + Range + Duration + Rates + Action Markers

兼容迁移后

ACD

Clip Reference

Range: 10%—65%

Playback 配置

Duration: 0.35s

Rate: 1 → 2

Action Marker: jab

尤其需要注意这个旧 Marker。

动作进度50%，经过速率积分映射后：

F(0.5)=\\frac{0.5+0.5\\times0.5^2}{1.5}
\\approx0.4167

对应的原始 Clip 归一化位置为：

0.10+0.55\\times0.4167\\approx0.3292

所以旧 Marker 对应的是原始 Clip 的约32.92%，而不是50%。

迁移后它仍然应该保持动作域 Marker 的原有含义。不能因为计算出了对应素材位置，就擅自将它改成新的素材语义 Marker。

迁移验收需要证明配置行为等价，而不只是序列化成功。

建议优先采用向后兼容的适配器，待所有消费者完成迁移并且回归通过后，再决定何时清理旧字段。

### 十三、策划向能力目录同步确定

### DCS-ACD-F01 · 第一阶段策划交付能力

不再将此前所有章节中的策划目标都视为本期交付内容。

本次只正式确定以下十二项基础制作能力。

| ID     | 策划能够完成的操作                        | 本期交付 |
| ------ | -------------------------------- | ---- |
| DC-F01 | 从 AnimationClip 创建标准 ACD         | 是    |
| DC-F02 | 设置动画素材的有效起止区间                    | 是    |
| DC-F03 | 为动画添加语义时间点                       | 是    |
| DC-F04 | 标记持续语义区间和足部接触区间                  | 是    |
| DC-F05 | 同一 ACD 制作不同播放时长的动画变体             | 是    |
| DC-F06 | 同一 ACD 制作不同快慢刀节奏的播放变体            | 是    |
| DC-F07 | 预览动作进度与原始动画采样位置                  | 是    |
| DC-F08 | 查询关键姿态对应的动作时间                    | 是    |
| DC-F09 | 手动修正左右脚触地与离地时刻                   | 是    |
| DC-F10 | 使用 ACD 配置现有 Idle / Walk / Run 混合 | 是    |
| DC-F11 | 获得素材缺失与配置不合法的诊断信息                | 是    |
| DC-F12 | 保留旧版动作资产原有播放表现                   | 是    |

由于完整 ADS 尚未进入本期，DC-F05 和 DC-F06 应通过 KV 独立播放测试入口或编辑器完成。

不要求本期已经具备完整的技能、攻击判定和动作取消编辑体系。

### 第一阶段完成后的实际制作场景

假设策划获得一段新的攻击动画和一段新的 Run 动画。

攻击动画制作流程

* 导入 Clip，创建 ACD。

* 裁剪多余的准备与结束姿态。

* 添加举刀、挥刀、收刀语义标记。

* 使用独立播放配置调整时长和快慢刀曲线。

* 预览动画并查看关键姿态对应时间。

移动动画制作流程

* 创建 Run 对应的 ACD。

* 标定左右脚触地与离地时刻。

* 检查支撑区间与素材循环边界。

* 将 ACD 添加至角色现有速度混合配置。

* 预览走跑切换与步态相位。

这两条工作流能够独立完成，才意味着本次 ACD Foundation 真正形成了策划生产能力。

### 十四、本期工程验收标准冻结

KV-ACD-V2 Foundation

正式施工验收清单

### 0/12

F-AT01 · 资产兼容

旧 ACD 资产 GUID、Clip 引用及有效配置得到保留。

F-AT02 · 播放等价

旧版 Punch 与 QuickJab 等测试资产迁移前后采样时间及事件顺序等价。

F-AT03 · 资源复用

同一 ACD 可被两个独立播放请求使用，配置互不污染。

F-AT04 · 时间映射

正向、逆向、零速率区间和二次裁剪通过边界测试。

F-AT05 · Marker 身份

重命名 Marker 不破坏稳定 ID 引用；同名 Marker 不被错误合并。

F-AT06 · 持续语义

正确查询普通及跨循环的 MarkerWindow。

F-AT07 · 实例隔离

多个角色共享同一 ACD，播放进度及游标相互独立。

F-AT08 · 生命周期

取消、替换与静默 Seek 不破坏原有事件行为。

F-AT09 · 步态迁移

现有走跑相位映射在迁移后与旧版结果一致。

F-AT10 · 可选能力

不具备 GaitData 的普通动画和 Idle 可以合法使用。

F-AT11 · 策划操作

不修改 C#，完成 ACD 创建、裁剪、Marker 与播放预览。

F-AT12 · 工程回归

完成受影响的 EditMode、PlayMode、纯数学及资产迁移测试，保留实际报告。

复制工程验收清单

本期不以完全消除脚滑、实现高级 IK 或成功运行 Motion Matching 作为验收要求。这些属于后续专项。

但已有功能不能退化。

### 十五、后续施工与研究路线确定

DEV-00 · 决议确定

本轮完成架构基线与施工范围筛选

DEV-01 · 正式施工规范

下一步：将冻结决议、工作包及验收标准整理为 Codex 可执行规范

DEV-02 · ACD Foundation 施工

完成核心结构、Marker、TimeMap 与 GaitData 迁移

DEV-03 · Motion Analysis 专项

Root Motion、XYZ、Yaw、曲线拟合及运动资产生成

DEV-04 · Gait Analysis 专项

自动足部分析、速度适配、脚滑检测与质量评估

研究主线仍然保留。

| 研究章节                          | 状态             |
| ----------------------------- | -------------- |
| ACD-00—ACD-06                 | 已研究，本轮完成首次决议收敛 |
| ACD-07 · Start / Stop / Pivot | 待研究            |
| ACD-08 · GASP 与骨骼重定向          | 待研究            |
| ACD-09 · 可视化编辑器               | 待研究            |
| ACD-10 · Motion Matching      | 待研究            |
| ACD-11 · 编译、缓存与验收             | 待研究            |
| AD-02-REV01 · AD 静态结构修订       | 待 ACD 契约稳定后开展  |

### 十六、本轮最终决议

ACD Architecture Baseline V1.0

### 第一轮架构决议确定

正式名称

ActionClipDefinition

累计历史决议

192

冻结架构契约

136

接受后续方向

45

暂缓确定

6

被替代决议

5

第一期工作包

8

策划交付能力

12

正式验收项目

12

工程施工状态

尚未启动本专项

本轮决议的限制与说明： 我依据当前对话中的 ACD-R043—R192 全部决议，以及前两轮 R001—R042 的研究记录摘要完成了状态筛选。编号统计已经核对，但尚未将前42项的原始文档逐字比对，也没有逐条交叉核查 AD-R001—R800。冻结状态分类、八个工作包和十二项验收标准属于本轮代为确定的设计基线。没有修改 GitHub 仓库、Unity 工程或任何现有资产。

我建议将本轮作为第一次阶段性架构冻结。未来允许通过正式修订决议改变设计，但不能由 Codex 在施工过程中自行改变系统职责和数据所有权。

下一步可以正式进入 ACD-DEV-01 · KV-ACD-V2 施工技术规范，将这一次的研究成果转化为能够直接交付给 Codex 的开发任务。

### ACD-DEV-01 · 正式技术路线选型与核心决议确定

经过前面192项决议的研究与筛选，我建议我们再进行一次实质性的架构取舍。

上一轮冻结了136项架构契约，但对于一个仍处于建设阶段的动画系统而言，冻结的内容依然偏多。我们现在需要的不是一份尽可能全面的功能清单，而是一套能够支撑未来数次系统迭代，同时避免过度设计的核心架构。

考虑到我们未来还要建设 ADS、Locomotion、Motion、KCC、双人演出、装备动画，以及基于 GASP 大量素材的 Motion Matching，我选择以下技术路线：

以 ACD 为统一动画资产入口，以外部时间驱动为核心执行机制，以可选分析模块为扩展基础，以独立业务系统为动画消费者。

暂定正式架构基线名称：

KineVance · ACD Architecture Baseline V1.1

### 一、三种架构路线的比较与选型

### 方案 A · 传统动画配置模式

每个业务系统直接持有 Clip，并分别保存自己的动画配置。

| 优点    | 缺点           |
| ----- | ------------ |
| 实现简单  | 分析数据重复       |
| 开发速度快 | 素材复用困难       |
| 调用直接  | 后续高级功能需要不断改造 |

判定：不采用为长期架构。

### 方案 B · 全能 ACD 模式

将绝大部分动画相关配置与执行功能集中在 ACD 内。

| 优点             | 缺点        |
| -------------- | --------- |
| 初期配置集中         | 系统职责严重耦合  |
| 单资产功能丰富        | 难以复用及独立测试 |
| Inspector 看似方便 | 容易形成巨型资产  |

判定：明确排除。

### 方案 C · 分层资产与独立消费者模式

统一素材入口，各系统独立定义使用需求，最终由 KV 输出动画表现。

| 优点       | 缺点         |
| -------- | ---------- |
| 动画资源高度复用 | 初期需要建立数据契约 |
| 系统职责清晰   | 需要统一解析层    |
| 兼容未来高级动画 | 需要认真处理资产迁移 |

判定：正式选用方案 C。

方案 C 的初期开发成本略高于直接引用 AnimationClip，但长期更适合我们这种需要持续建设多个高级子系统的 ARPG 模板。

### 二、正式确定的系统分层

我建议将未来动画及战斗系统划分为六个层次，而不是围绕 ACD 不断增加功能。

L0 · 原始素材层

### Source Asset

FBX、AnimationClip、骨架、Avatar

L1 · 动画定义层

### ACD

素材区间、语义、Marker、运动与步态分析

L2 · 业务使用层

### Consumer Binding

AD、Locomotion、Equipment、Interaction

L3 · 解析计划层

### AnimationPlan

有效片段、时间映射、标记查询、播放参数

L4 · 运行实例层

### PlaybackInstance

播放句柄、局部时间、混合权重、事件游标

L5 · 姿态输出层

### Pose Processing

PlayableGraph、骨骼混合、Mask、IK、Warping

这里的分层描述的是数据解析和姿态生成流程，不意味着每一层都必须建立独立程序集、管理器或大型框架。

尤其是 AnimationPlan 和 PlaybackInstance，应优先从现有 KV 实现中逐步提炼，而不是推倒重建。

### 三、我选择的24项核心架构决议

以下使用新的 `KV-BASE` 编号作为核心基线索引，与此前192项历史研究决议保持关联，不替代原始编号。

这些决议值得作为未来整个系统的长期约束。

### 第一组：动画资产与数据归属

| 基线      | 正式选型                         | 关联历史决议    |
| ------- | ---------------------------- | --------- |
| BASE-01 | 沿用 ActionClipDefinition 正式命名 | R013—R014 |
| BASE-02 | ACD 是正式动画素材定义入口              | R043—R045 |
| BASE-03 | AD 持有 Duration 和专属 RateCurve | R046—R049 |
| BASE-04 | 支持多个消费者共享同一个 ACD             | R015—R016 |
| BASE-05 | ACD 采用核心数据与可选分析模块            | R025—R031 |
| BASE-06 | 静态资产不保存运行实例状态                | R021—R022 |

### 选择理由

同一段动画可能用于普通攻击、强化攻击、反击、移动攻击，甚至敌人的相似招式。

这些动作的战斗数值和执行节奏不同，但不一定需要不同的动画定义资产。

ACD_SwordSlash

共享动画、素材标记、根运动分析

轻攻击

Duration

.5s

计划位移

.8m

重攻击

Duration

1.4s

计划位移

1.5m

追击斩

Duration

.8s

计划位移

3m

以后不应该为了修改动画播放速度，就复制一份 ACD。

### 第二组：动画时间与运行时执行

| 基线      | 正式选型                        | 关联历史决议         |
| ------- | --------------------------- | -------------- |
| BASE-07 | 独立播放请求与 ADS 请求共享 KV 播放底层    | R050—R052、R066 |
| BASE-08 | 每次 ADS 动作只有一个逻辑 ActionClock | R067—R068      |
| BASE-09 | 动作时间、素材时间、片段时间明确分离          | R053—R054、R073 |
| BASE-10 | 默认采用现有积分归一化 TimeWarp        | R083—R088      |
| BASE-11 | 单调有限时间映射支持正向与反向查询           | R093—R094      |
| BASE-12 | 姿态采样、时间推进、事件派发具有不同语义        | R082、R123—R124 |

### 选择理由

这部分决定未来 ADS 能否真正接入 KV，而不需要重新开发一套动画播放系统。

我尤其建议采用\*\*外部时间驱动（External Time Driven）\*\*作为战斗动作的主要播放机制。

也就是说，ADS 可以直接告诉 KV：

```csharp
SampleActionProgress(0.35);
```

KV 根据当前 AnimationPlan 自行计算对应动画采样位置。

对于独立 Locomotion，则可以通过步态相位驱动：

```csharp
SampleGaitPhase(0.72);
```

对于编辑器或未来 Motion Matching，则可以通过明确的素材时间进行静默采样：

```csharp
SampleSourceSeconds(1.25);
```

这些是候选 API 示意，不要求实际实现立即采用这些名称。

最重要的是不同系统可以使用不同的时间源，而不需要全部依赖 ADS。

### 第三组：Marker、分析数据与运动

| 基线      | 正式选型                                       | 关联历史决议              |
| ------- | ------------------------------------------ | ------------------- |
| BASE-13 | Marker 描述动画语义，不直接执行 Gameplay               | R103—R104           |
| BASE-14 | Marker 支持稳定身份、语义标签、时间点和区间                  | R105—R112           |
| BASE-15 | ADTL 可显式引用动画语义，但保留事件执行权威                   | R113—R122           |
| BASE-16 | 原始分析、拟合结果、人工修正分别保存                         | R131、R141—R142、R156 |
| BASE-17 | 原始运动、计划运动、实际运动三层分离                         | R133—R138           |
| BASE-18 | MotionProfile 由外部 Motion 系统执行，KV 不直接接管实体移动 | R154、R158           |

### 选择理由

这一组是为未来大规模动画生产建立基础。

例如：

* Root Motion 分析可以服务于 MotionProfile 生成。

* Foot Contact 可以服务于步态同步、Foot Lock、脚步音效。

* Weapon Swing Marker 可以服务于刀光和攻击窗口的时间锚定。

* Pose Analysis 可以服务于 Motion Matching。

同一份分析数据可以被多个系统使用，而不需要各个系统重复烘焙动画。

### 第四组：Locomotion、扩展与工程治理

| 基线      | 正式选型                                 | 关联历史决议              |
| ------- | ------------------------------------ | ------------------- |
| BASE-19 | GaitData 属于素材分析，角色速度属于 Locomotion 配置 | R163—R170           |
| BASE-20 | 每个实体拥有独立的移动表现能力集合                    | R182                |
| BASE-21 | 动画选择与姿态处理分离                          | R177、R181           |
| BASE-22 | 高级能力允许缺失，并具有明确诊断与回退                  | R029—R031           |
| BASE-23 | 保留历史资产、GUID、有效配置和兼容迁移能力              | R037—R039、R069—R070 |
| BASE-24 | 技术交付同时包含自动测试、真实素材与策划操作验收             | R161—R162、R192      |

这24项基线足以约束未来绝大部分动画系统的开发。

其他研究决议可以继续作为各个专项的设计依据，但不必全部升级为不可改变的核心架构。

### 四、关键技术方案的进一步取舍

下面是一些此前存在多种候选方案、目前真正需要确定的技术选择。

### 4.1 ACD 采用模块组合，而不是继承体系

| 候选方案                 | 选择  |
| -------------------- | --- |
| 为攻击、移动、跳跃分别创建 ACD 子类 | 不采用 |
| 一个 ACD 内置所有可能的分析字段   | 不采用 |
| 通用 ACD 核心数据 + 可选分析模块 | 采用  |

例如未来不要设计成：

```text
ActionClipDefinition
├── AttackClipDefinition
├── LocomotionClipDefinition
├── DodgeClipDefinition
├── PivotClipDefinition
└── InteractionClipDefinition
```

因为一段翻滚动画可能同时用于移动闪避、战斗动作和特殊交互。

继承分类会限制素材的使用场景。

更适合的设计是：

```text
ActionClipDefinition
├── Core
├── Semantics
├── MarkerTracks
├── RigCompatibility
├── RootMotionAnalysis      [Optional]
├── GaitAnalysis            [Optional]
├── TurnAnalysis            [Optional]
└── PoseAnalysis            [Optional]
```

高级模块根据实际施工需要逐步加入。

不需要现在就实现反射式模块系统、多态资产注册器或复杂插件框架。

### 4.2 采用两级裁剪，但不允许无限嵌套

正式选择：

* ACD 保存素材有效范围。

* Consumer Binding 可以选择该范围内的子区间。

* 默认使用完整 ACD 有效范围。

* Resolver 将两级范围解析为最终 Clip 采样区间。

### 两级裁剪 · 正式选型示例

ACD 起点

10

%

ACD 终点

90

%

AD 局部起点

25

%

AD 局部终点

75

%

最终原始 Clip 播放范围

### 30.0% — 70.0%

但是本期只实现裁剪解析、边界检查及相应预览。

不建设复杂的多片段动作编辑器。

同时，裁剪后的循环和步态数据必须重新验证。不能把一个完整 Run 动画随意裁剪一半，还默认认为它具备原来的完整步态周期。

### 4.3 Marker 采用稳定 ID + 语义字符串

| 方案                | 判定       |
| ----------------- | -------- |
| 仅使用字符串名称          | 不采用      |
| 固定枚举              | 不采用为通用方案 |
| 全局 GameplayTag 系统 | 本期不引入    |
| 稳定 ID + 语义字符串     | 采用       |

例如：

```text
MarkerId:  7fd2...a58e
Semantic:  Foot.Left.Contact
Name:      左脚触地
Progress:  0.25
```

采用稳定 ID 是为了保证重命名之后引用不会丢失。

采用语义字符串是为了支持跨素材匹配和未来自动分析。

而足部接触区间应该具有单一权威数据源，现有 GaitCycle 所需要的四个时间点，可以从接触轨道解析生成。

不要让 ACD.MarkerTracks 和 ACD.GaitData 各自保存一套独立可编辑的接触时间。

### 4.4 动画分析数据采用独立存储优先

小规模语义数据，例如 Marker、有效范围、步态周期摘要，可以直接存储于 ACD。

大规模数据不建议全部嵌入 ACD 的序列化文件。

| 数据                      | 推荐存储          |
| ----------------------- | ------------- |
| 素材引用、语义、裁剪              | ACD 内部        |
| Marker 与 Window         | ACD 内部或小型共享轨道 |
| 步态统计摘要                  | ACD Analysis  |
| 原始逐帧运动采样                | 独立分析数据        |
| 足部及骨骼轨迹                 | 独立分析数据        |
| Motion Matching Feature | 专门的特征数据库      |
| 人工编辑后的位移曲线              | MotionProfile |

这样做对未来1800段 GASP 动画尤其重要。

但第一阶段不需要提前决定所有数据的压缩格式和数据库结构，等实际分析规模明确后再做性能决策。

### 五、未来各个系统应该如何使用 ACD？

这是本轮选型最重要的验证方式：同一套 ACD 架构是否能满足未来不同系统的需要。

各业务系统引用动画数据，并向 KV 提交动画需求。KV 不反向依赖具体战斗、装备或交互逻辑。

| 系统              | 自身持有的配置                 | 从 ACD 获取的数据      |
| --------------- | ----------------------- | ---------------- |
| ADS             | Duration、RateCurve、ADTL | Clip、Marker、运动分析 |
| Locomotion      | 移速、方向、起停策略              | Gait、Turn、Stride |
| Equipment       | 装备事务、挂接规则               | 抓握、拔出、收纳姿态       |
| Interaction     | 参与者、空间对齐、同步规则           | 各参与者的动画与同步标记     |
| Motion          | 运动曲线、方向、运动策略            | 原始根位移与旋转         |
| Foot IK         | 接触约束、骨架参数               | Foot Contact     |
| Motion Matching | 特征查询、权重、搜索策略            | 姿态、速度、轨迹与接触数据    |

例如未来制作类似处决、投技或识破的双人演出：

双方各自使用 ACD，由独立的演出协调层决定空间对齐、共同开始时刻和中断规则，KV 只负责各参与者的动画播放。

这样就不需要将双人演出事务写进 ACD。

装备系统同理：ACD 可以标记武器与手掌接触的时刻，但装备成功与否由 Equipment 系统决定。

### 六、第一阶段我会选择开发哪些能力？

我不建议按照192项决议的编号顺序开发，而应该按照依赖关系和实际生产价值进行施工。

### 第一批 · KV-ACD Foundation

优先级最高，属于现在应建设的基础设施。

| 工作包 | 选择的建设内容                        |
| --- | ------------------------------ |
| F01 | ACD 核心结构及历史资产兼容                |
| F02 | PlaybackRequest 与统一解析契约        |
| F03 | MarkerPoint、MarkerWindow、稳定 ID |
| F04 | 有效区间解析与现有 TimeMap 扩展           |
| F05 | 最小不可变 AnimationPlan            |
| F06 | 现有 GaitCycle 与 GaitSample 数据迁移 |
| F07 | 基础 ACD Inspector 和动画预览         |
| F08 | 全量受影响功能回归及策划操作验收               |

本期不需要完整 ADS 就可以完成。

### 第二批 · KV Motion Analysis

基础设施稳定后，优先开发动画运动提取。

| 工作包 | 建设内容                         |
| --- | ---------------------------- |
| M01 | 原始 Root Position、Rotation 提取 |
| M02 | XYZ 与连续 Yaw 曲线               |
| M03 | 原始运动统计与质量分析                  |
| M04 | 保形拟合和 Key Reduction          |
| M05 | MotionProfile 生成接口           |
| M06 | 动画姿态与轨迹联合预览                  |

我建议在第一批后半段，允许先使用一两段真实动画做根运动提取实验。

因为 Humanoid 重定向、Root Motion 导入配置和 In-place 转换的实际效果，可能反过来影响 ACD 的分析数据结构。

但这个实验不应扩大为完整运动系统施工。

### 第三批 · KV Gait Analysis

在前两批基础上，逐步开发：

| 工作包 | 建设内容      |
| --- | --------- |
| G01 | 自动足部接触分析  |
| G02 | 步态周期检测    |
| G03 | 原生速度及步幅统计 |
| G04 | 基础播放速率匹配  |
| G05 | 实际脚滑诊断    |
| G06 | 步态可视化编辑   |

完成这些能力之后，再正式进入更高级的 Locomotion 施工。

### 七、暂时不建议确定的技术方案

以下功能的目标价值已经明确，但具体技术实现尚未成熟到可以正式冻结。

| 技术                | 我的选择 | 原因                    |
| ----------------- | ---- | --------------------- |
| Phase TimeWarp    | 暂缓   | 需要 AD 阶段模型            |
| 完整 ADTL 锚定        | 暂缓   | 需要 ADS 执行结构           |
| Stride Warping    | 暂缓   | 需要真实骨架、腿部 IK 验证       |
| Foot Lock         | 暂缓   | 需要实际接地与姿态约束           |
| Distance Matching | 继续研究 | 与 Start、Stop、Pivot 有关 |
| Motion Warping    | 继续研究 | 需要目标空间和运动仲裁           |
| Motion Matching   | 继续研究 | 需要大规模素材与特征数据库         |
| 双人同步演出            | 独立专项 | 涉及空间对齐和多实体事务          |
| 服装、布料动画           | 独立专项 | 不属于 ACD 核心职责          |
| 完整装备动画系统          | 独立专项 | 需要 Equipment 状态管理     |

特别是 Stride Warping 和 Foot Lock，不应该在基础动画步幅和真实运动反馈尚未建立之前，用复杂的 IK 去弥补移动系统本身的问题。

Motion Matching 也不能代替正确的 KCC、输入响应、运动策略和姿态质量控制。

### 八、正式选型后的 ACD 最小结构

如果现在就让 Codex 开始开发，我建议最终目标结构从下面这个规模开始。

```csharp
public sealed class ActionClipDefinition : ScriptableObject
{
    public int SchemaVersion;

    public AnimationClip Clip;

    public AnimationSegment SourceRange;

    public AnimationSemanticData Semantics;

    public AnimationMarkerTrack[] MarkerTracks;

    public RigCompatibilityData RigCompatibility;

    public GaitAnalysisData GaitAnalysis;
}
```

这里暂不加入所有未来分析模块。

未来 RootMotionAnalysis、TurnAnalysis、PoseAnalysis 随对应专项进行扩展。

现有序列化字段则通过兼容层继续保留，不能直接按照示意代码覆盖现有资产类型。

### 独立播放配置

```csharp
public sealed class AnimationPlaybackRequest
{
    public ActionClipDefinition Source;

    public SegmentOverride Range;

    public double Duration;

    public RelativeRateCurve RateCurve;

    public PlaybackOptions Options;
}
```

在独立播放模式中，Duration 和 RateCurve 来自调用者或独立配置。

正式 ADS 模式则从 AD 解析这些参数。

PlaybackRequest 不应该发展为第二套 ActionDefinition。

它只描述动画播放需求，不持有伤害、消耗、取消规则等业务内容。

### 关于现有 KV 的处理

| 现有模块                   | 处理决议                   |
| ---------------------- | ---------------------- |
| ActionClipDefinition   | 兼容迭代                   |
| ActionClipTimeMap      | 保留核心算法并扩展查询            |
| ActionMarkerCursor     | 保留历史动作域语义              |
| MarkedClipPlayer       | 保留并逐步适配结构化 Marker      |
| GaitCycle              | 保留并改为消费 ACD 步态数据       |
| ClipPlayback           | 不进行无必要重写               |
| CharacterActionPlayer  | 逐步迁移动画消费入口             |
| ActionKineVanceBinding | 保留独立模式，未来提供 ADS 外部时间接入 |

这是一条渐进式架构演进路线，而不是重新建设 KV。

### 九、策划向能力总结

### DCS-BASE · 选型完成后的系统能力地图

动画素材复用

Foundation

同一份动画素材可以制作普通攻击、重击、闪避和不同节奏的动作变体。

精细动作节奏

Foundation

独立配置动画裁剪、动作时长、快慢刀曲线和关键姿态时机。

动画语义制作

Foundation

标记挥刀、抓握、落脚、离地和持续语义区间。

基础自然走跑

Foundation

复用步态分析数据，实现不同素材之间的相位同步。

复杂三轴位移

Motion Analysis

从动画生成运动曲线，制作突进、侧闪、跳劈和升龙动作。

移动品质适配

Gait Analysis

自动分析步幅和脚部接触，诊断角色移动时的脚滑问题。

高级移动响应

后续 Locomotion

制作具有不同起步、急停、转身和 Pivot 能力的角色。

高级战斗演出

后续 ADS / Interaction

制作具有精确时间锚定、空间对齐和多实体同步的动作。

智能动画选择

后续 Motion Matching

根据当前姿态、运动速度和预测轨迹选择适合的动画片段。

能力地图表示选定架构能够支撑的建设方向，不代表这些功能已经实现。

其中，我认为对你未来的战斗策划作品集最有价值的，是以下五个实际展示场景。

| Demo 展示内容   | 能体现的技术策划能力   |
| ----------- | ------------ |
| 同一动画制作三种快慢刀 | 动作节奏、前后摇设计   |
| 可编辑的三轴跳劈与突进 | 空间运动、技能表现设计  |
| 不同角色的走跑起停   | 角色差异化、操作手感设计 |
| 可视化攻击与取消窗口  | 战斗规则和动作衔接    |
| 双人空间对齐演出    | 高级动作制作与演出协调  |

最终展示的不仅是角色能够播放动画，而是你能够利用自己设计的工具，系统化地制作、调整和验证动作。

### 十、当前决议最终确认表

### ACD V1.1 · 推荐确认清单

默认全部选中。可以取消暂时不希望确定的架构原则。

当前选定原则

### 16/16

01 · ACD 作为统一动画素材定义

02 · AD 持有 Duration 与 RateCurve

03 · 统一素材入口与独立业务消费者

04 · 核心数据与可选分析模块组合

05 · 静态资产与运行时实例分离

06 · 独立播放和 ADS 共用 KV 底层

07 · 单一动作逻辑时间权威

08 · 继承积分归一化 TimeWarp

09 · 两级裁剪及正反向映射

10 · Marker 稳定 ID 与语义标签

11 · Marker 和 Gameplay Event 分离

12 · 根运动、计划运动、实际运动分离

13 · 步态数据归 ACD，角色移速归 Locomotion

14 · 可选能力与显式回退

15 · 保留历史资产与已有功能

16 · 分批开发、真实素材与策划验收

复制选定决议确认选定决议

### 十一、最终推荐路线

未来系统建设顺序

01

ACD Foundation

统一动画资产与播放契约

02

Motion & Gait Analysis

建立动画运动及步态分析能力

03

Locomotion V2

走跑、起停、转向、步幅匹配

04

Motion / KCC Integration

建立稳定的角色运动基础

05

ADS Integration

正式动作执行、ADTL、技能与取消

06

Advanced Animation

IK、Motion Warping、同步演出

07

Motion Matching

高级动画选择与大规模素材复用

这是主线优先顺序，而不是严格串行依赖。Motion、KCC 与 Locomotion 可在明确接口后并行迭代。

我的最终选择是：保留简单、确定性的 KV 核心执行机制，把复杂能力逐步建立在 ACD 的可选分析模块和独立业务消费者之上。

不要因为未来要实现 Motion Matching，就现在把整个 KV 按 Motion Matching 的最终形态重新设计；也不要因为未来要接入 ADS，就让当前 KV 无法独立使用。

本次选型是对上一轮136项冻结契约的进一步收敛，以24项核心基线作为长期约束，并将实际施工拆分为多个专项。旧决议中若存在新建 AnimationProfile、ACD 持有动作默认节奏等冲突表述，应以本轮选型为准。

本次没有重新读取最新工程工作区，也没有修改代码或资产；具体 API、序列化迁移形式及程序集划分仍需施工前审计。上述方案是我基于现有研究记录替你选定的推荐架构，而不是声称已经通过工程验证的最终实现。

确认这套决议之后，就具备了启动 KV-ACD Foundation 正式施工的条件。

思考了 9s

ACD-DEV-02 · KV-ACD Foundation 正式施工规范

基于 ACD Architecture Baseline V1.1，正式进入第一阶段开发准备。

本轮不再扩大研究范围，而是将之前选定的架构决议转化为 Codex 可以执行的工程规范。

本次开发的核心目标不是完成高级动画系统的全部能力，而是让 KV 从目前的基础动画播放器，逐步演进为具有统一动画资产、时间解析、语义分析和多系统接入能力的动画基础设施。

KV-ACD Foundation · 施工项目

Animation Asset Foundation


---

架构基线

ACD V1.1

核心架构决议

24 项

正式施工工作包

8 个

施工方式

渐进式兼容迭代

是否依赖完整 ADS

否

是否重写 KV

否

当前状态

施工规范设计


---

一、现有工程的施工基础

本轮重新读取了 GitHub 中 infra/kv-migration-snapshot 分支的实际源码及资产。

文件	当前实现	本期处理

ActionClipDefinition.cs (https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ActionClipDefinition.cs)	Clip、Duration、裁剪、速率曲线、Marker	兼容升级
ActionClipTimeMap.cs (https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ActionClipTimeMap.cs)	分段线性速率积分、正向时间映射	扩展逆向查询
ActionClipDefinitionEditor.cs (https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Code/Editor/Animation/ActionClipDefinitionEditor.cs)	默认 Inspector、动作进度预览	增量增强
SO\_QuickJab.asset (https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Assets/Arpg/Content/Characters/RobotExpressive/SO_QuickJab.asset)	真实裁剪、变速及事件配置	迁移基准资产


结合前几轮已经审查过的 GaitCycle、ClipPlayback、MarkedClipPlayer 和 CharacterActionPlayer，可以确定：

我们不需要从零开始建设 ACD，而是需要完成现有 ACD 的职责重构与能力扩展。

当前实现中最关键的问题有五个。

问题	当前情况

素材与播放配置耦合	ACD 同时持有 Clip 和具体动作的 Duration、RateCurve
动画类型限制	当前 ACD 预览验证会拒绝循环动画
Marker 语义不足	只有动作进度和字符串名称
时间查询不完整	TimeMap 只能正向查询
步态配置重复	角色 GaitSample 自身持有 Clip 和足部标记


本期围绕这五项问题展开，而不进行无关功能重构。


---

二、确定施工后的目标架构

实线模块为本期建设或继承内容，虚线模块为未来 ADS 消费入口。本期不要求实现完整 AD。

这套架构需要确立三个核心概念。

概念	主要职责	生命周期

ACD	描述动画素材是什么	静态共享资产
AnimationPlan	描述本次应该怎样播放	解析后不可变数据
PlaybackInstance	描述这一次播放正在发生什么	单次运行实例


同一个 ACD 可以同时产生多个不同的 AnimationPlan，也可以被多个角色同时播放。

不能因为一个角色正在播放动画，就修改共享的 ACD 数据。


---

三、正式工作包与施工顺序

F02 与 F03 在核心数据契约明确之后可以并行。F05 应当在基础裁剪、时间映射及必要数据验证完成后实施。

所有工作包都应有独立的验收门槛，而不是等八个工作包全部完成后才第一次运行测试。


---

四、F00 · 工程审计与基准建立

4.1 开发目标

在正式修改任何代码前，Codex 必须确认最新工作区与此前研究快照之间的差异。

因为当前我们读取的是 GitHub 迁移快照，实际云端开发环境可能已经进一步迭代。

审计范围

审计对象	输出要求

Git Branch / Commit	当前实际施工基线
ACD 数据类型	所有字段、方法及序列化结构
ACD 消费者	所有调用位置与引用关系
现有 ACD 资产	GUID、配置、引用对象
ClipPlayback	播放、Seek、混合及资源释放
ActionClock	当前时间权威与外部输入能力
Marker 游标	时间域、边界和派发规则
GaitSample	角色配置及迁移影响
Editor 工具	已存在的预览和编辑能力
测试工程	EditMode、PlayMode、纯 C# 测试


4.2 必须建立迁移前的行为基准

建议使用现有 RobotExpressive 测试角色及 Punch、QuickJab、Idle、Walking、Running 素材。

需要记录：

基准项目	内容

动作采样	不同 ActionProgress 下的 ClipTime
Marker 行为	派发顺序、次数、触发时机
混合行为	动作进入、退出和替换
步态采样	左右脚触地相位
资产信息	关键 GUID 与序列化配置
测试结果	实际执行报告


**F00 验收门槛：**能够明确说明本次施工可能影响哪些现有功能，并拥有可用于迁移前后对照的真实行为记录。

如果发现最新工作区已经完成了某些功能，不应重复开发，而应重新评估对应工作包。


---

五、F01 · ACD 核心数据结构升级

5.1 确定最小数据模型

以下代码是目标契约示意，而不是要求直接覆盖现有源码。

public sealed class ActionClipDefinition
    : ScriptableObject
{
    [SerializeField]
    private int _schemaVersion;

    [SerializeField]
    private AnimationClip _clip;

    [SerializeField]
    private AnimationSegment _sourceRange;

    [SerializeField]
    private AnimationSemanticData _semantics;

    [SerializeField]
    private AnimationMarkerTrack[] _markerTracks;

    [SerializeField]
    private RigCompatibilityData _rigCompatibility;

    // Optional gait metadata added in F06.
}

核心字段采用明确的职责边界。

字段	设计要求

SchemaVersion	支持后续版本迁移
Clip	引用原始 Unity AnimationClip
SourceRange	描述素材有效区间
Semantics	描述素材用途，不决定 Gameplay
MarkerTracks	保存动画源时间语义
RigCompatibility	描述实际已知的骨架兼容信息


RigCompatibility 的本期实现应该尽量轻量。

不要求现在实现完整骨骼签名算法、跨骨架自动匹配或复杂 Avatar 数据库。

5.2 ACD 生命周期与合法性

ACD 作为通用素材定义，不应该因为引用了循环动画就被判定为无效。

但是某些使用模式仍然可以拒绝循环素材，或者明确要求非循环播放策略。

因此需要分离两类验证。

验证类型	示例

Asset Validation	Clip 是否存在、范围是否合法
Usage Validation	当前播放模式是否支持该 Clip


例如：

一个 Run 动画可以是合法的 ACD。

但如果某个战斗播放入口只支持有限非循环动作，那么它仍然可以拒绝不兼容的播放请求。

不能再把某一个消费者的使用限制当作整个 ACD 的全局资产限制。

5.3 资产兼容要求

当前真实 ACD 持有以下历史字段：

_clip
_duration
_from
_to
_rates
_markers

本期必须保留历史数据的读取能力。

不允许直接删除字段、重建所有资产、修改脚本 GUID，或者在没有行为验证的情况下重新解释 _markers。

优先采用兼容读取器和显式迁移工具。

**F01 策划交付：**策划能够创建攻击、待机、移动等不同用途的 ACD，不再受旧版非循环动作资产定位的限制。


---

六、F02 · PlaybackRequest 动画使用契约

6.1 建立独立播放请求

public sealed class AnimationPlaybackRequest
{
    public ActionClipDefinition Source;

    public SegmentOverride Range;

    public PlaybackTiming Timing;

    public PlaybackOptions Options;
}

其中：

public sealed class PlaybackTiming
{
    public TimingMode Mode;

    public double Duration;

    public RelativeRateCurve RateCurve;

    public double AbsoluteRate;
}

这几个字段并不是同时生效的。

TimingMode 必须决定哪个时间配置拥有权威。

6.2 本期只实现必要的两种时间模式

模式	含义

NaturalRate	依据片段长度及实际播放倍率推进
FitToDuration	在指定动作时长内完整播放有效片段


不提前实现 PhaseWarp、任意时间函数组合、倒放时间映射或者复杂循环控制器。

PlaybackRequest · 播放配置实验

- 自然倍率
- 指定时长 当前所选项不可用。

原始动画长度

s

> 滑块

当前值不可用。

范围： 0.5 至 3

步长： 0.1



有效片段比例

%

> 滑块

当前值不可用。

范围： 0.2 至 1

步长： 0.05




---

有效片段长度

s

实际播放时长

s

平均采样倍率

×

原始 ACD

不变

数学配置示例。指定时长模式下的平均倍率可以进一步通过相对速率曲线重新分布。

6.3 外部时间接入

正式 ADS 未来应该能够提供 ActionProgress，而不必让 KV 同时运行第二个逻辑动作时钟。

但本期不直接重构完整 ActionKineVanceBinding 生命周期。

应通过最小外部时间采样入口验证未来架构可行性，并保留已有独立播放模式。

**F02 策划交付：**同一 ACD 可以配置普通攻击、快刀、慢刀和不同播放时长的动画变体，无须复制源动画资产。


---

七、F03 · Marker 基础设施

7.1 数据结构

[Serializable]
public struct AnimationMarkerPoint
{
    public MarkerId Id;

    public string Semantic;

    public string DisplayName;

    public float SourceProgress;
}

[Serializable]
public struct AnimationMarkerWindow
{
    public MarkerId Id;

    public string Semantic;

    public float Start;

    public float End;

    public bool Wrap;
}

正式实现时还需要最小的数据版本和来源信息。

本期支持范围

能力	是否施工

稳定 MarkerId	是
语义字符串	是
自定义显示名称	是
MarkerPoint	是
MarkerWindow	是
跨循环 Window 查询	是
按 ID 查询	是
按语义查询多个结果	是
自动 Marker 提取	否
ADTL FollowMarker	否
完整混合事件仲裁	否


7.2 保留两类 Marker 的时间语义

Marker 类型	时间域

Legacy Action Marker	动作归一化时间
ACD Semantic Marker	原始素材归一化时间


旧版 ActionMarkerCursor 继续负责已存在的动作域事件跨越。

新版 ACD Marker 首先提供可靠的素材语义数据和查询能力。

不必在本期立即把两个游标全部合并成统一事件框架。

7.3 Marker 编辑案例

ACD_HeavySlash · 语义轨道示例

策划可以标记挥刀、支撑与收势语义，但这些轨道不会自动成为攻击判定或取消窗口。

**F03 策划交付：**能够独立标注动画的关键姿态及持续语义，为未来攻击窗口、脚步音效和装备演出提供统一素材数据。


---

八、F04 · TimeMap 正反向映射

这一工作包优先继承现有 ActionClipTimeMap。

其当前实现已经具有以下优势：

分段线性速率、积分面积归一化、有效区间端点精确映射，以及非法速率数据验证。

因此不应改用一套未经验证的全新曲线算法。

8.1 需要新增的数学能力

能力	处理方式

正向映射	保留现有实现
两级裁剪	统一解析最终素材区间
逆向映射	新增
零速率平台	返回时间区间
素材区间外查询	显式失败
非法数值	拒绝
端点查询	精确处理


8.2 逆向映射方案

建议第一版采用确定性的有界二分查询，结合已有积分表明确识别零速率平台。

不要求第一版就引入完整解析二次方程求根算法。

因为逆向查询主要服务于计划解析和编辑器，当前更重要的是正确性和可维护性。

未来经过性能分析，如果确实需要大量逆向查询，再优化为分段积分反解。

TimeMap 逆向查询 · 零速率区间

初始视觉停顿长度

%

> 滑块

当前值不可用。

范围： 0 至 0.6

步长： 0.05



目标素材片段进度

%

> 滑块

当前值不可用。

范围： 0 至 1

步长： 0.01



FirstArrival

%

LastExit

%

技术验收

对于合法且严格递增的映射，应验证：

\[
F^{-1}(F(u))\approx u
\]

对于存在平台区间的映射，应验证原始动作进度位于返回区间内，而不能强制要求逆映射返回唯一值。

此外需要测试重复累计面积、极端速率、浮点端点、裁剪范围和非法输入。

**F04 策划交付：**策划可以查询任意动画姿态经过裁剪和变速后，对应的动作时间是多少。

这是未来 ADTL 时间锚定的数学基础。


---

九、F05 · 最小 AnimationPlan

9.1 为什么需要解析计划？

如果每次动画采样都重新检查 ACD、裁剪区间、Marker、播放曲线，系统就会产生大量重复工作。

因此需要将静态配置解析成不可变的运行数据。

public sealed class AnimationPlan
{
    public AnimationClip Clip { get; }

    public ResolvedAnimationRange Range { get; }

    public ActionClipTimeMap TimeMap { get; }

    public ResolvedMarkerData Markers { get; }

    public ResolvedPlaybackOptions Options { get; }
}

这是有限动作播放计划的候选示意。

对于自然播放或步态相位采样，可以拥有不同的时间解析能力，不必强迫所有计划都创建 ActionClipTimeMap。

9.2 Resolver 的正式执行流程

flowchart TD
    A[ACD + PlaybackRequest] --> B[验证资产]
    B --> C[解析有效裁剪范围]
    C --> D[验证时间策略]
    D --> E[生成适用时间映射]
    E --> F[解析语义Marker]
    F --> G[生成不可变AnimationPlan]
    G --> H[现有KV Runtime]

如果配置解析失败，必须返回明确的诊断。

不能先停止当前动画，再发现新动画配置无效。

重要约束

AnimationPlan 本期不需要成为 ScriptableObject，不需要全局缓存管理器，也不需要依赖注入框架。

只要能实现统一解析、有效数据复用与运行状态隔离，就已经满足第一阶段要求。

**F05 策划交付：**播放配置错误可以在正式执行前被发现，而不是运行战斗时才出现姿态异常。


---

十、F06 · GaitData 迁移

本工作包只迁移现有步态能力，不立即开发高级 Foot IK 或新的 Locomotion 状态机。

10.1 现有结构与目标结构

现有角色配置

GaitSample


---

Speed

AnimationClip

LeftStrike

RightStrike

LeftToeOff

RightToeOff

目标角色配置

LocomotionSample


---

TargetSpeed

ACD Reference


---

触地、离地及支撑信息由 ACD 提供。

10.2 数据迁移规则

接触区间作为语义权威数据。

现有 GaitCycle 需要的四个标记，从对应接触数据解析得到，避免两套独立配置。

同时需要遵守：

情况	处理方式

普通循环 Walk / Run	使用有效 GaitData
Idle	不强制拥有步态周期
单次攻击	允许没有 GaitData
足部接触信息缺失	根据消费者要求报错或采用显式回退
裁剪后周期不完整	禁止继续假定原步态周期有效
相同 Clip 存在不同骨架分析	保留兼容范围及分析来源


10.3 正确性验收

迁移前后的 GaitCycle 应对同一逻辑相位产生等价的素材采样结果。

并且原有的 Idle / Walk / Run 混合、攻击接管及动作结束后的移动恢复行为不得退化。

Idle 与移动步态时钟分离所涉及的实际调度修改，应在审计后单独列出。如果当前工作区尚无独立时钟，则本期至少不能引入新的 Idle 冻结问题，完整修复可进入 Locomotion 专项。

**F06 策划交付：**新的角色移动配置能够直接引用 ACD，而不必再次填写同一段动画的左右脚接触时间。


---

十一、F07 · 第一阶段可视化编辑器

我建议现在建设功能完整的基础 Inspector，但暂时不要开发复杂的独立动画工作站。

现有 ActionClipDefinitionEditor 已经具有动画预览与进度滑块，可以在此基础上扩展。

KineVance · ACD Inspector

设计原型

Asset

ACD_Example

Source Length

1.50s

Schema

V2

- Source
- Markers
- Gait
- Preview 当前所选项不可用。


---

当前面板是施工设计原型，不连接 Unity，不会保存或修改真实资产。

编辑器功能白名单

面板	本期能力

Source	Clip 选择、素材信息、裁剪
Semantics	动画用途标记
Markers	时间点、区间、稳定身份编辑
Gait	足部接触数据人工标定
Preview	独立播放时长、速率曲线、姿态采样
Validation	错误、警告、兼容性提示


实际 Unity 编辑器还必须具备 Undo/Redo、正确的资产保存行为以及预览资源释放能力。

不建议本期实现复杂节点图、多角色同步预览、Motion Matching 数据库编辑器、自动 Root Motion 分析等功能。


---

十二、正式资产迁移方案

这是本期施工最容易引发历史功能退化的环节。

使用真实 SO_QuickJab 作为基准案例。

配置项	原始值

Duration	0.35s
Clip From	0.10
Clip To	0.65
RelativeRate	1 → 2
Marker	jab
Marker ActionProgress	0.50


迁移后的配置应该保留所有原有语义。

SO_QuickJab · 迁移基准

旧版混合配置

ActionClipDefinition

Clip + Range + Duration + Rates + Action Markers

素材定义


---

Clip Reference

Range 10%—65%

播放配置


---

Duration 0.35s

Rate 1 → 2

Action Marker 50%

第一阶段可以通过兼容适配器从旧字段构造 PlaybackRequest，而不是立即强制批量生成新的配置资产。

在没有 ADS 的情况下，不应该为了迁移 Duration 和 RateCurve 而创建大量临时 AD。

迁移验收数值

根据现有速率曲线，QuickJab 的动画位置应该满足：

\[
c(u)=0.1+0.55\frac{u+0.5u^2}{1.5}
\]

动作进度	动作作者时间	原始 Clip 进度

0%	0.0000s	10.00%
25%	0.0875s	20.31%
50%	0.1750s	32.92%
75%	0.2625s	47.81%
100%	0.3500s	65.00%


迁移前后应在约定浮点误差内保持这些采样结果。

jab 事件仍然在动作进度50%触发。

如果未来修改 RateCurve，旧动作域 jab 的触发时间仍然由动作进度决定，而不是自动跟随32.92%的素材位置。


---

十三、工程验收矩阵

KV-ACD Foundation · 验收矩阵

所有条目当前均未在本次施工中验证。

/18

[复制完整验收矩阵]


---

十四、策划向能力总结

DCS-F01 · Foundation 交付能力

第一阶段完成后，策划应当获得以下十项可以实际使用的制作能力。

能力	解决的实际问题

DC01 · 统一动画素材	不同系统重复保存 AnimationClip 配置
DC02 · 动画裁剪	素材存在多余前后摇或无效片段
DC03 · 动作节奏变体	修改快慢刀需要复制动画资产
DC04 · 精确姿态定位	难以确定挥刀、抓握等姿态的实际时间
DC05 · 动画语义标记	后续系统无法获取素材关键姿态
DC06 · 持续语义区间	无法表达支撑脚、挥刀和接触过程
DC07 · 基础走跑同步	多个动画的左右脚触地时机不同
DC08 · 多角色资产复用	每增加角色需要重复标定移动动画
DC09 · 配置错误诊断	制作问题只能进入游戏后发现
DC10 · 历史素材兼容	系统升级导致以前制作的动作失效


这些能力并不直接等同于完整战斗动作制作。

例如攻击伤害、取消窗口、装备切换、双人演出空间对齐，依然需要对应业务系统完成。

策划能力与后续系统建设关系

后续系统	可直接继承本期成果

ADS	ACD、播放契约、TimeMap、Marker
Locomotion V2	GaitData、素材语义、姿态采样
Motion System	ACD 分析入口、时间映射
Equipment	抓握、收纳等语义标记
Interaction	单个参与者的动画定义及时间控制
Motion Matching	统一素材身份、骨架兼容及分析入口



---

十五、可直接交付 Codex 的第一阶段开发指令

我建议第一次只让 Codex 执行 F00 审计任务，审计通过后，再按照本规范分批进入施工。

以下指令可以直接使用。

KV-ACD Foundation 开发专项

1. 项目目标

基于现有 KineVance 动画系统，执行 ACD Foundation 渐进式架构升级，建立统一的动画素材定义、播放请求、时间映射、动画语义和步态数据基础设施。

继承 ACD Architecture Baseline V1.1，不重新设计整个 KV Runtime。

2. 核心约束

- 沿用 ActionClipDefinition 正式类型名称。
- ACD 负责动画素材、有效区间、语义与分析数据。
- 未来 AD 持有动作 Duration、RateCurve 及 AnimationBinding。
- KV 独立播放不依赖完整 ADS。
- 不允许同一次 ADS 动作存在两个逻辑时间权威。
- 静态资产与运行实例分离。
- 保留现有 ClipPlayback、ActionClipTimeMap、GaitCycle 等已经实现的核心能力。
- 保留历史资产 GUID、序列化数据和实际播放语义。
- 不将旧动作域 Marker 自动解释为素材域 Marker。

3. 第一阶段施工工作包

- F00：实际工程审计与迁移前基准建立。
- F01：ACD 核心静态结构及兼容接口。
- F02：独立 PlaybackRequest 与时间策略契约。
- F03：MarkerPoint、MarkerWindow、稳定身份及查询。
- F04：两级裁剪、正向及逆向 TimeMap。
- F05：最小 AnimationPlan 与统一 Resolver。
- F06：现有 GaitData 迁移及 GaitCycle 适配。
- F07：基础 ACD Editor、迁移及最终验收。

4. 当前授权施工范围

本次仅执行 F00。

读取实际工作区、Git 分支及 Commit，检查已有 KV 实现、程序集依赖、所有 ACD 消费者、资产引用、步态配置、编辑器和现有测试。

核对工作区与历史 infra/kv-migration-snapshot 分支的差异。

如果发现现有实现已经包含上述功能，应记录实际情况，不得重复建设。

执行现有相关测试并记录真实结果。若环境无法执行测试，明确记录阻塞原因，不得伪造测试报告。

本阶段不得修改 Runtime 行为、现有资产配置或序列化结构。

5. 必须交付的审计成果

6. Current Architecture Audit
7. Existing Capability Inventory
8. ACD Consumer Dependency Map
9. Asset Migration Inventory
10. Baseline Test Report
11. Foundation Implementation Plan
12. Risk and Conflict Register
13. Design Capability Acceptance Matrix

每项结论必须区分已有实现、部分实现、缺失功能、待验证功能。

6. 禁止提前开发

完整 ADS、ADTL、PhaseWarp、Motion Matching、Motion Warping、Root Motion 分析工具链、Stride Warping、Foot Lock、完整 IK、双人演出、装备事务。

不得创建大量未使用的模块空壳，不得进行与当前工作包无关的重构。

完成 F00 后提交审计报告与 F01—F07 的实际影响范围，停止扩大施工，等待下一阶段授权。


---

十六、后续系统建设路线

ACD Foundation 完成之后，建议按照能力依赖进行专项开发。

为建议的能力建设主线。KCC、Motion 与 Locomotion 的基础接口及验证应按实际依赖提前并行推进，而非等到高级移动完成才开发。

十七、当前研究与施工进度

ACD 理论研究主线

7 / 12

58.3%


---

Foundation 施工工作包

0 / 8

0%


---

ACD-DEV-00 · 决议筛选

ACD-DEV-01 · 技术路线选型

ACD-DEV-02 · 施工规范设计

F00 · 实际工程审计

本轮限制与设计取舍： 已重新核查现有 ACD、TimeMap、Editor 及 QuickJab 实际资产，但没有访问最新云端工作区，也没有执行 Unity 测试或修改工程。本轮选择了最小不可变计划、两种基础时间模式、有界逆向查询、轻量 Inspector 和渐进式迁移方案；这些属于建议的正式施工约束，具体 API 与存储实现仍需通过 F00 确认。

至此，第一阶段 ACD 的决议、技术选型和施工规范已经形成闭环。

接下来建议分为两条路线：

**Codex 施工路线：**正式启动 F00，取得实际工程审计反馈。

**ChatGPT 研究路线：**继续 ACD-07 · Start、Stop、Pivot 与高级移动响应研究。

两者可以并行，不必等 KV 第一阶段全部完成，才继续研究后续高级动画能力。

思考了 34s

### ACD-07 · Start、Stop、Pivot 与高级移动响应研究

Locomotion Transition · Input Intent · Distance Matching · Directional Response

这一章是整个 ACD 研究中，与角色操作手感关系最密切的章节之一。

此前我们已经研究了动画时间、根运动、步态同步、支撑脚和步幅匹配。但这些技术主要解决角色已经处于某种运动状态时，如何正确播放动画。

本轮要进一步解决的是：

当玩家改变操作意图时，角色如何从当前运动状态自然、迅速地进入新的运动状态。

尤其是你此前对旧工程提出的几个问题：A/D 连续乱按导致疯狂摆头、走跑起停不自然、180°转身没有重量感，以及不同角色不一定具备 WalkStop、Pivot 等动画资源。

这些问题不能继续依靠单个 LocomotionProfile 加上一套固定的 CrossFade 参数解决。

ACD 专题研究进度 · 本轮目标

### 8 / 12

### 66.7%

ACD-00 — ACD-06

ACD-07 · 起停、Pivot 与移动响应

ACD-08 · GASP 与骨骼重定向

ACD-09 · 可视化编辑器

ACD-10 · Motion Matching

ACD-11 · 编译、缓存与验收

继承 R001—R192 及 V1.1 架构基线。本轮从 R193 开始提出新候选决议，不改变已确定的 Foundation 施工范围。

### 一、本轮策划问题盘点

| 编号  | 实际问题              | 研究技术                     |
| --- | ----------------- | ------------------------ |
| P01 | 一按移动键，角色直接从站立进入跑步 | Start Animation          |
| P02 | 松开按键，角色突然站直       | Stop Animation           |
| P03 | 奔跑时瞬间转身180°       | Moving Pivot             |
| P04 | 站立转身时脚底在地面旋转      | Turn In Place            |
| P05 | A/D 狂按导致角色疯狂摆头    | Input Intent Stability   |
| P06 | 转向动画播放过程中不能响应新输入  | Interruptible Transition |
| P07 | 急停动画与实际刹车距离不一致    | Distance Matching        |
| P08 | 当前支撑脚与选中的转身动画不匹配  | Foot-aware Selection     |
| P09 | 斜向移动切换存在腿部跳变      | Directional Blending     |
| P10 | 每个角色被迫拥有相同的移动动作   | Capability Profile       |
| P11 | 锁敌状态和自由移动状态转向逻辑混乱 | Facing Policy            |
| P12 | 高质量转向与操作响应相互冲突    | Response Budget          |

### 第二部分：现有 KV 实验与技术证据

### 二、目前我们的转向研究实际完成了什么？

本轮重新读取了 GitHub 中的三个文件：

[TurnResponse 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/TurnResponse/README.md?utm_source=chatgpt.com)、[MotionIntegration 实验报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Testing/MotionIntegration/README.md?utm_source=chatgpt.com) 和 [KV-MOVE 开发任务记录](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/kv-migration-snapshot/Docs/Tasks/KV-MOVE.md?utm_source=chatgpt.com)。

其中已经进行了瞬切、80ms、120ms、160ms 等不同方向混合策略的实验。

### 2.1 真实反向移动实验结果

### 前跑 → 后跑的姿态跳变

KV MOVE-06/07 · 30Hz 原地动画实验

瞬切

67.7cm

80ms

28.3cm

120ms

22.7cm

160ms

21.2cm

测量指标：左右脚踝相对骨盆的最大单帧位移，不是世界空间脚滑距离。

| 过渡时间  | 前→后姿态峰值 | 后→前姿态峰值 | T90 响应时间 |
| ----- | ------- | ------- | -------- |
| 瞬切    | 67.7cm  | 61.5cm  | 0ms      |
| 80ms  | 28.3cm  | 24.6cm  | 100ms    |
| 120ms | 22.7cm  | 23.5cm  | 133.3ms  |
| 160ms | 21.2cm  | 24.0cm  | 166.7ms  |

T90 指动画混合首次达到目标方向90%权重的采样时刻，不是输入延迟，也不是角色实际完成转向的时间。

当前实验说明：

80ms 和120ms 都值得作为方向混合候选参数。160ms 虽然在部分场景中进一步降低了姿态跳变，但响应速度开始超出原实验设定的预算。

建议保留120ms作为平滑优先的初始候选，80ms作为响应优先的对照，而不是把120ms写死为整个系统的统一默认值。

### 2.2 八方向动画混合实验

### 连续方向扫描中的姿态峰值

KV MOVE-11—15 · 同组30Hz实验

四向混合

15.80cm

八向硬切

50.41cm

八向相邻混合

17.33cm

八向硬切出现更大的姿态跳变；八向相邻混合更接近四向混合的连续性，同时能够利用原始斜向素材。

需要注意，八向混合不是在所有指标上都优于四向混合。

真正的价值是：

在保持相邻方向连续性的同时，能够更好地还原专门制作的斜向动画。

当前这些实验仍然没有验证真实世界空间位移、专用 Pivot 动画和玩家实机手感，因此不能直接宣称高级 Locomotion 已经完成。

### 第三部分：高级 Locomotion 的整体技术路线

### 三、参考 Lyra 与 GASP 的设计

本轮主要参考了 Epic 的三份官方技术资料。

| 技术资料                          | 值得我们学习的内容                                 |
| ----------------------------- | ----------------------------------------- |
| Lyra Animation                | 方向起步动画选择、Distance Matching、Stride Warping |
| Distance Matching             | 根据移动距离而非单纯时间驱动姿态                          |
| Game Animation Sample Project | 未来轨迹预测、动画选择、Pivot 连续性                     |

Lyra 在起步阶段使用距离匹配，进入稳定跑步阶段时逐渐结合步幅调整。GASP 则通过角色当前及预测运动状态检索动画，并且专门考虑 Pivot 动画被过早替换的问题。Epic Developer Community +2

这里有一个值得继承的思想：

起步、稳定移动、急停、转身不应该全部采用同一种动画推进策略。

示意运动序列，不代表所有 Pivot 都必须减速到零。

| 阶段                  | 推荐时间驱动方式               |
| ------------------- | ---------------------- |
| Idle                | 独立表现时钟                 |
| Start               | 时间驱动或距离匹配              |
| Walk / Run / Sprint | GaitPhase              |
| Stop                | 制动距离匹配                 |
| Pivot               | 分段时间或距离匹配              |
| Turn In Place       | 旋转进度匹配                 |
| Jump / Land         | 空中阶段或垂直距离匹配            |
| Combat Action       | ActionClock + TimeWarp |

这是未来高级 Locomotion 的基本设计路线。

### 第四部分：输入、移动与朝向解耦

### 四、为什么旧工程容易出现 A/D 狂按疯狂摆头？

最常见的原因是把输入方向直接作为角色朝向。

例如：

```csharp
Vector3 direction = GetInputDirection();

transform.forward = direction;
```

玩家快速交替按 A 和 D 时，输入方向会不断发生180°变化，角色朝向也会跟随不断反转。

即使增加旋转插值，也只是限制每次旋转的速度，不能从根本上解决输入意图反复变化的问题。

因此需要建立四种不同的方向数据。

| 数据                   | 含义         |
| -------------------- | ---------- |
| InputDirection       | 当前原始输入方向   |
| DesiredMoveDirection | 当前期望移动方向   |
| ActualMoveDirection  | KCC 实际运动方向 |
| DesiredFacing        | 角色希望面向的方向  |
| VisualFacing         | 当前模型实际表现朝向 |

其中后两项属于朝向控制，不能与移动方向直接画等号。

### 五、角色存在三种典型朝向策略

自由移动

主要面向移动方向。

锁敌移动

面向目标，同时允许侧移。

视角定向

朝向由视角或瞄准规则决定。

这三种策略需要不同的动画资源组织方式。

例如锁敌状态下，玩家按 A 和 D 是左右侧移，角色并不应该每次都转身180°。

### 正式研究方向：FacingPolicy

```csharp
public enum FacingPolicy
{
    OrientToMovement,
    FaceTarget,
    FaceCamera,
    ActionControlled
}
```

上述策略由 Locomotion、锁敌系统或 AD 决定。

KV 负责根据最终朝向与运动需求输出对应姿态。

FacingPolicy 不应该保存于 ACD。

### 六、A/D 狂按究竟应该怎样处理？

我不建议简单粗暴地将所有移动输入延迟100ms再执行。

因为这虽然能改善视觉抖动，却会直接损害角色响应。

更合理的方法是将输入消费、运动响应与表现决策分离。

原始输入

运动响应通道

即时消费输入

加速度、制动、移动方向

Motion / KCC

动画决策通道

稳定性判断

方向承诺、Pivot 资格、姿态过渡

Locomotion / KV

运动系统可以立即响应输入，但完整的转身演出需要满足额外条件。

例如一次反向输入持续了20ms，角色可以产生相应的减速或方向变化，却不一定需要启动完整的180° Pivot。

### 建议引入四种稳定机制

| 机制                  | 解决的问题           |
| ------------------- | --------------- |
| Dead Zone           | 摇杆微小噪声          |
| Hysteresis          | 方向在分类边界反复跳变     |
| Intent Confirmation | 极短反向输入反复触发转身演出  |
| Reentry Protection  | 已启动的转身动画被每帧重复重启 |

Intent Confirmation 应主要用于昂贵的表现切换，不应该无条件阻塞基础移动和战斗输入。

### 短反向输入实验台

假设初始向右移动，玩家短暂按下左移键后又恢复右移。

反向输入持续时间

40ms

完整 Pivot 意图确认时间

80ms

基础方向混合时间

120ms

基础方向峰值权重

### 33%

完整 Pivot 候选

### 暂不进入

简化的线性权重模型。真实 Pivot 还需要速度、支撑脚、转向角度及动作状态等条件。

这里最重要的不是80ms或120ms的具体数值，而是建立可配置、可验证的输入响应机制。

### 第五部分：Start 起步动画研究

### 七、什么是真正的起步动作？

起步不是 Idle 与 Run 之间的普通淡变。

高质量的起步动画通常包含重心转移、身体前倾、支撑脚发力、迈出第一步以及速度逐渐建立的过程。

对于 ACD 来说，一段起步动画应该能够描述：

| 素材语义              | 用途         |
| ----------------- | ---------- |
| StartDirection    | 起步方向       |
| InitialSpeed      | 起步初始速度     |
| ExitSpeed         | 结束时的运动速度   |
| FirstSupportFoot  | 初始支撑脚      |
| FirstStepFoot     | 首次迈步的脚     |
| AccelerationCurve | 速度建立过程     |
| RootTrajectory    | 起步运动轨迹     |
| LoopEntryMarker   | 可衔接循环移动的位置 |

这些是素材分析与标定信息。

真正的起步动画选择仍然由 Locomotion 决定。

### 八、起步动画资源如何选择？

不需要每一次起步都使用相同的 Start。

例如策划可以配置以下起步变体。

| 输入场景          | 优先选择                |
| ------------- | ------------------- |
| Idle 向前移动     | StartForward        |
| Idle 向左移动     | StartLeft           |
| Idle 向后移动     | StartBackward 或转向起步 |
| Walk 加速进入 Run | WalkToRun           |
| 停步过程中重新加速     | StopToRun 或允许中断     |
| Pivot 后半段     | 继续当前 Pivot 的加速阶段    |

最后一个场景尤其重要。

Pivot 的后半段与 Start 很相似，如果系统仅根据速度降低、重新加速就重新选择 Start 动画，很容易在每次转身之后产生多余的二次起步。

GASP 官方文档中也专门考虑了这一问题，避免 Motion Matching 把尚未完成的 Pivot 错误地替换为起步片段。Epic Developer Community

因此需要显式区分：

```text
真正从静止进入移动
        与
转身过程中重新建立速度
```

不能只依据当前速度是否接近零判断。

### 第六部分：Stop 与 Distance Matching

### 九、为什么急停动画不能只按照固定时间播放？

假设某段 RunStop 动画原本需要向前移动1.5米才能完成收步。

但是当前角色的实际制动距离只有0.5米。

如果仍然按照原始速度完整播放该动画，角色就可能表现为身体和双脚仍在向前收步，但实体已经停住。

反过来，如果实际制动距离为3米，而动画只表现出1.5米的收步运动，也可能出现脚滑。

因此需要让停止动画的采样位置与实际运动距离建立联系。

### 十、Distance Matching 的核心数学

对于停止动画，可以提取距离曲线：

D(c)=\\text{动画在采样位置 }c\\text{ 时距离停止点的剩余距离}

运行时根据实际或预测剩余制动距离 ，查询对应动画采样位置：

c=D^{-1}(d)

这与 ACD-03 的 TimeMap 逆向查询有相似之处。

不过 TimeMap 是根据动作时间查动画时间，Distance Matching 是根据空间距离查动画时间。

### 简化制动距离模型

如果当前速度为 ，恒定制动减速度为 ，那么：

d_{stop}=\\frac{v^2}{2a}

预计停止时间为：

t_{stop}=\\frac{v}{a}

真实游戏的制动模型可能还包含坡度、摩擦、加速度限制和碰撞，因此最终应复用 Motion/KCC 的运动预测，而不是由动画系统维护一套不一致的物理模型。

Epic 的 Distance Matching 官方技术路线同样利用距离曲线驱动起步、急停及 Pivot 等非循环运动动画。Epic Developer Community

### 十一、策划交互实验：制动距离与动画适配

### Stop Animation · 制动适配实验台

停止前移动速度

5.0m/s

制动减速度

12m/s²

动画原生收步距离

1.5m

预计实际制动距离

### 1.04m

预计制动时间

### 0.417s

素材原生距离

### 1.50m

距离适配比例

### 0.69×

处于示例中的候选适配范围，仍需检查实际姿态、脚滑及播放倍率。本实验使用恒定减速度模型，不是 Unity 实际运动模拟。适配比例只反映距离差异，不等同于 Distance Matching 的播放倍率。

### 十二、Distance Matching 并非万能

必须考虑以下边界问题。

| 情况          | 推荐处理              |
| ----------- | ----------------- |
| 距离超出素材范围    | 选择其他动画或回退，不无条件外推  |
| 距离曲线存在平台    | 明确首次到达或最后离开策略     |
| 动画先前进再后退    | 分阶段分析，不能使用唯一全局逆映射 |
| 实际制动距离突然改变  | 重新预测，限制不合理采样跳变    |
| 撞墙导致提前停止    | 进入合理停止或碰撞回退       |
| 角色重新按下移动键   | 允许打断 Stop         |
| 实体停止后仍需完成收势 | 切换至局部表现时间推进       |

最后一个问题尤其容易被忽略。

假如角色已经完全停止，剩余距离为零，Distance Matching 可能使动画一直停在某个距离为零的姿态。

但角色还需要完成收势、身体恢复以及进入 Idle。

因此正式实现可以拆成：

```text
Stop
├── Braking          距离驱动阶段
├── Settle           姿态恢复阶段
└── Idle Transition  待机交接阶段
```

不能让整个停止动画完全依赖移动距离。

### 第七部分：Pivot 与方向变化研究

### 十三、什么才是真正的 Pivot？

Pivot 并不等于角色朝向旋转。

一个角色正在向前奔跑，玩家突然输入反方向，角色需要改变原本的运动趋势，建立新的支撑和加速方向。

这类负重转向才是我们重点研究的 Moving Pivot。

需要将下面几种转向行为明确分离。

| 转向类型             | 主要特点          |
| ---------------- | ------------- |
| Steering         | 连续小角度调整运动方向   |
| Direction Change | 普通方向变化及动画混合   |
| Moving Pivot     | 移动中的明显负重换向    |
| Turn In Place    | 低速或静止时原地转身    |
| Strafe Reversal  | 保持面向，改变局部移动方向 |
| Action Turn      | 攻击、闪避等动作控制的转向 |

例如锁敌状态下从左移变为右移，可以产生 Strafe Reversal，未必需要角色身体朝向发生180°旋转。

### 十四、如何判断是否应该触发 Pivot？

不能仅通过：

```csharp
if (angle > 90)
    PlayPivot();
```

因为原地转向、低速后撤和高速反向移动，是完全不同的场景。

正确的判断至少应包含：

| 输入条件              | 判断内容              |
| ----------------- | ----------------- |
| Grounded          | 是否位于有效地面          |
| ActualSpeed       | 是否拥有足够运动速度        |
| TurnAngle         | 当前运动与目标运动夹角       |
| FacingPolicy      | 是否允许身体重新面向        |
| SupportFoot       | 当前支撑脚语义           |
| IntentStability   | 输入意图是否达到表现触发条件    |
| CurrentTransition | 是否已经处于起停或 Pivot 中 |
| ActionOwnership   | 是否被全身战斗动作接管       |
| Capability        | 当前角色是否拥有 Pivot 能力 |

### 有符号方向角

建议统一采用角色局部 XZ 平面方向定义，右侧为正 X，前方为正 Z。

对两个有效方向向量 ，可以利用：

\\theta=\\operatorname{atan2}
(a_zb_x-a_xb_z,\\ a_xb_x+a_zb_z)

获得有符号方向角。

绝对值用于判断转向幅度，符号用于判断左转还是右转。

当角度恰好为180°时，左右转向存在歧义，应结合支撑脚、上一转向方向或明确的角色策略决定，不能交给浮点误差随机选择。

零速度向量也不应该参与普通 Pivot 夹角计算，应进入静止转向分类。

### 十五、转向分类实验台

### Locomotion · 转向分类器

当前参考方向

目标输入方向

实际移动速度

4.5m/s

目标方向角度

150°

自由移动锁敌侧移

当前角色拥有 Pivot 动画能力

Pivot 角度阈值

110°

当前候选动画策略

### Moving Pivot

示例假设角色接地且未被战斗动作接管。速度和角度阈值是实验参数，不是正式冻结值。

这类分类器应当成为未来 Locomotion 决策系统的一个可测试模块，而不是直接写进动画播放器。

### 第八部分：支撑脚与转向素材选择

### 十六、同样是180°转身，为什么还需要多个动画？

因为角色接到反向输入时，可能处于不同的步态阶段。

左脚支撑候选

优先查找兼容当前左脚接触状态的 Pivot。

右脚支撑候选

优先查找兼容当前右脚接触状态的 Pivot。

如果当前角色正在右脚支撑，却直接切换到一段以完全不同腿部姿态开始的 Pivot，即使使用120ms CrossFade，也可能出现明显的腿部拖动。

因此专用转向动画选择应当考虑初始姿态兼容性。

### 建议 ACD 保存的 Pivot 分析信息

| 数据                | 用途          |
| ----------------- | ----------- |
| EntryVelocity     | 动画入口运动速度    |
| ExitVelocity      | 动画结束运动速度    |
| EntryFacing       | 初始身体方向      |
| ExitFacing        | 最终身体方向      |
| TravelTurnAngle   | 运动方向变化幅度    |
| FacingTurnAngle   | 身体朝向变化幅度    |
| EntrySupportState | 进入时的支撑状态    |
| ExitSupportState  | 离开时的支撑状态    |
| PivotPoint        | 转向关键时刻或候选区间 |
| RootTrajectory    | 完整根运动轨迹     |

其中 TravelTurnAngle 与 FacingTurnAngle 必须分离。

例如锁敌侧移反向，运动方向可能改变180°，但身体朝向变化接近零。

### 十七、规则选择器与 Motion Matching 的关系

第一阶段没有必要立即使用 Motion Matching 才能完成 Pivot。

可以先建设一个规则过滤和评分选择器。

```text
当前速度、方向、步态与支撑脚
                ↓
         过滤不合法动画
                ↓
    比较候选动画与当前状态差异
                ↓
         选择合适的 ACD
                ↓
          KV 姿态过渡
```

候选代价可以表达为：

C=w_\\theta E_\\theta+
w_v E_v+
w_p E_{pose}+
w_f E_{foot}+
w_t E_{trajectory}

不同误差项应进行尺度归一化。

| 误差项 | 含义            |
| --- | ------------- |
|     | 转向角度误差        |
|     | 入口速度误差        |
|     | 当前姿态与动画入口姿态误差 |
|     | 支撑脚兼容性代价      |
|     | 预测运动轨迹误差      |

第一版甚至可以只使用角度、速度和接触状态。

未来 ACD-10 再将完整姿态及轨迹特征纳入 Motion Matching 搜索。

这样早期规则选择器与后期 MM 可以共享分析数据，而不是完全推翻重做。

### 第九部分：转向过程的中断与重入

### 十八、Pivot 播放过程中，玩家再次改变方向怎么办？

不能采用两种极端策略。

一种是 Pivot 必须完整播放，期间完全不响应新输入。

另一种是任何方向变化都立即重新启动一段 Pivot。

第一种容易导致操作迟钝，第二种容易导致动画永远处于开头几帧。

建议将专用 Pivot 逻辑拆成三个可配置阶段。

阶段划分仅为示例。Commit 表示表现决策承诺区间，不表示必须锁定 Gameplay 输入。

| 阶段          | 新输入处理建议             |
| ----------- | ------------------- |
| Preparation | 允许重新选择或撤销转身         |
| Commit      | 优先维持当前转身连贯性，限制无意义重启 |
| Recovery    | 允许根据目标方向重新进入移动      |

这里需要特别强调：

Pivot 的 Commit 规则只应该约束普通移动表现选择。受击、死亡、闪避、技能等高优先级行为能否打断，仍由 Gameplay 和运动仲裁系统决定。

不要将普通 Pivot 做成一种默认不可打断的战斗硬直。

### 第十部分：角色移动能力模块化

### 十九、单一 LocomotionProfile 为什么不够？

你之前已经指出一个很关键的问题：不同实体不一定拥有相同的移动能力。

例如一个普通怪物可能只有 Idle、Walk、Run，没有 WalkStop 和 Pivot。

如果我们使用一个包含几十项必填动画的 LocomotionProfile，策划接入新角色时就会被迫填写大量不存在的资源。

建议采用职责分明的组合式配置。

LocomotionProfile

MovementCapabilities

角色允许使用哪些移动能力

GaitSet

Idle、Walk、Run、Sprint 等循环动画

StartSet

不同方向、速度与姿态的起步动画

StopSet

不同速度及支撑脚的停止动画

PivotSet

不同角度及入口状态的转向动画

FacingProfile

自由移动、锁敌、视角定向

TransitionPolicy

表现过渡、中断、重入及稳定规则

ResponseTuning

响应预算、旋转速度、阈值与迟滞

FallbackPolicy

专用素材缺失时的明确回退路径

逻辑模块划分，不要求每个模块都创建独立 ScriptableObject。

对于简单角色，可以使用一个精简配置；只有高级角色才需要完整的起停和转向集合。

### 二十、缺少专用动画时如何回退？

| 缺失能力          | 推荐回退             |
| ------------- | ---------------- |
| Start         | Idle → 循环移动的短过渡  |
| Stop          | 循环移动 → Idle      |
| 90° Pivot     | 普通方向调整或方向混合      |
| 180° Pivot    | 制动后换向，或经过验证的反向混合 |
| Turn In Place | 受限的程序化朝向调整       |
| 八向移动          | 四向相邻混合           |
| Sprint        | 保持最大可用步态，或禁用冲刺能力 |
| 特定支撑脚变体       | 选择经过兼容性验证的其他入口   |

镜像动画可以成为后续资源扩展手段，但必须验证骨架、武器持握、左右脚标记和根运动镜像，不能直接认为左转素材一定可以无条件生成右转素材。

缺少高级动画不应该导致整个角色无法移动。

只有当角色的玩法明确要求某项能力时，对应素材缺失才应成为阻塞性配置错误。

### 第十一部分：ACD 静态数据迭代

### 二十一、ACD 是否应该直接保存完整 Locomotion 规则？

不应该。

本轮继续遵守 V1.1 架构基线。

ACD 保存的是起停和转向素材的运动事实，而不是运行时选择策略。

```csharp
[Serializable]
public sealed class LocomotionTransitionAnalysis
{
    public TransitionSemantic Semantic;

    public EntryMotionData Entry;
    public ExitMotionData Exit;

    public RootTrajectoryData Trajectory;

    public DistanceCurveData DistanceCurve;

    public TurnAnalysisData Turn;

    public AnalysisProvenance Provenance;
}
```

例如：

```csharp
public enum TransitionSemantic
{
    Start,
    Stop,
    MovingPivot,
    TurnInPlace,
    GaitTransition
}
```

这里不应该使用单一枚举限制素材的全部可能用途。该枚举可以只是某次分析结果的主语义，素材仍允许具有多个语义标签。

### 字段职责确定

| 数据                | 所有者                |
| ----------------- | ------------------ |
| 动画实际起步速度          | ACD Analysis       |
| 动画实际停止距离          | ACD Analysis       |
| 原始根旋转与运动轨迹        | ACD Analysis       |
| 支撑脚接触区间           | ACD MarkerTracks   |
| 角色是否允许 Pivot      | LocomotionProfile  |
| 进入 Pivot 的速度和角度阈值 | LocomotionPolicy   |
| 输入稳定时间            | ResponseTuning     |
| 运行时当前转向阶段         | LocomotionInstance |
| 实际制动预测            | Motion / KCC       |
| 动画采样及混合           | KV                 |

ACD 未来的 TurnAnalysis 应引用已有 RootMotionAnalysis 和 FootContact 数据，避免重复保存相互矛盾的运动事实。

### 第十二部分：建议建立的运行时模块

### 二十二、Locomotion V2 应如何组织？

这部分不是要求现在让 KV 一次性实现，而是为未来独立 Locomotion 专项建立架构。

Input Intent

输入方向、摇杆强度、移动请求

Locomotion Context

速度、朝向、接地、支撑脚、当前动作

Intent & Facing Resolver

意图稳定、朝向策略、方向分类

Transition Selector

选择 Start、Loop、Stop、Pivot

Motion & Timing Solver

运动预测、时间或距离映射

KV Animation Player

执行采样、混合、姿态过渡

Motion / KCC Feedback

返回实际速度、位移、碰撞与接地状态，供下一阶段决策和当前姿态适配。

未来应该能够分别测试每一个模块。

例如不启动 PlayableGraph，就可以测试：

当前速度4m/s、输入反向150°、左脚支撑、角色具有 Pivot 能力时，选择器返回哪个动画候选。

这种纯逻辑测试对于 Codex 施工、单元测试以及未来联机系统都有价值。

### 第十三部分：策划向能力总结

### DCS-ACD07 · 高级移动响应与动作衔接能力

本轮研究完成后的目标，是让策划能够真正设计角色的移动风格，而不只是修改一个 MoveSpeed 参数。

Design Capability Summary

### 高级 Locomotion 制作能力

目标能力项

### 12

建设阶段

### 3

以下是待施工和验收的系统能力，不是现有 KV 的已实现功能。

| 能力编号  | 策划能力              | 解决的问题         |
| ----- | ----------------- | ------------- |
| DC-01 | 独立制作方向起步动画        | 角色直接从待机切入奔跑   |
| DC-02 | 制作不同速度的收步与急停      | 停止时姿态僵硬或脚滑    |
| DC-03 | 制作90°、135°、180°转身 | 高速移动时突然旋转     |
| DC-04 | 配置原地转身演出          | 站立转向时脚底打转     |
| DC-05 | 配置方向输入稳定策略        | A/D 狂按导致疯狂摆头  |
| DC-06 | 控制移动表现响应预算        | 动画太快突兀、太慢迟钝   |
| DC-07 | 制作基于支撑脚的转向        | 左右腿姿态衔接不自然    |
| DC-08 | 配置可中断起停与 Pivot    | 转向过程中角色失去控制   |
| DC-09 | 调整制动距离与收步表现       | 修改移速后停止动画失配   |
| DC-10 | 制作自由移动与锁敌移动       | 移动方向与身体朝向混乱   |
| DC-11 | 独立配置每个角色的移动能力     | 所有角色被迫使用同一模板  |
| DC-12 | 在缺少素材时维持合法移动      | 动画包不完整导致系统不可用 |

### 二十三、实际战斗策划制作案例

### 案例 A：轻型刺客

强调即时响应、灵活换向。

![Flow: Node-Based AI Canvas for 3D | 3D AI Flow](https://images.openai.com/static-rsc-4/MHEnEZT172oW0qg-VJVRNLfX3AHNsEIqSfWbGPqxww3iRatpjPLPAN3KfP-x8bO8XX78Iq_W5P9pN-2qW_0KtnWklUPO1SGGjhHXXhFjVCe1BuMtUmglEhtDOUnx0Y-7v8eCoBl6KNUlYb31H4-2rMTWE9qEAW6_V0To9lAxGAjjgt9T8n99UUQLZMGE77Z6?purpose=fullsize)

Agile Assassin

轻型、响应优先

支持快速起步、急停、侧闪以及较频繁的方向变化。

输入响应

95/100

加速能力

90/100

制动能力

90/100

转向承诺时间

25/100

### 案例 B：重甲战士

强调惯性、负重与制动过程。

!['Armored Knight with Greatsword' Poster, picture, metal print, paint by Kimora | Displate](https://images.openai.com/static-rsc-4/9dhRSlEV5xd0DDyKnJt47rdF4KCu94qrm76TPXETquC5HDjbtEti_tAXf3OGtgNSKBcN1ugAY02tPqo9WYGZ-hTESikbZOhmU9iZFgI5i2EtLcGH8Lul15TDjH4fi7kbTvkieLsE0OQNRbuA1yNtl4WNutTz6Wbk3uoLCxBfJSVtypmiWur2MqSHUQbVxaz3?purpose=fullsize)

Heavy Knight

重型、重量感优先

使用明显的起步发力、长制动距离和重型转身动作。

输入响应

65/100

加速能力

40/100

制动能力

45/100

转向承诺时间

80/100

上述评分只是风格示意。正式 Inspector 应提供具有实际物理或时间单位的参数。

| 可编辑参数    | 轻型刺客示例 | 重甲战士示例 |
| -------- | ------ | ------ |
| 最大跑速     | 5.5m/s | 3.5m/s |
| 加速度      | 20m/s² | 8m/s²  |
| 制动减速度    | 24m/s² | 8m/s²  |
| 方向混合时间   | 80ms   | 120ms  |
| 专用转向确认时间 | 40ms   | 100ms  |
| Pivot 能力 | 完整     | 受限     |
| 收步风格     | 短促     | 明显负重   |

这些不是最终手感推荐数值，仅用于说明系统应具备的配置维度。

通过这套系统，策划可以分别设计：

角色的移动能力、物理运动倾向、动画表现风格和操作响应。

而不必为刺客和重甲战士各编写一套完全不同的动画系统。

### 第十四部分：可视化编辑与诊断工具

### 二十四、未来应该提供什么样的 Locomotion Debugger？

高级 Locomotion 非常需要实时诊断。

当角色转向异常时，策划必须能够知道究竟是输入不稳定、速度不足、缺少动画、支撑脚不匹配，还是当前正在执行不能被普通移动替换的动作。

KineVance · Locomotion Debugger

概念原型

Entity

Player_Knight

State

MovingPivot

Selected ACD

ACD_RunPivot_L180

实际速度

### 4.2m/s

目标方向角

### -175°

当前步态相位

### 0.32

预测制动距离

### 0.84m

选择器判断

接地状态

Grounded

Pivot 能力

Supported

转向角度

Eligible

支撑脚兼容

Left Support

普通起步候选

Rejected: Existing Pivot

当前动作接管

None

动画权重

Previous Run

28

%

Pivot

72

%

假设运行时快照，非当前工程的实际监控数据。

正式调试器还应该记录：

当前决策原因、候选动画评分、被拒绝原因、阶段切换历史、姿态跳变、世界空间脚滑及输入响应时间。

这些信息对于调优的价值，可能比复杂的可视化节点图更高。

### 第十五部分：工程与策划验收

### 二十五、专项测试清单

ACD-07 · 策划验收矩阵

未来真实施工验收项目

### 0/14

LOCO-AT01 · 方向起步

从待机向不同方向移动，选择合法起步素材并完成循环衔接。

LOCO-AT02 · 自然急停

改变制动配置，停止动画与实际停止距离保持合理对应。

LOCO-AT03 · 高速反向

不同步态相位下执行180°换向，记录姿态、轨迹与脚滑。

LOCO-AT04 · 连续乱按

交替注入1、2、3帧及持续反向输入，检查重复Pivot和朝向抖动。

LOCO-AT05 · 响应预算

分别记录运动首次响应、表现首次响应、T90和最终方向建立时间。

LOCO-AT06 · 转向中断

Pivot准备、关键转向和恢复阶段能够按规则处理新输入。

LOCO-AT07 · 方向混合

四向和八向连续扫描，验证权重、相位和0°边界。

LOCO-AT08 · 素材缺失

移除Start、Stop和Pivot动画，角色仍可通过明确回退正常移动。

LOCO-AT09 · 锁敌移动

左右侧移及反向移动不错误触发身体180°转身。

LOCO-AT10 · 战斗接管

起停、Pivot期间触发攻击、闪避、受击，旧表现状态正确退出。

LOCO-AT11 · 碰撞适配

墙边、斜坡及台阶中检查实际运动反馈与动画适配。

LOCO-AT12 · 帧率对照

在30、60、120Hz重放按时间定义的同一输入序列。

LOCO-AT13 · Idle恢复

长时间停止后待机动画继续播放，重新起步不产生异常姿态。

LOCO-AT14 · 策划制作

无需修改C#，完成两种不同起停转向风格的角色配置。

复制验收清单

对于 A/D 狂按等场景，我建议同时保留真实键盘操作的视频验收。

因为一个纯数学指标无法完全说明角色是否好操作。

### 第十六部分：施工优先级与技术选型

### 二十六、本轮功能是否应该现在交给 KV 开发？

考虑到我们刚刚确定了 KV-ACD Foundation 的施工白名单，我建议本轮不扩大第一阶段施工范围。

但可以将高级 Locomotion 拆分为三个后续建设阶段。

| 阶段   | 建设内容                                   | 策划交付            |
| ---- | -------------------------------------- | --------------- |
| L-P0 | 方向输入契约、独立 Idle 时钟、四向与八向混合、FacingPolicy | 稳定的基础自由移动与锁敌侧移  |
| L-P1 | 输入稳定、Start/Stop/Pivot 素材集合、规则选择器、中断机制  | 高级起停、方向响应及角色差异化 |
| L-P2 | Distance Matching、轨迹预测、支撑脚选择、姿态适配      | 更自然的转向、制动与移动衔接  |

施工前应先复核现有 KV-MOVE 实验中已经建设的功能，尤其是九输入常驻图、独立待机时间和生命周期实验。

不能重复开发已有实验成果，也不能未经评审就将测试图直接复制成第二套正式动画播放器。

### 三种动画选择技术的最终取舍

| 技术路线                             | 采用时机         |
| -------------------------------- | ------------ |
| 规则选择 + BlendSpace                | 第一阶段正式实现     |
| Distance Matching + Pose Warping | 基础运动和素材分析稳定后 |
| Motion Matching                  | 大规模素材及特征检索专项 |

这样即使 Motion Matching 最终没有达到预期，我们仍然拥有一套完整可用的传统高级 Locomotion 系统。

### 第十七部分：本轮候选技术决议

本轮新增30项候选决议。状态为 Proposed，等待后续专项选型，不自动覆盖 ACD V1.1 已冻结的施工契约。

### ACD-R193—R202 · 起停转向与输入职责

| 编号   | 候选决议                                              |
| ---- | ------------------------------------------------- |
| R193 | 输入方向、期望运动、实际运动和朝向分离                               |
| R194 | FacingPolicy 由外部业务系统决定                            |
| R195 | 区分自由移动、锁敌移动与视角定向                                  |
| R196 | 输入消费与昂贵动画切换的确认机制分离                                |
| R197 | 支持方向分类迟滞及反向意图稳定机制                                 |
| R198 | 不以统一输入延迟解决视觉方向抖动                                  |
| R199 | 区分 Steering、Pivot、Turn In Place 与 Strafe Reversal |
| R200 | Pivot 资格综合速度、角度、支撑及当前状态                           |
| R201 | 零速度和180°方向歧义需要明确处理                                |
| R202 | 禁止正在执行的转向每帧无条件重新启动                                |

### ACD-R203—R212 · 动画素材与时间策略

| 编号   | 候选决议                            |
| ---- | ------------------------------- |
| R203 | ACD 支持可选起步与停止运动分析               |
| R204 | ACD 支持可选 TurnAnalysis           |
| R205 | 运动方向变化与身体旋转变化分别描述               |
| R206 | 起停素材记录入口及出口运动信息                 |
| R207 | Pivot 选择允许使用足部接触兼容性             |
| R208 | Distance Matching 使用明确距离曲线与映射范围 |
| R209 | 距离曲线非单调时采用分阶段解析                 |
| R210 | 停止后的姿态恢复允许独立时间推进                |
| R211 | 运动预测与实际 Motion/KCC 模型保持一致       |
| R212 | Pivot 后半段不自动判定为全新的 Start        |

### ACD-R213—R222 · 运行时、角色配置与验收

| 编号   | 候选决议                              |
| ---- | --------------------------------- |
| R213 | Locomotion 动画选择独立于 KV 播放器         |
| R214 | 角色按能力组织 Start、Stop、Pivot 动画集合     |
| R215 | 专用动画缺失时提供明确回退策略                   |
| R216 | 转向过程具有可配置中断和重入规则                  |
| R217 | 动画承诺区间不等于 Gameplay 输入锁定           |
| R218 | 优先建立确定性的规则选择器，再扩展 Motion Matching |
| R219 | 动画选择能够复用根运动、步态和轨迹分析               |
| R220 | 分别测量运动响应、表现响应与方向权重响应              |
| R221 | 建立 Locomotion 实时诊断与选择原因记录         |
| R222 | 角色移动风格差异化纳入策划独立操作验收               |

此前累计

### 192

本轮新增

### 30

累计研究编号

### 222

### 第十八部分：ACD 总体研究进度

ACD 研究章节

### 8 / 12

### 66.7%

ACD-00 · 系统导论

ACD-01 · 静态数据结构

ACD-02 · AD 与 ACD 解耦

ACD-03 · TimeWarp

ACD-04 · Marker 与 ADTL

ACD-05 · Root Motion 与三轴运动

ACD-06 · 步态与足部接触

ACD-07 · Start、Stop、Pivot

ACD-08 · GASP 与骨骼重定向

ACD-09 · ACD 可视化编辑器

ACD-10 · Motion Matching

ACD-11 · 编译、缓存与验收

### 下一轮 · ACD-08：GASP 动画资产与骨骼重定向工具链

下一轮我们将重点研究，如何把约1800个外部动画资源真正转化为我们能够使用的 ACD 动画素材库。

| 研究对象                     | 最终策划与生产能力          |
| ------------------------ | ------------------ |
| FBX 批量导入                 | 自动化处理大量动画          |
| Skeleton Mapping         | 解析源骨架与目标骨架映射       |
| Humanoid Retargeting     | 跨角色复用动作            |
| Root Motion Preservation | 保留原始根运动            |
| Animation Classification | 自动区分走跑、起停、Pivot、跳跃 |
| Semantic Extraction      | 批量提取动画语义           |
| Mirroring                | 生成经过验证的镜像变体        |
| Asset Quality Gate       | 识别骨架异常、脚滑、抽搐及无效素材  |
| ACD Generation           | 批量生成可用的动画定义资产      |
| Incremental Import       | 避免重复分析、覆盖人工配置      |
| Animation Library        | 建立可搜索、筛选和预览的动画资源库  |

本轮研究限制与设计取舍： 已实际读取 KV 的方向响应实验、MotionIntegration 报告和 MOVE 开发记录，并参考 Epic 官方 Lyra、Distance Matching、GASP 技术资料。没有运行新的 Unity 实验，也没有获得真实 Pivot 素材的测量结果。本文提出的转向分类阈值、角色参数、选择器评分、阶段划分均为候选设计。当前 Foundation 施工白名单保持不变。

本轮最重要的架构结论是：

KV 解决动画怎样播放，ACD 描述动画具有什么能力，Locomotion 决定此刻应该播放什么，Motion 与 KCC 决定角色实际上如何运动。

只有这四个方面相互配合，我们才能真正解决角色移动的操作手感、动画品质和策划生产效率问题。

思考了 59s

### KV-DBG-00 · 动画诊断、离线回放与实验档案系统

Animation Diagnostics · Runtime Trace · Offline Replay · Git Evidence Archive

我赞成将这一部分作为 KV 的独立基础设施来开发，而且优先级应该比较高。

因为现在云端开发已经能够通过 Unity 离线求值、渲染动画并生成视频。如果再建立一套与视频逐帧对应的运行时诊断数据，那么 AI 就不只是能够修改动画代码，还能够根据实际运行证据分析动画问题。

最终形成一条完整的研发闭环：

```mermaid
flowchart TD
    A[Codex 修改动画系统] --> B[Unity 执行标准实验]
    B --> C[采集 Runtime Trace]
    B --> D[离线动画渲染]
    C --> E[统一实验档案]
    D --> E
    E --> F[Git 版本存档]
    F --> G[人工与 AI 分析]
    G --> H[定位问题与提出改进]
    H --> A
```

这套系统不仅服务于 Locomotion，将来也可以用于攻击连招、受击、双人演出、装备动画和 Motion Matching。

### 一、当前视频的实际分析

![上传视频第12帧](sandbox:/mnt/data/kv_debug_frame.png)

视频显示第12/72帧

![上传视频第51帧](sandbox:/mnt/data/kv_debug_frame2.png)

视频显示第51/72帧

我实际读取了你上传的 MP4，并提取了两个时刻的画面。

| 视频属性 | 实际结果                   |
| ---- | ---------------------- |
| 分辨率  | 720 × 1080             |
| 帧率   | 30 FPS                 |
| 时长   | 2.4秒                   |
| 画面内容 | 前转后 · 左脚版 × K125 单手剑攻击 |
| 观察视角 | 侧视、正面斜视                |
| 技术标注 | KV 分层播放、头颈随移动          |
| 时间标识 | 当前帧 / 72               |

目前的视频其实已经具有很好的实验回放基础，尤其是双视角能够帮助我们观察腿部运动、上半身攻击和头颈朝向。

但从视频本身无法准确得知：

| 现象        | 缺失的诊断依据            |
| --------- | ------------------ |
| 腿部突然变化    | 当前步态相位、素材时间、过渡权重   |
| 上半身攻击姿态变化 | 攻击层权重、Mask、播放实例    |
| 头部是否跟随移动  | 头颈骨骼归属、实际混合结果      |
| 前后方向切换    | 原始输入、期望方向、实际速度     |
| 某一时刻发生硬切  | 切换原因、前后状态、Fade 进度  |
| 脚部是否滑动    | 实体真实位移、支撑标记、足部世界坐标 |
| 攻击是否正常结束  | Marker、完成回调、移动恢复记录 |

因此，当前视频可以用于观察动画结果，却还不足以独立解释动画结果产生的原因。

这就是本专项需要解决的问题。

### 二、现有 Git 实验体系已经具备哪些基础？

我重新检查了 KV 历史提交 `3b8f407` 中的实验档案。

| 实际档案           | 已具备的记录能力                   |
| -------------- | -------------------------- |
| UpperBodyLayer | 逐帧骨骼坐标、蒙皮采样、纯跑步与分层攻击对照     |
| HumanoidMasks  | 头颈、胸部旋转偏差、不同遮罩实验           |
| ContinuousMove | 方向输入、动画权重、步态相位、Marker      |
| Evaluation     | 求值次数、逐帧统计、Python 审计脚本、回归测试 |

尤其是 UpperBodyLayer，已经能够通过 Unity `BakeMesh` 获取实际蒙皮顶点，并使用外部渲染器生成离线视频。

ContinuousMove 也已经能够记录每次反向发生的具体采样帧。

说明我们不需要从零建设。

目前更缺少的是统一的诊断数据协议、视频帧索引协议和实验档案标准。

现在各个实验使用的 CSV、统计字段、渲染方式不完全一致。继续开发下去，Codex 每次都要为新实验重新设计采样和日志工具，容易形成大量重复代码。

### 第三部分：商业级动画系统如何处理 Debug？

### 三、值得参考的工业级工具

| 技术资料                     | 值得学习的能力             |
| ------------------------ | ------------------- |
| UE Animation Insights    | 动画实例、混合权重、运行时性能追踪   |
| UE Rewind Debugger       | Gameplay 录制及动画时间轴回溯 |
| Unity FrameTimingManager | 实际帧耗时及性能数据          |
| Unity Recorder           | 帧采集与视频时间控制          |

UE 的 Rewind Debugger 能够录制实际 Gameplay，并在结束后检查状态切换、动画变量及姿态混合。Animation Insights 则支持选择需要追踪的对象，以减少记录开销。Epic Developer Community +2

我认为 KV 可以进一步发挥自己的优势：不仅支持开发者实时调试，还要专门支持 AI 阅读的结构化动画实验档案。

### 第四部分：KV Debug 系统整体架构

### 四、四种输出共用一个数据来源

KV Runtime

真实播放、混合、时间、姿态与生命周期

KV Trace Collector

统一采样、事件捕获、数据快照

Debug HUD实时显示

Trace Recorder结构化数据记录

Offline Renderer离线动画及诊断视频

Trace Analyzer统计、回溯与异常分析

KV Evidence Archive

Git 存档、回归测试、人工复核、AI 分析

最重要的架构原则：

实时 Debug 面板、离线视频和日志必须读取同一份真实运行快照。

不能在 Runtime 中计算一次动画权重，又在视频渲染脚本里根据时间重新推算一次权重。

否则显示的数据可能看起来合理，却与真实运行结果不一致。

### 第五部分：预览视频应该显示哪些 Debug 信息？

### 五、手机竖屏 Debug HUD 设计

结合你上传的视频，我建议保留双视角设计，但增加顶部身份信息、底部诊断区域及时间轴。

以下是一个可交互的信息布局原型，使用虚构数据模拟当前前后反向与 K125 攻击实验。

KV DIAGNOSTIC PREVIEW

前后反向 × K125

Starter Armature · DEMO-001

Offline Sample

F031 / 072

1.000s

Base LayerBackward Run

Action LayerK125 Attack

Forward

0.000

Backward

1.000

Attack

1.000

展开当前帧详细信息独立界面设计原型。骨架、权重、攻击时间和事件数据均为假设，不是从上传视频反推的实际 Runtime 数据。

我认为最终每段视频应当提供两种版本：

| 视频版本               | 用途                    |
| ------------------ | --------------------- |
| Clean Preview      | 只看动画表现，适合求职、作品展示      |
| Diagnostic Preview | 带运行时数据，适合开发、测试和 AI 分析 |

两种视频可以从同一份采集数据生成，而不必重新执行两次动画实验。

### 六、Debug HUD 的信息分级

不是所有数据都应该同时显示在屏幕上。

| 模式             | 显示内容          |
| -------------- | ------------- |
| D0 · Clean     | 无调试信息         |
| D1 · Basic     | 状态、动画名称、速度、帧号 |
| D2 · Animation | 动画权重、时间、步态、过渡 |
| D3 · Motion    | 根轨迹、实体朝向、移动速度 |
| D4 · Pose      | 骨骼、接触、IK、姿态差异 |
| D5 · Full      | 完整诊断时间轴及关键事件  |

例如研究 Start → Run 衔接，重点显示 D2 和 D3。

研究头部随移动而不是攻击旋转，则启用 D4 中的头颈骨骼诊断。

视频画面只显示当前实验最有价值的信息，完整数据则保留在日志中。

### 第六部分：Debug Log 数据字典

### 七、哪些信息需要被完整记录？

我建议建立统一的 Trace Channel（追踪通道）体系。

每个通道可以独立启用。

| 通道          | 核心字段                      |
| ----------- | ------------------------- |
| Session     | 实验ID、角色ID、代码提交、环境         |
| Clock       | Tick、Frame、DeltaTime、各时间域 |
| Input       | 原始移动输入、锁敌、攻击请求            |
| Motion      | 请求速度、实际速度、位移、碰撞           |
| Locomotion  | 状态、步态、当前动画族               |
| Playback    | 实例ID、Clip、采样时间、速率         |
| Mixer       | 参数、样本、实际贡献权重              |
| Transition  | 源、目标、进度、持续时间              |
| Layer       | 层级、Mask、Override/Additive |
| Marker      | 语义事件、派发、抑制、去重             |
| RootMotion  | 原始、计划、实际位移及旋转             |
| Pose        | 关键骨骼位置、旋转、速度              |
| Contact     | 左右脚接触、支撑、锚点               |
| Selection   | 候选素材、评分、拒绝原因              |
| Evaluation  | 图求值次数、节点数、执行原因            |
| Performance | CPU、内存、GC、采样开销            |

其中部分能力尚未开发，例如高级 Foot Lock 和 Pose Search。

可以先确定通道名称，随着实际功能实现逐步增加字段，而不是生成虚假的诊断结果。

### 八、特别需要增加动画选择原因

例如：

```text
Run → Pivot
```

单纯记录状态变化是不够的。

最好进一步记录：

```text
Transition Requested
    From: Run
    To: Pivot180_L
    Reason: ReverseIntent
    ActualSpeed: 4.21 m/s
    DirectionDelta: 176.4 deg
    SupportFoot: Left
    SelectedEntry: 0.083 s
```

如果选择失败，也要记录明确的原因：

```text
Candidate Rejected
    Candidate: Pivot180_R
    Reason: EntryContactMismatch
```

这样未来 Codex 才能判断究竟是素材问题、参数问题、选择算法问题，还是动画播放问题。

这对于 MM 的候选搜索诊断同样重要。

### 第七部分：Debug Log 不应该只是 Debug.Log

### 九、将运行记录拆分成四种类型

| 数据类型        | 记录方式       | 示例             |
| ----------- | ---------- | -------------- |
| Snapshot    | 按采样时刻记录    | 当前权重、ClipTime  |
| Event       | 状态发生变化时记录  | 动作开始、Marker、取消 |
| Metric      | 定时或实验结束时统计 | 最大脚滑、节点数       |
| Pose Sample | 按需记录骨骼数据   | 关节位置、四元数       |

如果每个角色每帧调用几十次 `Debug.Log()`，既会污染 Unity Console，又可能干扰性能测试。

因此我建议：

Unity Console 用来报告错误，KV Trace 用来记录事实。

例如 Console 只显示：

```text
[KV][Warning] Invalid pose history.
[KV][Error] Playback handle no longer valid.
[KV][Capture] Experiment completed.
```

而真正完整的逐帧数据应由独立 Recorder 输出至结构化文件。

### 十、日志格式选型

| 格式       | 适合用途               |
| -------- | ------------------ |
| Markdown | 实验报告、人工阅读          |
| JSON     | Manifest、实验配置、汇总指标 |
| JSONL    | 运行时事件、逐帧结构化记录      |
| CSV      | 数值统计、骨骼轨迹、绘制曲线     |
| Binary   | 高频完整骨架、蒙皮顶点        |
| MP4      | 动画回放与人工验收          |

我推荐第一版以 JSONL + CSV + JSON + MP4 为标准。

Python、C# 和 AI 都可以方便地读取这些格式。

不要过早开发完全自定义的二进制日志协议。

### 第八部分：最重要的逐帧对应协议

### 十一、视频帧号不等于 Unity Runtime 帧号

这应该成为整个专项最核心的技术决议。

KV 当前可能存在：

* Unity 渲染帧。

* FixedUpdate 物理步。

* KV 逻辑 Tick。

* PlayableGraph 求值。

* 离线姿态采样。

* 最终编码视频帧。

它们并不总是一一对应。

例如一次 Unity 更新中可能执行三次 `Evaluate(0)`；离线视频也可能重复某一采样帧，以实现慢动作或定格展示。

如果单纯通过视频播放时间去推算 Runtime 的 FrameCount，就很容易发生错误。

因此必须定义独立标识。

| ID            | 含义          |
| ------------- | ----------- |
| RunId         | 一次实际实验执行    |
| ActorId       | 当前动画角色      |
| TickId        | 逻辑更新序号      |
| PhysicsStepId | 物理更新序号      |
| EvaluationId  | 动画图求值序号     |
| PoseSampleId  | 已采集的有效姿态快照  |
| VideoFrameId  | 编码视频中的显示帧序号 |
| PlaybackId    | 一次独立动画播放实例  |

不同 Actor、Run 之间的 ID 不能直接混用。

其中视频与日志最重要的关联键是：

(\\text{RunId},\\text{ActorId},\\text{PoseSampleId})

### 十二、建立 FrameMap.csv

举个例子。

假设原始动画采样频率为30Hz，离线视频采用15FPS进行半速播放。

| VideoFrame | VideoPTS(s) | PoseSample | SimTime(s) | EvaluationId |
| ---------- | ----------- | ---------- | ---------- | ------------ |
| 0          | 0.000       | 0          | 0.000      | 1            |
| 1          | 0.067       | 1          | 0.033      | 3            |
| 2          | 0.133       | 2          | 0.067      | 5            |
| 3          | 0.200       | 3          | 0.100      | 7            |
| 4          | 0.267       | 4          | 0.133      | 9            |

这是演示数据。

以后即使视频进行半速、定格、剪辑或者多个视角拼接，也能够根据 FrameMap 找到原始采样记录。

如果一个视频画面包含多个实验角色，FrameMap 还需要增加 ViewId、ActorId 和 VariantId，明确每个画面区域对应的姿态来源。

### 交互实验：视频与真实采样时间

### KV Frame Synchronization Lab

动画采样频率

30 Hz60 Hz120 Hz

视频播放帧率

15 FPS30 FPS60 FPS

视频帧索引

35

视频播放时间

### 2.333s

原始采样时间

### 1.167s

对应采样索引

### 35

相对播放速度

### 0.50×

假设每个源采样依次编码为一个视频帧，无丢帧、重复帧和插值。正式视频应记录实际映射及显示时间戳，而非只依赖公式。

### 第九部分：实际日志内容设计

### 十三、一次动画采样记录

建议 `frames.jsonl` 中每一行都是一个独立采样快照。

下面是一个展开显示的示例：

```json
{
  "runId": "KVDBG-001-R01",
  "actorId": "Player01",
  "poseSampleId": 30,
  "tickId": 30,
  "evaluationId": 61,
  "simulationTime": 1.0,
  "deltaTime": 0.033333333,
  "captureMode": "OfflineEvaluation",
  "input": {
    "desiredDirectionDeg": 180.0,
    "requestedSpeed": 4.0
  },
  "motion": {
    "isSimulated": false,
    "actualVelocity": null
  },
  "locomotion": {
    "family": "Cycle",
    "gaitPhase": 0.25
  },
  "playbacks": [
    {
      "id": 7,
      "clip": "Run_Forward",
      "sourceSeconds": 0.31,
      "weight": 0.35
    },
    {
      "id": 8,
      "clip": "Run_Backward",
      "sourceSeconds": 0.42,
      "weight": 0.65
    }
  ],
  "actionLayer": {
    "playbackId": 12,
    "clip": "K125",
    "sourceSeconds": 0.52,
    "weight": 1.0,
    "mask": "UpperBody"
  }
}
```

这个数据设计有一个特别重要的细节：

如果当前实验只是原地采样，`actualVelocity` 应为 `null`，并标明没有执行真实角色运动。

不能把提供给 Mixer 的4m/s输入直接记录成角色的实际移动速度。

此前 KV 的很多历史实验都存在这种需要区分的情况。

### 十四、一次状态切换事件

`events.jsonl`：

```json
{
  "eventId": 18,
  "runId": "KVDBG-001-R01",
  "actorId": "Player01",
  "tickId": 26,
  "sequenceInTick": 3,
  "simulationTime": 0.866666667,
  "type": "TransitionBegin",
  "fromPlaybackId": 7,
  "toPlaybackId": 8,
  "reason": "DirectionReversal",
  "durationSeconds": 0.12
}
```

同一 Tick 内可能依次发生攻击结束、回调接招、移动恢复等多个事件。

因此需要 `sequenceInTick`，保留真实事件顺序。

这样就能发现一些特别隐蔽的生命周期问题，例如旧动作结束时错误清理了刚刚启动的新动作。

### 十五、完整事件分类

| 事件                    | 记录用途      |
| --------------------- | --------- |
| PlaybackCreated       | 创建新播放实例   |
| PlaybackReplaced      | 同一或不同素材重播 |
| PlaybackCancelled     | 动作取消      |
| PlaybackCompleted     | 自然完成      |
| TransitionBegin       | 开始过渡      |
| TransitionInterrupted | 过渡被打断     |
| TransitionEnd         | 过渡结束      |
| MarkerCrossed         | 跨过动画标记    |
| MarkerDispatched      | 实际交付标记    |
| MarkerSuppressed      | 标记被抑制及原因  |
| LayerOwnershipChanged | 身体区域控制权变化 |
| PoseEvaluationSkipped | 跳过姿态求值及原因 |
| PoseHistoryReset      | 历史姿态数据失效  |
| ContactAcquired       | 建立足部约束    |
| ContactReleased       | 解除足部约束    |
| CandidateRejected     | 候选素材未被选用  |

其中最后几个高级事件属于未来扩展。

### 第十部分：骨骼级 Debug

### 十六、不能每次都记录完整蒙皮网格

对于目前的高级动画开发，我建议默认记录核心骨骼。

攻击与朝向

重心与运动

步态与足部

例如当前 K125 实验可以重点记录：

| 骨骼            | 诊断价值        |
| ------------- | ----------- |
| Head / Neck   | 头颈是否异常甩动    |
| Chest / Spine | 攻击发力是否保留    |
| Hands         | 攻击姿态是否正确    |
| Pelvis        | 移动与重心连续性    |
| Knees         | 反向时是否发生关节突变 |
| Feet / Toes   | 步态连续性与接触    |
| Weapon        | 武器实际位置与旋转   |

每个骨骼需要明确记录空间：

* 骨骼局部空间。

* 角色参考空间。

* 世界空间。

* 必要时支撑物局部空间。

这样不会将脚踝相对骨盆变化与真实世界空间脚滑混为一谈。

### 第十一部分：离线回放与实机录制的区别

### 十七、建议支持三种录制方式

| 模式                    | 特点               |
| --------------------- | ---------------- |
| Offline Evaluation    | 固定采样步长、动画离线求值    |
| Runtime Capture       | 实际运行 Unity 游戏时采集 |
| Recorded Input Replay | 重新执行此前记录的输入序列    |

其中还有一个需要特别区分的问题。

数据回放与重新模拟不是同一种回放。

| 回放方式              | 实际行为                   |
| ----------------- | ---------------------- |
| Pose Replay       | 读取已经采集的姿态，重新生成画面       |
| Simulation Replay | 根据输入重新运行 KV、Motion、KCC |

Pose Replay 可以让我们准确检查历史记录中的姿态结果。

Simulation Replay 可以用于验证修改代码后的行为是否改善，但受到物理状态、浮点计算、平台、执行顺序等因素影响，不保证自然产生完全相同的结果。

因此应当同时保存原始输入、实际运行输出和运行环境。

### 十八、采集时点必须准确

```mermaid
flowchart TD
    A[Input Sample] --> B[Motion / Physics]
    B --> C[KV Playback Update]
    C --> D[PlayableGraph Evaluation]
    D --> E[Pose Processors / IK]
    E --> F[Final Pose Capture]
    F --> G[Snapshot Commit]
    G --> H[Offline Render / Runtime Capture]
```

实际接入时还需要根据项目真实的 PlayerLoop 和动画执行顺序确定采样点。

不能想当然地认为在任意 `LateUpdate()` 中记录的数据，一定对应最终渲染姿态。

Unity 的 Recorder 和 FrameTimingManager 可以帮助进行视频及性能采集，但性能数据本身可能延迟返回，也不应直接与读取它的当前帧强行绑定。5.1.0-pre.1 +2

### 第十二部分：Git 存档规范

### 十九、每次实验建立一个不可变档案

建议沿用现有 `Docs/Testing`，增加统一的 KV 实验档案目录，而不是立即迁移所有旧实验。

```text
Docs/Testing/KV/
├── index.jsonl
├── schemas/
│   ├── manifest.schema.json
│   ├── frame.schema.json
│   └── event.schema.json
│
└── KVDBG-001-ReversalAttack/
    ├── README.md
    ├── scenario.json
    ├── run-001/
    │   ├── manifest.json
    │   ├── trace/
    │   │   ├── frames.jsonl
    │   │   ├── events.jsonl
    │   │   ├── inputs.csv
    │   │   └── bones.csv
    │   ├── media/
    │   │   ├── diagnostic.mp4
    │   │   ├── clean.mp4
    │   │   └── frame_map.csv
    │   ├── metrics.json
    │   ├── tests/
    │   │   ├── PlayMode.xml
    │   │   ├── EditMode.xml
    │   │   └── Editor.txt
    │   └── SHA256SUMS
    │
    ├── run-002/
    ├── compare.json
    └── audit.py
```

这样一次实验可以拥有多个运行版本。

例如：

| Run     | 实验方案            |
| ------- | --------------- |
| Run-001 | 旧版瞬切            |
| Run-002 | 80ms CrossFade  |
| Run-003 | 120ms CrossFade |
| Run-004 | 语义步态同步          |
| Run-005 | Pose Matching   |
| Run-006 | Inertialization |

历史记录不覆盖，新结果不断追加。

这样未来回归时可以重新比较此前任何一次运行。

### 二十、Manifest 是整个实验的身份证

`manifest.json` 应该至少保存以下信息。

| 字段                | 作用                 |
| ----------------- | ------------------ |
| ExperimentId      | 实验问题的唯一标识          |
| RunId             | 本次运行的唯一标识          |
| SchemaVersion     | 数据格式版本             |
| SourceCommit      | 实际执行代码的 Git Commit |
| WorkingTreeDirty  | 是否有未提交修改           |
| UnityVersion      | 精确引擎版本             |
| BuildTarget       | 实际运行平台             |
| Scene / Character | 测试场景、角色及骨架         |
| AssetManifestHash | 输入素材集合版本           |
| ScenarioHash      | 输入序列版本             |
| CaptureProfile    | 启用的诊断通道            |
| CaptureMode       | 离线或实机              |
| SampleRate        | 采样频率               |
| RendererVersion   | 离线渲染工具版本           |
| Result            | 实际测试状态             |

特别注意：执行实验的源码提交与保存实验档案的 Git 提交是两个不同概念。

需要记录真正执行的源码版本，而不是等实验完成后随便取最新的 Commit。

如果工作区存在未提交修改，也要明确记录，必要时保存经过检查的差异补丁，否则无法可靠复现。

### 第十三部分：如何防止 Git 越来越大？

### 二十一、制定分级存档策略

我赞成把每次实验的结构化 Debug Log 存档在 Git 中，但不建议无条件上传所有完整姿态和蒙皮数据。

### KV 骨骼采样数据容量估算

实验时长

10s

采样频率

30 Hz60 Hz120 Hz

每角色记录骨骼数

60

角色数量

1

单次原始数据容量

### 0.96 MiB

累计100次实验

### 96.1 MiB

只计算每根骨骼的 Vector3 位置与 Quaternion 旋转，共7个Float32。不包含JSON文本开销、索引、缩放、事件、网格及视频。

建议分为四个记录等级。

| 等级  | 内容               | 存储建议             |
| --- | ---------------- | ---------------- |
| A   | Manifest、事件、核心统计 | 普通 Git，长期保留      |
| B   | 逐帧播放及关键骨骼 CSV    | 普通 Git 或压缩存档     |
| C   | MP4、完整骨架采样       | Git LFS 或独立版本化存储 |
| D   | 完整逐帧蒙皮顶点         | 按需保存，独立大文件存储     |

GitHub 普通 Git 会阻止超过100MiB的单个文件上传，而 Git LFS 也存在存储及流量成本。GitHub Docs +2

此外，当前 KV 的 `ContinuousMove` 历史报告明确规定私有输入、UV 和逐帧几何不得推送。

因此，即使 Git 仓库是私有的，也应该继续遵守既有素材授权和数据准入规则。不能因为建立了 Debug 档案系统，就自动放开所有原始模型和动画数据的上传限制。

### 第十四部分：建立真正的 AI 动画分析能力

### 二十二、让 Codex 不必完整观看每段视频

我建议为每次实验自动生成一个 `metrics.json`。

例如：

```json
{
  "maxPoseDiscontinuity": {
    "bone": "LeftFoot",
    "sampleId": 26,
    "positionDeltaMetres": 0.22
  },
  "maxHeadAngularDelta": {
    "sampleId": 31,
    "degrees": 12.8
  },
  "unexpectedPlaybackRestarts": 0,
  "duplicateMarkers": 0,
  "peakGraphNodeCount": 9,
  "manualVisualReview": "Pending"
}
```

以上是示例指标。

AI 可以先读取汇总结果，再按异常帧索引查询原始数据，并提取对应视频截图。

自动异常定位 · 候选报告

| 异常位置 | Sample 26         |
| ---- | ----------------- |
| 关联事件 | DirectionReversal |
| 关联数据 | frames.jsonl      |
| 建议复核 | Sample 23–30      |

模拟异常分析，不是上传视频的实际测量结果。

自动生成报告时应该区分：

| 证据等级            | 含义          |
| --------------- | ----------- |
| Measured        | 实际运行测量      |
| Derived         | 从原始测量计算     |
| Estimated       | 根据规则估计      |
| Inferred        | AI 对可能原因的推断 |
| Manual Verified | 人工观察确认      |

AI 不能因为第26帧出现腿部突变，就自动断言原因是 Foot Lock 失效。

它应该先检查当时的状态变化、权重、动画时间、接触数据，再提出可能原因。

### 第十五部分：正式开发路线

### 二十三、建立 KV-DBG 独立研究主线

| 章节     | 研究内容                    |
| ------ | ----------------------- |
| DBG-00 | 系统导论与诊断档案               |
| DBG-01 | Debug Channel 与字段字典     |
| DBG-02 | Clock、Frame、Tick 与采样同步  |
| DBG-03 | Runtime Trace Collector |
| DBG-04 | Debug HUD 与离线视频渲染       |
| DBG-05 | 骨骼姿态采样及异常检测             |
| DBG-06 | Git 实验档案与自动审计           |
| DBG-07 | Runtime Rewind 与输入回放    |
| DBG-08 | 性能开销与多人采样               |
| DBG-09 | AI 自动分析与回归实验            |

我建议优先完成 DBG-01 至 DBG-06 的最小闭环，不必等待整套 Runtime Rewind Debugger 完成。

### 二十四、第一批可以交给 Codex 的任务

DBG-T01 · 盘点现有导出器

收集当前CSV、几何导出、离线渲染及审计脚本，找出重复实现。

DBG-T02 · 统一实验身份

建立RunId、PoseSampleId、PlaybackId及Manifest。

DBG-T03 · 基础Trace

记录时间、播放实例、素材时间、权重、层级和事件。

DBG-T04 · 帧映射

建立FrameMap，确保视频与实际采样逐帧对应。

DBG-T05 · 诊断渲染

在现有竖屏双视角视频中加入真实运行数据。

DBG-T06 · 实验档案

输出日志、视频、统计、测试结果和文件校验。

DBG-T07 · 回归验证

复用K125前后反向案例，比较启用和关闭诊断时的实际动画结果。

其中第一批最重要的验收条件：

任意选择诊断视频中的一帧，都能够准确查询该帧对应的动画素材、采样时间、混合权重、攻击层、Marker 和最终姿态数据。

同时开启诊断不能改变原有动画生命周期、事件派发及姿态结果。

### 第十六部分：策划向能力总结

### DCS-DBG00 · 动画诊断与实验管理能力

| 编号   | 制作与诊断能力             |
| ---- | ------------------- |
| DC01 | 实时查看角色当前播放的动画       |
| DC02 | 检查每个动画实例的真实采样时间     |
| DC03 | 查看 Mixer 权重与过渡过程    |
| DC04 | 检查上半身、下半身及头颈控制权     |
| DC05 | 定位任意视频帧对应的运行数据      |
| DC06 | 对比不同动画处理算法          |
| DC07 | 自动标记可能发生姿态突变的采样点    |
| DC08 | 检查 Marker、动作取消及回调顺序 |
| DC09 | 保存和复现玩家输入序列         |
| DC10 | 对比代码修改前后的动画表现       |
| DC11 | 将每次实验作为独立版本长期存档     |
| DC12 | 让 AI 根据真实数据定位动画问题   |

### 第十七部分：本轮新增候选技术决议

| 编号       | 候选决议                                 |
| -------- | ------------------------------------ |
| DBG-R001 | KV 建立独立的结构化诊断基础设施                    |
| DBG-R002 | 诊断系统不拥有动画播放权威                        |
| DBG-R003 | HUD、日志及离线视频使用统一快照来源                  |
| DBG-R004 | 按 Trace Channel 配置记录范围               |
| DBG-R005 | 区分 Snapshot、Event、Metric、Pose Sample |
| DBG-R006 | Unity Console 与结构化 Trace 分离          |
| DBG-R007 | 每次实验拥有唯一 RunId                       |
| DBG-R008 | 区分逻辑 Tick、渲染帧、求值及姿态采样                |
| DBG-R009 | 视频建立独立 FrameMap                      |
| DBG-R010 | 同一 Tick 内保留真实事件顺序                    |
| DBG-R011 | 区分动画速度输入与实际运动速度                      |
| DBG-R012 | 区分离线求值、实机录制与重新模拟                     |
| DBG-R013 | 骨骼数据具有明确参考空间                         |
| DBG-R014 | Manifest 记录实际执行源码与环境                 |
| DBG-R015 | 实验记录原则上追加而非覆盖                        |
| DBG-R016 | 大文件及私有资源采用独立准入策略                     |
| DBG-R017 | 诊断数据支持自动异常定位                         |
| DBG-R018 | 区分实测、估计及 AI 推断                       |
| DBG-R019 | 诊断功能不得改变正常动画语义                       |
| DBG-R020 | 每次开发实验能够通过 Git 档案追溯                  |

全部暂定为 Proposed，不代表已授权修改云端工程。

\*\*本轮研究边界：\*\*实际检查了上传的2.4秒视频、四组 Git 历史实验相关资料，以及 UE、Unity、GitHub 的公开技术文档。未取得该视频对应的原始 Runtime 日志，也未确认其精确源码提交，因此不能反推出实际权重和播放时间。上述 HUD、JSON 格式、目录结构及任务编号均为独立候选设计。本轮没有修改 Git 仓库或执行新的 Unity 实验。

### 最终目标

我希望 KV 最终做到，未来你只需要向 AI 提出：

> 分析 KVDBG-018 的第26帧至第35帧，为什么角色从 Stop 重新进入 Run 时左脚突然跳变？对比上一版本的姿态和播放数据。

AI 就能够直接读取 Git 中的实验档案，定位对应画面、真实运行日志、素材版本与代码提交，找出有证据支持的问题，并在下一轮开发中进行针对性验证。

这会让 KV 不只是拥有一个高级动画 Runtime，还拥有一套持续提升动画品质的工程研究基础设施。

思考了 43s

### ACD-08 · 动画资产导入、骨骼重定向与自动化生产工具链

Animation Asset Pipeline · FBX Import · Skeleton Retargeting · Animation Baking · Asset Validation

ACD 主线研究进度 · 本章完成后

### 9 / 12

### 75%

继承 ACD-R001—R222，本轮从 R223 开始。

LMX · 高级 Locomotion

12/12 研究完成，等待工程决议收敛。

KV-DBG · 动画诊断与实验档案

完成系统导论，保留研究入口。

KV-ELS · 可见性与求值优化

继续悬置。

回到 ACD 主线。

经过此前的 LMX 研究，我们已经知道高级 Locomotion 需要怎样的动画素材，以及这些素材应该如何被分析、选择、播放和衔接。

但是还有一个非常现实的问题：如何持续、批量、可靠地生产这些动画资产？

例如未来获取一套包含1800段动画的合法素材库，我们显然不能逐个打开 Unity Inspector，手动调整 Avatar、Root Motion、循环设置、骨骼映射，再分别创建 ACD。

我们真正需要的是一条动画资产生产流水线。

```mermaid
flowchart TD
    A[原始动画素材 FBX] --> B[来源与授权检查]
    B --> C[骨架与动画结构分析]
    C --> D[骨骼重定向]
    D --> E[Unity 动画导入与烘焙]
    E --> F[运动与姿态分析]
    F --> G[ACD 自动生成]
    G --> H[质量验证与人工复核]
    H --> I[KV 正式动画资源库]
    H --> J[KV-DBG 实验档案]
```

本章的目标，就是让 ACD 从一个描述动画的资产结构，进一步成为整个动画生产工具链的核心入口。

### 一、首先区分五个容易混淆的技术概念

| 技术                 | 实际职责              |
| ------------------ | ----------------- |
| Rigging            | 为模型建立骨架、蒙皮和控制结构   |
| Bone Mapping       | 建立源骨骼与目标骨骼之间的语义对应 |
| Retargeting        | 将一个骨架的运动适配至另一个骨架  |
| Animation Baking   | 将求解后的运动保存为可采样动画数据 |
| Animation Analysis | 提取根运动、接触、姿态、速度等信息 |

骨骼绑定与动画重定向不是同一件事。

例如你使用 Tripo 或 Blender 制作一个属于自己的肌肉机器人，首先需要让模型具备合适的骨架和蒙皮。

之后才可以使用 GASP 或其他合法动画包中的动作去驱动它。

如果模型本身的骨骼结构、蒙皮权重和关节轴向存在问题，那么即使重定向算法正确，角色依然可能出现腿部扭曲、肩膀变形和关节抽搐。

### 二、值得研究的基础资料

| 资料                                                                | 对 ACD 工具链的价值                    |
| ----------------------------------------------------------------- | ------------------------------- |
| Unity Humanoid Rig 导入                                             | Avatar、Humanoid、Generic 和骨骼导入配置 |
| GASP 官方技术文档                                                       | 动画资产组织及导出工作流                    |
| Retargeting Motion to New Characters，1998                         | 经典动作重定向研究                       |
| Constraint-based Motion Adaptation，1998                           | 通过运动约束保持动作语义                    |
| Using an Intermediate Skeleton and IK for Motion Retargeting，2000 | 中间骨架和逆向运动学适配                    |

Unity 手册 +4

特别值得研究的是 Michael Gleicher 的早期工作。

重定向并不是把源骨骼旋转原封不动复制到目标角色上，而是尽可能保留原始运动中重要的空间关系与动作约束。

例如一段攻击动画要求双手共同握住武器，那么目标角色的手臂长度改变之后，单纯复制关节旋转可能使两只手分离。此时就需要进一步使用空间约束或 IK。

### 三、GASP 素材的授权准入

这里有一个需要特别注意的实际问题。

我重新检查了 [GASP 在 Fab 的官方资源页面](https://www.fab.com/listings/880e319a-a59e-4ed2-b268-b32dac7fa016?utm_source=chatgpt.com)。

当前可读取的信息显示：

| 项目                   | 页面显示           |
| -------------------- | -------------- |
| 发布者                  | Epic Games     |
| 价格                   | 免费             |
| 文件格式                 | Unreal Engine  |
| 动画规模描述               | 500+，实际随项目版本变化 |
| Allows usage with AI | No             |
| 具体授权条款               | 本次网页读取未能取得     |

Fab

Epic 官方技术文档确实提供了 Animation Sequence 导出功能，但技术上能够导出，不等于法律上允许在其他引擎中使用。Epic Developer Community

另一方面，Fab Standard License 的公开说明允许使用兼容的其他工具，并限制独立素材的再次分发；Epic Content License Agreement 则另有 UE-Only Content 的限制。fab.com +1

因此需要分别核实：

* GASP 动画的实际取得版本与授权。

* UE Mannequin 模型的授权。

* 是否允许将素材交给 AI 工具处理。

* 是否允许将重定向动画、逐帧数据和生成资源存入 Git。

* 是否允许随 KV 商业插件分发。

特别是页面当前的 AI 使用标识为 No，在适用条款未确认之前，不应将 GASP 原始素材或可重建素材的动画数据直接提交给 Codex 进行解析。

ACD 的资产工具链应当独立于 GASP。 我们可以先使用自制机器人和明确授权的动画素材完成全部技术验证。这样即使某个资源包不能使用，也不会阻塞 KV 开发。

### 第三部分：动画素材的四种使用路线

### 四、是否所有动画都需要重新烘焙？

不需要。

对于 KV，应该根据源素材和目标骨架之间的关系，自动选择适合的处理方式。

路线 A · 同骨架直接使用

Source FBX

Skeleton A

Unity Clip

Skeleton A

成本最低，源模型与目标模型具有兼容的骨骼结构及动画绑定路径。

路线 B · Unity Humanoid 重定向

源 Avatar

Humanoid

目标 Avatar

不同人形骨架共享动画素材，优先利用 Unity 已有的重定向能力。

路线 C · 离线重定向与烘焙

Source Rig

Retarget Solver

Target Clip

适合需要保留特殊骨骼、精确控制动作质量或解决 Humanoid 转换损失的场景。

路线 D · 人工修正与约束重建

Retargeted Pose

IK / Correction

Final Clip

处理武器持握、特殊体型、双人演出、脚步接触及其他严格空间约束。

| 场景                 | 推荐路线          |
| ------------------ | ------------- |
| 同一模型的1800个独立动画 FBX | A 或共享源 Avatar |
| 普通人形角色之间共享动画       | B             |
| 原创肌肉机器人            | 优先验证 B，必要时 C  |
| 特殊骨架、机械关节          | A 或 C         |
| 双手持剑、弓箭、盾牌         | B/C + D       |
| 双人处决、投技、交互         | C + D，额外空间对齐  |

不应该为了体现技术复杂度，就把所有素材都强制经过自研重定向算法。

### 第四部分：骨架结构分析

### 五、Skeleton 不只是骨骼名称集合

假设两套骨架都有：

```text
Root
└── Pelvis
    ├── Spine
    │   └── Chest
    │       ├── Neck
    │       │   └── Head
    │       ├── UpperArm_L
    │       └── UpperArm_R
    ├── Thigh_L
    │   └── Calf_L
    │       └── Foot_L
    └── Thigh_R
        └── Calf_R
            └── Foot_R
```

即使名称完全一样，也不能保证动画可以直接复用。

还需要检查：

| 骨架属性        | 影响        |
| ----------- | --------- |
| Hierarchy   | 父子关系是否一致  |
| Rest Pose   | 默认骨骼姿态    |
| Bind Pose   | 蒙皮绑定参考矩阵  |
| Local Axes  | 骨骼局部坐标轴   |
| Bone Length | 肢体比例      |
| Root Node   | 根运动来源     |
| Twist Bones | 扭转骨骼分布    |
| IK Bones    | 特殊目标及辅助骨骼 |
| Scale       | 骨骼缩放及单位   |
| Skin Weight | 模型如何随骨骼变形 |

其中 Rest Pose 与 Bind Pose 也不能简单认为是完全相同的概念。

前者描述参考姿态，后者涉及蒙皮计算时使用的绑定关系。工具链必须分别检查。

### 六、为什么同一套动画放到另一个模型上会扭曲？

源骨架

双臂水平，局部旋转轴依据源骨架定义。

目标骨架

双臂自然下垂，参考旋转与源骨架不同。

如果直接复制源骨骼的局部四元数，就可能把源骨架的参考姿态差异也一起带到目标骨架上。

常见结果包括肩膀抬起、手臂扭转、膝盖反折、手掌朝向错误。

因此重定向必须考虑参考姿态以及坐标基转换。

### 第五部分：Bone Mapping 骨骼语义映射

### 七、建立 KV Skeleton Profile

我建议将骨骼分析能力组织为独立的 `SkeletonProfile`，再由角色级 `RigProfile` 引用。

```text
SkeletonProfile
├── SkeletonIdentity
├── HierarchySignature
├── ReferencePose
├── BoneMappings
├── RootMotionNode
├── CoordinateConvention
├── LimbDefinitions
├── OptionalBones
└── RigCompatibility
```

它负责回答：

这是什么骨架？有哪些骨骼？各骨骼代表哪个身体部位？与哪些动画资源兼容？

而 RigProfile 则进一步负责 Foot IK、Mask、Look、Warping 等具体表现配置。

### 八、不同骨架的命名映射示例

| KV 统一语义    | UE 常见名称    | Mixamo 常见名称 |
| ---------- | ---------- | ----------- |
| Root       | root       | 视导出结构而定     |
| Pelvis     | pelvis     | Hips        |
| Spine      | spine_01   | Spine       |
| Head       | head       | Head        |
| UpperArm.L | upperarm_l | LeftArm     |
| LowerArm.L | lowerarm_l | LeftForeArm |
| Hand.L     | hand_l     | LeftHand    |
| UpperLeg.L | thigh_l    | LeftUpLeg   |
| LowerLeg.L | calf_l     | LeftLeg     |
| Foot.L     | foot_l     | LeftFoot    |
| Toe.L      | ball_l     | LeftToeBase |

名称只是自动识别的依据之一，并非最终正确映射。

对于自制机器人，完全可以建立自己的骨架命名规范，不必强制使用 UE 或 Mixamo 命名。

### 九、自动骨骼识别应该如何开发？

我建议采用五层匹配机制。

| 优先级 | 匹配方式         |
| --- | ------------ |
| 1   | 已保存的人工映射     |
| 2   | 已知骨架模板       |
| 3   | 骨骼名称及别名      |
| 4   | 骨骼层级、空间位置与方向 |
| 5   | 人工复核和修正      |

例如一个名称未知的骨骼位于左大腿与左脚之间，可以推测其具有左小腿语义，但仍然不能仅凭这一点确定。

工具应该返回匹配置信度及候选，而不是在低置信度情况下强制绑定。

AI 可以帮助理解骨架命名和生成映射建议，但最终骨骼映射应该由确定性的程序验证。

### 第六部分：骨骼重定向的数学基础

### 十、参考姿态修正

假设源骨骼的参考局部旋转为：

R_s^0

源骨骼在动画时间 的局部旋转为：

R_s(t)

那么相对于参考姿态的运动旋转可以表示为：

D_s(t)=(R_s^0)^{-1}R_s(t)

我们希望转移的是这份运动差异，而不是直接转移整个参考姿态。

如果源骨骼与目标骨骼的局部轴向不同，设 将源骨骼参考坐标基中的向量转换至目标骨骼参考坐标基，则：

D_t(t)=CD_s(t)C^{-1}

最终目标骨骼旋转为：

R_t(t)=R_t^0D_t(t)

其中 是目标骨骼参考局部旋转。

以上采用右乘局部旋转偏移的约定。

正式实现需要根据两套骨架的参考空间、父子层级以及四元数乘法约定进行验证。它是基础的旋转转移模型，并不能直接解决不同拓扑、不同肢体长度以及所有空间接触问题。

### 十一、为什么还需要 IK？

因为重定向真正需要保留的，有时候不是关节旋转，而是动作语义。

| 动画类型  | 应重点保持的约束   |
| ----- | ---------- |
| Run   | 足部接触与步幅    |
| Pivot | 支撑脚及身体旋转   |
| 双手剑攻击 | 双手与剑柄的位置关系 |
| 持盾    | 盾牌朝向及手臂稳定性 |
| 弓箭    | 拉弦手与弓的位置关系 |
| 双人处决  | 两个角色间的接触关系 |
| 攀爬    | 手脚与障碍物接触位置 |

这也是为什么我们此前在 LMX-10 研究的 Foot Lock、Two Bone IK、Pelvis Adjustment 能够服务于 ACD 的离线素材生产。

区别仅在于：一个用于制作并保存动画，另一个用于运行时实时修正。

### 第七部分：Unity Humanoid 与 Generic 技术选型

### 十二、Humanoid 是否适合 KV？

适合，而且对于第一批人形动画，我建议优先使用它。

Unity Avatar 提供了不同人形骨架之间的语义映射，使动画可以在不同模型之间进行重定向。对于具有同一骨骼结构的分离式 FBX 文件，也可以复用已配置的源 Avatar。Unity 手册 +1

不过 Humanoid 不是完全无损的动画格式。

Unity 官方导入文档列出了可能出现的骨骼长度不一致、中间骨骼旋转被丢弃、平移或缩放动画丢弃等情况。Unity Manual

| 对比        | Humanoid   | Generic |
| --------- | ---------- | ------- |
| 不同人形骨架共享  | 原生支持       | 需要自行适配  |
| 特殊骨骼控制    | 需检查转换及额外曲线 | 更直接     |
| 非人形角色     | 不适用        | 支持      |
| 动画重定向成本   | 较低         | 取决于骨架差异 |
| 原始骨骼运动保留  | 可能发生转换损失   | 通常更容易保留 |
| KV 高级动画支持 | 可支持        | 可支持     |

因此 KV Core 不应该强制用户使用 Humanoid。

但我们的 ARPG 人形角色资源生产线，可以优先将 Humanoid 作为默认候选路线。

### 十三、Copy From Other Avatar 容易产生的误解

假设我们有两个不同骨架：

```text
UE_Source_Skeleton
MyRobot_Target_Skeleton
```

正确的典型流程是：

UE 源骨架

建立 Source Avatar

自制机器人

建立 Target Avatar

源动画 FBX

具有相同源骨架的动画复用 Source Avatar

KV PlayableGraph

由目标角色 Animator + Target Avatar 播放

而不是直接将所有源 FBX 的 Avatar 设置为自制机器人 Avatar。

`Copy From Other Avatar` 主要用于具有兼容骨架结构的导入资源复用 Avatar，并不是一个任意骨架之间自动转换的按钮。

这一点对于批量导入1800个 FBX 非常重要。

另外，KV 使用 PlayableGraph 并不意味着不能使用 Animator 组件或 Humanoid Avatar。我们可以不使用 Animator Controller 状态机，仍然利用 Unity 的人形动画底层。

### 第八部分：Root Motion 与运动数据保真

### 十四、移植动画最容易丢失的不是姿态，而是运动语义

假设一段 RunStart 动画具有如下运动。

如果在导入时直接将动画处理成 In-place，却没有提前保留源根轨迹，后续 Distance Matching、原生速度分析及 Pivot 制动分析就可能失去重要数据。

因此 ACD 需要明确区分：

| 数据                     | 含义             |
| ---------------------- | -------------- |
| Source Root Motion     | 原始素材中的根运动      |
| Retargeted Root Motion | 重定向后目标角色的根运动   |
| In-place Pose          | 去除指定根运动后的可播放姿态 |
| MotionProfile          | 策划最终配置的实际运动方案  |
| Runtime Motion         | KCC 最终执行的运动    |

Unity 官方文档明确区分了 Root Transform Rotation、Y、XZ，以及 Bake Into Pose 等导入选项。Unity 手册 +1

这些选项不能对所有动画统一处理。

### 十五、不同动画类别的导入策略

| 动画            | 推荐保留的分析数据        |
| ------------- | ---------------- |
| Idle          | 骨盆及呼吸姿态，检查根漂移    |
| Walk / Run    | 水平运动、原生速度、步态     |
| Sprint        | 高速运动轨迹及步幅        |
| Start         | 加速距离曲线           |
| Stop          | 制动距离及停止点         |
| Pivot         | XYZ、Yaw、支撑点及反向趋势 |
| Jump          | 竖直轨迹及起跳语义        |
| Landing       | 高度、接触点及缓冲姿态      |
| Dash Attack   | 三轴位移及攻击朝向        |
| Turn In Place | 累计根旋转曲线          |

尤其是 Pivot。

如果导入时丢失了 Yaw 与原始平移数据，我们可能只剩下一个角色原地扭转的动作，却无法知道它原本应该如何制动和重新发力。

### 十六、厘米、米与骨架比例问题

UE 通常使用厘米表达世界距离，Unity 工程通常采用1单位对应1米的尺度约定。

但 FBX 自身也包含单位和坐标信息，导出器与 Unity Importer 可能已经完成转换。

因此不能简单规定所有 UE 导出的 FBX 位移都再除以100。

否则可能发生重复转换。

### ACD · 单位与运动尺度分析

源轨迹距离

150

cm

毫米厘米米

额外运动比例

1.00×

转换后的运动距离

### 1.500m

此处只演示单位换算及额外比例的数学关系。实际工具必须先确认数据是否已经经过 FBX 或 Unity Importer 的单位转换。

正确做法是记录源单位、导入转换以及最终测量值，并使用已知尺寸的测试骨架验证。

### 第九部分：动画烘焙的三种形态

### 十七、我们所说的 Baking 究竟是哪一种？

此前 KV 已经可以离线采样动画、生成蒙皮画面和实验视频。

但这些能力与生成一段新的 Unity AnimationClip 仍有区别。

| 烘焙类型                 | 输出内容       | 用途                |
| -------------------- | ---------- | ----------------- |
| Pose Baking          | 逐帧骨骼姿态     | 动画分析、历史回放         |
| Animation Baking     | 可播放动画曲线    | 重定向、离线修正          |
| Analysis Baking      | 特征、距离、接触数据 | ACD、Locomotion、MM |
| Diagnostic Rendering | 图片、MP4     | 调试及人工验收           |

例如当前云端生成的离线动画视频，可以证明指定姿态采样结果的视觉表现，但不能仅凭 MP4 就恢复出一段完整、准确的 AnimationClip。

这四种产物应该分别管理。

### 十八、重定向后的动画如何烘焙？

候选流程如下：

```mermaid
flowchart TD
    A[Source Animation] --> B[按时间采样源姿态]
    B --> C[骨骼语义映射]
    C --> D[参考姿态及坐标修正]
    D --> E[目标骨架运动求解]
    E --> F[接触与武器约束修正]
    F --> G[采集目标局部骨骼姿态]
    G --> H[生成 Animation Curves]
    H --> I[关键帧压缩]
    I --> J[重新播放并验证误差]
```

需要特别注意最后一步。

成功生成 `.anim` 文件，不代表烘焙已经成功。

必须重新加载输出动画，比较烘焙前的目标骨架姿态和烘焙后实际播放的姿态。

对于 Generic 骨骼动画，可以研究 Unity Editor 的曲线写入 API。对于 Humanoid 动画，则需要分别验证其 Muscle 数据表示以及可支持的生成方式，不能直接假设写入普通 Transform 曲线就能得到等价的 Humanoid Clip。

### 第十部分：FBX Parser 与外部分析工具

### 十九、有没有必要自己解析 FBX？

我认为有必要建立 FBX 分析能力，但没有必要自己从头编写完整 FBX 文件格式解析器。

KV 可以采用两级分析后端。

| 后端                      | 职责                   |
| ----------------------- | -------------------- |
| 外部 FBX Parser           | 快速扫描文件、骨架、动画轨迹及元数据   |
| Unity Animation Sampler | 检查正式导入后 KV 实际得到的动画姿态 |

例如 [ufbx](https://ufbx.github.io/?utm_source=chatgpt.com) 提供 FBX 动画求值及烘焙功能，可以用于离线文件分析。其官方文档特别指出，FBX 动画求值存在多层动画、复杂变换等问题，建议通过已有求值接口处理。ufbx

对于我们而言，外部解析器适合：

* 扫描大量 FBX 文件。

* 读取动画名称、时长、帧率。

* 提取骨架层级与节点信息。

* 生成动作图鉴。

* 初步分析原始根轨迹。

* 检测重复资源或异常数据。

但正式 Runtime 数据应该以 Unity 实际导入后的求值结果为重要依据。

因为外部解析器得到的原始姿态，与 Unity 经 Avatar 转换、重采样及动画压缩后的结果不一定完全相同。

### 二十、双阶段分析机制

Source Analysis

FBX 原始骨架原始根运动原始关键帧素材结构

Unity Analysis

实际导入 Clip目标角色姿态实际动画采样PlayableGraph 结果

Import Comparison Report

检查导入和重定向过程中是否发生非预期变化

这一设计与刚刚建立的 KV-DBG 实验档案系统正好能够结合。

### 第十一部分：动画资产自动分类

### 二十一、1800段动画应该怎样建立图鉴？

此前云端已经制作过动画图鉴，这是非常值得继续发展的方向。

但下一步不应该只停留在文件名翻译和视频预览。

应该为每个动画建立结构化目录。

| 字段           | 示例                |
| ------------ | ----------------- |
| AssetId      | MOT-000217        |
| SourceName   | Run_Pivot_L_180   |
| Family       | Locomotion        |
| MotionType   | Pivot             |
| Gait         | Run               |
| Direction    | Backward Reversal |
| TurnSide     | Left              |
| TurnAngle    | 180°              |
| Duration     | 0.73s             |
| EntrySpeed   | 待分析               |
| ExitSpeed    | 待分析               |
| EntryContact | 待复核               |
| RootMotion   | Yes               |
| Loop         | No                |
| Rig          | Human_Source_A    |
| Validation   | Pending           |

其中要特别区分名称推测和实际分析结果。

例如文件名包含 `Pivot180_L`，可以作为分类线索，但不能因此断定它确实具有180°运动改向、左脚支撑和完整反向加速。

这些信息应该经过实际运动采样确认。

### 二十二、自动运动分类可以分析什么？

| 分析特征    | 可以辅助判断           |
| ------- | ---------------- |
| 根速度变化   | Start、Stop、Cycle |
| 根旋转变化   | Turn、Pivot       |
| 周期姿态差异  | Loop             |
| 左右脚接触   | 步态及支撑变体          |
| 竖直运动趋势  | Jump、Fall、Land   |
| 身体整体速度  | 静止或移动            |
| 手臂、武器运动 | 战斗动作候选           |
| 骨盆高度    | 蹲伏、倒地、跳跃         |

例如一个素材的速度从较高数值逐渐降低至接近零，可以推测它属于 Stop。

但也可能是受击、冲刺结束或者特殊攻击。因此最终分类仍应允许人工修正。

### 第十二部分：Motion Atlas 动作图鉴 V2

### 二十三、将图鉴从视频集合升级为资产数据库

KV Motion Atlas V2

候选资产目录原型

8/8

全部动画族

仅显示已通过复核的素材

Idle_Breath

MOT-001 · Idle · 2.40s运动趋势：无明显位移

示例：已复核

Walk_Forward

MOT-002 · Cycle · 1.10s运动趋势：前进

示例：已复核

Run_Forward

MOT-003 · Cycle · 0.80s运动趋势：前进

示例：已复核

Run_Start_L

MOT-004 · Start · 0.62s运动趋势：加速

示例：已复核

Run_Stop_R

MOT-005 · Stop · 0.54s运动趋势：制动

示例：待复核

Run_Pivot180_L

MOT-006 · Pivot · 0.73s运动趋势：反向

示例：待复核

Turn_InPlace90_R

MOT-007 · Turn · 0.57s运动趋势：旋转

示例：已复核

Run_Restart

MOT-008 · Start · 0.48s运动趋势：重新加速

示例：待复核

虚构素材及静态骨架示意，不是当前工程的真实资产目录。正式图鉴应读取实际分析报告、缩略图及视频。

未来你就可以直接告诉 Codex：

> 选择所有 RunStart、RunStop、Pivot 动画，按照入口速度和支撑脚进行分类，生成 ACD，并建立连续运动测试。

而不用每次重新扫描整个动画包。

### 第十三部分：ACD 自动生成流水线

### 二十四、导入工具应该怎样组织？

我建议分成八个确定性的处理阶段。

01

Discover

扫描文件，建立素材身份

02

Inspect

读取骨架、动画及来源元数据

03

Configure

选择导入、Avatar 与根运动策略

04

Import

生成或更新 Unity 导入资源

05

Retarget

必要时进行目标骨架适配

06

Analyze

提取运动、步态、姿态特征

07

Generate

创建 ACD 及相关分析数据

08

Validate

验证质量并进入人工复核队列

Unity 的 `AssetPostprocessor` 提供模型和动画导入前后处理入口，可用于应用导入规范和生成待分析任务。Unity 脚本 API +2

但我不建议直接在每个 FBX 导入回调中执行完整的动画烘焙、骨骼分析和视频渲染。

这样很容易导致导入时间过长、资源依赖循环、重复生成或重入问题。

更合理的方式是：

* 导入阶段只应用配置并登记任务。

* 独立 Bake Queue 负责耗时分析。

* 分析完成后再统一更新生成资产。

* 编辑器显示进度、失败原因及待复核结果。

### 二十五、自动生成的 ACD 应包含什么？

```text
ACD_Run_Pivot180_L
├── Source
│   ├── Clip Reference
│   ├── Source Asset Identity
│   └── Source Range
│
├── Semantics
│   ├── Motion Family: Pivot
│   ├── Turn Side: Left
│   ├── Entry / Exit
│   └── Contact Markers
│
├── Analysis References
│   ├── Root Trajectory
│   ├── Distance Map
│   ├── Gait Analysis
│   └── Pose Features
│
└── Provenance
    ├── Source Hash
    ├── Rig Signature
    ├── Import Settings Hash
    └── Analyzer Version
```

这符合此前 ACD Foundation 的设计原则：

ACD 描述素材，PlaybackRequest 描述如何使用素材，Runtime Instance 描述一次实际播放。

不要在批量导入 ACD 时，把所有素材的攻击时长、游戏硬直或 Locomotion 过渡规则一起写死。

### 第十四部分：增量烘焙与资产版本管理

### 二十六、修改一个 FBX 是否需要重新烘焙1800段动画？

不需要。

应为生成数据建立依赖指纹。

可以将其概念化为：

H=\\operatorname{Hash}
(S,I,R,M,A)

| 符号  | 数据              |
| --- | --------------- |
| S   | 源文件内容哈希         |
| I   | Unity 导入配置      |
| R   | 目标骨架及 Avatar 指纹 |
| M   | 重定向配置           |
| A   | 分析器版本及分析参数      |

如果所有输入均未变化，可以复用已经生成的结果。

但不同分析产物应当拥有不同依赖。

例如修改 Pose Feature 的权重，不一定需要重新导入全部 FBX；修改角色腿长，则可能需要重新生成目标角色的足部轨迹和 IK 相关数据。

### 二十七、生成数据与人工数据分层

L0 · Raw Assets

原始素材，不主动改写。

L1 · Generated Analysis

自动提取的数据，可重新生成。

L2 · Authored Overrides

策划人工修正，默认保留。

L3 · Compiled Runtime Data

经过校验并合并的正式运行数据。

特别要保护 Unity 的 GUID 与文件引用。

例如一个 ACD 已经被十几个攻击和 Locomotion 配置引用，就不能因为重新分析动作而删除原来的 ACD，再创建一个同名但不同 GUID 的资产。

更新应尽量在原有资产身份下进行。如果发生 Clip 拆分或子资产身份变化，则进入显式迁移流程。

### 第十五部分：重定向质量评价

### 二十八、重定向成功不能只看 Avatar 是否显示绿色

我建议建立五类质量门槛。

| 检测层级      | 检测内容                   |
| --------- | ---------------------- |
| Structure | 骨骼缺失、非法层级、绑定错误         |
| Numerical | NaN、Infinity、无效旋转、异常缩放 |
| Pose      | 姿态差异、骨骼翻转、关节异常         |
| Motion    | 根轨迹、速度、方向、循环连续性        |
| Semantic  | 支撑脚、武器持握、动作含义          |

尤其是此前你提到视频转动画后模型持续抽搐的问题。

不能仅根据视频判断究竟是重定向失败、动作捕捉噪声、关键帧插值问题，还是骨架轴向错误。

应该通过数据将这些原因逐步排除。

### 二十九、关键质量指标

对于烘焙前后同一个目标骨架，可以直接比较关键骨骼的位置误差。

E_p(t)=
\\max_i\\|p_i^{reference}(t)-p_i^{baked}(t)\\|

旋转误差可以采用四元数最短角距离：

E_r(t)=
\\max_i
2\\arccos
\\left(
\\operatorname{clamp}
(|q_i^{reference}\\cdot q_i^{baked}|,0,1)
\\right)

但不同体型的源角色与目标角色不能直接比较所有骨骼世界位置。

因为合理的重定向本身就可能改变肢体末端位置。

这种情况下应该采用规范化骨骼运动、接触关系、武器约束和动作语义进行评价。

### 三十、异常姿态检测

模拟检测结果。单帧旋转较大只代表值得检查，不一定意味着错误；快速攻击本身也可能具有较高角速度。

正式工具应当同时检查：

| 指标                    | 可能揭示的问题 |
| --------------------- | ------- |
| 相邻帧角差                 | 姿态突变    |
| 角速度及加速度               | 高频抽搐    |
| 骨骼长度变化                | 异常缩放或变换 |
| 左右脚异常交换               | 映射或相位问题 |
| Root Trajectory Spike | 根位移跳跃   |
| Foot Penetration      | 脚部穿地    |
| Contact Drift         | 支撑期间滑动  |
| Weapon Grip Error     | 武器持握失配  |

每个异常点都应记录对应 `PoseSampleId`，并能够通过 KV-DBG 的 FrameMap 查询实际视频画面。

### 第十六部分：与 KV-DBG 实验档案系统结合

### 三十一、每段动画都应该有可追溯的生产档案

此前刚刚建立的 DBG-00 不需要等待 ACD 完成后重新设计。

它可以直接服务于动画资产生产。

```text
Docs/Testing/ACD/
└── RETARGET-001/
    ├── manifest.json
    ├── source-analysis.json
    ├── target-rig.json
    ├── bone-mapping.json
    ├── import-settings.json
    ├── validation.json
    ├── metrics.json
    ├── frame-map.csv
    ├── comparison.mp4
    ├── README.md
    └── SHA256SUMS
```

以上目录仅为候选标准，所有数据必须经过资源授权准入，特别是能够重建原始动画的逐帧骨骼数据。

### 三十二、三视图重定向对照视频

源动画

直接重定向

约束修正后

PoseSampleId

F026

Source Time

0.867s

Retarget Method

Humanoid + IK

候选对照视频布局，骨架及数值均为示意数据，不是实际重定向实验结果。

正式生成的视频建议同时具有：

| 画面信息           | 用途        |
| -------------- | --------- |
| 源动画            | 观察原始动作语义  |
| 重定向结果          | 检查骨骼适配    |
| 修正结果           | 检查约束求解收益  |
| 骨骼叠加           | 定位姿态误差    |
| Root Motion 曲线 | 检查运动保真    |
| 接触状态           | 检查支撑脚     |
| SampleId       | 查询原始日志    |
| Asset / Rig ID | 确定素材及目标骨架 |

这将成为以后批量移植动画时非常有价值的自动化验收工具。

### 第十七部分：为未来 Motion Matching 准备资产

### 三十三、不要为1800段动画同时保存所有分析数据

假设合法动画库拥有1800段动画，平均时长2秒。

不同采样精度将产生不同数据量。

### ACD · 批量动画分析容量估算

动画数量

1800

平均动画时长

2.0s

30Hz60Hz120Hz

MM 特征维度

32

候选采样点

### 108,000

Float32 特征数据

### 13.18 MiB

60骨骼完整位置及旋转

### 173.0 MiB

每段仅8个合法入口

### 14,400

理论容量，不含端点额外采样、资产元数据、原始动画、索引、压缩和内存对齐。

从这里可以看出，没有必要在普通 ACD 中保存所有骨骼的高频历史数据。

我建议分三级烘焙。

| 级别  | 烘焙内容                   | 使用场景            |
| --- | ---------------------- | --------------- |
| A   | 元数据、裁剪、Marker          | 普通播放            |
| B   | Root Motion、接触、距离、入口出口 | 高级 Locomotion   |
| C   | 密集姿态、速度、轨迹特征           | Motion Matching |

一个普通攻击动画未必需要进行完整的 MM 特征烘焙。

因此，批量导入工具应支持按动作族、角色能力和实际使用需求选择分析等级。

### 第十八部分：正式资产制作工具

### 三十四、KV Asset Studio 应该提供哪些页面？

| 页面                 | 核心功能             |
| ------------------ | ---------------- |
| Source Browser     | 批量素材浏览及来源检查      |
| Skeleton Inspector | 骨架层级、单位及参考姿态     |
| Bone Mapper        | 骨骼对应、自动识别及人工修正   |
| Retarget Preview   | 源角色与目标角色对照       |
| Motion Analyzer    | XYZ、Yaw、速度及轨迹    |
| Contact Editor     | 足部接触及语义 Marker   |
| ACD Generator      | 批量生成及更新 ACD      |
| Bake Queue         | 异步任务组织、失败记录、增量烘焙 |
| Quality Report     | 异常帧、质量门槛及人工审批    |
| Archive Export     | 输出实验报告与诊断视频      |

这些页面可以集中在 LMX-11 提出的统一 Asset Studio 中，不必为每项技术分别开发大型编辑器。

### 三十五、策划最终的操作流程

```mermaid
flowchart TD
    A[选择已获授权的动画包] --> B[扫描并生成 Motion Atlas]
    B --> C[选择目标骨架]
    C --> D[确认 Bone Mapping]
    D --> E[批量导入与分析]
    E --> F[检查异常与动画预览]
    F --> G[修正接触和动作语义]
    G --> H[生成正式 ACD]
    H --> I[加入 Locomotion Profile]
    H --> J[加入 Action Animation Binding]
    H --> K[未来加入 Motion Database]
```

策划不应该为了导入一段普通 Run 动画而需要编写 C#。

更不应该每次更换角色模型就重新组织全部动画业务逻辑。

### 第十九部分：首批动画移植实验

### 三十六、建议先选择18段黄金测试素材

不必立即处理整个大规模动画包。

| 编号    | 动画类型                | 数量  | 验证重点     |
| ----- | ------------------- | --- | -------- |
| RT-01 | Idle                | 1   | 参考姿态及根漂移 |
| RT-02 | Walk / Run / Sprint | 3   | 步态、比例、循环 |
| RT-03 | 四向跑步中的侧跑与后跑         | 3   | 运动方向     |
| RT-04 | 左右 Start            | 2   | 起步发力     |
| RT-05 | 左右 Stop             | 2   | 制动及收势    |
| RT-06 | 左右180° Pivot        | 2   | 支撑、旋转、轨迹 |
| RT-07 | Turn In Place       | 2   | 根旋转      |
| RT-08 | Jump / Land         | 2   | 竖直运动及接触  |
| RT-09 | 双手武器攻击              | 1   | 武器持握     |
|       | 合计                  | 18  |          |

这18段素材已经能够覆盖大部分 ACD 重定向工具链的重要技术问题。

建议设置三套目标骨架：

| 测试骨架          | 验证目标        |
| ------------- | ----------- |
| A · 标准人形      | 基础正确性       |
| B · 不同身体比例的人形 | 重定向适应能力     |
| C · 自制机器人     | 独立模型及特殊骨骼兼容 |

第一批实验应该逐段比较直接导入、Humanoid 重定向和必要的约束修正。

没有发现需要自研求解器解决的问题之前，不必立即开发完整自研 Retarget Solver。

### 第二十部分：工程施工优先级

### 三十七、推荐技术路线

| 阶段  | 建设内容                     |
| --- | ------------------------ |
| P0  | 资产来源与授权准入                |
| P0  | FBX 元数据及骨架扫描             |
| P0  | Skeleton Profile 与稳定素材身份 |
| P0  | Unity 导入配置模板             |
| P0  | Humanoid Avatar 批量验证     |
| P1  | 根运动、接触及轨迹分析              |
| P1  | ACD 自动生成及增量更新            |
| P1  | Motion Atlas V2          |
| P1  | 重定向对照视频与 DBG 档案          |
| P2  | 离线动画重定向烘焙                |
| P2  | 足部及武器约束修正                |
| P2  | 批量质量评估                   |
| P3  | 自定义重定向求解器                |
| P3  | 密集 Pose Feature 数据库      |

我更推荐采用：

外部 Parser 快速分析 + Unity 正式求值 + ACD 自动生成 + KV-DBG 对照验收。

这条路线既可以充分利用成熟工具，又能保留 KV 自己的技术架构、素材语义和独立生产流程。

### 第二十一部分：策划向能力总结

### DCS-ACD08 · 动画资源生产与跨骨架复用能力

| 编号   | 最终制作能力     | 解决的问题           |
| ---- | ---------- | --------------- |
| DC01 | 批量导入动画资源   | 逐个手动导入效率低       |
| DC02 | 自动识别骨架结构   | 不知道素材使用什么骨架     |
| DC03 | 配置骨骼语义映射   | 不同模型骨骼命名不一致     |
| DC04 | 共享人形动画     | 更换模型后需要重新制作动画   |
| DC05 | 修正参考姿态差异   | 重定向后肩臂及腿部扭曲     |
| DC06 | 保留原始根运动    | In-place 转换丢失轨迹 |
| DC07 | 烘焙目标骨架动画   | 无法保存修正后的运动      |
| DC08 | 自动分析动作语义   | 大型动画包难以分类       |
| DC09 | 自动生成 ACD   | 素材需要重复配置        |
| DC10 | 增量更新生成数据   | 修改少量素材却重复全部分析   |
| DC11 | 保存人工接触修正   | 重新导入覆盖策划工作      |
| DC12 | 自动定位异常动画帧  | 模型抽搐只能凭肉眼猜测     |
| DC13 | 生成跨骨架对照视频  | 无法评价重定向质量       |
| DC14 | 生产 MM 特征数据 | 后续运动匹配重复建设工具    |

最终策划应能够导入一批经过授权的动画文件，选择原创机器人作为目标角色，完成骨架适配、动作分类、Root Motion 分析及 ACD 生成，再将素材直接用于 Start、Stop、Pivot 和攻击动画配置。

### 第二十二部分：工程验收矩阵

ACD-08 · 骨骼重定向验收

候选开发验收任务，尚未执行。

### 0/18

RT-AT01 · 来源准入

记录素材来源、授权及分发限制。

RT-AT02 · 骨架扫描

正确读取层级、骨骼及参考姿态。

RT-AT03 · 单位转换

验证米、厘米及重复转换问题。

RT-AT04 · 骨骼映射

识别必需骨骼及可选骨骼。

RT-AT05 · 同骨架复用

兼容动画能够共享源Avatar。

RT-AT06 · 跨骨架播放

目标角色正确使用自身Avatar。

RT-AT07 · 旋转修正

不同参考姿态及轴向下验证骨骼运动。

RT-AT08 · 根运动

验证XYZ、Yaw及In-place数据分离。

RT-AT09 · 烘焙一致性

重新播放输出Clip并测量姿态误差。

RT-AT10 · 循环检测

检测Walk、Run及Sprint接缝。

RT-AT11 · 足部接触

重新分析目标骨架支撑状态。

RT-AT12 · 武器持握

验证双手与武器之间的空间约束。

RT-AT13 · 增量生成

未变化素材不重复执行分析。

RT-AT14 · 资产引用

更新ACD不破坏已有引用。

RT-AT15 · 人工修正

重新导入时保留策划覆盖数据。

RT-AT16 · 诊断存档

视频帧与实际分析记录准确对应。

RT-AT17 · 批量失败恢复

单个损坏素材不会破坏已成功资产。

RT-AT18 · 策划验收

不修改核心C#即可完成新角色动画制作。

复制验收任务

### 第二十三部分：新增候选技术决议

### ACD-R223—R232 · 素材与骨架

| 编号   | 候选决议                        |
| ---- | --------------------------- |
| R223 | ACD 工具链独立于特定动画资源包           |
| R224 | 原始素材及派生资源具有授权准入             |
| R225 | 区分骨骼绑定、映射、重定向及烘焙            |
| R226 | 支持直接播放、Humanoid 及离线重定向      |
| R227 | 建立 SkeletonProfile 及骨架兼容性描述 |
| R228 | 骨架身份不只依据骨骼名称                |
| R229 | 区分参考姿态与蒙皮绑定关系               |
| R230 | 骨骼映射支持自动候选及人工修正             |
| R231 | 源 Avatar 与目标 Avatar 独立配置    |
| R232 | 处理参考姿态及骨骼坐标基差异              |

### ACD-R233—R242 · 重定向与动画分析

| 编号   | 候选决议                        |
| ---- | --------------------------- |
| R233 | 通过空间约束保持重要动作语义              |
| R234 | 优先复用 Unity 原生人形重定向          |
| R235 | KV 保留 Generic 动画支持          |
| R236 | 不将 Humanoid 导入视为无损转换        |
| R237 | 原始根运动与重定向根运动分离              |
| R238 | In-place 处理不得隐式丢弃必要分析数据     |
| R239 | 单位及坐标转换具备明确来源记录             |
| R240 | 区分姿态采样、动画烘焙及分析烘焙            |
| R241 | 烘焙输出需要重新播放验证                |
| R242 | 外部 Parser 与 Unity 求值形成双阶段分析 |

### ACD-R243—R252 · 自动化与资产管理

| 编号   | 候选决议                   |
| ---- | ---------------------- |
| R243 | Motion Atlas 支持结构化素材分类 |
| R244 | 区分名称推测、自动分析与人工确认       |
| R245 | ACD 支持批量生成及增量更新        |
| R246 | 耗时烘焙独立于普通资源导入回调        |
| R247 | 生成数据具有依赖指纹             |
| R248 | 自动分析更新不得覆盖人工修正         |
| R249 | 保留稳定资产身份与引用关系          |
| R250 | 重定向质量同时评价姿态、运动及语义      |
| R251 | 分析档案与 KV-DBG 帧索引协议兼容   |
| R252 | 按实际用途生成普通、高级及 MM 分析数据  |

此前累计

### 222

本轮新增

### 30

累计候选决议

### 252

### 第二十四部分：ACD 总体研究进度

ACD 主线研究

### 9 / 12

### 75%

ACD-00 · 系统导论

ACD-01 · 素材定义与职责边界

ACD-02 · 数据结构与消费者绑定

ACD-03 · TimeMap 与时间控制

ACD-04 · Marker 与动画语义

ACD-05 · 三轴运动与根运动分析

ACD-06 · 步态分析与足部接触

ACD-07 · Locomotion 动画语义与转向

ACD-08 · 资产导入与骨骼重定向

ACD-09 · ACD Editor 与可视化生产

ACD-10 · Motion Matching 数据基础

ACD-11 · 数据编译、缓存与迁移

### 下一章 · ACD-09：ACD Editor 与可视化动画生产工作台

这一章将重点研究真正服务于动作策划的动画编辑器。

| 研究板块                 | 核心能力                    |
| -------------------- | ----------------------- |
| Timeline Editor      | 动画时间轴、裁剪、Marker、窗口      |
| Curve Editor         | 播放速率、XYZ、Yaw、距离曲线       |
| Pose Preview         | 多骨架、逐帧、慢动作、骨骼叠加         |
| Root Motion Preview  | 轨迹、速度、起停距离              |
| Contact Editor       | 左右脚接触区间及步态              |
| Animation Comparison | 源素材、生成动画、Runtime 对照     |
| Batch Editing        | 批量分类及属性修改               |
| Debug Integration    | 预览帧与 Runtime Trace 一一对应 |
| Analysis Pipeline    | 自动烘焙与增量分析               |
| Authoring Validation | 自动检查及策划复核               |

这一章也将正式吸收刚刚研究的 KV-DBG 诊断档案设计，使 ACD 的素材预览、运行时表现与 Git 历史证据能够互相查询。

\*\*本轮研究边界：\*\*本次实际检索并核查了 Unity、Epic、Fab、ufbx 及公开重定向论文的相关资料。未取得完整 GASP 授权条款、未获取1800段原始动画，也未运行新的 FBX 导入及骨骼重定向实验。SkeletonProfile、18段测试素材、自动生成流程及质量指标均为候选设计。本轮没有修改仓库，ACD Foundation 原有施工规范保持不变。

本章最重要的结论是：

我们需要建设的并不是一个专门将 UE 动画转换成 Unity 动画的工具，而是一条与素材来源、角色骨架和具体动画包解耦的通用动画资产生产线。

它能够不断为 KV 提供高质量 ACD，为 ADS 提供战斗动作素材，为 LMX 提供高级移动动画，并为未来 Motion Matching 提供经过验证的运动数据库。

思考了 39s

### ACD-09 · ACD Editor 与可视化动画生产工作台

Animation Authoring · Timeline · Curve Editing · Pose Preview · Runtime Diagnostics

ACD 主线研究进度 · 本章完成后

### 10 / 12

### 83.3%

继承 ACD-R001—R252，本轮从 R253 开始。LMX 研究成果及 KV-DBG 诊断协议纳入编辑器设计。

此前九章已经基本确定了 ACD 应该描述什么数据。

但对于动作策划而言，拥有完善的数据结构并不意味着拥有完善的制作能力。

如果调整一个攻击动作的播放节奏，需要手工计算归一化时间；标记一个 Pivot 支撑区间，需要反复进入 PlayMode；检查动画滑步，需要录制视频后再翻查 CSV，那么这个系统仍然不是成熟的动画制作工具。

本章希望建立一套完整的 ACD Asset Studio。

它应该允许策划直接观察、编辑、分析和验证动画资产，并且能够与实际 Runtime、离线动画视频、Git 实验档案建立对应关系。

### 一、现有 ACD 编辑器的真实情况

本轮重新读取了 GitHub 历史提交 `3b8f407` 中的三个实际源码文件。

| 源码                            | 已有能力                                 |
| ----------------------------- | ------------------------------------ |
| ActionClipDefinitionEditor.cs | 默认 Inspector、预览按钮、动作进度滑块、素材时间显示      |
| ActionClipDefinition.cs       | Clip、Duration、裁剪范围、Rate Knots、Marker |
| ActionClipTimeMap.cs          | 分段线性速率积分、合法性验证、动作进度到素材秒数的映射          |

当前 Inspector 已经具备一条最小预览链路：

```text
Action Progress Slider
        ↓
ActionClipTimeMap.SampleSeconds()
        ↓
ClipPreviewSession.Seek()
        ↓
Preview Draw
```

这个基础值得保留。

但是从源码中也能确认几个需要进一步处理的问题：

| 当前设计                   | 后续需要改善的地方           |
| ---------------------- | ------------------- |
| 默认 Inspector           | 缺少可交互时间轴及曲线         |
| 单个进度滑块                 | 无法同时观察多个时间域         |
| 修改属性后释放预览              | 需要更细粒度的预览缓存失效机制     |
| 从 Clip 所在路径加载模型        | 需要支持独立目标角色与骨架选择     |
| 每次 Inspector 绘制调用 Seek | 需要区分界面重绘和真实姿态求值     |
| 拒绝循环动画及原生事件            | 通用素材预览需要独立于旧的动作播放限制 |
| Marker 使用动作进度          | 需要迁移到明确的素材语义与消费者时间域 |

这里分析的是指定历史版本，并非最新云端工作区。

不建议推翻现有预览基础，而应该在完成 ACD Foundation 迁移后，逐渐将它扩展为通用动画资产工作台。

### 二、成熟动画编辑器值得借鉴什么？

| 公开技术资料                         | 值得学习的设计                 |
| ------------------------------ | ----------------------- |
| UE Animation Sequence Editor   | 动画资产、模型预览、曲线及时间轴组织      |
| UE Animation Notifies          | 点标记、持续区间、同步标记           |
| UE Animation Insights          | 动画运行记录与时间轴回溯            |
| Unity AnimationMode            | 编辑模式下的 PlayableGraph 采样 |
| Unity UI Toolkit Editor Window | 自定义编辑器窗口及交互控件           |

Epic Developer Community +4

其中最值得借鉴的是将动画素材、时间轴、预览模型和诊断数据放在同一个操作空间内。

KV 不必照搬 UE 的编辑器，但应该达到类似的制作效率，并利用自己的 ACD 时间映射、运动曲线与实验存档体系形成差异化能力。

### 第三部分：ACD Asset Studio 整体设计

### 三、编辑器应该按照制作工作流组织

我不建议把所有功能都塞进一个 ScriptableObject Inspector。

Inspector 应该保留快速配置能力，而完整的动画生产工作则交给独立的 EditorWindow。

KineVance Asset Studio

01 · Asset Browser

素材搜索、分类、批量操作

02 · Animation Preview

模型预览、骨骼、相机

03 · Timeline

裁剪、标记、接触区间

04 · Curve Editor

时间、速率、XYZ、Yaw

05 · Motion Analysis

步态、速度、轨迹、距离

06 · Comparison

原始、生成及运行姿态对照

07 · Diagnostics

异常检测、逐帧数据

08 · Bake & Archive

分析烘焙、Git 实验档案

这八项能力是同一个工作台中的功能模块，不需要开发八个完全独立的编辑器。

同时建议整个 KV 共用一套基础编辑器组件：

| 公共组件              | 可以复用的系统                      |
| ----------------- | ---------------------------- |
| Timeline View     | ACD、ADS、Transition、DBG       |
| Curve View        | TimeMap、MotionProfile、距离分析   |
| Character Preview | ACD、Mixer、Locomotion、双人演出    |
| Skeleton Overlay  | Mask、IK、Pose Matching        |
| Asset Browser     | Motion Atlas、Motion Database |
| Trace Timeline    | Runtime Debugger、测试回放        |
| Validation Panel  | 所有 KV 资产                     |

尤其是 Timeline View 和 Curve View，未来 ADS 的动作编辑器也会大量使用。

应该复用编辑器基础组件，而不是复用具体业务数据结构。

### 第四部分：完整动画编辑器布局

### 四、ACD Editor 的候选界面

KineVance · Asset Studio

ACD_Run_Pivot180_L

设计原型

Overview

Timeline

Motion

Contact

Compare

Debug

0.5×

Source Time0.350s

Source Normalized43.75%

Contact SemanticLeft Support

Validation待人工复核

静态编辑器设计示意。骨骼姿态、时间轴和分析结果均为假设数据，并非当前 Unity 工程的运行截图。

正式工作台建议采用左侧素材库、中间模型预览、右侧属性面板、底部时间轴的布局。支持面板折叠与尺寸调整，以适应不同屏幕。

### 第五部分：Timeline 时间轴系统

### 五、ACD 时间轴不能只有一种时间

这是编辑器设计中最重要的技术问题之一。

此前 ACD-03 已经确定，动画素材时间与实际动作逻辑时间不是一回事。

| 时间域               | 含义         | 权威来源             |
| ----------------- | ---------- | ---------------- |
| Source Seconds    | 原始素材秒数     | AnimationClip    |
| Source Normalized | 完整素材归一化进度  | AnimationClip    |
| Segment Progress  | 裁剪区间内的进度   | ACD              |
| Playback Seconds  | 本次播放经过时间   | PlaybackInstance |
| Action Progress   | ADS 动作逻辑进度 | ActionClock      |
| Gait Phase        | 共享步态语义相位   | GaitClock        |
| Trace Time        | 实验或实机记录时间  | KV-DBG           |

如果编辑器只显示一个 Progress，那么策划将很难判断自己正在修改哪个时间域。

例如在素材60%处放置一个 Marker，并不意味着它一定会在攻击动作经过60%时触发。

### 六、时间轴应该支持双时间标尺

假设：

* 原始动画时长2秒。

* ACD 截取素材20%至80%。

* 消费者要求在0.6秒内完成播放。

* 相对速率由1线性增加到2。

此时素材范围为0.4至1.6秒。

定义动作归一化进度为 ，则：

F(u)=\\frac{\\int_0^u(1+x)\\,dx}
{\\int_0^1(1+x)\\,dx}
=\\frac{u+0.5u^2}{1.5}

素材时间为：

t_s=0.4+1.2F(u)

### ACD · 双时间轴映射实验

动作进度

50

%

动作时间

### 0.300s

素材时间

### 0.900s

裁剪区间进度

### 41.7%

实际素材播放倍率

### 2.00×

采用固定动作时长与归一化速率积分的数学示例，不包含动态 Attack Speed、Hit Stop 或距离驱动。

这个功能对于战斗动画编辑器尤其重要。

策划能够直接看到：压缩前摇、加快挥刀、延长收势之后，素材中的关键姿态分别落在实际动作时间轴的什么位置。

### 七、建议支持的时间轴操作

| 操作                | 实际效果          |
| ----------------- | ------------- |
| Scrub             | 拖动时间游标        |
| Frame Step        | 按选定采样频率前后检查   |
| Zoom              | 放大某一段动画       |
| Pan               | 移动可见时间范围      |
| Range Selection   | 选择需要分析或预览的区间  |
| Loop Region       | 循环播放局部区间      |
| Snap to Frame     | 吸附至采样帧        |
| Snap to Marker    | 吸附至语义标记       |
| Snap to Curve Key | 吸附至曲线关键点      |
| Domain Switch     | 切换素材、动作、步态等标尺 |

注意，素材标称帧率与实际烘焙采样频率也可能不同。

编辑器应该明确显示当前使用的帧率，不能把所有 Frame 都默认解释为30FPS。

### 第六部分：Timeline 编辑器的实现原理

### 八、时间坐标与屏幕坐标转换

时间轴本质上是一个可缩放的一维坐标系统。

假设：

* 当前可见时间起点为 。

* 每秒对应 个像素。

* 时间轴起始屏幕坐标为 。

则：

x=x_0+(t-t_0)k

反向转换：

t=t_0+\\frac{x-x_0}{k}

关键点、Marker、裁剪区间、播放游标、接触窗口都可以使用这一套坐标转换。

编辑器不应该为每一种轨道单独维护缩放与时间偏移，否则各轨道之间很容易失去对齐。

### 九、Timeline 的数据职责

```text
Timeline
├── TimeDomain
├── Viewport
├── Playhead
├── Selection
├── SnapPolicy
├── TrackCollection
└── EditTransaction
```

其中 TrackCollection 是显示和编辑数据的适配层，不是动画运行时数据的第二份副本。

例如 MarkerTrack 负责显示 ACD 中的 Marker，并将用户拖动结果提交给 ACD 编辑命令。

不应该将 Marker 同时保存在 ACD 和 TimelineTrack 中，再试图维护两份独立数据。

### 第七部分：Marker 与 Window 可视化编辑

### 十、语义标记不能只是 Unity AnimationEvent

此前 ACD-04 已经区分了语义标记与实际 Gameplay 事件。

编辑器应该将不同用途的标记分轨展示。

语义轨道示意。ACD 描述素材的发力、接触、合法入口和出口；实际攻击判定与取消窗口仍归 ADS 管理。

| 轨道类型               | 内容            |
| ------------------ | ------------- |
| Point Track        | 某一时刻的语义事件     |
| Window Track       | 持续时间区间        |
| Contact Track      | 脚跟、脚掌、脚尖接触    |
| Phase Track        | 起势、发力、收势等素材阶段 |
| Entry / Exit Track | 合法匹配入口与出口     |
| Analysis Track     | 自动分析结果        |

### 十一、Marker 必须具有稳定身份

假设一个攻击动作中的 `Strike` Marker 已经被三个 ADS 配置引用。

策划将它从素材0.32秒拖动至0.36秒，引用关系应该继续有效。

因此 Marker 至少应该区分：

| 字段          | 职责        |
| ----------- | --------- |
| MarkerId    | 稳定身份      |
| Semantic    | 语义类型      |
| DisplayName | 策划显示名称    |
| SourceTime  | 素材时间      |
| Origin      | 自动分析或人工标注 |
| Description | 附加说明      |

不能仅使用数组索引作为 Marker 身份。

也不能因为策划将 `Strike` 改名为 `HitPose`，就导致所有绑定失效。

### 十二、裁剪时如何处理原本存在的 Marker？

假设原始素材有五个标记：

| Marker    | 原始素材时间 | 裁剪后状态 |
| --------- | ------ | ----- |
| Prepare   | 0.10s  | 区间外   |
| FootPlant | 0.35s  | 有效    |
| Strike    | 0.55s  | 有效    |
| Recover   | 0.85s  | 有效    |
| Exit      | 1.10s  | 区间外   |

当裁剪范围为0.2至1.0秒时，Prepare 和 Exit 不应该被直接删除。

它们仍然属于原始素材，只是不在当前使用区间内。

编辑器可以灰色显示这些标记，并提示哪些消费者引用因此变得无效。

这能够使裁剪操作保持可逆，也可以避免意外破坏其他使用同一素材的动作。

### 第八部分：Curve Editor 曲线编辑器

### 十三、不要把所有曲线都看成 AnimationCurve

KV 中存在多种性质不同的曲线。

| 曲线                 | 横轴   | 纵轴    | 是否允许编辑          |
| ------------------ | ---- | ----- | --------------- |
| Relative Rate      | 动作进度 | 相对速率  | 是，消费者配置         |
| TimeMap            | 动作进度 | 素材时间  | 生成结果            |
| Root X/Y/Z         | 素材时间 | 位移    | 原始分析只读          |
| Root Yaw           | 素材时间 | 旋转角   | 原始分析只读          |
| MotionProfile      | 动作时间 | 计划位移  | 是，Motion 配置     |
| Distance Map       | 素材时间 | 距离    | 可调整派生设置         |
| Contact Confidence | 素材时间 | 接触置信度 | 可人工覆盖           |
| Fade Curve         | 过渡进度 | 权重    | 是，Transition 配置 |

这里应该延续 ACD-05 中关于三轴 MotionProfile 的研究。

素材原始运动曲线、策划编辑曲线和编译后的运行曲线，应当在编辑器中明确区分。

### 十四、XYZ 三轴 Motion Curve

Motion Curve Inspector

X

Y

Z

虚线：编辑后的运动方案

假设性轨迹。正式编辑器应读取实际原始运动、拟合曲线及人工配置，并标明各自所属资产。

建议支持原始采样点、拟合曲线、人工曲线以及实际运动记录的叠加。

但这不意味着策划在 ACD 中直接编辑 MotionProfile 权威数据。ACD Studio 可以通过独立的资产编辑适配器访问 MotionProfile，并明确当前修改的是哪个资产。

### 十五、曲线编辑应该具备哪些基础能力？

| 功能                     | 用途           |
| ---------------------- | ------------ |
| Keyframe Editing       | 添加、删除、移动关键点  |
| Tangent Editing        | 调整曲线切线       |
| Linear / Step / Smooth | 不同插值语义       |
| Normalize              | 对适用曲线进行归一化   |
| Curve Fitting          | 根据误差阈值拟合采样数据 |
| Error Overlay          | 显示拟合偏差       |
| Derivative View        | 查看速度及加速度     |
| Multi-axis Editing     | 同时检查 XYZ     |
| Monotonic Validation   | 验证可反查曲线      |
| Preset                 | 复用常见动画节奏配置   |

尤其需要注意，速度曲线、位置曲线、归一化时间映射和权重曲线具有不同数学约束。

编辑器必须根据曲线类型选择合法操作，不能允许所有曲线任意使用相同插值。

例如 DistanceTimeMap 要求可反查时，就不能因为自由调整 Hermite 切线而破坏单调性。

### 第九部分：动画速率与实际动作节奏

### 十六、制作攻击动作的慢前摇、快挥刀、长收势

这是 ACD 与 ADS 联合编辑最具有实际价值的能力之一。

### Action Rhythm Lab · 攻击节奏实验

前摇速率

0.55

挥刀速率

2.40

收势速率

0.80

动作总时长

0.90s

相对速率

积分素材进度

| 前摇逻辑时长     | 315ms |
| ---------- | ----- |
| 挥刀逻辑时长     | 180ms |
| 挥刀阶段消耗素材比例 | 46.5% |

分段常量速率数学示例，两条曲线使用不同的纵轴尺度。改变相对速率不会改变固定的逻辑阶段时长，而会改变各阶段对应的素材区间。正式工具需要检查 Strike Marker 是否仍然与实际挥刀姿态匹配。

这里需要特别强调一个制作陷阱。

如果策划仅仅把挥刀速率调高，而不检查素材中的关键发力姿态，那么可能导致真正的挥刀动作提前进入前摇，或者延迟至收势。

因此最终工作台需要同时显示：

素材语义、消费者逻辑阶段、TimeMap 解析结果。

未来 ADS 的编辑器可以使用 ACD Editor 提供的这套时间映射视图，而不必重新实现。

### 第十部分：Character Preview 角色动画预览

### 十七、现有预览系统已经有很好的隔离基础

本轮进一步读取了 [ClipPreviewSession.cs](https://github.com/anna1577623417/3D-ARPG-Template/blob/3b8f4072620daafd08add8764f408b94b805b4e7/Assets/Arpg/Code/Editor/Animation/ClipPreviewSession.cs?utm_source=chatgpt.com)。

实际源码已经包含以下设计：

| 已有实现                             | 技术价值         |
| -------------------------------- | ------------ |
| PreviewRenderUtility             | 独立模型渲染       |
| Preview Scene 检查                 | 避免直接操作正式游戏场景 |
| InstantiatePrefabInScene()       | 在预览场景创建模型    |
| ClipPlayback                     | 复用 KV 自身播放器  |
| Animator.fireEvents = false      | 禁用原生动画事件     |
| Animator.applyRootMotion = false | 当前预览不应用自动根运动 |
| AlwaysAnimate                    | 避免可见性停采干扰    |
| Dispose()                        | 释放播放、模型及渲染资源 |

这比从零开始使用 `SampleAnimation()` 搭建一套独立播放器更符合 KV 的长期架构。

Unity 也提供 `AnimationMode.SamplePlayableGraph()` 作为编辑模式采样入口，需要与 BeginSampling、EndSampling 配合使用。Unity 脚本 API

但考虑到当前 KV 已有独立 Preview Scene 和 ClipPlayback，我建议首先扩展现有方案，而不是立即更换预览后端。

### 十八、预览需要支持四种求值模式

| 模式                | 行为            |
| ----------------- | ------------- |
| Raw Clip          | 检查原始素材        |
| ACD Segment       | 应用素材裁剪及语义     |
| Resolved Playback | 应用消费者时长、速率及过渡 |
| Runtime Replay    | 回放实际运行记录      |

其中前三种可以通过工具实时重新求值。

第四种则需要连接 KV-DBG，使用历史实验档案中真正采集的姿态或运行数据。

重新计算的结果不能冒充历史真实运行结果。

### 十九、模型预览的空间功能

Front View

左右肢体、姿态对称性

Side View

前倾、步幅、重心及脚滑

Top View

转向、根轨迹及 Pivot

Ghost Overlay

两个姿态叠加比较

此外还应该支持自由旋转相机、跟随根节点、固定世界相机、缩放、骨骼选取、关节局部轴、地面网格以及指定身体区域高亮。

其中固定世界相机非常重要。

如果相机一直跟随角色移动，角色就可能看起来在原地跑步，导致我们无法直观检查实际根位移与脚滑。

### 第十一部分：Root Motion 空间预览

### 二十、运动轨迹与动画姿态需要同步显示

Pivot 轨迹预览概念图。正式轨迹来自 ACD Motion Analysis，而不是通过动画名称猜测。

我建议提供三种移动显示方式。

| 预览方式              | 用途                     |
| ----------------- | ---------------------- |
| In-place          | 检查肢体动作本身               |
| Source Trajectory | 按原生根轨迹移动预览模型           |
| Planned Motion    | 按指定 MotionProfile 展示运动 |

以后还可以增加 Actual Runtime Trajectory，读取实机 KCC 记录。

这四种数据应当可以叠加，但不能混淆。

例如 Source Trajectory 是原始动画的运动，而 Planned Motion 可能是策划为了游戏手感编辑后的3米突进，两者不一定相等。

### 第十二部分：Contact Editor 足部接触编辑

### 二十一、自动分析与人工修正应该同时存在

ACD-06 已经建立了步态、脚步相位与足部接触的研究基础。

现在需要将其转化为实际工具。

Contact Editor · Run Cycle

自动接触检测与人工接触修正的双轨布局。曲线与区间均为假设数据。

策划应当能够执行以下操作：

| 操作                 | 用途          |
| ------------------ | ----------- |
| Analyze Contact    | 自动检测接触候选    |
| Inspect Pose       | 检查当前脚部姿态    |
| Adjust Boundary    | 修改落脚或离地时刻   |
| Add Contact        | 添加漏检接触      |
| Remove Override    | 恢复自动检测结果    |
| Mark Unknown       | 标记无法可靠判断的区间 |
| Reanalyze          | 修改参数后重新分析   |
| Preview Phase Sync | 检查步态同步效果    |

特别是 `Mark Unknown` 很有价值。

因为并不是所有动画都能可靠推断支撑状态。例如空中翻转、非人形动作、原地素材以及特殊战斗姿态，自动接触分析可能存在很大歧义。

不能强迫每段动画都拥有完整的左右脚接触数据。

### 第十三部分：与 Locomotion Studio 联动

### 二十二、ACD Editor 不应该负责决定角色何时 Pivot

需要进一步明确编辑器边界。

| ACD Asset Studio | Locomotion Studio |
| ---------------- | ----------------- |
| 标记 Pivot 支撑时刻    | 配置何时选择 Pivot      |
| 提取原始旋转角度         | 配置转向触发阈值          |
| 分析 Start 加速轨迹    | 配置角色起步策略          |
| 标记 Stop 停止点      | 消费实际制动距离          |
| 配置合法循环入口         | 配置入口选择策略          |
| 保存原始步态信息         | 配置角色步态同步          |
| 检查素材质量           | 检查完整操作表现          |

举例来说，一段180° Pivot 动画可以被多个角色复用。

轻型刺客可能在改向120°时就选择它，重甲骑士则可能使用另一种转向策略。

这些差异不能写死在 ACD 内。

ACD 提供经过验证的素材能力，LocomotionProfile 决定怎样使用它们。

### 第十四部分：与 KV-DBG 诊断档案联动

### 二十三、预览器与历史实机数据建立一一对应

这是本轮相对于传统动画编辑器最值得开发的能力。

假设 Codex 发现 `Run_Pivot180_L` 在某次实机实验中出现左脚跳变。

未来的操作路径应该是：

```mermaid
flowchart TD
    A[打开 Git 实验档案] --> B[选择异常视频帧]
    B --> C[FrameMap 定位 PoseSampleId]
    C --> D[读取 Runtime Snapshot]
    D --> E[定位 ACD 与 PlaybackInstance]
    E --> F[恢复素材时间及动画参数]
    D --> G[显示历史真实姿态]
    F --> H[重新采样当前版本]
    G --> I[姿态与数据对照]
    H --> I
```

其中最有价值的是能够从实际运行问题反向跳转至素材编辑器。

不再只是看见角色动作奇怪，然后猜测应该修改哪一段动画。

### 二十四、三路姿态对照

ACD Compare View · 历史实验与当前资产

原始素材

历史实机

当前重新采样

| RunId        | KVDBG-018     |
| ------------ | ------------- |
| PoseSampleId | 26            |
| PlaybackId   | 8             |
| 素材时间         | 0.341s        |
| 历史代码版本       | 示例 Commit A   |
| 当前资产版本       | 示例 Revision B |

虚构实验标识及姿态，仅用于表达工具联动方式。真实比较需要对应的资产版本、骨架、完整混合快照及必要的姿态记录。

这里存在三个不同的对象：

| 对象                | 证据性质          |
| ----------------- | ------------- |
| Source Preview    | 当前或指定版本的原始素材  |
| Historical Pose   | 历史实验中已经采集的姿态  |
| Re-evaluated Pose | 使用当前代码重新计算的姿态 |

如果历史日志只保存了 ClipTime 和 Weight，而没有保存完整姿态、Avatar、IK 历史以及相关运行状态，那么可能只能进行部分重建。

编辑器必须显示重建能力及缺失数据，不能宣称已经准确复现历史姿态。

### 二十五、预览画面的 Debug Overlay

建议 ACD Studio 的预览 HUD 支持按通道开关。

| 通道         | 信息                          |
| ---------- | --------------------------- |
| Identity   | AssetId、RigId、Revision      |
| Time       | ClipTime、Segment、ActionTime |
| Motion     | XYZ、Yaw、速度                  |
| Contact    | 足部语义、接触置信度                  |
| Pose       | 骨骼位置、旋转、差异                  |
| Evaluation | Graph 求值次数、PoseVersion      |
| Trace      | RunId、SampleId、VideoFrameId |
| Validation | 当前异常及原因                     |

导出的 Diagnostic Preview 视频也应该使用同一份数据来源。

这样策划在 Unity 编辑器看到的数据，与 Git 中离线渲染的视频、CSV、JSONL 能够保持一致。

### 第十五部分：批量资产编辑与自动分析

### 二十六、如何管理1800段动画？

Motion Atlas 应当成为 ACD Studio 的素材入口。

而不是要求策划在 Unity Project 窗口中逐个查看动画文件。

建议支持以下批量操作：

| 操作                     | 应用场景       |
| ---------------------- | ---------- |
| Batch Generate ACD     | 为动画库生成素材定义 |
| Batch Classify         | 批量设置动作族    |
| Batch Analyze          | 批量提取运动数据   |
| Batch Rig Check        | 验证骨架兼容性    |
| Batch Contact Detect   | 提取接触候选     |
| Batch Preview Export   | 生成动画图鉴     |
| Batch Validation       | 筛选异常素材     |
| Batch Dependency Check | 检查生成数据过期情况 |

但是批量操作应当具有 Preview / Dry Run 模式。

例如选择100段 Run 动画并执行接触重新分析时，先显示将更新多少生成数据、保留多少人工修正，以及有多少素材无法处理。

不能直接无提示地覆盖资产。

### 第十六部分：编辑事务与 Undo/Redo

### 二十七、商业级编辑器必须支持安全修改

一个常见的 Unity 编辑器问题是：虽然能够修改数据，但 Undo、Redo、重新导入和 Prefab 保存行为不可靠。

ACD Studio 应建立明确的编辑事务。

```text
Begin Edit
    ↓
Capture Original State
    ↓
Temporary Editing
    ↓
Validate Draft
    ↓
Commit or Cancel
    ↓
Invalidate Related Analysis
```

例如拖动一个 Marker 时，鼠标移动过程中可以实时更新预览。

但整个拖动操作应该形成一次合理的 Undo，而不是生成几百条撤销记录。

Unity 的 `SerializedObject`、`SerializedProperty` 与 `Undo.RecordObject()` 提供了资产修改和撤销的基础机制。Unity Docs +2

正式实现可以优先利用 Unity 原生能力，同时为跨资产的批量修改建立统一事务边界。

### 二十八、编辑器的几种数据状态

| 状态       | 含义            |
| -------- | ------------- |
| Draft    | 当前尚未提交的编辑     |
| Valid    | 数据通过基础验证      |
| Invalid  | 存在非法配置        |
| Stale    | 依赖发生变化，分析数据过期 |
| Baking   | 正在重新生成        |
| Ready    | 当前版本具有有效生成结果  |
| Reviewed | 人工复核完成        |

`Reviewed` 与 `Valid` 也不是一回事。

某段动画数据完全合法，但实际表现可能很糟糕，因此仍然需要人工质量验收。

### 第十七部分：预览性能与缓存

### 二十九、编辑器 Repaint 不应自动触发动画求值

现有历史 Inspector 在绘制过程中会调用 `_preview.Seek(seconds)`。

以后如果同时显示曲线、多个模型、时间轴以及骨骼数据，界面重绘频率可能远高于实际动画参数更新频率。

因此应该分离：

| 操作             | 是否通常需要重新求值 |
| -------------- | ---------- |
| 拖动播放游标         | 是          |
| 修改播放速率         | 是          |
| 更换模型或动画        | 是          |
| 修改 Marker 显示名称 | 否          |
| 展开属性面板         | 否          |
| 移动鼠标           | 否          |
| 缩放时间轴          | 否          |
| 旋转预览相机         | 通常只重新渲染    |

可以建立不同类型的 Dirty Flag。

```csharp
[Flags]
public enum PreviewDirty
{
    None       = 0,
    Pose       = 1 << 0,
    Graph      = 1 << 1,
    Camera     = 1 << 2,
    Overlay    = 1 << 3,
    Analysis   = 1 << 4
}
```

这样可以根据修改内容决定最小必要更新。

这与此前 KV-ELS 中减少不必要动画求值的方向一致，但属于编辑器自身的优化，不需要现在重新开启可见性专项。

### 三十、哪些数据应该缓存？

| 缓存数据             | 失效条件                    |
| ---------------- | ----------------------- |
| 骨架绑定             | 更换 Rig 或模型              |
| TimeMap          | 修改裁剪、时长、速率              |
| Root Trajectory  | 修改源动画、导入配置或目标分析骨架       |
| Contact Analysis | 修改对应运动或分析参数             |
| Pose Feature     | 修改素材、骨架或 Feature Schema |
| 缩略图              | 修改素材、模型或渲染配置            |
| 预览姿态             | 修改当前采样请求                |

需要避免简单使用动画名称作为缓存键。

同一个 Clip 可以拥有多个 ACD、多个裁剪区间及不同目标骨架，这些情况必须能够正确区分。

### 第十八部分：Unity 编辑器技术选型

### 三十一、IMGUI 还是 UI Toolkit？

| 技术         | 优势                | 局限              |
| ---------- | ----------------- | --------------- |
| IMGUI      | 现有基础好、快速开发、成熟编辑控件 | 复杂工作台状态管理容易膨胀   |
| UI Toolkit | 更适合大型面板、列表、布局和组件化 | 自定义时间轴及复杂交互仍需开发 |
| 混合方案       | 复用成熟控件，同时构建现代工作台  | 需要管理两个界面体系      |

Unity 官方提供基于 UI Toolkit 的 EditorWindow、自定义控件及指针捕获等机制，可以用于开发具有拖动交互的时间轴。docs.unity.cn +2

我的候选建议是：

UI Toolkit 负责工作台布局、素材列表、属性面板；时间轴、曲线与预览区域根据实际效果选择自定义绘制或复用现有 IMGUI 控件。

不必为了统一技术栈，立即重写当前已经正常工作的 Inspector 和 Preview Session。

### 三十二、编辑器模块组织

```text
KineVance.Editor
├── Foundation
│   ├── Timeline
│   ├── CurveView
│   ├── AssetSelection
│   ├── EditTransactions
│   └── Validation
├── Preview
│   ├── PreviewSession
│   ├── PreviewCamera
│   ├── PoseComparison
│   └── DebugOverlay
├── AssetStudio
│   ├── ClipEditor
│   ├── MarkerEditor
│   ├── MotionAnalysis
│   └── ContactEditor
├── Production
│   ├── AssetBrowser
│   ├── BatchProcessor
│   └── BakeQueue
└── Diagnostics
    ├── TraceReader
    ├── FrameMap
    └── ArchiveBrowser
```

这是逻辑目录建议，不代表必须为每个功能创建单独程序集。

Runtime 中继续保留真正的时间映射、合法性验证、播放及分析数据契约，Editor 负责组织制作操作。

### 第十九部分：策划实际制作案例

### 三十三、案例 A：制作一段具有快慢刀节奏的攻击

* 从 Motion Atlas 中选择合法的剑术动画。

* 建立 ACD，裁剪掉不需要的准备与结束姿态。

* 逐帧标记 Prepare、Strike、Recover 等素材语义。

* 通过消费者绑定配置0.8秒动作时长与相对速率曲线。

* 利用双时间标尺检查实际发力时刻。

* 导出素材、曲线、Marker 和诊断预览，交由 ADS 完成攻击判定配置。

最终策划不需要修改动画代码，就能够制作不同节奏的攻击。

### 三十四、案例 B：制作一个新的 Pivot 动画

| 制作阶段 | 操作                   |
| ---- | -------------------- |
| 素材检查 | 比较原始动画和目标骨架          |
| 运动分析 | 查看 XYZ、Yaw、速度        |
| 接触标记 | 修正关键支撑脚              |
| 阶段划分 | 标记制动、旋转、重新发力         |
| 时间映射 | 检查分段距离匹配合法性          |
| 合法入口 | 设置可选择的入口范围           |
| 导出   | 加入 LocomotionProfile |
| 验证   | 使用真实连续输入序列测试         |

### 三十五、案例 C：修复历史实机中的硬切

策划通过 KV-DBG 打开历史实验，定位出现硬切的视频帧。

编辑器显示当时使用的 ACD、目标动画入口、播放时间与混合权重，并与当前版本进行对照。

修改合法入口或相关过渡配置后，重新执行相同输入序列。

最后在 Git 中保存新的 Run，保留原有实验作为基准。

这才是真正能够不断提高动画品质的制作闭环。

### 第二十部分：正式开发优先级

### 三十六、第一版不要试图做成完整动画 DCC 软件

KV 的主要目标是动画资产使用、分析与实时播放，而不是替代 Blender、Maya 或 MotionBuilder。

建议将编辑器施工分成五个阶段。

| 阶段  | 交付能力                                 |
| --- | ------------------------------------ |
| E0  | ACD Inspector、Foundation 数据迁移、现有预览兼容 |
| E1  | 独立模型预览、时间轴、裁剪、Marker、Undo            |
| E2  | 多时间域、速率、XYZ、Yaw、距离及接触分析              |
| E3  | 多模型对照、批量分析、Motion Atlas、增量烘焙         |
| E4  | KV-DBG 档案浏览、逐帧追溯及历史对照                |
| E5  | 高级 Locomotion、Pose Search、MM 专用分析视图  |

其中 E0 至 E2 应该优先完成。

尤其是统一 Timeline 和真实预览能力，它们能够直接服务于后续 ADS 动作可视化编辑，不需要等整个商业插件完成才产生价值。

### 第二十一部分：策划向能力总结

### DCS-ACD09 · 可视化动画生产能力

| 编号   | 策划能够完成什么     | 解决的问题                |
| ---- | ------------ | -------------------- |
| DC01 | 可视化裁剪动画      | 手工计算素材百分比            |
| DC02 | 多时间域同步编辑     | 动作时间与素材时间混淆          |
| DC03 | 逐帧配置 Marker  | 无法准确定位关键姿态           |
| DC04 | 编辑语义窗口       | 难以描述持续动作阶段           |
| DC05 | 制作动画速率方案     | 无法直观看到动作节奏           |
| DC06 | 查看 XYZ 和 Yaw | 原始运动轨迹不可见            |
| DC07 | 查看速度与距离映射    | 起停及 Pivot 难以分析       |
| DC08 | 配置足部接触       | 自动分析缺少人工修正           |
| DC09 | 更换预览角色       | 每次适配模型需要重新测试场景       |
| DC10 | 对比多个动画姿态     | 无法直观检查重定向及过渡         |
| DC11 | 批量制作 ACD     | 大规模素材维护成本过高          |
| DC12 | 追溯真实运行帧      | 视频与动画日志脱节            |
| DC13 | 保存历史实验档案     | 修改后无法回溯旧结果           |
| DC14 | 安全撤销及重新分析    | 编辑操作容易破坏既有数据         |
| DC15 | 复用编辑器组件      | ADS、KV、Motion 重复开发工具 |
| DC16 | 自动检查资产品质     | 只能依赖人工逐段检查           |

\*\*最终策划验收目标：\*\*给策划一批动画素材，他能够独立完成动画选择、裁剪、语义标记、运动分析、接触修正、预览及 ACD 生成，并将实际运行问题反向定位到对应的素材和时间位置。

### 第二十二部分：工程验收矩阵

ACD-09 · 编辑器验收

待实施、待验证

### 0/18

EDIT-AT01 · 预览隔离

关闭预览后不改变正式场景及模型资产。

EDIT-AT02 · 资源释放

切换素材、关闭窗口及脚本重载后无预览资源泄漏。

EDIT-AT03 · 时间标尺

素材、裁剪及消费者时间能够准确转换。

EDIT-AT04 · 曲线一致性

编辑器曲线与Runtime TimeMap结果一致。

EDIT-AT05 · 静默采样

拖动时间游标不派发Gameplay事件。

EDIT-AT06 · 循环预览

正确预览循环素材及区间边界。

EDIT-AT07 · Marker身份

移动及重命名Marker不破坏合法引用。

EDIT-AT08 · 接触区间

支持跨循环边界的接触窗口。

EDIT-AT09 · 曲线合法性

非法或不可反查曲线能够准确诊断。

EDIT-AT10 · Undo/Redo

一次拖动形成合理的撤销事务。

EDIT-AT11 · 增量分析

只重新生成依赖发生变化的分析结果。

EDIT-AT12 · 人工修正

自动重新分析不覆盖已有人工数据。

EDIT-AT13 · 批量处理

支持预检、失败隔离及结果报告。

EDIT-AT14 · 预览求值

普通UI重绘不产生无必要的Graph Evaluate。

EDIT-AT15 · 跨骨架预览

正确区分源骨架与目标Avatar。

EDIT-AT16 · 历史帧定位

通过FrameMap查询实际Runtime记录。

EDIT-AT17 · 证据区分

历史真实姿态与重新采样结果明确分离。

EDIT-AT18 · 策划制作

不修改核心C#即可完成攻击及Pivot素材配置。

复制验收矩阵

### 第二十三部分：新增候选技术决议

### ACD-R253—R262 · 编辑器基础与时间轴

| 编号   | 候选决议                                 |
| ---- | ------------------------------------ |
| R253 | 建立统一 ACD Asset Studio                |
| R254 | Inspector 保留快速使用入口                   |
| R255 | Timeline、CurveView、Preview 作为可复用编辑组件 |
| R256 | 编辑器与 Runtime 共用数据解析及验证规则             |
| R257 | Timeline 明确区分多个时间域                   |
| R258 | 支持统一缩放、平移及吸附                         |
| R259 | Marker 与 Window 具有独立语义轨道             |
| R260 | Marker 使用稳定身份而非数组索引                  |
| R261 | 裁剪区间变化不直接删除原始素材标记                    |
| R262 | 编辑器允许检查时间域之间的反向映射                    |

### ACD-R263—R272 · 曲线、分析与预览

| 编号   | 候选决议                                |
| ---- | ----------------------------------- |
| R263 | 不同曲线类型具有独立数学约束                      |
| R264 | 原始、生成及人工曲线明确分层                      |
| R265 | 支持曲线拟合误差及导数检查                       |
| R266 | 优先扩展已有隔离式 Preview Session           |
| R267 | 预览支持不同目标模型及 Avatar                  |
| R268 | 区分原始素材、ACD、消费者播放及历史回放               |
| R269 | 支持原地、原生轨迹及计划运动预览                    |
| R270 | 接触编辑支持自动分析与人工覆盖                     |
| R271 | ACD Studio 与 Locomotion Studio 职责分离 |
| R272 | UI 重绘与动画求值分离                        |

### ACD-R273—R282 · 诊断与生产流程

| 编号   | 候选决议                        |
| ---- | --------------------------- |
| R273 | 编辑器兼容 KV-DBG 实验档案协议         |
| R274 | 通过 FrameMap 追溯实际姿态采样        |
| R275 | 历史姿态与重新求值结果明确区分             |
| R276 | Debug Overlay 与诊断视频使用统一数据来源 |
| R277 | 支持素材目录及批量编辑                 |
| R278 | 批量操作具有预检及失败隔离               |
| R279 | 编辑操作支持事务、Undo 及 Redo        |
| R280 | 分析缓存按照实际依赖增量失效              |
| R281 | 预览资源具有明确所有权及释放协议            |
| R282 | 策划制作效率与 Runtime 正确性共同验收     |

此前累计

### 252

本轮新增

### 30

累计候选决议

### 282

### 第二十四部分：ACD 总体研究进度

ACD 主线研究

### 10 / 12

### 83.3%

ACD-00 · 系统导论

ACD-01 · 素材定义与职责边界

ACD-02 · 数据结构与消费者绑定

ACD-03 · TimeMap 与时间控制

ACD-04 · Marker 与动画语义

ACD-05 · 三轴运动与根运动分析

ACD-06 · 步态分析与足部接触

ACD-07 · Locomotion 动画语义与转向

ACD-08 · 资产导入与骨骼重定向

ACD-09 · Editor 与可视化生产

ACD-10 · Motion Matching 数据基础

ACD-11 · 数据编译、缓存与迁移

### 下一章 · ACD-10：Motion Matching 动画数据基础

下一章将开始研究完整 Motion Matching 所需要的素材数据基础，但暂时不急于实现完整 MM Runtime。

| 研究主题                  | 核心问题            |
| --------------------- | --------------- |
| Motion Database       | 如何组织大量动画及采样帧    |
| Feature Schema        | 应该提取哪些骨骼和运动特征   |
| Pose Feature          | 如何表达当前身体姿态      |
| Velocity Feature      | 如何表达动作运动趋势      |
| Trajectory Feature    | 如何表达未来移动路径      |
| Feature Normalization | 不同物理量如何比较       |
| Temporal Sampling     | 应以怎样的频率烘焙特征     |
| Searchable Range      | 哪些动画帧允许作为搜索入口   |
| Motion Mirroring      | 如何利用左右镜像扩大素材覆盖  |
| Database Partition    | 按角色、武器及动作族组织数据库 |
| Feature Compression   | 如何降低数据量及搜索成本    |
| Dataset Validation    | 如何检查动画数据库的覆盖率   |
| Search Diagnostics    | 如何解释候选代价及选择结果   |

届时会结合 GASP、Naughty Dog 的公开技术分享、Motion Matching 论文以及此前 LMX-09 的姿态匹配研究。

\*\*本轮研究边界：\*\*实际重新读取了历史提交 `3b8f407` 中的 ACD 定义、Inspector、TimeMap 和 ClipPreviewSession 四个源码文件，并检索了 Unity 与 Epic 官方编辑器技术文档。未修改仓库、未运行 Unity、未核查最新云端工作区。上述编辑器布局、交互实验、模块命名及开发阶段属于候选设计，ACD Foundation 原有施工授权保持不变。

本章最重要的结论是：

ACD Editor 不应该只是一个动画资产属性编辑器，而应该成为连接原始动画、素材分析、策划制作、Runtime 表现与历史实验数据的统一工作台。

以后 AI 修改动画系统，策划检查实际表现，程序员分析运行时问题，都可以围绕同一套动画数据及可追溯的实验依据开展工作。


思考了 1m 33s

### ACD-10 · Motion Matching 动画数据基础

Motion Database · Feature Schema · Trajectory · Feature Baking · Dataset Validation

ACD 主线研究进度 · 本章目标

### 11 / 12

### 91.7%

继承 ACD-R001—R282，本轮从 R283 开始。重点研究 MM 的数据基础，不提前启动完整 MM Runtime 施工。

此前的 LMX 专项已经研究了高级规则驱动 Locomotion，包括 Start、Stop、Restart、Pivot、Distance Matching、Pose Matching 和 Inertialization。

现在我们开始为 Motion Matching（以下简称 MM）建立素材层基础。

如果未来真的拥有1800段经过授权、适配及验证的动画，应该如何让程序理解这些动画，而不是仅仅知道它们的文件名称和时长？

这涉及一个重要的认知转变。

传统动画系统主要由开发者告诉程序应该播放哪段动画；Motion Matching 则需要让程序能够根据当前姿态和运动需求，在大量动画数据中寻找合适的播放入口。

而 ACD 正好可以成为连接原始动画与运动检索数据库的基础设施。

### 一、MM 并不等于一个更高级的动画状态机

| 对比   | 规则驱动 Locomotion | Motion Matching |
| ---- | --------------- | --------------- |
| 选择依据 | 状态、阈值、动作语义      | 当前姿态、未来轨迹、检索代价  |
| 选择粒度 | 动画或预设入口         | 合法的素材采样时刻       |
| 动画过渡 | 人工配置、规则解析       | 自动选择后执行过渡       |
| 素材规模 | 少量专用动作也可运行      | 通常需要更丰富的运动覆盖    |
| 策划控制 | 显式规则            | 数据库范围、特征权重及约束   |
| 核心难点 | 状态组合与过渡规则       | 数据品质、覆盖率、检索和稳定性 |

但是两者并不互斥。

实际上，Epic 的 GASP 官方文档明确说明，它使用 Chooser 先选择适合当前运动条件的 Pose Search Database，再进行 Motion Matching；同时保留起步、停止、Pivot、原地转向等运动条件判断。Epic Developer Community

这个设计非常值得 KV 借鉴。

高级 Locomotion 的语义规则可以用于限定搜索范围，而 Motion Matching 则在合法范围内自动选择更自然的动画。

所以此前整个 LMX 研究并不会因为引入 MM 而失去价值。

### 二、公开研究资料

| 技术资料                                                          | 重点研究内容                         |
| ------------------------------------------------------------- | ------------------------------ |
| Motion Matching and the Road to Next-Gen Animation · GDC 2016 | 当前姿态与未来运动需求联合检索                |
| Motion Matching in The Last of Us Part II · GDC 2021          | 实际商业游戏的生产实践                    |
| Introducing Learned Motion Matching · Ubisoft La Forge        | MM 基本算法及学习式压缩方向                |
| Epic Motion Matching 官方文档                                     | Schema、采样、数据库、归一化              |
| GASP 官方技术文档                                                   | 搜索范围选择、Pose History、Trajectory |
| Motion Matching Debugging                                     | 候选评分与特征代价分解                    |

gdcvault.com +5

这些资料共同支持一个重要方向：MM 的关键不只是搜索算法，而是如何建立可比较、可查询、具备充分运动覆盖的数据集。

### 第三部分：Motion Matching 的完整数据链路

### 三、未来 KV 的 MM 架构应该是什么样的？

离线生产端

AnimationClipACDMotion AnalysisFeature Baking

运行时查询端

Player InputKCC MotionPose HistoryTrajectory Prediction

Motion Database

Query Vector

Motion Search

候选过滤 · 特征距离 · 最优入口

KV Playback & Transition

播放选定 ACD 及素材时间

Pose Processing

Inertialization · Warping · Foot Lock

本章重点研究左侧的离线生产端，以及数据库和运行时查询之间的数据契约。

ACD 不负责执行 Motion Matching 搜索。

它负责提供足够可靠的素材数据，使未来任何合法的搜索算法都能够使用这些数据。

### 四、MM 的核心其实是一个最近邻搜索问题

假设当前角色正在向前跑，玩家突然向左输入移动。

系统需要寻找一个动画时刻，同时满足：

* 当前身体姿态与正在播放的姿态相近。

* 双脚的运动趋势兼容。

* 接下来能够逐渐向左移动。

* 角色未来朝向符合当前控制模式。

* 该动画时刻允许作为切换入口。

我们将这些条件表达成一个向量：

q=(q_1,q_2,\\ldots,q_d)

数据库中每个候选动画时刻也具有同样结构的特征向量：

x_i=(x_{i1},x_{i2},\\ldots,x_{id})

最基本的选择问题就是：

i^\*=\\arg\\min_{i\\in\\mathcal V}
\\sum_{j=1}^{d}w_j(q_j-x_{ij})^2

其中：

| 符号  | 含义             |
| --- | -------------- |
|     | 当前运行时查询向量      |
|     | 第 i 个候选动画时刻的特征 |
|     | 特征维度           |
|     | 特征权重           |
|     | 当前合法的候选集合      |
|     | 最低代价候选         |

这是数据结构与算法层面的本质。

Motion Matching 的核心可以从线性最近邻搜索开始，不需要神经网络，也不需要首先实现复杂的人工智能系统。

当然，找到数学距离最小的候选，不一定等于找到视觉表现最好的动作。整个数据设计就是为了让这个数学距离尽可能接近我们真正关心的动画品质。

### 第四部分：Motion Database 数据库结构

### 五、数据库中存储的并不是1800个动画文件本身

假设我们有三段素材：

| ACD         | 时长   | 30Hz候选采样 |
| ----------- | ---- | -------- |
| Run_Forward | 0.8s | 24       |
| Run_Stop_L  | 0.6s | 18       |
| Pivot180_L  | 1.0s | 30       |

在不额外包含终点、暂不排除非法入口的条件下，这三段动画就可以生成72个候选采样点。

每个候选采样点具有两类数据：

* 用于搜索的特征向量。

* 用于定位真实素材的索引信息。

采样点组织示意，图中矩形数量不代表实际72个候选。

因此 Motion Database 应当与动画资源本身分离。

| 数据组件                       | 保存内容          |
| -------------------------- | ------------- |
| Motion Database Definition | 策划配置的素材集合     |
| Feature Schema             | 特征提取规范        |
| Feature Matrix             | 已烘焙的特征矩阵      |
| Sample Index               | 每行特征对应的素材位置   |
| Normalization Data         | 归一化参数         |
| Search Index               | 可选的加速结构       |
| Database Manifest          | 版本、依赖、统计及验证结果 |

其中 AnimationClip 仍然负责提供真正的动画姿态。

第一版 KV 没有必要将完整骨骼动画再复制一遍到 MM 数据库中。

### 六、一个候选采样点应该包含什么？

下面是候选数据契约，不是当前工程已经实现的接口。

```csharp
public struct MotionSample
{
    public int ClipIndex;
    public int FeatureRow;

    public float SourceSeconds;

    public int SegmentIndex;
    public MotionSampleFlags Flags;
}
```

`ClipIndex` 指向数据库内部的 ACD 引用表，而不是使用动画名称查找资源。

`FeatureRow` 指向特征矩阵。

`Flags` 可以用于描述镜像、循环、合法入口、接触信息是否有效等属性。

数据库重新烘焙后，内部行号可能发生变化，因此不能将 FeatureRow 作为永久的素材身份。

长期存档应该同时保存数据库版本、ACD 稳定身份、素材时间、镜像状态及对应的资源版本。

### 第五部分：Feature Schema 特征模式

### 七、为什么不直接比较所有骨骼？

如果角色拥有70根骨骼，每根骨骼都比较位置、旋转及速度，那么一个采样点可能具有数百维特征。

但对于普通 Locomotion，很多骨骼并不能显著帮助我们判断下一步应该播放什么。

例如手指、眼睛和面部骨骼，通常不是判断跑步 Pivot 的关键依据。

Ubisoft 的公开 Motion Matching 技术文章展示了一组紧凑的移动特征：足部位置、足部速度、髋部速度以及未来根轨迹和朝向。ubisoft.com

这个思路适合 KV 的第一版实现。

不是追求尽可能多的特征，而是选择真正能够区分运动行为的特征。

### 八、KV 第一版 Feature Schema 候选

我建议首先采用27维的基础移动 Schema，作为独立实验起点。

双脚位置

6维

双脚速度

6维

骨盆速度

3维

未来轨迹位置

6维

未来角色朝向

6维

基础特征总维度

### 27

这是一个与公开研究方向一致的候选 Schema，但不代表我们必须使用相同的特征权重、采样时间或实现代码。

| 特征通道                     | 表达内容        | 维度  |
| ------------------------ | ----------- | --- |
| LeftFootPosition         | 左脚角色参考空间位置  | 3   |
| RightFootPosition        | 右脚角色参考空间位置  | 3   |
| LeftFootVelocity         | 左脚运动速度      | 3   |
| RightFootVelocity        | 右脚运动速度      | 3   |
| PelvisVelocity           | 骨盆运动速度      | 3   |
| FutureTrajectoryPosition | 三个未来时刻的XZ位置 | 6   |
| FutureFacingDirection    | 三个未来时刻的XZ方向 | 6   |
| 合计                       |             | 27  |

左右脚支撑状态、武器姿态、移动模式等信息，可以先作为独立的候选过滤条件和语义元数据，而不是全部塞进数值特征向量。

### 九、不同动作类型需要不同的 Schema

| 应用场景  | 优先特征           |
| ----- | -------------- |
| 自由移动  | 双脚、骨盆、未来根轨迹    |
| 锁敌移动  | 双脚、移动轨迹、独立角色朝向 |
| 原地转身  | 脚部支撑、骨盆、累计朝向   |
| 攀爬    | 双手、双脚、接触目标     |
| 攻击恢复  | 武器、手臂、骨盆、支撑    |
| 四足生物  | 四肢、躯干、移动轨迹     |
| 漂浮机器人 | 身体速度、姿态、未来轨迹   |

Epic 官方文档也允许 Pose Search Schema 根据具体任务选择骨骼和特征通道，例如普通移动关注足部，攀爬则可以关注手部。Epic Developer Community

因此 KV Core 应当支持通用的特征描述，而不是在内部写死左右脚、27维及三个未来采样点。

### 第六部分：参考坐标空间

### 十、位置特征必须消除不相关的世界信息

同一个角色在地图不同位置、不同朝向奔跑，不应该因此得到完全不同的姿态特征。

设：

* 当前根位置为 。

* 当前参考朝向为 。

* 足部世界位置为 。

则足部特征为：

p_f(t)=R_r(t)^{-1}
\[P_f(t)-P_r(t)\]

这是当前角色参考空间下的足部位置。

对于未来轨迹，也应使用当前时刻的参考根坐标系进行转换：

T_p(t,h)=R_r(t)^{-1}
\[P_r(t+h)-P_r(t)\]

其中 表示未来时间偏移。

注意这里使用的是 ，而不是每个未来时刻自身的 。

否则未来移动方向将失去统一的比较基准。

### 十一、速度特征是一个非常容易实现错误的地方

下面两种速度并不相同。

第一种是将世界速度表达在角色参考坐标系中：

v_f^A=R_r^{-1}\\dot P_f

第二种是足部相对于角色根的局部位置变化速度：

v_f^B=\\frac{d}{dt}
\\left\[R_r^{-1}(P_f-P_r)\\right\]

第二种除了消除根平移，还包含旋转参考系变化带来的影响。

考虑角色正在以4m/s向前跑，某只脚稳定踩在地面。

| 速度定义         | 理想结果    |
| ------------ | ------- |
| 脚的世界速度       | 约0m/s   |
| 脚相对匀速前进角色的速度 | 约向后4m/s |

两个结果都可能正确，只是含义不同。

如果离线数据库使用第一种定义，而 Runtime 查询使用第二种定义，搜索代价就会出现系统性错误。

因此 Feature Schema 必须记录：

* Position Space。

* Velocity Convention。

* Root Translation Policy。

* Facing Reference。

* 时间差分方式与采样间隔。

离线烘焙与运行时查询必须使用相同的特征数学定义。

这比一开始采用什么搜索加速算法更重要。

### 第七部分：Trajectory Feature 未来运动轨迹

### 十二、为什么 MM 必须知道未来？

假设角色当前正在向前跑。

仅根据当前姿态进行搜索，最匹配的候选很可能仍然是向前跑。

但玩家已经输入了反向移动。

如果不考虑未来运动需求，搜索算法就无法知道角色应该开始制动、转身及重新发力。

这就是 Trajectory Feature 与普通 Pose Matching 的根本区别。

期望未来轨迹

候选 Pivot

持续 Run

在这个示例中，持续 Run 的当前姿态可能更相似，但是 Pivot 的未来轨迹更符合玩家需求。

因此搜索算法可以容忍一定程度的初始姿态差异，选择具有更合适运动趋势的动画，再通过 Inertialization 改善衔接。

### 十三、未来轨迹应该取几个采样点？

第一版建议测试三个未来时间偏移：

| 采样时刻   | 主要表达          |
| ------ | ------------- |
| +0.25s | 即将发生的短期运动变化   |
| +0.5s  | 起步、制动与改向趋势    |
| +1.0s  | 更完整的移动方向及目标趋势 |

这些时间是 KV 的候选实验参数，不是行业标准。

预测时间过短，可能无法区分 Pivot 和普通 Moving Turn；预测时间过长，又可能导致角色过度关注远期路径，降低对突然输入变化的适应能力。

因此建议对比不同时间范围，并分别设置各采样点权重。

### 十四、自由移动与锁敌移动必须区别处理

Free Locomotion

移动方向与角色朝向通常接近。

Lock-on Locomotion

角色面向目标，同时沿其他方向移动。

移动方向

角色朝向

这是 ARPG 必须重视的特征设计。

如果未来轨迹只保存角色移动方向，而不保存未来 Facing，那么 MM 就很难正确区分：

* 朝前奔跑。

* 面向敌人向后撤退。

* 面向敌人向左侧移。

* 角色正在转身但尚未移动。

我建议将 Trajectory Position 和 Trajectory Facing 分别作为独立的特征通道。

朝向可使用XZ平面上的单位方向向量，而不是直接比较欧拉角，以避免359°和1°被认为相差358°的问题。

### 第八部分：运行时轨迹预测的数据边界

### 十五、不能直接把玩家输入方向当作未来轨迹

假设重甲骑士当前以5m/s向前奔跑，玩家突然按下S。

物理角色不一定立即以5m/s向后运动，它可能需要先减速，再改变方向。

因此未来 MM 的查询应当综合以下信息。

| 输入               | 职责         |
| ---------------- | ---------- |
| Desired Velocity | 玩家或AI期望速度  |
| Actual Velocity  | KCC 当前真实速度 |
| Acceleration     | 角色加速能力     |
| Braking          | 角色制动能力     |
| Facing Policy    | 朝向控制策略     |
| Ground State     | 地面及运动状态    |
| Obstacles        | 可选的环境限制    |

一个简化的固定步长预测模型可以表示为：

v_{k+1}=\\operatorname{MoveTowards}
(v_k,v_d,a_k\\Delta t)p_{k+1}=p_k+v_{k+1}\\Delta t

通过多次短步长预测，就能够得到未来0.25、0.5及1秒的位置。

这个模型只是实验基准，尚未包含完整的碰撞、斜坡、加速度方向限制和 KCC 制动策略。

正确的架构应该让 KV 消费外部运动预测结果，而不是在 MM 中偷偷维护一套与实际角色控制器完全不同的物理运动逻辑。

同时，离线烘焙的未来轨迹描述的是素材中的原生运动；运行时轨迹描述的是角色希望或预计发生的运动。两者应当在同一坐标和时间尺度下比较，但不必拥有相同的数据来源。

### 第九部分：Feature Normalization 特征归一化

### 十六、为什么不能直接计算全部特征的欧氏距离？

假设两个候选动画具有以下差异。

| 特征     | 候选A     | 候选B     |
| ------ | ------- | ------- |
| 足部位置误差 | 0.10m   | 0.30m   |
| 足部速度误差 | 0.80m/s | 0.20m/s |

直接将两个数值平方相加，速度特征可能占据主要影响。

但这只是因为速度和位置使用不同单位，并不代表速度真的应该更加重要。

因此需要先进行归一化。

### 十七、三种候选归一化策略

### 方案 A：固定物理误差尺度

例如规定：

* 足部位置差异10cm对应一个参考误差单位。

* 足部速度差异0.5m/s对应一个参考误差单位。

* 未来轨迹位置差异0.3m对应一个参考误差单位。

\\hat{x}_j=\\frac{x_j}{s_j}

优点是策划容易理解，参数具有实际物理意义。

缺点是不同角色和数据集可能需要不同尺度。

### 方案 B：Z-score

计算整个数据库中每一维特征的均值和标准差。

\\hat{x}_j=\\frac{x_j-\\mu_j}
{\\max(\\sigma_j,\\epsilon)}

其中 用于避免零方差导致除零。

这种方式可以减轻不同特征数值范围带来的影响。

但如果某一维几乎没有变化，标准差很小，也可能错误放大噪声。

### 方案 C：按特征通道归一化

对于双脚位置、双脚速度、未来轨迹等自然分组，计算各组的统一尺度。

例如定义一个位置通道：

s_g=\\sqrt{\\frac{1}{d_g}
\\sum_{j\\in g}\\sigma_j^2}

再使用统一的通道尺度进行归一化。

优点是可以避免一个三维位置向量的X、Y、Z方向被分别缩放后，产生不易理解的空间距离变形。

我建议 KV 第一版支持 A 和 C 两种策略，以逐维 Z-score 作为对照实验。

Epic 的 Pose Search 文档同样提供多种数据预处理与按偏差归一化的配置。Epic Developer Community

### 十八、归一化与权重不是一回事

归一化负责让不同物理量具备可比较的尺度。

权重负责表达制作意图。

例如策划认为 Pivot 时保持支撑脚比追踪远期路径更重要，可以提高足部相关特征的权重。

C(q,x)=
\\sum_g \\frac{W_g}{d_g}
\\sum_{j\\in g}
(\\hat q_j-\\hat x_j)^2

这里除以通道维度 ，是 KV 候选设计中的一种策略，用于避免高维通道仅因为包含更多元素而天然具有更大影响。

是否采用这种平均方式，应通过实际搜索结果决定。

### 十九、交互实验：特征权重怎样改变动画选择？

### KV · Motion Search Cost Lab

模拟正在前跑的角色收到大角度改向输入

未来轨迹权重

60%

姿态匹配权重

40

%

Pivot Left

0.196

姿态代价 0.37 · 轨迹代价 0.08

Pivot Right

0.326

姿态代价 0.59 · 轨迹代价 0.15

Moving Turn

0.330

姿态代价 0.18 · 轨迹代价 0.43

继续 Run

0.576

姿态代价 0.06 · 轨迹代价 0.92

加权姿态代价

加权轨迹代价

最低代价候选

### Pivot Left

虚构的归一化代价，仅展示搜索权重如何影响结果，未采集真实动画特征。

你可以逐渐降低未来轨迹权重，观察选择从 Pivot 变回 Moving Turn，再变回持续 Run。

这揭示了 Motion Matching 调参的一个核心矛盾：

| 配置倾向     | 可能表现             |
| -------- | ---------------- |
| 过度重视姿态相似 | 角色迟迟不愿改变运动方向     |
| 过度重视未来轨迹 | 角色频繁跳转至姿态差异较大的动画 |
| 过度重视支撑脚  | 动画选择过于保守         |
| 过度鼓励新候选  | 播放不断重启，运动不稳定     |

因此完整 MM Runtime 还需要引入继续播放代价、重选限制和切换稳定性策略。但这些属于后续 MM 专项，而不是 ACD 素材层的职责。

### 第十部分：Temporal Sampling 特征烘焙采样

### 二十、动画文件帧率与数据库采样率应该分离

假设某个动画原始采样率为60Hz。

MM 数据库仍然可以选择30Hz、60Hz或其他采样率。

| 采样率   | 采样间隔    | 特点             |
| ----- | ------- | -------------- |
| 15Hz  | 66.67ms | 数据较少，但入口较稀疏    |
| 30Hz  | 33.33ms | 第一版候选基准        |
| 60Hz  | 16.67ms | 能提供更细致的入口      |
| 120Hz | 8.33ms  | 数据规模较大，未必有相应收益 |

采样越密集，并不意味着素材本身获得了更多真实动作信息。

例如原始动画只有30Hz关键帧，将其以120Hz重新采样，得到的大部分额外姿态来自原有插值。

建议第一版以30Hz建立搜索数据库，以60Hz或更高频率作为姿态分析的对照组。

### 二十一、速度如何通过离线采样获得？

对于连续位置数据，可以使用中心差分：

v(t)\\approx
\\frac{p(t+\\Delta t)-p(t-\\Delta t)}
{2\\Delta t}

相比只使用当前帧与上一帧，中心差分在平滑轨迹内部通常具有更好的近似精度。

但还需要处理：

| 边界问题    | 候选策略         |
| ------- | ------------ |
| 素材第一帧   | 前向差分或合法前置上下文 |
| 素材最后一帧  | 后向差分或合法后续上下文 |
| 循环接缝    | 使用正确的循环延拓    |
| 非循环动画   | 禁止无条件跨到下一文件  |
| 采样间隔不规则 | 使用实际时间戳      |
| 动画包含噪声  | 可选滤波并保存原始结果  |

如果对具有根位移的 Run 循环进行跨周期差分，还必须正确累计根平移与旋转。

不能简单将动画末尾世界位置与原始第一帧世界位置相减，否则会产生巨大的虚假速度。

### 第十一部分：Searchable Range 合法搜索区间

### 二十二、不是每个动画时刻都可以直接进入

这是完整 MM 数据库中容易被低估的问题。

假设一段 Pivot 动画时长0.8秒。

它可能包含以下三个阶段：

假设性 Pivot 分段。哪些位置可以进入取决于具体素材语义和制作要求。

如果一个角色尚未完成制动，却直接进入 Pivot 最后的反向发力阶段，可能产生非常不自然的运动。

所以要区分：

| 概念                    | 含义                |
| --------------------- | ----------------- |
| Playable Range        | 可以连续播放的素材范围       |
| Searchable Range      | 可以作为新搜索结果的范围      |
| Feature Context Range | 允许用于提取历史及未来特征的上下文 |
| Continuing Range      | 当前已播放动作可以继续推进的范围  |

这四种区间不一定相同。

例如某段动画尾部禁止作为新入口，却完全允许角色从前面连续播放到尾部。

### 二十三、素材末尾没有足够的未来轨迹怎么办？

假设当前候选位于素材0.7秒处，而素材在0.8秒结束。

但 Schema 要求查询未来1秒轨迹。

此时系统不能直接假装剩余的0.9秒运动不存在。

可以选择以下策略。

| 策略                     | 适合场景           |
| ---------------------- | -------------- |
| 排除边界候选                 | 数据不足且不具备可靠后续   |
| Loop Extension         | 经过验证的循环素材      |
| Hold Root              | 明确已经结束移动的 Stop |
| Extrapolation          | 有可靠运动趋势的有限外推   |
| Continuation Reference | 已明确配置后续运动片段    |

所有延拓方式都需要记录来源和有效性。

特别是 Stop 末尾保持根位置不变，具有合理语义；而 Pivot 末尾角色正在重新加速时，强行冻结未来位置则会误导搜索。

不能只在数据库中保存一份数值，却不记录这些数据是实测、循环、外推还是人工配置。

### 第十二部分：Motion Mirroring 动画镜像

### 二十四、是否能通过镜像减少动画制作成本？

这是非常值得投入的一项能力。

例如已经拥有：

* 左脚起步。

* 左脚急停。

* 左向90° Quick Turn。

* 左向180° Pivot。

如果骨架和动作允许镜像，就可能生成相应的右侧变体。

原始 Left Pivot

镜像 Right Pivot

概念示意。实际镜像必须转换骨骼、根运动、接触语义及附加数据。

Epic Pose Search Schema 已经提供 Mirror Data Table 的配置能力，说明镜像可以作为动画检索资源的一部分。Epic Developer Community

### 二十五、镜像并不是把整个模型的Scale X改为-1

真正的骨骼动画镜像需要处理：

| 数据          | 转换要求          |
| ----------- | ------------- |
| 骨骼对应        | 左右语义骨骼交换      |
| 位置          | 关于镜像平面反射      |
| 旋转          | 转换至对应参考坐标基    |
| Root Motion | 平移方向及旋转方向变化   |
| Contact     | 左右脚接触互换       |
| Marker      | 左右语义替换        |
| Trajectory  | 未来轨迹反射        |
| Weapon      | 检查武器及持握是否允许镜像 |

在统一坐标空间中，假设左右方向为X轴。

位置反射可以表达为：

M=
\\begin{bmatrix}
-1&0&0\\\\
0&1&0\\\\
0&0&1
\\end{bmatrix}p'=Mp

对应的旋转矩阵变换为：

R'=MRM^{-1}

实际骨骼的局部旋转还需要处理左右骨骼参考坐标基差异。

因此不能简单地将所有四元数的某个分量取反，就认为完成了通用骨骼镜像。

### 二十六、镜像候选与镜像播放必须配套

这是数据库设计中的关键约束。

如果 KV 烘焙了 Right Pivot 的镜像特征，那么当搜索选中这一行时，Runtime 必须真正能够播放对应的镜像姿态。

不能搜索到右转特征，却直接播放原始左转动画。

有两种路线：

| 路线                | 实现方式                  |
| ----------------- | --------------------- |
| Offline Mirroring | 提前生成镜像 AnimationClip  |
| Runtime Mirroring | 播放原始 Clip 后执行对应骨骼姿态转换 |

第一版我更推荐先验证离线镜像烘焙，因为它更容易预览、分析与保存。

但以下动画默认不宜无条件镜像：

* 单手持剑及盾牌。

* 非对称装备动作。

* 单侧受伤或特定肢体动作。

* 双人处决和严格交互动画。

镜像应该由 ACD 明确授权，并且遵守原素材的派生使用许可。

### 第十三部分：数据库组织与检索范围

### 二十七、1800段动画不应该放进一个无条件搜索的大数据库

建议 KV 采用逻辑分组。

```text
Motion Library
├── Human / Unarmed
│   ├── Free Locomotion
│   ├── Strafing
│   ├── Pivot
│   ├── Turn In Place
│   └── Airborne
│
├── Human / Sword
│   ├── Free Locomotion
│   ├── Combat Strafing
│   └── Recovery
│
└── Robot
    ├── Ground Locomotion
    └── Special Movement
```

这些分类不一定意味着每一个文件夹都需要生成完全独立的物理数据库。

可以共享底层特征矩阵，通过索引范围或过滤条件进行逻辑组织。

### 二十八、采用分组搜索的意义

例如当前角色正在锁敌并持有双手剑。

如果系统允许在所有素材中搜索，那么可能因为脚步特征相似，选出一个没有武器持握姿态的普通奔跑动画。

这种结果数学上可能很优，但游戏语义上不合法。

因此我建议先解决硬性条件，再计算软性代价。

```mermaid
flowchart TD
    A[全部可用动画] --> B[角色与骨架兼容性]
    B --> C[武器与运动模式]
    C --> D[动作语义与合法入口]
    D --> E[当前合法候选集合]
    E --> F[姿态与轨迹特征评分]
    F --> G[最优候选]
```

这与 GASP 使用 Chooser 缩小活动数据库范围的技术方向一致。Epic Developer Community

需要注意，如果不同数据库分别使用自己的归一化统计，那么它们的最终搜索代价未必可以直接横向比较。

对于需要联合搜索的数据库，应该使用兼容 Schema 和统一归一化基准，或者明确采用其他可比较的尺度。

### 第十四部分：数据规模与性能研究

### 二十九、1800段动画实际需要多少特征数据？

### KV · Motion Database 容量实验

动画文件数量

1800

平均动画时长

2.0s

数据库采样频率

15Hz30Hz60Hz

特征向量维度

27维48维96维

假设全部素材具有镜像候选

每角色每秒搜索次数

10

候选采样数量

### 108,000

Float32 特征容量

### 11.12 MiB

单次全量搜索比较项

### 2.92M

每角色每秒比较项

### 29.16M

理论估算，假设素材全部有效且均匀采样，不包含动画文件、元数据、索引、端点额外采样及对齐开销。比较项数量不等于实际CPU指令数或执行时间。

默认参数下：

* 1800段、平均2秒、30Hz，共约108,000个候选。

* 27维Float32特征矩阵约11.12MiB。

* 单次完整线性搜索需要比较约291.6万个特征分量。

如果100个角色都以较高频率搜索整个数据库，开销就可能成为重要问题。

但这不能直接用来推断某个CPU或移动设备的实际帧率，需要在目标平台进行测量。

### 三十、搜索优化应该怎样分阶段进行？

| 阶段  | 技术                      | 价值           |
| --- | ----------------------- | ------------ |
| P0  | 暴力线性搜索                  | 建立正确性基准      |
| P1  | 语义分组及候选过滤               | 减少搜索范围       |
| P1  | 提前退出距离累加                | 避免计算明显较差的候选  |
| P2  | Burst / SIMD            | 加速数值运算       |
| P2  | AABB 分组剪枝               | 排除不可能更优的特征区域 |
| P3  | PCA + KD-Tree           | 降维及候选索引      |
| P3  | 量化、近似最近邻                | 内存和搜索成本控制    |
| P4  | Learned Motion Matching | 独立机器学习研究     |

第一版应当使用 Float32 和线性搜索，确保数据格式、候选过滤、排序及特征权重正确。

之后所有加速算法都应该与这一基准比较。

例如 PCA 降维后可能改变候选距离排序，因此需要验证 Top-K 召回率，并考虑用原始完整特征对候选重新评分。

不要在基础特征定义还没有稳定时就开始研究神经网络替代数据库。

### 第十五部分：Dataset Coverage 数据集覆盖率

### 三十一、动画数量并不代表运动覆盖率

这是我认为整个 MM 资产生产过程中最应该强调的事情。

即使拥有1800段动画，也可能仍然缺少关键运动行为。

例如存在大量不同风格的前跑，却没有从高速前跑立即转向后方的制动和 Pivot 素材。

那么 Motion Matching 仍然无法凭空生成高质量的反向动作。

Motion Coverage Matrix

虚构素材分布，用于演示覆盖率工具，不代表 GASP 或当前 KV 的实际动画资源统计。0表示此示例中没有对应素材。

一个真正有价值的 Motion Database Analyzer 应该回答：

| 覆盖率维度        | 要检查的问题              |
| ------------ | ------------------- |
| Speed        | 不同速度是否具有合适素材        |
| Direction    | 前后左右及斜向是否覆盖         |
| Acceleration | 不同起步及加速需求           |
| Braking      | 不同速度下的停止            |
| Turn Angle   | 45°、90°、135°、180°转向 |
| Support Foot | 左右支撑是否都有变体          |
| Gait Phase   | 是否有适合不同步态阶段的入口      |
| Facing       | 自由移动与锁敌方向           |
| Equipment    | 武器及装备姿态             |
| Transition   | 不同运动族之间是否存在自然连接     |

但数量统计还不够。

即使某类素材拥有10段动画，也不代表它们真的覆盖了用户需要的所有姿态与轨迹。

### 三十二、使用独立查询集检测数据库盲区

我建议建立 `Motion Query Test Set`。

它不是从数据库随机挑选几行，然后要求数据库把自己找回来。

而是独立生成实际可能发生的运动需求。

例如：

| 测试查询 | 当前条件    | 未来需求   |
| ---- | ------- | ------ |
| Q01  | 静止、左脚支撑 | 向前起步   |
| Q02  | 前跑4m/s  | 左转90°  |
| Q03  | 前跑6m/s  | 180°反向 |
| Q04  | 制动中     | 重新加速   |
| Q05  | 面向敌人    | 向右侧移   |
| Q06  | 攻击收势    | 恢复奔跑   |

然后计算每个查询的最低候选代价：

C_{\\min}(q)=\\min_{x_i\\in\\mathcal V}C(q,x_i)

如果一组常见的合法运动需求长期具有很高的最低代价，就可能说明：

* 动画素材缺失。

* 候选过滤过严。

* 特征定义存在问题。

* 归一化或权重不合理。

* 运动预测超出了角色真实能力。

因此覆盖率分析应该作为问题诊断工具，而不是自动断定素材好坏。

### 第十六部分：Motion Database Editor

### 三十三、MM 数据生产应该纳入统一 Asset Studio

不必重新开发完全独立的动画资产工具。

可以在 ACD-09 的 Asset Studio 中增加 Motion Database 工作区。

KineVance · Motion Database Studio

Human_FreeLocomotion · 候选界面

动画素材

### 25

合法检索帧

### 1,248

Feature SchemaLocomotion-27

采样率30Hz

Feature Channels

Foot Position

6D

0.8

Foot Velocity

6D

1.0

Pelvis Velocity

3D

1.0

Trajectory Position

6D

1.3

Trajectory Facing

6D

1.1

Database Validation

| 骨架兼容性 | 25/25 |
| ----- | ----- |
| 非法特征  | 0     |
| 镜像变体  | 8     |
| 覆盖率缺口 | 高速反向  |

所有素材数量、权重及验证结果均为假设数据，仅表达未来工具形态。

这个工作区应该具备以下能力。

| 功能                  | 实际用途             |
| ------------------- | ---------------- |
| Schema Editor       | 选择特征骨骼、参考空间和采样方式 |
| Database Browser    | 查看加入数据库的 ACD     |
| Search Range Editor | 标记允许及禁止的入口       |
| Feature Inspector   | 逐帧查看特征数值         |
| Trajectory Preview  | 查看候选未来轨迹         |
| Mirror Preview      | 验证左右镜像           |
| Coverage Analyzer   | 检查动作覆盖缺口         |
| Query Test          | 对指定运动需求运行离线搜索    |
| Cost Inspector      | 解释每个候选的评分        |
| Bake Report         | 检查分析数据及版本        |

这样即使完整 MM Runtime 尚未开发，我们也可以提前验证动画数据库是否具备合理的搜索能力。

### 第十七部分：与 KV-DBG 的诊断协议结合

### 三十四、未来 MM 选择动画时应该记录什么？

此前你提出每次离线动画实验、Runtime Debug 信息和视频都需要能够存档在 Git。

MM 的搜索过程尤其适合采用这套诊断架构。

一旦角色选择错误，不能只看到某个动画名字发生变化。

应该记录足够的信息解释为什么选择了它。

| Trace Channel    | 记录内容            |
| ---------------- | --------------- |
| Database         | 数据库ID、版本、Schema |
| Query            | 当前姿态特征、未来轨迹     |
| Candidate Filter | 合法候选范围、过滤原因     |
| Search           | 搜索算法、候选数量、耗时    |
| Top Candidates   | 最优若干候选及分项评分     |
| Selection        | 最终选择的ACD及素材时间   |
| Continuation     | 是否继续播放当前片段      |
| Transition       | 实际过渡方式及时间       |
| Pose             | 最终动画姿态          |
| FrameMap         | 实际视频与运行采样的映射    |

Epic 的 MM 调试文档提供 Active Pose、Continuing Pose、Pose Candidates 以及通道代价拆分等观察方式。Epic Developer Community

KV 可以将同类诊断能力与自己的结构化 Git 实验档案结合。

### 三十五、MM 搜索诊断日志示例

```json
{
  "runId": "MM-TEST-001",
  "actorId": "Player01",
  "searchId": 128,
  "tickId": 240,
  "databaseRevision": "FreeLoco-v3",
  "schema": "Locomotion27-v1",
  "eligibleCandidates": 1248,
  "selected": {
    "acd": "ACD_Pivot180_L",
    "sourceSeconds": 0.133333,
    "mirrored": false,
    "cost": {
      "pose": 0.24,
      "velocity": 0.12,
      "trajectory": 0.08,
      "facing": 0.03,
      "total": 0.47
    }
  }
}
```

以上是建议日志结构，非真实搜索结果。

搜索事件发生在逻辑更新时刻，最终视频姿态则可能经过后续 CrossFade、Inertialization、IK 等处理。

因此还需要通过 `SearchId`、`PlaybackId`、`EvaluationId` 和 `PoseSampleId` 建立完整因果关系。

不能简单地认为选中的候选姿态，就是这一帧最终显示的角色姿态。

### 三十六、AI 如何利用这套数据库诊断能力？

例如发生如下异常：

角色正在前跑，玩家按下S后，MM 不断选择不同的 Pivot 入口，造成腿部持续抖动。

Codex 应当能够查询：

| 诊断层级 | 检查内容            |
| ---- | --------------- |
| 输入层  | 玩家是否持续改变方向      |
| 预测层  | 未来轨迹是否稳定        |
| 数据层  | Pivot 素材是否充分    |
| 特征层  | 离线与运行时速度定义是否一致  |
| 搜索层  | 最优候选是否不断发生变化    |
| 稳定性  | 当前播放候选是否受到不合理惩罚 |
| 播放层  | 是否频繁重新开始动画      |
| 姿态层  | 惯性过渡及足部约束是否异常   |

这才是具有可解释性的 Motion Matching 系统。

否则动画出现问题时，开发者可能只能不停调整几个不透明的 Weight 参数。

### 第十八部分：ACD 与 MM 的最终职责边界

### 三十七、哪些内容应该保存在 ACD？

这是本章最重要的架构收敛之一。

| 数据                   | 所属模块                     |
| -------------------- | ------------------------ |
| AnimationClip 引用     | ACD                      |
| 素材裁剪范围               | ACD                      |
| Root Motion Analysis | ACD分析数据                  |
| 足部接触                 | ACD语义与分析                 |
| 合法入口、出口              | ACD基础语义                  |
| 通用运动分类               | ACD                      |
| 特定数据库准入范围            | MotionDatabaseDefinition |
| 特征骨骼及采样率             | FeatureSchema            |
| 已烘焙特征矩阵              | MotionDatabase           |
| 归一化统计                | MotionDatabase           |
| 搜索加速索引               | MotionDatabase生成数据       |
| 当前查询特征               | MM Runtime               |
| 搜索结果及成本              | MM Runtime               |
| 当前动画播放               | KV Playback              |
| 动画过渡                 | KV Transition            |
| 实际移动                 | Motion / KCC             |

同一个 ACD 可以同时用于规则驱动 Locomotion、有限入口 Pose Matching 和完整 Motion Matching。

不需要为同一段动画分别制作三个完全独立的素材资产。

不过，不同 Feature Schema、目标骨架或者采样配置所生成的搜索特征不一定兼容，应分别保存或重新烘焙。

### 第十九部分：批量特征烘焙流水线

### 三十八、从 ACD 到 Motion Database 的正式过程

01

Validate Sources

检查ACD、骨架、授权及素材版本

02

Resolve Schema

解析特征类型、空间、采样率

03

Sample Animation

通过统一采样器获得原生动画数据

04

Compute Features

提取位置、速度、轨迹及朝向

05

Resolve Searchability

判定候选入口与边界上下文

06

Mirror Variants

生成明确授权的镜像特征

07

Normalize

计算并应用统一归一化尺度

08

Build Database

建立特征矩阵与素材索引

09

Validate Dataset

检查覆盖率及独立查询结果

10

Archive

保存Manifest、报告及诊断预览

每个阶段都应该输出明确的失败原因。

例如一个 Clip 缺少 Foot.L 对应骨骼，则不能悄悄将全部左脚特征设为零。

零向量是真实数值，而缺失数据是另一种状态，两者必须区分。

### 三十九、增量烘焙有哪些特殊问题？

可以按照以下依赖建立分层缓存。

| 修改内容             | 需要更新的部分        |
| ---------------- | -------------- |
| 某段FBX            | 对应姿态及派生特征      |
| RigProfile       | 受该骨架影响的特征      |
| FeatureSchema    | 使用该Schema的特征   |
| 接触标记             | 相关语义及入口合法性     |
| Searchable Range | 候选索引与必要统计      |
| 通道权重             | 搜索配置，必要时重建加权索引 |
| 归一化策略            | 归一化特征及搜索索引     |
| 添加新动画            | 新特征与相关数据库统计    |

这里有一个很容易遗漏的问题。

如果数据库采用全局均值和标准差进行归一化，那么即使只修改一段动画，也可能改变整个数据库的归一化统计。

所以：

原始特征允许局部重新烘焙，但归一化后的搜索数据可能需要全库更新。

这两层应该分别缓存。

下一章 ACD-11 将进一步研究这种数据编译、依赖追踪及版本迁移机制。

### 第二十部分：技术来源与商业授权

### 四十、值得研究的开源 Motion Matching 项目

[orangeduck/Motion-Matching](https://github.com/orangeduck/Motion-Matching?utm_source=chatgpt.com)

Daniel Holden 的公开 C++ Motion Matching 示例

适合研究特征数据库、查询构建、最近邻搜索及 Learned Motion Matching 的基础结构。

但这里存在一个需要特别注意的授权区别。

我核查了其公开 README 与 LICENSE 页面：

| 内容             | 授权情况            |
| -------------- | --------------- |
| 程序代码           | MIT License     |
| README 所述动画数据集 | CC BY-NC-ND 4.0 |

GitHub +1

也就是说，代码的宽松授权不能自动延伸至其动画数据集。

对于准备商业化的 KV，可以研究符合 MIT 许可的代码及算法，但不能因此将配套的非商业、禁止演绎数据集直接作为商业插件的动画资源。

我仍然建议保留我们自己的独立架构、数学验证及实现记录，并使用自制或明确获授权的动画建立测试集。

### 第二十一部分：第一批 MM 数据实验

### 四十一、不需要等1800段动画到手

可以沿用 LMX 中的 Golden Locomotion Set。

先使用25段左右的合法素材，开展下面八组独立实验。

| 实验     | 验证内容                  |
| ------ | --------------------- |
| MM-E01 | 同一姿态在不同世界位置与朝向下特征一致   |
| MM-E02 | 离线特征与Runtime特征提取一致    |
| MM-E03 | 姿态相同但速度相反时能正确区分       |
| MM-E04 | 查询轨迹从前跑变为转向时，候选排序合理改变 |
| MM-E05 | 左右镜像特征及实际播放一致         |
| MM-E06 | 禁止入口与非循环边界不会被错误选择     |
| MM-E07 | 不同归一化和权重方案的搜索结果对照     |
| MM-E08 | 暴力搜索与未来优化算法的结果对照      |

这些实验可以先在编辑器中完成，不必等待完整角色控制及实时 MM 搜索模块。

### 四十二、第一段真正值得制作的 MM 演示

建议完成一个 Forward Run → 180° Pivot → Backward Run 的实验。

同屏展示三种结果：

| 方案  | 动画选择方式              |
| --- | ------------------- |
| A   | 传统规则选择固定 Pivot 入口   |
| B   | 根据当前姿态自动选择 Pivot 入口 |
| C   | 根据姿态及未来轨迹联合搜索       |

三个方案使用相同的角色、输入序列、运动条件及过渡策略。

这样我们可以明确验证：

未来轨迹特征是否真的为已有 Pose Matching 提供了额外价值。

实验中同时显示原始查询轨迹、候选轨迹、候选代价、当前播放素材时间，以及左右脚的运动趋势，并通过 KV-DBG 将画面与原始日志逐帧关联。

### 第二十二部分：策划向能力总结

### DCS-ACD10 · 运动检索数据生产能力

| 编号   | 策划制作能力       | 解决的问题          |
| ---- | ------------ | -------------- |
| DC01 | 建立角色专用运动数据库  | 大量动画没有统一组织     |
| DC02 | 选择运动特征骨骼     | 不同角色使用相同检索标准   |
| DC03 | 配置未来轨迹采样点    | 系统无法表达未来运动需求   |
| DC04 | 调整姿态及速度权重    | 过渡姿态不兼容        |
| DC05 | 调整轨迹及朝向权重    | 起步、转向及锁敌表现错误   |
| DC06 | 配置合法动画入口     | 从不合理的阶段突然切入    |
| DC07 | 建立左右镜像变体     | 左右动作素材不足       |
| DC08 | 按武器、动作族组织数据库 | 搜索出游戏语义不合法的动作  |
| DC09 | 检查运动覆盖率      | 不知道动画资源缺少什么    |
| DC10 | 可视化姿态及轨迹差异   | 无法解释搜索结果       |
| DC11 | 执行离线候选检索     | 必须运行完整游戏才能验证数据 |
| DC12 | 自动生成运动特征数据   | 每段素材需要手工分析     |
| DC13 | 对比不同版本搜索结果   | MM 参数修改缺乏依据    |
| DC14 | 保存完整搜索诊断档案   | AI 无法追溯错误选择原因  |

### 最终策划验收目标

给策划一批经过验证的动画素材，他能够建立一套自由移动数据库、一套持剑锁敌数据库，并独立配置特征、候选范围与运动偏好。

系统能够自动指出某些高速 Pivot、特定支撑脚或者侧向移动素材存在覆盖不足。

这时候策划就不仅能够制作动画，还能够根据实际数据指导后续动画资源的采购与生产。

### 第二十三部分：工程验收矩阵

ACD-10 · Motion Database 验收

候选验收任务，尚未执行

### 0/18

MM-AT01 · 素材身份

特征行准确映射至ACD、素材时间及版本。

MM-AT02 · 空间不变性

不同世界位置与整体朝向下的兼容姿态特征一致。

MM-AT03 · Schema一致性

离线与Runtime使用相同特征布局及坐标约定。

MM-AT04 · 速度一致性

明确区分世界速度与角色相对速度。

MM-AT05 · 未来轨迹

统一使用当前参考根坐标系。

MM-AT06 · 朝向特征

正确表达跨越±180°的方向及独立Facing。

MM-AT07 · 采样边界

循环接缝与非循环素材尾部处理正确。

MM-AT08 · 合法入口

禁止搜索区间不会被选为新入口。

MM-AT09 · 归一化

零方差及异常数值不产生NaN。

MM-AT10 · 成本分解

各通道成本能够正确解释最终总分。

MM-AT11 · 数据库分组

不选择角色、骨架及动作模式不兼容的素材。

MM-AT12 · 镜像一致性

镜像特征与实际镜像播放结果一致。

MM-AT13 · 全量基准

线性搜索能够获得确定的最低代价合法候选。

MM-AT14 · 增量烘焙

原始特征与全局归一化依赖正确失效。

MM-AT15 · 覆盖率

能够识别独立查询集中的高代价及无候选场景。

MM-AT16 · 性能数据

测量实际搜索时间、内存及候选数量。

MM-AT17 · 诊断映射

搜索、播放、最终姿态及视频能够关联。

MM-AT18 · 策划验收

无需修改核心C#即可建立并验证两个运动数据库。

复制验收清单

### 第二十四部分：新增候选技术决议

### ACD-R283—R292 · 数据库与特征

| 编号   | 候选决议                      |
| ---- | ------------------------- |
| R283 | MM 作为可选动画选择扩展             |
| R284 | MM 复用 ACD 与通用 Playback    |
| R285 | Motion Database 与原始动画资源分离 |
| R286 | 特征矩阵与素材索引分离               |
| R287 | 候选采样具备稳定素材追溯信息            |
| R288 | Feature Schema 定义明确的特征布局  |
| R289 | 不同动画任务支持不同 Schema         |
| R290 | 优先验证紧凑的基础移动特征             |
| R291 | 统一离线与运行时参考坐标空间            |
| R292 | 明确速度特征的数学定义               |

### ACD-R293—R302 · 轨迹、采样及候选合法性

| 编号   | 候选决议              |
| ---- | ----------------- |
| R293 | 未来轨迹使用当前根参考坐标系    |
| R294 | 移动轨迹与 Facing 独立表达 |
| R295 | KV 消费外部真实运动及预测数据  |
| R296 | 归一化与策划权重分别配置      |
| R297 | 支持固定尺度及通道归一化      |
| R298 | 数据库采样率独立于素材帧率     |
| R299 | 速度提取具有明确边界处理      |
| R300 | 区分播放、搜索及特征上下文区间   |
| R301 | 未来轨迹延拓具有明确来源及有效性  |
| R302 | 禁止未经授权的素材入口及镜像变体  |

### ACD-R303—R312 · 生产、性能与诊断

| 编号   | 候选决议                   |
| ---- | ---------------------- |
| R303 | 镜像特征与实际镜像播放必须一致        |
| R304 | 数据库支持语义及角色能力分组         |
| R305 | 联合搜索采用可比较的归一化基准        |
| R306 | 线性搜索作为正确性基准            |
| R307 | 搜索加速根据实际实验逐步引入         |
| R308 | 通过独立查询集评价运动覆盖率         |
| R309 | 原始特征与归一化数据分层缓存         |
| R310 | MM 数据生产纳入 Asset Studio |
| R311 | 搜索决策与 KV-DBG 档案协议兼容    |
| R312 | 搜索算法、动画数据及派生资源分别核查许可   |

此前累计

### 282

本轮新增

### 30

累计候选决议

### 312

所有决议暂定为 Proposed，未扩大此前 ACD Foundation 的实际施工授权。

### 第二十五部分：ACD 总体研究进度

ACD 主线研究

### 11 / 12

### 91.7%

ACD-00 · 系统导论

ACD-01 · 素材定义与职责边界

ACD-02 · 数据结构与消费者绑定

ACD-03 · TimeMap 与时间控制

ACD-04 · Marker 与动画语义

ACD-05 · 三轴运动与根运动分析

ACD-06 · 步态分析与足部接触

ACD-07 · Locomotion 动画语义与转向

ACD-08 · 资产导入与骨骼重定向

ACD-09 · Editor 与可视化生产

ACD-10 · Motion Matching 数据基础

ACD-11 · 数据编译、缓存与迁移

### 下一章 · ACD-11：数据编译、缓存、版本管理与架构收官

这是 ACD 主线最后一章，将进行全面的工程收敛。

| 研究板块                   | 核心问题                 |
| ---------------------- | -------------------- |
| Asset Compilation      | 策划配置如何转化为高效运行数据      |
| Dependency Graph       | 一个素材修改后哪些数据需要更新      |
| Incremental Baking     | 如何避免重复分析1800段动画      |
| Immutable Runtime Data | 如何避免多个角色共享资产时互相污染    |
| Cache Management       | 分析、预览及运行数据如何缓存       |
| Asset Loading          | 大规模动画如何分组加载及释放       |
| Schema Versioning      | 数据结构升级如何兼容历史资产       |
| Asset Migration        | 旧版 ACD 如何迁移至新版结构     |
| Validation Pipeline    | 如何建立自动化资产质量门槛        |
| Git Evidence           | 如何追溯素材、生成数据与实验版本     |
| Decision Consolidation | ACD 与 LMX 技术决议如何合并   |
| Development Baseline   | 最终转化为可执行的 Codex 施工规范 |

\*\*本轮研究边界：\*\*本次核查了 Epic 的 Pose Search、GASP、MM Debugging 文档，Ubisoft 的公开 MM 技术文章，以及 Daniel Holden 开源项目的代码与数据授权说明。完整 Learned Motion Matching 论文 PDF 本次未能成功打开，因此没有进行全文逐页核验。未重新审计最新云端源码、未运行 Unity 或真实 MM 搜索实验。27维 Schema、三个未来轨迹采样点、归一化策略及容量实验均为候选设计或理论推导。

本章最重要的结论：

Motion Matching 的上限不仅取决于搜索算法，更取决于动画数据是否真正表达了角色的运动能力。

ACD 负责描述素材，Feature Schema 负责定义如何理解素材，Motion Database 负责组织这些可检索信息，未来 MM Runtime 负责寻找合适的动作。

这四层建立好之后，即使我们暂时只有25段高质量动画，也可以开始验证 Motion Matching 的基础原理。等未来获得更完整的合法动画库，再逐渐提高运动覆盖率，而不需要重写整个 KV 动画系统。


思考了 1m 26s

### ACD-11 · 数据编译、缓存、版本迁移与架构收官

Asset Compilation · Dependency Graph · Immutable Runtime Data · Resource Lifetime · Schema Migration

ACD 主线研究进度 · 本章完成后

### 12 / 12

### 100%

继承 ACD-R001—R312，本轮从 R313 开始。研究收官不代表全部工程能力已经实现。

这是 ACD 主线的最后一章。

此前我们已经研究了动画素材定义、消费者绑定、时间映射、Marker、三轴运动曲线、步态分析、骨骼重定向、可视化编辑器以及 Motion Matching 数据基础。

但还有一个重要的工程问题：

当这些功能全部建立起来之后，如何保证数千个动画资产、数百个动作定义以及大量运行时角色能够高效、稳定地协作？

例如：

* 修改一个 Marker，是否需要重新分析整个动画数据库？

* 一百个敌人播放同一个 ACD，是否需要一百份 TimeMap？

* 更新 ACD 数据结构后，如何保证旧有攻击配置不丢失？

* 角色切换武器时，如何加载和释放对应的动画资源？

* 如何确认 Git 中的历史动画视频对应哪个版本的 ACD？

这些问题不能只依靠新增数据字段解决，而需要完整的资产编译与生命周期体系。

### 一、ACD 不应该直接成为 Runtime 的全部数据结构

我建议确立以下六层架构，作为 ACD 主线最终收敛的核心。

L0 · Source Assets

FBX、AnimationClip、Avatar、Skeleton

L1 · Authoring Definitions

ACD、Marker、分析配置、人工修正

L2 · Consumer Bindings

ADS、PlaybackPreset、Locomotion、MM

L3 · Compiled Data

TimeMap、运动曲线、语义索引、特征数据

L4 · Resolved AnimationPlan

一次合法播放请求的解析结果

L5 · PlaybackInstance

每个角色独立的时间、权重、状态与句柄

其中前三层主要服务于素材生产与策划配置，后三层主要服务于运行时执行。

策划数据应该易于编辑，运行时数据应该易于读取和执行。两者不必拥有相同的结构。

例如，策划需要一条可以自由调整的速率曲线，但 Runtime 需要的是经过验证、可以快速积分求值的时间映射。

策划需要可读的 Marker 名称和说明，而 Runtime 可以使用已经建立索引、排序完成的 Marker 数据。

这就是 Asset Compilation（资产编译）的价值。

### 二、现有 KV 已经具有编译体系的雏形

本轮实际重新读取了 GitHub 历史提交 `3b8f407` 中的三个源码文件。

| 源码                      | 已有能力                | 尚需完善         |
| ----------------------- | ------------------- | ------------ |
| ActionClipDefinition.cs | 序列化动画配置及基础验证        | 素材与消费者数据分离   |
| ActionClipTimeMap.cs    | 速率积分、累计面积、二分查找      | 编译结果共享、反向映射  |
| ActionMarkerCursor.cs   | Marker 顺序验证、实例进度及去重 | 静态标记表与实例游标分离 |

其中 `ActionClipTimeMap` 已经很接近我们希望建立的编译数据结构。

它在构造时生成三个数组：

```csharp
private readonly double[] _progress;
private readonly double[] _rate;
private readonly double[] _area;
```

在实际求值时，使用二分查找定位速率曲线区间，并计算累计积分。

这说明现有系统已经不是每帧重新解析策划配置。

但目前 `ActionClipDefinition.ReadRates()` 和 `ReadMarkers()` 都通过 `Array.ConvertAll()` 生成新数组；`ActionClipTimeMap` 构造时又会建立自己的数组。

`ActionMarkerCursor` 同样在构造时复制整份 Marker 表。

这些行为如果只发生在少量初始化阶段，未必构成性能问题。但如果未来每次播放动作都重新执行，则可能产生不必要的重复计算和内存分配。

所以本章的目标不是重写已有算法，而是进一步分离可共享的编译数据与不可共享的运行时状态。

这里的判断依据是历史源码，不代表已经确认最新云端工程存在实际性能瓶颈。

### 第三部分：Asset Compilation 资产编译

### 三、什么是动画资产编译？

可以借用计算机编译器的思想来理解。

程序编译

C# 源代码

解析与验证

可执行表示

动画资产编译

策划配置

解析与验证

Runtime Data

这里的编译不一定意味着生成二进制文件。

只要将原始配置经过验证、规范化、排序、索引构建等步骤，转化为更适合运行的数据表示，就可以认为发生了资产编译。

| 编译操作                 | 实际价值              |
| -------------------- | ----------------- |
| Validation           | 提前发现非法配置          |
| Normalization        | 统一时间、单位及坐标约定      |
| Sorting              | 建立有序 Marker 和曲线节点 |
| Resolution           | 解析素材、骨架、消费者引用     |
| Precomputation       | 预计算积分、距离、特征       |
| Indexing             | 建立高效查询结构          |
| Freezing             | 生成不可变数据快照         |
| Dependency Recording | 记录结果依赖的输入版本       |

### 四、不是所有数据都应该离线编译

建议区分三个阶段。

| 阶段              | 处理内容                  |
| --------------- | --------------------- |
| Editor Bake     | 根轨迹、足部接触、姿态特征等耗时分析    |
| Runtime Resolve | 根据本次播放请求解析时长、裁剪、入口和过渡 |
| Runtime Execute | 推进实例、计算当前采样时间、更新权重和事件 |

例如策划为一段攻击动画配置了基础时长0.8秒。

角色运行时获得30%的攻击速度加成，动作时钟可能因此变化。

不需要每次攻击速度变化就重新烘焙整个动画素材。

正确做法是复用已经编译的时间映射结构，再结合外部 ActionClock 的实际推进结果进行采样。

这也是为什么我们需要区分：

* Compiled Data：可复用的静态计算结果。

* AnimationPlan：本次播放请求的解析方案。

* PlaybackInstance：本次实际播放的可变状态。

### 第四部分：Immutable Runtime Data 不可变运行数据

### 五、为什么不能直接将当前播放状态保存在 ACD 中？

假设三个角色都使用同一个攻击 ACD。

他们可以共享：

| 共享数据            | 原因                |
| --------------- | ----------------- |
| AnimationClip   | 相同动画素材            |
| ACD             | 相同素材定义            |
| TimeMap         | 相同裁剪及速率映射时可以共享    |
| Marker Table    | 相同语义标记            |
| Root Trajectory | 相同分析条件下的运动数据      |
| Pose Features   | 兼容 Schema 和骨架下的特征 |

但不能共享：

| 实例数据            | 原因          |
| --------------- | ----------- |
| Current Time    | 每个角色播放进度不同  |
| Current Weight  | 过渡状态不同      |
| Marker Cursor   | 各自的事件派发进度不同 |
| Playback Handle | 独立播放生命周期    |
| Contact Anchor  | 角色所处空间不同    |
| Playable Node   | 属于各自的动画图    |

如果把当前时间、已经触发的 Marker 或运行时权重写入共享 ScriptableObject，就可能出现一个敌人攻击完成，其他敌人的动画也受到影响的错误。

### 六、现有 MarkerCursor 应怎样进一步演进？

目前历史源码中的 `ActionMarkerCursor` 同时持有：

```text
静态数据
    _markers

运行时状态
    _sessionId
    _next
    _progress
    _active
```

未来可以将其进一步拆成：

```text
CompiledMarkerTable
    Marker[]
    SearchIndex
    Revision

MarkerCursor
    TableReference
    PlaybackIdentity
    NextMarkerIndex
    CurrentProgress
    IsActive
```

这样一百个角色只需要共享同一份 MarkerTable，各自维护少量游标状态。

但这里的不可变性不能只是给数组字段加上 `readonly`。

`readonly` 阻止字段重新赋值，并不自动禁止数组元素被修改。

正式实现应当明确数据所有权、禁止外部写入，并通过只读访问接口提供数据。

### 七、共享编译数据可以节省多少内存？

下面以假设性的编译数据规模进行理论估算。

### ACD · 共享数据容量实验

同时使用相同配置的角色

100

每份静态编译数据

16 KiB

每角色独立状态

128 B

每个实例复制完整数据

### 1.575 MiB

共享静态数据，独立实例状态

### 0.028 MiB

理论节省比例

### 98.2%

假设所有角色使用相同编译配置。仅估算指定静态数据和实例字段，不包含 Unity 原生动画资源、PlayableGraph、对象头及骨骼缓冲区。

真正的收益需要通过 Profiler 和多角色测试验证。

而且对于某些非常小的配置，缓存管理本身可能比重新计算还复杂。因此我们只应该共享具有实际复用价值的数据，不必为每个数值都开发缓存系统。

### 第五部分：ACD Resolver 与 AnimationPlan

### 八、建立统一播放解析器

未来不同消费者都可以使用相同的 ACD。

```mermaid
flowchart TD
    A[直接 Clip 播放] --> E[Animation Resolver]
    B[ADS AnimationBinding] --> E
    C[Locomotion Profile] --> E
    D[Motion Matching Result] --> E
    E --> F{配置是否合法}
    F -->|是| G[Resolved AnimationPlan]
    F -->|否| H[明确错误或合法回退]
    G --> I[PlaybackInstance]
    I --> J[PlayableGraph]
```

Resolver 不负责每帧推动动画。

它负责在正式开始播放之前，把素材、消费者配置及当前请求转化为一份已经验证的播放计划。

### 候选 AnimationPlan 内容

| 数据                | 作用              |
| ----------------- | --------------- |
| Source Reference  | 确定真实动画素材        |
| Source Revision   | 确定使用的资产版本       |
| Resolved Range    | 最终有效裁剪区间        |
| Time Mapping      | 素材时间映射          |
| Time Authority    | 自主时间或外部时钟       |
| Entry Time        | 合法播放入口          |
| Loop Policy       | 循环与边界行为         |
| Marker Table      | 解析完成的标记         |
| Transition Policy | 本次过渡参数          |
| Layer Binding     | 层级及 Mask        |
| Resource Lease    | 保证相关资源仍然有效的使用凭证 |

一个 Plan 能否共享，需要取决于其中是否包含角色特有的数据和资源租约。

可以共享的是纯静态解析模板；带有特定角色、图节点或资源所有权的播放上下文则必须独立。

### 九、先验证，再改变当前播放状态

这个顺序非常重要。

假设当前角色正在执行 Attack A，系统请求播放 Attack B，但发现 Attack B 的素材已经失效。

错误实现：

```text
停止 Attack A
    ↓
解析 Attack B
    ↓
发现配置无效
    ↓
角色动画中断
```

推荐实现：

```text
解析 Attack B
    ↓
检查配置并取得必要资源
    ↓
准备播放计划
    ↓
成功后提交切换
```

如果解析失败，默认不破坏当前有效动画。

具体游戏行为仍可由 ADS 决定是否取消原动作，但 KV 不应该因为一次非法播放请求就自行清空当前播放图。

这将直接改善复杂连招、装备切换及异步资源加载中的稳定性。

### 第六部分：Dependency Graph 资产依赖图

### 十、修改一个动画，究竟会影响哪些数据？

假设有一段 `Run_Forward.fbx`，被多个系统同时使用。

```mermaid
flowchart TD
    A[Run_Forward FBX] --> B[Unity AnimationClip]
    B --> C[ACD_Run]
    B --> D[Root Motion Analysis]
    B --> E[Pose Sampling]
    E --> F[Gait Analysis]
    E --> G[Pose Features]
    C --> H[Locomotion Profile]
    D --> H
    F --> H
    G --> I[Motion Database]
    C --> J[Animation Preview]
    H --> K[连续移动实验]
    I --> K
    K --> L[KV-DBG 实验档案]
```

如果修改源 FBX，那么很多下游生成结果确实需要更新。

但如果只是修改 LocomotionProfile 的过渡时间，则没有必要重新采样源动画、重新计算根轨迹或者重新生成全部 MM 特征。

因此我们需要建立资产依赖图。

从数据结构角度，它适合被建模为一个 DAG（有向无环图）。

| 计算机概念              | 在 ACD 中的应用    |
| ------------------ | ------------- |
| Node               | 素材、配置或生成产物    |
| Edge               | 数据依赖关系        |
| Dirty Node         | 已失效、需要重新计算的数据 |
| Topological Sort   | 按依赖顺序执行烘焙     |
| Reverse Dependency | 查询修改某项资产会影响什么 |
| Cycle Detection    | 检测非法循环依赖      |
| Memoization        | 复用相同输入的计算结果   |

这实际上也是一个非常好的计算机科学与 Unity 工程实践结合案例。

### 十一、精细化失效规则

| 修改内容           | 需要更新         | 通常无需更新       |
| -------------- | ------------ | ------------ |
| FBX 动画内容       | 采样及相关分析      | 无关角色配置       |
| Avatar / Rig   | 目标骨架姿态、接触、特征 | 无关骨架的数据      |
| ACD 裁剪区间       | 区间映射、合法入口    | 原始完整轨迹       |
| Marker 显示名称    | 编辑器显示数据      | 姿态采样         |
| Marker 时间      | 语义索引、相关绑定    | 原始骨骼动画       |
| 攻击动作时长         | 消费者时间解析      | 原始运动分析       |
| RateCurve      | 时间映射         | 原始姿态采样       |
| Mixer 权重规则     | 混合配置         | 单个素材的根轨迹     |
| Feature Schema | 对应特征数据       | 原始动画导入       |
| 摄像机角度          | 预览图片及视频      | Runtime 动画数据 |
| 接触人工修正         | 最终接触表及其消费者   | 未变化的原始采样     |

这份表格是候选失效规则，实际依赖应以生成器真正读取的输入为准。

例如 Marker 名称如果同时被用作搜索标签，那么修改名称也可能影响索引。这正是此前强调稳定 MarkerId、语义与显示名称分离的原因。

### 十二、增量烘焙交互实验

### ACD Dependency Inspector

模拟修改的输入人工 Marker

需要重新计算

### 4

可以继续复用

### 6

Unity Clip

可复用

骨骼姿态采样

可复用

根运动分析

可复用

步态及接触分析

可复用

最终语义表

需要更新

原始 MM 特征

可复用

MM 数据库

需要更新

消费者 TimeMap

可复用

播放解析模板

需要更新

诊断预览视频

需要更新

候选依赖图实验。正式失效范围必须根据实际生成器依赖及资源版本计算。

这个工具未来可以直接纳入 Asset Studio。

当策划准备修改某个资产时，提前告诉他哪些数据会失效、哪些资产会受到影响，以及是否需要重新烘焙。

### 第七部分：Fingerprint 内容指纹

### 十三、怎样判断缓存是否仍然有效？

不能只根据文件修改时间判断。

假设原始 FBX 被重新复制到工程中，文件时间变化，但内容完全相同，那么从内容层面可能不需要重新分析。

反过来，即使 FBX 文件没有变化，Unity Importer 或 Avatar 配置发生变化，最终姿态也可能不同。

因此每个生成产物应该拥有自己的依赖指纹。

K=\\operatorname{Hash}
(V,S,I,R,P,D)

| 参数  | 含义            |
| --- | ------------- |
| V   | 编译器或分析器版本     |
| S   | 源素材身份及内容版本    |
| I   | 导入设置及环境       |
| R   | 骨架与 Avatar 依赖 |
| P   | 本次分析参数        |
| D   | 直接上游依赖的指纹     |

Unity 官方提供 `AssetDatabase.GetAssetDependencyHash()`，可以取得资产及相关依赖的哈希信息，用于辅助编辑器中的失效检测。docs.unity.cn

但 KV 还需要自行记录外部分析脚本版本、算法参数、生成格式和其他 Unity 无法自动发现的依赖。

因此不能直接将 Unity 的资产哈希当作完整 KV 编译缓存键。

### 十四、稳定身份与内容版本必须分离

这是一个容易被忽略的资产管理问题。

| 标识              | 回答什么问题            |
| --------------- | ----------------- |
| AssetId         | 这是哪个逻辑资产？         |
| GUID + FileID   | 它对应哪个 Unity 资产对象？ |
| ContentHash     | 它的内容是否变化？         |
| SchemaVersion   | 应该使用哪个数据格式读取？     |
| CompilerVersion | 由哪一版算法生成？         |
| Revision        | 当前发布的是哪一份数据？      |

假设 `ACD_Run` 被修改了十次。

它的 AssetId 应该保持不变，以便所有引用仍然有效；但是内容哈希及对应编译版本应该随有效内容变化。

Unity 的资产引用使用 GUID 和局部文件 ID 等标识。对于包含多个 Clip 的 FBX，局部文件 ID 尤其重要，不能只根据 FBX 文件路径定位具体动画子资产。Unity Editor

不过导入设置改变、子资产删除或者重新拆分，也可能使原来的子资产引用需要迁移。

因此稳定身份不是永远不需要维护，而是需要明确管理。

### 十五、缓存应当采用内容寻址思想

例如：

```text
RootAnalysis/
    68e17a.../
        data.bin
        manifest.json

GaitAnalysis/
    19a70b.../
        data.json
        manifest.json
```

这里的目录名称代表生成输入的依赖指纹。

相同输入可以复用同一份有效结果；输入改变后生成新版本，而不是直接让旧数据看起来仍然有效。

对于正式编译产物，应先写入临时位置，验证成功后再发布新版本，避免烘焙中途中断导致半成品被 Runtime 当作合法数据使用。

### 第八部分：确定性编译与增量烘焙

### 十六、Codex 多次运行相同任务，应当产生怎样的结果？

建议建立两个层次的确定性要求。

| 层次    | 验收目标                     |
| ----- | ------------------------ |
| 结构确定性 | 相同输入产生相同排序、索引、标识和数据布局    |
| 数值确定性 | 相同受支持环境下结果稳定，跨环境差异符合规定容差 |

不宜在尚未验证之前，承诺 Unity 在不同操作系统、不同 CPU 和不同引擎版本上进行动画求值时具有逐位相同的结果。

但我们可以要求：

* 输入资产使用稳定排序。

* 相同配置采用一致的序列化规则。

* 不把生成日期混入纯内容缓存键。

* 浮点比较采用明确的精度规则。

* 数值异常在编译阶段被拒绝。

* 生成结果具备独立校验值。

### 十七、Bake Queue 应该具备任务依赖与失败恢复

```mermaid
flowchart TD
    A[扫描待处理资产] --> B[检查依赖指纹]
    B --> C{已有有效缓存}
    C -->|是| D[复用缓存]
    C -->|否| E[加入 Bake Queue]
    E --> F[采样与分析]
    F --> G{输入版本仍然有效}
    G -->|否| H[废弃过期任务结果]
    G -->|是| I{验证通过}
    I -->|否| J[保留失败报告]
    I -->|是| K[发布新编译版本]
    D --> L[更新资产目录]
    K --> L
```

需要特别注意一种并发问题。

当某段动画正在后台进行离线分析时，策划又修改了它的接触配置。

旧任务即使成功完成，也不能无条件覆盖新配置的结果。

任务必须记录启动时的依赖指纹，发布之前再次核对当前版本。

另外，Unity 对象访问与动画采样需要遵守对应 API 的线程限制。可以在合法的主线程阶段采样，然后将普通数值数据交给后台任务进行计算；不能简单地把所有 Unity API 调用放进 `Task.Run()`。

Unity 的 `StartAssetEditing()` 可以帮助组织批量资产操作，但官方也强调应确保调用 `StopAssetEditing()`，避免资产导入一直处于暂停状态。Scripting API: AssetDatabase.StartAssetEditing

它并不是一个能够自动回滚全部资产修改的数据库事务系统。KV 仍然需要自行设计失败恢复与发布协议。

### 第九部分：多级缓存管理

### 十八、不要建立一个负责所有数据的全局 CacheManager

我建议按照数据生命周期建立不同缓存范围。

| 缓存                   | 生命周期     | 内容                  |
| -------------------- | -------- | ------------------- |
| Analysis Cache       | 跨编辑器会话   | 根轨迹、接触、姿态特征         |
| Compiled Asset Cache | 资产版本有效期间 | TimeMap、MarkerTable |
| Resolver Cache       | 配置组合有效期间 | 可共享播放解析模板           |
| Preview Cache        | 编辑器预览会话  | 预览图、姿态、缩略图          |
| Resource Cache       | 资源被使用期间  | Clip、Mask、数据库       |
| Instance Buffer      | 角色生命周期   | 权重、历史姿态、游标          |

其中只有真正的运行时可变数据属于实例。

不能为了节省内存，就让不同角色共享 Foot Lock 锚点、步态时钟或者 MarkerCursor。

### 十九、不同数据使用不同缓存策略

| 数据              | 推荐策略               |
| --------------- | ------------------ |
| 常用攻击的 TimeMap   | 按配置共享，必要时预热        |
| 玩家基础 Locomotion | 常驻或按角色能力集合保留       |
| 当前装备动画          | 装备使用期间持有           |
| 特殊 Boss 招式      | 按战斗区域或角色生命周期加载     |
| 偶发编辑器预览         | 有容量限制的 LRU         |
| 大型 MM 数据库       | 按运动模式及资源预算管理       |
| 历史诊断视频          | 外部档案，不进入正常 Runtime |

LRU（Least Recently Used，最近最少使用）适合部分可重新生成的缓存，但它不是所有资源的默认释放规则。

正在参与播放或过渡的动画，哪怕很久没有重新请求，也不能直接因为 LRU 排名靠后就被释放。

因此缓存回收必须尊重资源所有权。

### 第十部分：大规模动画资源加载

### 二十、拥有1800段动画，不代表需要同时加载1800段动画

此前你已经关注过大型动画包造成的包体和内存问题。

这需要从四个不同层面分别处理。

| 层面                | 实际问题          |
| ----------------- | ------------- |
| Installation Size | 游戏安装包包含多少压缩资源 |
| Download Size     | 玩家需要下载多少资源    |
| Resident Memory   | 当前实际驻留多少资源    |
| Evaluation Cost   | 每帧真正参与多少动画求值  |

一段动画存放在安装包中，不代表它每帧都在执行。

一段动画已经加载，也不代表它必须存在于当前 PlayableGraph。

同样，Mixer 中某个动画权重为零，也不能直接断言它完全没有求值成本。

这些需要分别测量。

### 二十一、资源分组应该按照实际使用关系组织

角色动画资源集

Common Locomotion

角色基础能力

Idle、Walk、Run、Start、Stop、Pivot

Sword Combat

武器相关

单手剑攻击、格挡、受击、处决

Greatsword Combat

可切换资源

重剑攻击、蓄力、特殊移动

Boss Special Actions

按角色加载

Boss 专属攻击、转阶段与演出

Motion Database

按检索能力加载

特征矩阵、候选索引及相关素材

资源分组还需要考虑共享动画。

例如 Idle、受击、死亡可能被多个武器模式同时使用，不应该在每套武器动画包中无条件复制。

但也不能把所有素材都放进一个巨大 AssetBundle，导致加载少量动画时引入大量不必要的依赖。

### 二十二、KV 是否应该直接依赖 Addressables？

我的建议是：KV Core 不强制依赖 Addressables，但提供可选资源提供器适配层。

| 资源提供方式                | 适用场景         |
| --------------------- | ------------ |
| Direct Reference      | 小型工程、普通插件使用者 |
| Addressables Adapter  | 商业游戏资源加载     |
| Custom Asset Provider | 自研资源管理系统     |
| Editor Asset Provider | 素材分析及预览      |

可以研究这样的候选接口：

```csharp
public interface IAnimationAssetProvider
{
    // 概念接口，具体异步类型和资源句柄待定。
    ValueTask<AnimationAssetLease> AcquireAsync(
        AnimationAssetId id,
        CancellationToken cancellationToken);
}
```

它的职责只是帮助 KV 取得有效资源及明确的使用权，而不是让 KV 了解整个游戏的 AssetBundle 或热更新实现。

Unity Addressables 已经提供资源引用计数及依赖管理，但资源引用释放后不一定立刻从实际内存卸载，仍然受到 AssetBundle 和其他依赖的影响。1.21.21

所以需要区分：

KV 释放资源使用权，不等于 Unity 立即完成物理内存回收。

### 二十三、动画资源租约 Resource Lease

假设角色正在由 Attack A 向 Attack B 过渡。

即使逻辑上 Attack A 已经结束，旧动画可能仍然参与 CrossFade。

旧动画的资源使用权至少要保持到它不再被任何有效节点使用。

不能简单地在 ADS 动作结束回调里直接释放全部对应动画资源。

这与 LMX-05 的生命周期研究一致。

| 生命周期                | 结束条件         |
| ------------------- | ------------ |
| Gameplay Action     | 游戏逻辑动作结束     |
| Playback Instance   | 播放实例退出       |
| Visual Contribution | 姿态不再参与过渡     |
| Graph Resource      | 对应节点已被解除或销毁  |
| Asset Lease         | 所有合法使用者释放使用权 |

不同生命周期可以结束于不同时间。

这正是高级动画系统比普通 Animator 状态切换更加复杂的地方。

### 二十四、异步加载时的高频请求问题

例如玩家依次切换：

```text
单手剑 → 重剑 → 长枪 → 单手剑
```

如果重剑资源加载完成得比较晚，系统不能因此重新覆盖玩家最后选择的单手剑。

每次请求应当具有独立的 Generation 或 RequestId。

只有仍然属于当前有效请求的加载结果才能提交；过期结果应释放对应的资源使用权。

此机制也可以复用于角色生成、武器切换、Boss 阶段资源加载及未来 MM 数据库切换。

### 第十一部分：Schema Versioning 数据版本管理

### 二十五、为什么 ScriptableObject 也需要版本迁移？

假设旧版 ACD 为：

```text
ActionClipDefinition V1
├── Clip
├── Duration
├── From
├── To
├── RateCurve
└── ActionProgressMarkers
```

新版设计为：

```text
ActionClipDefinition V2
├── Clip
├── SourceRange
├── SourceMarkers
├── MotionSemantics
└── AnalysisReferences
```

而旧版的 Duration 与 RateCurve 被移动至消费者绑定。

如果直接删除旧字段，Unity 不会自动理解：

原来这里的 Duration 应该迁移到 ADS 的 AnimationBinding 中。

Unity 的 `FormerlySerializedAs` 可以辅助字段重命名，但复杂的数据拆分、时间域转换及跨资产引用迁移仍然需要专门编写迁移逻辑。docs.unity3d.com

因此 KV 应当为重要资产建立明确的 SchemaVersion。

### 二十六、应该采用逐版本迁移

```mermaid
flowchart LR
    A[Schema V1] --> B[Migration 1→2]
    B --> C[Schema V2]
    C --> D[Migration 2→3]
    D --> E[Schema V3]
```

每个迁移器只负责一段确定的数据变化。

不要为每次新版本都编写一个巨大迁移函数，同时尝试处理所有历史格式。

还需要满足 Idempotency（幂等性）。

已经迁移成功的 V2 资产再次运行 V1→V2 迁移时，不应该重复生成消费者配置或复制 Marker。

### 第十二部分：现有 ACD 的实际迁移案例

### 二十七、旧版 Marker 不能直接复制到新版素材时间

这是整个 ACD Foundation 迁移中最危险的地方之一。

本轮检查的历史源码明确显示，旧版 `Cue.Progress` 是动作归一化进度；`ActionClipTimeMap` 使用的是基于动作进度的速率积分。

假设有一段旧版 ACD：

| 属性         | 示例值     |
| ---------- | ------- |
| 原始 Clip 时长 | 1秒      |
| 裁剪起点       | 10%     |
| 裁剪终点       | 65%     |
| 动作总时长      | 0.35秒   |
| 相对速率       | 1 → 2   |
| Marker     | 动作进度50% |

这里采用一个符合旧版源码结构的示例，而非本轮重新读取的实际资产记录。

旧版 Marker 在动作时间0.175秒时触发。

但它对应的原始动画位置并不是50%。

此前已经推导过速率积分：

F(u)=\\frac{u+0.5u^2}{1.5}

当 时：

F(0.5)=\\frac{0.625}{1.5}
\\approx0.416667

映射至原始素材时间：

t_s=0.1+(0.65-0.1)\\times0.416667t_s\\approx0.329167s

同一个旧 Marker 对应动作时间50%，但素材时间约32.92%。直接复制归一化数值会改变实际动画姿态。

### 二十八、正确的迁移应该区分 Marker 语义

| 旧 Marker 的真正用途 | 推荐迁移位置              |
| -------------- | ------------------- |
| 攻击逻辑通知         | ADS 或消费者动作时间        |
| 固定动作进度事件       | 保留旧动作进度             |
| 素材特定姿态标记       | 转换至素材时间并复核          |
| 足部触地语义         | 通过素材采样重新验证          |
| 用途不明确          | 保留 Legacy 语义，等待人工确认 |

这里不能自动假设所有旧 Marker 都是素材语义。

迁移工具首先应该保证旧有行为不变，再允许策划将适合素材复用的 Marker 转化为 ACD 原生语义。

这比直接进行字段复制重要得多。

### 二十九、ACD 迁移施工顺序

* 扫描旧资产、所有消费者及原有引用，生成迁移清单。

* 记录旧 TimeMap 的采样结果、Marker 触发时间及预览基线。

* 增加新版数据结构，暂时保留旧版字段及读取兼容层。

* 迁移素材定义、消费者时长和速率配置，保留原有 GUID。

* 验证迁移前后的动画采样及事件序列是否一致。

* 全部消费者完成迁移后，再单独决定是否移除旧版兼容代码。

我不建议在同一个提交中同时完成：

* ACD 数据重构。

* 全部历史资产迁移。

* 新版 Locomotion Runtime。

* Motion Matching。

* 高级编辑器。

这样一旦历史动作表现发生变化，几乎无法判断问题来自哪个模块。

### 第十三部分：版本更新与运行时数据发布

### 三十、运行中的角色应该什么时候使用新 ACD？

假设策划在 PlayMode 中修改了攻击动画的 Marker。

此时已经有十个角色正在执行旧版本攻击。

我们应该怎样处理？

| 更新策略               | 特点                   |
| ------------------ | -------------------- |
| Immediate Mutation | 直接修改当前实例正在读取的数据，风险较高 |
| Restart            | 强制所有相关动作重新播放         |
| Deferred Adoption  | 新播放请求使用新版本           |
| Explicit Rebind    | 特殊工具明确要求当前实例重新解析     |

我建议默认采用 Deferred Adoption。

已经启动的动作继续持有 V1 编译数据，新启动的动作使用 V2。

等旧动作及所有视觉贡献结束后，再允许回收 V1。

这样可以避免播放到一半突然改变 Marker 顺序、裁剪范围或播放速率映射。

当然，编辑器可以提供明确的重新绑定按钮用于调试，但必须将这种操作与普通 Runtime 更新区分开。

### 第十四部分：编译结果的文件组织

### 三十一、第一版是否需要自定义二进制资源格式？

暂时不需要全面自定义。

| 数据类型                 | 推荐第一版存储方式              |
| -------------------- | ---------------------- |
| ACD 策划定义             | ScriptableObject       |
| PlaybackPreset       | ScriptableObject 或内嵌配置 |
| 小型 TimeMap 数据        | 运行时编译或序列化生成数据          |
| Root Motion Analysis | 独立生成资产                 |
| Gait Analysis        | 独立生成资产或 ACD 引用         |
| 大型 Motion Features   | 紧凑数组或明确版本的二进制          |
| 编译报告                 | JSON / Markdown        |
| 实验运行记录               | JSONL / CSV            |
| 动画预览视频               | MP4                    |

如果后续需要自定义 MM 二进制格式，则应明确：

```text
Header
    Magic
    FormatVersion
    SchemaHash
    FeatureDimension
    SampleCount
    SectionOffsets
    ContentChecksum

Payload
    FeatureMatrix
    SampleIndex
    NormalizationData
    SearchIndex
```

读取时必须检查长度、索引边界、版本兼容性及数值合法性，不能无条件信任生成文件。

第一阶段优先使用简单、透明、可验证的格式。

等真实数据证明加载时间、包体或者内存存在瓶颈之后，再决定量化、压缩、内存映射等高级方案。

### 第十五部分：Unity 资产与 Git 版本管理

### 三十二、哪些数据应该存档，哪些应该重新生成？

这与你此前提出的每次离线动画实验及 Runtime Debug 信息进入 Git 的要求直接相关。

我建议划分为以下四类。

| 数据                  | 管理策略            |
| ------------------- | --------------- |
| 原始授权素材、.meta、策划配置   | 正式版本管理          |
| 人工 Marker、接触覆盖、绑定配置 | 必须版本管理          |
| 可重复生成的中间缓存          | 通常无需全部提交 Git    |
| 正式实验报告、运行日志及重要视频    | 按 KV-DBG 协议版本存档 |

对于重要的编译产物，可以选择随游戏发布或者保存到内容版本化存储，不必把所有历史中间产物都永久提交普通 Git。

特别是动画特征、完整骨架采样及蒙皮数据，还需要继续遵守素材许可和分发限制。

### 三十三、建议的工程目录结构

```text
Assets/
└── KineVance/
    ├── Runtime/
    ├── Editor/
    ├── Tests/
    └── Samples/

Assets/Game/
└── Animation/
    ├── Sources/
    ├── Definitions/
    ├── RigProfiles/
    ├── PlaybackPresets/
    ├── LocomotionProfiles/
    ├── AuthoredOverrides/
    └── Generated/

Library/
└── KVCache/
    ├── Analysis/
    └── Preview/

Docs/Testing/
└── KV/
    ├── AssetCompilation/
    ├── Migration/
    ├── Locomotion/
    └── RuntimeDiagnostics/
```

这属于未来逻辑目录方案。

现在不应该为了目录美观而直接移动大量现有资源、修改程序集名称或者迁移 Unity `.meta` 文件。

先审计，再决定是否需要工程重组。

### 第十六部分：与 KV-DBG 实验档案联动

### 三十四、每一次编译都应具有可追溯信息

例如某次 Locomotion 实验使用了：

```json
{
  "sourceCommit": "example-commit",
  "unityVersion": "example-version",
  "assetId": "ACD_RunStop_L",
  "assetRevision": "revision-003",
  "sourceClipHash": "clip-content-hash",
  "schemaVersion": 2,
  "compilerVersion": "1.0",
  "timeMapHash": "timemap-hash",
  "gaitAnalysisHash": "gait-hash",
  "motionProfileHash": "motion-hash",
  "captureRunId": "KVDBG-018"
}
```

这里全部是示例字段。

这份信息能够帮助 AI 判断：

历史实验中出现脚滑，而最新实验中脚滑减少，究竟是因为动画素材变化、接触分析变化、过渡算法变化，还是角色实际运动参数变化。

如果只保存视频与 Git Commit，而不记录本次实际使用的资产和生成数据版本，仍然可能无法准确定位原因。

### 三十五、从实验视频反向追溯完整生产链

```mermaid
flowchart TD
    A[Diagnostic Video Frame] --> B[FrameMap]
    B --> C[PoseSampleId]
    C --> D[Playback Instance]
    D --> E[Resolved AnimationPlan]
    E --> F[Compiled Data Revision]
    F --> G[ACD 与消费者绑定]
    G --> H[原始 Clip 与导入配置]
    F --> I[Compiler / Analyzer Version]
    C --> J[实际运动与姿态记录]
```

这是我希望最终实现的 ACD 与 DBG 联合能力。

每一个动画表现结果，都有机会追溯到真实素材、真实配置、真实运行实例以及具体代码版本。

如果某次实验只保留部分骨骼或关键统计，那么追溯工具也需要显示缺失的数据，不能将重新采样的结果冒充历史实测。

### 第十七部分：Validation Pipeline 自动化质量门槛

### 三十六、动画资产应该在什么时候验证？

不应该等玩家运行游戏后，才发现某个 ACD 没有配置 Clip。

| 验证阶段                 | 检查重点           |
| -------------------- | -------------- |
| Import Validation    | 素材、骨架、导入配置     |
| Authoring Validation | 策划字段、裁剪、Marker |
| Compile Validation   | 时间映射、数值及依赖     |
| Resolve Validation   | 本次播放请求是否合法     |
| Runtime Validation   | 实例、资源、图所有权     |
| Build Validation     | 发布数据完整性与许可准入   |

不同阶段的错误具有不同处理策略。

### 三十七、建立标准化诊断结果

| 严重程度    | 示例           | 行为       |
| ------- | ------------ | -------- |
| Info    | 当前素材没有 MM 特征 | 普通播放仍可使用 |
| Warning | 步态接触尚未人工复核   | 允许受限使用   |
| Error   | 裁剪区间非法       | 禁止对应配置编译 |
| Fatal   | 数据格式不兼容或文件损坏 | 拒绝加载相关数据 |

需要特别强调：

一个高级模块不可用，不代表整个动画素材不可用。

例如一段 Run 动画缺少 Distance Matching 数据，仍然可以使用普通播放或者 Mixer；只需要将距离匹配能力标记为不可用。

但是如果 AnimationClip 本身已经不存在，就不能假装仍然能够正常播放。

### 第十八部分：性能验证实验

### 三十八、编译与缓存必须有实际收益证据

我建议建立以下实验，不再仅仅依靠理论上的内存估算。

| 实验      | 验证内容                        |
| ------- | --------------------------- |
| CMP-E01 | 相同 TimeMap 重复创建与共享复用对照      |
| CMP-E02 | 1、10、20、100个独立 MarkerCursor |
| CMP-E03 | 单素材修改后的增量烘焙范围               |
| CMP-E04 | 完整冷启动与已有缓存启动                |
| CMP-E05 | 高频武器资源切换与释放                 |
| CMP-E06 | 动画过渡期间的旧资源持有                |
| CMP-E07 | 历史 V1→V2 资产迁移               |
| CMP-E08 | 编译失败及中断恢复                   |
| CMP-E09 | 大规模动画数据的按需加载                |
| CMP-E10 | 启用和关闭 DBG 后的运行语义对照          |

性能报告应该同时包含：

| 指标                  | 作用             |
| ------------------- | -------------- |
| CPU Time            | 编译、解析及加载耗时     |
| Managed Allocations | C# 托管分配        |
| Native Memory       | Unity 原生资源及图节点 |
| Peak Memory         | 切换及批量生成期间峰值    |
| Cache Hit Rate      | 缓存实际复用比例       |
| Asset Residency     | 实际驻留资源范围       |
| P95 / P99           | 性能尾部延迟         |
| Graph Node Count    | 节点生命周期是否稳定     |

尤其需要警惕使用单一平均值或者未经校准的分配统计得出性能结论。

这些都是候选实验，尚未在本轮执行。

### 第十九部分：ACD Compiler Studio

### 三十九、策划如何知道当前资产是否可以正式使用？

此前 ACD-09 已经提出统一 Asset Studio。

现在应该增加编译与依赖检查视图，而不是再单独开发一个庞大的工具。

KineVance · Asset Compiler

ACD_Run_Pivot180_L

设计示例

Schema

### V2

Asset Revision

### Rev. 008

Source Clip

有效

Skeleton Binding

有效

Root Motion Analysis

需要更新

Gait Analysis

有效

Marker Table

有效

Distance Map

依赖过期

Pose Features

尚未生成

Compiled Playback Data

需要重新解析

当前可使用能力

基础 Clip 播放

步态同步

Distance Matching 暂不可用

Motion Matching 暂不可用

虚构资产及验证状态，表达未来编辑器的信息组织方式，不是当前工程实时编译结果。

这个面板真正应该提供的能力包括依赖查看、增量烘焙预检、错误定位、版本对照、迁移预览、受影响消费者查询和诊断报告导出。

策划不必理解全部底层缓存结构，也能够判断某段动画是否已经具备高级移动、战斗动作或运动检索所需要的数据。

### 第二十部分：ACD 最终架构收敛

### 四十、统一 ACD、LMX、DBG 三条研究线

经过此前研究，我们现在拥有三个相互协作的技术领域。

ACD · 动画资产与数据基础

素材、裁剪、Marker、运动分析、编译、版本及骨架适配。

KV Core · 通用动画 Runtime

Playback、Mixer、TimeMap、Transition、Layer、实例生命周期。

LMX · 高级 Locomotion 扩展

起停、转向、Pivot、步态、距离匹配、惯性过渡及足部修正。

MM · 未来运动检索扩展

姿态特征、轨迹预测、数据库搜索及动画选择。

KV-DBG · 横向诊断基础设施

贯穿素材生产、Runtime、LMX 和 MM，负责证据采集、日志、视频及历史档案。

ADS 则继续作为外部动作系统使用这些能力。

### 四十一、哪些模块应该拥有时间、运动及状态权威？

| 模块                | 权威数据                |
| ----------------- | ------------------- |
| ACD               | 素材原生语义及资产描述         |
| ADS               | 战斗动作逻辑及 ActionClock |
| Motion            | 计划运动及运动执行策略         |
| KCC               | 碰撞约束下的实际实体运动        |
| KV Playback       | 播放实例及视觉求值状态         |
| Locomotion Policy | 当前移动表现选择            |
| MM                | 搜索过程及候选选择           |
| DBG               | 已采集的历史事实与证据         |

这里最重要的原则是：

同一份状态不应该被两个系统同时作为最终权威进行维护。

例如 ADS 已经决定攻击经过了0.3秒，KV 就不应该另外推进一个可能与之产生偏差的逻辑攻击时钟。

KV 可以计算此时应该采样哪一个素材姿态，但不能因此重新决定攻击判定何时生效。

### 第二十一部分：正式技术建设基线

### 四十二、ACD Architecture Baseline V2.0 · 候选收敛

我建议把十二章研究浓缩为以下十六条产品级原则。

| 编号      | 基线原则                           |
| ------- | ------------------------------ |
| ACD-B01 | ACD 是 KV 的通用动画素材定义，不是 ADS 专属资产 |
| ACD-B02 | 保留直接 AnimationClip 播放          |
| ACD-B03 | 素材定义、消费者绑定及实例状态分离              |
| ACD-B04 | 时间域及时间权威必须明确                   |
| ACD-B05 | 支持裁剪、正向时间映射及合法反向查询             |
| ACD-B06 | Marker 具有稳定身份及明确语义             |
| ACD-B07 | 原始运动、计划运动及实际运动分离               |
| ACD-B08 | 支持可选的步态、接触和姿态分析                |
| ACD-B09 | 骨架及素材生产流程具有明确兼容性               |
| ACD-B10 | 自动分析与人工修正分离                    |
| ACD-B11 | 编辑器与 Runtime 共用解析规则            |
| ACD-B12 | 编译数据共享，实例状态独立                  |
| ACD-B13 | 生成数据采用依赖追踪及增量更新                |
| ACD-B14 | 资产版本、引用及迁移具有明确协议               |
| ACD-B15 | 高级能力缺失时支持合法回退                  |
| ACD-B16 | 全流程具有可追溯实验与诊断证据                |

这十六条是本轮提出的产品级索引，不是对所有历史候选决议逐项完成审计后的正式冻结结果。

### 第二十二部分：施工路线收敛

### 四十三、下一步不要立即开发完整 Motion Matching

目前 ACD 和 LMX 的研究已经相当丰富。

如果 Codex 一次性按照全部候选决议施工，风险很大。

我建议遵循以下能力交付顺序。

F0

Foundation Audit

检查当前云端源码、资产、测试及已经完成的功能。

F1

ACD Foundation

素材与消费者分离、TimeMap、Marker、迁移兼容。

F2

Runtime Compilation

共享编译数据、播放解析、实例独立及资源所有权。

F3

Asset Authoring

时间轴、曲线、模型预览、验证及增量分析。

F4

Diagnostic Evidence

统一日志、离线视频帧映射和 Git 实验档案。

F5

Advanced Locomotion

实现可操控的 Start、Run、Turn、Pivot、Stop、Restart。

F6

Advanced Adaptation

距离匹配、姿态匹配、惯性过渡及空间适配。

F7

Motion Matching

特征数据库、轨迹预测和 Runtime 搜索。

这里的 F0—F7 是本章提出的产品级阶段索引，不替换此前 ACD Foundation 已有施工任务编号及授权。

正式开工前需要核对两者的对应关系。

### 四十四、最优先的可见成果

我仍然坚持 LMX 收官章提出的目标：不要等到所有高级基础设施开发完毕，才第一次观察完整角色移动。

可以采用两个协同方向：

| 研发方向   | 首要成果                    |
| ------ | ----------------------- |
| 底层基础设施 | 稳定的 ACD、TimeMap、实例和诊断体系 |
| 动画表现验证 | 真实角色完成连续起步、奔跑、转向、急停     |

在 Foundation 的必要接口稳定之后，就应该尽快建立连续操作实验。

后续每增加一种技术，都通过相同的输入序列、角色及素材进行 A/B 对照。

这样才能证明技术研究最终转化为了动画品质。

### 第二十三部分：策划向能力总结

### DCS-ACD11 · 动画资产编译与长期维护能力

| 编号   | 制作及维护能力     | 解决的问题            |
| ---- | ----------- | ---------------- |
| DC01 | 统一编译动画配置    | Runtime 重复解析大量数据 |
| DC02 | 多角色共享静态资产   | 重复占用内存           |
| DC03 | 独立维护播放实例    | 多角色动画互相污染        |
| DC04 | 检查资产依赖关系    | 修改素材后不知道影响范围     |
| DC05 | 增量重新烘焙      | 每次修改都重新分析动画库     |
| DC06 | 查看失效原因      | 缓存数据错误但难以定位      |
| DC07 | 保留人工修正      | 自动分析覆盖策划工作       |
| DC08 | 按角色及武器加载资源  | 大型动画库驻留内存过多      |
| DC09 | 安全切换动画资源    | 过渡期间资源提前释放       |
| DC10 | 迁移旧版 ACD    | 系统升级破坏已有攻击配置     |
| DC11 | 比较历史编译版本    | 动画修改后无法追溯        |
| DC12 | 自动检查高级能力可用性 | 缺少分析数据时整个角色失效    |
| DC13 | 关联视频及运行日志   | 动画异常缺少真实证据       |
| DC14 | 批量管理大规模素材   | 数千段动画难以维护        |

最终验收场景是：策划导入一批素材、生成 ACD、配置移动和攻击动画，在修改某段素材之后能够明确看到受影响的消费者，并完成局部重新编译。

其他已经制作好的动画配置、角色资源和历史实验记录不会被无条件破坏。

### 第二十四部分：工程验收矩阵

| 验收编号     | 核心验收要求                 |
| -------- | ---------------------- |
| CMP-AT01 | 相同有效输入能够复用编译结果         |
| CMP-AT02 | 多角色共享数据但独立推进实例         |
| CMP-AT03 | 非法播放请求不破坏当前有效播放        |
| CMP-AT04 | 修改 Marker 不无条件触发完整姿态烘焙 |
| CMP-AT05 | 修改源素材正确传播依赖失效          |
| CMP-AT06 | MM 全局归一化统计变化能够正确更新相关索引 |
| CMP-AT07 | 过期烘焙任务不能覆盖新版本          |
| CMP-AT08 | 编译失败不发布非法产物            |
| CMP-AT09 | 重新导入保留合法资产引用及人工配置      |
| CMP-AT10 | 重复执行迁移不产生重复数据          |
| CMP-AT11 | 旧版 Marker 时间语义迁移正确     |
| CMP-AT12 | 迁移前后基础播放采样及事件序列一致      |
| CMP-AT13 | 高频资源请求正确处理过期异步结果       |
| CMP-AT14 | 旧动画仍有视觉贡献时保持必要资源       |
| CMP-AT15 | 所有有效使用者释放后能够正确回收       |
| CMP-AT16 | 正在运行的实例不会被新资产版本意外修改    |
| CMP-AT17 | 实验档案可追溯至实际使用的编译版本      |
| CMP-AT18 | 大规模资源、编辑器及运行时性能具有实测报告  |

以上18项全部属于待正式执行的验收要求，不是已经通过的测试。

### 第二十五部分：本轮新增候选技术决议

### ACD-R313—R322 · 编译及运行数据

| 编号   | 候选决议                         |
| ---- | ---------------------------- |
| R313 | 策划资产与高效运行数据分层                |
| R314 | 区分离线烘焙、运行解析及实际执行             |
| R315 | 编译数据默认采用不可变语义                |
| R316 | 静态 MarkerTable 与实例 Cursor 分离 |
| R317 | 相同合法配置允许共享编译结果               |
| R318 | 播放解析使用统一 Resolver            |
| R319 | AnimationPlan 记录有效素材及解析配置    |
| R320 | 播放请求先验证及准备再提交                |
| R321 | 资产身份与内容版本分离                  |
| R322 | 生成结果具有明确依赖指纹                 |

### ACD-R323—R332 · 缓存与资源

| 编号   | 候选决议                       |
| ---- | -------------------------- |
| R323 | 生成依赖组织为可验证的有向无环图           |
| R324 | 依照实际输入变化进行增量失效             |
| R325 | 编译要求结构稳定及明确数值容差            |
| R326 | 烘焙完成前再次验证输入版本              |
| R327 | 无效或失败产物不得成为正式编译结果          |
| R328 | 分离分析、编译、预览及运行资源缓存          |
| R329 | 大规模动画采用可选资源提供器             |
| R330 | KV Core 不强制依赖 Addressables |
| R331 | 资源持有期覆盖全部有效播放贡献            |
| R332 | 异步请求采用身份及过期结果处理机制          |

### ACD-R333—R342 · 迁移及工程交付

| 编号   | 候选决议                    |
| ---- | ----------------------- |
| R333 | 重要资产具有 SchemaVersion    |
| R334 | 复杂数据结构变化使用显式迁移器         |
| R335 | 迁移过程应具备幂等性              |
| R336 | 时间域迁移保持原有行为并复核语义        |
| R337 | 默认在新播放请求中采用新数据版本        |
| R338 | 资产重新生成不得无条件破坏已有引用       |
| R339 | 编译及运行数据具有版本追溯信息         |
| R340 | 数据验证覆盖导入、编辑、编译、解析及发布    |
| R341 | 缓存及资源优化必须具有实际测量依据       |
| R342 | ACD、LMX、DBG 进入统一施工前决议审计 |

此前累计

### 312

本轮新增

### 30

累计候选决议

### 342

全部暂定为 Proposed。

### 第二十六部分：ACD 研究正式收官

ACD 主线研究

### 12 / 12

### 100%

ACD-00 · 系统导论

ACD-01 · 素材定义与职责边界

ACD-02 · 数据结构与消费者绑定

ACD-03 · TimeMap 与时间控制

ACD-04 · Marker 与动画语义

ACD-05 · 三轴运动与根运动分析

ACD-06 · 步态分析与足部接触

ACD-07 · Locomotion 动画语义与转向

ACD-08 · 资产导入与骨骼重定向

ACD-09 · Editor 与可视化生产

ACD-10 · Motion Matching 数据基础

ACD-11 · 数据编译、缓存与迁移

### 四十五、KV 各研究专项当前状态

ACD · 动画资产基础

12章 · 342条候选决议

研究完成

LMX · 高级 Locomotion

12章 · 366条候选决议

研究完成

KV-DBG · 动画诊断

系统导论 · 20条候选决议

待继续

KV-ELS · 求值与可见性优化

保留历史实验及研究成果

悬置

ACD 候选决议

### 342

LMX 候选决议

### 366

DBG 候选决议

### 20

目前这三条研究线累计提出了728条候选决议。这是编号层面的统计，其中存在重复原则、细化决议及有待取舍的实验方案，不等于728项独立开发任务。

### 第二十七部分：下一阶段研究建议

我建议正式进入 KV-DEV-00 · 工程审计与技术决议收敛，而不是立即开启更多大型算法研究。

| 章节        | 任务                        |
| --------- | ------------------------- |
| KV-DEV-00 | 读取云端当前源码、资产、实验及分支状态       |
| KV-DEV-01 | 归并 ACD、LMX、DBG 候选技术决议     |
| KV-DEV-02 | 建立正式产品架构与 Runtime 契约      |
| KV-DEV-03 | 制定 ACD Foundation 迁移与回归规范 |
| KV-DEV-04 | 建立高级 Locomotion 第一版施工包    |
| KV-DEV-05 | 建立统一实验、日志及 Git 存档协议       |
| KV-DEV-06 | 完整 Codex 施工任务书及阶段验收       |

其中技术决议收敛应当采用以下状态，而不是默认全部批准：

| 决议状态         | 含义        |
| ------------ | --------- |
| Accepted     | 正式纳入建设基线  |
| Revised      | 修改后采用     |
| Experimental | 先通过独立实验验证 |
| Deferred     | 延后开发      |
| Superseded   | 已被其他设计取代  |
| Rejected     | 明确不采用     |

最终目标是形成一份规模合理、职责明确、具有工程验收要求的正式技术规范。

\*\*本轮研究边界：\*\*实际重新读取了历史提交 `3b8f407` 中的 ACD、TimeMap 和 MarkerCursor 源码，并查阅了 Unity 资产依赖、序列化、批量导入及 Addressables 资源管理资料。未审计最新云端工作区，未运行新的 Unity 测试，未修改仓库，也未实际迁移资产。缓存结构、资源租约、版本发布策略、V2.0 基线与施工阶段均为本轮候选设计，原有施工授权保持不变。

### ACD 主线最终结论

我们最初研究的是一个 AnimationClip 的描述资产。

现在，ACD 的候选设计已经发展为一套完整的动画资产基础设施：

```text
原始动画
    ↓
资产导入与骨架适配
    ↓
ACD 素材定义
    ↓
运动分析与语义标注
    ↓
消费者绑定
    ↓
数据编译与缓存
    ↓
AnimationPlan
    ↓
PlaybackInstance
    ↓
真实角色动画
    ↓
KV-DBG 诊断与实验档案
```

而整个 KV 最终应该具备四项相互支撑的产品能力：

能够制作动画，能够高质量播放动画，能够解释动画表现，能够持续改进动画品质。

至此，ACD 与 LMX 两条研究主线正式收官。下一阶段应该由广泛技术研究转向工程审计、决议收敛和实际能力交付。
