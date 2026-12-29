# 两次出拳的播放与 Marker 时机

Codex，ACD-MOVE-06～10。依赖 [PR #75](https://github.com/anna1577623417/3D-ARPG-Template/pull/75) 的 e62eb1f，验证源码 [9df053a](https://github.com/anna1577623417/3D-ARPG-Template/commit/9df053a8b9ef7529756292c72c6508c96256058c)。保留 ActionClock、角色 Animator、所有 SO 字段及资产 GUID。未合并主线。

| Move | 验收目标 | 本次证据 |
|---|---|---|
| 06 双动作配置 | 同一角色入口可读两份不同 Clip 和时长，完成回调接下一动作 | 公共测试用 1 s、2 s 两份定义验证。私有测试保存读回四份 SO，分别播放 Starter 上的 Jab、Cross |
| 07 取消和重播 | 同片从零重开，迟到的旧 ID 不能推进或取消新动作 | 单次跨过两个提示，首个回调取消，剩余旧提示未泄漏。重播含起点、零增量、末端、新动作首帧及事件顺序断言 |
| 08 回调重入 | 同一动作发生嵌套推进时保持待发队列 | [修复前](Before.xml) 预期 left、right、middle，实际 left、end、finished。派发期间拒绝该动作的 Advance，返回 false。finally 恢复派发 ID。允许取消和不同 ID 的接续。另测监听器抛异常后下次仍能推进。[修复后](Recovery.xml) |
| 09 反查素材秒数 | 指定源姿势，找到变速后的动作进度 | 预览器用既有正向积分映射做二分查找，显示每项 Marker 的动作与素材秒数，可跳转。越界、非数值、零速平台拒绝自动定位。操作只移动预览，不改资产 |
| 10 双拳实测 | 两组只变更 Marker，验证实际交付时间与姿态 | [独立 EditMode 准备](Prepare.xml)、[独立 PlayMode 录制](Capture.xml)、[时间线](Timeline.csv)、[视频审计](Video.txt) |

## 为什么要把两个时间分开

[下载 Starter 刺拳接后手直拳 MP4，需私库权限](https://github.com/anna1577623417/GASP-Animation-Library/raw/57b635e091694c942a982581670865b608009305/Reports/StarterAcdReplay/Starter-Jab-Cross-Marker-Timing.mp4?download=1)。0–2 s 原速，2–8 s 完整 ⅓ 倍速，建议看 6.35 s。上方为共用的运动，下方为各自收到提示时的定格。Unity PlayMode 采集实际 Starter 网格，CPU 离线渲染，角色原地，未启用 Root Motion。两组 121 对姿态各 29,936 个顶点逐点相同。成片每遍采用前 120 帧，最后边界采样留在数据表。

对每条原片用隔离预览等分 120 段，在 121 个采样点中寻找左右手腕里沿角色局部 +Z 最远的点。目标取决于模型、轴向和采样密度。A 沿用匀速时的归一标记位置。B 通过 Inspector 同一反查方法，算出动作进度再写入实验 SO。两组都使用全片、每拳 1 秒、速率 0.25→1.75，动作进度 p 对应源进度 0.25p + 0.75p²。完成第一拳后在 Finished 中启动第二拳。没有淡入或攻击判定。

| 动作 | 素材目标 | A → B 配置进度 | A → B 收到提示的动作秒 | 与目标的素材时间绝对差 | 手腕 Z 坐标 |
|---|---:|---:|---:|---:|---:|
| Jab 左手 | 0.4333 s | 50% → 66.667% | 0.500 → 0.683 | 162.5 → 18.2 ms | 30.9 → 32.3 cm |
| Cross 右手 | 0.2500 s | 25% → 43.426% | 0.250 → 0.450 | 140.6 → 14.4 ms | 10.0 → 43.1 cm |

[参考采样](Targets.csv)。动作 Marker 保存为 float，运行时在第一个到达或跨过阈值的 tick 交付。Jab 的 2/3 写入后略大于 40/60，实测落在第 41 帧。Cross 在局部第 27 帧。误差以素材时间计，变速后可超过一个动作帧。没有调整公共游标容差。若逻辑要求按固定动作时钟触发，应保持动作域标记。若提示要跟随指定源姿势，编辑时可反查，改速率或裁剪后需重新核对。当前两个样本支持先复用点标记。持久化源域事件、窗口、脚步和同步点仍需各自的消费者证据。

## 回归与边界

从基准导出项目，先加复现测试，后同步提交的 Assets 并比对源码。Unity 首次无许可退出 198。经官方登录恢复 Personal 后，修复前 1/2，退出 2，修复后专项 3/3，退出 0。随后 [EditMode 39/39](EditMode.xml)、[PlayMode 67/67](PlayMode.xml)、[.NET 20/20](Dotnet.trx) 均通过。[基线核对](Regression.txt) 未丢用例。[目录检查](Layout.txt) 165 个资产文件、0 违规。[执行日志节选](Run.txt) 保留 TagManager 解析告警。全量之后才加入私有输入运行两项独立测试，未计入公共测试数。

[私有复拍资料](https://github.com/anna1577623417/GASP-Animation-Library/tree/57b635e091694c942a982581670865b608009305/Reports/StarterAcdReplay) 需要自备 Starter 和 #70 的 UAL 输入。未提交私有模型。Inspector 手动交互与动作接缝观感待人工验收。接触 Unknown。回退可按逆序撤销本批证据和源码提交，不需迁移配置。
