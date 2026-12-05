# ARPG Contact System — 第 02 章：攻击体积、空间绑定与可视化编辑

- 状态：设计草案，待原型验证
- 目标环境：Unity 6 / 6000.7（以实际安装版本验证 API）
- 关联：AD、ADTL、KV、MotionProfile、KCC、CombatRig
- 范围：空间体积定义、放置、运动、TL 窗口、Scene/Preview 编辑与调试显示。暂不规定命中检测、物理查询、伤害、弹反、命中次数或战斗结算。

## 1. 设计决议

1. 骨骼跟随只是放置策略之一，不是攻击体积的必选属性。
2. Geometry、Placement、Motion、Lifetime 四个维度正交组合；不要为每一种组合创建派生类型。
3. TL 的持续窗口是 WindowBound 实例存在/激活的唯一时序权威：有窗口且时间位于区间内即展开；无窗口即关闭。默认半开区间 [start,end)，关闭不依赖动画事件。
4. 每个窗口关联一个有效的 AttackVolumeDefinition（可含多个子形状），同一动作可同时有多个窗口、重叠窗口和不同运动策略。窗口 ID 与 Definition ID 独立。
5. 投射物独立生命期必须显式区分：Spawn Event 只生成一次，独立实例不因原动作窗口结束而默认销毁。若设计要求随 TL 开关，则用 WindowBound 版本；重复发射才使用 Emission Window。不要将三个语义混用。
6. SceneView 原生式工具是强制交付项；Move 默认且首版固定世界 XYZ，不受选中体积自身旋转、附着骨骼旋转或 Handles.matrix 残留影响；Rotate 与 Bounds 独立。
7. Preview 状态只读运行时实例；Authoring 可编辑关闭状态的定义，关闭体积仅以虚线参考显示。
8. 每个攻击体积不强制独立 SO。默认 ADTL 内嵌定义与稳定 ID 引用，真正跨动作共享时才提取 Preset SO。

## 2. 空间模型

| 维度 | 推荐类型 | 含义 |
|---|---|---|
| Geometry | Sphere, Capsule, Box, Sector | 纯几何形状，尺寸以米计，角度以度计 |
| Placement | FollowBone, FollowSocket, FollowRoot, RootAtActivation, SocketAtActivation, World | 连续跟随或在激活时锁定世界姿态 |
| Motion | None, Linear, CurveDisplacement, External | 相对放置基准的运动；独立投射物可由外部运动系统提供姿态 |
| Lifetime | WindowBound, Spawned | TL 窗口绑定或独立生成实例 |

FollowRoot 不是固定世界体积；角色移动时它也移动。RootAtActivation 只在开始时取样，后续不再随角色移动。World 是显式世界姿态，动作资产中通常不应存储关卡绝对坐标，除非确实为场景专属配置。

扇形为沿 Y 轴挤出的 XZ 扇形柱体，+Z 为正前，原点为底面圆心，支持外半径、内半径、开角、高度。Capsule 沿局部 Y 轴，高度为含端盖总高，height >= 2*radius。Box 为完整尺寸而非半尺寸。Sphere radius > 0。尺寸均为正，角度范围 (0,360]，扇形内半径不大于外半径。形状原点与几何中心的差异应在 Inspector 标示。

### 2.1 示例组合

| 实例 | Geometry | Placement | Motion | Lifetime |
|---|---|---|---|---|
| 剑刃 | Capsule | FollowSocket | None | WindowBound |
| 拳头 | Sphere | FollowBone | None | WindowBound |
| 跟随角色的扇形 | Sector | FollowRoot | None | WindowBound |
| 地面固定扇形 | Sector | RootAtActivation | None | WindowBound |
| 向前推进的剑气 | Sector | RootAtActivation | Linear / CurveDisplacement | WindowBound |
| 独立投射物 | Sphere / Capsule | SocketAtActivation | External / Linear | Spawned |

第一版限制：Follow 模式可先与 None 组合；需要移动基准叠加运动时再明确运动空间。禁止通过 Transform.Scale 偷改几何尺寸。初版采用无缩放刚体姿态，必要时单独定义统一角色尺度；非均匀缩放及剪切报告警告，不静默转换。

### 2.2 姿态数学

在无缩放的约定下：

```
baseWorld = ResolvePlacement(anchor, t, activationSnapshot)
worldPosition = baseWorld.position + baseWorld.rotation * localPosition + motionWorldOffset
worldRotation = baseWorld.rotation * localRotation * motionLocalRotation
```

本章默认直线/曲线位移使用激活时锁定的体积朝向（包含 localRotation），以秒为运动年龄；移动后的朝向独立定义。若采用世界空间方向，则直接用世界向量。运动采用累计位移采样，避免反复积分产生拖动时间轴误差。曲线可引用既有 MotionProfile 的累计位移能力，但不假定现有实现的 API 名称。对于编辑时的参考模型，先用 activationSnapshot 计算基准姿态。

## 3. TL 语义与生命周期

```
Action: SwordWave (示例时长 1.0 s，归一化时间)
Blade Capsule    [0.20, 0.45)
Near Sector      [0.25, 0.45)
Traveling Wave   [0.45, 0.80)
Projectile Spawn          ◆0.55
Projectile Lifetime        0.8 s (独立计时，从生成起)
```

窗口中的体积实例：start 时创建/激活；end 时关闭并清理；动作被中断时关闭。无窗口即关闭。重新进入不同窗口获得独立实例，即使引用相同 Definition。单帧跨越 start/end 必须按时间边界处理；不能仅依赖每帧采样是否落在窗口内。时间回拖重建状态，不发射真实游戏对象。动作暂停、变速时，WindowBound 默认使用动作时间；Spawned 默认使用自己的模拟时钟，是否受 hitstop 或全局暂停影响另行定义。以上时钟是建议而非已定 ADTL API。

若独立投射物需要内部 Collider Active Window，该窗口应属于 Projectile 自己的时间轴/配置，不必强行属于施法动作的 TL。Spawn 标记与发射物存续条分别显示。Emission Window 定义持续发射速率/次数，不等于投射物存在窗口，后续扩展。动作取消后是否销毁已生成投射物由显式 CancelPolicy 决定，默认保留；此为建议。

同一条轨道可以容纳多个不重叠片段，重叠片段应显示子轨道或叠层；不同窗口不能仅靠轨道索引识别。时间使用 ADTL 既有 TimeMapper；示例用归一化时间，不另建时钟。

## 4. 数据组织与 SO 取舍

推荐：ADTL 作为拥有者，内嵌 Definitions 列表与 Windows 列表。窗口保存稳定 DefinitionId，独立 WindowId。对于单一窗口独占形状，可由 UI 自动生成定义；多窗口引用时应显示引用数。重复窗口默认共享定义，提供 Make Unique；修改共享 Preset 时明确影响范围。不要在多个地方保存同一套几何参数。

| 方案 | 适用场景 | 代价 |
|---|---|---|
| ADTL 内嵌数据 | 默认，单动作专用 | 需稳定 ID、引用验证和自定义编辑 UI |
| SO 子资产 | 需要 Unity Object 引用但不希望独立文件 | 子资产增删、复制、Undo 生命周期较复杂 |
| 独立 SO Preset | 跨动作/角色复用 | 资产数量、共享修改副作用 |

允许从内嵌定义 Promote to Preset、从共享资源 Make Unique。若采用 PresetRef 与 InlineData 两种来源，应强制互斥，单一权威；若后续支持 override，需明确优先级。SerializeReference 仅适合确实需要多态时使用，并不实现跨 SO 共享。

### 4.1 C# 结构（设计骨架，未在 Unity 编译验证）

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public enum VolumeKind { Sphere, Capsule, Box, Sector }
public enum PlacementKind {
    FollowBone, FollowSocket, FollowRoot,
    RootAtActivation, SocketAtActivation, World
}
public enum VolumeMotionKind { None, Linear, CurveDisplacement, External }

[Serializable]
public struct VolumeGeometry {
    public VolumeKind kind;
    public Vector3 boxSize;
    public float radius, height, innerRadius, angle;
}
[Serializable]
public struct VolumePlacement {
    public PlacementKind kind;
    public string anchorId;
    public Vector3 localPosition;
    public Quaternion localRotation;
}
[Serializable]
public struct VolumeMotion {
    public VolumeMotionKind kind;
    public float speed;
    public AnimationCurve forwardDisplacement; // meters vs age seconds
}
[Serializable]
public sealed class AttackVolumeDefinition {
    public string id;
    public string displayName;
    public VolumeGeometry geometry;
    public VolumePlacement placement;
    public VolumeMotion motion;
}
[Serializable]
public sealed class AttackVolumeWindow {
    public string id;
    public string definitionId;
    public float startNormalized, endNormalized;
}
[Serializable]
public sealed class ProjectileSpawnEvent {
    public string id;
    public string definitionId;
    public float timeNormalized;
    public float lifetimeSeconds;
}
```

Definition 与窗口均可扩展为多个子 Shape、Preset 引用。此骨架省略多形状、Preset 解析、验证、实际 ADTL 既有字段和投射物 Prefab/运动控制引用。新建实例需显式初始化 Quaternion.identity、正尺寸和默认值；禁止依赖结构体默认四元数。SpawnEvent 与 Window 的实例类型在运行时区分，不通过同一个 bool 混合。

## 5. SceneView 编辑交互（强制）

- 选中 TL 窗口 / 左侧列表 / Scene 体积时，三处选中状态同步；选择的是 Definition/Window 的稳定 ID，不是临时 GameObject。
- W：Move，E：Rotate，R：Bounds/Size（仅当 ContactTool 激活且没有文本输入焦点；快捷键可配置）。Q：选择，F：聚焦。Alt+鼠标导航优先。
- Move 始终以 World XYZ 显示；Rotate 可用体积局部姿态；Bounds 使用体积局部坐标。拖动尺寸只改 Geometry，不能通过 Transform.Scale 实现。
- Move 拖拽后写回相对于基准的 localPosition；旋转只写回 localRotation，不能误改 localPosition。对扇形使用原点或可明确选择的 pivot，不绕其他对象旋转。
- Bounds：Box 六面/角点（可配置对称），Sphere 半径，Capsule 半径与总高，Sector 外半径、内半径、开角、高度。编辑对称方式明确，默认保持中心/定义原点固定；若支持单侧拉伸，必须同时写回中心偏移。
- 吸附：位置步长 0.05 m、角度 5°（示例默认，可改）；拖动时数字实时刷新；拖拽单次 Undo；Escape 回滚；Undo/Redo 后重绘 Scene、Inspector、TL。
- 隐藏/锁定、显示全部、只看选中、骨骼/锚点、轨迹、网格、透明填充、深度遮挡/透视模式。Inactive 虚线且可编辑，不表示运行时仍启用。

### 5.1 固定世界轴的核心代码

```csharp
// Editor assembly; assumes unit scale and base pose already sampled.
// owner is the actual serialized asset (ADTL or preset), not preview clone.
Vector3 p = basePose.position + basePose.rotation * data.localPosition;
using (new Handles.DrawingScope(Matrix4x4.identity)) {
    EditorGUI.BeginChangeCheck();
    Vector3 next = Handles.PositionHandle(p, Quaternion.identity);
    if (EditorGUI.EndChangeCheck()) {
        Undo.RecordObject(owner, "Move Attack Volume");
        data.localPosition = Quaternion.Inverse(basePose.rotation)
                           * (next - basePose.position);
        // Write back into the owning serialized list / property if data is a struct.
        EditorUtility.SetDirty(owner);
    }
}
```

此片段只适用于基准姿态编辑（无当前运动偏移）；编辑正在移动的体积时应明确编辑初始姿态还是路径控制点，若允许修改当前实例空间位置，必须逆解 motionWorldOffset，而非直接写入。实际实现优先通过 SerializedObject/SerializedProperty 更新并处理多选、撤销、同步。Handles.matrix 必须重置为 identity，否则只传 Quaternion.identity 仍可能显示旋转后的轴。骨骼局部存储与世界方向操作是独立概念。

Rotate 示例：`Handles.RotationHandle(worldRotation, worldPosition)`；新值用 `Quaternion.Inverse(basePose.rotation) * nextRotation` 写回（无运动旋转）。Bounds 在 `Handles.DrawingScope(Matrix4x4.TRS(worldPosition, worldRotation, Vector3.one))` 中绘制；不要将该矩阵泄漏给 Move。BoxBoundsHandle、SphereBoundsHandle、CapsuleBoundsHandle 可借鉴；Sector 用 Slider/FreeMoveHandle/圆弧及自定义拾取。实际 API 签名需按 6000.7 安装版本确认。

### 5.2 Editor 架构

```
ADTL Window / Inspector / SceneView
        ↓ selection / command
ContactAuthoringSession
        ↓
ContactEditController → Serialized asset / Undo
        ↓
SpatialEvaluator → GeometryDrawer / SceneTool / PreviewRenderer
```

Scene 原生工具使用 EditorTool.OnToolGUI 或 SceneView.duringSceneGui；只选择一种主交互入口，防止重复 Handle。UI Toolkit 构建外围 UI；Scene 使用原生 Handles。嵌入式 Preview 用 PreviewRenderUtility 或独立 Preview Scene 加渲染和自定义操作器，不能假设原生 SceneView 控件无改造即可工作。先确保 SceneView 完整可用，再迁移嵌入式交互。共享 GeometryDrawer、SpatialEvaluator 和编辑命令，不重复实现数据语义。

## 6. Preview 编辑态与交互态

Authoring：可冻结任意动画姿态、选中关闭体积、编辑基准姿态、显示参考轨迹。修改源资源须有明确提交路径；临时模型与动画采样不能污染 Prefab。

Interaction Preview：只读播放、逐帧、暂停、Seek、速度控制、可选手动移动测试角色或设置不同 Root/Bone 姿态。显示 Active/Inactive Ghost/Spawned/Expired、来源 WindowId/DefinitionId、世界姿态、当前年龄、速度、轨迹；不显示真实 Hit、Damage 等未实现结果。运动轨迹和透明填充是空间预览，不代表 Sweep 或实际命中范围。

Preview 跳转需从确定基准重建：对 RootAtActivation/SocketAtActivation 采样窗口开始姿态，再恢复播放头姿态并计算运动年龄。独立投射物可从生成时刻重建；外部复杂运动若不可解析需从 checkpoint 重演。关闭 Preview 时清理对象、回调、资源。生成图仅为视觉概念，部分时间标签不一致，不作验收依据。

## 7. 开发与验收

P1 数据与 Scene：创建四种 Shape；每种可移动、旋转、直接拉伸；骨骼/根节点/激活快照可切换；所有修改可 Undo。验证旋转 45°、90°、任意 XYZ 后 Move 轴仍保持世界方向；父骨骼旋转后同样成立；局部写回再求世界姿态误差小于设定容差（建议 1e-4 m）。

P2 ADTL：窗口创建、拖动、缩放、分割、删除、复制、重叠、多定义引用；无窗口不激活；[start,end) 边界准确，跨越短窗口有生命周期事件；动作取消清理窗口绑定体积；共享定义修改可追踪，Make Unique 后独立。

P3 Preview：同一动作同时展示骨骼胶囊、固定扇形、推进扇形和独立投射物；移动或转向角色时正确区分 FollowRoot 与 RootAtActivation；拖动播放头反复得到相同位置；独立投射物在施法结束后按自身寿命存在；关闭 Preview 后无残留对象。

P4 嵌入式交互：Scene 与 ADTL Preview 使用同一数据和空间求值规则；进行鼠标拾取、焦点、轨道联动、Undo 测试；无命中算法依赖。

## 8. 参考与未决事项

官方 API / 技术参考（Unity 6 系列）：
- PositionHandle: https://docs.unity.cn/6000.0/Documentation/ScriptReference/Handles.PositionHandle.html
- Handles: https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/handles
- DrawingScope: https://docs.unity.cn/6000.4/Documentation/ScriptReference/Handles.DrawingScope.html
- SceneView: https://docs.unity.cn/Documentation/ScriptReference/SceneView.html
- EditorTool.OnToolGUI: https://docs.unity.cn/6000.6/Documentation/ScriptReference/EditorTools.EditorTool.OnToolGUI.html
- Serialization rules (6000.7): https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/code-reload-serialization/script-serialization/rules
- Undo (6000.7): https://docs.unity.com/en-us/engine/6000.7/script-reference/unityeditor/undo
- AssetDatabase.CreateAsset (6000.7): https://docs.unity.com/en-us/engine/6000.7/script-reference/unityeditor/assetdatabase/createasset
- UnityCsReference PreviewRenderUtility: https://github.com/Unity-Technologies/UnityCsReference/blob/master/Editor/Mono/Inspector/PreviewRenderUtility.cs

未决：NT/TL/ADTL 的项目既有具体类型名称；独立投射物时钟与取消策略；Preset 引用实现；非均匀缩放；扇形几何的运行时判定后端；嵌入式 Preview 的原生交互兼容性。本文将 NT/TL 理解为 ADTL 上的时间轨道，不擅自定义新的系统缩写。未读取重建工程源代码，也未在 Unity 6.7 编译运行；所有代码为设计骨架，不能视作已验证实现。
