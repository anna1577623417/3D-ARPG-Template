# ACTION × KV · 单 Animator 交接批次

基线 `f52333b1dee3bc7906158d6dd4ff6661b11b9c99`（PR #22），最终实测源码 `24ad05defd75e83ed2a31f3d1732098e891007e2`。自查参照全局架构 Skill `STD-ARCH-INTEGRITY-001@8845da7`。代码差异限 PlayMode 测试，使用真实 ActionClock、Animator、KV PlayableGraph 和已有 Sandbox Clip。图释放、再绑定以及相位恢复由用例主动执行。正式角色路由、外部终态通知与资产装配仍待接线。

| 周期 | 结果 |
| --- | --- |
| 1 · 占用守卫 | **PASS**，`7777a6d`。拒绝接管后原 Locomotion 仍能推进且动作 ID 未分配。[定向 NUnit](Cycle1.xml) |
| 2 · 输出交接 | **PASS**，`1abd87e`。同一 Animator 上从普通播放进入 Locomotion，移交给 Action，检出末端 Marker 与完成快照，释放后恢复原 Locomotion 采样相位。[定向 NUnit](Cycle2.xml) |
| 3 · 正式资源与契约审核 | **已完成审核，正式接线 BLOCKED**。跟踪资源仅有预览 Prefab 与 Sandbox Clip，缺正式角色和 Clip。身份路由、生命周期回执和正式接线契约待确认。 |
| 4 · 隔离替代项 | **PASS**，`24ad05d`。自然完成后仅有一次终态与末端 Marker，绑定销毁前保持末帧，销毁后释放输出，重建可复用数值 ID。正式角色代码未落位。[定向 NUnit](Cycle4.xml) |
| 5 · 全量回归 | **PASS**，`24ad05d`。真实 Unity 6.7 从无 Library 的工作树导入并编译。EditMode 31/31，PlayMode 27/27，失败与跳过均为 0，两个 Editor 进程退出 0。三个新增用例均在全量 PlayMode XML 中通过。.NET 20/20，静态资产校验 99 个文件、0 项违规。 |

[全量 EditMode XML](FinalEdit.xml) · [全量 PlayMode XML](FinalPlay.xml) · [.NET TRX](Dotnet.trx) · [Editor 日志节选及退出码](Editor.txt) · [.NET 与静态命令输出](Commands.txt)

原生验证命令为锁定的 Unity `6000.7.0b11` Editor，使用 `-batchmode -nographics -projectPath <worktree> -runTests -testPlatform <mode> -testResults <output> -logFile <log>`，三个定向周期分别附上对应测试名的 `-testFilter`。全量验证前清理该验证副本生成的 Library，复用可写的 UPM 缓存。.NET 使用锁定恢复与 `dotnet test --no-restore`。静态校验执行 `python3 Scripts/validate-layout.py`。

[草稿 PR #23](https://github.com/anna1577623417/3D-ARPG-Template/pull/23)
