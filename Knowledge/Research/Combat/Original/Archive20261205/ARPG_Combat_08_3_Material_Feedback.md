# CH08.3 闪白、材质反馈与 Shader 表现系统

> 3D ARPG Template · 战斗主线 · 2026-12-05 · 设计草案（未在 Unity 编译验证）

## 0. 范围与前置契约

继承 CH05 HitResult、CH06 Defense、CH06.2 ContactGroup.Interaction、CH07 ReactionResult、CH08.2 Time Domain、AD/ADTL、KV、MotionProfile/KCC、Gameplay Tags 与独立 CAM 主线。材质反馈消费已提交的战斗事实或合法的动作/状态请求，不反向决定伤害、无敌、霸体或命中。保持 Action NT 为动作编辑唯一权威，60 FPS 为参考网格。目标 Unity 6.7；此次实际核对的是 Unity 6.0/URP 17/Shader Graph 17 文档，具体安装版本、图形后端及性能须复验。

## 1. 业界与美术方向

Sébastien Bénard 的公开访谈将受击闪烁、形变和相机震动作为基础 Game Feel 技术。死亡细胞式高对比闪白适合实验；战神式保留写实材质、只狼式武器/状态高亮、忍龙式短促高速反馈、二次元式 Rim/Impact Frame 是本项目的候选风格方向，并非这些作品的实际 shader 或测量参数。闪白不等于伤害，不等于硬直，不等于 Hitstop。免疫、格挡、弹反、霸体命中、破防应有可分辨的表现，不能全部用白色。

## 2. 效果分类和实现矩阵

| 效果 | 数学/渲染 | 适用范围 |
|---|---|---|
| Hit Flash/Tint | lerp(base, color, saturate(w)) | 角色或选定部位，保留光照 |
| Emission Pulse | baseEmission + color * intensity * weight | 能量、附魔、局部命中 |
| Final Override | lit 后的颜色混合或独立 unlit pass | 纯色剪影，需处理深度、遮挡、alpha clip |
| Fresnel Rim | pow(1-saturate(dot(N,V)), power) | 轮廓内侧高亮，非真正描边 |
| Local Impact | 1-smoothstep(r0,r1,distance(p,center)) | 局部表面，空间绑定明确 |
| Dissolve | noise 与阈值比较，边缘带发光 | 死亡/传送，跨深度/阴影 pass 一致 |
| Outline | 外扩几何、mask+屏幕边缘检测等 | 锁定、轮廓，遮挡规则独立 |
| Impact Frame | full screen pass 或 mask composite | 少数关键演出，由相机呈现协调器管理 |

Base Color 纯白并不必然屏幕纯白，仍有 PBR 光照；Emission 不等于 Bloom 或实际照亮场景；Bloom 是后处理。高 HDR 输出可能受曝光与 tone mapping 改变，不能假定数值 1=显示白。Rim 高亮不是外扩 Outline。全屏黑白通过亮度/阈值/渐变映射实现，人物剪影分色需要对象 mask/stencil/独立纹理等信息，不能仅靠全屏亮度反推角色身份。不要使用高频自动全屏闪烁；提供关闭/降低闪白、高亮及全屏效果选项，关键提示另有音效、姿态、图标。不能声称某组时长天然符合光敏安全标准。

## 3. Shader 合同（候选）

统一 Shader Graph Sub Graph 或 HLSL include：

- `_MF_FlashColor` (linear color), `_MF_FlashWeight` (0..1), `_MF_EmissionColor`, `_MF_EmissionIntensity` (non-negative, bounded), `_MF_RimColor`, `_MF_RimWeight`, `_MF_RimPower` (>0), `_MF_ImpactCenterOS`, `_MF_ImpactInnerRadius`, `_MF_ImpactOuterRadius`, `_MF_LocalWeight`。
- 参数是自研合同，不是 URP Lit 默认属性。第三方材质必须验证属性与语义，不能仅凭同名假定支持。基础美术参数与运行时反馈参数分开。首版一个 flash、一个 rim、一个全局 emission（局部 pulse 独立实现），不做任意 shader 属性反射控制。
- 法线与视线方向统一坐标系并 normalize。半径有效、inner < outer。局部蒙版可仅乘局部高亮通道，不应无条件抑制附魔、全身闪白等其他通道。Object Space 距离在非均匀缩放下不是世界米制距离，须约束或显式换算。

```hlsl
// Shader Graph Custom Function / shared include math only.
// Not a standalone ShaderLab shader; names and port types must match graph.
void MF_Core_float(float3 baseColor, float3 baseEmission,
    float3 normalWS, float3 viewWS,
    float3 flashColor, float flashWeight,
    float3 rimColor, float rimWeight, float rimPower,
    out float3 colorOut, out float3 emissionOut)
{
    float f = saturate(flashWeight);
    float rim = pow(1.0 - saturate(dot(normalize(normalWS),
                    normalize(viewWS))), max(0.01, rimPower));
    colorOut = lerp(baseColor, flashColor, f);
    emissionOut = baseEmission + rimColor * saturate(rimWeight) * rim;
}
```

假定有效非零方向。连接原有 Base Map*Color 到 Base Color 输入，原有 emission 到 Base Emission；输出连接 Lit Graph 的 Base Color 和 Emission。不能宣称该函数实现真正的最终颜色覆盖。独立 Final Override 路线需处理不透明/透明、alpha clip、皮肤骨骼、深度和阴影。

## 4. 曲线：时间、强度和语义

反馈强度由归一化包络 g(u) 表达，u = clamp(age/duration,0,1)。强度 w=clamp(g(u)*gain,0,1)（HDR emission 另有独立上限）。例：普通命中 4f/66.67ms，起始 1，2f 时 .35，4f 时 0；格挡局部闪光 3f；附魔持续直到状态退出。所有数值是实验候选，不是商业游戏实测。持续时间为对应 clock 的秒数，frame 仅 60 FPS 显示换算；AD 窗口仍序列化 NT。避免等待渲染帧数。瞬间脉冲可能在低帧率被跳过，表现采样可做一次可见性保底（可配置、受闪烁限制），不改变真实命中时刻/规则。曲线为强度而非累计位移。

## 5. 时间域与生命周期

HitResult 驱动的瞬时 flash 默认 Presentation/Session Time（明确项目暂停时是否停止）；与 AD 绑定的蓄力窗口用 Action NT；附魔绑定 Status/Equipment lease；独立物体用 Object Time；Screen FX 由 Camera/Presentation 协调。Shader 内建 Time 不知道自研 Actor/Action Time，优先由 CPU 求值并写统一强度/局部时间参数。冻结期间命中反馈可继续衰减；不要让 Shader 时间自行漂移。每个请求有 handle/source id/target generation/clock/start/end。Action interrupt 只撤销 action-owned lease；装备更换、状态解除、对象回收时按所有权释放。重入、取消、Seek、重新绑定时必须清理旧贡献；禁止直接恢复整个材质为初始白色或清空他人的属性。

## 6. 角色多材质绑定

CharacterVisualRig 维护 MaterialFeedbackBinding：稳定 SlotId、Renderer（MeshRenderer/SkinnedMeshRenderer）、material index、semantic role（Body/Armor/Hair/Weapon/Shield/Eyes/Accessory）、可用通道与 shader adapter、可选部位/骨骼。SlotId 与命中区域映射，不依赖层级名称或全局 Find。每次绑定/装备换装/LOD 更换验证 index、属性、适用类型。角色主体受击可含 Body/Armor/Cloth，眼睛/头发透明材质是否支持独立策略；武器附魔只作用 Weapon；相击可作用双方武器。Missing adapter 降级为无材质效果或指定覆盖效果，并记录一次诊断，不影响战斗事实。攻击形状、受击盒、Visual Slot 三者是独立数据，不一对一强绑定。

局部 hit position：命中数据必须具有可信 world point，否则按 HurtboxRegion/Socket 或全身低强度降级，不能用 Vector3.zero 假装接触。World 固定点不随角色移动；Root local 随角色根移动但不能跟踪具体皮肤表面；Bone local 可用代理骨骼映射并每帧转换到 shader 空间；精确 skinned surface 锚定需额外技术（UV/三角形与重心/骨骼权重等），第一版不实现。局部点数先 1（每 slot 最新/最强），后续有限数组或纹理；无界列表不可取。

## 7. 运行时材质后端与性能

Unity 6 文档：MaterialPropertyBlock 适用于 per-renderer/per-material 参数覆盖，不是 SRP Batcher 兼容方案。两种 block 同时存在时 slot 级优先，非自动合并。`Renderer.material(s)` 会实例化材质，实例需销毁。SRP Batcher 对兼容 shader 的常量缓冲区有要求，不能仅凭使用 Shader Graph 就保证。SRP Batcher 优化 CPU 状态切换，不等价于合并 draw call。

候选后端：
1. MPB：原型、少量角色和快速验证。绑定时读取 sharedMaterials 和 HasProperty；用 PropertyToID；复用 block；单一 writer 汇总全部本系统贡献。若与外部 writer 共存，必须制定 renderer-level vs slot-level 统一协议；GetPropertyBlock(index) 只保留该级既有值，无法自动继承 renderer-level block。清空 null 只用于确定拥有整块的场景，否则由统一 writer 重组。禁每帧 new block/反复分配 materials 数组。
2. Owned Material Instance：明确 clone 一次，缓存并替换指定 slots，不写 shared asset；保持原始材质引用，Dispose/回池时还原原引用与销毁自己拥有的实例（池可复用但必须重置）；测试 SRP Batcher 与内存/每帧更新成本。不在每次命中创建材质。
3. Override Pass：第三方 shader 不支持合同、纯白剪影或特殊 mask 时可选；深度测试、透明/alpha clipping、阴影、skinning、多相机及 RenderGraph 版本需专项验证。附加 pass 增加 draw/带宽，不默认给全部角色启用。Render Objects 适合固定筛选/override；动态逐对象颜色仍需数据传递方案。
4. 高密度 GPU 数据方案：实例 ID/Buffer/数据纹理等只作为后期性能研究，不能假设普通 SkinnedMeshRenderer 自动获得实例化收益。

原型代码（仅受控测试角色，系统独占 slot property block）：
```csharp
static readonly int Flash = Shader.PropertyToID("_MF_FlashWeight");
static readonly int Tint = Shader.PropertyToID("_MF_FlashColor");
// block created and reused by adapter; renderer/index validated at bind
void Apply(Renderer r, int index, MaterialPropertyBlock block,
           float weight, Color color)
{
    r.GetPropertyBlock(block, index);
    block.SetFloat(Flash, Mathf.Clamp01(weight));
    block.SetColor(Tint, color);
    r.SetPropertyBlock(block, index);
}
```
完整后端必须有 Bind/Apply/Reset/Dispose、统一所有权及基础值捕获；上例不解决外部 renderer block、回收或色彩空间转换。选择 backend 以 Frame Debugger、Profiler、Memory Profiler 及目标设备测量为准。不能把 MPB 一概定为商业版默认。

## 8. 多效果合成

不要让 Flash/Poison/Enchant/LockOn 各自调用 SetColor 或启动协程恢复。MaterialFeedbackController 收集贡献，MaterialFeedbackMixer 按通道求值，RendererAdapter 单次写入 resolved state。

通道建议：BaseTint（持续状态染色），FlashOverride（短瞬态；优先级/强度选主色），EmissionAdd（各层有界相加），Rim（按语义槽优先/最强），LocalImpact（有限局部脉冲），Dissolve（独占生命周期），ScreenFX（由独立协调器处理）。同一来源同一语义去重；不同 slot 独立；相同优先级明确 tie-break（稳定 source id 等），编辑器冲突提示。非同色 Flash 不简单 max RGB；先确定获胜者或明确定义色彩加权。持续状态先于短脉冲混合，结束仅删除自身贡献；死亡/演出可对通道启用独占规则，但不自动恢复其他状态。Emission 与 flash 需全局强度上限；不支持任意混合顺序。

示例：武器火焰附魔 + 身体中毒染色 + 命中闪白 + 锁定 rim。武器保持附魔，身体先应用中毒色再 flash；flash 结束身体恢复中毒色，而不是普通色；锁定 rim 持续。若死亡解除所有状态是 Gameplay/Status 的职责，材质控制器只清理对应 lease。

## 9. ADTL 与结果驱动的两种配置入口

- `AD → Timeline → Attack Volume → ContactGroup → Feedback Profile → Material Response`：OnLanded/Blocked/Parried/Immune 等实际结果，选择受击方/攻击方/双方武器，profile 与区域规则；ReactionAccepted/Broken 等应来自真正提交的对应事实，不从 HP damage 推断。
- `AD → Timeline → VFX → Material`：作者主动控制蓄力、武器发光、动作期间的外观；初期在 VFX 下子区，若业务复杂再升为 Material tab；仍然共享 Action NT、Window/Curve/Marker，不复制攻击体积时间。
- `Equipment/Status → Visual Profile`：持续附魔/中毒/霸体可见提示，业务状态为权威。锁定目标来自 Targeting；镜头 ScreenFX 由 Camera 协调。不可反向用颜色判定游戏状态。
- Result feedback 不在 TL 伪造固定 hit marker。Authoring 可测试指定时间预览；Interaction Preview 实际/模拟结果清楚区分，使用世界/Session time 与各自 NT。Seek 无真实事件/伤害/材质资产修改，重建 lease 和包络；关闭窗口、换角色、退出 preview 清理所有临时对象。

反馈选择顺序候选：攻击者 ContactGroup 提供语义和强度；目标 VisualRig / Surface 配置决定映射、fallback；全局用户强度及设备质量最后约束。攻击方不引用目标具体材质或 renderer。

## 10. 结果与接口草案

```csharp
public enum MaterialChannel { Tint, Flash, Emission, Rim, LocalImpact, Dissolve }
public enum MaterialClock { Action, Session, Object, Status }
public struct MaterialFeedbackRequest {
    public ulong sourceResultId; // or action/status source key in separate source union
    public ulong targetEntityKey; // generation-aware
    public ulong sourceLeaseId;
    public MaterialFeedbackProfile profile;
    public MaterialClock clock;
    public float gain;
    public bool hasContactPoint;
    public Vector3 contactPointWS;
}
public interface IMaterialFeedbackService {
    ulong Request(in MaterialFeedbackRequest request);
    void Release(ulong handle);
}
```
示意，不是完整编译单元；Profile 需定义 duration, envelope, channel, role filter, priority, merge mode, color/intensity, anchor policy, quality/accessibility policy。Result dedup key 需包含 semantic channel/target/scope（同结果可能合法产生多个贡献）。同一世界时间多结果先完成战斗结算，再合并表现；不得按 raw collider 回调触发闪白。对象池 generation 变化拒绝迟到请求。

## 11. 编辑器与实验

Material Feedback Profile Inspector：Preset/Channel/Target Role/Shader Backend/Duration Clock/Curve/Color HDR/Intensity/Local Radius/Direction/Blend & Priority/Access Settings。角色多 slot preview：左侧 role tree，中间双角色或 sphere preview（原始/反馈 A/B）、右侧 inspector、底部曲线和 Frame/ms/NT。对结果驱动 profile 使用 local effect time，不将其误写为 Action NT。显示源贡献、实际合成值、后端、unsupported property、lease id 和时间域。可独立从 Game Feel Lab 触发 Hit/Block/Parry/Immune/Enchant，双角色共享素材但互不污染。Preview 实例使用隔离材质，不能修改持久资产。HTML `ARPG_Material_Feedback_Lab.html` 演示球面数学光照、闪白/发光/rim/局部高亮、时间包络与状态叠加，不是 Unity 或 HDR 后处理模拟。

## 12. 施工阶段与验收

- M1 Shader Graph：BaseColor/Emission/Rim，0 权重无视觉变化；不同光照 A/B；全白覆盖区别。
- M2 Binding/Backend：两个共享材质角色 A hit 不影响 B；多 renderer、多材质、武器换装、LOD、缺少属性；MPB 与实例路线实测；资源回收不增长。
- M3 Mixer/Lifecycle：附魔/中毒/flash/rim 并行，退出单 lease 其他继续；同帧多次命中限制；多目标互不污染；池复用和迟到消息；状态结束无残留。
- M4 Time/Result：命中/格挡/弹反差异；Whiff 不出 hit flash；霸体仍可显示；Hitstop 时 flash 按声明时钟结束；暂停与恢复；30/60/120 FPS 时序比较；NT 窗口跨越与 seek 重建。
- M5 Local/Advanced：缺失 contact point fallback；Root/Bone 锚点移动；非均匀缩放；Dissolve 阴影、透明、深度、多个相机；Impact Frame UI 顺序、mask、取消和低闪烁模式。
- M6 Editor/Performance：Profiler CPU render thread、SetPropertyBlock/SetFloat 次数、draw call/SetPass/SRP batches、GC、材质数/内存、GPU ms；1/10/50/100 可见角色，idle vs sustained hit，warm-up、同场景同机比较；不是宣称已经达成某预算。

## 13. 设计决议（候选）

MF-01 材质不参与战斗判定；MF-02 Timeline/Result/Status 三类来源；MF-03 多材质按角色语义绑定；MF-04 自研 shader 属性合同；MF-05 单 writer、通道合成；MF-06 生命周期 handle 与实体 generation；MF-07 60FPS 参考帧与时钟分离；MF-08 Hitstop 下明确反馈时间；MF-09 局部点须可信、降级不伪造；MF-10 MPB/实例/额外 pass 按实测选择；MF-11 ScreenFX 由相机呈现协调；MF-12 低闪烁/独立强度；MF-13 不强制新 TL 顶级标签；MF-14 Preview 与 Runtime 区分。

## 14. 核对资料

- [Game'n Breakfast: Sébastien Bénard](https://www.pointnthink.fr/en/gamen-breakfast-sebastien-benard-2/)
- [URP Lit Shader Graph](https://docs.unity3d.com/cn/6000.0/Manual/urp/prebuilt-shader-graphs-urp-lit.html)
- [Shader Graph 17 Fresnel Effect Node](https://docs.unity3d.com/Packages/com.unity.shadergraph@17.0/manual/Fresnel-Effect-Node.html)
- [Renderer.SetPropertyBlock](https://docs.unity3d.com/cn/current/ScriptReference/Renderer.SetPropertyBlock.html)
- [SRP Batcher compatibility](https://docs.unity3d.com/cn/6000.0/Manual/SRPBatcher-Materials.html)
- [Renderer.materials](https://docs.unity3d.com/kr/6000.0/ScriptReference/Renderer-materials.html)
- [URP Full Screen Pass](https://docs.unity3d.com/cn/6000.0/Manual/urp/renderer-features/renderer-feature-full-screen-pass.html)
- [URP Render Objects](https://docs.unity3d.com/cn/current/Manual/urp/renderer-features/renderer-feature-render-objects.html)
- [URP Bloom](https://docs.unity3d.com/cn/current/Manual/urp/post-processing-bloom.html)

本章未测量商业游戏参数，未编译 Unity 实际 shader 或 C#，未执行 GPU 性能实验。接口、默认时钟、混合策略、标签归属为建议，待实测决策。下一主线 CH08.4：VFX 特效系统与接触特效（ParticleSystem/VFX Graph、Mesh/Trail/序列帧、空间绑定、生命周期、NT/Result 双来源与性能）。
