# KV 01～10 · 角色播放入口和功能地图

[任务规划与固定资料版本](../../Tasks/KV-Architecture-Roadmap.md) · [蓝图入口](../../Blueprints/Code/INDEX.md) · [测试代码](../../../Assets/Arpg/Tests/PlayMode/Animation/ClipPlaybackTests.cs) · [两种节奏 MP4，需私库权限](https://github.com/anna1577623417/GASP-Animation-Library/raw/f7029919fd9e00a84b40802e157d122ff6ed9ecf/Reports/StarterRouteEntry/Starter-Run-Punch-Recovery.mp4?download=1) · [私库采集、输入校验、逐帧表与复演步骤](https://github.com/anna1577623417/GASP-Animation-Library/tree/f7029919fd9e00a84b40802e157d122ff6ed9ecf/Reports/StarterRouteEntry)

**本批结论**　同一 Starter 在一次运行中可以呼吸待机、混入跑步、全身 Punch Jab、恢复原步态。给角色发送方向请求时，现有入口没有选择 Turn Start 的接口。主路线在第一处方向选择就中断。视频用直跑测试后续交接，未把单段转身、急停拼成完整路线。复用了运行时，本批新增持久回归和隔离验证，未改产品代码、SO 结构或公共接口。

## 01～02 依据与职责

按 [27 章和 728 项决议索引](../../Tasks/KV-Architecture-Roadmap.md) 的七部分分工核对关键消费者。读取 f8061be 的决议表，按 OriginalId 去重 728 项，CurrentDesign 均为 Proposed。历史冻结不构成新批准。沿用 ADR 002 的 Editor、已有角色时钟、图及序列化契约。本次按用户要求将原 01～05 和 06～10 合并验收。没有逐条重新批准决议。

```text
输入意图 → 选段和运动计划（主路线缺） → 运动裁决（正式 KCC 缺）
                                      ↓ 已解算位移
                CharacterPreview.StepResolvedMovement 〔沙盒缓存速度和相位〕
                                      ↓
角色宿主 → CharacterActionPlayer.SampleLocomotion[Speed] → ClipPlayback → Animator
         ↳ StartAction / StartMaskedAction → StartClip → ActionKineVanceBinding ↗
              ↑ ActionClipDefinition                       ↓ ActionClock 及 Marker
              ↳ Inspector 预览只读时间映射              Finish → 后继动作或恢复
```

| 研究线索 | 可核查的实现与局限 |
|---|---|
| ACD-R004、006、043、051 | 定义保存 Clip、时长、裁剪、速率和标记。角色传入定义，绑定建立本次映射、游标和时钟。直接 Clip 是低层入口和测试对照。未查到独立正式 AD 的重复解析链，暂不建第二套 Plan。 |
| ACD-R005、007、073～080 | 宿主传动作秒，ActionClock 管进度，ActionClipTimeMap 转源秒，ActionMarkerCursor 按进度消费，过渡单独计秒。素材提示不决定命中。既有[网格边界](../ActionMarkerBoundary/README.md)仍适用。 |
| LMX-R067～126 | ClipPlayback 分别算权重和取样相位，GaitCycle 映射接触，FootSlipAccumulator 需要外部世界坐标及支撑。速度样本不足会拒绝。本次显式走双片归一时间，支撑 Unknown，无自动降级或脚滑结论。 |
| LMX-R127～166、187～246 | 全身播放拒绝移动写入。完成和取消由 Finish 交还，先交回调，有后继时不抢图，无人接管才恢复保存的输入。与[中断用例](../ActionBlendInterrupt/README.md)联查。 |
| ACD-R133～142、DBG-R011 | 沙盒从水平实移计算速度、距离相位，动作期间保存最新值，终态由 OnFinished 重新采样。没有带序号的正式运动回执，重复、迟到、丢失和平台运动仍待裁决。[碰撞实验](../LocomotionTurnCollision/README.md)只覆盖特定输入。 |

## 03～05 首个断点与验收范围

冻结下列 10 个可观察结果为阶段分母。只计算在表中限定范围完成的行。每行都已对照，1～3 复用现有能力且本次自动通过，4～10 保留集成缺口。人工验收 0/10。此表不衡量整本研究书的开发百分比。

| 编号与功能 | 对照 | 实现与本次验收 | 后续 |
|---|---|---|---|
| 1 同一路径保存重载、变速和换片 | ACD-R004/051 | PASS，公开测试两种 Clip，Starter 同一拳两时长 | 保留回归 |
| 2 坏配置原子拒绝及旧句柄失效 | ACD-R073，AT03 子集 | PASS，缺片、零时长、旧 ID | 保留回归 |
| 3 Starter 待机、直跑、全身拳、回跑 | LMX-R127，AT07 子集 | PASS，脚本输入，完整单次采集 | 保留回归 |
| 4 转身起跑与持续输入 | WP05/06 | 未贯通，自主选片缺失 | 11、16 |
| 5 走跑方向与左右脚跨圈 | WP04 | 部分，独立方向和脚触地用例通过，未接完整角色 | 12～13 |
| 6 急停与可打断再起跑 | WP05 | 未运行整段 | 14～15 |
| 7 左右 90°、直线 180° 分脚再起跑 | WP06 | 部分，历史样片与当前角色策略分开 | 16～20 |
| 8 攻击松手撞墙与 100 ms 内反向重按 | WP02/07 | 部分，沙盒墙阻恢复通过，正式回执受阻 | 20～23 |
| 9 上身和全身切换、完成接第二拳、取消 | WP07 | 部分，既有沙盒链通过，Starter 未合验 | 21～23 |
| 10 主路线一次跑通和换片复演、跳跃边界 | WP08/10 | 未通过整体验收，真实接地受阻 | 24～25 |

P0 未在已测范围发现丢事件、抢图或重复位移。P1 是选片、角色运动回执和起停转向缺口。P2 为脚滑量化、过渡观感和跨频率评估。已有 TagManager.asset 第 41 行解析告警另跟踪，涉及层配置的测试需再核。没有更改该文件。下一批保留 4～7，重用 1～3，暂不扩展单拳标记微调。

## 06～10 实际证据

- **06** 分开脚本计划和运动实测。影片无按键或物理解算，宿主按 Run 轨迹末端距离 12.8728619 m 除以 2.5 s 设定参考速度。全身动作期间冻结相位及前移。每次写入前断言动画未额外改变根位置。公开测试 CharacterPreview_WhenBlockedDuringAction_ResumesFromCollisionResult 单独核对碰撞结果，不将影片数字填为 KCC 实测。
- **07** 公开 CharacterRoute_WhenDefinitionChanges_ReopensAtNewTempoAndRestoresGait 使用同一个角色和同一临时 SO 路径。定义在播放前卸载重读。换片使用已有 MarkerRise 与 MarkerDrop，不依赖受限模型。直接 Clip 调用沿用原回归。
- **08** 同片在公开用例取 1、2 秒，相同 0.5 秒推进分别读到 Marker 节点 Y 为 1、0.5。Starter 两组分别保存 0.750、1.125 秒，使用同一临时 SO 依序改写，每组新建一个相同角色实例。没有实现多角色同时共享不可变定义的独立倍率参数。
- **09** 缺 Clip 和时长 0 都在接管之前被拒绝，动作 ID、事件和步态保持。重填第二片后可播放，旧 ID 推进失败，取消后回到新步态。保存重开指卸载 SO 再从磁盘加载，未重启 Editor。
- **10** Starter Humanoid 先采样 UAL Punch Jab，得到 53 个姿态样本。再用 Starter 骨架 Transform 轨道和已选呼吸、Run 驱动 KV，关闭 Root Motion。Idle 临时占用双片入口的慢端。未写入正式 Prefab。Unity 在 PlayMode 输出蒙皮网格，视频以 CPU 离线绘制。F0～88 两组最大对应顶点差为 0。帧率 32 Hz，选取可精确表示的时间步，仅验证本时间表。F88 开始出拳，淡入 4 帧。终点同帧先交 end 后交 finish，恢复淡变 6 帧。完整原速再半速，逐帧对应见私库 FrameMap.csv。

| 组 | 中点事件 | 开始恢复 | 脚本恢复前移 | 计划淡回结束 |
|---|---|---|---|---|
| A 24 步 | F100 | F112 | F113 | F118 |
| B 36 步 | F106 | F124 | F125 | F130 |

两组恢复时的归一相位均由 0.404166281 进到 0.416666269。差 12 帧来自配置时长。此处中点由采集器显式配置，不代表打击点。素材接触未校准，手感和足底稳定性待人工。

## 复核与回退

代码 [ad03ac1](TestCommit.txt) 基于 #88 的 7da61f7。临时导出基线 Assets、ProjectSettings、Packages、Dotnet 和治理脚本，覆盖本批唯一改动的测试源，再运行 Unity 6000.7.0b11。先跑默认套件，再叠加隔离输入和采集器。运行记录见 [退出码、摘要、日志与视频哈希](Run.txt)、[目录](Layout.txt)、[逐例回归](Regression.txt)、[EditMode 67](EditMode.xml)、[PlayMode 150](PlayMode.xml)、[.NET 30](Dotnet.trx)、[隔离 PlayMode 1](Capture.xml)、[轨迹核验](Verify.txt)、[视频检查](Video.txt)。上述回归以 ActionMarkerBoundary 为比较基准。没有运行独立 CI、人工体验、完整 AT 矩阵或第二 AI 审查。

公开复验先运行 python3 Scripts/validate-layout.py 和 dotnet test Dotnet/Tests -c Release。再将 Run.txt 首行中的模式替换为 PlayMode、EditMode 并为每次运行传绝对工程路径及独立 XML、日志路径。使用 python3 Scripts/audit-regression-reports.py Docs/Testing/ActionMarkerBoundary 结果目录，目录中应有同名 XML 和 Dotnet.trx。隔离复演另需具备 Starter 与私库权限。按提交逆序撤回文档及新增测试可恢复到 #88，运行时无需回滚。
