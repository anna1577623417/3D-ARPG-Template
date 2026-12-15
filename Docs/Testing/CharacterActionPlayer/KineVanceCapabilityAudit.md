# KineVance 功能盘点 · 2026-12-10

评估对象为 PR #32 的 500c0bb 加上本批角色入口。目标为项目内可复用的 ARPG 动画系统。基础清单按单角色播放、组合和制作闭环选取；高级清单按研究路线选取。每行权重不同，行数仅用于展示覆盖范围。已验证指该行划定的能力有真实测试；部分指已有子集；缺口指当前候选尚无对应交付。

参照 A 为本次所附 Animancer Pro v8.0.0.unitypackage，SHA-256 db716d05b9e529ce9e08bb3aa801fe90defb3567c3ec4e5ba8855ecb257af816。包内 Package.json 申明 com.kybernetik.animancer 8.0.0。gzip 完整性检查通过，读取 776 个 pathname 记录，按路径首行统计 383 个 C# 文件。表中类型、工具和示例名称仅用于定位能力，未运行 Animancer 或对其进行性能排名。参照 K 为[整理版 KV 研究书](https://github.com/anna1577623417/3D-ARPG-Template/tree/34971d30b4b18f55bcbd2ecb87c2680323b0250e/Knowledge/Research/Animation/KineVance/Edited/KineVanceResearchBook/01_Book)。章节属于候选设计。源码及商业包均未从该附件复制到工程。

| 基础能力及口径 | A 包参照 | K 章节 | 当前 KV 与验收边界 |
| --- | --- | --- | --- |
| 1. 专用 Animator 绑定、创建及回收自有图 | AnimancerGraph / GraphCleanup | 01.03、07.01 | 已验证。重复绑定拒绝、停用释放。仅覆盖无 Controller、关闭根运动的路径。 |
| 2. 单次 Clip 播放、Seek、Stop | ClipState | 02.01 | 已验证。单输入绝对采样和末帧姿态有断言。 |
| 3. 通用循环、速度、暂停、方向 | ClipState、速度 Inspector | 02.01、03.03 | 部分。混合输入可循环，Action 可暂停及时间映射；独立 Play 拒绝循环 Clip，通用倒放与负速率未交付。 |
| 4. 运行时实例与可复用句柄 | AnimancerStateDictionary | 02.01 | 部分。Action ID 在绑定内有效；通用播放句柄、复用与跨图失效规则待建。 |
| 5. 中断式线性交叉淡变 | FadeGroup | 02.02 | 已验证。连续改选目标时保留当前贡献权重并清除闲置输入。 |
| 6. 一维移动混合 | LinearMixerState | 02.04 | 部分。双速度样本已验；任意 N 个阈值或可配置样本表待建。 |
| 7. 二维移动混合 | CartesianMixerState、方向 Mixer | 02.04 | 部分。Idle 加四方向有实测；任意二维样本布点待建。 |
| 8. 多动画同步 | TimeSynchronizer | 02.05 | 部分。双 Clip 共用步态相位有测试；多层同步、停步与转身同步待验。 |
| 9. 事件与回执 | AnimancerEvent.Sequence / Dispatcher | 03.03、04.03 | 部分。单调动作 Marker、取消、末端顺序已验；循环跨越与多源脚步去重待建。原生 AnimationEvent 当前由绑定拒绝。 |
| 10. 动作时间到动画采样 | 状态时间与速度控制；不推定有相同积分算法 | 03.02–03.03 | 已验证。归一化积分映射到 Clip 子区间，时钟与姿态分离。 |
| 11. 可保存、复用的配置资产 | TransitionLibraryDefinition、MixerTransition | 02.01、05.03 | 缺口。现有调用传参，缺少可复用的动作动画配置、导入校验和可视化编辑链。 |
| 12. 隔离预览与基础调试 | TransitionPreviewWindow、AnimancerGraphDrawer | 05.01–05.04 | 部分。专用预览 Rig、手动拖动采样和实验面板可用；任意目标角色、实时层权重及事件轨道未形成统一工具。 |

基础盘点为 **4 项已验证、7 项部分覆盖、1 项缺口**。按此细分，当前适合做专用角色的确定性动画逻辑，设计师独立配置第二套动作仍需代码支持。

| 高级能力 | A 包参照或证据边界 | K 章节 | 当前 KV |
| --- | --- | --- | --- |
| 角色对接、可中断动作生命周期 | FSM 输入缓冲与状态机为对照样例；游戏侧终态契约属项目自定义 | 03.02、04.01–02 | 部分。首个角色组件负责完成与取消回执；移动图恢复、动作替换和技能决策尚需独立集成。 |
| 多层、加法与逐骨骼 Mask | Layer、WeightedMaskLayers | 02.06 | 缺口。尚无上下半身叠加或逐骨骼覆盖验收。 |
| Controller / 外部 Graph 互操作 | ControllerState、PlayableOutputRefresher | 01.03、07.01 | 缺口。尚无借用图或 RigBuilder 生命周期测试。 |
| IK、脚锁与脚滑反馈 | RaycastFootIK、TwoBoneIK 示例 | 02.05–06 | 部分。已有支撑期滑距计算；足部接触标定、地面 IK 和校正反馈待建。 |
| 位移、根运动、碰撞裁决 | RedirectRootMotion 系列示例 | 03.04–06 | 缺口。当前专用 Animator 关闭根运动；MotionProfile 与 KCC 裁决属于跨系统工程。 |
| 惯性化、姿态历史与速度连续 | 本次路径盘点未建立直接对等项 | 02.03 | 缺口。权重连续已经实测，骨骼速度连续待实现。 |
| Motion Matching 特征烘焙、搜索、过渡 | 本次路径盘点未建立直接对等项 | 06.01–02 | 缺口。优先验证参考搜索确定性，再评估是否需要优化。 |
| 动作库、图形编辑、过渡诊断 | Transition Library 编辑器、预览与图检查器 | 05.01–04 | 部分。现有 Lab 能复现特定交接；节点创作、批量配置和角色可视化 QA 待建。 |
| 商用交付与负载预算 | 包内 Runtime、Editor、Samples 分区；未实测其性能 | 07.01–03 | 部分。有真实回归与证据交接；缺少多角色帧耗时、GC、长时内存曲线及独立包安装验收。 |

高级盘点为 **4 项部分覆盖、5 项缺口**。没有端到端通过的高级整项。网络同步、布料和面部表情等未纳入本次 ARPG 身体动画口径。

## 施工顺序

1. 整合正式角色入口与移动输出。走跑中启动 Punch，完成或取消后回到原步态；回调触发新动作时旧动作不得夺回输出。使用真实 Prefab 从游戏侧入口验证。
2. 定义最小动作配置资产，将 Clip、区间、速率、Marker 和预览校验连在一起。用第二个动作验证无需修改 C# 即可配置。
3. 由玩法样例决定通用循环、N 点 Mixer、上半身 Mask 的优先级。先以移动中上半身攻击验收；IK、惯性化和 Motion Matching 需各有可衡量的问题和性能预算。
