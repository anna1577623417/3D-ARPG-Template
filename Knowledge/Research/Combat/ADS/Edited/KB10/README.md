---
id: ADS-KB-010
title: 从文字研究进入 ADS 的条件
type: Research
status: Draft
---
# Move 91～100 · 第一次写代码之前

**结论**　可以开始审阅 T00 基线和 T02 只读适配蓝图。正式工程改动仍待明确范围、修订 T01 并完成同提交回归。读者能恢复关键设计意图，不能由此推出旧资产已可迁移。

|Move|本批结论|核对材料|
|---|---|---|
|91|真实版本与原卡冲突，保留版本，提交修订建议|[基线与开工条件](Baseline.md)|
|92|两个独立配置共用一个子资源，Sandbox 仍在读|[引用明细](References.csv)|
|93|身份不能按文件名或浮点数传递|[准确身份](Identity.json)|
|94|按素材、装配和动作划分写入权，三份字段声明不拼接|[声明](Declarations.csv)|
|95|重定时、轨道触发、效果寿命分开|[适配研究](Adapter.md)|
|96|旧提示保留动作进度，另算源姿态|[十组数值](CueVectors.csv)|
|97|现有公开读口可先做兼容特征测试|[代码位置](CodeLookup.csv)|
|98|历史复演与可恢复样本分开核验|[素材目录记录](SampleInventory.csv)|
|99|独立读者回答四道题，识别到原问歧义|[独立复核](Reader.md)|
|100|T00 有审计证据，T01、T02、T11 均未验收|[条件和下一批](Baseline.md)|

## 回读与交接

先按[交接表](Handoff.csv)选问题，短号如 96a 查[本批证据](Evidence.csv)，跨批查[最新索引](EvidenceIndex.csv)。首两批另有 KB09/RequirementLookup.csv，历史原件仍在同分支 Raw/ADS.zip 或索引所指 git@提交/路径。zipPath 中 !/ 表示进入子包，行号从 1 起且包含两端。先回读原问和后续修订，再核对字段设计、原技术方案、数学推导和反例。索引行数含重复来源，不能换算为需求完成率。合订包不内嵌原始档案。

[验收场景](Acceptance.csv)是形式化预期，尚未执行。priorTestLeads 对应合订包 KB08/TestMap.csv 的邻近用例，不能替代新场景。验证范围见[静态报告](Validation.json)。本批保留历史状态，在 ads-inbox 的 ADS/Edited 增加 KB10 和两份 ZIP，追加共享入口。撤回时仅反向提交本批文档差异。未改工程文件或主分支。
