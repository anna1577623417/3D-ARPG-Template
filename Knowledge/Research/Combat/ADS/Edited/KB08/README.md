---
id: ADS-KB-008
title: 一段刺拳如何在两个动作中保持各自的节奏
type: Research
status: Draft
---
# ADS 71～80 · 一段刺拳如何在两个动作中保持各自的节奏

作者用同一段刺拳制作普通攻击和快速派生，把后者从两秒缩成一秒。锁应默认闭合，手调的速率形状和按比例放置的轨道仍然有效。紧接着作者提出两个不同要求。其一，招式过半时打开取消机会。其二，拳头到达某个姿态时发出提示。**两者在匀速片段上可能重合，变速后往往分开。** 这也是首个适配研究要保护的区别。

[从旧资产到新职责](Boundary.md) · [刺拳数据与时间反查](Timing.md) · [请求、换招与验收](Execution.md)

## 71 · 资料和工程是否在谈同一套系统

- 研究依据包括 Q040 的原始提问、Q042 的 ACI 收敛稿、Q047 的 R41 题面、旧 ACD 决议记录与现行代码。原问明确了默认体验。资料中的 C# 声明仍是候选。研究状态和仓库审批分开记录。
- 工程快照为 ads-inbox 的 d508c4f10f44c653a0d50ba033a878c76bee02e1，main 为 7fe2936261d2579fd385d0b2602628ab102c31c2。Assets、Packages、ProjectSettings 无差异。ADR 002 与 ProjectVersion 锁定 Unity 6000.7.0b11。历史 T01 的 2022.3 迁移保留作冲突记录，建议以现行版本复现旧行为。未执行版本变更（71a～71e）。
- T00 的研究输入已补齐一部分，包括真实引用、历史对照和未决清单。T01 缺当前提交的实跑证据。T02 仍需批准范围。此轮只做文字、源码和历史数据研究，没有执行原档实验或 Unity 测试。

## 如何交给下一个 Agent

1. 用 [交接表](Handoff.csv) 按问题取 refs。查 [证据表](Evidence.csv)，先读开发者原问及修订，再回到原字段、算法推导和同一消费者。缺答不推断。未冻结的方法可以比较改进，必须用同一输入解释误差、成本和兼容性。
2. 路径相对 Knowledge/Research/Combat/ADS/Raw/ADS.zip。git@ 后是固定提交及仓库路径。尤其要使用 [ACD 原稿的历史提交](https://github.com/anna1577623417/3D-ARPG-Template/blob/f8061be3c01ae526074c4ba367483a543b7f2576/Knowledge/Research/Animation/KineVance/KV-DEV/Original/ACD.md)，本批基线的同路径无文件。按 UTF-8 去 BOM 后从 1 开始，包含两端，片段按列出顺序用 LF 拼接，不添末尾换行。
3. [原型登记](Fields.csv) 收录 82 条成员声明，同名、不同稿和内部存储均分开。先读 [跨稿差异](Reconciliation.csv) 再讨论字段。不得据此批量生成类、序列化布局或改名。
4. [验收规格](Acceptance.csv) 是后续可执行的判断条件。[现有测试定位](TestMap.csv) 只指向源码。检查历史值请用 [采样复算](TimingAudit.csv)、[时间格复算](GridAudit.csv)、[素材包核验](ArchiveCheck.csv) 及 [检查记录](Validation.json)。

增量包只含本批。合订包保留 KB01～07 和 Intent01。原始动画、运行数据文件及研究原包未打入新包。回退范围限本批追加的 KB08、两份 ZIP 和共享入口的新段落。
