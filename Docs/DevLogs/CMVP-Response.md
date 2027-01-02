# CMVP · ADS 与 KV 输入响应首条路径

沿用 [Phase A](../Testing/CmvpPhaseA/README.md) 的隔离装配方式。依据 AAM-05/08/10/12 和 EV01-AC08/09 的相关方向建立可观察路径，未签核这些条目。旧 TimedPress 的窗口实验保留。脚手架负责喂入请求和采集结果，后续替换输入适配器时保留行为断言。

## 路径与预期

脚本输入 → 选择动作草稿并编译 → CharacterActionPlayer.StartClip → ActionKineVanceBinding 推进逻辑时间 → KV 输出 MarkerRise 的真实 Transform → Marker 回调记录表现请求 → Finished 后检查回移。

| 操作 | 预期结果 |
|---|---|
| 移动时发送未知请求 | 不接管，MarkerDrop 局部 Y 保持 4 |
| 发送 attack，再次按下 | 仅第一次受理。2 秒动作取原片 25%～75%，起点 Y 为 0.5 |
| 0.5 秒取消 | 音效请求一次，Y 从 0.75 回到 4，无拖尾请求 |
| 重启并使用旧编号推进和取消 | 旧请求失效，新动作保持起点 |
| 一步推进 1.25 秒 | 音效、特效按顺序各一次，Y 为 1.125 |
| 推进剩余 0.75 秒 | 正常结束，活动编号清空，Y 回到 4 |

输入为脚本命令，暂不涉及设备、缓冲、CFG。音效与特效为实验指定的 25% 和 50% 回调标识，不创建声源或粒子，不作为正式 ADS 轨道设计。当前只检查测试节点和同代执行归属，尚不覆盖 Starter 全身、跨代际路由和外部打断。

## 复验

使用已激活的锁定版本，UNITY_EDITOR 指向可执行文件，TMPDIR 选用空间充足的临时目录。OUT 为新的绝对路径。

```bash
bash Scripts/run-cmvp-response.sh 7fe2936261d2579fd385d0b2602628ab102c31c2 "$OUT"
```

检查 exit.txt、Response.xml、Response.csv 和 Response.csv.events。Editor.log 仅留本地。该命令不替代全量回归。

## 2027-01-02 UTC 实测

被测 main 7fe2936261d2579fd385d0b2602628ab102c31c2，脚手架 58640db2eb701276e10094038ded2e64418f0bd8。Unity 6000.7.0b11 单项 PlayMode 1/1，退出 0。上表全部断言通过。执行 1 输出 Audio.Swing、Cancelled。执行 2 输出 Audio.Swing、VFX.Trail、Completed。7 个节点高度依次为 4、0.5、0.75、4、0.5、1.125、4。Roslyn 编译通过。本次未重跑全量回归。

[脱敏结果](../Testing/CmvpFit/ResponseEvidence.zip) 内含 NUnit XML、退出码、测试输入脚本摘要与两份轨迹。XML 移除机器环境、路径、输出及设置。下一步将同一路径接入已有输入窗口对照，验证窗口内外请求，不扩展完整事件系统。
