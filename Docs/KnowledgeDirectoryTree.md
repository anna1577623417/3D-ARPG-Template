# ARPG 笔记与共享知识库目录树

状态：Proposed · 2026-12-03。此树是仓库目标布局，不要求生成所有空目录。Git 是版本权威；ChatGPT、Claude 会话是研究来源，不是最终规范。以当前项目重制讨论为基础，未对所有历史会话作无遗漏审计。

## 1. 仓库根目录

```text
ARPG-Template/
├── README.md                         # 人类快速启动
├── AGENTS.md                         # Codex 入口，读取共同规范
├── CLAUDE.md                         # Claude 入口，读取共同规范
├── .agents/skills/                   # Codex Skills
├── .claude/skills/                   # Claude Skills
├── Docs/                             # 唯一共享知识空间
├── Assets/                           # Unity 工程
├── Packages/                         # Unity 依赖
├── ProjectSettings/                  # 版本与工程设置
├── Scripts/                          # CI、命令行、目录治理工具（非 C# gameplay）
├── .github/workflows/                # CI / 回归 / 构建
├── .gitignore
└── .gitattributes
```

## 2. Docs 完整目录蓝图

```text
Docs/
├── INDEX.md                          # 全局入口、模块索引、权威文档路径
├── STATUS.md                         # 当前状态、阻塞、下一步
├── Roadmap.md                        # 里程碑、模块依赖、计划
├── Discussions/                      # 01 原始讨论，尽量原样保留
│   ├── ChatGPT/
│   ├── Claude/
│   ├── Attachments/                  # 对应原始技术文件/截图（筛除私人内容）
│   └── SourceManifest.md             # 会话 ID、消息范围、来源、哈希、缺口
├── Research/                         # 02 调研：证据、对比、实验假设
│   ├── DirectoryAndNamingResearch.md
│   ├── LegacyAudit/                  # 旧仓库固定 commit 复盘，非新版规范
│   ├── Input/
│   ├── Animation/
│   ├── StateAndAction/
│   ├── Tags/
│   ├── Motion/
│   ├── Movement/
│   ├── Combat/
│   ├── EnemyAI/
│   ├── Camera/
│   ├── Authoring/
│   ├── UI/
│   ├── Audio/
│   └── VFX/
├── Concepts/                         # 03 正式概念设计：为什么、做什么
│   ├── ProjectVision.md
│   ├── InteractionDesign/
│   ├── Systems/                      # 模块概念说明
│   ├── EditorUX/                     # ADTL/CFG/Workbench 视觉与交互设计
│   └── ArtDirection/
├── Architecture/                     # 04 全局结构、依赖、时序、生命周期
│   ├── Architecture.md
│   ├── DependencyGraph.md
│   ├── RuntimePipeline.md
│   ├── EditorPipeline.md
│   ├── ModuleRegistry.md
│   ├── DataOwnership.md
│   └── Contracts/                    # 跨模块接口/事件/数据契约
├── Blueprints/                       # 05 正式施工蓝图：如何做
│   ├── INDEX.md
│   ├── Code/                        # C# 施工蓝图，独立一级领域
│   │   ├── INDEX.md
│   │   ├── Foundation/
│   │   ├── Input/
│   │   ├── Animation/
│   │   ├── StateMachine/
│   │   ├── Tags/
│   │   ├── Action/
│   │   ├── Ability/
│   │   ├── Motion/
│   │   ├── Movement/
│   │   ├── Character/
│   │   ├── Combat/
│   │   ├── EnemyAI/
│   │   ├── Camera/
│   │   ├── UI/
│   │   ├── Audio/
│   │   ├── VFX/
│   │   └── Integration/
│   ├── Assets/                      # SO schema/实例、Prefab/Scene、绑定与导入蓝图
│   │   ├── DataAssets/
│   │   ├── Characters/
│   │   ├── Environment/
│   │   ├── UI/
│   │   ├── Audio/
│   │   └── Scenes/
│   ├── TechArt/                     # 材质、Shader、Mesh、特效技术蓝图
│   ├── Authoring/                   # ADTL、CFG、SLD、ATG（候选术语）及编辑器蓝图
│   └── Integration/                 # 跨模块施工顺序、迁移与验收蓝图
├── Decisions/                        # ADR：决策、备选、取舍、变更记录
├── Standards/                        # 可执行的统一工程规范
│   ├── DirectoryAndNamingStandard.md
│   ├── UnityProjectDirectoryTree.md
│   ├── CodingStandard.md             # 待编写
│   └── AssetPipeline.md              # 待编写
├── Tasks/                            # 06 经批准蓝图拆出的施工任务
│   ├── INDEX.md
│   └── <MODULE>/<TASK-ID>.md
├── Experiments/                      # 实验问题、参数、结果、结论
│   └── <MODULE>/<EXPERIMENT-ID>.md
├── Testing/                          # 测试计划、回归矩阵、人工验收
│   ├── TestStrategy.md
│   ├── RegressionMatrix.md
│   └── EvidenceIndex.md              # SHA + CI run + artifact 地址
├── DevLogs/                          # 07 追加式开发记录
│   └── <MODULE>/<TASK-ID>/
│       ├── Request.md                # 实际 AI 输入
│       ├── AgentOutput.md            # 输出/执行摘要或原文索引
│       ├── Changes.md                # 实际 diff、提交、文件
│       └── Verification.md           # 日志、测试、已知问题
├── Handoffs/                         # 双 AI 交接，链接到任务与提交
├── Releases/                         # 稳定版本与迁移说明
└── Templates/                        # 文档模板（不属于正式规格）
```

`<MODULE>`、`<TASK-ID>` 是占位符，不创建字面目录。编号只用于文档、Issue、测试追溯；不出现在类名、正式资产名、菜单或用户界面中（动作连招段数等真实语义编号例外）。目录名称保持英文；内容可以中文撰写，保留英文标识符。

## 3. 代码蓝图的实际粒度

一个可独立实施并验证的功能对应一个蓝图；大型系统可拆多个蓝图，不把数百个类各拆一份文件。模板见 `Templates/CodeBlueprint.md`。

例如：`Blueprints/Code/Action/ActionLifecycle.md` 描述 Action 生命周期、时间权威、状态机和调度器边界、候选类/API、依赖与目录、错误处理、序列化字段、性能要求、测试及实施步骤；SO 实例配置细节另链接 `Blueprints/Assets/DataAssets/ActionData.md`；编辑器工作区交互另链接 `Blueprints/Authoring/ActionDataTimeline.md`。不在三处重复维护接口定义。

## 4. 追溯链与状态

```text
Discussion 消息 ID → Research 证据 → Concept → ADR / Contract
→ Code/Asset/Authoring Blueprint → Task ID → PR / Commit SHA
→ Tests / CI run → DevLog / Handoff → Release
```

文档头标记 `status: Draft | Proposed | Approved | Superseded`（不是进度）；实现状态另用 `NotStarted | InProgress | CIValidated | PendingManualValidation | Accepted | Blocked`。只有用户批准的规格进入正式施工。证据区分 `SourceFact`（原始代码/测试事实）、`Analysis`、`Proposal`、`OpenQuestion`。历史记录不覆盖，修订通过 Git/ADR；代码与批准设计冲突时记录 Knowledge Drift，不自动把错误实现提升为规范。

## 5. 旧会话迁移与双 AI 协作

先清点相关会话并保存原始记录，按消息或段落 ID 建索引；逐条记录提取项、重复项、非项目内容与待审查项。另一个 AI 做独立覆盖审计；有附件缺失、长会话截断或互相冲突须标记。没有原始材料不得声称无遗漏。保留原始存档但移除非项目私人信息，不将整个账号导出直接入库。

开工：读 INDEX → Standards → 已批准 Concept/ADR/Contract/Blueprint → 核对实际代码 → 任务。交付：记录变更和验证、更新 STATUS、交接文件引用 SHA/PR。研究建议不能越级进入源码。新目录提案走 ADR 或明确批准，不由 AI 自行长期改写规范。
