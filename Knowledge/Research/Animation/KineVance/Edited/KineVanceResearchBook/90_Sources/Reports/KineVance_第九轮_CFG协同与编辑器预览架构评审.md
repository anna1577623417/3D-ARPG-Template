# KineVance · 第九轮评审

## CFG/SkillRoute 协同、独立预览编辑器与首个原创原型

> 日期：2026-11-24。证据：用户当前陈述、Library 中 `4.3.6技能系统重构（1）.md`、`4.3.6技能系统重构（2）.md`、`Ver4.4.1【架构全栈分析】Locomotion_Skill_Motion_Combat_20域.md`、用户上传的 `Animancer Pro v8.0.0.unitypackage`。Unity 外部资料来自 Unity 官方文档和 Animancer 官方网站。本研究是独立分析与原创设计，不含 Animancer 商业源码。

## 0. 结论

- 不新增独立的“技能阶段管理器”：SkillStage/ActionData 和 CFG 已经解决大部分动作流转表达。
- 一个 ActionData 能独立作为单阶段技能入口；多阶段 Route/CFG 才引入阶段与边的编辑成本。运行时可适配，无需自动创建更多 SO。
- 对同一条执行流程必须只有一个提交下一 Action 的权威；`ActionFinished` / `MovementBlocked` 是供 Resolver 消费的结构化事实，不应经 UI/SFX 消息总线异步驱动。
- CFG 是否替换 RouteRuntime 的阶段转移暂不冻结，先保证行为等价、单点仲裁、CD/Cost 不重复结算。
- KineVance 不依赖 ActionData / CFG。它只收外部播放/时间/过渡请求，回报 Marker、动画完成、可观测姿态数据。
- 第九轮优先做 Pose Preview 与 Transition Preview，其次 Timeline 与 Diagnostics，再考虑 Graph Toolkit 动作节点编辑器。

## 1. 用户既有系统的确切边界

### 1.1 从历史资料重建（不是最新工程源码的审计）

旧系统定义 `SkillEntry → SkillRoute → SkillStage → ActionData`；Route 负责编排、Stage 引用 ActionData。存在 Normal/Combo/Charge/Derivative/MultiStage Route。RouteRuntime 曾负责阶段时间、`Auto/OnInput/OnHit/OnRelease/OnTimer` 条件评估以及 `NextStage/NextRoute` 推进。历史 `Ver4.4.1` 架构资料还列有 `CombatGraphRunner`、`SkillEntryLoadoutSO` 和防重入策略 `m_finalizedExit`，但不代表当前新项目的 CFG 自动完成机制已经验证。

### 1.2 设计分歧

A: Route 是流程权威，CFG 只是可视化索引。优点：改动小；缺点：CFG 的复杂分支会迫使 Route 更复杂。

B: CFG 是流程权威，Route 只提供入口、CD/Cost、Stage 分组。优点：清晰承载各种边；缺点：迁移历史 Route 多、要重写 CD/Cost 与回退策略。

C: 共享统一 Flow Resolver：Route/CFG 都将候选边交给单一仲裁者，逐步迁移。优点：渐进重构；缺点：需要严格的一致性测试，不能让两个独立 Runner 都提交动作。

当前建议选 C 做验证路线，而非提前决定 B 是最终方案。

### 1.3 单阶段技能的编辑层简化

单阶段动作：`SkillEntry → ActionData` 的直达编辑表示。底层允许轻量 Adapter 映射为统一执行单元，但不强制创建 `SkillRouteSO + SkillStageSO`。多阶段动作：显式 Route/CFG 节点持有既有 ActionData 引用；Graph 只存连接、条件、布局和索引，不复制动作内容。

### 1.4 区分完成事实

- `ActionCompleted`：该 Action 的 Gameplay 生命周期完成（受 ActionDuration 和其他合法结束条件支配）。
- `ActionCancelled`：遭外部取消；一般不等于普通完成。
- `MovementBlocked`：KCC 返回的客观运动结果；是否结束当前 Action 由战斗规则裁决。
- `StageCompleted`：该 Stage 的生命周期收口（可以由 Action 结束推导，但不与 ClipEnd 混同）。
- `AnimationSegmentEnded`：KineVance 当前剪辑采样抵达片段尾部；可以早于、晚于 Action 完成。
- `RouteCompleted`：Route 级 CD/Cost/上下文生命周期最终结算。

建议传递 `{ExecutionId, FlowNodeId, Reason, TimelineProgress, ContextRef}`，不冻结字段名。

## 2. 事件触发与流程事务

推荐：`ActionRuntime` 产出事实 → `FlowResolver` 获取候选 `Auto/OnInput/OnHit/OnBlocked/...` 边 → 条件与优先级求值 → 唯一事务提交 → 停止旧 Motion → 开始新 Action → 请求 KineVance 视觉过渡。

必要保护：
- 同 Tick 同时 `ActionComplete`、`MovementBlocked`、`BufferedInput` 时，只允许一次有效 Commit。
- ExecutionId/Generation 防止重复回调、旧实例污染新动作。
- Auto 链可能同 Tick 连续推进，必须设置上限并报错，防止配置成环。
- 阶段剩余时间跳过不能“补发”其未经历的 Gameplay Timeline 事件。
- 禁止动画 EndEvent 直接决定技能成功/下一阶段；动画事件仅为表现 Marker 或同步输入。
- 旧 Animator Clip FadeOut 可以晚于 Gameplay 结束；旧伤害与位移权威必须按规则终止。

可测试用例：Single AD direct; A→B Auto; A→B with input; Q1 Hit→Q2 with input window; Dash Blocked→Spin; Blocked + Input same tick; Forced reaction preempt; Old event after exit; Cycle guard; Cost/CD exactly once.

## 3. Animancer 8.0 编辑器源码定位

本次直接解析 `.unitypackage` tar 的 GUID/pathname→asset，提取了相关 Editor C# 并阅读关键方法。路径以 `Packages/com.kybernetik.animancer/` 为根。

| 文件 | 静态源码证据 | 可复用设计思想，不拷贝实现 |
|---|---|---|
| `Editor/Transition Previews/TransitionPreviewWindow.cs` | 类继承 `SceneView`（第 25 行），负责交互窗口与生命周期 | 可独立拖动相机的过渡预览 |
| `Editor/Transition Previews/TransitionPreviewWindow.Scene.cs` | `EditorSceneManager.NewPreviewScene()`（第 89 行）及 `customScene` 绑定 | 与真实 Scene 隔离 |
| `Editor/Previews/TransitionPreviewPlayer.cs` | `CurrentTime` setter 重建状态；`EditorApplication.update` 驱动播放；`Evaluate()` 根据 From/To 时间重建状态并 `Graph.Evaluate()`（第 129–146、190–238、243–286 行） | SeekPose 与 SimulateTime 必须分离 |
| `Editor/Previews/AnimancerPreviewRenderer.cs` | `PreviewRenderUtility` 的创建、光照、渲染和 Cleanup（第 129–172 行） | Inspector 内置模型预览 |
| `Editor/GUI/Field Drawers/TimelineGUI.cs` | 事件、淡入区间、时间尺、拖动与帧吸附（第 128–196、284–350 行） | Timeline 是可以独立设计的编辑器组件 |
| `Editor/Transition Libraries/TransitionLibraryWindow.cs` | 独立的 Asset Editor Window 与页面管理 | 过渡策略表单与预览集中编辑 |

验证范围：只检查这些源码的静态逻辑；未在 Unity Editor 中执行。

### 3.1 一个易被误解的差异

Animancer 8.0 既使用从 `SceneView` 派生的 Transition Preview Window，也使用 `PreviewRenderUtility` 形式的局部预览，不能将两者混成同一种渲染路径。

### 3.2 从它的静态实现推导的改进方向

KineVance 预览器不要仅让 `CurrentTime` 触发对 From/To 的重建，否则历史依赖型状态（Inertialization、Foot Lock、含运动事件的 MotionProfile）在从时间滑块随机跳转时可能与顺序执行不同。

必须区分：
1. **PoseSeek**：定位并显示某个时间点，不执行 Gameplay/Physics/VFX 副作用；可使用 ClipSetTime + Evaluate(0) 或优化缓存。
2. **Simulation**：从已知初态逐帧推进 ActionClock、KCC、动画 Graph、事件和历史姿态，必要时支持检查点快照。
3. **TransitionComparison**：同屏或分屏对比 HardCut/CrossFade/Inertialization，记录骨骼位置、角速度和滑步误差。

## 4. KineVance 编辑器架构（拟议）

```text
KineVance.Editor
├── Workspace/                     // UI Toolkit 主窗口、布局、导航、Undo
├── Preview/
│   ├── PreviewSession             // Scene 资源拥有者，临时 GameObject
│   ├── PreviewGraphOwner          // 预览 PlayableGraph 实例
│   ├── PoseSeekController         // 无副作用随机访问
│   ├── SimulationController       // 状态机/碰撞/时间顺序求值
│   ├── CameraAndLighting
│   └── PreviewCache              // 缩略图、片段分段缓存（需性能验证）
├── Timeline/
│   ├── ClipTrack                 // Range、时间重映射、Animation Events
│   ├── RootMotionDebugTrack      // 参考根轨迹和 KCC 实际位置
│   ├── PhaseAndContactTrack      // 脚步标记
│   ├── CancellationTrackAdapter  // 外部战斗编辑器可接入
│   └── PlaybackDiagnosticsTrack  // Bone displacement、velocity spikes
├── Transitions/
│   ├── TransitionPolicyEditor
│   └── FromToComparison
├── LayerMask/
│   ├── SkeletonTree
│   ├── BoneHeatmap
│   └── MaskBlendPreview
├── GraphAdapters/
│   ├── AnimationTransitionGraph    // 只承载动画表达
│   └── ExternalCFGBridge           // 可选，读 Action 引用；不包含 CFG 规则
└── Diagnostics/
    ├── PoseDiscontinuity
    ├── FootSliding
    ├── RootVsKCC
    └── EventTrace
```

### 4.1 UI 技术选择

- UI Toolkit：主窗口与 Inspector、资源选择、通用表单、样式体系。
- PreviewRenderUtility：轻量 Inspector 预览；自定义 Preview Scene + SceneView：自由相机与多角色全尺寸调试。
- Graph Toolkit：仅作为候选适配层，需匹配用户明确选定的 Unity 6 小版本，不让其 API 污染 Runtime/Asset 存储模型；避免 Unity 不同 6000.x 版本中的编辑器变动导致整包不可用。
- 专门的 Timeline UI：操作剪辑区间、归一化时间、同步标记、Fade、速率曲线；与 CFG 共享编辑器视觉语言但不共享流程执行逻辑。

### 4.2 动画预览作为 Graph 节点缩略图

由独立 PreviewService 选定某段时间采样姿态，RenderTexture→缩略图缓存，Graph 只显示这些渲染资源。不要为每个节点创建一个永久运行的 Animator/PlayableGraph；用延迟渲染和失效缓存。键包含 `Clip GUID/Avatar/NormalizedTime/Model/RenderSettings` 等。必须实测资产重导入和切换模型的缓存失效。

### 4.3 多轨道不等于多份权威数据

ActionData Timeline 拥有 Gameplay 的取消/命中窗口；KineVance 拥有剪辑 Range/RateMap/Animation Markers；MotionProfile 拥有位移曲线/Flash；编辑器共同展示、可导航和联动选择。各资产在自己的 `SerializedObject` 写入，避免编辑一个统一窗口便复制出互相矛盾的三个配置。

## 5. 原创原型交付

源码包 `KineVance_PreviewLab_Prototype.zip` 含：
- `Runtime/Timing/PiecewiseRateMap.cs`：独立原创的分段线性速率积分归一化类，`O(N)` 初始化+缓存前缀面积，采样时间二分 `O(log N)`，正倍率验证与 Clip 时间采样。
- `Editor/KineVancePreviewLabWindow.cs`：Unity 6 的 UI Toolkit 外框、PreviewRenderUtility、独立 PlayableGraph、AnimationClipPlayable 手动采样；可拖 Action 归一化进度，显示 Clip 时间。
- `.asmdef` 和包 `package.json`，`Tests~` 包含 NUnit 测试草案（需复制到 Unity Test Assembly 执行）。

这只是独立技术原型，并不包含 Animancer 商业实现。离线用 Python 复核了曲线节点 `[0,.5,.8,1]`、倍率 `[.8,.8,1.2,1.2]` 的积分面积 0.94，端点 `F(0)=0, F(1)=1`，连续取样单调。**没有 Unity Editor 进行编译/运行，因此预览窗口与资源所有权仍需 Unity 内验证和修正，不能称之为已通过验收的插件。**

## 6. 首批 Unity 验收实验

| 代号 | 验证 |
|---|---|
| ED-01 | 单个 Clip 的 Seek 与顺序播放同一时间姿态一致（无历史修正时） |
| ED-02 | 使用 ClipRange + RateMap，终点精确、不发生溢出 |
| ED-03 | 多次打开关闭预览，不泄漏 GameObject/PlayableGraph/NativeArray |
| ED-04 | 更换模型、Avatar、动画资源，正确失效与重建 |
| ED-05 | 编辑器 Seek 不触发伤害、Flash 和音效 |
| ED-06 | Simulate 撞墙完成 Action 时，旧 MP 停止、新动作起始且 Pose 不瞬闪 |
| ED-07 | 20 个 Transition 节点缩略图，测窗口 GC 与渲染缓存成本 |
| ED-08 | 外部 CFG 自动推进、用户输入、OnHit、Blocked 同 Tick 不出现双动作提交 |
| ED-09 | Runtime 与 Editor 完全分离，KineVance 不引用 SkillRoute、ActionData 和 CFG 程序集 |
| ED-10 | Unity 6 具体小版本、URP/HDRP/内置渲染兼容性矩阵 |

## 7. 下一步施工顺序

1. P0：在实际 Unity 6 中编译 Preview Lab 原型；修正 Graph/模型生命周期、相机自动居中与轨道 Seek。
2. P0：将 `PiecewiseRateMap` 扩展为 `AnimationTimingPlan`（Clip Range、FitDuration、ManualTimeWarp）并建立离线测试。
3. P0：实现 `PoseSeek` 与 `Simulation` 两套模式，分别做同模型同时间对比。
4. P1：From/To 过渡实验室：短 CrossFade、硬切、惯性候选，加入姿态角速度差检测。
5. P1：制作与真实 ActionData 的轻量 Asset Adapter（禁止 KineVance 引用 ActionData）。
6. P1：维护旧 SkillRoute+CFG 单点流程提交的验收例，不在 KineVance 内增加战斗图语义。
7. P2：动画节点缩略图、Bone Mask Heatmap、Root/KCC/Gait/Flash 调试。
8. P2：Graph Toolkit 版本适配层，在固定最低支持 Unity 6 小版本后实施。

## 8. 需要保留的开放问题

- CFG 是否最终接管 RouteRuntime 的阶段推进：先双模型对照，禁止双重提交，不立即删除旧流程。
- 完成事件何时通知：在 ActionTimeline 最后采样完成、Motion/KCC 结算后，还是下一 Tick？需要确定事件与碰撞时序，避免 Tick 内更新两遍 Timeline。
- 单段内嵌 Action 与共享 Route 的 CD/Cost 归属：不应让编辑器默认配置改变现有 Gameplay 结算。
- 自定义时间映射与 Animancer 内置事件调度的交互；自己的 KineVance 实现建议 Event Cursor 与 PoseSeek 分离。
- 选择 Unity 6 具体最小版本及 Graph Toolkit 稳定性：Version Adapter 优先。

> 评审状态：Architecture Proposed；Source Inspected；TimeMap Offline Verified；Unity Runtime/Editor Tests Not Run。
