---
uid: "KV-N-0024"
book: "KineVance"
chapter_no: "05.01"
order: 190
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "NodeGraphProcessor vs GTK"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_第九轮_CFG协同与编辑器预览架构评审.md"
source_ids:
  - "KV-QA-018"
  - "KV-QA-019"
previous: "01_Book/04_战斗动作协作/04-03_AnimationMarker脚步音效与混合去重"
next: "01_Book/05_编辑器与可视化/05-02_隔离PreviewScene手动采样与资源释放"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 05.01 · 编辑器技术路线：UI Toolkit 与节点图

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]] · [[80_Conversation/TurnFiles/KV-QA-019|KV-QA-019]]

## 问题、结论与技术逻辑

旧 NodeGraphProcessor 的编辑体验不佳，主要警示我们不能把所有数据都塞进节点端口和 Inspector。KineVance 的节点图应该突出动作缩略图、名称、过渡条件与关系，具体 ClipRange/TimeWarp/Mask 由统一属性区和 Timeline 编辑。

目标最低版本 Unity 6.6，优先使用 UI Toolkit 实现稳定的主工作区、时间轴和预览，Graph Toolkit 作为图的编辑前端候选。6.7 更高级 NodeView 自定义能力可以在未来通过 Editor Adapter 适配，Runtime 不依赖 GraphView/Graph Toolkit。

不要先做完整 Graph 才有角色动画预览。必须先建立可独立工作的角色 Preview Session，后续缩略图节点、过渡实验室和 ActionData 编辑器都复用它。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 3. Animancer 8.0 编辑器源码定位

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

#### 3.1 一个易被误解的差异

Animancer 8.0 既使用从 `SceneView` 派生的 Transition Preview Window，也使用 `PreviewRenderUtility` 形式的局部预览，不能将两者混成同一种渲染路径。

#### 3.2 从它的静态实现推导的改进方向

KineVance 预览器不要仅让 `CurrentTime` 触发对 From/To 的重建，否则历史依赖型状态（Inertialization、Foot Lock、含运动事件的 MotionProfile）在从时间滑块随机跳转时可能与顺序执行不同。

必须区分：
1. **PoseSeek**：定位并显示某个时间点，不执行 Gameplay/Physics/VFX 副作用；可使用 ClipSetTime + Evaluate(0) 或优化缓存。
2. **Simulation**：从已知初态逐帧推进 ActionClock、KCC、动画 Graph、事件和历史姿态，必要时支持检查点快照。
3. **TransitionComparison**：同屏或分屏对比 HardCut/CrossFade/Inertialization，记录骨骼位置、角速度和滑步误差。

## 工程验证与开放问题


- **待验收**：验收：100 个节点滚动拖拽流畅，Undo/Redo、复制粘贴和重新打开窗口后布局正确。

- **开放问题**：Graph Toolkit 6.6 具体可用扩展 API 仍需 Unity 6.6 工程验证。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 本章关联的专题与插播

- [[02_Sidebars/S-006_NodeGraphProcessor与GTK的选型|S-006 · NodeGraphProcessor与GTK的选型]]

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_第九轮_CFG协同与编辑器预览架构评审|KineVance_第九轮_CFG协同与编辑器预览架构评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-018|KV-QA-018]] · [[80_Conversation/TurnFiles/KV-QA-019|KV-QA-019]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/04_战斗动作协作/04-03_AnimationMarker脚步音效与混合去重|04.03 · Animation Marker、脚步音效与混合去重]]
　·　
下一章：[[01_Book/05_编辑器与可视化/05-02_隔离PreviewScene手动采样与资源释放|05.02 · 隔离 Preview Scene、手动采样与资源释放]]

