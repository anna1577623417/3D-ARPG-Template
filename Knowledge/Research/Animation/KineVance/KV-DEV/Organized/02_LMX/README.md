# LMX · 从输入到移动姿态

整卷围绕一个复现问题展开。松键后很快反向，为什么模型先站稳、摆头、最后才向后移动？先排输入与实体运动，再查动画选择和时钟，最后才有条件讨论骨骼连续性。

|阅读顺序|带着问题读|
|---|---|
|[LMX-00 从单个片段到可中断的混合](LMX-00_Animation_Architecture.md)|拆开时间、权重、实例|
|[LMX-01 混合器与动画节点组合](LMX-01_Mixers.md)|MISSING ORIGINAL，仅存预告和旁证|
|[LMX-02 参数的单位、来源和响应时间](LMX-02_Parameters.md)|定位响应被哪一级拖慢|
|[LMX-03 同一相位，为什么要采不同的帧](LMX-03_Time_Gait_Sync.md)|判断谁落脚、谁派发事件|
|[LMX-04 一次切换需要解析哪些规则](LMX-04_Transition_Library.md)|从默认规则解析到特殊动作对|
|[LMX-05 中断、重播与图的寿命](LMX-05_Interruption_Lifecycle.md)|中断后谁仍可写姿态|
|[LMX-06 起步、急停和重新发力](LMX-06_Start_Stop_Restart.md)|决定保留相位还是重新发力|
|[LMX-07 转向、折返和锁敌侧移](LMX-07_Turn_Pivot.md)|分开自由折返与锁敌反向|
|[LMX-08 用运动距离选择素材时间](LMX-08_Distance_Matching.md)|选对距离定义再反查源秒|
|[LMX-09 用姿态选入口，用惯性维持趋势](LMX-09_Pose_Matching_Inertialization.md)|先找入口，再对连续性做补偿|
|[LMX-10 步幅、支撑与地形约束](LMX-10_Stride_Warping_Foot_Lock.md)|脚在什么参考系下才算稳定|
|[LMX-11 从研究走到可验收的工具](LMX-11_Product_Architecture.md)|如何独立制作并重放失败|

## 与其他卷共享的数据

[ACD](../01_ACD/README.md) 提供素材边界和可复核语义，[LOC](../07_Locomotion_Research/README.md) 把表现问题放进运动时序。章节中的 DCS、实验与案例保留原编号，局部编号按章检索，例如 LMX-09 的 POSE-AT01 和 LMX-10 同名条目测量不同问题。原型数字、历史证据和本次实测分开，后者见 [回归记录](../06_Engineering_Audit/Baseline_Test_Report.md)。原决议编号缺口为 R001–012、R037–066，保留 Unknown。
