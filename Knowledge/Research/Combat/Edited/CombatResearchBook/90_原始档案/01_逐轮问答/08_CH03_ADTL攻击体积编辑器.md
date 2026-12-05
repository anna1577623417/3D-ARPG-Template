# 08 · CH03_ADTL攻击体积编辑器

> 归档状态：原始技术文档完整附录 + 问答整理。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

之后正式第 03 章的编辑器设计，可以直接将这种完整三维线框作为默认攻击体积显示方式。继续

## AI 回答整理

原生 SceneView/EditorTool 先实现完整编辑；ADTL 内嵌 Preview 首先实现观察、播放、拖时间，再验证内嵌手柄。UI Toolkit 外壳：工具栏、Volume Tree、Inspector、Timeline、Preview。

Definition、Window 和运行时 Instance 独立；稳定 ID，复制窗口默认共享 Definition，Make Unique 后独立；删除窗口不自动删除定义，仍被引用的定义不能删除。SelectionKey 联动 Scene/TL/Inspector；Undo 一次拖动一次事务。W/E/R 等工具，世界轴 Move、局部 Rotate/Bounds、几何拾取、重叠选择、锁定/隐藏、Isolate。

时间尺缩放、吸附、窗口拖动、只读交互预览与确定性 Seek。完整三维线框，激活黄色、选中青色、inactive ghost 灰色、Hurtbox 紫色、历史蓝色；选择和激活相互独立。概念图时间与几何细节不全一致，以文字与文档为准。

## 本轮相关图片

以下链接指向保留的原图；关联依据会话记录与图片内容，非精确消息附件 ID 映射。

**三维线框与 ADTL 编辑器概念图**

![三维线框与 ADTL 编辑器概念图](../03_图片与概念图/a_highly_detailed_cinematic_ui_concept_illustrati.png)

---

## 当时生成的技术文档（完整内容）

独立原文件：[ ARPG_Contact_03_Editor_Authoring.md ](../02_原始技术文档/ARPG_Contact_03_Editor_Authoring.md)。以下为该文件原有 Markdown 文本，不是聊天气泡逐字副本；内部研究链接与设计草案状态按原文保留，本次未重新核验。

# 第 03 章 · ADTL 攻击体积可视化编辑器

状态：设计草案，未在 Unity 6.7 工程编译或实测。继承第 01/02 章及后续线框修订；实际 API 参考 Unity 6.0/6.6 文档，目标版本需验证。本文不定义命中算法、伤害、防御及物理查询。

## 1. 设计约束

- 一个 AD 可含多个体积定义、多个轨道窗口；每窗口引用一个定义。不同窗口即使引用同一定义也拥有各自实例身份。普通窗口采用 [start,end)，无窗口即关闭。独立投射物使用 Spawn 事件及自己的生命周期，不受施法 AD 结束自动关闭（除非明确配置）。
- Geometry、Placement、Motion 分离。默认内嵌定义，跨动作复用才提升为 Preset SO；共享编辑必须明确影响范围。
- Sphere / Capsule / Box / Sector 使用完整 3D 表面线框，默认三角连接、无填充、无额外视觉旋转。球体极轴为局部 Y，经纬线共享同一投影；Capsule 沿 Y，Sector 底面原点、+Z 朝前、Y 高度。Move 固定世界 XYZ；Rotate/Bounds 使用独立坐标空间。
- 原生 SceneView 为首要完整编辑入口；ADTL 嵌入式 Preview 首先实现观察和时间控制，之后验证可交互操作器。不得用临时 Collider 作为资产权威。

## 2. 工作区

UI Toolkit EditorWindow：Toolbar、Volume Tree、Inspector、Timeline、Preview。SceneView 通过 EditorTool 和 Overlay 同步。树中区分 Definitions 与 Windows，显示引用数、形状、绑定、活动状态和眼睛开关。眼睛开关仅控制编辑器显示，不修改窗口或运行时启用状态。

Authoring：可以选择关闭体积，暂停姿态并编辑。Interaction Preview：默认只读，播放、暂停、逐帧、拖动时间、移动参考角色、显示轨迹。Pause 不等于进入编辑态。Edit Selected 明确切回 Authoring。两个模式共用 Session，不保存第二套几何。

## 3. 身份与编辑命令

SelectionKey = (ActionAsset, TrackId, WindowId, DefinitionId, optional PreviewInstanceId)。稳定 ID 不用数组索引或名称；复制生成新 ID；引用共享 Definition 时保留定义 ID。场景拾取返回实例键而非 GameObject；同一体积定义的多个活动实例可分别选择。

Create Window：在 TL 右键选择形状，原子创建内嵌定义和窗口，默认时间长度按项目设定（建议 0.1s），限制在动作内；选择并定位 Scene。
Duplicate Window：默认复制时序并引用同定义；Duplicate as Unique 同时复制定义。Make Unique 仅重绑定选中窗口。Delete Window 不默认删除定义；未引用定义单独清理。Delete Definition 若仍有引用则阻止并提供替换。共享 Preset 只通过显式 Edit Shared 修改，Inspector 显示作用范围。

## 4. Timeline 交互

- 左右边缘拖拽调整 start/end；中央拖拽保持长度；可多选窗口整体平移、复制、框选。首版同轨重叠默认允许但提示，分别生成实例，不合并。
- 显示秒、归一化时间、编辑帧三种单位，均经统一 TimeMapper；默认按 AD 的既定规范保存归一化值。编辑帧只是吸附参考，不是实际运行采样步长。窗口限制 0<=start<end<=1；最小长度由编辑设置决定，数据校验不应静默吞掉合法短窗口。
- 映射 x = contentOrigin + (seconds - visibleStart)*pixelsPerSecond；拖拽使用初始时间与总鼠标偏移，避免逐帧取整误差。吸附在候选时间中选最近且在像素阈值内的值；优先级明确，Alt 临时关闭吸附。拖动中显示临时值，结束一次提交，Escape/失焦/捕获丢失取消。
- 投射物 Spawn 用菱形标记；独立生命周期用只读虚线预览，不伪装成施法 AD 普通窗口。

## 5. 原生 Scene 工具

EditorTool.OnToolGUI 限定 SceneView 和会话目标。SceneView.duringSceneGui 可用于只读显示，避免重复绘制。Overlay 提供模式、显示、网格密度、吸附、Focus、隔离选中。

世界移动核心（示意，不是完整代码）：
```csharp
using (new Handles.DrawingScope(Matrix4x4.identity)) {
    EditorGUI.BeginChangeCheck();
    Vector3 next = Handles.PositionHandle(worldPosition, Quaternion.identity);
    if (EditorGUI.EndChangeCheck())
        controller.PreviewMoveWorld(selectionKey, next);
}
```
Controller 在拖拽期间固定编辑时刻与基准姿态。对于无缩放且运动关闭的附着，localPosition = Quaternion.Inverse(anchorRotation)*(next-anchorPosition)。一般情况使用与 SpatialEvaluator 相同的基准矩阵逆变换；有附加运动时逆解放置，首版优先在激活帧编辑初始姿态。非均匀缩放默认报告并要求明确策略，不隐式拉伸球和胶囊。

Rotate 修改局部旋转；Bounds 在 TRS(worldPosition,worldRotation,Vector3.one) 中编辑形状参数。Box 六面、Sphere 半径、Capsule 总高与半径、Sector 半径/内半径/开角/高度。单边拉伸时更新中心与尺寸，保持中心模式只更新尺寸。Capsule H>=2R；Sector 0<=inner<=outer、0<angle<=360、height>0。使用统一 Validator。

拾取：HandleUtility.AddControl/nearestControl、GUIUtility.hotControl 管理原生控制；先处理手柄，再处理选中体积。线框本身不是可靠拾取面；使用编辑器专属几何代理或射线形状/屏幕投影测试，不进入战斗物理层。重叠体积按距离排序并提供循环选择或弹出列表。Alt 视角操作、右键漫游、滚轮缩放、普通 Unity 选择在工具未消费事件时保留。

## 6. 三维线框渲染

WireGeometryBuilder 生成顶点/线段索引，MeshTopology.Lines 用于 Preview/Runtime，Handles.DrawLines 用于 Scene（可按实际效果统一为 Mesh 路径）。线框仅为显示，不能当作真实判定边界算法。UV 球体使用唯一上下极点、16 径向、10 纬向；Capsule 16 径向、每半球 5 段、柱体 4 段；Box 表面细分、Sector 弧向 16 段。边索引去重，避免零长度极点线。胶囊改变高度时只改变柱体段长，不拉伸半球。

默认 X-Ray 黄 #D5C670，选中青 #53D5DB，关闭参考灰，Hurtbox 紫；选中与 Active 是独立状态，可通过标签/线型区别。提供 Depth、X-Ray、Hybrid；Hybrid 是场景深度遮挡分类，不等于体积自身背面分类。默认无填充、无 Bloom。网格密度只影响显示。缓存键包含几何类型、尺寸、细分与拓扑；仅姿态变化不重建网格。释放缓存 Mesh/Material；超出原生线宽能力时再考虑屏幕空间线段方案。

## 7. Preview 与时间重建

PreviewSession 管理克隆角色、KV PlayableGraph、Motion 空间采样、时间、缓存和独立投射物。原生 Scene 使用明确的临时测试对象/测试场景，不假设 NewPreviewScene 可直接被普通 SceneView 编辑；嵌入式使用 PreviewRenderUtility 或隔离场景及渲染纹理，需验证 URP 与目标版本。关闭窗口、程序集重载、模式切换时释放资源和回调。

每次 Seek：重建目标时刻的角色根姿态、骨骼姿态、窗口实例；Follow 模式采样当前姿态，AtActivation 模式采样窗口起点姿态，计算经过的秒数，再施加 Motion。恢复目标时刻角色姿态后渲染。不能用当前根姿态代替激活时姿态。解析型直线/累计曲线可直接求值；依赖历史、外部对象或互动输入的轨迹从初始快照/检查点重放；无历史时明确标记不可精确重建。

Preview 的参考目标仅为空间参照。播放结束后可在独立投射物预览尾段继续观察，不延长施法 AD。播放、暂停、逐帧和拖动共用 TimeMapper；暂停期间不推进运动。

## 8. 模块与数据流

```text
EditorWindow / SceneTool / Inspector / Timeline
    -> ContactAuthoringSession (selection, time, mode, view flags)
    -> ContactEditController (commands, validation, transaction)
    -> ADTL serialized asset / optional shared SO
    -> SpatialEvaluator (read-only)
    -> ResolvedVolumeSnapshot[]
    -> WireframeRenderer / Picking / Debug Inspector
```
Runtime Geometry 与 SpatialEvaluator 不依赖 UnityEditor；编辑器与可视化分程序集。Selection、Time、Geometry、Display 分别失效；不要在每个 Repaint 重建 UI 或 Mesh。预览快照不得反写资产。跨窗口订阅要解除，防止回调循环；多窗口明确当前会话控制权。

## 9. 事务与资产安全

拖拽开始抓取原始数据及编辑基准；更新临时数据与显示；结束一次提交 SerializedObject 或 Undo.RecordObject+明确写回（不要重复记录同一操作），标记资产 dirty；取消恢复原始状态。若实际采用逐帧资产写入，应统一 Undo group 并验证取消行为。Undo/Redo 后重新解析 ID、刷新预览，不能引用旧列表下标。共享资产显式提示；禁止运行时实例反写正式数据。临时对象不保存、不污染正式场景。

## 10. 开发阶段与验收

1. M1：单定义、Scene Move/Rotate/Bounds、固定世界轴；测父骨骼旋转、体积旋转、正交/透视和 Undo。
2. M2：四形状程序化线框、X-Ray/Depth/Hybrid、重叠拾取、缓存释放。
3. M3：多窗口 TL 创建/拖拽/缩放/复制/删除，定义引用、Make Unique、选择同步；测试同定义多实例。
4. M4：KV Pose/Motion、Follow/AtActivation、移动剑气、独立投射物、反向 Seek 和生命周期。
5. M5：嵌入式 Preview 交互，UI 缩放、焦点、输入冲突、目标渲染管线与长时间资源泄漏测试。

最小验收用例：ACT_SwordWave (1s)，剑胶囊 [0.20,0.45)，近战扇形 [0.25,0.45)，剑气 [0.45,0.80)，投射物 0.55s 生成、独立存续 0.80s。0.30 两近战体积展开；0.45 两近战关闭、剑气展开；0.62 剑气和投射物展开；1.10 施法结束、仅独立投射物存在；1.35 投射物结束。窗口重叠和动作中断的实例清理单独验证。前后 Seek 应在相同输入与确定性解析运动下得到一致姿态。旋转体积后 Move X 不改变世界 Y/Z；取消拖拽无资产变化；Undo 一次恢复一次操作。

## 11. 技术参考（官方文档及参考源码）

- EditorTool.OnToolGUI: https://docs.unity.cn/6000.0/Documentation/ScriptReference/EditorTools.EditorTool.OnToolGUI.html
- HandleUtility: https://docs.unity.cn/6000.0/Documentation/ScriptReference/HandleUtility.html
- PositionHandle: https://docs.unity3d.com/jp/current/ScriptReference/Handles.PositionHandle.html
- DrawingScope: https://docs.unity3d.com/cn/current/ScriptReference/Handles.DrawingScope.html
- BoxBoundsHandle: https://docs.unity3d.com/cn/6000.0/ScriptReference/IMGUI.Controls.BoxBoundsHandle.html
- CapsuleBoundsHandle: https://docs.unity3d.com/ja/current/ScriptReference/IMGUI.Controls.CapsuleBoundsHandle.html
- UI Toolkit list/tree: https://docs.unity3d.com/cn/6000.0/Manual/UIE-ListView-TreeView.html
- generateVisualContent: https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/uielements/visualelement/generatevisualcontent
- MeshTopology: https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/meshtopology
- PreviewRenderUtility reference: https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Inspector/PreviewRenderUtility.cs
- Preview handles issue: https://issuetracker.unity.com/issues/23516/handles-api-render-in-a-wrong-location-when-using-a-subwindow-with-previewrenderutility
- PlayableGraph: https://docs.unity3d.com/cn/6000.0/ScriptReference/Playables.PlayableGraph.html

下一章：动态攻击判定。保持本章的编辑数据与渲染规范，独立研究采样、Overlap/Sweep/Substep 等运行时机制。

