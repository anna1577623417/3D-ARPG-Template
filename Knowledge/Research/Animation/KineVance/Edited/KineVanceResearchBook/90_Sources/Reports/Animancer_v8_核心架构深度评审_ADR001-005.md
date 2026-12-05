# Animancer Pro v8.0.0 核心架构深度评审（静态分析）

> 范围：`AnimancerGraph`、`AnimancerState`、`FadeGroup`；必要时追踪 `AnimancerLayer`、`AnimancerNode`、`AnimancerStateDictionary`、`AnimancerComponent`、`UpdatableListPlayable`。  
> 证据来源：本次上传的 `Animancer Pro v8.0.0.unitypackage`，解包后直接阅读 C# 源文件。未运行 REA、未在 Unity 中编译、未做性能测试。  
> 目的：理解架构和用户可观察行为，产出**独立开发插件**的技术规格和验证任务，而不是复制 Animancer 内部实现。下文不转载受保护的源代码。

## 0. 结论速览

1. 核心不是 `Play(Clip)` 这么简单，而是「Graph 生命周期 + State 身份/缓存 + Layer 当前状态/活跃状态 + Fade 调度 + Playables 求值 + Event 更新」。
2. `AnimancerComponent` 将播放请求交给基础层，基础层选择或创建状态、管理活跃集合，并创建或调整 Fade。Fade 按预更新计算节点权重；Unity Playables 将混合结果输出给 Animator。
3. 连续 A→B→C 过渡采用**既有混合权重作为新过渡起点**的机制；这可减小权重跳变，但不等于使用历史姿态速度的 Inertialization，也不保证关节运动速度连续。
4. 同一 Clip 的状态**不总是一份**：普通播放可复用；`FromStart` 一类模式可寻找低权重副本或克隆。共享的 Clip 资产、逻辑身份、播放实例应在我们的产品中明确分开。
5. 不能凭源码得出「Animancer 慢」「使用新 API 一定快」等结论。先搭建一致的 Unity 6 实验场景。

## 1. 已验证的调用与数据关系

### 1.1 对外播放调用链

```text
AnimancerComponent.Play(clip, duration, mode)
    ↓
Graph.Layers[0].Play(States.GetOrCreate(clip), duration, mode)
    ↓
AnimancerLayer.Play(state, duration, mode)
    ├─ 确定 FadeMode、所需状态/克隆、层权重
    ├─ 检查是否已经在较快地 FadeIn
    ├─ 更新 CurrentState / ActiveStates
    └─ FadeGroup: 新建或复用，记录 FadeIn 与 FadeOut 起始权重
         ↓
PlayableGraph 前更新回调：FadeGroup.Update()
         ↓
更新各状态在 Parent Playable 上的权重
         ↓
AnimationMixerPlayable / Layer Mixer → Animator
         ↓
Graph 后更新逻辑：层级事件检查与调度
```

该顺序表达**代码目的与连接关系**；复杂图拓扑下的实际 Unity 内部调度顺序仍需以 PlayMode 测试确认。

**源码定位**（相对 `Packages/com.kybernetik.animancer/`）：
- `Runtime/AnimancerComponent.cs:532-565, 582-583`：外部 Play 转发。
- `Runtime/Core/Nodes/AnimancerLayer.cs:951-1045`：状态选择、重复 Fade 策略、FadeGroup 复用。
- `Runtime/Core/Fades/FadeGroup.cs:147-175, 272-323, 347-368`：目标与权重更新。
- `Runtime/Core/UpdatableListPlayable.cs:32-55`：PlayableBehaviour.Update 调度入口（实际重载为 `PrepareFrame`）。
- `Runtime/Core/AnimancerGraph.cs:1272-1295`：Graph 前后更新列表与事件处理。

### 1.2 Graph 所有权与销毁

- 可以在外部已有 `PlayableGraph` 内创建包装对象，或创建自己的 Graph。
- 创建时配置前更新/后更新 `ScriptPlayable`，并设置 States 注册表。
- 输出到 Animator 的流程建立 Layer Mixer 并连接到动画输出；不需要 AnimatorController 作为必选状态图。
- 对自有 Graph：可调用 `Destroy()`；对外部持有的 Graph：提供 `DestroyPlayables()` 以只销毁自有子图。这两种清理语义很重要。
- `AnimancerComponent.OnDisable()` 根据策略 Stop / Pause / Continue / Reset / Destroy 处理；`OnDestroy()` 负责 Graph 释放。
- 还有需要释放的 `IDisposable` 列表，主要用于 Animation Jobs 所需原生资源。

**源码定位**：`Runtime/Core/AnimancerGraph.cs:374-423, 477-532, 637-752, 975-1025`；`Runtime/AnimancerComponent.cs:308-380, 477-485`。

**设计启示（非原代码）**：我们应建立显式 `GraphOwnership = Owned | Borrowed`、幂等 Dispose、统一 Job 资源注册及 Editor Preview Graph 独立所有权，避免外部 RigBuilder 等系统被误销毁。

### 1.3 State、Key、Active 与 Current 不是同一概念

- Graph 层维护按 `Key` 查找状态的全局注册表。
- Layer 另维护其持有的 States 与 ActiveStates，以及最近一次 `Play` 指令指定的 `CurrentState`。
- State 是否活跃并不只由 IsPlaying 决定，还可能因 Weight > 0 或存在 FadeGroup 而活跃。
- State 保存/恢复播放时间、速度、播放状态、父节点；跨 Graph 迁移需要注销旧 Key、销毁旧 Playable、在新 Graph 注册并重新建立 Playable。
- State 时间使用 double，并按 Graph FrameID 缓存读取；`TimeD` 赋值和 `MoveTime` 的事件/Root Motion 语义不同。

**源码定位**：`Runtime/Core/AnimancerStateDictionary.cs:214-323`；`Runtime/Core/Nodes/AnimancerLayer.cs:70-135`；`Runtime/Core/Nodes/AnimancerState.cs:47-105, 304-354, 433-480, 565-656, 742-797`。

**设计启示**：我们应该区别：
- `ClipAssetId`：资源身份；
- `PlaybackInstanceId`：播放实例身份；
- `PlaybackHandle`：生命周期安全的控制句柄；
- `LayerSlot`：混合归属；
- `CurrentCommand`：最新播放请求；
- `ActivePlaybackSet`：当前参与时间推进或姿态混合的实例。

这样能更清楚地支持一段 Clip 同时被两个动作、两层或重入播放使用，而不会把「Clip = 一个 State」变成隐含限制。

### 1.4 Fade 的真实语义

FadeGroup 记录一个主要 FadeIn 目标、若干 FadeOut 参与者及其各自的**起始权重**。预更新中推进归一化进度，随后计算新权重。常规插值中，目标向指定权重移动，淡出状态按开始时权重衰减；结束时可停止/断开不再需要的状态。

值得注意的边界：

1. **过渡中断**：新过渡可以包含仍有权重的多个旧状态，因此 A→B→C 不等价于「只用 B、C 混合」。
2. **重复请求**：如果目标已经在播放并且更快完成 FadeIn，可能继续已有过渡，而不是重新变慢。
3. **FromStart**：当旧目标还有较大权重时，可使用低权重克隆实例。源码中默认低权重阈值是 0.1，最大克隆计数是 3；到达限额时尝试复用最低权重副本。
4. **Fade 时间**：推进量考虑 Graph deltaTime 与父节点 EffectiveSpeed，并使用绝对值。这是此实现的既有时间语义，不能直接假定符合所有游戏需要。
5. **可配置 Easing**：进度可被自定义函数改变，且权重计算含不钳制插值路径；对越界曲线必须专门测试数值和视觉结果。
6. **连接策略**：默认可能断开权重为 0 的节点；也支持始终保持连接。两者都需要跑 Unity Profiler 比较重建成本与常驻求值成本。
7. **FadeGroup 池**：有对象池与复用逻辑，因此不能将每次 Fade 都理解成固定的无条件新分配。

**源码定位**：`Runtime/Core/Nodes/AnimancerLayer.cs:651-802, 951-1045, 1190-1251`；`Runtime/Core/Fades/FadeGroup.cs:53-137, 147-225, 272-405, 685-724`；`Runtime/Core/Nodes/AnimancerNode.cs:331-414`。

**重要限定**：权重连续 ≠ 姿态速度连续；权重合法 ≠ 动作好看；目前没有 Unity 实测，不能断言快速 AD 变化时一定无抖动。

## 2. 不应该简单沿用到我们产品里的耦合点

这些是**值得重新设计的工程边界**，不是对原库的质量判决。

| 现有实现呈现的耦合 | 我们的独立设计方向 | 需要验证的风险 |
|---|---|---|
| State 与具体 Playable 的生命周期接近 | 播放状态数据与 Unity 适配 Handle 分离 | 状态和 Playable 映射成本 |
| Graph 同时容纳参数、事件、层与更新时间 | 统一 GraphOwner + 可插拔 Scheduler/Services | 过度拆分带来的维护成本 |
| State Key 可来自 Clip 或任意对象 | 资产身份与播放实例身份显式区分 | 对开发者 API 是否足够简单 |
| FadeGroup 同时掌握参与者、进度、权重写入 | TransitionPlan（纯数据）和 BlendExecutor（对接 Playables）分开 | 每帧额外迭代与缓存开销 |
| Playable 内预/后更新处理逻辑 | 明确 `Tick` 阶段和手动更新模式；自动模式用适配器 | Unity 真实评估时序，IK/事件一致性 |
| 过渡融合主要由权重控制 | 先实现可靠 Weight Blend，再引入可选 Inertialization | 动作速度突变，快切姿态 |
| 编辑器展示依赖 Runtime 图状态 | 共享配置 Schema，Preview 使用隔离 Graph | 编辑态场景污染、撤销、Domain Reload |

## 3. 建议先冻结的五份 ADR（待多智能体评审）

### ADR-001 — Graph 所有权与更新流水线
- **候选 A**：一个 MonoBehaviour 完全持有 Graph，Unity 自动 Evaluate。
- **候选 B（优先原型）**：`GraphOwner` 所有权显式；`AnimationClock` 支持 Manual 与 UnityAutomatic；自动模式只作为 Runtime Adapter。
- **待测**：AnimationScriptPlayable 前/后更新实际调度；IK / RootMotion 时点；Pause / Resume / Destroy；外部 Graph 接入。
- **草案结论**：B，有能力从测试中排除不必要的抽象。

### ADR-002 — State 身份与播放实例
- **候选 A**：每 Clip 在一个 Layer 永远只有一个 State。
- **候选 B（优先）**：`ClipDefinition` 与 `PlaybackInstance` 分离；重复播放策略（Resume/Restart/Spawn）显式配置，句柄带版本序号。
- **待测**：同 Clip 叠加、攻击连段重入、重复 Play 高频调用、动态加载/替换 Clip。
- **草案结论**：B，首版仅支持有限的实例复用池，不做无限 Clone。

### ADR-003 — 过渡与中断策略
- **候选 A**：只保留当前与目标两个状态。
- **候选 B（优先基线）**：过渡开始时拍下当前活跃权重，为有限活跃集合规划 Fade，并在每帧推进。
- **候选 C（后续实验）**：惯性化姿态过渡，用历史 pose 与角速度/速度衰减。
- **待测**：A→B→C、A→B→A、相同 Clip 重启、从任意过渡点取消、超短 Fade、权重合法性、实际关节速度连续性。
- **草案结论**：B 作为首版可靠基线；C 由单独 POC 决定是否引入。限制同时参与过渡的状态数，不让旧节点无界累积。

### ADR-004 — 时间、事件和运动同步
- **候选 A**：不同模块各自读取 Unity deltaTime 和当前动画时间。
- **候选 B（优先）**：统一 `AnimationClock` 与 `EvaluationContext`，明确定义 Seek / Step / Restart / Reverse / HitStop 的事件和 Root Motion 处理策略。
- **待测**：同一帧多次 SetTime、跳过关键帧、倒放、循环边界、编辑器 Scrub、暂停/恢复。
- **草案结论**：B，事件跨越规则需要具体规范，不能简单模仿另一库行为。

### ADR-005 — 可替换姿态流水线与编辑器隔离
- **候选 A**：动画混合、IK、Preview 等逐项硬插进 Graph 控制类。
- **候选 B（优先）**：`AnimationKernel` 输出基础姿态，`PoseModifier` 与 IK 作为扩展阶段；Editor Preview 在隔离实例运行。
- **待测**：Animation Rigging / ScriptPlayable 集成，外部 Graph、运行时/预览结果一致性、PoseModifier 顺序。
- **草案结论**：B，但不要在首版实现大而全的 Pose Graph。

## 4. 必做的 Unity 6 最小实验集

| 编号 | 实验 | 数据/验收标准 |
|---|---|---|
| T01 | Idle→Walk（0.2 s） | 权重曲线记录、无不合法值；截图/骨骼轨迹 |
| T02 | A→B 走到 30% 时切 C | 保留当前姿态的权重起点；记录所有参与状态 |
| T03 | A→B→A 高频切换 | 无异常跳帧、无无界 ActiveStates 增长 |
| T04 | 同 Clip 连续 Restart | 时间重置语义一致；重复实例数量受控 |
| T05 | 过渡中暂停、倒放、HitStop | 明确 Fade 时钟是游戏时钟、动画时钟还是独立时钟 |
| T06 | 0 时长和非法曲线 | 权重无 NaN/Infinity；限定负权重/超 1 权重策略 |
| T07 | `GraphOwner` 连续 Enable/Disable/Destroy | 没有悬空 Playable、重复 Destroy 不崩溃 |
| T08 | 外部 Graph 注入 | 释放自有子图但不破坏外部 Owner |
| T09 | Manual Evaluate、Scrub、Seek | 时间与事件稳定、可复现；编辑器预览不会修改场景资产 |
| T10 | 同一骨骼动画 A/B/C 与 Layer/IK | 测量关键骨关节角度和角速度，不只看权重 |
| T11 | 1/10/50/100 角色负载 | CPU 主线程/Worker、GC Alloc、内存、节点数与 Build 对照 |
| T12 | KeepConnected vs Disconnect | 分别测 steady state 和高频动态切换；不预判胜负 |

性能指标的具体预算应当由**目标平台的真实基线**给出。可以先设置“稳态运行时不产生可归因于插件的托管堆分配”的目标，但不能未经测试承诺实现。

## 5. 独立 Animation Kernel 概念接口（原创草案，非反编译内容）

```csharp
using UnityEngine;

public enum PlaybackPolicy { Resume, Restart, NewInstance }
public enum FadeClock { GameTime, UnscaledTime, AnimationTime }

public readonly struct PlaybackId
{
    public readonly int Index;
    public readonly uint Generation;
    public PlaybackId(int index, uint generation)
    {
        Index = index;
        Generation = generation;
    }
}

public readonly struct PlayRequest
{
    public readonly AnimationClip Clip;
    public readonly int Layer;
    public readonly PlaybackPolicy Policy;
    public readonly float FadeSeconds;
    public readonly FadeClock Clock;
}

public interface IAnimationRuntime
{
    PlaybackId Play(in PlayRequest request);
    bool TryStop(PlaybackId handle);
    void Step(float deltaTime); // 手动时钟模式
}
```

> 这只是接口方向，不是可直接投入 Unity 项目的成品：还需要定义 `PlayRequest` 的构造入口、参数校验、句柄生命周期、Fade 配置和事件返回。设计验证前不冻结公共 API。

### 内核模块草图

```text
Game FSM / Abilities / Commands
           ↓
     Animation Runtime API
           ↓
 Command Validation + Instance Registry
           ↓
     Transition Planner ← Animation Clock
           ↓
        Layer Mixer
           ↓
   Playables Adapter (Unity 6)
           ↓
     Optional Pose Modifiers / IK
           ↓
          Animator

Editor Preview → 独立 GraphOwner + ManualClock
Diagnostics    → SnapshotReader（只读）
```

## 6. 下一次多智能体评审建议

- **Runtime 架构师**：评审 GraphOwner、State 身份、句柄与生命周期。
- **动画算法工程师**：评审 A→B→C 中断、权重融合与姿态惯性选项。
- **Unity 集成工程师**：验证 Playables 的真实更新与 Animation Rigging 兼容。
- **性能工程师**：确定图拓扑、Active Set、Clone/Pool 的真实成本。
- **QA/反对者**：系统性寻找反例：重复播放、同一帧多个命令、反向/跳时/删除、外部 Graph 释放。

每位 Agent 独立提交 1 个方案、2 个具体反例、1 个最低成本实验、1 个拒绝采用其他方案的证据条件。主架构师整合后写 ADR；不接受没有实验或源据的“性能一定更好”判断。

## 7. 范围与许可

- 本次已完成静态源码分析，未使用 REA；没有把任何 Animancer 原始源文件写入交付报告。
- 分析仅作为技术认知与功能行为研究；独立商业插件应根据 Unity 官方 API 和可合法使用的开源材料自行实现，避免复用原插件内部源码与编辑器资产。
- 尤其不能因为商业 Package 可读取就自动认为它可再分发或用于构建相竞争的衍生产品；具体权利由许可证和适用法律决定。
- `Animancer` v8.0.0 自身许可证入口位于 Package 的 `License.txt`；应在实际商用前审查。

## 8. 推荐下一步执行顺序

1. **先做 T01–T04**：在最小 Unity 6 测试工程中验证过渡与重入（所有复杂编辑器之前）。
2. 开展 ADR-001 / 002 / 003 评审，冻结 GraphOwner、播放实例身份、Fade 中断语义。
3. 以独立 Runtime 原型实现三条核心路径：`Play`、`CrossFade`、`Restart`，记录可复现测试。
4. 然后再研究 Mixer、Layer 和 Graph 可视化编辑器；避免先开发大型节点 UX。

---

### Unity 6 外部 API 参考（仅用于验证建议架构）

- [Unity Playables 基础](https://docs.unity.cn/6000.0/Documentation/Manual/Playables.html)
- [PlayableGraph 手动时钟](https://docs.unity3d.com/kr/6000.0/ScriptReference/Playables.DirectorUpdateMode.html)
- [AnimationPlayableOutput](https://docs.unity.cn/6000.0/Documentation/ScriptReference/Animations.AnimationPlayableOutput.html)
- [AnimationLayerMixerPlayable](https://docs.unity.cn/6000.0/Documentation/ScriptReference/Animations.AnimationLayerMixerPlayable.html)
