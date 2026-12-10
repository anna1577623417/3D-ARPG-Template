# ACTION-05 · 真实角色中断与重新启用

实测源码 cb6e98426080ad51e5a5e4fcb9dcb41c869b835f，基于 PR #31 的 257377d。使用同一 RobotExpressive FBX Model Prefab、Punch 和右上臂骨骼，在 PlayMode 实例化并推进至四分之一处，分别主动取消动作或停用整个角色。验证取消逻辑态、Animator 图释放和重复取消拒绝。重新开始 Punch 后向同一绑定发送旧 ID，断言新动作实例、进度和骨骼姿态保持不变，随后新动作到达末端 Marker 并完成。

本轮通过已有绑定调用测试夹具；角色装配入口对外发布终态、回调重入和销毁通知仍待批准及实施。本次重新运行了 .NET。场景视觉和手感待人工确认。

[定向 PlayMode](Target.xml) · [EditMode](EditMode.xml) · [全量 PlayMode](PlayMode.xml) · [.NET](Dotnet.trx) · [与上批报告比对](Compare.txt) · [目录治理](Layout.txt) · [Editor 版本与退出记录](Editor.txt)

Unity 6000.7.0b11 定向 3/3、全量 EditMode 31/31、全量 PlayMode 31/31；三个 Editor 进程均退出 0，无跳过。.NET 20/20，退出 0。上批基线用例全部保留，新增 2 个 PlayMode 参数化用例。复用原工程的本地导入缓存。

## Punch 双视角预览

[连续骨骼动图](PunchMotion.gif) · [第 8 帧静态图](PunchPose.png)。Blender 从本工程 FBX 的 Punch 动作按 24 fps 采样首尾共 21 个姿态，时间跨度 0.833 秒。正面与侧面共享同一采样时间。图中为可读性选取主要关节，左右颜色按角色自身定义。Unity 行为与回执的证据见上方测试报告。
