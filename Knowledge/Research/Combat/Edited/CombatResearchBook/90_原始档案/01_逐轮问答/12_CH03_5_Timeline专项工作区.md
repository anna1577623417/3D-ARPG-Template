# 12 · CH03_5_Timeline专项工作区

> 归档状态：原始技术文档完整附录 + 问答整理。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

《Timeline 标签系统与专项编辑器架构》 继续补充

## AI 回答整理

正式确定 Timeline 的 Common/Attack Volume/VFX/SFX 工作区；其他 Camera、Defense、Material、IK、Custom Module 为可按需求提升的候选。Common 维护自身轨道、只读摘要与跳转。全局 Preview/Debug 与各专项局部预览共享会话。Window、Marker、Curve、Clip、Group、Summary 是公共编辑语言。

统一时间采样、半开窗口、跨越 Marker、动作结束 NT=1 的边界；局部窗口进度 u=(NT-start)/(end-start)。播放头、时间单位默认联动；垂直滚动与选择按页独立。Seek 不产生真实游戏副作用，必要时重放历史或检查点。模块注册、摘要、校验、预览求值和 UI 生命周期分离。

几何增加 Evolution：圆/圆环/扇形/环扇形统一，半径、厚度和开角可用曲线变化。VFX/SFX 自己拥有资源和时间数据；真实命中效果来自 CombatResult。多目标特殊序列以类型化模块和 Trace 表达。具体设计、参数和测试详见完整原始文件。

---

## 当时生成的技术文档（完整内容）

独立原文件：[ ARPG_Contact_03_5_Timeline_Workspaces.md ](../02_原始技术文档/ARPG_Contact_03_5_Timeline_Workspaces.md)。以下为该文件原有 Markdown 文本，不是聊天气泡逐字副本；内部研究链接与设计草案状态按原文保留，本次未重新核验。

# ADTL Timeline 标签系统与专项编辑器架构

- 章节：03.5（第 03 章补充）
- 状态：设计草案，待 Unity 6.7 原型验证
- 目标：One Action, One NT Authority, Multiple Specialized Editors
- 范围：编辑器架构、时间契约、资源组织、模块扩展、空间预览；不定义真实命中、伤害、弹反算法。

## 1. 设计背景与约束

Attack Volume、VFX、SFX 都天然包含多个对象、窗口、事件、资源和专用属性。通用时间轴不可无限扩展为所有对象的详细编辑器。将 Hitbox 的可编辑数据迁移至 Attack Volume 专项模块，主 Common 只读取其摘要。保留 KV、MotionProfile、KCC、ActionScheduler 等既有架构边界。禁止遗留两套可编辑的 Hitbox 窗口、两个动作时间权威或按标签页独立播放。

本设计是前面讨论的增量规范；没有检查或修改实际 Unity 工程。以下 API 骨架未编译验证。

## 2. 标签导航与工作区

一级：Action / Timeline / State & Interaction / Tags & Rules / Preview & Debug。Enemy Behavior Studio 是跨动作、面向敌人资产的独立工作区，可通过稳定引用跳转 AD。

Timeline 二级：Common / Attack Volume / VFX / SFX。Camera、Defense、Material、IK、Custom Module 为可注册的未来扩展，不承诺首版实现。Preview 采用全局模式和专项局部视图，不新增独立时钟。

Common 是共通轨道的正式编辑入口，不是纯只读页。建议包括 KV Animation、Motion、Cancel、Concurrent、通用 Events；具体归属以已有 ADTL 类型为准。专项摘要只读，支持 Hidden / Summary / Expanded，并可跳转原始对象。窗口摘要采用区间并集（保留空档），事件摘要保留离散标记，重叠时提供来源或计数，不将事件和窗口混为一谈。

专项页升格的标准是多对象结构、特化编辑语义、资源管理、独立预览或空间工具需求，而不是单纯轨道数量。缺省布局：左资源树，中视口/曲线/波形，右 Inspector，下 Timeline；允许按业务替换中心内容。顶部 Action、NT、播放、暂停、步进、速度、时间显示单位始终固定。

## 3. 唯一时间权威

定义 Action NT 为单次 ActionInstance 的逻辑进度。作者态使用 ActionAuthoringSession 的 PreviewClock，运行态每个 ActionInstance 有自己的 ActionClock。不存在全场景唯一 NT；同一动作实例的各模块读取同一快照。

固定逻辑时长 D > 0 时，actionSeconds = NT * D。动作播放速率影响 NT 随真实时间的推进；显示秒数不另建时钟。若已有 TimeMapper、变速映射、分段动画，统一从该服务求值，不假定 KV Clip NT 等于 Action NT，也不直接以源动画 Clip 时长取代 D。

Window 采用 [start,end)；start < end，0 <= start < end <= 1。对终点事件 NT=1 明确定义为完成前处理一次，取消时是否执行需显式策略。Event 是跨越触发，不是每帧检查 NT 等于事件时间。相邻窗口同一时刻先结束再开启，按稳定 ID/配置排序解决同类事件顺序；不同业务的结算先后留给运行时章节。跨越一个很短窗口时保留进入/退出记录，不代表已实现其中的碰撞采样。

每次推进提供 previousNT/currentNT、逻辑秒数、delta、actionInstanceId、epoch、evaluationMode、discontinuity。时间更新通过 Session.RequestSeek/Play/Pause/Step/Advance；模块不能直接写时钟，不为播放头互相广播递归写入。统一发布一次快照，模块求值完成后统一刷新视图。

播放速度、Hitstop、暂停、循环和动作中断由时间服务或既有调度层管理。Hitstop 的具体影响域尚待定义；Action NT 冻结时，窗口绑定的体积逻辑进度也冻结。独立投射物、尾音、脱离施法者的 VFX 可以使用自己显式声明的时钟域。生成时刻由 Action NT 权威决定。

Seek != Advance：Seek 默认重建可持续状态，不触发真实游戏副作用；用户可开启编辑器隔离的事件试听/重放。纯解析状态直接求值，历史依赖状态由起点或检查点重建；循环开始新 epoch。音频一次性事件不应因反复拖动而不断播放，粒子系统、独立对象在反向 Seek 时清理或重建。窗口外 Inactive 参考网格不属于活跃实例。

## 4. 时间轴公共语言

Window：区间内存在/启用（例如攻击体积或持续音源）。Marker：一次性事件（例如生成投射物、播放 OneShot）。Curve：对 NT 定义连续参数（例如扩散半径、音量）。Reference/Clip：资源及其时间映射（例如 KV Clip 或动画化特效）；不隐含跨越时刻触发。Group：仅组织。Summary：由原始数据派生，只读。

所有模块共享尺标、时间坐标转换、缩放、平移、吸附、区间选择、拖拽边缘、复制粘贴、Undo 和校验框架。专项编辑器可以提供内容绘制、属性界面与专用命令。默认共享水平视口范围与播放头，允许专项页局部缩放；垂直滚动、筛选、树展开、选中对象可按页保存。秒/帧只是 NT 显示映射，帧吸附须使用明确的预览采样率而非显示器刷新率。

编辑器状态分离：资产数据（可版本控制）；会话状态（动作、NT、播放、模式、选择）；用户偏好（布局、折叠、网格风格）。编辑会话唯一权威的范围是同一会话；多个独立窗口可显式加入相同会话或各自建立预览会话。

## 5. 专项模块与数据权威

逻辑模型：ActionDefinition / ADTL -> CommonData + AttackVolumeData + VfxData + SfxData + ExtensionData。每个模块拥有自身的轨道数据；不规定每个模块必须独立 SO。首版建议明确的可序列化强类型字段，本地定义内嵌，真正复用才提取 Shared Preset。不要为未来扩展提前创建通用万能对象图。

稳定 ID：ModuleId、TrackId、ItemId、DefinitionId；引用不使用数组下标、名称或标签显示顺序作为身份。跨资产引用使用 Unity Object 引用或经校验的稳定引用。复制动作时重映射内部 ID，跨动作共享 Preset 保持外部引用；删除被引用定义时提示替换或阻止。

编辑命令由统一 EditController/Undo 事务提交。UI 读取数据投影，不直接持有另一个权威模型。变更后发布 AssetChanged(scope)，使摘要、校验、预览缓存失效。拖动时临时预览，提交一次 Undo；共享资源提示影响范围。只读摘要由 provider 派生，不持久化为另一个可编辑轨道。

建议 Editor 注册接口（概念 C#，未编译）：

```csharp
public interface ITimelineWorkspace
{
    string Id { get; }
    int Order { get; }
    bool Supports(ActionAuthoringSession session);
    VisualElement CreateView(ActionAuthoringSession session);
    void OnActivate();
    void OnDeactivate();
    void OnTimeChanged(in ActionTimeSample sample);
    void Dispose();
}
```

此接口只存在于 Editor 程序集。注册先使用显式列表，成熟后考虑 TypeCache 自动发现并检查重复 ID。Runtime 模块独立于 UI Toolkit；不能依赖当前标签是否可见来决定实际执行。可进一步拆分 summary provider / validator / preview evaluator，避免万能接口。隐藏页面释放昂贵的视口资源或暂停重绘，但不停止其在综合预览中的语义求值。

## 6. Attack Volume 专项页

Definitions -> Tracks -> Windows/Spawn Markers -> Runtime Instances。一个 Definition 可引用多个窗口；重叠窗口默认是不同实例并警告。WindowBound 普通体积在窗口内展开、窗口外关闭；独立生成物由 Spawn Marker 生成，并有独立生命周期。定义与窗口分别选择，修改共享定义前提示影响。

将之前 Primitive/AoE/Special 的 UI 分类保留为浏览器预设分组，不作为底层类型体系。底层四维分离：Geometry、Placement、Motion、Lifetime；新增 Geometry Evolution（参数随时间变化）。持续伤害是后续结算策略，不是几何形状。Projectile 是实例/生命周期而不是 Shape；Beam 可由胶囊或盒等表示；特殊机制不作为通用 Shape。

基础几何：Sphere（极轴 local Y）、Capsule（local Y，总高度 >= 2R）、Box（XYZ 完整尺寸）、圆形柱体 Cylinder、Sector、Ring、Annular Sector。扇形族可统一为 RadialSector geometry：innerRadius >= 0, outerRadius > innerRadius, angle in (0,360], height > 0，底面圆心为 pivot，+Z 为朝前，Y 为高度。Circle = inner 0/angle 360；Ring = inner >0/angle 360；Sector = inner 0/angle <360；Annular Sector = inner >0/angle <360。矩形范围可复用 Box。若实际后端需要类型分离，保留 UI 快捷预设与数据映射。

扩散圆：outerRadius(u) 增长，innerRadius=0；扩散圆环：inner/outer 曲线或 outer 与 thickness 联动；扩散环扇：附加 angle 参数；移动剑气：主要由位置运动决定，形状变化可独立组合。窗口局部 u=(NT-start)/(end-start)，曲线作用域每次实例重新初始化。外半径和内半径校验，禁止负厚度；支持固定厚度或双曲线但不得同时成为权威。若独立实例使用自身寿命归一化时间，须在 UI 标注 clock domain。窗口局部 u 是派生参数，不是第二个 Action NT。

Scene：完整三维 UV 三角线框，球体正立 local Y 极轴，禁止附加美术旋转。黄色 #D5C670 普通有效体积、青色选中、灰色 inactive ghost，状态独立标注。MeshTopology.Lines + Unlit/X-Ray/Hybrid；Move 始终世界 XYZ（identity drawing matrix + identity orientation）；Rotate/Bounds 使用明确的局部几何语义。扇形 Bounds 支持内外半径、角度、高度。编辑态可冻结基准姿态，交互预览态禁止写正式资产。

## 7. VFX 与 SFX 专项页

VFX：Spawn Marker、Lifetime Window、Parameter Curve；独立特效可以 detach。资源列表/挂点树、3D 预览、VFX Inspector、专用轨道。可编辑 Position/Rotation、Follow/AtActivation、生命周期、参数绑定。VFX 不是攻击判定数据权威；预警效果可引用攻击体积 ID 做形状适配，但不反向修改判定体积。

SFX：OneShot Marker、Loop Window、Volume/Pitch 曲线、可选多变体、音源挂点、空间音频参数。专项视口可用波形/音源空间视图，不能强制使用 3D Scene 作为唯一中心区。试听的音源、临时 AudioSource、粒子实例由预览资源管理器清理。命中声来自后续结算事件，不预先在固定 NT 播放为真实命中结果；可有预览占位标记。

两个模块共同支持同一动作多实例、复用定义和独立生命周期，但不强制使用 AttackVolumeDefinition 或复制其运行时类型。

## 8. 特殊技能：剑圣 Q 类设计

此处是受多目标突进技能启发的自主设计示例，不宣称还原 LoL 实际算法。特殊技能不塞进 Shape 列表，也不让通用 Attack Volume 承担目标集合、序列和返回位置。建议 Action 扩展模块注册有类型的策略，C# 实现特殊行为，可视化暴露有限且稳定的参数，并提供 trace。目标获取范围属于 TargetQuery，可复用 Geometry/Spatial 工具，不意味着该范围全部受到攻击。

示例流程：AcquireTargets -> BuildSequence -> 执行各段目标事件 -> ResolveReturn -> Cleanup。参数：最大目标数、范围、目标筛选、重复目标策略、顺序、段间时间、目标失效 fallback、返回规则、取消/死亡/场景切换清理。可选通过统一 ActionScheduler、状态标签、Motion 仲裁处理特殊状态，不能在扩展里直接绕过。表现上的闪现不必代表实际 KCC 角色每次移动。具体命中结果、无敌/不可选策略和目标算法后续再确定。

UI：Extensions 页出现 Multi-Target Sequence 模块，时间轴只编辑可预先定义的触发/生命周期窗口；动态目标顺序在 Preview Trace 中显示，不预先伪造固定的真实目标列表。目标查询网格、路径、返回点为不同调试图层。未来同类机制足够多才提取共享 sequence 模块。

## 9. Unity 技术实施

UI Toolkit EditorWindow/CreateGUI + UXML/USS；TabView/Tab 或定制可注册导航；TwoPaneSplitView、ListView/TreeView；自定义 VisualElement + generateVisualContent/Painter2D 绘制时间轴；PointerCapture 管理拖动；SerializedObject 与统一 Undo 事务；Scene EditorTool/Handles；现有 KV 提供动画采样；Preview 资源有明确生命周期。Unity 原生 Timeline 的 TrackAsset/PlayableDirector 可作为参照，但 ADTL 不必依赖原生 Timeline 资产，也不允许 PlayableDirector 成为第二动作时间源。

公开参考：
- Unity 6.7 UI Toolkit workflow: https://docs.unity.com/en-us/engine/6000.7/manual/uitoolkits/uielements/uie-simple-ui-toolkit-workflow
- TabView (6.6): https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/uielements/tabview
- MeshGenerationContext (6.3): https://docs.unity.cn/6000.3/Documentation/ScriptReference/UIElements.MeshGenerationContext.html
- View data persistence: https://docs.unity.com/en-us/engine/6000.0/manual/uitoolkits/uielements/uie-support-for-editor-ui/uie-view-data
- PlayableDirector (6.7): https://docs.unity.com/zh-cn/engine/6000.7/manual/animation-section/animation-mecanim/playables/class-playable-director
- Extending Timeline: https://unity.com/blog/engine-platform/extending-timeline-practical-guide

部分 API 文档为 Unity 6.x 相邻版本；需在目标 6.7 工程中验证。未实现插件，未测性能。

## 10. 实验与验收

1. Common、Attack Volume、空白 VFX/SFX 页切换，NT 和动作姿态一致；播放不重置。
2. 从任意页 Seek，一次统一更新；不出现递归事件、重复推进；多个动作实例互不干扰。
3. 编辑 Attack 窗口后 Common 摘要实时更新且保留空档；Undo/Redo 同步所有视图。
4. Window 跨越、重叠、边界、NT=1 marker、暂停、循环、取消测试；Seek 不触发真实副作用。
5. 正立球线框、环扇形、扩散圆、扩散圆环、运动扇形；不同窗口长度下局部 u 曲线正确。
6. 独立投射物或 VFX 在动作结束后可按策略持续；反向 Seek 正确清理并重建。
7. VFX/SFX 未安装或禁用时，不影响 Common 和 Attack Volume；扩展页注册失败有诊断。
8. 关闭窗口、切换资产、编译重载后释放 Preview 对象、Mesh、音源及监听器；视图偏好不污染动作资产。
9. 特殊模块的假数据 Trace 能展示目标顺序、失效与返回策略，不实现伤害算法。

## 11. 决议与待验证项

TL-01：Timeline 一级入口下 Common + 专项标签；TL-02：共通轨道 Common 可编辑，专项摘要只读；TL-03：每个动作实例唯一 NT；TL-04：共享时间坐标与编辑基础设施，不共享所有业务模型；TL-05：Window/Marker/Curve/Clip 的语义区分；TL-06：局部 u 与独立对象时钟的边界；TL-07：几何与运动/演化/生命周期分离；TL-08：特殊技能以类型化 C# 扩展及参数面板表达；TL-09：编辑和运行态分离；TL-10：不保留重复可编辑 Hitbox 配置。

待验证：现有 ADTL 的实际 NT/TimeMapper API、资产迁移、变速和 Hitstop 域、预览资源重建成本、不同渲染管线及 Unity 6.7 的控件细节、模块序列化方案。以上均为建议，尚未实际工程验证。

