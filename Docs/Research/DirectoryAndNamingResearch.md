# Unity ARPG 目录与资源命名管理研究

- 日期：2026-12-03
- 状态：研究结论与拟议规范（待批准）
- 适用：Unity 6 系列重制工程、GitHub、Codex / Claude Code、云端 CI；不代表已经迁移旧仓库。

## 1. 研究目标和项目依据

目标不是让目录看起来整齐，而是让文件有唯一归属、资源可追踪、AI 可定位、并行开发可隔离、构建可复现、模板可分发。目录是所有权与生命周期的表达；命名是检索和沟通的接口；程序集才是编译依赖的边界。三者不能混为一谈。

项目依据来自此前重制讨论及旧工程复盘：输入语义与 Intent、Action/FSM/Tag、Skill Route、KV/Playables、MotionProfile、KCC、Contact/Combat Resolution、敌人决策、Camera、UI、Audio、VFX，以及 ADTL/CFG/动画过渡编辑、Preview、Debug、Validation。旧仓库复盘 `00_总索引_输入到动作播放与战斗结算.md`、`09_编辑器数据配置_测试与集成.md` 和 `ARPG_FSM_旧项目复盘与从零重建参考_v0.1.md` 对应旧提交 f8f8a0693d9ab066f2dab88c8fc5316277f79d67 的静态分析；不是新版代码事实。当前只复核了相关检索片段和历史设计记录，没有全量重读所有长会话或重新审计源码。目录和候选类型名以下均为新方案，不自动宣称已批准。

## 2. 外部研究与取舍

| 研究对象 | 可借鉴的机制 | 本项目取舍 |
|---|---|---|
| Unity 项目组织指南 [1] | 一致的目录、命名、第三方隔离、元数据及模板化创建 | 自有框架放在单一 `Assets/ARPG` 根目录；保留第三方要求的特殊位置 |
| Unity UPM 布局 [2] | Runtime、Editor、Tests、Samples 等边界，独立包可分发 | 先采用 Assets 下的模块化布局；稳定后按真实发布边界提取 UPM，而非每个目录一个包 |
| Unity asmdef [3] | 子目录默认继承程序集；禁止循环依赖；Editor 平台过滤 | 少量粗粒度程序集起步，依编译和职责需要再拆；单靠 Editor 目录名并不够 |
| Unity 资产 metadata [4] | GUID、导入设置与文件绑定 | 移动/改名保留 `.meta`，任何批量迁移都要验证引用 |
| C# 命名规则 [5][6] | PascalCase 类型及公共成员，camelCase 局部，命名空间反映逻辑边界 | 类型与文件一一对应为默认，命名空间映射模块，不要求镜像每个物理子目录 |
| SO [7] | 共享配置数据、资产持久化与运行时状态不同 | 类型定义属于 Code，实例属于 Content；每角色运行状态不直接写入共享资产 |
| Addressables [8] | 地址、标签、组与物理路径/打包策略区分 | 初期直接引用优先，确有异步加载和内容分发需求再引入；地址不以路径为权威 |
| 社区 Unity Style Guide [9] | 一致、短目录、可辨认的资源名 | 采用有限前缀词典而不是无限编码；这不是 Unity 强制格式 |
| Codex、Claude Skills [10][11][12] | 仓库内持久规则、按需加载操作程序 | 两个适配入口读取同一个权威规范，防止规则漂移；CI 独立执行检查 |

### 2.1 三种常见组织方式

- 按资源类型：`Scripts/Prefabs/Materials/Textures`。易于按类型批量处理，但一个攻击功能会横跨许多根目录，AI 检索和删除不易判断归属。
- 按功能：`Combat/{Scripts,Configs,Prefabs}`。功能整体搬迁便利，但编辑器、共享资源及公共测试可能混入业务区，需明确编译边界。
- 按角色或内容包：`Characters/Knight/{Animations,Models,Configs}`。适合美术和角色变体，但共用战斗规则不该重复实现。

本项目采用混合方式：代码按模块 + 编译层，内容按所有权（公共系统/角色/共享美术/场景），实验独立。所有权优先于文件扩展名。同一个 SO 只有一个权威实例，不为适应目录树复制资产。共享定义与角色专属定义不混放。

### 2.2 文件名与业务身份不是同一件事

文件名为人类检索而生；GUID 是 Unity 内部资源引用的重要标识；序列化类型/字段名是数据兼容性的一部分；业务 ID 用于语义查找、保存或外部契约；Addressables address 是可选加载键；Inspector 展示名可本地化。不要把这六个概念绑定成一条字符串。

示例：`SO_ActionData_Knight_LightAttack01.asset` 可在不破坏 GUID 的情况下搬迁；`action.knight.light_attack_01` 是候选业务 ID，不能因为改文件名自动修改；显示名可叫“骑士·轻攻击一段”。不为所有资产重复建立手写业务 ID；只有需要稳定寻址的定义才分配。组/标签不应被目录结构强制推导。

### 2.3 Unity 特殊目录与工程风险

- `Editor` 影响默认编译；当父级存在 asmdef 时，必须另设 Editor-only 程序集或其他明确隔离方案。
- `Resources` 与 `StreamingAssets` 有特定构建/加载含义，不能将其作为普通资源仓库。插件和 Addressables 也应尊重工具管理路径。
- `Library`、`Temp`、`Logs`、`obj` 是可重建产物，不能作为知识库或提交对象。`Assets`、`Packages`、`ProjectSettings` 和应有的 `.meta` 需纳入版本控制；本机偏好、密钥、许可证不提交。配置 Force Text 和 Visible Meta Files（以目标 Unity 版本实测为准）。
- `MonoBehaviour`/`ScriptableObject` 脚本改名时必须检查类型、文件、引用；序列化字段迁移可视情况使用 `FormerlySerializedAs`，类型/程序集迁移考虑 `MovedFrom` 或明确的数据迁移方案，不能假设加属性就保证成功。特别检查 SerializeReference、Prefab override、Missing Script。
- Windows/Linux 大小写差异和 Git case-only rename 可导致云端失败；使用临时中间名完成大小写调整，检查大小写折叠冲突。
- 二进制美术素材按实际仓库政策用 Git LFS，并确保 CI 拉取真实内容；不要把 LFS pointer 当素材。场景、Prefab 和 SO 避免多人同时改写；Unity YAML 合并需要实测，不直接盲合。

## 3. 管理方法：所有权、索引、门禁

任何新文件先回答四个问题：它是什么、由谁负责、谁消费它、生命周期是什么。以此路由到已有目录。仅在职责确实形成时增加目录；不要预先造无内容的目录，也不为单个类拆出多余文件夹。路径建议控制在 6–8 级以内（从 Assets 起的软目标）；Windows 路径预算需按真实 checkout 路径验证。

任何结构变动先做 inventory → 计划 → 最小改动 → 引用验证 → 编译测试 → 更新索引与交接。AI 不得因审美批量移动其他模块。目录规划不等于资产迁移许可；重制新建与旧工程迁移分两条路径。

双 AI 不靠记忆保证一致性：`AGENTS.md` / `CLAUDE.md` 提示必读规范，Skill 执行重复流程，CI 强制客观规则，人工批准结构变更。对历史文件先生成基线，只在新增/修改时执行命名门禁，旧债列出，不将无关改名混入功能 PR。新工程从零启用严格门禁。

## 4. 研究结论与待验证事项

采用 `Docs/Blueprints/Code` 作为正式 C# 施工蓝图入口；`Assets/ARPG/Code` 是实际源码工作区；`Content` 是正式资源实例区；`Sandbox` 只做实验；工程根目录 Docs 不参与 Unity 导入。详见配套目录树与治理规范。

仍需验证：正式 Unity 版本（6000.0.62f1 与 6000.7.0b11 尚未统一）、云端 Skill 自动发现、初始 asmdef 依赖、SO schema 与序列化兼容、第三方包路径、资源加载方案及 CI 性能。本次没有运行 Unity、修改仓库或验证目录迁移，命名策略是项目级约定而非行业统一要求。

## 5. 参考来源（检索于 2026-12-03）

1. Unity 官方：[Best practices for organizing your Unity project](https://unity.com/how-to/organizing-your-project)
2. Unity 官方：[Package layout](https://docs.unity.com/en-us/engine/6000.0/manual/packages-list/cus-pkg-development/cus-layout)
3. Unity 官方：[Assembly Definitions](https://docs.unity3d.com/6000.0/Documentation/Manual/ScriptCompilationAssemblyDefinitionFiles.html)
4. Unity 官方：[Asset metadata](https://docs.unity.com/en-us/engine/6000.3/manual/assets-and-media/import-assets/asset-metadata)；[AssetDatabase.MoveAsset](https://docs.unity3d.com/cn/2022.3/ScriptReference/AssetDatabase.MoveAsset.html)
5. Microsoft：[C# identifier names](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/identifier-names)
6. Microsoft：[Namespaces](https://learn.microsoft.com/en-us/dotnet/csharp/programming-guide/namespaces/)
7. Unity 官方：[ScriptableObject](https://docs.unity3d.com/6000.1/Documentation/Manual/class-ScriptableObject.html)
8. Unity 官方：[Addressables overview](https://docs.unity.cn/Packages/com.unity.addressables%402.7/manual/AddressableAssetsOverview.html)；[Groups](https://docs.unity.cn/Packages/com.unity.addressables%402.7/manual/Groups.html)
9. 社区：[stillwwater/UnityStyleGuide](https://github.com/stillwwater/UnityStyleGuide)（非强制规范）
10. OpenAI：[Custom instructions with AGENTS.md](https://learn.chatgpt.com/docs/agent-configuration/agents-md)
11. OpenAI：[Build skills](https://learn.chatgpt.com/docs/build-skills)
12. Anthropic：[Extend Claude with skills](https://code.claude.com/docs/en/skills)
