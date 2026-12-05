# 13 · CH03_6_Timeline缩放刻度和NTEvent

> 归档状态：原始技术文档完整附录 + 问答整理。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

还有一个设计，有没有轨道缩放和刻度，就像unity的animation编辑器那样 还有就是nt event，这样我们可以把unity的animation event转到我们的系统当做作为替代 但是我现在不太清楚nt track event节点的价值

## AI 回答整理

Timeline 公共 Viewport/Zoom/TimeRuler/Snap；鼠标锚点缩放、水平平移、轨道高度、Fit All、选中聚焦。NT/秒/参考帧通过基础时长 D 换算；显示精度与吸附独立。缩放不影响权威时间。快捷键为候选，需测试。

NT Event 是一次前向跨越触发的类型化操作请求，不等同 Window、Curve、Clip 或真实 Gameplay Event。Window 管持续状态和清理，Curve 管连续值，Marker 管离散命令。装备挂接、资源提交、移动请求、技能信号等通过注册 handler 执行；VFX/SFX/投射物由专项页拥有自己的事件。跨越条件 previousNT < eventNT <= currentNT，0/1 边界专门处理；实例去重、取消后不发未来事件；Seek 只重建状态，不直接执行历史业务。

本轮同时讨论旧 Animation Event 导入、来源追踪、TimeMapper、重复触发问题；该导入方案随后被用户明确延后，原文保留为历史设计，不列入当前施工。

---

## 当时生成的技术文档（完整内容）

独立原文件：[ ARPG_Contact_03_6_Timeline_Zoom_NT_Events.md ](../02_原始技术文档/ARPG_Contact_03_6_Timeline_Zoom_NT_Events.md)。以下为该文件原有 Markdown 文本，不是聊天气泡逐字副本；内部研究链接与设计草案状态按原文保留，本次未重新核验。

# ADTL 03.6 — Timeline 缩放、刻度与 NT Event

状态：设计草案；尚未在 Unity 6.7 工程中编译或验证。继承 03、03.5 的单 Action NT 权威、Common + 专项标签、完整线框与空间编辑规范。本篇不定义攻击检测算法。

## 1. Timeline 公共视图
- 所有专项页复用 TimeRuler、Viewport、Playhead、Snap、TrackTree、Marker/Window/Curve 编辑、Undo。
- 横向缩放、平移、纵向轨道高度、选中项聚焦、Fit All、底部可拖拽范围条。缩放只改变观察范围，不修改资产时间或播放速度。
- 建议 Alt+滚轮以鼠标位置为锚缩放，中键拖拽平移，普通滚轮垂直滚动，Ctrl+滚轮调整轨道高度，F 聚焦，Shift+F Fit All；仅在时间轴获得焦点时生效，待快捷键冲突测试。
- 公共 NT、播放状态、速度、时间单位共享；水平观察范围默认联动，可解除；垂直滚动、轨道折叠与选择按页保存。
- 显示单位：NT、动作逻辑秒、参考帧。基础时长 D，秒=NT*D，参考帧=秒*FPS。非线性 KV 映射由 TimeMapper 管理；编辑参考帧率不等于源动画采样率、渲染帧率、物理步长。帧显示可为小数，吸附时才量化。
- 动态刻度使用 1/2/5×10^k 等步长，依据可见范围、标签宽度决定；帧模式主/次刻度应落在整数帧上。显示刻度与 Snap 独立。Snap 支持 None、NT Grid、Seconds、Frames、Event、Window Edge、Playhead；吸附阈值按屏幕像素定义。

### Viewport 数学
令 a,b 为可见 NT 边界，W 为可用宽度（不含轨道标题），x 为局部横坐标：x=(nt-a)/(b-a)*W；nt=a+x/W*(b-a)。鼠标锚定缩放：u=x/W，anchor=a+u*(b-a)，新 span=(b-a)/zoomFactor，a'=anchor-u*span，b'=a'+span；边界夹紧后锚可能移动。最小 span、正宽度、有限数值必须校验。

## 2. 四种时序语义
| 类型 | 含义 | 示例 |
|---|---|---|
| Window | 持续状态，半开区间 [start,end) | Attack Volume、无敌、取消许可 |
| Marker / NT Event | 正向跨越时刻一次性命令请求或通知 | 资源提交、发射请求、武器换挂点 |
| Curve | 连续参数求值 | Motion、半径扩散 |
| Runtime Event | 实际发生的事实，不是固定时间配置 | HitConfirmed、Deflected、Interrupted |

禁止用 EnableHitbox/DisableHitbox 两个点代替窗口；禁止定时伪造命中事实。强制中断、清理与回滚必须由动作生命周期及各模块所有权处理，不依赖末尾 Marker。

## 3. NT Event 与标签归属
公共事件调度内核统一；业务数据仍由各专项模块持有。Common/NT Events 只编辑跨域或没有专项归属的通用动作事件。Attack Volume 内编辑 Projectile Spawn，VFX 内编辑 Spawn Effect，SFX 内编辑 Play OneShot。Common 可派生只读事件摘要并双击跳转。不复制数据，不在两个轨道重复触发。

典型通用命令：CommitReservedCost、ReleaseReservedObject、WeaponAttach、CustomMechanicStep（通过专门模块校验）。通知：ActionCue、FootContactCue、业务同步信号。明确区分 command（指定接收者、可拒绝）和 notification（已经发生的时序事实，可多订阅）。资源消耗如规定动作开始即扣除则不需要 Marker；状态持续性通常应采用 Window/生命周期。

## 4. 数据与扩展
Marker 包含稳定 ID、NT、注册的类型 ID、强类型 payload、同一时刻顺序、可选显示名。首版强类型内嵌数据或明确的 SerializeReference 子类型；不允许任意方法名/反射作为正式执行入口，不强制每个点独立 SO。使用 Editor Registry 提供创建菜单、Inspector、校验和预览能力；Runtime Registry 提供处理器，两者不能互相依赖。ActionInstance/loopIndex/markerId 用于防重复触发。可复用类型和事件定义，不共享运行时状态。

建议首版只支持 ForwardCrossing + OncePerActionInstance，循环动作有需求时显式选择 OncePerLoop。NT=0 在动作进入阶段派发；NT=1 在正常完成前派发；同一时刻按明确执行阶段/顺序/稳定 ID 排序。正常跨越满足 previousNT < markerNT <= currentNT；不使用浮点相等，不按画面帧触发。暂停/Hitstop 若 NT 不变则不派发。正向大步跨越必须按时间顺序处理所有经过节点。事件请求可能失败，应记录结果；失败不是自动无限重试。发生中断或替换实例后，旧实例剩余普通 Marker 停止执行。重复评估同一区间应去重。循环边界拆分尾段、下一轮进入和头段，避免 0/1 双触发。

命令处理不得直接绕开 ActionScheduler、KCC、资源系统或 Combat Resolution。涉及精确空间的事件（投射物生成）应按 markerNT 求取挂点姿态，或在跨越时刻拆分模拟步；不能默认取帧末姿态。相位顺序需要随运行时调度验证。

## 5. Preview 与 Seek
- Scrub：只求值姿态、窗口、曲线和可重建状态；不提交正式业务命令，不播放所有历史音效。
- Preview Play：使用独立测试环境和模拟处理器，允许预览声音/生成物；不得消耗真实资源。
- Rebuild：从初始状态或 checkpoint 恢复，再按需要重放影响持续状态的事件。例如武器换挂点最好有可重建的状态表达，而不是仅有一次副作用。
- Live Runtime：正常跨越触发；反向 Seek 不意味着反向执行事件；调试回放需要显式状态恢复。
- 独立投射物生成时刻由源 Action NT 管理，生成后由自身时钟管理；不属于第二个源 Action 时钟。

## 6. Animation Event 迁移
Unity Editor 可使用 AnimationUtility.GetAnimationEvents(clip) 获取事件，AnimationEvent.time 为源 Clip 秒数。直接 1:1 映射时 NT=time/clip.length；有裁剪、倒放、重复、分段、重定时和非线性 KV 时间映射时，应根据具体 Clip 引用实例求 TimeMapper 的逆映射/所有有效映射点。无法唯一映射时明确报错，允许人工选择，不静默转换。

迁移流程：选择 AD 与 Clip 片段 → 读取事件及参数 → 映射函数名到注册类型 → 映射时间 → 分流到 Common、VFX、SFX、Attack Volume → 检查成对 Enable/Disable 是否应该改成窗口 → 预览差异 → 用户确认导入。保存来源 Clip GUID/local file ID（如可得）、事件标识/内容指纹、目标片段 ID，支持重复导入冲突检测。源事件不默认删除；迁移后的 KV 播放路径必须验证不会同时执行旧事件，可采用受控的无事件派生 Clip，或经验证的事件抑制策略；不要全局禁用其他系统仍需要的事件。FBX 导入资产和共享 Clip 不能默认破坏性修改。

## 7. UI
在 Common 增加 NT Events 行，菱形标记表示一次性时序元素。多事件允许展开子轨、堆叠显示、搜索过滤；同一 NT 的多个事件保留独立身份与顺序。Inspector 提供 ID、类型、NT/秒/帧、参数、顺序、来源、预览支持状态、校验；右键新增/复制/删除/转移专项页。事件库按 Gameplay/Presentation/Custom 分类；专用 VFX、SFX、Projectile 仍跳转对应模块。Debug Trace 显示 ActionInstance、marker ID、计划 NT、实际派发 NT、接收模块、请求结果、跳过原因。只读摘要不参与调度。

## 8. 验收
1. 切换标签页 NT 与默认水平范围一致；缩放不改资产数据。
2. 鼠标锚缩放、动态刻度、帧吸附、极小窗口操作、轨道高度、Undo。
3. 0.400→0.470 一次跨越 0.405、0.430、0.460，按顺序触发各一次；暂停、重复采样不重复。
4. NT=0 与 1、同时间多 Marker、循环、中断与动作实例重启。
5. Seek 不触发真实副作用；预览可重建持续状态；独立对象生命周期正确。
6. Animation Event 导入正确映射、未知类型告警、重复导入检测、旧事件不双重执行。
7. 专项模块隐藏不影响运行；Common 摘要与实际数据一致。
8. 生成请求使用正确时刻的空间姿态；失败/取消可诊断。

## 9. Unity API 参考
- https://docs.unity3d.com/cn/current/Manual/animeditor-UsingAnimationEditor.html
- https://docs.unity3d.com/cn/2023.2/Manual/UIE-capture-the-pointer.html
- https://docs.unity3d.com/cn/6000.0/ScriptReference/AnimationUtility.GetAnimationEvents.html
- https://docs.unity3d.com/ja/current/ScriptReference/AnimationEvent-time.html
- https://docs.unity3d.com/ja/6000.0/ScriptReference/ModelImporterClipAnimation-events.html
- https://docs.unity3d.com/ja/Packages/com.unity.timeline%401.5/api/UnityEngine.Timeline.SignalEmitter.html

以上是公开 Unity API 参考和项目自定义设计；实际快捷键、事件抑制方式、KV 逆映射及运行时阶段调度待实验验证。

