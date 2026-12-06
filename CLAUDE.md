# 3D ARPG Template · AI 施工入口

## 每次代码施工必须执行：全局架构与设计完整性

用户要求在代码实现、修复、重构、Runtime/Editor、资产行为、系统集成、测试及代码审查时使用 `global-architecture-design-integrity`。**在制定施工计划和修改文件之前，必须读取完整的 [全局架构与设计完整性 Skill](Knowledge/Standards/GlobalArchitectureAndDesignIntegritySkill.md)**，不能只读本入口或之前的摘要。按 A0–A6 进行检查并记录所读修订、设计 ID、影响、实际验证证据和未完成项。自动 Skill 发现不可用时，直接读取该权威正文。

独立落位、模拟依赖、跨模块集成同时读取 [模块化并行开发 Skill](Knowledge/Standards/ModularParallelDevelopmentSkill.md)。先读 [Knowledge 总索引](Knowledge/INDEX.md)、[状态](Knowledge/STATUS.md) 和适用的批准 ADR/契约/蓝图。禁止将 Proposed 或 AI 建议自行升级为批准、为局部便利破坏全局边界、跳过必需验收、虚假标记完成。未经批准不修改共享契约、不自动合并 main。

## 兼容现有施工分支与工程规范

当前 main 与已有 infra/feature 分支处于 Knowledge 迁移过渡期。合并本入口时保留目标分支既有目录治理、协作、测试及更具体的规则，不以新入口覆盖旧规则；存在 Docs 时同时读取实际 `Docs/INDEX.md`、`Docs/README.md`、`Docs/Collaboration.md`、任务与状态索引及 `Docs/Standards/DirectoryAndNamingStandard.md`（以实际存在路径为准）。目录、命名、资产及 meta 工作继续使用 `unity-directory-governance` Skill（若已落位）。Unity 版本以批准 ADR 和实际 `ProjectSettings/ProjectVersion.txt` 为准，不假定 main 含 Unity 工程。Knowledge First → Code Second → Implementation Third。

旧活跃分支若未包含新 Skill，应从治理 PR/批准修订读取并记录版本，在授权范围内通过同步或独立集成任务纳入；不擅自重写工作树或修改他人正在施工的分支。仅研究/知识存档不自动施工代码。遵守 [仓库治理规范](Knowledge/Standards/RepositoryAndKnowledgeGovernance.md)；不提交秘密或商业素材原件。
