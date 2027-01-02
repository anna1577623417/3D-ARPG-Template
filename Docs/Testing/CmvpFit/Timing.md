# 动作时长、裁剪与拖动采样联合实验

[开发记录](../../DevLogs/CMVP-Timing.md) · [本次证据](TimingEvidence.zip) · [上游时长样例](DurationEdit.md) · [验收登记](../CmvpPhaseA/Acceptance.csv)

本轮要回答三个问题。两个动作共用一段素材时，能不能只改其中一个？修改时长和裁剪后，一次撤销能不能同时恢复三个数值？在不同位置来回查看，能不能得到与从头播放相同的姿态？

## 先回查原文

以 ADS.zip 内的文本为准，复用 [RangeSources](RangeSources.csv) 和 [IdentitySources](IdentitySources.csv) 的定位。证据包 source-audit.log 列出本次核对的文件摘要和补读行摘要。后续 Agent 调整字段、积分或缓存前，应按索引回读用户原问、字段设计与数学推导，检查后续修订，再评估替代实现。

| 原件序号与行 | 本轮采用的约束 | 尚不能由本轮证明的事 |
|---|---|---|
| 037 第 28、116、256～298、934～968、1258、1278 行 | 素材范围与动作裁剪分开。预览只求指定姿态，不推进游戏逻辑 | 正式拖动时的事件抑制、窗口与时间轴交互 |
| 040 第 9～10、140、258～283 行 | 保留轨道百分比。Fit 开启时按归一化积分求源时间 | 锁图标和关闭 Fit 的产品规则 |
| 045 R39 第 1166 行，047 R41 第 552、820 行 | 已编译计划与草稿分开，保存后跨进程验证。追踪到 AC41-17 | 生产发布权、跨代际身份与正式验收签字 |

## 编辑事务

在一次性导出的 Unity 工程里，Author 生成 Source、Full 和 Tail。Draft 从同一个 Source 制作 Adjusted。本轮 Timing 选择 Adjusted，Full 为同源参照。实验命令在 Scripts/CmvpFit/CmvpDraftEditor.cs，调用者负责保存。

1. Inspect 汇总目标错误。选中自身作为对照时立即阻止提交。另一个动作自身的完整有效性由 CompilePair 复核。
2. SetTiming 在副本上编译候选值，通过后才登记一个 Unity Undo 组并修改 Duration、PlaybackFrom、PlaybackTo。相同值不记账。非法组合不能抹掉 Redo。
3. 将 Adjusted 由 1 秒、全段改为 2 秒、素材内 25%～75%。撤销、尝试反向区间、重做、保存、卸载、重开。核对 Full 与 Source 的序列化内容，以及旧计划的采样。
4. 单独将临时草稿的源引用置空并落盘，重载后叠加重复 ID、负速率、非法时长、反向裁剪，要求同时定位五组错误。修复后重开并复编。该负例没有删除任何在用素材。

## 两条观测路径

MarkerRise 全长 1 秒，局部高度由 0 线性升到 2。素材区间占原片段 25%～75%，再裁其中 25%～75%，落在原片段 0.375～0.625 秒。令动作进度 p=t/2，线性速率 r(p)=p，累积面积除以总面积为 p²。故源秒 s=0.375+0.25p²，预期局部高度 y=0.75+0.5p²。轨道 25% 对应动作 0.5 秒、源 0.390625 秒、高度 0.78125。轨道百分比与源进度不可混用。

- EditMode 用 Locate 定位，AnimationClip.SampleAnimation 直接求姿态。按 (37n+32) mod 65 访问全部点，再访问尾、首、中，记录 Scrub.csv。
- PlayMode 新进程载入同一资产，甲经角色入口与 KV 每次前进 1/32 秒，含首尾记录 Sequence.csv。乙中途取消并重启，用旧编号尝试推进与取消。对照移动输出、退出通知和图释放。
- CSV 的 source_s 来自采样计划，height 才是实际读取的节点高度。检查器按独立公式验证两列，源秒误差上限 1e-7，高度误差、同点互差及重复采样误差上限均为 0.001 局部单位。两路同时偏离公式也必须失败。

这条实验只借用无原生事件的测试片段。标记节点叫 Marker，与 ADS 事件轨道无关。两角色在同一代内使用各自的执行编号，尚不能解决跨角色或重建后误投。

## 复验

从含下列基线的 Git 仓库执行。环境和授权要求见 [DurationEdit](DurationEdit.md)。OUT 是不存在的绝对路径。自动在临时导出内启用 Fit、Author 和 Draft。身份故障注入见 [IdentityChecks](IdentityChecks.md)。

```bash
base=7fe2936261d2579fd385d0b2602628ab102c31c2
bash Scripts/check-cmvp-fit-compile.sh
bash Scripts/run-cmvp-range-math.sh "$OUT-math"
CMVP_TIMING=1 CMVP_IDENTITY=1 bash Scripts/run-cmvp.sh "$base" "$OUT"
python3 -B Scripts/check_cmvp_timing.py "$OUT" "$base"
python3 -B Scripts/check_cmvp_identity.py "$OUT" "$base"
python3 -B Scripts/test_cmvp_timing.py -v
```

仅离线复核时，从本批脚手架版本执行，使用新的空目录解压 TimingEvidence.zip，将 OUT 指向解压根目录，设置相同 base 后仅执行最后三行。另运行 (cd "$OUT" && sha256sum -c SHA256SUMS) 和 sha256sum -c "$OUT/scripts.sha256"。原始摘要见 raw-sha256.json，脱敏后的文件以 SHA256SUMS 为准。编译日志只提供摘录。
