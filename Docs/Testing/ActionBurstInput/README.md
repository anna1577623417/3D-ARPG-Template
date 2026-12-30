# ACD · 同帧三次输入能否只接一拳

Codex 从 [#81](https://github.com/anna1577623417/3D-ARPG-Template/pull/81) 的 7f91b96 开始。此次 [实测代码 bb3258e](https://github.com/anna1577623417/3D-ARPG-Template/commit/bb3258ebb1744b74e608ac77d99844dee976fec6) 只改 PlayMode/Animation 内的 ActionWindowProbe、ClipPlaybackTests 和任务记录。保留 Runtime、SO、现有资产和 GUID，按本批提交逆序回退。

[Starter 视频，需私库登录](https://github.com/anna1577623417/GASP-Animation-Library/raw/a9e6abde19765dc0daa316bc9bb4cda5152a89d1/Reports/StarterBurstInput/Starter-Jab-Three-Presses-One-Cross.mp4?download=1) · [私有脚本与轨迹](https://github.com/anna1577623417/GASP-Animation-Library/tree/a9e6abde19765dc0daa316bc9bb4cda5152a89d1/Reports/StarterBurstInput) · [事件表](Events.csv) · [24 轮结果](Results.csv)

## 同一段刺拳，三次按键

在 600 ms 与 900 ms 之间暂停正常步进。两组都记录 620、700、800 ms 三条测试输入，恢复时一次处理。A 是刻意只向上一批单事件接口传第一条的对照，不能据此推断实际设备会丢事件。B 依次推进到每条有效时间戳，先交付对应 Marker，再判断输入。采用上一批 Starter、UAL Jab、Cross 和同一份 B 窗口。按[左腕局部 Z 峰值](Targets.csv)场景、原片偏移 −30～+240 ms 及速率积分 0.25p + 0.75p² 逆解，刺拳输入窗约为 [638.50, 864.68) ms。

| 条件 | 处理结果 | 接拳次数 |
|---|---|---|
| A 只检查首条 | 620 ms 过早 | 0 |
| B 三条均交付 | 700 ms 接收，800 ms 已有缓存 | 1 |
| Replay | 过早的同一事件重发两次，均忽略 | 0 |
| RetryThenNew | 第二次是重发，第三次为有效新事件 | 1 |
| Tie | 700 ms 同刻到达 ID 9、4，按交付顺序取 9 | 1 |
| AllValid | 三次都在窗口内，仅取第一条 | 1 |
| Outside | 三次都在窗口外 | 0 |
| Single | 单次 700 ms 与 B 接拳一致 | 1 |

30、60、120 Hz 下各组一致。独立脚本核对 [66 条输入、3384 条显示记录](Verify.txt)，含重复保持画面。视频取 60 Hz 两组的真实 Unity PlayMode 变形网格离线绘制。共 242 次采样，交接前 60 对姿态顶点相同。[视频核对](Video.txt)。原速 2 秒，再完整 1/3 速。约 3.86、4.10、4.40 秒显示三次按键，4.70 秒处理，5 秒自然完成后接拳。没有人为压低设备性能，没有接入硬件。

## 五项验收

| Move | 证据与范围 |
|---|---|
| 36 多次按键 | 首次有效事件锁存，后续不能替换。返回值是接收的事件 ID，0 代表没有接收。最终是否消费由自然完成决定。 |
| 37 稳定顺序与去重 | 动作实例内按正 ID 去重，包括先前被拒绝的事件。同刻按交付顺序。暂停后重发与跨帧重发均测试。临时关闭去重后 3 项失败，[退出 2](Fault.xml)，还原后全量通过。 |
| 38 先校验后推进 | 复制事件数组，整批检查时间范围、非递减顺序及正 ID。尾部非法时不交付任何标记，不污染后续合法批次。回调修改调用者数组也不会改变本次输入。 |
| 39 归属 | 开窗或关窗回调取消并启动替代动作时清空旧缓存。旧动作完成时不把剩余时间和事件转给新动作。不同动作可复用同一事件编号。 |
| 40 Starter | [配置生成](Prepare.xml)及[播放采集](Capture.xml)分别通过。首次私库采集脚本缺右花括号，CS1513 退出 1。修正后重跑两步。正式项目文件未受此错误影响。 |

[定向 19/19](Focus.xml) 包含于 [PlayMode 125/125](PlayMode.xml)。[EditMode 58/58](EditMode.xml) · [.NET 30/30](Dotnet.trx) · [相对 #81 无遗漏](Regression.txt) · [完整导出 167 文件零违规](Layout.txt) · [日志摘录与退出码](Run.txt)。保留 ProjectSettings/TagManager.asset 第 41 行既有解析警告。独立素材仅在全量回归结束后加入临时工程。

## 是否进入正式系统

单次缓存、时间戳、事件去重和动作归属已有实验依据。建议 ACD 保持 Clip、速率和时间标记职责。设备事件身份、时钟换算和缓存策略尚待输入与动作系统契约明确。实验有数组复制、按动作记录已见 ID、每个时间点推进的成本，尚未验证高频输入的内存上限、多角色性能及真机手感，不直接移入 Runtime。

下一批回到动画连续性，先量化接拳姿态突变，再比较过渡时长对拳峰、足部和标记造成的影响。
