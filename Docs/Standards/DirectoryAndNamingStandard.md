# ARPG 目录与命名治理规范

状态：Proposed，待用户批准后转 Approved。适用于新工程自有代码与资产；第三方目录、Unity 特殊文件、既有接口与公开资产的例外需登记。禁止 AI 把本提案视作既有项目改名授权。

## 1. 权威与所有权

- `Docs/KnowledgeDirectoryTree.md` 定义知识目录；`UnityProjectDirectoryTree.md` 定义工程目标目录。此文件定义操作规则，二者冲突先报告，不擅自选定。
- 先定位已有模块、已有类型、已批准蓝图和实际文件，再创建。每个文件只有一个主要所有者。跨模块共享必须有明确消费者与契约，不能仅因两处使用就搬到 Foundation。
- 根目录、一级业务模块、asmdef、公开 namespace、跨模块接口、SO schema、外部 ID 的变更须批准；在已批准模块下新增普通文件及合理子目录可随任务进行。
- 禁止 `Misc`、`Others`、`New`、`Temp`、`Final`、`Copy` 等无语义正式目录；不制造 `Core2`、`ManagerNew`、`ActionDataV3`、`Legacy`、任务号式产品类名或菜单。真实业务变体（如 LightAttack01、LOD0、平台名）可保留。弃用兼容代码必须有 ADR 和退出条件，不以随意后缀命名。

## 2. 文件、目录、类型命名

| 对象 | 规则 | 合法示例 |
|---|---|---|
| 自有普通目录 | PascalCase，ASCII，简短英文；约定缩写 UI/AI/VFX/KV 允许 | EnemyAI, StateMachine, Motion |
| C# 文件 | 主类型名 + .cs；partial 用主类型.职责.cs | ActionScheduler.cs, ActionDataTimelineWindow.Tracks.cs |
| C# 类型/方法/属性/事件 | PascalCase，语义清晰 | ActionLease, TrySchedule, ActionStarted |
| C# 接口 | I + PascalCase | ICharacterMotor |
| 私有实例字段 | _camelCase（包括序列化私有字段）；局部及参数 camelCase | _elapsedTime, normalizedTime |
| 泛型参数 | T 或 T + 意图 | TState |
| 布尔 | Is/Has/Can/Should 等正向含义 | IsGrounded, CanCancel |
| 测试类和测试方法 | <Subject>Tests；行为_条件_预期 | ActionSchedulerTests, Schedule_WhenBusy_ReturnsFalse |
| asmdef | Arpg.<Layer>[.<Module>]；文件名等于 name | Arpg.Gameplay.asmdef |
| namespace | Arpg.<Layer>.<Module>[.<Subdomain>] | Arpg.Gameplay.Motion |
| 普通文档 | PascalCase.md；原始会话可日期/ID | ActionLifecycle.md |
| ADR/任务 | 稳定 ID，不进产品界面 | ADR-0001-AssemblyBoundaries.md, MOT-001.md |

保留标准工具的 `.github`、`.agents`、`.claude`、`AGENTS.md`、`CLAUDE.md`、`.meta`、`README.md` 等例外。C# 类型尽量一个主公开类型/文件；少量强关联内部类型可同文件。命名不强迫所有类叫 Manager/System；按职责选择 Resolver（规则解析）、Scheduler（调度）、Executor（执行）、Registry（登记）、Adapter（边界转换）、Controller（协调）、Definition/Profile（配置）、Snapshot（只读观测）等。不要将同一职责在多个后缀下重复实现。

## 3. 资源文件命名词典

统一推荐 `Prefix_SemanticName[_Variant][_Index]`，每段 PascalCase 或已登记缩写/编号。不是所有资产都强制带 Variant。选语义词而非把整个路径塞入名字；同目录不得同名，重要运行时 ID 全局唯一。所有自有物理路径禁止空格、中文、特殊标点和大小写折叠冲突；Inspector 展示名和本地化文本不受此限制。

| 类型 | 前缀/规则 | 示例 |
|---|---|---|
| ScriptableObject 实例 | SO_ + 类型角色 + 对象 | SO_ActionData_Knight_LightAttack01.asset |
| Prefab | PF_ | PF_Knight_Player.prefab |
| Scene | SC_ | SC_CombatLab.unity |
| Model/FBX | MDL_ | MDL_Knight_Body.fbx |
| 独立 Mesh asset | MSH_ | MSH_SlashArc.asset |
| Rig/avatar（独立资产） | RIG_ | RIG_Knight_Humanoid.asset |
| 独立 AnimationClip | ANIM_ | ANIM_Knight_LightAttack01.anim |
| Material | MAT_ | MAT_Knight_Armor.mat |
| Texture | TEX_ + 语义 + 通道 | TEX_Knight_Armor_BaseColor.png |
| Sprite/UI 图标 | SPR_ / ICO_ | SPR_HUD_HealthFrame.png |
| Shader / ShaderGraph | SH_ / SG_ | SG_SlashUnlit.shadergraph |
| VFX Graph | VFX_ | VFX_SwordImpact.vfx |
| VFX Prefab | PF_VFX_ | PF_VFX_SwordImpact.prefab |
| SFX / 音乐 / 环境声 | SFX_ / MUS_ / AMB_ | SFX_Sword_HitFlesh_01.wav |
| AudioMixer | MIX_ | MIX_Game.mixer |
| Font asset | FNT_ | FNT_HUD_Default.asset |
| Input Actions | IA_ | IA_Player.inputactions |
| UXML / USS | UXML_ / USS_ | UXML_ActionTimeline.uxml |
| 通用生成数据 | GEN_（仅未归入既有类型时） | GEN_CombatFlowBake.asset |

同一 `.asset` 扩展名可能是 SO、Mesh、Font 等，不可仅凭扩展名推断类型；Unity Editor 中使用 AssetDatabase 与实际类型。SO 类型采用 `ActionDataSO` 这一保留术语（是否全部 SO 类型统一后缀需批准）；实例用 `SO_ActionData_...`，不写 `SO_ActionDataSO_...`。FBX 内嵌 sub-assets 及第三方文件名可登记例外。材质通道词典：BaseColor、Normal、Metallic、Roughness、Mask、Emission、AO；以实际渲染管线打包规则为准。编号如 `01` 表示可解释的顺序/音效变体，不表示技术迭代版本；语义版本写 Git tag、package 版本、迁移 schema 或文档元数据。

## 4. 业务 ID 与编辑器 UX

- 需要运行时语义查找时，分配稳定小写点分 ID，段内允许下划线：`action.knight.light_attack_01`、`audio.combat.sword.hit_flesh`、`environment.forest.tree_oak`。规则 `^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+$`；旧 ID 迁移需映射，不随文件搬移或显示名变化。
- GameplayTag 另有独立分层语义，例 `State.Action.Attack`，具体根词典由 Tag 规格确定；禁止把上述小写 ID 规则直接强加给 Tag。
- Addressables 若引入，可用稳定业务地址；地址与 GUID、文件名、组、标签分开管理。未引入前不创建空 Addressables 目录，不把全部资源标记为 Addressable。
- Unity 菜单候选统一 `Tools/ARPG/<System>/<Tool>`；Create Asset 菜单 `ARPG/<System>/<Type>`；窗口名称简洁，如 Action Timeline、Combat Flow、Motion Profile。菜单不放任务号、V1/V2、Legacy，不重复注册相同入口。
- Inspector 用明确标签、分组、单位和 tooltip；UI 展示名由人类语义决定，不暴露文件前缀；缩写在词典解释。`KV`、`ADTL`、`CFG`、`SLD`、`ATG` 的实际正式术语以对应批准蓝图为准。

## 5. 创建、搬移、重命名、删除流程

### Create

读取规范/蓝图 → 搜索相似名称、类型与所有权 → 决定现有路径 → 检查名称与 case 冲突 → 最小创建 → Unity 导入并确认 `.meta` → 编译和相关测试 → 提交并更新记录。SO/Prefab/Scene 优先用 Unity Editor API 生成，不盲手写 YAML 和 GUID；无 Unity 时只能准备脚本，标记未执行。空目录不批量生成；Git 不追踪空目录，不靠大量 .gitkeep 污染 Assets。

### Move / Rename

输出 oldPath → newPath、GUID、所有者、引用与风险清单；涉及公开 schema/API/ID/程序集先获批准。优先 `AssetDatabase.ValidateMoveAsset` + `AssetDatabase.MoveAsset`（检查返回值）；离线 Git move 必须同时移动文件及匹配 `.meta`、目录及目录 `.meta`，在 Unity 重新导入后验证。大小写单独变化走中间名。禁止删除重建 `.meta` 或手写重复 GUID。检查路径字符串、Addressables、Resources.Load、导入器配置、asmdef、namespace、序列化字段/类型、Prefab override、Missing Script、场景引用、构建清单、文档链接。使用 Unity 依赖扫描加搜索；动态字符串引用可能扫描不到，须单独测试。

### Delete

确认不再被批准蓝图及实际工程引用；搜索静态与字符串引用，考虑构建入口和动态加载；列出待删除范围，获得必要批准；用 Unity API 或文件+meta 成对删除；复跑回归。禁止将旧资源移入 Assets/Trash 或 Assets/Backup；Git 历史保存可恢复版本。删除后检查缺失引用和 GUID；回退用 Git 恢复文件+meta。

## 6. AI 管理与自动化门禁

### GitHub 责任区

每项任务写明允许路径、只读路径、变更预算、测试。并行分支以模块为边界；共用 SO/Scene/Prefab、Packages、ProjectSettings、asmdef 由单一任务负责人串行修改。不得擅改 Unity 版本、许可证、Secret、第三方文件或 CI 保护规则。单独的结构迁移 PR 不混入玩法修改。

### 分层检查（待实现脚本）

| 检查 | 推荐工具 | 失败条件 |
|---|---|---|
| 路径与命名 | Python/Git changed paths | 自有路径违规、大小写折叠冲突、保留词、未知顶层 |
| 文件/metadata | Git + Unity Editor | 缺 meta、孤立 meta、重复 GUID、迁移前后 GUID 不同（批准重建除外） |
| 程序集 | 解析 asmdef + Unity 编译 | 循环、反向依赖、Editor 进入 Runtime、未授权程序集变化 |
| C# 类型命名 | Roslyn / 编译分析器 + .editorconfig | 主类型文件不符、命名违规（登记例外） |
| 资源实际类型 | Unity Editor AssetDatabase | 前缀与类型不符、重复业务 ID、Missing Script/引用 |
| 内容隔离 | Unity 依赖扫描 + 构建验证 | 正式 Content 依赖 Sandbox/TestAssets，发布包含非批准实验场景 |
| 文档与交接 | 路径索引 + 人工审查 | 未批准蓝图施工、未更新契约/记录、伪造测试结果 |

脚本建议位置 `Scripts/validate-layout.py`（快速，无 Unity）与 `Assets/ARPG/Code/Editor/Pipeline/ProjectValidation.cs`（Unity 内检查）；在 GitHub Actions 先静态检查再真正编译、EditMode、PlayMode。建议报告包含 ruleId、path、owner、severity、message、建议修复、证据。不能用正则冒充完整 C# 语义分析；不能用静态路径检查代替 Unity 导入。首版 CI 先验证自己的规则有用：故意添加空格目录、case 冲突、错误前缀、重复 GUID、正式→实验引用等，在隔离分支检测后清理。已有仓库可先基线化旧违规；新文件严格执行。例外需 `Docs/Decisions/` 中登记具体规则、路径、理由、负责人、失效条件；不得用全局豁免。

## 7. 完成定义

变更内容与文件归属可解释、规范一致、差异最小、meta/GUID 安全、真实编译与回归通过、文档可追溯。无法运行 Unity 或缺人工体验则记录 BLOCKED / NOT RUN / PENDING MANUAL VALIDATION，不得声明完成。Skill 是操作指令，不是强制权限控制，必须由 CI 和分支保护补足。

## 当前 INF 验证

每个涉及代码或资源的任务按照 [INF 验收规格](../Specs/INF-001.md) 执行静态与相关 Unity 回归。已有检查器负责目录、meta、当前程序集规则和实际 Content 资源依赖。完整模块边界和蓝图契约由任务审查补充，报告须标明静态规则的覆盖范围。当前主执行路径为真实 Codex Cloud 编辑器。
