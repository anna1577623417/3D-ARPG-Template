# ADS 执行身份 · 复验手册

测试入口为 [CmvpIdentityTests](../../../Scripts/CmvpIdentityTests.cs)。先读[身份合同及旧代码调用顺序](IdentityReview.md)，再由[原始文字索引](IdentitySources.csv)定位 R39 第 147～149、309～336、750～760、1298～1321 行，R41 第 388、398～434、552 行。R39 的 JL-08、09、11 与 R41 的 AC41-06 是需求线索，不授予正式迁移权限。

## 如何判定一个请求属于谁

| 情形 | 使用哪个入口 | 应观察什么 |
|---|---|---|
| A、B 共用 Clip，同时首次启动 | 分别在角色入口调用 StartClip | 允许两个本地序号都为 1。推进或取消 A 时 B 的时钟与节点高度不变 |
| 同一绑定器禁用后再启用 | 角色入口 Advance 和 Cancel | 新序号递增，旧编号不能推进或取消后继。退出通知不重复，图在下一帧回收 |
| 销毁旧对象，重新创建绑定器 | 把旧编号故意投递到新对象 | 此处是风险复现。若旧编号能推动新动作 0.25 秒并将其取消，说明路由层不能只凭编号 |
| 运行中提供空片段或零时长 | 直接使用绑定器 StartOrReplace | 请求被拒，旧时钟仍在 0.25 秒、节点高度 0.5、绑定和图数量不变，随后仍能收到 half |
| 同步标记回调 | 在 0.75 秒跨过 0.5 和 0.6 两个标记 | 第一个回调里嵌套推进被拒，取消后开始第二个动作，原批次余项不能交付，新动作时间为零 |
| 同步完成回调 | 开启 0.1 秒进入过渡，在 Finished 内立即启动下一次 | half、end、Completed 依序到达。旧清理不得关闭新输出。迟到的旧取消和推进均被拒绝 |

实际对象是临时 Animator、Marker 子节点和仓库的 ANIM_MarkerRise.anim。位置用于判断真实 KV 输出，不能替代 Starter 肢体观感。无对象池、正式代际路由或跨资源事务。销毁重建演示的是错误投递的后果，未声称已发现生产环境存在这条错误路由。危险样本的断言用于固定旧版本行为。正式路由落地时保留底层对照，并增加上层必须拒绝的独立验收。

## 单写与重入

调用者每步只交给 CharacterActionPlayer 一次 delta。绑定器先让 ActionClock.TryAdvance 推进，再用当前进度采样 KV。回调不能重新推进同一执行。直接调用绑定器是独立用例，不与角色入口共管同一执行。禁止以图仍绑定、混合尚未结束、动画末帧为动作时间依据。

下一阶段候选请求校验顺序为角色身份、对象代际、执行序号、允许的状态。任一处失配就停止，不能先写时钟或清理图。代际必须由能观察到对象复用的角色管理方持有。单纯把计数器放进每次重建的组件会重现这次碰撞。具体数据布局和生命周期仍待评审。

## 可重跑实验

使用工具所在分支，要求 Git 中存在被测提交，已授权 Unity 6000.7.0b11、.NET SDK 8.0.416、Bash、Python 3 及足够的临时空间。设置 UNITY_EDITOR 为编辑器完整路径，OUT 为尚不存在的输出目录。脚手架检查归档对象，在只用于测试的导出目录中注入测试并自动清理，不修改正式工程。

```bash
sha=7fe2936261d2579fd385d0b2602628ab102c31c2
CMVP_FIT=1 CMVP_IDENTITY=1 bash Scripts/run-cmvp.sh "$sha" "$OUT"
python3 -B Scripts/check_cmvp_identity.py "$OUT" "$sha"
python3 -B Scripts/test_cmvp_identity.py "$OUT"
python3 -B Scripts/check_cmvp_fit.py "$sha" --reports "$OUT" --ranges
```

先全量运行主线，再运行脚手架、Fit 和执行身份探针。只有设置 CMVP_IDENTITY=1 才执行以下故障注入。仅在导出副本 CharacterActionPlayer.Finish 中撤掉 retainPose 分支的活动所有者检查，运行一次完成回调。只接受 OwnerFault.xml 中该项的 lost-successor-output 断言及 Unity 退出码 2。任意其他失败、空 XML 或超时都不能算检出。随后还原文件，逐字节对照 Git 原件，再跑整套身份探针。同一套测试不得重复计为新增功能。

解压证据包到 OUT 后可直接运行后三条命令，无需运行 Editor。另在 OUT 内执行 `sha256sum -c SHA256SUMS`，在对应版本仓库根目录执行 `sha256sum -c "$OUT/scripts.sha256"`。公开报告已替换主机名与本地路径，manifest 对应公开文件，raw-sha256.json 用于追溯脱敏前摘要。

## 导入诊断

主线与上批编译日志均有 TagManager.asset 第 41 行解析诊断。隔离实验仅导出 ProjectVersion.txt 和 TagManager.asset，创建空 Assets、仅含空 dependencies 的 Packages/manifest.json，分别在两个全新目录运行同版 Editor 的 -batchmode -nographics -quit。第二组仅将 27 行裸空列表项换为显式空字符串，具体操作可在空白副本用下列命令复核。

```bash
git show 7fe2936:ProjectSettings/TagManager.asset | sed "s/^  -$/  - ''/" | sha256sum
```

原件 2 条，候选 0 条，两组退出码均为 0。详见 tags.log。此试验不验证完整项目的层名称、物理碰撞矩阵或序列化回写。身份探针没有自定义层、Tag 或射线查询。正式修复前应逐槽检查 32 层映射、排序层、渲染层和现有引用，再做完整回归。本批保留原件。
