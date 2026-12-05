# 技术专题 04：Action 动画速率曲线积分归一化与事件架构

**状态**：技术设计草案；未执行 Unity 播放器实验。  
**范围**：独立时间映射、片段裁剪、ActionDuration、MotionProfile、事件轨道及消息总线；不替换原战斗 FSM。  
**证据**：用户关于既有 MotionProfile 速率曲线的描述；本会话上传的 `Animancer Pro v8.0.0.unitypackage` 中 `AnimancerEvent.Dispatcher.cs`、`AnimancerState.Events.cs`、`ClipTransition.cs`；上传的 X/Y/Z 曲线文字资料只涉及位移曲线采样与拟合，未给出既有速率曲线源码。

## 1. 基准语义

- `D_base`：ActionData 基础逻辑时长（秒），不强制等于动画 ClipLength。
- `a,b`：非破坏性采样区间，原 Clip 归一化起点与终点，`0<=a<b<=1`。
- `L`：完整 Clip 时长（秒）；`S=L*(b-a)` 为被选动画片段长度（Clip seconds）。
- `u`：Action 逻辑归一化时间（0→1），由 ActionClock 根据 Gameplay 速率推进。
- `m(u)`：作者绘制的相对动画速率曲线，定义域是 **Action 归一化时间**，不是 Clip 归一化时间；要求有限、非负，建议严格正。
- `A(u)=∫_0^u m(s) ds`；`I=A(1)>0`。
- `F(u)=A(u)/I`：单调非降的 *源动画完成度*；`F(0)=0,F(1)=1`。
- `ClipTimeSeconds(u)=L*a + S*F(u)`：每一帧直接求采样位置。动作倍率变化时只改变 `u` 推进速度，不需要重新矫正曲线尾部。
- `dClipTime/dRealTime=(S/D_base)*(dτ/dt)*m(u)/I`，其中 `u=τ/D_base`，`dτ/dt` 是 Gameplay 速率倍率。

> 对比：如果速率曲线是 Clip 进度 `x` 的函数，则 `dx/dt = (k/D)m(x)`，完成条件为 `k=∫_0^1[1/m(x)]dx`，不是 `1/∫m`。两种定义必须在编辑器中禁止混用。

### 数学核对示例

Clip 片段长 `S=1.2s`，ActionDuration=`D=0.8s`，匀速匹配为 `1.5×`。

速率曲线关键点 `(0,0.8),(0.5,0.8),(0.8,1.2),(1,1.2)`，线性插值：

- `I = 0.5*0.8 + 0.3*(0.8+1.2)/2 + 0.2*1.2 = 0.94`。
- 全局归一化 `k=1/I=1.063829787`。
- 速率范围：`1.5 * 0.8 / .94 ≈ 1.2766×` 至 `1.5 * 1.2 / .94 ≈ 1.9149×`。
- `u=.5` 时实际完成度 `F=.4/.94≈.42553`；`u=.8` 时 `F=.7/.94≈.74468`；`u=1` 时 `F=1`。
- 保留节奏比例 `1.2/0.8=1.5`；无尾部特殊补帧。

## 2. 设计选型

**默认：全局积分归一化**，原因：保留相对节奏、端点精确、无需尾部突增，便于可视化。要承认它会修改作者输入的绝对倍率；当需求为“0.8× 这一段绝对不能动”时，必须改用带约束重映射。

**可选：受约束最小形变修正**。令 `m_new(u)=m(u)*(1+λh(u))` 且 `λ=(1-I)/∫m(u)h(u)du`。`h(u)=1` 恰好回到全局归一化；选择局部 `h` 会集中修正到某段，容易发生速度峰值或导数断点。更强的方案是带速率、斜率与加速度约束的最小形变优化，不保证所有输入可行。**禁止不检查就隐式尾部补偿**。

必须校验：关键点时间严格递增，端点覆盖 `[0,1]`，速率有限，积分正值，修正倍率有限；剪辑区间有效；Authoring 提示总量误差、最低最高速度和速率变化率；在约束不可同时满足时提示冲突，不暗中改动作总时长。

对于 Unity `AnimationCurve`，默认曲线由切线控制，**不等于线性插值**。若产品要求每段为直线，可存储自定义 `PiecewiseLinearRateKey`，使用梯形面积解析积分，或者强制关键帧切线为 Linear 并验证实际曲线。任意 Hermite 曲线可离线积分/构造查表，提供明确精度上限。

## 3. 时间求值实现策略

建议烘焙只读 `RateIntegralTable`（各节点累计面积、段斜率、总面积），每个 `ActionRuntimeInstance` 单独持有 `ActionClock`、Clip 片段及播放句柄；每帧二分段落求 `A(u)`，不在热路径做数值积分或分配对象。可以通过独立适配层对 `AnimationClipPlayable.SetTime(clipTimeSeconds)` 进行确定性采样，并手动控制对应 PlayableGraph 求值，或者在自动播放方案下由积分得到目标播放速率；两种方案须分别实验验证时间对齐、Root Motion 和同步组兼容性。

**特别注意**：上传 Animancer v8 `AnimancerEvent.Dispatcher.OnSetTime()` 会将上次归一化时间标记设为 NaN，随后第一次更新重新捕获时间基准。如果每帧 `SetTime`，不能假定内建 Animancer Event Dispatcher 会可靠触发所有跨越 Marker。Gameplay 事件必须由 ActionClock 自己的 `[u_prev,u_curr]` 越过检测驱动；Clip 级视觉 Marker 若使用独立曲线时间也应从实际 Clip 进度显式调度。

### 动态攻速

`dτ/dt = attackRate(t)`；`u=τ/D_base`。无论动作中途 buff 增减如何，`F(u)` 映射仍可保证在 `u=1` 时完成 Clip 片段。若 Timeline 事件按 Action 归一化时间定义，不受 Clip 长度与速率变化影响。暂停或 HitStop 需要显式冻结哪个时钟。避免使用已缩短的 `D_eff` 后重复乘 `attackRate`。

## 4. 动画事件与消息总线不是同一个系统

上传源码可核实：

- `AnimancerEvent.Sequence`：绑定在动画 State 或 Transition 上的带时间的事件/结束事件集合；
- `AnimancerEvent.Dispatcher`：比较前后归一化时间，处理循环/倒放越过；显式 SetTime 时重设时间基准；单帧全部循环补发次数有限；
- `AnimancerState.Events`：区分共享/拥有事件，默认不在淡出状态触发；
- `ClipTransition`：有 `NormalizedStartTime`、事件相关 EndTime、速度等；它的 `Length` 计算包含事件的结束时间概念，但不代表真正的可复用 Clip Segment Player。

**目标架构**：

```
Input -> ActionResolver/FSM (同步、热路径)
          -> ActionClock.Advance
          -> ActionTimeline Crossings (Commit/Hit/Cancel Rules；直接确定性执行)
          -> MotionProfile MotionRequest -> KCC
          -> AnimationTimeMapper -> Playables
          -> PresentationMarker Router
                -> VFX/SFX/Camera immediate or bounded queue
                -> Existing Message Bus -> UI/Telemetry/Noncritical observers
```

`CancelWindow` 是按 `[u0,u1]` 查询的 Gameplay 数据，不是消息。命中事务应有 ExecutionId/OnceGuard、优先级与失效语义，绝不依赖 Animancer `OnEnd` 完成游戏动作，也不要因为旧动画 CrossFade 尾部继续播放就再次产生伤害。普通视觉事件可复用动画本地 Marker / Sequence；消息总线负责跨系统传播与解耦，不管理骨骼时间采样。

## 5. 需要验证的实验

| ID | 场景 | 验收 |
|---|---|---|
| RATE-01 | 恒定 `m=1`、完整 Clip | `F(0)=0,F(1)=1`，轨迹线性 |
| RATE-02 | 0.8→1.2 分段线性 | 不改变先慢后快趋势、完整度精确 |
| RATE-03 | 速率曲线含负值/NaN/零积分 | 明确报错，禁止下发到播放层 |
| RATE-04 | 大幅度修正触碰播放速率上限 | 报约束冲突，不偷偷尾部加速 |
| RATE-05 | 动作中段攻速 Buff 改变 | `u` 单调推进，结束时 Clip 恰好完成 |
| RATE-06 | HitStop、暂停、取消、跳时间 | 事件不会多发/漏发且取消规则可解释 |
| RATE-07 | 同一 Clip 由不同 Action 使用 | 各自内嵌 Binding，无可变状态互相污染 |
| RATE-08 | 每帧 Playable.SetTime + 事件 | 验证 Animancer 事件失效风险，建立本地 Marker 调度 |
| RATE-09 | 50/100 角色 CPU/GC | 热路径零新增 GC，表查找比每帧积分更轻 |
| RATE-10 | X/Y/Z MotionProfile 同步 | 时间映射、运动位移、角色位移和动画一致且不重乘速率 |

## 6. 新增 ADR 草案

- ADR-040：AnimationRateCurve 采用 ActionNormalized Time 定义。
- ADR-041：全局积分归一化默认启用，约束不可行时告警而非隐藏尾部修正。
- ADR-042：分段线性曲线进行解析积分并烘焙累计面积；任意曲线使用离线 LUT。
- ADR-043：Gameplay Action Event、Animation Marker 和全局 Message Bus 三层解耦。
- ADR-044：ActionClock 统一决定事件时间、动画位置和 MotionProfile 进度，但各子系统可有显式独立时钟策略。

**下一步**：继续既定第八轮 Root Motion / MotionProfile / KCC 和统一时间体系源码评审，此报告作为前置时间契约。
