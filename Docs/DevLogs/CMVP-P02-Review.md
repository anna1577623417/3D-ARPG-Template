# CMVP P02 · Move 21～30 复验与执行身份审查

2027-01-02 UTC · [测试档案](../Testing/CmvpFit/ReviewEvidence.zip) · [执行身份与 16 项验收](../Testing/CmvpFit/IdentityReview.md) · [下一批与模型档位](../Testing/CmvpFit/NextReview.md)

这轮补齐 Move 11～20 因许可中断的 Unity 证据。两份动作引用同一 Clip，可以各自保留裁剪范围与速度。此结论限于本批兼容样本，未批准库级迁移。P03 仅提交验收条件。

## 版本与隔离

- 从 Git 导出被测主线 `7fe2936261d2579fd385d0b2602628ab102c31c2` 并逐文件核对对象。验收工具版本 `87b7c5abf658f79b168ae3f5c619dac09ad8f686`，逐文件摘要见 scripts.sha256。未改正式 Assets、运行架构或默认角色。
- Unity 6000.7.0b11，.NET SDK 8.0.416。官方 CLI 登录后确认 1 份 Personal，真实 Editor 成功执行。专用登录目录已移除，跨会话续期未验证。导出工程先跑主线，再临时注入脚手架和候选类型。NUnit、TRX 已去除本机目录与主机名，重新计算公开清单并解压复核。raw-sha256.json 保存脱敏前所选文件的摘要。
- 运行记录见 status.tsv、fit-status.tsv，12 步退出码全为 0。编译摘录首行的 4 来自 Bee 初次没有 DAG，随后生成构建图并编译成功。无头环境没有音频设备，未验证音频或视觉表现。本批没有生成视频。

## 逐项交付

| Move | 结果 | 证明范围 |
|---|---|---|
| 21 | PASS | 完成授权、版本与基线核验，布局检查 171 个资产文件，0 违规。Unity 干净导入与编译退出 0 |
| 22 | PASS | 主线 .NET 30、EditMode 67、PlayMode 189 全过。关键路径复验 3 项已包含在 189 项中。脚手架 PlayMode 1 项，候选 EditMode 10 项、PlayMode 2 项全部逐名通过。独立 .NET 34 项包含基线 30 和新增数学 4 项 |
| 23 | PASS | 增强 check_cmvp_fit.py 和 run-cmvp.sh。RangeSummary.json 绑定被测 SHA、CSV 摘要、每项峰值、首次出现步骤和动作秒。另增峰值归属与并列测试 |
| 24 | PASS | Unity 临时 SO 实际保存、卸载、重载。重复 ID、丢失源被拒绝，恢复后可再次成对编译。独立 test_cmvp_restore.py 在一次性 Git 导出中破坏裁剪、GUID、场景引用并分别移除 SO、模型 meta，5/5 检出，逐次恢复 14 份文件哈希。运行后另核对旧输入与 FBX |
| 25 | 待评审 | ACD 范围相对整个 Clip，AD 选择相对 ACD，展开一次。Fit 开启走动作时钟，关闭时明确拒绝。稳定 ID 仅检查一对，Cue 消费归属未定。见[区间决议](../Testing/CmvpFit/RangeDecision.md) |
| 26 | 已核查 | 按[原件索引](../Testing/CmvpFit/IdentitySources.csv)复查 5 份文字资料及分段摘要。区分静态资产、当前执行和一次事件 |
| 27 | 已核查 | ActionClock 写逻辑秒，Binding 评估并收集标记，角色先交付再清理。直接绑定器允许替换，角色入口拒绝重叠启动 |
| 28 | 已登记 | 9 组输入及断言覆盖暂停、替换、重入、跨角色、旧句柄与退出。现有用例没有证明池化代际或跨资源回滚 |
| 29 | 规格已交付，P03 NOT RUN | 两角色可持有相同本地编号。复用槽位后必须让旧代际消息失效。角色、代际、执行序号组合为待审方案，未新增正式类型 |
| 30 | 已归档 | 16 条 AAM 路径有 14 条能关联真实对照用例，AAM-15、16 缺对照。EV01 16 项正式签核 0，整个台账 84 个编号中仅 16 项有具名标准。不得折算成 ADS 完成率 |

## 两份动作与对照条件

用旧 RobotExpressive 夹具的 Punch 和 QuickJab 比较旧配置与候选播放，未替换 Starter 或重新启用 QuickJab。每组 64 次等进度推进，测量所有配对节点局部角度和位置，另核对源秒数及预期轨迹。两组的三种最大误差均记录为 0，全部并列时登记第 1 步。限制为源时间小于 10⁻⁷ 秒、局部转角小于 0.1°、局部位置小于 0.1 毫米。不能外推为场景观感、全素材或连续时间绝对一致。

| 动作 | 参考右臂相对起点峰值 | 步 | 动作秒 |
|---|---:|---:|---:|
| Punch | 105.680° | 17 | 0.221354 |
| QuickJab | 116.157° | 24 | 0.131250 |

每组峰值须大于 1°，允许个别采样回到起始姿态。静止反例只用于检查器自测。另有报告反例 29 项、台账 6 项、Fit 输入与报告 11 项、轨迹检查器 5 项，均按预期通过，不计入 Unity 测试数。

## 采集耗时需要复测

每组含 5 次启动及断言。交替顺序，预热后保留 40 对。关闭和开启采集时总耗时中位数为 3.202 和 4.336 ms，P95 为 7.372 和 37.008 ms，触发候选复核线。按同对开减关，25/40 对变慢，差值中位数 +0.736 ms。开启组第 39 对合计 37.0083 ms，其中回放 36.6926、格式化 0.1957、写入 0.1200。关闭组也有 44.8456 ms 尖峰。两组下一帧图数量均恢复。保留全部样本，不能据此断言写盘导致卡顿或推断游戏单帧成本。下一批先复测。

## 复验

在含被测 SHA 的 Git 仓库中解压证据至新目录，令 OUT 指向该目录。使用本批工具版本。

```bash
(cd "$OUT" && sha256sum -c SHA256SUMS)
sha256sum -c "$OUT/scripts.sha256"
base=$(cat "$OUT/subject.txt")
python3 -B Scripts/check_cmvp_fit.py "$base" --reports "$OUT" --ranges
python3 -B Scripts/test_cmvp_fit.py "$OUT"
python3 -B Scripts/test_cmvp_restore.py
python3 -B Scripts/check_cmvp_scope.py Docs/Testing/CmvpPhaseA "$OUT" --sha "$base"
```

重新采集按[运行说明](../Testing/CmvpFit/RangeDecision.md)另建新目录。不得拼接旧报告。正式数据权威、P00/P01 人工评审与 P03 准入尚待确认。
