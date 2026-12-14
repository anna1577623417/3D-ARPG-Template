# KV 迁移恢复点 · 2026-12-14

GitHub 公开仓库的 main 在本次核对时只有知识库和 .gitignore。工程位于 #56 的 b7b8d0a25a0bc853441e382f9a95cd7f8e4dd9b8。迁移分支在该提交上补充工具、任务登记和清单。请保存 PR 对应的完整迁移提交 SHA。首次恢复在全新目录执行，要求 Git、Python 3.9+ 和自行保管的私有 ZIP。先关闭 Unity。

~~~bash
set -e
git clone --branch infra/kv-migration-snapshot https://github.com/anna1577623417/3D-ARPG-Template.git UnityProject
cd UnityProject
git worktree add --detach ../KnowledgeSnapshot ff8f9255550600b119d6cf04c9dd3f4cadb6b221
python3 Scripts/restore-kv.py --knowledge ../KnowledgeSnapshot --preview ../KV-Private-b7b8d0a.zip
python3 Scripts/validate-layout.py
git status --short
~~~

若分支删除，在完整克隆后用 git switch --detach 加已保存的迁移提交 SHA，再执行 worktree 步骤。工作树共用 .git，搬迁时重新克隆。缺少私有包可省略 --preview，仅核对公开部分。脚本用于本次快照，后续开发应在新的检出中复核基线。脚本逐文件检查清单，不排除额外文件。私有包只放在个人受控存储，保留异地加密副本，禁止提交公开仓库。

| 文件 | SHA-256 |
|---|---|
| KV-Private-b7b8d0a.zip | 447d77d211fade1952c8021884476509b9082d3441d979f91c5bea2e67a8186d |
| KV-Source-b7b8d0a.zip | 36a328df6aa94f0bbee06bab2bb6bada04895dd2f03a86decf397edd24473ae5 |

应急源码包由 #56 git archive 生成，含 Unity 工程、.NET、脚本、治理入口及 CI，不含 Git 历史、Docs、知识库、迁移工具或私有输入。仅应急时解压至空目录，校验私有包后在同一根目录解压，保留所有 .meta。

## 演练记录

从 GitHub 独立浅克隆两份指定版本，git fsck --full 均通过。工程跟踪 645 文件，其中 32 个 C# 文件。工程清单覆盖除本次更新的 Docs/Tasks/README.md 外的 644 文件。知识库清单覆盖 49 文件。私有还原 15 FBX、1 材质、1 贴图、1 Prefab、19 个 meta，合计 37。重复还原成功，故意修改目录 meta 时脚本拒绝覆盖，原修改保留。目录检查 135 项零违规。原共享仓库本地独有提交 be65a8f 与 origin/feature/action-kv-binding-lab 的文件树相同，未删除分支或改写历史。

## 新机器启动

Unity 6000.7.0b11 (9a8d8be46479)，.NET SDK 8.0.416。重新通过官方途径授权，不复制凭证、Library 或本机策略。先运行 dotnet test Dotnet/Tests，再按 Docs/Testing/ActionRecovery/README.md 复核增强测试。首次打开前在无既有 Assets/csc.rsp 时临时创建该文件，逐行写入以下内容，结束后仅移走自己生成的响应文件及其 meta。

~~~text
-define:KV_HUMANOID_PREVIEW
-define:KV_KNIGHT_PREVIEW
-define:KV_MOVE_PREVIEW
~~~

~~~bash
set -e
mkdir -p ../results
for suite in EditMode PlayMode
do
  "$UNITY_EDITOR" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform "$suite" -testResults "$PWD/../results/$suite.xml" -logFile "$PWD/../results/$suite.log"
done
~~~

UNITY_EDITOR 指向 Editor 可执行文件。检查 XML 失败、跳过和实际用例名称。#56 历史基线为 32 EditMode、104 PlayMode、20 .NET。本次仅做文件级恢复，未跑新机激活或编译。视频生成依赖的临时渲染环境需另行复核。旧环境仍有 TagManager 第 41 行和数据库警告。新机验收前保留旧环境。
