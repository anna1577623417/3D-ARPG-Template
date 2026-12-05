# KineVance（动势）— API、时间映射与第八轮 Motion/KCC 源码评审

**日期**：2026-11-24  
**性质**：独立插件架构提案；源码已核对，Unity 运行测试尚未执行。  
**产品名**：KineVance / 动势；仅为开发命名，未完成法律或商标检索。  
**证据**：本项目实际上传 `Animancer Pro v8.0.0.unitypackage`，`XZY三轴MotionProfile位移曲线.txt`，用户关于 MotionProfile、ActionData 与积分归一化的描述；官方 Unity Playables/Root Motion API。请避免把该报告当作对商业插件源码的复制实现。

## 1. 关键决议

- **KineVance.Timing** 持有纯数学时间重映射、分段线性曲线积分和输入校验，不依赖 `ActionDataSO`、`MotionProfile` 或用户的 KCC。
- **ActionDataSO** 持有动作逻辑持续时间、标签、取消窗口与一个**内嵌的 AnimationBinding**。后者引用通用 `ClipSegment`/`RateShape` 并可按需提升为单独资产。
- **MotionProfile** 仍只持有三轴累计位移、方向与相关运动策略；其编辑器可展示动画速率轨道，但不应成为该速率的唯一数据拥有者。
- **KCC** 持有最终世界空间角色位移的权威。动画 Root Motion 可作为可选输入来源，默认策略为 `ExternalKCC`/忽略动画根位移。
- **运行时推进行为**、**编辑器跳转采样行为**、**动画 Marker** 与 **Gameplay Timeline** 必须定义为不同语义。

## 2. 统一数学

定义 `L` 为原 Clip 秒数，`a,b` 为 0..1 范围且 `a<b`，选定时长 `S=L(b-a)`；`D` 是基础 Action 逻辑持续秒数；`u` 是 ActionNormalizedTime，范围为 `[0,1]`。

作者速率形状 `m(u)>0`，积分 `A(u)=∫_0^u m(s)ds`，`I=A(1)>0`。定义 `F(u)=A(u)/I`，则 `F(0)=0`、`F(1)=1` 且单调递增。Clip 采样位置（以秒计）为 `tclip(u) = La + S F(u)`。由链式法则：

`dtclip/dtreal = (S/D) × (m(u)/I) × r_action(t)`，其中 `du/dtreal = r_action/D`。

- `FitActionDuration`：`D` 与 `S` 决定平均播放速度，不能再无条件独立乘 `BasePlaybackSpeed`，否则会改变终点。
- `FixedBasePlaybackSpeed`：`BasePlaybackSpeed` 权威，Clip 的完成时刻由它和速率曲线决定；动作逻辑 Duration 独立，必须给出片段结束策略。
- `ConstrainedFit`：保留基础倍率偏好和约束，尝试优化；如限制不能共同满足则明确报错。

与 `m(u)` 索引不同，若速率函数是**Clip 相位** `m(x)` 的函数，归一化常数涉及 `∫(1/m(x))dx`，不能用上述 `1/I` 规则。

### 分段线性曲线解析积分

每段点 `(u0,m0),(u1,m1)`，面积 `Aseg = (m0+m1)(u1-u0)/2`，段内偏移 `d` 时累积面积 `m0*d + (m1-m0)d²/[2(u1-u0)]`。存储每段前缀和；每帧二分定位片段并用解析公式，避免热路径分配与数值求积误差。

**关键数据检验**：时间严格升序、两端覆盖、速率有限且正常模式大于最小值、积分大于零、片段有效；严格匹配 `F(1)` 的误差与作者速率范围/坡度约束分开检验。

## 3. 用户旧系统保留的原则

`ActionData` 是战斗逻辑权威；其 Editor 内嵌 `AnimationBinding`，包括 `ClipSegment`、TimingMode、速率曲线、Fade/Mask/Transition。`MotionProfile` 则持有位移轨道，可以独立设置使用 `ActionPhase`、`AnimationSamplePhase` 或自己的独立进度。推荐 **动作时间默认**，避免动态攻速或时间重映射自动造成位移节奏与距离一起变化。位移方向和旋转空间应明确是 ActionStartFacing 还是 CurrentFacing。

## 4. 公共 API（原创草案，不是 Animancer 源码）

```csharp
namespace KineVance
{
    public enum PlaybackTimingMode
    {
        FitActionDuration,
        FixedBaseSpeed,
        ConstrainedFit
    }

    public enum RootMotionPolicy
    {
        Ignore,       // 外部 KCC 权威
        ObserveOnly,  // 调试记录
        OfferAsMotionSource // 将采样的位移交给外部消费者，而非直接改 Transform
    }

    public interface IAnimationPlayer
    {
        AnimationHandle Play(in AnimationPlayRequest request);
        void AdvanceAction(AnimationHandle handle, float previousAction01, float currentAction01);
        void SeekPose(AnimationHandle handle, float action01);
        void Stop(AnimationHandle handle, in AnimationStopRequest request);
    }

    public interface IAnimationMarkerSink
    {
        void OnMarker(in AnimationMarkerContext marker);
    }
}
```

- `AnimationPlayRequest`：引用不可变的编译后播放计划，含源 Clip 片段、TimingMode、Duration、Fade、Layer、Mask、根运动策略；**不**引用 ActionDataSO。
- `AnimationHandle`：实例级句柄，具有世代号，避免状态被回收后误操作。
- `AdvanceAction`：正常运行时推进，允许通过 `[u_previous,u_current]` 检测事件越过。
- `SeekPose`：随机跳转只采样姿态，不自动产生伤害、VFX、Root Motion 历史增量。
- `Stop`：明确视觉淡出与 Gameplay Action 生命周期不是同一回事。

### 三种时间配置不可混淆

例如原 Clip 1.2s，Range=[0.2,0.9]，`S=0.84s`，`D=0.8s`，Fit 模式平均实际倍率为 1.05×。若用户同时填 `BasePlaybackSpeed=1.2`：

- Fit 模式：1.05× 优先；1.2× 是偏好，显示匹配冲突/修正系数。
- FixedRate 模式：1.2× 优先，片段需要 0.70s；Action 余下 0.10s 必须定义 Hold/Fade/Loop 等行为。
- 禁止隐式双重相乘或既声称精确 Duration 又声称固定 BaseSpeed。

## 5. Animancer v8.0 上传源码核对

| 文件/源码行 | 可确认事实 | 对 KineVance 的启示 |
|---|---|---|
| `Runtime/Core/Nodes/AnimancerState.cs:585–655` | `TimeD` 设置内部时间并通知事件调度器时间设置 | 不能把每帧直接 `Time=` 当成事件正常推进 |
| `AnimancerState.cs:660–702` | `RawTime`/`NormalizedTime` 明确说明直接设置会跳过中间 Events 和 Root Motion | 运行时与 Editor Seek 要区分 |
| `AnimancerState.cs:744–797` | `MoveTime` 可以让后续求值处理跨越区间的事件与 Root Motion，但警告不要在同一帧多次调用 | 增量推进 API 与单次求值调度 |
| `Runtime/Core/AnimancerGraph.cs:284–289` | 设置 Graph 的时间更新模式 | 可以挂接外部时间策略 |
| `AnimancerGraph.cs:1008–1025` | `Evaluate`/`Evaluate(dt)` 实际调用 Graph Evaluate 并调度 Animancer Event Invoker | 需要明确事件与求值阶段 |
| `AnimancerGraph.cs:537–562` | 可在动画输出链路插入 AnimationScriptPlayable Job | 姿态修正/IK 插入点 |
| `Runtime/Utilities/Redirect Root Motion/RedirectRootMotion.cs:60–68` | 使用 OnAnimatorMove 中 Animator 的 deltaPosition/deltaRotation | Root Motion 是可选消费通道 |
| `RedirectRootMotionToCharacterController.cs:43–50` | 将 Animator 位移交给 CharacterController.Move | 实例性的运动桥，而非通用 KCC 求解器 |
| `Runtime/Utilities/Transitions/Transition Types/ClipTransition.cs:43–89` | 起始时间、事件结束时间参与长度查询；不等价于非破坏性 Segment Player | 需要自己的 ClipRange 边界实现 |

以上是商业源码的行为摘要，而非源码复制。

## 6. 第八轮：运动管线

**默认路径（外部 MotionProfile 权威）**：

```text
Input/AI -> Combat FSM -> ActionClock (u0,u1)
    -> MotionProfile Sample D(u1)-D(u0)
    -> MovementIntent (Z/X/Y, heading, additive/override)
    -> Motion Arbitration (Locomotion, Skill, Knockback, Gravity)
    -> KCC Sweep / Slide / Grounding -> Actual Delta
    -> KineVance ClipTime = SegmentStart + SegmentDuration*F(u1)
    -> Animation Layers -> Inertialization -> Foot IK -> Final Pose
```

三轴累计位移轨道：`Δp_local = D(u1)-D(u0)`；在声明了朝向策略后转换到世界坐标；碰撞后 `Δp_actual` 可小于期望；定义 `e = Δp_desired - Δp_actual` 作为表现纠正/调试输入。注意 XZ 碰撞与 Y 重力、技能上升权威冲突等规则。

**Root Motion 作为可选源**：动画采样得到 `deltaPosition/deltaRotation` 后提交给 MotionArbitration，最终仍通过 KCC 执行；不可同时让 Animator 自动移动 Actor，避免双重位移。与默认的先 KCC 后姿态不同，此模式可能需要分阶段动画预求值/单独根运动提取。避免在没有原型验证的情况下宣称一次 Graph Evaluate 就可以同时得到全部早期 Root Motion 和晚期 Foot IK。

## 7. 中断、时间与运动

- 旧 Action 取消后：取消 Hit/Gameplay 事务、终止或移交剩余 MotionProfile 位移；旧 AnimationState 可以在 FadeDuration 期间继续贡献姿态。
- MotionProfile 段内按累计位移差计算：跳过时间可用 D(u1)-D(u0) 得到完整 delta，但**实际运动**必须按 KCC 的最大步长/细分约束处理，不能把 1 秒位移一帧瞬移。
- 对 ActionDuration/AttackRate 的改变只调整 `u` 推进。`F(u)` 仍单调到终点，但若中途重定目标动作时间，不保证自然视觉，交给 Transition Policy。
- 脚部滑动诊断：测试世界空间支撑脚位移、Hips/Root 偏移、KCC 实际与理论位移。

## 8. ADR 和测试

- ADR-045：插件品牌与公开 API 分层：KineVance（暂定）。
- ADR-046：`ActionData.Duration` 与 `ClipSegment`、`BasePlaybackSpeed` 冲突解析策略。
- ADR-047：积分归一化 `AnimationTimeMapper` 与 Runtime/Seek 双 API。
- ADR-048：MotionProfile 为 ARPG 默认位移权威；Root Motion 可选源。
- ADR-049：ActionClock、Motion/KCC 与 Animation Job 的更新阶段与事件所有权。

测试矩阵：
1. 片段 0.2–0.9、动作 0.8s、FitToDuration，数学终点严格到达。
2. BaseSpeed=1.2 与 Fit=1.05 冲突，应明确告警。
3. 攻速在 u=0.4 时改变，最终端点仍准确；不能重复乘攻速。
4. `m(u)` 0、负值、无穷、NaN、重复横轴，全部校验。
5. 同帧连续 SetTime / MoveTime 与事件重复或丢失行为。
6. Clip Marker 与 Action Marker 在不同时间映射下的越过判定。
7. MotionProfile 冲刺撞墙：实际位移受限，动画不突然脱离角色胶囊。
8. 动作在 u=.6 取消：旧伤害失效、剩余位移按 Policy 停止、姿态淡出。
9. Y 轴技能上升与 KCC 重力权威冲突。
10. RootMotion Ignore/ObserveOnly/OfferAsMotionSource 三模式，绝不双重移动。
11. 角色同帧两次 Action 请求时，时间调度、事件与 Fade 行为可复现。
12. 100 角色的曲线求值开销、分配数和 PlayableGraph 性能。

**验证状态**：已做源码静态审查和数学模型推导；尚未在 Unity 6 引擎中执行这些测试，不能声称性能/视觉结论已经确认。
