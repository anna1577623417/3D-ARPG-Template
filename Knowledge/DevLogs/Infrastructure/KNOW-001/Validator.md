---
id: KNOW-001-MIGRATION-VALIDATOR
title: KNOW-001 迁移校验器交接
type: Verification
topic: Infrastructure
status: Proposed
source_agent: Codex
created: 2026-12-08
---

# KNOW-001 · 迁移校验器

本批基于 [审查草稿 PR #24](https://github.com/anna1577623417/3D-ARPG-Template/pull/24)，执行范围限只读校验器、固定来源清单和测试证据。工程资产和正式迁移仍待批准。

| 周期 | 结果 |
| --- | --- |
| 1 · 锁定基线 | 对照 PR #24 审查提交与 GitHub head。固定四个旧 Docs 候选和两个碰撞对照提交。 |
| 2 · 清单校验 | 核对每个源路径、Git Blob、活跃映射、大小写、显式合并、目标冲突标记和已记录的迁移引用。真实清单 164 行映射、150 个目标、0 错误。 |
| 3 · 候选树校验 | 用临时 Git 索引构造隔离目录树。逐项确认目标路径，并核对历史 XML、TRX 和日志等非 Markdown 证据的 Blob。 |
| 4 · 故障验证 | 真实执行 10 次预期失败，覆盖缺源、错 SHA、擅自合并、大小写冲突、过期引用、越界路径、缺候选对象、缺目标和改写 XML。缺目标通过当前未迁移基线与模拟删除 ADR 分别验证。 |
| 5 · 交付 | 提交校验器、使用方式与实际退出码，保留文档审批边界。 |

## 用法

在仓库根目录运行，Python 3 标准库即可。先获取 [固定来源提交](SourceRefs.json)，例如使用 `git fetch --no-tags origin <SHA>` 取得本地缺少的对象。

```bash
python3 Scripts/validate-knowledge-migration.py
python3 Scripts/validate-knowledge-migration.py --candidate-ref <迁移候选提交或树>
```

第一条检查审查清单。第二条还检查候选 Git 树。退出码 0 表示所执行检查通过，1 表示发现迁移问题，2 表示输入或 Git 对象不可读取。校验器读取 Git 对象与 CSV，候选检查不修改工作树。CI 配置未接入。后续的正式迁移 PR 可先手动执行此门禁，结果应关联其实际候选 SHA。

[实际执行记录](ValidatorRuns.txt) · [逐路径清单](MigrationMap.csv) · [迁移前审查](README.md)

临时树验证覆盖路径存在性及不可变证据的 Blob。正式 Markdown 重写、锚点、Wikilinks、Codex/Claude 新会话加载尚未执行。Unity 测试对本批静态工具为 N/A。下一批先复核文件映射、索引冲突解决方式与公开范围，批准后建立实际迁移候选并运行本校验器。
