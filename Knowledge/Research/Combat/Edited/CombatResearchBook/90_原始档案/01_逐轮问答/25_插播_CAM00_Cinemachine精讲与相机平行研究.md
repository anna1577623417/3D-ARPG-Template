# 25 · 插播_CAM00_Cinemachine精讲与相机平行研究

> 归档状态：原始技术文档完整附录 + 问答整理。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

再拆解unity的cinemachine提供的功能和对应的实际开发效果
进行一次精讲

镜头相关是否要单开一个会话进行精讲，并且可以平行进行
如果是，先研究，整理序章，以及给出研究路线，以及一份文件，用于开启新的会话作为研究

## AI 回答整理

结论：独立 CAM-00 至 CAM-17，与战斗和表现主线平行推进。Cinemachine 提供相机求解与混合后端，业务 CameraDirector/Targeting 仍自研。原研究以 3.x/Unity6.6 核心包文档为基线，Unity6.7 实际版本待检查。

核心：Main Camera 渲染，多个 CinemachineCamera 提供候选，Brain 选择及过渡。Position: Follow/Orbital Follow/Third Person Follow/Position Composer/Hard Lock/Spline Dolly；Rotation: Rotation Composer/Hard Look At/Pan Tilt/Rotate With Follow Target/None。球面与 Three Ring，越肩支架和独立 Camera Pivot，Damping/Dead Zone/Lookahead，Target Group/Group Framing，FOV vs Dolly，Decollider/Deoccluder/Confiner，Perlin Noise vs Impulse，Priority/Blend/Manager Cameras（Clear Shot、Mixing、Sequencer、State-Driven）与扩展。

逻辑视角与渲染相机分离，实际目标锁定筛选与切换、行为/镜头优先级、ADTL 请求、Hitstop 时间域、演出会话、无障碍自研。Input → Logical View → Combat Tick → Render Interpolation → Camera Evaluation → Render 为候选时序；比较 Smart/Late/Fixed/Manual，不预设必然最优。

独立 CameraLab：窄道、墙角、柱、楼梯、Boss、瞬移；M1 自由与越肩、M2 锁定构图碰撞、M3 反馈与时间、M4 正式集成、M5 编辑器和验收。Camera 标签是否升格留到 CAM-14。原文件包含完整 18 章目录及新会话启动指令，原相机研究和主线通过 Camera Request、Combat Result、Action NT、Time Domain 合并。

---

## 当时生成的技术文档（完整内容）

独立原文件：[ ARPG_Camera_CAM00_Research_Brief.md ](../02_原始技术文档/ARPG_Camera_CAM00_Research_Brief.md)。以下为该文件原有 Markdown 文本，不是聊天气泡逐字副本；内部研究链接与设计草案状态按原文保留，本次未重新核验。

# ARPG Camera System · CAM-00 研究序章与新会话交接

日期：2026-12-02 | 状态：研究基线 v0.1（尚未编译验证）

## 0. 新会话启动指令

本会话是 3D 战斗系统模板的独立相机研究线，与 Combat Resolution 主线平行进行。请阅读本文，继承已列出的系统契约，从 CAM-01 开始逐章精讲。以 Unity 6.7 目标环境实际安装的 Cinemachine 核心包为准，先查证官方文档与样例，再说明组件原理、参数、实际开发效果、边界、替代方案及独立实验。不要把旧版教程 API 直接照搬到新项目。每章提供中文正文、必要的概念图/可交互实验、可归档 Markdown、设计决议和验收清单。研究与实测、原作公开事实与自主设计必须区分。先设计、再实验、最后集成，不以堆叠配置代替系统理解。

## 1. 项目背景与继承契约

目标：从零重建商业插件级 Unity 3D ARPG 模板。参考战神、只狼、忍龙4、黑神话、鬼泣、死亡细胞等，不宣称掌握其内部代码。此前主线已研究 AD、ADTL、攻击体积、动态碰撞、HitRegistry、Combat Resolver、防御、受击和空间对齐；第08章研究打击反馈。

- AD（Action Definition）是玩家与敌人的统一动作单位；ActionScheduler 是动作接纳/中断权威。
- ADTL 按 Common / Attack Volume / Defense / VFX / SFX 等专项页组织；一个动作实例一个权威 NT；编辑参考 60 FPS，同时显示 Frame、ms、NT，允许亚帧，实际渲染与战斗 tick 分离。默认 60Hz 逻辑尚待验证。
- KV：自研 PlayableGraph 动画系统，非 Animator Controller 主导。MotionProfile 是累计三轴位移曲线，KCC 是真实角色运动权威。相机不得直接修正角色 Transform。
- InputReader 及既有输入系统统一接收边沿、持续输入和缓冲；不能让 Cinemachine 与 InputReader 同时驱动同一轴。
- CombatResult / HitResult / WeaponInteractionResult / ReactionResult 提供已提交事实；Attack Volume 的 ContactGroup 管理具体攻击段属性；反馈不是原始碰撞回调。
- Combat Alignment / Paired Interaction 将识破、处决、拼刀等相对空间对齐与动画演出协调；KCC 执行逻辑对齐，KV/IK 执行视觉精修。相机消费共享锚点和会话事件，不反向决定命中。
- 编辑器遵循 UI Toolkit + 可视化预览、统一时间、撤销、稳定 ID、实际 SceneView 世界 XYZ 平移轴固定等既定原则。
- 主线后续可通过 NT Event 请求镜头冲击，Window 管理持续相机模式，Curve 管理连续镜头参数；真实命中反馈必须由结算事件驱动，不能预制固定 NT 假命中。Camera 专项标签是否升格待研究，不先拍板。

## 2. 版本与资料基线

Unity 6.6 起 Cinemachine 纳入 Core Package，项目依赖升级为编辑器配套版本。已存在 6.6.0 文档；3.1 文档用于同架构概念对照，目标 6.7 实际包/API 以 Package Manager、包源码及编译验证为准。不要将 3.1.8 直接宣称为 6.7 的最新包。迁移对照：CinemachineVirtualCamera → CinemachineCamera；FreeLook → Orbital Follow + Rotation Composer + Input Axis Controller 等；Transposer → Follow；Framing Transposer → Position Composer；Composer → Rotation Composer；旧 Collider 能力需按 Decollider、Deoccluder、Third Person Follow 自带碰撞等分别检查；命名空间 Unity.Cinemachine。并非 API 一一等价。

## 3. Cinemachine 的本质

Unity Camera 执行实际渲染；CinemachineCamera 描述候选镜头的位姿、镜头参数和程序化行为；Brain 选择当前镜头并处理 Cut/Blend，将结果提交给 Unity Camera。通常单玩家一台实际 Camera 加多个候选 CM Camera，并非每个候选都额外渲染一遍。分屏/多 Brain 通过输出 Channel 与 mask 组织。Cinemachine 的 Position Control 与 Rotation Control 各选一个主行为，Noise 和 Extensions 追加修正；多个扩展的真实执行顺序必须查源码/测试，不能假定 Inspector 顺序就是运行顺序。

### 3.1 Position Control

| 功能 | 机制 | ARPG 效果/限制 |
|---|---|---|
| None | 不程序化控制位置 | 自研轨迹、固定镜头、脚本控制 |
| Follow | 按目标与绑定坐标系保持偏移，带阻尼 | 固定追随、斜视、战斗跟随；不是环绕输入系统 |
| Hard Lock to Target | 与目标位置重合 | 眼睛/头部挂点、演出定位；注意骨骼抖动 |
| Orbital Follow | 球面或三轨环绕目标、轴值与半径 | 自由第三人称、上下俯仰、环绕缩放；不负责锁定目标选择 |
| Third Person Follow | 随目标旋转的肩部/手部/镜头支架，内建避障 | 越肩、近身战斗、瞄准；独立 Camera Pivot 解耦角色朝向 |
| Position Composer | 平移以保持屏幕目标位置及距离 | 侧视、俯视、屏幕偏置；自身不旋转 |
| Spline Dolly | 沿样条定位 | 入场、Boss 阶段演出、轨道镜头；路径避障需验证 |

### 3.2 Rotation Control

| 功能 | 机制 | 实际效果 |
|---|---|---|
| None | 手动控制旋转 | 自研旋转/固定镜头 |
| Hard Look At | 直接朝目标 | 固定监控、简单锁定；易突变 |
| Rotation Composer | 旋转以维持目标屏幕构图，有阻尼/区域约束 | 非居中构图、锁定视角；不改变位置 |
| Pan Tilt | 轴输入控制偏航俯仰 | 原地观察、转台、第一人称 |
| Rotate With Follow Target | 匹配跟随目标旋转 | 独立旋转 pivot、驾驶、挂点镜头 |

推荐自由视角原型 Orbital Follow + Rotation Composer；越肩原型 Third Person Follow + 适配其旋转语义的配置（官方样例为基准，不叠加争抢旋转的组件）。实际组合需要测试。位置 Follow 与 LookAt 可使用不同参考对象：跟随玩家、看向敌人或自研构图锚点。

### 3.3 输入与运动

Input Axis Controller：映射输入轴、Gain、加减速；FreeLook Modifier：根据垂直轴修改距离、阻尼、镜头参数等。原型可以用默认输入，集成必须由 InputReader/相机输入适配器单一驱动；区分鼠标 delta 与摇杆速率，不能对两者盲目重复乘 deltaTime。研究 recentering、反转、灵敏度、pitch clamp、输入门控、模式切换时保留 yaw/pitch。阻尼是相机跟随滞后，不是 Blend；Lookahead 是预测，可能放大骨骼抖动。锁定、运动方向以无震动逻辑视角为准。

### 3.4 镜头构图/镜头参数

Rotation Composer 改旋转，Position Composer 改位置；屏幕偏移、Dead Zone、Hard Limits（具体版本字段核对）决定何时修正。Target Group 管理目标权重与半径；Group Framing 根据群体构图调整距离/FOV（依配置）；Follow Zoom 根据目标距离调整 FOV 以维持尺寸；Recomposer 修饰最终构图/镜头。FOV 改变投影，Dolly 改变相机空间位置，透视关系不同。Lens 支持透视/正交/物理相机相关参数；实际投影、宽高比、near clip、相机遮挡需专项实验。

### 3.5 环境空间约束

Decollider：将镜头从障碍物相交中推出；Deoccluder：改善目标视线并可评估镜头质量；Confiner 2D/3D：限制镜头区域，不能代替所有墙体碰撞。Third Person Follow 自身包含碰撞处理，不能盲目叠加其它避障。需要分别测试相机穿墙、目标被遮挡、近裁剪面切入墙体、镜头恢复、窄走廊、柱子、低天花板、Boss 大体型；透明遮挡、淡出材质与锁定目标 LOS 属于业务层。物理查询层与角色攻击层独立。

### 3.6 震动与打击感

Basic Multi Channel Perlin + Noise Settings：持续噪声（呼吸、奔跑、地震氛围）；Impulse Source + Listener：一次性事件冲击，方向、波形、时长、通道与传播/衰减；Collision Impulse Source：由物理碰撞触发，适合环境原型，战斗命中必须由已提交结果主动触发，避免每个攻击盒重复震动。External Impulse Listener 也可放在主相机（版本核对）；禁止同一信号无意双重叠加。FOV Punch、定向冲击、推进、回弹、动态构图由业务请求协调；相机震动强度无障碍设置、多个命中限频/合并、远近衰减、相机模式修正。局部 hitstop 中相机可独立运行；Brain Ignore Time Scale 与 Impulse 的时间策略分别验证，不代表所有组件共享同一时钟。

### 3.7 镜头管理与演出

Brain Priority/Channel、默认 Blend、Custom Blends、Cut、Blend Hint、Inherit Position；Clear Shot 从候选镜头选择较好视角（不是敌人锁定 AI）；Mixing Camera 权重混合最多八个子镜头（参考6.6文档）；Sequencer Camera 按序列切换；State-Driven Camera 面向 Animator 状态，不作为自研 KV 动作权威；Spline Cart/Roll、Dolly 路径；Unity Timeline 可覆盖 Brain 正常选择，必须通过显式所有权交接，不能让 ADTL 与原生 Timeline 同时发令。Volume Settings / Auto Focus 依渲染管线与相关组件；Storyboard 预演；Pixel Perfect 主要2D；External Camera、Brain/Camera/Manager Events、Shot Quality Evaluator、Custom Blender、CinemachineExtension / CinemachineComponentBase 是高级研究项。

## 4. 业务层与 Cinemachine 的边界

Cinemachine 提供镜头算法、镜头选择、混合和扩展基础设施；不能替代游戏自己的锁定目标选择、角色运动意图、战斗相机策略、输入权限、演出会话、镜头资源调度、结果反馈合并、无障碍设置、调试/回放。

候选逻辑架构：InputReader → CameraInputIntent；Targeting System → TargetContext；ADTL/CombatResult/InteractionSession → CameraRequest；CameraDirector 负责请求优先级、生命周期和回退；CameraRigPolicy 产出跟随/构图/镜头参数；CinemachineAdapter 将请求转成后端行为；Brain 输出渲染 Camera。逻辑 yaw/pitch/aim frame 与最终噪声震动后的 render pose 分离，不能因 hitstop 或震动改变攻击方向。

最小契约（概念字段，非已确认 API）：CameraRequestId、SourceInstanceId、Kind（Mode/Impulse/Lens/Framing/Shot）、Priority、Lifetime、ClockDomain、Target/Anchor、ProfileId、CancelPolicy。Action-bound Window 自动退出；独立演出会话使用明确租约，目标死亡/切换/销毁及时清理；多个系统不得直接写 Camera Transform 或随意调整各自 priority。时间域：动作 NT、战斗时钟、相机实时时钟、演出时间分离；更新顺序试验 Input→逻辑视角→KCC/KV→插值锚点→相机求值→渲染。Smart/Late/Fixed/Manual Update 用抖动实验决定，禁止重复更新 Brain。瞬移清除历史/使用适配器 Warp 通知（API核验）。

## 5. 研究路线（独立会话 CAM 编号）

| 编号 | 专题 | 实验产物 |
|---|---|---|
| CAM-00 | 序章与功能盘点 | 本文件 |
| CAM-01 | 相机数学与 Cinemachine 基本架构 | 坐标系、透视/正交、FOV、Brain、CM Camera、组件实验 |
| CAM-02 | 自由第三人称与输入 | Orbit、yaw/pitch、鼠标/手柄、回正、输入适配 |
| CAM-03 | Follow / Third Person Follow / 越肩 | 独立 pivot、肩切换、近身与远距、目标绑定 |
| CAM-04 | 阻尼、预测、插值与时序 | 30/60/120fps、固定60Hz、抖动/瞬移实验 |
| CAM-05 | 锁定系统 | 候选筛选、屏幕评分、切换、锁定丢失、朝向与移动 |
| CAM-06 | 构图、目标组、大型 Boss | 双目标、权重、半径、动态距离/FOV、群战可见性 |
| CAM-07 | 相机碰撞、遮挡与场景约束 | 墙角、柱子、楼梯、窄道、Confiner、遮挡淡出 |
| CAM-08 | 模式、镜头权威与混合 | CameraDirector、Priority、Blend、Cut、租约与回退 |
| CAM-09 | 屏幕震动与 Impulse | Perlin vs Impulse、6轴、方向、波形、衰减、合并 |
| CAM-10 | FOV、Dolly、回弹与镜头参数 | 独立曲线、速度/蓄力/命中镜头测试 |
| CAM-11 | Hitstop 与相机时间域 | 单方冻结、全局慢动作、相机输入和音画同步 |
| CAM-12 | 战斗演出与配对交互 | 识破、拼刀、处决、Boss 转阶段、对齐锚点、退出 |
| CAM-13 | Spline Dolly、镜头序列与 Timeline | 轨道镜头、入场、演出权威交接 |
| CAM-14 | Camera Profile 与 ADTL 接入 | Marker/Window/Curve、结果驱动反馈、跨系统命令 |
| CAM-15 | Camera Studio 与调试器 | 视锥、屏幕构图线、目标评分、碰撞轨迹、Blend曲线、时间尺 |
| CAM-16 | 样板预设与实机对比 | 战神式、只狼式、忍龙式、死亡细胞式（自主实验而非原作参数） |
| CAM-17 | 性能、无障碍、回归与合并 | CameraLab 验收、接口冻结、主线集成报告 |

顺序：基础（01–04）→ ARPG 实用（05–08）→ 打击表现（09–11）→ 演出（12–13）→ 工程化（14–17）。不要将锁定、碰撞与震动全部写进一个巨大 MonoBehaviour。主线可以在 CAM-09/11/14 尚未结束时使用 MockCameraFeedback 接口继续研究 VFX/SFX/Hitstop。

## 6. 平行开发计划与合并门槛

CameraLab 独立场景：胶囊角色、可移动假人、不同身高 Boss、墙柱楼梯、狭窄走廊、斜坡、瞬移点。首先只依赖输入意图和可移动 anchor；建立假 HitResult/ReactionResult，不等待真正战斗。用程序集隔离 Camera.Core（纯业务）、Camera.Cinemachine（后端适配）、Camera.Editor、Camera.Tests（命名待定）；不强制过早抽象多个后端。只允许 adapter 接触 Cinemachine 类型，核心请求可替换后端。独立分支或工作树进行实验，合并时使用接口文档和测试；不依赖多个 AI 会话自动同步记忆，重要决议回写项目文档。

M1 自由视角/越肩/无抖动；M2 锁定/构图/环境避障；M3 震动/镜头冲击/时域；M4 演出/ADTL；M5 编辑器/性能/无障碍。验收：无输入重复、镜头无双写、30/60/120 渲染下行为稳定、切换无明显跳帧、锁定目标销毁回退、瞬移无长距离拖尾、碰墙不穿透且恢复稳定、震动不改变逻辑瞄准、重复攻击盒不重复震动、取消/死亡释放镜头请求、播放与拖动可重建、低震动模式不影响战斗判定。性能指标在真实工程测量，暂不捏造预算数据。

## 7. 官方学习资料

- Unity 6.6 核心包变化：https://docs.unity.com/en-us/engine/6000.7/manual/whats-new/unity66
- 升级说明：https://docs.unity.com/en-us/engine/6000.7/manual/upgrade-guides/upgrade-guide-unity66
- Cinemachine 6.6 Camera：https://docs.unity.cn/Packages/com.unity.cinemachine@6.6/manual/CinemachineCamera.html
- Brain：https://docs.unity.cn/Packages/com.unity.cinemachine@6.6/manual/CinemachineBrain.html
- 3.1 功能索引（概念补充）：https://docs.unity.cn/Packages/com.unity.cinemachine@3.1/manual/Reference.html
- 官方样例：https://docs.unity.cn/Packages/com.unity.cinemachine@6.6/manual/samples-tutorials.html
- FreeLook：https://docs.unity.cn/Packages/com.unity.cinemachine@3.1/manual/FreeLookCameras.html
- Third Person Follow：https://docs.unity.cn/Packages/com.unity.cinemachine@3.1/manual/CinemachineThirdPersonFollow.html
- Input Axis：https://docs.unity.cn/Packages/com.unity.cinemachine@3.1/manual/CinemachineInputAxisController.html
- Deoccluder：https://docs.unity.cn/Packages/com.unity.cinemachine@3.1/manual/CinemachineDeoccluder.html
- Decollider：https://docs.unity.cn/Packages/com.unity.cinemachine@6.6/manual/CinemachineDecollider.html
- Impulse：https://docs.unity.cn/Packages/com.unity.cinemachine@6.6/manual/CinemachineImpulse.html
- Manager Cameras：https://docs.unity.cn/Packages/com.unity.cinemachine@6.6/manual/CinemachineManagerCameras.html
- 官方源码仓库：https://github.com/Unity-Technologies/com.unity.cinemachine

官方样例优先：Brain Update Modes、ThirdPersonWithAimMode、Clear Shot、Cutscene、Mixing Camera、Portals、Running Race。以实际安装包样例命名为准。后续再补充 GDC、各游戏开发者公开演讲及真实对比视频。

## 8. 暂定决议与待验证

CAM-D01 独立相机研究线，不阻塞战斗主线。D02 Cinemachine 作为优先使用的后端，不从零复写全部算法。D03 自研业务层掌控镜头请求与权限。D04 逻辑视角不受表现震动干扰。D05 一套输入权威，统一时序。D06 ADTL 的 NT 权威保持不变，镜头按明确时域运行。D07 锁定目标与构图是不同机制。D08 独立 CameraLab 和回归后合并。以上属于设计建议，非已经完成的工程事实。没有检查本地 Unity 6.7 安装或编译 API，没有实际游戏逐帧测试；6.6 文档及 3.1 索引存在版本差异，后续每章须核对。Camera 标签、优先级数值、镜头模式和程序集接口尚待确认。

## 9. 新会话第一条消息（直接复制）

> 本会话是 3D ARPG Template 的 Camera System 独立研究线。请以附件《ARPG_Camera_CAM00_Research_Brief.md》为基线，继承其中的 AD/ADTL、KV、MotionProfile/KCC、InputReader 和 Combat Result 契约；先阅读文件，再开始 CAM-01《相机数学与 Cinemachine 基本架构》。以目标 Unity 6.7 实际包版本为准，逐项精讲官方功能、参数、实际效果与局限，提供概念图、交互实验、独立 CameraLab 施工建议和 MD 归档。不要直接照搬旧版 API，也不要未经验证宣称实现已完成。每章结束给出可执行的验收与下一章入口。

