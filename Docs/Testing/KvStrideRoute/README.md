# KV 11～20 · 平地起停、方向切换与再入

[前批地图](../KvRouteEntry/README.md) · [路线规划和资料 SHA](../../Tasks/KV-Architecture-Roadmap.md) · [沙盒代码](../../../Assets/Arpg/Sandbox/AnimationLab/LocomotionRoute.cs) · [回归](../../../Assets/Arpg/Tests/PlayMode/Animation/LocomotionFeedbackTests.cs) · [私库视频](https://github.com/anna1577623417/GASP-Animation-Library/raw/03efe53fd13188edc2cca95abdf475e82888b888/Reports/StarterStrideRoute/Starter-Start-Turn-Reverse-Restart.mp4?download=1) · [私库输入、采集器和逐帧证据](https://github.com/anna1577623417/GASP-Animation-Library/tree/03efe53fd13188edc2cca95abdf475e82888b888/Reports/StarterStrideRoute)

**结果**　一个 Starter 实例在每组内连续经过待机、转身起跑、跑步、右前斜走与回跑、左右转弯、两次沿原路折返、急停中重按、停稳和再次起跑。用指令电平与目标朝向调用沙盒选择器。采集器提供运动曲线和停止时刻，Unity CharacterController 实际裁决位移，KV 只写姿态。本次没有替换正式角色、开发自研 KCC 或接入攻击。固定 30 Hz 实验不代表整套 AT 已完成。

## 逐项证据

| Move | 技术来源与实施 | 结果 |
|---|---|---|
| 11 | WP05，ACD-R193～222。区分按下与持续，依据上次实移决定起步或回跑。 | F24 选左转起跑，F467 从完全静止前向起跑。连续 120 次保持输入不产生新代次。 |
| 12 | WP04，LMX-R067～126。取实移速度，左右斜走与跑步按方向偏置和速度混合。 | F58～98 跑步权重 1→0→1，实片右前斜走，测试双向权重。当前只有斜走样本，正前低速没有独立 Walk，侧向偏置为 0 时选 Run。 |
| 13 | GaitCycle 用估算触地与离地窗口映射相位，水平实移除以参考跨距推进。 | 510 帧内相位跨圈 18 次。支撑不明标 Unknown，默认优先左脚，非真实接触判定。 |
| 14 | WP05。Stop 从曲线第 20 帧附近进入，略过前导匀速跑。 | F341、422 两次释放，第二次 F456 回待机。 |
| 15 | Stop 可中断，仍有速度时直接 Travel，速度近零走 Start。 | 重按 F356 当步换段，F358 水平速度超过 0.01 m/s，约 67 ms。10%、50%、90% 重按用例通过，片段提前退出和实际运动响应分开记录。 |
| 16 | WP06，LMX-R217～246。按当前速度与目标角差选择转身起跑、移动转弯或直线折返。 | 转身起跑使用 Reface 组合，平地测试离散 90°、180°。任意角度、原地转身、锁敌 Pivot 未验。 |
| 17 | 左右 90° 分脚，取 Turn 第 19 帧后 34 步。 | F108、160 各一次，另测相反脚。四种有符号转角正确。 |
| 18 | 左右 180° 分脚，取 Turn 第 17 帧后 43 步。 | F228、289。四种组合各一次方向反转。横向偏差最大约 0.0006 mm，限当前轴向平面，非角色脚滑指标。 |
| 19 | 按切换后的目标方向接跑。 | 八种出段下一帧，沿目标方向前进约 0.1716 m，朝向误差均小于 2°。 |
| 20 | ACD-R133～142，DBG-R011。侧碰且实移投影不足请求的四分之一时切换阻挡。无专片时沿输入转根并回基础循环。 | 真实墙阻 34 步，反向脱离。另关掉专用过渡，验证移动、反向和静止。重复移动 Tick 在 Move 前拒绝。 |

## 如何看 A/B

A 硬切，B 用 ClipPlayback.BeginPoseFade 或 PlayFromCurrentPose 从当前姿态淡入 150 ms。17 次切换的移动、方向、选片、输入和相位逐帧相同。取两侧大腿、小腿和脚的局部旋转，逐帧计算六关节中的最大角差。再取每次切换起连续 5 帧的峰值，最后对 17 次求均值。A 为 71.081°，B 为 24.033°，最差窗口分别为 132.381°、38.217°。这是姿态连续性结果，不证明脚锁或玩家手感。视频 F0～509 原速，后 1020 帧完整半速，CPU 重绘 Unity BakeMesh 顶点。底部俯视图以右方 0°、逆时针为正，主视角固定斜侧跟随。

第一遍多次转向落在未知脚位，均优先左脚。保留 First 原始记录，第二遍刻意把转向指令排在预计左右接触窗口，再单独运行强制相反脚的覆盖分支。没有验证随机时机总能找到正确支撑脚。相位标记来自历史运动表，运行中没有足端传感。首版离线校验误取 F60～97，遗漏速度端点导致最大权重断言失败。改为实际完整 F58～98，阈值和输入不变。见 [复核输出](Verify.txt)。

## 范围与后续

按上一批冻结的 10 项地图，1～3 保留既有通过，4、6、7 在当前平地沙盒范围获得自动证据，5 仍缺完整走跑方向与足端验收，8～10 留待 21～30。累计 6/10 是限定场景下的功能覆盖，人工验收未签。已知风险包括静止重启时默认脚位、跨帧率、转向中反复变向、切片边界的足滑和已有 TagManager.asset 第 41 行解析告警。未新增对外 API，仅向已有动画 PlayMode 测试程序集开放沙盒 internal 成员，未改 asmdef、Prefab、SO 或项目设置。正式角色尚未调用此路线，使用方须提供曲线、片长、动作结束和方向输入。高阶状态和攻击接管仍需按 WP07、08、10 复验。

## 复核

基线 #89 ffec58f，测试提交见 [TestCommit](TestCommit.txt)。导出干净工程后同步本次三个代码和 meta 差异，先执行默认测试，再在隔离副本追加私有素材和采集脚本。按 [命令、退出码与日志摘要](Run.txt) 分别运行 EditMode 和 PlayMode，再以 dotnet test Dotnet/Tests -c Release --logger "trx;LogFileName=绝对路径/Dotnet.trx" 生成独立报告。执行 python3 Scripts/validate-layout.py 与 python3 Scripts/audit-regression-reports.py Docs/Testing/KvRouteEntry Docs/Testing/KvStrideRoute。私库复演另需授权输入和本地 Starter-Pelvis.zip，不含源资产再分发。按本批提交逆序撤回恢复 #89。

[静态检查](Layout.txt) · [逐例回归](Regression.txt) · [PlayMode 163](PlayMode.xml) · [EditMode 67](EditMode.xml) · [.NET 30](Dotnet.trx) · [独立采集 1](Capture.xml) · [视频校验](Video.txt)。独立 CI、第二 AI 复查、跨设备性能和人工观感未运行。原技术建议保持 Proposed。
