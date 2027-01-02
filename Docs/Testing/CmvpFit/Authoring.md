# 从动作定义到角色播放 · Move 41～50

候选脚手架。先读[执行身份](IdentityChecks.md)、[区间语义](RangeDecision.md)，由[身份索引](IdentitySources.csv)和[字段索引](RangeSources.csv)回到 d59b6fb 的 ADS.zip 中的技术文字。这里描述实验输入和预期，运行状态以[开发记录](../../DevLogs/CMVP-Author.md)及同批证据为准。

## 41～43 · 权威和引用链

角色管理方知道角色何时从池中重新分配，建议由其持有跨绑定器存活的代际，复用前推进代际。动作实例只负责该代际下的执行序号。入口先校验角色、代际、序号再修改时钟。单角色重播应换序号，跨角色误投要靠角色 ID 拦截，同槽位复用靠代际拦截。R39 第 309～336 行是候选设计。尚未引入正式路由、对象池或第二只逻辑时钟。

| 作者编辑的字段 | 读写方和消费方式 | 原始文字依据 |
|---|---|---|
| 素材 StableId、Clip、From/To | CmvpClipSource 指向原片段，以全片比例记录素材区间。本轮使用 1 秒 MarkerRise 的 25%～75% | R41 250～292，036 第 188、837～838 行 |
| 动作 StableId、Source | CmvpActionDraft.CompilePair 校验两个动作 ID 和同一源引用，限定这一对，不推断库级唯一性 | R41 348～356、398～434，资产与实例身份分离 |
| PlaybackFrom、PlaybackTo | 相对素材区间，CmvpPlaybackRange.Resolve 只展开一次 | 037 第 256～298 行 |
| Duration、Fit、Rates、TrackProgress | 草稿持有秒数、锁定状态、速率点及归一化轨道位置。默认锁定，解锁策略未批准 | 040 第 9～10、258～283 行，042 第 638～687 行 |
| Clip、Duration、From、To、TrackSeconds、速率副本 | CmvpFitPlan 冻结本次采样参数，StartClip 获取独立速率副本。共享 Clip 本体没有深拷贝 | R39 第 1166 行，R41 第 552、816 行 |

## 44～48 · 为什么要跨进程

EditMode 进程写入 Source、Full 和 Tail 三个临时 SO。Full 时长 2 秒，使用整个素材区间。Tail 时长 1 秒，只取后半段。两者的轨道比例都是 25%，轨道秒数应为 0.5 与 0.25。保存、卸载和重载后，另一个 Editor 进程在 PlayMode 直接读取这两份资产。只有如此才能排除靠内存对象维持关系的情况。

两个角色共享同一份 Full 计划。把 Full 克隆为编辑草稿，时长减半，速率从 0 线性升至 1。积分归一化后原进度 p 变为 p²。MarkerRise 在线性源时间 t 处的局部高度为 2t。旧 Full 用 t=0.25+0.5p，新 Full 用 t=0.25+0.5p²，Tail 用 t=0.5+0.25p。下表仅为独立计算的断言预期。

| 观察点 | 执行秒 | 源秒 | 局部高度 |
|---|---:|---:|---:|
| 甲启动旧 Full，25% | 0.5 | 0.375 | 0.75 |
| 乙启动旧 Full，75% | 1.5 | 0.625 | 1.25 |
| 乙取消并换新 Full，50% | 0.5 | 0.375 | 0.75 |
| 甲继续旧 Full，50% | 1 | 0.5 | 1 |
| 编辑范围非法，乙继续新 Full，75% | 0.75 | 0.53125 | 1.0625 |
| 甲完成回调接 Tail | 0 | 0.5 | 1 |
| 甲继续 Tail，50% | 0.5 | 0.625 | 1.25 |

R39 第 756 行与 R41 第 388 行要求在准备失败时保留旧动作。测试在整对编译成功后才替换调用方保留的计划。空引用、重复 ID、无效区间、非法时长、非法轨道位置和空速率数组要能从 ArgumentException.ParamName 定位。这里不验证多资源事务、正式编辑器 Undo 或 Starter 美术表现。

## 49～50 · 复验

在包含被测对象的仓库设置 UNITY_EDITOR 为已授权的 6000.7.0b11 绝对路径，OUT 为不存在的输出目录。开关只在一次性导出内加入探针。退出时清理临时工程。另需 .NET 8.0.416、Python 3、Bash 和 Git。

```bash
base=7fe2936261d2579fd385d0b2602628ab102c31c2
bash Scripts/run-cmvp-range-math.sh "$OUT-math"
bash Scripts/check-cmvp-fit-compile.sh
python3 -B Scripts/test_cmvp_author.py -v
CMVP_AUTHOR=1 CMVP_IDENTITY=1 bash Scripts/run-cmvp.sh "$base" "$OUT"
python3 -B Scripts/check_cmvp_author.py "$OUT" "$base"
python3 -B Scripts/check_cmvp_identity.py "$OUT" "$base"
```

check_cmvp_author 要求同一轮主线及 Fit 成功报告、两份 Author NUnit、退出码和七条角色轨迹。内存反例仅验证检查器，不可替代 Author.csv。
