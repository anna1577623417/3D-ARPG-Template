# ADR-019：2D BlendSpace 的数学模型与运行时架构

**项目**：Unity 6 角色动画插件 / 3D ARPG Template 重制  
**日期**：2026-11-24  
**状态**：Proposed / 原型验证前，尚未冻结  
**范围**：Cartesian、Directional、Triangulation、RBF；参数绑定、缓存、Graph、边界鲁棒性；视觉验收和性能 QA  
**明确排除**：原计划第五轮 `Mixer + Synchronization` 的深入分析、本轮不实现完整 Foot Phase Sync  
**执行声明**：本次为一个 AI 分别从四种工程角色出发的结构化模拟评审，非四个已实际启动的独立 Codex 进程；源码为上传的 Animancer Pro v8.0.0 静态检查；另有 Python 离线数学验证，**无 Unity 实机性能结果**。

## 0. 一页摘要

统一 `BlendSpace2DAsset` + `IBlendWeightSolver2D`，按语义配置求解器。第一批独立实现以 **Polar Sector / Radial（面向方向+速度）** 和 **Triangulated Barycentric（通用2D）** 为候选；Animancer 的 Cartesian / Directional Gradient Band 为对照研究对象；**Normalized Gaussian RBF** 为可视化与实验选项。不要将 Gradient Band、三角化、RBF 三者的性质等同，更不要把“权重变化平滑”当成“脚步不滑”。最终默认方案必须通过相同动画和硬件下的视觉、数值与性能实验。

## 1. 源码事实与可复现证据

> 下列代码位置对应用户上传 `Animancer Pro v8.0.0.unitypackage`，路径前缀 `Packages/com.kybernetik.animancer/`。只分析功能行为与设计决策，独立插件不能直接复制、翻译或移植受授权限制的商业实现。

| 模块 | 源码文件与行 | 可确认的设计 |
|---|---|---|
| Cartesian | `Runtime/Mixer States/CartesianMixerState.cs:47-96,100-141` | 预计算所有点对的笛卡尔系数、按当前参数计算每个样本候选权重，执行归一化 |
| Directional | `Runtime/Mixer States/DirectionalMixerState.cs:53-115,119-204` | 分别计算速度模长与方向角差，角度以弧度计，并乘内部相对权重系数，含零向量特殊处理 |
| 变化与缓存 | `Runtime/Mixer States/MixerStateT.cs:48-99,135-163,183-208,283-288` | 参数改变标记 Dirty；阈值改变使缓存失效；在更新前重算权重 |
| 最终权重 | `Runtime/Mixer States/ManualMixerState.cs:1348-1383` | 使用可重用临时 float 数组；按权重总和归一化，再应用到子状态 |
| 资源构建 | `Runtime/Utilities/Transitions/Transition Types/MixerTransition2D.cs:20-35,60-82` | Transition 中选择 Cartesian / Directional，创建对应的 MixerState |
| 时间同步边界 | `Runtime/Mixer States/ManualMixerState.cs:1120-1233` | 使用多个子状态归一化时间与内部 Playable 速度进行同步；本轮仅把该功能定义为邻接接口，**第五轮再深入** |

### 1.1 需要额外验证的源代码边界
- `CartesianMixerState.cs:126-135`、`DirectionalMixerState.cs:159-180`：重复阈值检查位于 `UNITY_ASSERTIONS` 条件下，不应把 Debug 报错当成发行版本参数合法性策略；实际不合法输入是否能触发异常数值尚需单独实验。
- `DirectionalMixerState.cs:168-180`：当平均模长接近零时需要安全处理；还需关注 +π/−π 的角度分支与近零速度的方向噪声。
- `ManualMixerState.cs:1373-1382`：归一化中直接计算 `1 / totalWeight`，自己的设计必须约定总权重约为零时的显式回退。
- `CartesianMixerState.cs:161-168`、`DirectionalMixerState.cs:223-230`：CopyFrom 可共享因子数组引用，须用克隆+修改阈值实验验证只读缓存的所有权，不贸然认定原实现存在错误。
- `MixerStateT.cs:62-72`：阈值数组可由调用方传入，后续修改需显式通知；新的 Asset 应避免运行时配置被外部无感修改。

## 2. 术语：输入参数与动作语义

局部运动参数 `p=(vx,vz)`：右为 +x，前为 +z。对移动速度向量，`r=√(vx²+vz²)` 为速度大小，`θ=atan2(vx,vz)` 为相对于角色朝向的移动方向。对另一种 BlendSpace（例如前倾程度+举枪仰角），两个数值并不构成方向，**不能使用 Directional 的角度语义**。

最小数据集 D0：Idle `(0,0)` + 八个方向的 Walk（八个方向在方形格点边界，轴向点如 `(1,0)`、对角点如 `(1,1)`；对角点并非单位半径）；D1：D0 + 八方向 Run（按相同格点整体放大 2.5 倍）；D2：部分缺失斜方向、前后速度不等、从 Sprint 转向。对于 3D ARPG，还应验证 Free Movement 与 Lock-on Strafe 两套参数语义。

## 3. 四角色独立立论

### A. 动画算法工程师

**主张**：一种算法不能覆盖所有运动几何。至少需要可替换求解器。Cartesian GBI 是平面几何的平滑候选，Directional GBI 对方向+模长更自然；三角化可解释且局部；RBF 能处理不规则点但需要参数和精确性策略。

**Cartesian Gradient Band** 的一类数学结构：每对阈值 `pi,pj` 构造方向因子 `kij=(pj-pi)/||pj-pi||²`；再用 `min(1-(p-pi)·kij)` 限制样本 i 的影响，截断小于0的值后归一化。样本对关系约为 `O(N²)`，能够预计算点对几何。

**Directional / Polar Gradient Band**：把参数的模长差与角差组合，在某种局部极坐标度量内计算权重。内部关注角度的周期性、单位尺度和原点不可定义方向问题。对 Run/Walk 同一方向不同半径更有意义；对“速度与角速度”这类物理含义不同的参数并不一定适合。

**Barycentric / Triangulation**：将离线样本点三角剖分，查询 `p` 所在三角形 `T=(a,b,c)`；解 `p=λa a+λb b+λc c`，`λa+λb+λc=1`。三角形内各 `λ` 非负。每次最多对三个样本赋非零权重。优点是局部、可视化清晰、样本点处可精确赋权；缺点是共线退化、三角形瘦长、凸包外的处理以及跨三角边时的导数不连续。

**RBF**：作为基线，以高斯核 `zi=exp(-||p-pi||²/σ²)`，`wi=zi/Σzj`。优点是正权、归一化、变化平滑且无需三角网；缺点是核宽 σ 敏感，影响范围可能过宽，**这不是严格在样本点处取权重1的插值方法**。严格插值式 RBF 需处理线性方程与权重正性等其他问题，不可混为一谈。适合作为可视化实验或高层 Pose-space 修正候选。

**算法师的提案**：V1 同时保留三角化与方向专用解算；GBI 作外部行为对照；RBF 不默认上线。

### B. Runtime / Playables 工程师

**反对意见**：不要为每个权重求解器重建 Graph。算法配置、权重计算、动画输出应该分层；同一个采样资产能切换求解器，但 ClipPlayable 与 Mixer 输入生命周期由统一 Owner 管理。

**建议数据流**：

```text
Gameplay / KCC  --参数快照-->
  ParameterMapping (local vector, range, smoothing policy)
    -> Solver (weights only)
    -> WeightNormalization / SparseActiveSet
    -> PlayableMixerAdapter (SetInputWeight)
    -> AnimationMixerPlayable -> Layer Mixer -> Output

Assets/BlendSpace2D
  -> Compile & Validate
  -> RuntimeImmutableBlob (samples, geometry cache)
    -> PerCharacterInstance (parameter, last cell, weight buffer)
```

**运行时关键决策**：
1. Asset 与计算缓存（共享只读）不随角色数复制，角色实例只持有参数、当前三角形索引、重用的权重缓冲区及激活集。
2. 参数只有经过变化检测后才需要重新求解；不应在输入数据相同的情况下强行每帧计算。
3. 参数映射、求解器和 Graph 生命周期拆开，避免升级一个算法时重写状态管理。
4. BlendSpace 中所有 ClipPlayable 是否常驻、是否只让活跃三个连接、是否允许缓存重连，必须 **Profiler 实测**；不能从“只有三个非零权重”推断 Unity 只采样三个动作。
5. 多角色高频更新与 Burst 化先在纯数值层验证；Unity Playables 的创建连接、AnimationClip/Animator 操作不是可以任意迁到 Worker 线程的普通数组计算。

### C. 动画技术美术工程师

**主张**：算法输出权重再正确，也不等于动作自然。验收应以相同素材和相同 KCC 轨迹的**人物动作场景**为准。

测试场景：
- C01：锁定敌人时顺时针八方向 Strafe（0→45→90→135→180），角色朝向固定，检测腿部与躯干是否自然；
- C02：从 `(0,0)` Idle 接近零速度时左右微调，避免方向角不稳定带来抖动；
- C03：Walk/Run 两圈样本混合，逐帧检查相同方向下的步态及停止姿态；
- C04：缺少后斜方向动画时，权重是否泄漏到前向、是否产生无效步态；
- C05：自由奔跑时 180° Pivot 与锁定状态反向 Strafe **不可使用完全同一套行为假设**；
- C06：快慢速度差异导致脚掌滑动，观察接触轨迹和最终足部速度。

**需要的编辑器**：2D sample grid、输入轨迹、活跃样本权重条、各样本颜色影响热图、缺失样本警告、动画预览、骨骼轨迹和双脚接地轨道。要能边拖参数边看角色，而不是只看数学曲线。

**重要反驳**：不能把方向混合算法用来解决 Foot Phase。Phase Sync、Stride Warping、Foot IK 的接口应该独立；第五轮再研究其内部实现。

### D. 性能与 QA 工程师

**主张**：任何“更平滑”“更快”“性能更现代”的说法都要给出实验条件与基准数据。

**数值测试矩阵**：
1. 样本数0、1、2、3；
2. 完全重复阈值；
3. 极近阈值 (`1e-7` 距离)；
4. 全部点共线；
5. 原点0向量与几乎为0的向量；
6. +179.99° → -179.99° 方向跨越；
7. 输入凸包内部、边上、顶点、凸包外；
8. NaN、Inf、极大值；
9. 改动样本资产后重建缓存；
10. 克隆多个实例并修改其中一个的配置；
11. 100个角色同时更新，不应共享可变临时数组；
12. 不同编译配置 Debug、Release、IL2CPP 的结果一致。

**性能测试矩阵**：1/10/100角色 × 9/17/33动画样本 × 30/60/120次参数刷新/秒。至少分开记录 `Solver CPU`、`SetInputWeight`、`Animation Evaluation`、主线程/Worker、GC Alloc、内存、FPS与p95。统一相同骨架/Clip/Renderer；编辑器数据与 Windows Standalone Development/Release 数据分别报告，不允许混在一张“FPS 提升率”表中。

**验收门槛（提案而非实测）**：在合法输入下各权重有限、非负、总和约为1；样本顶点命中正确；边界扫过不能产生非预期大跳变；非法 Asset 必须给出可理解的错误；稳定运行时的 `Solver + WeightApply` 不应持续每帧分配托管内存；求解器对照必须覆盖同一输入轨迹。

## 4. 交叉质询：真正的争论是什么？

| 发问者 -> 被质询者 | 质疑 | 修订结论 |
|---|---|---|
| Runtime -> 算法 | 为什么一定要 RBF？可变参数和核宽会让工程复杂度暴涨 | RBF 降级为探索性插件，不作为 V1 默认 |
| 算法 -> Runtime | 为什么只关注活跃3个权重？三角边界的导数突变可能可见 | 保留权重平滑的独立选项；绝不自动隐藏几何缺陷 |
| TA -> 算法 | 权重曲线平滑，左右脚仍然打架怎么办？ | 明确“数学混合正确 ≠ 步态正确”，脚相位作为下一轮接口 |
| QA -> 算法 | 零向量、重复样本、共线、凸包外如何处理？ | 增加资产验证与完整回退策略，不把异常交给浮点结果自行传播 |
| QA -> Runtime | 你说三角化更快，但 Playables 真少算了骨骼吗？ | 不能提前声明性能胜利，必须区分 Solver 与底层采样成本 |
| TA -> QA | 全部数值测试通过，但角色还是难看怎么办？ | 增加场景级动画预览、足部轨迹和人工盲评 |

## 5. 独立数学参考实验

使用 9 个平面采样点（Idle在原点，8方向落在坐标为 -1、0、1 的方形边界；轴向点与对角点到原点的半径不同）进行离线 Python 计算。测试输入 `(x,z)=(0.75,0.25)`：
- 三角重心坐标：Right约50%，Idle约25%，FrontRight约25%；其它点约0%。
- 归一化高斯 RBF，统一 σ=0.70：Right约52.15%，Idle约18.80%，FrontRight约18.80%，Front约6.78%，其余样本仍然有非零值。
- 在恰好 `(0,0)` 原点，归一化高斯 RBF 的 Idle 只约63.0%，不是100%；在 `(1,0)` Right 约70.2%，不是100%。因此这种正值归一化核**并非样本点精确插值**。
- 所有样本共线时，SciPy Delaunay 拒绝生成二维三角网，这是可重复的几何退化行为。自己的系统需要按策略降维为1D混合、拒绝资产或提供显式回退。

这些是数学参考结果，不是 Animancer 8.0 在 Unity 中的执行结果，也不是对全部 RBF 方法的统一结论。

## 6. 提议的运行时契约（原创设计，不复制第三方源码）

```csharp
public enum BlendSpaceGeometry
{
    DirectionAndSpeed,
    CartesianParameters
}

public enum BlendSolverKind
{
    PolarSector,
    TriangulatedBarycentric,
    GradientBandExperimental,
    GaussianKernelExperimental
}

public readonly struct BlendSample2D
{
    public readonly int ClipId;
    public readonly Vector2 Position;
    public readonly float NominalSpeed;
}

public interface IBlendWeightSolver2D
{
    // 由调用者提供可重用缓冲区；不创建 Playable，也不修改动画时间。
    void Evaluate(Vector2 parameter, Span<float> weights);
}
```

**注意**：上面 `Span<T>` 只是独立算法层的概念性接口；Unity 6 实际目标构建与 Assembly Runtime 兼容性、Burst/NativeArray 支持以及是否跨 Job 边界均需验证。可以在 Unity 适配层改用 `NativeArray<float>` 或预分配 `float[]`，但不能未经确认就把 Span 当成到处可用的统一热路径 API。

```text
BlendSpace2DAsset
  ├─ Samples [stable id, clip, coordinate, optional metadata]
  ├─ ParameterSpace [semantic type, units, clamp]
  ├─ SolverPolicy [algorithm, outside hull, degenerate fallback]
  └─ EditorMetadata [preview, gizmos, warnings]
            │ compile / validate
            ▼
CompiledBlendSpace (immutable, shareable)
  ├─ positions + ids
  ├─ triangle adjacency OR directional sectors OR kernel config
  └─ geometry version
            │ instantiate (per character)
            ▼
BlendSpaceRuntimeInstance
  ├─ current parameter / previous parameter
  ├─ last triangle / sector
  ├─ scratch weights / active samples
  ├─ optional parameter smoothing
  └─ binding to Playable mixer
            ▼
Unity AnimationMixerPlayable
```

**外部职责**：Locomotion/Gameplay 选择本次应激活哪一套 BlendSpace；KCC 提供实际局部速度；时间同步器控制 Clip 相位；动画输出层管理 Playables；这些模块不可被 Solver 私自控制。

## 7. 退化处理策略草案

| 输入问题 | 默认处理 | 可选策略 |
|---|---|---|
| 0样本 | Asset验证失败 | 明确空姿态，不在热路径隐式补 Clip |
| 1样本 | 权重1 | 无 |
| 2样本 | 投影到线段求1D线性权重 | 速度域固定时按作者配置替代 |
| 完全重复样本 | Asset编译报错 + 定位两个采样点 | 编辑器显式合并/分组 |
| 所有样本共线 | 自动降维到1D或拒绝2D（需选择） | 显示可解释警告 |
| Directional零速 | 显式 Idle 策略或方向保留区 | 方向输入死区/迟滞 |
| 参数在凸包外 | 投影到凸包边界 | 最近采样点 / 受限外推 |
| 非法参数 NaN/Inf | 拒绝更新并留上一次有效权重 | 指定安全Idle |
| 权重和过小 | 最近有效样本权重1 | 上次有效权重，需防止无限旧姿态 |
| 三角形面积极小 | 烘焙时标红并剔除 | 调整采样点 |

注意：角度的环绕处理不能简单用 `Mathf.Lerp(-179,179,0.5)`；角度圆周空间与平面位置空间需分开定义。

## 8. 场景实验与可视化清单

**LAB-01 八方向扇区**：固定角色面朝世界前方，输入围绕360°转一圈，关注左右腿和骨盆的方向突变；画出权重热区及活跃 Clip 数。  
**LAB-02 双圈步态**：中心 Idle + 8 Walk + 8 Run，共17点；要求某一方向 Walk 与 Run 的权重正确，但暂不在本轮实现脚相位同步。  
**LAB-03 原点压力**：0→小速度→0，小角度扰动，验证 Idle 防抖策略及参数迟滞。  
**LAB-04 缺斜角**：删除一个或两个样本，测试补偿后视觉合理性和算法在样本稀疏区的权重。  
**LAB-05 凸包外**：输入超过最大 Run 速度，比较边界投影、最近点与受限外推。  
**LAB-06 退化资产**：重复、共线、近邻点、非有限数，确保编译器报错/降级而非运行时 NaN。  
**LAB-07 多角色**：1、10、100角色相同 Clip、骨骼和路径，同帧驱动；测 `Solve / Apply / Animation Eval`。  
**LAB-08 算法热图**：同参数采样轨迹下比较四种权重求解器，叠加输入路径与跨界跳变观察；画曲线梯度和差分。

## 9. 评价方法及冻结标准

数值正确：所有有限合法参数 `wi >= -eps` 且 `abs(sum wi-1) < 1e-4`；所有非有限权重视为失败。  
几何特性：三角插值内部样本点精确重构；RBF 的行为按选用核定义，不强制等价于三角插值。  
连续性：沿9条典型输入轨迹每步 `||w_t - w_{t-1}||` 记录最大值和p95；针对边界加密采样，允许合法但尖锐的导数变化，不能无故突跳。  
视觉性：逐帧骨骼/脚掌诊断录像 + 技术美术人工审核，不把 Solver 数值指标代替角色观感。  
性能：同样本集同角色数，报告 Solver 本身、设置权重、动画求值，GC Alloc；不预设固定提速百分比。  
兼容性：Unity 6 目标小版本、Mono/IL2CPP、Editor/Standalone 皆记录；不使用未验证的新 API 作为必须依赖。  

**冻结门槛**：V1 需在 D0/D1 和退化测试中证明两种候选解算器行为稳定；达到可接受性能、视觉和编辑体验后，再决定默认算法。否则 ADR 维持 Proposed。

## 10. 对 Codex 的四个角色委托任务（复制后可作为真实多智能体执行计划）

**Agent A：Animation Math**：仅研究公开数学原理，对四种算法提交独立算法规范（公式、边界、复杂度、退化输入、测试用例），不得查看其他角色的结论；不得复制第三方商业源码。  
**Agent B：Runtime Architecture**：仅研究 Unity 6 Playables 和独立程序架构，输出 Graph、缓存、API、生命周期、参数更新路径；测量主线程要求，定义性能标记。  
**Agent C：Technical Animation**：定义 D0/D1/D2 的动画资源矩阵、脚步/姿态对齐元数据边界和场景截图规范；提供艺术质量评分表，不修改内核代码。  
**Agent D：Performance QA**：独立设计数值性质测试、Fuzz、Editor/Standalone Profiler、压力矩阵；用失败场景挑战 A/B 的主张。  
**Review Lead**：在四个任务都完成后集中交叉审查，整理 ADR 与需要补充实验；没有 Unity 实测时不得伪造“已验证”。

## 11. 会议裁决

- **通过（有条件）**：统一可替换求解器接口、参数语义分离、资产不可变编译缓存、实例独立缓冲区、输入退化处理、可视化场景验收。
- **进入原型验证**：PolarSector 与 TriangulatedBarycentric 作为候选 V1，实现最小求解器并挂同一 Playable Mixer。
- **保留对照**：Animancer 的 Cartesian/Directional Gradient Band 用于公开行为研究与合法对比测试，不对其商业源代码作移植或衍生替代。
- **暂缓产品化**：RBF 参数调优工具、通用高维混合、运动相位同步和完整脚步矫正。
- **需要复议**：样本域外政策、朝向/速度维度归一化、仅3个活跃节点是否真的节省 Unity Animation Evaluation 成本。

### 下一步（未执行）
1. 为四个角色分别创建工作区并运行正式 Codex 多智能体讨论；
2. 独立实现纯数学 Reference Solver + Unity 6 单角色测试；
3. 比较视觉与 Profiler 后将 ADR-019 从 Proposed 更新为 Accepted 或 Rejected；
4. 然后进入原计划 **第五轮：Mixer + Synchronization** 源码深度剖析，专门处理归一化时间同步、相位重映射和足部接触。

## 参考资料
- 用户上传：`Animancer Pro v8.0.0.unitypackage`，源码位置见第1节；授权以包内 `License.txt` 和 Unity Asset Store EULA 为准。
- Animancer 官方 Mixers 文档：<https://kybernetik.com.au/animancer/docs/manual/blending/mixers/>
- Unity 6：2D Blend Trees：<https://docs.unity.com/en-us/engine/6000.6/manual/animation-section/animation-mecanim/animation-animator-controller/animation-state-machines/animation-blend-trees/blend-tree-2dblending>
- Unity 6 Playables 示例：<https://docs.unity.com/en-us/engine/6000.0/manual/animation-section/animation-mecanim/playables/examples>
- UE Blend Spaces：<https://dev.epicgames.com/documentation/en-us/unreal-engine/blend-spaces-in-unreal-engine>
- SciPy Delaunay 文档：<https://docs.scipy.org/doc/scipy/reference/generated/scipy.spatial.Delaunay.html>
- Animation Blend Spaces without Triangulation：<https://theorangeduck.com/page/animation-blend-spaces-without-triangulation>
- Disney RBF Evaluation：<https://media.disneyanimation.com/uploads/production/publication_asset/59/asset/evalRBF.pdf>
