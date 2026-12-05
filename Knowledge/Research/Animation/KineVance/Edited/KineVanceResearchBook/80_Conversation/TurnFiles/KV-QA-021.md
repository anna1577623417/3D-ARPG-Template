---
uid: "KV-QA-021"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 10504
source_line_end: 10910
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-021 · 有没有motion match机制的研究，这个机制是为了解决什么问题，不改向的strafe移动时脚步问题吗 请你结合最新的状态机研究给出的一些结论，进一步完善kv的理论设计

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：10504–10910。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：有没有motion match机制的研究，这个机制是为了解决什么问题，不改向的strafe移动时脚步问题吗  
请你结合最新的状态机研究给出的一些结论，进一步完善kv的理论设计

A：思考了 2m 25s

### KineVance 专题 07：Motion Matching、Strafe 脚步问题与新版 ARPG 状态机

2026-11-29 · Unity 6.6 · Animancer Pro 8.0.0 · 最新 FSM 复盘联合评审

### 一、先给结论：Motion Matching 不只是为了解决 Strafe 脚步问题

Motion Matching（运动匹配）是一种基于动画数据库的姿态选择技术。

它主要解决的问题是：

> 当角色可以随时加速、减速、急停、反向、侧移或改变朝向时，怎样根据当前身体姿态和预期运动轨迹，选择一段最适合继续播放的动画？

你的理解抓住了其中一个非常典型的场景：角色朝向保持不变，但移动方向任意改变的 Strafe Locomotion。

不过，Motion Matching 并不是专门的脚步防滑算法，也不能单独保证脚掌永远贴地。

![- YouTube](https://images.openai.com/static-rsc-4/M-lKYrtMUDtvp0qez0pLqXVe6WPZrB2u6Mn8f_zK0yA5vD5DB69Fppt5AiUXA-grwNF4PTTmv9rgJEVeEc72nruJpK85s04a5Yif8ivnX_z7DdcjYELxZBlbFSw218CV4JPuYStZ0s_lKAZ3oXP2TL82Fu-Poag7JFdrDE_ACE7dwpYGzHWzMQgYO1higlN0?purpose=fullsize)

![Epic Games releases Game Animation Sample Project with over 500 free animations | Computer Graphics World](https://images.openai.com/static-rsc-4/YQsM4QzX5JpsdXQi_fP3g3ExSTt3vnApEKJXZ8a1WoD6pHHXtcYnmd89JBkh2KLJPkDk7DZOPUaSTcM3lZMgUjd40SB62lo0-0NiV5b_oc_JnL-MjDbJ2Qw3OmAe4WixeEYt39hFE6LWx4ySJkNV3PmZJyp--5AK9szcH8rB7_vp2gxMvQTe8DhHcMVDTTUN?purpose=fullsize)

![Game Animation Sample | Fab](https://images.openai.com/static-rsc-4/oGPxvLiZpmWVeZfybTI1zzHG5l23UrddaHG35AlfhF7lzYliH0GTNwsrjfD8KTMBNlxhj0ucog2YL4rksaQ2aZ-6Xf2d4QzzgBXlzquzWr1Yxif7zBn79rU8AgAhyCaA7W15hrqZne81WS7SNK1aNOUr9FGDqy4bUKIxxvLWR49mchTl0A4PiHYgrzOq9S2g?purpose=fullsize)

![Motion Matching Male Locomotion Set - Unreal Engine Asset](https://images.openai.com/static-rsc-4/yCedgfCph7iVAiyQxoOw-4PnsRO_-MyxVgAwBY_SgLl047Go66G3TgOYv2HbMPNr_X_r7M1DBiEq2s9s0sNm2EfN-TeUfu-wARhN5rcyznIBNcCM5MgfxbSzYgpcmW_DfXOkwJbkHe47ELIQvSzVU1kWS1nZMQMUYOlDU8WHKAYJsjsObvdp55l0pxyBmb_e?purpose=fullsize)

![Motion Matching: Replacing State Machines for locomotion- Unreal 5.5 — Michelle E. Molina](https://images.openai.com/static-rsc-4/jyyxJwMcyT6EshMkxankZGRECjJAUt3cV9hyUDjEhK8UeGiXyimixDqOfwKjwfKryEM8Q1DbtPlywIgcJ4sOf5liS-auMkD6866YL3c2ZbR9AqdlvnsIR3o7qWKPaQ28mbv22zjp7uVoIMWg2_Mm2Y5ohKuVxOpTdA2XlJGOw-p4cSxCGKrpIg-QxRokGFGB?purpose=fullsize)

![Motion Matching Locomotion System in Unreal Engine | Community tutorial](https://images.openai.com/static-rsc-4/aimjiPkafxbuiSw4yUmUzksnmVSvZepUIjK45D7zHYcDKkfy51r9QXAPc7pZ7NmJEMO1UjbffjyNTXLW9A7R_ReKVnpjEstPhYH84Dbs0qND3hQaWPxwmr4oYMAbIoOdrlR7pRi3hJvIbnl4RS2sPReTYQ9ejiIu5_0-1JMZu6unCHPasRblMh8Uur_ow9EN?purpose=fullsize)

![Tus primeros 60 minutos con Motion Matching | Tutorial](https://images.openai.com/static-rsc-4/quiPYbnBLZV8ShkdsKL4RvTJWjoZWoXWc2m6Y5TolMa4U7-0UWsEPQs62Pp17j5RLf54-nbdNN-5N6JGF-vOrdlL-cjg1F8pYPRvMp4AVjGK0eWesnmtcion0_s1IWkdCmCl8nr0J8_MCFP4kOqRZu2xL2YPLv938Jgpa8gOzclY-xKC5hmXr3icjLXBJ1rq?purpose=fullsize)

![MotionMatching | Fab](https://images.openai.com/static-rsc-4/fFf2AIFd5k8vEEZs8CtXH_PvwGS2TNzb2BCpsOl6sxTeIAuBP13h_NmEH1fdG7esdNbvaetC2CsYnc9HtL7Ahi-stS0DnFPgQVvzhYcpw3TkeoftVOE6xNLzibhWOvirsBynPyy-zS5B3eTRqhNVMGA2TFlcpgic5FGAwbB2cHIpYeSFL1Zl06aMU7Wer04I?purpose=fullsize)

![Tus primeros 60 minutos con Motion Matching | Tutorial](https://images.openai.com/static-rsc-4/yPL0-MYNSA6Dw8rtdwf8gCdQ9hXcqYbMKaqIJRRCF0Xh_EGUUcce_kStELFIXce7rkAKkWWovmeaTpMqxoWdqohIgJlwQAtwHoL_tO-wlY3GkfPPtqqC3djnchQgY7yHP6E_a9Twpx8ORLjLk9C69H_yr8eXLjhILeWSG5qOrcegSD2idmGvXy9UJlejGsJD?purpose=fullsize)

参考 Unreal Engine 的 Game Animation Sample：动作选择可以结合角色当前姿态和未来运动轨迹，而不是只根据速度与方向选择一段循环动画。Epic Developer Community

### 它与传统 BlendSpace 的区别

| 传统 BlendSpace       | Motion Matching             |
| ------------------- | --------------------------- |
| 依据速度、方向等参数计算动画权重    | 依据当前姿态、轨迹和其他特征搜索动画帧         |
| 通常在固定几个 Clip 之间混合   | 可以从动画数据库中选择某个 Clip 的任意合适时间点 |
| 对开始、停止和反向运动往往需要额外状态 | 可以利用数据库中的起步、急停、转向素材寻找合适的动作  |
| 更容易控制和调试            | 更依赖动画覆盖率、搜索配置与运行时诊断         |
| 对少量动画资源很友好          | 更适合拥有较丰富高质量动作库的项目           |

例如同样是从站立突然向左移动：

传统的 2D BlendSpace 可能立即将左移循环动画权重提高，导致角色从不合适的脚步相位开始侧移。

Motion Matching 则可以考虑当前哪只脚正在支撑、双脚的位置和速度，再寻找一段更适合开始向左迈步的动画。

但如果数据库根本没有合适的左侧起步动画，它仍然只能从不够合适的素材里选择。

Ubisoft 的 Motion Matching 研究也明确指出，它依赖已有动画数据，并不凭空组合出数据库未提供的复杂动作。ubisoft.com

### 二、Strafe 脚步问题其实包含五个不同问题

假设角色始终朝向敌人，玩家通过 WASD 前后左右移动。

| 问题       | 视觉表现           | 首选解决技术                                   |
| -------- | -------------- | ---------------------------------------- |
| 方向覆盖不足   | 向左移动却仍像向前跑     | Directional BlendSpace / Motion Matching |
| 脚步相位错乱   | 左右脚突然交换，出现踩空   | Phase Matching / Pose Matching           |
| 步幅与速度不一致 | 胶囊移动很快，脚却迈得很小  | Stride Warping                           |
| 支撑脚滑动    | 脚已经踩地，却继续沿地面滑行 | Foot Lock + IK                           |
| 角色转向突变   | 朝向变化时脚和骨盆突然拧动  | Orientation Warping / Turn-in-Place      |

因此，不能将这些问题全部归结为缺少 Motion Matching。

尤其是你此前特别关心的“角色反复扭头、急停、瞬间反向，但动画不能闪一下”，更需要一整条姿态连续性处理链。

Epic 的 Lyra 官方动画设计就同时使用了 Distance Matching、Stride Warping、Orientation Warping、Turn-in-Place 和动画分层，而不是只依赖一种技术。Epic Developer Community

### 我建议 KineVance 将它们定义为五个独立模块

```text
Locomotion Animation
    │
    ▼
Pose Selection
    ├── 1D / 2D BlendSpace
    ├── Phase-Matched Selection
    └── Motion Matching
    │
    ▼
Pose Transition
    ├── CrossFade
    └── Inertialization
    │
    ▼
Pose Correction
    ├── Stride Warping
    ├── Orientation Warping
    ├── Foot Lock / IK
    └── Pelvis Adjustment
    │
    ▼
Final Character Pose
```

Motion Matching 负责选得更对；Pose Transition 负责切得自然；Pose Correction 负责让最终姿态更符合真实移动和地面。

这三个职责不能合并成一个巨大的 MotionMatchingController。

### 三、结合最新 FSM 复盘：KineVance 不应该增加第二套 Gameplay FSM

我重新读取了你在 2026 年 11 月 29 日完成的《ARPG FSM：旧项目源码复盘与从零重建参考 v0.1》。

这份文档核对了旧仓库固定提交 `f8f8a0693d9ab066f2dab88c8fc5316277f79d67`，确认旧 `StateMachine<T>` 内核本身比较简单；复杂度主要堆积在约 1398 行的 `PlayerActionState`、约 630 行的 Locomotion 状态等业务代码中。旧系统还存在转换提交权分散、同状态重入通知不完整等风险。

这对 Motion Matching 的架构定位非常关键。

### 3.1 需要区分三种完全不同的状态

| 系统                      | 它回答的问题                  | 示例                                      |
| ----------------------- | ----------------------- | --------------------------------------- |
| Gameplay FSM            | 角色目前允许执行什么行为？           | Free / Executing / Traversal / Disabled |
| ActionSession / CFG     | 当前具体在执行哪个动作，何时结束、取消或派生？ | Attack、Dodge、Dash → Spin                |
| KineVance Pose Selector | 当前应该呈现哪段动画的哪一帧？         | RunLeft 第 0.37 秒                        |

其中第一行是当前讨论采用的新版候选状态模型，不是旧仓库已有的状态枚举。

Motion Matching 只改变第三行的决策方式。

因此，即使角色连续十次在 Walk、Strafe、RunStart、RunStop 和 Turn180 的不同动画帧之间搜索切换，Gameplay FSM 也不需要跟着发生十次状态转换。

这可以直接避免重新制造之前 `PlayerLocomotionState` 那种巨大业务状态。

### 3.2 推荐的新结构

Input / AI / Replay

Gameplay FSM + ActionSession

权限、动作、取消、时间轴、统一转换提交

Motor / KCC

真实速度、接地、期望轨迹、碰撞

Action Animation Request

Clip、Range、TimeWarp、层权重

KineVance Animation Runtime

Locomotion Pose Selector

BlendSpace / Phase / Motion Matching

Action Pose Player

受 ActionClock 与 Binding 控制

Transition → Layer Mixer → Pose Warping → Foot IK

需要特别强调：Gameplay 状态、Animation Selection Mode 与动画 Clip，都不应强制一一对应。

比如 `Executing` 状态中进行一个允许移动的上半身射击动作：

* ActionSession 决定射击的前摇、开火和后摇。

* KCC 继续处理角色移动。

* Motion Matching 继续选择腿部 Locomotion 姿态。

* Action AnimationBinding 覆盖上半身。

* KineVance 按 Mask、骨盆权重和 IK 规则组合最终姿态。

这也是为什么我们之前研究的 Hips 权重、逐骨骼 Mask、Animation Jobs 和 ActionClock 不能被 Motion Matching 替代。

### 四、Motion Matching 的核心算法：为什么它能找到更合适的脚步？

假设角色正在向前跑，右脚刚刚落地。

玩家突然输入左后方移动。

传统 BlendSpace 可能直接提高左后移动动画的权重，但目标动画此时可能恰好是左脚落地的姿态。

Motion Matching 则会在动画数据库中寻找同时满足两个条件的姿态：

* 当前双脚、骨盆和身体速度尽可能接近。

* 后续一小段动画轨迹尽可能符合左后方移动的目标。

因此，动画不一定从目标 Clip 的第一帧开始播放。

例如它可能选择：

`Strafe_BackLeft @ 0.37s`

因为这个时间点恰好具有较合适的支撑脚和运动趋势。

### 4.1 核心评分函数

可以用一个概念性的代价函数表达：

\\begin{aligned}
C(i)={}&w_pC_{\\text{pose}}(i)\\\\
&+w_vC_{\\text{velocity}}(i)\\\\
&+w_tC_{\\text{trajectory}}(i)\\\\
&+w_fC_{\\text{facing}}(i)\\\\
&+w_cC_{\\text{contact}}(i)\\\\
&+w_sC_{\\text{switch}}(i)
\\end{aligned}

| 项目         | 主要意义                   |
| ---------- | ---------------------- |
| Pose       | 当前手脚和骨盆位置与候选姿态有多相似     |
| Velocity   | 当前骨骼速度与候选姿态的运动速度有多接近   |
| Trajectory | 候选动画的未来运动轨迹与角色期望轨迹有多吻合 |
| Facing     | 动画朝向和期望面朝方向的匹配程度       |
| Contact    | 支撑脚与脚步接触状态是否匹配         |
| Switch     | 是否值得中断当前 Clip，切换到新的候选  |

这里的权重需要经过数据归一化和实验调节，不能直接将米、米/秒和角度差的原始值相加。

特别是 `Switch Cost`：如果只取每一帧的最低分，系统可能不断在几段相近动画间反复跳转。

所以成熟方案通常还需要继续播放偏置、最小切换收益、查询间隔等机制。Ubisoft 的研究就特别强调：选择新动画的收益必须足以证明这次切换值得发生。ubisoft.com

### 4.2 为什么搜索器不能自行控制角色的实际位移？

因为你的框架已经明确采用：

MotionProfile / Motor 生成位移请求 → KCC 求解真实位移。

MM 读取的未来轨迹应该是运动系统提供的预测结果，而不是由动画搜索器直接决定玩家走到哪里。

例如角色面向前方，玩家输入向左：

* FacingYaw 保持不变。

* DesiredVelocity 指向左方。

* KCC 提供最近的实际速度和接地状态。

* MM 搜索合适的左侧移动姿态。

* Foot IK 根据最终真实位置进行修正。

如果 KCC 因墙壁阻挡而无法左移，就需要更新预测轨迹，否则 MM 可能持续选择快速左移的动画，角色却一直贴墙原地踏步。

这一点也说明 Motion Matching 与我们此前研究的碰撞驱动技能切换是不同层级：碰撞产生运动事实，Gameplay 决定是否进入下一技能，而 MM 只根据新的运动上下文更新姿态。

### 五、完整 MM 与轻量级 Pose Matching，该选哪个？

我建议分三步，不要立即从完整 Motion Matching 起步。

![Pose Warping in Unreal Engine | Unreal Engine 5.7 Documentation | Epic Developer Community](https://images.openai.com/static-rsc-4/LbUYIEh41bD-jz6OOjFAMZZpJvDlT_hKNIDTIxvqPY-YnJCJZGNdmo3AqAPUTopbfbEma_H06-AkQwmjwasOigZWepF8tmmEdNYwgl8SsSqmRI0i4xhCAK3TxV8CxwN7MmGctykYWlLfK8FK2HpGdjh__qJGFLZM5SjCag_zltHOBCkMah43h9cr7Q2TWH2N?purpose=fullsize)

阶段 A：BlendSpace + 姿态修正

保留已有 2D BlendSpace，补齐左移、右移、后退、起步和急停素材；加入脚步相位匹配、Stride Warping、Orientation Warping、Foot Lock。

最适合立即解决 Strafe 的基础质量问题。

![Tus primeros 60 minutos con Motion Matching | Tutorial](https://images.openai.com/static-rsc-4/yPL0-MYNSA6Dw8rtdwf8gCdQ9hXcqYbMKaqIJRRCF0Xh_EGUUcce_kStELFIXce7rkAKkWWovmeaTpMqxoWdqohIgJlwQAtwHoL_tO-wlY3GkfPPtqqC3djnchQgY7yHP6E_a9Twpx8ORLjLk9C69H_yr8eXLjhILeWSG5qOrcegSD2idmGvXy9UJlejGsJD?purpose=fullsize)

阶段 B：Pose-Matched Transition

只对 Start、Stop、Pivot、180° Turn 等容易瞬闪的位置建立小型姿态数据库，选择更合适的 Clip 入口时间。

这是我最推荐优先进行的搜索算法实验。

![Game Animation Sample | Fab](https://images.openai.com/static-rsc-4/oGPxvLiZpmWVeZfybTI1zzHG5l23UrddaHG35AlfhF7lzYliH0GTNwsrjfD8KTMBNlxhj0ucog2YL4rksaQ2aZ-6Xf2d4QzzgBXlzquzWr1Yxif7zBn79rU8AgAhyCaA7W15hrqZne81WS7SNK1aNOUr9FGDqy4bUKIxxvLWR49mchTl0A4PiHYgrzOq9S2g?purpose=fullsize)

阶段 C：完整 Motion Matching

实现离线 Pose Database、未来轨迹搜索、特征权重、检索加速、动画重选和搜索调试器。

作为 KineVance 的可选高级 Locomotion 模块，而不是所有角色强制使用。

为什么先推荐 B？

因为你现在最希望解决的是动作切换瞬间的质量，而不是整个项目缺少大量可配置的 Locomotion 动画能力。

小型 Pose Matching 能够充分复用我们已经研究的：

* KineVance 的隔离角色预览和动画采样基础设施。

* AnimationClipPlayable、CrossFade、Inertialization。

* FootContact Marker 和动作相位。

* AnimationPlan、PlaybackInstance 和资源缓存。

它还可以独立测试，无须立即建立一个庞大的动作数据库。

### 六、值得实际研究的 Unity 开源项目

![\[Released\] Motion Matching for Unity - Advanced Character Animation - Page 6 - Community Showcases - Unity Discussions](https://images.openai.com/static-rsc-4/RwCQDMh7OEdOKU275cBVoH5FRnH69zTgU_C3hRcfRY1GF8ehu-CTE-oMg1v0TrFAAeZSHGW1yuwq1QED-BdesaRdNjnjJvJOyAQc8Nll5fS-sR_c6vtPHnHT061qOMEhX-MTBqfK89I0Xifg4OctAUbczfQGsi_Kd_MUI6tbZJKQ3_V0YrYVIlUaRT_3k8kI?purpose=fullsize)

[JLPM22 / MotionMatching](https://github.com/JLPM22/MotionMatching?utm_source=chatgpt.com)

适合研究完整 Unity MM 运行链：动画特征烘焙、姿态数据库、角色轨迹、Inertialization 和 Foot Lock。项目要求 Unity 6+，提供示例场景。GitHub

![Environment-aware Motion Matching - Jose Luis Ponton, Sheldon Andrews, Carlos Andujar, Nuria Pelechano | Academic Research](https://images.openai.com/static-rsc-4/nXQvHYxlkGjH5x6B6gb1o5kmHsN0iaOP8GuzAQnbiJ8LELegF4EQDx6kC1g6bVZihjAlKw5JNIv9lSwNilE01midp9ObJf_jxj8c5ID_jds45bLZvjVZczrOnbXtZdm02leQyCFT2KFQ0JS2DH7J_f3mOsyxIV44vtwtekf9XPHf7UcHVpnrrsasDohT_Td_?purpose=fullsize)

[Environment-aware Motion Matching](https://github.com/UPC-ViRVIG/Environment-aware-Motion-Matching?utm_source=chatgpt.com)

SIGGRAPH Asia 2025 研究实现，增加环境特征和障碍物惩罚，已在 Unity 6.2 测试。特别适合以后研究狭窄地形和障碍环境下的动画选择。GitHub

![Getting Started with Kinematica | Kinematica | 0.8.0-preview](https://images.openai.com/static-rsc-4/ySNjhodU1PynkEVDTPy4QC2JuQY45pEb42Is-q3LZBtlLqOi-4hhbtHTbMKR88ubty7wut7jKgBE0yZrRqmvp9bN4NDuXzbC6FLhgxcxoD_l4LRhkgmWeFlxd1e5YxU7QZsQXTczjA7n-HPPao-CSBwHLEjTH0VtF2IVW5lDkb7jq_C3oycBJGx8D_LFg_Kg?purpose=fullsize)

[Kinema Motion Matching](https://github.com/Nekuzaky/kinema-motion-matching?utm_source=chatgpt.com)

值得研究其 Burst 搜索、姿态与轨迹特征、Foot Phase 成本项、编辑器记录和调试工作流。具体性能仍需要在 Unity 6.6 自己测试。GitHub

另外，Unity 曾经开发过官方的 [Kinematica](https://docs.unity.cn/Packages/com.unity.kinematica@0.5/manual/Overview.html?utm_source=chatgpt.com) 运动匹配系统。它的技术文档仍然很有价值，尤其是离线动画采样、语义标签、未来轨迹和运行时查询的分工。但它是早期 Preview 技术资料，不能直接当作 Unity 6.6 的现成正式解决方案。

这轮还检查了你上传的 Animancer Pro 8.0.0 包目录：没有找到独立命名的 MotionMatching 或 PoseSearch 专项模块。Animancer 的播放、Mixer 和 Fade 机制可以成为实现 MM 的底层基础，但不能把它们直接等同于已经实现的动画姿态数据库搜索。

### 七、KineVance 理论架构需要正式新增的能力

我建议将以下接口概念加入 Runtime，现阶段只确定设计方向，不冻结字段。

```csharp

public interface ILocomotionPoseProvider
{
    PoseSelectionResult SelectPose(
        in PoseQueryContext query);
}
```

不同策略都可以实现这个接口：

```text
ILocomotionPoseProvider
├── BlendSpaceProvider
├── PhaseMatchedProvider
└── MotionMatchingProvider
```

输出的是一个姿态播放选择结果，概念上包含：

`AnimationClip + StartTime + SelectionReason + MatchingCost`

而不是 Gameplay 状态转换。

后续由 KineVance 已有的 Animation Runtime 接管播放、混合、事件和层权重。

对于完整 MM，我建议进一步增加：

| 模块                     | 核心职责                        |
| ---------------------- | --------------------------- |
| PoseDatabaseBaker      | 离线采样骨骼、速度、脚步和轨迹特征           |
| PoseSearchDatabase     | 保存可检索的只读姿态数据                |
| TrajectoryProvider     | 从 Motor 与角色朝向提供未来运动预测       |
| PoseSearchEngine       | 对候选进行过滤、评分和选择               |
| SelectionDiagnostics   | 记录为什么选择某段动画及其某一帧            |
| FootContactCoordinator | 保证脚步 Marker、Foot Lock 和音效一致 |

为了以后商业化，完整数据库搜索甚至可以作为独立的 `KineVance.MotionMatching` 可选模块安装。

另外，AnimationBinding 仍然应该保留 ClipRange、Duration、TimeWarp 和 Marker。MM 不应擅自修改一个攻击动作的播放持续时间或取消窗口。它优先服务 Locomotion；对于需要精确攻击姿态的 Action，继续让作者定义明确的动画绑定。

### 八、最值得验证的五项实验

| 实验            | 对照方案                                    | 验收重点                  |
| ------------- | --------------------------------------- | --------------------- |
| Strafe 左右快速切换 | 2D BlendSpace / Phase Matching / MM     | 支撑脚是否突然交换             |
| 180° 原地反转     | 普通 CrossFade / 姿态匹配入口                   | 是否出现你描述的姿态瞬闪          |
| 角色撞墙急停        | 普通循环 / Distance Matching / MM           | 动画是否继续原地跑步            |
| 攻击结束立刻侧移      | 普通 Fade / Pose-Matched Reentry          | 下肢姿态是否自然承接攻击          |
| 上半身攻击 + 下半身移动 | AvatarMask / Weighted Mask + Locomotion | Hips、腿部和 Foot IK 是否冲突 |

除了视觉效果，我建议量化足部滑动：

E_{\\text{foot}}=
\\int_{\\text{FootContact}}
\\left\\|\\mathbf v_{\\text{foot,horizontal}}(t)\\right\\|\\,dt

它表示足部处于接触状态时，在世界水平面上滑动的累计距离。

这个指标需要结合 FootContact 标记、最终 IK 姿态、角色世界移动和地面状态测量，才能进行公平对比。

### 九、本轮正式研究文档

KineVance 专题 07 · Motion Matching × FSM

数学模型、Strafe 问题分类、MotionProfile 协同、10 项 ADR、12 项测试，以及 Unity / Unreal / SIGGRAPH 资料

下载完整技术设计报告

### 本轮最终判断

我不建议我们把 KineVance 重做成一个完全由 Motion Matching 驱动的动画系统。

更好的长期设计是：

Gameplay FSM 管行为权限，ActionSession 管具体战斗动作，KCC 管实际运动，KineVance 管姿态选择、过渡、分层和修正；Motion Matching 是 KineVance 可选择的一种高级姿态搜索策略。

这与最新 FSM 复盘的核心教训是一致的：减少职责混杂，比增加状态机层数或堆叠高级算法更重要。

而从真正改善游戏手感的角度，我建议优先攻克 Strafe 相位匹配、Turn-in-Place、Foot Lock、Stride/Orientation Warping，以及攻击结束后的 Pose-Matched Reentry。

这些能力即使将来完整 Motion Matching 上线也不会过时；相反，它们会成为完整 MM 输出后进行姿态修正的必要基础。

