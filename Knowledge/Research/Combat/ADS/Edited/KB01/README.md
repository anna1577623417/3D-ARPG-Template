---
id: ADS-KB-001
title: ADS 工程知识初审
status: Draft
type: Research
topic: Action
---
# ADS-KB 01～10 · 从研究原件到工程约束

**文字优先，范围已确认。** 后续只研究历史问答、文字技术文档、合同和其中的公式、代码说明。HTML、Python、JS 等实验附件只保留档案元数据，不分析、不执行，不计入待阅读工作量。JointLabs 只引用 R39 的文字记录。index_ads.py 是清点工具，不是研究对象。

**仅知识整理**。原件取自 ads-inbox 8458ab6 的 Raw/ADS.zip（原始提交 9705ae2），代码只读 main 7fe2936。先读 [架构、演变和时间合同](Review.md)，再看 [实际代码与待决事项](Audit.md)。结论没有自动批准权限。尚未实现或验收 ADS。

## 十步交付与取证入口

|Move|结果|查阅|
|---|---|---|
|01|495 个外层文件，31 个内包再含 25 个包。57 个 ZIP 全部 CRC 通过，未执行包中代码|[Archives](Archives.csv) · [Sources](Sources.csv)|
|02|188 份外层 Markdown，3,924,818 字符。按 Part 与原件日期索引，78 个带 UTC 的显式问题标题；不等于全部问答数|[History](History.csv) · [Questions](Questions.csv)|
|03|R41 的两份任务 JSON、23 份任务卡及 31 条依赖相符，均未批准|[Tasks](Tasks.csv) · [Edges](Edges.csv)|
|04|从 R41 回读到 R35，恢复 P/X/F 表，补 Q040 的 12 条 Fit 专项。244 项候选、122 条依赖、97 项开放问题|[Ledger](Ledger.csv)|
|05|32 条特选用户追踪记录。16 明确、14 研究范围、1 询问、1 冲突。check 是建议验收，ledger 是关联候选，不能把两者当成原话|[Requirements](Requirements.tsv)|
|06|从早期 Stretch 冲突回查时间权属，并追踪节点图、晚窗和版本矛盾|[Review](Review.md)|
|07|按生命周期拆解域权威。R41-X01～20 可反查专项任务，R39 联合实验与 R41 验收分列|[JointLabs](JointLabs.csv) · [Acceptance](Acceptance.csv)|
|08|12 个程序集、旧素材两例与预览、时钟、绑定、播放链路|[Assemblies](Assemblies.csv) · [Audit](Audit.md)|
|09|B1～B7 待决和缺文清单。原文 F 编号连续只代表登记完整|[Audit](Audit.md) · [Validation](Validation.json)|
|10|原件指纹、续读位置和离线复核脚本|[Inventory](Inventory.json) · [Checkpoint](Checkpoint.json) · [脚本](index_ads.py)|

**一条追踪示例**：在 Requirements.tsv 查 ADS-007 → Q040 第9行 → ACI04-S01-P03 → T03 → AC41-03。对照 Review 的 0.6→1.2 倍率样例及 Audit 中的 ActionClipTimeMap。BASE-01 为版本核对，BASE-02 为任务一致性。UX 和 TRACE 是编者补充检查，非历史 AC41 编号。

## 完整性和阅读范围

881 个文件路径含 ZIP 容器与副本，按字节 SHA-256 得 475 种内容，其中 455 种外层可见。firstCopy 是同哈希的首条索引，不表示年代或权威。20 种须进入内包才可见，分属 R19、R20 编辑器实验和 R41 Handoff 的 Archive/XZY三轴MotionProfile位移曲线.txt。该文本开头讨论逐段 EaseInOut 破坏整体节奏，留给 Motion 专项。原件保留全部副本。路径使用 !/ 标记每次进入内包，UID 按路径生成，改名需建别名。

本轮完成机器清点，选择性阅读问题、决议表、关键段落、交接文档及旧研究片段。未逐字精读全部 266 份含副本 Markdown。无时间的条目只按分卷归属，不能据文件排列推断时间。历史实验和 Unity 均未运行。研究索引不附原始聊天链接和附件。原始档案已含会话链接，公开分享前仍需复查隐私。

## 复核与续编

在有对应 Git 历史的仓库，从本目录运行 Python 3.10+。建议先复制到临时目录再运行，脚本覆盖同目录生成表，保留手编文档。仅对本次固定输入做断言，不使用 Python -O。新资料应另起批次并核对计数与编号变化。

```sh
git show 8458ab6:Knowledge/Research/Combat/ADS/Raw/ADS.zip > /tmp/ads-kb01.zip
python3 index_ads.py /tmp/ads-kb01.zip 7fe2936261d2579fd385d0b2602628ab102c31c2
```

本批推荐主力编程模型 High。下批 KB 11～20 同档，优先早期需求修订和身份冲突。机械解包只需标准库。未取得账户额度读数。
