# Unity ARPG C# 工作目录与资源目录施工规划

状态：Proposed · 2026-12-03。不是当前仓库清单，也不是已生成的工程。`Assets/ARPG` 与命名空间 `Arpg` 为本方案候选统一根。先批准再落实，保留商业发布时更换组织名前缀的决策空间。

## 1. 工程总目录

```text
Assets/
├── ARPG/                         # 自有工程；唯一项目根
│   ├── Code/                     # C# 实现、程序集、测试
│   ├── Content/                  # 正式数据实例、场景、美术、音频
│   ├── Sandbox/                  # 独立实验与集成演示
│   ├── Generated/                # 自有工具产生的可重建/需追踪产物
│   └── TestAssets/               # 按需创建的测试专用资源
├── ThirdParty/                   # 可自由移动的第三方资源，按供应商/包名
└── [Unity或供应商规定的目录]       # 如 AddressableAssetsData（使用时）、Plugins 等
```

第三方包不强搬；保留许可证及版本记录。`Generated` 并非统一忽略：构建所必需、不可稳定重建且经批准的生成资产应提交；临时报告/缓存应在 Assets 外的 `Artifacts/`（通常忽略）或 CI artifacts。目录不能成为新的运行时加载机制。

## 2. C# 代码目录树（目标结构）

```text
Assets/ARPG/Code/
├── Runtime/
│   ├── Foundation/
│   │   ├── Arpg.Foundation.asmdef
│   │   ├── Collections/          # 可复用数据结构
│   │   ├── Math/                 # 通用数学，不依赖业务
│   │   ├── Time/                 # Clock/时钟抽象
│   │   └── Diagnostics/          # 纯逻辑诊断基础
│   ├── Contracts/
│   │   ├── Arpg.Contracts.asmdef
│   │   ├── Identity/             # 跨模块稳定标识
│   │   ├── Intent/               # 输入/AI 共用意图契约
│   │   ├── Action/               # 跨模块动作契约
│   │   ├── Movement/             # 位移请求与结果
│   │   ├── Combat/               # 命中、结算消息契约
│   │   └── Presentation/         # 表现请求与事件快照
│   ├── Gameplay/
│   │   ├── Arpg.Gameplay.asmdef
│   │   ├── Input/
│   │   │   ├── Devices/          # Input System 接入
│   │   │   ├── Semantics/        # InputSemanticResolver
│   │   │   ├── Buffer/           # GameplayIntentBuffer
│   │   │   ├── Binding/          # 映射/重绑/槽位
│   │   │   └── Data/             # 配置类型
│   │   ├── Tags/
│   │   │   ├── Data/
│   │   │   ├── Registry/
│   │   │   └── Containers/
│   │   ├── StateMachine/
│   │   │   ├── States/
│   │   │   ├── Transitions/
│   │   │   └── Arbitration/
│   │   ├── Action/
│   │   │   ├── Data/             # ActionDataSO 等候选类型
│   │   │   ├── Scheduling/       # ActionScheduler / ActionLease
│   │   │   ├── Lifecycle/
│   │   │   ├── Timeline/
│   │   │   ├── Windows/          # ActionWindowResolver
│   │   │   └── Cancellation/
│   │   ├── Ability/
│   │   │   ├── Data/
│   │   │   ├── Routes/           # SkillEntry / SkillRouteRuntime
│   │   │   ├── Gates/
│   │   │   └── Cooldowns/
│   │   ├── Motion/
│   │   │   ├── Data/             # MotionProfileSO
│   │   │   ├── Curves/           # XYZ 采样/曲线数学
│   │   │   ├── Execution/        # MotionExecutor
│   │   │   └── Warping/          # 待批准需求后创建
│   │   ├── Movement/
│   │   │   ├── Motor/            # KCC / Motor 实现
│   │   │   ├── Collision/        # Sweep / Slide / Substep
│   │   │   ├── Grounding/
│   │   │   └── Locomotion/
│   │   ├── Character/
│   │   │   ├── Data/
│   │   │   ├── Entity/
│   │   │   ├── Stats/            # 最大生命值等属性
│   │   │   ├── Vitals/           # 当前HP等运行时资源；避开 Unity 特殊目录
│   │   │   ├── Player/
│   │   │   └── Enemy/
│   │   ├── Combat/
│   │   │   ├── Data/
│   │   │   ├── Contact/          # Hitbox/Hurtbox/Sweep/HitRegistry
│   │   │   ├── Resolution/       # Damage/Guard/Parry/Reaction/Death
│   │   │   ├── Targeting/
│   │   │   └── Projectiles/
│   │   └── EnemyAI/
│   │       ├── Data/
│   │       ├── Perception/
│   │       ├── Decision/
│   │       ├── Tactics/
│   │       └── Intent/
│   ├── Presentation/
│   │   ├── Arpg.Presentation.asmdef
│   │   ├── Animation/
│   │   │   ├── Data/
│   │   │   ├── KV/
│   │   │   ├── Graph/
│   │   │   ├── Playback/
│   │   │   └── Transitions/
│   │   ├── Camera/
│   │   │   ├── Data/
│   │   │   ├── Director/
│   │   │   ├── Modes/
│   │   │   ├── Targeting/
│   │   │   ├── Effects/
│   │   │   └── CinemachineAdapter/
│   │   ├── UI/
│   │   │   ├── Data/
│   │   │   ├── Navigation/
│   │   │   ├── Binding/
│   │   │   ├── Widgets/
│   │   │   ├── HUD/
│   │   │   └── Animation/
│   │   ├── Audio/
│   │   │   ├── Data/
│   │   │   ├── Events/
│   │   │   ├── Playback/
│   │   │   └── Mixing/
│   │   ├── VFX/
│   │   │   ├── Data/
│   │   │   ├── Playback/
│   │   │   └── Pooling/
│   │   └── Debug/                # 只读快照与运行时可视化
│   └── Integration/
│       ├── Arpg.Integration.asmdef
│       ├── Bootstrap/
│       ├── Composition/
│       └── Adapters/             # 组合/连接明确的系统端口
├── Editor/
│   ├── Arpg.Editor.asmdef        # Editor-only
│   ├── Framework/
│   │   ├── Workbench/
│   │   ├── UI/
│   │   ├── Identity/
│   │   └── Validation/
│   ├── Action/
│   │   └── Timeline/             # ADTL: Tracks/Inspector/Preview/Debug
│   ├── Animation/               # KV/过渡图编辑与预览
│   ├── Ability/                 # CFG/SLD 候选工具
│   ├── Motion/                  # XYZ 曲线提取、拟合、预览
│   ├── Combat/                  # Contact 编辑、骨骼绑定和可视化
│   ├── EnemyAI/                 # 出招行为编辑
│   ├── Camera/
│   ├── Input/
│   ├── Tags/
│   ├── UI/
│   ├── Audio/
│   ├── VFX/
│   └── Pipeline/                # 资源生成、迁移、CI 验证入口
└── Tests/
    ├── EditMode/
    │   ├── Arpg.Tests.EditMode.asmdef
    │   ├── Foundation/
    │   ├── Action/
    │   ├── Motion/
    │   ├── Combat/
    │   └── Authoring/
    └── PlayMode/
        ├── Arpg.Tests.PlayMode.asmdef
        ├── Movement/
        ├── Animation/
        ├── Combat/
        └── Integration/
```

**特殊命名：** 当前资源系统使用 `Character/Vitals/`，避免 Unity 特殊目录名 `Resources`；业务仍可称 Resource System、类名可为 ResourcePool。不要创建同义目录。以后各模块测试按需补齐，不用为尚未实现系统制造空壳。

## 3. 程序集与依赖方向（起步方案）

箭头表示“引用/依赖”，不是事件传播方向。Foundation 和 Contracts 尽量纯 C#，无 UnityEngine；需要 Vector3 等引擎类型的契约另设 Gameplay/Presentation 所有权或明确建立引擎适配层，不为纯度盲造数学类型。

```text
Foundation ← Contracts
Foundation + Contracts ← Gameplay
Foundation + Contracts ← Presentation
Foundation + Contracts + Gameplay + Presentation ← Integration
Runtime assemblies ← Editor (Editor-only)
Runtime assemblies ← PlayMode Tests
Runtime assemblies + Editor ← EditMode Tests
Runtime assemblies ← Sandbox (独立程序集)
```

Gameplay 不引用 Presentation；Presentation 默认不引用 Gameplay 具体实现，通过 Contracts 消费快照或 Integration 连接。Camera 的移动参考等确需参与玩法的输入，由契约明确权威与方向，避免 CameraEffect 反向写入角色逻辑朝向。不要用巨大 EventBus 规避真实依赖；模块内强类型接口优先。初始粗粒度程序集无法自动阻止 Gameplay 内部模块循环，先用契约与审查/分析器检查，出现独立发布、编译热点或实际边界时再拆 asmdef。

所有 Editor 引用通过独立 Editor-only asmdef 隔离；PlayMode 测试不引用 Editor 程序集；测试引用生产代码，反向禁止。纯 C# 单测可由 `Tests.DotNet/`（仓库根，可选）链接同一份可独立编译源码或共享项目，不复制出第二套逻辑；以目标 Unity 支持的 C# 版本和 API 为准。未确认可用版本前不用更新语法作为强制标准。

命名空间建议：`Arpg.Gameplay.Action`、`Arpg.Presentation.Animation`、`Arpg.Editor.Action.Timeline` 等。Data、Runtime、Editor 不是业务本体，命名空间按模块边界，子目录是否对应子命名空间由模块统一决定。公开 API 变更单独审批。

## 4. SO、Prefab、Scene、动画和美术资产目录

```text
Assets/ARPG/Content/
├── Configs/                     # 跨角色/系统的正式 SO 实例、配置
│   ├── Foundation/              # 全局配置按需
│   ├── Input/                   # .inputactions、键位/语义配置
│   ├── Tags/                    # Tag 注册表
│   ├── StateMachine/
│   ├── Actions/                 # 公共 ActionData、通用动作定义
│   ├── Abilities/               # 公共 Ability/SkillRoute
│   ├── Motion/                  # 公共 MotionProfile
│   ├── Movement/                # Motor 配置
│   ├── Combat/                  # Damage/Contact/Reaction 公共配置
│   ├── EnemyAI/                 # 公共决策模板
│   ├── Animation/               # KV/Transition 公共配置
│   ├── Camera/                  # CameraProfile、锁定模式
│   ├── UI/
│   ├── Audio/
│   ├── VFX/
│   └── Integration/             # 全局安装/启动配置
├── Characters/
│   ├── Shared/                  # 多角色共用、仅角色域使用的资产
│   │   ├── Animations/
│   │   ├── Rigs/
│   │   └── Configs/
│   └── Knight/                  # 示例角色，不是已确定正式角色
│       ├── Models/
│       ├── Animations/
│       ├── Materials/
│       ├── Textures/
│       ├── Prefabs/
│       └── Configs/
│           ├── Definition/
│           ├── Actions/
│           ├── Abilities/
│           ├── Motion/
│           ├── Combat/
│           └── Animation/
├── Environment/
│   ├── Shared/
│   └── Forest/                  # 示例环境包
│       ├── Models/
│       ├── Materials/
│       ├── Textures/
│       └── Prefabs/
├── Items/                       # 道具/装备的独有内容，按内容族细分
├── Shared/                      # 跨内容域共用素材，禁止任意堆积
│   ├── Models/
│   ├── Materials/
│   ├── Textures/
│   └── Prefabs/
├── UI/
│   ├── Fonts/
│   ├── Sprites/
│   ├── Prefabs/
│   └── Toolkit/                 # UXML、USS、Panel Settings 等
├── Audio/
│   ├── SFX/
│   │   ├── Combat/
│   │   ├── UI/
│   │   └── Environment/
│   ├── Music/
│   ├── Ambience/
│   └── Mixers/
├── VFX/
│   ├── Prefabs/
│   ├── Graphs/
│   ├── Meshes/
│   ├── Materials/
│   └── Textures/
├── Shaders/                     # 跨域共享 Shader/ShaderGraph
└── Scenes/
    ├── Bootstrap/
    ├── Demo/
    └── Levels/
```

所有权优先：角色专属 MotionProfile 放 `Characters/Knight/Configs/Motion`，跨角色通用的放 `Configs/Motion`。不要在两处复制同一 SO。角色专属特效可在角色目录按需建立 VFX 子目录；公共特效统一在 Content/VFX；判断根据复用所有者而非文件类型。嵌入 FBX 的动画、网格等 sub-asset 不必强行拆文件；仅在编辑、重用和导入确有需求时提取。保存源美术（Blender、PSD 等）可在仓库外部或根 `ArtSource/`，不自动导入 Unity，并记录授权和来源。构建使用 FBX/PNG/WAV 等明确交付文件。

### 类型与实例对应例（拟议）

| C# 类型定义所在模块 | SO 实例路径示例 | 业务用途 |
|---|---|---|
| Gameplay/Action/Data/ActionDataSO.cs | Characters/Knight/Configs/Actions/SO_ActionData_Knight_LightAttack01.asset | 动作时序和窗口 |
| Gameplay/Motion/Data/MotionProfileSO.cs | Characters/Knight/Configs/Motion/SO_MotionProfile_Knight_LightAttack01.asset | XYZ 位移曲线 |
| Gameplay/Combat/Data/CombatRigDefinitionSO.cs | Characters/Knight/Configs/Combat/SO_CombatRig_Knight_Default.asset | 骨骼/碰撞形状绑定 |
| Gameplay/Ability/Data/SkillRouteSO.cs | Characters/Knight/Configs/Abilities/SO_SkillRoute_Knight_LightCombo.asset | 技能路径 |
| Gameplay/EnemyAI/Data/EnemyBehaviorDefinitionSO.cs | Characters/Goblin/Configs/EnemyAI/SO_EnemyBehavior_Goblin_Default.asset | 敌人决策（示例按需目录） |
| Presentation/Camera/Data/CameraProfileSO.cs | Configs/Camera/SO_CameraProfile_FreeOrbit_Default.asset | 相机模式配置 |
| Presentation/Audio/Data/AudioEventSO.cs | Configs/Audio/SO_AudioEvent_Sword_HitFlesh.asset | 声音事件配置 |

上述实例路径均相对于 `Assets/ARPG/Content/`，类型路径相对于 `Assets/ARPG/Code/Runtime/`。候选类型不是已实施/已批准 API。SO 只持久化可编辑定义；ActionSession、当前 HP、冷却计时等由运行时实例持有。ActionData 可以引用 MotionProfile、动画和其他已批准定义；若形成程序集反向依赖，必须由契约/组合解决，不能为让引用成立而直接跨层引用。攻击盒形状可先内嵌动作数据，确有跨动作复用需求再做 Preset SO。

## 5. Sandbox 和测试资产

```text
Assets/ARPG/Sandbox/
├── Code/Arpg.Sandbox.asmdef
├── Hub/                         # Sandbox 入口
├── InputLab/
├── AnimationLab/
├── StateMachineLab/
├── MotionLab/
├── MovementLab/
├── CombatLab/
├── EnemyAILab/
├── CameraLab/
├── UILab/
├── AudioLab/
├── VFXLab/
└── IntegrationLab/
    ├── Scenes/
    ├── Prefabs/
    └── Configs/
Assets/ARPG/TestAssets/           # 按需创建，测试专用 fixtures
├── EditMode/
└── PlayMode/
```

每个 Lab 按需创建 Scenes/Configs/Prefabs 等子目录，禁止把实验资产直接作为生产配置依赖。正式场景、实验场景、测试 fixture 必须可区分。通过明确 Build Profiles 或构建清单指定场景；发布构建不得默认包含全部 Labs/测试内容。Preview APK 可以明确包含 Sandbox。测试资产如只供 Editor 用，不得意外进入 Player；PlayMode 构建测试所需资产需由测试构建显式处理。

## 6. 旧工程到新版的映射与落地

旧源码曾出现 `2_Framework/Skill/Routes`、`3_Gameplay/Combat/ActionSystem`、`5_Presentation/Animation` 等；新方案只保留语义映射，不直接复制旧目录。先对每项做保留/重做/淘汰决策，再写批准的 Code Blueprint；按 INF → Foundation/Contracts → 输入/动作/动画等 Lab → 集成逐步创建。严禁用树中候选类名自动批量生成占位类。初始目录创建后需 Unity 导入、真实编译及 EditMode/PlayMode 回归；本文件本身不代表已经落地到仓库。

Unity 工程以 [ADR 002](../ADR/002-unity-6-7.md) 批准的 Unity 6.7 与 `ProjectSettings/ProjectVersion.txt` 锁定版本为准。无需兼容 Unity 6.0。
