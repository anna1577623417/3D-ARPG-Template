# Animancer Pro 8.0.0 源码剖析 · 第五轮

## Mixer + Synchronization 深度评审 / 独立 Unity 6 动画插件技术选型

> 评审时间：2026-11-24。基础材料：用户上传的 `Animancer Pro v8.0.0.unitypackage`，本轮重新从 package 实际解出相关 C# 文件；并参照 Animancer 官方技术文档、Unity 6 Playables API、Unreal Engine Sync Groups 文档。**静态源码检查与独立 Python 数学复算已完成；没有在 Unity Editor/Player 执行本轮运行时和视觉实验。**
>
> 权属边界：本文对受商业授权约束的代码只做行为与架构描述，不复制其实现作为自研插件源码。示例接口与伪代码均为独立技术设计草案。

## 0. 本轮决策摘要

1. 将 BlendWeightSolver、SyncClock、ClipPhaseMapping、PlaybackRatePolicy、PlayableBinding 分为独立模块。BlendSpace 不决定 Gameplay Gait、KCC 或角色运动权限。
2. 保留基础 **Normalized-Time Sync**，但对新接入的明显不同步子动画引入最大速度修正/相位捕获策略，避免一帧追齐造成异常速度；这项改良要做可控对照测试。
3. 增加可选 **Marker/Foot-Phase Sync**。Clip 元数据由 Editor 分析/人工标记，运行时只消费烘焙后的轻量相位表。正常 Walk/Run 可先用归一化同步，复杂步态改用语义相位同步。
4. Idle 默认不参加步态同步。Stop/Start/Pivot 是非循环动作或不同动作语义，需要与循环 Sync Group 分开。
5. 支持显式同步策略：Off、Normalized、MarkerPhase；另提供 SyncGroup 的 Leader/Follower 或 WeightedConsensus 策略。不要因为切换数学 Solver 就重建整个 PlayableGraph。
6. 建立可观测性：Clip Weight、Configured Speed、Real Playable Speed、Raw Normalized Time、Semantic Phase、Contact、Foot Slip、Root/KCC Speed 统一显示。

---

## 1. 源码证据索引（指向用户上传的 v8.0.0 包）

以下均是 package 内 `Packages/com.kybernetik.animancer/` 相对路径；行号针对上传的 v8.0.0 版本：

| 文件与区间 | 源码直接支持的结论 |
| --- | --- |
| `Runtime/Mixer States/MixerStateT.cs:138–163` | 改变 `Parameter` 后调用 `SetWeightsDirty()`；本身不执行每帧参数平滑 |
| `Runtime/Mixer States/MixerStateT.cs:183–208, 283–288` | Dirty 时执行权重重算；`Update()` 先重算权重，随后调用父类同步逻辑 |
| `Runtime/Mixer States/LinearMixerState.cs:223–289` | 找到相邻阈值，计算两子状态的权重；可对超过最大阈值的线性 Mixer 进行速度外推 |
| `Runtime/Mixer States/ManualMixerState.cs:172–335` | Mixer 的 RawTime / Length 是子动画加权计算；优先考虑已同步子集 |
| `Runtime/Mixer States/ManualMixerState.cs:866–914` | 新增子状态的自动同步静态开关默认 true；最小同步总权重默认 0.01；同步列表读取器会产生新数组 |
| `Runtime/Mixer States/ManualMixerState.cs:925–985` | 嵌套 Mixer 将同步子状态交给最高层 Mixer 管理；Mixer 本身不是被当作普通同步子 Clip |
| `Runtime/Mixer States/ManualMixerState.cs:989–1033` | 退出同步时恢复内部 Playable Speed 到状态配置速度 |
| `Runtime/Mixer States/ManualMixerState.cs:1124–1233` | 计算各子状态加权归一化时间和速度，再以内部 Playable Speed 尝试在下一次求值中追齐 |
| `Runtime/Mixer States/ManualMixerState.cs:1237–1275` | 嵌套子状态权重乘上中间层权重；同步器计算包含父级的真实有效速度 |
| `Runtime/Utilities/TimeSynchronizer.cs:89–153` | 非 Mixer 内部持续同步；切换前保存原归一化时间，切换后按相同组回填给新状态，并补偿 `deltaTime` |
| `Runtime/Utilities/Transitions/Transition Types/ManualMixerTransitionT.cs:192–224` | Mixer Transition 资产保存每子状态的同步开关和速度配置 |
| `Runtime/Core/AnimancerGraph.cs:1173–1196, 1271–1293` | PreUpdate 更新列表、时间与帧标记；源码明确说明 PreUpdate 成员执行顺序并不稳定 |
| `Runtime/Core/UpdatableListPlayable.cs:45–55` | 通过 ScriptPlayable/PlayableBehaviour 的 PrepareFrame 接入图更新 |

需要强调：来源的 `RawTime` 行为不等于自己动画插件的数据模型必须照搬；我们的目标是建立独立契约及可验证实现。

## 2. 动作场景：为什么要同步？

**场景 A：普通 Walk ↔ Run。** Walk 长 1.2 s、Run 长 0.7 s；都按 1× 播放时，分别每秒前进 0.833 和 1.429 个周期。初始同相，随后逐渐漂移，脚可能一左一右。

**场景 B：低速 Idle ↔ Walk。** Idle 不是交替落脚循环；若纳入与 Walk 相同的同步组，会错误影响 Walk 播放速度。应只混姿态，不加入足部周期同步。

**场景 C：八方向 Strafe。** 左前、右前、侧向、后退 Clip 的足步模式、左右脚先后次序可能不同。2D 权重求解器只能决定姿态贡献，不能理解“左脚支撑”语义。按 FacingMode/Direction 组织同步组，必要时标注 Contact Phase。

**场景 D：疾跑突然停止。** Stop 是短时非循环运动，不应强行让其与 Run 周期一直同步。应该在动作选择阶段依据当前支撑脚、剩余速度/停止距离，寻找匹配入口，然后独立进入 Stop 和 Idle 变体。

**场景 E：攻击中快速切换 Locomotion。** 基础下半身 Mixer 不断运行，Action 上半身 Overlay 通过独立 Layer 混合。Action Clip 不是地面步态，不得自动加入下半身 Sync Group。

## 3. Animancer v8 归一化时间同步的数学还原

对于同步候选动画 `i`：

- `L_i`：片段原始时长（秒）；`t_i`：当前播放时间（秒）；`φ_i=t_i/L_i`：**未截断**归一化时间（允许循环超过 1）；
- `s_i`：配置的子状态 Speed；`w_i`：相对于同步所在 Mixer 的有效权重（包括嵌套父层权重）；
- `Δt`：经 Mixer 与父节点有效播放速度修正的更新步长。

当总权重 `W=Σw_i` 达到阈值时：

```text
φ_mean   = Σ(w_i * φ_i) / W
ω_mean   = Σ(w_i * s_i/L_i) / W
φ_target = φ_mean + Δt*ω_mean
s_real_i = (φ_target - φ_i) * L_i / Δt
```

这最后一项是设置到**内部 Playable** 的速度，不等于写回配置的 `AnimancerState.Speed`。如 `Δt = 0` 会跳过本轮时间修正。若同步总权重小于默认阈值 `0.01`，源码回退为对所有非零长度同步子状态视作等权进行时间/速度平均。

**复算 1：差距很大的起始相位。** `L=[1.2,0.7] s`, `φ=[0.2,0.7]`, `w=[0.5,0.5]`, `s=[1,1]`, `Δt=1/60 s`，得到目标相位 `0.468849`，内部速度约 `[19.357, -9.708]×`。这在理论上说明**一帧追齐**可能导致短时速度尖峰和倒放。只是源码公式复算，非 Unity 可视化验证。

**复算 2：原先已同相。** 两个子动画相位都为 `0.35`，其余条件相同，内部速度约 `[1.357,0.792]×`。较长 Walk 加速、较短 Run 减速，达到共同周期推进。

**循环边界疑点。** 若短时间窗口中两个 Clip 的归一化时间表示为 `0.98` 和 `0.02`，但这实际上是两个相邻周期的近邻姿态，直接算算术均值会接近 `0.50`。源码此函数中没有显式圆周相位展开；真实运行是否遇到，取决于状态实际保持的未截断时间、状态创建及对齐方式。它是**应测试的风险，不应直接宣称为产品缺陷**。

## 4. 两套同步机制必须严格区分

### A. `ManualMixerState`：持续同步多个同时参与混合的子状态

- 每次 Mixer Update 读权重/时间/基础速度；
- 给多个内部 Playable 写实速；
- 适合 Walk/Run、同类循环动作共同参与混合；
- 支持同步名单，但不基于脚部语义 Marker。

### B. `TimeSynchronizer<T>`：切换动画时的一次性时间衔接

- 切换前 `StoreTime` 记住归一化时间与组；
- 切换后 `SyncTime` 在符合组、不同状态的情况下应用存储时间，并补偿一次更新步长；
- 适合方向动画集合切换（不是完整同时混合的 BlendSpace）；
- 不是连续多 Clip 时间同步，也不是 Foot Phase Sync。

### C. `LinearMixerState.ExtrapolateSpeed`：阈值之外的速度外推

- 超过最大速度阈值时，可以增加 Mixer Playable 的播放倍率；
- 用来用 Run 动画勉强表示更快速度，而不是增加一个冗余 Run Clip；
- **不会自动解决** KCC 世界空间速度与脚步距的匹配；也不能替代独立 Sprint 运动风格。

## 5. 工程边界：代码结构候选（我们自研，不复制商业源码）

```text
Gameplay / KCC
 ├── MovementIntent       // 目标移动、冲刺权限、FacingMode
 └── MotionObservation    // 实际局部速度、角速度、接地事实
           │
           ▼
LocomotionPresenter
 ├── GaitSelector         // Walk / Run / Sprint / Stop，调用者可替换
 ├── ParameterMapper      // 速度、方向、滤波及量纲
 └── BlendSpace2D         // ADR-019：仅求权重
           │
           ▼
AnimationSyncService
 ├── SyncGroup            // 成员、角色、阈值、政策
 ├── PhaseClock           // 同步相位及周期计数
 ├── NormalizedSync       // 适合已对齐简单循环
 ├── MarkerPhaseSync      // Clip Marker → 语义相位
 └── PlaybackRatePolicy   // 基础速度 + 校正速度上限
           │
           ▼
PlayableBinding / GraphOwner
 ├── AnimationClipPlayable
 ├── AnimationMixerPlayable
 └── AnimationPlayableOutput
           │
           ▼
Pose → IK/Foot Lock → Animator

旁路：Contact Track, Foot Slip Diagnostics,
      Root Motion / KCC Adapter, Preview Timeline
```

**设计原则**：一个 SyncGroup 的更新必须由**显式稳定顺序**执行，例如 `(参数更新 → 权重求解 → 相位/播放速度求解 → Playables 写入 → Graph Evaluate → 观测/事件)`。与源代码里使用共享 PreUpdate 注册列表相比，此处是面向更强确定性和可测试性的原创设计选择，不是原源码事实。

## 6. 统一同步选型：三种算法、两种组权威策略

### 同步模型

| 模式 | 数学输入 | 主要优点 | 局限 |
|---|---|---|---|
| Off | 无同步约束 | 独立动画、Idle、非循环动作最简单 | 不保证同步 |
| Normalized | `φ=t/L` | 低成本、无 Marker 标注 | 假设相同周期位置代表相同姿态语义 |
| MarkerPhase | `F_i(t)`：Clip 时间到语义步态相位映射 | 对不均匀步速/轻微跛行更有适应性 | 需要离线标注、验证相位与接触事件 |

### 组权威策略

**Leader/Follower**：选择一个主导动作推进 Sync Clock，其他 Clip 跟随。优势是行为可解释，不易被低权重动画拉扯；风险是 Leader 频繁换人会引入速度跳变。可设置 Leader 迟滞与最小保持时间。

**Weighted Consensus**：由多子动画的权重联合决定组相位与频率；优势是混合时平顺，但必须解决循环相位圆周展开、权重过低和不同步新成员的入组过程。

两者均应定义 Clamp Correction：基础播放倍率乘以语义步频修正，校正速度要设置软/硬约束；无法快速追齐时允许按多帧平滑收敛，必要时禁用某次同步或切动作入口。

## 7. Foot Marker / Phase：核心技术

普通归一化时间同步只保证 `φ_walk == φ_run`。它不保证：

```text
Walk(φ=.25) = 左脚刚完成支撑
Run (φ=.25) = 左脚正在空中摆动
```

因此需要 Editor 中的 GaitTrack：

- 左脚：Contact、Plant、ToeOff；右脚：Contact、Plant、ToeOff；
- 同时记录动画是否 Loop、完整周期跨越几个步态、是否 Humanoid/Generic 以及是否镜像；
- 对 Marker 建立单调时间序列，消除重复标记、接触语义冲突、循环边界不连续；
- 可人工标注，也可通过离线采样足骨位置与速度提供**候选标注**，最终需人工检查。

选择统一语义相位 `ψ`（不仅是 Clip 原始时间）：

```text
ψ = 0.00  LeftContact
ψ = 0.25  LeftToeOff
ψ = 0.50  RightContact
ψ = 0.75  RightToeOff
ψ = 1.00  next LeftContact
```

`ψ=0/.25/.5/.75` 只是标准化标签，不表示物理时间等间隔。每个 Clip 的 Marker 时间都不同，例如 `Walk [0.10, 0.40, 0.60, 0.90]`、`Run [0.25, 0.40, 0.75, 0.90]`。编辑器烘焙连续单调映射 `ψ_i=F_i(φ_i)`，运行时由共同的 `ψ` 反求 `φ_i=F_i^{-1}(ψ)`。两事件间使用分段线性或单调 Hermite 插值（不能使用会反折的普通 Cubic）。

数学上：

```text
m = (ψ - ψ_k) / (ψ_(k+1) - ψ_k)
φ_i = (1-m) φ_(i,k) + m φ_(i,k+1)
```

这保证在两个动作中，统一相位对应一致的足部语义阶段。若一个 Clip 每段包含不同数量的左右脚周期，必须将其解析为**多周期映射**，不能简单把时间归一化至一个 0~1 范围。

### 停止动作选择与脚步相位

FootPhaseSync 并不代替 Stop 选择。正常停止：
1. 读取当前支撑脚、未来落脚预测、实际速度与减速度；
2. 选择 Stop_L/Stop_R 或同一动作的镜像变体，并匹配可用的相位入口；
3. 播放非循环 Stop，可选择有限 Marker Match / Distance Match；
4. 衔接姿态相容的 Idle_L / Idle_R，并在地面支撑阶段使用 Foot Lock 降低滑步。

## 8. 播放速度与世界空间速度：三个不能混用的变量

- `v_actual`：角色 KCC 求得的实际移动速度（m/s）；
- `r_play`：动画播放倍率（无量纲）；
- `v_natural`：由动画循环位移/时长或脚部运动标定出的自然速度（m/s）。

对于一段周期动作，假设一个周期对应自然位移 `D`、长度 `T`：

```text
v_natural(r_play) ≈ r_play * D/T
```

但 **同步**只负责时间/相位对应，不保证 `v_actual == v_natural`。滑步检测应基于支撑脚世界空间速度/接地偏移，而不是只看 Root Motion 或动作倍率。

推荐 Foot Slip 量纲指标：

```text
E_slide = ∫ χ_contact(t) * norm(v_foot_world_xz(t)) dt
```

其中 `χ_contact` 只在期望脚掌稳定的支撑片段取 1；单位是米。相对移动平台需扣除平台世界速度。还可分别报告足部瞬时滑动峰值与支撑期间均方根速度。设置对比场景与阈值需在 Unity 实测后确定。

## 9. 边界风险与产品保护

| 边界 | 源码启示 | 我们自研应做的处理 |
|---|---|---|
| Δt=0 | 原源码跳过速度计算 | 独立更新策略，无除零 |
| 总同步权重很小 | 原源码改为等权平均有效子状态 | 明确权重下限与低权重入组策略 |
| 嵌套 Mixer | 子同步状态汇集至最高 Mixer | 明确 SyncGroup Owner，不跨 Gameplay 层误同步 |
| 大相位差 | 一帧目标汇合可能导致速度极值 | 最大追赶速度、软收敛、重置入口策略 |
| 循环相位跨 0/1 | 裸时间均值可能不表达邻近关系 | unwrap 到选定周期；语义相位空间循环处理 |
| Clip 非循环/一次性 | 不适合持续周期 Sync | Stop/Start/Pivot 仅按 Marker Match 配对或禁用 |
| 运行时速度倍率层叠 | 子 Playable Speed 不等于配置 Speed | 同时显示 Configured/Real/Parent Effective Speed |
| SyncGroup 成员数据缺失 | 脚 Marker 不完整 | 编辑器报错或降级 NormalizedSync |
| 混合中的脚步事件 | 多 Clip 可以同时过同一触地标记 | 定义事件权威：主导样本或组相位，不让每 Clip 重复播脚步声 |
| 热更与动画替换 | Clip Length/Markers 可能变化 | 重新烘焙缓存与版本检测 |
| 编辑器拖进度 | 改时间不是正常连续播放 | Pose Preview 与 Simulate Preview 分离 |
| 共享静态配置 | 原源码存在静态同步默认值和阈值 | 独立资产/实例设置，避免不同角色全局污染 |

## 10. 参考类型接口（原创草案）

```csharp
public enum PhaseSyncMode { Off, Normalized, MarkerPhase }
public enum SyncAuthority { LeaderFollower, WeightedConsensus }

public readonly struct ClipTimingSample
{
    public readonly int ClipIndex;
    public readonly float Weight;
    public readonly double RawNormalizedTime;
    public readonly float BasePlayRate;
    public readonly float ClipLengthSeconds;
}

public interface IPhaseMapping
{
    // Maps a clip's unwrapped normalized time to semantic gait phase.
    double ToSemanticPhase(double clipNormalizedTime);
    double FromSemanticPhase(double semanticPhase);
}

public interface ISyncRateSolver
{
    // Receives explicitly owned buffers; no hidden shared mutable per-character state.
    void Solve(
        ReadOnlySpan<ClipTimingSample> inputs,
        Span<float> playableRates,
        float deltaTime);
}
```

注意：这是**设计契约**，并非宣称上述 `ReadOnlySpan<T>` 在所有 Unity 6 编译配置和调用边界无需验证就可使用。若要进入 Burst Jobs，需改为明确的 NativeArray/NativeSlice 版本，避免把 managed interface 直接塞进 Job。

## 11. 实验矩阵（Unity 尚未运行）

| 实验 | 场景 | 验证数据 | 验收重点 |
|---|---|---|---|
| SYNC-01 | Walk 1.2s + Run 0.7s | 子状态相位、权重、RealSpeed | 长时间不再持续漂移 |
| SYNC-02 | 初始相位 .2/.7 | 最大瞬时速度、可见姿态波动 | 对比一帧追齐与限速捕获 |
| SYNC-03 | `.98 / .02` 相位 | 周期展开、速度突变 | 不错判近邻为相差半周期 |
| SYNC-04 | Idle + Walk + Run | Idle 同步开关、Walk 播速 | Idle 不错误拉慢运动步态 |
| SYNC-05 | 2D 八方向样本 | 方向切换与相位 | 左右脚接触语义一致 |
| SYNC-06 | 不等间隔步态 Marker | 标记对齐、脚步轨迹 | Marker Sync 比 Raw Normalized 更稳定 |
| SYNC-07 | Run→Stop_L/R→Idle | 支撑脚选择、滑动位移 | 无脚步瞬移与明显滑动 |
| SYNC-08 | 2D Mixer 嵌套 1D Gait Mixer | 同步组所有权、权重 | 不重复同步、不交叉误同步 |
| SYNC-09 | 角色暂停/HitStop/负速/变速 | Δt、相位、Rate | 数值有限、可恢复、不会错派事件 |
| SYNC-10 | 1/10/50/100 角色 | ms、GC、Native 内存 | 同样动画、硬件和更新率下公平对比 |

## 12. 架构决策记录草案

- **ADR-020：统一同步 API 与同步组所有权** — Proposed，优先冻结。
- **ADR-021：循环步态 Normalized-Time Sync 与大误差捕获** — Prototype Required。
- **ADR-022：Marker/Foot-Phase 元数据与 Editor 烘焙** — Prototype Required。
- **ADR-023：动画播放倍率/步频与 KCC 实际速度的分离** — Proposed。
- **ADR-024：Sync Group Marker 事件权威与脚步音效去重** — Proposed。
- **ADR-025：Stop/Pivot/Idle 入口和相位衔接** — Deferred to Locomotion Authoring。

**推荐开发顺序：** 先做 `Sync Debugger` 展示实际 ConfiguredSpeed / RealSpeed / Phase，再做基础同步和限速实验，随后增加 Marker 编辑器和离线映射。不要因为已经能同步时间，就直接宣布滑步问题解决。

## 13. 外部技术依据

1. Animancer 官方 Mixer Synchronization：<https://kybernetik.com.au/animancer/docs/manual/blending/mixers/synchronization/>
2. Animancer 官方 Linear Mixers / Cycle Offset、Idle 同步、Run 外推：<https://kybernetik.com.au/animancer/docs/samples/mixers/linear/>
3. Animancer 官方 Directional Character / `TimeSynchronizer`：<https://kybernetik.com.au/animancer/docs/samples/sprites/character/>
4. Unity 6 AnimationMixerPlayable API：<https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Animations.AnimationMixerPlayable.html>
5. UE Sync Groups / Marker-Based Sync：<https://dev.epicgames.com/documentation/en-us/unreal-engine/animation-sync-groups-in-unreal-engine>
6. UE Pose Warping 与步距修正：<https://dev.epicgames.com/documentation/en-us/unreal-engine/pose-warping-in-unreal-engine>

**结论**：Animancer v8 的同步机制是优秀的基础时间协调工具，但并非“完整足部语义同步”和“跑速-地面位移闭环”。独立动画插件的竞争力应当建立在显式相位数据、稳定可控的 Sync Group、可解释的播放倍率以及足部滑步诊断上，而不是以算法名称或绝对性能宣称作为卖点。
