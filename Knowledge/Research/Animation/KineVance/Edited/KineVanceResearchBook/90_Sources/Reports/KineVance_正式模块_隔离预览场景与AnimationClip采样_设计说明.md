# KineVance · 独立 Preview Scene 与 AnimationClip 预览正式模块设计

**目标版本：Unity 6.6**  
**模块：KineVance.Preview.Editor**  
**性质：生产级职责与生命周期设计，待 Unity Editor 编译/实际渲染验收**  
**源码包：`KineVance_IsolatedPreview_Unity6.6_Source_1.0.zip`**

## 1. 动机

为了把 ActionData/AnimationBinding 的 ClipRange、速率曲线、BoneMask、姿态过渡和 FootContact 等概念用可视化方式表达，我们需要在 **不进入 Play Mode、不修改正式 Scene、不要求存在 CFG/MP/KCC** 的情况下生成一个角色姿态，能够：

1. 选择角色 Prefab、AnimationClip；
2. 采样任意 Clip 片段时间；
3. 从特定相机角度渲染真实骨骼姿态，生成 RenderTexture；
4. 显示于 Inspector/EditorWindow/Graph 节点缩略图；
5. 清理模型克隆、PlayableGraph 和渲染资源；
6. 保持外部 Gameplay ActionClock 与动画插件解耦。

## 2. 两种 Unity Preview Scene 路径

**显式场景**：`EditorSceneManager.NewPreviewScene()` → `PrefabUtility.InstantiatePrefab(prefab, scene)` → 自建相机/灯光/渲染管理 → `ClosePreviewScene()`。适合需要完整编辑场景交互的特殊工具。

**封装预览渲染器（本次最终选用）**：创建 `PreviewRenderUtility` → `InstantiatePrefabInScene()` → `BeginPreview()`/`Render(true,true)`/`EndPreview()` → `Cleanup()`。Unity C# Reference 显示 `PreviewRenderUtility` 内部就是基于 `NewPreviewScene()` 创建 `PreviewScene`，我们应避免重复创建第二个 Preview Scene。

官方/公开依据：
- https://docs.unity.com/zh-cn/engine/6000.6/script-reference/unityeditor/scenemanagement/editorscenemanager/newpreviewscene
- https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Inspector/PreviewRenderUtility.cs

## 3. 资源所有权

```text
KVIsolatedPreviewWindow (Editor)
  └── owns KVIsolatedPreviewSession : IDisposable
        ├── owns PreviewRenderUtility
        │     ├── owns PreviewScene (hidden, Editor-only)
        │     ├── owns Preview Camera
        │     ├── owns 2 Preview Lights
        │     └── owns RenderTexture
        ├── owns Prefab clone (within PreviewScene)
        │     └── owns Animator instance
        └── owns PlayableGraph
              ├── AnimationClipPlayable
              └── AnimationPlayableOutput → clone Animator
```

本模块**不**管理实际游戏角色实例、玩家 FSM、Root Motion/KCC 位移、技能事件和 Message Bus。也不应该持有外部 Scene 的引用以进行隐式修改。

在模型替换、窗口关闭或 Domain Reload 时按顺序清理：**PlayableGraph → Prefab Clone → PreviewRenderUtility**。这里顺序不是形式上的：Graph Output 绑定在克隆 Animator 上，先销毁对象再销毁 Graph 更可能产生错误或无效引用。

## 4. 预览角色必须直接进入 Preview Scene

```csharp
var preview = new PreviewRenderUtility();
var clone = preview.InstantiatePrefabInScene(prefabAsset);
var animator = clone.GetComponentInChildren<Animator>(true);
```

不推荐 `Object.Instantiate(prefab)` 后才调用 `preview.AddSingleGO(clone)`：在移动到 Preview Scene 之前，克隆可能已经运行其 Awake/ExecuteAlways 逻辑并短暂进入其他场景。`InstantiatePrefabInScene` 用明确的场景目标减小这一问题（但不屏蔽脚本副作用）。

原资产不可直接移动到 Preview Scene。只有克隆允许在预览时被调整 `Animator.runtimeAnimatorController`、`applyRootMotion`、Transform 和骨骼姿态。

**安全事实**：预览场景并非完整沙箱。`[ExecuteAlways]` 组件、第三方编辑器脚本和原生 AnimationEvents 可能产生编辑器副作用，精简视觉 Prefab 才是可靠的插件使用契约。不应宣称 Unity 自动禁止这些回调。

## 5. PlayableGraph 如何精准采样指定姿态

```csharp
_graph = PlayableGraph.Create("KineVance / Isolated Pose Preview");
_graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
_clipPlayable = AnimationClipPlayable.Create(_graph, clip);
_clipPlayable.SetSpeed(0);  // 关闭自动时钟推进
var output = AnimationPlayableOutput.Create(_graph, "Pose Output", previewAnimator);
output.SetSourcePlayable(_clipPlayable);
_graph.Play();

// 用户拖动时间轴时（纯姿态 Seek）：
_clipPlayable.SetTime(clipSeconds);
_graph.Evaluate(0f);
```

`clipSeconds` 不需要直接等于 `Action01 * clip.length`。例如：

```text
Action01 = 0.35
ClipRange = [0.2, 0.9]
TimeWarp(Action01) = 0.31
clip01 = 0.2 + (0.9 - 0.2) * 0.31
clipSeconds = clip01 * clip.length
```

这种设计让预览器完全无需了解动作持续时间、攻速、Flash、KCC。未来的积分归一化曲线 `F(u)` 只需要作为纯函数替换线性插值即可。

运行时连续播放与编辑器 Seek **必须分离**：Seek 是无意图跳到任意姿态，不负责补发跨越事件；Runtime Advance 需要独立实现事件区间跨越、循环、倒放及防重入逻辑。不要因 Graph Evaluate(0) 就假定对所有 Unity 原生 AnimationEvents 都绝对没有回调。

## 6. 摄像机和渲染输出

使用包围盒 `Renderer.bounds` 对模型自动取景，根据包围盒半径、摄像机垂直/水平 FOV 和显示区域宽高计算合适距离。摄像机在用户拖动下 Orbit，滚轮 Zoom。摄像机位置根据包围盒中心自动计算，**不要每帧自动缩放包围盒**，否则大幅攻击动作会导致镜头抖动。

```csharp
_preview.BeginPreview(rect, GUIStyle.none);
try
{
    _preview.Render(true, true); // allowScriptableRenderPipeline = true
}
finally
{
    _preview.EndAndDrawPreview(rect);
}
```

`EndPreview()` 返回渲染目标，可以在调用者明确需要缩略图时使用 `ReadPixels` 复制到 `Texture2D`，然后由调用者释放。这张 `Texture2D` 适合赋给图节点 `Image` 控件；对 50~100 个节点应使用按需生成与 LRU 缓存，不应建立 50~100 套实时预览 Graph。

## 7. 为什么不能把所有东西都放在 EditorWindow

`KVIsolatedPreviewWindow` 只负责：
- 用户选择 Prefab/Clip/Range；
- 编辑器更新定时器（播放/暂停）；
- 将拖动时间轴映射到 `SeekNormalized`；
- 相机输入；
- UI 绘制和调用 `Draw`；
- 清理会话。

`KVIsolatedPreviewSession` 才负责所有 Unity 底层资源。这是未来把该系统接到 UI Toolkit、Graph Toolkit 6.7、Action Timeline、NodePreview、Animation Preview 视图中时，最有价值的设计决定。

## 8. 与 Animancer Pro v8 的研究关系

这套架构借鉴的是功能层面的成熟思路：
- 3D SceneView 独立 Preview 和较轻量的 PreviewRenderUtility 都有价值；
- `TransitionPreviewWindow.Scene.cs` 使用独立 Preview Scene；
- `AnimancerPreviewRenderer.cs` 使用 PreviewRenderUtility；
- `TransitionPreviewPlayer.cs` 通过手动时间求值进行预览。

KineVance 实现使用 Unity 公共 API 独立写成，**未直接复制或分发 Animancer 商业源码**。

## 9. 验收标准（一定要在 Unity 6.6 真实运行）

- [ ] 在 URP 和 Built-in 下均能编译并显示角色材质；
- [ ] 从 Project 指定 Prefab 后，`IsPreviewSceneObject(previewClone)` 为 `true`；
- [ ] 当前激活场景和 Hierarchy 不受更改；
- [ ] 对 Humanoid/Generic 正确匹配 Clip，采样 0、0.5、1；
- [ ] Clip Range 非破坏性有效；
- [ ] 拖动时间轴不触发外部 Gameplay（需用有脚本的 Prefab 额外验证）；
- [ ] 角色在屏幕外不会因自动包围盒导致镜头乱跳；
- [ ] 拍摄 PNG 512x512 有效；
- [ ] 每次替换模型、Clip 和重载程序集都能释放前一个 Graph；
- [ ] 连续打开关闭窗口 50 次，Editor Profiler 中无持续增长的 Preview Scenes/Graph/RenderTextures。

当前交付**没有 Unity 6.6 Editor 现场编译条件**，因此上述运行测试全部是待执行验收项。已完成源码生成、文件结构检查、Unity API 官方/参考实现比对、ZIP 完整性校验，不应把这些静态检查误称为运行验收。

## 10. 商业化后续

第一步通过本模块建立可独立复用的预览会话服务；第二步提供缩略图请求队列和 LRU；第三步连接 `ClipMarkerTrack` 与 FootContact 编辑、TimeWarp 的 `F(u)`；第四步接入过渡预览，支持 From/To 双动画以及 Inertialization；最后再通过 Graph Toolkit NodeView 适配节点卡片。尽量不让 EditWindow、CFG 和 PreviewSession 互相依赖。
