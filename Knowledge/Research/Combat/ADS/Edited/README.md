---
id: ADS-Edited
title: ADS Edited
type: Index
status: Draft
---

# ADS Edited

整理后资料。按来源增量维护正文、证据映射和最新完整研究书 ZIP。研究方案不自动成为架构决议。

## 技术资料整理阶段

[KB 01～10 入口](KB01/README.md) · [下载本批 ZIP](ADS-KB01-10.zip)。ADS-01.md 留作历史提案，当前只整理工程知识，不开发 Unity 功能。

[KB 11～20 动作、时间与派生](KB02/README.md) · [增量 ZIP](ADS-KB11-20.zip) · [01～20 文字合订 ZIP](ADS-KB01-20-Text.zip)

合订包保留两批独立编号及表格，省略首批清点脚本与原始材料。KB02 是当前续读入口。验收案例均为文字推演，未执行 Unity。

## 第一批意图补编

[从开发者原问到动作交接合同](Intent01/README.md) · [补编下载](ADS-Intent01.zip) · [含 KB01、KB02 和本次补编的文字合订包](ADS-KB01-20-Intent01.zip)

优先查原始方案、推导和修订，再评估替代方法。补编覆盖十个专题，整理了 59 组原文定位与 29 个待执行场景。当前仍为研究稿，未进入代码施工。

## ADS 回读要求与 KB 21～30

[本批入口与原件回读方法](KB03/README.md) · [字段位置](KB03/Fields.csv) · [证据定位](KB03/Evidence.csv) · [增量 ZIP](ADS-KB21-30.zip) · [含第一批补编的 01～30 文字合订包](ADS-KB01-30-Text.zip)

Codex 与 Claude Code 在确定 ADS 需求、字段、技术方案或优化前，先沿索引打开 [原始归档](../Raw/ADS.zip) 中对应的原问、字段原型、数学推导和后续修订。记录路径与行号，区分明确要求、研究候选、未决项及当前实现。实际工程规范和已批准的 ADR 仍然有效。后续从 KB31 接续。

## ADS 31～40 · 从动画装配到战斗裁决

[本批阅读入口](KB04/README.md) · [原文行号](KB04/Evidence.csv) · [字段原型](KB04/Fields.csv) · [交接与待确认事项](KB04/Handoff.csv) · [增量 ZIP](ADS-KB31-40.zip) · [含意图补编的 01～40 文字合订 ZIP](ADS-KB01-40-Text.zip)

接手时先读原问和后续修订。特别核对 ACD 与动作时长、AV 专题归属、CFG 晚窗以及四种预览能证明的事实。R30 旧稿需对照 AD30-REV-01～20。代码仅作静态对照，30 个验收场景尚未执行。后续从 KB41 接续。

## ADS 41～50 · 配对、运行记录与资产生产

[本批入口](KB05/README.md) · [交接表](KB05/Handoff.csv) · [ACD 历史状态](KB05/ACDHistory.csv) · [字段原型](KB05/Fields.csv) · [增量 ZIP](ADS-KB41-50.zip) · [含意图补编的 01～50 文字合订 ZIP](ADS-KB01-50-Text.zip)

确定字段或算法前，先回读原问、原始 ACD 台账、ACI 分期原型及后续修订。Q039 与 Q042 的迁移分期不同，旧 Cue 需按真实消费者核对。保留历史状态，不新增架构审批。30 个新增验收场景均未执行。下一批从 KB51 回到 R37～R41。

## ADS 51～60 · 普通攻击闭环与施工前复核

[阅读入口](KB06/README.md) · [任务复核](KB06/TaskReview.csv) · [施工前差异](KB06/Readiness.md) · [联合实验对照](KB06/JointEvidence.csv) · [增量 ZIP](ADS-KB51-60.zip) · [含意图补编的 01～60 文字合订 ZIP](ADS-KB01-60-Text.zip)

确定字段或算法前，按索引回读开发者原问、原型、推导及修订。R41 T01 的 2022.3 迁移与当前 ADR 002 冲突，维持 6000.7.0b11。本批只核对文字与源码，30 个验收场景尚未运行。后续从 KB61 复核未命中原件与合同差异。

## ADS 61～70 · 需求补查与代码开工条件

[本批入口](KB07/README.md) · [施工条件](KB07/Readiness.md) · [原文证据](KB07/Evidence.csv) · [设计演变](KB07/Changes.csv) · [增量 ZIP](ADS-KB61-70.zip) · [含意图补编的 01～70 文字合订 ZIP](ADS-KB01-70-Text.zip)

补查 30 个路径，恢复片段复制、节点内预览、KCC 责任边界及非线性时间算例。Agent 拟定方案前先回读原问、原字段与推导。旧 SO 仅作兼容性对照。下一批可写 T00～T02 的开工蓝图，待明确版本修订、适配范围和真实回归后进入代码。本批无 Unity 执行结果。

## ADS 71～80 · 共用刺拳的时间、绑定与换招

[研究入口](KB08/README.md) · [时间反查](KB08/Timing.md) · [字段差异](KB08/Reconciliation.csv) · [执行边界](KB08/Execution.md) · [增量 ZIP](ADS-KB71-80.zip) · [含意图补编的 01～80 文字合订 ZIP](ADS-KB01-80-Text.zip)

先回读原问、字段与推导。编辑器已有单值反查与停顿拒绝，正式 ADS 仍需表达可达性、区间与轨道策略。角色入口和底层替换权限不同。历史数据复算与本次运行分开记录。本批只研究，未启动 Unity。下一批建议研究请求到战斗回执的完整路径。

## ADS 81～90 · 第二拳什么时候可以开始

[本批入口](KB09/README.md) · [Agent 回查说明](KB09/AIReading.md) · [问题检索](KB09/QuestionRoutes.csv) · [跨批证据](KB09/EvidenceIndex.csv) · [增量 ZIP](ADS-KB81-90.zip) · [含意图补编的 01～90 文字合订 ZIP](ADS-KB01-90-Text.zip)

从二次输入追查派生、取消、准入、动作交接、命中回执与撤权。先查问题，再回读原问、原字段和数学推导。369 条跨批证据与首两批 59 条需求定位分列，存在来源重叠。11 个问题的术语检索只验证可定位性。30 个场景尚待实测，下一批建议继续研究 T00～T02。

## ADS 91～100 · 从研究进入工程的条件

[本批入口](KB10/README.md) · [基线与开工条件](KB10/Baseline.md) · [只读适配候选](KB10/Adapter.md) · [新读者抽查](KB10/Reader.md) · [跨批证据](KB10/EvidenceIndex.csv) · [增量 ZIP](ADS-KB91-100.zip) · [含意图补编的 01～100 文字合订 ZIP](ADS-KB01-100-Text.zip)

一名不带主会话历史的读者回查了四个问题，发现控制施加条件仍有歧义。建议保留 Unity 6000.7.0b11，先确认 T01 同版回归和 T02 只读边界。旧 SO 仅供兼容核对。字段与算法仍须回读原件，静态算例与旧实验均不计作新工程验收。
