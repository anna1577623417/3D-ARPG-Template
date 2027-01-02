# KineVance 第十轮：Animancer Pro 8.0.0 全生命周期、性能、UPM 商品化与自动化测试

> 研究日期：2026-11-24。目标：Unity 6.6；动画独立插件 `KineVance`。  
> 来源标识：`[S]` 用户上传的 Animancer Pro v8.0.0 包内 C# 原始源码、文件和行号直接核对；`[W]` Unity / Animancer 官方公开文档；`[D]` 原创 KineVance 架构候选；`[T]` 尚未在 Unity 6.6 Editor / Player 实测。  
> **版权边界**：文档只叙述核验发现、抽象与原创建议，不转载原插件代码；不以阅读到的私有实现直接构成二次发行。

## 0. 本轮结论

1. **Graph Owner 是一等概念**。Animancer 可创建自有 Graph，也可植入外部 Graph 并只删除自己的子图；KineVance 必须避免“销毁一个状态 = 销毁整张 Graph”或误销毁外部系统。[S]
2. **Graph、Clip State、AnimationPlan、PlaybackInstance 是四种不同生命周期**。不要用 `AnimationClip` 作为所有动画配置和运行事件的唯一 Key。[S/D]
3. **连接策略需有性能基准**。Animancer v8.0 默认不永久连接非活动子节点；这是一个已确认的成本权衡，而非在所有 Rig 上已测得的唯一最优解。[S/W]
4. **逐骨骼 Job 的 NativeArray 必须与 Graph/Job 安全地释放**。单次 Play 停止不会自动释放对应原生数组；销毁责任必须可追踪。[S]
5. **编辑器/Play Mode 的资源泄漏比普通场景更隐蔽**。Animancer 自己也为程序集重载、进入/退出 Play 和从未激活的对象设计独立清理逻辑；Unity 6.6 的 Domain Reload 策略必须覆盖。[S/W]
6. **插件 Runtime 独立于 ARPG/CFG/KCC**。对外只接收动画请求与可选时间/运动反馈。`ActionDataSO`、`SkillRoute`、`CombatGraphRunner` 只能存在于单独适配层。[D]
7. **第十轮属于架构与性能计划，不是性能排行榜**。没有 Unity 6.6 Editor 和目标设备测量，所有预算均是验收建议而非实测性能。[T]

## 1. 包内源码核对表

路径以 `Packages/com.kybernetik.animancer/` 为根；具体数字来自 v8.0.0，不假定适用于 v8.1+。

| 源文件 | 行号 | 已核实事实 | KineVance 启发 |
|---|---|---|---|
| `Runtime/AnimancerComponent.cs` | 100–119 | Graph 属性延迟初始化 | 显式或懒创建均应避免 GUI Repaint 无意实例化 |
| `Runtime/AnimancerComponent.cs` | 155–227, 308–365 | DisableAction Stop/Pause/Continue/Reset/Destroy，不同行为 | Suspend 与 Dispose 不是一个语义 |
| `Runtime/AnimancerComponent.cs` | 370–380, 477–484 | 初始化与 OnDestroy 清理 Graph | 角色 Owner 负责其资源 |
| `Runtime/Core/AnimancerGraph.cs` | 372–412 | 允许注入现有 PlayableGraph，或自行创建 | 明确 Owned/Borrowed Graph |
| `Runtime/Core/AnimancerGraph.cs` | 648–678 | `Destroy` 与只销毁自己子图的 `DestroyPlayables` | 永远不能释放外部 Graph |
| `Runtime/Core/AnimancerGraph.cs` | 714–752 | Graph 管理 `IDisposable` 列表，释放 Animation Jobs 原生数组 | Native 资源有明确 Owner，失败也执行剩余清理 |
| `Runtime/Core/Weighted Mask Layers/WeightedMaskLayerList.cs` | 59–94 | 构建持久 NativeArray、骨骼 TransformStreamHandle，并向 Graph 注册清理 | 缓存绑定需按 Avatar/骨架实例作用域；退场时释放 |
| `Runtime/Core/AnimancerStateDictionary.cs` | 227–291 | Key→State GetOrCreate，可选复用状态及切换 Clip | State Key、Plan Key、Action Key 不能混淆 |
| `Runtime/Core/Fades/FadeGroup.cs` | 379–405, 685–725 | FadeGroup 清理引用后归还对象池，校验回收安全 | 过渡频繁切换可池化，但必须重置可变引用 |
| `Runtime/Core/AnimancerGraph.cs` | 293–333 | `KeepChildrenConnected` 默认 false，主动连接/断开所有状态 | 可做性能实验，禁止凭直觉默认 true |
| `Runtime/Core/AnimancerGraph.cs` | 1173–1245 | Pre/Post Updatable 添加与删除导致顺序并非稳定 | 关键玩法先后关系不能依赖注册顺序 |
| `Runtime/Core/AnimancerGraph.cs` | 1010–1025 | Graph Evaluate 之后统一触发 Invoker 回调 | Marker 回调可能受 Graph 求值时序影响 |
| `Runtime/Core/Events/AnimancerState.Events.cs` | 63–85, 113–160 | SharedEvents / OwnedEvents 有不同引用所有权 | Clip 级 Marker 数据可共享，运行事件游标不可共享 |
| `Runtime/Editor/AnimancerGraphCleanup.cs` | 21–89 | Editor Graph 注册表，响应 reload、Play Mode、销毁遗漏 | 预览和编辑器必须有独立释放机制 |
| `Runtime/Editor/AnimancerGraphCleanup.cs` | 69–80 | 明确识别未激活对象、未触发 OnDestroy 的情形 | 不能只依赖 MonoBehaviour.OnDestroy |
| `Runtime/Kybernetik.Animancer.asmdef` | 结构 | Runtime 独立汇编；利用 versionDefines 对可选依赖设置宏 | 可选模块隔离，避免强制安装依赖 |
| `Editor/Kybernetik.Animancer.Editor.asmdef` | 结构 | Editor 仅 Editor 平台 | Runtime 不能使用 UnityEditor |

## 2. 四层生命周期：避免“复用”成为状态串扰

### 2.1 Clip Asset（共享）
- `AnimationClip` 是 Unity 资产，多个角色/Action 可引用。
- 不把可变播放速度、当前时间、当前事件回调写回到 Asset 上。

### 2.2 AnimationPlan（不可变/可缓存）
- 表达从独立 `AnimationBinding` 编译得到的 ClipRange、TimeWarp 解析积分、Marker 数据、过渡默认值。
- **共享键不是 Clip 本身**，至少还需要 Binding 标识 + 内容版本/哈希 + 适用 Rig 约束。
- 修改 Editor 字段时将旧 Plan 置为过期；正在运行的实例如何切换 Plan 需明确契约（通常下一次播放生效）。

### 2.3 Graph State / Playable（按角色或 Graph 作用域）
- 同一角色上可缓存常见 Idle/Walk/Run State。
- **同 Clip 两个并行实例**（旧技能在淡出，新技能已重新起播）必须有允许同时存在的策略；强制共享一个时间字段会覆盖旧姿态。
- `OnePerBindingSlot`、`ReuseIfIdle`、`AllocateSecondaryForOverlap` 三种复用策略由编译器/调度层选择，而不是新增一个“按每次攻击创建完整 Graph”模式。
- 角色 A 与角色 B 的 PlayableState 不能共享内部时间或 Graph 节点，尽管两者可引用同一个静态 Plan。

### 2.4 PlaybackInstance（每次执行）
- 含 `HandleId + Generation`、ActionClock 输入、事件游标、是否已经完成、Fade 状态。
- 运行时播放实例的结束与 GraphState 的销毁不是一回事。
- 不把 Combat ExecutionId 错认为 KineVance GraphState ID；前者仅在外部适配层绑定。

### 2.5 反例
- 共享 Clip→共享整个运行时 State，ActionA 淡出尚未完成时 ActionB 从 0 开始，旧状态被抢时间。
- 在播放请求里每次添加 UnityEvent/委托却不移除，导致第二次攻击回调两次。
- 将完整 AnimationBinding 可变类作为缓存值，编辑器修改配置后已有实例值不一致。

## 3. Owned Graph / Borrowed Graph 与稳定关闭

### 3.1 资源所有权图

```text
Character Animation Host (Owner)
├─ Owned Graph OR Borrowed Graph connection
├─ Graph-local playable nodes / layers / clip states
├─ NativeArray / binding handles / custom jobs
├─ Event cursors + active fade jobs
└─ Optional RootMotion/IK output adapter

Editor PreviewSession (Owner)
├─ PreviewRenderUtility / Preview Scene
├─ preview character clone
├─ its own manually evaluated Graph
├─ Thumbnail textures / RenderTextures (allocated service)
└─ editor callbacks / update subscriptions
```

### 3.2 生命周期状态机 [D]

`Uninitialized → Ready → Suspended → Ready → Disposed`

- `Ready` 之后可以 Play/Seek。
- `Suspended` 保留必要缓存，暂停评估并明确回调策略。
- `Disposed` 不可再使用，重复 Dispose 幂等。
- 如果 Owner 是可重新启用的 Unity 组件，下一次激活可创建新的 Session；使用新 Generation 使旧句柄失效。

### 3.3 清理顺序 [D/T]

1. 标记关闭并拒绝新 Play 请求；使所有活动 `PlaybackHandle` 失效。
2. 禁止后续 Marker 侧效，解除更新调度和事件桥接。
3. 在安全的图求值边界停止/解除 Playable 连接。
4. 若自有 Graph，则 `Graph.Destroy()`；若借用 Graph，只释放自己可追踪的子图和输出。
5. `NativeArray` 等持久资源确认没有运行中的 Job 再 Dispose；强制等待/依赖链具体做法需 Unity Job 实测。
6. Editor Preview 最后释放克隆 Prefab、Texture 和 PreviewRenderUtility；可先断开 Graph 再销毁模型。
7. 更新实例计数器，验证没有泄漏，不将 C# Finalizer 作为正常清理机制。

**危险案例**：如果外部 Graph 已经被其他系统 Destroy，但我们的子对象仍持有 NativeArray，需确保 Dispose 容器仍被执行；不能仅依赖 `graph.IsValid()` 决定是否释放全部 C# / Native 资源。

## 4. Runtime 确定性更新，不依赖 Animancer Updatable 的排序

[S] `AnimancerGraph.RequirePreUpdate/RequirePostUpdate` 的注释说明：添加新实例、删除时交换最后一个元素会改变执行顺序。因此不能将 Attack Commit、Flash、MotionProfile、Collision 回调、Animation Marker 的 Gameplay 先后关系建立在多个无序订阅者上。

[D] 提议 KineVance Scheduler 只负责动画自己的局部阶段；外部 Gameplay 系统负责确定性事务：

```text
Combat Input / Resolver
→ ActionClock Advance
→ Timeline Resolve (含 Flash / Hit / Cancel)
→ MotionProfile delta / KCC collision result
→ Flow resolver 统一提交 Action 下一阶段
→ KineVance accepted playback request / animation clock sync
→ PlayableGraph Evaluate / Pose
→ IK / Pose Diagnostics
→ Presentation Marker event bridge / UI bus
```

此为单一 MP+KCC 位移权威候选流程；如果启用 RootMotion 作为运动输入，应重新安排 Graph Evaluate 与 KCC 的先后：可能必须“预求根位移→KCC→最终 IK/姿态求值”，不能假定只 Evaluate 一次就对全部系统正确。

事件边界 [D]：
- `ActionFinished` / `StageFinished` 是 Combat 的同步事实，不是 Clip EndEvent。
- `Advance(previous,current)` 是经历了真实时间，按策略调度 Marker。
- `SeekPose(t)` 是随机定位，不发送伤害、Flash、物理运动或真实音效。
- `StopGameplay` 与 `FadeOutPose` 不必同时结束。
- 窗口边界与跳帧：按半开区间 `(u0,u1]` 自定义明确契约；事件去重基于播放实例和事件发生周期。

## 5. 连接状态、Fade 对象池、Native Job 的性能策略

### 5.1 KeepChildrenConnected

[S] v8.0 默认 false，Inactive 节点权重为零时可断开；重新需要时再连接。`SetKeepChildrenConnected` 主动调整现有层状态。官方 8.0 Change Log 也说明默认统一 false，不应对 Generic Rig 盲目设置 true。

[D] 设计测试矩阵：同动画与相同输入，分别 `ConnectInactive=false/true`，记录 CPU Animation、主线程连接成本、输入端口数、Graph 数量、Memory、GC；Humanoid 与 Generic 分别测试；在攻击每秒多次启动的情况下统计峰值，而不仅是 Idle 帧均值。

### 5.2 FadeGroup Pool

[S] `FadeGroup.Release` 清理 FadeIn/FadeOut 相关引用，再返还 Pool；池化不是永久保存上一次 Fade 轨迹。

[D] KineVance FadeSession 使用对象池之前，保证 release 时无事件所有权、过渡对象、动画状态引用和外部回调。调试时统计 `ActiveFadeSession`、`PoolReserved`、`TotalNewAllocations`，并在 assertion 构建下侦测双重释放、旧 Handle 访问。

### 5.3 Weighted Bone Job / IK

[S] `WeightedMaskLayerList` 为每个绑定 Transform 创建两个持久 NativeArray、绑定 AnimStreamTransformHandle，并向 Graph 的 Disposable 注册。

[D] 权重等缓存不要在每次播放攻击时重建；以骨架实例 + Avatar/Transform 拓扑变更作为重建边界。切换角色 Prefab 时全部重绑。Job 与 NativeArray 的释放顺序需要 Unity 6.6 Jobs/Animator 生命周期测试。

### 5.4 不能声称“零 GC”的地方

- 使用 `GetOrCreate` 时首次分配可被视为 Warmup，不代表热路径永远无分配。
- 动画事件桥接中的字符串构造、LINQ、委托闭包、UnityEvent 都需要进行 GC.Alloc 检查。
- 动态 Graph 节点增加/删除、日志字符串和新建 Preview RenderTexture 也可能分配。
- `Animator.Rebind`、Scene 导入、SkinnedMesh 渲染成本不能算进纯动画调度器的速度评价。

## 6. 基准实验：指标优先于猜测

### 6.1 四个构型

A. **Minimal Unity Playables**：单 Clip 与 Animator，用作引擎基线。  
B. **KineVance Core**：同 Clip，仅 Graph/Layer/State/Fade。  
C. **KineVance Production**：TimeWarp、Events、Layer + Mask、Foot phase、Instrumentation。  
D. **Animancer Pro v8.0**：在相同授权环境下作研究对照，不包含其源码，避免公开发布未经许可的基准材料。

### 6.2 测试负载

| ID | 人数与 Rig | 频率 | 目的 |
|---|---|---|---|
| PERF-01 | 1 Humanoid（约 60–90 bones） | Idle、Walk、Run | 基线 Graph+Animator |
| PERF-02 | 1 Humanoid | 4–8 次动作切换/秒 | 高频 CrossFade 与 GC |
| PERF-03 | 8 Humanoids（队伍上限压力） | 轮换动作 | 模拟角色切换、加载预热 |
| PERF-04 | 32/64 同类敌人 | Locomotion + Attack | 批量评估扩展性 |
| PERF-05 | 1、16、64 角色 | Base + UpperBody | AvatarMask 与 WeightedMask |
| PERF-06 | 1 角色 | 同 Clip 不同 Binding、连续打断 | State Key 冲突与事件串扰 |
| PERF-07 | 1 角色 | 连续 1000 次 Play/Stop | Pool 分配、句柄失效、重入 |
| PERF-08 | Editor 1/20/100 节点 | 节点缩略图请求 | 纹理缓存、RenderTexture 峰值、GUI GC |
| PERF-09 | Editor | 预览开关 100 次/每次 3 次换模型 | Graph、PreviewScene、NativeArray 泄漏 |
| PERF-10 | Edit/Play Mode | Reload Domain On/Off | 静态注册和双重事件回调 |
| PERF-11 | Player Standalone | Development/Release 比较 | 编辑器开销与真实 Player 差别 |
| PERF-12 | Generic + Humanoid | 层级和连接策略组合 | 评估 `KeepChildrenConnected` 的实际价值 |

### 6.3 测量协议

- Unity 6.6 的**准确补丁版本**、OS、CPU/GPU、API、渲染管线、Animator Rig、动画长度、骨骼总数、Layer 数量、每秒动作切换数、Profiler 深度标明。
- 先 Warmup，之后收集固定时长的数据；至少统计 p50/p95/p99 和最大瞬时峰值，不只报告均值；运行多次排除噪声。
- 单独记录 **Main Thread/Animation Jobs/GC.Alloc/Graph 创建与销毁/帧内 Fade 实例峰值/Native 内存**。
- 不在 Deep Profile 模式下给出发布性能结论；它可用于定位调用热点，正式结果必须在正常 Profiler / Player 下复核。
- 使用 `ProfilerMarker` 标记 KineVance 子阶段，用 `ProfilerRecorder` 或对应测试脚本记录时序。
- 对大规模动画图，区分“Graph 执行成本”和“角色蒙皮渲染成本”，使用关闭渲染/LOD 的对照测试。

### 6.4 暂定发布验收门槛（不是测量结果）

P0：已 Warmup 的核心播放请求和普通事件求值，目标 **0 B/frame managed allocation**；重复调用 `Dispose` 不抛错；关闭 100 次后未出现逐步增长的 PlayableGraph/Preview 场景/RenderTexture/NativeArray 活跃计数；测试所有错误输入不会让角色进入无效 Graph 状态。  
P1：相同画质/负载与 Minimal Playables 比较 CPU、内存及 p95/p99，确定可接受的额外成本。  
P2：大量敌人、特效与脚步同步下的性能与降级机制（远距离降低求值率、禁用不必要的 Mask、停用远端 Marker 监听等）。

## 7. Unity 6.6 的 PlayMode / Domain Reload 要作为默认测试

[W] Unity 6.6 新建项目默认 Domain Reload 可以为 Off。不会自动清空静态单例、事件订阅、缓存，需要手动释放或重置；必须对 On/Off 两条路径都做验收。

**风险矩阵**：
- 关闭 Domain Reload 后，每次进入 PlayMode 重复注册 `EditorApplication.update` → Editor 更新变快、重复调用、内存增长。
- 静态 MarkerSink 持有上个 PlaySession 的已销毁 Unity 对象 → 第一次运行正常、第二次报 NullReference。
- 报告的 Graph 资源注册表没有清空 → PreviewSession 被 GC 无法释放。
- 编辑器脚本重新编译时，在 Graph 和 RenderTexture 未清理之前抛异常 → 预览对象泄漏。

[D] 采用显式 SessionOwner、Editor reload/playmode 钩子、运行时 `SubsystemRegistration` 静态状态清理，以及 `Domain Reload Off` 专项 PlayMode 测试。静态池是性能优化，不能变成跨 PlaySession 的脏数据容器。

## 8. UPM 包结构：商业插件不能依赖 ARPG 工程

```text
com.kinevance.animation/
├── package.json
├── README.md
├── CHANGELOG.md
├── LICENSE.md            # 先确定真实发行授权，再附正式许可
├── Runtime/
│   ├── KineVance.Runtime.asmdef
│   ├── Kernel/            # GraphOwner, Session, Handle
│   ├── Timing/            # ClipRange, Integration, TimeWarp
│   ├── Mixing/            # 1D/2D, phase sync
│   ├── Layers/            # Mask, additive, bone job
│   ├── Events/            # Marker tracks
│   ├── Transitions/       # Policy, fade, inertialization
│   └── Diagnostics/       # Runtime counters, optional markers
├── Editor/
│   ├── KineVance.Editor.asmdef
│   ├── Preview/           # shared isolated preview session
│   ├── Timeline/
│   ├── MaskEditor/
│   ├── TransitionLab/
│   └── GraphAdapter/      # optional Graph Toolkit adapter
├── Tests/
│   ├── Editor/
│   └── Runtime/
├── Samples~/
│   ├── BasicClipPlayer/
│   ├── UpperBodyMask/
│   ├── FootstepMarkers/
│   └── ExternalClockAdapter/
└── Documentation~/
    ├── manual.md
    ├── public-api.md
    ├── troubleshooting.md
    └── migration.md
```

[W] Unity 6.6 UPM 官方推荐 Editor、Runtime、Tests、Samples~ 和 Documentation~ 结构；用 asmdef 限制 Runtime→Editor 禁止引用，并对可选依赖使用版本定义/隔离程序集。

**最小核心依赖**：Unity 6.6、UnityEngine.Animations、UnityEngine.Playables；不把 `Input System`、`Cinemachine`、`Animation Rigging`、`Graph Toolkit`、KCC、CFG、ActionDataSO 设为核心强依赖。专用 Adapter Package/asmdef 才引用可选插件。

**商用文档必须**：版本兼容性、安装指南、三分钟运行样例、公共 API、升级迁移、常见问题、错误码说明、性能基准配置、第三方许可证、支持渠道。

## 9. API：本轮不冻结具体字段，只冻结四组承诺

1. **创建/释放**：由显式所有者控制 Graph Session；支持 Owned/Borrowed，不泄漏。
2. **播放/过渡**：外部提供 AnimationPlan/Binding、动作时间、过渡意图；返回世代句柄。已取消句柄不可再次触发旧效果。
3. **时间**：区分 `AdvanceAction` 与 `SeekPose`，不将 Gameplay Event 和随机预览共用同一种“设置时间”语义。
4. **观察**：向外部返回完整的过渡状态/可查询 Marker/姿态指标，禁止依赖 UI 消息总线进行热路径调度。

`ActionData.Duration`、BasePlaybackSpeed、ClipRange 等通过外部适配编译为 PlayRequest；KineVance 不引用 ActionData。MotionProfile、Flash、KCC、CFG 则由 ARPG 接口隔离。

## 10. 自动化测试清单

**编辑器纯数学**：TimeWarp 分段线性积分精确，ClipRange 边界，负倍率无效，`F(0)=0/F(1)=1`，点位单调；1D/2D BlendSpace 权重非负、和=1。  
**运行时事件**：跨帧 `(u0,u1]`、跨多次循环、倒播/Seek/暂停、FadeOut、循环时 FootContact 去重；同 Clip 不同 Binding 并发不会事件串扰。  
**生命周期**：Graph Owned/Borrowed 独立、Destroy 二次幂等、从未激活 GameObject、PlayMode 重启、DomainReload 开关、编辑器窗口高频开关。  
**姿态**：跨 Fade 插值没有超出约束的局部骨骼突跳；FootContact 事件匹配脚步相位；权重热力图配置符合实际 Job 权重。  
**外部 ARPG 适配**：单 ActionData 直接播放；CFG/SkillRoute 的路由完成事实只触发一次；取消后 MotionProfile 权威立即转交；Flash 不被 Seek 重复执行；撞墙技能当前 Flow 只提交一次下一动作。  
**兼容性**：Humanoid/Generic；Built-in/URP，HDRP 单独验证或声明未支持；PC Editor 与 Standalone Player；可选 Animation Rigging 集成。

### Test-first P0 阶段安排

| 阶段 | 首先完成 | 可进入下一阶段的证据 |
|---|---|---|
| P0-A | GraphOwner + 生命周期单元/集成测试 | 100 次创建销毁与重启无泄漏 |
| P0-B | `AnimationPlan` + 播放缓存 | 同 Clip 多 Binding 不串状态 |
| P0-C | TimeWarp + EventCursor | 边界、跳帧、Seek、重复次数可测且稳定 |
| P0-D | BlendSpace + Layer + Fade | 无大量 GC，姿态连续，资源正确释放 |
| P0-E | PreviewSession + RenderTexture 缓存 | 窗口关闭后清理可验证 |
| P1 | ARPG Adapter / CFG Bridge | 单次 Commit 和动作位移权威可验证 |
| P2 | Graph Toolkit / 商业工具美化 | 核心不依赖 UI 技术、文档能独立安装 |

## 11. 第九轮原型的 Gate：不得将“静态检查”误当“发布级代码”

本地交付的 `KineVance_IsolatedPreview_1.0` 和 `NodePreviewLab_0.2` 均已生成源码，但**在当前环境未使用 Unity 6.6 Editor 实际编译**；当前只能作为独立模块代码原型和进一步开发的基础，不能直接纳入生产发行分支并宣称稳定。第十轮要求把编译、Runtime/Editor API 兼容、重复 Dispose、原生资源和 Scene 泄漏测量作为正式集成的门禁。

特别是 PreviewRenderUtility 自带 Preview Scene，`PreviewSession` 应是单一所有者；不要因为已经存在 `OnDisable` 就省略 PlayMode/Assembly Reload/异常处理。`ExecuteAlways` 和原生 AnimationEvent 的副作用，也不因隐藏 Scene 而自动消失。

## 12. 源码研究以外的官方参考

- Unity 6.6 PlayableGraph API：https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/playables/playablegraph
- Unity Playables Graph 生命周期：https://docs.unity.com/en-us/engine/6000.0/manual/animation-section/animation-mecanim/playables/graph
- Unity 6.6 Package Layout：https://docs.unity.com/en-us/engine/6000.6/manual/packages-list/cus-pkg-lp/cus-pkg-development/cus-pkg-structure/cus-layout
- Unity 6.6 Tests：https://docs.unity.cn/6000.6/Documentation/Manual/cus-tests.html
- Unity 6.6 Domain Reload：https://docs.unity.com/en-us/engine/6000.6/manual/programming-environment/code-reload-serialization/code-reload/code-reloading-editor/domain-reloading
- Unity 6.6 Profiling：https://docs.unity.com/en-us/engine/6000.6/manual/analysis/profiler/customizing/adding-information-code/add-markers-code
- Animancer 8.0 Changelog：https://kybernetik.com.au/animancer/docs/changes/animancer-v8-0/

> **最终状态：** 源码静态核验完成；原型接口和测试顺序已经形成；未声称 Unity 6.6 编译、运行、Native 泄漏或帧耗时已经验证。下一步开始真正“测试先行”的 Kernel 落地与 Profiler 基线，不立即叠加新系统。
