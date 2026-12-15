# 双 AI 目录治理操作流程（配套实施手册）

状态：Proposed。适用任何创建、移动、改名、删除、批量导入 C#/SO/Prefab/Scene/美术/文档的任务。Skill 只执行获准操作。

## 步骤

1. **Knowledge First**：读 `Docs/KnowledgeDirectoryTree.md`、`Docs/Standards/DirectoryAndNamingStandard.md`、`Docs/Standards/UnityProjectDirectoryTree.md`；按任务只读对应已批准蓝图/契约/ADR。找不到或未批准，报告并仅做研究或提案。
2. **Code Second**：检查 Git 状态、分支、提交、实际目录与现有类型；搜索重复职责和名称；确认目标 Unity 版本、程序集、资源归属与实际类型。禁止默认全仓扫描；重复名/GUID/依赖等必要全局检查可针对性运行。
3. **Plan**：输出新文件清单与 old→new 映射；写明所有者、路径、GUID（如已有）、引用影响、权限、风险和验证计划。新根/模块/程序集、公开契约、schema、批量重命名、共享资产、第三方、项目设置须获批准。
4. **Implementation Third**：只改任务允许范围。使用规范中的 Create/Move/Rename/Delete 流程。不要为了“美观”修改无关内容；不要批量生成空文件/空文件夹。禁止泄露凭据；不得擅改许可或 Unity 版本。
5. **Verify**：检查 diff、meta/GUID、大小写、命名、程序集及资源隔离。已存在验证脚本则调用；没有脚本如实记录，不声称门禁已实现。执行真实 Unity 编译、EditMode/PlayMode、必要构建和引用检查。无法运行标 BLOCKED/NOT RUN；不准删除测试或降低断言。
6. **Record & Handoff**：更新相关索引、任务、开发记录、交接，引用 commit SHA、PR、CI run、日志；报告新旧路径、测试、例外和未解决问题。代码与知识不符记录 Knowledge Drift，不擅自改写批准设计。

## 输出模板

```text
Task / Branch / Base SHA:
Approved blueprint / ADR:
Operation: Create | Move | Rename | Delete | Audit
Ownership / Allowed paths:
Planned or actual path mapping:
GUID preservation / reference impact:
Validation: PASS | FAIL | BLOCKED | NOT RUN | PENDING MANUAL VALIDATION
Evidence / CI run / commit:
Exceptions / next actions:
```

## Skill 自身验收

用新 Codex 会话和新 Claude Code 会话分别要求读取同一仓库内 Skill，执行只读命名审计。两者应引用同一权威规范、识别正确模块、不改文件、输出相同基本规则。再用隔离测试分支验证一次合规创建和一次故意违规路径的检测。若云端不自动发现 Skill，显式要求读取对应完整版 SKILL.md 和本文件。CI 权威检查必须独立于模型是否自动调用 Skill。

## 规范同步

两份完整版 SKILL.md 内容一致，内置通用规则与候选项目映射；具体项目的批准目录、命名、蓝图和 ADR 为施工依据。每次更新规范应同步检查两份 Skill，发现冲突时停止受影响的写操作并提出修订，不自行选择矛盾规则。
