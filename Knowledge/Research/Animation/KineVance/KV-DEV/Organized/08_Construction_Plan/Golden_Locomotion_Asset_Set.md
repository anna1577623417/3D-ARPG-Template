# 先选能证明问题的样本

**SOURCE，引用主线 bc39889。** 先以仓库内 RobotExpressive 做可再现的兼容基准。演示默认仍是 Starter。两套骨架不可互换。以下固定身份取自 Assets/ThirdParty/Quaternius/RobotExpressive/MDL_RobotExpressive.fbx.meta 和角色 Prefab。原 GLB 的 CC0 记录与转换过程见 Docs/Testing/ActionRobotAdmission。FBX GUID 为 c5db79dfe93337168a2ad9d9a5f80569，Generic、globalScale 1、avatarSetup 1。导入字段不能证明跨 Avatar 可重定向。表中米每秒为角色阈值。

|基准片段|fileID、导入帧、循环|消费者与支撑证据|失效处理|
|---|---|---|---|
|Idle|7400004，0–80，是|0 m/s。占位周期只对照旧输出，不发脚步|缺 Idle 阻断该基准|
|Walking|8775798727279558378，0–23，是|2 m/s。左右落脚与离地依次 (0,11,11,19)/23|可缺 Walk 的对照角色走 Idle/Run 两档|
|Running|−3935697523693296707，0–23，是|4 m/s。同序 (7,19,9,20)/23。与走共相位，不保证同支撑|无 Run 则限制该角色速度档，不能报跑步通过|
|Punch|−4423720484003256081，0–20，否|SO_Punch 全段与 SO_QuickJab 裁剪，测全身接管和遮罩，非接地样本|缺片拒绝请求，不借用别的骨架|

标记来源为 CharacterGaitSamples 092fc0b 的人工观察，原生速度和真实 KCC 位移 Unknown。先核对旧行为，不能当作米制步幅标定。四个片段可以验证读取和输出，不能验证专用起停。

## 私有档案的隔离研究

[逐片候选表](Golden_Candidates.csv) 把起跑、急停、90° 和 180° 左右方向与脚位区别记录，另列反向 Pivot、辅助斜行、冲刺、跳跃与落地。表中的范围是实际历史剪辑使用的源秒，未裁剪的整段末位移不能除以剪辑时长。它们来自私库 GASP-Animation-Library 快照 2a69c0c 的 Reports 下的 StraightReversal/recipe.csv、StarterGaspJump 的 Selection、Recipe、Measurements 与 Run03 的 Source。版本采用该提交，片段以同名 ID 定位。原始哈希留在受控清单。未给出的 Unity GUID、重定向后比例、Avatar 版本、接缝、可信承重、实际运动均为 Unknown。Starter 的历史曲线仅支持该次骨架，重定向后须重验。没有用新生成 GUID 填表。

- **首批**只看 Idle、Run、Start_F 与 Stop_F 各两脚，取直线转身左右各两脚做后续验收样本。WalkFL、FR 是斜向，不能当正走。若要由静止转身起跑，另查 LocomotionTransitions/Selection.csv 与 Selection180.csv 的 Reface，验证进速条件。缺原地转身专片时明确降级。
- **对照**用原路线中的紧弧 Arc 和锁向 Pivot 作为错误选择样本。前者可能真的转了约 174°，后者移动方向变了 180°。两者都不能证明原路转身。启动时无有效支撑标签则用姿态或固定安全入口并记录降级，不把 Lfoot 当作实测。
- **战斗**用 K125 轻击（MotionIndex.csv，abc8a6e598f141d4795c3393460c5609，原索引 1.4333 s），保留 K103 作为不同节奏对照，头颈随移动。两者 loop、当前 Avatar 绑定与位移待查。缺合法输入时由同骨架 Punch 验证回调，不能声称测过持剑手势。
- **空中**保留 K007 单片和 Jump 分段两种回归语境。跑跳原片在顶点后有很长下坠，历史拼接按相位裁剪，不能把尾段负高度直接交给游戏重力。Slide 与 Roll 有参考面穿入风险，先核脚底和地面定义。

私有样本全部 LicensePending，公开交付禁入。仅用既有数据核对，不下载、发布源素材或复制第三方实现。准入需要逐项核源、授权范围、Clip 哈希、导入器、Rig/Avatar、单位、首尾、接触、重定向和失败样本。只有样本足以区分新故障时才扩展，避免机械凑够 25 条。见 [许可登记](../04_References/License_Provenance.md)。
