# 为什么同一条原则会有几个版本

早期 AP 讨论要解决“同一组动画曲线为何在多个招式里重复配置”。它把素材包成定义，但没完全分清共享属性和每次的播放要求。随后出现一个冲突。轻拳和重拳如果只改时长，复制两份骨架数据代价高，把时长塞回唯一共享定义又会互相污染。在 ACD-02 以后，“一段素材被谁使用”成为独立的问题。正式 AD 提供动作约束，独立工具可以直接运行 Clip，二者共用播放机制。这解释了为何原稿中既能看到禁止直绑，也能看到保留直放。

## 四次收敛各自回答什么

1. [DEV-00](../03_Historical_Development/ACD-DEV-00_Decision_Freeze_V1.0.md) 对前 192 项分类，给十条高层原则。它筛的是研究状态。五项被替代的提法仍留在账本供追踪。
2. [DEV-01](../03_Historical_Development/ACD-DEV-01_Technical_Selection_V1.1.md) 用 24 项把素材、时间、消费和图寿命分层，控制台上另有 16 项勾选。判断同号 BASE 前先看版本。
3. [DEV-02](../03_Historical_Development/ACD-DEV-02_Foundation_Spec.md) 讨论新旧输入能否共存，先查 F00。后来 ACD-11 的 F0…7 和 LMX-11 的 M0…6 描述产品路线。F05 指最小计划，F5 指高级移动。相同数字不能代表同一批授权。
4. [本轮综合提案](../05_Decisions/Unified_Architecture_Baseline_Proposal.md) 从既有角色反推需要什么。玩家在攻击期间反向时，首先缺的是一份当前运动结果。升级曲线拟合不会提供这个事实。先测事实如何传，再考虑新增字段、编辑工具和增强算法。

## 怎样从症状找到可修改的那一层

以“脚落得不对”为例。先查源片中的左右脚标注是否可靠，再核对裁剪后该脚点是否仍在，再查相位到素材时间的转换。若角色脚底在应当承重时仍向后滑，对照实际移动与原生步幅；若错误只在碰墙时出现，检查使用者是否把期望速度当成实际速度。经过这些检查仍有短时跳变，才值得对齐姿态入口或比较惯性过渡。每次只改变一个因素，才能知道哪个改动起了作用。

## 证据如何读

USER 指用户明确要求，SOURCE 指指定提交的实现，HISTORICAL 是原稿或旧报告，MEASURED 限本批留有输出的测量，REFERENCE 只支持所查主张，INFERENCE 标出推导边界，PROPOSAL 留待评审。MISSING 表示输入没有提供，BLOCKED 表示尝试执行后遇到阻碍。查 [版本键](../05_Decisions/Historical_Baseline_Crosswalk.md)、[冲突](../05_Decisions/Decision_Conflicts.md)、[授权](../05_Decisions/Implementation_Authorization.md) 和 [本批结果](../06_Engineering_Audit/Baseline_Test_Report.md) 可分别回答“曾经怎样写、现在建议什么、允许改什么、测到什么”。
