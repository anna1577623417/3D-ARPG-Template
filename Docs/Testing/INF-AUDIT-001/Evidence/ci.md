# GitHub Actions

治理代码提交 `4d7bfe4eaa2825d47c590650e1691e0091f60a9a` 即草稿 PR 的首次候选。GitHub 确认已触发 [Pure CSharp #47084441163](https://github.com/anna1577623417/3D-ARPG-Template/actions/runs/47084441163)。独立 Unity CI 与平台构建在此次 PR 上未触发，目标分支审查时尚无 Unity workflow、许可 Environment 或强制状态检查。

API 返回 completed/success。checkout、Validate Unity directory and metadata、setup-dotnet、Run NUnit 和 upload-artifact 全部 success。这次运行的用途为远端干净检出、PR 触发、静态治理及纯 C#，不包含 Unity。
