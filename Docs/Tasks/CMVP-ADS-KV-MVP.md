---
id: CMVP-ADS-KV-PLAN
status: Proposed
stage: CMVP V0.1 Phase A
date: 2027-01-01
---

# CMVP Phase A · ADS × KV 最小可用版本及实证验收

## 1. 目标及边界
在完整十八模块 CMVP 之前交付可编辑、可播放、可中断、可重复验证的动作与动画纵向切片。真实 ADS/KV 为被测对象。当前不依赖完整 UIS、ASR、CES、CFG、KCC、AV、EAI、Damage 等；仅通过测试/沙盒驱动器注入意图、取消、接续、可控移动回执等外部刺激。替身不得写入正式 Composition、不得算作真实系统交付。用户必须能通过最小 AD 编辑入口配置一段动作并保存、重开、预览、运行，并观察真实动画与动作时间、窗口和清理。首个成果称 Action/Animation MVP，不称完整战斗 MVP。后续需求不因首版裁剪而删除。

## 2. 已观察基线（只读，非本次实测）
- Main: 7fe2936261d2579fd385d0b2602628ab102c31c2；Unity 6000.7.0b11 (ADR 002)。
- KV 检查点报告：源提交 1871b6d；67 EditMode、189 PlayMode、30 .NET，历史实测，不等同当前 main 重跑。PR #100（head 4e3a7ec4cd5d18014c61bd5fc5f72d2d009151c7）仍开放，报告 67/193/30（实测源 a26dac0）；单加法输入、近战分频仍有条件和沙盒边界，不默认合入或要求完成。不依赖 #100 可先在 main 起步，若选择它须批准并重跑最终合并树。
- ADS 知识分支 ads-inbox: 1aca22747c390cb30f5d38872c716551d857317e；Edited 索引 KB01–90、Intent01 含候选合同与未运行场景，不能当 ADS Runtime 已完成。按 ADS AGENTS.md 从索引回到 Raw/ADS.zip 原始文字与后续修订，只读归档，不执行其内实验。现有 ActionClock、ActionKineVanceBinding、CharacterActionPlayer、KV ActionClipDefinition、ActionClipTimeMap、ActionMarkerCursor 是复用/迁移核查入口。
- 已有测试/工具：Scripts/Dev.ps1、Scripts/validate-layout.py、Scripts/audit-regression-reports.py、Dotnet/Tests、Assets/Arpg/Tests/{EditMode,PlayMode}/Animation、EditMode/Action、Sandbox/AnimationLab；既有 KV ground/slip/preview 诊断脚本和历史报告。路径以实际树（Arpg 大小写）为准，不因候选目录蓝图改名。
- 未核对全部原文、逐个测试或许可证状态；本计划不代表通过实机、完整架构审查或独立 Unity CI。

## 3. 目标范围（P0 / P1 / Deferred）
| 能力 | P0 必须 | P1 允许但非阻塞 | 后续 |
|---|---|---|---|
| KV | 单片播放/停止/重播、变速映射、可中断 CrossFade、1 组移动混合、基础上身遮罩与恢复、实例清理 | 已可用加法层复用，不能以此阻塞 | MM、任意多层、高级惯性化、分频策略、完整 IK |
| ACD | 选择/复用一个实际动画资源定义、裁剪与只读源时间映射，保存再加载 | 小窗预览便利 | 自动接触识别、批量生产高级工具 |
| ADS | 最小持久化 AD 引用 ACD（不直接引用 Clip）；AD 时长/AnimSpeed 策略、默认 Fit、点事件与区间（至少两个同轨区间）、编辑/保存/读回、有效计划校验；真实时钟、实例身份、执行与终止、撤权 | 基本 Undo/Redo（编辑轨道至少一次撤销验证） | 完整 AD Studio、复杂循环/蓄力/配对、全部模块轨、完整 CFG 编辑 |
| Integration | 单角色动作为主、双角色共享 ACD 隔离；入场、播放、窗口、取消/完成、退场回到移动；图形运行有实际变形网格证据 | 双角色同时动作对比、简易只读监视器 | KCC 实位移、Damage/AV 命中、敌人 AI、真手柄、完整 UI |
| 验证 | 实际编辑器持久化、真实执行、可重放情景、回归、性能基线、证据 | 完整正式模型的更细视觉采集 | 商用资产批量导入、压力包和长期运行测试 |

既有 ACD 中已有 Duration/速率及旧 cue，和 ADS 目标权威潜在冲突；先盘点使用者、旧资产与迁移选择，不能直接删字段、改 GUID 或叠乘速度。动作执行/时钟、主动切换权威和资源门禁最终以批准 ADS/ASR/CFG 合同为准；此阶段只证明 ADS/KV 请求/回执，接续不是 CFG 交付。取消规则未定的项目不能为测试自行冻结。

### 首次可操作情景
创建 A/B 两份 AD 共享一份 ACD（可用授权 Starter，公共检出用获准现有模型或合成片）；A=2s、B=1s，默认 Fit。编辑一个点事件和两个区间；重开后预览 A，拖动到 50% 不触发正式运行事件；PlayMode 运行移动→A→完成→移动，再跑移动→A→在预设窗口按测试命令请求 B→接续→恢复，再在窗口外/中途取消/Disable 重跑。动作执行 ID、时间、权重、窗口、撤权、图资源和最终表现均可查。A/B 只用一个角色也可跑，追加第二实例验证隔离。窗口示例 [0.60,0.80) 是测试合同候选，批准后固定，不定义全局端点语义。事件探针只记录，不扣血，不制造命中。世界位移、真实输入、技能资格、体力均为未覆盖或替身。

## 4. Pstack 采用策略（不装全量）
参考 cursor/plugins/pstack 的 multi-phase-plan、create-verification-skill、maintain-verification-skill、architect、interrogate、principle-sequence-verifiable-units、benchmark-checklist、tdd（针对易复现缺陷）、reflect、correct、eval。用 Codex 的项目本地 skill 入口与现有双 AI 协作规则适配；不能声称 Cursor 命令在 Codex 已安装。不得自动批准/合并，autopilot 仅可生成候选任务与 Draft PR。先写三个很薄的项目决策入口 design-principles（权威、版本、证据与稳定边界）、project-goals（功能目标与门禁，引用本计划和现有索引）、empirical-research（先基线/复现、窄实验后选方案）和一个真正能运行的 verify-arpg；前三个可作为共享规则或引用，不重复维护正文。先核查是否有已有同职责 skill，不盲建。verify-arpg 必须具备 launch、doctor、drive、capture、cleanup、feature map、已执行的一条端到端验证证据，否则为 Draft。用项目 .agents/skills/、.claude/skills/ 现有规则管理（是否双入口依实际批准方式）；仅计划，不安装个人 skill。每次遇到重复错误优先类型/边界→lint→回归→规则；独立 eval 比较有无 skill 的真实任务，盲评。禁止在功能 PR 中悄悄修改行为规则。

## 5. 施工序列（候选 PR ID，非 GitHub 实际 PR 编号）
P00 → P01 → P02 → P03 → P04 → P06 → P07；
P02 → P05 → P06。P05 可在 P02 合同冻结后与 P03/P04 独立编辑 Editor 文件，测试、共享资产/索引写入串行；若只有一个 Unity 实例，验证串行执行。每一单元均从可验证基线开始；失败先修本批范围，或隔离带明确阻塞，不扩大生产重构。P00/P02 初审与 P04/P05/P06 人工交互变更 review-gated；所有 PR 仍由用户决定合并。每批文件必须在开工时解析到真实路径并确认白名单。没有相关批准的公共 API/SO/程序集/场景仅提交蓝图与原型，停止生产写入。
候选性能预算：各 PR 有代码行为变化时，先用同一 SHA/素材/角色数/步长/硬件在相同场景测 trunk；热身后至少 5 轮，记录 p50/p95、最大值和离散度、真实工作量；候选 p95 若同时增加 >20% 且 >0.2ms 进入性能复核（不是实测结论，P00 按基线噪声和业务目标批准）。任何实例泄漏、重复事件/图、缺失结果或严重功能错误均阻塞，不用性能阈值豁免。文档变更性能记 N/A+理由；无可用计数器记 Blocked，不伪造 0B。

### P00 · 只读基线与范围冻结（review-gated）
- [ ] 依赖：main/ADS 分支精确 SHA，远端最新 PR、Unity/SDK、许可、资产可用性、批准 ADR/蓝图、已有回归报告。核查 #100 是否需要合并。
- [ ] 写范围：Docs/Tasks、Docs/Handoffs、Docs/Testing 中批准的基线记录；无 Runtime 改动。用 ADS 索引回读必要原文，复核 Intent01 及 KB06–09 T00–T02 开工条件。
- [ ] 产物：P0/P1/Deferred feature catalog；按来源映射既有测试；登记 UNKNOWN/未验证；实测 baseline + 历史回归审计；明确原 API/旧 SO 迁移影响。
- [ ] Unit/Live/Perf：现有 .NET、EditMode、PlayMode 和真实 AnimationLab 基础回放，记录图/时钟/性能指标及阻塞；纯文档项 N/A，若没有实际运行条件停止宣称基线通过。

### P01 · 实证 Harness / verify-arpg
- [ ] 依赖 P00；优先复用 Scripts/Dev.ps1、回归审计脚本、AnimationLab、现有采集。
- [ ] 写范围：Scripts 中经批准的薄驱动、项目 skill、Sandbox/AnimationLab、测试及对应 Docs；生产代码只读。
- [ ] 可见结果：一次命令可启动隔离实例或 PlayMode 批次、检查版本和正确场景、运行一条现有真实 KV 路径、输出 JSON/CSV/XML、图形时产出视频、清理自建进程而保留证据。
- [ ] Unit：检查 runner 状态、结果文件存在和非空、测试筛选命中、退出码、报告身份；故意提供坏路径/期望值必须失败。
- [ ] Live：实际角色播放→取消→恢复并记录事件、权重和最终状态；禁止仅调用私有字段构造成功输出。
- [ ] Perf：验证采集开销和关闭采集的基线，采集有界且可关；不将离线 BakeMesh 视频当 Game View。

### P02 · AD / ACD 资产及时间权威（review-gated）
- [ ] 依赖 P00/P01；先批准最小字段与兼容迁移，清点现有 ACD consumer。
- [ ] 写范围：Gameplay/Action；仅批准的 Presentation/Animation/KV 数据/适配及对应测试、编辑器数据校验；Integration 公共边界变更需单列批准。保持 GUID，旧字段策略显式。
- [ ] 结果：两个 AD 共用 ACD，分别配置 2/1 秒，默认 Fit，轨道位置比例保持；保存重开读回、错误绑定拒绝。
- [ ] Unit：端点、裁剪、速率、非法 duration、双倍速不重复计算、无效计划不冒充新版本；EditMode 磁盘 round-trip。
- [ ] Live：公开编辑/资产入口修改时长，预览两 AD，真实播放时长及姿态映射一致，共享定义不变。
- [ ] Perf：较基线探测计划生成与重复播放的开销，禁止每帧重新编译计划。

### P03 · ADS 执行时钟、事件与窗口
- [ ] 依赖 P02；只在获准部分扩展现有 ActionClock 等，不复制同义游标或把时钟 Completed 当技能成功。
- [ ] 写范围：Gameplay/Action、相应测试、报告；KV 和编辑器只读（必要变更移交 owner）。
- [ ] 结果：唯一执行身份，点事件精确一次、两个区间可正确开闭；暂停、恢复、完成、主动取消、外部中断刺激、释放；旧实例不能写新实例。
- [ ] Unit：30/60/120Hz、不均匀步长、长帧跨完整窗、同刻点、边界、暂停重入、重播、旧回调；断言实际效果计数而非只检内部状态。
- [ ] Live：一段真实动作轨道通过公开执行入口运行并采集 trace；以 Spy/观察接收端证明通知，不冒充 AV/Damage。
- [ ] Perf：动作推进 p95、事件实际派发数、稳态分配、重复执行资源计数。

### P04 · ADS → KV 正式播放交接（review-gated）
- [ ] 依赖 P03；使用现有 ActionKineVanceBinding/CharacterActionPlayer 为候选入口。
- [ ] 写范围：Integration/Animation、经批准的 KV 接线、对应 PlayMode 测试与报告；不引入 KCC、CFG、ASR 的正式逻辑。
- [ ] 结果：真实 KV 由 ADS 时间/播放请求驱动，基础 CrossFade/分层，当前/旧实例隔离，攻击退出后恢复移动表现。旧图淡出不得覆盖后继；资源释放有所有权。
- [ ] Unit：请求拒绝、旧 ID、同动作重入、连续切换、回调重入、取消/disable。
- [ ] Live：真实播放两次 A、中途 A→B、B→移动、双角色共享 ACD；正反例含中断后旧窗口/回调。
- [ ] Perf：活动图/Playable/事件数，100 次启停后回到基线（公共可观测指标），同条件采样 p95 与分配；姿态自然度另人工验收。

### P05 · 最小 AD 编辑与预览（review-gated）
- [ ] 依赖 P02；使用现有 ClipPreviewSession、ActionClipDefinitionEditor 等可复用逻辑；不需完整 NodeView 或 AD Studio。
- [ ] 写范围：Editor/Animation 或已批准 Editor/Action 路径、资产测试；共享 Runtime schema 只读。
- [ ] 结果：选择 AD、装配 ACD、时长、Fit（默认开启）、点事件/轨道区间、预览拖动、保存/再开、基础撤销、校验错误指向元素；预览绝不产生运行时 Gameplay 副作用。
- [ ] Unit：持久化、撤销/重做、重开、非法数据和实例隔离。
- [ ] Live：真实操作入口从空白 AD 创建并编辑、保存后重启读回，拖动、播放、对比；图形不可用则该部分 Blocked，不能用序列化测试冒充真实 UX。
- [ ] Perf：打开/重开/拖动的采样耗时、预览实例销毁后计数；基线同配置。

### P06 · 制作到播放体验（review-gated）
- [ ] 依赖 P04+P05；真实 ADS 和真实 KV，不得用 Fake 替代它们。
- [ ] 写范围：Sandbox/AnimationLab 或批准的集成场景、测试、报告；正式 Runtime bug 独立窄 PR。
- [ ] 结果：用户可走 1 条主线和 4 条反例（错窗、必要 ACD 缺失、外部打断、旧回调迟到）；重启场景后重复。可控输入只证明 action driver，移动回执不等于正式 KCC。
- [ ] Unit/Live：共享定义与动态实例隔离，时间/事件/动画轨迹/状态一致，测试无意改变外部资源；出一份手机可播放 H.264 MP4（授权素材；未授权素材仅私有本地），同步 CSV、事件 trace 和测试报告。
- [ ] Perf：同一情景 1/2 角色、100 次循环、运行后活动图与订阅等回到预期基线；实际帧耗时仅图形 Player 环境报告。

### P07 · Phase A 通关/发布候选
- [ ] 依赖 P06，所有 P0 项验收；检查最终合并树而非某中间分支。
- [ ] 写范围：任务索引、交接、验收、ReleaseReport（及经批准的构建测试脚本）；本阶段不改新功能。
- [ ] Unit：现有全部 .NET/Unity 回归，无消失/跳过伪绿，目录治理。
- [ ] Live：可重复主线、反例、真实图形和预览、人工签核；若缺 Player 构建或本地图形，标候选而非正式放行。
- [ ] Perf：对 P00 基线做同条件对照，报告实际测量范围与未证明项；缺证据不宣传性能。
- [ ] 最终：需求覆盖表、DEF/GAP/BUG/INT/VER/DEV/DEBT 记录、人工待验和下一模块最小合同。不得声称完整战斗 CMVP 已交付。

## 6. 验收 Feature Map（初始候选；编号不是 ADS 历史决议）
| ID | 驱动/操作 | 可观察标准 | 主要验证 |
|---|---|---|---|
| AAM-01 | 创建 AD A/B、共用 ACD、保存重开 | 资产/引用稳定；各 AD 参数独立 | EditMode+真实编辑 |
| AAM-02 | A=2 秒、B=1 秒 Fit | 同归一化时刻源姿态对齐、时长分别正确、事件比例不变 | 纯逻辑+PlayMode |
| AAM-03 | 不合法的 AD、资源缺失 | 明确拒绝；没有 Begin/残留播放；新计划错误不冒充成功 | EditMode+PlayMode |
| AAM-04 | 预览拖动穿过点和区间 | 姿态更新，运行时事件计数 0 | 编辑器图形+日志 |
| AAM-05 | 正常播放 | Begin/End 各一次、事件序列符合计划 | PlayMode trace |
| AAM-06 | 30/60/120 Hz、不匀长帧 | 参考计算和实际跨界列表一致；长帧跨两端不漏 | .NET/PlayMode |
| AAM-07 | pause/resume | 时钟按政策暂停，恢复不重发 Begin | PlayMode |
| AAM-08 | 中窗请求下一 AD | 本次明确接受的请求恰消费一次；旧窗口失效，真实 B 播放 | 集成（测试驱动，不代表 CFG） |
| AAM-09 | 窗外/过期请求 | 明确拒绝，不提前换招，不复活过期命令 | 集成 |
| AAM-10 | 中途外部中断 | 退出原因可查，旧发生不再交付，恢复或接续 | 集成（测试刺激，不代表 ASR） |
| AAM-11 | 播放结束接续且旧层淡出 | 旧回调不能清理新实例/恢复错误姿态 | PlayMode |
| AAM-12 | 同一 AD 重播，两角色共享 ACD | 执行 ID 与游标独立；正确事件各一次 | PlayMode |
| AAM-13 | Disable/Destroy/反复重启 | 有效订阅、图和动作句柄释放；100 次复演稳定 | PlayMode+性能 |
| AAM-14 | 移动中叠加上身动作 | 实际变形网格，双腿基础层与手部挥击/恢复可观察；人工判观感 | 图形/视频+数值 |
| AAM-15 | 关闭重开/Undo/Redo | 资产内容和预览一致，无不应有的资产改动 | EditMode+人工 |
| AAM-16 | 从空白资料到完整路径 | 一条命令/场景可复演，一份关联 trace、视频和实测结论 | G4/G5 |

测试信号：run_id, commit_sha, definition_id/revision, ACD hash, actor/generation, action_instance_id, clip time, action local time/normalized time, event & window ID/boundary, reason, weights, graph lifecycle, command timestamp, actual root when available, fake/real provider. 同一时间线和帧索引对齐证据。浮点容差由 P00 依据采样/数值误差批准；不凭空规定“完全零脚滑”。AAM-08/09 依批准的测试窗口接续规则，不冻结 CFG 全局派生策略。覆盖点、窗、取消、完成等必须连接真实 ADS 运行时；现有 ActionWindowProbe 仅作复用/对照，未升级为正式运行证据前保持实验。

## 7. 三重验收与执行档案
沿用现有 G0-G5 与 PASS/FAIL/BLOCKED/NOT RUN/PENDING MANUAL VALIDATION；每个行为 PR 必须同时记录逻辑/真实使用路径/性能（N/A 理由必须审查），再经过独立 review。纯 .NET 不证明 Unity，真实模型离线网格不证明实时手感，Editor PlayMode 不证明 Player，虚拟输入不证明物理设备。禁止降低断言、用 Mock 验证自己、只截最终成功图。新行为应有正例+反例；无需重复写已存在的同一测试。测试失败前后日志都保留。
证据根建议使用已有 Artifacts 与 Docs/Testing/<Task>/README.md，原始可共享小文件、测试 XML/JSON、CSV、日志、合法视频、hash 与实际命令/环境/退出码；大型原始资源留 CI artifacts 或获授权私有路径。沿用 Docs/Handoffs 和 Docs/Tasks，避免建立第二知识权威；机器可读 feature ledger 只有一份权威，Markdown 从其生成。
每项记录：feature_id、source_ref+原文位置、scope Required/Optional/Deferred、target_depth、implementation Missing/Partial/Implemented、integration Unwired/Mocked/Integrated、验证各项状态与 SHA/证据、conformance 状态、issue_ids、exit_condition。状态不压缩成 Done。Deferred 需批准和回归触发；Required 无实现为 GAP；已有代码不通为 BUG/INT；未跑/缺人工为 VER；架构偏差为 DEV；非阻塞折衷为 DEBT。未知覆盖为 Unknown，须回查，不能自动标 Missing。
执行门禁：required 全部满足批准验收条件、真实连接、合同无未批准偏差、阻塞项为空，才能发布；候选版本可明确有 Pending，不等于 Accepted。任何代码提交使旧证据失效的部分重跑；不可用 Unity 标 Blocked。

## 8. verify-arpg 的建议接口（非现有命令）
doctor：核对 Git SHA、Unity/SDK、可用许可（不打印密钥）、图形/素材/构建能力、唯一实例；launch：优先复用已记录的 Scripts/Dev.ps1 -Action Init|Compile|Test|Open，先查脚本；drive：feature map 中单一场景、固定 seed/步序、真实公开 API 或实际编辑器操作；capture：退出码、NUnit、traces、姿态/实际图形采集、性能记录；cleanup：仅本次启动实例和本次 scratch，保留证据并核验；最后形成可复制的确切命令。首版只做 3–5 个 feature 文件（asset-authoring、playback、interrupt-handoff、layer-recovery、resource-lifetime），以后随正式模块增加。脚本和实际入口经运行证明后才标 Ready。
现有纯 C# 命令（来自 README）：
    dotnet restore Dotnet/Tests --locked-mode
    dotnet test Dotnet/Tests --no-restore -c Release --logger trx --results-directory Artifacts/dotnet
Unity 使用现有脚本与测试入口，记录实际命令；不能把拟议 verify-arpg CLI 当已存在。

## 9. Agent 执行、Eval、预算
- 负责人先按 /in-your-own-words 复述一个任务目标、范围、否定目标、证据；/recall、/how、/why 查索引与源代码；/architect 仅跨权威/接口/迁移；/blast-radius 对高风险。/poteto-mode 对应 multi-phase-plan/feature/bug-fix/refactor/perf-issue，切换真实场景验证；/interrogate 由另一个 AI 从 PR SHA 审查并尝试复现，而不是重写。
- 每批通常一个可验证变化，一位 writer；默认一个实现+一个审查，允许无共享写冲突的第二实现线；共享文件/Unity 实例串行。严守 Docs/Collaboration.md 每任务最多 2 轮自动修复、120 分钟墙钟、300 runner 分钟，任一到达即停；不自动合并。先修 P0 阻塞，再后续工作，不扩大到局部高级探索。
- 评估 skill 本身：同一固定基线、给 A 原规则、B 新 workflow；相同模型/预算/任务，至少 3 组案例（故障：旧回调清理新动画；功能：AD 时长/共享 ACD；状态：缺 Unity/图形；另可加故意回归缺失），每组多次或先小规模试点并说明样本小。独立盲评比较是否真正完成、真实证据、需求遗漏、错误完成声明、无关 diff、耗时/额度、人工介入；先约定“P0 必须全达成、无伪通过且不能新增边界违规”，再看成本。只在提高真实交付质量时保留规则；/reflect 的候选经验等批准；/correct 用测试/lint/类型阻止重复错误，并证明旧反例确实触发检查。不因此重编整库。
- 过程记录保持薄：只读取索引命中→必要原文→相关已批准合同→实际源码/测试，结束增量更新任务、状态、缺陷、证据与知识反馈。禁止把所有 728 条 KV 与 ADS 全部上下文交给每轮。
- 发现缺依赖时先判定能否借已有 Fake/Spy 消费侧测试，而非立即构建完整下一模块。缺环境不反复重试；实际 Player/手感人验仍由用户批准。

## 10. 后续完整 CMVP 的纵向增长（不施工）
M1：CES 身份+ASR 最小门禁与外部打断，真实实体/动作实例归属，替换 action driver 的假身份和外部打断刺激。
M2：UIS 输入语义（键鼠、Xbox 最小绑定并逐步换绑/Hold/Toggle）+ Camera 跟随；KCC/LMX 基础接地/滑动/台阶/跳跃与 Motion 请求回执，真实移动替换沙盒。保留 ADS/KV 所有回归。
M3：CFG Skill Definition/Skill Flow/Combat Flow、技能键位装配、三段普攻与技能取消/派生，替换测试窗/接续 driver；AV/Hurtbox/Attack Volume 扫掠、Damage/Attribute/Equipment，木桩造成真实伤害。
M4：Reaction/CFI 击退硬直死亡 Hit Stop、EAI 感知/接近/攻击/恢复，与 ADS/ASR/CFG 同一真实链路；增加双方交战。
M5：Combat UI、VFX/SFX、锁敌切换，真实物理设备与完整 Player 构建交战场验收；CMVP V0.1 完整十八模块范围。
每次只选能关闭一个业务链的最小功能，优先给自己新增的真实系统建立 feature map、真实接线与回归；尚未实现的能力不删记录。后续顺序由已批准合同及本轮暴露 P0 阻塞调整，不机械照表施工。

## 11. 下一步 Codex 启动指令
先执行 P00（仅只读与基线验证），不实施 P01–P07。核实 main、ads-inbox、PR #100 SHA 与批准合同，不擅自合并；按 ADS 研究索引回读必要原文，建立最小功能目录、已存在正式代码、沙盒、替身、缺口、未验证与来源的映射；执行仓库实际现有回归和一条可操作 KV 场景（能跑才算），报告基线、阻塞、真实证据与下一 PR 最小可写范围。使用 Pstack 的 multi-phase-plan、调查、verify harness 和 sequence-verifiable-units 方法，不假设 slash 命令已安装。任何公共 API/schema/程序集修改、新项目 Skill 或开发施工需再获批准。交付 Proposed P01 任务书与 P00 证据，不开代码施工 PR。

## 12. 参考源及限制
- [工程 AGENTS](../../AGENTS.md)（实际仓库根；链接以仓库根路径为准）
- [双 AI 规范](../Collaboration.md)、[当前任务索引](README.md)、[KV 阶段报告](../Testing/KvAnimationCheckpoint/README.md)、[PR #100](https://github.com/anna1577623417/3D-ARPG-Template/pull/100)
- [ADS Edited index（固定版本）](https://github.com/anna1577623417/3D-ARPG-Template/blob/1aca22747c390cb30f5d38872c716551d857317e/Knowledge/Research/Combat/ADS/Edited/README.md)
- [ADS Intent01 contract（固定版本）](https://github.com/anna1577623417/3D-ARPG-Template/blob/1aca22747c390cb30f5d38872c716551d857317e/Knowledge/Research/Combat/ADS/Edited/Intent01/Contract.md)
- [Pstack guide](https://github.com/cursor/plugins/tree/main/pstack/docs/guide)、[multi-phase-plan](https://github.com/cursor/plugins/blob/main/pstack/skills/poteto-mode/playbooks/multi-phase-plan.md)、[create-verification-skill](https://github.com/cursor/plugins/blob/main/pstack/skills/create-verification-skill/SKILL.md)、[maintain-verification-skill](https://github.com/cursor/plugins/blob/main/pstack/skills/maintain-verification-skill/SKILL.md)、[benchmark-checklist](https://github.com/cursor/plugins/blob/main/pstack/skills/benchmark-checklist/SKILL.md)、[skill eval/reflect/correct](https://github.com/cursor/plugins/blob/main/pstack/docs/guide/09-make-it-yours.md)。

候选 PR 编号、范围、阈值及后续模块次序为规划而非既有 ADR；本次未运行 Unity、未安装 Pstack、未验证实际图形/Player、未批准生产实现。开工前必须根据实际 HEAD 和相关批准合同重校。
