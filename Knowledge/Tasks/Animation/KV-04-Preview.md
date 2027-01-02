---
id: KV-04-PREVIEW
title: KineVance 隔离预览最小实现
type: DevelopmentTask
topic: Animation
status: Proposed
implementation_status: PendingManualValidation
source_agent: Codex
created: 2026-12-06
updated: 2026-12-06
---

# KV-04 下一次执行 · 隔离预览

沿总规划的依赖从 KV-01 已验证的手动采样基线开始。开工核对实际 SHA、Unity 许可和 Editor 程序集边界。参考研究书 05.01–05.04。

| 项目 | 施工内容 |
|---|---|
| 范围 | 提供 Editor-only 预览窗口，选择已有合成 Clip，复制专用 Animator 到隔离 Preview Scene，通过时间滑块采样姿态。 |
| 所有权 | 窗口负责预览 Scene、实例和播放图的建销。窗口关闭、切换资源和脚本重载应释放旧资源。 |
| 验收 | EditMode 验证 0、中点、末帧和向后拖动的真实姿态，验证打开后正式场景对象、活跃场景和脏状态保持原值。测试循环开关和切换 Clip 后的清理，再运行全量回归。 |
| 证据 | 记录编译日志、NUnit XML、退出码、提交 SHA 和实际 GUI 待验项。收尾根据结果自动更新下一张任务卡。 |

需要额外解决的 Preview API 或许可证问题应有可复验的失败证据。运行时角色适配与过渡诊断作为独立切片。

## 本轮结果

实现已推送到 PR #12，基线为 KV-01。源码及测试通过 C# 引用程序集编译，既有 .NET 回归 3/3，静态检查通过。真实 Editor 首次因许可证退出 198，隔离效果、采样结果和可视画面等待复验。

[代码 PR #12](https://github.com/anna1577623417/3D-ARPG-Template/pull/12) · [验证证据](https://github.com/anna1577623417/3D-ARPG-Template/tree/d859734302a13624c71137567a7f0217ed4bd739/Docs/Testing/KV-04) · [KV-05 任务卡](KV-05-ActionTime.md)

## 后续复验

Unity 6000.7.0b11 已在预览独立分支 `c899915` 复跑，EditMode 14/14、PlayMode 6/6。真实 Editor 验证确认专用预览 Prefab 与活动场景隔离。图形窗口和目标角色效果仍待人工。

[原预览 PR #12](https://github.com/anna1577623417/3D-ARPG-Template/pull/12) · [组合验收证据](https://github.com/anna1577623417/3D-ARPG-Template/blob/a4ec7dfcbdf3237de840fb2760fe771a52bb02f8/Docs/Testing/KV-05-Provider/README.md)
