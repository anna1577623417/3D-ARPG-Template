# KV-04 · 隔离预览验证

源码提交 `3e6caaaea40e414105e8861651705ab48e4e8676`。独立预览直接基于已验证的 KV-01，便于单独审查和回归。[代码 PR #12](https://github.com/anna1577623417/3D-ARPG-Template/pull/12)

| 检查 | 状态与证据 |
|---|---|
| 静态治理 | PASS · 66 个资产文件、0 项违规。[原始输出](layout.txt) |
| C# 对照 Editor 引用程序集 | PASS · Runtime、Sandbox、Editor 与两套 Unity 测试源码编译通过。[输出](managed-api.txt) |
| 既有 .NET 回归 | PASS · 干净检出锁定依赖恢复后 3/3。[TRX](Dotnet.trx) |
| Unity Editor 导入及 EditMode | BLOCKED · 当前 Personal 许可不可用，进程退出 198，未生成 NUnit XML。[日志节选](Editor.txt) |
| 真正 PlayMode 及可视预览 | NOT RUN · 等待恢复 Editor 许可。 |

EditMode 新增两项用例。第一项验证前进与回拖的实际 Marker 姿态。第二项验证活动场景、根对象数、脏标记与预览场景数，并重试关闭与非法 Clip 路径。恢复许可后，在无 Library 的独立检出运行 EditMode 和 PlayMode，再手动查看预览画面。

工具路径为 Tools → ARPG → Animation → Clip Preview。选中 `ANIM_MarkerRise.anim` 或 `ANIM_MarkerDrop.anim` 后拖动 Time 滑块。窗口使用为合成曲线设计的 Marker Rig，正式角色 Prefab、Humanoid 和渲染管线兼容性留待扩展。

[施工蓝图](https://github.com/anna1577623417/3D-ARPG-Template/blob/31c281391c930e57b386c0e88037f3c849220114/Knowledge/Blueprints/Code/Animation/KineVanceClipPreview.md) · [下一次任务卡 KV-05](https://github.com/anna1577623417/3D-ARPG-Template/blob/31c281391c930e57b386c0e88037f3c849220114/Knowledge/Tasks/Animation/KV-05-ActionTime.md)

## 后续真实复验 · 2026-12-06

作用域失效的原始问题已通过专用 Editor-only Prefab 修正。Prefab 直接实例化到 Preview Scene。干净候选 `c899915` 在 Unity 6000.7.0b11 上 EditMode 14/14、PlayMode 6/6，各退出 0。原有场景隔离、资源数量和姿态断言通过，空 Clip 路径也通过。图形窗口效果仍待人工验收。

[EditMode XML](EditMode.Verified.xml) · [PlayMode XML](PlayMode.Verified.xml) · [Editor 退出码](Editor.Verified.txt) · [首次失败与组合回归](https://github.com/anna1577623417/3D-ARPG-Template/blob/a4ec7dfcbdf3237de840fb2760fe771a52bb02f8/Docs/Testing/KV-05-Provider/README.md)
