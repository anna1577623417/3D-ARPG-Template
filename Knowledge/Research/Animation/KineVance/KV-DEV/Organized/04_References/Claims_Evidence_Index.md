# 哪些主张可以携带到下一阶段

核验日 2026-12-16 UTC。证据等级取决于问题本身。接口存在看对应版本手册，算法条件看定义或论文，项目行为要回到该次提交及实验。下表中的结论只有列出的范围有效。补链表中的原句也可以直接作为恢复锚点的检索词。

|原稿问题|本轮读到的依据|对 KV 的影响及反例|
|---|---|---|
|LMX 329、2127 普通同步及足相位|[REF-108](Reference_Links.md#ref-108) 和 [REF-133](Reference_Links.md#ref-133) 区分调整有效速度与素材上左右脚接触点对齐|周期相同仍可能反脚。先查素材标记是否对齐，再看同周期播放。|
|LMX 931、1472、1210 参数抖动|[REF-095](Reference_Links.md#ref-095) 区分轴平滑与样本权重速度。[REF-078](Reference_Links.md#ref-078) 给时间步衰减。[REF-079](Reference_Links.md#ref-079) 给自适应滤波条件|串联滤波会改变延迟。指数衰减的半衰期 h 对应 T90=h·log₂10。1€ 的候选价值要用含噪输入验证，DOI 落地页拒绝访问，作者页与题录可核。|
|LMX 3313 过渡库能否覆盖入口|[REF-180](Reference_Links.md#ref-180) v8.3 变更说明把组合级 Normalized Start Time 列为新增|原记录研究 8.0.0，不能从这一页推导旧版已有此能力。|
|LMX 5230、5518 图生命周期|[REF-142](Reference_Links.md#ref-142) Evaluate 更新连接节点，[REF-160](Reference_Links.md#ref-160) DestroySubgraph 递归处理输入|零时间预览仍要计求值，销毁前明确独占边。文档不能给出本项目节省的毫秒数。|
|LMX 6515、7803 急转后半段又起跑|[REF-044](Reference_Links.md#ref-044) 当 Pivot 数据库活动时清掉 IsStarting|借鉴候选过滤思路。自由折返要求实体转身，锁敌反向时朝向可不动，二者不可按同名标签选片。|
|LMX 6983–6988 支撑腿如何影响转向|[REF-189](Reference_Links.md#ref-189) 至 [REF-192](Reference_Links.md#ref-192) 均核题录，步行、圆弧转向与改变落脚位是不同问题|不从论文题名推演哪一只脚必然着地。游戏中的脚位标签仍须对照实测接触。|
|LMX 8363–8365、8854 距离使用|[REF-107](Reference_Links.md#ref-107) 按目标距离查询，[REF-152](Reference_Links.md#ref-152) 以实际移动量推进并允许限速|墙阻挡时命令距离可能很大而实际距离为零，后者驱动的采样要设计停滞回退。Set Playrate 的独立 API 未逐字段核实。|
|LMX 9672、10314 姿态连续|[REF-092](Reference_Links.md#ref-092) GDC 概要、[REF-154](Reference_Links.md#ref-154) 三次补偿代价与 [REF-153](Reference_Links.md#ref-153) 旧姿态外推，三者关注点不同|位置连续无法推出速度连续。应另测角速度、接触与连续打断，不能把 CrossFade 当作惯性化实测。|
|ACD 5114、5166 根位移|[REF-132](Reference_Links.md#ref-132)、[REF-158](Reference_Links.md#ref-158)、[REF-162](Reference_Links.md#ref-162) 与 [REF-168](Reference_Links.md#ref-168) 分别给出烘焙、增量计算与 OnAnimatorMove 条件|不能假定关闭根运动后仍有可靠增量，不能把 Generic 原轨迹等同 Humanoid 导入增量。|
|ACD 5352 曲线光滑度|[REF-084](Reference_Links.md#ref-084)、[REF-085](Reference_Links.md#ref-085) 分别说明保形与二阶连续|等距节点值 0、0、1、0 采用中心差分内切线和一侧差分端切线。首段末加速度为 2，下一段初加速度为 4，斜率均为 0.5。普通 Hermite 只约束值和一阶导。|
|ACD 11124 视频帧对应|[REF-183](Reference_Links.md#ref-183) 说明时序数据存在延迟|要记录采样时刻与返回时刻，实时 HUD 读到的性能样本不能直接贴在同一帧。|
|ACD 14182、14487 特征选择|[REF-169](Reference_Links.md#ref-169) 当前落点为 Learned Motion Matching 摘要，[REF-098](Reference_Links.md#ref-098) 给出通道、镜像和预处理选项|摘要不能证明原文的具体特征表或维数。按样本集统计方差后若新增素材，归一化索引要重新审查。|

## 仍需回查

- [原址清单](Original_URLs.csv) 中 YouTube 仅有地址和显示名，重试时按视频 ID、标题与作者三项核实。手机片段、时间戳和原交互组件未恢复。原文站点名后的“+N”没有保存其余网址，不把 N 推算为已收录文献数。
- ACD 11797 的具体警告逐项归因、LMX 12911 的原技术演讲仍缺直接证据。Animancer 8.0.0 源码方法名仅是历史研究线索。原文自述看过的专有实现不作为此轮核验结果。
- ACD 2637–2640 和 15640–15642 的未链接源码沿 [工程审计](../06_Engineering_Audit/KV-DEV-00_Current_Architecture.md) 核查。ACD 4955、5328 的 XZY 是历史资料标题，不能直接推为运行时向量的轴顺序。
