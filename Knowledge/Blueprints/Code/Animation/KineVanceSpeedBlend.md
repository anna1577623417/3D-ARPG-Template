---
id: BP-KV-003
title: KineVance 单轴速度混合
type: CodeBlueprint
topic: Animation
status: Proposed
source_agent: Codex
created: 2026-12-05
updated: 2026-12-05
---

# KV-03 · 单轴速度混合

研究书 02.04 给出 Walk 和 Run 的参考速度 2 和 4 m/s。本切片把已经测得的局部单轴速度交给 KV。未来 Movement/KCC 提供真实速度，当前 AnimationLab 的滑块提供合成输入。

## 计算与时序

调用 `SetSpeedBlend(slow, fast, slowSpeed, fastSpeed, speed)`。速度和阈值均为 m/s，两个阈值严格递增。高阈值 Clip 的权重等于 `clamp((speed - slowSpeed) / (fastSpeed - slowSpeed), 0, 1)`，低阈值 Clip 取互补权重。例如速度为 3 m/s 时，两段各贡献 0.5。负阈值允许表示一个轴上的反向移动。零速度的姿态取决于提供的样本和阈值；需要静止姿态时把 Idle 放到零速度样点。

首次绑定或更换样本对时从头采样。保持同一对样本并改变速度时立即更新权重，保留两段 Clip 的时间。Advance 以秒推进各自时间并按各自长度循环。Stop 回收自有图。Play 可直接退出速度模式；CrossFade 可以从当前权重进入单目标淡入。

## 验收和后续

- AnimationLab 保持暂停，拖动 Synthetic speed 或点击 Sample walk / run blend，使用 Step 推进并观察 Marker 高度。
- 自动化验证覆盖速度低于、处于、高于阈值时的真实姿态，改变权重时的时间保留、循环、方向反转、错误输入以及退出至 CrossFade。
- 两份实验 Clip 表达可量测的位置曲线。二维方向选择、步态接触相位、支撑脚滑步和角色实机表现仍需独立验收。

[KV 开发总规划](../../../Architecture/Animation/KineVanceDevelopmentPlan.md) · [前一切片的 CrossFade 蓝图](KineVanceCrossFade.md)
