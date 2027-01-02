# CMVP Phase A · ADS 工程验收与脚手架

**本批交付的是可复跑的 P00 基线和 P01 隔离验证工具。** 正式 AD 数据、执行计划、编辑器和实际玩家路径没有通过本批验收。候选范围待评审。开发者为 Codex，独立审查与合并待项目负责人安排。

[按步骤复验](VerifyArpg.md) · [证据包](Evidence.zip) · [16 条用户路径](Features.csv) · [84 项历史合同](Acceptance.csv) · [问题清单](Issues.csv) · [后续十个 Move](Next.md)

## P01 增量记录

[开发记录与复测结论](../../DevLogs/CMVP-P01.md) · [新增证据](P01Evidence.zip)。本次已增加独立 Starter 同相位纯跑对照、蒙皮连续性检查和 40 对分段计时。下文保留首次基线和 10 对历史观测，新增结果单列。正式批准数未变。

## 代码和设计分别锁定

| 对象 | 身份与约束 |
|---|---|
| 被测源码 | [main 7fe2936](https://github.com/anna1577623417/3D-ARPG-Template/tree/7fe2936261d2579fd385d0b2602628ab102c31c2)，树 8a796112785952bf55ab49674546d89ba4c56389。#100 的 4e3a7ec 不在基线内，不能把 193 项作为本批结果 |
| 验收路径 | [PR #101 候选计划](https://github.com/anna1577623417/3D-ARPG-Template/blob/127d9dd5f2ebea787597db19626a03d42fd02581/Docs/Tasks/CMVP-ADS-KV-MVP.md)，Scope 中 PhaseA.md 指这份文件，AAM 见 L106–121 |
| 研究包 | [ads-inbox d59b6fb](https://github.com/anna1577623417/3D-ARPG-Template/tree/d59b6fb1b28c51820ae48039fef7dea03f7b1096/Knowledge/Research)，CMVP-SF-ADS-EV-Complete-RUPP-Archive.zip。SF-00 L699–716、SF-05 施工手册 §3–9、§14，ADS-EV-01 至 04。仅回读技术文字。哈希见 [Scope](Scope.json) |
| ADS 原问 | 同一提交下 Combat/ADS/Raw/ADS.zip。沿 Edited 索引回读，六处原件与摘录摘要匹配，见 [SourceMap](SourceMap.csv)。R41 T00 只读，T01 旧卡提到 2022.3，与 [ADR 002](../../ADR/002-unity-6-7.md) 冲突，沿用 6000.7.0b11，未迁移 |
| 工具 | [隔离驱动](../../../Scripts/run-cmvp.sh)、[测试夹具](../../../Scripts/CmvpScaffoldTests.cs)、[报告校验](../../../Scripts/verify_cmvp.py)、[台账校验](../../../Scripts/check_cmvp_scope.py)。证据中的工具哈希标识实际使用版本，不把工具或文档提交冒充被测源码 |
| 流程 | 采用 pstack 的先实测再缩小问题、分单元验证、正反例和可重放证据。Codex 按现有仓库规范执行，没有自动批准、改全局规则或安装 Claude 命令 |

## 从原问到运行证据

KB08/75a 明确希望 2 秒改为 1 秒时有效速率加倍、Fit 默认开、以锁表示、轨道位置维持百分比。KB08/73a、77b 将动作语义和动画素材的职责分开。现有 ActionClipDefinition 在 KV 表现层保存 Clip、时长、范围、速率和标记。SO_Punch 是 0.8333334 秒、全片、等速，SO_QuickJab 为 0.35 秒、裁剪 0.1–0.65、速率 1→2。二者都仍被公共 SC_AnimationLab 序列化引用。QuickJab 仅作为兼容性资产识别，不恢复为默认动作。公共实验场使用 RobotExpressive，未替换正式演示角色 Starter。

旧入口经 CharacterActionPlayer、ActionKineVanceBinding、ActionClock 和 KV 图驱动。现有 Inspector、CharacterPreview 和 AnimationLabDriver 都是兼容读者。资产/字段迁移前要先确定谁持有时长、区分源标记和动作事件、避免 ADS 与 KV 重复调速。KB09/88b 的 Late Window 讨论从实际完成时刻算起，不可套用到下面的输入测试窗口。[源码与程序集](CodeMap.csv) 记录 23 个候选路径的标识符命中，[资源](Assets.csv) 记录 6 个关键对象的 GUID 和序列化读者。静态扫描不覆盖动态反射和私有资产。

[Provider 登记](Providers.json) 保留真实 KV、可替换夹具、输入与窗口替身的职责、消费方和退出条件。正式程序集没有新增引用。仅把临时测试复制到干净工程的 Arpg.PlayMode.Tests.Animation，先跑完普通套件再注入。使用同一 ANIM_MarkerRise 和真实 Animator，A、B 是两次 StartClip 参数调用。两段各自推进一半，时间分别为 1.0 和 0.5 秒，标记节点 Y 均为 1。跨过攻击窗两端时应依次得到 attack+、attack-、Cue，不能丢事件或重复。这里没有 AD 资产或非线性 Fit 编辑，不用这个结果批准 AAM-02。

| 独立刺激 | 应观察到的行为 | 限制 |
|---|---|---|
| A 进度 0.60、0.70 | TryPress 允许，测试驱动取消 A 并启动 B。拒绝旧 ID 的推进和取消，B 完成后解绑 | 准入与主动切换分开，未证明正式消费、原子 Replace 或 CFG |
| A 进度 0.80 | 已关闭输入窗，拒绝请求，A 保持原身份到完成 | 右开仅用于这条样例，不冻结全局策略 |
| 动作退出 | 立即检查绑定与窗口，再过帧检查全局图数回到基线 | 资源销毁和取消回调是不同的观察点 |

Trace 的 elapsed_s 是回调时观察到的步末时钟，长步跨多条边界时可相同，按行序解读。action_layer_weight 针对动作层，此夹具播放全身片，不能据此宣称验证了上半身权重。角色恢复由独立的 Route 用例检查。脚手架没有为 ADS 另造时钟、播放器或命中结算。

## 范围与证据门禁

Scope 分列 18 个 CMVP 模块、22 项 ADS 深度、12 个 W 工作包、12 个 AB 验收包与 P00–07 依赖。D1、D2 为目标。Features 的 relatedBundle 为技术相关性映射，comparisonCases 只表示对照检查。16 条 AAM 中 14 条有相关测试，正式验收仍为 0 条，不能据此计算产品完成率。EV01-AC01–16 有逐条主题和证据层，EV02 的 28 条、EV03 的 40 条仅能恢复编号、总数或分组。归档中 EV04 正文在 §7.3 截断，历史 ADS-F01–30 逐项表缺失，不能补造具体内容或已批准状态。

证据层分开保存。报告检查比对可信合同的用例全名与次数，禁止以相同总数的替换、筛选子集、缺失报告、非零退出或跳过用例冒充通过。合同由本次首次完整运行建立，另用 main 的 Docs/Testing/KvPlantRoute 报告检查历史用例保留，再以独立运行验证。合同仍待复核，并非历史审批。校验和只能发现不一致，不能替代受信任执行环境或独立审查。

## 本次实测

2027-01-01 UTC。Linux x86_64，Xeon Platinum 8573C，标准 Unity Editor 6000.7.0b11 (9a8d8be46479) 的 batchmode / nographics，Unity Test Framework 1.9.0，.NET SDK 8.0.416。仅归档 main 所需 211 个 Git 文件到独立副本，对照 blob ID。无预置 Library，复用宿主的 SDK、授权和 NuGet 包。不是全新系统安装。所有运行串行。Unity Personal 本次可用，任务临时会话文件已清理。

| 层 | 最终结果 | 检查对象 |
|---|---|---|
| S | PASS | 171 个资产文件、0 项布局违规，Editor 导入和脚本编译退出 0。仍有 UAL0013 静态字段清理告警 |
| C | PASS | .NET 30/30 |
| U-E | PASS | EditMode 67/67 |
| U-P | PASS | PlayMode 189/189，另筛选重跑 3/3，均为前者子集。历史对照无缺项，PlayMode 增加 19 项。与本次首次全量核对无差异 |
| U-P 隔离夹具 | PASS | Scaffold 1/1，三条边界路径、两个旧 ID 被拒绝、五次开始与五次终止。独立于上述 189 项 |
| 工具 | PASS | 25 个报告反例、6 个台账反例均被拒绝，既有报告审计器 10/10，错误 Editor 路径在创建输出前退出 2 |
| Perf | 已采样，待复核 | 10 组计时共 100 次启动。仅测测试环境下的采集开销 |
| 图形与 H | PENDING MANUAL VALIDATION | 未录制 Game View，未评估 Starter 观感和编辑器交互 |
| B / P | NOT RUN | 未安排打包或实机执行，不用 Unity 测试替代 |
| 正式 ADS | NOT RUN | 未实现双 AD 持久化、正式执行计划和真实派生消费，未放行 P02 |

首轮独立试验曾观察到 10 张图尚未回收，原失败 NUnit 见 attempts/first-profile。按 ClipPlaybackTests.cs L926–945 复核 Unity 的帧末回收行为，保留同步解绑断言，新增每轮下一帧计数及负例。重跑 20 次观测均为 0 → 5 → 0，支持该样例的延迟回收解释。另有 VSTest 套接字拒绝和一次干净导入 CS2011 无法打开响应文件。分别在允许本地通信及隔离临时目录后重跑，确切环境根因尚未确定。失败结果不拼入成功批次。

### 开销

每组以相同 5 次启动为单位，采集开关交替、预热一对后各 10 次。包含断言、图操作、采集开启时的 CSV 格式化及刷新，排除初始化和等待帧末的时间。单位毫秒，p95 用最近秩，10 次时等于最大值。

| 采集 | 中位数 | p95 / 最大值 | 总体标准差 |
|---|---:|---:|---:|
| 关 | 6.531 | 38.355 | 9.657 |
| 开 | 9.681 | 48.452 | 12.105 |

p95 相差 10.097 ms，约 26%。按候选 20% 且 0.2 ms 规则触发复核。试验含多次建图和磁盘写入，波动大，不能外推单帧成本。采集只在隔离验收中开启。下一步保持相同素材、步长和线程条件，将写盘与纯观测分开复测。没有测得正式 ADS 的帧耗或 GC。

证据 ZIP 含 run、checks、attempts、Evidence.json 和 SHA256SUMS。run/manifest.json 绑定公开报告；主机标识和临时路径经替换，完整日志只发布经筛选的摘要。原始文件摘要单列。对发布副本再执行文件校验和两层检查。所有素材和会话凭据均未打包。
