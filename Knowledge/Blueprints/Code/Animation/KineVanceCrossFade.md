---
id: BP-KV-002
title: KineVance 可中断的线性 CrossFade
type: CodeBlueprint
topic: Animation
status: Proposed
source_agent: Codex
created: 2026-12-05
updated: 2026-12-05
---

# KV-02 · 可中断的动画混合

## 输入与所有权

沿用 [KV-01](KineVancePlayback.md) 的专用 Animator、自有图和手动时钟。`Play` 直接替换并重播。`CrossFade(clip, durationSeconds)` 以秒为单位接受有限非负时长，空播放器直接播放。已有目标收到相同 Clip 请求时继续当前进度。切换到另一个目标且时长为零时立即替换。

## 运行时施工图

```mermaid
flowchart LR
    A[当前贡献 A] --> M[AnimationMixerPlayable]
    B[正在淡入的 B] --> M
    C[新目标 C] --> M
    M --> O[AnimationPlayableOutput]
    O --> T[专用 Animator]
```

开始切换时记录所有有效输入的当前权重。过渡进度为时间除以时长并夹到 0–1。每个旧输入的权重为其快照乘以剩余比例，新目标取得当前进度作为权重。所有 Clip 按自己的时间继续推进并停在各自末帧。再次中断时重新抓取权重，保持当下的合成姿态。零贡献节点于重定向时清理，过渡完成后释放全部旧节点。

例如 A 和 B 各占一半时请求 C。请求当帧权重为 0.5、0.5、0，随后半程为 0.25、0.25、0.5。三个 Clip 在该帧的子物体局部 Y 分别为 2、2、7，预期输出为 4.5。末帧只剩 C，其 Y 为 8。

## 验收与边界

- 用真实 PlayMode 分别检查上述三个权重、打断前后姿态、中点姿态、末姿态及剩余输入数。
- 对照快速重复请求、零时长、非法时长、同目标继续以及 KV-01 整套回归。AnimationLab 中可暂停后执行淡入并按 0.25 秒步进。
- 高频非零间隔的连续打断可能同时保留多个有贡献的 Clip。角色骨骼速度连续性、性能预算、实际手感留待后续实测。依据为 KV 研究书 02.02、02.03 与 05.04。
