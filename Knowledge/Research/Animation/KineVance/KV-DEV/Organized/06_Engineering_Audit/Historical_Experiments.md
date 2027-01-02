# 已有实验分别能证明什么

HISTORICAL。以下从主线报告提取，列出的 SHA 为报告记载的测试版本。只列可辨认的计数。未在本轮复跑这些变体。

|报告|代码 SHA|旧 PlayMode|实验条件和限制|
|---|---|---|---|
|[正式角色动作制作与验收](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/AuthoredCharacterActions/README.md)|6813eeab03899e81a23a955c6b4e7e5d45382b1c|35/35|同源两拳和隔离预览，剔除导致过历史失败，不能省掉释放测试|
|[正式角色的三点速度混合与动作交接](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/CharacterGaitSamples/README.md)|092fc0b506f6b133fd1f9a8fc146fb0f4be4e46e|41/41|Robot 三档速度与二次回调，接触来自人工估计|
|[MOVE-11～15 · 从斜跑起停到八向连续转向](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/MotionIntegration/README.md)|52bae1ab919f30a5695c16cbb4b9b3f47b2b0299|73/73|八向相邻与短输入 80/120 ms，对应测试宿主|
|[MOVE-21～25 · 八向输入成本与重新起步](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/GaitCost/README.md)|725539cf189b8cd9a5e50ffc9319cc78a987e999|84/84|Starter 原地起步与八向成本。未有碰撞|
|[MOVE-36～40 · 隐藏期间的动作时钟、事件和姿态恢复](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/HiddenActions/README.md)|36d435fa695fd2513ccf3845075be509c42a9526|99/99|隐藏时的取消、接招与事件，姿态采样和动作时钟分开|
|[MOVE-41～45 · 重新可见时该显示哪一帧](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/ActionRecovery/README.md)|0ec7d8459330bf1ab863c6d924de3ec031228020|104/104|恢复的第一帧与目标姿态差，不能代替实机体验|
|[MOVE-46～50 · 相机视锥边缘的动作恢复](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/Frustum/README.md)|3f21f5a1690bf7fd7ab882478a6e00044cd44e3e|107/107|正交视锥、固定包围盒，遮挡与多机位另验|
|[MOVE-51～55 · 视锥边缘延迟停采](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/VisibilityGrace/README.md)|d8a0e5375328252e4aaf2cb081ea1aa5be906f70|111/111|短离屏宽限与长离屏成本，未批准默认秒数|
|[MOVE-56～60 · 离屏恢复与批量采样](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/PoseReturn/README.md)|dcc55f7bdbbde316ebe1a6e26a8caefb74e1bc60|115/115|30 Hz 直接同步、全身及双腿过渡，非惯性化|
|[MOVE-61～65 · 正式入口与不等间隔恢复](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/ResidentEntry/README.md)|8c1b1a9b0af36b1a0a4defc011f4bea59c27cd20|121/121|正式入口和不等间隔，比较 100 ms 双腿过渡|
|[MOVE-66～70 · 入镜时保住近地腿](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/SupportReturn/README.md)|fd4660d6e7a27e21313bc3ce3425b72a11f9a9fe|124/124|近地腿直达与另一腿过渡，不等于承重识别|
|[MOVE-71～75 · 同速移动需要重算几次姿态](https://github.com/anna1577623417/3D-ARPG-Template/blob/bc39889b5e898a4b29ac443392e8d474a5f25d40/Docs/Testing/Evaluation/README.md)|3dfeff8e346b7bf581d26f839b2c51cf0e7fd844|130/130|3 m/s、取消或完成，同速重复求值，未更改正式播放器|

合并检查点记录候选 c5be421 的增强 PlayMode 146/146、默认 EditMode 32/32。cf5957a 的 LocomotionRouteTests.cs 是原地与旋转实验，包含 Arc、后跑和重启。后续私有研究 2a69c0c32ba6cad2673cc4dc29b78594a3659912 的 Reports/StraightReversal 才是用户要求的直线折返，四条变体各只反向一次，根横偏小于 1 mm。这里测的是脚本应用的轨迹，不能用于声称脚底误差或 KCC 偏差。更早报告称缺 Jump，私库 bd410c7 已追加起跳与着陆变体，主线仍不附私有动画。
