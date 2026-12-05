---
name: obsidian-research-book-weaver
description: 将已有长会话研究档案、技术文档、专题与插播重编排为可近乎连续阅读的 Obsidian 研究设计书。保留原始聊天与附件的不可变身份，按概念依赖重排主线章节，赋予稳定 ID、可调整章号、Obsidian YAML Properties、Wikilinks、上一章/下一章导航、专题旁注、修订与证据状态，并自动验证链接、覆盖率和来源哈希。用于“把会话资料变成有条理设计书”“重编号与专题归类”“整理 Obsidian 知识体系”“在保留原始证据前提下编辑研究书”的请求；不是普通备份 Skill，也不将研究建议自动批准为正式规格。
---

# Obsidian Research Book Weaver — 研究设计书重编排 Skill

版本：1.0.0（2026-12-04） · 工作语言：中文为主，英文类型与 API 标识原样保留。

## 0. 一句话目标

**将“按时间积累的聊天档案”变成“按知识依赖阅读的研究设计书”，同时维持到历史原件的双向可追溯性。**

输入一般是已通过 `conversation-research-archive` 归档的 ZIP、技术 MD、会话记录和来源清单；输出为 Obsidian Vault（或可嵌入现有 Vault 的子目录）、编排矩阵、验证报告。原归档是**历史证据层**，新书是**编辑解释层**，不得相互覆盖。

## 1. 必须严格遵守的约束

1. **两条轴**：时间轴记录真实原始会话顺序；知识轴按“前置概念 → 机制 → 设计 → 验证”组织章节。章节位置 ≠ 原始时间。保留两种索引，不丢掉任何已知轮次。
2. **三个身份**：`uid`（稳定不重用）、`chapter_no`（阅读编号可重排）、`turn_id`（原会话标识不可重排）。禁止把原始 `T003` 改写成 `CH03`，或将专题号当成稳定身份。
3. **原件不可变**：历史 MD、代码 ZIP、截图、聊天问题与回答整理稿一律按原始字节保存，计算 SHA-256。新书只新建编排笔记、旁注、导读、补遗和导航；如需改写概念，另建派生设计稿。
4. **事实与建议分离**：`SourceFact / Analysis / Proposal / OpenQuestion`；文档状态只可用 `Draft / Proposed / Approved / Superseded`，实现状态独立用 `NotStarted / InProgress / CIValidated / PendingManualValidation / Accepted / Blocked`。`Approved` 必须有明确批准证据；不能因 AI 多次重复就视为批准。
5. **不伪造原文**：原文完整、原文部分、整理稿（非逐字）、缺失、关联待确认、原件保真分别标注，缺失章节不可通过常识填补或虚构消息。
6. **可逐章阅读**：每章有“本章前提 / 本章问题 / 原始研究全文入口或嵌入 / 对应决议与未决 / 上一章、下一章”。主线阅读不强制跳至插播，插播在相关章后作为选读延伸。
7. **原先专题/插播标题保留**：存于 `source_labels`、`aliases` 与 `original_title`；新的分类依知识内容决定，不依赖“原来被叫专题还是插播”。若讨论补全核心概念，可成为主线章节；若只是案例，成为侧栏/补遗。
8. **先规划后重命名**：必须先输出 `classification-map.csv/json` 供核对；自助执行重排时保留变更日志和反向映射，决不以新文件名替代来源身份。
9. **先证据后综述**：用户没要求“更新技术事实”时不外查、也不擅自修正旧结论。遇历史互相矛盾，保留两者并在 `DecisionLedger` 记录 `conflict`。
10. **不泄露私人内容与版权源**：不把无关私人记录混入 Vault；来源是商业包时只能归档用户授权的私有副本，不把该包当作可公开分发的示例。

## 2. 输出概念：三层+一本书

```
ProjectResearchVault/
├── 00_从这里开始.md              # 单一入口、线性目录、完整性说明
├── 01_研究设计书/                # Book：按知识依赖重排的章节（唯一主线）
│   ├── 01_技术定位与基本架构/
│   ├── 02_动画求值与混合/
│   ├── 03_动作时间与空间运动/
│   ├── 04_编辑器与工作流/
│   ├── 05_工程化与测试/
│   └── 06_高级检索动画/
├── 02_专题与插播/                # Sidebar：技术细节、案例、修订、插播，可选阅读
├── 03_索引与决议/                # MOC、Decision Ledger、交叉主题、术语表
├── 90_原始档案/                  # 历史归档保真，无需改写文内原链接
├── 99_编排元数据/                # manifest、映射、哈希、验证报告、重编排日志
└── README.md
```

- `Book`（正式主线）解释“读者应该以什么顺序学会这套机制”。
- `Sidebar`（专题/插播/修订）提供可选深入，关联至少一章。修订与被修订原件同时保留。
- `Archive`（原件）回答“这项结论当时从哪里来”。原文文件、对话和附件放这里。
- `Index`（可追踪元数据）回答“现在采用什么、什么仍待验证”。
- `MOC`（Map of Content）人工设计目录，**不要把 Obsidian 全局 Graph 当作默认阅读入口**。

## 3. 命名、编号与 ID 协议

- 主线文件：`01-02_动画Graph所有权.md`，内部 `chapter_no: "01.02"`，`order: 1020`（整数；相邻章可留 10 间隔）。
- 旁注文件：`S-03-01_专题05_KCC与Flash.md`，内部 `kind: sidebar`、`attached_to: "[[...]]"`。S 号只为便于浏览，不表示它在历史上出现的时间。
- 不可变文档身份：`uid: KV-N-0012`，不随改章号、移目录、改标题而变；**章节编号与 stable uid 分离**。
- 历史来源：`turn_ids: [T001, T003]`、`source_ids: [A002]`。不能获得精确轮次时写 `[]` 和 `source_relation: unconfirmed`。
- `aliases` 保存原名称，包括“专题”“第十轮”“插播”，避免丢失过去习惯搜索词。
- 路径采用中文描述 + 数字前缀，Obsidian 默认可搜索；相同名称必须带唯一限定语。
- 一旦某篇笔记已经被引用，尽量不频繁改变 `uid`；确需更改文件路径，用 Obsidian 的自动更新链接机制或全库机械重写，再验收。不要用 `aliases` 冒充自动重定向。

详见 `references/metadata-contract.md`。

## 4. 对研究原件实施“知识依赖编排”的判定标准

先为每一份源材料建立一条 classification record。最少填写：原始路径、SHA-256、原始标题、原标签、历史轮次、核心问题、前置概念、输出知识点、后续依赖、证据状态、主要归属、建议位置、重复关系、冲突/修订关系、可信度及编排理由。

按下列顺序考虑：

1. **概念依赖**：先理解 PlayableGraph 再看 Fade；先理解时间域再看 TimeWarp；先理解 KCC 边界再看 Flash/地形侧补。
2. **问题链**：引入需求 → 现有技术事实 → 设计分歧 → 拟议方案 → 算法与接口 → 验证计划。每章应能回答一个清晰技术问题。
3. **信息负债**：读者是否在当前章遇到尚未解释的名词？若是，为术语添加短注释并链接后续章；不能为了“首次出现”强行把整篇高阶技术文档移到前面。
4. **内容覆盖**：重复材料选定一个主叙述入口，其他保留原文为侧栏或历史版本，标记 `updates` / `related`，不要无记录地删掉“过时结论”。
5. **稳定阅读路径**：主线推荐 8–20 章，每章统一前后文导航；专题旁注不强制打断正文；复杂补充可以在主文最后做选读入口。
6. **读者目标**：用户想要研究设计书，而非纯百科；每章末尾最好给出：现状、待定决议、待证实技术实验、下一章问题。

`kind` 可用 `chapter | sidebar | case-study | revision | reference | bridge | index`。`source_labels` 可以同时包含 `专题05`、`插播`、`第九轮` 等历史标签。

## 5. Properties / Obsidian 链接协议

每篇编排笔记使用 YAML Frontmatter，建议字段：

```yaml
---
uid: KV-N-0012
book: KineVance
chapter_no: "03.03"
order: 3030
kind: chapter
status: Proposed
implementation_status: NotStarted
evidence_status: mixed
original_title: "KineVance（动势）— API、时间映射与第八轮 Motion/KCC 源码评审"
source_labels:
  - 第八轮
aliases:
  - "第八轮：MotionProfile 与 KCC"
tags:
  - kv/book
  - kv/timing
related:
  - "[[02_专题与插播/S-03-01_专题05_KCC与Flash]]"
source_ids:
  - A011
turn_ids: []
previous: "[[01_研究设计书/03_动作时间与空间运动/03-02_时间映射与事件边界]]"
next: "[[01_研究设计书/04_编辑器与工作流/04-01_动画编辑器总架构]]"
---
```

- YAML 中的 Wikilink 要放在**双引号字符串**中，例如 `next: "[[路径/文件]]"`，否则 `[[...]]` 可能被 YAML 解析为嵌套列表。
- `tags` 必须为真实列表；不要用 `#` 写入 tags 属性值。`aliases` 也用列表。
- 主线链接 `[[路径/文件|显示名]]`、嵌入全文 `![[路径/源文件]]`、跳转到小节 `[[文档#小节|说明]]`。
- 表格内的 `|` 可能与 WikiLink 的分隔符冲突，使用 `[[文档\|显示名]]` 或改为普通 Markdown 链接。
- 推荐使用 Obsidian 内置 Properties / Backlinks；Bases 可作为**可选**的目录表、待决策看板，不将 Dataview、Templater 等社区插件设为必需依赖。
- Obsidian 改名自动更新链接只对其管理范围内文件有效；外部 Python 重命名必须重建全部链接并验收。

## 6. 编辑流程：AI 必须按 8 个 Gate 执行

**Gate 0 — Scope**：读取已授权范围与原归档规范；确认哪些会话属于本书、哪些来自其他项目。若没有原始聊天导出，不得声称“全部对话逐字完备”。

**Gate 1 — Inventory**：验证输入 ZIP，读取 manifest，列出全部源 MD、问答、附件；记录 SHA-256、源标题、来源与缺口。既有档案不能被新书覆盖。

**Gate 2 — Classification**：填写 `classification-map.json/csv`，每个原件必须落在主线、专题旁注、证据、未归属/待审之一。分歧不确定时不要擅自合并。

**Gate 3 — Dependency Plan**：规划主线章序和可选旁注；每章说明前置、主题问题、收获、关联。验证无无法解释的依赖环，至少有一条完整主线。

**Gate 4 — Reweave**：创建独立笔记、Frontmatter、上一章/下一章、相关旁注、决议引用、源文嵌入。原始文件完整保存在 `90_原始档案`；优先使用 `![[源文件]]` 来保持单一原件及全文阅读体验。

**Gate 5 — Synthesis**：只在有证据时添加简短章节导读/桥接；所有新分析标注“编者导读/非原始回答”；区分已批准和未确认。对技术错误与新说法使用 `Decision Ledger`，不要修改原技术文档。

**Gate 6 — Validation**：检验 YAML、唯一 ID、章节顺序、前后对称、所有新 Wikilink 存在、来源文件校验、每个原件有归属、缺失状态披露、ZIP CRC、危险路径、无泄露。

**Gate 7 — Handoff**：交付 Vault ZIP + 分类矩阵 + 验证报告 + 原始档案来源说明。陈述章节数、旁注数、原件数、损失与待核查事实；禁止把“通过静态验证”写成“Unity 实机测试通过”。

## 7. 增量修订规则（长期维护重点）

- 新研究先进入 `Research/Inbox`（或现有讨论档案），不要直接插入正式书。
- 更新分类映射后判断是补完现有章、增加选读旁注、插入新章，还是形成决议修订；必须保存来源链接与当前阅读顺序变更记录。
- `uid` 不变；`chapter_no` 和 `order` 可以重编排；历史 `turn_id` 和原技术文档 SHA 不变。
- 旧研究结论与新方案冲突时，写 `supersedes` / `challenged_by`，不要把旧源篡改为“已经同意”。批准权属于用户明确确认的规格。
- 对已有稳定 Obsidian Vault，先提供 `dry-run` 计划与映射，不直接大批量重命名；完成备份与链接验证后才 `apply`。
- 没有原始完整聊天时，书稿只能声称“基于现有研究技术原件的编排版”，不能声称完整历史原文。

## 8. 用户触发与执行提示

适用于：“把 ZIP 变成 Obsidian 研究设计书，专题和插播重排，生成目录、双链、Properties、可按章阅读的结构，返回 ZIP”。

默认做法：一次交付两个不同性质的产物：
1. **Skill 包**（本文件及模板脚本），用于后续复用。
2. **重编排的实际 Obsidian Vault**（对用户已上传的档案），用于检验当前方法是否可读。

无法取得某些源文件时，制作可获得部分和缺失报告；绝不因为原文不完整而伪造整轮聊天。生成后必须检查实际文件路径可访问才提供下载链接。

## 9. 参考文件

- `references/metadata-contract.md`：YAML 字段类型与来源状态词汇表。
- `references/classification-method.md`：专题/插播/修订升格、降格和定位规则。
- `references/obsidian-features.md`：Obsidian 双链/嵌入/Bases 与技术约束。
- `templates/Chapter.md`：主线章模板。
- `templates/Sidebar.md`：专题旁注模板。
- `templates/DecisionLedger.md`：决议修订表。
- `templates/ClassificationMap.csv`：编排映射列。
- `scripts/reweave_archive.py`：读取旧 ZIP + 编排 JSON，生成示范 Vault（标准库）。
- `scripts/validate_vault.py`：核对本 Skill 生成的 Vault。
- `examples/KineVance/classification-map.json`：本会话 v3 研究档案示范映射。

## 10. 软件兼容性依据

依照 Obsidian 官方帮助：`[[文件|显示名]]`、`[[文件#标题]]`、`![[文件]]`、`aliases`、Properties YAML 和可选 Bases 均为官方功能。详情见 `references/obsidian-features.md`。此 Skill 不依赖社区插件。
