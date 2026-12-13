# HUM-01～06 · Starter Armature 跑步中上身挥击

[手机视频](KV-StarterArmature-RunningUpperBodySwing.mp4) · [第 32 帧](KV-StarterArmature-Stride.png) · [视频校验](SHA256SUMS)

Codex 在 PR #41 的 fc00f26 基础上测试提交 `b8a6e6cca414a7b5ec21c50d55a993d70340ebb6`。沿用 Unity 6000.7.0b11，增加可选 PlayMode 验收和视频采样。生产播放器没有变更。两个角色均由同一个官方模型实例化，使用独立 KV ClipPlayback，关闭 Root Motion，不使用 Animator Controller。

## 如何读视频

上方橙色手臂执行叠加动作，下方灰色手臂只随跑步摆动。蓝色为腿。0–3.2 秒斜前方按采样速度播放，0.5 秒起叠加，2.5 秒开始淡出。3.2–9.6 秒侧面半速，9.6–16 秒正面半速。原始上身片段约 1.433 秒，按 2 秒窗口重定时，60 次采样覆盖进度 0 至 59/60。画面中 1× 指实验时钟。当前不持道具，角色原地跑步。

使用 Unity PlayMode 在 30 Hz 下采集 96 帧真实蒙皮网格。下方参考独立采集首个 24 帧步态周期并循环，测试本身连续比对两名角色的 96 帧。诊断色、网格地面和示意阴影由离线渲染器绘制，未录制 Game View，不能据此判断材质、光照或脚底接触。三视角共 480 帧，H.264，1080×1500，30 fps。

## 验收

- HUM-01、02 PASS。Unity 官方 [Starter Assets 模型目录](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.bitesize/tree/215156271b77e451c36a90410dee8a641e3e89b9/Basic/ClientDriven/Assets/StarterAssets/ThirdPersonController/Character/Models) 的 Armature.fbx 与配套 meta，符合 [该示例的许可声明](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.bitesize/blob/215156271b77e451c36a90410dee8a641e3e89b9/Basic/ClientDriven/Assets/StarterAssets/license.txt)。检查两份 Avatar 有效且为 Humanoid。没有安装完整 Starter 控制器包。
- HUM-03 PASS（抽样）。用户提供的 Straight Sword Animation Set v1.3 合卷 SHA-256 为 ac99d11b73eea07d9bb4ad1750b1d8f7dc80731b18f5be76a9a3ce1c99c0422c。只选取原 Avatar 模型、八条跑步与一条上身动作，保留 FBX 导入配置和 GUID。9/217 条在本次 Unity 中实际播放，其余 208 条 NOT RUN。未导入第三方脚本。该包再分发许可未确认，未将原件、工程缓存或逐帧网格提交到本分支。原上传分支仍公开，建议负责人核实授权并处理公开副本。
- HUM-04 PASS（分方向）。F、FR、R、BR、B、BL、L、FL 各以权重 1 驱动人形，确认循环、相位 0 和 0.5 右膝局部旋转差超过 1°。未验收实际方向正确性、八向连续混合或世界移动。
- HUM-05 PASS。前跑时用 Humanoid AvatarMask 覆盖 Body、Head、双臂和手指。右手距纯跑步峰值 0.61656 m。满权重期右脚与左脚前向差范围 −0.91275 到 +0.92973 m。两侧大腿、小腿和脚的局部旋转误差峰值 0°（Unity Quaternion.Angle 精度），淡出后右手误差小于 1 mm。离线逐帧检查蓝色腿部子网格，配对顶点最大偏差约 0.0533 mm。
- HUM-06 PASS（离线视频）。[PlayMode 49/49](PlayMode.xml)、[EditMode 32/32](EditMode.xml)、[.NET 20/20](Dotnet.trx) 退出码全为 0。[编译及退出码](Editor.txt)按增强 PlayMode、EditMode、默认 PlayMode 排列。[默认 48 项](Default.xml) 不重复计数。[基线比对](Regression.txt) 新增 1 项，原用例完整。[目录检查](Layout.txt) 在移出临时资产后运行。PENDING MANUAL VALIDATION 为动作观感与实际操作体验。

## 可选复现

在独立检出中备好有权使用的文件。按 [名单](Fixtures.sha256) 放入 Assets/KvLocalHumanoid，每个 FBX 携带原 .meta，保留源 Avatar 引用。此目录已被 Git 忽略。使用未占用的 Assets/csc.rsp 写入单行 `-define:KV_HUMANOID_PREVIEW`。本次试用 -extraScriptingDefines=KV_HUMANOID_PREVIEW 仅运行默认 48 项，必须核对报告中存在新增用例。不要覆盖已有响应文件。

```bash
set -eu
sha256sum -c Docs/Testing/HumanoidStride/Fixtures.sha256
out=$(mktemp -d)
export KV_HUMANOID_GEOMETRY="$out/Stride.bin"
"$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults "$out/PlayMode.xml" -logFile "$out/PlayMode.log"
grep 'HumanoidPreview_RetargetAndKeepStrideDuringUpperBodyAction.*result="Passed"' "$out/PlayMode.xml"
"$UNITY" -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$out/EditMode.xml" -logFile "$out/EditMode.log"
dotnet test Dotnet/Tests --no-restore --logger 'trx;LogFileName=Dotnet.trx' --results-directory "$out"
python3 Scripts/audit-regression-reports.py Docs/Testing/UpperBodyLayer/StrideVerification "$out"
```

将 [渲染脚本](StarterStrideRenderer.zip) 解压到输出目录，与 Stride.bin、Stride.bin.runner 同级。在 Linux 安装 NumPy、Pillow、Noto Sans CJK、FFmpeg/libx264 和 g++，执行 `g++ -O3 -shared -fPIC render.cpp -o render.so`，再运行 `python3 film.py` 和 `python3 film.py movie`。仅供该版模型和数据格式使用。完成后移出临时目录、临时响应文件和对应 meta，运行 python3 Scripts/validate-layout.py。下一批建议在同角色上验证连续转向、跨方向相位和脚步滑移。
