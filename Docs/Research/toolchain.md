# 工具链研究

- Unity 6000.0.62f1 是已发布的 Unity 6.0 补丁。2026-12-03 通过 Docker Hub API 检查 `unityci/editor:ubuntu-6000.0.62f1-{base,windows-mono,android,webgl}-3.2.0`，四个标签均返回 HTTP 200。该检查证明镜像标签可查询。 [Unity 发布页](https://unity.com/releases/editor/whats-new/6000.0.62f1) · [GameCI 镜像](https://hub.docker.com/r/unityci/editor/tags)
- UPM 直接依赖为 Test Framework 1.4.6 与内置 IMGUI 1.0.0。官方 UPM 元数据核对了 NUnit 2.0.3 和 JSON 序列化模块 1.0.0。编辑器首次完成解析后应核对 `Packages/packages-lock.json`。 [Unity Test Framework](https://docs.unity3d.com/Packages/com.unity.test-framework@1.4/manual/index.html)
- .NET SDK 8.0.416 精确锁定。NuGet 锁定 NUnit 3.14.0、适配器 4.6.0、Microsoft.NET.Test.Sdk 17.11.1 及其传递依赖。 [SDK 下载](https://dotnet.microsoft.com/download/dotnet/8.0)
- GameCI test runner / builder 与 GitHub checkout、setup-dotnet、upload-artifact 采用 v4 主版本标签。 [GameCI 文档](https://game.ci/docs/github/getting-started/)
