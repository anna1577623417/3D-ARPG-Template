# KV 分层动画 · 跑步中出拳

[手机 MP4](Comparison.mp4) · [两组逐帧坐标](PoseSamples.zip) · [文件校验](SHA256SUMS)

Codex 在 PR #40 的 d36928c 上开发，实测代码为 `9a1179346bb3db5784c1c3fa8791cd6362fcc91e`。沿用 Unity 6000.7.0b11 和 RobotExpressive，未切换引擎或新增外部素材。

## 视频读法

左侧 A 以原全身动作接管姿态，移动时钟暂停。右侧 B 在移动层之上从腹部开始覆盖出拳，移动时钟继续走。两组使用相同动作指令、速度和交接淡变。绿线表示 B 的右脚局部高度，橙线表示 A。出拳结束后两组步态相位可以不同。

| 视频播放时间 | 采样帧 | 观察点 |
| --- | ---: | --- |
| 0–8 秒 | 0–95 | 从待机到走跑，最后 24 帧提供 4 m/s 跑步参考 |
| 8 秒 | 96 | 两组同时出拳，观察右侧双腿 |
| 9.75 秒 | 117 | 完成回调接 Jab |
| 10.5 秒 | 126 | 连续动作完成，上身回到步态 |
| 11.5 秒 | 138 | 再次出拳 |
| 12.42 秒 | 149 | 主动取消，观察右侧脚步与上身淡出 |

每组由 PlayMode 导出 168 帧，每帧 61 个节点。24 Hz 采样，画面右上角为采样时间。以 12 fps、H.264、960×940 半速播放 14 秒。FFmpeg 完整解码退出 0。画面为角色局部三维骨骼坐标的二维投影。第 96–167 帧按 B 的 phase 取第 72 + (round(phase × 24) mod 24) 帧，骨盆、双侧大腿、小腿、脚共 504 个位置的最大欧氏距离为 0（CSV 输出精度）。另有独立角色随速度变化的对照测试。

## 实现及复现

1. LAYER-01 将 RobotExpressive 的 Abdomen 子树写入 MASK_UpperBody，保留骨盆与腿的移动输入。该 Generic 路径遮罩只在这套骨架验证。
2. LAYER-02 通过同一 Animator 的 AnimationLayerMixerPlayable 做覆盖混合。先采样移动，再调用 StartMaskedAction，目标权重为 0 到 1。保留原 StartAction 全身入口。
3. LAYER-03 每步先调用三参数 SampleLocomotionSpeed 更新步态，再调用 Advance 推进动作。覆盖层结束时淡出，验证接拳、取消中重入、旧句柄失效及解绑。
4. LAYER-04 在 SC_AnimationLab 打开角色预览，勾选 Blend action handoffs 和 Upper body only。先调 Target 与速度，再播放 Punch、接拳或 Cancel。取消勾选 Upper body only 可对照全身播放。
5. LAYER-05 在已激活的云端工作区运行以下命令。将 UNITY 指向锁定的 Editor 可执行文件，预先还原 .NET 依赖。视频取 Base.csv（全身淡变）与 Layer.csv（分层淡变）。

```bash
set -eu
out=$(mktemp -d)
export KV_FADE_CSV="$out/Base.csv" KV_LAYER_CSV="$out/Layer.csv"
for mode in PlayMode EditMode; do
  "$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform "$mode" -testResults "$out/$mode.xml" -logFile "$out/$mode.log"
done
dotnet test Dotnet/Tests --no-restore --logger 'trx;LogFileName=Dotnet.trx' --results-directory "$out"
python3 Scripts/validate-layout.py
python3 Scripts/audit-regression-reports.py Docs/Testing/ActionFades "$out"
```

## 回归与交接

- PASS · [PlayMode 48/48](PlayMode.xml)、[EditMode 32/32](EditMode.xml)、[.NET 20/20](Dotnet.trx)，均退出 0，无跳过。[编译和退出码节选](Editor.txt)按 PlayMode、EditMode 排列。[目录检查](Layout.txt) 127 个资产零违规。[基线核对](Regression.txt)保留上批用例，新增 3 项 PlayMode。
- 首轮 PlayMode 过滤 CharacterPreview_UpperBodyLeavesGaitUnchanged [退出 2](InitialFailure.xml)。第 110 帧仅量右上臂相对父骨转角得到 5.8914°，忽略肩部旋转。改在角色空间测量肩臂整体，仍要求大于 10°，同时将满权重时肩、上臂和前臂的局部旋转逐个对照独立出拳角色，要求误差小于 0.1°。[定向复测](Focused.xml) 2/2 后加入变速测试并全量复跑。定向结果不重复计入总数。
- 独立跑步对照从 1 加速到 4 m/s，36 次采样中下肢位置误差小于 0.0001、旋转误差小于 0.1°，只收到一次 punch。另测半权重淡入淡出、0.75 目标权重及中断重入。
- PENDING MANUAL VALIDATION · 网格观感、肩腰衔接和实际操作体验。NOT RUN · 世界空间滑步、足部 IK、其他骨架、全新检出和 LTS。下一批建议先记录支撑脚世界轨迹和速度，再判断是否需要相位修正。由独立审查者核对代码与报告，负责人决定合并。
