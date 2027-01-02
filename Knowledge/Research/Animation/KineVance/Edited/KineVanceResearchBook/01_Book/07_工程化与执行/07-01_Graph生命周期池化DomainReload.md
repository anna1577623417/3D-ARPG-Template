---
uid: "KV-N-0014"
book: "KineVance"
chapter_no: "07.01"
order: 250
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "第十轮生命周期"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/KineVance_第十轮_源码生命周期性能商品化与验收方案.md"
source_ids:
  - "KV-QA-003"
previous: "01_Book/06_MotionMatching高级算法/06-02_MM特征烘焙搜索与AI施工路线"
next: "01_Book/07_工程化与执行/07-02_性能验证UPM产品化与源码许可"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 07.01 · Graph 生命周期、池化、Domain Reload

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]]

## 问题、结论与技术逻辑

GraphOwner 可以在首次播放时延迟初始化；Stop、Pause、Reset、Destroy 要有不同资源语义。角色销毁、未激活 GameObject、场景卸载和编辑器程序集重载不能只靠一个 OnDestroy 回调覆盖。

FadeGroup 等可池化对象在归还之前必须清除订阅、节点引用和更新列表注册；否则连续 Attack→Dodge→Attack 中可能由旧事件游标操作新动作。GraphState 的缓存和 PlaybackInstance 的临时数据分离，才能同时提高性能与可靠性。

Domain Reload 配置变化可能保留静态注册表、预览缓存和事件订阅。商业级插件应有静态生命周期清理入口和完整的 EditMode/PlayMode 测试，而不是靠开发者每次重启 Unity 清理状态。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 四层生命周期：避免“复用”成为状态串扰

#### 2.1 Clip Asset（共享）
- `AnimationClip` 是 Unity 资产，多个角色/Action 可引用。
- 不把可变播放速度、当前时间、当前事件回调写回到 Asset 上。

#### 2.2 AnimationPlan（不可变/可缓存）
- 表达从独立 `AnimationBinding` 编译得到的 ClipRange、TimeWarp 解析积分、Marker 数据、过渡默认值。
- **共享键不是 Clip 本身**，至少还需要 Binding 标识 + 内容版本/哈希 + 适用 Rig 约束。
- 修改 Editor 字段时将旧 Plan 置为过期；正在运行的实例如何切换 Plan 需明确契约（通常下一次播放生效）。

#### 2.3 Graph State / Playable（按角色或 Graph 作用域）
- 同一角色上可缓存常见 Idle/Walk/Run State。
- **同 Clip 两个并行实例**（旧技能在淡出，新技能已重新起播）必须有允许同时存在的策略；强制共享一个时间字段会覆盖旧姿态。
- `OnePerBindingSlot`、`ReuseIfIdle`、`AllocateSecondaryForOverlap` 三种复用策略由编译器/调度层选择，而不是新增一个“按每次攻击创建完整 Graph”模式。
- 角色 A 与角色 B 的 PlayableState 不能共享内部时间或 Graph 节点，尽管两者可引用同一个静态 Plan。

#### 2.4 PlaybackInstance（每次执行）
- 含 `HandleId + Generation`、ActionClock 输入、事件游标、是否已经完成、Fade 状态。
- 运行时播放实例的结束与 GraphState 的销毁不是一回事。
- 不把 Combat ExecutionId 错认为 KineVance GraphState ID；前者仅在外部适配层绑定。

#### 2.5 反例
- 共享 Clip→共享整个运行时 State，ActionA 淡出尚未完成时 ActionB 从 0 开始，旧状态被抢时间。
- 在播放请求里每次添加 UnityEvent/委托却不移除，导致第二次攻击回调两次。
- 将完整 AnimationBinding 可变类作为缓存值，编辑器修改配置后已有实例值不一致。


### 3. Owned Graph / Borrowed Graph 与稳定关闭

#### 3.1 资源所有权图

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

#### 3.2 生命周期状态机 [D]

`Uninitialized → Ready → Suspended → Ready → Disposed`

- `Ready` 之后可以 Play/Seek。
- `Suspended` 保留必要缓存，暂停评估并明确回调策略。
- `Disposed` 不可再使用，重复 Dispose 幂等。
- 如果 Owner 是可重新启用的 Unity 组件，下一次激活可创建新的 Session；使用新 Generation 使旧句柄失效。

#### 3.3 清理顺序 [D/T]

1. 标记关闭并拒绝新 Play 请求；使所有活动 `PlaybackHandle` 失效。
2. 禁止后续 Marker 侧效，解除更新调度和事件桥接。
3. 在安全的图求值边界停止/解除 Playable 连接。
4. 若自有 Graph，则 `Graph.Destroy()`；若借用 Graph，只释放自己可追踪的子图和输出。
5. `NativeArray` 等持久资源确认没有运行中的 Job 再 Dispose；强制等待/依赖链具体做法需 Unity Job 实测。
6. Editor Preview 最后释放克隆 Prefab、Texture 和 PreviewRenderUtility；可先断开 Graph 再销毁模型。
7. 更新实例计数器，验证没有泄漏，不将 C# Finalizer 作为正常清理机制。

**危险案例**：如果外部 Graph 已经被其他系统 Destroy，但我们的子对象仍持有 NativeArray，需确保 Dispose 容器仍被执行；不能仅依赖 `graph.IsValid()` 决定是否释放全部 C# / Native 资源。

## 工程验证与开放问题


- **待验收**：验收：1000 次 Play/Stop，重复 Scene/PlayMode 循环，所有 Graphic/Native/managed 状态数量回到合理基线。

- **开放问题**：正式上线前应在真实目标 Unity 版本、Mono 与 IL2CPP 平台测量。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/KineVance_第十轮_源码生命周期性能商品化与验收方案|KineVance_第十轮_源码生命周期性能商品化与验收方案.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-003|KV-QA-003]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/06_MotionMatching高级算法/06-02_MM特征烘焙搜索与AI施工路线|06.02 · MM 特征烘焙、搜索与 AI 施工路线]]
　·　
下一章：[[01_Book/07_工程化与执行/07-02_性能验证UPM产品化与源码许可|07.02 · 性能验证、UPM 产品化与源码许可]]

