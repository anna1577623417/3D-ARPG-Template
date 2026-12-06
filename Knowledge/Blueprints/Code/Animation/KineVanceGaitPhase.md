---
id: BP-KV-003-GAIT
title: KineVance 步态相位与滑步诊断
type: CodeBlueprint
topic: Animation
status: Proposed
source_agent: Codex
created: 2026-12-06
updated: 2026-12-06
---

# KV-03 · 步态相位与滑步诊断

`GaitCycle` 以每段 Clip 的归一化标记定义左右脚触地与 ToeOff。公共相位 0 表示左脚触地，0.5 表示右脚触地。两个相邻触地标记之间线性映射，允许 Clip 采样进度跨越循环边界。ToeOff 定义支撑窗口结束，窗口可跨 Clip 边界。Walk 与 Run 在同一个公共相位分别求 Clip 时间，再乘各自 Clip 时长。

`SampleSpeedBlendPhase` 接收调用方时钟，为已有双 Clip Mixer 采样。它保留速度权重。AnimationLab 用一秒一圈的合成时钟演示，速度为零时冻结时钟与诊断。正常业务相位速率留待 Movement 适配。

`FootSlipAccumulator` 累加相邻支撑采样之间的世界 X/Z 路径长度，以米为单位。窗口外的摆动和重新触地点不计距离。计算依赖采样频率，调用方应在足以捕捉支撑转换的固定步长下使用。AnimationLab 的 Marker 充当左脚代理，测量实际 Marker 世界位置，并可对诊断样本加 0.20 m/s 的人工偏移。正式角色脚部标记与手感待人工校验。

[执行任务卡](../../../Tasks/Animation/KV-03-GaitPhase.md) · [下一任务卡](../../../Tasks/Animation/KV-04-Preview.md)
