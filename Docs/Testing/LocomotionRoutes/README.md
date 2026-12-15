# Starter Locomotion 转向、重启与跳跃串联

使用 Unity 6000.7.0b11 与 `Armature.fbx`，在隔离的 KV PlayMode 测试中验证。现有 Runtime 播放器、正式角色 Prefab 和游戏位移接口保持原状。素材只用于私有研究。

## 两批素材

| 批次 | 处理内容 | 运动实测 |
| --- | --- | --- |
| 第一批 | 左右转各含左右脚版本的 Reface Start 90 和 Moving Turn 90，另有左右紧弧线，共 10 个 FBX | 90° 转身起跑首 0.1 秒约 0.062 m/s，跑中转弯约 5.15 m/s。紧弧线净转约 174.3°。 |
| 第二批 | Reface Start 180 左右转、左右脚各一，共 4 个 FBX | 转角约 180°，首 0.1 秒约 0.062 m/s。用这些近静止起跑的片段替代首轮临时使用的跑中转弯。 |

从私有 Run 分卷逐条定向提取，核对 14 条源 FBX 的 SHA-256。先在 Unity 比对 Generic 轨道和 Humanoid 到 Starter 骨架采样，再烘焙 Starter 专用原地曲线，单独保留源根位移和旋转。原始位移数据用于分析，场景回放只恢复源朝向旋转。脚接地来自运动学估计。Reface 90° 四个版本起始均被估为双支撑，带 Lfoot 标签的跑中 90° 转向首帧被估为右脚支撑。标签仅标识原资源变体。

Fab 首选商品页列出 145 段 Jump、78 段 Traversal。实际可读私有输入只有 442 段 Run、42 段 Aim Offset、12 段 Avoidance，其中没有以 Jump、Land 或 Flip 命名的 FBX。仓库没有 Jump 分卷或 Release 附件。两份商品页可访问，当前未获得完整 FBX 归档及适用许可确认，无法核验跑步起跳、大跳、前后空翻或分级落地的真实素材。已有 `core_main_jump_01` 用于这次跑步接跳与恢复验证，其导入素材不计入新增 14 段。

## 运行路线

```text
Idle → Turn Start 90° → Run → Moving Turn 90° → Arc
→ Pivot → Backward Run → Pivot to Forward → Run → Stop → Idle
→ Reface Restart 90° 或 180° → Run + K125 → Run → Jump → Run
```

沿用 KV 150 ms 姿态淡变。在换入循环时，以六个腿关节的角差平方和选入场时间，对照固定从第 0 帧进入。保留 60 Hz 姿态采样、切换起点误差、腿部帧间最大旋转、播放结束的目标姿态及 K125 腿部隔离和挂点检查。根朝向来自源 Track；未评价根位移拼接、世界脚滑或 KCC。角差优化统计只描述入场姿态匹配，物理速度连续性仍需专门验证。

## 复现

1. 根据 [Starter GASP 输入说明](../GaspPlayback/README.md) 准备既有私有输入和十段 GaspStarter 曲线。保留用于旧回归的 RobotExpressive 资产。
2. 将私有归档的 `Starter-Locomotion-Curves.zip` 中 `.anim` 和同名 `.csv` 放入 `Assets/KvLocalHumanoid/LocomotionRoute/`，核对 ZIP 内 SHA256SUMS。
3. 在原有四个预览符号上增加 `KV_LOCOMOTION_PREVIEW`。以 `-batchmode -nographics -runTests -testPlatform PlayMode -testResults <xml> -logFile <log>` 执行。专项过滤器为 `Gasp_TurnRestartAndJumpRoute`。默认提交不启用这些可选研究输入。
4. 如需视频，令 `KV_ROUTE_CAPTURE` 指向空目录。逐帧网格采样会产生约 1 GB 的中间文件，建议使用临时内存盘。视频与数据保存在私有 GitHub。校验远程备份后回收本地中间文件。

## 下一批跳跃

优先索取 Jump 或按目录筛选的合法 FBX 小包。首批只检查 6～10 段真实素材，优先跑起跳左右变体、一个大跳、低中高落地各一。空翻单独处理，先确认是腾空动作、自带位移的 Traversal、还是其它分类。按最大腾空高、水平位移、着地瞬间向下速度、触地时间和恢复到移动的姿态分级。每批保留证据、来源、已验证模型和适用许可。

## 验收结果

六条路线均通过。90° 覆盖左右转与左右脚变体，180° 覆盖两个转向各两脚。每条路线的六次循环入口匹配均降低角差平方和，各路线汇总降幅 71.01%～86.50%。六处腿脚局部旋转的最大单步变化为 35.557°，出现在 60 Hz 采样的路线内。该指标包含片段自身运动，且不等同于脚底滑动。K125 叠加期间六处腿脚局部姿态偏差小于 0.1°，右手槽位相对误差小于 0.1 mm，退出后图层权重归零。

Unity PlayMode **152/152**，默认 EditMode **32/32**，均退出 0。目录门禁 0 违规。首轮专项曾因采样图未先移除 Animator 输出而被拒绝，修正为先解除输出再销毁采样图，本轮全量通过。原始视频是三条路线的实采网格，包括左脚左转 180°、右脚右转 180°、左脚右转 90°。其余三条以 NUnit 和日志验收。

私有归档分支为 `research/locomotion-transitions`，包含运行证据、已重新定向的曲线、接触估算和成片。公开工程只登记可选测试与验证说明。
