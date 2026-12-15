# INF-AUDIT-001 · 手机端 Unity 云端研发环境审查

**结论：环境未就绪。** 可以在当前云端和草稿 PR 上继续受限的基础设施验证。达到持续研发门禁前，仍需基线编辑器、远端 Unity CI、双 AI 交接和真实平台产物。

## 范围和版本

| 对象 | 记录 |
| --- | --- |
| GitHub | anna1577623417/3D-ARPG-Template，公开仓库 |
| 只读审查基准 | main，97709395bd0ebc059f8ea7f26e834361d3210169 |
| 本地原工程 | inf-001，927900e53b3b3be327361457bcb82ba3fd974d2f |
| 治理代码验证提交 | infra/directory-governance，4d7bfe4eaa2825d47c590650e1691e0091f60a9a |
| 云端 | Linux x86_64，CLI 1.2.0，.NET SDK 8.0.416，审查开始时可用磁盘约 573 MiB |
| 编辑器 | 仓库锁 6000.0.62f1；隔离副本用实际安装的 6000.7.0b11 测试 |
| 输入 | 两份审查清单字节相同；治理 ZIP 12 文件，两个完整 Skill 字节相同 |

远端只读检出证实 main 仅有 `.gitignore`，审查开始时 0 工作流、0 历史运行、0 Environments；API 报告 main 未保护且无仓库 ruleset。治理分支将 INF-001 引入 GitHub，并保留原文件路径、GUID、引擎锁和文档正文。唯一合并冲突为两份 `.gitignore`，已合并两边的条目。所有故障注入均在本地独立副本进行。

## 验收矩阵

| 检查 | 状态 | 证据与范围 |
| --- | --- | --- |
| A01 云端运行与会话间许可证复用 | PASS | 本次 CLI 查到 Personal Assigned，随后两个隔离副本真实启动编辑器。仅证明同一云端机器复用 |
| A01 远端干净检出 | PASS | main 可克隆且 SHA 可定位，main 当时尚无 Unity 工程。候选源码干净归档后独立编译 |
| A01 锁定 6000.0.62f1 编译与重装恢复 | BLOCKED | 当前安装的是裁剪 Beta。没有重新配置全新机器或取得锁定编辑器与平台模块 |
| A02 推送与 PR | PASS | 分支实推并打开 [草稿 PR #1](https://github.com/anna1577623417/3D-ARPG-Template/pull/1) |
| A02 强制分支保护 | FAIL | main 未保护，无必需检查。未改权限和仓库设置 |
| A02 Codex 新会话 | BLOCKED | 新 CLI 会话尝试中先遇只读环境错误，提升后服务端 401，无法验证 Skill 自动加载 |
| A02 Claude 新会话和独立接管 | BLOCKED | 云端无 Claude CLI，未执行真实第二 AI 审查 |
| A03 目录、命名、GUID 与程序集故障 | PASS | 静态检查在独立副本捕获三类错误，恢复后为 0。覆盖工作树实际文件和 asmdef/asmref 的项目边 |
| A03 真实编辑器资源依赖 | PASS | 真实 Prefab/Material 夹具覆盖函数；另外在正式 Content 注入引用使实际门禁失败，退出码 2，见 resource-fault.xml |
| A03 规范与蓝图完备性 | FAIL | 根与层级仍为候选，未批准即保留现有布局。仅有 C# 蓝图模板与索引；SO 类型、资源蓝图和长期知识迁移待业务任务验证 |
| A04 纯 C# 回归 | PASS | 本次独立恢复和 NUnit 3/3，TRX 属于本地原工程 SHA |
| A04 Beta 编译、EditMode、PlayMode | PASS | 本次原工程 3+1，治理候选 5+1，均由真实编辑器执行。详情见 Evidence |
| A04 编译故障检出 | PASS | 注入 `#error AUDIT_COMPILE_FAULT`，真实 Unity 报 CS1029 并以 1 退出；见 Evidence/compile-fault.log |
| A04 错误逻辑检出 | PASS | 独立副本伤害减半，EditMode 失败 1、PlayMode 失败 1，编辑器两次退出 2。恢复真实源码 |
| A05 GitHub PR 流水线 | PASS | PR 触发纯 C# 与静态治理；Unity 工作流需另行验证 |
| A05 独立 Unity CI、失败阻止合并 | BLOCKED | 无 unity-ci Environment、可用 CI 许可和保护规则 |
| A05 手机触发、查看、下载 | PENDING MANUAL VALIDATION | 需用户在手机上操作；能看到项目与执行下载需单独验收 |
| A06 Android APK / Windows | BLOCKED | 当前裁剪编辑器无相关 PlaybackEngines，远端 Unity runner 未完成配置，未生成平台制品 |
| A06 Android / Windows 体验 | PENDING MANUAL VALIDATION | 需要对应 APK / Windows 包和真机 |
| A06 Sandbox | PASS | PlayMode 实际加载场景并验证 100→75→100 |
| A06 游戏移动与攻击体验 | N/A | 当前示例仅实现生命值按钮，此次未新增游戏业务 |
| B 费用、凭据与自动修复 | NOT RUN | 审查了配置：作业有超时和并发限制，文档最多两轮修复。未启用自动修复，账单和预算未验证 |

## 目录治理与双 AI

候选根 `Assets/ARPG` 与现状 `Assets/Arpg` 在 Windows 上有大小写迁移风险。现有 Core 和 EditMode 路径还被 .NET 工程直接引用。保留 `Arpg.Core` 等现有身份，不预建空模块。现有 `Sandbox.unity` 为登记的唯一示例场景，静态前缀规则只对这条路径设基线例外。未来正式发布应审批独立的构建配置和场景清单。Docs README 保持现有导航，新增候选索引，两个 AI 入口引用同一流程。两份 Skill 随仓库交付，自动发现与模型执行须各自新会话验证。

检查器覆盖常见资源前缀、基本路径、大小写冲突、缺失与孤立 meta、重复 GUID、项目内程序集到隔离区的直接边，以及正式 Content 到 Sandbox/TestAssets 的 Unity 传递依赖。仍需覆盖基于动态字符串加载的引用、业务 ID、程序集完整层级矩阵、更多实际资源类型及发布场景白名单。技术研究和目标树保持候选状态。

## 复现与人工接管

1. 从 GitHub 使用 PR 的验证代码 SHA 进行干净检出。 Windows 使用 Unity Hub 安装 `6000.0.62f1` 和对应 Android SDK/NDK/OpenJDK，再安装 .NET SDK `8.0.416`。执行 `python3 Scripts/validate-layout.py`、`dotnet restore Dotnet/Tests --locked-mode`、`dotnet test Dotnet/Tests --no-restore -c Release`，Windows 用 `./Scripts/Dev.ps1` 完成真实双模式测试。
2. 云端 Beta 使用独立副本调整编辑器版本，用 `Unity -batchmode -nographics -projectPath <副本> -runTests -testPlatform EditMode -testResults <XML> -logFile <日志>`，再用 PlayMode 复跑。结果不能证明仓库锁定版本已通过。新云端应重新通过官方授权检查许可证；只把授权链接发到用户的手机，不在仓库或聊天上传凭据。
3. 在 GitHub 用合适合法的 CI 授权配置 `unity-ci` Environment，仅对受信任分支开放。根据使用的许可方式在 Environment 内配置必需变量或批准修改激活配置。开启分支保护和必需检查。先在独立分支注入失败，确认必需检查真的拦截合并。操作之前审核公开仓库的 Actions 用量、预算、制品保留期和许可证条款。
4. 由仓库维护者审查 PR 并决定合并。GitHub 手动派发要求工作流注册在默认分支。之后在手机浏览器打开项目 Actions → Unity → Run workflow，选择已审核的分支 → Run workflow。查看两个测试作业和构建矩阵；从运行页 Artifacts 下载 APK、Windows 压缩包和报告，记录 run URL 与 SHA。Android 安装后检查启动、两个按钮、归零与上限以及前后台切换；Windows 解压在真机运行同一操作。保留安装、设备及失败截图。
5. Codex 与 Claude Code 分别从同一 SHA 开新会话，先询问 Skill 的发现路径，再明确要求审计 `Assets/Arpg/Sandbox/Sandbox.unity`，核对规则来源、既有例外和工作树无变更。Claude 再独立复核 PR，留下绑定最终 SHA 的意见。若自动发现失败，可显式读取各自的完整版再另行记录结果。

## 整改任务与优先级

| 优先级 | 任务 | 完成证据 |
| --- | --- | --- |
| P0 | 完成锁定版本的独立 Unity runner 和合法 CI 授权，配置 main 保护 | 真实编译、双模式 XML、失败阻止合并 |
| P1 | 补齐 Android/Windows 模块，建立手机触发和可下载可追溯制品 | 运行链接、APK/Windows 包、对应 SHA 和真机记录 |
| P1 | Codex 与 Claude 新会话验证和独立审查 | 两个新会话记录、最终 SHA 审查及接管说明 |
| P1 | 新机器接管和构建额度核验 | 全新机器日志、许可证恢复说明、费用和使用上限 |
| P1 | 治理规则批准及发布隔离 | 批准的路径/命名规则、发布场景配置、只针对范围明确的例外 |
| P2 | 动态路径引用、类型词典和蓝图覆盖 | 随第一个需要的功能添加针对性回归与规范，逐步替换基线例外 |

公开分支当前没有开源许可证文件。维护者选定授权条款并检查后续引入的第三方资产可再分发性后，再把公开源码作为可复用模板发布。现有编辑器授权仅在本机验证，GitHub runner 激活方式需要另行核实。

清理正式资源夹具和编译故障后，候选源码全量复跑通过：EditMode 5/5、PlayMode 1/1，见 [恢复记录](Evidence/restored-status.log)。
