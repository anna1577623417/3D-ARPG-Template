---
uid: "KV-QA-020"
kind: "historical_extract"
source_document: "KV动画系统.md"
source_line_start: 9790
source_line_end: 10503
source_status: "manual_transcript_unverified_platform"
speaker_boundary_status: "qa_block_from_manual_source"
source_sha256: "d9ec520d827ec38d12fb34c68c0351ad67a7a7fe37ba3cb2e01758dee1d423c4"
---
# KV-QA-020 · (本段用户问题缺失，仅有助手续篇标记)

> [!warning] 来源边界
> 本文件逐段复制自用户手工整理的《KV动画系统.md》，不是平台原始消息导出；其中说话人标记缺失或混排时，以原始正文为准。
> 原文行号：9790–10503。不得凭此推定准确时间戳或完整会话条数。

## 原文区段（按原样保留）

Q：
隔离的编辑器场景创建角色并预览这一项技术请你重申一遍，做一次精讲，并给出实现原理源码（当做正式的来做）

思考了 7m 19s

### KineVance：隔离编辑器场景与动画预览系统

Unity 6.6 · 正式模块设计 · Preview Scene / PlayableGraph / PreviewRenderUtility

### 一、先明确：什么叫“隔离的编辑器场景”？

假设你正在制作一个 ARPG 动作编辑器，当前游戏场景里有玩家、敌人、相机和大量特效。

你希望选择 `Attack_Heavy` 动画后，编辑器立即显示一个角色，并允许你自由拖动时间轴、旋转镜头、查看骨骼和比较动作姿态。

正确做法不是在当前游戏 Scene 里临时生成一个角色，而是创建只供编辑器预览的独立 Scene。

游戏 Scene

MainScene.unity

Player

Enemies

Terrain / KCC

Combat Runtime

Preview Scene

编辑器临时创建

Preview Character

Preview Camera

Preview Lights

Preview PlayableGraph

RenderTexture → KineVance EditorWindow

只把画面显示在编辑器窗口中

Unity 官方的 `EditorSceneManager.NewPreviewScene()` 正是为这种编辑器工具设计的。预览场景不会像普通 Scene 一样显示在 Hierarchy 中，而且需要在结束后显式关闭。Unity Docs +1

它带来的主要好处是：

* 不向用户当前场景插入临时角色、相机或灯光。

* 不会因为拖动动画时间轴而修改正式角色的骨骼姿态。

* 不需要进入 Play Mode 就能采样 AnimationClip。

* 可以使用专门的相机、背景、灯光和模型显示设置。

* 同一份角色与动画资源可以用于节点缩略图、独立预览窗口和动画过渡实验室。

不过，Scene 隔离不等于脚本执行沙箱。如果模型 Prefab 上包含 `[ExecuteAlways]` 组件，实例化时仍可能触发编辑器生命周期回调。商业级工具应当优先接受精简的视觉预览 Prefab，并对可能有副作用的脚本采取明确限制。

### 二、Unity 中实际上有两条技术路线

| 路线                 | API                                     | 适合场景                    |
| ------------------ | --------------------------------------- | ----------------------- |
| 显式管理 Preview Scene | NewPreviewScene() / ClosePreviewScene() | 专门的场景编辑、空间交互工具          |
| 使用封装的预览渲染器         | PreviewRenderUtility                    | Inspector 预览、动画窗口、姿态缩略图 |

对于 KineVance，我建议正式采用第二条作为核心渲染方案。

这并不是放弃独立 Scene。重新核对 Unity 的 C# Reference 后可以确认，`PreviewRenderUtility` 内部就创建了自己的 Preview Scene，并管理预览相机与灯光；`Cleanup()` 负责销毁这些资源。GitHub +1

因此，不需要额外调用一次 `NewPreviewScene()`，再创建另一套场景并试图让两个系统共享渲染对象。

对于节点缩略图和动画预览，使用一个明确拥有资源的 `PreviewSession` 更简洁，也更容易避免隐藏场景泄漏。

### 三、正式实现的核心：`KVIsolatedPreviewSession`

这次我没有把所有功能写进一个巨大的 `EditorWindow`，而是独立实现了一个可复用的预览会话类。

`KVIsolatedPreviewSession` 负责资源所有权；`KVIsolatedPreviewWindow` 只负责用户交互。

### 3.1 创建预览角色

下面是正式源码中的核心逻辑简化展示：

```csharp

public bool TryLoadCharacter(
    GameObject prefabAsset,
    out string message)
{
    ThrowIfDisposed();
    UnloadCharacter();

    if (prefabAsset == null ||
        !EditorUtility.IsPersistent(prefabAsset) ||
        !PrefabUtility.IsPartOfPrefabAsset(prefabAsset))
    {
        message = "Please select a Prefab asset.";
        return false;
    }

    // 直接在 PreviewRenderUtility 的隔离 Scene 中创建。
    _instance = _preview.InstantiatePrefabInScene(
        prefabAsset);

    _animator = _instance
        .GetComponentInChildren<Animator>(true);

    if (_animator == null)
    {
        message = "Prefab has no Animator.";
        UnloadCharacter();
        return false;
    }

    // 只修改克隆对象。
    _animator.runtimeAnimatorController = null;
    _animator.applyRootMotion = false;
    _animator.cullingMode =
        AnimatorCullingMode.AlwaysAnimate;
    _animator.enabled = true;
    _animator.Rebind();

    message = "Preview character loaded.";
    return true;
}
```

注意最重要的一行：

```csharp
_preview.InstantiatePrefabInScene(prefabAsset);
```

它是直接在预览环境中生成 Prefab 实例，而不是去修改用户在游戏场景中的角色。

这一接口在 Unity 的 `PreviewRenderUtility` 公开实现中存在，内部会使用指定 Preview Scene 实例化 Prefab。GitHub

### 四、不使用 Animator Controller，怎样播放真实动画？

我们需要一个最小的 PlayableGraph。

AnimationClip

RunForward / AttackHeavy

AnimationClipPlayable

接收绝对采样时间 t

AnimationPlayableOutput

绑定预览克隆体的 Animator

Skeleton Pose

SkinnedMeshRenderer 显示正确的角色姿态

核心实现：

```csharp

_graph = PlayableGraph.Create(
    "KineVance / Isolated Pose Preview");

_graph.SetTimeUpdateMode(
    DirectorUpdateMode.Manual);

_clipPlayable = AnimationClipPlayable.Create(
    _graph, clip);

// 不让 Clip 自动累加时间。
_clipPlayable.SetSpeed(0);

var output = AnimationPlayableOutput.Create(
    _graph, "Pose Output", _animator);

output.SetSourcePlayable(_clipPlayable);

_graph.Play();

// 采样某个指定时刻。
_clipPlayable.SetTime(clipSeconds);
_graph.Evaluate(0f);
```

Unity 6.6 的官方 Playables 文档也展示了暂停自动推进、使用 `SetTime()` 控制动画时间的方法。Unity Editor

这意味着编辑器不必依赖正常游戏帧循环。

假设用户把时间轴拖到 0.73：

* 编辑器取得 `ActionNormalizedTime = 0.73`。

* 根据 ClipRange 和未来的积分 TimeWarp 计算真实 Clip 时间。

* 调用 `SetTime()`。

* 调用 `Evaluate(0)`，取得目标骨骼姿态。

* 将角色渲染到编辑器窗口中。

用户继续拖回 0.15，也可以立即重新采样，而不用先把前面的 0.58 秒动画播放一遍。

这正是我们后续开发动画节点缩略图、逐帧调试和 ClipRange 编辑器的基础。

### 五、角色已经摆出姿态，如何把画面放进编辑器？

`PreviewRenderUtility` 带有专用 Camera、Lights 和预览 RenderTexture。

```csharp

public void Draw(Rect rect)
{
    if (!HasCharacter ||
        Event.current.type != EventType.Repaint)
        return;

    PositionCamera(rect.width / rect.height);

    _preview.BeginPreview(rect, GUIStyle.none);

    try
    {
        // true: 允许使用项目当前 SRP，例如 URP。
        _preview.Render(true, true);
    }
    finally
    {
        _preview.EndAndDrawPreview(rect);
    }
}
```

这样就完成了：

`Preview Scene → Camera → RenderTexture → EditorWindow`

而且无需额外建立一个游戏 Camera，也不必进入 Play Mode。

对于 KineVance 的节点预览，未来可以复用同一个服务，调用 `CaptureThumbnail(256,144)` 把姿态渲染为静态 `Texture2D`，再使用缓存显示到节点中。

正式方案不会为每个动画节点都创建独立的 PlayableGraph 长期播放。我们会使用少量预览工作实例进行按需生成，节点保存缓存图像即可。

### 六、资源释放必须成为基础模块的一部分

这部分非常重要。编辑器工具经常在关闭窗口、脚本重新编译、切换 Play Mode、替换角色时发生资源泄漏。

本模块明确采用以下释放顺序：

1

Destroy PlayableGraph

先解除对 Animator 的动画输出绑定

2

Destroy Preview Character

销毁预览角色克隆，不触碰原始 Prefab

3

PreviewRenderUtility.Cleanup()

释放隐藏 Scene、相机灯光与渲染资源

源码还包含 `IDisposable`、窗口 `OnDisable()`、程序集重载通知，以及 Play Mode 切换时的会话释放。

之所以需要如此严格，是因为 Unity 自身的 `PreviewRenderUtility` 实现也会检查是否忘记调用 `Cleanup()`，并对可能造成 Preview Scene 泄漏的情况输出错误。GitHub

另外，这次还添加了实际可在 Unity Editor 内执行的隔离验证入口：

`Tools → KineVance → Preview → Validate Selected Prefab`

检查预览对象是否在 Preview Scene 中、活动 Scene 是否被切换、源 Prefab 的 Dirty 状态是否变化，以及释放后克隆对象是否仍存在。

### 七、完整源码交付

KineVance Isolated Animation Preview 1.0

Unity 6.6 · 独立 Editor-only UPM Package

9 个文件 · 原创实现 · Session / Window / Diagnostics / 技术文档

下载完整 Unity 源码包

查看中文技术设计说明

查看安装步骤与验收清单

解压后，在 Unity 6.6 中通过 Package Manager 的 Add package from disk 选择 `package.json`，然后打开：

`Window → KineVance → Isolated Animation Preview`

可以选择角色 Prefab 和 AnimationClip，拖动归一化时间、设置非破坏性 ClipRange、播放和暂停预览、旋转与缩放相机，以及保存 512×512 的 PNG 姿态图像。

### 当前模块的验收状态

| 项目                      | 状态                  |
| ----------------------- | ------------------- |
| Unity 6.6 API 核对        | 已完成文档及参考实现核对        |
| 源码与程序集结构                | 已生成并做静态检查           |
| ZIP 完整性                 | 已验证                 |
| Preview Scene 隔离验证工具    | 已编写，待运行             |
| 实际 Unity 编译             | 未验证                 |
| Humanoid / Generic 角色预览 | 待 Unity 实测          |
| URP 材质渲染                | 待 Unity 实测          |
| 重复创建/销毁泄漏测试             | 待 Unity Profiler 实测 |

这次我将它视为准备进入正式开发流程的模块源码，不再把它写成一次性演示；但没有 Unity Editor 实测，就不能宣称它已经达到发布级稳定性。

### 八、它将怎样成为 KineVance 的长期基础设施？

未来扩展时，建议严格保留核心边界：

* `KVIsolatedPreviewSession`：负责角色、骨骼动画采样、相机与渲染。

* `KVAnimationPreviewWindow`：负责播放、交互与显示。

* `KVThumbnailService`：负责节点姿态图像的请求、队列与缓存。

* `KVTransitionPreview`：负责两个动作之间的 CrossFade、Inertialization 和姿态连续性实验。

* `KVAnimationBindingEditor`：负责 ClipRange、TimeWarp、BoneMask 和 FootContact 等动画配置。

这些都是同一套预览基础设施的不同使用者，不应分别复制一份角色实例化、PlayableGraph 创建和相机代码。

最核心的设计成果，不是生成了一张人物动作图片，而是把“角色的隔离实例化、指定时间姿态求值、预览渲染、资源销毁”封装成一个可复用的编辑器服务。

这将是 KineVance 后续制作动画缩略图节点、动作过渡实验室和商业级可视化编辑器时最基础、也最值得先完成实际验收的模块。

思考了 5m 10s

### KineVance 第十轮：性能、资源生命周期与商业插件工程化

基于你上传的 Animancer Pro 8.0.0 源码 · 目标 Unity 6.6

这一轮不再增加新的战斗功能，而是研究一个商业级动画插件必须回答的问题：

当角色反复播放动作、频繁打断、切换角色、加载场景、关闭预览窗口时，PlayableGraph 和动画状态究竟如何创建、复用和销毁？

前九轮讨论的是能力，这一轮讨论的是能否长期稳定运行。

### 一、源码确认的第一个重要设计：Graph 与 Animation State 的生命周期不同

Animancer v8.0 在 `AnimancerComponent.cs` 中采用了延迟初始化：第一次访问 `Graph` 等功能时，如果尚未创建有效 Graph，就进行初始化。

同时，它提供了五种组件禁用策略：

| 禁用策略     | 含义                  | 对资源的影响                |
| -------- | ------------------- | --------------------- |
| Stop     | 停止并重置动画播放           | Graph 仍保留             |
| Pause    | 暂停动画                | 保留状态和播放进度             |
| Continue | 即使组件禁用也不主动停止        | 仍需考虑 Animator 与对象的有效性 |
| Reset    | 停止动画并重置 Animator 姿态 | Graph 仍保留             |
| Destroy  | 销毁 Graph 和动画状态      | 下次需要重新创建              |

源码位置：`Runtime/AnimancerComponent.cs:100–119, 308–365, 370–380`。

这里的关键结论是：

停止播放动画，不等于释放动画图。

例如角色暂停、隐藏或者暂时退出战斗时，不一定要销毁整套动画状态。因为下次再创建 Clip Playable、Mixer 和骨骼绑定，都有初始化成本。

但如果角色被真正销毁，或者编辑器预览会话被关闭，就必须有明确的资源释放路径。

这会成为 KineVance 的第一项正式约束：

> Graph 的生命周期由明确的 Owner 管理；ActionData、动画 Binding 和任何单独的 ActionRuntime 都不能私自销毁整套 Graph。

### 二、Graph 有两种所有权，必须区分

源码 `AnimancerGraph.cs:648–678` 明确区分：

* `Destroy()`：销毁整个底层 PlayableGraph。

* `DestroyPlayables()`：只销毁 Animancer 自己构建的子图，保留由其他系统拥有的 PlayableGraph。

第二种方式特别适合与 Unity Animation Rigging 等系统集成。

对 KineVance，我建议进一步把它明确成两种模式。

Owned Graph

KineVance 创建整套 PlayableGraph

KineVance Graph

Layers / States / Jobs

Animator Output

销毁时释放整个 Graph

Borrowed Graph

其他系统提供 PlayableGraph

External Graph Owner

KineVance Subgraph

Other Playables

只释放自己拥有的节点与资源

Unity 官方也明确规定，创建者需要管理 PlayableGraph 的销毁，未正确销毁可能产生错误。Unity Editor

对你的架构而言，默认角色使用 `Owned Graph` 即可，但底层 Kernel 从第一版就应该允许 Borrowed Graph，否则后续集成 RigBuilder、特殊动画作业链或其他系统时，很可能需要侵入式重构。

这里有一条必须守住的边界：借用外部 Graph 时，我们只能释放自己的节点、输出和原生内存，不能误删其他系统的节点。

### 三、源码暴露的第二个关键问题：资源复用和状态复用不能混为一谈

Animancer 8.0 通过 `AnimancerStateDictionary.GetOrCreate()` 复用已有动画状态，也通过 `FadeGroup` 对象池复用淡入淡出所需的数据结构。

这两种复用解决的是不同问题：

* State 复用：避免反复创建同一动画的 Playable。

* FadeGroup 池化：减少频繁发起、取消动画过渡时的临时对象分配。

源码证据分别位于：

`Runtime/Core/AnimancerStateDictionary.cs:227–291`

`Runtime/Core/Fades/FadeGroup.cs:379–405, 685–725`

### 这对你的 ActionData 尤其重要

想象同一个 `Attack_A` Clip 被两个不同的 ActionData 使用：

| 配置            | ActionData A | ActionData B |
| ------------- | ------------ | ------------ |
| AnimationClip | Attack_A     | Attack_A     |
| ClipRange     | 0.0–0.8      | 0.2–1.0      |
| Duration      | 0.8s         | 0.6s         |
| RateCurve     | 先慢后快         | 匀速           |
| 事件            | 普通挥刀声        | 强化攻击特效       |

如果 KineVance 仅以 `AnimationClip` 为 Key 缓存整个播放配置，那么这两个动作可能互相污染。

如果每次播放都创建新的 Playable，则又失去了状态复用带来的收益。

因此我建议分成三层：

AnimationClip Asset

可以由多个 Action 共享的资源

AnimationPlan

ClipRange、TimeWarp、事件、过渡等已验证配置

PlaybackInstance

每次播放自己的时间、权重、事件游标和句柄世代

这里特别要注意：共享 AnimationPlan 不代表共享可变的播放时间和事件状态。

对于同一角色，普通移动动画状态可以长期复用；但同一个攻击动作如果在旧实例淡出期间再次播放，需要明确允许创建第二个播放实例，或者有意识地复用并重新起播。

它们不能凭 Key 相同就自动覆盖彼此。

这也是你之前关心的连续攻击、移动取消后摇和动画瞬闪的性能基础：我们既要避免频繁分配，又要保证旧姿态可以正确参与 FadeOut。

### 四、一个必须针对 Unity 6.6 处理的新问题：Domain Reload

Unity 6.6 新项目默认可以在进入 Play Mode 时不进行 Domain Reload。这意味着静态字段、单例缓存和事件订阅不会像传统开发流程那样自动清空。Unity Editor +1

这对 KineVance 的以下模块尤其重要：

* 全局 ThumbnailCache。

* FadeGroup Pool。

* 编辑器预览会话注册表。

* Graph 诊断注册表。

* 静态事件回调列表。

* Runtime 的全局配置及测试状态。

如果没有明确的重置协议，开发者连续进入、退出 Play Mode 后，就可能出现陈旧角色引用、重复回调、缓存污染和 Native 资源遗留。

Animancer 8.0 的 `AnimancerGraphCleanup.cs:21–89` 已经有 Editor Graph 注册表，并监听程序集重载与 Play Mode 状态变化；它甚至专门处理了从未激活的 GameObject 没有正常走到 `OnDestroy` 的资源泄漏风险。

这给我们的启发是：只实现 `MonoBehaviour.OnDestroy()` 不足以覆盖所有编辑器生命周期。

但还要注意，Animancer 8.0 的这些实现不能直接等同于已经针对 Unity 6.6 默认关闭 Domain Reload 的全部情况通过测试。KineVance 需要自己建立验证矩阵。

### 五、第三个重要发现：Animancer 默认不会让所有动画节点永久连接

源码位置：

`Runtime/Core/AnimancerGraph.cs:293–333`

Animancer 8.0 的 `KeepChildrenConnected` 默认是 `false`。

它的目的不是销毁不活动的动画状态，而是让不需要参与混合的 Playable 暂时退出当前图的连接关系。

这里要区分：

| 操作            | State 对象 | Playable  | 后续播放     |
| ------------- | -------- | --------- | -------- |
| Weight = 0    | 存在       | 可以仍然连接    | 只需重新设置权重 |
| Disconnect    | 存在       | 不参与当前混合连接 | 需要重新连接   |
| Destroy State | 销毁       | 对应节点被销毁   | 需要重新创建   |

这实际上存在两种不同的成本。

永久保持连接： 可以减少反复连接节点的操作，但图中保留更多连接关系，可能增加动画求值成本。

按需断开： 可以减少不活动节点参与求值的机会，但高频切换时会带来连接管理成本。

Animancer v8.0 的更新说明也明确提及，`KeepChildrenConnected` 默认改为 `false`，不再假设 Generic Rig 长期保留连接一定更快。kybernetik.com.au

### 对 KineVance，不应该过早选择唯一策略

动画状态连接规模估算器

角色数量

16

每个角色已缓存 Clip 状态

12

每个角色同时参与混合的状态

3

全部保持连接（估算）

### 192

状态连接数

按需连接（估算）

### 48

活动状态连接数

仅用于估算图连接规模，不是 CPU 开销或真实 Unity 内存测量。实际 Graph 还包含 Mixer、Layer、Job 等其他节点。

对你未来的 ARPG：

* 玩家和队伍角色可能频繁切换动作，缓存大量 Clip。

* 普通敌人可能长期只使用少数几个动画。

* Boss 可能拥有几十段攻击、多个动画层和特殊过渡。

它们不一定适合完全相同的缓存与连接策略。

所以 KineVance 可以保留连接策略的配置扩展点，但首版先选一个稳定默认值，等 Profile 结果出来后再开放高级调节。不要为了“高度可配置”提前给用户几十个底层开关。

### 六、第四个重要发现：FadeGroup 的池化与释放协议

Animancer 的 `FadeGroup` 在结束或取消时，并不是简单把对象放回对象池。

源码明确处理了旧 Fade 引用、相关节点关系和更新注册，然后再归还池。

`Runtime/Core/Fades/FadeGroup.cs:379–405, 688–725`

这对于你之前描述的快速连段和连续打断尤其重要。

例如：

```text
Attack A
    ↓ CrossFade
Attack B
    ↓ 立刻闪避取消
Dodge
    ↓ 落地后立即攻击
Attack C
```

整个过程中，可能存在多个尚未完全结束的 Fade 关系。

KineVance 必须知道哪些过渡已经失效，哪些旧姿态仍然可以贡献权重，哪些临时对象可以安全地复用。

一个很重要的规则是：

对象池只应该复用干净的容器，不应该复用上一次执行留下的引用和事件。

特别是你原项目的 `ActionData` 可能含有不同攻击事件和 MotionProfile；旧动画状态的回调绝不能在下一次攻击中继续操作已经失效的 ActionRuntime。

我建议在调试面板加入 `Active Fade Count`、`Cached State Count`、`Graph Node Count`、`Playback Generation` 等指标，便于直接观察这些情况。

### 七、KineVance 的性能基准应该怎样制定？

与其现在争论“比 Animancer 快多少”，不如设计可复现的实验。

| 实验      | 主要场景                      | 测量内容                              |
| ------- | ------------------------- | --------------------------------- |
| PERF-01 | 1 个角色，Idle/Walk/Run       | 基础动画求值开销                          |
| PERF-02 | 高频 Attack/Cancel/Dodge    | Fade 创建、缓存与 GC                    |
| PERF-03 | 8 个角色交替执行动作               | 角色状态与 Graph 生命周期                  |
| PERF-04 | 32–64 个敌人                 | CPU、Worker Thread、内存              |
| PERF-05 | 上半身覆盖与逐骨骼 Mask            | AvatarMask 与 Animation Job 成本     |
| PERF-06 | 同 Clip、多 AnimationBinding | 缓存隔离、状态冲突                         |
| PERF-07 | 重复 1000 次 Play/Stop       | 状态与对象池是否异常增长                      |
| PERF-08 | 100 个动画缩略图节点              | 缩略图缓存、GPU/Editor 开销               |
| PERF-09 | 反复打开关闭预览窗口                | Graph、Preview Scene 和 Native 资源泄漏 |

对于 Unity 6.6，可以使用 `ProfilerMarker` 对 KineVance 的关键阶段打点，并利用 `ProfilerRecorder` 记录性能数据。Unity 官方已有对应 API 和使用说明。Unity Editor +1

我建议把预热之后的热路径托管内存分配为 0 B/frame作为首批目标之一。

但这仅仅是开发目标，不是已经实现的性能结论。首次初始化、动态加载、编辑器缩略图生成和资产导入都可能正常产生分配，不能为了一个“零 GC”标签而妨碍合理的资源管理。

### 八、正式 UPM 插件结构

为了让 KineVance 真正独立销售，我建议先统一代码包，而不是随着功能增加不停建立新的独立工程。

```text
com.kinevance.animation/
│
├── Runtime/
│   ├── Kernel/
│   ├── Timing/
│   ├── Mixing/
│   ├── Layers/
│   ├── Transitions/
│   ├── Events/
│   └── Diagnostics/
│
├── Editor/
│   ├── Preview/
│   ├── Timeline/
│   ├── BoneMask/
│   ├── TransitionLab/
│   └── GraphAdapter/
│
├── Tests/
│   ├── Editor/
│   └── Runtime/
│
├── Samples~/
│   ├── BasicAnimation/
│   ├── LocomotionBlend/
│   ├── UpperBodyAttack/
│   └── FootstepMarkers/
│
└── Documentation~/
```

Unity 6.6 的 UPM 官方文档也采用 Runtime、Editor、Tests、Samples 和 Documentation 的分离结构，并通过 `.asmdef` 管理程序集依赖。Unity Editor +1

这里尤其强调：KineVance.Runtime 不依赖 KCC、ActionData、SkillRoute、CFG。

你自己的 ARPG 可以通过单独的 Adapter 将它们接进来。这样一个开发者没有战斗系统，只想用 KineVance 制作角色动画，也能正常安装和使用。

### 九、研究结束后的正式开发顺序

这一轮我建议把工作从“继续扩展能力”切换为“建立可测试的稳定 Kernel”。

* GraphOwner 与资源生命周期

    先做自有和外借 Graph，验证角色销毁、场景卸载、未激活对象以及重复 Dispose。

* AnimationPlan 与 PlaybackInstance 分离

    重点验证同一个 Clip 被多个 ActionData 使用，以及旧动作尚在淡出时新动作重复播放。

* 统一时间映射与事件调度

    接入之前已确定的积分归一化 TimeWarp、ClipRange、Advance 与 Seek 独立语义。

* Fade、Layer 与 Mask 的真实性能基线

    在 Unity 6.6 的目标设备上测量，而不是依赖纯静态推断。

* 把此前生成的 Preview Lab 和隔离预览模块纳入测试

    先验证真实编译、渲染、资源释放，再整合节点预览与动画事件编辑。

### 第十轮完整研究报告

KineVance · 第十轮源码深度评审

Graph Ownership / Animation State / Performance / UPM / Test Plan

约 23 KB · 包含 17 项源码定位、性能矩阵、资源释放协议与工程化验收方案

下载完整 Markdown 技术报告

### 十、十轮研究之后的阶段性结论

经过这些源码研究，我们已经可以把 KineVance 的技术路线划分成三个层次：

已经比较明确的： 独立 PlayableGraph 动画运行时、动画配置与动作逻辑分离、外部 ActionClock、ClipRange 与积分 TimeWarp、动画 Marker、可选 Root Motion、骨骼分层、独立预览服务和统一资源所有权。

需要通过 Unity 6.6 原型验证的： Inertialization、连续过渡姿态质量、逐骨骼 Job 性能、Marker 与手动时间推进的协同、Foot Phase Synchronization，以及完整的 Graph 生命周期。

仍然保持开放的： CFG 是否完全接管 SkillRoute 的流程推进、Graph Toolkit 6.6 与 6.7 的迁移方式、Foot IK 最终求值顺序，以及复杂 Root Motion/KCC 混合策略。

我建议接下来不再无限延长纯理论的源码研究。下一阶段应该正式进入 KineVance Kernel 0.1 的测试驱动开发，首先实现并验证 GraphOwner、AnimationPlan、PlaybackInstance 和最小动画过渡。

这样才能将这十轮获得的架构经验转化为真正可靠、可供后续功能持续扩展的代码基础。

本轮状态：Animancer v8.0.0 源码已重新提取并核对，Unity 6.6 官方文档已查证；完整报告已生成。未执行 Unity Editor、Player、Profiler 或自动化性能测试，因此没有编造性能结果。


