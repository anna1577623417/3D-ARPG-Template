# DBG 逐号账本

[回决议入口](README.md) · [原稿](../../Original/ACD.md) · [状态定义与版本对照](Historical_Baseline_Crosswalk.md) · [逐条完整字段](Decision_Traceability.csv)

原句按表格单元格保留，行号均指原稿。历史设计状态、实现证据与测试分别记录。全表本轮仅限 AuditOnly，各编号整体验收默认 NotRun，已实测的独立子项见 CSV 的 ComponentTest 列，单条批准依据未独立取得。分组建议为本轮分析，不改写历史。每行 WP 与 AT 同号。

## KV-DBG-00

|编号|原句|行或旁证|历史状态|约束对象|本轮建议|实现|WP / AT|
|---|---|---|---|---|---|---|---|
|DBG-R001|KV 建立独立的结构化诊断基础设施|L11392|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R002|诊断系统不拥有动画播放权威|L11393|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R003|HUD、日志及离线视频使用统一快照来源|L11394|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R004|按 Trace Channel 配置记录范围|L11395|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R005|区分 Snapshot、Event、Metric、Pose Sample|L11396|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R006|Unity Console 与结构化 Trace 分离|L11397|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R007|每次实验拥有唯一 RunId|L11398|Proposed|时间与档案|保留多对多映射和同 Tick 顺序|Unknown|10|
|DBG-R008|区分逻辑 Tick、渲染帧、求值及姿态采样|L11399|Proposed|时间与档案|保留多对多映射和同 Tick 顺序|Unknown|10|
|DBG-R009|视频建立独立 FrameMap|L11400|Proposed|时间与档案|保留多对多映射和同 Tick 顺序|Unknown|10|
|DBG-R010|同一 Tick 内保留真实事件顺序|L11401|Proposed|时间与档案|保留多对多映射和同 Tick 顺序|Unknown|10|
|DBG-R011|区分动画速度输入与实际运动速度|L11402|Proposed|时间与档案|保留多对多映射和同 Tick 顺序|Unknown|10|
|DBG-R012|区分离线求值、实机录制与重新模拟|L11403|Proposed|时间与档案|保留多对多映射和同 Tick 顺序|Unknown|10|
|DBG-R013|骨骼数据具有明确参考空间|L11404|Proposed|证据与归档|保留清单、校验值和私有访问边界|Unknown|01|
|DBG-R014|Manifest 记录实际执行源码与环境|L11405|Proposed|证据与归档|保留清单、校验值和私有访问边界|Unknown|01|
|DBG-R015|实验记录原则上追加而非覆盖|L11406|Proposed|证据与归档|保留清单、校验值和私有访问边界|Unknown|01|
|DBG-R016|大文件及私有资源采用独立准入策略|L11407|Proposed|证据与归档|保留清单、校验值和私有访问边界|Unknown|01|
|DBG-R017|诊断数据支持自动异常定位|L11408|Proposed|异常归因|记录原始量和推理限制|Unknown|10|
|DBG-R018|区分实测、估计及 AI 推断|L11409|Proposed|异常归因|记录原始量和推理限制|Unknown|10|
|DBG-R019|诊断功能不得改变正常动画语义|L11410|Proposed|诊断所有权|对照开关前后事件与动作序列|Unknown|01|
|DBG-R020|每次开发实验能够通过 Git 档案追溯|L11411|Proposed|证据与归档|保留清单、校验值和私有访问边界|Unknown|01|
