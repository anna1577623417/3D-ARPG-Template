---
uid: "CMB-RB-S02"
book: "CombatResearchBook"
title: "MotionProfile、三轴曲线与双角色对齐"
kind: "sidebar"
chapter_no: "S02"
order: 200
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
not_verified_in_unity: true
aliases: ["23 · 插播_战斗空间对齐与交互演出"]
source_labels: ["插播"]
edited_from: ["CMB-SRC-TXT", "CMB-SRC-D07", "CMB-SRC-Q23"]
source_paths: ["90_原始档案/05_附带参考资料/XZY三轴MotionProfile位移曲线.txt", "90_原始档案/02_原始技术文档/ARPG_Combat_07_Hit_Reaction_Poise.md", "90_原始档案/01_逐轮问答/23_插播_战斗空间对齐与交互演出.md"]
evidence_map: "99_编排元数据/EvidenceMap.csv"
---

# MotionProfile、三轴曲线与双角色对齐

累计位移、曲线外观和实际角色轨迹是不同的问题。导出的曲线即使肉眼连续，分段切线也可能让动作每经过一个 Key 就出现减速再加速；实际站位又受碰撞和动作约束。附带 TXT 的研究不属于可定位的逐轮会话，以下作为关联专题。〔E01〕

## 从动画采样到可复算的位移

**Proposal** · 原参考建议 RootMotion 采样 → 平滑 → 关键点提取 → 重新拟合 → AnimationCurve。Raw 保留全部 Key；Smooth 做关键点提取与 Auto Tangent；AggressiveSmooth 尝试 CatmullRom 拟合与 Key Reduction。在峰顶 0.48/0.50/0.52/0.54 一带看切线变换，比较 20 个采样以 5 个控制点表达或 30 个采样减到 5–8 个 Key。样本数是观察和方案，不是最优值。实际运行依旧读取累计三轴 $C(u)$，提交差分 $C(u_1)-C(u_0)$，回拖或变速保持从同一原点重建。〔E01〕

**Analysis（编者勘误）** · 关联 TXT 把 Catmull-Rom／Hermite 拟合与“连续二阶导”连在一起。一般分段三次 Hermite 在共享节点一阶切线且参数单位一致时保证 $C^1$；典型 Catmull-Rom 也不能仅凭名称保证各连接点 $C^2$。若验收需要加速度连续，应直接检查二阶导拼接或采用显式保证相应连续性的拟合。位置误差、端点、顶点时刻、轴向合成偏差与过冲宜分别测量。这里是重新核对数学定义所得，不改原件，不声称已测试 Unity 的 `AnimationUtility.SetKeyBroken`／FreeSmooth 行为。〔E01〕

## 把根站位与视觉接触分开

**SourceFact** · 用户观察识破演出有向主角一侧的微移，并指出它可能归动画／演出。历史讨论未证实该原作的根、骨骼或对齐算法。研究候选分为 Motion Warping（修根轨迹）、Position/Rotation Alignment（相对站位）、Interaction Anchor（共享基准）、Paired Animation（配对姿态）与 Contact IK（手脚／武器精修）；Motion Matching 负责动作选择。〔E02〕

**Proposal** · 识破按确认结果、空间对齐、足/武器锁接触、释放排列。历史二维例相对初始 X=.55 m、Z=1.65 m，对齐目标 X=-.35 m、Z=1.1 m，用线性或 SmoothStep 消除偏差。36f 参考动作中 [0,6) 对齐、[6,20) Contact IK、[0,24) 交互锁、[24,36) 恢复，不是实测参数。ADTL Common/Motion 可配置 Anchor、轴偏移、NT 曲线、最大距离／角度、跟踪、碰撞及失败策略；复杂配对用独立 Interaction Profile。〔E02〕

逻辑对齐由 Motion/KCC 使用实际可达位置；KV 过渡和 IK 可缩小画面误差，但不能无约束去改逻辑代理或穿墙。流程为已提交 CombatResult → InteractionRequest → Scheduler → InteractionSession → KCC / KV / IK → 释放。墙挡时选择有上限的缩小修正、备用演出或退出，已成立的防御结果保留。〔E02〕

**OpenQuestion** · 验收要覆盖不同初始距离、角度、墙体、参加者取消与第三方介入，并用实际动画查看脚底和武器接触。三轴曲线误差与双角色 IK 是独立可测问题。〔E02〕

## 来源与导航

在 [EvidenceMap](../99_编排元数据/EvidenceMap.csv) 按本章 UID 和 〔E编号〕定位证据。关联原件：

- CMB-SRC-TXT [曲率（Curvature）不连续](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/05_%E9%99%84%E5%B8%A6%E5%8F%82%E8%80%83%E8%B5%84%E6%96%99/XZY%E4%B8%89%E8%BD%B4MotionProfile%E4%BD%8D%E7%A7%BB%E6%9B%B2%E7%BA%BF.txt)
- CMB-SRC-D07 [第 07 章：受击反应、硬直、韧性、霸体与打断机制](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/02_%E5%8E%9F%E5%A7%8B%E6%8A%80%E6%9C%AF%E6%96%87%E6%A1%A3/ARPG_Combat_07_Hit_Reaction_Poise.md)
- CMB-SRC-Q23 [23 · 插播_战斗空间对齐与交互演出](../90_%E5%8E%9F%E5%A7%8B%E6%A1%A3%E6%A1%88/01_%E9%80%90%E8%BD%AE%E9%97%AE%E7%AD%94/23_%E6%8F%92%E6%92%AD_%E6%88%98%E6%96%97%E7%A9%BA%E9%97%B4%E5%AF%B9%E9%BD%90%E4%B8%8E%E4%BA%A4%E4%BA%92%E6%BC%94%E5%87%BA.md)

[[MOC|阅读地图]]
