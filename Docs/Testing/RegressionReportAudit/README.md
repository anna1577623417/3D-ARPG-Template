# 全量回归报告交接核对

适用于向下一位开发者交付 EditMode.xml、PlayMode.xml 与一份 .NET TRX 的任务。审查者从已经验收的提交选取基线目录，独立取得候选运行产生的三份报告。用例允许增加。删除、更名或拆分基线用例需在 PR 中逐项审查后才能更新基线。

验收目标包括识别错用测试模式、局部运行、跳过用例、计数与明细冲突和文件缺失。工具仅核对报告内容；运行来源、候选 SHA、进程退出码与编辑器版本仍须通过对应运行日志核对。当前适用范围为工程使用的 NUnit 3 XML 和 VSTest 2010 TRX。

## 交接操作

准备两个独立目录，各自放入 EditMode.xml、PlayMode.xml 和一份以 .trx 结尾的测试结果。使用 Python 3 标准库执行：

```sh
python3 Scripts/audit-regression-reports.py "$accepted_directory" "$candidate_directory"
python3 Scripts/test-regression-report-audit.py
```

第一条命令逐套打印已通过的用例数和新增数。退出码 0 表示三套报告均通过且覆盖基线；退出码 1 表示至少一套缺失、损坏、未全通过或遗漏既有用例。第二条命令在临时目录复制测试输入，对工具本身执行回归。审查者必须独立选择可信全量基线。如果两端都选了同一份定向结果，内容比对无法发现基线本身不完整。

## 本批实测

从 PR #26 的 d220331 建任务分支，按全局架构规范 8845da7 复核输入、责任边界和失败路径。工具和故障用例提交 e2cadc0f8ef6c7691fc6214d5df06e16627dce1a 在独立干净 worktree 中运行。

| 检查 | 结果 | 实际范围 |
| --- | --- | --- |
| 跨批次比对 | PASS，退出码 0 | 从 ActionKineVanceHandoff 复制 FinalEdit.xml、FinalPlay.xml 并分别命名为 EditMode.xml、PlayMode.xml，连同 Dotnet.trx 作为基线；候选为 ActionKineVanceHandoffLab。EditMode 31 → 31，PlayMode 27 → 28，.NET 20 → 20。 |
| CLI 故障回归 | PASS，退出码 0 | 10 项。完整报告返回 0。剩余 9 项各返回 1，且各自指出受影响的测试套件。包含真实定向报告替代全量、错用模式、计数相同但测试被替换、跳过、失败、计数冲突、缺失与截断。 |
| 目录治理 | PASS，退出码 0 | python3 Scripts/validate-layout.py，99 个资产文件，0 项违规。 |
| 本批 Unity Editor、.NET 游戏测试 | NOT RUN | 本次改动范围为 Python 工具和交接文档；上表的 Unity 与 .NET 数量来自两个历史提交的归档报告。 |
| 正式角色接线 | BLOCKED | 缺正式角色与动作素材、经确认的 Animator 所有权和终态交接契约。 |

[跨批次比对输出](ArchiveComparison.txt) · [逐项故障回归日志](FaultInjection.txt)

下一批优先对首次新产生的全量报告执行交接，记录同次运行的源码 SHA、退出码和编辑器版本。正式角色输入获确认后，恢复 ACTION-05 的单角色导入与接线验收。
