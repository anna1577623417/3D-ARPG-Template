---
id: BP-MODULE-001
status: Draft
implementationStatus: NotStarted
owner: TBD
source: []
relatedDecisions: []
---

# <功能名> · C# 施工蓝图

> 本模板不是正式规格。只填实际批准需求，候选类名/接口标待确认。未批准不进入正式施工。

## 1. 目标与非目标
- 用户需求与来源消息：
- 功能范围、不解决什么：
- 可验证的行为和性能目标：

## 2. 所有权与依赖
- 模块、程序集、命名空间、允许修改目录：
- 上游输入/下游输出、跨模块契约链接：
- 时间权威、数据权威、生命周期、并发/线程约束：
- 禁止依赖方向：

## 3. C# 施工清单
| 路径 | 主类型 | 职责 | 可见性 | 依赖 | 实施/复用/删除 |
|---|---|---|---|---|---|
| TBD | TBD | TBD | TBD | TBD | TBD |

## 4. 类型与接口契约
定义方法签名、参数单位、返回值、错误行为、前置/后置条件、事件顺序及取消语义；用必要的 C# 接口骨架或伪代码，不把模板当生产实现。

## 5. 数据设计与序列化
SO 类型与实例路径、字段和默认值、运行时状态所有权、稳定 ID、引用方向、序列化与迁移要求。链接 Asset Blueprint，不复制权威 schema。

## 6. Runtime / Editor / Authoring / Preview / Debug / Validation
逐项说明适用性；不需要的项明确 N/A 及理由。含 Identity/Workbench（如适用）、UI 菜单与 Preview 生命周期。不得在运行时引用 UnityEditor。

## 7. 运行时与编辑器流程
用状态表、时序图或伪代码明确正常流程、异常、边界与清理。说明 GC/热路径、资源释放及性能测量方法。

## 8. 实施顺序
按独立提交拆分任务、文件白名单、依赖及回退方式。区分先决条件、必须实现和后续优化。

## 9. 测试与验收
| ID | 环境 | Given/When/Then | 预期证据 |
|---|---|---|---|
| T-001 | EditMode | TBD | NUnit XML |
| T-002 | PlayMode | TBD | NUnit XML |
| T-003 | Sandbox | TBD | Editor Play Mode／人工体验 |

填写基准 SHA、锁定版本、实际运行命令、影响范围与必跑回归。按 [INF 验收规格](../Specs/INF-001.md) 核对编译、对应测试、程序集和架构边界。报告记录退出码、NUnit XML／TRX、日志链接及修复后的复验。历史回归、故障注入、序列化与性能测试按需求补齐。不得仅凭测试数量判断覆盖率。

## 10. 未决问题与批准记录
列出待验证项、影响、决策人、日期、关联 ADR。批准后固定 commit；后续变更记录 ADR 或审查记录。

Unity 工程以 [ADR 002](../ADR/002-unity-6-7.md) 批准的 Unity 6.7 与 `ProjectSettings/ProjectVersion.txt` 锁定版本为准。无需兼容 Unity 6.0。
