# LMX 逐号账本

[回决议入口](README.md) · [原稿](../../Original/LMX.md) · [状态定义与版本对照](Historical_Baseline_Crosswalk.md) · [逐条完整字段](Decision_Traceability.csv)

原句按表格单元格保留，行号均指原稿。历史设计状态、实现证据与测试分别记录。全表本轮仅限 AuditOnly，各编号整体验收默认 NotRun，已实测的独立子项见 CSV 的 ComponentTest 列，单条批准依据未独立取得。分组建议为本轮分析，不改写历史。每行 WP 与 AT 同号。

## LMX 前置

**MISSING ORIGINAL**。编号范围不作原句证据。

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R001|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R002|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R003|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R004|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R005|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R006|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R007|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R008|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R009|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R010|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R011|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R012|Unknown|范围 752、895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|

## LMX-00

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R013|KV 提供通用 Locomotion 表现扩展及可选示例组件|L758|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R014|KV 不强制用户使用特定角色控制器|L759|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R015|Mixer 与 Clip 均可作为播放节点|L760|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R016|支持合理的动画节点组合与嵌套|L761|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R017|ACD 保持单素材定义职责|L762|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R018|MixerDefinition 作为独立配置概念|L763|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R019|Mixer 静态定义与运行实例分离|L764|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R020|多角色共享定义但不共享运行状态|L765|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R021|参数、权重、采样时间与淡变进度分离|L766|Proposed|混合职责|分开验证速度权重与方向分布|Partial|04|
|LMX-R022|混合方向分布与整体移动权重分离|L767|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R023|速度倍率扩展必须具有合理限制|L768|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R024|同步修正后的有效速度不覆盖基础速度|L769|Proposed|混合职责|分开验证速度权重与方向分布|Unknown|04|
|LMX-R025|支持普通归一化时间同步|L775|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Partial|04|
|LMX-R026|支持基于 ACD 语义的步态同步|L776|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Partial|04|
|LMX-R027|同步策略能够按子动画独立配置|L777|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R028|重复播放请求不应无条件重启淡变|L778|Proposed|实例与中断|保留有效姿态，重播由显式请求触发|Unknown|07|
|LMX-R029|同一素材允许存在独立重播实例|L779|Proposed|实例与中断|保留有效姿态，重播由显式请求触发|Partial|07|
|LMX-R030|过渡中断从当前有效混合状态交接|L780|Proposed|实例与中断|保留有效姿态，重播由显式请求触发|Partial|07|
|LMX-R031|参数平滑与实际运动加速分离|L781|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R032|参数来源由外部消费者明确选择|L782|Proposed|参数来源|记录来源与 Tick，先约定单写入|Partial|02|
|LMX-R033|动画节点生命周期纳入性能及回归测试|L783|Proposed|实例与中断|保留有效姿态，重播由显式请求触发|Unknown|07|
|LMX-R034|PlaybackPreset、Mixer、Transition 具有独立职责|L784|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R035|高级资产采用渐进式配置，保留简单播放入口|L785|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R036|商业化 KV 采用独立实现与明确的代码来源管理|L786|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|

## LMX-01

**MISSING ORIGINAL**。编号范围不作原句证据。

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R037|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R038|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R039|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R040|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R041|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R042|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R043|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R044|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R045|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R046|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R047|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R048|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R049|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R050|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R051|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R052|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R053|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R054|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R055|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R056|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R057|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R058|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R059|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R060|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R061|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R062|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R063|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R064|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R065|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|
|LMX-R066|Unknown|范围 895|Unknown|缺章与前置提议|仅追查资料，禁止按空号排工|Unknown|01|

## LMX-02

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R067|Parameter System 属于 KV 通用基础设施|L1955|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R068|参数定义与运行状态分离|L1956|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R069|参数具有明确的数据类型、单位及语义|L1957|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R070|原始输入、目标参数、处理值和消费结果分离|L1958|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R071|支持直接参数调用与共享参数绑定|L1959|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R072|参数定义不强制创建独立 SO|L1960|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R073|ParameterProcessor 采用可选组合方式|L1961|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R074|多角色共享配置但不共享滤波状态|L1962|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R075|参数默认采用单写入者、多读取者|L1963|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R076|ARPG 专属参数由外部适配层定义|L1964|Proposed|参数来源|记录来源与 Tick，先约定单写入|Unknown|02|
|LMX-R077|Instant 作为合法的基础处理策略|L1970|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R078|支持变化速率限制|L1971|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R079|支持非对称上升与下降速率|L1972|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R080|指数阻尼作为第一版通用平滑算法|L1973|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R081|指数阻尼采用明确的 HalfLife 语义|L1974|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R082|编辑器展示配置参数与响应时间的对应关系|L1975|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R083|临界阻尼用于具有速度状态的表现控制|L1976|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R084|有限时间过渡与渐近滤波明确区分|L1977|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R085|自适应滤波作为后续高级研究方向|L1978|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R086|不对动作逻辑时间与离散状态执行普通平滑|L1979|Proposed|参数响应|对照直达、限速及半衰期，按 T90 判断|Unknown|04|
|LMX-R087|向量、极坐标和权重平滑分别提供|L1985|Proposed|方向与权重|先测等速直斜与过零，再决定滤波层|Unknown|06|
|LMX-R088|周期角度采用明确的环形计算|L1986|Proposed|方向与权重|先测等速直斜与过零，再决定滤波层|Unknown|06|
|LMX-R089|零速度时保留有效方向或使用外部朝向|L1987|Proposed|方向与权重|先测等速直斜与过零，再决定滤波层|Unknown|06|
|LMX-R090|参数平滑与样本权重平滑独立|L1988|Proposed|方向与权重|先测等速直斜与过零，再决定滤波层|Unknown|06|
|LMX-R091|默认避免多层强平滑无条件叠加|L1989|Proposed|方向与权重|先测等速直斜与过零，再决定滤波层|Unknown|06|
|LMX-R092|SetTarget、Advance、Read、Snap 语义分离|L1990|Proposed|提交和求值|依次记录设置、推进、读和图提交|Unknown|02|
|LMX-R093|多个消费者不得重复推进同一参数|L1991|Proposed|提交和求值|依次记录设置、推进、读和图提交|Unknown|02|
|LMX-R094|研究统一权重、采样时间提交与求值机制|L1992|Proposed|提交和求值|依次记录设置、推进、读和图提交|Unknown|02|
|LMX-R095|提供参数来源、处理状态及响应曲线诊断|L1993|Proposed|提交和求值|依次记录设置、推进、读和图提交|Unknown|02|
|LMX-R096|以真实运动反馈和策划响应预算进行最终验收|L1994|Proposed|提交和求值|依次记录设置、推进、读和图提交|Unknown|02|

## LMX-03

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R097|同步系统独立于具体 Mixer 权重算法|L3116|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R098|支持普通时间同步与语义同步|L3117|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Partial|04|
|LMX-R099|保留现有 GaitCycle 核心映射|L3118|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Implemented|04|
|LMX-R100|逻辑相位与素材时间明确分离|L3119|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Implemented|04|
|LMX-R101|多锚点同步必须校验语义顺序|L3120|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R102|不强制不同步态拓扑的全部接触事件对齐|L3121|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R103|分段映射检查极端局部播放速率|L3122|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R104|同步数据具有明确的循环边界|L3123|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Implemented|04|
|LMX-R105|支持不同动画采用独立时间策略|L3124|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R106|Idle 不默认受移动步态时钟控制|L3125|Proposed|步态映射|先保留 GaitCycle，再按语义可用性升级|Unknown|04|
|LMX-R107|同步组具有唯一的逻辑相位权威|L3131|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Partial|04|
|LMX-R108|相位运行状态保留周期编号|L3132|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R109|区分周期频率与实际迈步频率|L3133|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R110|Cadence Solver 独立于素材相位映射|L3134|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R111|支持固定频率与加权频率|L3135|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R112|研究基于实际运动距离的步频控制|L3136|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R113|有效同步样本权重独立归一化|L3137|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R114|步频与播放速率需要合理边界|L3138|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R115|多个 Mixer 可以共享兼容的同步组|L3139|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R116|Leader 交接不得无条件重置逻辑相位|L3140|Proposed|同步组|先测固定频率和加权频率，保持相位交接|Unknown|04|
|LMX-R117|区分重置、保留、接触匹配和姿态匹配入口|L3146|Proposed|步态入口|按中断长度筛选有限相位候选|Unknown|05|
|LMX-R118|短暂中断与长期停止采用不同恢复策略|L3147|Proposed|步态入口|按中断长度筛选有限相位候选|Unknown|05|
|LMX-R119|优先研究有限候选相位选择器|L3148|Proposed|步态入口|按中断长度筛选有限相位候选|Unknown|05|
|LMX-R120|Start、Stop、Pivot 具有明确相位交接|L3149|Proposed|步态入口|按中断长度筛选有限相位候选|Unknown|05|
|LMX-R121|足部语义事件与真实地面接触分离|L3150|Proposed|语义接触|分离事件计数和实测漂移|Unknown|04|
|LMX-R122|同步组使用结构化接触事件身份|L3151|Proposed|语义接触|分离事件计数和实测漂移|Unknown|04|
|LMX-R123|动画采样和逻辑相位推进相互独立|L3152|Proposed|语义接触|分离事件计数和实测漂移|Unknown|04|
|LMX-R124|保留非人形及自定义语义同步的扩展能力|L3153|Proposed|语义接触|分离事件计数和实测漂移|Unknown|04|
|LMX-R125|同步编辑器支持多素材接触轨道对照|L3154|Proposed|语义接触|分离事件计数和实测漂移|Unknown|04|
|LMX-R126|同步验收同时覆盖时间、姿态、脚滑及实际响应|L3155|Proposed|语义接触|分离事件计数和实测漂移|Unknown|04|

## LMX-04

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R127|Transition 是 KV 通用能力，不限定于 Locomotion|L4327|Proposed|过渡配置|先测现有淡变与固定权重速率|Unknown|05|
|LMX-R128|Playback 与 Transition 的配置职责分离|L4328|Proposed|过渡配置|先测现有淡变与固定权重速率|Unknown|05|
|LMX-R129|淡变、入口、同步、重播及中断策略正交组织|L4329|Proposed|过渡配置|先测现有淡变与固定权重速率|Partial|05|
|LMX-R130|TransitionProfile 支持内联配置与共享复用|L4330|Proposed|过渡配置|先测现有淡变与固定权重速率|Unknown|05|
|LMX-R131|Clip 与 Mixer 均可作为过渡节点|L4331|Proposed|过渡配置|先测现有淡变与固定权重速率|Unknown|05|
|LMX-R132|明确固定时长及恒定权重速率的不同语义|L4332|Proposed|过渡配置|先测现有淡变与固定权重速率|Unknown|05|
|LMX-R133|淡变时间拥有明确的时间域|L4333|Proposed|过渡配置|先测现有淡变与固定权重速率|Partial|05|
|LMX-R134|普通淡变曲线保持合法权重范围|L4334|Proposed|过渡配置|先测现有淡变与固定权重速率|Partial|05|
|LMX-R135|区分权重平滑、姿态连续及姿态速度连续|L4335|Proposed|过渡配置|先测现有淡变与固定权重速率|Partial|05|
|LMX-R136|Transition 不拥有 Gameplay 动作切换权威|L4336|Proposed|过渡配置|先测现有淡变与固定权重速率|Unknown|05|
|LMX-R137|目标动画允许多种合法入口策略|L4342|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R138|入口偏移必须具有明确时间域|L4343|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R139|ADS 外部时间权威不得被过渡配置擅自覆盖|L4344|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R140|区分素材、播放定义、运行实例及语义身份|L4345|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R141|支持具有方向性的精确过渡组合|L4346|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R142|采用稀疏 Transition Library|L4347|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R143|支持默认、目标及精确组合覆盖|L4348|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R144|支持基于动画语义的分组匹配|L4349|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R145|规则解析具有确定性优先级|L4350|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R146|相同优先级的冲突规则需要明确诊断|L4351|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R147|规则采用显式字段级覆盖|L4357|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R148|最终解析结果必须进行组合合法性验证|L4358|Proposed|过渡选择|先用默认加少量例外，拒绝同级歧义|Unknown|05|
|LMX-R149|过渡配置与运行实例状态分离|L4359|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Partial|07|
|LMX-R150|旧动画淡出期间具有明确的时间策略|L4360|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Unknown|07|
|LMX-R151|视觉退出与 Gameplay 退出生命周期分离|L4361|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Unknown|07|
|LMX-R152|遮罩范围与逐骨骼过渡速率分离|L4362|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Unknown|07|
|LMX-R153|保留现有多来源姿态过渡实现并渐进扩展|L4363|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Partial|07|
|LMX-R154|Transition Studio 支持单组合预览及中断模拟|L4364|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Unknown|07|
|LMX-R155|提供最终规则及字段来源追踪|L4365|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Unknown|07|
|LMX-R156|独立验证过渡品质、响应时间及运行成本|L4366|Proposed|过渡实例|保留现有姿态交接，记录切点误差|Unknown|07|

## LMX-05

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R157|区分暂停、取消、替换、重播与停采|L5738|Proposed|中断和寿命|复核重播、取消和回调重入|Partial|07|
|LMX-R158|Gameplay、Playback、Evaluation、Resource 生命周期分离|L5739|Proposed|中断和寿命|复核重播、取消和回调重入|Unknown|07|
|LMX-R159|播放实例具有独立身份|L5740|Proposed|中断和寿命|复核重播、取消和回调重入|Partial|07|
|LMX-R160|旧代次不得修改新实例|L5741|Proposed|中断和寿命|复核重播、取消和回调重入|Partial|07|
|LMX-R161|过渡中断保留实际有效权重|L5742|Proposed|中断和寿命|复核重播、取消和回调重入|Partial|07|
|LMX-R162|避免无控制的嵌套过渡图|L5743|Proposed|中断和寿命|复核重播、取消和回调重入|Unknown|07|
|LMX-R163|新过渡不无条件延长旧来源寿命|L5744|Proposed|中断和寿命|复核重播、取消和回调重入|Unknown|07|
|LMX-R164|活跃来源具有资源约束及释放策略|L5745|Proposed|中断和寿命|复核重播、取消和回调重入|Unknown|07|
|LMX-R165|回调返回后重新验证当前所有权|L5746|Proposed|中断和寿命|复核重播、取消和回调重入|Partial|07|
|LMX-R166|播放图释放及节点复用必须遵守所有权契约|L5747|Proposed|中断和寿命|复核重播、取消和回调重入|Partial|07|
|LMX-R167|可见性不能决定 Gameplay 动作是否结束|L5753|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R168|逻辑时间与姿态求值允许独立推进|L5754|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R169|可见性优化采用外部 Provider|L5755|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R170|支持关键姿态需求及强制求值|L5756|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R171|多相机及不可靠可见性使用保守策略|L5757|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R172|停采宽限使用明确时间单位|L5758|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R173|保存最新有效播放与采样快照|L5759|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R174|跨代次、取消、暂停优先直接同步|L5760|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R175|不补播离屏期间全部骨骼姿态|L5761|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R176|局部恢复与支撑腿保护作为可选增强|L5762|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R177|权重、采样时间、遮罩与过渡具有独立变更检测|L5768|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R178|恒定速度不能作为停止相位更新的依据|L5769|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R179|支持显式批量提交与统一求值|L5770|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R180|保留已有立即生效API的行为契约|L5771|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R181|求值合并不得跨越不安全的回调边界|L5772|Proposed|逻辑与求值|仅审计一致性，不启用求值优化|Unknown|01|
|LMX-R182|姿态历史具有有效性判断|L5773|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R183|性能优化必须测量多角色及极端帧长尾|L5774|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R184|分配测量工具必须经过有效性校准|L5775|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R185|可见性优化具备关闭及安全回退能力|L5776|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|
|LMX-R186|正式启用优化前完成生产入口及设备验收|L5777|Proposed|离屏恢复与性能|KV-ELS 悬置，保留保守路径与既有证据|Unknown|01|

## LMX-06

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R187|KV 提供可选 Locomotion Presentation Controller|L6761|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Partial|03|
|LMX-R188|移动表现控制不拥有角色物理运动权威|L6762|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Partial|03|
|LMX-R189|Start、Cycle、Stop作为基础移动动作族|L6763|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R190|Turn、Pivot、Restart作为可选能力扩展|L6764|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R191|不强制所有角色拥有全部移动素材|L6765|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R192|移动素材分析与角色表现配置分离|L6766|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R193|ACD 支持入口、出口及运动语义数据|L6767|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R194|普通混合不能替代所有缺失的专用动作|L6768|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R195|支持代码驱动、动画驱动与受约束混合运动|L6769|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R196|当前ARPG优先采用外部运动权威|L6770|Proposed|移动表现扩展|从只读快照选片，显式缺料回退|Unknown|03|
|LMX-R197|Start 可以具有多种合法起步变体|L6776|Proposed|起步出口|对照出口相位和普通时间回退|Unknown|05|
|LMX-R198|起步素材支持发力及步态交接语义|L6777|Proposed|起步出口|对照出口相位和普通时间回退|Unknown|05|
|LMX-R199|Start→Cycle 不默认重置循环相位|L6778|Proposed|起步出口|对照出口相位和普通时间回退|Unknown|05|
|LMX-R200|根据合法出口选择兼容循环入口|L6779|Proposed|起步出口|对照出口相位和普通时间回退|Unknown|05|
|LMX-R201|Start 的退出同时考虑运动与动画状态|L6780|Proposed|起步出口|对照出口相位和普通时间回退|Unknown|05|
|LMX-R202|Stop 根据实际运动及停止意图选择|L6781|Proposed|停止选择|限制等待，按速度与意图回退|Unknown|05|
|LMX-R203|制动距离预测服务于动画选择|L6782|Proposed|停止选择|限制等待，按速度与意图回退|Unknown|05|
|LMX-R204|素材原生距离与实际移动距离明确分离|L6783|Proposed|停止选择|限制等待，按速度与意图回退|Unknown|05|
|LMX-R205|起停支持后续距离匹配|L6784|Proposed|停止选择|限制等待，按速度与意图回退|Unknown|05|
|LMX-R206|碰撞阻挡时不得无限等待目标速度|L6785|Proposed|停止选择|限制等待，按速度与意图回退|Unknown|05|
|LMX-R207|区分短暂中断、部分制动与完全停止|L6791|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R208|Restart 不强制经过完整 Idle 和 Start|L6792|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R209|缺少Restart素材时提供分层回退|L6793|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R210|表现承诺与Gameplay操作限制分离|L6794|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R211|移动动画选择采用明确重新规划条件|L6795|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R212|防止微小输入变化反复重启动画|L6796|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R213|区分朝向变化与实际运动方向变化|L6797|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R214|建立完整连续移动Showcase|L6798|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R215|真实运动测试不得仅依赖原地姿态采样|L6799|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|
|LMX-R216|同时验收响应、姿态、接触与运动一致性|L6800|Proposed|再起步与响应|按多个制动时点重入并测响应|Unknown|05|

## LMX-07

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R217|区分 Moving Turn、Quick Turn、Pivot、Turn In Place、Turn Start|L8172|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R218|运动方向与实体朝向分离|L8173|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R219|实体朝向与视觉模型朝向允许受控分离|L8174|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R220|Facing Policy 支持自由移动、目标、摄像机及外部朝向|L8175|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R221|转向分类同时考虑速度和方向变化|L8176|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R222|低速时不使用无效速度方向进行分类|L8177|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R223|180°转向具有确定性的左右选择|L8178|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R224|普通连续转向优先保持循环步态|L8179|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R225|身体倾斜优先依据实际运动趋势|L8180|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R226|预留运动方向不变但身体重新面向的动画族|L8181|Proposed|转向分类|分模式保留确定性转侧，独测直线折返|Unknown|06|
|LMX-R227|Pivot 具有制动、支撑、蹬地及离开语义|L8187|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R228|ACD 分别记录运动改向与素材根旋转|L8188|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R229|转向素材支持入口速度和支撑状态|L8189|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R230|转向候选先进行合法性过滤|L8190|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R231|合法候选采用可解释的连续代价评价|L8191|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R232|不强制选择品质不合格的最低代价候选|L8192|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R233|Pivot 出口与目标循环相位交接|L8193|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R234|Pivot 后半段不被普通 Start 无条件覆盖|L8194|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R235|转向支持受控重新规划与紧急接管|L8195|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R236|素材镜像必须验证武器、骨架及运动语义|L8196|Proposed|Pivot 候选|硬过滤后评分，缺片明确退化|Unknown|06|
|LMX-R237|原地转身采用明确的旋转权威|L8202|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R238|根旋转曲线避免被重复应用|L8203|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R239|研究受限的 Root Yaw Offset|L8204|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R240|Orientation Warping 作为独立高级增强|L8205|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R241|Warping 需要骨架、脊柱及足部约束|L8206|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R242|原始输入与表现方向承诺分离|L8207|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R243|采用迟滞机制稳定转向候选分类|L8208|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R244|不为全部角色强制配置相同转向能力|L8209|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R245|Turn Studio 提供轨迹、入口及候选诊断|L8210|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|
|LMX-R246|真实运动 Demo 同时验收响应、姿态及足部稳定性|L8211|Proposed|朝向和姿态|先测迟滞和选择稳定，扭转修正留待对照|Unknown|06|

## LMX-08

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R247|Distance Matching 作为 KV 通用高级采样能力|L9456|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R248|距离映射与 ActionClipTimeMap 分离|L9457|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R249|距离匹配复用现有 Playable 采样底层|L9458|Proposed|距离反查|只作为候选采样器，先证边界可解|Partial|09|
|LMX-R250|ACD 保留原始 XYZ 及旋转轨迹|L9459|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R251|原始素材运动、MotionProfile、实际运动分离|L9460|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R252|距离曲线具有明确的计算语义及单位|L9461|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R253|区分累计路程、净位移、剩余距离与轴向投影|L9462|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R254|距离反查优先使用经过验证的单调采样表|L9463|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R255|平台区间具有明确的多解处理策略|L9464|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R256|曲线拟合不得破坏距离映射合法性|L9465|Proposed|距离反查|只作为候选采样器，先证边界可解|Unknown|09|
|LMX-R257|Start 支持累计及增量距离驱动|L9471|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R258|Stop 支持预测剩余距离驱动|L9472|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R259|停止距离预测由明确的外部运动接口提供|L9473|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R260|距离匹配采用可配置播放倍率限制|L9474|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R261|显式处理匹配误差及超界情况|L9475|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R262|Pivot 采用分阶段距离及时间映射|L9476|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R263|支撑旋转阶段不强制使用平移距离驱动|L9477|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R264|Landing 区分接触前准备与真实接地|L9478|Proposed|环境位移|回读实际状态，不由采样判着地|Unknown|08|
|LMX-R265|Angular Matching 作为独立扩展策略|L9479|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R266|距离匹配与循环步态具有明确交接契约|L9480|Proposed|阶段距离匹配|分阶段限速并允许时间回退|Unknown|09|
|LMX-R267|区分自主位移、平台位移及外部修正|L9486|Proposed|环境位移|回读实际状态，不由采样判着地|Unknown|08|
|LMX-R268|碰撞阻挡触发受控重新规划或回退|L9487|Proposed|环境位移|回读实际状态，不由采样判着地|Unknown|08|
|LMX-R269|不因零位移无限冻结运动动画|L9488|Proposed|环境位移|回读实际状态，不由采样判着地|Unknown|08|
|LMX-R270|距离驱动不隐式修改 ADS ActionClock|L9489|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Unknown|09|
|LMX-R271|距离推进与静默 Seek 的事件语义分离|L9490|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Partial|09|
|LMX-R272|Distance Curve Baker 支持来源及质量记录|L9491|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Unknown|09|
|LMX-R273|距离求解模块能够独立于 PlayableGraph 测试|L9492|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Unknown|09|
|LMX-R274|Distance Studio 提供曲线与姿态关联预览|L9493|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Unknown|09|
|LMX-R275|建立固定时间与距离匹配的真实运动对照|L9494|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Unknown|09|
|LMX-R276|同时验收运动误差、姿态、脚滑及响应速度|L9495|Proposed|距离驱动的验证|隔离反查，对照固定时间与接触误差|Unknown|09|

## LMX-09

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R277|Pose Matching 作为独立于 MM 的通用动画能力|L10832|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R278|Pose Snapshot 与 Pose Feature 分离|L10833|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R279|Pose Schema 定义骨骼、特征及参考空间|L10834|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R280|匹配特征消除不相关的世界平移及整体朝向|L10835|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R281|支持位置、旋转及运动速度特征|L10836|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R282|使用明确单位及误差尺度进行归一化|L10837|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R283|不同动作族允许使用不同匹配权重|L10838|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R284|候选入口先经过语义及合法性过滤|L10839|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R285|接触状态支持硬过滤或软代价|L10840|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R286|优先实现有限入口搜索，再扩展完整 MM|L10841|Proposed|姿态入口|先做有限入口对照，延后完整搜索|Unknown|09|
|LMX-R287|Inertialization 作为可选过渡策略|L10847|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R288|区分姿态位置、速度及加速度连续性|L10848|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R289|惯性补偿记录源输出与目标姿态的差异|L10849|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R290|优先验证具有明确终止时间的三次补偿|L10850|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R291|弹簧及五次补偿作为后续对照算法|L10851|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R292|旋转补偿采用明确的四元数及旋转空间约定|L10852|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R293|Pose History 记录有效时间戳及姿态版本|L10853|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R294|零时间求值不得生成虚假速度历史|L10854|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R295|非连续采样及陈旧历史需要失效处理|L10855|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R296|重复中断从当前实际输出重新建立补偿|L10856|Proposed|惯性补偿|验证有限时长衰减，历史无效回退淡变|Unknown|09|
|LMX-R297|惯性补偿具有合理偏移限制及回退策略|L10862|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R298|区分惯性补偿与真实旧动画持续采样|L10863|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R299|Dead Blending 保留为独立实验策略|L10864|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R300|研究惯性过渡预测代价用于候选重排序|L10865|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R301|Pose Matching 不擅自覆盖 ADS 合法时间映射|L10866|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R302|Pose Feature 数据支持后续 MM 复用|L10867|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R303|研究 AnimationScriptPlayable 正式姿态处理路径|L10868|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R304|Transition Studio 支持姿态叠加及代价分解|L10869|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R305|使用四组受控实验验证入口匹配与惯性补偿的收益|L10870|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|
|LMX-R306|最终验收同时考虑连续性、运动趋势、接触及响应|L10871|Proposed|补偿与入口组合|量化净收益前不改变生产路径|Unknown|09|

## LMX-10

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R307|Stride Warping 作为独立姿态适配能力|L12087|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R308|支持步频及步幅联合适配|L12088|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R309|步幅适配具有素材及骨架相关范围|L12089|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R310|步幅适配不直接缩放整个角色|L12090|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R311|区分素材接触、估计接触及环境接触|L12091|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R312|Foot Lock 使用独立运行时生命周期|L12092|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R313|已有支撑锚点优先于普通步幅目标|L12093|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R314|接触仲裁支持连续置信度及迟滞|L12094|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R315|区分整脚、脚跟及脚尖约束|L12095|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R316|动态支撑物使用相对空间锚点|L12096|Proposed|步幅与锁脚|先测步频，按支撑物空间设计可释放目标|Unknown|09|
|LMX-R317|足部目标生成与 IK 求解分离|L12102|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R318|两段骨骼求解必须满足可达范围|L12103|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R319|保留膝关节弯曲方向及稳定性约束|L12104|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R320|Pelvis Adjustment 协调双腿可达范围|L12105|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R321|视觉骨盆修正不直接改变 KCC|L12106|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R322|Foot Placement 消费环境接触信息|L12107|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R323|支持不同足部地面查询策略|L12108|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R324|Step Prediction 作为独立增强能力|L12109|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R325|多种姿态处理统一进行足部目标仲裁|L12110|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R326|支撑约束不可达时允许安全释放|L12111|Proposed|足部求解|限制骨盆修正，必要时安全释放|Unknown|09|
|LMX-R327|建立明确的姿态处理阶段及顺序|L12117|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R328|Inertialization 与最终足部约束协调|L12118|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R329|外部动作可以配置姿态处理权限|L12119|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R330|KV Core 不直接依赖 ADS 业务类型|L12120|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R331|优先验证现有 Unity IK 作为可选求解后端|L12121|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R332|骨架定义、运行时绑定及约束状态分离|L12122|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R333|接触诊断支持世界及支撑物参考空间|L12123|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R334|区分累计脚滑、最大漂移及求解残差|L12124|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Partial|09|
|LMX-R335|建立多组可控连续运动演示|L12125|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|
|LMX-R336|姿态修正同时验收品质、接触及输入响应|L12126|Proposed|姿态处理顺序|独测漂移、路径和残差，专项后置|Unknown|09|

## LMX-11

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|LMX-R337|KV 支持普通开发者、策划及高级扩展开发者|L13347|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R338|KV Core 与高级动画扩展维持单向依赖|L13348|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R339|ARPG 集成层不进入通用动画核心|L13349|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R340|资产数量根据独立复用价值决定|L13350|Proposed|通用播放与外接能力|保留独立调用路径，检查引用图|Unknown|01|
|LMX-R341|ACD 继续作为正式通用动画素材定义|L13351|Proposed|小集素材|限制在合法可追溯的角色小集|Partial|03|
|LMX-R342|高密度分析数据允许独立存储|L13352|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R343|自动生成数据与手工修正分离|L13353|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R344|素材重新导入不得无条件覆盖策划配置|L13354|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R345|LocomotionProfile 提供可选能力集合|L13355|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R346|高级能力缺失时允许合法降级|L13356|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R347|编辑器优先按制作工作流组织|L13362|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R348|素材、移动、过渡及调试形成主要工作台|L13363|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R349|预览尽可能复用正式 Runtime 解析语义|L13364|Proposed|制作与验证工具|每片同步验收工具和观测|Partial|10|
|LMX-R350|支持可重复输入序列|L13365|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R351|Runtime Debugger 支持动画状态回溯|L13366|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R352|调试数据能够解释候选选择及失败原因|L13367|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R353|提供不同复杂度的播放 API|L13368|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R354|先建立小规模黄金测试动画集|L13369|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R355|素材准入需要骨架、运动及授权验证|L13370|Proposed|小集素材|限制在合法可追溯的角色小集|Unknown|03|
|LMX-R356|优先完成真实可操控的高级移动链路|L13371|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R357|研究进度与工程实施状态独立管理|L13377|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R358|正式施工前核对并归并历史决议|L13378|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R359|按完整能力里程碑逐步交付|L13379|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R360|编辑器与自动测试随 Runtime 同步建设|L13380|Proposed|制作与验证工具|每片同步验收工具和观测|Unknown|10|
|LMX-R361|Motion Matching 复用通用播放基础|L13381|Proposed|选择扩展|保留规则选择，暂缓完整特征库|Unknown|09|
|LMX-R362|允许不同角色采用不同动画选择策略|L13382|Proposed|选择扩展|保留规则选择，暂缓完整特征库|Unknown|09|
|LMX-R363|运行正确性与实际动画品质分别验收|L13383|Proposed|产品验证|分开验收可操作性、表现和合规|Unknown|10|
|LMX-R364|建立独立于 ARPG 的插件示例工程|L13384|Proposed|产品验证|分开验收可操作性、表现和合规|Unknown|10|
|LMX-R365|保留外部研究来源与独立实现记录|L13385|Proposed|产品验证|分开验收可操作性、表现和合规|Unknown|10|
|LMX-R366|商业发布前完成兼容、性能及授权验收|L13386|Proposed|产品验证|分开验收可操作性、表现和合规|Unknown|10|
