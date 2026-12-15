# KV-03 · 单轴速度混合验证

在初始没有 Library 的独立检出验证提交 `17f354430df4763a8eed2829294d651ee20a9b32`。使用 Linux Unity Editor 6000.7.0b11 和 SDK 8.0.416，依赖 KV-02。[代码 PR #9](https://github.com/anna1577623417/3D-ARPG-Template/pull/9) · [施工蓝图](https://github.com/anna1577623417/3D-ARPG-Template/blob/7e69c38593ca22166535738630e954849a1f587c/Knowledge/Blueprints/Code/Animation/KineVanceSpeedBlend.md)

| 检查 | 结果 |
|---|---|
| Unity 导入和编译 | 完成。[编辑器日志节选和退出码](Editor.txt) |
| EditMode | 12/12，退出 0。[NUnit XML](EditMode.xml) |
| PlayMode | 10/10，退出 0。[NUnit XML](PlayMode.xml) |
| .NET | 锁定恢复，3/3。[TRX](Dotnet.trx) |
| 静态治理 | 56 个资产文件，0 项违规。[原始输出](layout.txt) |

两个新增 PlayMode 用例测量参考速度区间外夹取、3 m/s 的中间姿态、复用 Clip 时的时间保留、循环、同轴速度反转、非法输入以及切回 CrossFade。AnimationLab 可通过 Synthetic speed 滑块输入合成速度，使用 Step 推进采样。当前交付验证双样本单轴混合，二维方向、脚步相位、滑步和实际角色表现尚待验证。保存的编辑器日志节选保留原有 TagManager 导入诊断。

复现时从该提交新检出，运行 `python Scripts/validate-layout.py`，用锁定的 Editor 执行 `-batchmode -nographics -projectPath <checkout> -runTests -testPlatform <EditMode|PlayMode> -testResults <xml> -logFile <log>`。.NET 先运行 `dotnet restore Dotnet/Tests/Tests.csproj --locked-mode`，再运行 `dotnet test Dotnet/Tests/Tests.csproj --no-restore --logger trx`。
