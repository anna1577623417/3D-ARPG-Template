# KV-02 · 可中断 CrossFade 回归

验证对象为 `0de56b99f277624e5d35bf43d79b71f52ea7cc65`，代码基线为 KV-01 的 `c45ddaffa1631ea927cfe01f343bc2f13419a709`。从初始没有 Library 的干净检出导入，使用 Unity 6000.7.0b11 的 Linux Editor。

| 检查 | 结果与证据 |
|---|---|
| EditMode | 12/12，退出 0。[NUnit XML](EditMode.xml) |
| PlayMode | 8/8，退出 0。[NUnit XML](PlayMode.xml) |
| 静态治理 | 56 个资产文件，0 项违规。[检查输出](layout.txt) |
| 纯 C# 回归 | 3/3，锁定恢复。[TRX](Dotnet.trx) |

打断测试让 A、B 权重各为 0.5 时请求独立的第三段动画 C，验证请求帧姿态保持。半程权重为 0.25、0.25、0.5，实际采样 Marker 局部 Y 为 4.5；完成后只剩 C，Y 为 8。另一项测试覆盖零时长切换、同目标重复请求、非法时长和反复同帧打断的节点回收。

在 AnimationLab 中进入 Play，按暂停、CrossFade Drop、Step 0.25 s、CrossFade Rise，再步进观察采样。实际角色的视觉过渡以及持续高频中断的性能仍待测。

复验使用 `Scripts/validate-layout.py`、Editor 的 `-batchmode -nographics -runTests -testPlatform EditMode` 和 `PlayMode`（分别指定 projectPath、testResults 和 logFile），以及 `dotnet restore Dotnet/Tests/Tests.csproj --locked-mode` 后运行 `dotnet test Dotnet/Tests/Tests.csproj --no-restore`。
