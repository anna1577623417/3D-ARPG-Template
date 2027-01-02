# P02 Move 01～10 · 时间与资产边界

状态为 Proposed。被测工程 `7fe2936261d2579fd385d0b2602628ab102c31c2`，P00/P01 人审未签核。仅在指定版本的一次性副本中加入类型，不向主工程写入新 SO、程序集、场景或 GUID。基线旧资产沿用 [P01 指纹](../CmvpPhaseA/Assets.csv)，[读写点](Readers.csv) 来自该版本的类型与资产名检索，另有 SC_AnimationLab.unity 第 156、157 行的序列化绑定。动态反射与外部项目不在扫描范围内。

## 原件与字段归属

从 [ADS 原包](https://github.com/anna1577623417/3D-ARPG-Template/tree/d59b6fb1b28c51820ae48039fef7dea03f7b1096/Knowledge/Research/Combat/ADS/Raw) 复核了 [SourceMap](../CmvpPhaseA/SourceMap.csv) 前三项原文件 SHA-256，按行号回读。

| 依据 | 本轮处理 | 尚未裁决 |
|---|---|---|
| KB08/75a 9–10，开发者原问 | AD 持有时长、速率形状、默认开启的 Fit 和百分比轨道点 | 解锁算法和锁图标交给后续编辑器合同，关闭 Fit 时明确拒绝编译 |
| KB08/73a 919–995，迁移研究 | 只读兼容旧 Clip、裁剪、速率、时长，旧 Cue 不转写，兼容计划没有虚构轨道点 | 先区分源素材提示与游戏事件，再逐项迁移 |
| KB08/77b 254–368，R41 原型 | ACD 持有源 Clip 与源区间，AD 引用 ACD，分别有稳定 ID。编译后冻结值与速率副本，KV 使用唯一动作时钟 | 完整 Schema、AD 自身二级裁剪、ID 注册、版本迁移、生命周期和缓存未冻结 |

旧 Punch 和 QuickJab 使用同一 FBX、同一子片段 `-4423720484003256081`。前者 0.8333334 秒，全段等速。后者 0.35 秒，裁剪 0.1～0.65，速率 1→2。若按 Clip 去重后将两个裁剪都写入同一个 ACD，后写会覆盖先写。保持两条旧映射各自独立。共享样例另取可量化的 MarkerRise，同时保持两份 AD 使用相同的源范围。后续应先裁定源范围与 AD 播放子区间的组合规则。

## 时间推导与可证伪条件

令动作时长 D、进度 p=t/D，Clip 时长 L，源区间 [a,b]，分段线性速率 r。使用现有 ActionClipTimeMap 的梯形积分，源秒数为

```text
S(t) = L [ a + (b-a) ∫₀ᵖ r(u)du / ∫₀¹ r(u)du ]
```

同一 p 时，D 减半令 dS/dt 翻倍。不要再把速率点乘二。零速平台保留，负值或零总面积拒绝。前半段静止、后半段线性爬升的独立解是 max(0,2p−1)²。真实播放试验另用全程线性递增速率，裁剪 0.25～0.75，MarkerRise 的 Y 从 0 线性升至 2，故 Y=0.5+p²。每个时长分 16 步检查同一公式，终点也检查。运行中只向 CharacterActionPlayer.Advance 提交动作秒数。

## 复验

可信仓库根目录，先按 [P01 环境说明](../CmvpPhaseA/VerifyArpg.md) 设置 UNITY_EDITOR 和 SDK。使用已授权的 6000.7.0b11。

```bash
set -e
base=7fe2936261d2579fd385d0b2602628ab102c31c2
python3 -B Scripts/check_cmvp_fit.py "$base"
out="$(mktemp -d)/run"
CMVP_FIT=1 bash Scripts/run-cmvp.sh "$base" "$out"
python3 -B Scripts/check_cmvp_fit.py "$base" --reports "$out"
python3 -B Scripts/test_cmvp_fit.py "$out"
```

普通回归在注入之前执行。新增两套测试单独记录退出码与 XML。测试脚本仅复制到临时工程已有的程序集目录，便于验证，不指定正式架构的程序集归属。恢复时停用 CMVP_FIT 即可。
