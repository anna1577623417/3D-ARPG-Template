# ACD 56～60 · 勾拳时长与峰值

基于 #85 的 b248d1b，测试提交 3091fe1fe9f0ff877ec479988974a5296407552e。新增两个 PlayMode 用例，复用 ClipPlaybackTests 的测试动画验证缩放时长后姿态与 Marker 顺序。无运行代码、SO、GUID 或素材改动。逆序按提交回退。

[私有视频与采集脚本](https://github.com/anna1577623417/GASP-Animation-Library/tree/2d75eb6115cee0d12cd00b1d52f7074ce406ffe9/Reports/StarterHookTiming) · [数值](Results.csv) · [事件](Events.csv) · [同相位校验](Verify.txt)

## 技术判断

本次保留实验用 600 ms，不调整全局倍率。进一步缩短会放大右腕高速段。实际触碰时刻需要结合目标距离与碰撞体确认。当前 25% 和 75% 只作标记探针。

| Move | 实测 |
|---|---|
| 56 | Starter Armature 上的 UAL MeleeHook 为 30 Hz，Unity clip.length 约 466.667 ms。完整匀速播放 600 ms 对应 0.778 倍。 |
| 57 | 隔离单 Clip，关闭 Root Motion、控制器和混合。在角色空间按相位均分 420 段。两种时长的 CharacterActionPlayer 与独立 ClipPlayback.Seek 在 421 个相位的双手、右上臂、右前臂、胸、髋位置误差小于 0.1 mm。右腕高速段也存在于 Seek。三条路径共用 Starter Humanoid，原始曲线和重定向各自影响尚未分离。 |
| 58 | 600 ms 时右腕最快区间约 315.7～317.1 ms，原时长约 245.6～246.7 ms。相位细采样峰值分别为 30.67、39.43 m/s。60 Hz 下分别为 25.49、32.81 m/s。前者为 Unity 插值轨迹细分结果，不能当作原始动捕采样精度。 |
| 59 | 最大向前 Z 约 71.21 cm，在动作进度 60%，对应 360 和 280 ms。60 Hz 原时长组实际标记 133.3、366.7 ms，600 ms 组为 150、450 ms。前者比按精确 14/30 秒推算晚一个采样，clip.length 略大于该分数。两组均在越过阈值的首个采样交付，未重复漏发。未改时钟容差。 |
| 60 | Unity PlayMode BakeMesh 离线成片，60 Hz，原速与 1/4 速各一次，前后定格。灰线是设计位置，金线为 60 Hz 前伸峰值。单动作无前后接拳。 |

Results.csv 的 hz=0 为等相位细采样。速度按右手位置差分计算。完整 60、120、240 Hz 及等相位两组共八次动作，另有直接定位基准。测试末次推进额外 1 ns 确保到达终点。没有实机手感、接地、命中或跨 Avatar 验收。

[PlayMode 145/145](PlayMode.xml) · [EditMode 58/58](EditMode.xml) · [.NET 30/30](Dotnet.trx) · [无旧用例遗漏](Regression.txt) · [静态检查](Layout.txt) · [另行采集 1/1](Capture.xml) · [日志与退出码](Run.txt)。保留既有 TagManager.asset 第 41 行警告。
