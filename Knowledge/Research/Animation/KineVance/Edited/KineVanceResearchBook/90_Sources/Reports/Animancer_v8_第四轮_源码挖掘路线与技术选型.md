# Animancer Pro v8.0.0 第四轮：混合、分层、事件、Root Motion、编辑器与后续源码挖掘路线

> 分析对象：用户上传的 `Animancer Pro v8.0.0.unitypackage`，已直接解包并检查 C# 源码。此报告不转载原插件受保护的具体实现。  
> 证据标签：**[S]** 已从包内源码确认；**[W]** Unity/Epic 官方公开文档；**[D]** 独立插件候选设计；**[T]** 尚需 Unity 实验验证。  
> 限制：没有运行 REA、Unity Editor、PlayMode 或 Profiler；性能优势不是实测结论。任何商用独立实现均需核查 Animancer 授权与开源依赖许可。

## 1. 本轮确认的源代码事实（非性能结论）

| 主题 | 源码定位（相对于 `Packages/com.kybernetik.animancer/`）| 观察 |
|---|---|---|
| 1D 速度混合 | `Runtime/Mixer States/LinearMixerState.cs:224-289` | 在相邻阈值对上计算线性比例；其余参与者权重清零；尾部可选速度外推；对阈值排序有验证 |
| 2D Cartesian 混合 | `Runtime/Mixer States/CartesianMixerState.cs:47-141` | 使用 Gradient Band Interpolation；阈值集合变化时缓存两两向量因子；计算所有候选动画权重并归一化 |
| 2D Directional 混合 | `Runtime/Mixer States/DirectionalMixerState.cs:53-204` | 参数转换到方向角+距离的极坐标差异，并计算两两权重；输入为零向量有特殊角度处理 |
| 延迟重算 | `Runtime/Mixer States/MixerStateT.cs:183-209` | 参数/阈值变化置 dirty，并进入 Graph PreUpdate；不是每帧无条件重算 |
| 普通层混合 | `Runtime/Core/AnimancerLayerMixerList.cs:15-69` | 通过 Unity `AnimationLayerMixerPlayable` 控制 Additive/AvatarMask |
| 逐骨骼 Mask | `Runtime/Core/Weighted Mask Layers/WeightedMaskLayerList.cs:59-94`；`WeightedMaskMixerJob.cs:12-82` | 为骨骼绑定 TransformStreamHandle，使用 NativeArray 权重，AnimationScriptPlayable，逐骨骼 Local Position Lerp 和 Local Rotation Slerp |
| Mask 渐变 | `Runtime/Core/Weighted Mask Layers/WeightedMaskLayers.cs:78-113` | 定义分组，支持 SetWeights 和 FadeWeights |
| Root Motion 混合 | `Runtime/Core/Weighted Mask Layers/WeightedMaskMixerJob.cs:26-44` | 根速度与角速度基于输入流的 layer weight 处理；没有按逐骨骼 Mask 计算根运动 |
| Event Dispatcher | `Runtime/Core/Events/AnimancerEvent.Dispatcher.cs:100-152,199-255,342-455` | 用前后 Normalized Time 检查跨越事件、循环、倒放与结束事件；Seek 可使前次时间标记失效 |
| TransitionLibrary | `Runtime/Utilities/Transitions/Transition Libraries/TransitionLibrary.cs:19-145` | 按 Key/别名查找 Transition，能按 from→to 查询不同 FadeDuration |
| Root Motion Redirect | `Runtime/Utilities/Redirect Root Motion/RedirectRootMotion.cs:60-68`；`RedirectRootMotionToCharacterController.cs:43-50` | 在 OnAnimatorMove 利用 deltaPosition/deltaRotation；派生实现可转交 CharacterController.Move |
| Preview Player | `Editor/Previews/TransitionPreviewPlayer.cs:14-40,209-239` | 有独立 Preview Graph，重建/停止再 Evaluate；可指定 From/To Transition 并手动应用时间 |
| Preview Renderer | `Editor/Previews/AnimancerPreviewRenderer.cs:128-170` | 使用 PreviewRenderUtility、相机、灯光渲染预览 |
| 编辑器技术 | `Editor/**/*.cs` 全局检索 | 当前检查未找到 `VisualElement`/`GraphView`/`UIElements` 使用；主要是现有 IMGUI 编辑器架构（不是完整 UI 技术审计） |

## 2. 数学说明与候选方案

### 2.1 1D 速度阈值混合

参数 `v` 位于相邻动画样本 `v_i ≤ v ≤ v_{i+1}` 之间，则 `u = (v-v_i)/(v_{i+1}-v_i)`、`w_i=1-u`、`w_{i+1}=u`。建议基线支持 1D 速度混合，但额外定义脚步相位同步，不能把“速度插值正确”等同于“没有滑步”。

### 2.2 2D Cartesian Gradient Band（数学抽象）

阈值 `p_i∈R²`，构造 `k_ij=(p_j-p_i)/||p_j-p_i||²`。候选权重 `ŵ_i(p)=max(0,min_{j≠i}[1-(p-p_i)·k_ij])`，再 `w_i=ŵ_i/Σŵ_j`。该模型说明其与三角形重心坐标是两类不同算法；具体浮点截断、阈值判定以源码为准。缓存成对系数的空间与初始化时间近似 O(N²)，参数变更重算权重约 O(N²)，但不是每帧必然重算。

### 2.3 2D Directional（原则）

对 Strafe/朝向移动，速度向量 `v=(v_x,v_z)` 可拆成 `s=||v||`、`φ=atan2(v_x,v_z)`。方向差值应处理角度绕回，而位置采样通常可直接使用笛卡尔空间。原源码使用 Polar Gradient Band 并处理零向量方向的特殊情况。比较候选：Gradient Band（可处理非均匀样本）、Delaunay + Barycentric（局部、可视化三角形明确）、RBF（平滑但有参数/成本）和规则网格 Bilinear（简单但要求完整网格）。

### 2.4 按骨骼混合（教学模型）

对于骨骼 `b`：`α_b = layerWeight * mask_b`，位置用 `p_b = (1-α_b)p_base + α_b p_overlay`，旋转用 `q_b = slerp(q_base,q_overlay,α_b)`。这表达 WeightedMaskMixerJob 的核心几何意义。它不等于平滑的上身武器姿态；脊柱过渡、骨骼遮罩权重平滑、根运动要另行规定。

### 2.5 Event 越过语义（独立候选）

循环 Clip 事件发生在归一化相位 `e`，从绝对归一化时间 `a` 前进到 `b`，一种明确的前向端点规则 `(a,b]` 的事件数量为 `N = floor(b-e) - floor(a-e)`。例如 `e=0.4,a=0.2,b=2.6`，触发三次。该公式是我们可以选择的 API 合同示例，不表示已验证 Animancer 对所有端点使用完全相同的规则。需要单独定义倒放、Seek、HitStop、多次 Evaluate、事件权威来源。

### 2.6 Root Motion 与 KCC

优先规定 `Δx_desired = Combine(clipMotion, abilityMotion, externalMotion)`，再通过 `KCC.Solve` 得到 `Δx_actual`，并将 `Δx_desired - Δx_actual` 输出给运动修正/脚步求解。这里的 Combine 不能简单永远相加：需定义 local/world frame、旋转组合顺序与技能优先级。Source 的 RedirectRootMotion 只是 Motion 交接示例，不证明复杂的 KCC 协调已有实现。

## 3. 真实游戏场景对照

1. **八方向 Strafe**：镜头锁定敌人，角色面向敌人，输入由前切右后；比较 Directional Gradient Band、Triangulation、RBF 的权重变化、脚步同步和“方向绕回”效果。记录 8 方向输入轨迹与脚接触点。
2. **边跑边挥刀**：下身继续跑动，右臂挥刀，上半身受 Mask 控制，骨盆/脊柱过渡需平滑。比较 AvatarMask 硬边界与 Per-bone feathering 的关节角速度及旋转突变。
3. **楼梯+脚 IK**：Root Motion/KCC 决定角色真实位移，Foot IK 处理足掌与地面接触；比较 IK 在 Inertialization 之前或之后的姿态连续性和脚滑。
4. **长动画跳帧**：30 FPS 下动画突然从 normalizedTime=0.25 到 0.75，hit marker 在 0.5；事件必须按定义触发或进行明确补发策略，不能依赖精确碰到事件时间。
5. **编辑器拖时间**：用户拖到 0.7s 预览上一段攻击动作后又拖回 0.1s，观察姿态与事件是否可重现；拆分 Stateless Pose Preview 与 Stateful Simulation Playback。
6. **被墙阻挡的突进**：动画预期前进 2m，但 KCC 只前进 0.6m，动画与位移是否解耦，如何避免穿模/脚滑。

## 4. 技术选型：优点、代价与验证

| 议题 | 选项 | 主要优点 | 主要代价/风险 | 优先验证 |
|---|---|---|---|---|
| 2D Mixer | Gradient Band | 无需人工三角剖分；稀疏样本可用 | 权重影响域非局部，O(N²) 重算 | 八方向输入路径与阈值边界 |
| 2D Mixer | Triangulation+Barycentric | 局部几何直观，权重易可视化 | 三角退化与外推策略复杂 | 拖动权重点是否突变 |
| 2D Mixer | RBF | 视觉连续可调、适合较非规则采样 | 参数、全局影响、权重正性与解算成本 | 同样样本集的误差与性能 |
| Layer | Unity AvatarMask | 简单、内建、易互操作 | 通常不足以表达任意骨骼渐变 | 奔跑挥刀脊柱过渡 |
| Layer | Per-bone Animation Job | 精细控制、可做权重渐变 | 需绑定、缓存和资源释放，所有骨骼每角色成本 | 30/80/150 骨骼性能 |
| IK | Animation Rigging 集成 | 缩短首版研发，现成约束工具 | Graph Ownership、Pipeline 与 RigBuilder 集成需验证 | 脚 IK + 手 IK 两个动作 |
| IK | 自研 IK Solver | 最大控制，可能更针对战斗 | 数学、校准、工时、维护成本大 | 现有包不足才做 |
| Editor | UI Toolkit + Editor Preview | 编辑器样式统一、绑定/视觉组件完善 | Timeline/节点画布仍需专门开发 | 可编辑状态、Undo/Redo |
| Graph Editor | Graph Toolkit（条件采用） | 官方图编辑交互能力 | Unity 小版本/包版本兼容性 | 最低支持版本编译和扩展测试 |
| Motion | `OnAnimatorMove` Adapter | 简单兼容现有 Animator 与 CharacterController | 复杂 KCC 与预测位移方案需要协议 | 实际/预期位移差 |

## 5. 下一阶段源码挖掘批次

### Round 5（P0）：Mixer / Parameter / Synchronization

读取 `ManualMixerState.cs`、`MixerStateT.cs`、`LinearMixerState.cs`、`CartesianMixerState.cs`、`DirectionalMixerState.cs`、Smoothed 参数，以及状态同步相关代码。交付：权重数学、时间同步合同、2D Mixer ADR、八方向可视化原型需求。

### Round 6（P0）：Layer / Weighted Mask / Animation Jobs

读取 `AnimancerLayerMixerList.cs`、`WeightedMaskLayerList.cs`、`WeightedMaskMixerJob.cs`、`WeightedMaskLayers.cs`。交付：Per-bone mask data schema、RootMotion 接口、骨骼绑定生命周期、IK Pipeline order ADR。

### Round 7（P0）：Events / TransitionLibrary / Gameplay Time

读取 `AnimancerEvent.*`、`TransitionLibrary*`、相关 Transition assets 与 Editor drawers。交付：Event interval semantics、跳帧倒放边界、from→to transition matrix、Combat adapter 设计。

### Round 8（P1）：RootMotion / Manual Evaluate / KCC Integration

读取 `RedirectRootMotion*`、Graph 时间 API、事件时间迁移。交付：AnimationClock/EvaluateContext、MovementIntent/PoseOutput 契约、KCC 与动画可复现实验。

### Round 9（P1）：Editor Preview / Node Visual UX

读取 `TransitionPreviewPlayer.cs`、`AnimancerPreviewRenderer.cs`、`TransitionPreviewWindow*`、`TransitionLibraryWindow`、Drawers。交付：PreviewScene 方案、性能缓存/缩略图、Animation Debugger、UI Toolkit/Graph Toolkit 兼容评估。

### Round 10（P1/P2）：全量生命周期、平台、性能与商品化

整理各包 `asmdef`、Editor/Runtime 边界、Domain Reload、Graph Ownership、Native Resource Dispose，统一 Benchmark Lab，封装 UPM 包与测试示例。

## 6. 必须建立的实验与数据

- **B01** 1D 速度插值与相位同步（Idle/Walk/Run）。
- **B02** 2D Cartesian vs Directional 8 向输入；速度接近零、前后切换、方位角绕回；检查权重的非负、总和、连续性。
- **B03** 2D 重复样本、共线样本、稀疏样本、所有候选权重近零时的归一化安全。
- **B04** 上半身攻击：硬 Mask vs 逐骨骼渐变；展示 Spine1/2/3、Clavicle、Hand 曲线。
- **B05** 30/80/150 骨骼，1/10/50/100 角色，AvatarMask vs Per-bone Job 的 CPU/Worker、GC、Native 内存。
- **B06** Animation Events：跨帧、跨多循环、倒放、Seek、Stop/Restart、低权重 FadeOut。
- **B07** 编辑器 Scrub 与 Gameplay Play 事件行为差异。
- **B08** RootMotion→KCC 被阻挡、台阶、斜坡、平台；姿态与位移关系。
- **B09** IK 前/后惯性处理的双手握剑和阶梯脚锁定；可视化脚步漂移。
- **B10** TransitionLibrary from→to 规则冲突、回退、别名修改和序列化升级。

### 实验日志协议

所有实验必须存储：测试资产 GUID/版本、Unity 版本、Rig 类型与骨骼数、动画集合、输入时间序列、算法参数、Profiler 截图、Pose 骨骼角速度采样和录像，最终汇入各 ADR。禁止只凭肉眼或只凭代码宣称绝对性能领先。

## 7. 代码模块候选图（独立插件，不照搬 Animancer）

```text
Animation.Runtime
├── Kernel/
│   ├── GraphOwner / AnimationClock / EvaluationContext
│   └── PlaybackInstance / PlaybackHandle / TransitionPlanner
├── Mixing/
│   ├── IBlendWeightSolver
│   ├── Linear1D / Directional2D / Cartesian2D / Triangulated2D
│   └── PhaseSynchronization
├── Layers/
│   ├── LayerStack / BoneMaskAsset / PerBoneBlendJob
│   └── AdditivePosePolicy / RootMotionPolicy
├── Pose/
│   ├── PoseHistory / Inertializer / PoseDiagnostics
│   └── OptionalRiggingBridge
├── Events/
│   ├── MarkerTrack / EventDispatcher / EventPolicy
│   └── GameplayEventAdapter
└── Motion/
    ├── RootMotionSource / MovementIntent / MovementResult
    └── CharacterMotionAdapter
Animation.Editor
├── Preview/ (PreviewScene + isolated Graph)
├── BlendSpace/ (parameter plane + live weights)
├── Mask/ (bone hierarchy heatmap)
├── Timeline/ (markers, curves, scrub)
└── Diagnostics/ (graph live trace + profiler overlays)
```

> 非所有子目录都应单独 asmdef。引入抽象必须有明确依赖、测试需求或复用场景。

## 8. 公开资料

- Unity Layer Mixer API: https://docs.unity.cn/6000.4/Documentation/ScriptReference/Animations.AnimationLayerMixerPlayable.html
- Unity Animation C# Jobs: https://unity.com/blog/engine-platform/animation-c-jobs
- Unity Animation Rigging workflow: https://docs.unity.cn/Packages/com.unity.animation.rigging@6.6/manual/RiggingWorkflow.html
- Unity UI Toolkit: https://docs.unity.com/en-us/engine/6000.6/manual/uitoolkits/ui-system-compare
- Unity Graph Toolkit: https://docs.unity.com/en-us/engine/6000.6/manual/extending-the-editor/gtk-index
- Epic Blend Spaces: https://dev.epicgames.com/documentation/en-us/unreal-engine/blend-spaces-in-unreal-engine
- Epic Game Animation Sample: https://dev.epicgames.com/documentation/en-us/unreal-engine/game-animation-sample-project-in-unreal-engine
- Animancer 8.0 official change log: https://kybernetik.com.au/animancer/docs/changes/animancer-v8-0/
