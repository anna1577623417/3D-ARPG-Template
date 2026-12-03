# Unity 6.7 云端工具链研究 · 2026-12-03

| 方案 | 核实结果 |
| --- | --- |
| Unity Hub / 官方 CLI 1.2.0 | 官方 CLI 可做账号与许可管理。此环境使用真实 Linux 编辑器、同机器已激活 Personal 和批处理测试。该路径没有构建模块，不等同于 Unity 官方 Headless Editor Docker 发行方式。 |
| 官方 Headless Editor / Docker | Unity 提供 `unity/editor-base` 基础层，需要自行添加匹配的 Headless Editor、目标模块和系统工具。官方容器流程使用浮动许可证。PlayMode 的完整支持需构建 Linux Player，现有游戏内 GUI 等行为仍需独立核对。不能把已经激活的 Personal 视为浮动授权，Personal 不允许使用 Unity Build Server。 |
| GameCI | 官方 FAQ 说明公开镜像不面向 Alpha/Beta。2026-12-03 查询 `unityci/editor:ubuntu-6000.7.0b11-{base,windows-mono,android,webgl}-3.2.0`，四个标签均返回 404。自定义 GameCI 兼容镜像或独立自托管条件需另行验证。 |
| Linux 平台模块 | 官方编辑器 Release API 在 b11 x86_64 中返回 Android（2,546,058,230 字节下载量）、Windows Mono（418,923,316 字节）、WebGL（1,656,738,892 字节）。当前 `PlaybackEngines` 缺失，仅余约 346 MiB 磁盘，Android 和 Windows 模块安装及构建为 BLOCKED。磁盘容量应容纳完整编辑器、解包、Library 与制品。 |
| Unity Build Automation | 候选托管构建服务。机器型、额度和实际组织价格需核查。官方公告的 Windows Standard 200 分钟、Mac Standard 100 分钟、前两并发为免费额度；超额、机型、存储和流量应按当前计划核对。未验证目标组织可选 b11，也未开通、触发或购买。 |

来源：[Unity Beta 发布页](https://unity.com/releases/editor/beta/6000.7.0b11) · [官方 CLI](https://docs.unity.com/en-us/unity-cli) · [Headless Editor](https://docs.unity.com/en-us/engine/6000.7/manual/building-and-publishing/docker/introduction) · [容器构建](https://docs.unity.com/en-us/engine/6000.7/manual/building-and-publishing/docker/build-image) · [Unity Editor 条款](https://unity.com/legal/editor-terms-of-service/software) · [GameCI FAQ](https://game.ci/docs/faq/) · [Build Automation 机器类型](https://docs.unity.com/en-us/build-automation/optimize-build-speed/choose-machine-specification) · [Unity 费用公告](https://discussions.unity.com/t/unity-devops-updates-in-2026/1711090)
