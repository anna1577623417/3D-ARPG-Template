# Animancer Pro v8.0.0 源码剖析 · 第六轮

**主题**：Layer、WeightedMask、Animation C# Jobs、蓄力→全身动作、Root Motion、IK 集成  
**证据范围**：用户上传的 `Animancer Pro v8.0.0.unitypackage`，静态读取其 Runtime/Editor/Samples C# 源码；另以 Unity 6 官方 API 和 Animancer 官方发布文档核对。  
**验证状态**：已完成源码静态核对；**未运行 Unity、未测真实性能和视觉效果**。  
**架构用途**：作为独立开发一款 Unity 6 动画插件的需求、候选方案和实验纲要。本文不包含对受限商业代码的重发或源码改写。

---

## 0. 摘要与决策

1. Animancer v8 默认 `AnimancerLayerMixerList` 委托 Unity 的 `AnimationLayerMixerPlayable` 实现覆盖、Additive、AvatarMask；这是成熟的基础层混合路径。
2. v8 的 `WeightedMaskLayerList` 是可替换层列表的 **双输入（Base + 1）覆盖型骨骼混合器**。不是通用 N 层、Additive、逐骨骼 Root Motion、缩放通道混合系统。
3. `WeightedMaskMixerJob.ProcessAnimation` 对每根绑定 Transform 的 **local position / local rotation** 分别作权重插值：`alpha = layerWeight * boneWeight`；其 `ProcessRootMotion` 对根运动 `velocity` 与 `angularVelocity` 使用 **layerWeight**，没有按根骨 `boneWeight` 混合。
4. `WeightedMaskLayers` 通过多组 Mask 预设和渐变服务于“局部蓄力→全身释放”，但仅改变 Mask 权重不能自动切换 Clip、处理输入权限、处理 KCC 运动、保证关键骨骼连续。
5. 自研方向：**内置 LayerMixer 为默认后端；高级可选 WeightedBoneLayerMixer；可独立配置 RootMotionPolicy；集成官方 Animation Rigging；显式 GraphOwner / NativeBuffer 生命周期。**
6. 本轮设定 7 项 ADR 草案和 10 项实验；**不冻结**多层算法、Root Motion、IK 排序与性能结论，先通过 Unity Animation Lab 验证。

---

## 1. 逐文件源代码证据

根目录：`Packages/com.kybernetik.animancer/`

| 代码路径（Runtime unless noted） | 重点行区间 | 检查得到的事实 |
|---|---|---|
| `Runtime/Core/AnimancerLayerMixerList.cs` | 19–25, 34–70 | 创建 `AnimationLayerMixerPlayable`，支持 `SetLayerAdditive` 和 `SetLayerMaskFromAvatarMask` |
| `Runtime/Core/AnimancerLayerList.cs` | 20–49, 177–194, 246–269 | 抽象层列表；每层拥有动画 Mixer；抽象默认 Additive/Mask setter 是空实现 |
| `Runtime/Core/Nodes/AnimancerLayer.cs` | 152–176, 951–1005 | Layer 的 Additive/Mask 代理；每层 Play / Fade；播放状态管理 |
| `Runtime/Core/Weighted Mask Layers/WeightedMaskLayerList.cs` | 10–19, 59–94 | 显式说明仅支持 Base+1；收集 Animator 子 Transform，剔除 root，绑定 Stream Handle，分配 Persistent NativeArray |
| `Runtime/Core/Weighted Mask Layers/WeightedMaskMixerJob.cs` | 25–44, 48–82 | `ProcessRootMotion` 和 `ProcessAnimation` 是两个不同混合路径；后者仅本地位置与旋转 |
| `Runtime/Core/Weighted Mask Layers/WeightedMaskLayers.cs` | 57–113, 138–218 | Awake 替换 Graph 的 LayerList，初始化默认权重组，按当前权重向目标组渐变 |
| `Runtime/Core/Weighted Mask Layers/WeightedMaskLayersDefinition.cs` | 25–63, 81–97, 197–260 | Transform + 展平的权重组数组；Index 映射；局部验证和缺失/重复 Transform 清理 |
| `Runtime/Core/AnimancerGraph.cs` | 198–221, 537–562, 714–751 | 替换 Layer Mixer；可插入输出 Animation Job；Graph Dispose 注册 Native 资源 |
| `Samples~/04 Layers/02 Dynamic Layers/LayeredAnimationManager.cs` | 39–88 | 双层 Mask；将当前 Action 在 Base 层播放并对齐 Time；淡出 Action 层 |
| `Editor/GUI/Weighted Mask Layers/WeightedMaskLayersDefinitionWindow.cs` | 34–91, 132–152 | 基于 IMGUI TreeView 的多组骨骼权重编辑界面 |

**版本注意**：Animancer 官方 v8.3.0 更新（2026-03-28）明确新增了 Weighted Mask Layers 的根运动权重控制，并修复 `SetWeights` 的层索引偏移；因此不能把 **v8.0.0 的 Root Motion 限制**推广为所有新版本的现状。用户上传版本仍应按上述源代码分析。官方 changelog：https://kybernetik.com.au/animancer/docs/changes/animancer-v8-3

---

## 2. 权重的四个层次及其数学

### 2.1 逐骨骼覆盖层（v8 的双层近似）

第 b 根骨骼，对覆盖层定义：

\[
\alpha_b=\operatorname{clamp}(W_{layer}M_b,0,1)
\]

\[
p_b=(1-\alpha_b)p^0_b+\alpha_b p^1_b
\]

\[
q_b=\operatorname{Slerp}(q^0_b,q^1_b,\alpha_b)
\]

其中位置、旋转在**局部骨骼空间**，而非世界空间。v8 源码使用 `LerpUnclamped / SlerpUnclamped`，不会在该 Job 内主动 clamp；上式 clamp 是自研安全契约建议。旋转还依赖四元数最短路径/符号规范。

**不等式提醒**：`StateWeight != LayerWeight != BoneMaskWeight != IKConstraintWeight`。`layerWeight=1` 且 `boneWeight=0` 的腿部不会接收覆盖层姿态，但 **根运动不是按这个腿部权重计算**。

### 2.2 多层覆盖时的顺序

如果自研 N 层，推荐先明确有序 Override（而不是声称所有层权重相加后取平均）：

\[
P_b^{(k)}=\operatorname{Blend}(P_b^{(k-1)},P_{k,b},\alpha_{k,b})
\]

顺序不交换：`Layer A -> Layer B` 通常不等于 `Layer B -> Layer A`。例如胸部同时受到蓄力、瞄准、受击修正影响，后层应有明确优先级；同一骨骼叠加多层在姿态和性能上都须测试。

### 2.3 Additive 和 Override 不同

加法层不是把 `q_overlay` 直接覆盖基底，而是相对某个**参考姿态**构建偏差。简化局部旋转定义：

\[
\Delta q=q_{ref}^{-1}q_{overlay},\qquad q_{out}=q_{base}\,\operatorname{Slerp}(I,\Delta q,\alpha)
\]

局部平移可定义 `p_out = p_base + alpha * (p_overlay-p_reference)`。矩阵/四元数作用侧和局部空间必须统一；非交换旋转与角色骨骼层级不应混淆。

这属于**独立插件候选算法说明**，并非 Animancer v8 WeightedMaskJob 的现有功能。v8 默认 `AnimationLayerMixerPlayable` 具有 SetLayerAdditive，但 v8 自定义 WeightedMaskLayerList 没有实现对应 Additive 行为；其抽象父类默认 setter 是空实现，容易出现“UI 看起来能设置、运行时没有效果”的接口风险。未来 API 必须提供能力检测或显式错误。

---

## 3. 游戏场景 A：Walk/Run 时双手蓄力→全身释放

### 3.1 阶段契约

| 阶段 | Base | Upper Overlay | 骨骼控制 | KCC/Gameplay |
|---|---|---|---|---|
| Charge Enter | Walk/Run | 进入蓄力 Clip | 上身逐渐接管；骨盆低权重 | 继续允许移动 |
| Charge Hold | Walk/Run BlendSpace | Charge Hold/Loop | 腿/骨盆保留步态；手臂完全蓄力 | 运动规则、方向/速度由 Gameplay/KCC 控制 |
| Release | Release Attack FullBody | 可选同步 Release Upper | 腿/骨盆交给 Attack；上半身保持姿态连续 | Gameplay 禁止新的移动意图，不强迫瞬间清零真实速度 |
| Recovery | Idle/Move/Run | Overlay Fade Out | 姿态交回 Locomotion | 允许依据战斗窗口恢复输入 |

**失效模式**：只让 Mask 从 Upper 扩大到 FullBody，但上层仍播放 ChargeHold —— 腿部会收到错误的 ChargeHold 腿姿态；只让 Layer 整体淡出，再让 Base 淡入 Release，可能导致手臂双重淡化并突跳。

### 3.2 两条实现路线

**路线 A（首版）**：内置 LayerMixer + 基础层 CrossFade 到 Release；上层同步播放/保留对应的 Release Upper 并淡出；对齐时间和中断规则。优点是成熟、可复用 Unity 实现；缺点是可能需要双轨道播放同类 Clip，时间同步更重要。

**路线 B（高级）**：一个 Action Pose 来源 + 动态权重分布，骨骼从 ChargeHold 的上身覆盖逐步迁移到 FullBody Release，支持每根骨骼独立的 Easing。优点是表达能力更强；代价是自研骨骼混合器、过渡优先级和 Root Motion policy。

**建议**：先交付 A 的完整链路，验证场景后再实现 B。不可把 A+B 同时作为强制基础层架构。

---

## 4. 源码风险：Root Motion 可能在视觉层被遮罩时仍生效

对于 Animancer v8.0 的 `WeightedMaskMixerJob`：

- 骨骼 `ProcessAnimation`：使用每骨骼 `alpha_b = W_layer × M_b`。
- 根运动 `ProcessRootMotion`：使用 `W_layer` 混合输入流 `velocity / angularVelocity`，未查阅逐骨骼权重。

**示例**：ChargeHold 覆盖层权重为 1，但 Hips/Leg 的 Mask 权重为 0。身体下半部仍由 Base 表达，但如 ChargeHold Clip 具有根运动，根运动通道的混合可偏向覆盖层。这是从代码能得出的**潜在表现风险**，实际角色最终位移还受 Animator.applyRootMotion、OnAnimatorMove、KCC 的消费策略影响，必须运行测试。

### 建议的自研 RootMotionPolicy（优先于自定义骨骼解算）

- `BaseOnly`：仅基底地面步态产生期望运动，适合移动中蓄力。
- `ExplicitSource`：指定某一动作来源成为根运动权威，适合完整冲刺/翻滚。
- `WeightedSources`：多根运动来源按显式权重混合，用于精确允许的混合运动。
- `ExternalKCC`：动画只产生视觉姿态，不驱动实际位移。
- `MotionComposer`：动作 RootMotion、技能位移、击退按业务策略组合，由 KCC 解决碰撞；与具体项目移动框架集成。

**设计约束**：根运动控制必须有独立配置和可视化，不能简单沿用骨骼 Mask；Yaw、平移高度、水平位移与撞墙后反馈允许分开定义。

---

## 5. 动画 Jobs、Graph 拓扑与 IK

### 5.1 两个可比较的 Graph 后端

```text
Option A — 内置基础后端
  Base (AnimationMixerPlayable) ─┐
  Action (AnimationMixerPlayable)├─ AnimationLayerMixerPlayable
  Additive (optional) ───────────┘
                                └─ Optional Rigging Jobs ─ Output

Option B — 可选 Weighted 后端
  Base Layer Stream ────────────┐
                                ├─ WeightedBoneBlendJob ─ Rigging ─ Output
  Action Layer Stream ──────────┘
```

`WeightedMaskLayerList.cs:82–84` 使用 `AnimationScriptPlayable.Create`，并设置 `SetProcessInputs(false)`；在 Job 内手动读取两个输入 `AnimationStream`。要自研三层以上的混合必须显式定义输入遍历、骨骼顺序、Root Motion 和 Additive 的语义。

### 5.2 绑定与原生内存

源代码把 Animator 的子 Transform 收集进 `Bones`，忽略根对象，然后逐一 `Animator.BindStreamTransform`；Job 中保存两个 `Allocator.Persistent` NativeArray，Graph 持有 IDisposable 注册表并销毁时 Dispose。

建议下一代：
- 用骨骼 BindingDescriptor 和稳定 BoneID 表达配置，Runtime 针对 Avatar 绑定句柄，不在可复用 SO 里保存 Scene Transform。
- 明确覆盖的动画通道（position/rotation/scale），其他骨骼要有**传递基底值**的清晰语义。
- 指数退化测试：缺骨、错 Avatar、Avatar 替换、重复绑定、Domain Reload off、Graph Dispose 后再 Evaluate。
- 缓存 `SkeletonBinding`，只在角色/Avatar 改变时重建；不是每帧重绑。
- 测量所有 Transform（包含非骨骼节点）遍历开销与只绑定必需 Transform 的差异；省略绑定时必须验证未写入通道如何安全传递。

### 5.3 IK 处理顺序

默认优先试验：

```text
Clip sampling → BlendSpace → Layer/Masks
    → Inertialization (optional) → Aim/IK/Foot Lock → Output
```

合理性：对脚部接地点做最终约束，减少前面混合或惯性修正破坏 Foot Lock 的风险。但手部武器约束、Root Motion、惯性缓存阶段还需要实验，不应锁死 Pipeline。

Unity Animation Rigging 的 `RigBuilder.Build(PlayableGraph)` 能将节点构建到外部 PlayableGraph；`SyncLayers()` 与手动 Evaluate 支持显式控制，故**优先探索官方 Rigging 集成，而非第一版自研所有 Solver**。

官方参考：https://docs.unity.cn/Packages/com.unity.animation.rigging@1.3/api/UnityEngine.Animations.Rigging.RigBuilder.html

---

## 6. 编辑器设计：从骨骼权重表升级为姿态可视化

v8.0 的 `WeightedMaskLayersDefinitionWindow` 基于 IMGUI TreeView + 多列 Group 权重。优势是单骨骼数据精确、支持预设；问题是只看表格不直观，不利于检查实际姿态。

我们建议：

1. 左侧 Skeleton Tree（搜索、分组、语义骨骼）
2. 右侧 3D Preview（按骨骼有效权重显示热力颜色）
3. Mask Preset Tabs（Upper / Full / Aim / Hit）
4. 下面 Timeline（Weight Fade、Action Clip、CrossFade 曲线）
5. Root Motion Overlay（显示选择的源；明确不是随骨骼颜色自动计算）
6. Inspector（Override/Additive、参考姿态、Easing、合法性、版本/迁移）
7. Debug 对比模式：BaseOnly / Layered / FullBody / WithIK

**编辑器不直接依赖具体战斗 FSM**：插件只存动画来源、权重、Mask、时间和过渡；技能能不能释放属于 Gameplay。

---

## 7. 技术选型矩阵

| 方案 | 维护成本 | 逐骨骼柔性 | 多层 Additive | Root Motion 控制 | 首版建议 |
|---|---|---|---|---|---|
| 内置 AnimationLayerMixerPlayable | 低 | AvatarMask 为二值包含/排除 | 支持 | 仍需项目 Policy | **默认** |
| v8 式双输入自定义 Job | 中 | 支持 | v8.0 未实现 | 默认按 Layer Weight | **只作为研究参考** |
| 自研 N 层 WeightedBoneBlendJob | 高 | 支持 | 需自行设计/测试 | 可统一另设 Policy | **后续可选高级模块** |
| 全部换成 ECS/Burst 自研骨骼系统 | 极高 | 灵活 | 全自研 | 全自研 | **不建议** |

性能不能凭框架类型决定；至少分开测：权重求解开销、Graph 连接维护、Job 处理骨骼、动画采样、Skinned Mesh 更新、GC Alloc。角色数量取 1/10/50/100，骨骼数和同时活动层数同时变化。

---

## 8. 重大架构决策草案

| ADR | 议题 | 初步裁定 | 状态 |
|---|---|---|---|
| ADR-026 | LayerMixer 内置后端还是完全自研？ | 内置默认，自研 Weighted 可选 | Proposed |
| ADR-027 | 多层骨骼 Mask 的组合顺序 | 有序 Override；Additive 独立定义 | Requires Test |
| ADR-028 | Bone Mask 如何跨 Avatar 复用 | 语义 ID + SkeletonBinding，而非共享 Scene Transform | Proposed |
| ADR-029 | Root Motion 权威 | RootMotionPolicy 独立，不隐式复用 Mask | Strong Proposal |
| ADR-030 | Charge→Release 全身接管 | 两套候选实现，以 LayerMixer 路线为基线 | Requires Test |
| ADR-031 | Inertialization / IK 处理次序 | 默认层混合→惯性→IK，需姿态缓存实验 | Requires Test |
| ADR-032 | Weighted/Jobs 最小内存与性能契约 | GraphOwner 管 NativeBuffers，Profiler 实测 | Proposed |

---

## 9. Unity Animation Lab 实验矩阵

| ID | 场景 | 核心测量 / 验收 |
|---|---|---|
| LAYER-01 | Idle + 上半身射击 | 骨盆/双腿不被覆盖；上身控制正常 |
| LAYER-02 | Run + Charge Hold | 步态相位保持、胸/腰权重渐变无突然姿态跳变 |
| LAYER-03 | Charge Release | 腿/盆接管、上层动作时间对齐、不中断奇怪姿态 |
| LAYER-04 | Release 连续打断 Dodge/Hit | 中断时姿态可解释；Layer 不残留过期权重 |
| LAYER-05 | Root Motion 污染 | 上半身 Overlay 有 RootMotion；对比 BaseOnly 与默认权重混合 |
| LAYER-06 | Additive 命中/瞄准 | 同骨骼多个层 Override/Additive 顺序及参考姿态 |
| LAYER-07 | Foot IK + FullBody 动作 | 层混合/惯性/IK 三种次序对足部误差的影响 |
| LAYER-08 | 缺失或多余 Transform | 无越界/NaN，清晰编辑器错误提示 |
| LAYER-09 | Animator/Avatar 重建 | NativeArray/Handle 正确解绑/重建，无 Job 安全错误 |
| LAYER-10 | 1,10,50,100 角色 | 主线程、Jobs、动画采样、GC、活跃层数统计 |

至少记录：层权重、5 根骨骼姿态差/角速度、Root Motion 期望/实际 delta、脚接触滑移、Graph 节点数、每帧 GC、Animator/Jobs 耗时。

---

## 10. 后续第七轮准备

按照既定研究计划，下轮是 **Event + TransitionLibrary**：事件时间语义、动画中断后旧事件、持续窗口、从 A→B 的过渡规则，以及 Gameplay Action 对 VFX/Hitbox 的权威边界。

第六轮尚未做 Unity 实测，不应在后续报告中把 ADR 结论写成已验证事实。

### 外部资料

- Unity AnimationLayerMixerPlayable：https://docs.unity.com/en-us/engine/6000.5/script-reference/unityengine/animations/animationlayermixerplayable
- Unity IAnimationJob：https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/animations/ianimationjob
- Unity RigBuilder：https://docs.unity.cn/Packages/com.unity.animation.rigging@1.3/api/UnityEngine.Animations.Rigging.RigBuilder.html
- Animancer Weighted Mask Layers：https://kybernetik.com.au/animancer/docs/manual/blending/layers/weighted/
- Animancer v8.3 变化：https://kybernetik.com.au/animancer/docs/changes/animancer-v8-3
