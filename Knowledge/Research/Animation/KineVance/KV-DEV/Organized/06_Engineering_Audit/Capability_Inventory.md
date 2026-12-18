# 能力矩阵与反例

**SOURCE**。代码坐标基于[审计快照](KV-DEV-00_Current_Architecture.md)。下表文件名前缀从 `Assets/Arpg/` 起，K = Code/Runtime/Presentation/Animation/KV，A = Code/Runtime/Gameplay/Action，I = Code/Runtime/Integration/Animation，E = Code/Editor/Animation，S = Sandbox/AnimationLab，P = Tests/PlayMode/Animation，T = Tests/EditMode/Animation。省略 .cs。行号指实现或测试，测试存在与本轮是否执行见[基线](Baseline_Test_Report.md)。

|能力、状态|实现与可复用点|限制与需验证的变化|测试坐标 / 优先级|
|---|---|---|---|
|动作生命周期 · 已实现|A/ActionClock 17–104，演员内递增 Id、快照、暂停、取消、替换、终止|无技能流程或资源所有权，跨演员不能只凭 ID|Tests/EditMode/Action/ActionClockTests，P/ClipPlaybackTests 1546 / P0|
|动作定义 · 部分|K/ActionClipDefinition 23–46，Clip、区间、速率及显式点|无独立播放预设、稳定窗口、轨迹元数据，预览拒绝循环和原生事件|T/ClipPreviewSessionTests 29–47 / P0|
|时间映射 · 已实现正向子集|K/ActionClipTimeMap 15–83，峰值归一后梯形积分和区间采样|允许局部零速，无逆映射、循环裁剪、嵌套区间|T/ActionTimeTests，P/ClipPlaybackTests 1152 / P0|
|动作事件 · 已实现|K/ActionMarkerCursor 15–64，按会话单调推进、保序、含零点|取消和过期会话不产出，Seek 不该推进此游标|P/ClipPlaybackTests 1272、1502 / P0|
|循环事件 · 已实现独立入口|K/MarkedClipPlayer 24–104，有效 Handle、速度、静默 Seek、跨多圈、目标独占|与角色动作的 Marker 时间域不同。大步跨圈枚举成本随交付次数增长|P/RobotExpressiveTests 323，P/ClipPlaybackTests 59 / P0|
|图与中断 · 已实现|K/ClipPlayback 168–328、520–629，实际权重重基、旧节点回收、持姿态交接|CrossFade 对当前同 Clip 可短路，Play/Marked 重播语义不同。无速度历史惯性算法|P/ClipPlaybackTests 104、133、151、962、985 / P0|
|1D 速度 · 已实现|K/ClipPlayback 331–403，双输入或多点相邻插值，严增阈值、复用同序 Clip|多点每次执行 O(n²) 判重，不能用同 Clip 表示不同阈值|P/ClipPlaybackTests 1004–1072 / P1|
|局部方向 · 部分|K/ClipPlayback 409–446，Idle + 四轴；S/AnimationLabDriver 223|无正式角色向量入口，八向常驻在 P/MovementTests 289、511 等实验类型|P/ClipPlaybackTests 1073、P/MovementTests 99 / P1|
|同步 · 部分|K/GaitCycle 13–51，K/ClipPlayback 450–485，I/CharacterActionPlayer 88–110|支持双足与多输入同相位，角色速度分支为每个样本构建周期，连 Idle 也要求标记；无通用 Leader、去重脚步、独立待机时钟|T/GaitCycleTests 9–39，P/ClipPlaybackTests 1104–1139 / P1|
|脚滑 · 部分|K/FootSlipAccumulator 14–29，对连续承重帧的世界 XZ 轨迹求长度|需提供可信支撑标注；未补移动平台基准、垂直穿地和每步统计|T/GaitCycleTests 41–53 / P1|
|遮罩 · 已实现一层|K/ClipPlayback 73–155，保留底层并借图创建上层，权重可淡出|同一时间仅一张 Mask，更换前须退层；无通用加法或任意多层栈|P/RobotExpressiveTests 136、183 / P1|
|动作与走跑交接 · 部分|I/ActionKineVanceBinding 38–159，I/CharacterActionPlayer 65–231|低层 Replace 存在，角色入口不接受活动期间直接启动新全身动作。终态恢复历史输入|P/RobotExpressiveTests 17、62、241、283、289 / P0|
|创作预览 · 部分|E/ActionClipDefinitionEditor 21–47、ClipPreviewSession 20–95、ClipPreviewWindow 14–76|隔离预览与手动拖动可复用，尚无带版本诊断的接触与入口编辑器|T/ClipPreviewSessionTests / P1|
|正式起停、转向、空中 · 缺失|P/GaspPlaybackTests 16–20 与实验分支 P/LocomotionRouteTests 150–245 仅有编排和采样|未见接入移动反馈的起停策略、Jump Buffer、Coyote、落地分级。素材可播放不证明输入能驱动状态|脚本化实验受宏限制，真实输入与阻挡测试待补 / P1|
|Motion、KCC、完整 ADS · 缺失|受控 Runtime 10 文件仅 Gameplay/Action、Presentation/Animation/KV、Integration/Animation|缺 MotionProfile、KCC、正式 AD/ADTL 执行器、碰撞反馈和位移合成。外部私有模块未知|无对应正式端到端用例 / P0 范围裁决|
|高级修正与产品化 · 缺失或未知|现有图能暴露输入权重，实验可采集姿态|未见统一参数层、Motion Matching 库、Foot Lock、Stride Warping 实装，目标设备开销未知|保留研究 / P2|

## 三个影响方案选择的反例

**斜向输入。** K/ClipPlayback 第 436–445 行按 $m=|v_x|+|v_z|$ 分配移动总权重 $w=m/\max(v_s,m)$。若 $v_s=4$ m/s，局部 $(0,2)$ 与 $(\sqrt 2,\sqrt 2)$ 均为 2 m/s，分别得到 0.5 与约 0.7071。若目标是同速同权，二者差约 20.71 个百分点。若目标是重建四轴速度向量，当前菱形有其几何理由。角色的标量插值没有此方向项，不能以这个反例指控角色运行出错。对照方案应在相同输入序列下同时测权重、步频与世界滑移。

**省略 delta。** I/CharacterActionPlayer 第 65–75、111–121 行中两参重载向下传 null，调用 CompletePoseFade；非遮罩活动时还会 ReleaseMasked(0)。三参传 0 会走 AdvancePoseFade(0) 保留进度。S/CharacterPreview 第 53–55、110–117、147 行始终传第三参，拖条默认传 0，时钟步进传实际秒。P/RobotExpressiveTests 第 71、79、86 行恰好提供两参、零增量、正增量的检查点。受控业务调用未发现稳定重现的意外快切。新增宿主应显式区分绝对取样和推进。

**停住时的脚。** GaitCycle 的四个点限定在 [0,1)，Inspector 却允许填 1。相同触地点或同脚触地离地重合会在构造时失败。Idle 的均匀占位周期能驱动呼吸，不提供可信脚步事件。站定时若冻结所有输入相位，呼吸也会冻结。应单独验证零速输入长时播放和接触信号抑制。
