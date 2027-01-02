---
uid: "KV-N-0013"
book: "KineVance"
chapter_no: "05.02"
order: 200
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第九轮 Preview"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_正式模块_隔离预览场景与AnimationClip采样_设计说明.md"
source_ids:
  - "KV-QA-020"
previous: "01_Book/05_编辑器与可视化/05-01_编辑器技术路线UIToolkit与节点图"
next: "01_Book/05_编辑器与可视化/05-03_动作缩略图节点与事件轨道UX"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 05.02 · 隔离 Preview Scene、手动采样与资源释放

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-020|KV-QA-020]]

## 问题、结论与技术逻辑

动画预览不得将临时角色插入用户正在编辑的游戏 Scene。`PreviewRenderUtility` 内部拥有隔离预览 Scene、Camera、Lights 和 RenderTexture；对于 KV 的 Editor 预览核心，不应另外无谓创建第二个 `NewPreviewScene()`。

预览角色要直接实例化到隐藏 Scene。给其 Animator 配置 PlayableGraph：`AnimationClipPlayable → AnimationPlayableOutput(Animator)`，设 Graph 手动更新，指定 Clip 采样时间后 `Evaluate(0)`，再用独立相机渲染到窗口。

必须明确 `Dispose`/`Cleanup` 顺序：先释放 PlayableGraph，再删除角色克隆，最后释放 PreviewRenderUtility。Prefab 里 `ExecuteAlways` 脚本和原生 Animation Events 仍可能有编辑器副作用，Preview Scene **不是**安全执行沙箱。应提供只包含视觉构件的专用 Prefab 或副作用检查。

### 选择能复现问题的预览模式

**Analysis**　随机 Seek 适合核对某帧、截取节点缩略图和对齐事件轨道。需要重现中断、脚锁或经过若干帧才出现的问题时，从同一初态按真实更新顺序走完整段，保留事件和姿态历史再比较。[[01_Book/05_编辑器与可视化/05-03_动作缩略图节点与事件轨道UX|05.03]] 与 [[01_Book/05_编辑器与可视化/05-04_AnimationTransitionLab与图预览调试|05.04]] 因此共用预览会话但有不同驱动方式。对于含 `ExecuteAlways` 的预制体，隐藏 Scene 自身没有拦截脚本副作用的能力，清理验证仍需针对资源和对象单独观察。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 4. 预览角色必须直接进入 Preview Scene

```csharp
var preview = new PreviewRenderUtility();
var clone = preview.InstantiatePrefabInScene(prefabAsset);
var animator = clone.GetComponentInChildren<Animator>(true);
```

不推荐 `Object.Instantiate(prefab)` 后才调用 `preview.AddSingleGO(clone)`：在移动到 Preview Scene 之前，克隆可能已经运行其 Awake/ExecuteAlways 逻辑并短暂进入其他场景。`InstantiatePrefabInScene` 用明确的场景目标减小这一问题（但不屏蔽脚本副作用）。

原资产不可直接移动到 Preview Scene。只有克隆允许在预览时被调整 `Animator.runtimeAnimatorController`、`applyRootMotion`、Transform 和骨骼姿态。

**安全事实**：预览场景并非完整沙箱。`[ExecuteAlways]` 组件、第三方编辑器脚本和原生 AnimationEvents 可能产生编辑器副作用，精简视觉 Prefab 才是可靠的插件使用契约。不应宣称 Unity 自动禁止这些回调。


### 7. 为什么不能把所有东西都放在 EditorWindow

`KVIsolatedPreviewWindow` 只负责：
- 用户选择 Prefab/Clip/Range；
- 编辑器更新定时器（播放/暂停）；
- 将拖动时间轴映射到 `SeekNormalized`；
- 相机输入；
- UI 绘制和调用 `Draw`；
- 清理会话。

`KVIsolatedPreviewSession` 才负责所有 Unity 底层资源。这是未来把该系统接到 UI Toolkit、Graph Toolkit 6.7、Action Timeline、NodePreview、Animation Preview 视图中时，最有价值的设计决定。

## 工程验证与开放问题


- **待验收**：验收：源场景 Hierarchy/Dirty 状态不变；反复开关窗口与 Domain Reload 无泄漏，URP/Humanoid/Generic 均实测。

- **开放问题**：本包的实验源码未经过 Unity 6.6 编译验收，不能直接宣称可上线。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-009_UnityPreviewScene不是脚本沙箱|S-009 · UnityPreviewScene不是脚本沙箱]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_正式模块_隔离预览场景与AnimationClip采样_设计说明|KineVance_正式模块_隔离预览场景与AnimationClip采样_设计说明.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-020|KV-QA-020]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/05_编辑器与可视化/05-01_编辑器技术路线UIToolkit与节点图|05.01 · 编辑器技术路线：UI Toolkit 与节点图]]
　·　
下一章：[[01_Book/05_编辑器与可视化/05-03_动作缩略图节点与事件轨道UX|05.03 · 动作缩略图节点与事件轨道 UX]]

