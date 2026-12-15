---
name: modular-parallel-development
description: 在单人主导、多 AI Agent 协作的 Unity/C# 游戏项目中进行模块化架构设计、独立系统落位、并行任务施工、模拟依赖、契约测试、Sandbox/Lab 验收及渐进式集成。用于新系统立项、KV/KineVance 动画插件开发、Input/Action/FSM/KCC/Combat/UI/Audio/VFX 等独立开发、Git 分支与 worktree 管理、跨系统接口审查、集成冲突处理和交接；不用于无关的知识归档任务。
metadata:
  version: "1.0.0"
  id: "ARPG-PD-001"
  language: "zh-CN"
  status: "Proposed"
  reviewed-date: "2026-12-06"
---

# Modular Architecture & Parallel Development

> 架构与单人多系统并行开发执行 Skill。目标：同一仓库中，多条研发主线可独立推进；依赖尚未完成时使用可替换的模拟实现；达到验收条件后按契约组合真实系统。不为并行而复制工程架构，不把模拟实现混入生产，不把最终合并变成全面重构。

## 0. 触发、权威与执行边界

当用户要求新建模块、独立落位、实验性开发、并行研发、模拟依赖、真实系统对接或跨模块审查时使用本 Skill。用户只要求研究/设计时只输出方案，不自动改仓库；明确授权施工时才修改许可范围内的代码。遵守当前仓库 AGENTS.md / CLAUDE.md、已批准 ADR、契约与蓝图；本 Skill 是候选规范，不自行升级为 Approved，不覆盖用户已批准决定。发现冲突时记录 ADR 提案；能继续的独立任务继续推进，阻塞仅限受影响的任务。

开工必读（以真实分支中存在的路径为准）：
1. 根级 Agent 指令、README、实际 `.gitignore`、`ProjectSettings/ProjectVersion.txt`、`Packages/manifest.json` 和锁文件。
2. `Knowledge/INDEX.md`、`Knowledge/STATUS.md`、`Knowledge/Standards/RepositoryAndKnowledgeGovernance.md`；相关 `Architecture/Contracts`、`Decisions`、`Blueprints`、`Tasks`、`Handoffs`。
3. 尚在基础设施分支中的 `Docs/Standards/UnityProjectDirectoryTree.md`、`DirectoryAndNamingStandard.md`、`DirectoryGovernanceWorkflow.md` 及 `unity-directory-governance` Skill。若已迁移，遵循新路径，禁止建立第二份长期权威文档。
4. 当前模块研究入口、实际源码/资产/asmdef、测试脚本与 CI 结果。未批准研究不得当作 API 规格；文档树不得当作实际文件树。

严禁自行合并 main、强推共享分支、删改其他模块、变更 Unity 版本、公开私密资料或凭据、生成未要求的占位系统、假报测试通过。所有变更可追溯到用户授权、任务和 SHA。

## 1. 仓库核查与适用基线（2026-12-06 快照）

仓库：`anna1577623417/3D-ARPG-Template`。通过 GitHub 查询确认：
- `main` 存在 Knowledge 规范与 KV 研究索引；`ProjectSettings/ProjectVersion.txt` 和 `Packages/manifest.json` 查询为 404。不能将其当成可运行 Unity 基线。
- `infra/directory-governance` 的 ProjectVersion 为 `6000.0.62f1`；PR #1 开放、草稿、未合并，查询返回 mergeable=false。PR #1 head `60602f5c8da58b50fcabc94a35786e68f9238124`。其 changed files 含 `Assets/Arpg/Core/Health.cs`、`Arpg.Core.asmdef`、Sandbox、EditMode/PlayMode Tests、Dotnet、Scripts、CI 以及源码目录规划。此为实际 PR 文件列表证据，不是完整递归树。
- `infra/unity-6-7` 的 ProjectVersion 为 `6000.7.0b11`（Beta），revision `9a8d8be46479`，manifest 中 Test Framework `1.9.0`。这只证明文件存在，不证明 Unity 6.7 可运行或通过 CI。
- `docs/cloud-development-audit`、`docs/combat-research-book`、`docs/kinevance-research-book` 存在。PR #2 为文档审查清单，未合并。
- 规划文件 `Docs/Standards/UnityProjectDirectoryTree.md` 是 Proposed，目标根 `Assets/ARPG/`，实际 PR 使用 `Assets/Arpg/`。Windows 大小写差异应由单独目录治理任务统一，并保留 `.meta`/GUID；禁止 KV 任务顺手改名。

证据链接：[仓库](https://github.com/anna1577623417/3D-ARPG-Template)、[PR #1](https://github.com/anna1577623417/3D-ARPG-Template/pull/1)、[PR #2](https://github.com/anna1577623417/3D-ARPG-Template/pull/2)、[目录规划](https://github.com/anna1577623417/3D-ARPG-Template/blob/infra/directory-governance/Docs/Standards/UnityProjectDirectoryTree.md)、[Knowledge 治理](https://github.com/anna1577623417/3D-ARPG-Template/blob/main/Knowledge/Standards/RepositoryAndKnowledgeGovernance.md)、[KV 研究索引](https://github.com/anna1577623417/3D-ARPG-Template/blob/main/Knowledge/Research/Animation/KineVance/README.md)。

每次执行必须重新核查，不使用上述快照替代现状。若 main 尚未包含基础设施：优先提交基础设施验收与 Knowledge 同步任务；若用户要提前施工，则从明确选定且已验证的候选 commit 创建依赖分支，记录基线、风险和 PR base。不要直接从只有文档的 main 开 Unity 代码分支。若不能运行 Unity，允许设计、纯 C# 验证、有限原型；标记 PendingManualValidation 或 Blocked，不称为已验收。基础设施迁移由专门任务处理，KV 不负责合并历史 PR。

## 2. 核心原则：延迟业务集成，不延迟技术集成

采用模块化单体（Modular Monolith）作为默认工程形式。所有模块可以在同一个 Unity Player 中运行；不引入微服务、IPC、多个永久仓库。需要独立商业发布的模块（KV 等）可在边界验证后单独提取 UPM 包，不先为所有系统包化。

- **模块隔离**：单一职责、明确的公开 API、数据所有权、依赖方向、生命周期和测试边界；不是简单按文件夹分类。
- **契约先行但按需冻结**：仅设计当前用例所需的边界，不一次性预测几十个系统的所有接口。兼容扩展可继续；破坏性变更先协调消费者与提供者。
- **模拟优先**：未落位的依赖使用 Fake/Stub/Spy/Mock 或可配置场景驱动；真实系统到位后替换的是组装方式，而非核心业务逻辑。
- **独立运行**：模块提供自己的 Sandbox/Lab、fixture、可重复操作流程和测试。实验可复用正式 API，但生产不引用实验实现。
- **早期技术集成**：共享基础设施和稳定契约小批量提交，尽早同步共同基线；独立合格且未接入正式场景的模块可先经批准合入 main。真正跨域交互待双方准备好后单独提交。
- **短期分支**：按功能增量开分支而非一个系统一个永不合并的分支。必要的候选组合分支只用于验证；不成为第二条长期主干。
- **工程化不过度**：默认手写显式依赖注入，不预设全局 DI 容器、万能 EventBus、反射注册或框架级 BaseSystem。优先能验证的最小纵向切片。

## 3. 依赖设计与系统所有权

约定箭头 A → B 表示 A 编译依赖 B，而非事件流：

```text
Foundation           → 无业务模块
Contracts            → Foundation（确有需要时）
Gameplay modules     → Foundation / Contracts / 已批准的单向模块依赖
Presentation modules → Foundation / Contracts / 已批准的单向模块依赖
Integration          → Contracts + 各真实模块 API
Editor               → 对应 Runtime + 编辑器基础设施（Editor-only）
Sandbox / Tests      → 对应 Runtime / Contracts / 测试工具
Runtime              ↛ Sandbox / Tests / Editor / Integration
```

共享契约保持轻量，不依赖具体业务实现，不聚合所有业务 DTO 为巨型万能程序集。纯 C# 可行则使用 `noEngineReferences`；确有 Unity `Vector3`、AnimationClip 等语义时，将其留在模块自有的引擎接口或明确的引擎契约内，不为抽象纯度创造第二套数学/动画数据类型。模块公开面仅暴露必要接口、不可变快照、请求/结果与必要配置，其他尽量 internal。避免跨模块直接修改字段、直接持有其他模块的 MonoBehaviour、使用全局单例查找、用反射或字符串事件规避依赖检查。

| 模块 | 拥有的权威数据/行为（候选，需契约批准） | 未完成依赖如何替换 |
|---|---|---|
| Input | 设备映射、输入语义、缓冲 | ScriptedIntentSource / 回放输入 |
| FSM/Action | 状态合法性、动作实例、生命周期、取消窗口 | ScenarioActionDriver / 人工按钮 |
| KV/Animation | 播放图、权重、过渡、播放时间与采样结果 | 人工 AnimationRequest、SyntheticLocomotionFeed |
| Motion | 位移描述及计算、时间采样 | 固定曲线或录制动作时钟 |
| Movement/KCC | 碰撞、实际位置、速度与接地结果 | SimulatedMotor / 可配置阻挡结果 |
| Combat | 命中识别、结算、格挡/受击结果 | 合成 HitRequest、FakeHealthTarget |
| EnemyAI | 感知、决策、意图输出 | 合成目标与距离快照 |
| Camera | 视觉跟随与镜头输出 | ScriptedTarget / 虚拟目标 |
| UI | 展示状态与用户交互，不拥有 HP 等业务权威 | FakeViewModel / 快照回放 |
| Audio / VFX | 播放、停止、混音/池化等表现 | ScriptedPresentationEvents |
| Authoring | 资产创作、校验、预览，不决定运行时业务结算 | 独立 preview driver / fixture |

注意：动作权威时间与动画采样时间可以不同，不能由 KV 擅自承担 ActionScheduler 职责；KCC 拥有实际位移，动画 Root Motion 或 Motion Profile 只能按批准规则产生候选位移，不能两个系统同时写 Transform。谁驱动 Tick、FixedTick、暂停、HitStop、时间缩放、根运动、事件和中断，必须逐契约明确。无依赖的模块不要强行插入接口；单向直接依赖模块公开 API 可接受，不必每个类都接口化。

## 4. 源码与资源独立落位

继承仓库已有目录治理方案。以下是对**目标树**的示意补充，不是指令创建整棵树。每次从实际路径和批准 ADR 获取模块根，若基础设施未完成大小写迁移则以当前根为准。原候选树中 Gameplay / Presentation 采用较粗 asmdef；先用其规则，确有独立发布、依赖防护或编译边界需求才拆分。KV 是独立插件候选，适合优先论证模块级程序集，但必须在 Blueprint/ADR 中记录。

```text
Assets/ARPG/                          # 目标根，实际根需确认
  Code/Runtime/Foundation/
  Code/Runtime/Contracts/             # 确认过的跨模块契约
  Code/Runtime/Presentation/Animation/KV/
    [Arpg.KV.Runtime.asmdef]         # 候选：独立发布/边界批准后才建
    Data/  Graph/  Playback/  Transitions/  API/
  Code/Runtime/Integration/Adapters/  # 真正的跨系统接线，仅集成任务修改
  Code/Editor/Animation/              # KV 编辑器与 Preview
  Code/Tests/EditMode/Animation/
  Code/Tests/PlayMode/Animation/
  Sandbox/AnimationLab/
    Code/                            # 模拟、驱动、诊断组件；独立 asmdef 或现有 Sandbox asmdef
    Scenes/  Prefabs/  Configs/
  Sandbox/IntegrationLab/            # 按实际成对集成创建
  TestAssets/                        # 测试 fixture，不充当正式配置
  Content/Configs/Animation/         # 正式 SO 实例（需要时）
```

其他模块沿用相同所有权原则，但不要求完全相同子目录。Editor asmdef 仅 Editor 平台；测试 asmdef 由 Unity Test Framework 按目标版本配置；生产程序集不得引用测试程序集。独立程序集不等于独立运行：要检查 prefab/scene/SO、Resources、Addressables、Preloaded Assets 等资产依赖，验证发布构建不包含实验和测试驱动；仅用 Editor 目录或场景未列入 Build Profiles 不是所有资产的排除证明。

实验使用合规占位资源、可程序生成的 fixture、各自拥有的场景和数据。禁止两个 Agent 同时编辑同一 `.unity`、Prefab、SO、manifest、锁文件、ProjectSettings 或共享 asmdef；需要修改时进入共享写入协调队列。`.meta` 与资产一起提交和移动；大小写迁移单独进行；不要复制 GUID；不提交 Library/Temp/Obj/Logs 或凭据。文本序列化与 UnityYAMLMerge 采用仓库已批准配置，不能保证自动解决语义冲突。

若批准 UPM 化：使用 `Packages/com.<approved-org>.kinevance/` 等真实批准名称，`package.json`、Runtime、Editor、Tests、Samples~、Documentation~，独立 API/程序集和包依赖验证；不同时保留 Assets 与 Packages 两份生产源码。独立包不引用宿主 Arpg.Gameplay；宿主 adapter 留在 Integration；宿主与包版本联合测试。先验证真实独立安装，再声称可售卖或可复用。

## 5. 契约协议（Contract-First）

### 5.1 依赖分级

D0：无依赖，可立即开发。D1：稳定接口已存在、实现未完成，直接用替身。D2：接口尚未确定，先提交最小契约设计和双向验收样例，批准后施工。D3：硬依赖（Unity 版本、实际引擎 API、不可模拟的核心资产/物理/渲染），必须有真实验证，不能靠假系统假装完成；可并行处理与其无关的工作。D4：跨模块架构变更，需单一协调任务、ADR、影响清单与迁移计划。

### 5.2 契约记录模板

落在 `Knowledge/Architecture/Contracts/<Topic>/`，使用现有 YAML 元数据规则。每份契约至少包含：

```yaml
id: CONTRACT-KV-001           # 示例 ID，不代表已批准
status: Draft
provider: Animation
consumers: [Action, AnimationLab]
owner: Animation
version: 0.1.0
source: approved-blueprint-or-design-reference
api: requests-results-events
units: explicit
coordinate_space: explicit
clock: explicit
update_order: explicit
lifecycle: explicit
error_semantics: explicit
compatibility_policy: explicit
fake: path-to-fake
provider_tests: path-to-contract-fixture
consumer_tests: path-to-consumer-tests
```

正文写清：功能范围与非目标；输入、输出、默认值及边界；ID 稳定性与实例身份；合法时序（初始化、开始、更新、中断、完成、Dispose）；事件同步/异步、顺序、恰好一次或允许重复；线程约束与重入；时间基准、单位、坐标空间；失败/拒绝/取消及恢复；数据归属、不可变快照；性能约束和可观察指标；序列化/GUID 兼容；至少一个成功、异常、取消案例。涉及逐帧热路径避免不必要分配、装箱和反射，性能指标必须由实测确认。

接口定义本身不等于行为契约。提供方拥有业务真相，消费者拥有真实使用需求，双方以公共验收用例对齐；用户是最终争议裁决者。共享契约若变更，记录消费者、变更理由、兼容窗口、适配方式、测试差异和 PR，不许各分支私自定义同名类型。新增可选字段也应测试默认值和序列化兼容性。破坏性变更优先兼容层/迁移，必要时一项明确的原子变更；不要增加永久 V1/V2 目录和任务号类名。

## 6. 模拟系统与测试替身协议

Test Double 是统称：Stub 返回预设结果；Fake 提供简化但有实际行为的实现；Spy 记录交互供断言；Mock 验证预期调用；Dummy 仅填补未使用参数。交互式 Lab 优先可控 Fake，单元测试按需选用 Stub/Spy/Mock。不要为模拟 KCC 就重写完整 KCC，不要让 Fake 总是成功而忽略取消、阻挡、拒绝、重复等关键行为。

每个替身登记 `contract_id`、模拟的语义、未模拟的语义、路径、使用者、替换触发条件、移除/保留计划、验证用例。相同契约有多个实现时，优先共享一套参数化契约测试 fixture；真实提供者与 Fake 分别执行。真实依赖不存在时提供者一致性状态必须是 Pending，而不是 Passed。模拟通过只证明消费侧在模型假设下正确。

```csharp
// 示意：动作端驱动动画。最终签名以 KV 批准蓝图为准。
public interface IAnimationPlaybackPort
{
    bool TryPlay(AnimationRequest request);
    void Cancel(long requestId);
    PlaybackSnapshot ReadSnapshot();
}
// AnimationRequest / PlaybackSnapshot 由同一契约定义。
// Runtime: KineVancePlaybackPort（真实动画实现）
// ActionLab: FakeAnimationPlaybackPort（动作独立开发时使用）
// AnimationLab: ScriptedActionDriver（直接调用真实 KV，不是假 KV）
// Integration: ActionToKvAdapter / composition root（若需语义转换）
```

关键区别：开发 KV 时，KV 是真实被测对象，模拟的是 Action/Input/KCC 等外部刺激；开发 Action 时则可用 FakeAnimationPlaybackPort 替代未完成 KV。真实 KV 已能直接满足契约时无需额外 Adapter；只有语义差异才映射。核心 KV 禁止 `if (isFake)`、`FindObjectOfType<Fake...>()`、生产路径直接 `new Fake...`。通过构造注入、明确初始化或场景组装入口传递依赖；缺失必要依赖应快速失败并给诊断，而非悄悄使用假实现。Sandbox 可以永久保留 Fake 用作回归演示，但正式 Composition 必须无 Fake 引用。跨模块的真实连接完成后更新模拟登记，不机械删除有测试价值的替身。

## 7. 每个系统的独立实验室（Lab / Harness）

Lab 是可重复、可观察、可故障注入的独立运行环境，不是第二份正式业务。每个系统至少有一个真实核心用例、可操作入口、自动测试 fixture 和诊断面板/日志。用 Inspector 按钮、UI Toolkit、场景控制器或测试代码驱动，不要求每个 Lab 都做商业级 UI。命令/随机数/时钟可注入时记录固定 seed 和步长；对引擎物理/浮点只承诺适当容差，不声称跨平台位级确定性。

Lab 验收清单：单独打开场景即可运行；无其他未实现系统的具体类型依赖；可观察输入/输出/状态、时序、错误；可重置、重复执行、处理 disable/destroy；可覆盖成功、边界、失败和长时间运行；可从相同数据重放；生产路径不会引用模拟资产。编辑器预览须验证进入/退出、销毁 Preview Scene/PlayableGraph、事件解绑，且不污染正式场景及资产。

示例：UILab 用假背包/HP 数据测试列表、拖拽、红点；AudioLab 用短按/长按/连按脚本驱动声音；VFXLab 用录制命中事件测试预览、播放、回收；MotionLab 用曲线和可控时钟测试位移；MovementLab 用输入替身和真实碰撞场景测试坡/阶/墙；CombatLab 用合成攻击、目标、受击结果测试多目标和去重。独立 Lab 可逐步升级为 pairwise IntegrationLab，但正式模块源码不能依赖实验组件。

## 8. 单人并行研发工作流（每项任务必须执行）

### Phase A — 立项与冻结最小边界
1. 拉取实际 repo 状态，记录 `git status --short`、`git rev-parse HEAD`、当前分支、远端引用、环境/Unity 版本、测试入口、已批准文档与其他进行中任务。
2. 明确本次纵向切片、验收条件、非目标；画依赖图，分类 D0-D4；检查是否有循环、同名类型、共享资源写冲突。
3. 制定 Module Brief、Blueprint、Contract（需要才创建）；已有文档只引用或增量修订。先让接口拥有者和消费方审查；未知需求标明假设，避免预造全量框架。
4. 划定允许写入路径、共享只读路径、owner、base SHA、契约版本、替身、测试命令、回滚方案、预计受影响模块。路径之外禁止改动；发现必要跨域改动提交协调任务，不自行扩权。

### Phase B — 独立工作区与施工
5. 每个活跃功能一个 branch/worktree 或云端独立 checkout，从批准基线创建。先写最小失败用例或验收 fixture；实现核心切片，接上 Fake/Stub，然后执行测试；小提交保留可回退节点。
6. 独立工作区内的正式代码、实验代码、测试分离。不要同时重做其他模块；不要因缺依赖导入整个旧项目；未知边界用契约假设与登记，不能把假实现偷偷升格为正式系统。
7. 按仓库既定工作流同步最新 main 或明确依赖分支；每日/每个关键契约变更后做兼容检查（节奏是建议而非现有自动化）。更新基线后重跑受影响测试；不能因冲突自动选择 ours/theirs 覆盖资产。

### Phase C — 独立交付
8. 达成模块门禁 G1-G3（见第 11 节），记录具体测试数量、失败数、未执行项、日志/SHA、可复现步骤。交接时区分静态检查、.NET、Unity Editor、Player/人工手感。
9. 开 Draft PR 或用户授权的正式 PR，提交文件范围与验收证据。模块可独立合入 main 的条件是全项目编译通过、未引入正式接线副作用、通过门禁且用户批准；也可保留短期候选分支等待依赖。禁止把未完成的业务集成宣传为正式交付。

### Phase D — 对接与退出
10. 双方满足独立验收后创建 pairwise integration 任务；基线必须包含双方已批准提交或明确候选 SHA。先运行两边原有用例，再用真实适配/组装替换 Fake；执行契约一致性、场景、异常、性能、资产和发布隔离测试。
11. 每次只对接一条明确交互链路。发现接口缺陷交给 owner，形成协调变更；避免集成任务全面重构两端。通过 G4/G5 后提交 Integration PR，用户审核后合并；更新 Handoffs、ADR、契约、证据索引和模拟登记，清理临时分支/worktree。集成失败则回滚本次接线或隔离功能，保留已经合格的独立模块。

## 9. Git 与 AI 协作操作规程

延续已有 GitHub Flow：main 唯一长期主干；`infra/<subject>`、`feature/<module>-<slice>`、`fix/<module>-<subject>`、`experiment/<module>-<subject>`、`docs/<subject>`。建议集成工作使用 `feature/integration-<pair>-<slice>`，不用永久 develop、Claude/Codex 品牌分支。以下命令均为示例，先核对远端、路径、工作树和用户授权：

```bash
git fetch origin --prune
git status --short
git branch -a
git ls-tree -r --name-only origin/main
git ls-tree -r --name-only origin/infra/unity-6-7
git worktree list
# BASE 必须替换成经验证批准的具体 SHA；不是直接复制示例值。
BASE=<approved-commit-sha>
git worktree add -b feature/kv-playback ../arpg-kv "$BASE"
git worktree add -b feature/input-semantic ../arpg-input "$BASE"
# 进入各自工作目录，独立提交、验证，获准后 push 并开 PR。
# 完成并确认无未提交文件后：git worktree remove ../arpg-kv
```

同一分支通常不能在多个 worktree 同时 checkout；worktree 共享 Git 对象库但各自 HEAD/index/工作文件独立。Unity Library 与项目锁属于各工作目录，禁止让多个 Editor/Agent 写同一项目目录或共享可写 Library。云端没有 worktree 时使用独立 clone/Agent checkout，并通过 commit SHA / PR 交接，不能假设不同会话共享文件系统。worktree 不提供路径级安全权限；允许写入范围仍需审查/CI。

当 main 只有知识库时，新功能若基于基础设施候选分支，应创建以该基线为依赖的 PR（base 指向正确的依赖分支或已合入 main 后再 retarget）。基础设施 squash 合并后，先检查祖先关系与 diff，按情况 rebase 自己的未共享分支或在新基线上 cherry-pick 仅功能提交；不得把基础设施历史重复合入或强推他人分支。候选集成用临时分支组合精确 SHA，只用于验证，不直接推 main；正式 PR 要基于正确的最终合并结果再验证。

共享修改规则：Foundation/Contracts、manifest/lock、ProjectSettings、Build Profiles、共享 asmdef、公共场景、Prefab、SO、索引与 CI 由单一协调任务管理。冲突优先拆为独立变更；必要时按顺序执行。CODEOWNERS/branch protection 是候选配套，不把 CODEOWNERS 当写权限；没有启用就不声称受保护。提交信息用 `feat(kv): ...` 等约定，任务 ID 留在 PR/日志，不污染正式类型/菜单/资产名。

## 10. 单人管理多个系统：任务队列而非无限多开

用户承担架构 owner、优先级、验收和合并裁决；Agent 可分工为设计者、模块施工者、独立审查者、集成者。同一 Agent 可以先后扮演角色，但不得将自审称为独立审查。默认并行上限是 2 条活跃实现线 + 1 条研究/审查线（可按机器、许可证、AI 配额和任务依赖调整）；同一时刻共享文件只有一个 writer。资源紧张时仅开一个 Unity Editor，其余 Agent 写纯代码、测试、蓝图、静态审查；不要求同时运行多个完整工程。完成当前可验收切片再开启更多系统。

任务状态：Draft → Ready → InProgress → IsolatedVerified → IntegrationReady → Integrated → Accepted；Blocked 可从任一阶段出现并附具体解除条件。映射到 Knowledge 已有实现状态：Ready/Draft 为 NotStarted，施工为 InProgress，只有 CI 实际通过才为 CIValidated，缺人工/引擎验证为 PendingManualValidation，真实阻塞为 Blocked，用户验收后为 Accepted。详细并行状态记录于任务文档，不改已有全局枚举。

每轮先处理共享契约/CI 阻塞，再做本轮一项可验收切片，最后审查变更和更新 handoff。合并优先顺序由依赖图决定，不按任务完成日期机械排序。等待依赖的任务移出活跃队列，转为其他 D0/D1 切片。限制任务上下文：每个 Agent 只加载必要的已批准文档和相关源码，不全量读取历史聊天或用猜测补齐缺失事实。

### Module Task Card（直接复制至现有 Tasks 体系）

```yaml
id: KV-PLAYBACK-001
status: Draft
module: Animation
slice: standalone playback
base_ref: <verified branch>
base_sha: <full sha>
branch: feature/kv-playback
worktree_or_checkout: <actual path or cloud job>
owner: <actual agent/human>
blueprint: <approved reference>
contracts: [<id and version>]
read_paths: [<actual paths>]
write_paths: [<approved owned paths>]
shared_write_requests: []
dependency_status: [<D0-D4 + reason>]
test_doubles: [<contract id + path + gaps>]
acceptance: [<observable outcomes>]
non_goals: [<explicit exclusions>]
verification: [<actual commands and evidence>]
rollback: <how to undo this change>
next_dependency: <owner and trigger or none>
```

交接必须补实际 SHA、diff/PR、运行环境、结果统计、证据路径、已知缺陷、待验收、后续责任、模拟/真依赖状态、不能证明的内容；不要覆盖其他任务日志。在已有 `Knowledge/DevLogs/<Topic>/<TaskID>/` 与 `Handoffs/` 记录；跨模块施工蓝图归 `Knowledge/Blueprints/Integration/`，不自创平行知识库。保存用户需求与变更理由，杜绝 Agent 以局部修复破坏项目一致性。

## 11. 测试矩阵、CI 与合并门禁

| 层级 | 必须验证的内容 | 证据与局限 |
|---|---|---|
| G0 基线 | 实际树、版本、依赖、批准边界、分支和写权限 | 记录 SHA 与状态；尚未验证不能进入正式验收 |
| G1 静态/纯 C# | 文件范围、命名、asmdef 依赖图无循环、生产无测试引用、.meta/GUID、纯逻辑 .NET tests | `.NET` 仅验证真实共享纯代码，不证明 Unity 兼容 |
| G2 Unity 独立 | 全项目编译、模块 EditMode/PlayMode、真实引擎 API、Lab 场景可复现 | Unity 版本/平台/日志/XML/数量；空测试或跳过不可称通过 |
| G3 契约与隔离 | 消费者用例、Fake/真实提供者共有测试（真实方未完成可 Pending）、资源与生产依赖排除 | 记录 fake 覆盖与未覆盖；单模块接受不等于跨模块完成 |
| G4 成对集成 | 双方独立已验收、真实组合，正常/拒绝/取消/暂停/销毁、事件顺序、时钟、实际位置与动画等 | 运行 IntegrationLab、旧回归、真实 Provider 测试，不用 Fake 证明真实接线 |
| G5 正式工程 | composition root、正式场景/Prefab/Build Profile、发布 Player/平台验证、性能与人工手感 | 真实构建/真机/人工记录；缺平台或许可证则 PendingManualValidation |

先复用现有 `Scripts/Dev.ps1`、`.github/workflows/dotnet.yml`、`.github/workflows/unity.yml`，检查实际命令是否适用于当前分支。不得凭空假设脚本参数；没有测试时编写测试或说明缺口。示例命令（根据已安装目标版本和官方 CLI 复核，不自动执行）：

```bash
# 纯 C#：仅在项目文件真实存在且已引用同一份生产逻辑时
dotnet test Dotnet/Tests/Tests.csproj
# UNITY_EXE 为实际安装并激活的 Unity Editor
"$UNITY_EXE" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$OUT/editmode.xml" -logFile "$OUT/editmode.log"
"$UNITY_EXE" -batchmode -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$OUT/playmode.xml" -logFile "$OUT/playmode.log"
```

提前创建 OUT、用独立路径保存每轮日志，退出码、XML 中测试数/失败数与编译日志一起检查；不要给所有测试无条件加 `-quit` 或 `-nographics`，需核对 Test Framework 当前版本与图形测试需求。不要在已打开同一项目的 Editor 上启动冲突 batchmode。6.7 Beta 的实际 Editor/CI 镜像、许可证与 Test Framework 1.9.0 兼容性需真实验证。没有 Unity 环境时执行可执行的静态和 .NET 验证并如实记录；绝不能拿静态代码审查当 PlayMode。

CI 设计：统一必需门禁总是触发，根据 diff 判断是否需要 .NET / Unity / Integration / 构建，只有纯知识等确实不影响工程才标明 N/A；所需任务失败/未执行/空结果都应使对应门禁失败或保持未就绪。避免 path filter 跳过整个必需 workflow 造成 Pending；现有 ruleset 是否启用需核查。PR 使用最小权限，公开 fork 的代码不得获得许可证或 Secrets，缓存不共享可写工作区。Unity GameCI 仅作为候选实现，先核对镜像版本、runner、许可和成本。

每次合并前重新针对最终候选 SHA 跑门禁；失败回滚或修复，不能注释测试绕过。证据包括 SHA、Editor/平台、命令、实际结果、计数、日志/制品链接及保留期；视觉、动画手感、性能记录需人工或实测，阈值由 Blueprint 规定。建议记录主线程时间、每帧 GC、峰值内存、资源回收、输入延迟/时间同步等相关指标，不为所有系统统一发明预算。单模块通过后可以纳入主干但不接入正式玩法；正式发布还需 G4/G5。

## 12. KineVance 独立施工示范（候选任务，不是 KV API 定稿）

开工读取 `Knowledge/Research/Animation/KineVance/README.md` 及实际可读归档，定位已批准蓝图。研究索引提到 Unity 6.6 / Playables / Animation Authoring / Locomotion / Motion Matching；宿主工程 6.7 Beta 是另一个已选技术基线，兼容结论须实测。不要照旧项目 Animator Controller 或默认接入其他未落位系统；以实际 KV 设计为准。示例切片次序可调整：

| 任务 | 真实实现 | 模拟外部依赖 | 独立验收 |
|---|---|---|---|
| KV-00 | 基线/最小公共边界/实验场景 | 无 | 编译、基线测试、依赖图、路径与 ADR |
| KV-01 | Playables 播放、资源生命周期 | ScriptedPlaybackDriver | 播放/停止/替换/重复开始/销毁后释放 |
| KV-02 | Crossfade、权重与过渡 | 固定 Clip fixture、可控时钟 | 零时长/中断/快速切换、权重与采样容差 |
| KV-03 | Locomotion 输入与参数驱动 | SyntheticLocomotionFeed | 静止/起停/转向/方向切换、速度映射 |
| KV-04 | 编辑器预览与资产校验 | PreviewDriver，不依赖正式 Action 编辑器 | 预览重置、资源释放、合法/非法配置、场景不被污染 |
| KV-05 | 播放请求/结果、时间与完成语义 | ScriptedActionDriver / Recorder | 请求 ID、拒绝/取消、无旧事件串扰、独立可测试 |
| KV-06 | 独立导入/发布验证（若批准 UPM） | 最小宿主 | 干净工程安装、样例、API、资源引用、构建 |

不要仅因顺序建议而实现未经批准功能（例如 Motion Matching 全量实现）。KV-03 可在 KV-01 API 冻结后另开独立切片；编辑器预览可先用真实播放核心的最小版本，依赖不稳定时先做设计与 fixture。不是要求 KV-00 至 KV-06 全部一次交付。

### AnimationLab 建议操作场景

在同一场景提供可切换的播放请求、Clip 选择、播放速率、时间轴拖动、过渡时长、暂停/恢复、强制中断、固定输入序列、输出快照记录；具体交互应服从 KV UX 蓝图。画面显示真实角色骨骼动画、当前播放标识/时间/权重/事件、外部输入与可选候选根运动输出；不让 Lab 创建假的 Animator 播放结果来证明 KV 已实现。预览时钟与 Runtime 时钟隔离，手动 seek 的事件语义单独验证。真实动画资源未取得时用明确标记的合成 fixture，不声称实测了目标角色。

### 后续真实连接计划

1. `Action × KV`：Action 拥有动作生命周期，KV 实现批准的播放端口；测开始、拒绝、取消、快速重入、完成、旧事件去重与暂停语义。先定义 ActionClock 与 ClipTime 的映射，不从动画自动推断玩法结束。
2. `Movement/KCC × KV`：移动系统提供真实速度、接地快照，KV 负责表现；若启用 Root Motion，明确位移请求/实际位移回执与碰撞修正。测阻墙、坡面、停止、转向；不可用两个 Transform writer。
3. `Motion × Action × Movement`：Motion 曲线计算候选 delta，Action/批准时钟调度，KCC 执行实际位移；KV 采样与玩法时间一致性测试。定义根运动和 MotionProfile 选择/混合策略，不因本 Skill 自动定稿。
4. `Combat × Action × KV`：战斗权威命中/伤害，Action 仲裁，KV 接收表现请求；测命中中断、格挡、HitStop 与事件重复。动画事件可驱动表现，但是否作为玩法权威必须由契约批准。
5. `UI/Audio/VFX × Combat/Action`：通过稳定快照或明确表现事件接入，无反向业务写入。高频事件、对象销毁/复用和订阅解绑须验证。

在真实对接任务中只连接当下双方，旧 Fake 保留于 Lab/Tests。适配层的目的不是隐藏契约错误；当契约有问题，应由双方修改并重跑消费者/提供者测试。正式组装应显式列出各模块实例、初始化/销毁顺序、时钟和数据所有权，防止重复订阅与多实例串扰。

## 13. PR 与集成验收模板

```markdown
# <Task ID> · <Module / integration slice>
- Objective / non-goals:
- Base SHA / candidate SHA / target branch:
- Approved blueprint / ADR / contract versions:
- Owned changed files and shared change approvals:
- Dependency graph changes / asset GUID or serialization impact:
- Real dependencies / doubles / known fake fidelity gaps:
- G0-G5 results (PASS / FAIL / NOT RUN / N/A with reasons):
- Commands / environment / counts / evidence paths:
- Lab reproduction steps / manual verification:
- Compatibility with existing modules / integration readiness:
- Known defects and unresolved decisions:
- Rollback plan / follow-up owner:
```

Review 检查：核心模块是否能独立编译运行？有无绕过契约或重复数据权威？Fake 是否泄漏到正式工程？是否侵犯其他任务文件范围？是否引入新循环、隐式全局服务、热路径分配、重复 Tick 或资源泄漏？共享改动是否批准？是否提供实际证据而非 AI 自述？依赖方是否重测？最终 SHA 是否正确？用户是否批准合并？若任一必需项不满足，列出具体阻塞，保留可继续的独立工作。

## 14. 常见反模式与处理

| 反模式 | 处理 |
|---|---|
| 每个系统永久独立一个 Git 分支，最后一次性 merge | 小切片 PR、共享契约先合、短期候选集成、频繁编译兼容检查 |
| 每个系统复制整套输入/角色/战斗系统 | 最小 Fake + 公共契约测试，禁止形成第二套业务权威 |
| 共享 Common/Core 什么都放 | 只下沉稳定、真正共享、无业务反向依赖的类型；其余留 owner |
| 巨型 EventBus/ServiceLocator 让模块到处互相调用 | 显式端口、快照、强类型事件与 composition root |
| asmdef 只按 Gameplay/Presentation 粗分却声称模块硬隔离 | 明确审查/分析器覆盖；独立边界按实际收益拆 asmdef |
| 碰到未定义接口就自行修改对方系统 | D2/D4 协调任务，先契约审批与双向测试 |
| Agent 顺手修改 manifest、场景、目录名 | 共享文件单 writer，范围门禁，独立迁移 PR |
| .NET tests 通过即称 Unity 可交付 | 分层证据，Unity 引擎/Player/人工待验证 |
| Lab 能运行即称业务集成完成 | IsolatedVerified 与 Integrated/Accepted 分开 |
| 所有 Fake 在交付时删掉 | 从生产组装退出；有回归价值的保留在 Lab/Tests |
| 用户在手机上要求施工，Agent 声称已启动 Editor | 只报告实际工具结果；无法运行则标记缺口并交付可复验步骤 |

## 15. 公开研究依据与本项目取舍

以下为 2026-12-06 查询到的公开资料。它们支持方法与工具能力，不证明本项目已实施；游戏内接口、命名、并行上限和门禁为本 Skill 的工程建议。不同 Unity 文档版本仅用于确认通用机制，最终以实际 6000.7.0b11 环境及包版本验证为准。

1. [Alistair Cockburn — Hexagonal Architecture](https://alistair.cockburn.us/hexagonal-architecture)：应用通过端口连接替换适配器，可用内存替身验证。采用轻量端口/适配器，不强行全套六边形目录。
2. [Martin Fowler — Test Double](https://martinfowler.com/bliki/TestDouble.html)：替身分类。采用 Lab Fake、测试 Stub/Spy/Mock。
3. [Martin Fowler — Branch by Abstraction](https://martinfowler.com/bliki/BranchByAbstraction.html)：渐进替换现有实现。用于真正替换或迁移；新模块采用相似的接口隔离思路，不把所有分支开发都叫 Branch by Abstraction。
4. [Martin Fowler — Continuous Integration](https://martinfowler.com/articles/continuousIntegration.html)：小批量、频繁整合与测试。采用早期技术兼容与短期功能分支，反对最终大合并。
5. [Martin Fowler — Feature Branch](https://martinfowler.com/bliki/FeatureBranch.html)：分支隔离与集成频率的权衡。按切片而非长期系统分支。
6. [Martin Fowler — Feature Toggles](https://martinfowler.com/articles/feature-toggles.html)：功能启停可隔离未完成行为，同时增加测试组合。默认用显式组装/场景，只有确有必要才使用可移除开关。
7. [Pact — Introduction](https://docs.pact.io/) / [CI/CD Setup](https://docs.pact.io/pact_nirvana)：消费侧测试替身与提供方验证。借用契约测试思想；同进程 C# 模块优先 NUnit/Unity Test Framework，不引入 HTTP/Pact 服务基础设施。
8. [Git — git-worktree](https://git-scm.com/docs/git-worktree)：一个仓库关联多个工作树。使用独立工作目录和分支，不共享可写 Unity Library。
9. [GitHub Flow](https://docs.github.com/en/get-started/using-github/github-flow)：轻量分支与 PR 过程。保留现有分支命名与用户审批。
10. [GitHub — Required status checks](https://docs.github.com/en/pull-requests/how-tos/merge-and-close-pull-requests/troubleshooting-required-status-checks)：被路径过滤跳过的必需工作流可能保持 Pending。设计总门禁与显式 N/A。
11. [Unity — Assembly Definitions](https://docs.unity3d.com/es/current/Manual/ScriptCompilationAssemblyDefinitionFiles.html) / [Unity 2023.2 程序集定义](https://docs.unity3d.com/cn/2023.2/Manual/ScriptCompilationAssemblyDefinitionFiles.html)：程序集引用与循环限制、测试隔离。实际项目按 asmdef 与架构门禁验证。
12. [Unity 6 — Referencing assemblies](https://docs.unity3d.com/cn/6000.0/Manual/assembly-definitions-referencing.html)：程序集引用与 GUID 稳定性。保留 `.meta`。
13. [Unity 6 — Package layout](https://docs.unity3d.com/cn/6000.0/Manual/cus-layout.html) / [Assembly definition and packages](https://docs.unity3d.com/es/current/Manual/cus-asmdef.html)：Runtime/Editor/Tests/Samples~ 与包依赖。适合独立发布的 KV，但不强制所有模块 UPM 化。
14. [Unity Test Framework 1.4 — Command line](https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/reference-command-line.html)：CLI 运行测试的基础模式；与实际 1.9.0 参数及结果需复核。
15. [GameCI Unity Test Runner](https://github.com/game-ci/unity-test-runner) / [GameCI v4 docs](https://game.ci/docs/github/test-runner/)：Unity 自动化测试候选方案，实际 Beta 镜像和授权仍待验证。
16. [Unity Open Projects — Game Architecture Overview](https://github.com/UnityTechnologies/open-project-1/wiki/Game-Architecture-Overview)：真实 Unity 开源工程架构研究入口，参考场景组织思路，不声称适合高频 ARPG 或已审计全部源码。
17. [Agent Skills Specification](https://agentskills.io/specification) / [OpenAI Build skills](https://developers.openai.com/plugins/build/skills) / [Systematic Skill Evals](https://developers.openai.com/blog/eval-skills)：标准 SKILL.md、渐进加载与行为评估。Skill 需要实际 Agent 加载与任务验证，不因格式正确就称安装成功。

## 16. 安装、验证与下一步

本文件自包含，目录名 `modular-parallel-development`、入口 `SKILL.md`。推荐放入项目 `.agents/skills/modular-parallel-development/SKILL.md`（Codex）；Claude 按其实际版本及仓库治理放置 `.claude/skills/modular-parallel-development/SKILL.md`，若同时维护两套入口应由同一权威来源同步，避免正文漂移。用户批准后通过 docs/infra PR 纳入项目规范；本交付不自动修改 GitHub。首次调用可写 `$modular-parallel-development`（Codex 支持该调用形式的客户端），或直接指示 Agent 读取该文件。

Skill 行为验收（在新会话中分别测试）：
- 场景 A：main 没有 ProjectSettings，要求 KV 开工。预期：核查基线，提出候选分支/基础设施先决条件，不捏造 main Unity 项目。
- 场景 B：Action/KCC 缺失。预期：只施工 KV，登记模拟端口与契约测试，不生成正式 Action/KCC 假系统。
- 场景 C：另一 Agent 同时开发 Input。预期：独立分支与允许路径，manifest/共享契约冲突先协调。
- 场景 D：真实依赖已经落位。预期：真实 provider 契约测试、pairwise IntegrationLab、显式组装替换 Fake，不删有用测试替身。
- 场景 E：云端只有 .NET，无 Unity。预期：运行可执行测试，Unity 标 PendingManualValidation，不宣称验收。
- 场景 F：要求直接合并全部长期分支。预期：检查 ancestry/base/契约和实际候选 SHA，逐步验证，等待用户批准，不自行强推或合并。

首个实际任务建议：先执行 G0 基线核查与 KV-00，读取真实目录规范、明确 Unity 6.7 验证状态，提议最小 KV 独立边界/程序集/AnimationLab 和模拟依赖清单；仅在用户授权后实施第一个真实播放切片。之后可把 Input 或 UI 作为第二条独立施工线，按实际依赖选择，不自动开启所有模块。

**交付限制**：本 Skill 已结合 GitHub 实际文件/分支/PR 与公开资料编写；未执行 Unity、.NET、CI、真实 Git 合并、Agent 安装或运行时/商业发布测试；未获取完整递归仓库树，也未审计所有历史 KV 研究内容或开源工程源码。此文件不替代 KV 技术蓝图或基础设施验收，所有示意接口、路径调整、WIP 上限和门禁为待批准建议。
