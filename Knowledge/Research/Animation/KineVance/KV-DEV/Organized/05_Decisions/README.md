# 如何从一条历史主张找到本轮验证任务

先看 [版本对照](Historical_Baseline_Crosswalk.md) 与 [冲突裁决](Decision_Conflicts.md)，再以 [综合建议](Unified_Architecture_Baseline_Proposal.md) 选择当前应该证明的行为。实施许可单查 [授权边界](Implementation_Authorization.md)。某条原则有实现或单测时，也不能据此批准整轮迁移。

## 追一条具体变更

旧稿把“简单动画可以直接使用 Clip”写成 ACD-R017。原句没有点名 AD。后来的修订表把它解释为可能允许 AD 直绑，这一步含有推断。核对 [原句](../../Original/ACD.md#L1695)、[中间修正](../../Original/ACD.md#L2506) 和 [替代表](../../Original/ACD.md#L6794) 后，可以把争议缩小到调用场景。正式 AD 走使用配置，通用底层和预览器仍可直接接收 Clip。回归时分开检查“旧直放调用仍可用”和“正式 AD 的依赖方向”。只删一个重载解决不了后者，还会破坏前者。

若在 [全字段 CSV](Decision_Traceability.csv) 查询 ACD-R017，RawKey 对应原表第一列。OriginalLine 返回原稿，OtherEvidence 按顺序保留修订，HistoryBasis 标出状态出处，SupersededBy 指向约束继承者。RelatedIdInference 只表示同主题检索，不能用它替换原句。WP-07 / AT-07 是当前候选验证入口。漏掉上下文时宁可回到原段重读。

## 728 个预期编号，656 条原始候选

|卷|预期|原句|后文旁证但缺原句|仅范围|逐项入口|
|---|---:|---:|---:|---:|---|
|ACD|342|312|30|0|[定义与消费](ACD_Decision_Ledger.md)|
|LMX|366|324|0|42|[混合与移动](LMX_Decision_Ledger.md)|
|DBG|20|20|0|0|[诊断与采样](DBG_Decision_Ledger.md)|

- ACD 的 312 条含 AP-R001…012 十二个别名。776–787 保留原称，1681 建议同号迁名，其余 300 条来自 ACD 正文。总计 644 条普通原文和 12 条别名原文。原始候选表归并后没有重复主键。
- ACD-R163…192 的原句均为 Unknown。13 项仅能查下一轮方向或暂缓表（7196–7203、7209–7211，含四项成对合列），再有 11 项仅关联 V1.1 主题，171、173、176、178、184、189 六项仅可查历史状态。Reconstructed 保留合列内容，不能反推出 24 条独立原句。R177 在 7198 谈意图与实际速度，在 7829 与 R181 同谈选择与姿态处理，保留两处口径。
- LMX 752 仅继承 R001…012。895 继承至 R066，但 R037…066 的表和 LMX-01 正文均缺。13410 仅证实目录名，不能恢复主张。72 条正文空缺中没有一条以推演文本回填。
- 区分卷别后按表头首格严格匹配单号，含修正和方向复述得到 681 行。保留原始 AP 拼法有 13 个重现键、15 行额外命中。按别名归并后有 14 个重现键、16 行额外命中。按 SingleKeyTableLines 可复查每一处。范围与并列项单独保存，不用于这一计数。

## 状态列如何解释

历史设计先按 ACD 6528–6695 的明确编号清单赋值，136 Frozen、45 Accepted、6 Deferred、5 Superseded。其余有原句的候选 494 条为 Proposed，42 条 LMX 无法定位为 Unknown。第一次冻结自述的依据局限见 ACD 7592。原文称用户确认的几条仅有历史转述，保留该出处，不能扩大为写权限。所有综合处置均为 Proposed，理由、冲突、对象与关联按主题分析，细读时与原句合用。

实现栏依据 [当前源码](../06_Engineering_Audit/Capability_Inventory.md) 对有限入口判定，SourceEvidence 文件名与行号按该页目录前缀查找。Unknown 表示证据不足，NotStarted 限于受控工程未见该能力。Partial 仅覆盖已有路径。Implemented 说明相应实现存在，不代表经过完整产品验证。

[本轮证据](../06_Engineering_Audit/Test_Evidence.txt) 只支持纯 C# 具名测试。ComponentResult 标记具体子项，Verification 仅在原主张与测试断言直接匹配时标 Pass。例 ACD-R088 的异常样例覆盖全零、重复结点，但没有逐一穷尽所有非法输入，整条留 NotRun。Unity 两套运行均在许可处阻塞。所有条目 Authorization 为 AuditOnly。WP / AT 按工作与验收同号串联，历史工作包另见版本表。

## 新一批原稿到达时

先更新来源哈希和行图，按卷、命名空间、编号复核新表首格。新增同号、不同正文时保留两条出现记录及日期，不改旧证据。若补回缺章，在新批次记录与现有旁证的一致、修订或冲突关系，再独立核对实施许可和实测范围。
