# KV · Superhero Male 人形测试角色

测试提交 e20bd5985e1546a1632cd008a7d09d2518785a25，基于 experiment/kv-evaluation 的 3b8f4072620daafd08add8764f408b94b805b4e7。Unity 6000.7.0b11，Built-in Standard。变更限于测试角色和预览，未替换 Generic 沙盒或改变 Runtime。

[官方 Standard 包](https://quaternius.itch.io/universal-base-characters)，上传项目 15861669。只提取 Base Characters/Unity/Superhero_Male_FullBody.fbx 与 License_Standard.txt，原文 CC0 1.0 随模型保存在 Assets/ThirdParty/Quaternius/SuperheroMale。未使用 Source。白、橙、蓝、红四个变体位于 Assets/Arpg/Content/Characters/SuperheroMale，共用 FBX、三份 Mesh、单一 Avatar，无控制器。合计 855112 字节含 meta。播放入口 SuperheroRigTests.Player。

## 验证
- 原始 FBX 7233 控制点、14318 三角形。bones.csv 列出 69 个命名节点，包括 3 个网格、Armature、root、52 个 Humanoid 映射、12 个末端。左右眼及 Jaw 无独立映射，未找到单独 Twist 或 IK 链。直接枚举检索不涵盖动态访问。原始身体有 5577 个控制点的权重和偏差大于 0.001，275 个超过四个影响，原件未改。导入后 8477 个渲染顶点，Unity 四权重读回最大和误差 1.23e-7。未据此推断所有姿势无形变。
- RigProbe 手动 PlayableGraph 60 Hz 含末端共 827 个时刻，12 段 Humanoid。未发现非有限值，禁用根运动时 Animator 位移为零。最低点约 -5.60 cm（蓄力释放），非脚底锁定测试。脚底、手指和肩部自然度待人工验收。
- 扩展 PlayMode 134/134，EditMode 32/32，退出均为 0，见 NUnit XML。前跑、后跑、跳跃叠加默认轻攻击，混合腿部与手臂角误差日志均为 0。PreviewHandProp 以右手及四指校准，测试包含挂点姿态与启停。区域导出改为遍历全部蒙皮，避免只读眉毛。
- 复现需完整检出和合法的本地 KvLocalHumanoid 私有输入。参照 ../DefaultLight 与 ../ContinuousMove，临时 Assets/csc.rsp 三行分别为 -define:KV_HUMANOID_PREVIEW、-define:KV_KNIGHT_PREVIEW、-define:KV_MOVE_PREVIEW，不能覆盖已有文件。KV_KNIGHT_CAPTURE 指向空目录。运行 -batchmode -nographics -runTests -testPlatform PlayMode -testResults <绝对路径>。移除临时开关后运行 EditMode。默认套件不包含全部私有案例。
- RobotExpressive 独立回归及 Marker 编辑器夹具保持原样。现有依赖未发现需要迁移的独立 KCC、MotionProfile、战斗判定和双手 IK。旧 Starter 专用 GASP Generic 曲线未转换，不能按 Humanoid 处理。未做 GPU 实机验证。
- [原 Starter 来源](https://github.com/Unity-Technologies/com.unity.multiplayer.samples.bitesize/tree/215156271b77e451c36a90410dee8a641e3e89b9/Basic/ClientDriven/Assets/StarterAssets/ThirdPersonController/Character/Models) 的 FBX 哈希一致但 meta 不同。保留现用 Armature 和私有恢复包，禁止上传公开库。Md_Char_Low_Poly_Man 仍为 12 个动画的源 Avatar。远程精确恢复未通过，不删除。
 [双视角 K125 预览](Superhero-K125.mp4) 为 Unity 测试网格的离线着色回放，30 fps，非实时屏幕录像。
