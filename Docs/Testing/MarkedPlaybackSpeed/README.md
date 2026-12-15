# KV 播放速率与 Marker 回归

调用 MarkedClipPlayer.SetSpeed(handle, multiplier) 控制当前实例。0 冻结图、淡变进度与 Marker 游标，正值同时缩放两者使用的输入时间。Play 建立的新句柄默认 1 倍速。拒绝负数、非有限值和溢出的时间增量；迟到句柄无权改变新实例。

新增 PlayMode 用例覆盖 0.5 倍速、暂停 10 秒、2 倍恢复、无效值、同 Clip 重播和旧句柄拒绝，并核对采样姿态及 Marker 顺序。使用现有 6000.7.0b11，LTS 待复验。

首次 Editor 无有效许可，退出 198，未生成 XML。本批 .NET 实测 20/20，目录治理见 Layout.txt。Unity 全量结果待授权。

授权后全量复验通过。新增变速用例已通过，实测代码 a208121。
PASS EditMode: 32 cases, 0 added
PASS PlayMode: 36 cases, 1 added
PASS Dotnet: 20 cases, 0 added
