# 从干净检出验收全量回归交接

2026-12-09，源码及检查器候选 cc533d54e38f36db959c697070de0110ff916d5a，历史基线 Docs/Testing/ActionKineVanceHandoffLab。首次启动前确认工作树干净且无 Library。复用已安装的 Editor 和包缓存。

| 验证项 | 状态 | 实际证据 |
| --- | --- | --- |
| 纯 C# | PASS | dotnet restore Dotnet/Tests --locked-mode 后执行 dotnet test Dotnet/Tests --no-restore 并生成 TRX。退出 0，20 通过，0 跳过。[本批 TRX](Dotnet.trx) |
| 目录治理 | PASS | python3 Scripts/validate-layout.py，退出 0。[输出](Layout.txt) |
| 检查器回归 | PASS | python3 Scripts/test-regression-report-audit.py，退出 0。[10 项结果](AuditorTests.txt) |
| 首次启动 EditMode | BLOCKED | 6000.7.0b11，Editor 退出 198，官方 CLI 的账户状态与激活命令均退出 3，需手机授权。[Editor 节选及退出码](InitialEditor.txt) |
| 首次 PlayMode | NOT RUN | 等待 Editor 授权。 |
| 不完整交接 | PASS | python3 Scripts/audit-regression-reports.py Docs/Testing/ActionKineVanceHandoffLab Docs/Testing/LiveRegressionHandoff，退出 1；仅承认本批 .NET 结果，两份缺失的 XML 均被识别。[输出](BeforeAuthorization.txt) |

恢复后按 EditMode、PlayMode 顺序使用 -batchmode -nographics -runTests -testPlatform 和独立 -testResults、-logFile 运行，再比对同一历史基线。每次 Editor 运行预算 12 分钟。会话授权信息仅保留在私有临时目录。

## 手机重新授权后的实际结果

Editor 实测提交 9123c27c6584dbdbd9ba7168f595c4345c72fcea。官方 CLI 登录、账户状态检查、Personal 激活与许可证状态检查均退出 0。两次 Editor 进程均退出 0。纯 C# 使用本批先前从 cc533d5 生成的 TRX，两提交之间仅追加交接证据。

三套报告比对退出 0。

PASS EditMode: 31 cases, 0 added
PASS PlayMode: 28 cases, 0 added
PASS Dotnet: 20 cases, 0 added

[EditMode](EditMode.xml) · [PlayMode](PlayMode.xml) · [Editor 版本与编译节选](EditorRetry.txt) · [报告比对](AfterAuthorization.txt)
