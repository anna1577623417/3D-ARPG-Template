# ACD · 刺拳结束时是否接后手直拳

基于 [#79](https://github.com/anna1577623417/3D-ARPG-Template/pull/79)，[实测源码 700e48f](https://github.com/anna1577623417/3D-ARPG-Template/commit/700e48fdd583d8e2b72d81e0e3004f9b4967b131)。本批将实验接收方接到真实 CharacterActionPlayer，限定在 PlayMode 动画测试程序集。未改运行时、SO、资产和 GUID。按逆序撤销本批证据与测试提交即可回退。

## 从时机到动作

[Starter 视频，私库登录后下载](https://github.com/anna1577623417/GASP-Animation-Library/raw/3206eca3a024159e562bfc1d51978b9381adf5d6/Reports/StarterBufferedCross/Starter-Jab-Buffered-Cross.mp4?download=1) · [采样、渲染脚本与逐帧表](https://github.com/anna1577623417/GASP-Animation-Library/tree/3206eca3a024159e562bfc1d51978b9381adf5d6/Reports/StarterBufferedCross) · [12 轮数据](Results.csv)

上一批两拳均按预设播放。本次只有满足条件的测试输入才能在第一拳自然结束时启动第二拳。两组使用同一 Starter Armature、UAL Jab 和 Cross。每个动作 1 秒，速率从 0.25 线性升到 1.75。刺拳左腕在角色局部 Z 最远的采样点 T 位于原片约 0.4333 秒，对应动作时钟约 0.6667 秒。[测量点](Targets.csv)只作时机参考，未测碰撞。

攻击窗口为原片 [T−60 ms, T+60 ms)，A 输入窗为 [T+60 ms, T+240 ms)，B 为 [T−30 ms, T+240 ms)。B 多出 90 ms 原片时间。每次 Advance 之后采样输入。下表按 60 Hz 从 0 起计，关闭帧排除。

| 条件 | 输入窗口 | 按键帧 | 第 52 帧仍有缓存 | 第 60 帧 |
|---|---|---|---|---|
| A 相邻 | [44,52) | 40 | 否 | 保持收势 |
| B 重叠 | [39,52) | 40 | 是 | 启动直拳一次 |
| B 不按 | [39,52) | 无 | 否 | 保持收势 |
| A 晚按 | [44,52) | 48 | 是 | 启动直拳一次 |

30、60、120 Hz 各四组。按积分进度 0.25p + 0.75p² 的逆函数独立核对 1692 条采样记录，共 6 次接拳，6 次保持。视频只展示 A/B，先 2 秒原速，再整段 1/3 速。慢放 4 秒看按键，5 秒看交接，6.3 秒看直拳伸展。A 保持最后一帧便于观察，没有主动回待机。两组前 60 个姿态顶点相同。Unity PlayMode 的 BakeMesh 共记录 242 个网格样本，离线绘制，未做插帧。[编码核对](Video.txt)

## 验收与限制

| Move | 实测 |
|---|---|
| 26 单次缓存 | 当前动作运行中且输入窗开启时接受，关窗后保持至自然完成。暂停保留已收输入，拒绝新输入。 |
| 27 边界 | 半开区间 [0.25,0.75) 测 0.125、0.25、0.5、0.749、0.75、0.875。 |
| 28 重复输入 | 拒绝第二次按键，先清状态再通知接拳。仅在临时测试副本去掉 Pending 拦截，三条窗内用例均捕获重复接收，[6 项中 3 项按预期失败，退出 2](Fault.xml)。还原后全量通过。 |
| 29 动作归属 | 取消、禁用清除缓存，旧 ID 无效。较早回调已开启新动作时，旧动作不能继续接拳。 |
| 30 Starter 实测 | [配置准备](Prepare.xml)、[PlayMode 采集](Capture.xml) 各通过 1 项。另加私有素材和采集代码，独立于公开全量回归。 |

[定向 10/10](Focus.xml) 包含于 [PlayMode 87/87](PlayMode.xml)。[EditMode 58/58](EditMode.xml) · [.NET 30/30](Dotnet.trx) · [对比上一批无遗漏](Regression.txt) · [布局 167 文件零违规](Layout.txt) · [日志摘录、退出码和哈希](Run.txt)。Unity 仍报告 ProjectSettings/TagManager.asset 第 41 行解析问题，本批未修改项目设置。

固定频率按步末采样不能保证跨过整个窗口的长帧接收输入。尚未实测硬件输入、连续选招、跨动作平滑度、手感或判伤。本次只验证单次接拳条件。下一批建议用相同输入时间戳对照步末轮询与分段推进。
