# CMVP · Move 61～70 动作裁剪与预览一致性

2027-01-02 UTC · [实验、原文定位与复验](../Testing/CmvpFit/Timing.md) · [脱敏证据 ZIP](../Testing/CmvpFit/TimingEvidence.zip) · [上批交接](CMVP-Duration.md)

被测主线 7fe2936261d2579fd385d0b2602628ab102c31c2。本批脚手架 1a55de80033864f04e1cc5536ebd71edda978478。Unity 6000.7.0b11，.NET SDK 8.0.416。脚手架只注入 Git 导出的临时工程。未修改正式资产、运行时和验收状态。

## 评审边界

[Features.csv](../Testing/CmvpPhaseA/Features.csv) 有 14/16 条 AAM 对照路径。AAM-15、16 在基线中仍缺正式编辑事务和独立复核。本批实验补充候选证据，不将原表状态改写为通过。[Acceptance.csv](../Testing/CmvpPhaseA/Acceptance.csv) 则是另一套统计，84 条中 EV01 有 16 条具名标准，仍无正式签核。下列编号只标注与 EV01 的相关性。

| 关联条目 | 自动化能回答的问题 | 仍缺的证据 |
|---|---|---|
| AC01～06 | 两份草稿共源，素材范围和动作秒分离，Fit、曲线和轨道定位 | 正式字段归属、全库 ID 与锁定交互 |
| AC07 | 本组主动预览不走事件调度 | 正式事件跨越、去重、拖动静默 |
| AC08～10 | 角色入口、KV 输出、同代旧编号、两个实例 | 跨代际身份、外部打断原因、人工观感 |
| AC11～13 | 组合编辑、Undo、保存重开、错误恢复 | 正式窗口、生产编译入口及人工复核 |
| AC14～16 | 一次性导出隔离、图释放 | 产品程序集隔离、独立 Player。本阶段不打包 |

## 本次回归

- 基线布局 171 个资产文件无违规。编译退出 0，EditMode 67/67、PlayMode 189/189，路线 3 项属于 PlayMode 子集。脚手架 1/1。独立 .NET 36/36 含主线 30 项，另有 Roslyn 编译检查。TagManager.asset 第 41 行仍有解析诊断，详见 Compile-excerpt.log，不宣称工程设置无误。
- Fit 10/10、2/2，Author 2/2、1/1，均为 EditMode 在前。Author 记录 7 个观测。范围历史对照包含旧 QuickJab，仅复核既有资源，没有将它恢复为推荐出拳。
- 采集开关 40 对，每组 5 次启动，关闭和开启总耗时的 P95 为 35.8324 和 39.5954 ms。23/40 对开启后更慢，配对差中位数 +0.7919 ms。本轮未触发既有复核线，跨批波动仍大，不能当作游戏帧时间。
- 执行身份初测 6/6。在临时工程撤掉一处旧主清理保护，CompletionPreservesSuccessor 命中 lost-successor-output，退出 2。逐字节比对还原后再测 6/6，退出 0。此项证明能抓到旧主夺回输出，不覆盖角色回收后代际校验。
- Draft 回归 EditMode 2/2、PlayMode 1/1，原预览和播放 65 点互差为 0。新增 Timing EditMode 3/3、PlayMode 1/1，退出均为 0。主线与注入实验分列，不将复跑及故障注入计入主线用例数。

## 本批落位

| Move | 已完成的事 | 复核位置 |
|---|---|---|
| 61 | 按原件与台账区分自动化、待评审和人工验收。6 组台账篡改被拒绝 | source-audit.log、links.log、scope.log |
| 62 | Inspect 同次报告重复 ID、缺源、非法速率、非法时长和反向区间 | TimingEditMode.xml 的 ReportAllFieldsAndRecoverLostSource |
| 63 | 拒绝选中同一对象或无效同源对照。交换选中目标后原动作保持不变 | SelectOnlyOneTargetAndRejectInvalidSibling |
| 64 | SetTiming 预编译副本，再一次写入时长、区间首尾。无效输入保留原值 | CmvpDraftEditor.cs、CommitUndoRedoAndScrub |
| 65 | 一次撤销恢复三个字段，非法编辑不占重做栈。重做、保存、卸载、重载后计划正确 | TimingEditMode.xml |
| 66 | Locate 将轨道 25% 定位至动作 0.5 秒、源 0.390625 秒，实测节点高度 0.78125 | Sequence.csv 第 16 步 |
| 67 | 乱序查看 65 点并重访 3 点。与从头播放同点的最大局部高度差为 0，重复查看最大差为 0 | Scrub.csv、Sequence.csv、verified-timing.json |
| 68 | 甲持续播放。乙取消、回移、重启，旧编号推进及取消被拒绝。乙正常结束后再回移，图数恢复 | TimingPlayMode.xml 的 SequentialPlaybackAndIndependentRestart |
| 69 | 源引用置空后保存重开，修复再加载并编译通过。检查器另拒绝对实测记录副本做的缺样、重排、重复漂移及两路同错 | TimingEditMode.xml、timing-replay-controls.log |
| 70 | 证据包解压复验，文件和脚本共 102 条 SHA-256 校验通过。临时登录目录已清除 | SHA256SUMS、scripts.sha256、各阶段 status.tsv |

实测对象为 Unity 测试片段的节点曲线和角色播放组件。尚未实测 AD Studio 交互拖动、Starter 全身观感或正式 ADS 发布流程。复核采样一致性不能推导出所有骨骼都正确。未生成视频。

## 下一批 Move 71～80

建议 GPT-6.3 Astra / High。正式写入权或跨代际路由有争议时使用 XHigh 复核。当前样例已能验证时间映射，下一批转向一次动作从请求到退出的完整路径。先读 [身份决议草案](../Testing/CmvpFit/IdentityReview.md) 和原件索引。未批准的 P00/P01、字段与 P03 仍按待审处理，仅在隔离副本走已有公开入口。若某一步缺少正式 API，记录缺口并保留可复现的反例。

| Move | 预期可检查的结果 |
|---|---|
| 71 | 按用户原问和后续修订核对开始、运行、退出所需最少字段，列出决定人和批准范围 |
| 72 | 对照同一角色入口，标出请求、时钟、KV 和移动恢复的实际调用者与数据流 |
| 73 | 从两份同源动作选一份启动，记录实际持有的计划与执行编号 |
| 74 | 第二个请求在运行中到达，核对拒绝或替换发生在哪一层 |
| 75 | 暂停后恢复推进，检查逻辑秒、姿态和执行归属 |
| 76 | 自然结束后回移，核对最后姿态、通知次数和下一帧图状态 |
| 77 | 主动取消与外部打断分列，避免用取消冒充完整打断语义 |
| 78 | 退出回调立即启动后继，旧主不能回收后继输出 |
| 79 | 双角色与回收再用时重放迟到请求，分清同代保护与跨代缺口 |
| 80 | 汇总一次完整动作的状态记录、正式接线差距、回归和评审建议 |

不扩展 CFG、正式事件轨道、MM 或游戏打包。自动修复上限两轮、120 分钟墙钟、300 分钟 runner，先到即停。
