# Animancer Pro v8.0.0：上传包静态架构审计（第一次扫描）

> 本文档基于用户上传的 `.unitypackage` 文件实际检查生成；不是 REA 执行结果、不是 Unity 运行时测试，不包含原插件源码。

## 1. 包身份与规模

- 包路径：`Packages/com.kybernetik.animancer/`
- Package.json 声明版本：`8.0.0`；最低 Unity：`2022.3`。
- `unitypackage` 大小：10.00 MiB。
- SHA-256：`db716d05b9e529ce9e08bb3aa801fe90defb3567c3ec4e5ba8855ecb257af816`。
- 包中 `pathname` 条目：776；其中含实际 `asset` 的条目：638。
- C# 源码：383 文件，81741 行（含注释和空行）。
- 程序集定义 `.asmdef`：4；DLL：2；Unity 场景：32。

| 区域 | C# 文件数 | 包含注释与空行的源代码行数 |
|---|---:|---:|
| Runtime | 161 | 38,476 |
| Editor | 140 | 35,848 |
| Samples~ | 82 | 7,417 |

## 2. 主要代码结构（通过文件路径与少量类型声明核对）

| 主题 | 源码中对应的重要文件（文件名） |
|---|---|
| Graph and ownership | `AnimancerGraph.cs`, `AnimancerComponent.cs`, `AnimancerNode.cs`, `AnimancerLayer.cs`, `AnimancerStateDictionary.cs` |
| State and playback | `AnimancerState.cs`, `ClipState.cs`, `ControllerState.cs`, `PlayableAssetState.cs` |
| Fade and transition | `FadeGroup.cs`, `FadeMode.cs`, `TransitionLibrary.cs` |
| Mixers | `LinearMixerState.cs`, `CartesianMixerState.cs`, `DirectionalMixerState.cs`, `ManualMixerState.cs` |
| Events | `AnimancerEvent.Sequence.cs`, `AnimancerEvent.Dispatcher.cs`, `NamedEventDictionary.cs` |
| Per-bone blending | `WeightedMaskMixerJob.cs`, `WeightedMaskLayers.cs` |
| Editor UI | `TransitionLibraryWindow.cs`, `AnimancerStateDrawer.cs` |

## 3. Unity API / Editor API 出现范围（文本扫描，不等于运行调用数量）

| 关键字 | 出现过的 C# 文件数 |
|---|---:|
| `PlayableGraph` | 23 |
| `AnimationClipPlayable` | 2 |
| `AnimationMixerPlayable` | 2 |
| `AnimationLayerMixerPlayable` | 3 |
| `AnimationScriptPlayable` | 4 |
| `IAnimationJob` | 11 |
| `AnimatorControllerPlayable` | 4 |
| `UnityEditor.UIElements` | 0 |
| `UnityEngine.UIElements` | 0 |
| `GraphView` | 0 |

说明：代码中有 `IAnimationJob` 与自定义加权骨骼 Mask 的证据；这不代表所有动画运算都在 Jobs 或 Burst 上执行。针对 UI Toolkit/GraphView 的简单文本扫描没有匹配，不应由此推断编辑器所有实现细节。

## 4. 核心实现的静态观察

- `AnimancerGraph.cs` 定义 AnimancerGraph，管理 Unity `PlayableGraph`；包内具备 `AnimancerComponent` 组件以及显式 Destroy/禁用生命周期相关逻辑。
- `AnimancerLayer.cs` 使用 `AnimationMixerPlayable`；`ClipState.cs` 使用 `AnimationClipPlayable`。
- FadeGroup、State、Event.Sequence、Mixer 分别有独立代码文件，属于可以独立评审的子系统。
- `WeightedMaskMixerJob.cs` 声明 `IAnimationJob`，用于逐骨骼权重混合。
- Editor 目录存在大量 `CustomEditor`、`PropertyDrawer`、`OnGUI` 的使用痕迹：若准备升级 UX，可评估基于 UI Toolkit 的新 Authoring 层，而不是直接搬运旧编辑器。
- 以上仅是结构和 API 使用证据；尚无 Profiling、性能对照、运行时回归测试或对全部调用路径的证明。

## 5. 最值得做的第一批调查

1. Graph 所有权、播放更新和 `Destroy` 生命周期：节点复用、异常情况下的连接与释放。
2. State identity 和状态缓存：相同 Clip、多重并发播放、暂停/重置/倒放。
3. FadeGroup 与 Transition：中断时旧状态如何衰减、是否允许多个渐变同时存在。
4. Layer、Mixer 和 Weighted Mask：输入数、权重归一、骨骼绑定与不同 Avatar 行为。
5. Event.Sequence：跨越大步长、循环、倒放、Time Jump、中断时触发规则。
6. 1D/2D Mixer：边界插值、相位同步、参数越界与负载。
7. Editor 重构：Runtime 配置数据与编辑器状态分离、Undo/Redo/Preview/Serialization。
8. 性能：以 Profiler 验证，而不是根据复杂度和代码行数判定快慢。

## 6. 关于 REA 的可用性

- 当前分析环境：`rea` 命令未安装；Node 为 `v22.16.0`，低于 REA 当前文档要求的 Node 22.x `>=22.23.4`。
- 因为上传包是完整源码，REA 针对 .NET DLL 的分析能力在本案例不会自动增加代码信息。
- 在合法授权范围内，可直接让 Codex 对解包后的 C# 文件做静态分析；如有自己的 DLL 或其他获授权程序集，再用 REA 补充证据。
- 商业改造应重新设计自己的 API、数据模型和实现，不能将第三方商业插件代码改名后再分发。

## 7. 审计边界

- 已完成：文件清单、许可证入口、Runtime/Editor/Samples 分类、关键类和关键 Unity API 的静态扫描。
- 未完成：REA 实际运行、完整调用图、Unity 编辑器编译、功能实验、性能对比、竞品源码与独立实现的法律审核。

## 8. 规模最大的 15 个 C# 文件（按行数，不是质量评分）

| 行数 | 文件路径 |
|---:|---|
| 1,598 | `Packages/com.kybernetik.animancer/Runtime/Mixer States/ManualMixerState.cs` |
| 1,404 | `Packages/com.kybernetik.animancer/Runtime/Core/Nodes/AnimancerLayer.cs` |
| 1,362 | `Packages/com.kybernetik.animancer/Runtime/Core/Events/AnimancerEvent.Sequence.cs` |
| 1,327 | `Packages/com.kybernetik.animancer/Runtime/Core/AnimancerGraph.cs` |
| 1,324 | `Packages/com.kybernetik.animancer/Runtime/Utilities/Custom Fade/Easing.cs` |
| 1,308 | `Packages/com.kybernetik.animancer/Editor/Serialization/Serialization.cs` |
| 1,301 | `Packages/com.kybernetik.animancer/Editor/GUI/Field Drawers/SerializableEventSequenceDrawer.cs` |
| 1,207 | `Packages/com.kybernetik.animancer/Runtime/Core/Nodes/AnimancerState.cs` |
| 1,154 | `Packages/com.kybernetik.animancer/Runtime/Core/AnimancerUtilities.cs` |
| 1,071 | `Packages/com.kybernetik.animancer/Editor/Caching/AnimationBindings.cs` |
| 1,070 | `Packages/com.kybernetik.animancer/Editor/GUI/AnimancerGUI.cs` |
| 1,038 | `Packages/com.kybernetik.animancer/Editor/AnimancerDataMigrator.cs` |
| 931 | `Packages/com.kybernetik.animancer/Editor/GUI/Field Drawers/Transitions/ManualMixerTransitionDrawer.cs` |
| 911 | `Packages/com.kybernetik.animancer/Editor/ReadMe.cs` |
| 873 | `Packages/com.kybernetik.animancer/Runtime/AnimancerComponent.cs` |
