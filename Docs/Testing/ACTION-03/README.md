# ACTION-03 · Action × KV Runtime Lab

基线 `6701937`，实测候选源码 `a9ba54c902a4663ee33ab8626e9a439391e3b270`。沿用 `STD-ARCH-INTEGRITY-001@8845da7`。本轮仅修改现有 Sandbox 和 PlayMode 测试。生产 ActionClock、KV 和 Integration 组件由 Lab 直接使用。

| 验收 | 状态及证据 |
|---|---|
| .NET 既有回归 | 20/20，干净检出锁定恢复。[TRX](Dotnet.trx) |
| C# 对照 Unity 引用程序集 | 编译通过，包含 Sandbox 与新 PlayMode 用例。[输出](managed-api.txt) |
| 静态治理 | 99 个资产文件、0 项违规。12 个项目程序集引用可解析且无环。[输出](layout.txt) |
| 真实 Unity EditMode | 初次因当前云端许可证退出 198。[日志节选](Editor.Initial.txt) |
| 真实 Unity PlayMode | 本轮和 ACTION-02 新增原生用例待复跑。 |
| 画面与按钮体验 | 待人工验收。 |

新增 Lab 只创建一个独立可视 Rig。普通播放及 Locomotion 保留原 Animator，双图没有共享写入。Lab 显示旧取消、新开始、Marker 和完成回执。PlayMode fixture 从已有场景进入 Lab，验证暂停、替换、带原生事件的 Clip 被拒绝、禁用再启用及原 Animator 未被覆盖。新场景和正式角色 Prefab 的装配进入 ACTION-04 审核。

打开 `SC_AnimationLab` 进入 Play，在游戏窗口滚动到 **Open Action × KV runtime lab**。以 **Start Rise → Step → Pause → Step → Resume → Start Drop → Send last old tick** 对照姿态与回执。再步进至完成，测试禁用/启用、旧实例拒绝与 **Try native AnimationEvent**。

[代码 PR #21](https://github.com/anna1577623417/3D-ARPG-Template/pull/21) · [Lab 任务卡](https://github.com/anna1577623417/3D-ARPG-Template/blob/807fb479895957d1be8b5e21e6d08e7b81c10443/Knowledge/Tasks/Action/ActionKineVanceLabAcceptance.md) · [下一张任务卡 ACTION-04](https://github.com/anna1577623417/3D-ARPG-Template/blob/807fb479895957d1be8b5e21e6d08e7b81c10443/Knowledge/Tasks/Action/ActionKineVanceAdmission.md)
