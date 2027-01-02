# Animancer Pro 8.0 源码研究专题 01：高级 Locomotion 与动画分层

> 范围：蓄力移动与全身释放、步态相位、左右脚停止、Walk/Run/Sprint、脚滑检测、Pivot、Turn in Place、闪白与硬切。研究基础是用户上传的 `Animancer Pro v8.0.0.unitypackage`，以下仅分析实现职责与接口事实，不复制商业源码。自研部分是候选方案，未经 Unity 运行时验证。

## 结论

Animancer 8.0 的 Playables 播放、Layer、AvatarMask、WeightedMask 和 Mixer 归一化时间同步是成熟的底层构件，能够支持“移动中上半身蓄力、释放时全身动作接管”。但“真实足部触地相位”“足部感知 Stop 选择”“脚部锁定、步长修正”“Pivot 及 Turn in Place 规划”“滑步诊断”并不等于现有播放器自动支持。适合做成可选择集成的 Locomotion Authoring / Runtime 扩展，不应侵入 Gameplay 状态机的权限决策。

## 1. 从源码得到的证据

| 议题 | 源码及定位 | 观察到的机制 | 不应额外推断的结论 |
|---|---|---|---|
| 上下半身分层 | `Samples~/04 Layers/01 Basic Layers/LayeredCharacterAnimations.cs:43–91` | 基础层播放 Idle/Move，带 AvatarMask 的 Action Layer 播放动作并淡出 | 不等于自动处理全身攻击接管和停走 | 
| 动态全身接管 | `Samples~/04 Layers/02 Dynamic Layers/LayeredAnimationManager.cs:50–81` | 当允许全身动作时，在 Base Layer 另行播放与 Action 相同的动作并对齐时间 | 不保证所有蓄力释放动画都姿态连续 |
| Layer API | `Runtime/Core/Nodes/AnimancerLayer.cs:152–175` | `IsAdditive` 和 `Mask` 被配置到层 Mixer | Mask 更新和多层切换不是免费操作 |
| 自定义柔性骨骼权重 | `Runtime/Core/Weighted Mask Layers/WeightedMaskMixerJob.cs:25–80` | 用骨骼句柄与权重数组对局部位置和旋转混合；Root Motion 按层权重处理 | 并非对根运动也采用每根骨骼的 Mask |
| Walk/Run 1D | `Runtime/Mixer States/LinearMixerState.cs:224–289` | 邻近阈值权重线性插值，最高阈值上方可外推播放速度 | 不自动匹配实际 KCC 速度或脚步运动 |
| Mixer 时间同步 | `Runtime/Mixer States/ManualMixerState.cs:1120–1233` | 按加权归一化时间及速度求共同目标，并调整每个子 Playable 的播放速度 | 不是触地 Marker 感知的 Foot Phase Synchronization |
| 跨状态时间同步 | `Runtime/Utilities/TimeSynchronizer.cs:88–153` | 可在跨播放状态时保存和恢复分组归一化时间 | 不适合把 Idle 的时间当作步态相位 |
| Foot IK | `Runtime/Core/Nodes/ClipState.cs:118–124` | ClipState 可设置 AnimationClipPlayable 的 Foot IK 开关 | 不是完整的 Foot Lock + World Anchor 模块 |

资料对照：
- Animancer 原版 [Mixer Synchronization](https://kybernetik.com.au/animancer/docs/manual/blending/mixers/synchronization/)
- [Dynamic Layers](https://kybernetik.com.au/animancer/docs/samples/layers/dynamic/)
- [Weighted Mask](https://kybernetik.com.au/animancer/docs/manual/blending/layers/weighted/)
- Unity [Blend Trees](https://docs.unity.cn/6000.2/Documentation/Manual/class-BlendTree.html)
- Unity [AnimationLayerMixerPlayable](https://docs.unity.cn/6000.0/Documentation/ScriptReference/Animations.AnimationLayerMixerPlayable.html)
- Unity [Humanoid Clip Mirror](https://docs.unity.cn/6000.3/Documentation/Manual/class-AnimationClip.html)
- Epic [Pose Warping](https://dev.epicgames.com/documentation/unreal-engine/pose-warping-in-unreal-engine?lang=en-US)

## 2. 需求一：移动中蓄力、松开后全身攻击

**两层模型**：`Base Layer = Locomotion`，`Action Layer = Charge UpperBody`，释放时切至全身攻击。动画工具只处理播放与姿态，Gameplay 决定是否允许输入和能否取消动作，KCC 决定实际速度收敛与碰撞。

```
Gameplay (Charge/Hold/Release, MovePolicy)
   |                  |
   v                  v
Base Locomotion      Upper Charge Pose
   \                  /
    Layer Mixer + PerBone Mask
           |
   Release Request
           |
 Full-Body Attack Pose / CrossFade
           |
      Optional IK
           |
       Animator
```

候选 A：双层接管。Base 由 Walk/Run 转入 FullBodyAttack；上半身 Layer 在重叠期间淡出，需同步进入攻击动作；最简单，可大量复用内置 AnimationLayerMixerPlayable。

候选 B：Mask 扩展。Action 姿态一开始只影响上半身，释放过程中下半身的 Mask 从 0→1；适合连续的蓄力、出招和收招，但更多骨骼权重与 IK 细节，复杂度高。建议 A 起步，B 为高级模式。

示意 Mask：

| 部位 | Hold | Release |
|---|---:|---:|
| 骨盆和腿 | 0 | 1 |
| 腰部 | .25 | 1 |
| 上脊柱 | .8 | 1 |
| 手臂 | 1 | 1 |

`m_b(t) = lerp(m_b_start,m_b_end,f(t))`

输入锁定不等于把移动速度瞬间设成 0；硬停止、阻尼刹车和攻击 Root Motion 的优先级必须由 Gameplay/KCC 决定。

## 3. 需求二：根据左右脚相位选择 Walk→Stop→Idle

**先修正概念**：触地(Contact)不必然意味着支撑(Plant/Stance)，左脚在前也不代表左脚承担主要重量。Stop_L/Stop_R 最好约定为**最终主要支撑脚**，而不是“触地脚”或“前脚”。

```
Walk/Run/Sprint
   ↓ StopIntent
Foot Contact + Phase + ActualSpeed + ExpectedStopDistance
   ├── Stop_L → Idle_L
   ├── Stop_R → Idle_R
   └── EmergencyStop → NeutralIdle
```

建议 Metadata：ClipPhaseTrack：LeftContact、LeftToeOff、RightContact、RightToeOff、LeftPlantWeight、RightPlantWeight、是否循环、可用停止入口（Stop Entry Windows）、终点兼容姿态标签。标记可人工、离线半自动提取；不建议从足部 Y 轴单独推导所有接触事件。

基础归一化相位：

`φ_i = frac(t_i/T_i + offset_i)`

真正跨 Clip 语义相位映射：

`τ_i = inverse(F_i)(φ_common)`

其中 `F_i` 应是分段单调的足部语义相位映射，而不仅是原始 normalized time。未标记相位时自动回退到标准 normalized sync。

停止距离模型（匀减速假设）：`d_stop≈v²/(2a)`；真正的 Stop 策略还需要根据当前脚步、预测制动距离以及动画数据决定何时踏最后一步。应同时支持 Responsiveness（立即停止）与 Foot Fidelity（尽量完成步伐）两种可配策略。

镜像：Humanoid 的导入/Animator 状态有 Mirror，但不能假定 `AnimationClipPlayable` 任意 Clip 都有通用运行时镜像属性。MVP 使用显式双资源或导入/离线烘焙镜像，Generic/武器不对称另行处理。不要用负 Scale 取代骨骼动作镜像。

## 4. 需求三：真实步频、步长与滑步诊断

定义：
- `v_desired` = Gameplay 期望速度；
- `v_actual` = KCC 实际速度；
- `v_anim` = Clip 当前步频和自然位移对应速度。

对于自然运动速度标定为每循环位移 `D`、时长 `T` 的动作，播放倍率 `r`：

`v_anim(r)≈rD/T`

例：`D=2.4m,T=.8s`，自然速度 `3m/s`；若角色实际 `4.2m/s`，固定步长下的候选 `r=4.2/3=1.4`。但播放倍率过大使步频不自然，需要同时考虑步长修正。

速度分解：`v ≈ gait_frequency × distance_per_gait_cycle`

相位同步的两个 Clip，其实际播放倍率：

`r_walk = c T_walk`，`r_run = c T_run`

其中 `c` 是选定的公共循环频率。可以尝试 `c≈v_actual / L_blend`，但真正的 `L_blend` 是待标定量，不必然等于样本步长线性平均。

**脚滑测量**：世界空间支撑脚速度，而不是整体角色看着是否顺眼。建议显示足部 Ground Anchor、轨迹、接触权重、当前相位、Root/KCC 速度；误差指标：

`E_slide = integral( contact(t) * length(v_foot_world_XZ(t)) dt )`

`E_slide` 单位为米，每次接触期累计脚掌滑移距离；可配零速度死区和接触置信度，支持与 `StrideWarping`、`FootLock/IK` 切换结果对比。

先做固定地面、固定摄像头、世界网格、足部轨迹的诊断场景，再讨论高级动画系统如何避免滑步。

## 5. Run/Sprint：运动状态设计与工具边界

运动设计层有 Sprint 意图、体力、速度上限、武器/战斗状态限制；Animation Presenter 不决定这些 Gameplay 属性。可定义 `AllowedGaits`、`SelectedGait`、`ActualLocalVelocity`、`FacingMode`、`TurnRate` 等输入。

| 情况 | 动画工具需要帮助 |
|---|---|
| Walk ↔ Run | 1D/2D 混合、相位同步、playback rate 曲线、异速步幅修正 |
| Run ↔ Sprint | 独立步态/Start/Stop 资源，过渡曲线，是否有专属姿态与武器状态 |
| Sprint 转向 | 更大的制动半径、Pivot 选择、方向 Warping |
| Sprint 禁用 | 不改变体力/属性，只接受 Gameplay 给出的最终意图 |

如果 Sprint 只是同一动画倍率升高，视觉上通常不理想；动作形态、躯干前倾、摆臂、腾空比例可能都不同，应支持专属数据集。状态机负责可否跑，动画工具负责怎样跑。

## 6. Pivot / Turn in Place / 硬过渡与闪白

- `Turn in Place`：实际平移速度接近 0，朝向变化明显，站立换脚/转体；可用 45°/90°/180° 转身动画或 RootYawOffset + IK。
- `Pivot`：移动中大角度改变方向，先制动、重心落脚、再转向/加速；不只是把模型立即旋转。
- `Strafe`：角色朝向与移动方向分离；锁定目标时，移动方向突然反转，不应一概触发整个人的 Pivot。

角误差：`Δψ = atan2(sin(ψ_target-ψ_actor),cos(ψ_target-ψ_actor))`。以速度、角度、角速度、战斗锁定模式、当前足部相位作为选择特征。阈值必须有迟滞，防止状态来回抖动。

硬切（0 时长）有合理用途：瞬移、特殊命中反馈、某些强制姿态重置、风格化战斗。但硬切不保证姿态连续，应可以配合 VFX/闪白和 HitStop 作为感知遮蔽。真正的闪白一般是材质/渲染表现而非骨骼动画，其时序由 Event/Effect Track 控制。如果想说的是“闪避”，那属于移动权限、动作位移与 KCC 相协调的另一类战斗动作。

## 7. 自研模块职责草图

```
Gameplay / CharacterController
    ├── DesiredMove, AllowedGaits, ActionPolicy
    └── KCC ActualVelocity, ActualYaw
           |
           v
LocomotionPlanner (optional integration layer)
    ├── GaitSelection (Idle/Walk/Run/Sprint)
    ├── StartStopSelector + FootContactState
    ├── Pivot/TurnSelector
    └── RootMotionCoordination
           |
           v
AnimationPresenter (core animation package)
    ├── Playback + CrossFade
    ├── BlendSpace + PhaseSync
    ├── LayerStack + BoneMask
    ├── Optional PoseCorrection
    └── PlayableGraph / Animator
           |
           v
Animation Debugger / Preview
    ├── Contact/Phase/Velocity/Speeds
    ├── Weight, Skeleton, Trajectory
    └── FootSlideMetric
```

## 8. 最小数据模型草案（非 Animancer 源码）

```csharp
public enum GaitId { Idle, Walk, Run, Sprint }
public enum SupportFoot { Unknown, Left, Right, Both }

public readonly struct LocomotionObservation
{
    public readonly Vector3 ActualLocalVelocity;
    public readonly float ActualTurnRate;
    public readonly SupportFoot Support;
    public readonly float GaitPhase;
}

public interface ILocomotionAnimationPresenter
{
    void SetLocomotion(in LocomotionObservation observation, GaitId gait);
    void PlayFullBodyAction(AnimationClip clip, float fadeDuration);
}
```

不是让一个 `ILocomotionAnimationPresenter` 决定角色能不能进入 Sprint，也不要求 Phase/Support 足部数据总是存在；应支持降级路径。

## 9. 技术选型与验收实验

| 实验 | 必须记录 | 验收点 |
|---|---|---|
| EXP-L01 移动中蓄力→释放 | Layer/PerBone 权重、身体姿态、KCC 速度 | 上身不跳、腿部可完整接管；输入受 Gameplay 限制 |
| EXP-L02 Walk↔Run | 两 Clip 归一化时间、Foot Contact 相位、实际倍率 | 比较普通同步和语义相位同步 |
| EXP-L03 Stop_L/Stop_R | 停止请求、支撑脚选择、剩余停止距离 | 正确进入兼容 Idle，不强拉摆动脚 |
| EXP-L04 Mirror | Humanoid/Generic、镜像后左右足部事件 | 不损坏武器与左右骨骼语义 |
| EXP-L05 滑步 | 左右足世界空间轨迹、Root/KCC 速度 | 量化原始/步频/步长/IK 四种配置差别 |
| EXP-L06 Sprint | Walk/Run/Sprint 相位、速度、视觉测试 | 判断独立步态资源是否必要 |
| EXP-L07 Turn in Place | RootYaw、脚锁、目标朝向 | 转身后角色朝向正确，脚不持续打滑 |
| EXP-L08 Pivot | 进入速度、方向夹角、停止/旋转距离 | 不原地瞬转、不假性向后滑 |
| EXP-L09 Hard Cut | 姿态跃变、HitStop、VFX 时序 | 明确哪些突然切换是被设计允许的 |

## 10. 后续源码研究顺序

本专题作为“第四轮”后的应用层插篇，不替代原纲。**下一正式轮仍为第 05 轮：深入 `LinearMixerState`、`MixerStateT`、`ManualMixerState.ApplySynchronizeChildren()` 的参数速度、相位同步、父子 Mixer 与 TimeSynchronizer。** 首先确定它怎样影响播放时钟、混合权重、循环边界和脚步相位。然后进入第 06 轮 `Layer/WeightedMask/Animation Jobs`；第 07 轮 Event；第 08 轮 Root Motion/KCC；第 09 轮 Editor；第 10 轮性能与产品交付。

**结论**：高级动画插件的差异化不必是重写 Animancer 的 CrossFade，而应是通过可观测、可编辑、可测试的 **Gait + Motion + Pose + Diagnostics** 接口，使角色每一次起步、停步、转身、跑动和动作切换具有明确、可验证的身体运动逻辑。
