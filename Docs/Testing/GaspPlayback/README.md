# KV 移动与 K125 分层验证

## 当前预览角色 · Starter Armature

KV 样例、连续移动验证和 GASP 专项使用 `Assets/KvLocalHumanoid/Armature.fbx`。沿用其 Humanoid Avatar 和现有右手武器挂点。GASP 专项在角色副本上播放 Starter 专用的 Generic 曲线，逐条检查左大腿旋转路径。Superhero 资产和专属绑定测试保留。

复现 GASP 专项时，从私有 `Starter-Pelvis.zip` 定向提取下文列出的十段 `*_InPlace.anim` 至 `Assets/KvLocalHumanoid/GaspStarter/`，每段改为目录名加 `.anim`，使用下文四个测试符号。压缩包 SHA-256 为 `d1d5fc2686cd979481c06245e1ecaf7b6c6e7e48dba2e9fb00bb84aa07a99ab1`。普通 Humanoid 预览沿用 [Starter 输入清单](../HumanoidStride/README.md)。

Unity 6000.7.0b11 PlayMode 146/146，默认 EditMode 32/32，退出码均为 0。10 段逐骨骼对照的最大位置误差为 0.00357 mm，8 组攻击分层的腿、骨盆和头颈局部角误差为 0°，三条起停换向路线均通过。双视角 MP4 采集自左脚版前转后 Pivot 叠加 K125。世界空间滑步和 KCC 碰撞未在本轮验证。

## 历史记录 · Superhero Male 实验

Unity 6000.7.0b11，代码 d1840b8c3dfdeaed8e5b98d5c9969609bc0a08d7。仅 Editor 沙盒。沿用 ClipPlayback，未改变角色 Prefab、Avatar 导入设置、KV Runtime 或 KCC。

## 复现

1. 使用完整检出，保留现有角色回归夹具，并准备本地 Humanoid、Knight 和 Move 预览输入。GASP 使用许可待核实，仅限有权限的私有研究环境。公开检出不包含这些输入。
2. 在 Assets/KvLocalHumanoid/GaspKV 下仅放 Superhero 骨架的 Generic 原地曲线。取各自目录内的 *_InPlace.anim，改为目录名加 .anim。需要 Loop_F、Loop_B，以及 Start_F、Stop_F、Pivot_F_B、Pivot_B_F 分别追加 _Lfoot 和 _Rfoot 的八段。不能混用带根位移版本。
3. 临时开启 KV_HUMANOID_PREVIEW、KV_KNIGHT_PREVIEW、KV_MOVE_PREVIEW、KV_GASP_PREVIEW 四个脚本符号。执行 Unity -batchmode -nographics -projectPath "$PWD" -runTests -testPlatform PlayMode -testResults /tmp/play.xml -logFile /tmp/play.log。加 -testFilter Gasp_ 可仅跑专项。关闭四个符号后将 PlayMode 改为 EditMode，另存 XML 和日志。默认配置不会发现这 12 个专项用例。
4. 可将 KV_GASP_CAPTURE 指向空的可写目录，分层测试会写八份逐帧网格，预留至少 65 MB。视频使用该次专项测试的网格离线绘制，六个独立片段各取前 2.4 秒，两个机位同步播放。视频未演示连续调度路线。

## 结果与边界

- 默认脚本符号下 EditMode 32/32，Unity 日志记录退出码 0。布局检查在回归夹具恢复期间检查 163 个资产文件，0 违规。
- PlayMode 146/146，退出码 0。以 60 Hz 及末帧检查 10 段 KV 输出与 Unity SampleAnimation，最大世界位置差 0.00378 mm 以内，局部角差在 Quaternion.Angle 精度下为 0。两路使用同一套离线曲线，不能证明与 UE 原始动作一致。
- 8 组分层分别覆盖起停和双向换向的左右版本。K125 经 Humanoid 实例采样为临时旋转曲线，在独立 Generic 实例叠加脊柱子树，排除颈部及其全部后代。骨盆、双腿、头颈局部角差为 0，满权重双臂抽检与攻击一致，退层后恢复，右手挂点相对位置偏差低于 0.001 mm。头颈世界朝向仍会受胸部影响。
- 三次七段路线均为起跑 → 前跑 → 前转后 → 后跑 → 后转前 → 前跑 → 急停。固定左右版本各一次，自动路线固定左版起跑，后续选择右、右、左。以双侧大腿、小腿、足部局部角差平方和选择过渡片段首帧及循环入口。过渡 0.15 秒，切换起点偏差低于 0.1°，单步峰值 26.40° 以内。90° 门槛只拦截严重突变，仍需检查速度连续性。
- 未验证带世界位移的脚底滑动、真实接触相位、碰撞或手感。下一步对齐 Motion.csv 与交叠时间，重建世界空间足底轨迹，比较左右候选在支撑窗口的滑移。文件名不等同于接地标签。
