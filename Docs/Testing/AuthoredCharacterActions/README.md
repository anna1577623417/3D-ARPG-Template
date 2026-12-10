# 正式角色动作制作与验收

以 PR #33 的 644a520 为基线，在 PF_RobotExpressive 调用 SampleLocomotion(blend, phase) 驱动走跑；两个参数分别是走跑权重和归一化步态相位。角色只在动作前已处于移动输出时恢复采样。动作期间拒绝移动采样，完成或取消后按原权重和相位恢复。终态回调可以启动下一拳，旧动作清理时按当前实例检查所有权。

## 制作第二个动作

在 Project 面板创建 ARPG/Animation/Action Clip 资产或复制 SO_Punch。选择单次、无原生事件的 Clip，设置逻辑时长、归一化区间、速率点与显式 Marker。SO_QuickJab 使用同一份 Punch 骨骼数据的 10%–65% 区间，时长 0.35 秒，速率从 1 到 2，进度 0.5 交付 jab。打开资产 Inspector，点击 Preview action 并拖动 Action progress，根据积分映射的 Clip seconds 核对姿态。角色侧对选定资产调用 StartAction。两份资产调用相同代码。步态使用归一化相位，接触时刻与手感仍需人工标定。

## 事件与句柄

MarkedClipPlayer 提供独立的低层单目标播放接口。每次 Play 返回一个新句柄，传入同一 Clip 也会使旧句柄失效。循环以 Clip 的导入设置为准。该接口的 Marker 位置定义在 (0,1]；尾点 1 表示跨圈，起点通知可由 Play 成功触发。Advance 向调用方列表追加所有跨过的标记，Seek 静默定位；淡变期间旧源保留姿态贡献，事件权转到最新目标。角色动作继续沿用支持起点 Marker 的非循环 ActionMarkerCursor。两个接口各自有测试。

## 引擎范围

本批按项目负责人授权，在已安装的 Unity 6000.7.0b11（9a8d8be46479）使用现有 Library 回归。LTS 6000.7.0f1（ea2b73bb28cf）候选见 PR #34。资产采用普通 Unity 可序列化字段及数组，编辑器采样使用既有 Playables 与 PreviewRenderUtility。LTS 的导入器、序列化往返、预览场景求值及 NUnit 需另行实测。

实测源码 6813eeab03899e81a23a955c6b4e7e5d45382b1c。首次 EditMode 因隔离预览骨骼被剔除而失败（退出 2），设置预览 Animator 为 AlwaysAnimate 后，原姿态断言通过。最终全量 EditMode 32/32、PlayMode 35/35，两个进程均退出 0，无失败或跳过。.NET 20/20、退出 0；目录检查 123 个资产文件、0 项违规。相对此前基线新增 1 个 EditMode、3 个 PlayMode。人工 Inspector 拖动体验、LTS 原生运行和 Windows 环境仍待复验。

[首次失败](InitialEdit.xml) · [EditMode](EditMode.xml) · [PlayMode](PlayMode.xml) · [.NET](Dotnet.trx) · [日志节选](Editor.txt) · [基线比对](Comparison.txt) · [静态检查](Layout.txt)
