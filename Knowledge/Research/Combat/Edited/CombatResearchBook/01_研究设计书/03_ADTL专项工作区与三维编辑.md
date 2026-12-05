---
uid: "CMB-RB-B03"
book: "CombatResearchBook"
title: "ADTL 专项工作区与三维编辑"
kind: "chapter"
chapter_no: "03"
order: 300
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
not_verified_in_unity: true
aliases: ["09 · 插播_TL的Hitbox迁移至AttackVolume", "10 · 插播_专项标签新UI与特殊多目标攻击", "12 · CH03_5_Timeline专项工作区", "06 · 插播_完整三维线框网格", "07 · 插播_球体极轴与网格修正", "08 · CH03_ADTL攻击体积编辑器", "13 · CH03_6_Timeline缩放刻度和NTEvent"]
source_labels: ["插播", "CH03"]
edited_from: ["CMB-SRC-Q09", "CMB-SRC-Q10", "CMB-SRC-Q12", "CMB-SRC-D035", "CMB-SRC-D02", "CMB-SRC-D03", "CMB-SRC-Q06", "CMB-SRC-Q07", "CMB-SRC-Q08", "CMB-SRC-Q13", "CMB-SRC-D036", "CMB-SRC-I01", "CMB-SRC-I02", "CMB-SRC-I03", "CMB-SRC-I06", "CMB-SRC-I07", "CMB-SRC-I09", "CMB-SRC-I12"]
source_paths: ["90_原始档案/01_逐轮问答/09_插播_TL的Hitbox迁移至AttackVolume.md", "90_原始档案/01_逐轮问答/10_插播_专项标签新UI与特殊多目标攻击.md", "90_原始档案/01_逐轮问答/12_CH03_5_Timeline专项工作区.md", "90_原始档案/02_原始技术文档/ARPG_Contact_03_5_Timeline_Workspaces.md", "90_原始档案/02_原始技术文档/ARPG_Contact_02_Spatial_Authoring.md", "90_原始档案/02_原始技术文档/ARPG_Contact_03_Editor_Authoring.md", "90_原始档案/01_逐轮问答/06_插播_完整三维线框网格.md", "90_原始档案/01_逐轮问答/07_插播_球体极轴与网格修正.md", "90_原始档案/01_逐轮问答/08_CH03_ADTL攻击体积编辑器.md", "90_原始档案/01_逐轮问答/13_CH03_6_Timeline缩放刻度和NTEvent.md", "90_原始档案/02_原始技术文档/ARPG_Contact_03_6_Timeline_Zoom_NT_Events.md", "90_原始档案/03_图片与概念图/1000037087.jpg", "90_原始档案/03_图片与概念图/1000037088.jpg", "90_原始档案/03_图片与概念图/1000037089.jpg", "90_原始档案/03_图片与概念图/1000037773.jpg", "90_原始档案/03_图片与概念图/1000037774.jpg", "90_原始档案/03_图片与概念图/a_highly_detailed_cinematic_ui_concept_illustrati.png", "90_原始档案/03_图片与概念图/unity战斗体积编辑器界面.png"]
evidence_map: "99_编排元数据/EvidenceMap.csv"
previous: "[[02_攻击体积与空间绑定|攻击体积、锚点与空间运动]]"
next: "[[04_动态接触与高速攻击|高速攻击的动态接触]]"
---

# ADTL 专项工作区与三维编辑

时间轴上有多个攻击定义，特效和音效也各自拥有资源、窗口和事件。如果在 Common 与专项页同时修改同一条窗口，播放头一旦不同步，预览就很难说明哪组数据生效。这里以业务数据单写、共享时间和编辑事务为出发点。〔E01〕

## 工作区围绕数据所有者

**Proposal** · 主界面提供 Action、Timeline、State & Interaction、Tags & Rules、Preview & Debug。Timeline 下的 Common 编辑 KV、Motion、Cancel、Concurrent 和通用事件；Attack Volume、VFX、SFX、后续 Defense 管各自数据。Common 以 Hidden／Summary／Expanded 显示只读派生摘要，窗口用保留空档的区间并集，离散 Marker 仍按点显示。同步播放头、时间单位与默认水平视口；垂直滚动、折叠和选择可按页保存。页签未显示时能减少重绘，但语义求值照常，首版注册用显式工作区列表。编辑器 UI Toolkit 与运行时程序集隔离，AssetChanged 触发相关摘要及预览失效；布局偏好、会话状态、资产数据各有存储位置。〔E01〕

**Analysis** · VFX 的 Spawn Marker、Lifetime Window、Parameter Curve 与 SFX 的 OneShot、Loop、Volume/Pitch Curve 共享编辑语言。VFX 的视口可显示挂点与空间位置，音频可看波形及空间声源，无需共用攻击数据类。预警特效可读取体积形状；命中火花与命中音由提交结果驱动。历史概念图画了两根 NT 光标，书中用同一时间权威解释各页内容。〔E01〕

## 编辑坐标、选择与撤销

**Proposal** · 先完成 SceneView 原生式编辑，再验证 ADTL 嵌入式操作。Scene、树、Inspector 和 Timeline 共用 `SelectionKey=(ActionAsset, TrackId, WindowId, DefinitionId, optional PreviewInstanceId)`。单击可识别同定义的不同实例；锁定／隐藏只改视图。W/E/R 切移动、旋转与尺寸，Q 选择、F 聚焦，焦点和 Alt 导航优先处理。重叠体积通过循环选择或排序列表区分，拾取以几何代理／投影判断，`HandleUtility.AddControl` 与 `GUIUtility.hotControl` 处理控制权。〔E02〕

Move 始终是世界 XYZ。原草案以 `Handles.DrawingScope(Matrix4x4.identity)` 中的 `Handles.PositionHandle(p, Quaternion.identity)` 求世界位置；无运动时用 $R_b^{-1}(p'_w-p_b)$ 写回局部。若当前有运动偏移，要先扣除该偏移或只在激活帧编辑基准。Rotate 修改局部四元数；Bounds 在 `TRS(worldPosition,worldRotation,Vector3.one)` 的坐标中改尺寸，单边拉伸要连带中心，绕指定 Pivot。原研究的吸附示例为位置 0.05 m、角度 5°。拖拽固定基准，预览临时状态，提交一次 SerializedObject 或 Undo 事务；Escape、失焦、丢捕获回滚。撤销后重新按 ID 解析并刷新，不持有旧列表引用。〔E02〕

## 程序化线框与视口数学

**SourceFact** · 归档中的用户要求默认使用完整三维线框，先前倾斜球体的示意经修订，极轴回到局部 Y。**Proposal** · Sphere 使用共享顶／底极点，16 径向、10 纬向；Capsule 示例为 16 径向、两端各 5 段、柱体 4 段，改变长度时不拉伸半球；Sector 弧向 16 段。上述密度是原研究的起始值，不代表项目实测。〔E03〕

**Proposal** · `MeshTopology.Lines` 或 `Handles.DrawLines` 共用线段数据，稳定去重、去零长边，缓存形状、尺寸、细分与拓扑，姿态只改变绘制矩阵。默认黄色 `#D5C670`，选中青色 `#53D5DB`，关闭态灰虚线，Hurtbox 紫；Depth/X-Ray/Hybrid 区分场景遮挡与显示叠加。无填充、无 Bloom。经纬线投影可以因骨骼旋转或相机改变，禁止额外旋转用于造型。网格仅表示显示体积，实际 Sweep 使用另一套 Trace。〔E03〕

可见 NT 范围 $[a,b]$，时间标尺宽 $W>0$ 像素，局部坐标 $x$ 的正逆映射如下。鼠标锚定缩放取 $u=x/W$、$n_a=a+u(b-a)$，令 $s=(b-a)/zoomFactor$，则 $a'=n_a-us,\ b'=a'+s$。边界夹紧后锚可能移动；验证有限数值与最小跨度。

$$
x=W\frac{NT-a}{b-a},\qquad NT=a+\frac{x}{W}(b-a).
$$

动态刻度可用 $1/2/5\times10^k$，帧模式标签落整数，吸附独立按像素半径查找邻近合法候选。拖动用初始值与总鼠标位移，少做中间量化。时间轴焦点下可试 Alt+滚轮缩放、中键平移、F 聚焦、Shift+F Fit All；需要验键位冲突。〔E04〕

![用户认可的球体网格示例](../80_附件/浏览副本/1000037774.webp)

图中 16／10 的细分示意回到局部 Y 极轴。照片中的显示形状和实际物理查询范围仍需独立验证。

## 预览的精度与验收

**Proposal** · Authoring 可固定姿态、编辑关闭体积；Interaction Preview 默认只读，能播放、步进、拖动、移参考角色并查看轨迹。使用隔离 Scene/PreviewRenderUtility、临时克隆、明确释放 PlayableGraph、Mesh、Material、音源与订阅。暂停不意味着自动切到编辑态，普通拖动不写真实资源。先测四个形状的世界平移和撤销，再测多窗口、拷贝共享／独立、双视图同选、Seek 重现、域重载与长期资源释放。原 API 草案需按实际 Unity 6.7 与管线验证。接下来才引入真实空间查询。〔E02〕

## 来源与导航

在 [EvidenceMap](../99_编排元数据/EvidenceMap.csv) 按本章 UID 和 〔E编号〕定位证据。关联原件：

- CMB-SRC-Q09 [09 · 插播_TL的Hitbox迁移至AttackVolume](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/09_%E6%8F%92%E6%92%AD_TL%E7%9A%84Hitbox%E8%BF%81%E7%A7%BB%E8%87%B3AttackVolume.md)
- CMB-SRC-Q10 [10 · 插播_专项标签新UI与特殊多目标攻击](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/10_%E6%8F%92%E6%92%AD_%E4%B8%93%E9%A1%B9%E6%A0%87%E7%AD%BE%E6%96%B0UI%E4%B8%8E%E7%89%B9%E6%AE%8A%E5%A4%9A%E7%9B%AE%E6%A0%87%E6%94%BB%E5%87%BB.md)
- CMB-SRC-Q12 [12 · CH03_5_Timeline专项工作区](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/12_CH03_5_Timeline%E4%B8%93%E9%A1%B9%E5%B7%A5%E4%BD%9C%E5%8C%BA.md)
- CMB-SRC-D035 [ADTL Timeline 标签系统与专项编辑器架构](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/02_%E5%8E%9F%E5%A7%8B%E6%8A%80%E6%9C%AF%E6%96%87%E6%A1%A3/ARPG_Contact_03_5_Timeline_Workspaces.md)
- CMB-SRC-D02 [ARPG Contact System — 第 02 章：攻击体积、空间绑定与可视化编辑](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/02_%E5%8E%9F%E5%A7%8B%E6%8A%80%E6%9C%AF%E6%96%87%E6%A1%A3/ARPG_Contact_02_Spatial_Authoring.md)
- CMB-SRC-D03 [第 03 章 · ADTL 攻击体积可视化编辑器](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/02_%E5%8E%9F%E5%A7%8B%E6%8A%80%E6%9C%AF%E6%96%87%E6%A1%A3/ARPG_Contact_03_Editor_Authoring.md)
- CMB-SRC-Q06 [06 · 插播_完整三维线框网格](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/06_%E6%8F%92%E6%92%AD_%E5%AE%8C%E6%95%B4%E4%B8%89%E7%BB%B4%E7%BA%BF%E6%A1%86%E7%BD%91%E6%A0%BC.md)
- CMB-SRC-Q07 [07 · 插播_球体极轴与网格修正](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/07_%E6%8F%92%E6%92%AD_%E7%90%83%E4%BD%93%E6%9E%81%E8%BD%B4%E4%B8%8E%E7%BD%91%E6%A0%BC%E4%BF%AE%E6%AD%A3.md)
- CMB-SRC-Q08 [08 · CH03_ADTL攻击体积编辑器](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/08_CH03_ADTL%E6%94%BB%E5%87%BB%E4%BD%93%E7%A7%AF%E7%BC%96%E8%BE%91%E5%99%A8.md)
- CMB-SRC-Q13 [13 · CH03_6_Timeline缩放刻度和NTEvent](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/13_CH03_6_Timeline%E7%BC%A9%E6%94%BE%E5%88%BB%E5%BA%A6%E5%92%8CNTEvent.md)
- CMB-SRC-D036 [ADTL 03.6 — Timeline 缩放、刻度与 NT Event](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/02_%E5%8E%9F%E5%A7%8B%E6%8A%80%E6%9C%AF%E6%96%87%E6%A1%A3/ARPG_Contact_03_6_Timeline_Zoom_NT_Events.md)

[对应原图及其用途](../80_附件/附件索引.md)。

[[MOC|阅读地图]] · 上一章 [[02_攻击体积与空间绑定|攻击体积、锚点与空间运动]] · 下一章 [[04_动态接触与高速攻击|高速攻击的动态接触]]
