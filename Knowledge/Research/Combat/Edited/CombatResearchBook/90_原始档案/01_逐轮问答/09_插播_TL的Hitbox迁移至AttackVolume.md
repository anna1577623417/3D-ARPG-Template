# 09 · 插播_TL的Hitbox迁移至AttackVolume

> 归档状态：依据可见会话／历史摘要整理，非逐字转录。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

既然攻击盒不唯一，之前TL的hitbox能不能全部搬到attack Volume，并保持始终权威的nt

## AI 回答整理

同意将主 TL 中所有可编辑 Hitbox 数据迁移到 Attack Volume 专项模块。Common 可以隐藏、摘要、展开只读投影，双击跳转到专项页。不能存在两套可独立修改的攻击窗口。

One Action · One Timeline Authority · Multiple Specialized Editors。每个 ActionInstance 一个 ActionClock，编辑会话一个 PreviewClock。所有标签页读同一个 NT，切页不暂停或重置求值。KV 的 clip NT 由 TimeMapper 映射，不必与 Action NT 等值。独立生成的投射物允许独立生命周期，不是普通动作的第二套时间权威。

AD 下逻辑结构：TimelineData/Common + AttackVolumeModule（Definitions、Windows、Spawn Events）。同一个世界时间拖动播放头，各页显示一致的进度。
