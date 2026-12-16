# F00 实测基线 · 2026-12-16 UTC

MEASURED。Linux x86_64。提交 bc39889b5e898a4b29ac443392e8d474a5f25d40。选主线作为可重复的共同输入，排除可选私有素材与实验编译符号。实验工作树 cf5957a71827815a53a611934d13d6d4bd525515 的差别只在测试和报告。隔离提取跟踪文件，包含主工作区稀疏排除的 Robot 夹具。没有写回工程。只对 Assets 建本地索引供检查器枚举。未做打包、导入调整、购买或升级。

|步骤|退出码|观测与证据|
|---|---:|---|
|目录及程序集规则|0|PASS，163 个资源文件，0 违规|
|.NET 8 测试|0|PASS，20 通过、0 失败、0 跳过，见 [逐例、耗时和日志摘要](Test_Evidence.txt)|
|EditMode|198|BLOCKED，6000.7.0b11 (9a8d8be46479) 启动后无有效许可，无 XML|
|PlayMode|198|BLOCKED，同上，未进入用例，无 XML|

以下为同构复现命令，需空目录、相同 Editor 及已配置的 .NET SDK。实际工作目录为 /tmp/kvf00/P，日志目录为其同级 R。公开记录仅保留去身份化结果和原始哈希。源日志、TRX 仅作会话内诊断。许可证恢复后在同 SHA 重跑两个模式并检查 XML 中总数、跳过、失败及具名用例差异，记录新 RunId。198 既不能判为编译成功，也不能判为测试断言失败。

```bash
p=$(mktemp -d)
r=$(mktemp -d)
git archive bc39889b5e898a4b29ac443392e8d474a5f25d40 Assets ProjectSettings Packages Dotnet Scripts | tar -x -C "$p"
cd "$p"
git init -q
git add Assets
python3 Scripts/validate-layout.py
dotnet test Dotnet/Tests --logger trx --results-directory "$r" -p:NuGetAudit=false
for t in EditMode PlayMode
do
  timeout -k 10s 360s "$UNITY" -batchmode -nographics -projectPath "$p" -runTests -testPlatform "$t" -testResults "$r/$t.xml" -logFile "$r/$t.log"
  echo "$t $?"
done
```

覆盖边界见 Dotnet/Tests 的 csproj。纯 C# 覆盖 ActionClock、时间映射、Marker、步态与健康值等，不能断言 Avatar、图资源、遮罩或实际碰撞正常。关闭本次 restore 的包审计仅影响漏洞联网查询，没有改变测试断言，也没有进行安全审计。历史结果单列于 [能力表](Capability_Inventory.md)。
