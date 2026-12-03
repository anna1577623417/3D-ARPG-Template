# 3D ARPG Template

INF-001 建立 Unity ARPG 模板的研发基础设施。Sandbox 提供一个生命值实验。

## 从干净检出启动

1. 用 Unity Hub 安装 **Unity 6000.0.62f1**，登录并激活适用的 Unity 许可证。按需添加 Android Build Support（含 SDK、NDK、OpenJDK）及 WebGL Build Support。Windows 编辑器可构建 Windows x64，使用 IL2CPP 时另外安装相应模块及工具链。
2. 安装 **.NET SDK 8.0.416**。在 Windows PowerShell 执行 `./Scripts/Dev.ps1`，依次恢复依赖、初始化并编译 Unity、运行三种测试，再打开工程。可用 `-Action Init|Compile|Test|Open` 单独执行，或通过 `-UnityPath` 指定编辑器。运行批处理前先关闭正在使用同一工程的 Unity Editor。
3. 打开 `Assets/Arpg/Sandbox/Sandbox.unity` 并进入 Play Mode。点击 **Damage 25** 与 **Heal 25**，读数依次为 100、75、100。

只运行纯 C# 编译和测试时，在仓库根目录执行：

```sh
dotnet restore Dotnet/Tests --locked-mode
dotnet test Dotnet/Tests --no-restore -c Release --logger trx --results-directory Artifacts/dotnet
```

通过 Unity Test Runner 窗口分别运行 EditMode 与 PlayMode。Unity 首次打开会生成本机缓存和未设置的默认项目配置。若产生需要共享的设置，审查 diff 后由任务 PR 提交。

[工程知识库](Docs/README.md) · [CI 配置](Docs/CI.md) · [开发状态](Docs/Status.md) · [INF-001 交接](Docs/Handoffs/INF-001.md)
