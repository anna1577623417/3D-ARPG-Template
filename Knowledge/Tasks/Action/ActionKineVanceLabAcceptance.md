---
id: ACTION-03-KV-LAB
title: Action × KV Lab 组装与真实场景前置
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: NotStarted
source_agent: Codex
---

# ACTION-03 · Action × KV Lab 组装与验收

核对 ACTION-02 运行时组件候选、测试证据和契约审查状态。用独立 Lab 连接展示端，复用当前绑定的 ActionClock、ClipPlayback 和 Marker 结果。

- 用同一角色演示开始、暂停、恢复、替换、正常结束与禁用后重入。显示动作 ID、旧取消、新开始、Marker 与完成顺序。
- 验证重入指令、旧绑定消息和失败配置。确认绑定持有的图与预览、Locomotion 或普通播放的图按选定隔离方案交接。
- 以含原生 AnimationEvent 的 Clip 做拒绝用例。核对目标项目的动画资源政策和候选契约，完成授权审查后再进入真实场景。
- 记录可复现的 Lab 操作、实际 Editor/PlayMode、待人工项和 SHA，再更新下一张任务卡。

[上一任务 ACTION-02](ActionKineVanceRuntimeBinding.md)

## Lab 操作

打开 `Assets/Arpg/Sandbox/AnimationLab/SC_AnimationLab.unity` 并进入 Play，滚动到 **Open Action × KV runtime lab**。开启后创建右侧独立 Rig，旧动画、Locomotion 和 Editor 预览各自使用原有图。

1. 选 **Start Rise**，执行 **Step 0.25 s**，再 **Pause** 并步进。观察相同 ID 和保持的 Marker Y。
2. 选 **Start Drop**，观察旧取消先于新开始和起点 Marker。用 **Send last old tick** 发送旧 ID，观察拒绝和当前 Marker Y。
3. 连续步进到末端。观察末端 Marker 先于完成结果。使用 **Try native AnimationEvent** 检查拒绝时的 ID 保持。
4. 在动作进行中 **Disable binding**，随后 **Enable binding** 并重新开始。确认新实例 ID 以及旧实例拒绝。关闭 Lab 后原普通播放继续可用。

[下一张任务卡 ACTION-04](ActionKineVanceAdmission.md)
