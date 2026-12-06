---
id: BP-KV-003-DIRECTION
title: KineVance 二维方向混合
type: CodeBlueprint
topic: Animation
status: Proposed
source_agent: Codex
created: 2026-12-06
updated: 2026-12-06
---

# KV-03 · 二维方向混合

以 [单轴速度混合](KineVanceSpeedBlend.md) 的手动采样和 Animator 所有权为基础。当前切片使用角色局部 X/Z 速度，单位 m/s，X 正值向右，Z 正值向前。Idle 放在原点，四个方向样本放在同一参考速度的四条轴上。该布局由四个共享原点的三角形构成。

## 权重与时序

令 `s = max(参考速度, |x| + |z|)`。Idle 权重是 `1 - (|x| + |z|) / s`，前、后、左、右依次取 `max(0, z/s)`、`max(0, -z/s)`、`max(0, -x/s)`、`max(0, x/s)`。这让五个非负权重总和为 1，超过样本区域的输入沿原方向投影到边界。

相同的样本配置会在更新速度时复用各自的采样时钟。改变配置会重建输入，从零开始。调用方可切回单轴混合、CrossFade 或 Stop。参考速度须为有限正数，速度两轴须为有限数。AnimationLab 提供两个方向滑块和五个权重读数，使用两段合成 Clip 验证可观察的姿态。

## 验收

以真实 Unity PlayMode 断言 Idle、斜向输入、边界投影和反向切换的权重与实际姿态，确认速度更新保留播放时间，拒绝非法输入时保留当前姿态。不同长度 Clip 当前按各自长度循环，步态相位待后续切片处理。

[下一任务卡](../../../Tasks/Animation/KV-03-GaitPhase.md)
