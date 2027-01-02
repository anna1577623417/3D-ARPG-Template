# 时长编辑 · 可撤销的候选命令与验证方法

范围为隔离工程。运行结果见[本批开发记录](../../DevLogs/CMVP-Duration.md)。输入实验沿用[双动作制作规范](Authoring.md)。材料按[区间来源索引](RangeSources.csv)和[执行身份索引](IdentitySources.csv)定位。证据内 source-audit.log 记录原件和片段核对结果。

## 研究依据与规格边界

- 040（R36 ACI-04-S01）第 9～10 行，用户希望时长从 2 秒改成 1 秒时自动获得两倍有效速率，默认锁定，保持轨道百分比。第 140 行说明不反复改写速率关键帧的原因。锁图标、拖动与手感需后续编辑器人工验收。
- 045（R39）第 1166 行和 047（R41）第 552 行，已发布的旧计划继续有效，禁止把编译失败的输入标成成功。R41 第 820 行 AC41-17 要求 Undo/Redo 后重新核对编译结果。
- 对照 ADS-EV-01 的 AC05、AC11、AC12。它们还含 H 人工验证层。不能以命令测试代替 Inspector 或 AD Studio 的实际交互。试验默认时长 1 秒、默认轨道位置 50% 来自现有草稿初值，不能推断为全库规范。

## 作者修改的是什么

在一次性工程内，由现有制作试验保存 Source、Full、Tail。新命令从 Source 引用创建 Adjusted。调用者提供动作 ID 和带标识的源。默认开启 Fit，关闭时不支持编译。命令不会自行选取第一份素材、改写源区间或覆盖已有文件。动作标识为空、素材缺失、时长非法均有字段信息。库级 ID 查重和素材选择窗口不在本轮范围。

时长编辑只提交一个字段。先用临时副本验证新时长并编译计划，再在目标草稿上记录独立的 Unity Undo 组，写入 Duration 并标记为脏。相等时仅重新编译。无效编辑不会创建撤销记录。临时副本在 finally 中释放。命令适合一次提交，不应直接在拖动的每个像素上克隆对象。

## 实验对照

Adjusted 初值 2 秒，轨道位置 25%，速率点从 0 升到 1。先改为 1 秒再改回 2 秒，执行两次撤销，尝试零、负数、NaN 和正无穷以及一次等值提交，再重做两次。最后撤销至 1 秒，保存并卸载后重开。每个检查点重新编译，检查轨道秒数、源引用、全部速率点及 65 个归一化采样。另比对同源 Full 和源对象的序列化内容，避免跨动作污染。

设动作时长 D，归一化进度 p=t/D，源区间为原片段的 25%～75%。速率曲线 r(p)=p，归一化积分为 p²。MarkerRise 为时长 1 秒、高度从 0 线性升至 2 的真实工程测试片段。

- 源秒数 s=0.25+0.5p²，局部高度 y=0.5+p²。
- 相同进度下 ds/dt=p/D，2 秒缩至 1 秒，非零瞬时速率加倍。零速率点保持为零。轨道秒数从 0.5 变为 0.25。
- EditMode 直接 SampleAnimation，PlayMode 在独立 Editor 进程中读回同一份 Adjusted，经 CharacterActionPlayer、ActionClock 和 KV 输出。每组 65 点，包含两端。CSV 中源秒由计划采样给出，Transform 高度由角色节点实测。不能把计划值当作 Playable 内部时间读数。
- 独立门禁检查步序、解析源秒误差 ≤ 1e-7 秒、各自高度相对公式及两路互差均 ≤ 0.001 局部单位。数值反例包括两路同时错误，以及各自看似在限值内但彼此偏差过大。

## 复验

使用包含被测 SHA 的分支，已授权的 Unity 6000.7.0b11、.NET SDK 8.0.416、Bash、Git 和 Python 3。UNITY_EDITOR 指向可执行文件，OUT 为绝对路径且此前不存在。CMVP_EDIT 将自动启用制作和 Fit。额外启用身份实验时，旧所有者保护故意被移除一次，只接受预期失败，运行说明见[交接实验](IdentityChecks.md)。

```bash
base=7fe2936261d2579fd385d0b2602628ab102c31c2
bash Scripts/check-cmvp-fit-compile.sh
bash Scripts/run-cmvp-range-math.sh "$OUT-math"
CMVP_EDIT=1 CMVP_IDENTITY=1 bash Scripts/run-cmvp.sh "$base" "$OUT"
python3 -B Scripts/check_cmvp_edit.py "$OUT" "$base"
python3 -B Scripts/check_cmvp_identity.py "$OUT" "$base"
python3 -B Scripts/test_cmvp_edit.py -v
```

复查已导出的证据时，OUT 指向解压后的证据目录，仅执行最后三行，再执行 (cd "$OUT" && sha256sum -c SHA256SUMS) 和 sha256sum -c "$OUT/scripts.sha256"。不拼接不同批次的报告。所有生成的 .asset 及缓存随临时工程清理。
