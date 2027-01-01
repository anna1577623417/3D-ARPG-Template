# verify-arpg 实证操作卡

状态为 Draft。Codex 与 Claude 可从同一份仓库文件运行。沿用 pstack 的可独立验证单元与复现方法，尚未安装为自动发现的项目 Skill。

## 启动与环境检查

在可信的工程仓库根目录使用 Linux、Bash、Git、GNU timeout、tar、Python 3.10+、项目锁定 SDK 和已授权的 Unity。先关闭其他占用此账号或缓存的 Unity 实例。确认临时盘有空间，确认 ProjectVersion、global.json、SC_AnimationLab.unity、两份旧 SO 和 ANIM_MarkerRise.anim 存在。先执行 Unity CLI 的许可检查或在本机 Hub 确认个人授权，禁止把账号材料写入报告。

```bash
base=7fe2936261d2579fd385d0b2602628ab102c31c2
export UNITY_EDITOR=/absolute/path/to/Unity
git cat-file -e "$base:Assets/Arpg/Sandbox/AnimationLab/SC_AnimationLab.unity"
git show "$base:ProjectSettings/ProjectVersion.txt"
"$UNITY_EDITOR" -version
dotnet --version
df -h "${TMPDIR:-/tmp}"
out="$(mktemp -d)/evidence"
bash Scripts/run-cmvp.sh "$base" "$out"
python3 Scripts/verify_cmvp.py "$out" --sha "$base" --contract Scripts/CmvpBaseline.json
python3 Scripts/test_verify_cmvp.py "$out" --sha "$base" --contract Scripts/CmvpBaseline.json
python3 Scripts/check_cmvp_scope.py Docs/Testing/CmvpPhaseA "$out" --sha "$base"
python3 Scripts/test_check_cmvp_scope.py Docs/Testing/CmvpPhaseA "$out" --sha "$base"
```

首行是本次核对的源版本。其他 SHA 可用 runner 独立跑，但本次登记只适用于给定基线。输出目录必须不存在。离线已缓存依赖时可设置 CMVP_NUGET_SOURCE 为本机已还原的 NuGet 目录。使用锁文件还原，NuGetAudit 关闭，本次没有审查包漏洞。按需授权网络及 .NET 测试宿主本地套接字。Unity 测试模式由命令行显式指定，每次最长 360 秒。不在已有工程执行导入。

## 驱动与观察

| 功能 | 入口与刺激 | 正证据 | 不能推断 |
|---|---|---|---|
| AD 编辑保存 | 在 PlayMode 核对 ActionDefinition_WhenSavedAndReloaded | 现有 ActionClipDefinition 裁剪、速率和标记 | 双 AD 保存、锁图标、Undo 仍需实际编辑器 |
| KV 播放 | 打开 AnimationLab，绑定运行演示，推进移动、动作、恢复 | Route.xml 三个具名用例，包含 LabRuntimeBinding | 已授权目标模型观感 |
| 窗口与接续 | 临时夹具运行 A，按 0.60、0.70、0.80 三次独立试验 | 前两次接受并由夹具取消 A、启动 B，最后一次禁止启动 B | 真实用户输入、CFG、原子 Replace |
| 层与恢复 | CharacterPreview_UpperBodyLeavesGaitUnchanged 等，动作取消后检查最近解析的移动 | PlayMode.xml 及 Route.xml | 收拳时序及视觉评价 |
| 资源生命周期 | 交替开关采集，反复启动、取消、完成，旧 ID 再操作 | Scaffold.xml、Trace.csv、Profile.csv | Player、真实长局稳定性 |

## 证据与清理

成功必须有新 status.tsv、manifest.json、四个 NUnit XML、TRX、两张 CSV、明确 SHA 和正确用例集合。失败先读非零步骤对应的 .log、.editor.log 和 XML，禁止把不同运行拼接成通过。--record 只用于首轮收集，已有清单会拒绝覆盖。复核只读运行，不通过改合同、遗漏用例或改事件端点消除失败。每次运行保留独立目录。脚手架源仅放在 Scripts，在普通测试完成后才复制到临时 PlayMode 测试程序集。退出时删除自建临时副本并保留证据，不杀用户进程，不清理工程 Library。外部工具、许可证和 NuGet 全局缓存由宿主管理。

核对已归档材料时，把 Evidence.zip 解压到新目录，并把 out 指向其中的 run。无需重新打开 Unity。校验器比对调用者信任的合同、用例和报告，不提供远程签名或运行者身份证明。换 SHA、替换 Provider、改验收项或改变资源后，旧结论都须重新核查。

## P01 增量复验 · 无视频

[开发记录](../../DevLogs/CMVP-P01.md) 对应的 P01Evidence.zip 独立于初次 Evidence.zip。以下命令只读验证公开证据，无需模型和 Unity。使用可信分支中的脚本与合同。

```bash
set -e
base=7fe2936261d2579fd385d0b2602628ab102c31c2
proof=$(mktemp -d)
unzip -q Docs/Testing/CmvpPhaseA/P01Evidence.zip -d "$proof"
(cd "$proof" && sha256sum -c SHA256SUMS)
sha256sum -c "$proof/checks/tool-sha256.txt"
python3 -B Scripts/verify_cmvp.py "$proof/run" --sha "$base" --contract Scripts/CmvpBaseline.json --require-breakdown
python3 -B Scripts/test_verify_cmvp.py "$proof/run" --sha "$base" --contract Scripts/CmvpBaseline.json
python3 -B Scripts/check_cmvp_scope.py Docs/Testing/CmvpPhaseA "$proof/run" --sha "$base"
python3 -B Scripts/test_check_cmvp_scope.py Docs/Testing/CmvpPhaseA "$proof/run" --sha "$base"
python3 -B Scripts/verify_cmvp_starter.py "$proof/starter" --sha "$base"
python3 -B Scripts/test_verify_cmvp_starter.py "$proof/starter"
python3 -B Scripts/test_pose_continuity.py
```

需要独立重跑 Starter 时，使用有权使用的本地 Armature.fbx、core_main_run_F_01.fbx、core_main_run_R_01.fbx 和 ANIM_UalPunchJab.anim、ANIM_UalPunchCross.anim，保留原 meta。核对包中 starter/inputs.sha256 与 inputs.guid。资产版本或导入参数改变后应另立样本，不能套用这条 0.8 秒跑步周期的阈值。单人串行使用 Editor。以下两个目录分别指定前三个 FBX 和后两个动画的直接父目录。

```bash
export UNITY_EDITOR=/absolute/path/to/Unity
export CMVP_STARTER_DIR=/private/KvLocalHumanoid
export CMVP_PUNCH_DIR=/private/Animations
work=$(mktemp -d)
TMPDIR="$work" bash Scripts/run-cmvp-starter.sh "$base" "$work/evidence"
python3 -B Scripts/test_verify_cmvp_starter.py "$work/evidence"
```

已有相同路线的 18 列历史 CSV 时，可给 verify_cmvp_starter.py 追加 `--previous-trace /private/frames.csv` 核对所有行。历史 HUD 可另用 `python3 -B Scripts/check_pose_continuity.py 已有文件.mp4` 只读分析，需 ffmpeg、ffprobe，限定 864×1536、30 fps、原速 219 帧接慢速 438 帧，固定上方人物区域。无输入时跳过历史片对照，不影响 Starter 采样。
