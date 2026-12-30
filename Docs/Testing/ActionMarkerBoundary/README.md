# ACD 61～65 · 同一拳峰为什么晚一帧交付

基于 [#86](https://github.com/anna1577623417/3D-ARPG-Template/pull/86) 的 9e72861，测试提交 715b39007fc49ae36f0bcc7c5ab394c7e5b0c671。仅改 ActionClipDefinitionEditor、ClipPreviewSessionTests、ClipPlaybackTests 和文档，保留运行时、序列化、写入策略和 GUID。按提交逆序回退。

[私库视频](https://github.com/anna1577623417/GASP-Animation-Library/raw/2f5a02f7ab030fcdce24d4ccba4d06f033828b19/Reports/StarterMarkerBoundary/Starter-Hook-Marker-Delivery.mp4?download=1) · [采集、逐帧数据与复验脚本](https://github.com/anna1577623417/GASP-Animation-Library/tree/2f5a02f7ab030fcdce24d4ccba4d06f033828b19/Reports/StarterMarkerBoundary) · [全部结果](Results.csv)

## 操作与决策

在 ActionClipDefinition 的 Inspector 选择预览模型并打开 Preview action。对已有 Marker，设置 Sample grid (Hz)，范围 1～1000，默认 60。每项显示以动作开始为第 0 帧的首个预计交付 tick、采样秒数和相对已存阈值的等待毫秒数。按 tick / Hz / duration ≥ progress 二分查找，避免单纯对相乘结果向上取整引入不同舍入。该估算以绝对时间采样，和实际累加、暂停、卡顿有区别。运行时以 ActionClock 的实际进度为准。

继续严格交付，暂不加全局 epsilon，不自动吸附到帧，不批量重写资产。接近边界的合法晚事件也会受全局提前量影响。待验证的方案为显示相邻可存值及多频率影响，再由设计者决定是否显式修改。这是编辑器诊断，未修正已有资产的交付时刻。

## 五项实测

1. **61 片长**。Starter + UAL MeleeHook，Unity clip.length 为 0.46666669845581055 秒，超过 14d/30 约 31.79 ns。60 Hz 绝对网格下，两者的 25% 分别在 F8 和 F7，75% 均在 F22。14d/30 在 F21 的进度计算仍略低于 0.75。仅改为帧数除以帧率无法保证所有边界对齐。
2. **62 阈值**。50 Hz，代码直传时长 0.6 秒、进度 0.6。SO 落盘卸载再读回，二者均为 0.6000000238418579。目标约在 360 ms 后 28.61 ns，需等到 380 ms 才有下一次采样。单独替换任一项也会跨帧。下表为同次 PlayMode 的真实序号。
3. **63 步长**。30、50、60、120、240 Hz × 6 组配置 × 5 种推进，共 150 次。Grid 为相邻绝对时刻之差，Add 累加 double 步长，Float 累加单精度步长，Uneven 按 0.45 与 1.55 倍交替，Hitch 在累计至少 190 ms 后插入 280 ms 步长。Frames 的 60 Hz 组从 Grid 到 Add，25% 从 F7 到 F8。长帧可能跨过整个拳峰，50 Hz Asset 的 Hitch 在 480 ms 同次交付 60% 与 75%。长帧组的离散最高点不能当成真实前伸峰值。
4. **64 拳峰**。视频为 50 Hz Grid，双排均在 F18 达到最大前伸，约 71.21 cm。Asset 在 F19 交付，右腕已回收约 0.96 cm。两组 F0～30 对应网格顶点最大差约 0.015 mm。60 Hz 下两组 60% 均为 F22，25% 和 75% 却从 F9、F27 变成 F10、F28。不能把这次结果推广为所有标记都晚一帧。
5. **65 编辑器**。新增 9 项 EditMode、4 项 PlayMode。采集脚本的独立复核按理想网格验证 90 个标记，对五种步长逐帧核查 450 个事件和 150 个终态，未见重发漏发。[复核摘要](Verify.txt)。Inspector 界面操作和设备手感待人工验收。

| 50 Hz Grid | 60% 交付 | 完成 | 采样拳峰 |
|---|---:|---:|---:|
| Exact 双精度直传 | 18 | 30 | 18 |
| DurationFloat 仅时长单精度 | 19 | 31 | 18 |
| ProgressFloat 仅进度单精度 | 19 | 30 | 18 |
| Asset 资产读回 | 19 | 31 | 18 |

## 证据与限制

Unity 6000.7.0b11 隔离导出。[EditMode 67/67](EditMode.xml) · [PlayMode 149/149](PlayMode.xml) · [.NET 30/30](Dotnet.trx) · [基线](Regression.txt) · [167 个资产文件零违规](Layout.txt) · [独立 Starter 采集 1/1](Capture.xml) · [日志与退出码](Run.txt)。保留既有 TagManager.asset 第 41 行解析警告。原始模型与动画只进入隔离副本。视频为 Unity PlayMode BakeMesh 离线绘制，50 fps，先原速后 1/8 速，头尾定格便于观察。[解码与网格](Video.txt) · [远端回读 SHA-256](RemoteVideo.txt)。

前伸取角色空间右腕 Z 的离散最大值。动作原地、无根运动或混合，探针没有绑定攻击判定。Marker 交付、手部最前伸和真实命中需分别验证。
