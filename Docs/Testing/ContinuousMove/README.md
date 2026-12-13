# MOVE-01～05 · 连续方向与上层打断

[环形输入](KV-FullTurn-LightAttack.mp4) · [前后急反向](KV-Reversal-LightAttack.mp4) · [取消、重播与替换](KV-Turn-Cancel-Replay.mp4)

测试提交 fe67b4b72f5acef428b4372ae2b6b099c302a4b6，基于 #47。保留 K125、MASK-02、Starter Armature 和冻结的道具挂点。没有更改运行时算法。当前四向合成器能维持相位，但在前后反向时会立即切换姿态，不能直接作为平滑转向验收。

## 如何读视频

每条 96 帧实际 Unity 蒙皮采样，30 Hz，先侧面常速 3.2 秒，再斜前方半速。上排蓝色是纯移动，中排橙色是当前动作单独采样（非播放期保持首帧或终帧），下排是实际混合。着色代表遮罩分区，淡变看权重。方向盘是角色局部输入，0° 前、90° 右。模型原地播放，无世界平移或旋转。画面为离线诊断渲染。

- [Circle](Circle.csv) 从前方向右转满一圈，第 9 帧启动轻击。底部显示四个跑步权重。
- [Reverse](Reverse.csv) 第 26 帧（0.87 秒）从前切后，第 62 帧（2.07 秒）回前。对比第 25→26 帧及 61→62 帧，两脚中较大的单帧位置差分别达 0.677、0.615 米。连续环形输入峰值 0.158 米。测量点为脚踝相对骨盆，含摆动脚，不能解释为世界滑步距离。上下层腿部一致，突变已存在于底层。
- [Restart](Restart.csv) 第 3 帧启动，第 5 帧淡入时取消，第 12 帧再启动，第 24 帧同 Clip 重播，第 38 帧切 K103。共四个实例。测试用 20% 和 80% 两处探针 Marker，分别在第 21、33、47、71 帧交付，没有收到取消实例的后续 Marker。

## 判定

1. **MOVE-01 PASS（采样）**。K006 和 K016～023 的 GUID 与图鉴一致，九个导入配置引用同一源 Avatar。待机 2.667 秒，跑步 0.8 秒。每周期采 24 帧，取每侧脚踝最低点上下文中不高于最低点加 2 cm 的连续区间，跨零按模 24 处理。[触地估计](Contacts.csv) 的 out 为首个离开窗口的帧。前跑左、右入窗为 11、23，后跑为 10、22。人工接触判定仍待验。
2. **MOVE-02 PASS（权重）**。[扫角数据](Sweep.csv) 正向满速一圈，反向半速一圈，再回零，共 1347 帧，权重非负、和误差最大约 1e-7。半速时正向跑步权重 50%，斜向 70.71%，差 20.71 个百分点，来自绝对值之和归一化，不能换算成实际速度增幅。[原始斜跑对照](Diagonal.csv) 用同相位两脚位置比较四向合成与独立素材，右前、右后、左后、左前平均差约 20.0、18.6、3.7、23.0 cm。需复核左前素材及相位，距离本身不能证明哪一方正确。
3. **MOVE-03 PASS（时钟）**。按两次触地估计映射公共相位。30/60/120 Hz 共同采样点，图中最后一个输入 R 的归一化播放时间环距最大 3.73e-8，左脚位置差小于 1 mm。[计算结果与接触窗轨迹](Metrics.txt) 可用 python audit.py 复算。原地急转的姿态连续性另列 P1。
4. **MOVE-04 PASS（测试组合）**。同一播放图持续驱动移动与遮罩。逐帧比较六处腿脚局部旋转，报告精度下最大差 0°。检查满权重的右上臂、失效 ID、旧事件、最终权重归零和摆臂恢复。测试直接组合 ActionClock、ActionMarkerCursor 和 ClipPlayback。未贯通正式 CharacterActionPlayer 的方向输入，未验证真实业务事件分发。
5. **MOVE-05** 见三条视频和报告。实际手感、头部自然度、脚滑为 PENDING MANUAL VALIDATION。没有实现八向混合器、缓动、Look、KCC 或打包。

## 复现与审计

Unity 6000.7.0b11。[PlayMode 66](PlayMode.xml)、[EditMode 32](EditMode.xml)、[.NET 20](Dotnet.trx) 均退出 0。[日志](Editor.txt) · [增量回归](Regression.txt) · [静态检查](Layout.txt)。[首次探测](Probe.xml) 退出 2，循环素材误用 Play。改为 SetSpeedBlend 以权重 1 采样并保留播放限制，随后全量复测。复用缓存，未在干净机器验证。

沿用 [K125 本地准备](../DefaultLight/README.md)，加上 K006 和原始 meta。[输入散列](Inputs.sha256)。临时 csc.rsp 再加一行 -define:KV_MOVE_PREVIEW。KV_MOVE_CAPTURE 指向空目录，运行完整 PlayMode，确认四个 Move_ 用例。解压 [Renderer.zip](Renderer.zip)，使用上批渲染依赖和本地贴图，执行 g++ -O3 -shared -fPIC render.cpp -o render.so 和 python render.py "$KV_MOVE_CAPTURE" movies。私有输入、UV 和逐帧几何不得推送。结束移出临时响应文件和 meta。
Probe.xml 仅移除了失败调用栈中的行尾空格，保留原始失败结果。
