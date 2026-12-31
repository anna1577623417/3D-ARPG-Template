# Code Blueprint Index

这是 C# 施工蓝图的独立入口。当前仅交付治理提案与模板，尚未生成或批准各系统正式蓝图。

模板：[CodeBlueprint](../../Templates/CodeBlueprint.md)。目标结构：[知识目录树](../../KnowledgeDirectoryTree.md)；[Unity工程目录](../../Standards/UnityProjectDirectoryTree.md)。

| 模块 | 候选首份蓝图 | 状态 |
|---|---|---|
| Foundation / Contracts | FoundationBoundaries.md | NotStarted |
| Input | IntentPipeline.md | NotStarted |
| Animation | KVPlayback.md | NotStarted |
| StateMachine / Tags | StateTransition.md / GameplayTags.md | NotStarted |
| Action / Ability | ActionLifecycle.md / SkillRoutes.md | NotStarted |
| Motion / Movement | MotionProfile.md / CharacterMotor.md | NotStarted |
| Character | CharacterComposition.md | NotStarted |
| Combat / EnemyAI | ContactAndResolution.md / EnemyDecision.md | NotStarted |
| Camera | CameraDirector.md | NotStarted |
| UI / Audio / VFX | 分模块建立 | NotStarted |
| Integration | SandboxComposition.md | NotStarted |

候选标题不是实际文件；在批准蓝图后再创建相应模块目录。Authoring 交互设计位于 `Docs/Blueprints/Authoring`，相关 C# 类型和执行契约通过链接回本目录模块蓝图。

Unity 工程以 [ADR 002](../../ADR/002-unity-6-7.md) 批准的 Unity 6.7 与 `ProjectSettings/ProjectVersion.txt` 锁定版本为准。无需兼容 Unity 6.0。

## KV 角色入口与移动主路线 · Proposed

[任务与决议来源](../../Tasks/KV-Architecture-Roadmap.md) · [01～10 功能地图、角色时钟及验收](../../Testing/KvRouteEntry/README.md)。复用现有角色入口，未批准新的公共契约。

[11～20 平地移动与方向切换](../../Testing/KvStrideRoute/README.md) · AnimationLab 内部实现，尚未迁入正式角色。
