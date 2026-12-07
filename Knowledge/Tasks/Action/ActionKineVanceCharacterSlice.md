---
id: ACTION-05-KV-CHARACTER
title: Action × KV 单角色正式装配切片
type: DevelopmentTask
topic: Action
status: Proposed
implementation_status: Blocked
source_agent: Codex
---

# ACTION-05 · 单角色正式装配切片

从 [ACTION-04 的审查与施工候选](../../Testing/Action/ActionKineVanceAdmission/README.md) 继续，代码以 PR #21 当前候选为准。

1. 官方 Unity CLI 登录并激活已批准的 Personal，先在锁定 Editor 的干净检出上补跑 ACTION-02、ACTION-03 原生 EditMode 与 PlayMode。归档日志、退出码、NUnit XML 和源码 SHA。每轮最多两次针对已复现编译或测试问题的修复复跑，每次 Editor 运行限 12 分钟。许可证或磁盘阻塞则停止 Editor 循环并记录现状。
2. 确认目标角色 Prefab 和 Clip，审定同一 Animator 的写入权、外部禁用/销毁回执、路由作用域及实际 AnimationEvent 兼容策略。正式施工前确定允许修改的单角色资产与调用入口。
3. 获批并通过原生回归后，在独立任务分支落实单角色最薄装配，验证 普通播放 → Locomotion → Action → Locomotion。增加双角色 ID 与重建绑定的隔离反例、释放时的单次终态回执检查，以及 Clip 导入和事件拒绝检查。游戏手感登记为人工验收。
