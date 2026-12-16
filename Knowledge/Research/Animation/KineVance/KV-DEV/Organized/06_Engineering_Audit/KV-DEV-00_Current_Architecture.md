# KV-DEV-00 · 角色运动与动作接管的实际边界

**F00 只读审计，2026-12-16，Codex。** 可以复用图、动作时钟、采样和姿态交接。尚缺的第一条生产链路是从实际运动反馈到角色表现入口。遮罩动作仍允许提交底层移动。若角色全身攻击期间被墙挡住，当前播放器只能记住攻击前最后一次成功提交的速度与相位。攻击结束时能自动回到这张快照，却没有能力自行判断该站住、刹车或转身。这个差距直接决定了下一阶段应先记录运动事实。

## 证据快照

| 证据 | 位置与结果 |
|---|---|
| SOURCE · 工程 | Linux，`/workspace/live-regression-handoff`，`git status --short --branch` 仅显示跟踪同名远端的 `experiment/locomotion-transition-routes`，`git rev-parse HEAD` 为 `cf5957a71827815a53a611934d13d6d4bd525515`。ProjectSettings/ProjectVersion.txt 第 1–2 行锁定 6000.7.0b11，9a8d8be46479。 |
| SOURCE · 文档基线 | `/workspace/kvnotes` 从 `origin/main` 的 `bc39889b5e898a4b29ac443392e8d474a5f25d40` 建立。两基线之间仅多出 LocomotionRouteTests.cs 及 meta、ClipPlaybackTests.cs 采集辅助改动、Docs/Testing/LocomotionRoutes/README.md。本文 Runtime 行号两边相同，路线测试限实验分支。 |
| USER · 范围 | 根 AGENTS.md 第 3–10 行、Docs/Tasks/README.md、Docs/Status.md、Docs/Collaboration.md、Docs/INDEX.md、Docs/Standards/DirectoryAndNamingStandard.md。Git 树无更近的 AGENTS。按本轮总控 Prompt §7 做审计。既有组件、候选命名和历史冻结均不授权写入 Runtime。 |
| MEASURED · 静态核对 | 用 `git ls-tree -r --name-only HEAD Assets`、`git show HEAD:路径`、`git grep -n` 检查受控文本，避免稀疏检出漏掉角色。工程含 12 个 asmdef、10 个 Runtime C# 文件。当前执行结果单列于[测试报告](Baseline_Test_Report.md)。 |

## 从调用方到画面

```text
SC_AnimationLab → AnimationLabDriver → CharacterPreview（试验宿主）
                                      ↓
PF_RobotExpressive → CharacterActionPlayer ──速度 + 外部相位──┐
                       ↓                                     │
                   ActionKineVanceBinding                    │
                   ├─ ActionClock（唯一动作进度）            │
                   ├─ ActionMarkerCursor → Marker → Finished │
                   └─ ActionClipTimeMap → 秒 ────────────────┤
                                                             ↓
旧 ActionClipDefinition → StartAction 参数副本          ClipPlayback
                                                             ↓
                                      1D Mixer / 交接 / 可选上身层
                                                             ↓
                                        独占 Animator 的手动图输出
```

图仅画角色路径，箭头表示数据传递。另有独立沙盒、低层绑定、MarkedClipPlayer 与 Editor 预览入口。后三者不能抢占已有角色图。Gameplay 提供 ActionClock 类型，Integration 持有实例。角色必须由外部调度推进，KV 无从 Animator 反推游戏动作进度的逻辑。

### 从制作到一次执行

1. `Assets/Arpg/Code/Runtime/Presentation/Animation/KV/ActionClipDefinition.cs:23–46` 定义一份一次性动作的 Clip、Duration、裁剪、Rate 与 Marker。取值方法拷贝数组。动作时间映射按速率面积累计。原资产名中的 Action 与新方案 Animation 不能直接互换。
2. `Assets/Arpg/Code/Runtime/Integration/Animation/CharacterActionPlayer.cs:130–167` 将定义展开给绑定，也保留直接 StartClip。已有动作时拒绝再次启动。遮罩动作须先有移动输入。绑定另有低层 Replace，不等于角色入口接受任意替换。
3. 同目录 `ActionKineVanceBinding.cs:43–101` 先准备映射与游标、检查 Animator，选已有、移动或新图，采样起点。再开始或替换时钟，重开游标并交付零点。直接 Timeline 预览不会经过这里。
4. `CharacterActionPlayer.cs:170–231` 按实例 ID 过滤，结束前发布最后一组 Marker。清理旧 ID 后派发 Finished，回调可启动下一招。仅仍空闲、组件仍活跃、历史移动有效时才退层或按缓存重采。完成与取消的过渡时长可不同。没有新的运动反馈时恢复的是旧输入。
5. `CharacterActionPlayer.cs:234–255`、`ActionKineVanceBinding.cs:143–159` 负责禁用时解绑、停止图、阻断过期动作。订阅者若能在 Marker 内取消或禁用角色，必须按代次验收余下事件与终态，不宜将整次调用当成不可中断事务。

## 旧研究、历史版本与当下

**HISTORICAL**。引用的旧树只用 Git 对象和提交元数据检查，未切换工程。

| 路线 | 核对依据 | 与现状的关系 |
|---|---|---|
| docs/kinevance-research-book | 远端 GitHub 提交 API 查到 `34971d30b4b18f55bcbd2ecb87c2680323b0250e` 的变更清单，含 Edited 阅读版和 01_Book；本地未持有该提交 | 当前 main 的实体是 Archive20261205 下的 P01 ZIP。不能把远端分支里的 Edited 路径当作 main 已有目录。 |
| infra/kv-migration-snapshot | `f4eb00aa24938217eabb4da9bb6644e06dc476fd:Docs/Testing/Migration/README.md:1–10` 记录工程 b7b8d0a 与知识快照 ff8f925 的分离恢复 | 旧文所说 main 只有文档已经过时。对该 SHA 和本轮 cf5957a 执行 `git diff --stat` 限定 Assets/Arpg/Code 为空，不能推及所有测试和资源。 |
| experiment/kv-evaluation | `3b8f4072620daafd08add8764f408b94b805b4e7` 是手机预览角度更改。与本轮 cf5957a 对比 Assets/Arpg/Code 也无变化 | 不能由图求值实验推断角色采样已合并，也不能从屏幕角度推断世界根旋转。 |
| 已合入检查点 | `Docs/Testing/KVCheckpoint/README.md:3–9,49`，本轮读取 P01 的 27 份章节索引并核查关键段落 | 顺序为增量整理、Locomotion、ACD 深化。历史 MOVE-76～80 涉及的优化仍暂停。 |

P01 位于 `Knowledge/Research/Animation/KineVance/Archive20261205/KineVance_Integrated_P01_Research_GitHubSafe.zip`，本次 SHA-256 为 `4764c6245a03c7a1a45e28a75c423fab440d9c27115178cf0a954b36c0115195`。书内编号按 01_Book 文件名前缀定位。01-03 第 36–40 行要求区分图所有者与借用方，现有底层播放器尚不支持任意外部图。02-04 第 41、52 行讨论不同 2D 算法与局部方向，实际公开角色入口只有标量。02-05 第 40、55 行要求在世界空间测量支撑脚，并警示接触与承重不同。03-03 第 63 行区分速率自变量，03-04 第 53、67 行讨论正速率积分，代码允许局部零速，因此逆查询会有多解。04-03 第 35 行提出独立 Marker 轨，现有两类游标仍有不同时间域。05-02 第 37–39 行的隔离预览和释放顺序已有对应实现。

## 如何复用

先按[能力清单](Capability_Inventory.md)划出实验和生产边界，再查[调用与权威](Dependency_and_Authority_Map.md)、[资产依赖](Asset_Migration_Inventory.md)和[风险](Risk_Register.md)。历史结果另见[实验索引](Historical_Experiments.md)。基线差距仅形成建议，任何更改重新申请对应范围。
