# 14 · 插播_NTEvent跨系统交互_暂缓导入

> 归档状态：依据可见会话／历史摘要整理，非逐字转录。序号为归档顺序，不是原始消息 ID；不代表工程已实现。

## 用户提问

**用户原文（当前上下文保留）**

nt实现基于tl的对其他细节的其他系统的交互 导入问题可以先不管

## AI 回答整理

正式修订：NT Event 的主要价值是 ADTL 在统一时间下协调其他系统，而不是只为了替换 Unity Animation Event；导入工具暂缓。

ADTL → Action NT → NT Event Dispatcher → Motion/Equipment/Camera/VFX/SFX/Resource/Projectile/Interaction/Custom。武器拔出、挂接、卸下、投射物生成、相机冲击、UI 提示、特殊技能信号等是典型离散操作。若多操作必须原子一致，例如投掷武器时扣资源、卸下装备、生成投射物，应通过 ThrowWeaponRequest 这类业务命令由专门 handler 协调，而非靠同一时刻多个事件的偶然顺序。

Event Library 可采用分层浏览；Gameplay Tag 表示能力/状态，NT Event 请求操作，Gameplay Event 报告已经成立的事实。显式强类型 payload/handler，可硬编码复杂业务；Common 存放通用事件，专项事件存于自己模块。Preview 使用沙盒/模拟 handler，不产生真实副作用。
