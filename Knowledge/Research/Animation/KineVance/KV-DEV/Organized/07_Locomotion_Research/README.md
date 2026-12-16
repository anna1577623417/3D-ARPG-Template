# Locomotion 专项研究 · 从一脚制动到可控角色

假设玩家向前跑，松手后又迅速推向身后。录像里左右脚似乎摆动顺畅，玩家仍会觉得角色迟钝。原因可能很简单，运动层已经开始返跑，画面却在等 Stop 播完。也可能恰好相反，动画已转身，胶囊体还在向前。要区分这两种情况，必须同时回答**玩家要求去哪里、角色实际上去了哪里、画面让人以为去了哪里**。全卷围绕这个例子展开。

## 从故障进入

| 遇到的现象 | 阅读顺序与取证目标 |
|---|---|
| 看起来不连贯，暂时说不清原因 | [00 问题分解](LOC-00_Problem_Baseline.md) → [01 四种速度、两条运动路径](LOC-01_Intent_Motion_Facing.md)，先定位首次分歧 |
| 第二个角色不能复用动画 | [02 素材能力与兼容](LOC-02_Asset_Capabilities.md) → [03 参数、混合、步态](LOC-03_Parameters_Mixers_Gait.md)，查缺项和时间坐标 |
| 点按重播、急停后延迟、反向绕圈 | [04 起步与重启](LOC-04_Start_Stop_Restart.md) → [05 自由转身与锁敌](LOC-05_Turn_Pivot_Strafe.md)，查选择条件、轨迹和脚位 |
| 攻击后恢复旧方向、落地错帧 | [06 动作交接](LOC-06_ADS_Interruption_Recovery.md) → [07 腾空与落地](LOC-07_Airborne_Landing_KCC.md)，查输出权和接地来源 |
| 想引入距离匹配、足锁或惯性化 | [08 自适应算法](LOC-08_Adaptive_Timing_Pose_Spatial.md) → [09 可观测验收](LOC-09_Editor_Diagnostics_Acceptance.md)，先证明误差归因 |

## 如何使用证据

- **SOURCE** 指主仓库 [bc39889](https://github.com/anna1577623417/3D-ARPG-Template/tree/bc39889b5e898a4b29ac443392e8d474a5f25d40/Assets/Arpg) 的运行代码。行号以该版本为准。完整审计见[能力清单](../06_Engineering_Audit/Capability_Inventory.md)。实验分支 [cf5957a](https://github.com/anna1577623417/3D-ARPG-Template/tree/cf5957a71827815a53a611934d13d6d4bd525515/Docs/Testing/LocomotionRoutes) 比主线多一组路线测试与记录，未改变这里的 Runtime。
- **HISTORICAL** 是原讨论或指定版本旧记录。私有 GASP 档案只能由有权成员复核，相关数字均为历史测量。论文与引擎资料按各章 REF 链接回查，不能据此判断项目实现或资源许可。
- **USER** 是本轮任务及仍适用的表现要求。**INFERENCE** 为有条件的推演。其余设计、阈值、示例、字段和验收均属 **PROPOSAL**。本文不声明新增任何运行接口。每章 AT 指向待执行实验，状态 **NotRun**，未获新授权不得进入施工。章节所列前置是知识依赖，实施顺序见[工作包](../08_Construction_Plan/KV-DEV-05_Work_Packages.md)。

查资料时用完整编号区分两个 R 系列。ACD-06 与 LMX-01 的独立正文缺失，本卷对步态和 Mixer 的阐述依据现存代码、其他章决议及明确标识的推演。缺章恢复后应先对照命题，再决定是否修订。

[开始阅读 →](LOC-00_Problem_Baseline.md)
