# LOC-MOVE-01 · 重新取得可比较的默认运行基线

请仅执行这一包。先读本库 Progress、授权表、资产清单、Baseline_Test_Report 与仓库 AGENTS 和 Docs/Collaboration.md。记录 origin/main 与当前 SHA、分支、工作树及 ProjectVersion。使用已安装的 6000.7.0b11，在独立临时目录按基线报告命令提取完整跟踪夹具，包括 Robot。只可写临时运行证据和另批的文档报告。不得改 Runtime、测试、导入器、SO、宏、依赖和主线，不激活账号、不擅自接受条款、不下载素材。

执行 python3 Scripts/validate-layout.py、dotnet test Dotnet/Tests --logger trx 以及报告中两条带超时的 Unity 命令。若仍缺许可证，记录 198 和缺失 XML，停止自动修复。若已恢复，记录退出码、NUnit 总数和具名差异，区分默认和增强宏。不拿启用私有宏的 146 项当作默认的预期数。用原场景检查是否能追到输入、运动来源与姿态，缺列写 Unknown。已知缺控制器时，AT-01 的运行链子项保留阻塞。

交付按 RunId 隔离的日志、哈希、XML、TRX、环境与缺项，公开前摘除敏感信息。两种模式退出 0、报告非空且无失败、具名差异有解释、无工程改动，才可签默认基准。否则保留失败。到此停止，等待负责人选择是否授权 [后续四项](KV-DEV-05_Work_Packages.md)。
