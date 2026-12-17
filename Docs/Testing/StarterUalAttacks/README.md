# Starter 攻击样本 · Universal Animation Library 1 与 2

Starter 演示使用 Quaternius 原地 Humanoid 动作。退役原 RobotExpressive Punch 到 Starter 的 QuickJab 手臂重定向方案。RobotExpressive 原有 QuickJab 继续作为动作时钟、标记和角色回调的回归夹具。

|动作源|Unity 动画资产|使用范围|
|---|---|---|
|UAL1 Punch_Jab|ANIM_UalPunchJab|Starter 刺拳候选，替代旧 QuickJab 演示|
|UAL1 Punch_Cross|ANIM_UalPunchCross|后手直拳，比较左右臂和击打姿态|
|UAL2 Melee_Hook|ANIM_UalMeleeHook|摆拳，用于验证横向攻击和姿态过渡|
|UAL2 Sword_Heavy_Combo|ANIM_UalSwordHeavyCombo|重剑连段。用裸手先核对身体动作，需另配武器挂点和动作阶段|
|UAL2 Sword_Regular_B|ANIM_UalSwordRegularB|普通剑连段的第二击，单片约 0.533 s|

素材源与原包哈希见 [Quaternius 归档](../../../Knowledge/Research/Animation/KineVance/Attachments/Quaternius/README.md)。项目只导入本批五条导出的 Unity Clip，完整 ZIP 继续留在知识库。发布资源包括包内 CC0 文本和动画资产的 .meta。五段均以单次动画导入。命中、取消窗、连击、装备和 KCC 位移继续由角色与动作配置决定。原 QuickJab 的 0.35 秒和动作标记没有迁入新刺拳。

复拍的 Starter 模型来自既有私有验证环境。新动画尚待接入正式动作入口、攻击后移动恢复、剑握持和命中验收。

## Starter 实测

Unity 6000.7.0b11 识别两包各 43 个 Take。四条所选动作在 Starter 上共采 328 帧，分别观察斜侧与侧面。根节点固定，预览为原地版。刺拳主要前伸左手，后手直拳主要前伸右手。摆拳是 0.467 s 源段，UAL2 另有 Melee_Hook_Rec，当前只引入攻击片段。完整退场需要另行选配恢复或淡变。剑连段 4.333 s，以单片保留，同时记为长动作候选。

移除两个源 FBX 后，Unity 回读五个 .anim，均为 Humanoid、无循环、无原生事件、无资产依赖。原包归档完整，未把全部动画与 Root Motion 变体加入 Assets。

[Starter 四条攻击预览（私有仓库）](https://github.com/anna1577623417/GASP-Animation-Library/tree/95bcc82ea667b3dfce032e19cc51efc9fafc00ca/Reports/StarterUalAttacks)

## 普通剑连段第二击

只引入 UAL2 的独立 Take `Sword_Regular_B`，不复制完整 `Sword_Regular_Combo`。用同一个 Starter Avatar 以 30 Hz 比较脊柱、胸、双臂与两侧大腿的局部旋转。B 段与完整 3 秒连段第 0.467 秒起的时间窗最吻合，平均关节角差 0.43°。独立 Take 时长为 0.533 秒。匹配数据见 [ComboMatch.csv](ComboMatch.csv)。

[第二击单独预览（私有仓库）](https://github.com/anna1577623417/GASP-Animation-Library/raw/8332bff51f9ace7af9753eb6609939315306e3eb/Reports/StarterUalAttacks/ComboSecond/Starter-UAL2-Sword-Combo-Second-Strike.mp4?download=1)

最终五条资产的隔离工程回归使用 Unity 6000.7.0b11。EditMode 32/32、PlayMode 56/56。目录治理扫描 187 个文件，0 违规。

## Starter 移动演示的默认刺拳

后续 Starter 移动预览使用 `ANIM_UalPunchJab`，停用旧的手臂重定向版 QuickJab。Unity 6000.7.0b11 在 Starter 上采样新版约 0.867 秒的全身动作，完成呼吸待机、刺拳、恢复前跑两段预览。第二段只将刺拳放慢至四分之一速。前跑使用实验轨迹，正式动作入口、命中窗口和碰撞仍待验收。

[下载 Starter 刺拳与前跑 MP4（私有仓库）](https://github.com/anna1577623417/GASP-Animation-Library/raw/c3fb3a1490c0d385dc103ac419651c0f6eb9a63c/Reports/StarterNativePunch/Starter-Punch-Jab-and-Run.mp4?download=1)
