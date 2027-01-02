# 动画素材、移动混合与角色响应

想知道一拳为什么有两套时间，先读 [联合导论](00_Overview/System_Introduction.md)。想知道转身为什么会变成绕圈，直接读 [自由移动与锁定](07_Locomotion_Research/LOC-05_Turn_Pivot_Strafe.md)。准备开工先看 [本轮限制](09_QA/Final_Review.md) 和 [首批五个 Move](08_Construction_Plan/KV-DEV-05_Work_Packages.md)。

[贯穿案例 · 跑到一半，松手、反向、出拳又撞墙](00_Overview/Worked_Example.md) 把相位、速度、朝向和回调放回同一条时间线。

## 先读原理，再看工程

1. [ACD 卷](01_ACD/README.md) · 从原始素材、绑定和时间推到语义、轨迹、导入及版本。
2. [LMX 卷](02_LMX/README.md) · 从一次混合推到可中断起停、方向、距离、姿态与空间修正。
3. [开发史](00_Overview/Architecture_Decision_Introduction.md) · [未编号讨论](03_Historical_Development/Interlude_Research_and_Delivery.md)、[诊断与回放](03_Historical_Development/KV-DBG-00_Diagnostics.md)、[暂停的求值专项](03_Historical_Development/KV-ELS_Suspended_Research.md)。
4. [决议账本](05_Decisions/README.md) · [参考资料](04_References/Reference_Links.md) · [主张与证据](04_References/Claims_Evidence_Index.md) · [术语](00_Overview/Glossary.md)。
5. [当前实现](06_Engineering_Audit/KV-DEV-00_Current_Architecture.md) · [真实基线](06_Engineering_Audit/Baseline_Test_Report.md) · [差距与风险](06_Engineering_Audit/Risk_Register.md)。
6. [Locomotion 专题十章](07_Locomotion_Research/README.md) · [策划能力](09_QA/Design_Capability_Matrix.md) · [实验协议](09_QA/Experiment_Protocol.md)。

## 下一次执行

按顺序查 [路线选型](08_Construction_Plan/KV-DEV-01_Decision_Convergence.md)、[运行契约](08_Construction_Plan/KV-DEV-02_Runtime_Contracts.md)、[基础缺口](08_Construction_Plan/KV-DEV-03_ACD_Foundation_Gap_Plan.md)、[样本](08_Construction_Plan/Golden_Locomotion_Asset_Set.md)、[目标行为](08_Construction_Plan/KV-DEV-04_Locomotion_V1_Spec.md)、[依赖图](08_Construction_Plan/Dependency_DAG.md)、[工作包](08_Construction_Plan/KV-DEV-05_Work_Packages.md)、[制作验收](08_Construction_Plan/KV-DEV-06_Showcase_Acceptance.md)。[下一次任务书](08_Construction_Plan/Next_Execution_Prompt.md) 仅限第一包。

维护时从 [续编记录](00_Overview/Progress.md) 开始，按 [覆盖地图](00_Overview/Coverage_Map.md) 回查原文。[独立抽核](09_QA/Independent_Review.md) 和 [结构校验](09_QA/Documentation_Validation.md) 记录了验证边界。
