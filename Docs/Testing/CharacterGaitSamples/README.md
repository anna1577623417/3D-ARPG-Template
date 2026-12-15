# 正式角色的三点速度混合与动作交接

PF_RobotExpressive 的 CharacterActionPlayer 增加了可在 Inspector 编辑的 Gait Samples。三个阈值为 0、2、4 m/s，分别引用同骨架的 Idle、Walking、Running。移动调用方使用 SampleLocomotionSpeed(speed, phase) 提交速度及逻辑步态相位；原有归一化走跑接口保持原语义。动作进行期间由攻击控制 Animator，终态交接恢复最后一次成功采样的输入模式、值及相位。结束回调接下一拳时，移动等最后一段动作退出再恢复。

## 素材与相位

复用 [ACTION-05 已登记的 CC0 来源](../ActionRobotAdmission/README.md)，原始 GLB SHA-256 为 047f5e5fb3bb6d378bd1df16ca6137f2a596c99b3a1b5690b4020c05aaf6f319。以先前的 ConvertRobot.py 转换流程多保留 Idle 轨道，FBX 和 Prefab 保留原资产 GUID。Blender 4.3.2 回读得到 43 根骨骼；Idle、Walking、Running、Punch 分别有 16、50、52、45 条随时间变化的骨骼曲线。

[足骨记录](Feet.txt) 逐帧记录 Foot.L、Foot.R 的世界前后位置及垂直高度。选取接近最低高度的着地与开始抬离地面的帧作为初始标记。从 1 开始计帧，走的左右触地为 1/12 帧、离地为 12/20，跑的左右触地为 8/20、离地为 10/21。归一化取 (帧号 − 1) / 23。Idle 使用均匀相位驱动轻微待机动作。逻辑相位 0 和 0.5 分别映射到各片段的左、右落脚点。脚底接触及足滑仍需视觉验收，阈值为可调整的角色配置。

## 测试范围

纯 C# 结果见 [TRX](Dotnet.trx)，目录检查见 [Layout.txt](Layout.txt)。新增 PlayMode 用例覆盖不同片长和接触标记的三点混合、正式 Prefab 在两个速度区间出拳、结束回调接第二拳，以及第二拳完成和取消后的骨骼姿态恢复。

实测代码 092fc0b506f6b133fd1f9a8fc146fb0f4be4e46e。首次许可预检退出 198，官方 CLI 登录并激活 Personal 后，在 6000.7.0b11 现有工作区全量执行 [EditMode](EditMode.xml) 32/32、[PlayMode](PlayMode.xml) 41/41，两次 Editor 均返回 0。[具名用例回归比对](Comparison.txt) 显示上一批用例全部保留，本批新增 3 项。编译及退出记录见 [Editor.txt](Editor.txt)。本批 .NET 20/20，目录治理 123 个资源文件、0 违规。当前 FBX SHA-256 为 364e0d9dde3419448ca811d8d2a4072dc8c0d3222ca36a17459ffeb4c2e0c01e。

## 下一批

建立角色移动预览入口，提供速度与相位输入；从同一入口触发出拳、取消与接拳；输出可在手机核对的真实姿态序列，并据此复核接触帧。可视化结果与自动回归分别记录。LTS 差异仍待单独复验。
