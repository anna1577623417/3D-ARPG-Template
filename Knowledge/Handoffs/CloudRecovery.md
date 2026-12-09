---
id: KNOW-HANDOFF-CLOUD-RECOVERY
title: 从手机把当前研发候选交接到新环境
type: Handoff
topic: Infrastructure
status: VerifiedInPart
source_agent: Codex
created: 2026-12-09
updated: 2026-12-09
---

# 从手机把当前研发候选交接到新环境

截至此次演练，任务卡和 Unity 工程分布在两个候选分支上。手机交接时把下面两个固定入口一起发给接手者。前者解释哪些工作可以开始，后者提供源码、包锁、工程设置和实测证据。PR 更新后应重新记录各自的 SHA。

| 用途 | 固定入口 |
| --- | --- |
| ACTION-05 任务和资源要求 | [规划提交 a629165 的角色输入单](https://github.com/anna1577623417/3D-ARPG-Template/blob/a629165576d150a2fc1911ff72d6c1fa961c18f5/Knowledge/Tasks/Action/ActionKineVanceCharacterSlice.md) |
| Unity 工程与本次选定基线 | [21bd5cb 的源码](https://github.com/anna1577623417/3D-ARPG-Template/tree/21bd5cb39b2cc366682b39e0407ee62239dbeb8b) · [归档回归报告](https://github.com/anna1577623417/3D-ARPG-Template/blob/21bd5cb39b2cc366682b39e0407ee62239dbeb8b/Docs/Testing/LiveRegressionHandoff/README.md) |

## 手机提交资料

1. 在 GitHub 浏览器页打开资料所属系统的 Knowledge/Research 分区。查看该系统 README，选择原始资料子目录。尚待分类的资料可进入 [Knowledge/Inbox](https://github.com/anna1577623417/3D-ARPG-Template/tree/main/Knowledge/Inbox)。
2. 从已有分支创建资料任务分支，再点 **Add file → Upload files**。确认页面显示目标分支及原始资料路径。上传前核对公开范围、文件名与附件内容。
3. 提交后打开文件页，复制提交永久链接，并在 PR 中登记系统、批次和整理目标。已有整理版的系统沿用现有分区，追加新内容。手机页面按钮和账号权限仍待人工验收。

## 新环境只读恢复

以下命令在空的父目录执行，需要 Git 和可访问 GitHub 的网络。用了浅克隆，当前选定提交的文件可完整检出；追溯更早历史时可在对应目录运行 git fetch --unshallow。

```sh
git clone --depth 1 --single-branch --filter=blob:none --sparse --branch docs/kinevance-development-plan https://github.com/anna1577623417/3D-ARPG-Template.git KnowledgeCheckout
git -C KnowledgeCheckout sparse-checkout set Knowledge/Standards Knowledge/Tasks Knowledge/Blueprints
git -C KnowledgeCheckout rev-parse HEAD
git -C KnowledgeCheckout sparse-checkout add Knowledge/Handoffs

git clone --depth 1 --single-branch --branch test/live-regression-handoff https://github.com/anna1577623417/3D-ARPG-Template.git UnityCheckout
git -C UnityCheckout rev-parse HEAD
git -C UnityCheckout status --short
```

先核对两个输出 SHA 与上表一致。分支已前移而需要复现旧提交时，在相应干净检出目录运行 git fetch --depth 1 origin <完整SHA> 和 git switch --detach <完整SHA>，再核对 HEAD。用 git cat-file -e HEAD:路径 可区分「提交有文件但稀疏工作区未展开」和「提交本身没有该文件」。规划提交的树中没有 ProjectSettings/ProjectVersion.txt。Unity 检出的锁定版本为 6000.7.0b11。

## Windows 接管

在 Windows 的 Git 终端或 PowerShell 完成上述两次检出，打开 UnityCheckout。安装与 ProjectSettings/ProjectVersion.txt 一致的 Editor、global.json 对应的 .NET SDK，以及静态检查用的 Python 3。使用个人账号在官方客户端激活 Editor。下面命令从工程根目录的 PowerShell 运行，Unity 安装在自定义路径时，向 Dev.ps1 传入 -UnityPath。

```powershell
Get-Content ProjectSettings/ProjectVersion.txt
python Scripts/validate-layout.py
.\Scripts\Dev.ps1 -Action Init
.\Scripts\Dev.ps1 -Action Test
.\Scripts\Dev.ps1 -Action Open
```

Init 恢复锁定依赖并导入编译，Test 在本次创建的 Artifacts/local 子目录写入报告。复制控制台打印的 Test 报告目录，用以下命令与历史基线对照。通过后打开 SC_AnimationLab 进行画面与操作验收。正式角色接线仍需输入单中的 Prefab、Clip 和交接契约。

```powershell
python Scripts/audit-regression-reports.py Docs/Testing/LiveRegressionHandoff 'Artifacts/local/替换为本次Test目录名'
```

## 实测边界与下一批

Linux 云端通过两次独立 GitHub clone 验证以上 Git 路径。规划资料稀疏展开、源码检出、Git 连通性、目录治理和历史报告比对均 PASS，完整执行退出码 0。历史用例为 EditMode 31、PlayMode 28、.NET 20。本批 Unity 与 .NET 执行为 NOT RUN。Windows 本地导入、手机上传和视觉体验为 PENDING MANUAL VALIDATION。[实测输出与报告 SHA-256](CloudRecoveryDrill.txt)

下一批可独立验证新 AI 会话从知识索引找到共享规范和当前蓝图，分别记录 Codex 与 Claude 的实际发现结果。正式资料迁移继续按 KNOW-001 的公开范围与索引冲突审批推进。
