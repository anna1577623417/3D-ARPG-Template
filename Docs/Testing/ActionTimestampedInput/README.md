# ACD · 卡顿期间的单次按键

[源码 cc009db](https://github.com/anna1577623417/3D-ARPG-Template/commit/cc009db1d78d94cc59083debad546e62b16c639e) 基于 [#80](https://github.com/anna1577623417/3D-ARPG-Template/pull/80) 的 8f99c47。Codex 只在 PlayMode/Animation 实验程序集修改 ActionWindowProbe 与 ClipPlaybackTests。原有 Runtime、SO、Prefab 与 GUID 保持不变。按本批提交逆序回退。

[Starter 对照视频，需私库权限](https://github.com/anna1577623417/GASP-Animation-Library/raw/6a223eaeae5391f0ac0d92917a1dd2731a7011a1/Reports/StarterTimestampedInput/Starter-Jab-Long-Frame-Input.mp4?download=1) · [脚本及逐帧记录](https://github.com/anna1577623417/GASP-Animation-Library/tree/6a223eaeae5391f0ac0d92917a1dd2731a7011a1/Reports/StarterTimestampedInput) · [18 轮结果](Results.csv)

## 技术结论

根据事件发生时刻判断，可以同时解决本实验中的漏按和误收。若只扩大输入窗，提前按下的无效输入也可能通过。两组使用上一批同一个 B 组刺拳配置和相同的后手直拳。根据[腕部参考点](Targets.csv)前 30 ms 至后 240 ms 的源片区间及速率积分 0.25p + 0.75p²，输入窗对应动作时钟 [0.6384983, 0.8646796) 秒。60 Hz 常规采样对应第 39 至 51 帧。

| 实验 | 按键秒 | 处理秒 | 判断时刻秒 | 结果 |
|---|---|---|---|---|
| A 帧末 | 0.6667 | 0.9 | 0.9 | 漏按 |
| B 拆步 | 0.6667 | 0.9 | 0.6667 | 接拳一次 |
| EarlyPoll 帧末 | 0.62 | 0.8 | 0.8 | 误收 |
| EarlySplit 拆步 | 0.62 | 0.8 | 0.62 | 正确拒绝 |
| Smooth 常规推进 | 0.6667 | 0.6667 | 0.6667 | 接拳一次 |
| LateSplit 拆步 | 0.89 | 0.9 | 0.89 | 正确拒绝 |

三种频率 30、60、120 Hz 结论相同。测试主动从 0.6 秒跨到处理时刻，模拟更新间隔。未测硬件卡顿。脚本按独立逆解检查显示时间、事件、动作时钟、窗口、缓存、接拳和完成情况，[2538 条显示记录](Verify.txt)含长帧期间的保持画面。视频仅展示 A/B。原速 2 秒再完整 1/3 速，慢放第 4 秒按键，第 4.7 秒恢复，第 5 秒第一拳结束，第 6.3 秒看后手伸展。素材取自 Unity PlayMode 的 Starter 蒙皮网格，242 次 BakeMesh，离线绘制。前 60 对网格逐点一致，之后 A 保持收势，B 启动直拳。[编码和姿态核对](Video.txt)

## 五项任务

| Move | 实测 |
|---|---|
| 31 帧末误判 | 同一输入窗，先用现有 Advance 加 TryPress 复现漏按及误收，保留对照断言。 |
| 32 时间戳 | AdvanceWithPress 接收单次事件相对步首的偏移秒数。先按原 ID 推进到事件，接收同刻标记后采样，再将余量交给仍属于原 ID 的动作。返回值仅表示当时接收。 |
| 33 边界 | 恰好开窗接收，恰好关窗拒绝。负值、非有限值和超出本步的偏移在推进前拒绝。 |
| 34 隔离 | 暂停期间不前进也不收新输入。前段取消、后段取消、完成回调启动第二拳均不将旧动作余量挪给新动作。旧 ID 重试不能消费第二次。 |
| 35 角色 | [EditMode 配置](Prepare.xml)与[PlayMode 采集](Capture.xml)分别通过，素材和采集代码仅加入独立导出副本。 |

## 验证与接入决策

[定向 19/19](Focus.xml) 已包含于 [PlayMode 106/106](PlayMode.xml)。[EditMode 58/58](EditMode.xml) · [.NET 30/30](Dotnet.trx) · [相对 #80 无遗漏](Regression.txt)。临时副本把时间偏移改为步长，7 例中 4 例捕获错误，[退出 2](Fault.xml)，还原并逐文件核对后全量通过。[命令摘要及退出码](Run.txt)。[稀疏工作区 155 文件](Layout.txt) 及[完整导出 167 文件](ExportLayout.txt) 均零违规。导出目录首次缺少 Git 上下文，后指定原索引与导出工作树重跑。重复 .NET 报告单独留存后按唯一 TRX 核对。保留原有 TagManager.asset 第 41 行解析警告。

建议继续实验。真实输入需要设备事件与动作时钟对齐，保证同一个边界事件只交付一次。此实现要求调用方已给出同一时间域的单个事件，没有接入硬件、多事件队列或跨动作自动补时。拆步会多一次动作推进，未测性能、手感及多角色开销。先验证同帧多次输入与去重，再决定是否引入正式输入契约。
