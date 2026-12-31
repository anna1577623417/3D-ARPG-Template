# 只读审计、缺口与下一批

**审计基线** main 7fe2936261d2579fd385d0b2602628ab102c31c2。R41 Evidence.md 记录的是 864c4b5。没有从 feature/kv-additive-cadence 或 PR #100 推断主线能力。下列位置均以 Git 对象为准，未执行 Unity。

## 三条需要保护的真实路径

|定位|实际责任|未来检验|
|---|---|---|
|Gameplay/Action/ActionClock.cs:36–80|Start、Replace、TryAdvance、暂停和取消，按动作 ID 防止旧调用|T06 保留旧请求拒绝能力，另验跨角色代次。ActionClockTests.cs:10–64 可作基准|
|Presentation/Animation/KV/ActionClipDefinition.cs:24–46|已有 ScriptableObject 及 Clip、时长、裁剪、速率、Cue。预览拒绝循环、原生事件等输入|T02 不按研究中的 SO 后缀再建一套同义类型。原片段循环与 ADS 段循环分开讨论|
|Integration/Animation/CharacterActionPlayer.cs:131–151|全身与遮罩两个入口读取 definition.Duration，还有直接传 Clip 的入口|T02/T07 两入口都要迁移对照，不能只改 Inspector|
|Integration/Animation/ActionKineVanceBinding.cs:39–120|预建时间映射和事件游标，校验 Animator，播入后启动或替换时钟，再按 Progress 采样|这是表现和时钟桥接，未证明资源预留、碰撞、结算具有事务性|
|Presentation/Animation/KV/ActionMarkerCursor.cs:31–58|Restart、Advance、Cancel 以会话与进度工作|T06 先确定旧 Cue 时间域，暂不赋予攻击判定语义|
|Presentation/Animation/KV/ActionClipTimeMap.cs:25–86|非负节点、峰值归一、梯形积分、进度二分查找|T03 复用正向映射。ActionTimeTests 中已有积分与平台测试|
|Editor/Animation/ActionClipDefinitionEditor.cs:43–81、211–254|反查零速区间要求手选；已有 Marker、动作秒和源秒显示|T10 对照 ClipPreviewSessionTests.cs:225–253，不能自动取平台首帧|
|Editor/Animation/ClipPreviewSession.cs:20–93|隔离播放、定位、释放|T10/T14 小窗复用候选，另查 Undo、多窗口和无副作用|

运行时相对 Assets/Arpg/Code/Runtime，编辑器相对 Assets/Arpg/Code，测试相对 Assets/Arpg/Tests。Assemblies.csv 展开 Assets 全部 12 个 asmdef 的直接依赖，未发现 asmref 或环。Gameplay.Action 和 Presentation.Animation 互不直接引用；Integration.ActionAnimation 同时依赖两者。Editor.Animation 当前只引用 Presentation.Animation。候选建议把绑定解析留给集成侧，禁止仅为新预览令 KV 反向依赖 ADS。声明图不涵盖反射及所有包。

### 旧资产风险

在 Assets/Arpg/Content/Characters/RobotExpressive 查到两份定义引用相同源 GUID c5db79dfe93337168a2ad9d9a5f80569、子对象 -4423720484003256081。

|定义|资产 GUID|时长 / 裁剪 / 速率 / Cue|
|---|---|---|
|SO_Punch|6bde763bb4a533ab3b6e2406baf3f4a8|0.8333334 s / [0,1] / 1→1 / punch@0.5|
|SO_QuickJab|85e36b44ef112de6ca990588a410c62a|0.35 s / [0.1,0.65] / 1→2 / jab@0.5|

二者说明相同 Clip 允许不同定义。不能按源 GUID 去重或把时长写回共享素材。QuickJab 仍被 ClipPreviewSessionTests.cs:264 引用，Punch 被 LocomotionFeedbackTests.cs:27 与 MovementTests.cs:1609 等引用。仅用作迁移证据，不重新启用旧演示角色或弃用拳击动作。上述检查只读序列化文本，不确认导入后外观。

## 审批与阻塞清单

|编号|事实与影响|建议与解锁条件|
|---|---|---|
|B1|用户在历史 Q047:37 也提出过 2022.3，并非单纯文档笔误。当前 ADR 002 与项目锁定 6000.7.0b11|T01 迁移暂停。维持现状，进入正式开发前确认目标，不将历史改成已否决|
|B2|Q033 明确时间权属与现有实现不同|T02 前确认显式 AD 优先、旧定义只读回退、禁止双乘；逐项核旧引用后才提迁移|
|B3|Fit 关闭时的超长/不足、绝对点越界和平台多解|T03/T04 分别给出截断、持姿、报错示例待选，不猜默认值|
|B4|在 main 的 Assets C# 类型声明检索中未命中 AnimationProfile、AnimationBinding、MotionBinding、ActionScheduler、ActionCompiler 等同名类或结构|只认同名检索结果。ActionKineVanceBinding 不能等同完整目标合同，先追踪别名和旧工程|
|B5|Part 3 未命名.md 零字节；Q010、Q020 明示回答为空|Q011、Q021 有同轮资料，不能据此宣称缺文已找回；后续按提问与时间核对|
|B6|R41 Evidence 引述 ACD 192、ACI 220、CMIR 100 等范围|不计作逐条恢复，须核原台账、冲突和批准状态；本批 F 共97条均保持 Open|
|B7|R41 的历史模拟与当前 Unity 分离|JL、AC 清单均未重新执行。体系完整性及 P0 上线状态均不可据此推定|

## KB 11～20 · 推荐主力编程模型 High

11 核对 Part 1～3 的无时间戳原始问答边界与缺文。12 对齐早期动作单位、状态与技能。13 追踪身份、Generation 和请求上下文。14 核对暂停、取消、替换、反应与控制。15 区分早窗、晚窗、外部打断。16 回读 R04～R06 的时钟边界和跨帧例子。17 对照 R07～R10 的调度与实例状态。18 对照 R11～R14 的轨道、空间和并发。19 回读 R15～R19 的收敛与 UI 文字规格，建立变化账。20 更新追踪表，报告未读区间。继续仅做资料工作，数学冲突单列待深入。
