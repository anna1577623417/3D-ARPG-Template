---
id: BP-KV-004
title: KineVance 独立 Clip 预览
type: CodeBlueprint
topic: Animation
status: Proposed
source_agent: Codex
---

# KV-04 · 隔离 Clip 预览

`Tools/ARPG/Animation/Clip Preview` 打开预览窗口。项目内可选用 AnimationLab 的 `ANIM_MarkerRise.anim` 或 `ANIM_MarkerDrop.anim`。拖动时间滑块可查看合成 Marker 的局部位置和预览画面。

`ClipPreviewSession` 通过 `PreviewRenderUtility` 拥有独立相机与预览场景。使用 Unity 生成的 Editor-only 预览 Prefab，通过 GUID 定位资产，并直接克隆到该预览场景。Animator 关闭 Root Motion 与 AnimationEvent。预览复用 KV-01 的 PlayableGraph，通过 `Seek` 按 Clip 秒数采样，范围定为 0 到 Clip 时长。

更换 Clip、关闭窗口或程序集重载时释放旧图，再销毁预览 Rig 和渲染工具。构造异常也进入相同释放路径。Editor 程序集只供编辑器和 EditMode 测试使用。编辑器窗口验证与正式角色 Prefab 的兼容性分别验收，本次可视 Rig 为合成 Marker。

验收检查取 0、中点、末帧和向后拖动的实际姿态，同时比较正式场景的活动状态、根对象数与脏标记。重复打开和拒绝无效 Clip 后，预览场景数量应返回原值。

[下一张任务卡](../../../Tasks/Animation/KV-05-ActionTime.md)
