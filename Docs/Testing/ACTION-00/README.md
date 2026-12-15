# ACTION-00 · 动作生命周期独立验证

基线 `infra/unity-6-7@d838733`，源码实测提交 `db83503e05a95ca457ef0a828aeeeb4da03dbfa2`。Unity 6000.7.0b11、.NET SDK 8.0.416，在独立干净检出上运行。

| 检查 | 结果 |
|---|---|
| 真实 Unity EditMode | 10/10，退出 0。包括五项新增的 ActionClock 测试。[NUnit XML](EditMode.xml) |
| 真实 Unity PlayMode | 1/1，退出 0。运行现有基础设施用例。[NUnit XML](PlayMode.xml) |
| .NET | 锁定恢复，8/8。Unity 与 .NET 共用新增的纯 C# 测试源码。[TRX](Dotnet.trx) |
| 静态治理 | 39 个资产文件、0 项违规。[输出](layout.txt) |

验证开始、暂停并保持时刻、恢复、自然结束、暂停时取消、显式替换、迟到 ID 与非法输入。配分测试比较等量逻辑秒数的不同帧划分。生产 Action 程序集无 UnityEngine 和 KV 引用。Git 试算可与 `feature/kv-action-provider-probe` 自动组树，后续仍需在组合工程运行真实配对。

本轮遵循 `STD-ARCH-INTEGRITY-001@8845da7`。A0–A3 的范围为独立生命周期，批准的共享业务契约仍待定。A4 独立验证通过，实际跨模块验收待 ACTION-01。A5 为自审，独立审查待执行。A6 通过独立 PR 和任务卡交接。

[Unity 退出码与日志](Editor.txt) · [代码 PR #18](https://github.com/anna1577623417/3D-ARPG-Template/pull/18) · [生命周期蓝图](https://github.com/anna1577623417/3D-ARPG-Template/blob/304be9c22da4fd9a78103f4089eaf794ae2dd051/Knowledge/Blueprints/Code/Action/ActionLifetime.md) · [下一张任务卡](https://github.com/anna1577623417/3D-ARPG-Template/blob/304be9c22da4fd9a78103f4089eaf794ae2dd051/Knowledge/Tasks/Action/ActionKineVancePairing.md)
