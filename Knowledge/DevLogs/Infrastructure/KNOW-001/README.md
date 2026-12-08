---
id: KNOW-001-MIGRATION-AUDIT
title: KNOW-001 知识库迁移前审查
type: DevelopmentLog
topic: Infrastructure
status: Proposed
source_agent: Codex
created: 2026-12-08
implementation_status: Blocked
---

# KNOW-001 · 知识库迁移前审查

本批以 `main@ff8f9255550600b119d6cf04c9dd3f4cadb6b221` 为文档 PR 基线。选择 KNOW-001 是因为上一批完成了 Action × KV 原生回归，PR #23 候选仍缺正式角色 Prefab、Clip 与接线契约。适用规范为 [仓库与知识治理](../../../Standards/RepositoryAndKnowledgeGovernance.md)、[批次协议 PR #6](https://github.com/anna1577623417/3D-ARPG-Template/blob/6306312653780d3540351a7d48977036189f263c/Knowledge/Standards/BatchedDevelopmentWorkflow.md) 与 [架构 Skill](https://github.com/anna1577623417/3D-ARPG-Template/blob/8845da7a1aefc809be5fd99826db721779c6856f/Knowledge/Standards/GlobalArchitectureAndDesignIntegritySkill.md)。本批写入范围限审查记录与 KNOW-001 任务、索引。

## 五周期执行记录

| 周期 | 状态 | 实际结果 |
| --- | --- | --- |
| 1 · 核对基础设施基线 | PASS | 复核 PR #1、#2、#3、#6、#22、#23 的 GitHub head/base 与工作区。PR #3 基于 PR #1，PR #2 从早期 main 独立分出，PR #23 包含 PR #3 的祖先。 |
| 2 · 盘点 Docs 与证据 | PASS | 四个固定提交含 151 个去重旧路径和 164 组不同路径/Blob SHA。保留 13 个较早修订的来源，用最新工程分支确定相同路径后续计划。 |
| 3 · 生成映射与冲突清单 | PASS | 对照 main 和 PR #6，得到 150 个候选目标、4 个已有路径冲突和 1 个显式索引归并。验证所有源路径和 Blob SHA 均可原样对账。 |
| 4 · 复核入口与工具 | PASS（审查） | 检查现有 Agent 入口、Skills、README、两个工作流及 Scripts。扫描 253 次可解析的相对链接，另记录 110 次字面 Docs 路径。架构分支存在 8 次条件兼容说明指向该分支不存在的旧 Docs 条目。 |
| 5 · 验证映射并交审 | PASS（审查） | 在虚拟目标路径集合中检查内链与大小写，故意移除 Unity 版本 ADR 验证缺项会被检出。真实移动与新会话加载待后续施工。 |

### 来源锁定

| 角色 | 分支及提交 |
| --- | --- |
| PR #1 目录治理 | `infra/directory-governance@60602f5c8da58b50fcabc94a35786e68f9238124`，31 个 Docs 路径 |
| PR #2 云端检查清单 | `docs/cloud-development-audit@6aa8754442b000503a06b6abe09bb378d43e2270`，1 个 Docs 路径 |
| PR #3 Unity 6.7 | `infra/unity-6-7@d838733dda28ff4109142ed3a6aee5175c1ac6c4`，42 个 Docs 路径 |
| PR #23 后续证据 | `test/action-kv-animator-handoff@d7e15d3aacc9f91e012a5d80a3cbf4f867badc79`，150 个 Docs 路径 |
| PR #6 在途 Knowledge | `docs/kinevance-development-plan@6306312653780d3540351a7d48977036189f263c`，用于并行冲突比对 |
| 架构入口 | `docs/global-architecture-design-integrity@8845da7a1aefc809be5fd99826db721779c6856f`，用于 Agent 文本引用审查 |

### 需要审定的合并点

- **四个已有目标。** `Knowledge/INDEX.md` 汇总旧 Docs README 和 INDEX。状态索引、任务索引、代码蓝图索引分别做内容归并，保留已有导航、审批状态与在途任务。此四项在 main 与 PR #6 均已存在。
- **决定和历史证据。** ADR 001 保留原适用语境，Unity 版本由已批准 ADR 002 决定。PR #2 的审查清单保留清单身份。现有历史 NUnit、TRX、故障日志与报告继续绑定原候选 SHA；早期文件修订可以通过提交和 Blob SHA 追溯。后续移动文件前复核公开范围及保留方式。
- **双 AI 入口。** 统一 Agent 入口中的 Knowledge 引用，同时保留旧工程分支需要的兼容入口。现行 Codex 与 Claude 目录治理 Skill 正文逐字节一致，两份都需随路径更新。架构分支的 8 次 Docs 字面未命中来自明确注明“存在 Docs 时”的兼容条款，其余 66 次未命中主要是规划目录模板和示例。静态命中情况只用于定位，不能证明新会话自动加载能力。
- **自动化范围。** 在所审计的 .github 与 Scripts 中未找到直接写死的 `Docs/` 路径。工程分支的 .NET 工作流仍对 PR 触发。Unity 工作流按其既有入口执行，独立 Unity CI 的可用性本轮未运行验证。更新路径门禁前核对实际 required checks，保留代码变更的原生验收条件。
- **公开范围。** main 树中有两个压缩包文件名带 `PRIVATE`。本批仅查看树元数据。公开仓库中的标记文件需要由负责人确认公开范围后再纳入一次性导入；文件名本身不足以判断内容是否敏感。任何移动方案都需保留来源并避免额外复制压缩包。

## 下一批迁移施工提案

待项目负责人批准本映射及公开范围后，以最新 `infra/unity-6-7` 为候选建立独立迁移分支。若基础设施 PR 的状态变化，先重新确认 PR base、当前 Knowledge HEAD 和目录版本。PR #23 仅用作后续历史证据来源，当前不拉入其运行时或测试分支。

1. 固定源提交和允许同步的 Knowledge 文件清单。在临时工作树先处理四个索引与状态冲突，正文审定后以小提交保存。
2. 迁移 PR #3 范围内的 Docs，先让相对路径和索引在隔离分支通过检查。PR #2 清单及 PR #23 的证据按各自分支集成节奏同步，提供固定 SHA 的导航。
3. 更新 README、AGENTS.md、CLAUDE.md 及两套目录治理入口。对 GitHub 说明固定历史 URL，并在仍需使用的旧路径放简短迁移指引。
4. 检查文件清单、审批状态、唯一文档 ID、所有历史证据 Blob、链接与大小写。安排 Codex 和 Claude Code 各自从新会话验证入口。若 PR 实际触及脚本或工程源码，按 INF 规范复跑其门禁。
5. 整理迁移 PR 和回退点。回退使用反向提交或保留的基线分支，按小批次恢复索引和入口。主线合并由项目负责人决定。

### 本轮证据

- [逐路径迁移表](MigrationMap.csv)
- [引用定位表](ReferenceAudit.csv)
- [机器汇总](Findings.json)
- [静态验证输出](Validation.txt)

盘点使用 `git ls-remote`、`git ls-tree -r -z <SHA>`、`git cat-file blob <SHA>`、GitHub PR 元数据及作用域内 `git grep`。相对内链检查覆盖扫描到的单行 Markdown 链接目的地，目标模拟使用路径集合，不改写或执行真实移动。锚点、Wikilinks、外部地址实时可用性及新 Codex/Claude 会话加载均 **NOT RUN**。本轮提交为只读审查成果，Unity 导入、编译与测试 **N/A**。全局架构复核为 Codex 自查，双 AI 独立复核 **NOT RUN**。

[返回 KNOW-001 任务卡](../../../Tasks/Infrastructure/KnowledgeIntegration.md)
