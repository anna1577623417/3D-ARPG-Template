---
id: KV-REF-UAL-20261217
title: Quaternius Universal Animation Library 原始素材归档
type: Research
topic: Animation
status: Draft
source_agent: ChatGPT
created: 2026-12-17
updated: 2026-12-17
implementation_status: NotStarted
---

# Universal Animation Library 1 & 2 (Standard)

**归档状态：已上传并核验。** 两份 ZIP 的 Git blob、SHA-256、CRC 和包内 CC0 文本已复核。

| 原始文件名 | Bytes | SHA-256 |
| --- | ---: | --- |
| Universal Animation Library[Standard].zip | 15904933 | `cc73fc4e495b82958207316596317a3f40b9fa38065bde1027937452da537724` |
| Universal Animation Library 2[Standard].zip | 18735003 | `4008ea208a604773a2b2177d965f0f5d3195498b5bf838c3f5785d68e95f2a68` |

来源：用户提供的原始 ZIP；作者 Quaternius；两个包内 License.txt 和 README.txt 均注明 CC0 1.0 Universal（https://creativecommons.org/publicdomain/zero/1.0/）。官方动画查看器：https://quaternius.com/animviewer.html 。保留原作者说明及许可文本。不得将个人购买凭据、密钥或其他非公开素材放入公开仓库。

## 原包全量导入规划（保留作历史参考）

原始 ZIP 放在本目录，不进入 Unity Assets。实际使用的 FBX 拟放在现有供应商目录下：
- `Assets/ThirdParty/Quaternius/UniversalAnimationLibrary/Unity/UAL1_Standard.fbx`：原地版本
- `Assets/ThirdParty/Quaternius/UniversalAnimationLibrary/Unity/UAL1_Standard_RM.fbx`：Root Motion 版本
- `Assets/ThirdParty/Quaternius/UniversalAnimationLibrary2/Unity/UAL2_Standard.fbx`：原地版本
- `Assets/ThirdParty/Quaternius/UniversalAnimationLibrary2/Unity/UAL2_Standard_RM.fbx`：Root Motion 版本

UAL2 另有 Female Mannequin，作者说明其不附重复动画，可重定向。原包内 GLB、Blend、其他引擎说明仅归档，暂不导入 Unity。

后续 Codex 先核对现有 RobotExpressive / SuperheroMale 素材、真实 FBX Clip 清单及骨架兼容性，再选 Golden Locomotion 样本；RM 用于轨迹分析及对照，原地版本用于代码驱动运动实验。通过 Unity 导入生成并保留 .meta/GUID，验证 ACD/LMX 所需能力后再接入项目。未授权改变 Runtime、KCC、现有资源或 ACD schema。

## 已导入的攻击样本

当前只提取 Punch_Jab、Punch_Cross、Melee_Hook、Sword_Heavy_Combo、Sword_Regular_B 五条无循环 Humanoid 动画。资产、用途与验证见 [Starter 攻击样本](../../../../../../Docs/Testing/StarterUalAttacks/README.md)。
