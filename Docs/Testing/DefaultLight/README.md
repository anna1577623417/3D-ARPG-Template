# 默认演示 · K125 轻击 01

[前跑](KV-ForwardRun-Knight-LightAttack01.mp4) · [后跑](KV-BackwardRun-Knight-LightAttack01.mp4) · [跳跃](KV-Jump-Knight-LightAttack01.mp4) · [后续计划](../../Tasks/KV-MOVE.md)

基于 #46。Unity 6000.7.0b11 验证 c6f431197ef25d2eb5f1651b3504e844b8eccb06。三排为纯移动、K125、MASK-02 混合。0–2.4 秒侧面常速，随后斜前方半速。各组 72 帧，30 Hz，第 12 帧开始轻击，第 56 帧开始退出。使用 Starter 实测网格离线着色。头颈采用移动局部动画，仍继承胸部旋转。

默认入口为 KnightPreview_DefaultLightAttack。K125 GUID abc8a6e598f141d4795c3393460c5609。K103 只作固定握姿校准和独立回归。没有调整手指、预制体、正式游戏角色或移动功能。保留之前的局部手指重叠。

[编辑器日志摘录](Editor.txt) · [PlayMode 62/62](PlayMode.xml) · [EditMode 32/32](EditMode.xml) · [.NET 20/20](Dotnet.trx) · [回归](Regression.txt) · [目录](Layout.txt)。退出码均为 0。沿用现有云端工程与 .NET 已编译程序集。对比 #46 增加三组默认轻击，原有用例全部保留。未验收连续转向、实机手感或干净机复现。

复现沿用[私有输入与生成方法](../KnightRelease/README.md)，需同时具备 K125 与 K103。KV_KNIGHT_CAPTURE 输出 K125，KV_RELEASE_CAPTURE 可另设独立空目录输出 K103。使用上批 Renderer.zip 中的 readmesh.py 与 render.cpp，K125 改用本目录的 render.py。不要提交原始网格、贴图或预制体。
