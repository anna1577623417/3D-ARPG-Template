---
id: KNOW-001
title: Knowledge 知识库与 Unity 基础设施集成
type: Task
topic: Infrastructure
status: Proposed
source_agent: ChatGPT
created: 2026-12-03
updated: 2026-12-09
implementation_status: InProgress
---

# KNOW-001 · Knowledge 知识库与 Unity 基础设施集成

## 目标

读取 main 最新 Knowledge 与其中的 Standards/RepositoryAndKnowledgeGovernance.md。用户明确要求 Knowledge 为唯一笔记根目录，按内容与架构主题分类，来源 Agent 记录在文件元数据。Unity 工程根目录保持现状。

## 工作

1. 检查当前分支、干净工作树、main 最新 SHA、PR #1/#2 及 infra/unity-6-7 的依赖关系。不得打断其他任务或覆盖未提交工作。
2. 在经授权的基础设施分支同步最新 main 的 Knowledge。明确 PR base，不创建无意义的长期 develop 或 Agent 专属分支。
3. 只读盘点旧 Docs 全部内容、测试证据、索引、入口规则、Skill、脚本和 CI 中的路径引用。列出一对一迁移映射，保留历史 SHA、证据和用户批准状态。重复内容归一，冲突待审批。不得擅自删除 Docs 或原始资料。
4. 提交迁移计划供用户批准；批准后使用 Git 移动文件并更新相对链接、AGENTS.md、CLAUDE.md、Skills 和 CI。保留原有 Unity 资源、GUID、版本升级工作，不做无关重构。
5. 实现或提议轻量 Knowledge 校验：元数据、唯一 ID、链接、目录、公开安全、重复资料。与现有治理检查器衔接；不让知识-only PR 触发昂贵构建，也不允许代码变化通过知识-only 路径绕过真实测试。
6. 新开 Codex 与 Claude 独立会话，验证从 Knowledge/INDEX.md 按主题找到共享规范和蓝图。报告实际读取范围、来源和缺口。
7. 提供手机上传、普通 clone、sparse checkout、本地 Unity 接管指引。若 main 保护改变快速上传规则，遵守保护，不擅自调整权限。

## 验收

- 迁移前后文件清单、来源与证据可追溯，所有链接和入口实际验证。
- 不再长期并存两套权威知识库；旧路径仅用于历史定位或迁移指引。
- 每个实质笔记来源 Agent 已知则注明，未知则 Unknown；不按 Agent 建根目录。
- 代码变更按需执行真实 Unity 6.7 回归；仅知识变更记录实际知识检查结果，Unity 不适用时说明。
- 独立 PR，真实提交、验证报告、阻塞与用户审批事项。不得自动合并 main、升级引擎、改仓库可见性或安全策略。

## 分项进展

已完成[迁移前盘点（PR #24）](https://github.com/anna1577623417/3D-ARPG-Template/pull/24)、[映射校验与故障注入（PR #25）](https://github.com/anna1577623417/3D-ARPG-Template/pull/25)及[新环境双检出与操作交接](../../Handoffs/CloudRecovery.md)。Linux 干净恢复已验证；Windows 和手机界面操作待人工验证。源文件公开范围、四处目标冲突和正式迁移范围仍需批准。新 Codex、Claude 会话的独立发现与执行仍待验证。
