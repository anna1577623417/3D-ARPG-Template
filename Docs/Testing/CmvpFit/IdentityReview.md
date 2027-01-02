# P02 → P03 · 执行身份与退出验收草案

依据 [原件定位表](IdentitySources.csv) 回读 d59b6fb 的 ADS.zip。原件摘要按文件字节计算，片段按行号顺序拼接 LF 后计算。P00/P01 与正式字段尚待评审。这里列出已有实现与下一阶段必须提交的证据，不注册正式类型或调度器。

## 先区分哪些东西能共享

一个角色两次出拳可以复用相同 AD、ACD 和同一版只读计划。第二拳必须获得新执行身份。两名角色也能同时执行同一份 AD，即使各自的本地序号都是 1。角色回收再生成后，指向旧角色的延迟操作必须失效，即便槽位和本地序号都相同。

R39 第 27、47 行要求恢复执行链并区分证据等级。第 309～336 行给出 ActorId、ActorGeneration、Sequence 三元组候选。R41 第 348～356、398～434 行区分资源、实例和单次发生，明确要求补回联合实验细节。AD-02.6 第 1788、1795 行说明重启要换执行身份，退出原因不能从动画尾帧推断。R27 第 9～15 行保留用户修正，ADS 不在此另建 CFG 派生规则。

| 对象 | 现有证据 | 进入 P03 前必须说清 |
|---|---|---|
| AD / ACD | 草稿各自持有 StableId，AD 引用源，范围与速率编入快照 | 当前只对样例中的两份 AD 检查空值和完全相等，未覆盖库级重复、重命名和 GUID 恢复策略 |
| ActionRequest / Context | 角色入口接收 Clip 与配置，绑定器持有 Animator | 请求来源、Actor 与 Target 的生命周期、目标失效后的处理方式 |
| Scheduler / Instance | Player 记录活动编号，Binding 持有一个 ActionClock | 单角色仲裁与跨角色路由谁执行，何时验证对象代际，哪些资源归旧执行独占 |
| ActionClock | 本地 long 按绑定器递增，暂停时不累积进度 | 维持逻辑秒数单写，不能从 KV 动画结束、画面融合或速率推算动作结束 |
| Occurrence / Lease | Marker 游标和图清理各有局部保护 | 元素静态 ID 与单次发生分离，循环序号和实例域一起去重。释放权限须匹配原授予者 |

## 现有调用顺序

行号对应 [被测工程](https://github.com/anna1577623417/3D-ARPG-Template/tree/7fe2936261d2579fd385d0b2602628ab102c31c2/Assets/Arpg/Code/Runtime)。下列结论来自源码，实际运行范围另见开发记录。

1. CharacterActionPlayer.StartClip 154～169 在已有动作时拒绝第二次启动，调用 ActionKineVanceBinding.StartOrReplace。后者 47～101 先校验时长、素材、TimeMap、Marker 与 Animator，再处理图与时钟。只有绑定器直接入口支持替换。当前 Cancel 后再 Start 不提供跨资源原子提交。
2. ActionClock 36～104 负责 Start、Replace、TryAdvance 与终态快照。绑定器 105～121 先推进逻辑秒，按进度采样源时间，再取得本步跨过的标记。暂停返回同一时刻。角色入口 171～190 先交付本步标记，再进入完成清理。
3. CharacterActionPlayer 205～227 在回调中拒绝同 ID 嵌套推进。若首个标记触发取消或换主，未交付的旧标记停止。229～255 先撤掉活动编号，再释放终态并通知 Finished，最后检查回调是否已经启动后继，再决定停止或恢复移动。
4. 258～276 处理禁用和销毁。图可以晚于逻辑动作退场，不能据此延迟游戏事件的截止点。旧绑定还活着时禁用再启用，不能证明整个对象被回收重建后代际安全。

## 最小执行合同与反例

以下为待审验收输入。已有方法仅用于定位对照，不能直接升级为 P03 通过。Clock 为 ActionClockTests，其他未注明的方法位于 ClipPlaybackTests。

| 输入 | 必须观测的结果 | 现有对照或缺口 |
|---|---|---|
| 2 秒动作推进 0.5，暂停再推进 9，恢复后推进 5 | 暂停不变，末端精确夹取，重复完成与取消被拒绝 | Clock.Advance_PausesAndClampsExactlyAtCompletion |
| A 运行到 25% 时替换为 B，随后旧 ID 迟到 | A 仅取消一次，保持原进度，B 从零开始，A 不能再写入 | Clock.Replace_ReturnsOldAndNewSnapshotsAndRejectsStaleRequests，JL-08 |
| 替换时 B 无素材或时长非法 | 不先终止 A。保留 A 的时钟、权重、未消费事件与权限 | Clock.InvalidRequests_LeaveTheActiveSnapshotUnchanged 只覆盖时钟，JL-09 仍缺跨资源提交 |
| 两角色首个动作均为编号 1 | 修改甲时乙的姿态和时钟不变 | RuntimeBinding_WhenTwoActorsShareAnActionId_UpdatesOnlyTheTargetBinding |
| 甲槽位复用，旧代际消息携带与新动作相同序号 | 调度器拒绝旧消息，权限、姿态和新 ID 保持不变 | 无正式代际校验，不能仅按 long 分发 |
| 同帧跨过多标记，首条回调中取消并启动 B | 丢弃旧批次余项，B 起点不被重复推进 | BlendInterrupt_WhenMarkerCancels_DropsRemainderOfOldBatch |
| 最后标记与完成同一步，完成回调再开一拳 | 最后标记在前，终态一次，清理不能抢回新图 | RealAction_WhenPausedAndCompleted_PublishesFinalMarkerBeforeCompletion；RobotExpressiveTests.CharacterPlayer_WhenCompletionStartsNextPunch_DisableAndDestroyPublishOnce |
| 禁用、启用、旧句柄再推进 | 禁用立即解绑，后续帧图回收，新动作不变 | RuntimeBinding_WhenDisabled_ReleasesGraphAndRejectsPriorIdAfterEnable |
| 旧动作清理迟到，持有旧授权；新动作已获取同类授权 | 只释放旧所有者权限，重复清理无副作用 | JL-11 尚无 ADS Lease 级证据 |

验收证据至少记录源码 SHA、计划版本、角色身份与代际、执行序号、步序、动作秒、命令来源、回调进入及返回次序、退出原因、旧新所有者和清理前后状态。若发生拒绝，要能验证拒绝前后状态一致。现有测试没有记录的字段保持未知。

## 准入

AAM-06 的窗口跨度、AAM-07 的暂停恢复仅有对照。正式执行身份缺口、跨资源替换、角色代际与权限释放仍未签核。P02 范围与 Fit 规则维持 [候选决议](RangeDecision.md)，旧 punch/jab 仅有预览消费依据。未获得 P03 范围批准前，Move 29 只提交以上输入、断言和证据规格。

## 对齐 ADS-EV-01 的 16 项验收

使用 [原验收台账](../CmvpPhaseA/Acceptance.csv) 的 EV01-AC 编号。以下说明复验材料能回答哪些问题，以及还缺什么。正式签核状态仍以原台账为准。

| 编号 | 本批能核对的证据 | 仍未覆盖 |
|---|---|---|
| 01 | 两个动作共享一段素材，源区间和动作区间只展开一次 | 正式 AD、ACD 数据所有权签核 |
| 02 | 两份计划各自保留原裁剪，修改草稿不改变已发布快照 | 多角色同时执行同一正式资产 |
| 03 | 重载后重复 ID、断引用、原 GUID 和引用恢复 | 全库唯一性、复制及重命名 |
| 04 | 一个时钟分别跑两种时长，拒绝冲突时长 | 正式调度入口对时长的裁决 |
| 05 | 锁定时反复缩放时长，进度和轨道比例保持。解锁明确拒绝 | AD Studio 锁图标、解锁策略和人工验收 |
| 06 | 非恒速、停留区间、裁剪与源时间对照 | 正式曲线编辑和运行数据一致性 |
| 07 | 旧标记的终点顺序、取消后余项抑制 | ADS 单次发生身份与循环去重 |
| 08 | 临时计划接入 CharacterActionPlayer，比较旧新播放 | 正式 ADS 桥接和 Starter 人工观察 |
| 09 | 旧时钟完成、暂停、取消、替换与迟到请求 | 结束原因和权限释放的跨系统一致性 |
| 10 | 两个旧绑定器可有相同本地 ID | 角色回收后的代际隔离 |
| 11 | 临时 SO 保存、卸载、重载、损坏再修复 | 正式编辑器操作和人工复核 |
| 12 | 无 Undo / Redo 用例 | 编辑命令、撤销重做和重新打开 |
| 13 | 编译候选数据前校验区间、非法速率与无效引用 | 正式版本演进和错误定位体验 |
| 14 | Git 隔离导出及布局检查 | 正式构建中排除 Sandbox 的证明 |
| 15 | 未执行独立 Player | 后续有打包需求时再验收 |
| 16 | 旧图数量、停止后下一帧、重复运行 | 正式执行资源与 Player 长时验证 |

对照用例只能证明它实际执行的分支。举例说，两个绑定器测试覆盖局部隔离，不能证明同一槽位复用后的旧消息会被拒绝。QuickJab 为旧裁剪故障样本，不加入 Starter 动作库。
