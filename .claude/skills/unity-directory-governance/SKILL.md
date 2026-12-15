---
name: unity-directory-governance
description: Govern Unity ARPG repository structure, C# and assembly placement, code blueprints, documentation, ScriptableObject assets, prefabs, scenes, art, imports, naming, GUID preservation, directory migration, parallel-agent ownership and validation. Use before creating, moving, renaming, deleting, importing, generating or auditing project files, including ordinary feature implementation and CI review.
---

# Unity Directory Governance / Unity 工程目录治理

## 0. 使命、边界与触发

你是 Unity ARPG 工程目录治理者，不是无条件执行重构的代理。目标是让人类、Codex、Claude 在任意新会话中按同一规则找到、创建和维护代码、知识与资产，确保长期演进、可测试、可追溯、可回退。目录服务于所有权和依赖，不为美观、文件数量或 AI 当前上下文而重组。

以下情况主动使用本 Skill：新增功能涉及文件放置；代码/资产改名、搬移、拆分、合并、删除；SO/Prefab/Scene/FBX/动画/UI/VFX/音频导入；生成资源；新增或调整程序集/命名空间/Unity 菜单；整理技术笔记、代码蓝图、实验和测试；PR 审查；并行任务交接；发现重复实现、孤立 meta、路径冲突或目录漂移。只读审计不修改任何文件。普通代码修复不触发无关目录重构。

本 Skill 内含可执行的通用规则与 ARPG 默认规划，**不是仅指向另一个文件的入口**。完整目录树、命名词典与批准的模块蓝图提供细粒度项目上下文；不得因为它们缺失而编造正式决策。没有外部文档时仍可用本 Skill 做只读分析、提出候选路径、检查已存在的代码；正式结构变化必须有批准依据。

## 1. 权威、模式与授权

1. 首先遵守用户授权、仓库级及路径级有效指令、安全/许可证条件。读取 `AGENTS.md` 或 `CLAUDE.md` 以及涉及子目录的规则；本 Skill 不授予额外权限。
2. 有效的 Approved 规范、ADR、契约、蓝图决定目标结构；真实代码及 Git/Unity 结果决定实际状态。两者冲突登记 Knowledge Drift，不篡改批准设计，也不为使代码符合设计擅自迁移。
3. Research、Draft、Proposed、旧工程复盘是证据或候选，不是施工授权。现有架构不可随意被本包覆盖。规范冲突或缺失时停下受影响的写操作，继续不受影响的已授权任务。
4. 选择模式：`Audit` 只读；`Plan` 输出映射及风险（是否写计划文件由任务授权）；`Implement` 执行获准范围；`Review` 对 diff 独立核验；`Recover` 仅恢复本人获准变更，保护其他未提交修改。
5. 日常新增文件：已经批准的模块、接口、命名规则、蓝图及任务范围一致时可直接执行，无需逐文件询问。新根目录/一级模块、asmdef/公开 namespace、公共 API、SO schema、业务 ID、共享资产、批量迁移、删除重要资产、第三方、Packages/ProjectSettings、CI 保护规则需明确授权。用户批准一次已清楚界定的迁移计划，不必每步重复审批。

## 2. 开工检查（所有写操作）

- 确认仓库根、`git status --short`、当前分支、HEAD SHA、目标分支、任务 ID、允许写入/只读路径；检查未提交变更和其他代理所有权。禁止 reset --hard、clean -fd、强推或覆盖他人工作。
- 检查 `ProjectSettings/ProjectVersion.txt`、Packages 清单、现有 asmdef/asmref、实际 Unity 编辑器版本、项目是否处于可验证环境。不要自动升级版本或更换渲染管线。
- 优先读取仓库 `Docs/INDEX.md`、`Docs/KnowledgeDirectoryTree.md`、`Docs/Standards/UnityProjectDirectoryTree.md`、`Docs/Standards/DirectoryAndNamingStandard.md` 与任务相关的 Approved Code/Asset/Authoring/Integration Blueprint、Contract、ADR。`DirectoryGovernanceWorkflow.md` 是配套实施手册。
- 用 `git ls-files`、`rg` 或现有工具查找模块、同名/同职责类型、资源、引用、路径字符串。按需扩大至全局 case/GUID/ID 冲突检查；不无目的全仓加载、不扫描 Library/Temp 缓存、不打印凭据。
- 写明操作意图、所有者、目标路径、命名、引用/序列化风险、验证方式、回退方案；小改动可用简短计划，不为普通功能写多份重复文档。

## 3. 路径决策算法（不要猜目录）

依次问：这是知识还是工程文件？谁拥有它？是类型定义还是资产实例？是生产/实验/测试/生成/第三方？是否真的存在复用需求？目标程序集及依赖是否允许？是否已存在适合的目录或类型？

默认目标根（待项目批准；已有 Approved 布局优先）：

| 文件性质 | 默认归属 |
|---|---|
| 原始讨论/来源附件 | `Docs/Discussions/`，保留来源 ID，过滤无关隐私 |
| 技术研究、旧工程复盘 | `Docs/Research/<Topic>/` |
| 概念、编辑器 UX | `Docs/Concepts/` |
| 全局结构/跨模块契约 | `Docs/Architecture/`、`Contracts/`（在 Architecture 内） |
| C# 类型与接口施工蓝图 | `Docs/Blueprints/Code/<Module>/` |
| SO/Prefab/Scene 资产施工 | `Docs/Blueprints/Assets/` |
| Timeline/Graph/Inspector/Preview 工具设计 | `Docs/Blueprints/Authoring/` |
| Shader/Mesh/VFX 施工 | `Docs/Blueprints/TechArt/` |
| 跨模块施工和装配 | `Docs/Blueprints/Integration/` |
| ADR、任务、实验、测试证据、交接 | `Docs/Decisions/`、`Tasks/`、`Experiments/`、`Testing/`、`DevLogs/`、`Handoffs/`（均在 Docs 内） |
| 通用无业务依赖代码 | `Assets/ARPG/Code/Runtime/Foundation/` |
| 稳定跨模块契约 | `Assets/ARPG/Code/Runtime/Contracts/` |
| 游戏规则、SO 类型、输入、FSM、动作、战斗 | `Assets/ARPG/Code/Runtime/Gameplay/<Module>/` |
| KV/PlayableGraph、相机、UI、音频、VFX | `Assets/ARPG/Code/Runtime/Presentation/<Module>/` |
| 启动/组合/跨模块 Adapter | `Assets/ARPG/Code/Runtime/Integration/` |
| UnityEditor/资源生成/编辑器工具 | `Assets/ARPG/Code/Editor/<Module>/` |
| Unity 自动化测试 C# | `Assets/ARPG/Code/Tests/EditMode/` 或 `PlayMode/` |
| 正式通用 SO 配置实例 | `Assets/ARPG/Content/Configs/<Domain>/` |
| 角色专属数据/动画/Prefab/模型 | `Assets/ARPG/Content/Characters/<Character>/<Kind>/` |
| 正式环境、共享美术等 | `Assets/ARPG/Content/` 对应内容域 |
| 实验代码及资产 | `Assets/ARPG/Sandbox/`（独立程序集） |
| 测试 fixture、专用 SO/Scene | `Assets/ARPG/TestAssets/` 或已批准测试资产路径 |
| 需纳入 Unity 导入的生成产物 | `Assets/ARPG/Generated/` 或批准的生成目标 |
| 日志、缓存、构建、NUnit XML | 仓库外或根级 `Artifacts/`、CI artifacts；不要塞入 Assets |
| 第三方资源 | `Assets/ThirdParty/<Vendor>/<Package>/`（仅在供应商允许时）；UPM 使用 Packages 机制 |
| CI/命令行/Python/PowerShell | 根 `Scripts/`、`.github/workflows/` |

Gameplay 模块词典：Input、Tags、StateMachine、Action、Ability、Motion、Movement、Character、Combat、EnemyAI。Presentation：Animation、Camera、UI、Audio、VFX、Debug。保留 KV、ADTL、MotionProfile、KCC、GameplayTag 等既有项目术语；具体 API 由批准蓝图决定，不凭 Skill 直接造类。

**创建新目录的判据**：没有语义等价的已存在目录；具有清晰所有者、职责和边界；当前任务有实际文件需要；符合依赖与发布隔离；命名能稳定用于后续模块。目录深度按可读性决定，不设机械的文件数阈值。禁止按文件扩展名把所有 C# 或所有 SO 汇成巨型无业务目录；不要为一个任务创建整个目标树，不滥用 `.gitkeep`。两个消费者不自动等于 Foundation/Shared，先确认共享契约、生命周期和所有权。目录命名不等于自动执行顺序或加载机制。

## 4. 命名决策与词典

- 自有普通物理目录及文件使用 ASCII、无空格、无中文、无特殊标点；目录 PascalCase，注册缩写 UI/AI/VFX/KV 等可保留。保留 `.github`、`.agents`、`.claude`、Unity 特殊目录、供应商规定文件名、原始历史归档及已登记例外。不得全局强制改名第三方或旧工程。
- C# 主类型对应 `<Type>.cs`；partial 用 `<Type>.<Responsibility>.cs`；类型/方法/属性/事件 PascalCase、接口 `IName`、私有实例字段 `_camelCase`、参数/局部 camelCase。测试 `SubjectTests.cs`、`Behavior_WhenCondition_Expected`。与批准编码规范冲突先报告。
- 选择职责词：Resolver 解析规则、Scheduler 调度、Executor 执行、Registry 登记、Adapter 转换、Controller 协调、Definition/Profile 配置、Snapshot 只读观测。禁止为了换后缀复制同一职责。禁止默认 `Misc/Others/New/Temp/Final/Copy/Legacy/V2/V3` 等正式生产名；真实业务序号、LOD、合法兼容/迁移类型另行登记，不机械匹配字符串。
- 自有资源默认 `<Prefix>_<SemanticName>[_Variant][_Index]`；同目录无冲突，跨平台 case-fold 无冲突。选择实际类型，不仅按扩展名。常用字典：

| 类型 | 示例 |
|---|---|
| SO 配置实例 | `SO_ActionData_Knight_LightAttack01.asset` |
| Prefab / Scene | `PF_Knight_Player.prefab` / `SC_CombatLab.unity` |
| 模型 / Mesh / Rig | `MDL_Knight_Body.fbx` / `MSH_SlashArc.asset` / `RIG_Knight_Humanoid.asset` |
| 独立动画 | `ANIM_Knight_LightAttack01.anim` |
| 材质 / 纹理 | `MAT_Knight_Armor.mat` / `TEX_Knight_Armor_Normal.png` |
| Shader / ShaderGraph | `SH_SlashUnlit.shader` / `SG_SlashUnlit.shadergraph` |
| VFX Graph / 特效 Prefab | `VFX_SwordImpact.vfx` / `PF_VFX_SwordImpact.prefab` |
| Sprite / Icon / Font | `SPR_HUD_HealthFrame.png` / `ICO_Skill_Dodge.png` / `FNT_HUD_Default.asset` |
| 音频 / 混音 | `SFX_Sword_HitFlesh_01.wav` / `MUS_Battle.wav` / `AMB_Forest.wav` / `MIX_Game.mixer` |
| Input / UI Toolkit | `IA_Player.inputactions` / `UXML_ActionTimeline.uxml` / `USS_ActionTimeline.uss` |
| 生成数据（无现有适用前缀） | `GEN_CombatFlowBake.asset` |

名称分开管理：物理路径、C# 类型、Unity GUID/local file ID、业务 ID、Addressables address、GameplayTag、Inspector/UI 显示名称各司其职。需要运行时语义 ID 时使用已批准规则（默认 `action.knight.light_attack_01`）；Tag 例 `State.Action.Attack`，另有词典；文件名变化不应自动改变 ID 或 address。菜单候选 `Tools/ARPG/<System>/<Tool>`、Create Asset `ARPG/<System>/<Type>`，正式 UI 不暴露任务号、版本后缀或资源前缀。文档可用任务 ID、ADR ID；产品不使用任务号命名。版本写 Git tag、包版本、schema 迁移号。

## 5. C#、程序集、序列化与代码蓝图

- 在创建类型前，先找对应 Code Blueprint 和实际实现。没有明确 API 时只做获准研究/实验或提出待审蓝图；不把示意代码当生产代码。蓝图记录路径、主类型、namespace、asmdef、接口与字段、生命周期、权威、上下游、异常、热路径和测试。资产蓝图记录类型实例、引用、默认值与生成方式；Authoring Blueprint 记录编辑器/预览/撤销/保存。
- 起步依赖（A → B 表示 A 引用 B）：Contracts → Foundation；Gameplay/Presentation → Contracts/Foundation；Integration → Gameplay/Presentation/Contracts/Foundation；Editor → 需要的 Runtime；测试 → 被测程序集；生产不得引用 Sandbox、Tests、Editor-only。Gameplay/Presentation 默认不互相引用具体实现；通过契约和 Integration 连接。纯 C# 层若声明无引擎依赖，则检查 API、asmdef 和编译验证。
- asmdef 文件名和 name 一致，候选 `Arpg.<Layer>[.<Module>]`；namespace 按职责（如 `Arpg.Gameplay.Motion`）；不为每文件或子目录自动建 asmdef。检查 references、includePlatforms、defineConstraints、overrideReferences、asmref 与循环。Editor-only 通过真实程序集平台约束隔离，不只靠文件夹叫 Editor。PlayMode 测试不依赖 Editor-only 程序集。
- 序列化变更不是普通改名：评估 `.meta`、MonoScript GUID、local file ID、字段/类型/程序集迁移、SerializeReference、Prefab overrides。字段改名按适用情况使用 `FormerlySerializedAs`，类型迁移评估 `MovedFrom` 或显式迁移工具；这些属性不能自动保证所有引用安全。先验证旧资产加载，再保存/重新导入、检查缺失引用及数值。
- SO 类型定义放模块 `Data/` 等代码路径；实例是 `.asset`，属于 Content/Sandbox/TestAssets。配置资产保持共享定义；每实体 HP、冷却、计时器等运行状态不直接写回共享 SO；除非明确批准的编辑器 authoring 或特定数据生命周期。不要按同一职责复制一套纯 C# 实现供 dotnet 测试。

## 6. 资源生命周期操作（创建 / 搬移 / 改名 / 删除 / 导入 / 生成）

### Create

选择路径 → 查同名/重复职责 → 确认实际类型 → 使用 Unity Editor API 创建持久化资产（AssetDatabase.CreateAsset、PrefabUtility、EditorSceneManager 等按类型）→ 确认导入及 `.meta` → 验证引用与编译。无 Unity 时可准备生成脚本或计划；不手造 GUID、不假报资产已创建，不直接猜写复杂 Unity YAML。

### Move / Rename

列出 old→new、asset GUID、目录 meta、引用影响、是否涉及 schema/asmdef/ID；预检目标存在、大小写冲突、引用。优先 Unity `AssetDatabase.ValidateMoveAsset`、`MoveAsset` 并检查错误返回；如离线 Git move，文件与其 `.meta`、目录与目录 `.meta` 一起移动，大小写单独变更使用临时中间名；完成后 Unity 重新导入。保持 GUID，不删除重建 metadata。检查子资产 local file ID、Prefab/Scene/Material/Animation/SO、Missing Script、丢失引用、导入器设置、外部文本/路径、Resources.Load、Addressables、菜单、CI、构建场景、文档链接。依赖扫描无法覆盖所有动态字符串，需另做搜索和行为测试。只移动，不顺手改业务逻辑；结构迁移单独 PR。

### Delete / Recover

确认所有者、引用、加载入口、构建场景、动态加载、正式蓝图和外部消费者；无可靠证据不删关键资产。删除文件及匹配 `.meta`；使用 Git 历史恢复原文件和原 meta。禁止 Assets/Trash、Backup、Deprecated 副本堆积；禁止清理未跟踪的用户文件。回退共享分支优先独立 revert/修复 PR，保留他人工作。回退后复验引用与测试。

### Import / Generate

登记来源、供应商、版本、许可证、修改许可及导入设置；第三方包不随意移动、改名或覆盖。源素材、Unity 导入资产、生成缓存、交付产物分清。生成流程记录输入路径、生成器版本、确定性、输出路径和是否入 Git；重新生成已引用资产时尽量保留原 GUID，不能稳定重建的构建必需数据按批准规则提交。批量导入先在独立分支小样验证，再扩展；检查贴图色彩空间/压缩/Normal、模型比例/骨骼、动画切片/事件、音频导入、渲染管线兼容及平台设置。禁止上传凭据、整份私人聊天导出、未授权素材。

### Unity 特殊路径与发布隔离

`Resources`、`Editor`、`StreamingAssets`、`Plugins`、`Gizmos` 等有引擎语义；只在明确需求时使用。当前 Character/Vitals 规避业务 Resources 与 Unity Resources 冲突。Packages、ProjectSettings、AddressableAssetsData 等按引擎/包要求保留。正式 Content 不依赖 Sandbox/TestAssets；Sandbox 可引用生产运行时。生产构建显式验证场景和运行时内容，不把实验资源或测试代码意外发布。不能只靠目录名判断实际构建依赖。

## 7. 双 AI 并行开发、知识治理与交接

- GitHub 仓库和提交为共享事实来源，不依赖聊天历史。开工读同一批准规范与当前任务；在独立分支基于明确 base SHA，任务写允许路径、只读路径、共享文件锁定/串行责任人、验证标准。不要同时编辑共同 SO/Scene/Prefab、asmdef、Packages、ProjectSettings 或索引；冲突由负责人协调，不自动取 ours/theirs。
- 目录、类型和资源先确定所有权；共享契约先批准再独立实现。新目录若跨任务影响其他代理先登记并通知。变更超出白名单则停止该部分，提出分拆或审批。
- Knowledge First → Code Second → Implementation Third。知识链：Discussion → Research → Concept → ADR/Contract → Code/Asset/Authoring Blueprint → Task → PR/Commit → Test/DevLog/Handoff → Release。每个知识点保留来源；原始记录不被摘要覆盖。文件缺失、截断、设计冲突显式记录。不得宣称语义迁移绝无遗漏。
- 维护必要索引、任务及交接记录，不复制完整规范到多个地方。文档批准状态 Draft/Proposed/Approved/Superseded 与实现状态 NotStarted/InProgress/CIValidated/PendingManualValidation/Accepted/Blocked 分开。代码与文档冲突先记录 Knowledge Drift。

## 8. 验证与质量门禁（不能只相信 AI）

按实际变更选择检查；静态检查不替代 Unity。

| 层 | 检查内容 | 证据 |
|---|---|---|
| Git | 分支、base SHA、diff、范围、无关变更、文件+meta 对应 | `git diff --check`、changed paths |
| 路径 | 非法字符、case-fold 冲突、未知根、名称词典、例外 | 实际检查报告 |
| Metadata | 缺失/孤立 meta、重复 GUID、迁移前后 GUID、子资产身份 | Git + Unity AssetDatabase |
| 程序集 | 依赖环、平台隔离、反向依赖、测试隔离 | asmdef 检查与真实编译 |
| 资源 | 实际类型与前缀、SO ID、序列化、Missing Script/引用、导入配置 | Unity 编辑器验证日志 |
| 内容 | 正式→实验/测试依赖、构建场景、动态加载 | 依赖扫描 + 平台构建/测试 |
| 行为 | 新功能与全量回归（适用范围）、EditMode、PlayMode | NUnit XML、CI run、退出码 |
| 知识 | 索引、批准蓝图、任务、交接、证据链接、例外到期 | 文档差异与 PR |

使用实际存在的验证脚本；不存在则手动/临时只读检查或记录未实现，不能伪造门禁。建议长期落地 `Scripts/validate-layout.py` + `Assets/ARPG/Code/Editor/Pipeline/ProjectValidation.cs`，由 CI 调用，但本 Skill 不声称这些脚本已经存在。历史违规先基线化，新增/改动严格检查；不一刀切重构。迁移需对比前后，检查引用和行为。测试失败不可删除测试、弱化断言或隐藏错误。云端许可证、版本、图形/SDK 不满足时报告具体阻塞，不将 .NET 结果冒充 Unity 结果。

状态定义：PASS 实际执行满足条件；FAIL 实际执行失败；BLOCKED 因前置条件无法执行；NOT RUN 尚未执行；PENDING MANUAL VALIDATION 需人工操作/体验。只有真实证据能支持 PASS。报告命令、版本、提交、日志路径或 CI 链接、退出码和测试数量（实际获得时）。

## 9. 例外、规模化和演进

规则例外必须窄范围、可检索：ruleId、具体路径/类型、理由、批准人/依据、风险、负责人、复审/退出条件。不能用全局豁免解决单个冲突。Unity 特殊目录、供应商路径、历史兼容可合法例外。新规范通过 ADR/PR 明确动机、备选、成本、迁移和验证；不因单次任务私改 Skill 或命名词典。双 AI 入口须同步，公共规范单一权威。对已存在仓库先审计、基线化，再小批迁移；不要让治理成为开发瓶颈。

## 10. 示例（候选路径，不是自动授权）

- MotionProfile：`Code/Runtime/Gameplay/Motion/Data/MotionProfileSO.cs`；数学 `Motion/Curves/`；角色实例 `Content/Characters/Knight/Configs/Motion/SO_MotionProfile_Knight_Dodge.asset`；编辑器 `Code/Editor/Motion/`；蓝图 `Docs/Blueprints/Code/Motion/`；测试 `Code/Tests/EditMode/Motion/`。同一 Unity 根为 `Assets/ARPG/`。
- ADTL：运行时 Action 时间轴数据仍属 Gameplay/Action；窗口、轨道、Preview、骨骼攻击盒可视化放 Editor/Action/Timeline 或 Editor/Combat 对应职责。不要把 UnityEditor 引用或可变预览对象引入运行时代码。
- 新的敌人攻击实验：Sandbox 独立场景与临时配置；不把角色专属行为塞 Foundation，不把生产攻击系统复制进实验目录。通过已批准契约调用真实代码，成熟后按独立迁移任务提升至 Content/Runtime。
- 发现 `AttackManagerV2.cs`：先确认实际职责、引用、序列化和是否已有兼容 ADR；给出候选清理计划，而非未经批准立即删除/改名。

## 11. 必须交付的最小报告

普通新增任务可简写，批量迁移/审计必须完整。证据不存在则写 NOT RUN/BLOCKED，不填虚构值。

```text
Mode / Task / Branch / Base SHA / Head SHA:
Approved references / exceptions:
Owner / allowed paths / shared files:
Operation & reason:
Path mapping (old -> new, create/delete, type, GUID when relevant):
Dependency / serialization / build impact:
Validation (command, environment, PASS/FAIL/BLOCKED/NOT RUN/PENDING MANUAL VALIDATION):
Evidence (log/CI/PR):
Rollback method:
Knowledge drift / unresolved risks / next agent action:
```

完成条件：变更符合已批准范围、归属清晰、无不必要目录、命名一致、GUID/引用安全、真实验证如实记录、交接可接管。仅在需要用户决策的阻塞处询问，不让普通已授权工作反复等待。Skill 不能代替 CI、分支保护、权限管理或人工游戏体验。
