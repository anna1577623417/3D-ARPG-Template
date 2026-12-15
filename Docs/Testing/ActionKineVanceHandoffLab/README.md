# Action × KV · AnimationLab 单 Animator 交接演练

基线 PR #23 `d7e15d3aacc9f91e012a5d80a3cbf4f867badc79`，最终实测源码 `fa50e0a4a005b6ca2ff67bffa75d25918eed3dcf`。自查参考 `STD-ARCH-INTEGRITY-001@8845da7` 与 ACTION-05 的所有权和回执候选。源码改动限现有 Sandbox 和 PlayMode 测试，使用已有场景、实验 Rig、两段 Clip 和真实 Animator 图。正式角色装配仍未开始。

| 周期 | 实际结果 |
| --- | --- |
| 1 · 前置核对 | 核对远端 PR #23、跟踪资产与既有契约。未发现新增可用正式角色资产，选用原有动画实验 Rig。 |
| 2 · 接线演练 | 给 Action × KV Runtime Lab 增加 Locomotion 入口与步态单步。Action 接管前释放 Locomotion 输出。完成或取消后恢复同一 Animator 和先前的步态相位。 |
| 3 · 失败与回执回归 | 第一次编译发现遗漏 KV 命名空间，补充引用后定向用例 2/2。覆盖 AnimationEvent 拒绝后恢复图与姿态、动作结束与取消、末端 Marker、迟到实例拒绝。 |
| 4 · 正式角色输入单 | 更新 ACTION-05 任务卡，明确 Prefab、Clip、Avatar、Animator、根位移、回执和事件的确认项目。 |
| 5 · 全量验收 | Unity 6.7 从无 Library 的副本干净导入和编译通过，EditMode 31/31、PlayMode 28/28；退出码均为 0，失败与跳过均为 0。.NET 20/20；99 个资产文件、0 项违规。 |

## 操作步骤

打开 `SC_AnimationLab` 进入 Play，滚到 **Open Action × KV runtime lab**。在出现的面板中点 **Start / restore locomotion**，再点 **Step gait 25%**。记下 Gait phase 和 Marker Y。点 **Try native AnimationEvent**，查看拒绝回执以及相位和姿态恢复。点 **Start Drop**，以 **Step 0.25 s** 推进到结束，再点 **Start / restore locomotion**。最后用 **Send last old tick** 查看拒绝回执。开始第二次动作后用 **Cancel** 和 **Start / restore locomotion** 检查取消交接。

当前 Lab 的拒绝恢复是在现有启动接口抛出异常后重建 Locomotion 图。正式角色的只读预检、引擎异常恢复及自然过渡手感仍待契约确认。可操作面板由 PlayMode 从实际场景驱动验证，画面和操作体验未人工验收。

## 实际证据

[首次编译失败](InitialFailure.txt) · [定向 PlayMode](TargetedPlayMode.xml) · [EditMode](EditMode.xml) · [全量 PlayMode](PlayMode.xml) · [.NET TRX](Dotnet.trx) · [Editor 日志节选](Editor.txt) · [命令输出](Commands.txt)

[草稿 PR #26](https://github.com/anna1577623417/3D-ARPG-Template/pull/26) · [正式角色输入单](https://github.com/anna1577623417/3D-ARPG-Template/blob/097ca9234d4b0ffcdf919c5d4cb4c7a8c030b235/Knowledge/Tasks/Action/ActionKineVanceCharacterSlice.md)
