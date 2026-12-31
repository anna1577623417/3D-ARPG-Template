# KV 动画联调

汇总 #98 与后续 KV 工作，覆盖 Starter 跑攻衔接、ACD 预览、LMX 地面路线和多角色采样。正式角色在动作完成或取消回调中可将姿态交给接续动作，防止旧动作恢复覆盖新动作。同一动作派发期间限制嵌套推进。

- 编辑器支持检查片段时间映射与复用，沙盒验证步态、转向、支撑脚、滑步诊断、离屏恢复与错帧。
- Move 71～80 新增三档加法权重测试，Starter 对照实验在隔离工程中完成。额外躯干层仍为实验，未开放正式第三层接口。多相机、距离切档和近战升频留待后续。
- Unity 6000.7.0b11 代码提交 1871b6d 通过 EditMode 67、PlayMode 189、.NET 30。独立 Starter 复演额外验证 1 项，未计入主套件。
- 不含第三方模型、动画或视频。ADS 时间轴与事件统一留待 ADS，MM 最后处理。详见 Docs/Testing/KvAnimationCheckpoint/README.md。

## kv-v0.2.0 验收边界

|Move|结果|
|---|---|
|71|核对 main 864c4b5、#98 968f266、分频修正 d6aee03 与报告 eba949d 的祖先链。|
|72|区分正式角色交接、预览编辑器和沙盒求值策略。|
|73|用 Unity 原生三输入混合器测试基础、覆盖与加法顺序。|
|74|加法权重 0、0.5、1 分别验证增量和输出释放。|
|75|Starter A 固定根节点，GASP Run F20～39，30 Hz，123 帧。|
|76|B 用 KV 遮罩播放 UAL Jab 和 Cross，排除颈部子树。|
|77|C 在 B 的图上由隔离探针接入第三输入，为脊柱添加正弦权重的局部旋转，峰值约 15°。|
|78|同帧对 A 测双腿六关节最大位置差 0 mm，颈部局部角差 0°。淡出后双手偏差低于 0.5 mm。未测世界视线、地面滑移或命中。|
|79|按用例对照上批，新增三项，无缺失。独立探针过滤器另复跑这三项并执行一次角色实验。|
|80|整理下表和发行说明，以 main 合并树再次回归作为打标条件。|

复演使用本地授权素材，Unity BakeMesh 后离线栅格化。公共检出可执行 ThreeLayerProbe，无法单独重建 Starter 影片。见[分频](../KvPoseCadence/README.md)、[生命周期](../KvActorLifetime/README.md)、[滑步诊断](../KvSlipDebugger/README.md)、[定义复用](../KvClipReuse/README.md)。

## 研究书逐章对照

按研究书 01_Book 原编号列示本次可支持的结论，不以章节数折算完成率。

|章节|证据范围或缺口|
|---|---|
|01-01_产品边界与历史起点|产品范围仍限动画联调|
|01-02_Animancerv8源码研究的边界与证据|资料边界，本批未引入第三方插件|
|01-03_动画插件架构与Graph所有权|ClipPlayback 图所有权及释放回归|
|02-01_ClipAnimationPlan与PlaybackInstance|ACD 片段复用，完整计划对象待核|
|02-02_CrossFade权重与连续中断|淡变与回调接续回归|
|02-03_InertializationRebase与姿态历史|姿态淡变不代表完整惯性化|
|02-04_1DMixer与2DBlendSpace的算法|速度与方向混合有测试，任意空间待验|
|02-05_步态相位同步停止与脚滑诊断|步态及滑步沙盒，见诊断报告|
|02-06_动画LayerHips与逐骨骼Mask|遮罩回归，额外加法层仅实验|
|03-01_跳跃离散起落与连续空中参数|本批地面路线未验空中全链|
|03-02_ActionDataAnimationBinding与外部API|角色绑定已有，完整 ADS 待接|
|03-03_ActionClock积分TimeWarp与事件跨越|动作时钟已有，统一事件推迟|
|03-04_MotionProfileRootMotion与PhysXKCC|缺完整 KCC 联验|
|03-05_Flash穿墙和地形安全落点|未验穿墙和落点|
|03-06_撞墙结束冲刺与技能阶段衔接|未验碰撞转阶段|
|04-01_SkillRouteSkillStage与CFG的流程权威|待 ADS|
|04-02_ActionTimelineCancelWindow与动画事件|待 ADS|
|04-03_AnimationMarker脚步音效与混合去重|保留既有行为，统一语义待 ADS|
|05-01_编辑器技术路线UIToolkit与节点图|有定义检查器，节点图待做|
|05-02_隔离PreviewScene手动采样与资源释放|预览会话及释放回归|
|05-03_动作缩略图节点与事件轨道UX|轨道推迟|
|05-04_AnimationTransitionLab与图预览调试|沙盒可比较过渡，非完整图调试器|
|06-01_MotionMatching解决什么问题|MM 延后|
|06-02_MM特征烘焙搜索与AI施工路线|MM 延后|
|07-01_Graph生命周期池化DomainReload|复用销毁已测，域重载待验|
|07-02_性能验证UPM产品化与源码许可|有分频实验，产品性能和发布待验|
|07-03_从研究书到Kernel01执行与验收|本批回归作为阶段检查点|
