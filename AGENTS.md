# 3D ARPG Template 工程入口

遵循 [Docs 工程知识库](Docs/README.md) 与 [双 AI 协作协议](Docs/Collaboration.md)。开始前读取 [任务索引](Docs/Tasks/README.md) 和 [开发状态](Docs/Status.md)。
## Project knowledge and directory governance

Before changing files, read `Docs/INDEX.md`, the relevant approved blueprint/contract and `Docs/Standards/DirectoryAndNamingStandard.md`. Verify existing implementation before adding or relocating code. Use the `unity-directory-governance` skill for directory, naming, asset or metadata work. If skill discovery is unavailable, explicitly read the corresponding full `.agents/skills/unity-directory-governance/SKILL.md` or `.claude/skills/unity-directory-governance/SKILL.md` and the shared workflow.

Knowledge First → Code Second → Implementation Third. A Proposed document does not authorize implementation or migration. Never rewrite approved architecture to match unapproved code. Report knowledge drift, real verification evidence and blockers. Do not copy credentials or licenses into the repository. Keep unrelated changes out of the PR.

Unity 工程以 [ADR 002](Docs/ADR/002-unity-6-7.md) 批准的 Unity 6.7 与 `ProjectSettings/ProjectVersion.txt` 锁定版本为准。无需兼容 Unity 6.0。
