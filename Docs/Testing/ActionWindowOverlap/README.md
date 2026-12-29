# ACD · 攻击与输入窗口的交接

Codex 基于 [#78](https://github.com/anna1577623417/3D-ARPG-Template/pull/78) 的 6173f0b，实测源码 [fbdf0f9](https://github.com/anna1577623417/3D-ARPG-Template/commit/fbdf0f97db894c759a1554120f88596824de6bf2)。改动限 Inspector 和测试。ActionWindowProbe 属于 PlayMode 测试程序集。保留运行时接口、SO 字段、原有资产和 GUID。按逆序撤销本批两次提交即可回退。

| Move | 验收结果 |
|---|---|
| 21 相邻窗口 | 先配置 attack- 再配同刻 input+。游标保留作者顺序，30/60/120 Hz 与整步跨越均无重发。若作者反序配置，游标不会替作者重排。 |
| 22 重叠窗口 | 在 Preview action 的 Exit marker 可指定稍后任意退出点。先按时间建立 attack+、input+、attack-、input-，选择第 3 项后从第 1 项写入，再选第 4 项从第 2 项写入。中间点保持不动，跨序写入被拒。默认仍用下一项。所选配对仅本次编辑有效。 |
| 23 长帧覆盖 | 取前后动作进度与半开窗口的交集长度乘动作时长。测试 2 s 动作拆为 1、7、120 步，攻击 500 ms，输入 750 ms，重叠 250 ms，并集 1000 ms。一次推进到底时两个开关均已关闭，但四条边界全部送达。 |
| 24 回调取消重入 | 旧动作打开输入时立即取消，在 Finished 内开始新动作。接收方按当前 ID 过滤迟到通知，按归属 ID 清除旧状态。两种订阅顺序均通过。移除测试副本中 OnMarker 的 current.Id 检查后，后订阅用例出现攻击关、输入开，[退出 2](Fault.xml)。还原后 [2/2，退出 0](Recovery.xml)。 |
| 25 Starter 双拳 | [配置生成](Prepare.xml) 与 [播放采集](Capture.xml) 各自通过。两拳 × 两种设置 × 三种固定动作时钟共 12 轮，846 个采样点，48 条边界，逐帧核对窗口与独立积分逆解。 |

## 同一时刻按键

[下载视频，需私库权限](https://github.com/anna1577623417/GASP-Animation-Library/raw/c8ff5e86fdd42cd8a0eb3ab10eefdc4f9d2bc7ec/Reports/StarterDualWindows/Starter-Punch-Attack-and-Combo-Windows.mp4?download=1) · [私有复拍资料与逐帧表](https://github.com/anna1577623417/GASP-Animation-Library/tree/c8ff5e86fdd42cd8a0eb3ab10eefdc4f9d2bc7ec/Reports/StarterDualWindows) · [各组实测](Coverage.csv)

模型为 Starter Armature，动画为 #70 的 UAL Jab 和 Cross，各 1 秒，速率 0.25→1.75。在原片等分的 121 个姿态里取[手腕局部 Z 最大点](Targets.csv) T，作为工程观察点。以下偏移都用原素材毫秒。攻击区间固定 [T−60, T+60)，输入区间 A 为 [T+60, T+240)，B 为 [T−30, T+240)。因此 B 的输入窗口更长。两组均在首个采到或越过 T 的动作 tick 放置一次测试输入，检查当时输入开关。每组的两拳按相同顺序播放，输入没有驱动下一拳。

| 60 Hz，分段从零计帧 | 攻击 | A 输入 | B 输入 | 按键 | B 重叠 |
|---|---|---|---|---|---|
| 刺拳 | [37,44) | [44,52) | [39,52) | 40 | 81.826 ms |
| 直拳 | [22,30) | [30,40) | [24,40) | 27 | 97.495 ms |

30、60、120 Hz 下 A 组按键落窗 0/6，B 组 6/6。这是特定参考点的可重复实验，未测真实玩家输入分布。重叠时间使用动作时钟连续区间，不能用取整后的帧数反推。两组 60 Hz 下 121 对姿态的网格逐点相同。画面由真实 PlayMode 变形网格离线渲染，原地播放，先原速再完整 ⅓ 倍速。4.00 s、6.35 s 看按键，橙色攻击，青色输入。[视频核对](Video.txt)

## 回归和遗留项

[EditMode 58/58](EditMode.xml)、[PlayMode 77/77](PlayMode.xml)、[.NET 30/30](Dotnet.trx)，[基线](Regression.txt) 无遗漏，4 项游标测试跨环境复用。[布局](Layout.txt) 167 文件零违规。[日志与退出码](Run.txt) 保留原有 TagManager 解析警告。全量之后才加入私有输入及故障。尚未验证 Inspector 手操、输入缓存、实际连招选择、攻击判伤和手感。脚步接触 Unknown。后续先在实验中验证输入锁存和消费语义，再决定是否需要持久化窗口契约。
