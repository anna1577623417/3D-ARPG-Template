# 术语按使用场景查

|词|含义与最常见误读|
|---|---|
|KV / KineVance|动画运行、求值及制作工具。Animator 是输出目标，控制权归建图者|
|AP / ACD|AP 是早期 AnimationProfile 概念。当前类型名 ActionClipDefinition，目标为共享素材定义。新版职责需迁移验证|
|AD / ADS / ADTL|单个动作定义、动作执行体系和动作时间轴。正式战斗判定由业务规则给出|
|LMX / LOC|前者为混合与高级移动动画研究，后者是围绕真实角色问题编排的验证专题|
|Binding / Request / Plan / Instance|绑定描述用途，请求说明本次使用，计划为解析结果，实例有时间和代次。同一 Clip 不等于同一播放|
|Clip / Segment / Action|源片位置、有效片段位置与逻辑动作进度。归一化值需带域。源秒要乘原片秒数|
|RealSeconds / Tick / Evaluate|墙钟秒、逻辑推进步和图求值。暂停时仍能显示，采样次数不代表逻辑步数|
|Gait / Strike / ToeOff|共同周期相位、落脚与离地。跨圈支撑按环形半开区间处理。接触标签不保证承重|
|Marker / Window|语义瞬间与持续区间。旧动作点不直接换成素材点，显示名不充当稳定身份|
|Root / Pelvis / MotionProfile / KCC|原始整体运动、局部身体运动、计划运动曲线、处理碰撞与接地的角色控制器。真实移动每段只应用一次|
|Facing / Aim / Travel|角色朝向、瞄准方向与实际移动方向。锁定时可以不同|
|Turn / Arc / Reface / Pivot|按本库语境，直线折返、弧转、调整面向再起步、改变运动方向的制动换脚。原素材的 Pivot_F_B 可以保持身体面向|
|HalfLife / T90|阶跃误差减半与消除九成所用秒数。单级指数时 T90 约为半衰期的 3.322 倍|
|Pose Match / Inertialization / Foot Lock|选接近的姿态入口、延续并衰减姿态和速度差、约束可信支撑点。三者针对不同误差|
|MM / DBG / ELS|Motion Matching、诊断与回放、求值及可见性研究。后两者只读诊断与调度优化须分开|
|DCS / DC / WP / AT|策划能力组、制作能力、工作包和验收。编号按原卷或本次专项区分|
