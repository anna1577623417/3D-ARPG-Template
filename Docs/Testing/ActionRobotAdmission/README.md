# ACTION-05 免费角色素材准入

选择 Tomás Laulhé（Quaternius）的 RobotExpressive，分发方注明 CC0 1.0；Don McCurdy 的形态键、格式及材质调整见[上游说明副本](UpstreamLicense.md)。固定[来源与原件](https://github.com/mrdoob/three.js/tree/9bf6d406a111e04d3cd7bb0bf772e5f575842420/examples/models/gltf/RobotExpressive)及[CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/)。使用此角色做工程准入样本，美术定稿与角色身份另行决定。

GLB SHA-256 为 047f5e5fb3bb6d378bd1df16ca6137f2a596c99b3a1b5690b4020c05aaf6f319。用 Blender 4.3.2 导入原件，保留同一骨架的 Walking、Running、Punch 三条 NLA 动作，导出 FBX（不添加叶骨、不导出所有 Actions、禁用动画简化）。FBX SHA-256 为 d802a6f65d939911e064d2fd010a26e8d8c384c4567351f94b4ae98d2c330afd。

Blender 回读导出的 FBX，确认 43 根骨骼及 3 段具有变化曲线的骨骼动画。[逐段记录](FbxInspection.txt)。PlayMode 准入用例检查 Generic Avatar、循环标志、独占 Animator、真实右上臂姿态变化、末端 Marker、旧命令拒绝、同相位恢复。测试相位是控制输入；脚接触标定和主观观感需另行验收。Unity 第一轮因无有效许可证退出，待手机授权后复验。

## 干净环境恢复

已生成的 FBX 在 Assets/ThirdParty/Quaternius/RobotExpressive 下。若需要从原件重新生成，以 Blender 后台模式执行 ConvertRobot.py，在 -- 后依次传入原件 GLB 和输出 FBX。一次性 Unity 配置脚本见 RobotImportSetup.cs.txt：必要时临时放入 Assets/Editor 并去掉 .txt，调用 -executeMethod RobotImportSetup.Configure。它配置 Generic Avatar，Walking 与 Running 循环、Punch 单次播放。完成后移出临时脚本，保留模型 importer 的 .meta。可用 PlayMode 过滤 Arpg.Tests.Animation.RobotExpressiveTests 单独重跑。纯 C# 本批运行 20/20 通过，退出 0，见 Dotnet.trx。

## Unity 授权后验证

实测源码 803c952c0a6e98d852ae3a84423a1e1729d208c2。导入设置已写入 FBX 的 .meta，真实角色用例已通过。
PASS EditMode: 31 cases, 0 added
PASS PlayMode: 29 cases, 1 added
PASS Dotnet: 20 cases, 0 added
Layout: 106 asset files, 0 violations
