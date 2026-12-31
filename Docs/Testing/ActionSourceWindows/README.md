# ACD · 素材时间窗口与双拳验证

Codex 从 [#77](https://github.com/anna1577623417/3D-ARPG-Template/pull/77) 的 0a7221b 开发，验证源码 db47e4447a8eeb13361165ea49188f9245dd4a53。复用既有非循环 Marker 和动作终态，不改 SO、GUID 或运行时接口。

| Move | 验证 |
|---|---|
| 16 两端映射 | 在 ActionClipDefinition 预览中输入 Find source second 和 Window end，选 Set pair。按钮将相邻两个已有标记的时间一起写入，保留名称，一次撤销。测试覆盖裁剪、变速、越序、区间反转和存储后重合。变更裁剪或速率后需重新映射。 |
| 17 长帧 | 手动单步跨过整个区间，两个回调仍按进入、退出顺序到达。以进入帧为首帧，退出帧不计入。只读帧末开关会错过短窗口。 |
| 18 暂停和终止 | 暂停保持逻辑窗口且冻结时钟，取消或禁用角色入口后由实验接收方监听 Finished 按 ID 清除，未合成未来的退出事件。暂停时是否禁用碰撞需另定。 |
| 19 重播 | 同片重开后拒绝旧 ID 推进或取消，新一轮独立交付。 |
| 20 Starter | [准备四份 SO](Prepare.xml) 和 [PlayMode](Capture.xml) 分别通过。两拳各 1 秒，速率从 0.25 升至 1.75。 |

[下载私有 MP4](https://github.com/anna1577623417/GASP-Animation-Library/raw/87d2575c9e865c51a155b129fae7a419d70c1ca1/Reports/StarterPunchWindows/Starter-Punch-Source-Windows.mp4?download=1) · [逐帧表与采集代码](https://github.com/anna1577623417/GASP-Animation-Library/tree/87d2575c9e865c51a155b129fae7a419d70c1ca1/Reports/StarterPunchWindows)

取原片 121 个等距姿势中手腕局部前向 Z 最大的[采样点](Targets.csv)，实验窗口为前后各 60 ms。A 直接沿用素材归一进度，B 通过速率积分反查两个动作进度。以实际收到进入和退出时的素材时间检查是否覆盖该点。两拳 × 30、60、120 Hz 固定时钟，A 为 0/6，B 为 6/6。[各组交付与误差](Windows.csv)。B 的最大边界偏差为 24.611 ms，受离散推进影响。60 Hz 下刺拳第 26–34 帧改为 37–43 帧，直拳第 12–18 帧改为 22–29 帧，各段从 0 计数。

[视频核对](Video.txt) 使用 60 Hz PlayMode 网格离线渲染，121 对姿态逐点相同。前 2 秒原速，后 6 秒完整三分之一速。6.30 秒可见直拳 B 仍开放。手腕仅作观察参照，未测试攻击命中、足部接触或实际玩法窗口。单对标记可用于本项实验，尚无持久化配对关系、冲突策略或通用窗口接收器。Inspector 手操待核对。

[EditMode 53/53](EditMode.xml)、[PlayMode 70/70](PlayMode.xml)、[.NET 26/26](Dotnet.trx)，[基线](Regression.txt) 无遗漏，跨环境复用三个游标用例。[布局](Layout.txt) 165 文件零违规。[执行节选](Run.txt) 保留原有 TagManager 解析警告。全量回归后才加入私有输入。回退按逆序撤销两次提交，编辑过的资产单独还原。
