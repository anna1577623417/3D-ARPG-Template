# ACTION-02 · Action × KV 运行时绑定候选

基线 `638456d`，验证源码 `41d12cb237adf32515d05827de04e432a9880ecf`。按 `STD-ARCH-INTEGRITY-001@8845da7` 核对范围及依赖。两端生产程序集保持独立。新增 Integration 依赖 Action 和 KV Runtime，Editor、Sandbox 和 Tests 未成为生产依赖。

| 检查 | 状态 |
|---|---|
| .NET | 锁定恢复，既有共享逻辑 20/20。此套件不装载 Unity 绑定。[TRX](Dotnet.trx) |
| C# 对照 Unity 引用程序集 | Runtime、Integration、Lab、预览和对应测试源码编译通过。[输出](managed-api.txt) |
| 静态目录治理 | 97 个资产文件、0 项违规。[输出](layout.txt) |
| 程序集图 | 12 个项目程序集，引用可解析，无环，生产无反向依赖。 |
| 真实 Editor 验收 | 初次因许可退出 198，未生成 NUnit XML。PlayMode 待运行。[日志](Editor.Initial.txt) |

候选使用由 Integration 组件拥有的 ActionClock、ClipPlayback 和 Marker 游标。启动前预检输入，原生 AnimationEvent 与显式 Marker 不在此候选中混用。三个新增 PlayMode 用例覆盖无效配置保留旧动作、替换及结束回执、禁用及销毁时释放和重启后的实例隔离。关注的失败范围是配置预检。资源耗尽等引擎底层异常尚无注入测试。

A0–A3 为独立 Integration 候选范围，未接线正式场景。A4 的真实引擎部分受阻。A5 是同一作者自审，独立复核待执行。A6 以草稿 PR、原始日志与下一任务交接。

[代码 PR #20](https://github.com/anna1577623417/3D-ARPG-Template/pull/20) · [施工蓝图](https://github.com/anna1577623417/3D-ARPG-Template/blob/385723d5bad44723383d2179469ee76779c47426/Knowledge/Blueprints/Integration/ActionKineVanceRuntimeBinding.md) · [下一次任务卡 ACTION-03](https://github.com/anna1577623417/3D-ARPG-Template/blob/385723d5bad44723383d2179469ee76779c47426/Knowledge/Tasks/Action/ActionKineVanceLabAcceptance.md)
