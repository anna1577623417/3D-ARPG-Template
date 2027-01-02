# Decision Ledger · 重要技术结论与审定状态

> [!warning] 全部为研究阶段的 **Proposed** 或 OpenQuestion。没有用户审批来源就不能标为 Approved。

| 主题 | 当前方案倾向 | 依据章节 | 需要的验证 |
|---|---|---|---|
| 核心运行时 | Unity Playables，不强制 AnimatorController | [[01_Book/01_架构起点/01-03_动画插件架构与Graph所有权]] | 空 Unity 6.6 项目 |
| Graph 所有权 | Owned / Borrowed 分开，统一 GraphOwner | [[01_Book/01_架构起点/01-03_动画插件架构与Graph所有权]] | RigBuilder 协作、释放 |
| State 语义 | Clip / Plan / Playable / PlaybackInstance 分层 | 02.01 | 同 Clip 复播与重入 |
| CrossFade | 权重连续中断；惯性另研 | 02.02、02.03 | 高速多次中断 |
| Locomotion | BlendSpace + 相位 + 脚锁等，MM 可选 | 02.04、02.05、06.01 | Strafe、Stop、Pivot |
| Hips 与 Mask | 先原生 Layer/Mask，必要时 Weighted Job | 02.06 | 蓄力→全身攻击 |
| Action 时间 | ActionClock 和 ClipTime 分离 | 03.02、03.03 | ClipRange/快慢曲线 |
| 积分 TimeWarp | 以 Action u 定义速率曲线再归一化 | 03.03 | 数学端点/循环事件 |
| 角色位移 | MP 提出、KCC 最终裁决；Root Motion 可选 | 03.04 | Sweep/Slide/IK 顺序 |
| Flash | 有序离散重定位 + 落点 Resolver | 03.05 | 厚墙/桥梁/坡面 |
| 撞墙推进技能 | KCC 报事实，Action/CFG 选下一段 | 03.06、04.01 | 无双重阶段推进 |
| Route 与 CFG | 暂不决定完全合并；仅统一执行提交权 | 04.01 | 旧工程源码检查 |
| FootContact | Clip Marker + 混合去重，不直接触发伤害 | 04.03 | Walk/Run 双声问题 |
| 图编辑器 | UI Toolkit 主界面，Graph Toolkit 视图可换 | 05.01 | Unity 6.6 API |
| Preview | 隐藏预览 Scene / Playables Manual Evaluate | 05.02 | 安全性、释放、URP |
| MM 工程 | 先参考搜索与 PoseMatched 过渡，再 Burst | 06.02 | Unity 数据/性能 |

## 历史决议编号审计

- 早期总纲 ADR-001～018 是原历史讨论的**提案编号**。
- `ADR-019` 为 2D BlendSpace 的四角色审查，原文仍标 `Proposed`。
- 之后报告出现 ADR-045～049、050～059 等编号；**缺失编号不代表存在已批准 ADR 文件**。
- 本书编号 01.01 等是**阅读顺序**，不替代原 ADR 编号。
