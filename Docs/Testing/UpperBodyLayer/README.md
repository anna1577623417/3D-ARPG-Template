# KV 分层动画 · 跑步中出拳

[跑步中出拳 · 手机竖屏](KV-RunningPunch-UpperBodyAndStride.mp4) · [第 103 帧](KV-RunningPunch-Frame103.png) · [两组逐帧坐标](PoseSamples.zip) · [文件校验](SHA256SUMS)

Codex 在 PR #40 的 d36928c 上开发，原始实测代码为 `9a1179346bb3db5784c1c3fa8791cd6362fcc91e`。沿用 Unity 6000.7.0b11 和 RobotExpressive，未切换引擎或新增外部素材。

## 跑步时是否同时出拳

本次实测提交 `8db2203ab87f9b651d5566a51cfb17318701d937`。更新 PlayMode 断言与可选网格采集，运行时、遮罩和动画未变。原斜视骨架图把向前、向外两个方向投到相反的屏幕方向，遮掉部分手臂运动。新版上方展示分层角色，下方用同角色第 72–95 帧的纯跑步周期按相位逐帧配对。橙圈追踪右手 Palm2.R，蓝线连接腿脚。两组均为原地跑步，4 m/s 是步态输入。

| 播放时间 | 观察方法 |
| --- | --- |
| 0–6 秒 | 第 90–161 帧半速回放。0.50 秒出拳，2.25 秒接快拳，4 秒再次出拳，4.92 秒取消。 |
| 6–15 秒 | 第 96–131 帧侧视四分之一速。约 7.33、9.33、11.33 秒分别定格第 103、109、115 帧各一秒。 |

| 采样帧 | 出拳右手 Z | 纯跑右手 Z | 右脚 Z | 左脚 Z |
| ---: | ---: | ---: | ---: | ---: |
| 103 | +1.96 | −1.76 | +0.99 | −1.12 |
| 109 | +1.24 | +0.80 | −0.14 | −0.14 |
| 115 | +1.33 | +1.79 | −1.38 | +0.82 |

Z 为角色局部前向坐标。第 102–104 帧出拳右手在前、纯跑右手在后，右脚领先。第 115 帧仍处于同一次 Punch 且覆盖层权重为 1，此时左脚领先。新增断言同时检查这些条件和原有的同相位下半身位置。逐帧核对第 96–167 帧双侧 Leg、LowerLeg、Foot 的网格顶点与纯跑步参考，最大位置差为 0。Torso 外壳也与纯跑一致，上身差异主要在肩臂、手和头。当前证据支持手臂出拳和跑步同步，腰胯发力、落脚接触和角色世界移动尚未验收。

### 本轮复验与视频来源

[PlayMode 48/48](StrideVerification/PlayMode.xml) · [EditMode 32/32](StrideVerification/EditMode.xml) · [.NET 20/20](StrideVerification/Dotnet.trx) · [编译与退出码](StrideVerification/Editor.txt) · [127 个资源零违规](StrideVerification/Layout.txt) · [用例无缺失](StrideVerification/Regression.txt)。全部命令退出 0。复用云端工作区，Unity 6000.7.0b11。新导出 Stride.csv 与 PoseSamples.zip 内 Layer.csv 按字节相同。

使用下方复现命令，在运行 PlayMode 前设置 `export KV_LAYER_GEOMETRY="$out/Stride.bin" KV_LAYER_CSV="$out/Stride.csv"`，要求输出文件尚不存在。测试通过 Unity 读取网格并用 BakeMesh 采集蒙皮顶点，首轮诊断发现手部节点缩放为 10000，使用带缩放补偿的 BakeMesh(mesh, true) 后再转入角色局部空间。视频采用 [RobotExpressive](../ActionRobotAdmission/README.md) 的实测顶点离线着色，叠加关节标记，排除原点的 Icosphere 辅助几何。没有重画动作或手工调整关节。画面使用诊断色，不代表 Unity 相机、材质或光照的最终效果。

[复现脚本](RunningPunchRenderer.zip) 解压到含 Stride.bin 和 Stride.csv 的临时目录。Linux 环境使用 Python 3、NumPy、Pillow、Noto Sans CJK、g++、FFmpeg/libx264。执行 `g++ -O3 -shared -fPIC render.cpp -o render.so`，然后执行 `python3 stats.py` 与 `python3 film.py movie`。成片 H.264，900×1440，24 fps，360 帧，15 秒，FFmpeg 完整解码通过。检查文件用 `sha256sum -c SHA256SUMS`。

## 原始骨架演示

[全身出拳与上身覆盖的交接及取消](KV-FullBodyVsUpperBody-PunchAndCancel.mp4) 保留最初的两组实验，以下时间轴仅适用于该片。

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
