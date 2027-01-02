# ACD 逐号账本

[回决议入口](README.md) · [原稿](../../Original/ACD.md) · [状态定义与版本对照](Historical_Baseline_Crosswalk.md) · [逐条完整字段](Decision_Traceability.csv)

原句按表格单元格保留，行号均指原稿。历史设计状态、实现证据与测试分别记录。全表本轮仅限 AuditOnly，各编号整体验收默认 NotRun，已实测的独立子项见 CSV 的 ComponentTest 列，单条批准依据未独立取得。分组建议为本轮分析，不改写历史。每行 WP 与 AT 同号。

## ACD-00

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R001|引入通用 AnimationProfile 描述资产|L776 (AP-R001) / 状态 L6536|Frozen|素材定义身份|按 L1681 迁名到已有 ACD，不新建 AnimationProfile|Partial|03|
|ACD-R002|AnimationProfile 属于 KV 动画资产体系|L777 (AP-R002) / 状态 L6536|Frozen|素材定义身份|按 L1681 迁名到已有 ACD，不新建 AnimationProfile|Partial|03|
|ACD-R003|保留直接绑定 AnimationClip 的能力|L778 (AP-R003) / 状态 L6554|Superseded|Direct Clip 的消费者|停用旧表述，按 ACD-R043、ACD-R051 复审|Partial|07|
|ACD-R004|AnimationProfile 与 AnimationBinding 职责分离|L779 (AP-R004) / 状态 L6536|Frozen|共享素材与使用配置|独立声明覆盖及继承，按复用价值拆分|Unknown|03|
|ACD-R005|AD 保留动作逻辑时间权威|L780 (AP-R005) / 状态 L6536|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R006|所有动画来源统一解析为 AnimationPlan|L781 (AP-R006) / 状态 L6536|Frozen|解析与实例|先验证现有适配器，再决定是否提炼值对象|Unknown|07|
|ACD-R007|区分 Clip Marker 与 Action Timeline Event|L782 (AP-R007) / 状态 L6536|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R008|原始运动分析与程序化 MotionProfile 分离|L783 (AP-R008) / 状态 L6536|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R009|步态分析数据可跨角色复用|L784 (AP-R009) / 状态 L6542|Accepted|跨角色步态|先检查空间与相位兼容性|Unknown|04|
|ACD-R010|Motion Matching 数据库独立烘焙|L785 (AP-R010) / 状态 L6536|Frozen|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R011|高级分析数据按需生成与加载|L786 (AP-R011) / 状态 L6542|Accepted|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R012|优先兼容迁移 ActionClipDefinition，禁止重复建设|L787 (AP-R012) / 状态 L6536|Frozen|素材定义身份|沿用 ACD，旧命名仅作来源别名|Partial|03|

## ACD-01

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R013|保留现有 ActionClipDefinition 类型名称与资产兼容性|L1691 / 状态 L6536|Frozen|素材定义身份|沿用 ACD，旧命名仅作来源别名|Partial|03|
|ACD-R014|ACD 是 KV 的动画定义资产，不是 Gameplay 动作定义|L1692 / 状态 L6536|Frozen|素材定义身份|沿用 ACD，旧命名仅作来源别名|Partial|03|
|ACD-R015|ACD 不强制与 AnimationClip 一一对应|L1693 / 状态 L6536|Frozen|共享素材与使用配置|独立声明覆盖及继承，按复用价值拆分|Partial|03|
|ACD-R016|一个 Clip 允许被多个 ACD 以不同片段方式引用|L1694 / 状态 L6536|Frozen|共享素材与使用配置|独立声明覆盖及继承，按复用价值拆分|Partial|03|
|ACD-R017|简单动画允许绕过 ACD 直接使用 Clip|L1695 / 状态 L6554|Superseded|Direct Clip 的消费者|停用旧表述，按 ACD-R051 复审|Partial|07|
|ACD-R018|ACD 支持独立播放所需的默认配置|L1696 / 状态 L6554|Superseded|时长和速率|停用旧表述，按 ACD-R046、ACD-R047、ACD-R050 复审|Unknown|07|
|ACD-R019|AnimationBinding 描述具体消费者对 ACD 的使用方式|L1697 / 状态 L6536|Frozen|共享素材与使用配置|正式 AD 通过使用配置引用 ACD，独立播放单独传请求|Unknown|03|
|ACD-R020|AnimationSegment 优先采用内嵌可序列化结构|L1698 / 状态 L6536|Frozen|共享素材与使用配置|独立声明覆盖及继承，按复用价值拆分|Unknown|03|
|ACD-R021|AnimationPlan 优先作为解析后的不可变对象，而非手工配置 SO|L1699 / 状态 L6536|Frozen|解析与实例|先验证现有适配器，再决定是否提炼值对象|Unknown|07|
|ACD-R022|ACD 不保存任何单次播放的可变运行时状态|L1700 / 状态 L6536|Frozen|解析与实例|先验证现有适配器，再决定是否提炼值对象|Partial|07|
|ACD-R023|ACD 的长期能力不局限于非循环动画|L1706 / 状态 L6536|Frozen|播放边界|保留现有非循环契约，按入口评估扩展|NotStarted|04|
|ACD-R024|循环、单次、片段循环和外部采样采用明确播放策略|L1707 / 状态 L6554|Superseded|播放边界|停用旧表述，按 ACD-R091 复审|Partial|04|
|ACD-R025|高级分析数据与 ACD 核心人工配置分离|L1708 / 状态 L6536|Frozen|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R026|多个 ACD 允许共享兼容的 AnimationAnalysisData|L1709 / 状态 L6542|Accepted|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R027|分析数据需要记录分析算法、采样条件及版本|L1710 / 状态 L6536|Frozen|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R028|自动生成数据不得静默覆盖人工标定结果|L1711 / 状态 L6536|Frozen|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R029|按实际需求启用高级分析模块，避免巨型 ACD|L1712 / 状态 L6536|Frozen|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R030|通过能力校验判定能否使用高级功能|L1713 / 状态 L6536|Frozen|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R031|数据缺失时允许基础播放，高级能力显式降级或拒绝|L1714 / 状态 L6536|Frozen|可选分析|验证能力和来源，缺少高级数据显式降级|Unknown|03|
|ACD-R032|Motion Matching 特征数据库独立于 ACD 核心资产|L1715 / 状态 L6536|Frozen|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R033|素材语义标签与实体 Gameplay 状态标签隔离|L1721 / 状态 L6536|Frozen|素材定义身份|沿用 ACD，旧命名仅作来源别名|Unknown|03|
|ACD-R034|默认播放时长和固定倍率通过时间策略决定权威|L1722 / 状态 L6554|Superseded|时长和速率|停用旧表述，按 ACD-R074、ACD-R083、ACD-R084、ACD-R085 复审|Unknown|07|
|ACD-R035|绑定参数采用显式覆盖机制，不以零值判断是否继承|L1723 / 状态 L6536|Frozen|共享素材与使用配置|独立声明覆盖及继承，按复用价值拆分|Unknown|03|
|ACD-R036|明确区分 Clip、Segment、Action 与 Gait 时间域|L1724 / 状态 L6536|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Unknown|07|
|ACD-R037|保留旧 ACD Marker 的原始 ActionProgress 语义|L1725 / 状态 L6536|Frozen|兼容迁移|按版本保留原语义，复核绑定后再升级|Partial|01|
|ACD-R038|新增素材语义 Marker 优先使用 SourceClip 时间域|L1726 / 状态 L6536|Frozen|兼容迁移|按版本保留原语义，复核绑定后再升级|Unknown|01|
|ACD-R039|ACD 应具有静态数据结构版本及迁移机制|L1727 / 状态 L6536|Frozen|兼容迁移|按版本保留原语义，复核绑定后再升级|Unknown|01|
|ACD-R040|批量导入与分析应支持重复执行和增量更新|L1728 / 状态 L6542|Accepted|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R041|ACD、Clip 与分析数据通过引用复用，不复制骨骼动画|L1729 / 状态 L6536|Frozen|共享素材与使用配置|独立声明覆盖及继承，按复用价值拆分|Unknown|03|
|ACD-R042|正式 ADS 接入时，不允许 AD 和 KV 同时拥有同一动作的逻辑时间权威|L1730 / 状态 L6536|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|

## ACD-02

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R043|正式 AD 不再直接持有 AnimationClip|L2461 / 状态 L6564|Frozen|Direct Clip 的消费者|按消费者拆入口，先保留旧调用|Unknown|07|
|ACD-R044|AD 通过 AnimationBinding 引用 ACD|L2462 / 状态 L6564|Frozen|Direct Clip 的消费者|按消费者拆入口，先保留旧调用|Unknown|07|
|ACD-R045|ACD 持有动画源素材引用|L2463 / 状态 L6564|Frozen|Direct Clip 的消费者|按消费者拆入口，先保留旧调用|Partial|07|
|ACD-R046|ActionDuration 继续由 AD 持有|L2464 / 状态 L6564|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|NotStarted|07|
|ACD-R047|动作专属动画速率曲线由 AD 持有|L2465 / 状态 L6564|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|NotStarted|07|
|ACD-R048|ACD 不负责定义 Gameplay 动作节奏|L2466 / 状态 L6564|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R049|AD 负责声明动画使用需求，不负责动画执行算法|L2467 / 状态 L6564|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Unknown|07|
|ACD-R050|KV 独立播放不要求存在 AD|L2468 / 状态 L6564|Frozen|Direct Clip 的消费者|按消费者拆入口，先保留旧调用|Partial|07|
|ACD-R051|Direct Clip 保留在 KV 层，不作为正式 AD 绑定入口|L2469 / 状态 L6564|Frozen|Direct Clip 的消费者|按消费者拆入口，先保留旧调用|Partial|07|
|ACD-R052|AnimationBinding 默认作为 AD 内嵌配置对象|L2470 / 状态 L6564|Frozen|Direct Clip 的消费者|按消费者拆入口，先保留旧调用|Unknown|07|
|ACD-R053|区分原始 ClipLength、有效片段长度和 ActionDuration|L2476 / 状态 L6564|Frozen|时长和速率|旧值只走兼容入口，先证等价再迁移|Partial|07|
|ACD-R054|区分原始运动速度、动画节奏曲线和动态动作倍率|L2477 / 状态 L6564|Frozen|时长和速率|旧值只走兼容入口，先证等价再迁移|Unknown|07|
|ACD-R055|ACD 持有素材级有效裁剪范围|L2478 / 状态 L6564|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Partial|07|
|ACD-R056|AnimationBinding 可选支持使用级二次裁剪|L2479 / 状态 L6564|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Unknown|07|
|ACD-R057|二次裁剪默认继承完整 ACD 有效范围|L2480 / 状态 L6564|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Unknown|07|
|ACD-R058|ACD Marker 描述动画素材语义|L2481 / 状态 L6564|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|NotStarted|07|
|ACD-R059|ADTL 保持 Gameplay 时间轴权威|L2482 / 状态 L6564|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R060|ADTL 可显式配置 Marker 锚定关系|L2483 / 状态 L6570|Accepted|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R061|MotionProfile 由动作运动绑定选择，而不是 ACD 决定|L2484 / 状态 L6564|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R062|ACD 可以提供 MotionProfile 生成所需的分析数据|L2485 / 状态 L6570|Accepted|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R063|AD 不直接操作 PlayableGraph 或 AnimationClipPlayable|L2491 / 状态 L6564|Frozen|解析与实例|先验证现有适配器，再决定是否提炼值对象|Partial|07|
|ACD-R064|ACD 不依赖 ADS Runtime|L2492 / 状态 L6564|Frozen|程序集依赖|保留现有边界|Implemented|01|
|ACD-R065|AD 与 KV 通过明确的数据契约及集成层协作|L2493 / 状态 L6564|Frozen|解析与实例|先验证现有适配器，再决定是否提炼值对象|Partial|07|
|ACD-R066|AnimationPlan 统一解析素材定义及动作使用配置|L2494 / 状态 L6564|Frozen|解析与实例|先验证现有适配器，再决定是否提炼值对象|Unknown|07|
|ACD-R067|同一动作只允许一个逻辑 ActionClock|L2495 / 状态 L6564|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R068|KV 接受 ADS 提供的动作时间，不重复推进逻辑动作时钟|L2496 / 状态 L6564|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R069|旧版 ACD 的动作域 Marker 必须保持原有时间语义|L2497 / 状态 L6564|Frozen|兼容迁移|按版本保留原语义，复核绑定后再升级|Partial|01|
|ACD-R070|旧版 ACD 的 Duration 和 RateCurve 逐步迁移|L2498 / 状态 L6564|Frozen|时长和速率|旧值只走兼容入口，先证等价再迁移|NotStarted|07|
|ACD-R071|ACD 核心结构长期向素材描述和分析能力演进|L2499 / 状态 L6564|Frozen|兼容迁移|按版本保留原语义，复核绑定后再升级|Partial|01|
|ACD-R072|ACD 迭代应触发 AD-02 动画相关静态字段的专项复审|L2500 / 状态 L6570|Accepted|兼容迁移|按版本保留原语义，复核绑定后再升级|Unknown|01|

## ACD-03

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R073|跨模块契约必须明确区分不同时间域|L3642 / 状态 L6592|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Partial|07|
|ACD-R074|AD.Duration 是有限时长动作的基础逻辑时长|L3643 / 状态 L6592|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Unknown|07|
|ACD-R075|ACD 不保存具体动作的累计逻辑时间|L3644 / 状态 L6592|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R076|ActionClock 是动作逻辑时间唯一权威|L3645 / 状态 L6592|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R077|动态攻速通过调整 ActionClock 推进增量实现|L3646 / 状态 L6592|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Unknown|07|
|ACD-R078|动态攻速不直接修改共享 AD 或 ACD 资产|L3647 / 状态 L6592|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Unknown|07|
|ACD-R079|KV 不得对已经缩放的动作时间重复应用攻速|L3648 / 状态 L6592|Frozen|动作逻辑时钟|保留单写者，采样读取已缩放进度|Partial|07|
|ACD-R080|动画采样时间与动画过渡时间分离|L3649 / 状态 L6592|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Partial|07|
|ACD-R081|Locomotion 步态时钟不强制依赖 ActionClock|L3650 / 状态 L6592|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Partial|07|
|ACD-R082|编辑器预览时间不参与 Gameplay 时间推进|L3651 / 状态 L6592|Frozen|时域与裁剪|逐次解析有效范围，分别记录动作、采样及步态时间|Unknown|07|
|ACD-R083|默认继承现有 KV 积分归一化时间映射|L3657 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Implemented|07|
|ACD-R084|相对速率曲线在 Fit 模式中不改变动作总时长|L3658 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Partial|07|
|ACD-R085|相对速率权重与绝对播放倍率严格区分|L3659 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Partial|07|
|ACD-R086|默认战斗动作映射保持单调非降|L3660 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Implemented|07|
|ACD-R087|保留局部零速率保持姿态的能力|L3661 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Implemented|07|
|ACD-R088|全零速率曲线及非法数值应在解析时拒绝|L3662 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Implemented|07|
|ACD-R089|研究 Phase TimeWarp 以支持精确阶段锚定|L3663 / 状态 L6604|Deferred|分段变速|暂缓，先保全全程归一化|Unknown|07|
|ACD-R090|阶段锚点连续性与速度连续性分别校验|L3664 / 状态 L6604|Deferred|分段变速|暂缓，先保全全程归一化|Unknown|07|
|ACD-R091|时间源、映射策略、边界策略分别建模|L3665 / 状态 L6592|Frozen|播放边界|保留现有非循环契约，按入口评估扩展|Unknown|04|
|ACD-R092|不合法的时间策略组合在运行前显式拒绝|L3666 / 状态 L6592|Frozen|播放边界|保留现有非循环契约，按入口评估扩展|Unknown|04|
|ACD-R093|支持可逆时间映射的动画计划应提供反向查询能力|L3672 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|NotStarted|07|
|ACD-R094|零速率区间需要明确逆映射选择策略|L3673 / 状态 L6592|Frozen|TimeWarp 正反查|复用正向积分，明确选择首达或离开|NotStarted|07|
|ACD-R095|ACD 素材 Marker 在 ADTL 中通过时间映射展示|L3674 / 状态 L6598|Accepted|TimeWarp 正反查|复用正向积分，明确选择首达或离开|Unknown|07|
|ACD-R096|MotionBinding 显式声明使用的运动时间域|L3675 / 状态 L6598|Accepted|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R097|累计位移曲线按前后采样差值生成计划位移|L3676 / 状态 L6598|Accepted|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R098|已映射的运动曲线差值不得重复乘以攻速|L3677 / 状态 L6592|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R099|HitStop 与视觉零速率保持是不同概念|L3678 / 状态 L6592|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R100|暂停效果应支持多来源及明确影响范围|L3679 / 状态 L6598|Accepted|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R101|时间区间跨越检测与有效碰撞检测必须分开验收|L3680 / 状态 L6592|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R102|旧动作逻辑终止后允许姿态淡出，但不得继续执行 Gameplay|L3681 / 状态 L6592|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|

## ACD-04

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R103|Marker 描述动画语义，不直接执行 Gameplay|L4849 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R104|区分 Semantic Marker、Semantic Window 与 Event|L4850 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R105|ACD 支持 MarkerPoint 与 MarkerWindow|L4851 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R106|MarkerWindow 支持直接状态查询|L4852 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R107|循环区间需要显式跨周期语义|L4853 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R108|Marker 稳定身份与语义标签分离|L4854 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R109|MarkerId 在所属资产内保持稳定|L4855 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R110|SemanticTag 用于跨动画语义匹配|L4856 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R111|允许同语义 Marker 多次出现|L4857 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R112|多结果匹配需要显式选择策略|L4858 / 状态 L6620|Frozen|点与窗|优先保留旧点，设计跨循环窗口查询|Unknown|03|
|ACD-R113|ADTL 支持独立时间与动画语义锚定|L4864 / 状态 L6626|Accepted|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R114|时间锚定不改变 ADTL Gameplay 权威|L4865 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R115|Marker Offset 必须明确时间域|L4866 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R116|支持 Manual、SnapToMarker、FollowMarker|L4867 / 状态 L6626|Accepted|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R117|Gameplay 事件不默认自动跟随 Marker|L4868 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R118|ACD 替换前检查必要语义契约|L4869 / 状态 L6626|Accepted|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R119|必要 Marker 缺失时禁止静默回退|L4870 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R120|自动时间适配不代表战斗行为等价|L4871 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R121|优先在执行前解析 Marker 锚定|L4872 / 状态 L6626|Accepted|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R122|Gameplay 不依赖实际动画渲染与采样回调推进|L4873 / 状态 L6620|Frozen|语义与 ADTL|缺必要锚点时阻断绑定，事件仍交给外部|Unknown|07|
|ACD-R123|正向事件采用明确的半开半闭跨越规则|L4879 / 状态 L6620|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R124|同时刻事件必须具有确定性执行顺序|L4880 / 状态 L6620|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Partial|07|
|ACD-R125|持续效果具有独立生命周期与清理策略|L4881 / 状态 L6626|Accepted|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R126|动作取消时释放由该动作拥有的持续资源|L4882 / 状态 L6620|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R127|已提交 Gameplay 结果不随视觉淡出自动撤销|L4883 / 状态 L6620|Frozen|动作终态与事件|核对取消、跨帧派发顺序及资源归还|Unknown|07|
|ACD-R128|混合动画 Marker 需要统一仲裁|L4884 / 状态 L6626|Accepted|混合足音|以组为单位去重并验证换主|Partial|04|
|ACD-R129|Locomotion 脚步优先研究步态同步组仲裁|L4885 / 状态 L6626|Accepted|混合足音|以组为单位去重并验证换主|Unknown|04|
|ACD-R130|循环事件需要周期及发生实例身份|L4886 / 状态 L6626|Accepted|混合足音|以组为单位去重并验证换主|Partial|04|
|ACD-R131|自动生成 Marker 与人工修正数据分离|L4887 / 状态 L6620|Frozen|制作与验收|设计替换及重开验证|Unknown|10|
|ACD-R132|ACD Editor 与 AD Studio 提供跨时间域协同编辑|L4888 / 状态 L6626|Accepted|制作与验收|设计替换及重开验证|Unknown|10|

## ACD-05

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R133|区分原始运动、策划计划运动与实际裁决运动|L6018 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R134|ACD 保存原始动画运动分析|L6019 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R135|MotionProfile 保存可独立编辑的计划运动|L6020 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R136|AD 决定具体动作采用的运动策略|L6021 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R137|KCC 保留实际位移裁决权|L6022 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R138|不以 Animator 自动位移作为唯一运动入口|L6023 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R139|运动分析区分 Motion Root、Hips 与 Entity Root|L6024 / 状态 L6648|Frozen|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R140|离线运动提取环境与运行时 KV Player 分离|L6025 / 状态 L6648|Frozen|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R141|保存运动分析来源、骨架及导入配置|L6026 / 状态 L6648|Frozen|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R142|原始运动采样与拟合数据分离|L6027 / 状态 L6648|Frozen|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R143|MotionProfile 支持 XYZ 独立累计位移曲线|L6033 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R144|按前后累计采样值差计算运动增量|L6034 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R145|裁剪后的运动片段重新建立运动参考零点|L6035 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R146|区分最终净位移、轨迹长度和峰值|L6036 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R147|曲线拟合必须具有明确误差容限|L6037 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R148|不将 Key 数量作为唯一曲线质量指标|L6038 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R149|区分保形拟合与高阶连续平滑拟合|L6039 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R150|关键姿态、峰值和真实停顿需要保留|L6040 / 状态 L6654|Accepted|轨迹拟合|以位置、速度和事件误差对照拟合|Unknown|09|
|ACD-R151|支持连续展开的 Yaw 旋转数据|L6041 / 状态 L6654|Accepted|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R152|MotionBinding 明确运动坐标空间|L6042 / 状态 L6654|Accepted|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R153|建立原始运动与运行时姿态的对应关系|L6048 / 状态 L6654|Accepted|运动采样空间|记录参考帧、坐标基和姿态对应|Unknown|02|
|ACD-R154|防止根骨骼运动与实体位移重复应用|L6049 / 状态 L6648|Frozen|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R155|支持从 ACD 生成独立 MotionProfile|L6050 / 状态 L6654|Accepted|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R156|已人工编辑的运动资产不被自动分析覆盖|L6051 / 状态 L6648|Frozen|轨迹复核|优先对照一组素材的轨迹和采样位置|Unknown|10|
|ACD-R157|MotionBinding 支持明确的垂直运动策略|L6052 / 状态 L6660|Deferred|竖直运动|留给 Motion 和 KCC 决议|Unknown|08|
|ACD-R158|运动曲线可选择跟随动画映射时间|L6053 / 状态 L6654|Accepted|运动权威|分别追踪原始、计划与实际，只回读裁决|Unknown|02|
|ACD-R159|运动预览同时提供姿态、轨迹与速度信息|L6054 / 状态 L6654|Accepted|轨迹复核|优先对照一组素材的轨迹和采样位置|Unknown|10|
|ACD-R160|批量运动分析支持增量更新与质量报告|L6055 / 状态 L6654|Accepted|轨迹复核|优先对照一组素材的轨迹和采样位置|Unknown|10|
|ACD-R161|技术研究章节新增 Design Capability Summary|L6056 / 状态 L6648|Frozen|制作与验收|设计替换及重开验证|Unknown|10|
|ACD-R162|施工验收必须包含策划实际制作能力验证|L6057 / 状态 L6648|Frozen|制作与验收|设计替换及重开验证|Unknown|10|

## ACD-06

**MISSING ORIGINAL**。历史分类仍可核查，后续主题只能说明讨论方向，详情见 CSV 的 Reconstructed 列。

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R163|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R164|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R165|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R166|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R167|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R168|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R169|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R170|Unknown|状态 6676，引 7827|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R171|Unknown|状态 6676|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R172|Unknown|状态 6682，引 7196|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R173|Unknown|状态 6676|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R174|Unknown|状态 6682，引 7197|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R175|Unknown|状态 6688，引 7209|Deferred|步态章节旁证|维持暂缓，先补原文并验证依赖|Unknown|09|
|ACD-R176|Unknown|状态 6676|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R177|Unknown|状态 6682，引 7198|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R178|Unknown|状态 6676|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R179|Unknown|状态 6688，引 7210|Deferred|步态章节旁证|维持暂缓，先补原文并验证依赖|Unknown|09|
|ACD-R180|Unknown|状态 6688，引 7211|Deferred|步态章节旁证|维持暂缓，先补原文并验证依赖|Unknown|09|
|ACD-R181|Unknown|状态 6676，引 7829|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R182|Unknown|状态 6676，引 7828|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R183|Unknown|状态 6682，引 7199|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R184|Unknown|状态 6676|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R185|Unknown|状态 6682，引 7199|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R186|Unknown|状态 6682，引 7200|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R187|Unknown|状态 6682，引 7200|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R188|Unknown|状态 6682，引 7201|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R189|Unknown|状态 6676|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R190|Unknown|状态 6682，引 7202|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R191|Unknown|状态 6682，引 7203|Accepted|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|
|ACD-R192|Unknown|状态 6676，引 7832|Frozen|步态章节旁证|保留状态，按组核对接触与速度归属，拒绝按编号施工|Unknown|04|

## ACD-07

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R193|输入方向、期望运动、实际运动和朝向分离|L10414|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R194|FacingPolicy 由外部业务系统决定|L10415|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R195|区分自由移动、锁敌移动与视角定向|L10416|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R196|输入消费与昂贵动画切换的确认机制分离|L10417|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R197|支持方向分类迟滞及反向意图稳定机制|L10418|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R198|不以统一输入延迟解决视觉方向抖动|L10419|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R199|区分 Steering、Pivot、Turn In Place 与 Strafe Reversal|L10420|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R200|Pivot 资格综合速度、角度、支撑及当前状态|L10421|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R201|零速度和180°方向歧义需要明确处理|L10422|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R202|禁止正在执行的转向每帧无条件重新启动|L10423|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R203|ACD 支持可选起步与停止运动分析|L10429|Proposed|起停转向素材|检查支撑、速度投影及根朝向|Unknown|06|
|ACD-R204|ACD 支持可选 TurnAnalysis|L10430|Proposed|起停转向素材|检查支撑、速度投影及根朝向|Unknown|06|
|ACD-R205|运动方向变化与身体旋转变化分别描述|L10431|Proposed|起停转向素材|检查支撑、速度投影及根朝向|Unknown|06|
|ACD-R206|起停素材记录入口及出口运动信息|L10432|Proposed|起停转向素材|检查支撑、速度投影及根朝向|Unknown|06|
|ACD-R207|Pivot 选择允许使用足部接触兼容性|L10433|Proposed|起停转向素材|检查支撑、速度投影及根朝向|Unknown|06|
|ACD-R208|Distance Matching 使用明确距离曲线与映射范围|L10434|Proposed|距离驱动|固定时间为对照，按阶段验证收益|Unknown|09|
|ACD-R209|距离曲线非单调时采用分阶段解析|L10435|Proposed|距离驱动|固定时间为对照，按阶段验证收益|Unknown|09|
|ACD-R210|停止后的姿态恢复允许独立时间推进|L10436|Proposed|距离驱动|固定时间为对照，按阶段验证收益|Unknown|09|
|ACD-R211|运动预测与实际 Motion/KCC 模型保持一致|L10437|Proposed|距离驱动|固定时间为对照，按阶段验证收益|Unknown|09|
|ACD-R212|Pivot 后半段不自动判定为全新的 Start|L10438|Proposed|起停转向素材|检查支撑、速度投影及根朝向|Unknown|06|
|ACD-R213|Locomotion 动画选择独立于 KV 播放器|L10444|Proposed|角色动作集合|降级到既有混合，记录选择原因|Partial|05|
|ACD-R214|角色按能力组织 Start、Stop、Pivot 动画集合|L10445|Proposed|角色动作集合|降级到既有混合，记录选择原因|Unknown|05|
|ACD-R215|专用动画缺失时提供明确回退策略|L10446|Proposed|角色动作集合|降级到既有混合，记录选择原因|Unknown|05|
|ACD-R216|转向过程具有可配置中断和重入规则|L10447|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R217|动画承诺区间不等于 Gameplay 输入锁定|L10448|Proposed|方向决策|先保持响应，按资格和迟滞筛选转向|Unknown|06|
|ACD-R218|优先建立确定性的规则选择器，再扩展 Motion Matching|L10449|Proposed|角色动作集合|降级到既有混合，记录选择原因|Unknown|05|
|ACD-R219|动画选择能够复用根运动、步态和轨迹分析|L10450|Proposed|角色动作集合|降级到既有混合，记录选择原因|Unknown|05|
|ACD-R220|分别测量运动响应、表现响应与方向权重响应|L10451|Proposed|操作响应|分别测量输入至位移、权重及可见姿态|Unknown|10|
|ACD-R221|建立 Locomotion 实时诊断与选择原因记录|L10452|Proposed|操作响应|分别测量输入至位移、权重及可见姿态|Unknown|10|
|ACD-R222|角色移动风格差异化纳入策划独立操作验收|L10453|Proposed|操作响应|分别测量输入至位移、权重及可见姿态|Unknown|10|

## ACD-08

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R223|ACD 工具链独立于特定动画资源包|L12681|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R224|原始素材及派生资源具有授权准入|L12682|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R225|区分骨骼绑定、映射、重定向及烘焙|L12683|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R226|支持直接播放、Humanoid 及离线重定向|L12684|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R227|建立 SkeletonProfile 及骨架兼容性描述|L12685|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R228|骨架身份不只依据骨骼名称|L12686|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R229|区分参考姿态与蒙皮绑定关系|L12687|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R230|骨骼映射支持自动候选及人工修正|L12688|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R231|源 Avatar 与目标 Avatar 独立配置|L12689|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R232|处理参考姿态及骨骼坐标基差异|L12690|Proposed|资产与骨架准入|先核验许可、映射和骨架拓扑|Unknown|03|
|ACD-R233|通过空间约束保持重要动作语义|L12696|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R234|优先复用 Unity 原生人形重定向|L12697|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R235|KV 保留 Generic 动画支持|L12698|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R236|不将 Humanoid 导入视为无损转换|L12699|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R237|原始根运动与重定向根运动分离|L12700|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R238|In-place 处理不得隐式丢弃必要分析数据|L12701|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R239|单位及坐标转换具备明确来源记录|L12702|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R240|区分姿态采样、动画烘焙及分析烘焙|L12703|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R241|烘焙输出需要重新播放验证|L12704|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R242|外部 Parser 与 Unity 求值形成双阶段分析|L12705|Proposed|重定向与烘焙|小集对照源轨迹、姿态及实际播放|Unknown|03|
|ACD-R243|Motion Atlas 支持结构化素材分类|L12711|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R244|区分名称推测、自动分析与人工确认|L12712|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R245|ACD 支持批量生成及增量更新|L12713|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R246|耗时烘焙独立于普通资源导入回调|L12714|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R247|生成数据具有依赖指纹|L12715|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R248|自动分析更新不得覆盖人工修正|L12716|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R249|保留稳定资产身份与引用关系|L12717|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R250|重定向质量同时评价姿态、运动及语义|L12718|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R251|分析档案与 KV-DBG 帧索引协议兼容|L12719|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|
|ACD-R252|按实际用途生成普通、高级及 MM 分析数据|L12720|Proposed|批量生产|只为小集设计预检和局部失效，批量后置|Unknown|03|

## ACD-09

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R253|建立统一 ACD Asset Studio|L13849|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R254|Inspector 保留快速使用入口|L13850|Proposed|时间轴制作|复用同一解析，标注范围外标记|Partial|10|
|ACD-R255|Timeline、CurveView、Preview 作为可复用编辑组件|L13851|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R256|编辑器与 Runtime 共用数据解析及验证规则|L13852|Proposed|时间轴制作|复用同一解析，标注范围外标记|Partial|10|
|ACD-R257|Timeline 明确区分多个时间域|L13853|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R258|支持统一缩放、平移及吸附|L13854|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R259|Marker 与 Window 具有独立语义轨道|L13855|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R260|Marker 使用稳定身份而非数组索引|L13856|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R261|裁剪区间变化不直接删除原始素材标记|L13857|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R262|编辑器允许检查时间域之间的反向映射|L13858|Proposed|时间轴制作|复用同一解析，标注范围外标记|Unknown|10|
|ACD-R263|不同曲线类型具有独立数学约束|L13864|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R264|原始、生成及人工曲线明确分层|L13865|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R265|支持曲线拟合误差及导数检查|L13866|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R266|优先扩展已有隔离式 Preview Session|L13867|Proposed|曲线与预览|明确参考域与数据层，独立采样|Partial|10|
|ACD-R267|预览支持不同目标模型及 Avatar|L13868|Proposed|曲线与预览|明确参考域与数据层，独立采样|Partial|10|
|ACD-R268|区分原始素材、ACD、消费者播放及历史回放|L13869|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R269|支持原地、原生轨迹及计划运动预览|L13870|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R270|接触编辑支持自动分析与人工覆盖|L13871|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R271|ACD Studio 与 Locomotion Studio 职责分离|L13872|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R272|UI 重绘与动画求值分离|L13873|Proposed|曲线与预览|明确参考域与数据层，独立采样|Unknown|10|
|ACD-R273|编辑器兼容 KV-DBG 实验档案协议|L13879|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R274|通过 FrameMap 追溯实际姿态采样|L13880|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R275|历史姿态与重新求值结果明确区分|L13881|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R276|Debug Overlay 与诊断视频使用统一数据来源|L13882|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R277|支持素材目录及批量编辑|L13883|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R278|批量操作具有预检及失败隔离|L13884|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R279|编辑操作支持事务、Undo 及 Redo|L13885|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R280|分析缓存按照实际依赖增量失效|L13886|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|
|ACD-R281|预览资源具有明确所有权及释放协议|L13887|Proposed|诊断与批编|先设计最小日志与撤销测试|Partial|10|
|ACD-R282|策划制作效率与 Runtime 正确性共同验收|L13888|Proposed|诊断与批编|先设计最小日志与撤销测试|Unknown|10|

## ACD-10

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R283|MM 作为可选动画选择扩展|L15443|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R284|MM 复用 ACD 与通用 Playback|L15444|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R285|Motion Database 与原始动画资源分离|L15445|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R286|特征矩阵与素材索引分离|L15446|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R287|候选采样具备稳定素材追溯信息|L15447|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R288|Feature Schema 定义明确的特征布局|L15448|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R289|不同动画任务支持不同 Schema|L15449|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R290|优先验证紧凑的基础移动特征|L15450|Proposed|特征库|另案研究，保留可追溯样本键|Unknown|09|
|ACD-R291|统一离线与运行时参考坐标空间|L15451|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R292|明确速度特征的数学定义|L15452|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R293|未来轨迹使用当前根参考坐标系|L15458|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R294|移动轨迹与 Facing 独立表达|L15459|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R295|KV 消费外部真实运动及预测数据|L15460|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R296|归一化与策划权重分别配置|L15461|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R297|支持固定尺度及通道归一化|L15462|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R298|数据库采样率独立于素材帧率|L15463|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R299|速度提取具有明确边界处理|L15464|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R300|区分播放、搜索及特征上下文区间|L15465|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R301|未来轨迹延拓具有明确来源及有效性|L15466|Proposed|特征坐标与归一化|后置，先核对单位和边界样本|Unknown|09|
|ACD-R302|禁止未经授权的素材入口及镜像变体|L15467|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R303|镜像特征与实际镜像播放必须一致|L15473|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R304|数据库支持语义及角色能力分组|L15474|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R305|联合搜索采用可比较的归一化基准|L15475|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R306|线性搜索作为正确性基准|L15476|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R307|搜索加速根据实际实验逐步引入|L15477|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R308|通过独立查询集评价运动覆盖率|L15478|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R309|原始特征与归一化数据分层缓存|L15479|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R310|MM 数据生产纳入 Asset Studio|L15480|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R311|搜索决策与 KV-DBG 档案协议兼容|L15481|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|
|ACD-R312|搜索算法、动画数据及派生资源分别核查许可|L15482|Proposed|搜索准入|延后搜索，保留线性对照|Unknown|09|

## ACD-11

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|ACD-R313|策划资产与高效运行数据分层|L17013|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Unknown|07|
|ACD-R314|区分离线烘焙、运行解析及实际执行|L17014|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Unknown|07|
|ACD-R315|编译数据默认采用不可变语义|L17015|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Unknown|07|
|ACD-R316|静态 MarkerTable 与实例 Cursor 分离|L17016|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Partial|07|
|ACD-R317|相同合法配置允许共享编译结果|L17017|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Unknown|07|
|ACD-R318|播放解析使用统一 Resolver|L17018|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Unknown|07|
|ACD-R319|AnimationPlan 记录有效素材及解析配置|L17019|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Unknown|07|
|ACD-R320|播放请求先验证及准备再提交|L17020|Proposed|编译和运行态|先测多角色与非法提交，按瓶颈选择缓存|Partial|07|
|ACD-R321|资产身份与内容版本分离|L17021|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R322|生成结果具有明确依赖指纹|L17022|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R323|生成依赖组织为可验证的有向无环图|L17028|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R324|依照实际输入变化进行增量失效|L17029|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R325|编译要求结构稳定及明确数值容差|L17030|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R326|烘焙完成前再次验证输入版本|L17031|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R327|无效或失败产物不得成为正式编译结果|L17032|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R328|分离分析、编译、预览及运行资源缓存|L17033|Proposed|增量失效|仅在有重用需求时引入一致性检查|Unknown|01|
|ACD-R329|大规模动画采用可选资源提供器|L17034|Proposed|资源存续|暂缓提供器，先测释放顺序|Unknown|07|
|ACD-R330|KV Core 不强制依赖 Addressables|L17035|Proposed|资源存续|暂缓提供器，先测释放顺序|Unknown|07|
|ACD-R331|资源持有期覆盖全部有效播放贡献|L17036|Proposed|资源存续|暂缓提供器，先测释放顺序|Unknown|07|
|ACD-R332|异步请求采用身份及过期结果处理机制|L17037|Proposed|资源存续|暂缓提供器，先测释放顺序|Unknown|07|
|ACD-R333|重要资产具有 SchemaVersion|L17043|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R334|复杂数据结构变化使用显式迁移器|L17044|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R335|迁移过程应具备幂等性|L17045|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R336|时间域迁移保持原有行为并复核语义|L17046|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R337|默认在新播放请求中采用新数据版本|L17047|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R338|资产重新生成不得无条件破坏已有引用|L17048|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R339|编译及运行数据具有版本追溯信息|L17049|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R340|数据验证覆盖导入、编辑、编译、解析及发布|L17050|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R341|缓存及资源优化必须具有实际测量依据|L17051|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
|ACD-R342|ACD、LMX、DBG 进入统一施工前决议审计|L17052|Proposed|迁移与质量|比较重复迁移前后行为及依赖差异|Unknown|01|
