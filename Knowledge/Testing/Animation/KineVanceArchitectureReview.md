---
id: VAL-KV-ARCH-001
title: KineVance 架构自审与设计追溯
type: Verification
topic: Animation
status: Proposed
source_agent: Codex
---

# KineVance 架构自审与设计追溯

## 上下文与边界

用户授权以最新 Skill 复查既有代码和继续 KV-05。读取权威标准 `STD-ARCH-INTEGRITY-001@8845da7`、模块化并行开发、实际工程目录规范和 Unity ADR 002。GitHub `main@f023f2b` 是知识库，实际工程沿用 Unity 6000.7.0b11 候选基线。旧分支按 Skill 指引读取治理分支正文，状态仍为 Proposed。[全局架构标准](https://github.com/anna1577623417/3D-ARPG-Template/blob/8845da7a1aefc809be5fd99826db721779c6856f/Knowledge/Standards/GlobalArchitectureAndDesignIntegritySkill.md)

审查对象为六个 KV 功能分支的 Runtime、Editor、AnimationLab 和测试。修复基于 gait `13f2880`。KV-05 基于预览 `d859734`，复用 Seek。组合候选把两条线放入独立分支验证。Runtime 拥有播放图、姿态及表现游标，Editor 拥有预览资源。Action、Movement、Combat 分别定义逻辑时钟、实际位移、命中与结算。当前使用 AnimationLab 合成输入。范围内写入 KV Runtime、Lab、相关测试、独立 .NET 编译条目及文档。共享业务契约和引擎版本保持既有约束。

追溯来源是 KV 阅读版 `34971d3` 的相关章节、报告链接与逐项证据表。覆盖限于以下消费链，原始对话完整性、武器表现、正式角色、真实跨模块契约和性能阈值仍有缺口。[研究书及原证据映射](https://github.com/anna1577623417/3D-ARPG-Template/tree/34971d30b4b18f55bcbd2ecb87c2680323b0250e/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook)

## 原子项与消费链

| 设计项 | 来源 | 代码及消费端 | 验证与余项 |
|---|---|---|---|
| KV-01 自有图和重播 | 01.03、02.01、07.01 | `ClipPlayback`，AnimationLab 与预览 | 旧候选真实回归；组合提交待 Editor 复验 |
| KV-02 淡出连续性 | 02.02「问题、结论与技术逻辑」 | `CrossFade`/Mixer，AnimationLab | 旧候选实测 A→B→C。发现循环输入跨末帧缺口，本轮修复并加用例 |
| KV-03 单轴、方向及相位 | 02.04–02.05 | `SetSpeedBlend`、`SetDirectionalBlend`、`GaitCycle`，Lab 合成速度与代理脚 | 单轴旧候选实测，方向与相位本轮重新编译，步态数学有 .NET 证据，角色滑步待实测 |
| KV-04 预览绝对时间与资源归属 | 05.02「预览角色必须直接进入 Preview Scene」 | `ClipPreviewSession` → `Seek`，Editor-only | 组合编译复验。活动场景、资源关闭、编辑器实采样待许可 |
| KV-TIME-01 动作进度积分 | 03.02、03.03「基准语义」「数学核对示例」 | `ActionClipTimeMap.SampleSeconds` → 实际 `Seek` | 研究样例和边界纯 C# 通过，原生姿态断言待 Editor |
| KV-TIME-02/03 Marker 顺序、实例隔离 | 02.01、03.03、04.02 | `ActionMarkerCursor` → AnimationLab 观察输出 | 跳帧、同刻顺序、重复进度与取消重播纯 C# 通过 |
| KV-TIME-04 跨模块时序 | 04.01、04.02 | 待 Action 契约与双方候选 | 真实动作、HitStop、循环与反向事件单独立项 |

每项的研究设计维持 Proposed。已有历史 Unity 结果按原提交有效。当前没有获得批准范围的完整实现分母，批准覆盖率为 N/A。

## 复查发现与处置

1. **高 · KV-02 时钟语义。** 速度混合退出到 CrossFade 后，旧循环输入被推进到 Clip 终点后夹住。修复在每个 Mixer 输入保留循环属性，快照和节点精简时一起移动。对照测试将旧片段从 0.75 秒推进 0.5 秒，预期环回 0.25 秒，并断言混合 Y 为 1.75。继续使用单一采样时钟，避免引入第二套播放状态。[修复 PR #15](https://github.com/anna1577623417/3D-ARPG-Template/pull/15)
2. **阻塞 · KV-04/KV-05 组合编译。** Git 合并试算定位到 Lab 及测试两处文本冲突。解决后首次程序集编译仍报 CS0103，预览 Seek 引用了混合分支已移除的 Sample。随后出现 CS0136，两个 Lab 控件局部变量重名。组合分支使单 Clip Seek 直接采样现有图，多输入状态明确拒绝 Seek。实验驱动切换模式时结束旧游标，所有原测试保留。[组合分支](https://github.com/anna1577623417/3D-ARPG-Template/tree/feature/integration-kv-playback-time)
3. **普通 · 证据时效。** 旧候选的 Unity 绿灯不能覆盖组合分支。原生 Unity 本轮仍退出 198，新增 PlayMode 和预览场景断言必须重跑。持续高频中断的活跃输入数与实际手感属于待验证风险，尚无批准性能预算。

## A0–A6

| 门禁 | 状态与依据 |
|---|---|
| A0 | PASS。核对基线、用户授权、新版 Skill 及工程配置。 |
| A1 | PASS。本轮六个功能分支和 KV-05 范围的追溯已记录。正式角色、性能与外部契约另列。 |
| A2 | PASS。用实际 asmdef 引用图检查八个独立或修复候选及组合目录，运行时到 Editor、Sandbox、Tests 的反向依赖和依赖环均未发现。 |
| A3 | PASS。实际代码落位，旧接口和既有测试保留。两种方案中采用映射与游标复用现有图，将正式 Action 接线留待合同审查。 |
| A4 | BLOCKED。纯 C#、引用程序集及静态通过，原生 Editor 因许可失败。 |
| A5 | SelfReview。已正向追溯和反向审查；独立复核 NOT RUN。 |
| A6 | 已提交候选和测试证据。正式合并及验收待真实复跑与用户裁决。 |

独立工作分支可逐个撤回提交。组合分支保留双方基线，供复跑和审查使用。下一次执行先恢复原生验证，再依据真实 Action 契约状态选择配对集成或未完成项。[KV-05 PR #14](https://github.com/anna1577623417/3D-ARPG-Template/pull/14) · [下一次任务卡](../../Tasks/Animation/KV-05-IntegrationValidation.md)

## 后续真实复验 · 2026-12-06

A4 的组合分支在 Unity Personal 恢复后已运行实际引擎用例。首次 EditMode 找到预览 Rig 进入普通场景的缺陷，已在 PR #16 修正并回填至预览分支。最终 `60660a8` 的 EditMode 26/26、PlayMode 15/15、.NET 15/15。上述时间点 A4 的独立模块验证已通过，真实 Action 配对、可视体验及独立审查仍按各自状态跟踪。

[失败复现与最终测试报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/a4ec7dfcbdf3237de840fb2760fe771a52bb02f8/Docs/Testing/KV-05-Provider/README.md) · [提供方验收任务](../../Tasks/Animation/KV-05-ProviderAcceptance.md)
