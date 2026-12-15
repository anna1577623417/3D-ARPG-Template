# KV-01 · 独立动画播放验证与交接

基于 `infra/unity-6-7@d838733dda28ff4109142ed3a6aee5175c1ac6c4`。初次运行 `79981fff9ddd3d435eb4099fa577174e0aebbc7d`，最终验证源码及资产 `862d3c1b8c1d2d8bd251a057808d38592b642b0d`。报告提交随后只追加证据。

[总规划](https://github.com/anna1577623417/3D-ARPG-Template/pull/6) · [首份代码施工蓝图](https://github.com/anna1577623417/3D-ARPG-Template/blob/docs/kinevance-development-plan/Knowledge/Blueprints/Code/Animation/KineVancePlayback.md)

## 施工范围

`Arpg.Presentation.Animation.ClipPlayback` 在专用 Animator 上使用自有 PlayableGraph。支持单 Clip、显式时间推进、整段替换、同 Clip 重播、终点保持及释放。AnimationLab 以真实播放绑定两份合成 Clip，按钮用于观察姿态与时间。全量回归也加载了实验场景并验证禁用与重新启用。

新文件仅在 KV Runtime、AnimationLab、动画 EditMode/PlayMode 与本报告。新场景、合成 Clip 及所有对应 .meta 由 Editor 创建。原有包、版本、场景注册、资源及基础设施实现在 Git 中保持原样。

## 验证记录

| 检查项 | 状态 | 证据 |
|---|---|---|
| 干净检出和真实 Unity 6.7 编译 | PASS | Linux Editor `6000.7.0b11 (9a8d8be46479)`。另开初始没有 Library 的独立检出，导入资产并编译程序集。可复核 [编辑器日志节选](Evidence/EditMode.log)。 |
| EditMode | PASS | 12 通过，0 失败、跳过。含动画参数约束和既有资源治理检查。[NUnit XML](Evidence/EditMode.xml) |
| PlayMode | PASS | 6 通过，0 失败、跳过。包括 5 项真实 KV 采样、替换、非法请求保留、退出释放及 Lab 加载。[NUnit XML](Evidence/PlayMode.xml) · [编辑器日志节选](Evidence/PlayMode.log) |
| .NET 回归 | PASS | SDK 8.0.416 锁定恢复与测试退出 0。3 项既有纯逻辑测试通过。[TRX](Evidence/Regression.trx) |
| 目录治理与程序集 | PASS | 56 个资产文件，0 违规。检查 Git 工作树和 8 个项目内 asmdef，引用可解析且无循环，生产 KV 无项目内引用。[静态日志](Evidence/Layout.log) |
| 共享配置 | PASS | 干净验证副本的 `git status --short` 无输出，`git diff --exit-code -- ProjectSettings Packages` 退出 0。 |
| Unity 独立 CI | BLOCKED | 沿用 INF 未验收的 Beta 云端镜像与独立许可状态。当前使用真实 Codex Cloud Editor。 |
| 本地角色和 GUI 操作 | PENDING MANUAL VALIDATION | Headless PlayMode 已加载实验场景；实际图形界面、目标角色或动画手感留待人工。 |
| 跨模块真实适配与打包 | N/A | 首切片仅验证独立动画播放。 |

[各阶段退出码与统计](Evidence/Status.log)。最终测试命令分别记录退出 0。外层批处理工具曾返回 1，随后独立读取最终检出状态及共享配置返回 0。

## 失败、修复及基线问题

- 首次 Editor 批处理因本机许可证不可用退出 198。经官方 CLI 授权并激活 Personal 后，真实 Editor 成功编译和生成资源。[生成日志节选](Evidence/Generate.log)
- 初次 EditMode 11/12，NUnit 判定空 Clip 未被拒绝。真实 Unity 新建空 Clip 可报告正时长，保留现有断言并补 `AnimationClip.empty` 判断。修复后重新从没有 Library 的目录运行测试。[首次失败 XML](Evidence/InitialEditMode.xml)
- 导入中仍报告原有 `ProjectSettings/TagManager.asset` 的 YAML 诊断。该文件不在本任务写入范围，候选和基础设施基线的文件一致。[日志节选](Evidence/EditMode.log)

## 复现

在锁定版本的已授权 Editor 环境中从本功能分支新检出，保留结果目录。未设置过滤器，Unity 两个测试模式各跑一次。

```bash
mkdir -p "$OUT"
python Scripts/validate-layout.py
dotnet restore Dotnet/Tests/Tests.csproj --locked-mode
dotnet test Dotnet/Tests/Tests.csproj --no-restore --logger trx --results-directory "$OUT"
"$UNITY_EXE" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$OUT/EditMode.xml" -logFile "$OUT/EditMode.log"
"$UNITY_EXE" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$OUT/PlayMode.xml" -logFile "$OUT/PlayMode.log"
```

在 GUI 中打开 `Assets/Arpg/Sandbox/AnimationLab/SC_AnimationLab.unity`，进入 Play 后分别尝试播放 Rise、Drop、Pause、Step、Stop，核对屏幕上的时间和局部 Y。两段合成曲线均为 1 秒，Rise 从 0 到 2 米，Drop 从 4 到 2 米。提交可视验收之前，下一切片可用相同的实验设置开发 A→B→C 多次中断的权重与姿态回归。由项目负责人决定接受状态和合并时机。
