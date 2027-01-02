# KineVance · AI / Codex 实施交接指南

## 必须读取的输入顺序

1. [[00_从这里开始|总目录]]，明确研究上下文。
2. [[03_Decisions/DecisionLedger|Decision Ledger]]，识别 Proposed/未批准。
3. 任务相关的 `01_Book` 章节、`EvidenceMap.csv`、`90_Sources/Reports` 原始技术报告。
4. 如果要兼容旧工程，必须真正打开目标 Git commit 与 C# 源码；单凭 SkillRoute/CFG 旧文档不足以证明现况。
5. 读取目标提交的 `ProjectSettings/ProjectVersion.txt`、`Packages/manifest.json`、实际 API 和环境限制。历史 Unity 6.6 实验要单列兼容性验证。

## 工作包模板

```text
目的：实现/验证 [独立功能 ID]
输入：[文档路径、原始代码 SHA、Unity 版本]
前置依赖：[已完成的 GraphOwner / Playable / Test 基线]
必须实现：[可编译的最小闭环、错误与资源释放]
禁止：复制 Animancer 商业源码；让 KV Runtime 引用 ARPG 业务；把尚未审定的 ADR 当强制规范
必须交付：[源文件列表、测试、Profiler 证据、变更说明]
检验：实际 EditMode/PlayMode / CI 运行结果，不能用静态检查替代
未解决项：逐项列出，不允许自动填补猜测
```

## 推荐首批可验证任务

| 任务 | 输入 | 可验证输出 |
|---|---|---|
| K01 GraphOwner | 01.03 / 07.01 | Owned / Borrowed 生命周期测试 |
| K02 PlaybackInstance | 02.01 | 旧 Handle 失效与 Clip 重入测试 |
| K03 CrossFade | 02.02 | A→B→C 多次打断轨迹 |
| K04 TimeWarp | 03.03 | 积分及边界 EditMode 单测 |
| K05 AnimationMarker | 04.03 | Loop / Seek / Fade 事件隔离 |
| K06 PreviewSession | 05.02 | 按目标工程锁定版本编译并检查泄漏 |
| K07 Pose Matching | 06.02 | 纯 C# 搜索确定性基线 |

## 文件权威等级

- 原始问答：历史讨论事实（但不等于准确技术事实）。
- 独立技术报告：研究成果与代码静态核验说明（大多仍待 Unity 运行验证）。
- 研究设计书章节：本次编辑后的学习与工程判断，status=Proposed。
- 实验源码 ZIP：实验性实现，不能被当成现有商业插件产品。
- 第三方 Pro Package：保留授权边界的参考对象，不能改名复制发表。
