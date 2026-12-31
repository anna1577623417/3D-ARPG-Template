# Locomotion 碰撞后速度与重启验证

本批以 main 的 `864c4b5cb055d39a0bab024ddabdd89e46b527e3` 为基线。实测代码为 `bb7809584791a8c943c546b447c884e348c28a3d`。本批借用已有角色播放器接口，在 PlayMode 用项目的 RobotExpressive 回归夹具测量姿态。角色运动由测试中的 Unity CharacterController 执行，正式 KCC、Prefab、序列化数据和 KV 接口均保持原状。参考 [整理稿与批次规划](https://github.com/anna1577623417/3D-ARPG-Template/pull/69)。

| 工作 | 结果与边界 |
| --- | --- |
| LOC-MOVE-11 · Tick 运动反馈 | 已验证同 Tick 依序获得输入、规划位移、撞墙后位移和 KV 采样速度。竖直贴地增量不参与地速计算。 |
| LOC-MOVE-12 · 受阻停步 | 持续规划 4 m/s 时，墙前实测地速为 0。KV 姿态和同相位待机姿态一致，且与同相位的跑姿有区别。 |
| LOC-MOVE-13 · 重启与朝向 | 阻挡 1、5、15 帧均测试反向输入。第一帧实际位移约 −0.133 m 并回到跑姿，KV 求值后根位置不变。测试直接将模型朝向设为 180°，用于隔离重启响应。 |
| LOC-MOVE-14 · 反例和回归 | 在隔离副本把 KV 输入替换为意图速度，验证检测错误跑姿。三例均在预期的待机姿态断言失败，退出 2。见 [故障注入 XML](Fault.xml)。恢复实际速度输入后，[同样三例](Recovery.xml)全部通过。 |
| LOC-MOVE-15 · 交付与后续 | 形成可复跑测试和逐 Tick CSV。角色运动与动画的数据契约已在隔离环境互通，正式 G2 仍需接入运动宿主。 |

旧研究 02.05 的步态停止与 03.04–03.06 的碰撞后运动接管有了实测样本。阶段内使用按实际路程推进的参考相位，保留停步期间的相位，脚接触识别与世界空间足滑仍待独立验收。LMX 的动态选片、左右脚急停变体、真正的 Turn/Pivot 姿态以及 ACD 扩展仍不计入已完成能力。

建议下一批按顺序做宿主回执适配的最小契约、新旧动作释放后第一 Tick 的接续、90°/180° 左右脚候选评分、接地点漂移指标、Starter 一次可控路线回放。现有工程未提供正式运动宿主，适配先走沙盒。指标与交付先固定，再推进 ACD。

## 复现

从上述实测提交提取 `Assets`、`Packages`、`ProjectSettings`、`Dotnet`、`Scripts`，保留 Git 索引供目录门禁使用。使用工程锁定版本 6000.7.0b11。

```text
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform PlayMode -testResults PlayMode.xml -logFile PlayMode.log
Unity -batchmode -nographics -projectPath <project> -runTests -testPlatform EditMode -testResults EditMode.xml -logFile EditMode.log
dotnet restore Dotnet/Tests --locked-mode
dotnet test Dotnet/Tests --no-restore -c Release
python3 Scripts/validate-layout.py
```

Unity PlayMode 59/59、EditMode 32/32、.NET 20/20，静态门禁检查 167 个资产文件、0 违规。首次编译发现测试源码对 FormattableString 的限定名缺失，补齐后回归通过。导入仍报告基线 `TagManager.asset` 第 41 行解析警告，本批保留原项目配置，见 [编译与退出摘要](Run.txt)。

## Starter 录像

同批私有模型复拍使用 CharacterController 的位移结果推进步态。约 1.47 秒贴墙停步，2.63 秒反向起跑，3.10 秒使用新版 UAL 刺拳，3.97 秒接回跑步。刺拳时长约 0.867 秒。绕墙路线、脚相位选片和战斗命中未纳入此录制。[下载 5.10 秒 MP4（私有仓库）](https://github.com/anna1577623417/GASP-Animation-Library/raw/32bb019b20a31bf7ac40b62e7a757df5fd0dbfde/Reports/StarterWallRestart/Starter-Wall-Stop-Reverse-and-Punch.mp4?download=1)
