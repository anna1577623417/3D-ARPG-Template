---
uid: "KV-N-0007"
book: "KineVance"
chapter_no: "02.04"
order: 70
kind: "chapter"
status: "Proposed"
implementation_status: "NotStarted"
body_mode: "edited"
editorial_status: "needs_review"
source_coverage: "manual_QA_plus_report"
source_labels:
  - "ADR-019"
tags:
  - "kv/book"
  - "kv/chapter"
source_paths:
  - "90_Sources/OriginalQA/KV动画系统.md"
  - "90_Sources/Reports/ADR-019_2DBlendSpace_四角色架构评审.md"
source_ids:
  - "KV-QA-006"
  - "KV-QA-009"
  - "KV-QA-010"
previous: "01_Book/02_动画Runtime与姿态/02-03_InertializationRebase与姿态历史"
next: "01_Book/02_动画Runtime与姿态/02-05_步态相位同步停止与脚滑诊断"
edited_from: "KineVance Integrated v1 / P01"
evidence_map: "99_Metadata/EvidenceMap.csv"
---

# 02.04 · 1D Mixer 与 2D BlendSpace 的算法

> [!abstract] 本章导读
> 本章沿研究依赖重新编排，来自原始问答与技术报告；并非历史对话逐字稿，也不等于已批准的实现规范。
> **相关原始会话**：[[80_Conversation/TurnFiles/KV-QA-006|KV-QA-006]] · [[80_Conversation/TurnFiles/KV-QA-009|KV-QA-009]] · [[80_Conversation/TurnFiles/KV-QA-010|KV-QA-010]]

## 问题、结论与技术逻辑

对于 Walk 与 Run 的速度阈值 `v0=2m/s`、`v1=4m/s`，角色实际速度 3m/s 时，线性混合参数 `u=(v-v0)/(v1-v0)=0.5`，于是权重各为 0.5。权重计算正确并不意味着脚步同步。

2D BlendSpace 必须先定义参数语义。笛卡尔坐标 `(vx,vz)` 适合平面分布的动画样本；方向混合则要处理角度周期性和速度幅度。Animancer v8 的 Cartesian 与 Directional Mixer 使用不同的 Gradient Band 模型，而不是统一套入三角插值。

自研方向是一个统一资产、多个可替换权重 Solver：先对 Gradient Band 与三角剖分作同数据集验证，暂缓 RBF 等高级候选。不能把四角色专家视角的“技术辩论”误写成已经运行了四个独立 AI Agent。

## 原技术研究中的关键实现细节


> [!note] 资料版本说明
> 以下是按本章主题筛选的**源研究正文节选**，保留原始技术用语并调整章节层级。完整报告在文末链接，不能把源报告的候选设计误认为 Unity 实测结果。


### 2. 术语：输入参数与动作语义

局部运动参数 `p=(vx,vz)`：右为 +x，前为 +z。对移动速度向量，`r=√(vx²+vz²)` 为速度大小，`θ=atan2(vx,vz)` 为相对于角色朝向的移动方向。对另一种 BlendSpace（例如前倾程度+举枪仰角），两个数值并不构成方向，**不能使用 Directional 的角度语义**。

最小数据集 D0：Idle `(0,0)` + 八个方向的 Walk（八个方向在方形格点边界，轴向点如 `(1,0)`、对角点如 `(1,1)`；对角点并非单位半径）；D1：D0 + 八方向 Run（按相同格点整体放大 2.5 倍）；D2：部分缺失斜方向、前后速度不等、从 Sprint 转向。对于 3D ARPG，还应验证 Free Movement 与 Lock-on Strafe 两套参数语义。


### 5. 独立数学参考实验

使用 9 个平面采样点（Idle在原点，8方向落在坐标为 -1、0、1 的方形边界；轴向点与对角点到原点的半径不同）进行离线 Python 计算。测试输入 `(x,z)=(0.75,0.25)`：
- 三角重心坐标：Right约50%，Idle约25%，FrontRight约25%；其它点约0%。
- 归一化高斯 RBF，统一 σ=0.70：Right约52.15%，Idle约18.80%，FrontRight约18.80%，Front约6.78%，其余样本仍然有非零值。
- 在恰好 `(0,0)` 原点，归一化高斯 RBF 的 Idle 只约63.0%，不是100%；在 `(1,0)` Right 约70.2%，不是100%。因此这种正值归一化核**并非样本点精确插值**。
- 所有样本共线时，SciPy Delaunay 拒绝生成二维三角网，这是可重复的几何退化行为。自己的系统需要按策略降维为1D混合、拒绝资产或提供显式回退。

这些是数学参考结果，不是 Animancer 8.0 在 Unity 中的执行结果，也不是对全部 RBF 方法的统一结论。

## 工程验证与开放问题


- **待验收**：验收：零速度、重合样本、方向反转、缺失象限、非均匀阈值和越界输入产生稳定可解释的权重。

- **开放问题**：实际 2D 求解器选择仍为 Proposed，需要代码和动画视觉基准。

- **验证状态**：这是历史研究与编辑整理，未因本次打包而运行 Unity 6.6、PlayMode、Profiler 或源码编译。

## 原始出处和相关阅读


- 原始技术报告：[[90_Sources/Reports/ADR-019_2DBlendSpace_四角色架构评审|ADR-019_2DBlendSpace_四角色架构评审.md]]

- 相关逐轮原文：[[80_Conversation/TurnFiles/KV-QA-006|KV-QA-006]] · [[80_Conversation/TurnFiles/KV-QA-009|KV-QA-009]] · [[80_Conversation/TurnFiles/KV-QA-010|KV-QA-010]]

- 完整手动会话：[[90_Sources/OriginalQA/KV动画系统|KV动画系统.md（逐字原件）]]

- 研究决议状态：[[03_Decisions/DecisionLedger|Decision Ledger]]


---


上一章：[[01_Book/02_动画Runtime与姿态/02-03_InertializationRebase与姿态历史|02.03 · Inertialization、Rebase 与姿态历史]]
　·　
下一章：[[01_Book/02_动画Runtime与姿态/02-05_步态相位同步停止与脚滑诊断|02.05 · 步态相位同步、停止与脚滑诊断]]

