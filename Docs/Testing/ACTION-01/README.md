# ACTION-01 · ActionClock × KineVance 真实配对验收

Action 候选 `d51a36c` 与 KV 候选 `606f73f` 在独立分支组合。实测源码提交 `1dce3b6dcf1da9aabc613bb8de33f1eb7100fc6e`。两次独立干净检出分别执行 Unity 6000.7.0b11 和 .NET SDK 8.0.416 的回归。

| 检查 | 结果 |
|---|---|
| 真实 Unity EditMode | 31/31，退出 0。[NUnit XML](EditMode.xml) |
| 真实 Unity PlayMode | 19/19，退出 0。包括两项真实 ActionClock 配对。[NUnit XML](PlayMode.xml) |
| .NET | 20/20，锁定依赖恢复。[TRX](Dotnet.trx) |
| 目录治理 | 91 个资产文件、0 项违规。[输出](layout.txt) |
| 程序集图 | 11 个程序集，项目引用可解析且无环。Action 和 KV Runtime 互不引用，Action 只由测试程序集消费。 |

新增测试直接驱动生产 ActionClock、KV 进度映射、Marker 游标与 Unity PlayableGraph，并观察动画子对象的位置。通过原生实测确认暂停期间重复快照维持姿态且 Marker 不重发，完成时末端 Marker 先于完成回执。显式替换要求先消费旧取消再开始新绑定。迟到的旧进度和重复取消不会改写新姿态，角色根位置保持原值。原有模拟输入回归保留。

A0–A3 本轮适用范围是双方独立候选和 PlayMode 测试组装。A4 该范围下的组合回归通过。A5 为同一作者自审，独立复核待执行。A6 以草稿 PR 和下一张任务卡交接。生产场景绑定、跨角色身份、配置失败后的提交语义和原生 AnimationEvent 策略留待下一切片与契约审核。

[Editor 日志与退出码](Editor.txt) · [代码 PR #19](https://github.com/anna1577623417/3D-ARPG-Template/pull/19) · [下一张任务卡 ACTION-02](https://github.com/anna1577623417/3D-ARPG-Template/blob/d87fd832a3d0a4fabc89b435defe0911a5c96cd2/Knowledge/Tasks/Action/ActionKineVanceRuntimeBinding.md)
