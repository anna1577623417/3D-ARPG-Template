# ADR 001 Unity、纯 C# 与 Sandbox

状态：采用，Unity 首次执行待验收。

Unity 工程位于仓库根目录，采用 Built-in Render Pipeline 和最小包清单。Core 使用不引用 UnityEngine 的 asmdef，.NET 项目从其实际路径编译成 netstandard2.1。EditMode 与 .NET 共享 NUnit 断言，PlayMode 通过真实场景加载验证组件接线。各实验使用独立 MonoBehaviour，在 Sandbox 场景中添加组件即可扩展。需要独立隔离时再增设场景与加载测试。

PR 始终运行纯 C#。持有许可证的 Unity 工作流只接受主分支持续运行、定时回归及经审核的手动运行。审批人按分支与提交决定是否允许有密钥的执行。

当前引擎版本由 [ADR 002](002-unity-6-7.md) 决定。
