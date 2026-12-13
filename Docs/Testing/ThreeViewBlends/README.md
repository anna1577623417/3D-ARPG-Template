# KV 同步混合测试 · 前跑打、后跑打、跳打

[前跑打](KV-ForwardRun-UpperBodyStrike-ThreeViews.mp4) · [后跑打](KV-BackwardRun-UpperBodyStrike-ThreeViews.mp4) · [跳打](KV-Jump-UpperBodyStrike-ThreeViews.mp4)

基于 PR #42 的 0580a5a。实测代码 d37e04b0e1fb943a52d94844204fd54dbcb1d1f7，Unity 6000.7.0b11。范围仅限三组混合测试和一次性底层片段的支持。MOVE 批次未启动。

## 读图

每组使用三个独立的 Starter Armature 实例，三个 Animator 分别由 KV 直接驱动。每一排来自对应实例的真实变形网格。角色不带道具。只播放原地动画，跳跃高度来自片段，未模拟角色控制器位移或落地物理。

| 排 | 播放内容 | 观察重点 |
| --- | --- | --- |
| A | 前跑、后跑或一次性跳跃 | 蓝腿，保留原摆臂 |
| B | 三片共用同一全身轻挥击 | 橙臂，原动作自己的下身 |
| A + B | 在 A 上用 Humanoid AvatarMask 覆盖躯干、头、双臂和手指 | 蓝腿与 A 对齐，橙臂与 B 对齐 |

第三排是两个输入的真实混合结果。三排为同步观察方式，播放器仍用两个混合输入。原 PlayMasked 只接受移动混合，现也支持先 Play 一个独立片段再用 Seek 采样的情况。空输入和多片段非移动过渡仍被拒绝。没有改变角色业务入口。

每个视频 1080×1920，H.264，30 fps，7.2 秒。前 2.4 秒为侧面 1×，后 4.8 秒为斜前方 0.5×。使用 Unity BakeMesh 数据离线着色，非 Game View 录屏。跳打采用较远的取景以完整容纳腾空。横线和阴影仅为观察参考。

72 帧同钟采样。前后跑周期约 0.8 秒，跳跃从第 9 帧起播放 1.6 秒。B 在第 12 帧开始，全长约 1.433 秒，动作前后分别停在首尾。混合层淡入 0.1 秒，第 56 帧开始淡出 0.2 秒。建议慢放到 4.27 秒看跳跃第 28 帧。

## 测量

| 底层 | 混合双臂与 A 最大角差 | 混合双腿与 B 最大角差 |
| --- | ---: | ---: |
| 前跑 | 102.47° | 129.42° |
| 后跑 | 113.07° | 89.15° |
| 跳跃 | 127.64° | 110.26° |

上述差异用于排除整排复制。第 16–55 帧权重为 1，混合与 B 的四处臂骨局部旋转最大误差为 0°。全程混合与 A 的六处腿脚骨局部旋转最大误差为 0°，均按 Unity Quaternion.Angle 输出。门限为 0.1°。另对导出顶点做[独立检查](MeshAudit.txt)，三组 B 的 72 帧顶点 SHA-256 相同。混合与 A 的腿部子网格顶点差为 0，第 63 帧起所有顶点恢复一致。跳跃第 28 帧腿部最低顶点局部 Y 约 1.562。

[PlayMode 52/52](PlayMode.xml)、[EditMode 32/32](EditMode.xml)、[.NET 20/20](Dotnet.trx) 均退出 0。[编译及测量日志](Editor.txt) · [基线核对](Regression.txt) · [移出私有输入后的资源检查](Layout.txt) · [视频校验](SHA256SUMS)。.NET 首次启动因本地通信权限不足中止，启用测试进程通信后重跑，无代码或断言调整。未做全新检出、实际世界位移或视觉手感验收。

## 复现

沿用[上批的本地输入和 csc.rsp 设置](../HumanoidStride/README.md)，另取同包 core_main_jump_01.fbx 及导入配置放入同目录，见 [Jump.sha256](Jump.sha256)。保留原素材 GUID。使用经授权的本地素材，导出文件夹须为空。未向分支提交第三方原件和逐帧网格。

```bash
set -eu
export KV_THREE_VIEWS=$(mktemp -d)
out=$KV_THREE_VIEWS
for mode in PlayMode EditMode; do
  "$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform "$mode" -testResults "$out/$mode.xml" -logFile "$out/$mode.log"
done
test "$(grep -c '<test-case .*ThreeViews_CompareBaseActionAndMaskedOutput.*result="Passed"' "$out/PlayMode.xml")" = 3
dotnet test Dotnet/Tests --no-restore --logger 'trx;LogFileName=Dotnet.trx' --results-directory "$out"
python3 Scripts/audit-regression-reports.py Docs/Testing/HumanoidStride "$out"
unzip Docs/Testing/ThreeViewBlends/ThreeViewRenderer.zip -d "$out"
cd "$out"
g++ -O3 -shared -fPIC render.cpp -o render.so
python3 audit.py .
OPENBLAS_NUM_THREADS=1 python3 render.py . movies
```

渲染依赖与上批相同。仅适用当前模型子网格顺序和固定帧格式。结束后移出临时输入和临时响应文件以及对应 meta。
