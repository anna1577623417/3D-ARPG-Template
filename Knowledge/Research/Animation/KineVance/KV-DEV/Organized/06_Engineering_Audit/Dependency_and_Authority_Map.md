# 程序集边与写入顺序

**SOURCE**。版本与路径见[工程快照](KV-DEV-00_Current_Architecture.md)。下表由 Git 树解析，列出 asmdef 的项目间直接 references，不含 Unity 自带模块与测试框架。完整路径均从 Assets/Arpg 起或显式列出。

|程序集|直接依赖|平台声明|引擎引用|配置路径|
|---|---|---|---|---|
|Arpg.Editor.Animation|Arpg.Presentation.Animation|Editor|可用|Assets/Arpg/Code/Editor/Animation/Arpg.Editor.Animation.asmdef|
|Arpg.Gameplay.Action|无|不限|无|Assets/Arpg/Code/Runtime/Gameplay/Action/Arpg.Gameplay.Action.asmdef|
|Arpg.Integration.ActionAnimation|Arpg.Gameplay.Action, Arpg.Presentation.Animation|不限|可用|Assets/Arpg/Code/Runtime/Integration/Animation/Arpg.Integration.ActionAnimation.asmdef|
|Arpg.Presentation.Animation|无|不限|可用|Assets/Arpg/Code/Runtime/Presentation/Animation/KV/Arpg.Presentation.Animation.asmdef|
|Arpg.Core|无|不限|无|Assets/Arpg/Core/Arpg.Core.asmdef|
|Arpg.Sandbox.Animation|Arpg.Presentation.Animation, Arpg.Gameplay.Action, Arpg.Integration.ActionAnimation|不限|可用|Assets/Arpg/Sandbox/AnimationLab/Arpg.Sandbox.Animation.asmdef|
|Arpg.Sandbox|Arpg.Core|不限|可用|Assets/Arpg/Sandbox/Arpg.Sandbox.asmdef|
|Arpg.EditMode.Tests.Action|Arpg.Gameplay.Action|Editor|可用|Assets/Arpg/Tests/EditMode/Action/Arpg.EditMode.Tests.Action.asmdef|
|Arpg.EditMode.Tests.Animation|Arpg.Presentation.Animation, Arpg.Editor.Animation|Editor|可用|Assets/Arpg/Tests/EditMode/Animation/Arpg.EditMode.Tests.Animation.asmdef|
|Arpg.EditMode.Tests|Arpg.Core|Editor|可用|Assets/Arpg/Tests/EditMode/Arpg.EditMode.Tests.asmdef|
|Arpg.PlayMode.Tests.Animation|Arpg.Presentation.Animation, Arpg.Sandbox.Animation, Arpg.Gameplay.Action, Arpg.Integration.ActionAnimation|不限|可用|Assets/Arpg/Tests/PlayMode/Animation/Arpg.PlayMode.Tests.Animation.asmdef|
|Arpg.PlayMode.Tests|Arpg.Sandbox|不限|可用|Assets/Arpg/Tests/PlayMode/Arpg.PlayMode.Tests.asmdef|

Gameplay.Action 与 Presentation.Animation 之间没有项目引用边。Integration 同时依赖两者。Editor.Animation 只在 Editor 使用 Presentation。当前核心没有反向指向沙盒、ADS、KCC 的项目边，但仍属于 Arpg 命名空间并使用 Unity。独立分发要另做包安装验证。[类型引用表](Type_Consumers.csv)逐一列出受控代码中工程类型在其他文件出现的位置，词法命中可能包含注释，不能识别反射、序列化或推导类型；资源引用见[资产清单](Asset_Migration_Inventory.md)。

## 真正写入什么

|写入对象|写入方、入口与时间|只读方与边界|
|---|---|---|
|动作秒、进度、终态|Code/Runtime/Gameplay/Action/ActionClock.cs:34–104 由绑定显式 TryAdvance 推进，范围裁到时长，暂停维持原值|Binding 取 Snapshot，TimeMap 和游标分别采样。禁止把 Clip.Time 再反馈为第二动作时钟|
|动作图时间和交接|Code/Runtime/Integration/Animation/ActionKineVanceBinding.cs:105–121 每次成功推进后按映射秒 Seek 或 SampleMasked|暂停时淡变增量为零。超出末端的 elapsed 对时钟会截断，淡变使用传入增量，需专测大步跨终态与回调再入|
|移动相位与速度|同目录 CharacterActionPlayer.cs:77–127 仅接受外部值，成功后缓存；全身动作占用时拒绝|Sandbox/AnimationLab/CharacterPreview.cs:110–117 用 Phase + seconds 驱动示范，未按实际位移推导步频|
|图输出|Code/Runtime/Presentation/Animation/KV/ClipPlayback.cs:37–69、592–629 拒绝 Controller、applyRootMotion、已绑定输出，按需创建手动图，停止解绑并销毁|叠加层共用主图。外借 Animator 的生命周期须明确，不能同时再构造独立 MarkedClipPlayer 抢占|
|事件|ActionKineVanceBinding.cs:97–120 交付游标跨度，CharacterActionPlayer.cs:170–231 同步通知|业务只消费有效代次。启动 Marker 可能在 Start 返回 ID 前回调，不能靠调用方尚未赋值的字段识别|
|独立沙盒与预览|Sandbox/AnimationLab/ActionBindingLab.cs:39、66、93–94、118–143 直接调绑定。Code/Editor/Animation/ClipPreviewSession.cs:31–48、66–95 创建隔离场景，禁原生事件，手动 Seek，先释放图再销毁克隆和预览|独立预览验证姿态，不派发角色 Marker。不能拿测试图的 Evaluate 次数代表正式宿主|
|计划位移、碰撞后实际位移、世界朝向|当前 Runtime 查无对应唯一写入方|测试脚本转动 Transform 是输入条件，禁止从前跑权重直接推断真实速度或墙面响应|

### 一次逻辑推进可以包含多次求值

速度路径在 CharacterActionPlayer.cs 第 103–104 行依次提交权重和相位。ClipPlayback.cs 第 399、485 行各 Evaluate(0) 一次；发生姿态或图层淡变时第 256、155 行还可能求值。相位、Marker 和图求值须分列计数。线性 CrossFade 在 Advance 中按各自时长更新输入，退场后回收。BeginPoseFade 则在第 177–233 行冻结旧来源姿态，重基于当前权重，AdvancePoseFade 按寿命衰减。两者都没有估算姿态导数。

**PROPOSAL**。动作替换、回调接招、Seek、变速和遮罩释放都应作为合并写图的边界。保留一条不优化的参考序列，按 Tick 对照事件、相位、权重、骨骼与资源释放。当前不启用离屏省算策略。
