	Q：如何反向animancer得到一个自己的动画开发插件，使用rae github项目


	A：

可以借助 REA 研究 Animancer 的实现原理，再开发一套属于自己的 Unity 动画插件。 而且结合你准备重制的 3D ARPG 战斗模板，这条路线有实际价值。

不过我建议把目标从“复刻 Animancer”升级为：

以 Animancer 为功能基准，以 Unity Playables 为底层，独立开发一套面向 3D 动作游戏、带可视化编辑器的动画系统。

### 一、先确认你说的 GitHub 项目

我找到了你应该是在说的：

![GitHub - mrexodia/ida-pro-mcp: AI-powered reverse engineering assistant that bridges IDA Pro with language models through MCP. · GitHub](https://images.openai.com/static-rsc-4/XmxNGJm2TcpIcBaHSubd44XCNVQ60dabNwRpLe2JMYHC9rUpRvdKQ8L9aImX77_T2NGC01J-FAi_yk9_qidCYTTl1-ZYoA-znZDZ79V8wh81UK91e7MIjXfr6xbZA1mnjt-Gu2X7oEw_VJBssf_adV5XCUxt4wp_cwKU7ahdn1ruaPrej7_VbmycVlNXkO8b?purpose=fullsize)

[REA — Reverse Engineer Anything](https://github.com/morluto/rea?utm_source=chatgpt.com)

利用 AI Agent、MCP 和逆向分析工具，检查程序结构、程序集与运行行为，并生成有证据支持的技术分析。

REA 不是能把商业插件一键还原成原始工程的工具。它更像是给 Codex、Cursor 等 Agent 提供逆向分析能力的工具链。GitHub +1

有两个关键事实：

* Animancer GitHub 仓库并没有公开完整插件源码。 官方 GitHub 主要提供文档。Animancer Lite 含有部分预编译 DLL，Pro 则向购买者提供完整 C# 源码。

* 获得源码或反编译出代码，不等于取得重新分发的权利。 Animancer 受 Unity Asset Store EULA 约束，不能简单把其实现改名、调整结构后当成自己的商业插件出售。GitHub +1

因此需要明确区分两件事：通过观察和实验理解它的功能与行为，以及复制受保护的代码实现。前者可以成为独立研发的参考，后者存在明显的许可与著作权风险。

### 二、REA 到底能帮你完成多少工作？

对于 Unity 的 C# 动画插件，REA 有一个比较适合的能力：.NET 程序集静态分析。

官方文档列出的能力包括：

| 能力                        | REA 支持情况 |
| ------------------------- | -------- |
| 识别 DLL 程序集、类型和方法          | 支持       |
| 读取方法签名、字段和调用关系            | 支持       |
| 分析 CIL 中间语言               | 支持       |
| 对比不同版本的 DLL               | 支持       |
| 还原原作者的 C# 源码与注释           | 无法保证     |
| 还原 Unity Inspector 和编辑器窗口 | 不会自动完成   |
| 一键生成完整商业级替代插件             | 不支持      |

以上是基于 REA 的实际工具文档，而不是对其宣传能力的推测。GitHub +1

这意味着，REA 能帮你分析经过授权的程序集及技术结构，但它不能自动解决动画系统的架构设计、代码质量、游戏手感以及复杂编辑器 UX。

另外，Unity 的 Asset Store 条款对资产反编译和逆向有明确限制，适用例外需要根据实际授权及法律判断。不要直接把 Animancer Lite DLL 交给 REA 反编译后，让 Codex 按结果生成商用复制品。 unity.com +1

### 三、具体如何使用 REA + Codex

### 第一步：安装 REA

首先安装符合 REA 要求的 Node.js 版本。目前官方文档要求 Node.js 22.23.4+、24.22.1+ 或兼容的 26 版本。GitHub

在 PowerShell 中：

```powershell
node -v
npm -v

npx rea-agents setup
```

安装程序会引导你选择 Codex、Cursor 等客户端，并展示准备更改的 MCP 配置。

审查配置后批准，然后重启相应 Agent。

官方教程：[REA Installation and Setup](https://github.com/morluto/rea/blob/main/docs/getting-started/installation.md?utm_source=chatgpt.com)

### 第二步：先验证 REA 能力

建议先拿你自己的、或者 MIT 授权的 C# DLL 做测试。

安装 REA 后可使用：

```powershell
rea doctor --json

rea inspect-managed-artifact "D:\Test\OwnAssembly.dll" --json

rea inspect-managed-members "D:\Test\OwnAssembly.dll" --json
```

这些命令分别检查工具环境、程序集结构、类型和方法信息。无需 Ghidra 就可以使用 REA 的 .NET 静态分析功能。GitHub

你可以让 Codex 对自己写的 Playables 样例进行分析，看看它能否准确解释：

* PlayableGraph 的创建与销毁。

* AnimationMixerPlayable 的输入连接。

* 动画混合权重和时间更新。

* Playable 生命周期与资源管理。

这一步的价值是测试 REA 的实际效果，而不是上来就分析几万行第三方商业代码。

### 第三步：建立功能对照，而不是源码对照

对照 Animancer 官方文档与允许使用的演示功能，整理一套行为规范。

例如：

| 功能              | 要研究和验证的问题                          |
| --------------- | ---------------------------------- |
| Play            | 相同 Clip 连续播放是否重置时间？                |
| CrossFade       | 过渡中再次切换会发生什么？                      |
| Animation State | Time、Speed、Weight 如何管理？            |
| Mixer           | 多个 Clip 如何混合？                      |
| Layer           | Override、Additive、AvatarMask 如何工作？ |
| Event           | 跨过事件点时如何触发？                        |
| Root Motion     | 动画切换时位移如何保持连续？                     |

这些问题形成一份 `Animation_Behavior_Spec.md`，其中记录预期行为、测试方法、实际观察结果和未确定问题。

注意区分文档公开描述的行为和自己的独立测试结论，不要把猜测写成事实。

### 第四步：让 Codex 从 Unity API 独立实现

你可以直接给 Codex 这样的任务：

第一阶段开发任务

 复制

基于 Unity 6 官方 Playables API， 独立实现一个 Animation Runtime 插件。

参考公开的 Animancer 功能文档确定用户行为， 但不要复制 Animancer 的代码、反编译结果或内部实现。

第一阶段： - AnimationClip 直接播放 - CrossFade 和中断过渡 - 动画时间控制 - State 复用与生命周期管理

工程要求： 1. Runtime 和 Editor 分离 2. PlayableGraph 由统一的 Owner 管理 3. 无不必要的每帧 GC 分配 4. 状态逻辑与 Playables 适配层分离 5. 提供 EditMode / PlayMode 自动化测试 6. 使用自己的数据模型和公开 API 7. 先提交设计文档，再实现最小可运行版本

这比让 Codex 执行“把 Animancer 反向还原出来，再优化一下”更可控，也更容易形成真正属于自己的架构。

### 四、我建议你的动画插件这样设计

建议的系统分层

Authoring 编辑器独立于 Runtime，通过配置资产和预览接口控制动画系统。

这里最重要的是：战斗状态机不应该成为动画播放器的一部分。

你的框架需要让两者独立：

```csharp
// 独立的动画控制接口（示意）
public interface IAnimationPlayer
{
    void Play(AnimationClip clip);

    void CrossFade(
        AnimationClip clip,
        float duration);

    void SetSpeed(float speed);

    void SetNormalizedTime(float time);
}
```

实际商业 API 还应设计返回播放句柄、过渡控制选项、层索引、结束事件、时间查询等能力。

战斗系统控制“什么时候允许攻击、取消、闪避”，动画系统负责“如何播放、混合和输出姿态”。

这种拆分也能让你的动画插件单独出售，不需要强制用户安装整套 ARPG 框架。

### 五、可以直接参考的开源动画框架

相比分析商业 DLL，我认为以下三个开源项目更适合你建立自己的代码底座。

![Oz (@ozmant) on X](https://images.openai.com/static-rsc-4/LSeKY6SnuGyYCGkz8OVFaZfyQI_Eg5MMptjJ7pRJlIdbBRo9s10rOh3PUOE1p_JzJMDgBDrn4o0nbLjZ-lo4qU0XZAJftXvZxpCkG9KpqHobxEO2NCei4gdDHvpC8eqInHr6XAuYNOzg_aB4B6Mw2A9qdOt41o4ZaezVy5eNXbcnSV2YshiblXBxgdNSlsoD?purpose=fullsize)

[Honami Animation System](https://github.com/loyal-studio/Honami-Animation-System?utm_source=chatgpt.com)

MIT 协议，面向 Unity 6，拥有节点状态图、Blend、Mask、Timeline 等可视化功能。非常值得研究 Editor 和 Runtime 的边界。目前仍处于 Beta 阶段，部分高级功能尚在规划中。GitHub

![How to disable "WriteDefaults" in custom Playable/Graph animator? - Animation - Unity Discussions](https://images.openai.com/static-rsc-4/hsdkUFT-gO_iHbJnRzjxhYcFZW06d01jwKEnvZzch3HGAwnF97qjhHwt9C7rC_6SShVqhrQAoJdGIZtLR-4dm34gUOJjKOdJSBdgie_-Z2gxHzQ_pgIXFggAlPjTvdB2kwyHDxRn6fcPxYwSzbwTkoLL4283HH-VIa_bcbOv4fU6CUqR2JZyOAqvWcjSHv7i?purpose=fullsize)

[uPlayableAnimation](https://github.com/EricHu33/uPlayableAnimation?utm_source=chatgpt.com)

MIT 协议，直接基于 Playables 实现 CrossFade、Layer、AvatarMask、Mixer。适合学习基础架构，但仓库在 2024 年已归档。GitHub

[Unity 官方 SimpleAnimation](https://github.com/Unity-Technologies/SimpleAnimation?utm_source=chatgpt.com)

官方 PlayableGraph 示例，MIT 协议。适合弄清最底层的实现方式，但代码较旧，不应直接当作 Unity 6 商用基础。GitHub

MIT 代码可以按照许可证条件修改和用于商业项目，但需要保留要求的版权与许可声明，同时分别检查仓库中的示例角色、动画和其他第三方素材授权。

### 六、你的插件应该超越 Animancer 的地方

针对你的 ARPG 项目，我会把以下能力当成竞争力，而不是只追求 Animancer 的功能覆盖。

| 模块                | 建议的核心功能                      |
| ----------------- | ---------------------------- |
| Animation Runtime | 播放、混合、中断、层、Mask、事件           |
| Locomotion        | 2D BlendSpace、方向切换、相位同步      |
| Transition        | 自定义 Fade Curve、速度连续性处理       |
| Action Authoring  | 动作阶段、取消窗口、时间标记               |
| Motion Authoring  | X/Y/Z 位移曲线、预览、Root Motion 提取 |
| Animation Graph   | 动画缩略图节点、混合与过渡预览              |
| Debugger          | 活跃状态、权重、事件、动画时间              |
| Preview           | 独立角色预览、逐帧拖动、循环区间             |

其中还有一个非常重要的设计决定：

不要让所有功能都依赖节点图。

基础动画播放器应该可以纯代码使用；节点图只是高级 Authoring 工具。你之前 300 多次迭代产生的配置不一致问题，很大程度上就需要靠明确的数据模型、职责边界和统一的编辑器设计规范来避免。

尤其是你之前追求的 UE 官方第三人称模板那种自然 Locomotion，不是实现 CrossFade 就能得到。还需要方向混合、动作相位协调、合理的姿态过渡，以及必要时的脚部 IK、Inertialization 等技术。

### 七、一个月内怎么推进

假设你能持续投入开发，我建议把第一个月的目标定为独立可运行、可演示的插件 Alpha，而不是完整取代 Animancer Pro。

W1

架构验证与基础播放器

完成 REA 环境测试、开源框架研究、Playback、CrossFade、状态生命周期和单元测试。

W2

核心混合系统

实现 Layer、AvatarMask、Mixer、基础 1D/2D BlendSpace 和动画事件，重点测试中断与边界情况。

W3

可视化动画开发工具

优先开发独立 Preview、播放时间轴、状态权重显示、Inspector，再实现简单动画节点展示。

W4

ARPG 示例和工程化

接入 Idle、Walk、Run、Strafe、Attack、Dodge，完成压力测试、程序集划分、UPM 包装和示例场景。

这只是目标安排，不是交付时间保证。特别是 2D BlendSpace、混合中断和编辑器动画预览，都可能暴露一些 Playables 底层问题，需要预留验证空间。

### 八、最后一个必须注意的问题：商业化与 AI 逆向

你想最终出售自己的动画开发插件，就必须把权属风险纳入工程设计。

我建议：

* REA 用于经过授权的 DLL、你自己的旧框架和合法开源实现的分析。

* Animancer 作为公开功能与用户体验方面的参考，不把其受限代码当作生成自己代码的输入。

* Codex 的开发任务尽量引用 Unity 官方 API 文档、自有设计文档和已核实许可证的开源代码。

* 保留依赖的许可清单、设计决策记录和测试用例。

* 对于 Animancer DLL 的自动化反编译，以及把商业源码或反编译结果提交给云端 AI 的做法，先取得适当授权；商业发行前再做法律审查。

REA 虽然在本地分析文件，但 Agent 可能把分析结果传给模型服务商，所以不能把“本地 MCP”理解为所有内容都不会离开计算机。GitHub +1

我的最终建议：采用 Unity Playables + MIT 开源代码研究 + 自研 Runtime + 自研可视化 Authoring 的路线。

你现在最有价值的资产其实不是 REA，也不是 Animancer，而是之前十万行 ARPG 代码积累的具体问题、测试场景和设计经验。

REA 应该成为你研究既有技术的辅助工具，而不是新框架的架构师。真正决定插件质量的，是你能否把动画播放、过渡、Locomotion、Motion 和战斗逻辑拆成边界清晰、可以独立测试和替换的模块。

这才是把原来的个人战斗框架，逐步做成商业级 Unity 插件的关键。

	Q：
==如何进行升级设计呢，我已经有了package包，是否可以逆向得到源码设计==  
==再就是如何改造成更现代性能更好的代码，再就是我没有深入使用过动画系统，可能需要开启多智能体讨论功能==  
==我需要你作为资深动画编辑器软件工程师，来进行一次大型的讨论，你觉得哪些命题和技术问题需要讨论，首先罗列完整的需要讨论的问题，常见的过渡 融合 切换 还有ik 分层 骨骼等等方面是我可以想到的，但是还有哪些呢==

==就是一套需要讨论的技术点，需要你统筹规划，之后启用多智能体展开讨论，定下每个问题的实际开发方案，并估算codex plus套餐可能会用掉多少==

	A：
	思考了 4m 23s

### Unity 动画系统重构：商业级插件架构评审总纲

第一轮 · 技术命题盘点 / 多智能体评审准备 / Unity 6 / Codex Plus

这次我建议采用\*\*大型软件架构评审（Architecture Review）\*\*的方式，而不是直接让 Codex 开始重写动画系统。

你现在需要解决的，其实是三个不同层级的问题：

* 技术研究：Animancer、Unity Mecanim、Playables、Animation Rigging 等现有技术分别解决了什么问题，它们有什么缺陷？

* 产品架构：如何设计一套自己的动画运行时、动画编辑器和动作开发工具，并且做到性能、扩展性、易用性兼顾？

* 工程实施：如何用 Codex 多智能体进行技术争论、方案选型、原型验证、代码审查与持续开发，避免又经历数百次迭代后出现架构混乱？

我的初步判断是：

你应该开发的是一套面向 Unity 6、以 Playables 为基础的模块化角色动画开发框架。

它可以为 ARPG 提供高级动画能力，但不能被 ARPG 的特定业务逻辑绑定。这样才能服务于第三人称动作游戏、格斗游戏、射击游戏甚至普通角色控制项目。

而且我们必须承认一个事实：目前你对动画系统的使用还不算深入，因此第一轮讨论的任务不仅是定架构，还需要识别哪些技术已经理解充分，哪些技术必须通过实验才能决策。

### 一、现有 Animancer Package 能否反向得到源码和设计？

技术上需要区分包中实际存在的内容；法律上则需要区分能否分析与是否有权这样做。

| 你持有的内容                           | 能得到什么          | 建议                 |
| -------------------------------- | -------------- | ------------------ |
| .unitypackage 中包含 .cs 源码         | 可直接查看原始 C# 文件  | 仅在许可允许的范围内阅读、使用    |
| UPM Package，包含 Runtime/Editor 源码 | 可分析其模块、依赖、API  | 可对自有或获授权项目进行结构审计   |
| 只有 .dll                          | 通常含程序集元数据和中间语言 | 不应未经许可反编译受限制的商业资产  |
| Animancer Pro 正版源码               | 可直接阅读产品源代码     | 授权使用不等于可以制作衍生替代品出售 |
| Animancer Lite 的部分源码及 DLL        | 能查看公开部分及授权文档   | 以公开 API 和文档研究功能    |

Animancer 官方说明 Lite 不包含核心系统的完整源码，而 Pro 包含完整源码。Unity Asset Store 的 EULA 也明确限制未经许可的反编译、逆向和从资产中提取源码。具体法定例外取决于法律和授权范围。kybernetik.com.au +1

所以，如果你手上已经有完整 `.cs`，通常无需用 REA 还原源码；如果只有 DLL，不能简单因为已经获得 Package 就认为可以用 REA 反编译并据此制作商业替代品。

### 更适合你的技术分析方法

对自己的旧框架、MIT 开源代码和其他明确授权可分析的程序集，可以使用：

现有系统分析与重构路线

资产与许可证审计

确认来源、版本、源码和授权范围

实现分析

自有源码、获授权程序集、REA、调用关系、性能分析

行为分析

公开文档、合法测试、功能矩阵、边界条件

独立的架构设计与技术选型

重新定义 API、数据模型、Runtime 和 Editor

原型验证 → 性能对照 → 工程实现

我们的目标不是复制出 Animancer 的内部类关系，而是研究它解决了哪些问题，再判断有没有更好的解决方案。

特别注意：较新版本、更多 Burst 或 Jobs、更复杂的数据结构，不自动意味着动画性能更好。 Unity 底层动画采样、混合、骨骼求解本身就有成本。任何性能升级都需要用相同角色、动画和设备进行基准测试。

### 二、总技术地图：16 个领域，112 项核心议题

我把议题分为 16 个领域。它们不是 112 个都要开发的功能，而是 112 个必须作出决定或明确暂缓的技术问题。

优先级定义：

* P0：必须在架构冻结或基础 Runtime 开发前解决。

* P1：首个完整动画插件版本应考虑的能力。

* P2：高级能力，先保留扩展接口，暂不承诺实现。

技术领域总览

01

产品边界与底层架构

P0

02

动画播放与生命周期

P0

03

过渡、切换与中断

P0

04

混合、分层与 Mask

P0

05

Locomotion 与动作连续性

P0

06

Root Motion 与角色移动

P0

07

骨骼、Avatar 与重定向

P1

08

IK、Rigging 与约束

P1

09

程序化动画与运动修正

P1

10

动画事件与战斗语义

P0

11

动画图与可视化编辑器

P1

12

资源导入与数据流水线

P1

13

性能、内存与并行计算

P0

14

时间、物理与网络同步

P1

15

测试、调试与兼容性

P0

16

API、UX 与商业交付

P0

### 01\. 产品边界与底层架构（P0）

首先决定我们究竟是在做播放器、动画框架，还是完整角色动画创作工具。

1\. 技术底座选择：Unity Playables、AnimatorController、Animation C# Jobs 各自承担什么职责？是否需要混合使用？

2\. Animator 的角色：彻底不使用 AnimatorController，但仍使用 Animator 输出骨骼动画，是否是合理的默认方式？

3\. 架构分层：Gameplay、Animation Runtime、Pose Processing、Editor Authoring、Unity Adapter 如何解耦？

4\. 状态机职责：动画状态机与游戏逻辑 FSM 是合并、协作还是完全独立？

5\. 数据驱动：AnimationClip、Transition、State、Graph、AnimationProfile 分别应该如何定义和关联？

6\. 扩展机制：使用接口、继承、组合、节点处理器还是注册式扩展，避免出现庞大的基类体系？

7\. 运行时编排：单角色一个 PlayableGraph，还是支持多 Graph？谁负责创建、连接、重用、释放？

8\. 商业边界：基础动画功能、Locomotion 高级模块、Motion Authoring 和战斗扩展分别属于什么产品？

核心争议： 要不要开发一个类似 UE Animation Blueprint 的完整姿态图，还是先实现 Animancer 式直接动画控制，再逐步提供图编辑能力？

我的倾向是后者。底层小而稳定，上层可配置、可扩展。

### 02\. 动画播放与状态生命周期（P0）

9\. State 身份：同一个 AnimationClip 被多个技能使用，是共享状态还是创建独立状态实例？

10\. 播放句柄：动画 API 返回什么？State Handle、播放实例 ID、可取消的 Transition Handle？

11\. 重复播放语义：播放已经运行的动画时，是重置、继续、复用还是新建实例？

12\. 时间模型：绝对时间、归一化时间、循环次数、播放方向、速度、暂停如何统一？

13\. 生命周期管理：ClipPlayable、Mixer、State、Graph 谁持有谁？中断、禁用、销毁时如何清理？

14\. 动态加载：运行中替换 Clip、换装、换角色、异步加载资源时如何保护状态有效性？

15\. 确定性更新：固定时间步、手动 Evaluate、时间跳转、倒放和编辑器逐帧预览的行为如何定义？

这里需要特别重视 State 与 Playable 的生命周期不能直接画等号。业务上的一个动画状态未必始终对应一个固定 Playable 节点。

### 03\. 过渡、切换、中断与姿态连续性（P0）

这是整套插件最重要的竞争力之一。

16\. CrossFade：线性、SmoothStep、Ease 曲线、可编辑 AnimationCurve 各如何支持？

17\. 混合数学：权重如何归一化？旋转用什么插值方式？层级混合与姿态混合有什么区别？

18\. 中断过渡：A→B 进行到一半又切 C，应该从 A、B 的当前混合姿态过渡，还是直接使用 B→C？

19\. 过渡堆叠：允许同时保留几个历史状态？如何限制活跃 Clip 数量？

20\. 快切问题：快速 AD 切换、攻击取消、短时间反复播放时如何避免抖动与闪姿态？

21\. 惯性过渡（Inertialization）：能否通过历史姿态和速度推算连续过渡，而不是总让两个 Clip 同时采样？

22\. 过渡规则：过渡能否被拒绝、排队、替换？优先级和打断策略由谁决定？

23\. 特殊过渡：从暂停、倒放、不同循环相位、不同骨骼 Mask 的状态切换时如何处理？

其中第 21 项值得单独深入。UE 已经提供 Inertialization 和 Dead Blending 等姿态连续性技术，它们与传统 CrossFade 的目标相似，但求解方法不同。Epic Developer Community

为什么必须研究过渡中断

概念示意：新目标 C 到来时，旧过渡尚未结束。需要定义过渡源是当前混合姿态、历史状态集合，还是单个目标状态。

建议把过渡测试排在最前面：这类缺陷往往不是编译错误，而是人物动作偶尔抽搐、不自然或突然失去连续性。

### 04\. 动画混合、分层与骨骼 Mask（P0）

24\. BlendSpace 1D：速度混合如何插值，如何处理稀疏样本和非均匀采样点？

25\. BlendSpace 2D：使用三角剖分、RBF 还是其他权重插值？如何限制外推？

26\. Layer 模型：基础层、上半身层、受击层等是否动态创建？顺序怎么控制？

27\. Override / Additive：覆盖式与加法式动画有什么不同？加法动画的参考姿态如何定义？

28\. AvatarMask：Humanoid 与 Generic 骨骼的遮罩如何统一？如何处理子骨骼继承？

29\. 权重与冲突：多个 Layer 修改同一骨骼时，权重、归一化和优先顺序怎么计算？

30\. 同步组：走路和跑步混合时，如何让脚步相位保持同步？

31\. 动态混合：奔跑时瞄准、挥刀时转头、举盾时受击能否同时作用，并且自然恢复？

Unity 的 AnimationLayerMixerPlayable 已提供 AvatarMask 以及 Layer 混合能力，不应在不了解现成能力的情况下自行重新实现全部骨骼混合。docs.unity3d.com

### 05\. Locomotion 与动作连续性（P0）

这是你之前在 Unity 框架中没有彻底解决、但在 UE 示例中感受到明显差距的部分。

32\. 移动输入与实际速度：动画应该根据输入、速度、加速度还是预测轨迹驱动？

33\. Strafe：前后左右移动时，如何保持角色面向不变，又让下肢运动自然？

34\. Start / Stop / Pivot：起步、刹车、急转身是否需要独立动作？怎样选择？

35\. 步态同步：Idle、Walk、Jog、Sprint 之间如何保持腿部动作和落脚时机一致？

36\. Stride Warping：如何自动缩放步长，避免角色实际移动速度与动画步速不一致？

37\. Orientation Warping：如何让运动方向变化时腿部调整，而不是强行旋转整个角色？

38\. Distance Matching：停止、起步和落地动画是否应该依据剩余距离而不是播放时间推进？

39\. Turn in Place：原地转向、移动中转向、根骨旋转如何协调？

40\. 空中运动：Jump、Fall、Landing、空中攻击与落地恢复如何同步？

41\. 高级动作匹配：Motion Matching、Pose Search、Trajectory Prediction 是否需要，还是作为可选独立模块？

UE 的 Lyra、Locomotion 与 Pose Warping 文档非常值得成为这一轮讨论的对照研究材料。它们提供了 Stride Warping、Distance Matching 和运动方向修正等不同方法。Epic Developer Community +2

但不要直接从 Motion Matching 开始。没有成熟动画库、轨迹特征定义和性能基准时，这个方向很容易把项目扩大成另一个大型研发工程。

### 06\. Root Motion、位移曲线与 KCC（P0）

这个领域必须结合你的三轴 MotionProfile 和现有 KCC 设计来讨论。

* 位移权威来源：角色位置由 KCC 决定、Root Motion 决定，还是混合控制？

* Root Motion 提取：如何正确提取位移与旋转增量？循环、重定向、动画混合后如何计算？

* MotionProfile 表达：X/Y/Z 曲线分别代表绝对位移、速度还是归一化形状？坐标系如何定义？

* 复合运动：动画自身 Root Motion、额外技能冲刺和外部击退如何叠加或竞争？

* 运动修正（Motion Warping）：攻击追踪目标时，如何将动画运动调整至期望位置而不破坏姿态？

* 碰撞协调：Root Motion 的期望位移被 KCC 碰撞阻断后，动画如何反馈并防止滑步？

* 时间同步：攻击前摇、有效帧、后摇、动画播放速度和实际移动曲线如何保证一致？

* 离线提取工具：采样、关键帧压缩、全局曲线拟合、误差检测、轨迹可视化怎样设计？

这一模块的争论应该围绕一个统一模型：

```text
动画期望运动
      +
技能附加运动
      +
外部运动影响
      ↓
运动请求组合器
      ↓
角色运动求解（KCC / Physics）
      ↓
实际位移与碰撞结果
      ↓
姿态、脚步与运动修正
```

这只是建议的职责模型，还不是已经验证的 Unity 执行顺序。动画图 Evaluate、Root Motion 获取、KCC 更新、地面探测和 IK 求解的真实先后顺序，需要专门做实验验证。

### 07\. 骨骼系统、Avatar 与动画重定向（P1）

* Humanoid / Generic：是全覆盖还是优先支持一种？不同类型带来什么能力与成本差异？

* 骨骼语义：如何表示 Root、Hips、Spine、Foot、Hand、Weapon Socket 等语义骨骼？

* Avatar 与 Retarget：不同身高、体型、骨长和默认姿态的角色如何复用动作？

* 骨骼空间：Local、Parent、Model、World Space 如何统一，避免坐标变换错误？

* 骨骼拓扑：可否支持非人形、四足、尾巴、多手臂或缺少特定骨骼的模型？

* 动画资源有效性：如何检测缺失骨骼、错误轴向、异常缩放和不兼容 Avatar？

* 运行时绑定：换角色、换骨架时怎样安全重建 AnimationStream Handle，避免无效引用？

需要注意，你不需要重写 Unity 的蒙皮、骨骼压缩和完整 Humanoid Retargeting。优先利用 Unity 已有能力，同时为自定义骨骼处理提供扩展接口。

### 08\. IK、Animation Rigging 与约束系统（P1）

* IK 算法选择：Two-Bone IK、CCD、FABRIK 和解析求解分别适用于哪些需求？

* 脚部 IK：斜坡、楼梯、台阶、不同脚长和不平地形如何放置脚掌？

* 脚步锁定：脚掌接地后怎样避免脚滑，同时处理移动平台与突然转向？

* 手部 IK：双手持武器、攀爬、抓取和换枪动作如何协调？

* LookAt / Aim：头部、脊柱、上肢的瞄准权重如何分配并限制扭转角度？

* 约束系统：Position、Rotation、MultiAim、Parent、TwoBone 等约束如何配置、排序和混合？

* IK 执行位置：应该在基础姿态混合前、混合后、Root Motion 修正后还是最终输出前执行？

* Animation Rigging 集成：直接兼容 Unity 官方 RigBuilder，还是自己开发全部约束框架？

Unity 官方 Animation Rigging 已基于 Animation C# Jobs 提供约束工具链。Unity 6 的相应稳定包版本中包含 1.4.1。Unity Editor +1

我强烈倾向于先兼容现有 Animation Rigging，再验证是否有必要开发自己的 IK Solver。这能大幅降低研发成本和出错风险。

### 09\. 程序化动画与高级运动修正（P1/P2）

65\. 程序化姿态：呼吸、身体倾斜、重心偏移、受击后仰等如何叠加在基础动画上？

66\. 骨骼空间修正：修改单根骨骼、多骨链和整个人体姿态时，如何保持数学一致性？

67\. 姿态惯性：位置、旋转、角速度的姿态缓冲与平滑如何实现？

68\. 运动适配：Motion Warping、Stride Warping、Orientation Warping 是复用一套 Solver，还是独立处理器？

69\. 骨骼弹性与次级运动：头发、披风、尾巴、胸部装备等是否纳入动画插件，还是交给物理/其他插件？

70\. Pose Cache：哪些姿态可以缓存复用？缓存键如何包含时间、参数、Avatar 和混合权重？

71\. 高级姿态工具：姿态保存、镜像、Pose Search、Motion Matching 是否值得建立统一的 Pose 数据接口？

这部分很容易陷入过度设计。首版只需要让开发者能够插入自定义 Animation Job，不必立即实现完整程序化动画套件。

### 10\. 动画事件与 Gameplay 语义（P0）

72\. 事件时间轴：事件基于秒、Normalized Time、Frame、循环次数还是特定动作阶段？

73\. 事件类型：瞬时事件、持续窗口、事件区间的进入/退出应怎样表达？

74\. 事件执行语义：暂停、倒放、跳过时间、中断动画时，事件是否触发或补发？

75\. 动画混合期间的事件：低权重动画是否仍触发攻击判定、脚步声或 VFX？

76\. Gameplay 与 Animation 分离：事件负责发通知，还是允许直接控制技能状态、Hitbox 和角色运动？

77\. 取消窗口：Combos、Cancel、Branch、输入缓冲与动画事件怎样配合？

78\. 事件来源：Clip 内事件、独立事件轨道、SO 配置和 Timeline Marker 如何合并、去重并处理冲突？

我建议为普通动画事件与战斗语义事件建立明确边界。例如脚步声、表情、普通 VFX 与攻击有效帧，不应拥有完全相同的权威级别。

### 11\. Animation Graph 与可视化编辑器（P1）

79\. 图模型定位：State Graph、Blend Graph、Pose Graph、Transition Graph 是独立图还是统一图？

80\. 图执行方式：编辑器节点直接映射运行时节点，还是先编译为轻量运行时结构？

81\. 节点类型：Clip、Blend、Layer、Mask、Pose Modifier、IK、Output、SubGraph 各需要什么输入输出？

82\. 参数系统：强类型参数、参数黑板、表达式、条件、默认值和动态绑定如何实现？

83\. Graph 嵌套：子图、可复用节点组合和跨角色模板如何设计，避免无限复杂的巨型 Graph？

84\. 过渡编辑器：如何可视化 A→B→C 的混合权重、姿态差异和中断效果？

85\. 编辑器交互：GraphView、Graph Tools Foundation、UI Toolkit 或自研画布该如何选择？分别有什么版本风险？

86\. 实时预览：如何在编辑模式中手动控制 PlayableGraph，并预览混合、IK、运动轨迹和事件？

87\. 多人协作与版本管理：节点数据如何序列化，防止顺序变动产生大量无意义 Git Diff？

88\. 编辑器 UX：统一搜索、撤销重做、复制粘贴、节点分组、错误提示、资源引用选择和快捷键如何规划？

对于编辑器，我建议先做 Preview + Timeline + State Inspector + Debugger，再做完整的 Graph。

否则容易花大量时间画出漂亮的节点，却迟迟没有稳定的底层动画行为。

### 12\. 动画资源导入、转换与制作流水线（P1）

89\. 导入支持：FBX、外部动画 Clip、Humanoid、Generic、外部 DCC 工具导出的资源如何管理？

90\. 动画数据分析：如何自动提取 Root Motion、速度、加速度、方向、足部接触点和循环周期？

91\. 曲线处理：如何进行滤波、关键帧简化、样条拟合、切线计算和误差约束？

92\. 动画编辑能力：支持剪切、重定时、Loop 编辑、Offset、Mirror、Root Motion 修正到什么程度？

93\. 离线烘焙：哪些昂贵计算应在导入时完成，而不在运行时重复执行？

94\. 数据依赖与更新：源 FBX 更新后，派生 SO、事件、MotionProfile、图资源如何安全重新生成？

这部分可以直接利用你原来的 X/Y/Z 三轴 MotionProfile 系统。但需要先重新定义曲线的数学语义，再讨论改进曲线拟合算法；不要只改 Inspector 外观。

### 13\. 性能、内存与并行计算（P0）

95\. 性能基线：AnimatorController、纯 Playables、自研 Runtime、Animancer 在同一测试场景中如何公平比较？

96\. 性能目标：单角色耗时、100 个角色耗时、GC Alloc、峰值内存、CPU 主线程和 Worker Thread 成本如何设定？

97\. PlayableGraph 拓扑：动态图重建与持久节点重用，哪种在不同负载下更高效？

98\. Blend 成本：多层、多 Clip、多骨骼 Mask 的真实代价是什么？权重为零是否能可靠跳过无效计算？

99\. Animation C# Jobs / Burst：哪些数学或骨骼修正工作适合并行？哪些调用受 Unity 主线程限制？

100\. 内存分配：对象池、状态缓存、无 GC 热路径、NativeArray、数据局部性如何设计？

101\. 大量角色优化：LOD、Culling、低频更新、共享动画数据和远距离角色动画简化如何实现？

102\. 蒙皮瓶颈：动画采样、骨骼处理、Skinned Mesh CPU/GPU 工作应如何分别衡量，避免优化错地方？

Unity Profiler 已有包括 `Animator.ProcessAnimations` 在内的动画性能标记，可用于区分动画系统各阶段成本。手册: 性能分析器标记参考

关键原则：先测量，再决定是否需要 DOTS、Burst、Native 容器或自定义内存管理。 不应为了所谓现代化，把一个可以稳定运行的 Playables 系统改造成复杂的 ECS 架构。

### 14\. 时间系统、物理与网络同步（P1）

103\. 更新时钟：Update、FixedUpdate、Animator 更新与手动 Evaluate 如何统一？

104\. 物理耦合：Root Motion、KCC、Rigidbody、地形探测和 IK 的计算顺序如何确定？

105\. 暂停与慢动作：全局 TimeScale、角色局部速度、HitStop、子弹时间如何兼容？

106\. 网络同步：同步状态、动画参数、播放时间，还是同步最终姿态？远端角色如何平滑显示？

107\. 回滚与重放：状态、时间、Root Motion 和事件能否恢复到历史时刻？哪些 Unity 动画计算不能保证确定性？

### 15\. 测试、调试、质量与兼容性（P0）

108\. 测试体系：EditMode、PlayMode、运行时集成测试、性能回归分别覆盖什么？

109\. Golden Tests：能否保存标准角色姿态、根运动轨迹和事件序列，用于自动比较回归？

110\. 极端测试：高频动画中断、反向播放、相同 Clip 重入、资源卸载、角色销毁、无效 Avatar 如何处理？

111\. 调试器：实时查看 Graph 节点、权重、速度、时间、事件、状态和骨骼修正结果如何实现？

112\. 质量门禁：Unity 版本、平台、IL2CPP、Mono、Domain Reload、Assembly Reload 和包升级如何验证？

首版不需要所有测试都自动化，但任何会影响整个框架的数据模型与生命周期，都必须尽早建立自动测试。

### 16\. API、UX 一致性与商业交付（P0）

这一领域不单独增加运行时算法议题，而是对前面全部 112 项施加产品约束：

* 公共 API：新用户能否用三到五行代码播放动画？高级用户能否完全自定义？

* 一致性：组件、菜单、SO、参数、节点、Inspector 的命名和交互规则是否统一？

* 包结构：Runtime、Editor、Samples、Tests、Documentation、Optional Integrations 是否独立？

* 版本管理：API 废弃策略、Semantic Versioning、迁移工具、自动更新测试如何规划？

* 可售卖性：许可证、源码权属、依赖声明、兼容矩阵、示例、文档、错误诊断和用户支持是否完整？

这正是你重启项目时最应该纠正的地方：不允许为了完成眼前一个功能，随意增加新的 Inspector 设计范式、新菜单分类或新配置类型。

### 三、从 112 项议题中，优先组织哪些重大技术辩论？

不是所有问题都值得启动多智能体。大多数实现细节可以由一个工程师根据既定架构完成。

真正值得投入多智能体的，是那些存在多个合理方案、会影响其他模块，并且重构代价较高的决策。

| 决策编号    | 架构争论                                 | 我的初步倾向                       |
| ------- | ------------------------------------ | ---------------------------- |
| ADR-001 | 纯 Playables vs AnimatorController 混合 | Playables 核心，Controller 可选适配 |
| ADR-002 | 一个 Graph vs 多个 Graph                 | 单角色统一 Owner，允许扩展             |
| ADR-003 | State Graph vs Pose Graph            | 基础独立，按需组合                    |
| ADR-004 | State 与 Playable 一一绑定吗               | 不应强制绑定                       |
| ADR-005 | CrossFade vs Inertialization         | 先可靠 CrossFade，再验证惯性方案        |
| ADR-006 | 过渡中断是快照还是堆叠                          | 实验比较，不先定结论                   |
| ADR-007 | 2D BlendSpace 使用什么算法                 | 三角剖分作为候选基线                   |
| ADR-008 | 复杂 Locomotion 如何构建                   | BlendSpace + 相位 + 高级运动修正     |
| ADR-009 | Root Motion 与 KCC 谁拥有最终位移            | KCC 管最终位移，动画提供期望运动           |
| ADR-010 | IK 自研还是集成                            | 首选官方 Animation Rigging       |
| ADR-011 | 动画事件与战斗事件关系                          | 分离语义、统一时间接口                  |
| ADR-012 | 图实时执行还是编译后执行                         | 倾向编译后数据模型                    |
| ADR-013 | 自定义动画 Jobs 的边界                       | 插件式支持，不重造整个骨骼引擎              |
| ADR-014 | 何时使用 Burst / Jobs                    | 由测量决定                        |
| ADR-015 | Editor 与 Runtime 数据如何统一              | 单一规范化数据模型                    |
| ADR-016 | Humanoid / Generic 支持策略              | 核心兼容，复杂功能分阶段                 |
| ADR-017 | Graph 资源如何保证可迁移                      | 稳定 ID、版本化数据、迁移器              |
| ADR-018 | 如何对比 UE 的高级 Locomotion               | 使用固定动画集和动作测试场景               |

每一份 ADR（Architecture Decision Record）最终应该包含：候选方案、技术原理、原型证据、性能结果、优缺点、工程成本、最终选择、拒绝其他方案的原因，以及未来重新评估的触发条件。

尤其是 ADR-005、006、008、009、012，我不会允许它们只靠 AI 互相辩论就定案。 必须有最小可运行实验，否则多个模型可能只是用不同措辞重复同一个未经验证的假设。

### 四、多智能体讨论应该如何组织？

你提到还没有深入使用过动画系统。我认为这里最重要的不是让更多 AI 同时写代码，而是让不同智能体从不同专业立场提出设计、反驳、验证。

我建议建立一个 Animation Architecture Council（动画架构评审组）。

### 1\. 智能体分工

主架构师 / 决策协调者

统一架构原则、组织讨论、裁定冲突、维护 ADR

Runtime Engineer

Playables、State、Graph、生命周期

Animation Engineer

混合、过渡、Locomotion、姿态数学

Rigging Engineer

骨骼、IK、Retargeting、Animation Jobs

Editor Engineer

UI Toolkit、Timeline、Graph、UX

Performance Engineer

Profiler、Burst、GC、基准测试

QA / Reviewer

反例设计、测试、API 破坏性、风险

开发者最终审批

审核范围、演示效果、测试结果、架构取舍和成本

这不需要七个 Agent 每次全部出动。例如研究动画过渡，只需要动画算法、Runtime、性能、QA 四个专业角色。

Codex CLI 目前有多智能体工具、Agent View 和 Worktree 支持，因此可以组织有隔离工作区的并行研究；是否能按预期运行还取决于客户端版本和账户配置。OpenAI Help Center

### 2\. 每个重大命题采用五轮讨论

* 理论研究

    从 Unity 官方文档、相关论文、开源项目和现有实现出发，确认技术原理与适用边界。

* 独立方案设计

    不同智能体分别提出 A、B、C 方案，先避免共享结论导致相互迎合。

* 对抗性评审

    专门寻找性能陷阱、姿态错误、时间同步问题、扩展性问题以及隐藏的业务耦合。

* 最小实验验证

    在单独的 Unity Animation Lab 中实现候选方案，记录真实表现和 Profiler 数据。

* 决策冻结

    由主架构师汇总 ADR，给出采用方案、保留方案、拒绝方案、验收条件和未来升级路径。

这里有一个重要制度：智能体只能提出建议，测试结果决定技术事实，最终设计由统一架构负责人批准。

这样可以减少你之前遇到的 AI 逐渐陷入局部最优、连续修补造成框架不一致的问题。

### 五、先建设 Animation Lab，再重建正式插件

我不建议直接在正式的 ARPG 模板里面验证所有技术。

先建立独立 Unity 6 Animation Lab，里面有固定角色、固定动画集合和标准测试场景。

| 验证场景                  | 必须验证的效果             |
| --------------------- | ------------------- |
| Test 01 — Playback    | 播放、循环、倒放、暂停、跳转      |
| Test 02 — Transition  | A→B→C 快速打断，无异常姿态    |
| Test 03 — Locomotion  | 八方向移动、起步、停止、180° 转向 |
| Test 04 — Layer       | 下半身跑步，上半身攻击或瞄准      |
| Test 05 — IK          | 楼梯、斜坡、双脚贴合、持武器      |
| Test 06 — Motion      | Root Motion、冲刺、碰撞阻断 |
| Test 07 — Performance | 1、10、50、100 个角色的负载  |
| Test 08 — Editor      | 拖动时间、循环预览、撤销和重载     |

每个场景保留视频、Profiler 截图、测试数据、复现步骤。

尤其在性能方面，要把 Runtime C# 管理成本、底层动画采样、Animation Jobs、骨骼变换更新和渲染蒙皮分开衡量。

我们追求的不是在毫无性能证据时宣称“比 Animancer 快 30%”，而是能够指出具体改进发生在哪一层，以及在什么测试条件下成立。

### 六、Codex Plus 额度：这项工程会消耗多少？

我核查了 OpenAI 当前的官方说明。截至 2026 年 11 月 23 日，Plus 的 Codex 工作量并不是固定的“一个任务扣一次”。

根据模型、推理强度、输入代码体积、工具调用和任务长度，实际消耗差异很大。

Plus 官方五小时本地消息参考范围

不同模型的官方估计，非保证数量，也不是每周额度。

GPT-6 Astra

5–45

GPT-6.1 Sol

15–160

GPT-6 Luna

350–3,000

横条仅用于示意不同模型的相对额度数量级，不是可直接相加的资源容量。还可能受每周限制。OpenAI Help Center

官方也说明，从 2026 年 12 月开始，Plus、Pro、Business 的 ChatGPT 与 Codex 将逐步共享按 token 衡量的使用额度，届时需要按账户实际用量重新校准。OpenAI Help Center

### 按我们的项目规模估算

我会用“独立 Codex 工作包”估算，而不是把每条聊天消息当成一个任务。一个工作包可能包括阅读若干文件、提出方案、编写代码、执行测试和修复。

| 阶段            | 估计工作包    | 内容                                  |
| ------------- | -------- | ----------------------------------- |
| 完整架构评审        | 25–50    | 研究 18 项 ADR、对抗评审、技术规范               |
| 核心原型验证        | 25–55    | Playables、混合、中断、IK、Editor 预览        |
| Runtime Alpha | 70–140   | API、State、Layer、Events、Tests        |
| Editor Alpha  | 60–130   | Inspector、Timeline、Preview、Graph 初版 |
| 高级功能及商业化      | 150–350+ | Locomotion、Warper、优化、兼容、文档          |

这些是工程规划估算，不是 OpenAI 官方任务数，也不能直接换算为固定 token、美元或订阅重置次数。

如果所有工作都经过多智能体讨论，同一问题可能有 3–5 个 Agent 分别阅读资料和推理，再加上一轮汇总，消耗会明显增加。

因此我建议只对 18 项重大 ADR 使用多智能体，而不是对每个 C# 类都进行一次完整辩论。

### 三种实际使用策略

| 策略    | 模型与用法                      | 适合程度   |
| ----- | -------------------------- | ------ |
| 节省额度  | 低成本模型做资料整理和普通任务，高能力模型审查    | 适合长期项目 |
| 均衡方案  | Sol 负责常规开发，Astra 负责复杂设计与难题 | 最建议    |
| 高强度方案 | 多个高能力 Agent 同时研究和开发        | 额度压力较大 |

如果想真正知道 Plus 能承担多少，我们应当在正式编码前做一次额度标定实验。

具体做法是：先测量五项真实工作——一次架构研究、一次多 Agent 评审、一次 Runtime 编码、一次 Unity 测试修复、一次代码审查。记录前后使用额度，然后按计划的工作包数量外推。

这比单纯估算“需要几百万 token”可靠得多。

在不增加订阅费用的前提下，我认为 Plus 可以用于启动完整的架构评审和基础原型，但不应预设能够在一个月内完成 112 项议题对应的全部商业功能。

### 七、我建议的实施阶段

### 阶段路线

规划建议

| Phase 0 | Package 审计、需求冻结、架构研究、重大 ADR不正式开发复杂功能                         |
| ------- | ------------------------------------------------------------ |
| Phase 1 | 可运行的 Animation Kernel：Playback、Transition、Mixer、Layer、Events |
| Phase 2 | Editor Preview、Timeline、Graph 初版、运行时 Debugger                |
| Phase 3 | 高级 Locomotion、IK 集成、Root Motion 与 MotionProfile              |
| Phase 4 | 压力测试、兼容性、文档、示例、商业发行                                          |

对应的代码结构，我建议先从这种模块化划分出发：

```text
Packages/com.yourstudio.animation/
│
├── Runtime/
│   ├── Core/
│   ├── Playables/
│   ├── States/
│   ├── Transitions/
│   ├── Mixing/
│   ├── Layers/
│   ├── Events/
│   └── Diagnostics/
│
├── Editor/
│   ├── Inspectors/
│   ├── Preview/
│   ├── Timeline/
│   └── Graph/
│
├── Integrations/
│   ├── AnimationRigging/
│   └── CharacterMotion/
│
├── Tests/
├── Samples~/
└── Documentation~
```

这只是初始模块边界，不是最终类设计。是否每个目录独立 `asmdef`，要依据实际依赖关系和编译成本决定。

### 架构评审需要留下的文档

建议把全部讨论结果保存在仓库内，避免长期只依赖 AI 聊天历史。

```text
Architecture/
├── 00_Product_Scope.md
├── 01_System_Architecture.md
├── 02_Animation_Concepts.md
├── 03_Runtime_Contracts.md
├── 04_Editor_UX_Standards.md
├── 05_Performance_Baselines.md
├── 06_Test_Strategy.md
├── 07_Roadmap.md
│
├── ADR/
│   ├── ADR-001-Playables-Architecture.md
│   ├── ADR-002-Graph-Ownership.md
│   └── ...
│
├── Experiments/
│   └── ...
│
└── Agent_Reviews/
    └── ...
```

每个技术实验都必须指向某一项 ADR，代码实现必须能追溯到已批准的设计决定。这样后续 Codex 才不会在缺乏上下文时随意重构已经稳定的模块。

### 八、最终优先级：先研究这 6 个决定整个系统上限的问题

虽然我们整理了 112 项议题，但我认为第一批真正值得集中资源研究的，是下面六项。

01

Unity Playables 能提供什么，边界在哪里？

决定我们有没有必要自行开发姿态计算引擎。

02

怎样设计真正可靠的动画过渡系统？

决定快速切换、战斗取消和自然动作连接的基础。

03

如何实现 UE 级别的自然 Locomotion？

决定动画系统的视觉表现与先进程度。

04

Animation Layer、IK 和程序化姿态应该如何构成处理流水线？

决定后续高级动画能力能否自然扩展。

05

Root Motion、KCC 与自定义 MotionProfile 怎样协作？

决定你的动画插件与战斗系统能否真正融合。

06

怎样设计 Runtime 数据模型与可视化 Authoring？

决定能否避免再次出现编辑器、SO 和运行时设计不一致。

我的总体判断：现在不应该进入大规模编码阶段。

你已经经历过一次十万行级别、持续数百次 AI 任务的工程迭代。这次最大的升级，不是某个新算法、新的 Graph Editor 或更激进地使用 Burst，而是让整个研发过程从“需求驱动的连续补丁”升级成“架构决策驱动的可验证工程”。

下一步最合理的是先进行 ADR-001：Unity 动画技术底座与职责边界评审。由 Runtime、动画算法、性能和编辑器四个技术立场分别提出候选架构，比较它们对播放、混合、IK、预览、可扩展性和性能的影响，再决定我们的 Animation Kernel 应该长什么样。

等这项决定有了充分依据，再逐一推进其他 ADR。多智能体可以通过 Codex 的相应能力组织，现阶段我还没有实际启动这些子智能体，也没有对你本地的 Package 进行扫描。

	Q：
==这是package文件，可以尝试利用RAE进行逆向工程吗==

思考了 4m 31s

已完成第二轮源码深度审查。这次不是只看类名，而是直接读取了你上传的 Animancer Pro v8.0.0 源码，追踪实际调用链、状态管理、过渡中断和 PlayableGraph 生命周期。

Animancer v8 核心架构深度评审报告

Markdown · 源码证据定位 · 5 项 ADR 草案 · 12 项验证实验 · 独立架构建议

下载完整技术报告

### 一、最重要的五个发现

### 1\. Animancer 的核心架构比一个动画播放器复杂得多

AnimancerComponent

接受 Play / CrossFade 请求

AnimancerGraph

PlayableGraph · State Registry · 更新调度

AnimancerLayer

状态、混合、活跃节点

FadeGroup

过渡时间与权重管理

Unity Playables → Animator

姿态采样、混合、输出

图为职责关系示意，不是逐节点的实际 Graph 拓扑。

源码确认：`AnimancerGraph.cs:374–391`、`AnimancerLayer.cs:951–1005`。

### 2\. 它对连续动画中断已经有专门处理

例如：

A → B 过渡中，突然切换到 C

它不会在新过渡请求出现时，简单地丢弃所有旧动画权重，而是记录参与动画的起始权重并继续融合。

但是，这不等于姿态惯性过渡。即使权重是连续的，骨骼旋转速度依然可能突变。

因此我们自己的系统需要分别研究 CrossFade 与 Inertialization，而不是把它们混为一谈。

源码确认：`FadeGroup.cs:147–175`、`272–368`。

### 3\. 一个 AnimationClip 不一定只对应一个播放实例

普通播放会优先复用已有状态。

但对于从头播放的过渡，Animancer 可能寻找低权重状态或者创建克隆，以避免重置一个仍然参与混合的播放实例。

源码还明确设置了克隆数量和低权重阈值。

我建议自己的架构把三个概念分开：

* AnimationClip：资源。

* PlaybackInstance：某次独立播放。

* PlaybackHandle：控制这次播放的安全句柄。

这会直接影响技能重入、连段、同一 Clip 多层播放和高频打断的可靠性。

### 4\. Graph 生命周期需要独立设计

Animancer 区分自己创建的 Graph 和外部持有的 Graph，允许只清理属于自己的 Playable 子图。

这意味着我们必须认真设计 Graph 所有权、资源释放、禁用/启用和编辑器预览实例，不能依赖一个简单的 `OnDestroy()` 解决所有问题。

### 5\. 现代化不等于重写一切

当前源码已经使用了对象池、状态缓存、活跃状态列表，以及必要的 Playables 管理机制。

因此，现在还没有证据说明把这些改成 ECS、Burst 或更复杂的架构就一定能获得更高性能。

Unity 6 仍支持我们需要的核心 Playables API，以及手动 Graph 更新机制。Manual: Playables API +1

### 二、已经形成五项架构决策草案

| ADR | 命题                   | 初步建议                               |
| --- | -------------------- | ---------------------------------- |
| 001 | Graph 生命周期和更新方式      | 显式 GraphOwner + 可切换时钟              |
| 002 | 动画 State 身份和实例管理     | Clip 定义与播放实例分离                     |
| 003 | 过渡、中断及融合机制           | 当前权重快照作为基础，惯性过渡独立验证                |
| 004 | 时间、事件、Root Motion 同步 | 统一 AnimationClock 与 Evaluate 阶段    |
| 005 | 姿态处理、IK、Editor 关系    | 模块化 Pose Pipeline，隔离 Preview Graph |

这五项都是待评审的设计草案，并非已经通过 Unity 实验验证的最终架构。

### 三、下一步应该做什么？

源码静态分析已经让我们理解了核心工作方式。接下来最值得执行的是：

建立 Unity 6 Animation Lab，集中验证动画过渡。

第一批只做四项测试：

* Idle → Walk 的普通 CrossFade。

* A → B 进行到 30% 时切换到 C。

* A → B → A 高频重复切换。

* 同一个 Clip 连续重启，测试状态实例复用与混合。

同时记录动画权重、骨骼姿态、角速度、活跃 Playable 数量和 GC Alloc。

这些结果将用于下一轮多智能体评审，决定我们是否需要自己实现高级过渡求解器。

当前进度：源码审查已完成，REA 未运行，Unity 运行时验证尚未执行，多智能体评审也尚未启动。 我没有在当前环境中运行 Unity，因此报告严格区分了源码能证明的事实与需要实验的假设。

这次最重要的收获，是已经把“开发一套比 Animancer 更现代的动画插件”拆解成了有证据、有候选方案、有验收实验的具体架构决策。

	Q：
==它不会在新过渡请求出现时，简单地丢弃所有旧动画权重，而是记录参与动画的起始权重并继续融合。==  
==你是说它会从当前姿态进行C动作起手进行融合对吗，如何理解【全中】，过渡请求，惯性，混合==

	A：
思考了 1m 47s

你的理解基本正确，但有一个非常重要的区别：

Animancer 可以让 C 动作从 A、B 当前混合的视觉姿态中平滑过渡出来，但这并不意味着它真正记录了当前骨骼姿态，再以这个姿态作为 C 的起点。

我刚刚重新检查了你上传的 Animancer Pro v8.0.0 源码，下面结合实际实现解释。

你说的「全中」应该是「权重（Weight）」。这是理解动画混合最重要的基础概念之一。

### 一、先理解权重：多个动画如何同时控制一个人物？

假设角色有三个动作：

* A：站立 Idle

* B：奔跑 Run

* C：攻击 Attack

正常情况下，单独播放 A：

Animation Weight — 动画权重

Idle

100%

Run

0%

Attack

0%

权重不是播放速度，也不是动画进度，而是这个动画对最终姿态有多少影响力。

例如从站立过渡到奔跑，过渡进行到一半：

W_A=0.5,\\quad W_B=0.5

此时 Unity 会依据两个动画的姿态及其权重，计算出混合后的骨骼姿态。

以一根骨骼为例：

* A 动画中，手臂自然下垂。

* B 动画中，手臂向前摆动。

* 两个动画各占 50% 时，手臂处于两种姿态的中间状态。

实际上骨骼旋转涉及四元数插值和动画混合规则，并不是简单地将两个旋转角度相加，但可以先这样直观理解。

### 二、那么 A → B 过程中突然切换 C，会发生什么？

我们模拟一个场景：

* 角色开始播放站立 A。

* 玩家按下 W，开始过渡到奔跑 B。

* 过渡进行到 70%，玩家突然按下攻击键。

* 系统收到播放 C 的请求。

此时假设原有权重为：

W_A=0.3,\\quad W_B=0.7

也就是说，人物当前呈现的是 30% Idle + 70% Run 混合后的姿态。

当过渡到 C 时，Animancer 的普通 CrossFade 会让 A、B 的权重逐渐降低，C 的权重逐渐升高。

交互演示：A+B → C

99%

A · Idle

0.3%

B · Run

0.7%

C · Attack

99.0%

切换瞬间

过渡完成

当前混合权重

Idle 0.3% + Run 0.7% + Attack 99.0%

拖动滑块模拟过渡。采用线性权重变化、同层完整覆盖和总权重为 1 的简化模型；实际结果还受 FadeMode、Easing、Layer 和 Mask 等影响。

这里最重要的地方在于：

C 开始播放的瞬间，A 和 B 的贡献并没有突然消失，所以视觉姿态可以保持连续。

但是 A 和 B 并没有被冻结。通常它们仍然随着动画时间推进，持续提供不断变化的姿态。

因此更精确的表达是：

P(t)=\\operatorname{Blend}
\\left(P_A(t),P_B(t),P_C(t);W_A,W_B,W_C\\right)

其中：

* ：A 在当前播放时刻的骨骼姿态。

* ：B 在当前播放时刻的骨骼姿态。

* ：C 在当前播放时刻的骨骼姿态。

* ：它们参与最终姿态的权重。

这不是把某一帧的混合姿态截图下来，而是让几个动画在短时间内共同参与姿态计算。

源码依据： `FadeGroup.cs` 中 `SetNodes()`、`ApplyWeights()` 和 `NodeWeight.cs` 中的 `StartingWeight`。后者直接记录节点开始过渡时的 `Weight`，而不是记录每根骨骼的 Transform。

还有一个细节：C 是否从第 0 帧开始播放，取决于播放模式。`FadeMode.FromStart` 明确要求从头播放，默认模式并不意味着所有情况下都会重启动画。

### 三、四个概念的准确区别

| 概念   | 英文                 | 本质                         |
| ---- | ------------------ | -------------------------- |
| 混合   | Blending           | 将多个动画姿态合成为最终姿态             |
| 过渡   | Transition / Fade  | 控制一段时间内的动画状态及权重变化          |
| 过渡请求 | Transition Request | 游戏逻辑通知动画系统：我要切换到某个动画       |
| 惯性过渡 | Inertialization    | 利用历史姿态及其运动趋势，减小切换时姿态和速度的突变 |

它们不是四个相互排斥的技术。

例如普通 CrossFade，就是一种通过逐渐改变混合权重来实现动画过渡的方法。

### 1\. 混合（Blending）

混合解决的是：

> 这一帧有多个动画，最终人物应该呈现什么姿态？

可以是 Idle 50% + Walk 50%，也可以是下半身 Run、上半身 Attack。

混合本身不要求时间变化，即使永远保持 50% + 50%，也是混合。

### 2\. 过渡（Transition）

过渡解决的是：

> 角色需要从动作 A 变成动作 B，应该怎样变化？

例如：

```text
开始：A=100%   B=0%
中间：A=50%    B=50%
结束：A=0%     B=100%
```

CrossFade 是过渡的一种实现方式。它依靠在一段时间内改变混合权重来实现。

过渡也可以采用其他技术，例如 Inertialization。

### 3\. 过渡请求（Transition Request）

这是控制指令，不是算法。

例如玩家按下攻击键：

```text
PlayerController
       ↓
Combat / Action State
       ↓
请求播放 Attack
       ↓
Animation Controller
       ↓
决定是否接受、如何过渡
       ↓
Animation Runtime
       ↓
PlayableGraph 输出姿态
```

请求可以携带目标动画、过渡持续时间、FadeMode、目标层等信息。

但是这里有一个重要的架构问题：动画系统不应自己决定玩家能不能攻击。

它可以处理动画播放请求、过渡策略和动画状态管理，但攻击是否被允许，应该由 Gameplay 或战斗状态系统判断。

### 4\. 惯性过渡（Inertialization）

这个概念相对难一些，但非常值得深入。

假设 A 动作中人物手臂正在高速向右挥动，突然切换到 C 动作。

普通 CrossFade 主要考虑的是：

> A 的权重降低多少？C 的权重升高多少？

而惯性过渡还会考虑：

> 手臂刚才的位置在哪里？向哪个方向移动？移动速度是多少？如何在衰减偏差的过程中逐渐衔接 C？

两种方法的概念对照

CrossFade

逐渐减小旧动画的权重，同时增加新动画的权重

Inertialization

根据切换时的姿态及运动信息，计算逐渐衰减的姿态修正

原理示意，不代表具体动画关节的实测运动曲线。

惯性过渡的一种实现思路：

* 记录切换瞬间旧姿态与目标姿态的差异。

* 估算骨骼的线速度和角速度。

* 持续播放目标动画 C。

* 在 C 的姿态上叠加逐渐衰减的修正，使切换尽可能自然。

简化表示：

P_{\\text{final}}(t)
=
P_C(t)\\oplus\\Delta P(t)

这里的 表示合适的姿态组合操作， 是逐渐消失的姿态偏差，而不是直接对所有骨骼 Transform 做普通加法。

相比传统 CrossFade，惯性过渡在某些实现中可以避免在整个过渡期间持续采样全部旧动画。但它并不保证一定更好：姿态差距很大、骨骼速度剧烈变化、缺乏稳定历史采样时，也可能出现失真。

另外，它不是物理惯性。 并不是给角色的 Rigidbody 增加一个冲量，而是在动画姿态层进行运动连续性修正。

### 四、既然 CrossFade 已经保证权重连续，为什么人物还是可能突然抽搐？

因为姿态连续，不等于运动速度连续。

假设人物手臂正在向上挥：

在切换瞬间，骨骼角度可能保持连续，但是原本每秒向上旋转的速度突然下降甚至反向。

视觉上就会感觉动作突然停顿、抽动或者不够顺畅。

所以我们在设计自己的插件时，至少应该区分三个层次：

* C0 位置连续：切换时姿态没有突然跳变。

* C1 一阶连续：切换时姿态的变化速度也保持连续。

* C2 二阶连续：姿态变化的加速度也保持连续。

普通 CrossFade 并不自动保证这些全部成立。惯性过渡通常更关注姿态及其速度的连续性，但具体效果取决于算法和动画本身。

### 五、对我们自己的动画系统意味着什么？

我建议不要只写一个 `CrossFade()`，而是将动画的过渡策略设计为可替换的机制，例如：

```csharp
public enum TransitionStrategy
{
    Immediate,       // 立即切换
    CrossFade,       // 权重交叉融合
    Inertialization  // 惯性姿态过渡
}
```

这是概念性 API 草案。实际开发时还需要规定每种策略如何响应再次中断、是否需要历史姿态缓存、是否支持分层与 Mask，以及姿态修正应当位于 PlayableGraph 的哪个阶段。

对于你的 3D ARPG 战斗系统，我会优先建立稳定的 CrossFade，再利用实验验证 Inertialization 对攻击取消、闪避中断以及 Locomotion 快速转向是否有实际优势。

最终记住一句话：混合决定当前姿态，过渡决定姿态如何改变，过渡请求负责发起改变，惯性过渡则试图让这种改变不仅在位置上连续，在运动趋势上也更加自然。

下一节最值得深入的是 CrossFade 与 Inertialization 的具体数学原理，以及如何在 Unity PlayableGraph 中实现与中断。这会直接关系到我们自己的动画插件是否能够获得真正自然的动作衔接。

	Q：
	先继续进行8.0pro源码剖析，适当引入CrossFade 与 Inertialization 的具体数学原理，以及如何在 Unity PlayableGraph 中实现与中断。这会直接关系到我们自己的动画插件是否能够获得真正自然的动作衔接。
	A
思考了 8m 32s

### Animancer Pro 8.0 源码深度剖析 · 第三轮

主题：CrossFade 数学机制、连续中断、Inertialization 与 Unity PlayableGraph 设计

这次继续从你上传的 Animancer Pro 8.0.0 原始 Package 出发，深入研究动画过渡的实际实现，并为我们未来的 Unity 6 动画插件提出独立设计方案。

先给出源码检查中最重要的结论：

* Animancer 8.0 的常规 CrossFade，本质上是多个动画节点的权重插值，而不是直接对每根骨骼的姿态做插值。 骨骼姿态的采样与融合交给 Unity Playables。

* 连续中断时，它会重新读取当前动画节点的权重，建立新的 FadeGroup。 因此 A→B 尚未完成时可以继续向 C 融合，并保留 A、B 的剩余贡献。

* FadeGroup 处理的是权重随时间的变化，不是骨骼运动惯性。 在本次检查的核心过渡实现中，没有发现它对每根骨骼进行角速度估算和惯性修正的机制。

* Animancer 已经存在可插入 Animation C# Job 的扩展点。 因此从 Unity Playables 的能力来看，构建独立的姿态惯性处理器是可行的研究方向，不必重写整个动画采样系统。

还有一个容易忽略的事实：Animancer 8.0 对 CrossFade 已经实现了大量优化和边界处理。我们的目标不应只是把现有算法改写一遍，而是判断哪些设计已经足够成熟、哪些限制值得通过新架构解决。

### 一、先看真正的 CrossFade 源码调用链

我在源码中确认了以下关键文件：

| 源码文件                     | 实际职责                    |
| ------------------------ | ----------------------- |
| AnimancerLayer.cs        | 接收播放请求，决定是否淡入淡出         |
| FadeMode.cs              | 定义过渡速度、时长、从头播放等策略       |
| FadeGroup.cs             | 管理一组动画节点的过渡进度和权重        |
| NodeWeight.cs            | 保存动画节点及其开始过渡时的权重        |
| AnimancerNode.cs         | 维护节点权重、状态及 FadeGroup 关联 |
| AnimancerGraph.cs        | 管理 PlayableGraph 及更新调度  |
| UpdatableListPlayable.cs | 将自定义更新逻辑接入 Graph 的执行过程  |

### 1.1 玩家发起一次 CrossFade 时发生什么？

以 `AnimancerLayer.Play(state, fadeDuration, mode)` 为入口，主要过程是：

Play(Attack, 0.25s)

动画播放请求

EvaluateFadeMode

处理过渡时长、速度及 FromStart

判断是否需要创建新的 Fade

已在以更快速度淡入时，可以保持现有过渡

FadeGroup.SetNodes

记录 FadeIn、FadeOut 列表与起始权重

FadeGroup.StartFade

注册 PreUpdate，开始时间推进

每帧更新权重 → Unity 动画混合 → 输出姿态

对应源码位置：

* `AnimancerLayer.cs:951–1005`

* `AnimancerLayer.cs:1010–1045`

* `FadeGroup.cs:147–225`

* `FadeGroup.cs:272–368`

### 1.2 FadeGroup 的数学本质

假设新目标动画为 C，它的起始权重是 ，目标权重为 。

过渡归一化进度：

u=\\operatorname{clamp}\\left(\\frac{t}{T},0,1\\right)

其中 是过渡持续时间， 是经过时间。

假设采用默认线性进度，C 的权重：

\\boxed{w_C(u)=(1-u)w_{C0}+u\\,w_{CT}}

其他要淡出的动画 ，各自从记录的起始权重衰减到 0：

\\boxed{w_i(u)=(1-u)w_{i0}}

这两个公式就是我在 `FadeGroup.ApplyWeights()` 中确认的主要计算关系。Animancer 使用 Unity 的 `Mathf.LerpUnclamped` 完成目标节点插值，对淡出节点则应用剩余比例。

如果启用了自定义 Easing，则用 替代原来的 。

例如 SmoothStep：

f(u)=3u^2-2u^3

这样改变的是权重曲线形状，而不是直接改变动画片段内部的骨骼运动曲线。

特别注意： 上面写出的 是用于教学的有效过渡时长。实际代码还有 `FixedSpeed`、`FixedDuration`、归一化模式，以及父节点速度对进度的影响；不能认为所有 FadeMode 都严格按照传入的秒数完成。

### 二、连续中断：A → B → C 究竟怎样工作？

先把问题具体化：

角色从站立 A 向奔跑 B 过渡，尚未完成就开始攻击 C。

假设切换到 C 的瞬间，已有权重为：

w_A=0.3,\\qquad w_B=0.7,\\qquad w_C=0

如果新的过渡耗时 0.25 秒，且使用线性权重插值，那么可以得到：

交互式权重模拟

125 ms / 250 ms

A · 站立

15.0%

B · 奔跑

35.0%

C · 攻击

50.0%

切换 C 的瞬间C 完全接管

这是一组满足总权重为 1 的理想化示例，不代表所有 FadeMode 的实际耗时与归一化行为。

现在可以准确理解：

Animancer 没有把 A+B 计算出来的那一帧姿态保存成一个新的动画，而是继续让 A、B、C 三个播放实例参与混合，同时改变它们的权重。

并且 A、B 本身通常仍在推进播放时间。

### 2.1 新过渡是否会取消旧过渡？

会，但需要准确理解“取消”。

源码中的关键关系是：

* `AnimancerNode.FadeGroup`：节点当前所属的过渡组。

* `NodeWeight.StartingWeight`：参与这次过渡时记录的起始权重。

* `FadeGroup.SetNodes()`：建立新的淡入、淡出节点集合。

* `AnimancerLayer.GetFade()`：在满足条件时清理并复用现有过渡组，否则从对象池取得一个过渡组。

* `FadeGroup.Cancel()`：取消过渡调度并释放过渡组。

因此旧的过渡控制任务可以被取消或替换，但旧的动画播放实例不一定马上被停止。

这是两个完全不同的生命周期：

| 对象            | A→B 被 C 中断后   |
| ------------- | ------------- |
| A 的动画状态       | 可能继续以剩余权重参与混合 |
| B 的动画状态       | 可能继续以剩余权重参与混合 |
| 原来的 Fade 控制过程 | 被替换、清理或结束     |
| 新的 Fade 控制过程  | 根据当前权重重新建立    |
| C 的动画状态       | 开始或继续向目标权重变化  |

这里还存在一个特殊处理：如果目标状态已经在以更短的剩余时间淡入，Animancer 可能保留原过渡，而不是无条件重新启动。

对应 `AnimancerLayer.IsAlreadyFadingIn()`，源码位置 `1010–1025`。

这能避免游戏逻辑每帧重复请求同一动画时，不断重置过渡进度。

### 2.2 过渡进行时，A、B 是否还在消耗动画采样开销？

一般仍然可能消耗。

只要旧状态继续参与 Graph 混合，就可能需要采样它们在当前时间的动画姿态。

所以一次：

```text
A → B → C → D → E
```

如果每次过渡都很快被打断，就可能暂时保留多个正在淡出的动画实例。

Animancer 在完成 Fade 后，会停止或断开不再需要的状态；是否保持连接受 `KeepChildrenConnected` 等设置影响。

源码位置：`FadeGroup.cs:296–323`、`AnimancerState.cs:513–534`。

这也是为什么我们需要研究姿态惯性技术：在适合的实现中，它允许从历史输出姿态向新动画过渡，而不必在整个过渡期间持续采样所有旧 Clip。

不过究竟能节约多少 CPU，要实际测量，不能只根据概念推断。

### 三、CrossFade 为什么仍然可能产生抽搐？

核心问题是：

权重连续，不代表姿态的一阶导数连续。

我们先考虑简单的一维骨骼角度。

例如手臂摆动角度：

\\theta_A(t),\\quad \\theta_B(t)

使用线性权重进行概念推导：

\\theta(t)=(1-w(t))\\theta_A(t)+w(t)\\theta_B(t)

对时间求导：

\\boxed{
\\dot{\\theta}(t)
=
(1-w)\\dot{\\theta}_A
+w\\dot{\\theta}_B
+\\dot{w}(\\theta_B-\\theta_A)
}

注意最后这一项：

\\dot{w}(\\theta_B-\\theta_A)

它说明了一个很重要的事实：

过渡的速度不仅取决于两个动画本身的运动速度，也取决于混合权重变化的速度，以及两段动画当前姿态的差距。

假设：

* A 中手臂为 0°。

* B 中手臂为 90°。

* 两个动作本身暂时不动。

* 0.1 秒内从 A 完全过渡到 B。

那么在线性角度模型下：

\\dot{w}=10/s\\dot{\\theta}=10\\times90^\\circ=900^\\circ/s

即使使用了 CrossFade，手臂仍然可能显得突然甩过去。

而如果游戏逻辑此时又打断 B、改为 C，权重变化率再次发生突变，关节速度就可能骤然变化。

上述是单轴角度的教学模型。真实骨骼旋转使用四元数及对应的混合规则，不能直接套用普通角度的线性加法；但“姿态差异 + 权重变化率会影响视觉运动”的结论依然成立。

### 3.1 SmoothStep 能否彻底解决？

不能。

SmoothStep 在起点与终点具有零斜率，因此能够改善两段静态姿态之间过渡的起止速度。

但是如果你在运动中间突然启动新过渡，其初始权重导数被设为零，并不代表原有手臂角速度自然延续。

换句话说：

* SmoothStep 约束的是权重曲线的导数。

* Inertialization 尝试处理的是最终骨骼姿态的历史运动及其连续性。

这是两种不同层面的平滑。

### 四、Inertialization：数学上如何保留运动惯性？

这一部分开始引入外部动画技术研究，不属于 Animancer 8.0 FadeGroup 的已确认实现。

很重要的参考资料是 David Bollo 在 GDC 2018 分享的 [High Performance Animation Transitions in Gears of War](https://cdn.gearsofwar.com/thecoalition/publications/GDC%202018%20-%20Inertialization%20-%20High%20Performance%20Animation%20Transitions%20in%20Gears%20of%20War.pdf?utm_source=chatgpt.com)。

![Creating Looping Animations from Motion Capture](https://images.openai.com/static-rsc-4/zrIsylz7B3G_oe69mVS-UBs099f2NRcY7rk32zU7ehmlSWvCb1b--DMmXbnNoyRO9xsTu5u3kQ4glbCwzHgCOhBx6gqF4QV0IuIysaxH0XZFdcmi-qCDw_Tnfkf9PA5iJIlkHtiFRZUxdv5s3dkqt5P8zgwcDmTHr5rMVSqd8lkRkozglaVDx17rrVfSUJlv?purpose=fullsize)

### 4.1 与 CrossFade 的根本区别

CrossFade 是：

P_{\\text{final}}=\\operatorname{Blend}(P_A,P_C,w)

而姿态偏差式惯性过渡可以理解为：

\\boxed{P_{\\text{final}}=P_C\\oplus\\Delta P(t)}

其中：

* ：新动画 C 在当前时刻的目标姿态。

* ：为了继承旧姿态及其运动趋势而施加的修正。

* ：依据位置或旋转类型执行的正确姿态组合操作。

随着时间推进：

\\Delta P(t)\\longrightarrow 0

最终只剩下 C 自身的姿态。

这样我们就不一定需要每帧继续计算完整的旧动画姿态，而是利用切换时保存的历史运动信息来生成过渡修正。Epic Developer Community +1

### 4.2 第一版可以使用三次 Hermite

先从单根骨骼的局部位置开始。

假设：

* 旧动画输出位置为 。

* 新动画目标位置为 。

* 旧输出与新目标的位置差为 。

* 旧输出与新目标的速度差为 。

* 希望在 秒后完全接入 C。

我们要求偏差函数 满足：

x(0)=x_0,\\qquad x'(0)=v_0x(T)=0,\\qquad x'(T)=0

也就是：

过渡开始时保留位置和速度偏差，过渡结束时两者都归零。

令归一化时间 ，可以用三次 Hermite 构造：

\\boxed{
x(t)=(2u^3-3u^2+1)x_0
+(u^3-2u^2+u)Tv_0
}

这很重要，因为它不是简单地给位置差乘一个 SmoothStep。

它多了一项：

(u^3-2u^2+u)Tv_0

用于考虑初始速度。

例如一个手臂正在快速挥动，在突然切换新动画时，系统可以在短暂的过渡区间内继续保留相应的运动趋势，而不是只按照位置差做插值。

这不保证任何情况下都不抽搐，但它比单纯依赖权重曲线多考虑了一个关键量：原有运动速度。

### 4.3 商业级候选：五次多项式

三次 Hermite 可以约束位置和速度，但无法同时任意约束两端的加速度。

GDC 2018 的公开技术分享展示了五次多项式：

\\boxed{
x(t)=At^5+Bt^4+Ct^3+\\frac{a_0}{2}t^2+v_0t+x_0
}

其中 是初始加速度。

在结束时间 要求：

x(T)=0,\\qquad x'(T)=0,\\qquad x''(T)=0

解出：

A=-\\frac{a_0T^2+6v_0T+12x_0}{2T^5}B=\\frac{3a_0T^2+16v_0T+30x_0}{2T^4}C=-\\frac{3a_0T^2+12v_0T+20x_0}{2T^3}

这样就能构造一个具有明确位置、速度、加速度边界条件的偏差衰减函数。GDC 资料也讨论了过冲与过渡时长限制问题。cdn.gearsofwar.com

但五次多项式绝不是越复杂越好。高速度、极短过渡时间或不准确的历史数据，反而可能产生明显过冲。

我的建议是先用三次 Hermite 建立数学正确性和测试体系，再决定是否引入五次方案及动态时长限制。

### 4.4 骨骼旋转不能简单做 Vector3 差值

这是未来实现时最容易出现数学错误的地方之一。

骨骼通常以 Quaternion 表达局部旋转。

设：

* ：切换前最终可见的骨骼局部旋转。

* ：新动画 C 当前目标旋转。

采用左乘旋转修正的约定，可以计算：

q_\\Delta=q_{\\text{old}}q_C^{-1}

再把四元数映射到旋转向量空间：

r_0=\\log(q_\\Delta)

对旋转向量进行惯性衰减，得到 ，最后重建：

\\boxed{
q_{\\text{final}}(t)=\\exp(r(t))q_C(t)
}

这里的 `log` 和 `exp` 是旋转空间的对数、指数映射，不是普通数值取对数或指数。

还必须处理四元数正负等价、最短旋转路径、接近 180° 的旋转、骨骼局部坐标空间与角速度估算。

这部分我建议交给专门的 Animation Math Agent 审核，不应让普通业务代码生成任务顺手实现。

### 五、如何在 Unity PlayableGraph 中实现？

这一部分非常关键。

因为 Unity 本身提供了 Animation C# Jobs，我们不必重新编写 AnimationClip 采样器或骨骼动画混合器。

Unity 6 文档确认，`AnimationScriptPlayable` 可以在 Graph 动画处理阶段调用 `IAnimationJob`，访问和修改 `AnimationStream`。骨骼可通过 `TransformStreamHandle` 进行绑定和操作。Unity Docs +1

### 5.1 我建议的新 Graph 结构

Animation Source Layer

AnimationClipPlayable / BlendSpace / State

A

Clip

B

Clip

C

Clip

Animation Mixer

基础姿态采样和权重混合

Inertialization Processor

读取新目标姿态，应用历史姿态修正

Pose Processing / IK

瞄准、手部约束、脚部落地修正等

AnimationPlayableOutput → Animator

输出最终骨骼姿态

这是一种可扩展的候选架构，而不是已经验证的最终 Graph 拓扑。

尤其要注意：姿态历史缓存放在 IK 之前还是之后，会影响下一次中断时系统认为“旧姿态”是什么。Root Motion 的处理也需要单独设计。

### 5.2 Playables API 是否支持这种插入方式？

支持基本的图连接能力。

而且 Animancer 8.0 自己已经提供了：

`AnimancerGraph.InsertOutputJob<T>()`

源码位置：`AnimancerGraph.cs:537–562`。

它会创建一个 `AnimationScriptPlayable`，将它接到现有输出链路上，使自定义 Job 有机会处理最终输出前的动画数据。

我们独立开发时可以直接使用 Unity 官方 Playables API，按照自己的管线顺序建立 Graph。

概念性示例：

```csharp

using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;

// 假定 graph、mixer、output 已创建。
// InertializationJob 是我们自行设计的 IAnimationJob。
var inertial = AnimationScriptPlayable.Create(
    graph,
    new InertializationJob(),
    1
);

graph.Connect(mixer, 0, inertial, 0);
inertial.SetInputWeight(0, 1f);

output.SetSourcePlayable(inertial);
```

这段代码仅展示连接方式，不是完整可编译的惯性动画系统。`InertializationJob` 还需要自行实现，并管理骨骼 Handle、历史姿态和过渡参数。

真正的难点不是把 Job 接到 Graph 上，而是下面三个问题：

* 如何可靠地获取前两帧最终姿态？

* 怎样在播放目标动画 C 的同时获得 C 当前的目标姿态？

* 怎样在第二次、第三次中断时保持最终输出连续？

这些问题决定了整个方案是否实用。

### 六、最难的问题：惯性过渡过程中再次中断

假设：

```text
Idle A
  ↓  开始惯性过渡
Run B
  ↓  过渡完成前发生攻击
Attack C
  ↓  过渡完成前又发生闪避
Dodge D
```

不能每中断一次就简单叠加一个新的 Inertialization Job。

否则它可能形成多层残留修正，增加计算成本，也让最终姿态越来越难解释。

### 6.1 推荐的重基准机制：Rebase

核心思想是：

每次发生新的中断，都以角色当前最终输出的姿态与运动速度为新起点，重新构造一次惯性衰减。

例如 B→C 的中途切换到 D：

* 获取上一阶段实际输出的骨骼姿态 。

* 从连续的历史姿态中估算骨骼速度 。

* 读取新目标 D 的当前姿态 ，必要时估计其目标速度。

* 建立新的位置、旋转和速度差异。

* 终止或替换上一组惯性参数。

* 使用同一个惯性处理器向 D 过渡。

于是新过渡的起点是之前实际显示出来的姿态，而不是裸 B、裸 C 或最早的 A。

连续中断的推荐数据流

最终输出历史

Pose\[t−2\] · Pose\[t−1\] · DeltaTime

旧运动

位置、旋转、速度

新目标 D

目标姿态与速度

Rebase

重新计算初始偏差和速度参数

复用一个 Inertialization Processor

这里有两个尚未解决的技术难点：

第一，目标动画当前姿态的采样时机。 如果请求发生在 Unity `Update` 中，但 Graph 尚未 Evaluate，我们不能假设能够立刻得到本帧完整的目标姿态。应建立一个等待动画求值的 Pending Transition 阶段。

第二，历史速度必须来自定义明确的姿态输出阶段。 比如历史来自 IK 前，而新起点使用 IK 后的姿态，就可能出现坐标和运动语义不一致。

我建议将这两项列为新架构的 P0 技术实验。

### 七、源码里额外发现的一项值得验证的问题

这一项是本次继续审查的新发现。

Animancer 的 `FadeMode` 有：

* `FixedSpeed`

* `FixedDuration`

* `FromStart`

* `NormalizedSpeed`

* `NormalizedDuration`

* `NormalizedFromStart`

其中 `FixedSpeed` 与 `FixedDuration` 的语义应该特别关注。

查看：

`AnimancerLayer.cs:1190–1251`

以及：

`FadeGroup.cs:272–291, 347–368`

发现8.0.0 源码中的速度参数计算，与 `FadeMode.cs` 中关于非零起始权重的示例说明，按静态公式推导可能存在不一致。

例如一个动画已经有 0.5 权重，希望在传入的 0.25 秒过渡时长下达到 1：

| 模式            | 按已检查源码计算的 Fade 完成时间 | 源码注释表达的预期 |
| ------------- | ------------------- | --------- |
| FixedSpeed    | 0.25 秒              | 0.125 秒   |
| FixedDuration | 0.50 秒              | 0.25 秒    |

这份对比基于最简单的状态：父级有效速度为 1、没有缓动、没有复用已有过渡、目标状态初始权重为 0.5。

目前不能据此断言 Animancer 有 Bug。 因为我们还没有在 Unity 中测量完整的实际执行路径。但它是一个足够明确、可以单独复现的源码级疑点。

我建议在 Animation Lab 中将它作为首批自动化测试。

这也是阅读源码的真正价值之一：不仅知道功能存在，还能用数学和实际行为验证 API 是否符合其声明的语义。

### 八、我们的插件是否应该同时拥有 CrossFade 和 Inertialization？

我的建议是：应该，而且必须让它们可以独立使用。

| 维度           | CrossFade  | Inertialization |
| ------------ | ---------- | --------------- |
| 基本机制         | 混合多个动画姿态   | 在目标姿态上应用衰减修正    |
| 旧动画持续采样      | 通常需要       | 某些实现可不再需要       |
| 位置连续性        | 常见情况下可实现   | 设计目标之一          |
| 速度连续性        | 不自动保证      | 可显式约束           |
| 数学难度         | 中等         | 较高              |
| 反复中断         | 需要管理多个播放权重 | 需要正确重基准         |
| IK / Mask 集成 | 相对直接       | 需定义姿态处理阶段       |
| 性能优势         | 取决于采样数量    | 取决于骨骼数和 Job 成本  |

还可以研究第三种方法：Dead Blending，它通过外推旧动画运动，再与目标动画融合；UE 已将其作为另一种惯性过渡方案提供。Epic Developer Community

### 对于 ARPG，我初步建议

普通 Idle→Walk、Walk→Run，以及需要长期同时保留多个动画的运动混合，优先使用 CrossFade 或 BlendSpace。

攻击取消、闪避中断、快速换姿态、部分反应动作，可以优先实验 Inertialization。

但这不是固定规则。某些攻击动作需要明确的起手姿态和武器轨迹，使用惯性衰减反而可能使刀路偏离预期。这时必须让动作作者指定过渡模式。

更进一步的现代化，不是让系统自动套用一种“最先进”的算法，而是让编辑器能显示不同过渡算法的姿态、角速度、消耗和结果，帮助开发者做选择。

### 九、接下来的实际开发决策

基于第三轮源码审查，我建议把开发分为四个可验证里程碑。

| 实验     | 要解决的问题           | 验收结果                |
| ------ | ---------------- | ------------------- |
| EXP-01 | 多动画 CrossFade 中断 | 权重变化、活动节点和姿态输出可视化   |
| EXP-02 | FadeMode 行为      | 六种模式的实际完成时间及重复请求处理  |
| EXP-03 | 单骨骼惯性过渡          | 验证位置、角速度与衰减函数       |
| EXP-04 | 完整骨架反复中断         | A→B→C→D 重基准，无明显姿态跳变 |

其中 EXP-03 我建议首先只处理骨骼局部旋转，使用一个固定角色和三段对比动画。

不要一开始就把 IK、Root Motion、KCC、Animation Layers、BlendSpace 全部塞进实验，否则很难知道最终问题来自哪个环节。

等基本数学和处理顺序验证完成，再推进多骨骼、Mask、IK 和根运动处理。

### 十、完整技术评审报告

我已经把本轮对 8.0.0 原始源码的定位、数学推导、架构候选、中断机制、源码疑点和十项实验整理成独立 Markdown 文件。

Animancer v8.0 第三轮技术评审

CrossFade / Inertialization / PlayableGraph / Rebase / ADR / 实验规划

下载完整 Markdown 技术报告

本轮结论： Animancer 8.0 已经提供了值得借鉴的权重过渡管理机制，而我们未来真正有机会提升动画衔接表现的方向，是建立独立的姿态历史、速度估计与可中断的 Inertialization 管线。

但我暂时不会决定“用惯性过渡替代 CrossFade”。下一轮应先实现 Animation Lab 的最小实验，对比数学连续性、视觉质量、采样开销和连续中断行为，再冻结最终技术方案。

本次已经完成源码静态分析与外部技术资料核验；尚未在 Unity 中实际运行或测量，也未启动多智能体代码开发。

	Q：继续规划源码挖掘，并且在盘点和论述中引用更多的技术选型的好处，并结合场景画面说明，并保持目前必要的代码结构图，数学讲解等

	A：
思考了 9m 12s

### Animancer Pro 8.0 源码剖析 · 第四轮

动画混合、分层、骨骼 Mask、事件、Root Motion 与编辑器架构

这次我们把研究范围从上一轮的 `Graph + State + FadeGroup`，扩展到角色最终动作是怎样由多个动画、多个骨骼处理阶段共同构成的。

我重新解包并检查了你上传的 Animancer Pro 8.0.0。这次重点查看了 `LinearMixerState`、`CartesianMixerState`、`DirectionalMixerState`、`WeightedMaskMixerJob`、`AnimancerEvent.Dispatcher`、`TransitionLibrary`、Root Motion 工具以及 Editor Preview 代码。

先明确一个很重要的设计方向：

我们不需要重写 Unity 的动画引擎，而是需要打造一个能够组织、控制、修正和调试动画姿态的高级系统。

Unity 负责底层 Clip 采样、骨骼流处理与动画输出；我们的插件负责播放策略、混合算法、姿态修正、时间语义、动作开发工具以及统一的编辑器体验。

### 一、这轮源码中确认的六个重要事实

| 技术点              | Animancer 8.0 实际机制                                             | 对我们的价值                 |
| ---------------- | -------------------------------------------------------------- | ---------------------- |
| 1D Mixer         | 根据相邻阈值做线性插值                                                    | Walk/Run 可以用很小的运行时成本实现 |
| 2D Mixer         | Cartesian 和 Directional 使用不同的 Gradient Band Interpolation      | 移动方向与二维位置参数不应混用同一种算法   |
| Weighted Mask    | 利用 IAnimationJob、TransformStreamHandle、NativeArray 对骨骼分别赋权     | 可以突破普通二值骨骼 Mask 的局限    |
| Animation Events | 根据前后归一化时间检测事件越过、循环和倒放                                          | 事件系统必须解决跳帧、跳时间和重播      |
| Root Motion      | 可通过 OnAnimatorMove 把 Animator 的运动增量转交给 CharacterController 等组件 | 动画运动与实际角色移动需要明确接口      |
| Editor Preview   | 已使用独立的 Preview Renderer、Preview Player 和手动 Graph Evaluate      | 可视化预览不需要先开发完整的动画状态图    |

其中一个尤其值得注意的细节：

Animancer 8.0 的 2D 混合并不是简单地“找到最近三个动画，再做三角形插值”。它拥有分别面向笛卡尔参数与方向参数的算法。

这意味着我们在设计 BlendSpace 时，应先讨论输入参数代表什么，再决定数学算法。 不能只做一个通用的二维节点，把所有移动情况交给同一种权重计算。

### 二、下一步源码挖掘的总体结构

之前研究的是动画播放与切换，现在开始研究从参数到最终姿态的完整计算链路。

建议的独立插件姿态流水线

Gameplay / Animation Parameters

移动速度 · 方向 · 攻击状态 · 目标位置

Locomotion Mixer

Idle / Walk / Run / Strafe

Action Playback

Attack / Dodge / Hit

Layer Mixer + Per-Bone Mask

基础层、覆盖层、Additive、骨骼权重

Pose Transition Processor

CrossFade / 可选 Inertialization

Pose Modifiers / Rigging

LookAt · Aim · Hand IK · Foot IK

AnimationPlayableOutput → Animator

旁路：事件调度、Root Motion/KCC 协调、姿态历史和调试数据；这些不应全部塞入骨骼姿态处理链。

这是下一阶段的候选设计图，不是 Animancer 8.0 原样拓扑，也不是最终冻结的技术方案。

尤其是 Per-Layer Inertialization、全身 Inertialization、IK 与姿态历史缓存的先后位置，尚需通过实验比较。我们应当让这些层次具备明确契约，而不是一开始就把图的每个节点固定死。

### 三、重点剖析：1D / 2D Mixer 为什么是下一轮核心？

### 3.1 先从最简单的 Walk → Run 理解

假设我们为角色准备两段动画：

* Walk：动画作者标定速度 2 m/s。

* Run：动画作者标定速度 4 m/s。

当角色实际速度为 3 m/s 时，线性 BlendSpace 的参数比例为：

u=\\frac{v-v_0}{v_1-v_0}
=\\frac{3-2}{4-2}=0.5

因此：

w_{\\text{Walk}}=1-u=0.5w_{\\text{Run}}=u=0.5

交互实验：1D 速度混合

角色目标速度

### 3.8 m/s

Walk

10%

Run

90%

本演示对应最基本的相邻样本线性混合，不包含播放相位同步与步长调整。

源码证据：

`Runtime/Mixer States/LinearMixerState.cs:224–289`

它根据输入参数和相邻阈值确定两个动画的权重，其他样本权重设为零，并可选择在样本速度范围外进行播放速度外推。

这套技术的好处： 不必为每个速度制作单独的动作，可以连续地控制角色的移动状态，而且运行时权重求解非常简单。

但这里有一个容易忽略的缺陷。

假如 Walk 的第 0.5 秒是左脚落地，而 Run 的第 0.5 秒是右脚落地，即使两者权重均为 50%，也可能出现双脚运动不协调。

这就引出了下一项独立课题：

Blend Weight 正确，不代表步态相位正确。

我们需要继续研究 `MixerStateT`、子动画同步机制、Normalized Time 和动画速度调整。对于自然 Locomotion，这些内容的实际价值可能不低于更复杂的混合算法。

### 3.2 八方向 Strafe：为什么需要两种 2D Mixer？

考虑一个 ARPG 角色锁定敌人、始终面向前方的场景。

场景 A：锁定目标的八方向移动

角色可以面向敌人，同时向斜前方移动。动画混合需要表达“移动方向”和“移动速度”，而不能简单使用角色朝向。

我们可以把角色局部速度定义为：

\\mathbf v=(v_x,v_z)

它也可以转换成极坐标：

s=\\sqrt{v_x^2+v_z^2}\\phi=\\operatorname{atan2}(v_x,v_z)

其中 是速度大小， 是移动方向。

现在就出现两种技术选择。

方案 A：Cartesian Mixer（笛卡尔混合）

直接使用 ，适合把二维参数看作平面上不同的运动样本位置。

方案 B：Directional Mixer（方向混合）

更加明确地区分方向角与距离，适合八方向移动之类的参数语义。

Animancer 8.0 的 `CartesianMixerState` 和 `DirectionalMixerState` 都使用 Gradient Band Interpolation，但后者会考虑角度差和速度大小差，具有不同的权重计算方式。

源码位置：

* `CartesianMixerState.cs:47–141`

* `DirectionalMixerState.cs:53–204`

### 3.3 Gradient Band 的数学原理

对于二维空间里的动画样本 ，可以构造两个样本之间的方向因子：

\\mathbf k_{ij}
=
\\frac{\\mathbf p_j-\\mathbf p_i}
{\\|\\mathbf p_j-\\mathbf p_i\\|^2}

然后根据当前输入 ，为每个动画样本求候选权重：

\\widetilde w_i(p)
=
\\max\\left(
0,\\,
\\min_{j\\ne i}
\\left\[
1-(p-p_i)\\cdot\\mathbf k_{ij}
\\right\]
\\right)

最后进行归一化：

w_i=\\frac{\\widetilde w_i}{\\sum_j\\widetilde w_j}

这是 Cartesian Gradient Band 的简化数学表达。源码还包含很小权重归零、参数检查及边界处理。

其特点是样本点与其他所有样本之间的关系参与权重计算，而不是只选一个三角形的三个顶点。

因此，参数变化时的朴素权重求解复杂度约为 。不过 Animancer 已经缓存样本之间的因子，并通过 Dirty Flag 延迟重新计算，不能误解为每一帧都无条件进行全部计算。

### 3.4 我们应该选择哪种 2D 混合算法？

| 算法                     | 主要优点                   | 代价与风险              |
| ---------------------- | ---------------------- | ------------------ |
| Gradient Band          | 能处理非均匀分布的样本，不要求人工创建三角网 | 权重计算涉及多个样本对        |
| Delaunay + Barycentric | 局部几何直观，权重与三角区域容易可视化    | 需要处理三角剖分、退化样本和边界外推 |
| RBF 径向基函数              | 适合非规则样本分布，可调节平滑程度      | 参数、权重正性与求解成本更复杂    |
| Grid Bilinear          | 完整规则网格下非常简单，运行时高效      | 对样本排布要求较高，稀疏动作库不方便 |

UE 的 BlendSpace 采用样本区域和三角化等机制，并在编辑器里提供三角形可视化。这一点值得借鉴，因为它能让动作作者理解当前输入由哪些动画共同构成。Epic Developer Community +1

我的倾向是：统一 BlendSpace 资产和编辑器，但允许切换不同权重求解器。

也就是说，游戏逻辑永远提供同样的二维参数，而具体数学算法可由资产配置决定。

不过第一版不需要四种算法全部实现。先让 Gradient Band 与三角剖分进行实验对比，重点观察：

* 八方向移动时，权重是否连续；

* 速度接近零时，方向是否异常跳变；

* 由右前快速切换左后时，腿部姿态是否协调；

* 样本不均匀或缺少某个方向动作时，是否出现不合理混合。

### 四、逐骨骼 Mask：为什么对 ARPG 尤其重要？

![【Unity】Unity Animator Controller入門：アニメーション状態を自在に制御する | ういやまラボ](https://images.openai.com/static-rsc-4/GiDiwpvn02LPmmf3ZTUlV6jXVLVaroCfv5_2mmpSwEWmEydJlmVekaK05G8Th8n05KjbBNBdcyQ7gEZYZyu3ielK1eTspTFgCDJbyK1Hk2dioxNqy3vz_tBX74iqDoniJ63jCT-P6afLmIoiYjIQUR-6nO4DzGFz1DfGVXPK7UtD137OKdXdwf93RLW0lMoh?purpose=fullsize)

场景 B：边移动边攻击

上半身播放攻击或射击动作，下半身维持移动循环。示意图，非 Animancer 实际截图。

![Predictive Foot IK | Fab](https://images.openai.com/static-rsc-4/RPs_9iFAkMFnKnRXwVOqMC6Lvd9_J2KJFoyGY6xSJRXhRm8OM8VhiBlu_eC1gGKBESnql-QLtGZwiEa83RbIYGIt6d_9UI9kf2COK9kqcFjG42DxWN27n1u4nMkK3nlhWXTh35MepPrSU54ChGC-uPKoQqgE8d6Xz-Y7J-Y0JDmS7hCbsNVdiaYC9U6DRoJW?purpose=fullsize)

场景 C：上台阶

角色移动与脚部 IK 需要共同作用，单靠动画层融合不能解决落脚问题。示意图。

### 4.1 AvatarMask 和 WeightedMask 的区别

普通 AvatarMask 可以决定哪些身体部分受到某一动画层影响。

但我们还需要一种更精细的控制：

* 腰部几乎不受到上半身攻击影响；

* 下脊柱受到少量影响；

* 上脊柱受到较大影响；

* 肩膀和手臂几乎完全播放攻击姿态。

这就是 Per-Bone Weighted Mask 的价值。

本轮源码确认，Animancer 8.0 的 `WeightedMaskMixerJob` 使用 `IAnimationJob` 实现逐骨骼局部位置与旋转混合。

数学上，对于某个骨骼 ：

\\alpha_b=w_{\\text{layer}}\\cdot m_b

其中 是该骨骼的 Mask 权重。

位置：

p_b=(1-\\alpha_b)p_{\\text{base}}
+\\alpha_b p_{\\text{overlay}}

旋转：

q_b=\\operatorname{Slerp}
(q_{\\text{base}},q_{\\text{overlay}},\\alpha_b)

这样可以避免整个上半身只使用一个开关式权重。

### 4.2 为什么这个实现值得学习？

在源码中，`WeightedMaskLayerList` 会预先绑定 `TransformStreamHandle`，并用 `NativeArray` 保存骨骼信息和权重。

随后 `WeightedMaskMixerJob` 在动画流阶段处理骨骼，而不是在普通 `LateUpdate` 中逐根修改 Unity Transform。

这有几个重要的工程收益：

* 让骨骼处理进入 Unity 的 Animation Job 流水线。

* 更明确地控制相同骨骼受到多个输入姿态影响的方式。

* 避免把全部骨骼处理逻辑写成大量 MonoBehaviour 回调。

* 能通过原生数组与预绑定句柄组织数据。

Unity 官方 Animation C# Jobs 也正是为自定义骨骼动画处理提供这种能力。unity.com

不过这不代表 Per-Bone Job 一定比 Unity 内置 Layer Mixer 更快。它的骨骼遍历、Native 内存、输入流处理和 Job 调度都有代价。

首个实验应该比较硬 AvatarMask 与柔性 WeightedMask 的视觉改善是否值得额外成本。

还发现一个重要细节：Animancer 8.0 该 Job 的 Root Motion 处理采用输入流的层权重，而不是逐骨骼 Mask 的公式。我们未来的 Root Motion Policy 必须单独设计，不能自动认为根运动和所有骨骼使用完全相同的混合规则。

### 五、事件系统：不仅要知道什么时候触发，还要知道为什么触发

下一轮还需要深入：

`Runtime/Core/Events/AnimancerEvent.Dispatcher.cs`

这里存在一些很有价值的边界处理。

我确认了它会维护上一次的归一化播放时间，并处理时间跨越、循环、倒放、事件序列修改及结束事件。

### 场景 D：攻击有效帧刚好被跳过

假设一个攻击动作长 1 秒，命中事件设置在第 0.4 秒。

但由于低帧率，动画更新发生如下变化：

事件时间轴示意

如果只比较动画当前时间是否等于 0.4 秒，事件就可能完全漏掉。

一个合理的解决方案是检测“前一次时间和当前时间之间是否跨过了事件”。

对于循环动画，还需要统计跨过了多少次事件。

设事件发生在归一化时间 ，动画从绝对归一化时间 前进到 。如果我们定义触发区间为 ，那么事件次数可以表示为：

N=\\lfloor b-e\\rfloor-\\lfloor a-e\\rfloor

例如从 0.2 播放到 2.6，事件位于 0.4：

N=\\lfloor2.2\\rfloor-\\lfloor-0.2\\rfloor=3

分别经过 0.4、1.4、2.4。

这是我们独立设计时可以采用的一套明确规则，并非断言 Animancer 在所有端点条件下都使用相同公式。

技术选型收益： 事件不会轻易因为帧率变化而漏触发，而且能够为自动化测试、技能连段和动画重播提供清晰语义。

但这里还有一个更大的设计决定：

攻击命中不能简单等同于普通动画事件。

例如一段攻击动画因为 CrossFade 已经只剩下 10% 权重，但它的时间轴仍在推进。此时攻击事件是否还应该生效？

我们至少需要区分：

* 动画表现事件：脚步声、音效、普通 VFX。

* Gameplay 事件：攻击有效期、取消窗口、碰撞判定。

* 动画时间控制事件：Loop、End、Transition Marker。

我倾向于让动画时间轴提供时间与 Marker 信息，由战斗系统根据当前合法状态决定是否启用命中判定。

这样才不会出现“动画已经被闪避打断，但旧攻击仍然击中敌人”的问题。

### 六、Root Motion 与 IK：两个不能被 CrossFade 替代的问题

### 6.1 Root Motion 的源码观察

Animancer 8.0 的 `RedirectRootMotion` 工具会读取 `Animator.deltaPosition` 和 `deltaRotation`，再把它们应用到指定目标。

其中针对 `CharacterController` 的实现，会使用 `CharacterController.Move()` 接收位移。

源码：

`Runtime/Utilities/Redirect Root Motion/RedirectRootMotionToCharacterController.cs:43–50`

这是一个实用的适配方式，但还不足以直接满足你之前开发的 Sweep + Slide KCC 和 MotionProfile 系统。

考虑一个实际场景：

角色播放突刺动画，期望前进 2 米，但前方 0.6 米处有墙壁。

场景 E：Root Motion 被墙体阻挡

我们应该把系统设计成：

```text
Animation Root Motion
           │
Skill MotionProfile
           │
Other Motion Sources
           ▼
    Motion Composer
           │
           ▼
      KCC Solver
      ├─ Sweep
      ├─ Slide
      ├─ Grounding
      └─ Collision
           │
           ▼
  Actual Movement Result
           │
           ▼
  Animation Correction
  ├─ Stride Warping
  ├─ Foot Lock
  └─ Pose Adjustment
```

这里最重要的数学量是：

\\Delta\\mathbf x_{\\text{error}}
=
\\Delta\\mathbf x_{\\text{desired}}
-
\\Delta\\mathbf x_{\\text{actual}}

但不同来源的位移不应该无条件直接相加。技能位移、动画位移、击退和碰撞响应必须先约定优先级与坐标空间。

技术收益： 无论角色在地面移动、突刺、贴墙攻击还是楼梯移动，动画系统与角色控制器都有明确职责。

### 6.2 IK 应该自研吗？

我当前倾向于先接入 Unity Animation Rigging，而不是一上来自己重写 Two-Bone IK、FABRIK 和全部约束。

Unity Animation Rigging 已经具备由 RigBuilder 组织多个 Animation Job 的机制，并且支持与 PlayableGraph 集成。6.6.0 +1

但有一个必须提前解决的问题：Graph 的所有权和 Job 顺序。

假如我们自己持有角色 PlayableGraph，而 RigBuilder 又希望管理对应动画图，双方必须明确谁创建、谁接入、谁释放。

同时要比较以下两种顺序：

```text
A:
Animation Blend
      ↓
Inertialization
      ↓
IK
      ↓
Output

B:
Animation Blend
      ↓
IK
      ↓
Inertialization
      ↓
Output
```

A 有利于让 IK 在过渡修正后重新约束脚或手的位置；B 可能让惯性化修正破坏刚求出的 IK 约束。

但若 A 的历史姿态采集位置不正确，也可能引入新的姿态跳变。

因此这里不能单凭推理就冻结方案，必须建立楼梯脚锁定、双手握剑、快速转向三个测试场景。

### 七、编辑器源码挖掘：应该怎样改造为现代化工具？

本轮确认了 Animancer 8.0 的预览架构大致如下：

```text
TransitionPreviewWindow
           │
           ▼
TransitionPreviewPlayer
  ├─ FromTransition
  ├─ ToTransition
  ├─ CurrentTime
  ├─ PlaybackSpeed
  └─ Graph.Evaluate()
           │
           ▼
AnimancerPreviewRenderer
  ├─ PreviewRenderUtility
  ├─ Camera
  ├─ Lighting
  └─ Preview Character
```

相关源码：

* `Editor/Previews/TransitionPreviewPlayer.cs`

* `Editor/Previews/AnimancerPreviewRenderer.cs`

* `Editor/Transition Previews/TransitionPreviewWindow.cs`

这其实给了我们一个重要启示：

预览系统应该先于复杂 Graph Editor 建设。

因为动画预览和节点编辑是两个独立问题。

一个好的 Animation Preview 应该支持：

* 拖动动画时间，立刻看到骨骼姿态。

* 显示多动画当前权重。

* 查看 Root Motion 轨迹。

* 对比 CrossFade 与 Inertialization。

* 在模型上显示 IK 目标和脚部接触点。

* 在时间轴显示动画事件与取消窗口。

* 保存固定机位和动作对比场景。

### 技术选型

| 编辑器技术                                | 建议职责                  | 理由                      |
| ------------------------------------ | --------------------- | ----------------------- |
| UI Toolkit                           | 主窗口、Inspector、配置、工具栏  | 样式系统、界面一致性、现代 Editor 支持 |
| PreviewRenderUtility / Preview Scene | 角色和动作预览               | 与正式游戏 Scene 隔离          |
| Graph Toolkit                        | 动画节点图的候选框架            | 有官方图形交互与调试基础            |
| 自定义 Timeline / 曲线 UI                 | MotionProfile、事件、过渡权重 | 专门处理时间轴与曲线的交互需求         |

Unity 6 官方推荐 UI Toolkit 用于复杂 Editor 工具；Graph Toolkit 也已有官方文档，但必须根据插件最低支持的 Unity 6 小版本确认可用性和 API 稳定性。Unity Editor +1

我还建议把预览分成两种模式：

Pose Preview：跳转到某个时间，尽量获得可复现的姿态。

Simulation Preview：真实模拟播放、事件、中断、惯性和物理相关行为。

这两种模式不应该混用。尤其是 Inertialization 需要历史姿态和速度，直接拖动时间轴与顺序播放所得到的状态不一定相同。

### 八、接下来的六轮源码挖掘路线

按当前已经掌握的技术信息，我建议顺序如下。

| 轮次  | 核心研究对象                            | 关键技术选择                              | 直接收益           |
| --- | --------------------------------- | ----------------------------------- | -------------- |
| 05  | Mixer、Parameter、同步机制              | Gradient Band、三角剖分、相位同步             | 八方向 Locomotion |
| 06  | Layer、WeightedMask、Animation Jobs | AvatarMask、柔性骨骼 Mask、Job 顺序         | 边跑边攻击、双手持武器    |
| 07  | Event、TransitionLibrary           | 时间事件语义、from→to 过渡矩阵                 | 连段、取消、技能事件     |
| 08  | Root Motion、时间控制                  | KCC 权威、Motion 组合、手动 Evaluate        | 突刺、闪避、碰撞协调     |
| 09  | Preview、Inspector、Graph Editor    | UI Toolkit、Graph Toolkit、独立 Preview | 商业级编辑器         |
| 10  | 全局性能与工程化                          | 图缓存、Job、资源生命周期、UPM                  | 稳定、可测试、可交付     |

下一轮的重点不只是挖出代码结构，还应该在每项技术评审中统一回答六个问题：它解决什么真实问题、Animancer 怎么做、还存在哪些可改进空间、我们的候选技术是什么、各自有什么收益与风险、如何实验验证。

### 建议的独立插件模块结构

```text

Animation.Runtime/
├── Core/
│   ├── GraphOwner
│   ├── AnimationClock
│   └── PlaybackInstance
│
├── Mixing/
│   ├── IBlendWeightSolver
│   ├── LinearBlend1D
│   ├── CartesianBlend2D
│   ├── DirectionalBlend2D
│   ├── TriangulatedBlend2D
│   └── PhaseSynchronization
│
├── Layers/
│   ├── LayerStack
│   ├── BoneMaskAsset
│   └── PerBoneBlendJob
│
├── Pose/
│   ├── PoseHistory
│   ├── Inertializer
│   └── RiggingBridge
│
├── Events/
│   ├── EventTrack
│   ├── EventDispatcher
│   └── EventPolicy
│
└── Motion/
    ├── RootMotionSource
    ├── MovementIntent
    └── CharacterMotionAdapter

Animation.Editor/
├── Preview/
├── BlendSpace/
├── BoneMask/
├── Timeline/
├── Graph/
└── Diagnostics/
```

这是候选职责结构，不意味着现在需要为每个类建立单独程序集，也不意味着必须把全部模块一次性开发完成。

### 九、下一轮多智能体应该讨论什么？

我建议下一轮只启动四个专业角色围绕 ADR-019：2D BlendSpace 的数学模型与运行时实现 进行争论。

动画算法工程师

独立提出 Cartesian、Directional、Triangulation、RBF 的数学模型和适用运动类型。

Runtime 工程师

评估参数更新、缓存、数值稳定性、Graph 连接及状态生命周期。

动画技术美术工程师

建立八方向、低速转向、动作缺失、脚步相位等视觉验收案例。

性能与 QA 工程师

设计同数据集、同角色数的测量方法，并寻找重复样本、零向量、退化三角形等反例。

随后产出四项可以落实到代码的成果：数学规格、参数与数据模型、Unity Animation Lab 实验场景、最终 ADR 决议。不要让不同 Agent 在没有统一数据和验证标准的情况下各写一个实现，然后由主智能体凭印象挑选。

### 十、完整报告已整理

Animancer Pro 8.0 · 第四轮源码挖掘与技术选型

Markdown · 源码定位、数学模型、方案优劣、6 轮研究路线、10 项实验、模块结构

下载第四轮完整技术报告

这一轮的核心结论是：动画插件的先进性，不能只用“过渡是否丝滑”衡量。

一套真正优秀的 3D 动画系统还需要保证移动方向、步态相位、骨骼分层、姿态修正、Root Motion、碰撞、IK 和动画事件在同一时间体系下协同工作。

下一轮应当正式深入 Mixer + Synchronization。先解决“角色向哪个方向、以什么速度移动时，应该如何混合，以及双脚为什么不会乱”，再把 Inertialization、Mask 和 IK 逐步叠加进去。

这样研究，每一轮都能沉淀成我们自己的数学模型、软件模块、可视化工具和自动化测试，而不是再次陷入针对单个现象不断修补的开发方式。

	Q：
	Animancer或者这类工具能否很好的搭建动画分层，例如蓄力的同时向前走跑，松开时无法移动此时整体身体完全按蓄力攻击播放  
还有步态和脚相位问题，例如左脚落地并进入idle，我希望采用左脚稍息的idle，右脚落地则取idle镜像。  
同理还有walk-end-idle，左脚落地就用左脚支撑右脚前放缓存【如果描述不过合理请指出，总之要调整步态脚步问题】  
还有跑速与角色步调问题，之前做过步调匹配，不过我完全看不出来角色是否是在跑步过程滑步了。就是跑步动画与跑步产生的位移不匹配的问题

还有就是闪白动画（硬过渡）和原地转向和pivot问题

Walk与run的播放速度与位移速度，以及以上两个速度在walk与run的比例问题，还有就是sprin与run状态的设计问题（此处似乎不是纯工具问题，不过可以提到工具该提供怎样的帮助而不是越界干扰状态机和属性设计）

在之前的拆解和深挖源码到基础上适当的单开一篇这样的讲解，之后继续按照规划大纲进行

	A：
	思考了 13m 56s

### Animancer Pro 8.0 专题研究 01

### 从蓄力移动到脚步相位：构建自然、可控的 3D 角色 Locomotion

源码研究补充篇 · 动画分层 / 步态同步 / 起停衔接 / 速度匹配 / Pivot / Turn in Place

你列举的这些问题非常有价值，因为它们已经不属于简单的“播放动画、设置 CrossFade”，而是进入了\*\*高级角色运动动画系统（Advanced Character Locomotion）\*\*的核心。

先回答最关键的问题：

Animancer Pro 8.0 能很好地完成蓄力与移动的分层、全身动作接管、基础 Walk/Run 混合和动画时间同步，但它不会自动解决脚步落地选择、Walk→Stop→Idle、滑步消除、急转 Pivot 和真实步态相位匹配。

这些能力需要在动画播放器上面构建更专业的 Locomotion 系统。值得注意的是，Animancer 官方也明确区分普通 Mixer 的归一化时间同步与真正的 Foot Phase Synchronization。kybernetik.com.au +1

为了避免继续陷入“一发现动作不自然就增加一个特殊判断”，我建议将你的全部问题归纳成五个相互关联、但不能混为一谈的技术层次：

自然角色运动的五层模型

Gameplay Intent

蓄力 / 释放 / 闪避 / 允许移动 / 奔跑意图

Locomotion Selection

Idle / Start / Walk / Run / Sprint / Stop / Pivot

Animation Composition

BlendSpace · CrossFade · Layer · Mask · Phase

Motion Coordination

移动速度 · Root Motion · KCC · 步长匹配

Pose Correction

Foot Lock · IK · Stride Warping · Orientation Warping

这五层不是五个固定的 `MonoBehaviour`，而是五组应当独立定义契约的职责。

### 一、蓄力时能移动，释放时完全由攻击接管身体

这是比较典型的 Dynamic Layering（动态动画分层）+ Full-Body Override（全身覆盖） 场景。

![『テイルズ オブ アライズ』体験版の評価とプレイレビュー！ - ゲームウィズ](https://images.openai.com/static-rsc-4/PipxDGzSQ0eSyR1X_B_eTj6TjX9k8YGkoWN6HF300ffNbfTHyPzaheLa81BeVzU-RvLmn8oetb_euN4s28tLverJuZmTpLbQg-RJLsbmTokmiNseL4u215Txhjt0HETAfQQEOZYwMBKQ_bH0Ek3RgkGxdzMdrmVFLrZnLYniW_3UhKqSLbwd2f61Geqi5BU3?purpose=fullsize)

阶段 A：移动中蓄力

下半身跑步，上半身维持蓄力姿态。

![Morbid Metal Demo on Steam](https://images.openai.com/static-rsc-4/XoFWHOoSIHbOLeiTU1tbu9xyJChEJJtD8ZthuciHZHxT4aID1Z4I2ZV6JOWUxGhvBC_O9eRpAiCFiHk46VRgFRwNEI9kkhw-HzBszdkck6fwGBoimbA58euh0e7U-B_7VOidXvO0AYYaBh_u_AnvUv-yy_m3_JGsdV1clgrAyBxkCN44torgKqxKCQN6KHHW?purpose=fullsize)

阶段 B：释放重攻击

攻击动画接管骨盆、腿部、躯干和手臂。

以上是场景概念参考，不代表 Animancer 官方效果或实际测试截图。

### 1.1 Animancer 8.0 本身能不能做到？

能，而且这次在你上传的 Package 里，找到了非常直接的实例。

`Samples~/04 Layers/02 Dynamic Layers/LayeredAnimationManager.cs`

它通过两个 `AnimancerLayer` 管理基础动作和 Action。需要让动作控制全身时，会将 Action 对应的动画状态在 Base Layer 上另行播放，并对齐两者的播放时间。

关键源码位置：

* `LayeredAnimationManager.cs:39–46`：建立基础层和 Action 层，并设置 AvatarMask。

* `LayeredAnimationManager.cs:50–81`：根据条件决定 Action 是否控制全身。

* `LayeredAnimationManager.cs:85–88`：结束 Action Layer 的影响。

官方还有对应的 [Dynamic Layers 示例](https://kybernetik.com.au/animancer/docs/samples/layers/dynamic/?utm_source=chatgpt.com)。04-02 Dynamic Layers

也就是说，动态从局部动画转为全身动画，不需要发明全新的动画引擎。

### 1.2 你的蓄力系统应该怎样设计？

我建议你不要简单地将 `ActionLayer.Weight` 从 1 调成 0，然后在基础层直接播放攻击。

更好的思路是明确区分三个动作阶段：

| 阶段             | 下半身        | 上半身       | 移动权限    |
| -------------- | ---------- | --------- | ------- |
| Charge Enter   | Locomotion | 蓄力进入动画    | 根据战斗规则  |
| Charge Hold    | Walk/Run   | 蓄力循环/持续姿态 | 允许移动    |
| Charge Release | 攻击全身动画     | 攻击全身动画    | 由战斗系统限制 |

注意，释放重攻击时，不允许继续接受移动输入，与角色实际速度必须瞬间归零不是一回事。

玩家不能再控制方向，不代表已有速度、重力、碰撞响应或攻击自带位移全部消失。

对于 ARPG，我会倾向于让战斗系统决定移动权限，而 KCC 决定如何处理已有速度。

### 1.3 动态骨骼覆盖应该怎样变化？

蓄力期间：

P_{\\text{final}}=
\\operatorname{LayerBlend}
(P_{\\text{Locomotion}},P_{\\text{Charge}},M)

其中 是骨骼 Mask。

可以为不同骨骼设置不同权重：

| 骨骼区域 | 蓄力期间 | 释放攻击 |
| ---- | ---- | ---- |
| 双腿   | 0%   | 100% |
| 骨盆   | 0%   | 100% |
| 腰部   | 25%  | 100% |
| 上脊柱  | 80%  | 100% |
| 双臂   | 100% | 100% |

这里的百分比表示 Action 对对应骨骼的影响程度，而非播放进度。

我们的目标是：

释放时让下半身逐步从 Locomotion 转为 Attack，但上半身尽量继承已有蓄力姿态，不发生突然跳变。

这可以通过动态 Weighted Mask 或全身动作播放实例的协调来实现。

Animancer Pro 8.0 的 `WeightedMaskLayers` 已支持逐骨骼权重及权重组渐变，但官方文档说明它当前只支持 Override，不支持 Additive。kybernetik.com.au +1

### 1.4 对我们独立插件的选型建议

优先支持两种模式：

方案 A：双层接管

* Base Layer 从 Locomotion CrossFade 到 FullBody Attack。

* Upper Layer 保留 Charge/Release 上半身动作。

* 随着 Base 进入攻击姿态，逐步降低 Upper 的覆盖权重。

* 需要保证 Base 与 Upper 使用一致或兼容的攻击动画时间。

优点是能复用 Unity `AnimationLayerMixerPlayable`，实现相对简单。

方案 B：骨骼 Mask 渐变

* 同一个 Action 姿态从上半身覆盖逐步扩展至全身。

* 在过渡期间对骨盆、双腿分别调节权重。

* 不必仅靠一个统一的 Layer Weight 控制全身。

优点是表达能力更强，特别适合你这种复杂攻击前摇、蓄力、取消窗口和全身释放场景。

我的倾向是 A 作为默认实现，B 作为高级 Authoring 能力。

这也为后续与 Inertialization 结合创造条件：当 Charge → Release 姿态差距较大时，可以单独比较 CrossFade 和惯性姿态修正。

### 二、脚步相位：为什么 Walk、Run 和 Idle 经常衔接得不自然？

这部分我认为值得作为我们自己动画插件的一个独立高级模块：Gait Phase & Foot Contact System。

因为你描述的需求，比“两个动画归一化播放时间相同”更进一步。

### 2.1 先纠正一个容易混淆的概念

你说：

> 左脚落地并进入 Idle，就选择左脚稍息的 Idle；右脚落地则镜像。

这个方向合理，但要把三个不同概念分开：

* 触地（Contact）：脚刚刚接触地面。

* 支撑（Stance/Plant）：脚已经承受身体重量，通常应该相对地面保持稳定。

* 摆动（Swing）：脚离地，向下一次落脚位置移动。

另外，左脚在前不意味着左脚一定正在承担主要体重。走路时存在重心转移和双脚同时接地的阶段。

所以我会把你提出的规则修改成：

角色停止时，根据当前步态相位、足部接触状态、预期停止位置与剩余运动距离，选择合适的 Stop 动画，再衔接姿态兼容的 Idle 变体。

这比“最后哪只脚落地就播放哪种 Idle”更准确。

### 2.2 一次完整步行周期是什么样的？

![04. Animating a walk cycle – CAVE Academy](https://images.openai.com/static-rsc-4/eea-fjFYFs1_y5KzWXH34J8NdppWHw1A7unRZQj1qXxgKfVgHUNSNpoG9DLszL8u-knhQ19QJVEYNi8aK4x1T2tSlRhkrHfoMp8K-EAGLI8ZS1O8maEGjjqrpbduz_WtGIhsSM6pgpj-wZ9sZtFXyOwiGOKsjEQQ4Yhdk97ykR6uGsTL9u6zn7_ITi5U_MbM?purpose=fullsize)

行走循环的关键姿态参考：Contact（触地）、Down（承重下降）、Passing（另一只脚经过）、Up（抬升）。图源：CAVE Academy。

一个常见的步行循环包含左右两侧交替的触地、支撑和摆动。

但每只脚实际的接地时间比例，并不一定严格占半个循环。跑步甚至存在双脚同时腾空的阶段。

我们可以定义一个周期相位：

\\phi=\\operatorname{frac}\\left(\\frac{t}{T}+\\phi_0\\right)

其中：

* ：动画播放时间。

* ：完整步态周期的时长。

* ：动画样本的相位偏移。

* ：0 到 1 的循环相位。

为了让这个相位有实际意义，我们应该在动画资产上标记足部接触点，而不是假设所有动画的第 0 帧都对应左脚落地。

示例：步态相位轨道

仅用于理解足部接触轨道。实际左右脚支撑区间必须根据每段动画标定，不能统一写死为 0.0 和 0.5。

### 2.3 Animancer 8.0 源码实际做到了哪一步？

这里需要明确区分两种同步技术。

第一种：Normalized Time Synchronization

这是 Animancer 已经实现的能力。

我检查了：

`Runtime/Mixer States/ManualMixerState.cs:1120–1233`

它的 `ApplySynchronizeChildren()` 会：

* 根据子动画权重计算加权归一化时间。

* 考虑各动画的长度与播放速度。

* 得到一个共同的目标归一化时间。

* 修改各个子 Playable 的实际速度，使它们在下一次更新后趋于相同的归一化时间。

注意，源码使用了内部 Playable 的 `SetSpeed`，并不简单地覆盖开发者配置的 `AnimancerState.Speed`。

这是一个很有价值的设计。

例如 Walk 长 1.2 秒、Run 长 0.7 秒，如果二者都按播放倍率 1 运行，就无法始终维持相同的归一化周期位置。Animancer 会调整参与同步的子动画实际速度。

其核心收益是：当两个动作已经在动画制作阶段对齐左右脚关键帧后，混合时可以保持一致的步态节奏。 官方文档也明确提醒，Idle 通常不应该加入这种同步组，因为它没有对应的循环步态相位。kybernetik.com.au

第二种：Foot Phase Synchronization

这是我们想进一步开发的能力。

它不能只看：

t_{\\text{Walk}}/T_{\\text{Walk}}
=
t_{\\text{Run}}/T_{\\text{Run}}

因为两个动画的左脚接地时刻可能不一样。

假设：

* Walk 的左脚着地在 0.10。

* Run 的左脚着地在 0.25。

即使两个动画的 `NormalizedTime` 都是 0.20，实际足部运动阶段也不一致。

因此需要将原始时间映射到语义化步态相位。

例如每个 Clip 都配置：

```text
Walk
├── LeftContact       0.10
├── LeftToeOff        0.42
├── RightContact      0.60
└── RightToeOff       0.91

Run
├── LeftContact       0.25
├── LeftToeOff        0.39
├── RightContact      0.75
└── RightToeOff       0.89
```

这些是为了演示数据模型而设定的时间，不是实际动画的测量值。

然后根据共同相位，将各自的动画时间重映射到正确位置。

数学上可以表达为：

\\tau_i=F_i^{-1}(\\phi)

其中 是 Clip 的原始归一化时间到语义步态相位的映射。

为了保证时间连续前进，映射需要保持单调，尤其要处理循环边界。

这比单纯修改动画播放速度难，但也更适合你追求的自然 Locomotion。

### 三、Walk → Stop → Idle：怎样解决你说的左右脚选择？

我建议把这个设计叫做 Foot-Aware Stop Selection（足部感知的停止动作选择）。

不要把它理解为多做两个 Idle 就完事。

真正需要解决的有三个问题：

* 停止请求到来时，角色正处于哪一步？

* 角色什么时候实际停下来，以及哪只脚适合完成最后一步？

* 停止动画结束时，怎样衔接姿态兼容的 Idle？

### 3.1 推荐的停止动作结构

Stop 选择与 Idle 衔接

Walk / Run / Sprint 循环

收到停止意图

当前速度、减速度、脚步相位、地面接触

Stop_L

左脚为最终主要支撑脚

Stop_R

右脚为最终主要支撑脚

Idle_L

与 Stop_L 终点姿态匹配

Idle_R

与 Stop_R 终点姿态匹配

这里的 `L` 和 `R` 应该统一定义为最终支撑脚，而不是一会儿代表前脚，一会儿代表刚触地的脚。

例如 `Stop_L` 结束时角色左脚支撑、右脚在前，那么 `Idle_L` 也应该从相同或十分接近的姿态开始。

如果你的 Idle 是左右完全对称的站姿，则可以只用一种 Idle；如果是有明显重心偏移的稍息姿势，左右变体就很有价值。

### 3.2 停止动画应该立即播放吗？

不一定。

假设角色右脚正在向前摆动，玩家突然松开移动键。

如果你立即播放一个要求右脚已经落地的 Stop 动画，脚掌可能直接被拉到地面，产生明显滑动。

更合适的策略是：

* 低速：可以快速过渡到停止姿态。

* 正常行走：结合当前步态和接下来可达的触地点选择停止动作。

* 高速奔跑：可能需要一个明显的减速、跨步或制动动作。

* 紧急硬停止：优先保证操作响应，容许更强的姿态修正。

对于可预测的运动，可以估计停止距离：

d_{\\text{stop}}\\approx\\frac{v^2}{2a}

其中 为当前速度、 为减速度大小，假定减速度恒定。

假设速度 4 m/s，减速度 8 m/s²：

d_{\\text{stop}}=1\\text{ m}

这意味着人物需要约 1 米的距离才能平滑停下。

如果游戏要求角色立刻停止，动画系统就必须使用另一套匹配方案，而不能强行播放原本为 1 米制动距离制作的停止动画。

### 3.3 是否能只制作一个 Stop，再镜像？

对于对称的人形角色，可以优先尝试。

Unity 的 Humanoid 动画导入与 Animator 状态系统支持左右镜像。但如果你的插件直接使用 Playables，就不能假定 `AnimationClipPlayable` 自带一个通用的运行时镜像开关。Manual: Additional Blend Tree Options +1

我们有三种候选路线：

| 技术方案             | 好处             | 限制                          |
| ---------------- | -------------- | --------------------------- |
| 两套独立 Stop/Idle   | 动画作者控制精确       | 动作资源数量增加                    |
| Humanoid 镜像导入/烘焙 | 复用已有动作，容易验证    | 对 Humanoid 有依赖              |
| 自定义骨骼镜像处理        | 可运行时切换，适配更复杂骨架 | 左右骨骼映射、武器、Root Motion 处理更复杂 |

我建议首版支持两个显式动画变体，并提供镜像烘焙工具。

不要通过直接设置角色 `Transform.localScale.x = -1` 来替代真正的 3D 骨骼镜像。 这可能影响坐标系、武器朝向、碰撞与渲染。

### 3.4 不要在 Idle 切换时忘记 Foot Lock

即使 Stop_L 和 Idle_L 姿态接近，CrossFade 仍可能让已经种在地面上的脚轻微移动。

因此应该记录脚的世界空间接地点，过渡期间使用 IK 或骨骼修正尽量保持它稳定。

这也意味着 `Stop → Idle` 的成功标准不只是“看着没抽搐”，还应该是：

支撑脚保持稳定、重心转移合理、最终姿态匹配、移动速度按预期收敛。

### 四、跑步速度与动画步调：怎样真正检测和解决滑步？

这可能是你提出的所有问题里，最值得优先做可视化工具的一项。

因为你说以前已经做过步调匹配，却分辨不清角色到底有没有滑步。

这种情况下不应该继续凭感觉调系数，而是建立可测量的 Foot Sliding Diagnostics。

### 4.1 首先分清三个速度

| 量   | 含义               | 由谁提供                      |
| --- | ---------------- | ------------------------- |
|     | 玩家或 AI 希望角色移动多快  | Gameplay / Movement       |
|     | KCC 实际算出的移动速度    | Character Controller      |
|     | 动画当前步态所隐含的自然移动速度 | Animation / Clip Metadata |

比如：

* 角色实际速度：4 m/s。

* 跑步动画自然速度：3 m/s。

* 动画仍以正常倍率播放。

此时脚掌在地面支撑阶段，通常会以错误的速度相对地面移动，表现为滑步。

### 4.2 动画速度和位移速度到底如何匹配？

假设跑步动画每循环一次：

* 位移长度 米。

* 原始循环时长 秒。

动画原始的自然运动速度：

v_{\\text{anim}}=\\frac{D}{T}=3\\text{ m/s}

如果播放倍率为 ：

\\boxed{v_{\\text{anim}}(r)=r\\frac{D}{T}}

想匹配 4.2 m/s 的角色速度，在不改变步长的简化模型下：

r=\\frac{4.2}{3}=1.4

也就是把跑步动画调整到 1.4 倍速。

交互实验：速度与步调匹配

教学模型

KCC 实际速度

4.2 m/s

动画播放倍率

1.00×

动画自然速度

### 3.00 m/s

速度差值

### 1.20 m/s

角色移动比动画步调更快，存在脚掌被向前拖动的风险。

 按速度自动匹配播放倍率假设动画步长固定、支撑脚局部速度与根运动速度对应。真实滑步还受到方向、步态相位、动画重定向、IK、旋转和混合的影响。

### 4.3 为什么不能只靠提高播放速度？

因为播放倍率和步长是不同变量。

例如角色速度从 3 m/s 增加到 6 m/s：

* 如果只把动画播放速度翻倍，脚步频率也会翻倍。

* 角色可能变得像高速小碎步。

* 但现实中更自然的加速，通常既包括步频提高，也包括步长增加，具体比例取决于步态。

因此更完整的模型是：

\\boxed{v\\approx f_{\\text{cycle}}\\cdot L_{\\text{cycle}}}

其中：

* ：每秒完整左右步态循环次数。

* ：每个循环对应的位移距离。

这揭示了两项不同技术：

Cadence Matching（步频匹配）：调整动画时间和播放速度。

Stride Warping（步长修正）：调整腿部姿态和落脚距离，以适应当前角色速度。

UE 的 Stride Warping 正是通过调整相关骨骼与足部目标，改变动作的实际步距。Epic Developer Community

我建议我们的插件同时提供这两种能力，但分阶段开发：先保证步频正确，再引入有约束的步长修正。

### 4.4 Walk 和 Run 同时混合时，播放速度怎么计算？

这是比单个 Run Clip 更深一层的问题。

假设：

| 动画   | 自然速度    | 循环时长  |
| ---- | ------- | ----- |
| Walk | 1.6 m/s | 1.2 s |
| Run  | 3.8 m/s | 0.7 s |

角色实际速度为 2.7 m/s，线性混合权重可以是：

w_W=0.5,\\quad w_R=0.5

但绝对不能因为两个动画各占 50%，就让两个动画都固定按 1 倍速播放，然后认为一定不会滑步。

首先应该保证 Walk 和 Run 的步态相位一致。

其次，要定义共同的步态循环频率 。

两个动画的实际播放倍率可以表示为：

r_W=cT_W,\\qquad r_R=cT_R

这样它们在单位时间内推进相同的完整步态周期比例。

假设通过标定得到当前混合姿态的有效步长 ，可以把：

c\\approx\\frac{v_{\\text{actual}}}{L_{\\text{blend}}}

作为一种候选步频计算方式。

但注意，这只是数学模型。真实 BlendSpace 形成的足部轨迹与根运动并不保证等于各 Clip 位移的简单加权平均。我们需要通过实验标定 与速度之间的关系。

Animancer 8.0 解决了不同子动画归一化时间同步的问题，但并没有自动知道你的 KCC 实际移动速度应该对应什么步长。

这正是我们可以在它的基础理念上进一步完善的地方。

### 4.5 怎样在 Unity 中看出滑步？

不要只看人物整体运动。

你需要看支撑脚相对于地面的移动。

建议的 Foot Sliding Debugger

应让支撑脚在世界空间留下一条轨迹，直接观察它是否在地面上滑动。

具体建议开发以下调试功能：

* 在角色脚底绘制左、右脚世界空间接地点。

* 支撑阶段使用绿色，摆动阶段使用灰色，异常滑动显示橙红色。

* 绘制脚掌最近 0.5 秒的世界空间轨迹。

* 同时显示 KCC 速度、动画自然速度、播放倍率、步态相位。

* 支持正交侧视、固定相机、网格地面、0.25× 慢放和逐帧观察。

可以定义滑动指标：

E_{\\text{slide}}
=
\\int_{t_0}^{t_1}
\\chi_{\\text{contact}}(t)
\\left\\|
\\mathbf v_{\\text{foot,world}}^{XZ}(t)
\\right\\|dt

其中 表示当前脚是否处于需要保持稳定的支撑阶段。

这个积分的单位是米，直观上可以理解为一个支撑阶段中，脚掌在地面上累计滑动了多少距离。

相比“看起来好像不滑了”，它可以让我们明确比较：

* 原始动画。

* 步频匹配。

* 步频 + 相位同步。

* 步频 + Stride Warping。

* 再加入 Foot Lock/IK 的结果。

这组工具的价值甚至可能高于首版实现一个复杂的 Motion Matching 系统。

### 五、Run 和 Sprint 应该是两个状态吗？

这是一个典型的 Gameplay 与 Animation 系统边界问题。

我的建议是：

Animation 系统把 Walk、Run、Sprint 看成可选择的运动步态（Gait）；Gameplay 决定当前允许哪种步态，以及希望角色实际达到什么速度。

二者既相关，又不等价。

例如：

| 运动形式      | 示例速度（仅供讨论） | 动画表现        |
| --------- | ---------- | ----------- |
| Walk      | 1.5 m/s    | 正常步行        |
| Run / Jog | 3.5 m/s    | 慢跑、普通奔跑     |
| Sprint    | 6.5 m/s    | 冲刺跑、更大前倾和摆臂 |

这里的数字不是固定游戏标准。不同角色、武器、游戏节奏都可能有不同数值。

### 5.1 为什么不建议只做一个 Walk/Run BlendSpace？

因为 Run → Sprint 可能不仅是速度变化，还是步态类型的变化。

例如 Sprint 可能具有：

* 更明显的躯干前倾。

* 更大的上下摆动和腾空幅度。

* 不同的摆臂方式。

* 更宽的转弯半径。

* 特别的起跑、刹车和急转动画。

如果全部通过对 Run 动画提高倍率实现，角色可能呈现不自然的高频小碎步。

### 5.2 我建议怎样组织？

Gameplay Movement Policy

想 Sprint 吗？体力允许吗？攻击中可以 Sprint 吗？

Gait Selection

Walk / Run / Sprint 目标模式与实际速度

Walk Set

不同动画样本

Run Set

不同动画样本

Sprint Set

不同动画样本

Blend + Phase Sync + Speed Matching

不需要强制把这三个 Gait 都做成独立 Gameplay FSM 状态。比如你可以让 Gameplay 的 Locomotion 状态一直存在，而 `Gait` 是内部参数；也可以由现有状态机明确管理 Sprint。

动画插件只需要兼容这两种组织方式。

### 5.3 还有一个更深的问题

速度并不能唯一决定应该播放哪个步态。

例如速度都是 3 m/s：

* 角色可能正在从 Run 减速。

* 角色可能正在从 Walk 加速。

* 角色可能准备进入 Sprint。

* 角色可能正在倒退移动。

* 角色可能受到减速效果。

所以我建议高级 Locomotion Selector 至少能够考虑：

\\text{GaitSelection}
=
F(v,a,\\text{Intent},\\text{CurrentGait},\\text{FacingMode})

这里的 是实际加速度。

例如同样是 3 m/s，加速时可以选择偏跑步的姿态，减速时则可能开始播放制动过渡。

技术收益是将动画表现与运动趋势联系起来，而不是只用一个 Speed 参数驱动所有动作。

### 六、原地转向、Pivot 和 Strafe：三个必须区分的系统

这三种动作在视觉上都包含方向变化，但运动逻辑完全不同。

![Kai Locomotion System Download - Asset Unreal](https://images.openai.com/static-rsc-4/qL8cleKi6_nqRo7Ym9x1ErV_kDXoOeJRa88h4iUthNgxXedVtDFe07jD1ymarru-Rfq00FsLKMb5EhCrh8oSlFgh2cYHZFkFiJhkWoS0lrNNJx_OA6cuFKrGr7Xn4JuS7_Ox3CrvlJHTfopDS2mAtIX9hVayjQVoAtRZF17x4toj1eTkb0WH6x80YlGEeEn8?purpose=fullsize)

Turn in Place — 原地转向

角色位置基本不变，但需要改变朝向。重点是脚步换位、骨盆转动和避免脚底原地打滑。

![Distance Matching Locomotion : Giving it a shot! - Page 13 - Character & Animation - Epic Developer Community Forums](https://images.openai.com/static-rsc-4/HifIE1qSmSCKOmFcVCzCBqysq4a8BWomzirSfrXVVqcRX2eKt96JXaraTvMBQ2YuBNEPDB4hftaG0OD6HX7fcDm1C1em0gPzBsSaoDMdCi6rTVIwRawP3jox19IzWRUcj9d2RfrqBwJQwBMqfMtgnA5Ysos5iZeRV4bHqhLCEqoDUeMcDHWpsm456yt_yFB_?purpose=fullsize)

Pivot — 运动中急转

角色正在奔跑，突然需要向相反方向移动。通常需要制动、重心转移、蹬地，然后重新加速。

![Female Movement Rifle Additional in Animations - UE Marketplace](https://images.openai.com/static-rsc-4/1ovl6DiHQc2weRd9Xbp1ssGEFCpaYYP2JfRB0ILbEv26F0IMOweSR9JPTVPggZR2h885_D_IF2BDi1fB5TizDxAh0gsbkvujBBm0z5eWZS3MiB9QsPcGSqxgsmtTUzDaFlmDRJqjUCqJF9FZ4zVVpbt_DbJR5HqUThhuV0Sxga3IzIB7w2glWjzkS6C1yXpY?purpose=fullsize)

Strafe — 面向与移动方向分离

角色面向敌人，同时向左、右或后方移动。它不一定要执行 Pivot，也不一定要改变面朝方向。

### 6.1 Turn in Place 应该怎么做？

当角色平移速度很低，但希望改变朝向时：

|\\mathbf v| \\approx 0

此时可根据朝向差判断是否选择转身动画：

\\Delta\\psi
=
\\operatorname{atan2}
\\left(
\\sin(\\psi_{\\text{target}}-\\psi_{\\text{current}}),
\\cos(\\psi_{\\text{target}}-\\psi_{\\text{current}})
\\right)

这个表达式能把角度误差约束在 到 的范围内，避免简单相减时跨越 360° 边界的问题。

我们可以设计以下几种方案：

| 方案                         | 优点                  | 局限                        |
| -------------------------- | ------------------- | ------------------------- |
| 直接旋转角色 Transform           | 响应最快、实现简单           | 脚掌容易在原地旋转滑动               |
| Turn 90/180 动画             | 转身姿态和重心更自然          | 需要动作资源与转向时长管理             |
| Root Yaw Offset            | 可以延迟下半身转向，保持上半身瞄准方向 | 需要积累角度、释放规则和恢复机制          |
| Turn Animation + Foot Lock | 可显著改善脚部观感           | 需要精确协调 Root Motion 与足部 IK |

我的倾向是：小角度优先使用有限姿态偏移，大角度使用专门的 Turn 动画。

但是不是所有角色都应该采用同样策略。快节奏 ARPG 可能更强调即时转向，偏写实的第三人称游戏则可能愿意牺牲一些响应速度以保持自然姿态。

### 6.2 Pivot 比原地转向复杂在哪里？

假设玩家正在以 5 m/s 向前奔跑，突然按下后退键。

场景：高速奔跑 → 180° 急转

图为概念性运动阶段示意，不是物理轨迹。实际游戏中可能选择不完全停止的连续转向。

如果我们立即把角色旋转 180°，再保持原有跑步动画循环，就会出现：

* 脚还在做向前跑的动作，角色已经朝反方向运动。

* 根骨与实际移动方向突然不一致。

* 支撑脚滑动。

* 重心和加速度明显不合理。

Pivot 应该考虑：

\\text{PivotSelection}
=
F(v,\\Delta\\psi,a,\\text{GaitPhase},\\text{FacingMode})

其中还要区分角色锁定敌人与自由移动两种朝向模式。

例如角色锁定敌人时，突然从向前 Strafe 改为向后 Strafe，可能更适合切换前后移动动画，而不是让角色整个人掉头。

### 6.3 技术选型建议

我建议先实现：

* Turn in Place：45° / 90° / 180° 的动作选择与角度适配。

* Pivot：90° / 180° 左右转向的动作选择与制动阶段。

* Foot Lock：在支持腿保持落地时使用 IK。

* Orientation Warping：作为后续扩展，而不是立即替代专门动作。

对于自由奔跑与锁定目标 Strafe，需要明确两套不同的方向输入定义。

另外，动画转向角度和 KCC/角色真实朝向必须保持统一权威，不能动画改一次角度，角色控制器又独立改一次，造成重复旋转。

### 七、闪白、硬过渡与闪避：这些需要区别对待

你提到的“闪白动画（硬过渡）”，我把它分别按两种技术含义讨论。

### 7.1 闪白是一种视觉反馈

如果指角色受到攻击时突然变白、发光或者闪一下，这一般属于材质或渲染特效，而不是骨骼动画融合算法。

比如：

```text
受到攻击
   ├── Gameplay：生命值变化 / 受击状态
   ├── Animation：受击姿态 / Hit Reaction
   ├── VFX：角色材质闪白
   ├── Camera：镜头震动
   └── Time：HitStop
```

动画工具应该提供同步 Marker 或效果轨道，让这些系统可以对齐时间。

但它不需要自己管理角色受伤后的伤害结算，也不需要把 Shader 闪白实现成一个 Animation Layer。

### 7.2 硬过渡（Hard Cut）并不一定是坏设计

以前我们讨论如何减少姿态突变，但这里必须补充：

动作游戏有时就是故意使用瞬间切换。

例如：

* 角色被强制击飞。

* 闪现或瞬移。

* 非常强调打击瞬间的受击动画。

* 某些闪避、弹反和处决动作。

* 经过闪白、残影、HitStop 等效果遮蔽的姿态切换。

可以将动画过渡分成：

| 模式                       | 动作变化        | 主要用途                |
| ------------------------ | ----------- | ------------------- |
| Hard Cut                 | 立即替换姿态      | 瞬移、强制动作、风格化反馈       |
| CrossFade                | 同时混合旧新姿态    | 常规动作连接              |
| Inertialization          | 目标姿态加历史运动修正 | 高频打断、自然运动连续性        |
| Phase-Matched Transition | 根据运动相位选择入口  | 步态、Start/Stop、Pivot |

这里最重要的是：选择哪一种方法应该由动作资源的配置决定，而不是写死成“所有动画必须平滑过渡”。

如果你所说的其实是“闪避动画”，那又是另一种情况：闪避可以采用短过渡甚至硬切，但位移执行、无敌帧、碰撞和打断权限仍应由战斗与运动系统负责。

### 八、这意味着我们的动画插件需要增加什么模块？

我建议不要把这些逻辑全部写进基础 `AnimationPlayer`。

否则未来插件会变得像一个绑定你个人 ARPG 框架的巨型角色控制器。

更合适的结构是：

建议的代码模块职责图

额外的 Authoring 与 Diagnostics 工具可以观察各阶段，但不应替代 Gameplay 和 KCC 对实际移动的控制。

对于基础数据接口，可以先有这样一个独立设计：

```csharp

public enum GaitId
{
    Idle,
    Walk,
    Run,
    Sprint
}

public enum SupportFoot
{
    Unknown,
    Left,
    Right,
    Both
}

// 由运动系统和步态分析模块提供观测数据。
public struct LocomotionObservation
{
    public Vector3 ActualLocalVelocity;
    public float ActualTurnRate;
    public float GaitPhase;
    public SupportFoot Support;
}

// 动画播放系统不决定玩家能不能 Sprint。
public interface ILocomotionAnimationPresenter
{
    void SetLocomotion(
        LocomotionObservation observation,
        GaitId selectedGait);

    void PlayFullBodyAction(
        AnimationClip clip,
        float fadeDuration);
}
```

这是我们的原创 API 概念草案，不是 Animancer 的源码。正式实现还需要处理 AnimationClock、无效相位、动作中断、资源句柄和分层配置等问题。

其中最重要的一点是，`GaitPhase` 与 `SupportFoot` 应该允许“数据不可用”。如果某段动画没有足部相位元数据，系统要能够退回到普通归一化时间同步，而不是让整个动画无法播放。

### 九、我建议做的八个验证实验

| 实验              | 主要验证内容                                 | 优先级 |
| --------------- | -------------------------------------- | --- |
| L01 蓄力分层        | 行走中蓄力、松手全身攻击、上半身是否跳姿态                  | P0  |
| L02 Walk/Run 同步 | 不同步、Normalized Sync、Foot Phase Sync 对比 | P0  |
| L03 左右脚停止       | Stop_L/Stop_R 到 Idle_L/Idle_R 的姿态与脚锁   | P0  |
| L04 足部滑步        | 建立世界空间脚掌轨迹及定量误差                        | P0  |
| L05 动态步速        | 不同速度下播放倍率、步长与 BlendSpace 的协调           | P0  |
| L06 Run/Sprint  | 独立 Sprint 动画集是否比 Run 加速播放更自然           | P1  |
| L07 Pivot/Turn  | 原地转身、奔跑急转、Strafe 方向反转                  | P1  |
| L08 Hard Cut    | 硬切、闪白、HitStop、惯性过渡的视觉比较                | P1  |

我尤其希望 L02、L03、L04 使用同一角色和同一批 Walk/Run/Idle 动画。这样我们可以控制变量，判断自然程度的改善究竟来自相位同步、停止动作选择，还是 Foot IK。

### 十、专题报告与后续源码研究

我把本次的源码定位、技术选型、公式、模块边界与实验安排另外整理成一篇可长期保留的 Markdown 文档。

Animancer Pro 8.0 · 专题 01

高级 Locomotion 与动画分层设计

源码定位 · Gait Phase · Foot Contact · 滑步数学模型 · 技术选型 · 9 项验收实验

下载完整专题技术文档

这篇作为第四轮之后的独立应用专题，不替代我们之前制定的源码深挖大纲。

下一正式轮仍然是：

第五轮：Mixer + Synchronization 深度剖析。

会继续深入 `ManualMixerState`、`MixerStateT`、`LinearMixerState` 和 `TimeSynchronizer`，重点解决：

* Animancer 究竟如何计算同步组的加权时间与播放速度。

* 父子 Mixer、播放倍率、BlendSpace 权重变化怎样共同影响动作相位。

* 为什么归一化时间同步仍然可能导致脚步不同步。

* 怎样设计足部语义相位、同步组、动作入口点和相位重映射。

* 如何建立可视化的 Gait Timeline，让左右脚接触、动画速度和滑步一目了然。

我的阶段性判断：对于你想制作的动画开发插件，优先级应该是「分层可靠性 → 相位同步 → 脚步停止与滑步诊断 → Turn/Pivot → 高级 Warping」。

先拥有一套能解释、观察和验证角色如何运动的系统，再追求更复杂的自动运动修正算法。这会让后续每项技术升级都有可测量的收益，而不仅仅是视觉上的主观改善。

	Q：
	Animancer又是如何看待跳跃状态之间的衔接呢  
起跳和落地都离散的，但是向上和向下滞空又是循连续的

	A：
	思考了 4m 42s

### Animancer Pro 8.0 专题 02：跳跃动画的离散与连续衔接

你的判断非常准确：跳跃不是一串全部连续的动作，也不是一串全部离散的状态，而是一个典型的混合式动画系统。

* 起跳（Takeoff）：具有明确开始时刻的一次性动作。

* 上升（Ascending）：受垂直速度驱动的连续姿态变化。

* 最高点（Apex）：上升与下降之间的连续过渡区域。

* 下降（Descending）：根据下落速度持续改变姿态。

* 落地（Landing）：由实际地面接触触发的一次性动作。

* 恢复（Recovery）：从落地衔接回 Idle、Walk 或 Run。

![デザイナーの仕事 ゲームCGデザイン | デザイン系 | 職種紹介｜Nintendo - uknmr](https://images.openai.com/static-rsc-4/iJjd1M_mEElZZNGQ2ayeLjMq-0unQTSiy5I4ui3DufvYonCMG1BESQttZfvcRKciXXnCjNKEE0Id2CBEZvSdFbgOEK4oHoSlwQgd_c4NZlkon_cBSBaI3OPyNK7nxJFjR3-DH4TwvSf3ozxbZhxGkb1NXG1KG5DFEJVCHO2_0b7uXwZ_TlfeKb7GhY50PsQJ?purpose=fullsize)

![Jumping | Jump animation, Animation tutorial, Animation](https://images.openai.com/static-rsc-4/26YyxxS-wpz5tGwIZLl7_GcmcedmuvCElQFWW9haZQsdOqvHC6S1DZFa7pjztG-4z2PWtiQiE7AqET0BKzjYqn3TkYwP8zVDm5k3haznwhOnAk9aJTYMqeenizBZ9MvD9lm_0ORkf2tVlaTZc6iGBh4WsADelmN386NCo_MsCASOCaceqckc1GG-qzy3YoA5?purpose=fullsize)

跳跃关键姿态参考。上升和下降可以连续插值，但蹬地、撞击地面等动作通常具有明确的事件边界。

### 一、Animancer 8.0 实际采用了什么方案？

我重新读取了你上传的 Pro 8.0.0 Package，找到了专门处理这个问题的源码：

`Samples~/08 Animator Controllers/02 3D Game Kit/States/`

核心是两个文件：

* `AirborneState.cs`：跳跃与空中下落。

* `LandingState.cs`：着陆判定、软着陆和硬着陆。

它的实现思路很有代表性：

空中使用一个由垂直速度驱动的 LinearMixer，落地则切换到独立 LandingState。 Airborne +1

Animancer 3D Game Kit 示例状态结构

Idle / Locomotion

AirborneState — 连续空中混合

LinearMixer 参数：VerticalSpeed

上升姿态最高点姿态下降姿态

LandingState — 离散落地选择

SoftLanding

2D Mixer

HardLanding

独立 Clip

Idle / Locomotion

但有一个特别重要的源码细节：

这个示例没有将 JumpStart 单独实现成一次性状态。

它在玩家按下跳跃键时，直接进入 `AirborneState`、设置向上的初速度，随后通过 Mixer 选取空中姿态。

因此，它并不是完整的 `JumpStart → AirLoop → Land` 动作架构，而是一种更简洁、更偏重操作响应的实现。

这并非错误。它牺牲了一部分专门的起跳动画控制，换来较少的状态切换和更直接的跳跃响应。

### 二、为什么空中动画特别适合用垂直速度驱动？

因为跳跃姿态和垂直运动速度具有很强的联系。

假设角色起跳瞬间的速度为 ，重力加速度为 ，忽略空气阻力：

v_y(t)=v_0-gt

当：

* ：角色上升。

* ：角色到达最高点。

* ：角色下降。

空中动画参数如何随跳跃变化

理想抛体运动的垂直速度随时间变化。真实游戏可存在可变重力、提前松开跳跃、碰撞和二段跳，因此曲线未必始终是直线。

关键在于：即使你改变重力、起跳速度或者角色在空中的停留时间，也不用强迫某一段固定长度的动画精确对应整个跳跃过程。

这也是 Animancer 官方示例采用 `VerticalSpeed` 驱动 Mixer 的理由。

### 2.1 空中 Mixer 如何工作？

假设准备三种空中姿态样本：

| 样本      | 阈值（仅示例） | 表现         |
| ------- | ------- | ---------- |
| Ascend  | +6 m/s  | 向上跃起、身体伸展  |
| Apex    | 0 m/s   | 最高点、姿态相对收敛 |
| Descend | −8 m/s  | 下坠、准备迎接冲击  |

Animancer 的 `LinearMixerState` 会根据当前参数计算相邻样本的混合权重。

例如当前垂直速度为 +3 m/s：

w_{\\text{Ascend}}=\\frac{3-0}{6-0}=0.5w_{\\text{Apex}}=0.5

这时角色的姿态为上升与最高点姿态各贡献 50%。

交互实验：垂直速度驱动空中姿态

### +3.0 m/s

Ascend

50%

Apex

50%

Descend

0%

角色正在上升，逐渐向最高点姿态融合。

这是为解释 LinearMixer 而设计的三个姿态样本。Animancer 示例中的实际动画数量、阈值和资源配置应以 Inspector 为准。

这与我们上一专题研究的 Walk/Run BlendSpace 使用的是同一种基础思想：

将一个连续的运动参数，映射成多个动画样本的混合权重。

但空中动画与地面步态有一个明显区别：空中没有持续交替的左右脚支撑循环，因此不一定需要 Walk/Run 那样严格的脚步相位同步。

### 2.2 一个容易忽略的限制

LinearMixer 连续改变的是权重，不代表它自动控制了每个子动画的播放时间。

如果 Ascend、Apex、Descend 都是长时间运行的动画片段，各自可能在时间轴上不断推进，产生与速度混合不匹配的姿态变化。

我们自己的插件应该明确支持三种表达方式：

* Pose Sample：固定或保持某个代表性空中姿态，只根据速度改变混合权重。

* Airborne Loop：有意识设计的空中循环动画，可以持续运行。

* Time / Phase Controlled Clip：根据跳跃进度、速度或其他参数控制片段采样位置。

我最建议先使用 Pose Sample 或具有明确持续语义的空中动画，避免空中停留时间较长时，角色意外播放完下降动作又循环回起始姿态。

### 三、实际源码：Animancer 怎样进入 Airborne，又怎样退出？

### 3.1 进入空中

`AirborneState.TryJump()` 的基本行为是：

```text
收到跳跃输入
      ↓
检查 Grounded
      ↓
尝试切换到 AirborneState
      ↓
设置向上初速度
      ↓
触发起跳音效
```

而 `OnEnable()` 则负责播放空中 Mixer。

之后每次更新，核心操作是：

```csharp
// 关键操作的摘录性说明
_Animations.State.Parameter =
    Character.Parameters.VerticalSpeed;
```

所以它不需要等到上升动画播放结束，才开始播放下降动画。

随着垂直速度由正变负，Mixer 自然地从上升姿态经过最高点姿态转向下降姿态。

还有一个设计值得借鉴：

从平台边缘直接走下去，也能进入同一个 AirborneState。

`TryJump()` 对主动起跳进行 Grounded 检查，但 `AirborneState` 本身并不要求必须从地面才能进入。

因此不必额外制作一个与空中下落逻辑完全重复的 `WalkOffLedgeState`。

### 3.2 提前松开跳跃键会怎样？

源码中还存在 `CancelJump()`。

当玩家提前松开跳跃键，上升阶段会被施加额外向下加速度。

结果就是：

* 长按跳跃，跳得更高。

* 轻点跳跃，提前减速，更快开始下降。

* 空中 Mixer 根据新的垂直速度自然调整姿态。

这一设计的好处是跳跃控制手感与视觉姿态之间没有固定的时长绑定。

但如果你希望游戏具有非常明确的“蹬地、腾空、舒展、收腿”表演节奏，单靠速度 Mixer 还不够，需要一个独立的起跳动作。

### 3.3 落地如何处理？

这次源码中最值得注意的是：

`LandingState` 不是只根据“落地了没有”播放同一段动作，而是同时考虑垂直和水平运动速度。

它有两条路线：

Soft Landing

使用二维 Mixer，将水平速度和落地冲击速度映射到不同着陆姿态。

Hard Landing

当水平速度与向下冲击速度均达到设定阈值时，播放单独的翻滚着陆动画。

在源码里，硬着陆使用的是两个条件同时成立：

v_y\\leq -10\\ \\mathrm{m/s}v_{\\text{forward}}\\geq5\\ \\mathrm{m/s}

这是该示例的默认序列化字段值，不是所有动作游戏都应该采用的通用标准。

所以它并非“跌落越高就一定翻滚”，而是组合了下落冲击与水平运动。

更有意思的是：

进入软着陆时，垂直速度参数被保留下来，水平速度参数则允许继续更新。

这样角色着地瞬间可以根据冲击程度选择动作，同时仍可以根据玩家移动输入调整着陆后的运动姿态。

此外，官方示例把 Landing 的结束事件设置在约 75% 的归一化时间，让角色在动画尚未完全结束前就开始 CrossFade 回 Idle/Locomotion，而不是僵硬地等待整段落地动画播完。Landing

这解决了两个不同问题：

* 落地冲击有明确的一次性动作表现。

* 落地恢复不必阻塞角色重新开始行走或奔跑。

### 四、我们自己的插件应该采用更完整的 Hybrid Jump 设计

Animancer 的例子已经提供了非常好的基础，但对于你希望开发的商业级 ARPG 动画插件，我建议进一步支持离散动作片段 + 连续姿态混合 + 物理事件驱动的组合。

推荐的 Hybrid Jump Animation Graph

Grounded Locomotion

Idle / Walk / Run

JumpStart / Takeoff

可选一次性起跳动作

Airborne Pose Mixer

持续使用垂直速度驱动

Ascend

Apex

Descend

Ground Contact

KCC 确认接地，携带着地前速度

Soft Landing

可继续移动

Hard Landing

可能需要制动或翻滚

Idle / Walk / Run

这里的 `JumpStart` 需要特别讨论。

### 4.1 起跳动作是否必须播完才能让角色离地？

不应该强制如此。

有两种不同的游戏设计：

| 策略     | 做法                              | 适合场景          |
| ------ | ------------------------------- | ------------- |
| 即时起跳   | 接受跳跃输入后立即施加垂直速度，同时播放起跳动画        | 操作响应要求高的 ARPG |
| 动画驱动起跳 | 先播放屈膝准备，在 Takeoff Marker 施加起跳速度 | 强调重量感、预备动作的游戏 |

如果是你的第三人称战斗框架，我建议默认采用即时起跳，但允许动作作者配置后一种策略。

这样既能支持操作灵敏的角色，也能支持动作更加厚重的角色。

### 4.2 空中姿态与 JumpStart 怎样衔接？

建议让 Airborne Mixer 尽早准备好，根据当前垂直速度持续更新目标姿态。

JumpStart 可以通过 CrossFade 逐步让出控制，而不是在某个固定时间点突然替换。

例如：

```text
t = 0.00    接受跳跃，施加速度
t = 0.00    JumpStart 权重 1.0
t = 0.08    JumpStart 权重 0.7，Airborne 0.3
t = 0.16    JumpStart 权重 0.0，Airborne 1.0
```

这些时间只是设计示例，不应写死为所有角色的规则。

尤其要允许 JumpStart 被特殊情况打断，例如：

* 跳起来立即撞到低矮天花板。

* 起跳后遭受击飞。

* 从平台边缘下落，没有主动 JumpStart。

* 执行二段跳，重新触发一次空中动作。

### 4.3 落地可以提前预测，但接地事实必须由 KCC 确认

这方面我们还可以比基础示例做得更好。

当角色处于下降阶段，可以向下探测地面，并预测剩余触地时间。

如果假定地面水平、加速度恒定，距离地面还有 ，当前垂直速度为 ，那么：

h=-v_yT+\\frac12gT^2

求得正的预测时间：

\\boxed{T_{\\text{impact}}=
\\frac{v_y+\\sqrt{v_y^2+2gh}}{g}}

注意这个公式使用向上为正、 表示重力大小。对于斜坡、移动平台和非恒定重力，必须使用更合适的预测方法。

它可以帮助动画系统提前进入准备落地的姿态，例如收腿、伸脚或调整身体前倾。

但预测着地不等于已经着地。

如果下方平台移动了，或者角色在空中被击飞，落地动画不应该仅因为预测计时结束就自动触发。

实际接触仍要以 KCC 的碰撞结果为准。

### 五、建议新增的技术模块

这些能力不需要全部内置进 `AnimationPlayer`，可以作为可选的跳跃呈现模块。

```text

Character Movement / KCC
│
├── Grounding
├── Vertical Velocity
├── Jump Impulse
├── Gravity
├── Collision
└── Landing Detection
          │
          ▼
Airborne Animation Presenter
│
├── Takeoff Presenter
│   └── One-Shot Clip
│
├── Airborne Mixer
│   ├── Ascend Pose
│   ├── Apex Pose
│   └── Descend Pose
│
├── Landing Selector
│   ├── Soft Landing
│   ├── Hard Landing
│   └── Landing Recovery
│
└── Optional Extensions
    ├── Landing Prediction
    ├── Foot Contact / IK
    ├── Mid-Air Action Layer
    └── Pose Inertialization
```

例如为插件设计这样的接口，而不是直接依赖某一套 KCC：

```csharp

public readonly struct AirborneMotionSample
{
    public readonly float VerticalSpeed;
    public readonly Vector3 PlanarVelocity;
    public readonly bool IsGrounded;
    public readonly float DistanceToGround;
}

public interface IAirborneAnimationPresenter
{
    void OnTakeoff();

    void UpdateAirborne(
        in AirborneMotionSample sample);

    void OnLanded(
        float impactVerticalSpeed,
        Vector3 impactPlanarVelocity);
}
```

这里 `OnLanded` 的冲击速度必须是接地瞬间减速或重置前的速度，否则拿到的可能只是接地后被修正的零速度。

动画插件根据这些运动数据选择动画，但不应该自己改变跳跃高度、角色重力或者碰撞结果。

### 六、值得重点讨论的三个架构决策

| 命题                 | 我的建议                                                 |
| ------------------ | ---------------------------------------------------- |
| 起跳需要独立动作吗？         | 可选。即时起跳为默认，专门 Takeoff 适用于重动作表现                       |
| 上升与下降需要独立 FSM 状态吗？ | 通常不需要。一个 Airborne 状态内采用速度驱动的连续 Mixer                 |
| 落地如何接回地面移动？        | 依据冲击和速度选择 Landing，允许提前进入 Idle/Locomotion 的 CrossFade |

还要防止垂直速度在零附近轻微波动造成控制状态抖动。姿态可以在 Apex 附近连续融合，但 Gameplay 不应仅根据 的符号每帧反复切换状态。 需要区分状态事件与连续参数。

### 七、下一步需要验证的四个场景

* Jump 01：普通跳跃。Idle → Takeoff → Ascend → Apex → Descend → Landing → Idle，观察连续性和跳跃响应延迟。

* Jump 02：跑步跳跃。Run → Takeoff → Airborne → Landing → Run，检查水平速度、脚步落地姿态与 Root Motion。

* Jump 03：提前松开跳跃。不同按键持续时间下，空中姿态是否仍然匹配真实运动。

* Jump 04：平台边缘跌落。没有起跳指令，直接进入下降姿态，最后正常触发落地。

本专题的结论： Animancer 8.0 示例已经证明，跳跃空中阶段适合使用连续参数混合，而落地适合使用明确的状态事件和动作选择。但它没有自动提供完整的起跳预备、着地预测或脚步接触修正。

我们自己的商业插件值得采用 One-Shot Takeoff + Velocity-Driven Airborne Mixer + Event-Driven Landing，同时保持这些能力可选，而不是让每个项目都必须搭建复杂的跳跃状态图。

这一篇作为独立的跳跃专题补充。后续仍按照原计划继续第五轮 `Mixer + Synchronization` 源码剖析，把这里的空中速度混合与此前的地面步态相位同步放到同一套可扩展框架中研究。


	Q：我建议下一轮只启动四个专业角色围绕 ADR-019：2D BlendSpace 的数学模型与运行时实现 进行争论。

动画算法工程师  
独立提出 Cartesian、Directional、Triangulation、RBF 的数学模型和适用运动类型。  
Runtime 工程师  
评估参数更新、缓存、数值稳定性、Graph 连接及状态生命周期。  
动画技术美术工程师  
建立八方向、低速转向、动作缺失、脚步相位等视觉验收案例。  
性能与 QA 工程师  
设计同数据集、同角色数的测量方法，并寻找重复样本、零向量、退化三角形等反例。

然后再深挖，提到的第五轮混合气与同步深度剖析（本轮回答暂不执行）  
执行

	Q：
	思考了 9m 35s

### ADR-019 · 2D BlendSpace 数学模型与运行时架构评审

Animancer Pro 8.0.0 · 四专业角色技术辩论 · Unity 6 · 2026-11-24

本轮只执行 ADR-019：2D BlendSpace 的数学模型与运行时实现，暂不进入第五轮 `Mixer + Synchronization` 深度剖析。

我已重新读取你上传的 Animancer Pro 8.0.0 源码，并结合 Unity、UE 的 BlendSpace 文档与相关动画插值研究进行交叉评审。

需要先说明：当前会话没有可直接启动四个独立 Codex 子智能体的执行工具。因此我采用的是四个专业角色分别立论、交叉质询、最后统一裁决的评审方式，而不是声称已经运行了四个独立模型。数学参考实验已经执行，Unity 运行时测试尚未执行。

### 一、先给出本轮的架构结论

ADR-019 初步裁决

待 Unity 验证

不选择某一种 2D 混合算法统治所有动画。

我们应该设计一个统一的 `BlendSpace2D` 资产和运行时接口，在此之下提供适合不同运动语义的可替换权重求解器。

| 八方向 Strafe | 优先验证方向扇区 + 径向速度混合      |
| ---------- | ---------------------- |
| 通用二维运动参数   | 优先验证三角剖分 + 重心坐标        |
| 非规则、稀疏样本   | 比较 Gradient Band 与 RBF |
| 高级平滑需求     | RBF 作为实验性求解器，不直接设为默认   |

另一个重要结论是：

2D BlendSpace 应只负责计算多个动画的混合权重，不应该同时承担步态相位同步、实际移动速度控制、KCC 位移和 Gameplay 状态切换。

它可以读取这些系统提供的数据，并为后续同步提供权重信息，但不能因为我们正在开发高级 Locomotion，就把所有逻辑塞进同一个 Mixer 类。

### 二、Animancer 8.0 的实际源码证据

本轮检查了以下核心源码：

| 文件                       | 确认的机制                            |
| ------------------------ | -------------------------------- |
| CartesianMixerState.cs   | 笛卡尔 Gradient Band，缓存样本对因子        |
| DirectionalMixerState.cs | 极坐标 Gradient Band，考虑角度与长度        |
| Vector2MixerState.cs     | X/Y 参数绑定、阈值范围                    |
| MixerStateT.cs           | 参数变化标记 Dirty，延迟重算权重              |
| ManualMixerState.cs      | Mixer 子状态管理、权重归一化与同步接口           |
| MixerTransition2D.cs     | 在 Cartesian 与 Directional 类型之间选择 |

### 源码中最值得保留的设计思想

* 参数变更与权重计算分离。 不是每次设置参数就立即计算，而是通过 Dirty Flag，在更新阶段统一处理。

* 样本几何关系预计算。 当阈值不变时，不必每帧重建全部样本对信息。

* 计算权重与实际姿态输出分离。 Mixer 计算各输入权重，Unity Playables 负责底层动画混合。

* 参数可绑定到共享字典。 有利于 Gameplay 和 Animation 之间进行数据驱动连接。

* Mixer 与 Transition 分离。 BlendSpace 不必自行决定什么时候进入、退出或者被打断。

不过也发现了值得进一步验证的边界问题：

* Cartesian 和 Directional 都有防止重复阈值的检查，但相关检查位于 `UNITY_ASSERTIONS` 条件编译区域。

* 当前归一化方法直接使用总权重的倒数，因此我们的实现需要明确总权重接近零时的安全回退策略。

* Directional 算法包含对原点、角度和样本平均长度的特殊处理，必须覆盖零向量和退化输入测试。

* 权重计算使用临时共享数组和缓存。我们应单独检验多实例、缓存重建、克隆以及未来 Jobs 并行求解时的数据所有权。

这些是源码能支持的工程风险和测试线索，不是已经在 Unity 中复现的 Animancer 缺陷。

官方文档也明确将 Animancer 的 Cartesian 与 Directional 分别对应到不同的混合需求，均属于二次复杂度的 Gradient Band 类算法。kybernetik.com.au

### 三、四位专业工程师的独立意见

A. 动画算法工程师

主张保留不同数学模型。Cartesian Gradient Band 适合一般平面参数；Directional Gradient Band 更重视方向角和速度大小；Triangulation 简单、局部、可解释；RBF 能提供平滑的非局部影响。

反对只按运行速度选择算法：不同参数表达的是不同运动语义，错误的几何假设可能造成明显的动画混合缺陷。

B. Runtime 工程师

主张将数学 Solver 与 Unity PlayableGraph 解耦。可共享不可变的样本几何缓存，但每个角色必须有独立的参数、权重缓冲区和活跃状态。

反对为不同算法分别开发整套 PlayableGraph。否则以后每增加一种插值算法，都要重复解决状态生命周期、节点重连和资源销毁。

C. 动画技术美术工程师

主张以真实运动场景验收。八方向移动、锁定敌人、快速转向、低速输入抖动、缺失斜方向动作都应建立专门测试。

质疑数学最平滑是否等于视觉最自然。Walk 与 Run 权重完全正确，仍可能因为左右脚相位错误而产生明显滑步。

D. 性能与 QA 工程师

主张必须先处理无效输入和几何退化，再考虑算法优化。尤其是重复样本、零向量、共线采样、超出边界和多角色并发运行。

反对未经 Profiling 就宣布三角剖分更快。计算三个混合权重，并不自动证明 Unity 底层只执行三个动画采样。

### 四、第一场争论：八方向移动到底用哪种数学模型？

假设角色锁定敌人，身体始终面向正前方，但可以前后左右移动。

二维速度参数空间

9 个采样点：中心 Idle + 八方向移动。橙色 P 是当前输入。右上三角形说明三角剖分算法的局部混合方式。

### 4.1 Cartesian Gradient Band

它基于样本点在二维平面中的几何关系分配权重。

对采样点 ，定义：

\\mathbf k_{ij}=\\frac{\\mathbf p_j-\\mathbf p_i}{\\|\\mathbf p_j-\\mathbf p_i\\|^2}

再根据输入点 和各样本关系构造权重，最终归一化。

优点是适合不规则分布的二维采样，而且不需要构建三角网。缺点是样本对计算较多，同时不能简单把方向角的周期性等同于普通平面距离。

### 4.2 Directional Gradient Band

它首先关注速度向量的两个特征：

r=\\sqrt{v_x^2+v_z^2}\\theta=\\operatorname{atan2}(v_x,v_z)

再结合方向差与速度模长差进行权重计算。

它的好处在于，Walk Forward 与 Run Forward 属于同一方向、不同速度的动作，而 Walk Left 是另一个方向。这样的数据语义通常更适合方向型混合。

但方向参数在零速度附近不稳定。角色几乎没动时，一个很小的噪声就可能让方向从左变成右。因此求解器之外还需要 Idle 死区或方向迟滞策略。

Unity 官方也把 Simple Directional、Freeform Directional 和 Freeform Cartesian 区分为不同用途，而不是一种通用的二维模式。Unity Editor

### 4.3 Triangulated Barycentric

这是 Runtime 工程师最看重的候选方案之一。

对于输入所在三角形 ：

P=\\lambda_AA+\\lambda_BB+\\lambda_CC\\lambda_A+\\lambda_B+\\lambda_C=1

在三角形内部，权重非负。

例如输入：

P=(0.75,0.25)

在我们的示例三角形中，计算得到：

Idle

25%

Right

50%

ForwardRight

25%

它的优势是：

* 一次仅需三个局部样本参与插值。

* 当前三角形可以在编辑器中明确显示。

* 采样点处能准确对应目标动画。

* 不同输入区域有明确的几何解释。

但是三角形的边界位置可能出现一阶导数变化；长而狭窄的三角形也可能让权重对输入特别敏感。

UE BlendSpace 目前将三角化作为常规选择，同时也提供可视化和三角化方向设置。Epic Developer Community

### 4.4 RBF

以一种简单的归一化高斯核为例：

z_i=\\exp\\left(-\\frac{\\|p-p_i\\|^2}{\\sigma^2}\\right)w_i=\\frac{z_i}{\\sum_jz_j}

优点是平滑、容易处理不规则分布、不需要三角化。

但它存在一个很重要的性质：即使参数精确落在某个样本位置，该样本的权重也不一定是 100%。

这会让编辑器里一个很直观的操作——鼠标拖到 Run Forward 采样点——仍然混入其他动作。

这不是算法错误，而是这种归一化核函数的性质。

Disney Animation 的 RBF 研究也指出，核函数与参数调节会明显改变插值质量，不能认为使用高斯核就一定得到更好的动画。media.disneyanimation.com

### 五、第二场争论：理论性能与实际动画性能

| 求解器             | 预处理     | 一次求权重的典型成本 | 主要风险       |
| --------------- | ------- | ---------- | ---------- |
| Cartesian GBI   | 点对几何缓存  |            | 重复点、边界与缓存  |
| Directional GBI | 极坐标点对缓存 |            | 零速、角度跨越    |
| Triangulation   | 离线三角化   | 找到三角形后约    | 退化三角形、区域查找 |
| Gaussian RBF    | 核参数预设   |            | 核宽、非局部混合   |

对于 17 个样本，二次点对计算大约涉及 个组合量级。

但这不代表它已经很慢。289 次简单几何计算，可能远比一组复杂角色骨骼动画求值便宜。

所以 Runtime 与 QA 的一致结论是：

> 不能只优化权重计算复杂度。必须分别测量 Solver、Playable 权重写入和 Unity 动画采样开销。

建议采用下面的统一流水线：

独立插件候选运行时结构

Gameplay / KCC Parameters

实际速度、局部方向、目标运动模式

Parameter Mapping

参数空间、单位、范围、滤波

IBlendWeightSolver2D

Directional / Triangulated / RBF

Weight Validation + Active Samples

Unity AnimationMixerPlayable

接收权重、执行动画采样与姿态混合

时间同步与步态相位通过邻接接口协作，不由权重求解器直接改变动画播放时间。

这个结构让未来增加第三种算法时，不必重新设计角色动画状态机或者重新实现 PlayableGraph。

### 六、第三场争论：极端情况怎样处理？

这部分 QA 给出了最强的反对意见。

例如三个样本恰好处于同一条直线上，二维 Delaunay 三角化就没有有效三角形。我的离线 Python 实验确实复现了这一几何退化情况。SciPy 的官方文档也明确提供了三角形单元查询与重心坐标计算接口。SciPy v1.18.0 Manual

因此，算法选择必须配套明确的安全行为。

| 极端输入           | 推荐处理                |
| -------------- | ------------------- |
| 没有动画样本         | 资产验证失败              |
| 只有一个样本         | 权重固定 1              |
| 两个样本           | 降级到 1D 线性混合         |
| 样本完全重复         | 编辑器报错并定位重复样本        |
| 全部采样点共线        | 允许显式降级 1D           |
| 方向输入趋近零        | Idle 死区、方向保持或其他明确策略 |
| 输入超出样本凸包       | 默认投影到边界             |
| 参数包含 NaN / Inf | 拒绝更新，使用安全回退         |
| 权重总和趋近零        | 明确选定后备样本，避免产生无效权重   |
| 三角形面积过小        | 烘焙时标记、修复或拒绝         |

QA 还要求缓存区分两个生命周期：

共享的只读数据：采样点坐标、三角形拓扑、预计算几何系数。

每个角色独立的数据：输入参数、上次三角形、临时权重、激活样本和播放状态。

这样才能降低未来多角色并行执行时的共享可变状态风险。

### 七、实际数学验证结果

本轮我使用 9 个二维样本，独立计算了三角形重心权重与归一化高斯核权重。

同一输入点下的混合差异

输入 (0.75, 0.25)；RBF 核宽 σ = 0.70。

| 动画样本         | 三角插值  | Gaussian RBF |
| ------------ | ----- | ------------ |
| Idle         | 25.0% | 18.8%        |
| Right        | 50.0% | 52.1%        |
| ForwardRight | 25.0% | 18.8%        |
| Forward      | 0%    | 6.8%         |
| 其他样本         | 0%    | 约 3.5%       |

离线数学参考值；不是 Animancer 或 Unity 的实测动画结果。RBF 的权重会随 σ 改变。

这组结果能说明，RBF 的平滑影响可能同时让更多不相关样本参与混合；这既可能有视觉上的好处，也可能引入不希望的姿态污染。

所以算法美观、权重平滑和最终动作自然程度必须分别评价。

### 八、动画技术美术提出的场景验收

我建议至少为 ADR-019 建立六类实际动作场景，而不是只做二维权重图。

| 场景  | 测试动作            | 观察重点           |
| --- | --------------- | -------------- |
| L01 | 八方向 Strafe 连续环绕 | 方向切换、骨盆和腿部动作   |
| L02 | Idle 附近微小摇杆输入   | 是否反复抖动或意外转向    |
| L03 | Walk/Run 双圈样本   | 权重、速度范围、步态连贯性  |
| L04 | 缺失左后方或右前方动画     | 不完整动画库的补偿质量    |
| L05 | 超出最大速度输入        | 边界投影和动画外推      |
| L06 | 100 角色不同速度移动    | 运行时成本、GC、活跃样本数 |

另外还要准备纯数值退化测试，包括重复点、共线点、近似重合点、180° 角度跨越及非法浮点数。

这里有一个重要的范围边界： 本轮会记录脚步表现，但不会把解决脚步相位同步作为 ADR-019 的完成条件。否则研究会无止境地扩张到 Foot IK、Stride Warping、Start/Stop 和 Motion Matching。

### 九、架构负责人最终裁决

原则通过

统一 BlendSpace 数据模型、独立算法接口、只读共享缓存、角色独立计算状态、明确的非法输入处理。

进入原型验证

方向专用求解器与三角剖分求解器，使用相同数据集和 Unity PlayableGraph 测试。

暂缓产品化

RBF 高级参数编辑器、高维 Pose Space、Foot Phase Synchronization、通用运动匹配。

最终 ADR-019 的状态仍然是 Proposed（已形成候选方案，待原型验证），没有伪装成已经完成 Unity 实测的正式技术定案。

### 十、完整评审文档

本轮已形成可保留到你未来 Unity 插件仓库的独立 ADR 文档。内容包括源码证据、四角色立论、交叉质询、数学实验、架构模块图、数据契约、退化处理、场景测试、性能测试矩阵和之后供 Codex 真正启动多智能体的任务分配。

ADR-019：2D BlendSpace 四角色架构评审

完整 Markdown 技术文档 · 约 21 KB

下载完整 ADR-019 技术评审报告

本轮已完成源码核对、数学对照和结构化技术争论，没有修改 Animancer 源码，也没有执行 Unity 运行时实验。

按照你的安排，下一正式轮仍然是 第五轮：Mixer + Synchronization 深度剖析。届时将直接研究 Animancer 的 `ManualMixerState`、Mixer 子状态、加权归一化时间、内部播放速度同步机制，以及怎样在我们自己的框架中升级为真正的 Foot Phase Synchronization。本轮没有提前执行这部分研究。

	Q：
	思考了 7m 42s

### Animancer Pro 8.0 源码剖析 · 第五轮

Mixer + Synchronization 深度评审｜播放速度、加权时间、步态相位、嵌套 Mixer、Foot Sync 与 Unity 6 独立架构

这一轮承接 ADR-019 的 2D BlendSpace 评审，研究一个比权重插值更深入的问题：

当 Walk、Run、Sprint 这些长度、节奏和姿态都不同的动画同时播放时，怎样保证它们不仅按正确的比例混合，而且在正确的时间呈现正确的动作？

本轮已重新读取你上传的 Animancer Pro v8.0.0 原始 Package。一个重要发现是：Animancer 的混合权重、动画时间、公开播放速度和 Playable 实际播放速度是四个不同的概念。 理解它们的关系，才能设计出真正自然的 Locomotion 系统。

### 一、源码揭示的核心机制

| 模块                     | 源码职责                    | 本轮研究问题               |
| ---------------------- | ----------------------- | -------------------- |
| MixerState<TParameter> | 参数改变时标记权重需要重算           | 权重和时间的更新顺序           |
| LinearMixerState       | 根据速度阈值计算 Walk/Run 权重    | 混合权重是否决定步频           |
| ManualMixerState       | 管理子状态、同步组与时间计算          | 如何同步不同长度的 Clip       |
| TimeSynchronizer<T>    | 切换动画时传递归一化播放时间          | Mixer 内同步和跨状态同步有什么区别 |
| ManualMixerTransitionT | 序列化每个子状态的速度和同步开关        | 编辑器如何表达同步策略          |
| AnimancerGraph         | 调度 PreUpdate 与 Graph 求值 | 参数更新能否及时影响本帧姿态       |

源码里有三个值得重点关注的事实。

第一，参数变化和同步可以在同一次更新中协作。

`MixerStateT.cs:184–207, 283–288` 会先根据 Dirty Flag 重算权重，再调用父类 `ManualMixerState.Update()` 执行时间同步。

换句话说，Walk/Run 权重发生变化时，时间同步计算能够使用更新后的权重，而不必固定落后一帧。

第二，Animancer 并不是简单让所有 Clip 使用同一个 `Speed`。

`ManualMixerState.cs:1120–1233` 会计算同步子状态的加权归一化时间与速度，再直接调整各个内部 Playable 的速度，使它们趋向共同的时间位置。

它修改的是内部 Playable 速度，而不是直接改写开发者配置的 `AnimancerState.Speed`。官方文档也明确解释了这一区别。kybernetik.com.au +1

第三，同步组不是越大越好。

`ManualMixerState` 的默认同步配置会把新增的子状态加入同步组，但这不意味着 Idle、Walk、Run、Sprint 都应该同步。

Idle 缺少交替落脚周期，强行与 Walk 同步，可能使 Walk 被不合理地减速。Animancer 官方教程专门提醒了这一点。kybernetik.com.au

因此，这轮最重要的初步判断是：

动画混合与动画同步必须拆成两个独立的可配置能力，而高级步态同步不能仅靠 NormalizedTime 实现。

### 二、源码数学还原：它究竟怎样让 Walk 和 Run 同步？

下面是第五轮最关键的数学部分。

### 2.1 为什么不同长度的动画会失去同步？

假设两段动画：

| 动画   | 原始时长  | 每秒推进的归一化周期 |
| ---- | ----- | ---------- |
| Walk | 1.2 秒 | 0.833 周期/秒 |
| Run  | 0.7 秒 | 1.429 周期/秒 |

即使两段动画都以 `Speed = 1` 运行，它们的归一化时间推进速度也不同。

对于动画 ：

\\phi_i=\\frac{t_i}{L_i},\\qquad
\\dot{\\phi}_i=\\frac{s_i}{L_i}

其中：

* ：动画自身播放时间。

* ：Clip 长度。

* ：播放倍率。

* ：归一化时间，循环动画可以持续超过 1。

如果两个 Clip 一开始都处于左脚触地的阶段，经过一段时间后，Walk 可能刚完成一轮，而 Run 已经进入第二轮。

这时即使二者权重各为 50%，混合姿态也可能明显不自然。

### 2.2 Animancer 的加权同步公式

我根据 `ManualMixerState.ApplySynchronizeChildren()` 的实际计算步骤，还原出如下数学关系。

首先计算各个同步子状态的相对权重 ，以及总权重：

W=\\sum_iw_i

再计算加权平均归一化时间：

\\boxed{\\bar{\\phi}=\\frac{\\sum_iw_i\\phi_i}{W}}

以及加权平均归一化速度：

\\boxed{\\bar{\\omega}=\\frac{\\sum_iw_i(s_i/L_i)}{W}}

下一帧的目标归一化时间：

\\boxed{\\phi^\*=\\bar{\\phi}+\\Delta t\\bar{\\omega}}

最后，把每段子动画的内部 Playable 速度设置为：

\\boxed{
s_i^\*=
\\frac{(\\phi^\*-\\phi_i)L_i}{\\Delta t}
}

这样在理想的本帧时间推进中：

\\phi_i+\\frac{s_i^\*\\Delta t}{L_i}=\\phi^\*

所有参与同步的 Clip 都会趋向同一个归一化时间。

这是一种很有意思的方案：不直接瞬移子动画的播放时间，而是通过临时改变 Playable 速度，让它们在下一次求值中追上共同目标。

源码对应：

`ManualMixerState.cs:1124–1233`

### 2.3 但是它有一个非常值得讨论的代价

假设：

* Walk 时长 1.2 秒，当前归一化时间 0.20。

* Run 时长 0.7 秒，当前归一化时间 0.70。

* 两者权重均为 0.5。

* 两者配置 Speed 均为 1。

* 帧间隔为 1/60 秒。

根据源码公式，计算结果为：

离线公式复算：两段动画初始不同步

Walk 本帧内部速度

### 19.36×

Run 本帧内部速度

### −9.71×

共同目标归一化时间约为 0.46885。上述结果是对源码公式的独立数值复算，并非 Unity 实测。

这说明同步算法在初始相位差距很大时，理论上可能要求某段动画瞬间高速前进，另一段动画反向播放。

它不是说角色平时就会以 19 倍速走路，而是说：让多个不同步的 Clip 在一帧内精确汇合，可能带来极大的瞬时速度修正。

因此我们自己的系统需要回答一个新问题：

> 同步应该追求一帧内严格对齐，还是允许用有限时间逐渐收敛，以换取更稳定的视觉运动？

我认为这是必须进行实验验证的架构决策，而不是一个可以忽略的数值细节。

### 2.4 已经同步之后，播放速度会是多少？

如果两个 Clip 都已经对齐在相同的归一化时间，仍使用上面的时长和权重，计算得到：

* Walk 的内部速度约为 1.357×。

* Run 的内部速度约为 0.792×。

这很合理：较长的 Walk 需要加速，较短的 Run 需要减速，使二者维持相同的步态周期推进。

所以要区分两类情况：

稳态同步：控制不同动画以共同的周期推进，通常比较稳定。

追赶同步：已有较大相位误差时，为对齐而产生短暂速度修正，可能需要限制。

### 三、源码中存在两种容易混淆的同步机制

这次还确认了 `ManualMixerState` 和 `TimeSynchronizer<T>` 并不是同一个系统。

|        | Mixer 子动画同步      | TimeSynchronizer  |
| ------ | ---------------- | ----------------- |
| 作用对象   | 同时参与混合的多个动画      | 切换前后的动画状态         |
| 触发方式   | 持续执行             | 切换时执行             |
| 核心操作   | 临时调整 Playable 速度 | 将旧动画时间传递到新动画      |
| 典型场景   | Walk + Run 共同混合  | 四方向角色从 Walk 切 Run |
| 足部语义同步 | 不支持              | 不支持               |

`TimeSynchronizer.cs:89–153` 的核心操作是：保存旧动画归一化时间，在播放新动画后检查两者是否属于同一个同步组，然后调整新动画的播放位置。

比如角色从 `Walk_Forward` 切换到 `Run_Forward`，新动作就不必总从第 0 帧开始。

这对离散方向动画集合尤其有价值。Animancer 官方的 Directional Character 示例也采用了这种方式。07-02 Directional Character

但对于我们自己的框架，我建议把它们统一归入一个 `AnimationSyncService`，通过不同策略实现，而不是公开两套容易让用户困惑的同步 API。

### 四、为什么还需要 Foot Phase Synchronization？

Animancer 官方文档明确指出，自己的 Mixer 时间同步并不等同于 Unity Mecanim 内部更复杂的 Foot Phase Synchronization。后者会根据脚步运动的不同阶段进行协调。Mixer Synchronization

举个场景：

Walk 动画的左脚落地在周期 10%，Run 动画的左脚落地在周期 25%。

把两段动画的归一化时间都调整到 10%，实际上并没有使左脚真正对齐。

我们需要将原始动画时间转换成统一的语义步态相位。

### 4.1 用足部标记同步，而不是仅用时间百分比

交互演示：语义步态相位同步

60%

Walk 原始归一化时间

### 72.0%

Run 原始归一化时间

### 81.0%

示例标记为人为设定的测试数据，不代表某段实际动画。完整周期的最后一个标记位于下一周期，显示时作循环折返。

注意，拖动滑块时，Walk 和 Run 的原始播放时间不一定相等，但它们对应的脚部运动语义是一致的。

这才是我们想实现的升级。

其数学关系可以定义为：

\\psi=F_i(\\phi_i)\\boxed{\\phi_i=F_i^{-1}(\\psi)}

* ：全同步组共享的语义步态相位。

* ：某段 Clip 的时间到语义相位的映射。

* ：根据共享相位找到该 Clip 应采样的时间。

例如 Walk 60% 的时刻和 Run 75% 的时刻，都可以代表右脚刚触地。

UE 的 Sync Marker 体系也采用类似的思想，通过不同动画中的对应标记来协调动作，还能用于非循环的 Start/Stop 动画。Epic Developer Community

### 4.2 两种方案如何取舍？

| 维度              | 归一化时间同步        | 语义足部相位同步     |
| --------------- | -------------- | ------------ |
| 实现成本            | 低              | 中高           |
| 资源标注            | 通常不需要额外 Marker | 需要           |
| 相同周期的 Walk/Run  | 表现良好           | 表现良好         |
| 不规则步态           | 可能失准           | 更适合          |
| 一段 Clip 含多个脚步周期 | 需要额外约定         | 可以通过多周期标记处理  |
| Editor 工具需求     | 简单             | 需要足部时间轴与验证工具 |

我的决定是：NormalizedSync 作为基础能力，MarkerPhaseSync 作为高级能力；两者使用同一 SyncGroup 契约。

### 五、这次发现的四个架构风险

1\. 循环边界的错误对齐

两个相位为 `0.98` 和 `0.02` 的动画，可能事实上只相差周期的 4%，但直接算术平均会得到 `0.50`。

我们必须设计循环相位展开（Phase Unwrapping），不能只依赖 `% 1` 后的浮点数平均。

2\. 嵌套 Mixer 的同步所有权

Animancer 会把嵌套 Mixer 的同步子状态交给最高层 Mixer 管理，源码位置为 `ManualMixerState.cs:925–963`。

我们需要明确 SyncGroup 的唯一 Owner，避免 Walk/Run 与方向型 Mixer 被不同层重复调整时间。

3\. 更新顺序不完全确定

Animancer 的 `RequirePreUpdate` 文档明确指出，注册对象之间的执行顺序并不保证稳定。

对我们独立开发的新系统，我建议建立显式调度阶段，避免参数求解、相位同步和事件处理互相依赖偶然的执行顺序。

4\. 相位同步不等于消除滑步

即使两只脚的触地时刻正确，KCC 的真实位移速度仍可能和动画隐含的步长不匹配。

因此同步之后，还需要速度匹配、Stride Warping 和 Foot Sliding Debugger 等能力。

### 六、我们的独立插件应该如何实现？

候选 Runtime 分层设计

Locomotion Parameters

实际速度、方向、Gait、接地信息

Blend Weight Solver

ADR-019：1D / 2D 混合权重

Animation Sync Service

Sync Group Owner

Phase Clock

Normalized Sync

Marker Phase Sync

Rate Correction

Cycle Unwrapping

Playable Binding

设置子 Clip 时间、实际速度和混合权重

Unity PlayableGraph → Animator

我建议我们的同步接口支持三种明确策略：

```csharp
public enum PhaseSyncMode
{
    Off,
    Normalized,
    MarkerPhase
}

public enum SyncAuthority
{
    LeaderFollower,
    WeightedConsensus
}
```

这不是 Animancer 原有 API，而是我们自己的原创接口草案。

其中 `LeaderFollower` 可以让主要动画成为周期权威，其余动画跟随；`WeightedConsensus` 则综合所有有效动画权重决定周期推进。

UE 的 Sync Group 也有 Leader/Follower 机制，主导动画通常会受到混合权重的影响，而且官方提醒切换主导动画时需要注意播放速度跳变。Epic Developer Community

这里需要做一项重要取舍：是否允许一帧内完全追齐，还是限制追赶速度、允许多个帧完成同步。 我倾向于后者作为安全默认模式，但必须通过实验确认实际视觉效果。

### 七、下一批应该验证的实验

| 实验      | 测试内容              | 验证目标                 |
| ------- | ----------------- | -------------------- |
| SYNC-01 | Walk/Run 不同长度     | 稳态同步与周期漂移            |
| SYNC-02 | 初始相位差距很大          | 限制速度尖峰与倒放            |
| SYNC-03 | 0.98 / 0.02 循环边界  | 周期展开是否正确             |
| SYNC-04 | Idle + Walk + Run | 非周期 Idle 不拉慢步态       |
| SYNC-05 | 八方向 Strafe        | 方向切换后仍然正确落脚          |
| SYNC-06 | 非均匀 Foot Marker   | 语义同步能否改善姿态           |
| SYNC-07 | Run→Stop→Idle     | 进入停止动作时保留脚步语义        |
| SYNC-08 | 嵌套 1D/2D Mixer    | 不重复同步、不出现权威冲突        |
| SYNC-09 | HitStop、慢动作、倒放    | 时间同步数值稳定性            |
| SYNC-10 | 1–100 个角色         | CPU、GC、活动 Clip 与性能差异 |

这里我会重点对比三种结果：原始时间各自推进、Animancer 式归一化同步、我们自己设计的限速或 Marker 同步。

必须用相同动画素材、同一角色和同一 KCC 速度，才能判断新方案是否真正改善了运动表现。

### 八、本轮交付与架构结论

本轮已经完成：

* 实际检查 v8.0.0 的 Mixer 和同步相关源代码。

* 还原主要同步数学公式与时间更新链路。

* 验证不同长度动画的同步速度计算。

* 区分持续 Mixer Sync 与一次性 TimeSynchronizer。

* 设计 Normalized Sync、Marker Phase Sync 和同步所有权的候选架构。

* 规划 10 项 Unity 实验，尚未执行运行时性能或视觉测试。

Animancer Pro 8.0 · 第五轮完整技术报告

Markdown · 约 20 KB · 源码定位、数学复算、架构选型、Foot Marker 与测试矩阵

下载第五轮完整技术报告

### 本轮新增架构决策

| ADR     | 命题                          | 当前状态 |
| ------- | --------------------------- | ---- |
| ADR-020 | 同步 API 与 SyncGroup 所有权      | 初步提出 |
| ADR-021 | 归一化同步及大误差捕获策略               | 待实验  |
| ADR-022 | Foot Marker 相位数据与 Editor 烘焙 | 待实验  |
| ADR-023 | 播放速度、步频与 KCC 速度解耦           | 初步提出 |
| ADR-024 | 步态事件和脚步音效的去重权威              | 初步提出 |
| ADR-025 | Stop/Pivot/Idle 相位衔接        | 后续专题 |

第五轮最重要的结论是：一个好的动画系统应该明确区分“权重是否正确”“姿态相位是否正确”和“实际移动是否正确”。

Animancer 8.0 为前两项中的基础工作提供了成熟机制，但对于复杂的 Foot Phase、脚掌落地稳定性和跑步滑步，我们仍然需要扩展独立模块与调试工具。

下一正式轮按照既定大纲，应当是第六轮：Layer + WeightedMask + Animation Jobs 深度剖析，重点研究蓄力时局部覆盖、释放时全身接管、骨骼权重渐变、IK 执行顺序，以及这些能力如何与本轮的下半身步态同步系统共同工作。

思考了 7m 15s

### Animancer Pro 8.0 源码剖析 · 第六轮

Layer / WeightedMask / Animation C# Jobs / 全身动作接管 / Root Motion / IK 执行顺序

本轮继续推进我们之前制定的十轮研究计划，重点解决：

如何让一个角色在移动、攻击、蓄力、受击、瞄准等多种动作同时存在时，各部分骨骼得到正确的姿态，并在状态切换时保持动作连续性？

这涉及四种不同的权重：

* State Weight：同一动画层内，各播放状态的混合权重。

* Layer Weight：一个动画层相对其他层的整体影响。

* Bone Mask Weight：该层具体影响哪些骨骼，以及影响多少。

* Constraint Weight：IK、LookAt 等姿态约束对结果施加多少修正。

这四种权重不能混为一谈。特别是，上半身动画层权重为 100%，不代表它必须控制全身骨骼。

### 一、本轮源码的关键发现

我重新解包了你上传的 `Animancer Pro v8.0.0.unitypackage`，并核对了实际实现。

| 源码模块                    | 确认的机制                                | 需要讨论的局限                     |
| ----------------------- | ------------------------------------ | --------------------------- |
| AnimancerLayerMixerList | 基于 Unity AnimationLayerMixerPlayable | AvatarMask 与 Additive 的配置能力 |
| AnimancerLayer          | 每层管理独立播放状态、权重和过渡                     | 跨层播放、状态实例及时间一致性             |
| WeightedMaskLayerList   | 自定义 AnimationScriptPlayable          | v8.0 仅实现 Base + 1 个覆盖层      |
| WeightedMaskMixerJob    | 按骨骼混合局部位置与旋转                         | 未实现逐骨骼缩放、Additive 和多覆盖层     |
| WeightedMaskLayers      | 可配置骨骼权重组及渐变                          | 权重组中断、资源验证和实时编辑             |
| LayeredAnimationManager | 示例中实现局部动作转全身动作                       | 不是完整的蓄力攻击控制框架               |

其中最重要的发现是：

Animancer 8.0 的 WeightedMask 是一个双层骨骼混合器，而不是通用无限层姿态计算框架。

具体来说，`WeightedMaskMixerJob.ProcessAnimation()` 只读取第 0、1 两个输入动画流，为所有绑定的骨骼分别混合位置和旋转。

它的局部混合可以简化为：

\\alpha_b=W_{\\text{layer}}\\cdot M_bp_b=\\operatorname{Lerp}(p_{0b},p_{1b},\\alpha_b)q_b=\\operatorname{Slerp}(q_{0b},q_{1b},\\alpha_b)

这里 是骨骼 的 Mask 权重。

更值得注意的是，该版本的 Root Motion 没有采用同一套逐骨骼 Mask 计算，而是根据覆盖层整体权重混合两个输入流的根运动线速度与角速度。

这对你的 ARPG 角色十分关键：让上半身蓄力攻击，不应该意外改变下半身的实际移动轨迹。

源码依据：`WeightedMaskMixerJob.cs:16–81`、`WeightedMaskLayerList.cs:10–19, 59–94`。

这也是我们需要独立设计 Root Motion Policy 的直接理由，而不能简单认为骨骼 Mask 自动解决所有运动冲突。

### 二、场景研究：蓄力时奔跑，松手后全身攻击

![으랴 : 마비노기영웅전](https://images.openai.com/static-rsc-4/OtQmLwU6Lxb3nfi5tewThDO44VaFoEPEroX9t81qTiaA-9u6Eh4nZbS9Zby1gBso_vrBbz5pQIfF9X8R-skXpksfkk3dyP2Fri1t1G3LNVR-0Wuqk9lF8W9cRRDJitykys2OEtD7I_TImawVwxL8Gqr6LUPDGBqIqkUTHNI5-SiUxPR3VQJH_Zk3HEEiqMqo?purpose=fullsize)

阶段 A：移动蓄力

腿部继续跑步，上半身蓄力。

![觉醒者：遗忘之誓/The Awakener: Forgotten Oath_酷玩游戏](https://images.openai.com/static-rsc-4/wW4DnKsr3NiKXUKlzWWBdUQ8ZxjIqRlch6B7G-HK7rhlooS6zb74nJSKmR6ijNMq6EiqDwQ0Hw7B8Ubg6XtcB3XIrLSqBE0qbtay9d80eKR_uRfk0RgCzL6RndtfHW5UaLY1OiOIgRcELnAztqvjg4lTFYJLb1i78T0KE-To04qguDMg3x6tM-1v0C_0en9-?purpose=fullsize)

阶段 B：全身释放

骨盆、双腿、躯干和手臂共同完成重击。

动作场景参考图，用于说明姿态需求，不是 Animancer 源码的运行截图。

### 2.1 第一阶段：移动 + 上半身蓄力

最基础的 Graph 可以是：

Base Layer

Walk / Run BlendSpace

Upper Layer

Charge Hold

Layer Mixer + Upper-Body Mask

下半身保持 Locomotion，上半身叠加蓄力姿态

最终角色姿态

但一个二值 AvatarMask 的限制是：腰部要么受蓄力影响，要么不受影响，无法给腰椎 20%、胸椎 80% 这种平滑的影响强度。

这也是 WeightedMask 的价值。

### 2.2 逐骨骼权重渐变

假设蓄力动作对不同骨骼的影响如下：

交互示意：局部蓄力 → 全身接管

0%

骨盆

0%

双腿

0%

腰椎

20%

胸椎

80%

双臂

100%

移动蓄力全身攻击接管

这里演示的是覆盖动画对各骨骼的最终有效影响。实际系统还要同时考虑 Action Layer 的整体权重、播放中的 Clip 和 Root Motion。

对应的权重渐变数学为：

M_b(t)=(1-f(t))M_b^{\\text{Charge}}
+f(t)M_b^{\\text{Release}}

如果释放时要求全身接管，则：

M_b^{\\text{Release}}=1

这样上半身原本已经接近 100% 的骨骼变化较小，而双腿、骨盆逐渐从 Locomotion 转交给攻击动作。

### 2.3 为什么不能简单把 Mask 调到全身就结束？

因为 Mask 只规定谁控制骨骼，没有规定正在播放什么姿态。

如果上层仍然播放 `ChargeHold`，我们把双腿的权重调到 100%，角色双腿可能转向蓄力动画本身的腿部姿态，而不是释放攻击的腿部动作。

因此正确的请求应该同时包含：

* 将上层动作从 `ChargeHold` 过渡到 `ReleaseAttack`。

* 让腿部与骨盆逐步受 `ReleaseAttack` 控制。

* 维护切换过程中的动画时间、姿态和过渡关系。

* 将移动权限交还给战斗系统决定。

* 根据动作的运动策略处理 Root Motion 和 KCC。

而且不能只依靠统一的 Layer Weight。若上半身本来已经稳定蓄力，直接淡出整个覆盖层，又在另一层淡入攻击，可能引入不必要的手臂姿态变化。

### 2.4 现成技术应该怎样选择？

| 方案                            | 优点                       | 局限                               |
| ----------------------------- | ------------------------ | -------------------------------- |
| Unity LayerMixer + AvatarMask | 简单、成熟、维护成本低              | 不支持逐骨骼连续权重                       |
| Animancer 式双层 WeightedMask    | 腰部和四肢可平滑交接               | v8.0 仅两个输入层                      |
| 自研通用多层 WeightedMask Job       | 逐骨骼控制灵活，能扩展多个覆盖层         | 性能、混合顺序、Additive、Root Motion 更复杂 |
| 双轨道同动作时间对齐                    | 容易使用内置 LayerMixer 实现全身过渡 | 可能需要额外播放实例与时间同步                  |

我的初步选择：基础插件默认使用 Unity LayerMixer；高级模块再提供多层 WeightedMask。

不必让每个用户为了一个简单的上半身射击动作，都承担完整自定义骨骼求解框架的复杂度。

### 三、源代码中一个值得保留的设计：骨骼权重组

![Animancer - Weighted Mask Layers](https://images.openai.com/static-rsc-4/ulixXp5Fk6A6gB1qtWch-p-vr1zQeslRi1cI2CWWROOYNUACGyK4d9Moes44dq3K0e6pVrASNxF7f-SMdlpgb1KZFRW-xuN8GFXlhG27H_aI2XOQnL8QvUw1mnmJr6EWe8nxuK6oAVY_H1fyl8r9_zp5kN2_oPg1-G5KL08-3gB4xSV92TguACcFgXhKPMgd?purpose=fullsize)

Animancer 官方 Weighted Mask 编辑窗口。按骨骼树组织多组权重，可配置并切换不同的权重预设。Weighted Mask Layers

Animancer 8.0 在 `WeightedMaskLayersDefinition` 中使用骨骼列表与一维权重数组，按组顺序保存配置。

`WeightedMaskLayers.FadeWeights()` 则会记录当前权重，并向指定预设插值。

对应源码：

* `WeightedMaskLayersDefinition.cs:25–63`

* `WeightedMaskLayers.cs:77–113`

* `WeightedMaskLayers.cs:138–218`

这让我们可以建立：

| 预设          | 使用场景         |
| ----------- | ------------ |
| FullBody    | 全身攻击、处决、特殊动作 |
| UpperBody   | 移动时蓄力、挥剑、开火  |
| Aim         | 上半身瞄准、保持枪口方向 |
| LeftArm     | 单独左手动作       |
| RightArm    | 单独右手动作       |
| HitReaction | 局部受击覆盖       |

技术收益在于：不用每帧逐根骨骼写控制代码，动画作者直接选择或渐变到一个已有预设。

但自研插件应该进一步改良数据设计。

Animancer 8.0 的这部分配置直接存放了 `Transform` 引用。对于跨角色复用的商业插件，更适合将 Mask 数据与具体角色实例拆开：

```text
BoneMaskProfile Asset
├── Skeleton / Semantic Bone IDs
├── Weight Presets
├── Per-Bone Weights
└── Default Transition Curves
             │
             ▼
Runtime Skeleton Binding
├── Resolve Bone IDs
├── Validate Hierarchy
├── Bind Stream Handles
└── Native Weight Buffers
```

这样一套 `UpperBody` 预设就有机会在多个兼容角色上复用，而不是必须保存某个 Scene 里具体角色骨骼对象的引用。

不过这也带来了新问题：同样名为 `Spine` 的骨骼，不一定在所有角色中拥有相同的结构。因此需要定义骨骼语义、Avatar 类型和映射失败时的行为，不能只靠 Transform 名称匹配。

### 四、Root Motion：本轮最值得警惕的隐藏问题

考虑以下配置：

| 参数           | 当前值             |
| ------------ | --------------- |
| Base Layer   | Run，权重 1        |
| Action Layer | ChargeHold，权重 1 |
| Hips 骨骼 Mask | 0               |
| 双腿骨骼 Mask    | 0               |
| 双臂骨骼 Mask    | 1               |

你会期待角色：

* 下半身继续跑步。

* 上半身保持蓄力姿态。

* 实际移动仍来自 Run。

但 v8.0 自定义 `WeightedMaskMixerJob.ProcessRootMotion()` 的主要行为是：

v_{\\text{root}}=(1-W)v_{\\text{base}}+Wv_{\\text{action}}

其中 是覆盖层权重，并不是骨盆的 Mask 权重。

假如 `ChargeHold` 动画也包含 Root Motion，或者它的根运动与 Run 不同，就有可能产生视觉上腿仍在跑、根运动却受蓄力动画控制的情况。

最终是否实际改变角色的位置，还取决于 `Animator.applyRootMotion`、`OnAnimatorMove` 和角色控制器如何消费根运动。

这一点不能只靠修改骨骼权重解决。

我建议把 Root Motion 单独设计成可选策略：

```csharp
public enum RootMotionPolicy
{
    BaseOnly,
    ExplicitSource,
    WeightedSources,
    ExternalKCC
}
```

对于你的蓄力攻击，建议：

* 蓄力移动：`BaseOnly`，仍使用 Locomotion 运动来源。

* 全身重击：切换到明确的攻击运动来源，或由技能 MotionProfile 提交移动请求。

* 攻击结束：重新交回 KCC 正常移动逻辑。

还发现一个重要版本差异：Animancer 官方在 v8.3.0（2026 年 3 月 28 日） 新增了 Weighted Mask Layers 的 Root Motion 权重控制功能。说明我们研究的确实是 v8.0 的版本限制，不应把它误认为 Animancer 至今没有解决。Animancer v8.3

### 五、Animation Jobs 与 IK：如何安排姿态处理顺序？

我建议优先实验以下管线：

建议的姿态计算流水线

01

Clip Sampling

AnimationClip、BlendSpace 采样

02

Layer Composition

Override、Additive、Bone Mask

03

Pose Inertialization

可选历史姿态修正

04

Rigging / IK

手部、脚部、瞄准约束

05

Animation Output

向 Animator 输出最终姿态

这是供实验验证的候选拓扑；Root Motion、事件调度与角色碰撞另外建立管线。

### 为什么优先把 IK 放在动画混合后？

假设角色在斜坡上奔跑，同时做上半身蓄力。

如果先执行 Foot IK，把双脚修正到地面，然后再进行其他大幅度的全身姿态融合，后续混合可能重新移动已经定位好的脚掌。

将 Foot IK 安排在主要姿态混合之后，可以让它针对最新的姿态和地形数据工作。

但也不能将所有 IK 一律放到最后。例如手部武器 IK、Aim Rig、Inertialization、Root Motion Warping 之间可能存在相互依赖。

因此应该有可配置的处理阶段，但不应该允许用户任意连线构造无法验证的执行顺序。

### 直接利用 Unity Animation Rigging

Unity 的 `RigBuilder` 有一个很适合我们使用的 API：

```csharp
rigBuilder.Build(playableGraph);
```

它允许在已有的 `PlayableGraph` 内构建 Rigging 节点，而不是必须创建第二套互相独立的动画图。手动求值的集成方式还需要正确调用 `SyncLayers()`。1.3.0

这是一个非常有价值的技术选型：不重写成熟的骨骼约束 Solver，只为它提供统一的 Graph 生命周期、数据配置和可视化操作。

### 六、性能：自定义 Animation Job 真的更先进吗？

不能仅凭使用 `IAnimationJob`、`NativeArray` 就认为性能必然更好。

检查 v8.0 的 `WeightedMaskLayerList.cs:64–84` 后，我确认它会获取 Animator 子层级中的 Transform，并为排除根对象后的每个 Transform 绑定一个 `TransformStreamHandle`。

`WeightedMaskMixerJob.ProcessAnimation()` 则遍历这些句柄，分别处理本地位置与旋转。

对于单角色的单次双层混合，骨骼处理成本大体随绑定 Transform 数量线性增长：

T_{\\text{weighted}}\\propto O(B)

其中 是参与处理的 Transform 数量。

这还没有算上 Clip 采样、动画流准备、其他层、IK、蒙皮与渲染的成本。

因此真正要测量的是以下几个部分：

| 测量项目               | 为什么重要                |
| ------------------ | -------------------- |
| Layer Mixer CPU    | 验证内置与自定义 Job 的实际差异   |
| Animation Sampling | 活跃 Clip 越多可能越贵       |
| Job Scheduling     | 小规模角色可能被调度开销抵消收益     |
| Native Memory      | 多角色各自拥有骨骼句柄和权重缓冲区    |
| GC Alloc           | 检查是否在热路径中分配托管对象      |
| Rigging Cost       | 约束数量与更新频率的代价         |
| Graph Rebuild      | 换角色、换 Avatar、重新绑定的成本 |

尤其需要注意 NativeArray 和 TransformStreamHandle 的所有权。

Animancer 8.0 已经使用 Graph 的 `Disposables` 集中清理自定义 Job 的 NativeArray，不能把它描述成缺乏生命周期管理的旧式代码。

我们可以做得更完善的地方是：明确 GraphOwner、SkeletonBinding 和 NativeBuffer 的关系，对角色销毁、Avatar 替换、编辑器退出预览建立自动化测试。

另外，v8.0 的 WeightedMask Job 未显式处理骨骼缩放通道。未来如果要支持缩放动画，需要单独测试和定义缩放的混合语义。

### 七、这轮形成的架构决策

| ADR     | 命题                      | 初步结论                            |
| ------- | ----------------------- | ------------------------------- |
| ADR-026 | 内置 LayerMixer 还是自研      | 内置默认，自研 Weighted 可选             |
| ADR-027 | 多层 Bone Mask 如何叠加       | 有序 Override，Additive 单独定义       |
| ADR-028 | Mask 如何跨骨架复用            | 骨骼语义 ID + 运行时绑定                 |
| ADR-029 | Root Motion 由谁控制        | 必须拥有独立 Policy                   |
| ADR-030 | 蓄力→全身攻击                 | 先验证双轨道接管，再开发动态全身 Mask           |
| ADR-031 | IK 与 Inertialization 顺序 | 默认 Layer→Inertialization→IK，待实验 |
| ADR-032 | Animation Jobs 与性能      | 明确 Native 生命周期，用 Profiler 决策    |

这些仍然是架构候选，不代表经过 Unity 验证的最终实现方案。

### 八、第六轮的 Unity 实验安排

首批最有价值的实验，我会优先排序为：

LAYER-01

奔跑 + 上半身蓄力

检查腿部、骨盆和脊柱是否受到正确覆盖

LAYER-02

蓄力释放全身攻击

检查骨骼接管、动画时间和姿态连续性

LAYER-03

Root Motion 来源冲突

验证上身动作是否改变实际移动来源

LAYER-04

连续中断

Charge → Release → Dodge → Hit，检查权重残留

LAYER-05

动画层 + IK

验证支撑脚与握剑手在不同执行顺序下的稳定性

LAYER-06

50 / 100 个角色

比较官方 LayerMixer 与自定义 Job 的性能

完整报告中另外包含 Additive、Avatar 替换、缺失骨骼、Native 资源释放等实验，共计 10 项。

### 九、本轮技术报告

已将本轮源码定位、数学公式、蓄力攻击场景、不同技术选型的收益、Root Motion 陷阱、IK 管线和自动化测试整理为独立报告。

Animancer Pro 8.0 · 第六轮技术评审

Layer / WeightedMask / Animation Jobs

Markdown · 源码行号 · 数学模型 · 7 项 ADR · 10 项实验

下载第六轮完整技术报告

本轮最重要的架构结论：动画分层的核心不只是“身体哪里播放哪个动作”，而是让每个动作来源在姿态、时间、权重、根运动和约束方面拥有明确的控制范围。

这一轮已完成真实源码静态核对与官方 API 文档研究，尚未进行 Unity 运行时验证。

按照我们的既定路线，下一轮将进入 第七轮：Animation Events + TransitionLibrary 源码深挖，重点研究动画事件语义、持续事件窗口、动作中断时的事件失效、技能取消和过渡规则矩阵，为你的 ARPG 连段系统和动画时间轴编辑器提供架构依据。

	Q：
我似乎没有看到我感兴趣的点，就是如何编辑骨骼到分层，有人说unity定义大腿根部还是臀部属于上半身，导致了很多动画分层非常的别扭  
此外，是否动画必须启用root motion  
我原来的arpg框架中，动画的位移总是外包给motion profile以控制位移大小方向（zxy三轴）

思考了 2m 23s

你指出了第六轮评审里一个很重要的遗漏：我们讨论了 Animation Layer 和 WeightedMask 的计算原理，却没有深入解决骨骼到底如何划分到不同动画层，以及怎样在编辑器里直观地修改每根骨骼的控制权重。

而且你对 Root Motion 的疑问也很关键。

我重新检查了你上传的 Animancer Pro 8.0.0 中的 Mask 编辑器、骨骼绑定和 Root Motion 相关源码，并核对了 Unity 6 的官方文档。

先给出三个结论：

* Unity 的 Humanoid AvatarMask 确实存在骨盆归属容易引起问题的情况。 它把 `Hips`、`Spine`、`Chest` 归在 `Body` 这一组，而不是将骨盆单独划归下半身。

* Animancer Pro 8.0 已经提供逐根骨骼编辑权重的窗口。 可以不受 Humanoid 简化身体分区的限制，分别设置骨盆、脊柱、双腿和双臂的影响权重。

* 你的 ARPG 不需要启用 Root Motion 来驱动角色位移。 保留 MotionProfile 控制 X/Y/Z 位移、KCC 处理实际运动，是完全合理的设计。我甚至倾向于继续把它作为你战斗模板的默认方案。

下面具体解释。

### 一、为什么 Unity 的上半身动画层会影响臀部和大腿？

### 1\. Unity 的 Humanoid 身体分区确实比较粗

![【Unity动画分层】Avatar Mask实现上本身挥刀，下半身走路_unity animator mask-CSDN博客](https://images.openai.com/static-rsc-4/Nz8RjCvBM3epvzP6NrPkoif6kXuiZ6TjydWQN3vmS0RX6XtrFEwBEk0wjBaTsiaLx-Sj3KKlwqnRIsN4ciBIzuK5V-jVNwwqtDftWFhKvzAhMp5a8xM4XNF9bBtiqQDvYxDevwojzjOPTVhg2acp8Vaa3Y1SkE0ntCLiAacnmjRb2YD4LOOpVrCzbOTQaHpf?purpose=fullsize)

Unity AvatarMask 的 Humanoid 模式

这张图中的绿色部分允许覆盖动画控制，红色部分则排除对应动画的影响。

它很适合快速设置上半身挥剑、下半身走路，但不能在人体图形里对每根腰椎、骨盆和大腿骨骼分别设置权重。

我核对了 Unity 官方 `AvatarMaskBodyPart` 定义：

| Unity 身体分组         | 包含的骨骼                                 |
| ------------------ | ------------------------------------- |
| Root               | 根运动对应部分                               |
| Body               | Hips、Spine、Chest                      |
| LeftLeg            | LeftUpperLeg、LeftLowerLeg、LeftFoot    |
| RightLeg           | RightUpperLeg、RightLowerLeg、RightFoot |
| LeftArm / RightArm | 肩、上臂、前臂、手等                            |

这并不是社区的猜测，而是 Unity 官方源码对 `AvatarMaskBodyPart` 的明确说明。GitHub

所以你听到的说法需要稍作修正：

并非 Unity 把大腿骨 `UpperLeg` 算成上半身，而是骨盆 `Hips` 与脊柱被放进同一个 Body 分区。

问题就出在 Hips。

### 2\. 为什么 Hips 会严重影响上下半身分层？

看一下常见的人形骨架结构：

人形骨骼层级关系

这是简化的骨骼拓扑，实际人物还存在 Chest、UpperChest、肩、脚掌及更多骨骼。

问题是：Hips 往往是躯干和双腿共同的父节点。

假设：

* Base Layer 播放 Run。

* Upper Layer 播放 ChargeHold。

* Upper Layer 控制整个 Body，包括 Hips。

* LeftLeg 和 RightLeg 仍由 Run 控制。

那么即使腿骨自身使用 Run 的局部旋转，Hips 的变化仍然会影响两条腿的世界空间位置。

数学上：

M_{\\text{Foot}}^{world}
=
M_{\\text{Root}}
M_{\\text{Hips}}
M_{\\text{Leg}}
M_{\\text{Foot}}

如果覆盖动画修改了 ，后续所有子骨骼都会受到影响。

所以可能出现：

* 奔跑时骨盆突然向前倾斜，双腿跟着改变位置。

* 上半身蓄力导致人物整体重心下降。

* 脚部 IK 不得不补偿较大的骨盆位移。

* 腿部看似仍在播放 Run，但脚掌出现滑动或穿地。

这也是为什么不能简单用“胸部以上属于上半身、以下属于下半身”来设计高级动画系统。

骨盆需要被视为一个独立的姿态控制区域。

### 二、Animancer 8.0 到底怎样逐根骨骼编辑？

这个功能在你上传的 Package 中已经存在。

官方功能说明：[Animancer Weighted Mask Layers](https://kybernetik.com.au/animancer/docs/manual/blending/layers/weighted/?utm_source=chatgpt.com)

![Animancer - Weighted Mask Layers](https://images.openai.com/static-rsc-4/ulixXp5Fk6A6gB1qtWch-p-vr1zQeslRi1cI2CWWROOYNUACGyK4d9Moes44dq3K0e6pVrASNxF7f-SMdlpgb1KZFRW-xuN8GFXlhG27H_aI2XOQnL8QvUw1mnmJr6EWe8nxuK6oAVY_H1fyl8r9_zp5kN2_oPg1-G5KL08-3gB4xSV92TguACcFgXhKPMgd?purpose=fullsize)

### 1\. 你可以直接在 Animancer 里尝试

按照官方操作方式：

* 给拥有 Animancer 的角色添加 `WeightedMaskLayers` 组件，并关联正确的 `AnimancerComponent`。

* 在 Inspector 中找到该组件的 Definition，点击 Edit。

* 编辑器会展示角色的 `Transform` 骨骼树。

* 使用 `?` 列选中需要配置的骨骼。

* 使用 `Add Group` 创建多组骨骼权重。

* 每组分别为骨骼输入 `0–1` 的权重。

其中：

* `0`：完全使用 Base Layer。

* `1`：完全使用覆盖层。

* `0.5`：Base 与覆盖层各占一半。

* 组与组之间可以使用 `FadeWeights()` 进行渐变。Weighted Mask Layers

我核对了你包内的三个具体源码：

| 文件                                    | 核心作用                         |
| ------------------------------------- | ---------------------------- |
| WeightedMaskLayersDefinitionWindow.cs | 骨骼树、权重表格、增加和删除 Group         |
| WeightedMaskLayersDefinition.cs       | 保存 Transform 列表及每个 Group 的权重 |
| WeightedMaskLayers.cs                 | 将配置写入运行时，并支持组间渐变             |

编辑窗口确实使用 `TreeView`，而且支持添加骨骼、编辑浮点权重与 Undo。

所以你希望的“编辑哪些骨骼属于哪一个动画层”，Animancer 8.0 已经解决了基础问题，只是它使用的是列表式权重编辑器，不是你设想的直接在三维角色骨架上涂抹、着色的可视化工具。

另外，这个 v8.0 实现只支持 Base + 一个覆盖层，不能把它误认为任意数量的逐骨骼动画层系统。

### 三、怎样正确划分骨盆、脊柱和双腿？

我建议先建立几组标准的骨骼权重预设，然后在实际动画中调整。

示例：UpperBody Charge Mask

覆盖层影响权重

Hips / 骨盆

0%

Spine / 下脊柱

20%

Chest / 胸椎

85%

Left/Right UpperLeg、LowerLeg、Foot

0%

UpperChest、双肩、双臂、双手

100%

当前预设：骨盆由 基础移动层完全控制，胸椎由蓄力层影响 85%。这种设置通常更有利于维持下半身的奔跑运动。

交互值用于说明权重配置，不是真实播放中的姿态模拟。最终应通过骨骼可视化和 Foot Sliding Debugger 验证。

这套方案的设计思想是：

不要给“上半身”一个粗糙的开关，而是让影响强度沿着骨骼链逐渐变化。

例如蓄力挥剑：

* 骨盆优先保留跑步动作。

* 下脊柱接受少量蓄力旋转。

* 上脊柱逐渐更多地接受蓄力姿态。

* 双臂完全使用蓄力动作。

这样人物就不会突然从腰部被硬生生分成两半。

不过有两个限制必须说明。

第一，骨盆保持 Base Layer 并不意味着上半身可以任意扭转。大幅度蓄力动作仍可能需要腿部配合或者全身姿态修正。

第二，我在 Animancer 8.0 源码中发现了一个值得特别注意的默认行为：

`WeightedMaskLayerList.cs:74–82` 初始化时，会把所有绑定骨骼的权重设置为 `1`。而 `WeightedMaskLayers.SetWeights()` 只会覆盖 Definition 中明确列出的骨骼。

这意味着：没有列入 Definition 的骨骼，不应被理解为默认权重为 0。

所以你要在这个版本中创建真正的上半身覆盖配置，应明确检查 Hips、双腿和其他不希望被覆盖的骨骼是否都被设置为 0。否则可能出现意料之外的全身覆盖。

这比仅仅讨论“骨盆属于哪个分组”更直接地影响实际编辑效果。

### 对我们自己的插件，应该怎样升级编辑器？

我建议提供两种并行的编辑方式。

Bone Mask Authoring Editor — 建议界面结构

骨骼树

搜索、批量选择、设置子骨骼

Root

Hips

Spine

Chest

UpperChest

LeftUpperLeg

RightUpperLeg

骨架预览

按权重着色、点击骨骼编辑

Presets

UpperBody / FullBody / Aim / LeftArm / RightArm / Custom

概念示意。真正实现时，预览应绑定实际角色骨架，而不是固定的人形图。

还应该具备这些关键功能：按照骨骼链批量设权重、设置父骨骼但排除指定子骨骼、复制镜像左右骨骼配置、显示原始与最终姿态差异、在过渡中实时查看有效权重。

并且一定要区分三层概念：

* 分层控制权重：谁拥有这根骨骼的控制权。

* 骨骼层级继承：父骨骼发生变换时，子骨骼世界姿态如何变化。

* IK 约束：最终手脚能否满足实际空间位置要求。

一个合格的 Mask Editor 应该同时帮助用户观察这三个因素，而不是只显示浮点数字。

### 四、Root Motion 必须启用吗？

完全不需要。

即使你使用：

* Animancer

* Unity Playables

* AnimationMixerPlayable

* AnimationLayerMixerPlayable

* AnimationScriptPlayable

* Animation Rigging

也不意味着必须让动画驱动角色 GameObject 的位移。

Unity 官方把 Root Motion 定义为由动画数据驱动角色对象位移的机制，并允许通过 `Animator.applyRootMotion` 控制是否自动应用。Unity Editor

你过去的设计：

```text
AnimationClip
    ↓
负责骨骼姿态
    ↓
AnimationMixer / Layers
    ↓
Animator / Skeleton

MotionProfile
    ↓
负责技能位移轨迹
    ↓
KCC Sweep + Slide
    ↓
Character World Position
```

这是一种合理且清晰的分工。

对于动作游戏，尤其是你需要精确控制攻击距离、突进速度、闪避位移、击退和碰撞的 ARPG，我更推荐继续采用这种设计。

### 1\. Root Motion、In-Place 和 MotionProfile 的区别

| 方式               | 动画负责        | 角色移动负责                         |
| ---------------- | ----------- | ------------------------------ |
| Root Motion 驱动   | 骨骼姿态 + 移动增量 | 消费动画位移并处理碰撞                    |
| In-Place 动画      | 骨骼姿态        | Gameplay / CharacterController |
| MotionProfile 驱动 | 骨骼姿态        | MotionProfile + KCC            |

你的系统属于后两者的组合。

这里需要特别说明：

关闭 Root Motion 不意味着角色必然变成正确的 In-Place 动画。

如果原始攻击 Clip 包含很大的根骨位移，即使 Animator 不再驱动角色 GameObject，骨架也可能相对碰撞胶囊产生明显偏移，具体取决于动画导入和骨骼结构。

因此需要正确设置 Unity 动画导入中的 Root Transform Rotation、Position Y、Position XZ，以及必要时提取并去除动画中的整体运动。

![2.5 Setting the Root Motion of imported Animation Clips - Unity Learn](https://images.openai.com/static-rsc-4/4jrgGgUpFzOhUyiaAXPNI4b4JYh0MtMB_1NC65jog_rts8G9vkeopiMR0qOe7yITwfiOJT2Z1b_ffMphR4lUgdtnkxIxSOM4XTP_Jo99zEWKOwJNXPegKOP4r_r-ikyqfPVAJIbxcUprWn0ck_XCHSkmp4BJWlwdr2eN3Nk4e_cIUeQ4ZgT4ch0iGEYvfnMF?purpose=fullsize)

Unity 的 `Bake Into Pose` 决定部分运动信息保留在姿态中还是用于 Root Transform，具体行为取决于通道和 Humanoid/Generic 类型。Unity Editor

### 五、你的 X/Y/Z MotionProfile 应当怎样保留并升级？

我重新查看了你上传的三轴 MotionProfile 资料。它主要讨论如何从动画位移采样数据中提取、简化和拟合连续曲线，并强调避免过多关键帧导致曲线像多个小型 EaseInOut 拼接。

这份资料没有包含完整运行时代码或曲线字段定义，因此下面属于结合你描述的现有架构提出的升级方案，不是声称原始源码已经如此实现。

### 1\. 我建议继续让 MotionProfile 做位移权威

独立运动来源与动画姿态结构

Animation Runtime

Clip / Fade / Layer / Mask

MotionProfile

X / Y / Z 曲线与运动幅度

Action Timeline / Shared Time Source

动画时间、运动时间、事件时间协调

Motion Composer → KCC

生成期望位移 · 碰撞求解 · 得到实际位移

Character Transform + Pose Correction

必要时修正脚部、Root Offset、姿态

重点不是某条曲线使用 `AnimationCurve` 还是自己实现样条，而是三轴曲线到底代表速度、位移还是加速度。

这必须在重制版里有唯一、明确的定义。

例如如果曲线表示累计位移，设三个函数：

D_x(u),\\quad D_y(u),\\quad D_z(u)

其中 是统一的动作时间。

本帧局部位移增量为：

\\Delta\\mathbf p_{\\text{local}}
=
\\begin{bmatrix}
D_x(u_1)-D_x(u_0)\\\\
D_y(u_1)-D_y(u_0)\\\\
D_z(u_1)-D_z(u_0)
\\end{bmatrix}

再根据需要使用角色朝向或动作锁定方向旋转：

\\Delta\\mathbf p_{\\text{world}}
=
R(\\psi)\\Delta\\mathbf p_{\\text{local}}

最后交给 KCC，计算真实可以执行的运动。

这里的优点非常明显：

* MotionProfile 可以独立放大或缩小攻击距离。

* 可以调整技能的横移、前冲、上升和下降曲线。

* 动作播放速度改变时，可以同步推进位移时间。

* KCC 可以在角色撞墙时限制运动。

* 不需要让 Root Motion 决定攻击距离。

但有三个技术细节值得特别注意。

### 2\. 不能让同一轴出现两个位移权威

比如跳跃时：

* KCC 根据重力计算 Y 速度。

* MotionProfile 也在计算 Y 位移。

如果无条件把二者相加，可能使角色腾空距离异常。

所以每个运动来源应当声明自己的轴控制策略，如 `Override`、`Additive`、`Ignored`，并明确适用时段。

例如普通 Jump 的 Y 轴交给重力与跳跃速度；特殊升龙攻击的 Y 轴可以在指定时间窗口由技能 MotionProfile 接管。

### 3\. 动画时间与位移时间必须一致

例如攻击由 1 秒加速到 0.5 秒播放完成。

如果动画加速了，但 MotionProfile 仍然按照独立的 1 秒计时，可能出现：

* 挥剑已经结束，人物仍在前冲。

* 动作已经进入后摇，位移还处于起始阶段。

* 取消攻击时，残留位移继续执行。

因此我建议引入统一的 `ActionClock`，使姿态、事件、技能位移共用明确的动作时间语义。

但不要直接把所有动画状态都绑定到一个全局时间值。Locomotion 的步态循环和攻击动作可以拥有不同的时钟，通过动作控制层协调。

### 4\. 三轴位移之外，还需要考虑旋转

你的 X/Y/Z 曲线能够表达平移，但像：

* 原地转身。

* 180° Pivot。

* 带追踪修正的突刺。

* 转体挥剑。

还可能需要独立的 Yaw 旋转控制。

因此可以考虑可选的 `RotationProfile` 或 `OrientationPolicy`，而不是强制所有动画使用根骨旋转。

### 六、我对重制版的技术选择

我建议重新定义两项彼此独立的策略。

Bone Mask Policy 负责骨骼控制权：

```text
Base Locomotion
    +
UpperBody Charge
    +
Bone Mask Profile
    ↓
Layered Pose
```

Motion Source Policy 负责角色位移权：

```text
Locomotion Velocity
Skill MotionProfile
Optional Extracted Root Motion
External Impulse
    ↓
Motion Arbitration
    ↓
KCC
```

这样即使角色进行全身攻击，全身动画覆盖率为 100% 也不意味着必须使用 Root Motion。

反过来，上半身动画层也不意味着一定不能提供位移请求；它可以包含特殊运动数据，只是是否接受这些运动必须由运动控制策略决定。

这正好避免一个容易出错的设计：

> 动画层权重越高，就自动拥有越大的 Root Motion 控制权。

对于你的框架，这种隐式规则不合适。

### 建议先验证的三个实验

| 实验        | 测试内容                            | 期望结果                      |
| --------- | ------------------------------- | ------------------------- |
| MASK-01   | Run + Charge，比较 Hips 权重 0、0.5、1 | 清楚观察骨盆与支撑脚如何变化            |
| MASK-02   | UpperBody → FullBody Attack     | 全身骨骼接管时保持合理姿态，而不自动改变位移权威  |
| MOTION-01 | 攻击动画 + MotionProfile + KCC      | 动画不自动驱动角色移动，位移精确服从曲线与碰撞结果 |

我还建议在 MASK-01 中加入骨骼调试 Gizmo，分别显示 Hips、脚掌和胸椎的世界坐标。这样能直观看到为什么骨盆权重会影响脚，即使双腿没有切换动画。

### 最终架构判断

对你准备独立开发的商业插件，我建议：

骨骼编辑层面：

采用自研 Bone Mask Editor，支持逐骨骼权重、骨骼链渐变、预设复用和实时姿态预览；底层默认优先使用 Unity 的 Layer Mixer，高级柔性 Mask 通过自定义 Animation Job 实现。

运动控制层面：

继续采用 Animation Pose 与 MotionProfile 分离的架构。把 Root Motion 设为可选运动来源，而不是动画系统的强制依赖；由 MotionProfile/KCC 继续控制你的 ARPG 技能位移。

后续源码评审需要追加一项 ADR：骨盆控制权与 Root Motion 权威分离。 我认为它应该在后续第八轮 Root Motion 深挖前先完成原型验证，因为这两个问题会直接影响蓄力、冲刺、跳跃、Pivot、攻击接管和 Foot IK 的最终表现。

你原来的 MotionProfile 不需要因为采用 Animancer 式动画架构而被淘汰。需要升级的是它与动画层、时间轴、角色运动和姿态修正之间的契约。

Q：再者，aninmancer或者我们改造的插件如何看待我arpg项目中的Actiondata的duration（不一定等于clipLength），可选自动匹配调整动画速率（等比例缩放，不缩放可能导致播放不完整或者静止后摇和滑步），还支持剪辑clip(调整clip的start和end片段，并与duration和animspeed机制平行)  
也就是说早期我的项目中Actiondata其实包含了一些动画配置我在想有没有在后期单独开一份动画配置，可问题是动画配置几乎完全绑定动作，不具备复用性。只是单独的动画配置具备可单独操作和与其他动画配置隔离互不影响。

这个方面更全面的思考和定义

还有就是我想做那种雨中冒险2构建位移增长和动画速率，lol也存在攻速越快释放速度越快的机制

（这里提一嘴lol动画系统，在lol你完全看不到角色的动画崩坏的情况，在任何起下发起任何技能都是不会晃眼的，哪怕反复扭头，虽然几乎没有过渡，但是就是不会出现生硬的插帧的那种效果，我称之为插帧是因为某些动作衔接就是可以看到角色突然闪了一下，类似瞬移那种闪一下）

那么LOL是如何做到任何动作衔接自然不瞬闪并且衔接自然（还存在很多打断，例如移动取消攻击后摇，诺手aw取消平A后摇等等）

而打断机制也是存放在AD的基于归一化时间的TL，打断窗口在时间轨道上定义一段区间，例如0.7-1.0，然后在选定可以被哪种类型动作打断（先定位movement，offense，defense，interact其他暂时想不起来，总之是标签化，这些标签还要定义当前动作属于哪一种，可以组合可以选择None）

以上有些可能不属于插件的职责，但是确实需要动画系统协同处理的部分

完成以上论述继续主线

思考了 5m 59s

### Animancer 8.0 专题 03：ActionData、动画时间、攻速、动作取消与自然衔接

专项架构评审 + 第七轮源码深挖 · Unity 6 / ARPG Combat / 动画 Authoring

这次你提出的问题，比前几轮更接近整个 ARPG 动画框架的核心：一个战斗动作究竟应该怎样组织动画、时间、位移、事件和取消规则，而且不让这些系统彼此绑死？

我认为需要做一项重要的架构调整：

保留 `ActionData` 作为战斗动作的定义，但把 Animation Binding（动画绑定配置）独立成一个可编辑、可测试的数据对象。

这里的“独立”指的是数据职责和运行时实例隔离，不一定意味着每个动作都要额外创建一个 ScriptableObject 资产。

同时，我们需要将以下四种时间明确区分：

| 概念             | 代表什么            | 举例          |
| -------------- | --------------- | ----------- |
| ClipLength     | 原始动画资源长度        | 1.2 秒       |
| ClipRange      | 选取原始 Clip 的哪一段  | 0.2–0.9     |
| ActionDuration | 战斗动作在游戏逻辑中的持续时间 | 0.8 秒       |
| PlaybackSpeed  | 动画采样时间推进倍率      | 1.0×、1.5× 等 |

它们不应该再用一个 AnimationSpeed 或 Duration 字段相互推导、隐式覆盖。

### 一、先论证 ActionData 的动画配置应不应该拆分

你担心：

> 动画配置几乎完全绑定某个动作，根本没有复用价值。单独建立资产有什么意义？

这个判断有道理。可复用性不是拆分数据的唯一理由，更不是所有配置都必须单独建 SO 的理由。

拆分还可以解决这些问题：

* ActionData 的 Inspector 不再塞满 Clip、Trim、Fade、Speed、Mask、Events 等字段。

* 动画编辑器可以独立预览某个动作绑定，不需要加载完整技能系统。

* 同一个角色的不同动作能持有相互隔离的动画参数。

* 更换动画系统时，不必重做动作的伤害、资源和取消规则。

* 动画配置可以拥有自己的验证器和数据版本。

* 允许一个 Action 使用多个动画片段，如起手、循环、释放和恢复。

但将所有字段搬进一个新 `AnimationConfigSO`，也可能导致资产数量暴涨、引用关系复杂，而且几乎没有复用收益。

### 推荐的数据组织

ActionData 的建议职责划分

ActionDataSO

动作身份 · Gameplay Tag · 逻辑持续时间

AnimationBinding

Clip、Trim、Speed、Fade、Layer、姿态过渡

MotionBinding

MotionProfile、三轴轨迹、位移策略

ActionTimeline

有效帧、取消窗口、动作阶段

ActionRules

中断类型、优先级、资源与状态限制

ActionRuntimeInstance

持有本次动作时钟、播放句柄、事件状态和运动上下文

这里的 `AnimationBinding` 我建议默认采用 `[Serializable]` 内嵌对象，由 `ActionDataSO` 独占。

等遇到确实值得复用的动画配置，比如多个技能使用同一套 ChargeHold 或通用 HitReaction，再选择将它提升为独立 SO 资产。

这是组合优先、按需资产化，可以避免重复以前工程里“一种功能对应一大堆 SO”的问题。

### 二、Duration、Clip 裁剪和 AnimationSpeed 怎样做到真正独立？

需要先统一数学定义。

假设原始 `AnimationClip` 长度为 ，裁剪的归一化起点和终点为 。

0\\le a<b\\le1

选中片段的原始时长：

\\boxed{T_{\\text{segment}}=L(b-a)}

如果动画以倍率 播放，播放这一片段实际需要：

\\boxed{T_{\\text{visual}}=\\frac{L(b-a)}{r}}

但它不必等于 `ActionDuration`。

### 一个具体例子

原始攻击动画长度 1.2 秒。

* `ClipStart = 0.20`

* `ClipEnd = 0.90`

* `ActionDuration = 0.80s`

选中的动画长度为：

1.2(0.9-0.2)=0.84s

如果希望动画片段恰好在 Action 结束时播放完毕：

\\boxed{r_{\\text{auto}}=\\frac{0.84}{0.80}=1.05}

也就是自动将动画调整为 1.05 倍速。

### 交互演示：三种参数如何相互作用

Action / Clip 时间计算器

数学模型

原始 ClipLength

1.80s

裁剪起点

20%

裁剪终点

90%

ActionDuration

0.80s

自动匹配手动倍率

手动播放倍率

1.20×

选中片段

### 1.26s

播放倍率

### 1.20×

片段耗时

### 1.05s

动作持续时间会先于动画片段结束。需要明确是截断、继续淡出还是允许动作独立结束。

建议所有配置字段彼此独立，但运行时可以通过明确的 Playback Policy 建立派生关系。 独立并不意味着互不关联，而是关系必须可控、可查看、可解释。

这也是你原来设计中最值得保留的思想。

### 三、需要定义四种“动画时间匹配策略”

我不建议只有一个 `AutoMatchDuration` 布尔值。因为关闭自动匹配后，系统仍然需要知道：动画早播完、晚播完或者受到打断时应该怎么办。

| 策略              | 行为                   | 适用场景            |
| --------------- | -------------------- | --------------- |
| FitToAction     | 根据片段长度和动作时长自动计算速度    | 大多数普通攻击         |
| IndependentRate | 使用独立动画倍率，不强求与动作结束同步  | 蓄力循环、特殊表现       |
| FitToPhase      | 根据前摇、命中、恢复等多个标记分别重定时 | 高精度动作游戏         |
| ManualTimeWarp  | 用可编辑的时间映射曲线控制动画采样位置  | 特殊攻击、慢起快收、风格化动作 |

当动画播放提前到达末尾时，还需要独立的 `CompletionPolicy`：

* `HoldLastPose`：保持最后一帧姿态。

* `FadeToFallback`：过渡到指定的备用姿态。

* `ContinueSource`：允许继续采样原 Clip 的后续内容，前提是尚未越界。

* `LoopSegment`：仅对循环片段有效，且需要保证循环端点兼容。

这两个策略是正交的：一个控制动画时间怎样推进，另一个控制到达片段边界后怎样表现。

### 3.1 为什么我更推荐 FitToPhase？

因为动作的核心事件并不一定发生在动画的固定时间百分比上。

例如你有一段 1.2 秒的挥刀动画：

示例：攻击动画的三阶段时间线

示例时间轴，非你的原始 ActionData 配置。上方为动作逻辑归一化时间，标记表示一次命中事件和后摇取消区间。

如果只是把整段动画等比例加速，挥刀、命中、后摇全部一起缩短，这往往已经足够。

但如果希望达到某些 MOBA 或动作游戏的体验：

* 前摇必须清楚可辨。

* 命中时刻与挥刀姿态精确对齐。

* 攻速提升主要加快起手。

* 后摇可以被移动取消。

* 角色仍需要一段自然的姿态恢复。

那么就值得把动画时间拆成多个语义区间。

例如：

| 阶段       | 源 Clip 的区间 | 动作语义     |
| -------- | ---------- | -------- |
| Startup  | 0.00–0.43  | 攻击承诺前的准备 |
| Active   | 0.43–0.58  | 攻击释放及命中  |
| Recovery | 0.58–1.00  | 姿态回收     |

`FitToPhase` 可以独立调整这些区间的播放时间，同时让 Gameplay Marker 在正确的阶段触发。

它比给整个 Clip 乘一个固定速率表达能力更强，但也有缺点：在区间交界处，如果时间映射的导数突然变化，就可能看到骨骼动作突然加速或减速。因此它必须提供曲线速度预览和边界连续性检查。

### 3.2 非破坏性 Clip 裁剪和真实截断是两回事

这一点也必须在编辑器里说清楚。

Unity FBX Importer 允许按起止帧将导入动画划分成不同 Clip。Unity 手册

但对于我们开发的运行时插件，更推荐先采用非破坏性的片段视图：

```text
OriginalClip
  0.0 ────────────────────── 1.0
         │              │
         a              b
         └─ Playback Window ─┘
```

运行时只在选定时间区间采样，而不直接修改原始 AnimationClip。

需要注意：设置 `AnimationClipPlayable.SetTime()` 可以控制采样位置，但它本身并不会创建一个新的、真正经过裁剪的动画资源。片段结束、循环、事件过滤、Root Motion 提取及超出范围的处理，都需要我们自己的 Segment Player 明确定义。手册: 可播放项示例

另外，裁剪不等于让动作更短。裁剪改变采用的姿态内容，速率改变这些内容花多久播完，Duration 则定义战斗动作何时完成。三者应该可以分别编辑。

### 四、攻速增长：参考《雨中冒险2》与《英雄联盟》

![16 Best Roguelite Games: Top Picks for Action in 2026](https://images.openai.com/static-rsc-4/KZkiHR-XErP8lswIaJHo4oUIdDKca1ydcGqRW2dkFn82gVwguv6PEXSQ3MseRTzBIaLgtPNKLdveYmTDa_HcqIZU_ATL0nPuJPLIJP9W_cuqjB-3FGhmj6E6tDUa294vbUF6nLtx0NiSB8-ePHXgbolloYBilWGlDlRbldqkLqbKJTcfoTgXS8fmmU3Wda8c?purpose=fullsize)

Risk of Rain 2

较高攻击速度会显著压缩部分攻击动作的执行时间，并影响技能释放节奏。

![League of Legends Darius](https://images.openai.com/static-rsc-4/jVfULwwbFG8-njMJsGvcGIQ_v5wlo2q9WGv0xFDmc4rbhb1CF4YeDhI77RSXD4QDwD9iyjYd3Avra0aCN6NhNN2YI-l6l4KSObec1nZrXyG5SaF7X5ZuKjTd7AV3xbcP_2EARGQiCTmPqfyYT52oxgfpBTsW6Dms-mOr_wpC6ZIm4PkVGBGWve6z0mnjsL1Y?purpose=fullsize)

League of Legends

普攻具有起手、攻击生效和后续恢复等时间概念，攻速、重置和动画取消并不是同一机制。

《雨中冒险2》确实存在攻速影响部分技能动画时间的机制，而并非所有角色的全部技能都必须严格按同一个倍率缩放。游戏更新说明甚至提到过近战技能 Hitpause 需要随攻速调整，否则实际收益会被固定的停顿时间抵消。Risk of Rain 2 Wiki +1

《英雄联盟》则把普攻的攻击间隔、Windup（攻击生效前的起手时间）和 Winddown（攻击之后的恢复）区分开来。部分英雄的起手会受到独立修正，而不是所有动画阶段机械地一起缩放。Riot 的 13.22 版本说明就专门调整过多个英雄的攻击起手比例。League of Legends Wiki +1

### 4.1 推荐采用两层速度倍率

第一层是动作逻辑速率：

r_{\\text{action}}=F(\\text{AttackSpeed},\\text{Buffs},\\text{Rules})

第二层是动画为了匹配动作而需要的倍率：

r_{\\text{fit}}=\\frac{T_{\\text{segment}}}{D_{\\text{base}}}

对于全程同步策略：

\\boxed{r_{\\text{animation}}=r_{\\text{fit}}\\cdot r_{\\text{action}}}

其中 是作者配置的基础动作时长。

假设：

* ActionData 基础时长为 1 秒。

* 选中动画片段的自然时长为 0.9 秒。

* 当前攻速倍率为 1.5。

那么：

r_{\\text{fit}}=0.9r_{\\text{animation}}=0.9\\times1.5=1.35

动作实际执行时间：

D_{\\text{effective}}=\\frac{1}{1.5}\\approx0.667s

片段实际播放时间：

T_{\\text{visual}}=\\frac{0.9}{1.35}\\approx0.667s

两者一致。

最重要的是防止重复缩放。 不要先将 Duration 除以攻速，再把以新 Duration 自动计算的动画倍率额外乘一次攻速，否则可能使攻速效果翻倍。

如果攻速 Buff 在动作进行途中改变，不能只在动作开始时计算一次固定的 `EffectiveDuration`。更通用的设计是维护一个动作内部时间：

\\frac{d\\tau}{dt}=r_{\\text{action}}(t)u=\\operatorname{clamp}\\left(\\frac{\\tau}{D_{\\text{base}}},0,1\\right)

这样可以明确规定：攻速变化是即时影响当前动作，还是仅影响下一次攻击。

### 4.2 攻速增长时，MotionProfile 怎么办？

这正是你现有三轴 MotionProfile 的优势。

如果累计位移曲线为：

\\mathbf D(u)=
\\begin{bmatrix}
D_x(u)\\\\D_y(u)\\\\D_z(u)
\\end{bmatrix}

在固定总位移、动作加速的策略下，攻速提升只会让 推进得更快。

因此：

* 技能总位移保持不变。

* 动作完成时间缩短。

* 单位时间内的移动速度提高。

举例：原先 1 秒突进 3 米，攻击倍率提高到 1.5，动作缩短至约 0.667 秒，那么平均突进速度变成 4.5 m/s，但仍移动 3 米。

如果你希望像某些高速技能那样，攻速或移速越高，突进距离也越远，则应该增加独立的距离缩放，而不是让动画速率暗中决定距离。

可以把运动策略分成：

| 运动模式              | 时间随攻速变化          | 总位移随属性变化 | 用途           |
| ----------------- | ---------------- | -------- | ------------ |
| FixedDistance     | 是                | 否        | 固定距离突刺       |
| ScaleDistance     | 是                | 是        | 可成长冲刺技能      |
| FixedTravelSpeed  | 由运动距离和速度决定       | 可变       | 需要保证移动速度的技能  |
| IndependentMotion | 动画与运动拥有独立的进度协调规则 | 由技能决定    | 击飞、受控运动、特殊蓄力 |

我的建议是：动作速率、动画播放速率和技能位移距离使用三项独立配置，通过 ActionClock 和 MotionPolicy 建立显式关系。

这样以后增加攻速、移速、加速 Buff、蓄力等级以及技能强化时，不需要重新修改 AnimationPlayer。

### 五、为什么《英雄联盟》反复取消动作，却不容易看到你说的“瞬闪”？

这是我认为应该单独提升为 Pose Continuity（姿态连续性） 研究课题的问题。

先区分已知事实与工程推断。

《英雄联盟》公开存在普攻 Windup、Winddown、攻击计时器重置和技能取消规则。以诺手 W 为例，它能够重置普通攻击计时器，但其强化攻击自身也有不可取消的起手规则。League of Legends Wiki +1

然而，我没有找到能够证实 LoL 当前内部骨骼混合器、惯性过渡算法或逐帧姿态匹配机制的官方技术资料。因此不能断言 Riot 一定采用 Inertialization、某种特殊 CrossFade 或 Motion Matching。

你观察到的结果可以成为我们的目标，但具体实现需要通过自己的实验解决。

### 5.1 你描述的“瞬闪”在技术上可能来自哪里？

假设旧动作 A 的手臂位于 80°，新动作 B 的初始姿态是 −30°。

如果直接硬切：

\\Delta\\theta=-30^\\circ-80^\\circ=-110^\\circ

手臂在单帧内改变 110°，自然会看到类似瞬移的跳闪。

但你之前项目中的瞬闪，也可能来自这些因素：

| 问题来源                | 表现          | 解决方向                     |
| ------------------- | ----------- | ------------------------ |
| 新 Clip 每次从第 0 帧重启   | 重复攻击时手臂突然弹回 | 状态复用、入口姿态选择              |
| 新动画权重瞬间为 1          | 新旧姿态差距过大    | CrossFade 或姿态校正          |
| Fade 被重复创建          | 连续输入导致权重异常  | 幂等播放请求与过渡重基准             |
| Hips 或 Root 突然改变    | 角色整个身体跳一下   | 骨盆权重与 Root 权威检查          |
| 朝向立即转 180°          | 人物仿佛突然翻面    | 转向策略、Orientation Warping |
| AnimationSpeed 瞬间变化 | 动画突然加速或减速   | 速率连续性或相位策略               |
| KCC 和动画根骨不同步        | 模型相对胶囊瞬移    | MotionProfile 与姿态协调      |

所以不要一发现瞬闪就把 FadeDuration 加到 0.3 秒。

过长的 CrossFade 可能让一个动作看起来软绵绵，甚至让两个完全不兼容的攻击姿态融合成不合理的中间姿态。

### 5.2 一个关键机制：Gameplay 已经取消，但旧动画未必立即消失

比如：

```text
普通攻击 A
   ↓
命中已经成立
   ↓
玩家发出移动请求
   ↓
Gameplay：取消 A 的后摇锁定
   ↓
Movement：立即开始移动
   ↓
Animation：A 的剩余姿态逐渐淡出
             同时淡入 Walk / Run
```

动画可以在短时间里继续贡献旧姿态，但旧动作的 Gameplay 生命周期已经结束。

我建议明确维护三个生命周期：

同一次取消的三个独立结果

概念性时间关系：动作取消后，旧伤害、旧技能运动可立即失效，旧动画仍短暂参与姿态融合。具体 Motion 是否立即结束应由技能规则决定。

这不是要求所有动作都保留旧姿态，而是把取消执行权限和消除旧姿态影响分开。

例如受到强制击飞，可能需要快速全身接管；普通攻击后摇取消，则适合让运动响应立即恢复，但姿态使用很短的过渡。

### 5.3 比单纯 CrossFade 更值得研究的四种技术

| 技术                        | 主要收益              | 需要警惕            |
| ------------------------- | ----------------- | --------------- |
| 短 CrossFade               | 控制简单，快速遮蔽单帧姿态差    | 大姿态差会形成不自然的中间姿态 |
| Inertialization           | 利用历史姿态和速度，减轻突兀变化  | 极短时长可能产生过冲      |
| Pose-Matched Entry        | 选择与当前姿态更相近的目标动画入口 | 需要入口样本或额外动画数据   |
| Direction/Turn Correction | 避免角色转向与骨骼方向同时跳变   | 容易与 KCC 朝向控制冲突  |

我会首先选择短 CrossFade + 入口姿态对照 + 受控转向作为低成本基线，再尝试 Inertialization。

至于《英雄联盟》那种清晰、快速的动作表现，还需要注意一个美术层面：角色动画本身的起手、命中瞬间、恢复姿态以及技能特效，都直接影响视觉感受。动画求解器不能弥补所有动作素材不兼容的问题。

Riot 的公开资料显示，其客户端与游戏系统有自己的动画组件以及统一时间体系，但这并不证明使用了哪一种骨骼过渡算法。Riot Games Technology +1

### 5.4 我建议开发一个“瞬闪检测器”

不要再完全靠肉眼辨认。

至少记录：

* 当前帧和上帧的 Hips、Spine、Head、Hands、Feet 局部姿态差。

* 每根重要骨骼的角速度变化。

* 根骨相对于 Actor 的局部位移变化。

* 固定相机下，重要骨骼在屏幕空间中移动了多少像素。

例如对某个骨骼：

\\Delta\\theta_b
=
2\\arccos\\left(
|\\mathbf q_{b,t}\\cdot\\mathbf q_{b,t-1}|
\\right)

这是单位四元数之间的最短旋转角差。

它可以用于找出真正发生大幅旋转的骨骼，但必须结合帧间隔、正常动作速度和相机视角判定，不能把所有高速挥刀都当成异常。

最终编辑器应该能在 Timeline 上标出发生较大姿态突变的帧，并允许逐帧查看切换前后的人物骨架。

### 六、你的 Cancel Window 应该怎样升级？

你原来的设计方向是对的：

* ActionData 自己有动作类别标签。

* 时间轴上配置允许被打断的区间。

* 每个窗口规定能够由哪些动作类别打断。

* Movement、Offense、Defense、Interact 等标签可以组合。

我建议保留它，并将其升级为数据驱动的 Action Cancel Policy。

### 6.1 Cancel Window 不应该由 Animancer 决定

Animancer 应当知道如何播放动画、如何过渡、如何派发视觉事件。

但能否取消攻击，还要考虑：

* 动作是否已经命中或完成不可撤销的效果。

* 是否有足够体力释放下一个动作。

* 角色是否被眩晕或处于霸体。

* 是否允许取消到闪避、连段、移动等动作。

* 玩家输入是否仍在缓冲时间内。

* 新动作是否满足优先级与资源条件。

这些属于战斗动作框架。

所以建议：

```text
Action Timeline
      │
      ▼
Cancel Window Query
      │
      ▼
Target Action Tags
      │
      ▼
Combat Rule Validation
      │
      ├── Rejected / Buffered
      │
      └── Accepted
             │
             ▼
       Action Transition
         ├── Gameplay 状态变更
         ├── MotionProfile 所有权转移
         └── Animation Transition Request
```

### 6.2 标签系统需要允许组合，但要定义清楚查询语义

建议分类：

```text
Action
├── Movement
│   ├── Walk
│   ├── Run
│   └── Sprint
├── Offense
│   ├── NormalAttack
│   ├── HeavyAttack
│   ├── Combo
│   └── Skill
├── Defense
│   ├── Dodge
│   ├── Block
│   └── Parry
├── Interact
└── Reaction
    ├── Hit
    ├── Knockback
    └── Knockdown
```

其中 `Reaction` 以及死亡、强制控制等状态，可能采用特殊强制打断规则，不应该和玩家主动操作的取消窗口混为一谈。

还要特别定义：

`None` 不等于 `Any`。

* `None`：没有动作类别。

* `Any`：明确匹配所有候选类别。

* `AnyOf`：匹配任一指定标签。

* `AllOf`：必须同时拥有指定标签。

* `Exclude`：明确排除部分目标。

例如一段攻击可以同时具有：

`Offense.NormalAttack` 和 `Offense.Melee`。

如果窗口允许 `Offense.Combo`，但不允许 `Offense.HeavyAttack`，就必须能够正确判断具体候选动作。

### 6.3 你的 0.7–1.0 取消区间应使用哪个时间？

我建议使用 ActionNormalized Time，而不是原始 ClipNormalized Time。

因为 Clip 可以替换、裁剪、调整速率；Gameplay 的取消规则不应该随着原始动画文件的结构改变而自动漂移。

示例：轻攻击的取消时间轴

示例：Movement 从 0.70 开始，Defense 从 0.60 开始，Combo 从 0.82 开始。窗口只是资格条件之一，其他资源和优先级检查仍然有效。

举个很现实的问题：

你把动作动画前 20% 裁剪掉了，但取消窗口原本设置在 Clip 的 70%。

如果取消窗口直接依赖 Clip 时间，裁剪之后它相对整个动作的位置就改变了。

而如果它定义在 Action 时间轴上，就可以让动画绑定自己处理 ClipTime 映射，Gameplay 规则仍保持稳定。

这才是让动画配置独立，而不是让 ActionData 与动画配置失去联系。

当然，如果作者明确希望某个取消窗口跟随实际的挥刀命中姿态变化，可以提供 Marker Binding，让 Gameplay 窗口关联到语义 Marker，例如 `Impact` 或 `RecoveryStart`，并在编辑器里显示映射结果，而不是简单共用一组数字。

### 第七轮：Animancer 8.0 的 Animation Events 与 TransitionLibrary 深度剖析

继续既定主线 · 本轮已检查上传包内的事件、Transition 和过渡库源码

这轮源码研究与刚才的 ActionData 专题高度相关，因此我把它们放在同一份架构报告中。

### 七、Animancer 的事件系统到底能替你做什么？

实际检查的核心文件：

| 源码文件                                    | 本轮确认的机制                   |
| --------------------------------------- | ------------------------- |
| AnimancerEvent.Sequence.cs              | 时间事件序列、命名事件和结束事件          |
| AnimancerEvent.Sequence.Serializable.cs | 归一化时间和回调的序列化              |
| AnimancerEvent.Dispatcher.cs            | 时间越过检测、循环、倒放及事件调度         |
| AnimancerState.Events.cs                | 状态事件所有权、共享和淡出期间事件策略       |
| ClipTransition.cs                       | Clip、开始时间、速度和事件配置         |
| TransitionLibrary.cs                    | 过渡配置查找与来源/目标关联            |
| TransitionModifierGroup.cs              | 按来源动作修改目标过渡的 FadeDuration |

### 7.1 Event Dispatcher 的机制很值得研究

它并不是简单比较：

```csharp
if (normalizedTime == eventTime)
    Invoke();
```

源码会记录上一次的动画时间，再判断本次播放是否越过事件时间点。

而且还处理：

* 循环动画跨越多个周期。

* 动画倒放。

* 时间被手动设置。

* 事件序列在运行时发生修改。

* 普通事件与结束事件具有不同语义。

`AnimancerEvent.Dispatcher.cs:103–152, 199–365` 可以确认这些机制。

有一个细节非常重要：当外部显式设置动画时间，Dispatcher 会使原有时间记录失效，在后续更新时重新建立基准，而不是无条件补发跳过的全部事件。

对于我们的 ActionTimeline，这个行为不能照搬成唯一规则。因为纯表现事件可以选择跳过，但攻击命中、资源扣除等 Gameplay 事务，需要自己的触发和去重语义。

### 7.2 End Event 不是“一次性 Action 完成事件”

Animancer 的 End Event 在越过结束时间后，可以持续触发，而不会自动停止动画。官方文档也明确说明必须由调用者决定何时停止或切换。kybernetik.com.au

所以自己的战斗系统绝不能写成：

```csharp
// 不建议作为唯一生命周期机制
animation.OnEnd += CompleteAction;
```

如果这样使用，很容易因为播放状态、循环和事件重入导致重复完成。

更合适的是让 ActionRuntime 持有自己的生命周期状态：

```text
ActionRuntime
├── CurrentProgress
├── HasCommitted
├── HasCompleted
├── HasBeenCancelled
├── AppliedEventIds
└── ExecutionId
```

`ExecutionId` 用来区分同一个 ActionData 的不同执行实例。

这对连续普攻、同一段动画重复播放以及技能高频取消非常重要。

### 7.3 动画淡出时，事件还会继续生效吗？

源码 `AnimancerState.Events.cs:229–242` 定义了：

`RaiseEventsDuringFadeOut`

默认值为 `false`。

也就是说，Animancer 已经考虑过“动画还在播放，但它正在淡出，因此未必应该继续触发事件”的问题。

不过这里我不建议直接把这个规则当作战斗系统的权威。

例如普通攻击已经命中，玩家开始移动取消：

* 旧攻击的视觉姿态可以淡出。

* 已产生的伤害不应被撤销。

* 尚未生效的后续攻击窗口应根据取消规则失效。

* 普通挥刀残影或音效可以按表现策略继续存在。

所以我们需要让事件至少分为：

| 轨道类型                  | 控制权威                    |
| --------------------- | ----------------------- |
| Animation Marker      | 动画播放与姿态系统               |
| Gameplay Commit / Hit | ActionRuntime           |
| Cancel Window         | Combat Action Resolver  |
| VFX / SFX Event       | 表现事件系统                  |
| Motion Window         | MotionProfile / KCC 协调层 |

动画事件可以是 Gameplay 的时间参考，但不应该是所有 Gameplay 事务的唯一执行者。

### 八、TransitionLibrary 对你的动作框架有什么价值？

我发现 Animancer 8.0 的 `TransitionLibrary` 和你需要的打断规则系统有一个非常值得借鉴、但不能混同的思想：

不同来源动作切向同一个目标动作，可以使用不同的动画过渡参数。

例如：

| From → To            | 动画过渡方案           |
| -------------------- | ---------------- |
| Idle → Attack        | 0.08 秒 CrossFade |
| Run → Attack         | 0.12 秒 CrossFade |
| Attack → Dodge       | 0.05 秒 CrossFade |
| Attack → HitReaction | 快速接管或特殊姿态修正      |

这些时间只是待实验的示例值。

源码 `TransitionModifierGroup.cs` 维护的是一套来源 Key 到 FadeDuration 的映射，`TransitionLibrary.GetFadeDuration()` 根据来源与目标找到对应值。

但请注意：

它不是 Gameplay Cancel Window 系统。

它解决的是“已经决定切换动画后，过渡时长应该是多少”，而不是“当前是否允许玩家取消攻击”。

### 8.1 我建议升级为更通用的 TransitionPolicyLibrary

Combat Action Resolver

允许或拒绝取消请求

Accepted Transition Request

From · To · 上下文 · 目标姿态

TransitionPolicyLibrary

Fade Duration

Transition Strategy

Entry Pose / StartTime

Layer / Mask Policy

Animation Runtime → PlayableGraph

这样将来就可以出现：

* Idle → Attack 采用短 CrossFade。

* Run → Attack 采用姿态惯性过渡。

* Turn → Attack 先协调角色朝向再过渡。

* Attack → Dodge 根据动作取消阶段采用不同 Fade。

* Jump → AerialAttack 采用专门的空中入口姿态。

这些都属于动画表达的技术策略，不会反过来修改 Gameplay 是否允许打断的判断。

### 九、这轮最值得冻结的设计原则

我建议将 ActionData 与动画系统的职责界限定义为：

| 责任                 | ActionData / Combat | Animation Plugin |
| ------------------ | ------------------- | ---------------- |
| 动作逻辑 Duration      | 权威                  | 读取               |
| 攻速、Buff、动作速率规则     | 权威                  | 接收有效速率           |
| 原始 AnimationClip   | 引用绑定                | 管理播放和采样          |
| Clip 裁剪、速度匹配       | 可配置绑定               | 执行及可视化           |
| 动作取消是否合法           | 权威                  | 接收结果             |
| 打断后的姿态过渡           | 提供需求                | 权威               |
| MotionProfile 三轴位移 | Motion/KCC 权威       | 同步播放进度           |
| 命中与伤害结算            | 权威                  | 可发送表现 Marker     |
| 姿态连续性与瞬闪诊断         | 触发动作切换              | 负责测量和修正          |

这里我还建议建立一个统一的编辑器，但不需要把底层数据全部合并。

例如在 `ActionData` Inspector 内点击 Edit Animation，进入统一 Action Timeline：

```text
Action Timeline
│
├── Gameplay
│   ├── Action Duration
│   ├── Startup / Active / Recovery
│   ├── Cancel Windows
│   └── Commit / Hit
│
├── Animation
│   ├── Source Clip + Trim
│   ├── Fit / Rate / TimeWarp
│   ├── Fade / Transition Policy
│   └── Preview / Pose Diagnostics
│
├── Motion
│   ├── X / Y / Z Curves
│   ├── Distance Scale
│   └── KCC Motion Policy
│
└── Presentation
    ├── VFX
    ├── SFX
    ├── Camera
    └── HitStop
```

一个编辑器统一观察，多套数据对象各自负责。

这能够满足你现在提出的“动画配置独立操作、互不干扰”，同时让动作作者仍然可以看到动画、命中、移动和取消窗口在时间上的关联。

### 十、本轮新增的七项 ADR

| 编号      | 设计命题                                | 初步决定                                |
| ------- | ----------------------------------- | ----------------------------------- |
| ADR-033 | ActionData 与 AnimationBinding 关系    | 内嵌配置优先，按需资产化                        |
| ADR-034 | Duration、ClipRange、Speed 和 TimeWarp | 独立字段，显式时间映射                         |
| ADR-035 | 攻速与 MotionProfile 位移成长              | 动作速率与距离倍率分离                         |
| ADR-036 | Cancel Window、标签和优先级                | Gameplay 统一判定                       |
| ADR-037 | 动作取消与旧动画淡出                          | Gameplay/Presentation/Motion 生命周期分离 |
| ADR-038 | TransitionLibrary 的职责               | 只处理获准切换后的视觉过渡                       |
| ADR-039 | 事件补发、重复与时间跳转                        | 独立事件语义与执行实例去重                       |

这些是待原型验证的架构决定。我还没有读取到你现有 `ActionDataSO` 的完整实际 C# 实现，因此以上设计是根据你描述的字段与行为提出的，不能当作已经完成的旧代码迁移映射。

### 十一、完整专题 + 第七轮报告

已经将本次论述整理成一份 Markdown 技术文档，包括时间公式、数据职责、动画与位移缩放、LoL 公开机制及工程假设、CancelWindow 标签设计、第七轮 Animancer 源码定位、实验验收清单和七项 ADR。

专题 03 + 第七轮：Action Timeline、攻速、取消与动画事件

Markdown · 源码证据、数学定义、架构草案、16 项测试案例

下载完整技术评审报告

### 下一步回到主线

第七轮的静态源码研究与架构评审已完成，尚未进行 Unity 运行时实验。

按计划，下一轮应是 第八轮：Root Motion / MotionProfile / KCC 与统一时间系统。

这轮我建议重点研究你的 X/Y/Z 累计位移曲线、动作时间加速与取消后的运动中止、动画根骨偏移和 Actor 实际位移之间的关系，以及如何用可视化工具同时诊断动画滑步、位移超调和姿态跳闪。

本次最重要的架构结论是：ActionData 依然应该是动作语义和战斗规则的核心；AnimationBinding 管理这个动作如何呈现，MotionProfile 管理这个动作如何移动，而 Animation Runtime 必须负责让这些表现按正确的时间平滑连接。

这比把所有内容合并成一个巨大的 ActionData，或者反过来把 Gameplay 规则全塞进动画插件，都更利于你长期维护并最终将动画插件独立商业化。

Q：此外，我在原系统中还存在MP用曲线调控动画速率，例如（倍率）0.8一段，1.2一段（分段函数，每段都是直线，实现先慢后快的节奏，并使用积分智能调整因为动画曲线导致的动画提前播完或者意外的播放不完整，因为播放速率与动画clip完整度存在映射关系，动画曲线不总是让动画播放完整，例如0.8s按照一定倍率（1.5）播放完1.2倍的动画，这个倍率是经过比利锁缩放调整的，然后我在mp调整先慢后快的动画播放速率曲线，此时曲线得到的动画完整度积分不一定与匀速时的相同）  
虽然很自然想到这个积分关系，但是如何只能调整，不改变大方向的节奏（先慢后快），却不容易一下子想到，之前ai的尝试是加一个尾部修正，并设置误差，使得尾部修正合法，总之肯定要有合法性检测和误差允许值

至于你提醒的时间轴，我一直都基于归一化时间轴和轨道设计进行编辑

动画插件是否存在独立的事件系统  
我在原来的项目中就有开发消息分发主线，主要是做非热路径代码的传播，例如UI，音效，热路径指的是输入-动作-状态机这一方面

思考了 4m 11s

### Animancer 技术专题 04：动画速率曲线的积分归一化与事件架构

承接第七轮 · MotionProfile / Rate Curve / ActionClock / Event Dispatcher / Message Bus

这次你补充的两项技术，我认为都值得提升为重制版的正式架构模块。

第一项是 Animation Time Warping（动画时间重映射）。 你之前通过分段速率曲线实现“先慢后快”，又考虑通过积分修正保证 Clip 播放完整，这个方向是合理的。实际上存在一种比尾部误差修正更自然的方案：对整条速率曲线进行积分归一化。

第二项是动画事件系统与消息总线分离。 Animancer 已经有独立动画事件系统，但它不应代替你原来的 Gameplay 时间轴，更不需要取代现有的非热路径消息分发系统。

我重新核对了上传的 Animancer v8.0.0 中 `AnimancerEvent.Dispatcher`、`AnimancerState.Events` 和 `ClipTransition` 的源码。你上传的三轴 MotionProfile 资料主要涉及位移曲线采样与平滑，并未包含这套动画速率曲线的运行时实现。因此以下积分修正方案，是基于你本次描述进行的独立设计，而不是已经核实的旧代码行为。

### 一、你原来遇到的问题，本质是什么？

假设：

* 动作逻辑持续 `ActionDuration = 0.8s`。

* 选中的动画片段长 `1.2s`。

* 均匀播放时，应该使用 `1.5×` 倍率。

于是：

0.8\\times1.5=1.2

动画恰好播完。

但如果你增加一条速率曲线：

* 前半段为 `0.8`。

* 后半段为 `1.2`。

* 曲线数值作为基础倍率的附加系数。

此时真正影响动画播放完整度的，不是某个关键帧的数值，而是整条速率曲线在动作时间上的积分面积。

如果速率曲线为 ，其中 ，那么：

\\boxed{I=\\int_0^1m(u)\\,du}

如果 ，相对于原来的均匀倍率，动画恰好播放相同的总长度。

如果 ，只会推进原计划动画长度的 90%。

如果 ，则试图推进原计划长度的 110%。

这里你之前通过尾部修正处理的，正是累计播放进度与预期终点不一致的问题。

### 二、首先推荐：全局积分归一化，而不是尾部补偿

令基础匹配倍率为：

r_{\\text{fit}}=\\frac{T_{\\text{segment}}}{D}

其中 是当前动作实际持续时间。

然后对速率曲线计算积分 ，最终使用：

\\boxed{
r(u)=r_{\\text{fit}}\\frac{m(u)}{I}
}

这就保证：

D\\int_0^1r(u)\\,du=T_{\\text{segment}}

它的意义非常直接：

无论作者怎样调整先慢后快的速率曲线，都可以通过一个统一倍率，保证选定动画片段恰好在动作结束时播放完毕。

更重要的是，这种修正不会改变原始曲线的相对节奏。

例如原曲线前后倍率分别为 0.8 和 1.2，那么：

\\frac{1.2}{0.8}=1.5

积分归一化之后，后段仍然是前段的 1.5 倍速。

它不会像尾部修正那样，突然在最后 10% 或 20% 的时间里加速，破坏你精心设计的后摇节奏。

### 具体例子：一条非对称的先慢后快曲线

假设你设计：

* 前 50% 的动作时间，倍率保持 0.8。

* 50%–80%，倍率从 0.8 线性增加到 1.2。

* 最后 20%，倍率保持 1.2。

各段的积分面积：

I=0.5(0.8)+0.3\\frac{0.8+1.2}{2}+0.2(1.2)\\boxed{I=0.94}

因此统一修正系数：

k=\\frac1{0.94}\\approx1.06383

修正之后：

| 阶段     | 原倍率系数       | 归一化后系数      |
| ------ | ----------- | ----------- |
| 慢速阶段   | 0.800       | 0.851       |
| 线性加速阶段 | 0.800→1.200 | 0.851→1.277 |
| 快速阶段   | 1.200       | 1.277       |

整条曲线保持“先慢、再加速、最后快”的形状，只有整体纵向缩放。

而且它能严格满足总时间约束，不需要额外在尾部制造一段特殊的加速区间。

### 三、让积分结果直接决定 Clip 的采样位置

比起每帧不断设置 `AnimationSpeed`，我更推荐我们自己的插件首先定义一条累计时间映射曲线。

将原始速率曲线积分后再归一化：

\\boxed{
F(u)=\\frac{\\int_0^u m(s)\\,ds}
{\\int_0^1m(s)\\,ds}
}

这里：

* ：当前 Action 归一化进度。

* ：对应的动画片段播放完成度。

* ：作者设置的相对速率。

最终 Clip 采样时间：

\\boxed{
t_{\\text{clip}}(u)=t_{\\text{start}}+
(t_{\\text{end}}-t_{\\text{start}})F(u)
}

这就把速率控制转换成了位置映射。

同一条先慢后快曲线：修正前后对比

拖动动作进度

98%

未经修正

91.6%

积分修正

97.4%

100% Action 结束时，原方案仅播放 94% 的片段；归一化后恰好达到 100%，同时仍保留先慢后快的曲线形状。

这种定义还有一个实际优势：编辑器可以直接根据 Action 进度求出精确的动画姿态，不用先模拟从 0 秒到当前时刻的每一帧。

Unity 的 Playables API 提供 `SetTime()` 以及手动控制 Graph 采样的能力，具备实现这种设计的基础。Unity Editor +1

不过必须正确处理 Playable 的时间推进方式：如果每帧显式设置采样时间，就不能再让同一节点自动累加相同的时间，也不能默认它与其他 Mixer 的时间同步器兼容。

### 如何高效实现？

你的曲线既然明确是分段直线，最适合使用解析积分 + 累计面积缓存。

对于某一段 ，起始倍率 ，结束倍率 ：

A_i=\\frac{m_i+m_{i+1}}2(u_{i+1}-u_i)

编辑器保存曲线时，预先计算每段的面积以及前面所有片段的累计面积。

运行时只需要定位当前处于哪一段，并计算该段内部面积：

```csharp
// 独立设计示意：分段线性速率曲线
float IntegrateSegment(
    float delta,
    float segmentLength,
    float startRate,
    float endRate)
{
    float slope =
        (endRate - startRate) / segmentLength;

    return startRate * delta
         + 0.5f * slope * delta * delta;
}
```

完整采样时：

```csharp
float area =
    cumulativeArea[segmentIndex] +
    IntegrateSegment(
        localTime,
        segmentLength,
        startRate,
        endRate);

float clipProgress = area / totalArea;
```

不需要每帧数值积分，也不需要运行时反复迭代求解。

这里还需要注意 Unity 原生 `AnimationCurve` 的切线模式：多个关键点之间不一定自动是直线。 如果允许 Free Tangent、Weighted Tangent 等操作，曲线就不再严格符合上面的梯形面积计算。对你这种以分段直线为主的编辑器，直接存储线性关键点可能更可控；若支持 Hermite 曲线，则应另做解析积分或误差受控的离线烘焙。

### 四、你原来的“尾部修正”有没有保留价值？

有，但我不建议作为默认方案。

全局积分归一化有一个需要承认的限制：

它保证相对节奏不变，但会改变作者输入的绝对倍率。

例如作者要求前半段必须精确保持 `0.8×`，后半段必须精确保持 `1.2×`，而整个动作时长又完全固定。

如果积分恰好不是目标值，那么三个条件就可能无法同时满足。

此时才需要引入更高级的 Constrained Time Warping（受约束时间重映射）。

可以允许修正集中在某个作者指定的可变时间段：

m_{\\text{new}}(u)=m(u)\[1+\\lambda h(u)\]

其中 是允许修正的权重函数。选择：

\\lambda=\\frac{1-I}{\\int_0^1m(u)h(u)\\,du}

就可以在满足数学条件时补足缺少的积分面积。

当 时，它就退化为前面推荐的全局归一化。

而当 仅在尾部非零时，就相当于你原来的尾部修正方案。

区别在于，新的方案可以让修正权重平滑展开，限制速度尖峰，并在不能满足约束时明确报错，而不是偷偷加速。

### 我建议编辑器提供三种模式

| 模式                      | 目的                      | 推荐程度 |
| ----------------------- | ----------------------- | ---- |
| Global Normalize        | 全曲线同比例缩放，保留相对节奏         | 默认   |
| Constrained Normalize   | 保留指定区间或速度范围，最小化其他部分的变化  | 高级   |
| Manual / Allow Mismatch | 保留作者绝对倍率，允许片段提前结束或播放不完整 | 特殊表现 |

最后还必须增加合法性检测。

我建议将误差分为两类：

| 检查类型    | 检查内容                       |
| ------- | -------------------------- |
| 数学完整度误差 | 最终 F(1) 与 1 的差值，允许极小的浮点误差  |
| 动画表现限制  | 最低/最高播放速率、修正幅度、曲线斜率、是否出现突变 |

数学完整度可以设置非常严格的容差，但播放倍率上限、最低速度和变化率必须根据游戏动作类型来配置，不能直接使用统一的硬编码值。

如果曲线存在负倍率、NaN、无效关键点、积分为零，或者在用户规定的速度上限内根本不可能播完，那么应该让编辑器明确显示错误。

不要用“允许误差”掩盖一个数学上不可行的配置。

### 五、一个必须明确的技术细节：速率曲线的横轴到底是谁？

这将决定积分算法是否正确。

你一直使用归一化时间轴，我建议在重制版中明确：

动画速率曲线的横轴默认是 ActionNormalizedTime，而不是 ClipNormalizedTime。

两者并不等价。

如果速率曲线随动作时间 变化，那么前面推导的积分归一化成立：

k=\\frac1{\\int_0^1m(u)\\,du}

但如果你的曲线实际上是根据当前动画已经播放到哪里来取值，即速率是 、 为 Clip 进度，那么采样进度本身又受到速率影响。

这种情况下需要解：

\\frac{dx}{dt}=\\frac{k}{D}m(x)

使其在 秒内到达终点，得到：

\\boxed{k=\\int_0^1\\frac1{m(x)}\\,dx}

这里的归一化依据变成了倒数积分，而不是普通面积积分。

这也是为什么我建议在数据模型上严格区分 `Action Time` 和 `Clip Sample Time`。虽然都显示 0–1，但它们具有不同的物理含义。

### 六、动态攻速、MotionProfile 和动画速率曲线怎样统一？

我建议采用两级时间映射：

ActionClock

ActionDuration · AttackSpeed · HitStop · Pause

ActionNormalizedTime · u ∈ \[0,1\]

Animation Time Warp

积分归一化 F(u)

Clip Trim / Pose Sample

MotionProfile

X / Y / Z 位移曲线

Motion Composer / KCC

ActionTimeline

Hit · Cancel Window · VFX · SFX · Gameplay Marker

三条轨道共享 ActionClock，但各自可采用明确的时间映射。它们不需要共享同一条动画速率曲线。

动态攻速则改变 ActionClock 的推进速度：

\\frac{d\\tau}{dt}=r_{\\text{action}}(t)u=\\operatorname{clamp}\\left(\\frac{\\tau}{D_{\\text{base}}},0,1\\right)

之后动画通过 求采样位置。

这样即使角色在动作中途获得攻速 Buff，动作时间推进加快了，积分归一化仍可以在 时保证动画片段完整。

MotionProfile 则可以明确选择使用：

* `ActionTime`：使用原始动作进度 ，运动不直接跟随动画的先慢后快。

* `AnimationSamplePhase`：使用 ，让位移节奏与动画采样节奏保持一致。

* `Independent`：特殊运动采用独立时间规则。

这几种策略应当显式配置。否则很容易出现 ActionClock 已经加速一次，MotionProfile 或 AnimationSpeed 又重复乘倍率的问题。

对于重制版，我建议保留你原来 MotionProfile 编辑器中的关联编辑入口，但把这条动画速率曲线在数据职责上归入 `AnimationTimingBinding`。这样运动曲线、动画时间曲线仍能在同一时间轴中编辑，却不必共用同一个数据所有者。

### 七、Animancer 是否有独立动画事件系统？

有，而且 Animancer 8.0 的事件系统已经比较完整。但它与现有的 Gameplay 消息总线不是同一种东西。

实际检查你上传的源码：

| 模块                        | 作用                |
| ------------------------- | ----------------- |
| AnimancerEvent.Sequence   | 为动画状态保存带时间的事件     |
| AnimancerEvent.Dispatcher | 检查动画是否跨过事件时间，执行回调 |
| AnimancerState.Events     | 事件归属、共享和淡出期间是否触发  |
| ClipTransition            | 保存动画播放配置及关联的时间事件  |

Animancer 的事件可以使用归一化时间，并且能够处理普通播放、循环和倒放。其事件调度由动画播放状态管理，而不是由外部 UI 消息总线管理。Usage +1

但有一个与你的曲线速率系统直接相关的细节。

### 如果每帧手动设置动画时间，会发生什么？

Animancer 8.0 源码中：

`AnimancerEvent.Dispatcher.cs:100–152`

当通过状态的时间设置接口修改播放时间时，它会让之前保存的时间基准失效，在后续更新时重新捕获。

因此，如果我们通过持续 `SetTime()` 来实现自己的 Time Warping，不能直接假设 Animancer 内置事件仍会按原有语义检测所有 Marker 越过。

这是必须专门处理的兼容性问题。

而且它的 End Event 也不等于严格的一次性 Gameplay 完成事件。源码表明，当时间持续越过结束阈值时，End Event 可能重复触发。kybernetik.com.au

所以我们的插件应当有自己的确定性时间轨道求值接口。

### 八、你的消息分发主线应该保留，而不是被动画插件取代

你之前已经把消息系统主要用于 UI、音效等非热路径传播，而输入、动作请求、FSM 是强调低延迟的核心路径。

我赞成保留这一分工，并建议进一步明确为三种事件机制：

| 事件机制                        | 使用场景                     | 执行方式                 |
| --------------------------- | ------------------------ | -------------------- |
| Gameplay Timeline           | 命中、取消窗口、动作提交、状态改变        | ActionRuntime 直接同步处理 |
| Animation Marker Dispatcher | 脚步声、挥刀音效、姿态相关 VFX、动作标记   | 动画局部事件回调或确定性调度       |
| Message Bus                 | UI 更新、提示、一般音效通知、统计、跨系统广播 | 已有消息分发架构             |

这里要特别强调：热路径不等于所有事件都不能发生，非热路径也不意味着事件必须延迟到下一帧。

例如攻击命中那一帧：

```text
Input
  ↓
Combat / FSM
  ↓
ActionClock Advance
  ↓
ActionTimeline
  ├── Cancel Window：同步查询
  ├── Hit Commit：同步执行、去重
  └── Motion Window：更新运动请求
  ↓
KCC / Animation Evaluation
  ↓
Presentation Events
  ├── VFX / SFX：按时序触发
  └── Message Bus
        ├── UI
        ├── Combat Text
        └── Analytics
```

这张图是职责和逻辑顺序草案。具体动画求值与 KCC 的执行次序，仍需在第八轮结合 IK 和 Root Motion 验证。

### 事件时间应该属于哪个时间轴？

你的取消窗口已经使用 Action 归一化时间，我建议保持不变。

但 Animation Marker 可能是按照 Clip 原始时间配置的。

如果某个音效位于原始 Clip 进度 ，我们可以通过已经定义的时间映射 ，寻找它对应的 Action 时间。

由于 是单调的，在严格正速率曲线下可以求逆：

u_e=F^{-1}\\left(
\\frac{x_e-a}{b-a}
\\right)

这样即使动画速率先慢后快，音效仍能跟随正确的动画姿态触发。

对于跳帧，则检测事件点是否位于前后进度之间，而不是比较当前时间是否刚好等于事件时间。

同时，Gameplay 事件要按 `ActionExecutionId` 做去重。旧动画即使因为 CrossFade 继续保留了一小段视觉权重，也不允许重复产生已经取消的伤害事件。

### 对消息总线的建议

不需要为了动画系统重新开发一个全局 EventBus。

你的独立动画插件只需要提供：

```csharp
public interface IAnimationMarkerSink
{
    void OnMarker(in AnimationMarkerContext marker);
}
```

由接入方决定：

* 直接触发音效或 VFX。

* 转发到现有消息总线。

* 转为 Gameplay 的表现请求。

* 在 Editor Preview 中只记录，不执行真实游戏副作用。

这样插件就不依赖你自己的消息框架，仍然可以独立出售。

### 九、本轮新增的架构决策

| ADR     | 命题              | 建议              |
| ------- | --------------- | --------------- |
| ADR-040 | 速率曲线横轴          | 默认 Action 归一化时间 |
| ADR-041 | Clip 完整度        | 默认全局积分归一化       |
| ADR-042 | 积分计算            | 分段线性解析积分、离线缓存   |
| ADR-043 | 动画与 Gameplay 事件 | 独立求值器，按事件类型分层   |
| ADR-044 | 原有 Message Bus  | 保留，由桥接接口连接动画插件  |

其中我认为 ADR-041 是可以优先通过数学和离线单元测试验证的，不必等整个 Unity Animation Lab 建成。

而 ADR-043 则必须在 Unity 中测试暂停、跳时间、攻速变化、动作取消及连续 CrossFade，验证事件是否漏发或重复。

### 十、专题报告

本次已将积分方案、曲线合法性检查、时间重映射、源码证据、事件架构、MotionProfile 协作和十项测试整理成独立技术文档。

专题 04 · 动画速率积分归一化与事件架构

Markdown · 数学推导、技术选型、ActionClock 契约、源码定位、测试清单

下载完整专题技术报告

我的最终判断是：你原来的分段速率曲线值得保留，尾部修正可以升级为全局积分归一化与可选的约束优化；你原来的归一化时间轴和消息总线也不需要推倒重来。

这次真正需要统一的是“谁拥有时间、谁决定动画采样位置、谁触发 Gameplay 事务、谁负责向其他系统传播消息”。

下一正式轮仍是既定的 第八轮：MotionProfile / Root Motion / KCC 与统一时间系统。这一轮会把刚才的 、三轴位移曲线、动作取消、碰撞阻断和动画姿态放到同一套运行时求值流程中检验。

Q：采用这个机制，不过到时这个机制放在MP还是AD上，  
进一步精讲这个机制的可行性和优点  
以及如何了理解  
此外还有另一个问题，动画系统（我们的插件，下一个回答命名我们的插件，如何简历一套可以向外部提供api的机制，例如之前提到的AD关于duration，基础playbackspeed， clip range）

然后给我们的改造插件取一个响亮的名字，并继续主线内容的挖掘

思考了 21m 15s

### KineVance · 动势动画系统

独立 Unity 动画插件命名、外部 API 设计，以及第八轮 MotionProfile / Root Motion / KCC 源码研究

我建议把我们准备独立开发的动画插件命名为：

### KineVance

动势 · Animation Framework

Control the Time. Shape the Motion.

Kinetic（运动） + Advance（进阶）

Unity Playables · Animation Layers · Pose Transitions · Timeline · Diagnostics

选择这个名字有三个原因。

首先，它不像 `ARPG Animation System` 那样限制用途。未来不仅能服务战斗动作，还能服务第三人称移动、NPC、交互动画和其他游戏。

其次，它强调的是运动控制能力，而不只是播放 AnimationClip。这符合我们现在研究的时间重映射、骨骼分层、惯性过渡和脚步相位。

第三，它方便统一工程命名，例如 `KineVance.Runtime`、`KineVance.Editor`、`KineVance.AnimationLab`。

这是一个暂定产品名称，不代表已经完成商标、域名或 Unity Asset Store 品牌冲突审查；公开售卖前仍需正式检索。

### 一、积分归一化机制究竟放在 MP 还是 AD？

我的决定：算法属于 KineVance 的 Timing 模块；配置默认内嵌在 ActionData 的 AnimationBinding 中；MotionProfile 可以引用同一个 ActionClock，但不拥有这套动画采样规则。

这里要区分三种所有权。

| 内容                       | 应该由谁负责                     | 原因        |
| ------------------------ | -------------------------- | --------- |
| 积分计算、累计面积、采样位置           | KineVance.Timing           | 独立于任何战斗框架 |
| 动画速率曲线、ClipRange、匹配策略    | AnimationBinding           | 属于动画的表现配置 |
| ActionDuration、攻速倍率、动作取消 | ActionData / ActionRuntime | 属于战斗逻辑    |
| X/Y/Z 位移曲线、位移距离          | MotionProfile              | 属于实际运动控制  |
| 最终碰撞后的角色位置               | KCC                        | 属于运动求解结果  |

你过去把动画速率曲线做在 MP 编辑器里，是可以理解的：动作位移和动画姿态常常需要同步调整。

但编辑界面放在一起，不等于数据职责必须绑定在一起。

我建议保留原来的联动编辑体验，甚至进一步升级为一个统一 Action Timeline，让位移、动画速度、命中和取消窗口在同一时间轴上显示，但底层配置各自独立。

KineVance 与 ARPG 的数据关系

ActionDataSO

Duration · Action Tags · Cancel Windows · Combat Rules

AnimationBinding

Clip / Range / RateCurve / TimingMode

MotionProfile

X / Y / Z / Rotation / Distance

统一 ActionClock

当前动作进度 u = 0…1

KineVance

F(u) → Clip Pose

Motion Runtime

D(u) → KCC

这套架构的收益，是未来可以独立复用 KineVance：

* 在你的 ARPG 里，ActionClock 来自 ActionRuntime。

* 在一个 NPC 动画系统里，时间可以来自普通状态播放器。

* 在编辑器预览里，时间由 Timeline 滑块控制。

* 在过场演出里，时间可以来自外部 Timeline 或手动时钟。

动画插件不需要知道 `ActionDataSO` 是什么，也不需要直接引用你自己的 MotionProfile 类型。

### 二、怎样真正理解“速率积分”？

可以把 AnimationClip 想成一条长度固定的跑道。

速率曲线告诉我们每个时刻跑得多快；积分告诉我们已经沿跑道跑了多远。

例如一段动作持续 0.8 秒，而选择的动画片段长 1.2 秒。

匀速时需要：

r_{\\text{base}}=\\frac{1.2}{0.8}=1.5

也就是每经过 1 秒现实时间，动画采样时间推进 1.5 秒。

但你希望动画先慢后快，就要引入一条相对速率函数 。

我们之前已经决定采用：

F(u)=\\frac{\\int_0^u m(s)\\,ds}{\\int_0^1m(s)\\,ds}

这里真正关键的是分母。

它不是在修改先慢后快的节奏，而是在计算：原曲线一共能让我们走多少路，再把整段路程按比例拉伸到恰好 100%。

为了让它可视化，下面给出一条最简单的连续加速曲线：

m(u)=0.8+0.4u

原始速率曲线与累计播放进度

速率 m(u)

累计进度 F(u)

左边是播放速率逐渐提高，右边是动画累计播放进度逐渐加快，最终准确到达片段终点。虚线是匀速参考。

对于这个特例，原始速率积分恰好为 1，因此无须整体校正：

\\int_0^1(0.8+0.4u)\\,du=1

最终：

F(u)=0.8u+0.2u^2

例如动作进行到一半：

F(0.5)=0.45

也就是说：

Action 已经完成 50%，但动画只播放到了选定片段的 45%。

这是符合你设计目标的：前半段慢一些，后半段再追回进度。

等 Action 到达 100%，Clip 也会严格到达选定片段的 100%。

### 这个方案的几个重要优点

* 保留原有节奏。 如果曲线前慢后快，归一化后仍然前慢后快。

* 不需要尾部补偿。 整条曲线一起调整，不容易产生最后一瞬间突然加速的问题。

* 可以随机访问任意时间。 只根据 就能计算 Clip 的采样位置，特别适合编辑器逐帧预览。

* 容易进行合法性检查。 能提前判断曲线积分、速率范围和片段完整度。

* 与动态攻速兼容。 攻速改变 ActionClock 的推进，映射函数仍保持端点一致。

* 容易自动化测试。 可以对 `F(0)=0`、`F(1)=1`、单调性以及采样误差建立直接的测试。

但它仍有两项局限：速率曲线必须满足有效的非负、非零积分条件；如果要求每个阶段的绝对播放速度固定不变，那么全局缩放可能不满足要求，此时应使用受约束修正或者直接判定配置不可行。

### 三、KineVance 应该怎样向外部提供 API？

这是插件能否真正独立于 ARPG 框架的决定性问题。

我建议遵循一个原则：

外部系统提供动作意图、时间、参数和规则；KineVance 负责将这些输入转换为动画播放、混合、姿态过渡与输出结果。

不能让 KineVance 直接读取 `ActionDataSO.Duration`，更不应该让它引用你的 `PlayerController`、战斗 FSM 或技能系统。

### 3.1 公共接口的三层设计

KineVance 对外 API 结构

外部系统

ARPG ActionData / NPC / Timeline / Custom FSM

KineVance.Public API

Play Request

Time Input

Parameter Input

Marker Sink

Playback Handle

Diagnostics

KineVance Runtime

AnimationPlan · TimeMapper · GraphOwner · LayerMixer · Transition

Unity PlayableGraph / Animation Jobs

我建议公开的数据分为三类：

| 类型                   | 内容                                | 生命周期     |
| -------------------- | --------------------------------- | -------- |
| AnimationBinding     | Clip、Range、TimingMode、速率曲线、Mask 等 | 作者编辑、持久化 |
| AnimationPlayRequest | 本次播放使用的参数和外部时间约束                  | 发起播放时    |
| AnimationHandle      | 标识本次实际播放实例，支持停止、查询和过渡             | 运行期间     |

这里我尤其建议让 `AnimationBinding` 可以独立预览，却不要求必须建立独立 SO。

例如在 `ActionData` 内：

```csharp
[Serializable]
public sealed class ActionAnimationBinding
{
    public AnimationClip Clip;

    [Range(0f, 1f)]
    public float ClipStart = 0f;

    [Range(0f, 1f)]
    public float ClipEnd = 1f;

    public PlaybackTimingMode TimingMode;

    public float BasePlaybackSpeed = 1f;

    public RateProfile RateShape;
}
```

这是我们自己的数据模型草案。`RateProfile` 等类型需要另行定义，并非已存在的 KineVance 代码。

### 3.2 Duration 与 BasePlaybackSpeed 不能同时无条件拥有最终决定权

这是 API 设计中必须正面解决的约束问题。

例如：

ClipRange 时长

### 0.84s

ActionDuration

### 0.80s

基础播放倍率

### 1.20×

如果速率曲线已经归一化，那么：

* 想在 0.8 秒内恰好播放 0.84 秒的动画，需要平均 1.05×。

* 如果坚持 1.20×，动画实际上只需要 0.70 秒。

因此不可能同时要求“严格保持 1.20×”和“0.80 秒时恰好播完”，除非允许额外修改时间映射策略。

KineVance 应通过 `TimingMode` 明确解析：

| 模式                | 优先满足                          | 其他参数                     |
| ----------------- | ----------------------------- | ------------------------ |
| FitActionDuration | Duration + ClipRange          | 播放速度自动推导                 |
| FixedBaseSpeed    | BasePlaybackSpeed + ClipRange | 播放终点与 ActionDuration 可不同 |
| ConstrainedFit    | 尝试满足指定速度区间与 Duration          | 不可满足则报错                  |

我不建议默默让一个参数覆盖另一个。编辑器应该展示实际速率、片段预计完成时间与目标 Duration 的差异。

### 3.3 推荐的公开 C# 接口

```csharp

namespace KineVance
{
    public interface IKineVancePlayer
    {
        // 播放请求与运行时播放实例分离。
        AnimationHandle Play(
            in AnimationPlayRequest request);

        // 由 ActionRuntime 提供动作时间。
        void AdvanceAction(
            AnimationHandle handle,
            float previousNormalizedTime,
            float currentNormalizedTime);

        // 供编辑器或调试器随机访问姿态。
        void SeekPose(
            AnimationHandle handle,
            float normalizedTime);

        // 停止、淡出或者强制终止。
        void Stop(
            AnimationHandle handle,
            in AnimationStopRequest request);
    }
}
```

注意这里的 `AdvanceAction()` 和 `SeekPose()` 是两个不同的 API。

`AdvanceAction` 代表真正经过了这一段时间，允许系统调度跨越的动画 Marker。

`SeekPose` 只代表我要查看某个时刻的姿态，不应该因为拖动 Timeline 而触发伤害、播放音效或者产生实际位移。

这是我认为我们应该比简单 AnimationPlayer 更严格的地方。

### 3.4 对应你的 ActionData，调用方式是什么样？

概念上：

```csharp

public void BeginAction(ActionDataSO action)
{
    // Combat 负责动作逻辑，不由动画插件计算。
    float duration = action.Duration;

    // 将内嵌动画配置编译为播放请求。
    AnimationPlayRequest request =
        BuildAnimationRequest(
            action.AnimationBinding,
            duration);

    _animationHandle =
        _animationPlayer.Play(request);
}

public void TickAction(
    float previousProgress,
    float currentProgress)
{
    // 同一动作时间供多个独立系统消费。
    _animationPlayer.AdvanceAction(
        _animationHandle,
        previousProgress,
        currentProgress);

    _motionRuntime.Advance(
        previousProgress,
        currentProgress);

    _actionTimeline.Evaluate(
        previousProgress,
        currentProgress);
}
```

这是一段表达职责的伪集成代码，`BuildAnimationRequest` 等仍需我们实现，真实运行时还要指定各系统的求值顺序。

这里的核心不是这四个方法怎么命名，而是动作进度只有一个明确的来源。

动画系统不再自己猜测 Action 应该什么时候完成。

### 3.5 数据应如何流转？

我建议：

```text
ActionDataSO / AnimationBinding
               │
               ▼
       AnimationPlan Compiler
               │
               ▼
        Immutable Plan
        ├─ ClipSegment
        ├─ Timing Mapping
        ├─ Fade Policy
        └─ Marker Metadata
               │
               ▼
       AnimationPlaybackInstance
        ├─ Playable Handle
        ├─ Current Progress
        ├─ Current Weights
        └─ Event Cursor
```

把静态配置预先编译成只读 `AnimationPlan`，让不同角色共享可复用的数学缓存；每个角色和每次播放，则拥有各自独立的播放实例。

这样既隔离了运行状态，也能避免在热路径中重复积分、验证关键点或构造数据。

另外，`AnimationHandle` 最好包含世代信息，避免旧动作结束后句柄被复用，异步到达的表现事件误操作新播放实例。

### 四、第八轮源码深挖：Root Motion、MotionProfile 与 KCC

这一部分继续既定研究主线，并补充了刚才的外部 API 设计。

### 4.1 Animancer 8.0 如何控制 Root Motion？

这次从上传的 Pro 8.0.0 源码中确认：

`Runtime/Utilities/Redirect Root Motion/RedirectRootMotion.cs`

该工具在 `OnAnimatorMove()` 中读取 `Animator.deltaPosition` 和 `Animator.deltaRotation`，然后交给指定目标。

它的 CharacterController 版本则使用 `CharacterController.Move()` 消费动画位移。

这意味着 Animancer 并没有强制所有动作必须由 Root Motion 驱动。它提供的是一个可选的运动转发方案。

Unity 6 官方也允许通过 Animator 的 Root Motion 设置、`OnAnimatorMove` 和动画导入配置控制根运动的使用方式。Unity Editor +1

对于 KineVance，我建议把运动策略定义为：

| 模式                  | 动画根运动如何处理      | 适用场景      |
| ------------------- | -------------- | --------- |
| Ignore              | 不用于移动角色        | 你的默认 ARPG |
| ObserveOnly         | 记录根运动，用于对照与调试  | 滑步、位移标定   |
| OfferAsMotionSource | 向外部运动系统提供根运动增量 | 特定动画驱动动作  |

最后一种也不意味着由插件直接修改角色 `Transform`。

最终是否执行位移，仍由调用方及 KCC 决定。

### 4.2 三轴 MotionProfile 的正确数学关系

继续采用你原来控制 X/Y/Z 的方案。

定义动作的累计局部位移曲线：

\\mathbf D(u)=
\\begin{bmatrix}
D_x(u)\\\\
D_y(u)\\\\
D_z(u)
\\end{bmatrix}

本次动作时间由 推进到 ，则理论位移增量：

\\boxed{
\\Delta\\mathbf p_{\\text{local}}
=
\\mathbf D(u_1)-\\mathbf D(u_0)
}

再经过朝向变换：

\\Delta\\mathbf p_{\\text{desired}}
=
R(\\psi)\\Delta\\mathbf p_{\\text{local}}

送入 KCC 进行 Sweep、Slide、接地与碰撞求解。

实际结果：

\\Delta\\mathbf p_{\\text{actual}}
=
\\operatorname{KCCSolve}(
\\Delta\\mathbf p_{\\text{desired}})

如果发生碰撞，两者可以不同。

场景：突刺攻击被墙壁挡住

角色动画可以完整挥刀，但实际位移受碰撞限制。后续姿态修正可使用期望与实际位移差来辅助调整。

这个结构最大的收益是：

你可以独立调整攻击移动距离，而不用重新制作动画。

甚至可以让同一个攻击动作拥有短距离、长距离以及特殊追踪版本。

但不同版本是否需要调整脚步，需要由 Stride Warping、Root Offset 或其他姿态处理模块进一步解决。

MotionProfile 解决的是位移的权威与可配置性，不是所有脚部滑动问题。

### 4.3 时间积分与位移曲线能否共用？

可以共用 ActionClock，但不建议强制共用同一个 TimeWarp。

我们现在有：

动画采样相位：

x=F(u)

技能累计位移：

\\mathbf D(u)

这里的 `F(u)` 与 `D(u)` 是两个独立函数。

这是有意设计的。

例如一个蓄力突刺动作：

* 前 30% 动画已经开始明显做准备动作。

* 前 30% 位移几乎为 0。

* 30%–65% 快速突进。

* 后半段继续挥刀与恢复。

* MotionProfile 在 65% 后已经没有进一步前移。

如果强迫位移曲线与动画采样曲线完全一致，反而失去了独立控制突进节奏的能力。

当然，对于某些动画高度绑定脚步推进的技能，我们可以允许 MotionProfile 显式使用 `AnimationSamplePhase`，即以 而不是 作为曲线输入。

但它必须是作者选择的一种模式。

### 4.4 动作取消时，剩余位移怎么办？

这是第八轮必须解决的情况。

假设攻击 MotionProfile 总前进距离是 3 米，当前动作只执行到 60%，玩家通过 Dodge 取消后摇。

此时不能因为旧动画还在 FadeOut，就让旧 MotionProfile 继续执行。

我建议将运动取消策略明确区分为：

| 策略                      | 行为               | 场景         |
| ----------------------- | ---------------- | ---------- |
| StopImmediately         | 停止旧动作新增的位移请求     | 普通攻击后摇取消   |
| PreserveMomentum        | 取消后保留部分运动速度并逐渐衰减 | 冲刺、滑行      |
| CompleteCommittedMotion | 已进入承诺阶段，允许剩余运动继续 | 特定不可中断突进   |
| TransferToNewAction     | 由新动作接管运动状态       | 特殊连段、冲刺接攻击 |

这些是战斗 Motion Policy，不是动画 CrossFade 的附带行为。

KineVance 只负责让旧动画在视觉上自然退出。

### 五、第八轮最重要的源码发现：时间跳转和时间推进不是同一个操作

我查到了一个非常值得吸收到 KineVance API 中的细节。

在你上传的 Animancer 8.0 中：

`Runtime/Core/Nodes/AnimancerState.cs`

| 源码位置                         | 机制                                                   |
| ---------------------------- | ---------------------------------------------------- |
| 585–655                      | Time/TimeD 设置播放时间并通知事件调度器                            |
| 660–702                      | 直接设置 RawTime 或 NormalizedTime 会跳过区间内的事件及 Root Motion |
| 744–797                      | MoveTime() 提供另一种时间推进方式，使相关处理留到下一次动画求值                |
| 1008–1025（AnimancerGraph.cs） | Evaluate() / Evaluate(deltaTime) 触发 Graph 求值和事件回调执行  |

其中 `MoveTime()` 的注释还指出，不应在同一帧对同一状态多次使用这类推进方式，否则受 Playables 底层行为影响，可能出现事件或根运动丢失。

这会直接影响我们采用 后如何控制动画。

### 我建议把运行时分成两种明确模式

模式 A：正常游戏运行

使用上一动作时间 和当前时间 得到新的 Clip 采样位置，并根据进度差更新动画状态。

动画 Marker 依据跨越的时间区间调度，而不能只检查当前 Clip 时间是否等于事件时间。

模式 B：编辑器随机访问

拖动 Timeline 到任意进度，直接采样：

t_{\\text{clip}}=t_{\\text{start}}+S\\,F(u)

只改变姿态，不触发 Gameplay、音效、实际 KCC 位移。

Unity 6 支持手动设置 PlayableGraph 的时间更新模式，并通过 `Evaluate(deltaTime)` 进行求值。docs.unity.cn +2

不过这一点还需要通过 Unity 实验确定具体的底层执行策略：究竟是每帧设置 Clip 时间并固定其自动速度为 0，还是通过目标采样时间差计算内部 Playable 速度。

这两种方案对动画 Marker、Root Motion、Animation Job 和循环同步的影响并不完全相同。

我不会在没有运行测试前宣称其中一种已经全面正确。

### 六、我们最终应该采用哪种求值顺序？

对于你默认的 MotionProfile + KCC 权威模式，我建议采用以下候选顺序。

KineVance + ARPG 单帧更新阶段

01

Input / Action Resolver

输入、FSM、战斗规则决定本帧动作

02

ActionClock

根据攻速、HitStop 计算 u₀ → u₁

03

Action Timeline

求解命中、取消、运动窗口的跨越

04

MotionProfile

计算 X/Y/Z 的期望位移

05

Motion Composer + KCC

综合其他运动来源，求解实际世界位移

06

KineVance Animation

计算 F(u₁)，更新 Clip 时间、权重和姿态

07

IK / Pose Correction

根据最终角色位置、地面和骨骼姿态修正手脚

08

Presentation / Message Bus

转发音效、VFX、UI 等非关键通知

这里有一个架构限制需要提前说明。

当 Root Motion 是运动来源时，动画图可能必须先求出本帧根运动，再让 KCC 消费它。 之后才适合做依赖最终角色位置的 Foot IK。

所以，根运动模式与纯 MotionProfile 模式可能不能完全复用相同的一次性求值顺序。

这就是为什么我们将 Root Motion 设计为明确的可选输入来源，而不是在 Layer Weight 变化时自动切换移动权威。

### 七、本轮新增 ADR 与实验验收

| ADR     | 设计决策                               | 状态              |
| ------- | ---------------------------------- | --------------- |
| ADR-045 | KineVance 对外 API、运行时实例与数据编译        | 提案              |
| ADR-046 | Duration、ClipRange、BaseSpeed 的约束解析 | 提案              |
| ADR-047 | 积分归一化 TimeMapper 与 Runtime/Seek 区分 | 数学明确，待 Unity 验证 |
| ADR-048 | MotionProfile 为 ARPG 默认位移权威        | 建议采用            |
| ADR-049 | ActionClock、Motion、KCC、Graph 更新阶段  | 待实验             |

我认为最先值得真正动手验证的三个实验是：

TIME-01： 同一段 Clip 使用不同 Range、ActionDuration 和先慢后快曲线，检查最终采样误差、事件次数与播放倍率。

MOTION-01： 使用三轴 MotionProfile 执行突刺，同时以 KCC 处理墙壁碰撞，验证角色世界位移、动画根骨和 Foot IK 是否出现冲突。

INTERRUPT-01： 攻击执行到 60% 时取消到闪避，检查旧 MotionProfile 是否按照策略失效、旧动画是否仍能自然淡出，以及是否出现你之前描述的姿态瞬闪。

### 八、完整第八轮技术文档

已将插件命名、架构职责、数学定义、公共接口、实际 Animancer 源码定位、MotionProfile/KCC 流程，以及 ADR-045～049 和测试矩阵整理为独立文件。

KineVance · 第八轮技术评审

外部 API / 时间映射 / Root Motion / MotionProfile / KCC

Markdown · 源码证据、数学约束、架构草案及 12 项测试

下载第八轮完整技术评审

### 本轮最终结论

KineVance 应该是一套有自己的时间求值器、姿态混合器和过渡系统，同时允许外部完全控制动作时间的动画框架。

它不是第二个战斗状态机，也不是第二个角色运动控制器。

你的 `ActionData` 应该继续决定动作规则和 Duration；`MotionProfile` 继续决定技能位移；KineVance 决定这些时间和动作参数最终如何生成连续、自然、可编辑的动画姿态。

而对于我们接下来要做的商业级编辑器，我会把 Animation Time Warp 曲线、MotionProfile 三轴曲线、ClipRange、ActionTimeline 和 Pose Diagnostics 作为可以在同一视图中对齐、却拥有不同数据职责的五条核心轨道。

第八轮已经完成源码静态审查和架构论证，尚未完成 Unity 6 的运行实测。按照既定路线，下一轮是第九轮：Preview、Inspector、Graph Editor 与完整可视化工作流。这会直接关系到你此前提出的商业插件目标：不再堆叠难以理解的 SO Inspector，而是让动作、时间、骨骼、权重和运动关系都可以直观编辑与验证。


Q：对外暴露的api先确定设计思路，具体字段还有后期真正开发时做微调

另外精讲一下以unity的CS物理系统为碰撞检测基础，此时KCC的职责该做什么

MP还支持flash闪现机制，并支持叠加例如向前唯一2米，中间一米时闪现0.5米，然后继续剩下的位移和动作，tp时间点由AD的0-1 timeline中轨道编辑节点定义

如果闪现到进入墙中如何处理，如何避免角色陷入地面无线坠落

此外，是否要结合初步探讨地形mesh，就比如LOL闪现过墙和撞墙机制，就是闪现或位移落点距离墙哪边更近，就落到那边，并且唯一会稍微快一些，例如石头人大招撞向墙里，但是落点使得他落点靠近墙远点，迅速被挤出墙，挤出这个过程比较短，并且保持石头人的大招姿势，最后就形成快速的大招释放

思考了 3m 3s

### KineVance 技术专题 05：KCC、Flash 闪现与地形碰撞

延续第八轮 MotionProfile / KCC 研究 · Unity 6 PhysX · 位移仲裁 · 安全落点 · 地形穿越

先确定一个重要的架构原则：

KineVance 负责动画表现，MotionProfile 负责生成位移意图，KCC 负责决定角色最终能到达哪里。

你原来支持的 X/Y/Z 三轴位移曲线、Timeline 闪现节点、连续位移与瞬时位移叠加，都可以保留。这里不需要因为使用 Unity PhysX 而推倒重做。

不过我建议对 KCC 做一项重要升级：不再把所有运动统称为 `Move`，而是明确区分 连续运动、瞬间重定位和碰撞恢复。

### 一、先澄清：使用 Unity PhysX，KCC 还需要做什么？

Unity PhysX 已经能够提供碰撞体、碰撞查询、接触信息和穿透计算，但它并不自动知道你的角色应该怎样响应这些结果。

例如玩家希望向前移动 3 米：

* PhysX 可以告诉你前方有墙、墙在哪里、法线是什么。

* KCC 决定碰到墙后停止、沿墙滑动、尝试上台阶，还是允许技能穿越墙壁。

它们不是重复造轮子，而是上下两层。

PhysX 与 KCC 的职责划分

Gameplay + MotionProfile

希望向哪里移动、移动多少、当前允许怎样碰撞

KCC — 运动决策层

Sweep / Slide / Step / Ground / Teleport / Recovery

Unity PhysX — 几何与碰撞查询

CapsuleCast · OverlapCapsule · ComputePenetration · Raycast

KCC 确定最终位置和运动状态

### 我建议 KCC 至少保留这些职责

| KCC 子模块             | 需要解决的问题            |
| ------------------- | ------------------ |
| Sweep & Slide       | 不穿墙，撞墙后沿合法方向继续运动   |
| Grounding           | 判断是否接地、地面法线、坡度是否合法 |
| Step Up / Step Down | 上楼梯、下台阶、贴地运动       |
| Depenetration       | 初始已与碰撞体重叠时恢复合法位置   |
| Motion Arbitration  | 合并普通移动、技能位移、重力、击退  |
| Teleport Resolution | 闪现落点是否合法，是否跨墙，如何调整 |
| Platform Handling   | 移动平台、动态碰撞体及平台速度    |
| Recovery & Safety   | 穿地、深度重叠、异常位置的安全恢复  |

例如 Unity 的 `Physics.CapsuleCast` 可以检测胶囊沿方向移动时会撞到什么，但官方文档明确指出：它不会检测到起始胶囊已经与其重叠的碰撞体。因此不能只依赖 CapsuleCast 实现完整 KCC。Scripting API: Physics.CapsuleCast

需要配合 `OverlapCapsule`、`ComputePenetration` 等能力。后者可以计算将两个重叠碰撞体分开的最小平移向量，而且可以在不移动实际对象的情况下，测试候选位置。Scripting API: Physics.ComputePenetration +1

### KCC 不应该负责什么？

它不应判断一个技能是否具有无敌帧，也不应自行决定闪现距离、攻速、动作取消是否合法。

这些规则应由 Gameplay 提供，KCC 只负责执行相应的运动和碰撞策略。

同样，动画层权重为 100%，不意味着它获得了角色位移控制权。这与我们之前确立的 MotionProfile 权威完全一致。

### 二、你的 Flash 设计是合理的，而且值得单独成为运动原语

你描述的例子：

> MotionProfile 向前移动 2 米，在累计移动到 1 米时闪现 0.5 米，然后继续剩余的 1 米。

这不是普通的位移曲线突然增大，而是一次明确的空间重定位事件（Spatial Relocation）。

我建议保留这个区别。

连续位移中插入一次 Flash

示意图假设没有障碍物，三段方向均向前。实际 Flash 若落点被修正，后续连续位移应从修正后的真实位置继续。

在无遮挡、方向固定时：

D_{\\text{continuous}}=2mD_{\\text{flash}}=0.5mD_{\\text{total}}=2.5m

但是这里有一个比总位移更重要的要求：

闪现后，MotionProfile 必须在新的实际位置上继续累计剩余的位移，而不是重新使用动作起点计算角色的绝对世界坐标。

否则就可能出现：

* 第 0.5 秒角色正常前移 1 米。

* Flash 将角色再向前移动 0.5 米。

* 下一帧 MotionProfile 重新计算绝对位置。

* 角色被拉回没有 Flash 的原始运动轨迹。

这就是一种典型的位移回弹错误。

### 正确的数学组织

连续位移仍按累计曲线计算：

\\Delta\\mathbf p_{\\text{MP}}
=
\\mathbf D(u_1)-\\mathbf D(u_0)

Flash 则是在明确的事件时刻附加一次空间位移：

\\Delta\\mathbf p_{\\text{flash}}
=
\\mathbf F_{\\text{requested}}

然后由 KCC 分别处理两种运动请求。

不要简单把它们先相加，再整体交给一次 CapsuleCast。

因为 Flash 允许跳过起点和终点之间的部分障碍，而普通连续移动不允许。把它们合并成同一种位移，就会丢失这种语义区别。

### 三、闪现到墙里：究竟应该落在墙的哪一边？

你描述的规则：

> 目标点落在墙内部时，判断哪一侧合法落点更近，就落到那边。

这是很有价值的方案，而且确实有《英雄联盟》中的类似表现。

这里找到了一条特别值得参考的技术资料：2019 年 10 月 15 日，Riot 游戏工程师在 Reddit 的 AMA 中专门讨论过技能位移与墙体交互。

工程师说明，不同技能可以选择不同的落点规则：有的完全不能穿墙，有的沿运动直线寻找可通行落点，有的必须真正抵达墙后才能穿过去。这些行为由技能设计者决定，而不是统一由物理引擎决定。reddit.com

这基本支持了我们之前确立的方向：墙体交互应该是一项独立的、可配置的运动策略。

但不能由此推断所有 LoL 技能都使用同一套“离哪边近就推出去”的实现。

### 3.1 用墙体横截面理解最近合法侧

闪现终点位于墙体内部

假设角色胶囊半径为 ，额外安全间隙为 。

对于理想的平面墙壁，我们应当把可放置区域计算到角色中心，而不是简单寻找墙体表面：

x_{\\text{left}}=x_{\\text{wall,left}}-r-\\varepsilonx_{\\text{right}}=x_{\\text{wall,right}}+r+\\varepsilon

如果目标点为 ，可以比较：

d_L=|x_T-x_{\\text{left}}|d_R=|x_{\\text{right}}-x_T|

哪个更近，优先选择哪一边。

但这是平面墙壁的一维示例。真实 3D 地形可能有斜墙、墙角、凹陷、洞口、多个碰撞体和上下不同楼层，不能直接套用一个水平坐标判断。

### 3.2 建议提供四种地形交互模式

| 模式                    | 行为                      | 适用动作            |
| --------------------- | ----------------------- | --------------- |
| BlockAtWall           | 遇到墙壁停在墙前                | 普通冲刺、无法穿墙的位移    |
| NearestValidSide      | 目标落在墙内，选择附近最合适的合法位置，可跨墙 | LoL 式特定闪现、技能    |
| RequireFullCrossing   | 只有位移长度足以抵达障碍另一侧才允许通过    | 强调位移距离的穿墙技能     |
| IgnorePathValidateEnd | 不检查沿途障碍，但必须保证终点合法       | 传送、Blink、部分特殊位移 |

最重要的是把沿途能否穿墙和终点可以修正多少距离分别配置。

不然一个原本只有 0.5 米的 Flash，如果碰到很厚的墙，却因为搜索到另一边最近的合法点而突然移动 5 米，就违背了技能距离规则。

### 3.3 建议的落点搜索机制

Teleport Landing Resolver

01

生成期望落点

从当前位置、方向和 Flash 距离得到目标 T

02

检查胶囊占位

先判断终点是否与实体障碍重叠

03

生成候选落点

沿运动方向搜索墙前/墙后，必要时搜索周边

04

检测地面合法性

地面高度、坡度、头顶空间和落差

05

应用技能地形策略

是否准许跨墙、修正距离上限

06

选择最优合法候选

按距离、方向、地形偏好综合评分

07

原子提交重定位

更新位置、接地状态、历史缓存

08

继续剩余 MP 位移

以新位置为基准计算本帧剩余连续运动

候选落点可以使用一个可解释的评分函数：

J(p)=
w_d\\|p-T\\|
+w_h|p_y-T_y|
+w_\\theta E_{\\text{direction}}(p)
+P_{\\text{policy}}(p)

其中 对违反硬规则的候选直接判定不可接受，而不是仅仅给它一个有限罚分。

还应加入硬性约束：

\\begin{aligned}
&\\text{CapsuleClear}(p)=\\text{true}\\\\
&\\text{GroundValid}(p)=\\text{true}\\\\
&\\text{CorrectionDistance}(p)\\leq d_{\\max}\\\\
&\\text{TerrainPolicyAllows}(p)=\\text{true}
\\end{aligned}

这样结果既可以保证碰撞合法，也可以受动画作者配置的技能手感影响。

### 四、如何避免闪现到地下、卡入墙中或者无限坠落？

这里我不建议“先闪进去，再让 PhysX 把人物挤出来”作为常规设计。

更可靠的做法是闪现前先找到合法落点，再一次性提交位置。

`Physics.ComputePenetration` 可以作为处理少量数值重叠和异常恢复的工具，但不应该负责决定一整次跨墙位移。它计算的是当前两个碰撞体的局部最小分离向量，不是全局最优传送落点。对于凹面 MeshCollider，Unity 还明确说明了背面三角形的限制。Scripting API: Physics.ComputePenetration

### 4.1 终点必须通过三层验证

第一层：空间占用

使用角色实际尺寸的胶囊体检查终点是否与墙、地面、天花板或其他实心障碍重叠。

不能只检查角色脚底的一个点。

第二层：地面支撑

使用地面查询确定：

* 地面是否存在。

* 地面高度是否合理。

* 坡度是否满足角色的最大可行走坡度。

* 是否有足够的头顶空间。

* 是否处于允许的高度差范围内。

如果技能是空中 Flash，可以允许无支撑的空中位置；但仍然要检测空间占用，并定义继续下落的规则。

第三层：技能地形规则

例如正常地面闪现，禁止落到悬崖外侧没有支撑的区域；而一个明确允许空中传送的技能，可以使用不同验证策略。

### 4.2 禁止用一次向下 Raycast 决定所有落点

尤其是复杂地形：

场景：两层地形与桥梁

如果直接向下查询或全局寻找最近地面，很可能选择了错误楼层。

对于具备上下层的地图，必须使用起始区域、目标高度、运动方向、允许落差和地形区域信息进行约束。

### 4.3 NavMesh 能解决这个问题吗？

能辅助，但不能单独解决。

Unity 的 `NavMesh.SamplePosition()` 能寻找附近导航表面，但官方明确指出，它不会检查物理世界中的遮挡。比如两层建筑中，最近的 NavMesh 点可能落到另一层。Scripting API: AI.NavMesh.SamplePosition

因此我们最好使用：

地形可通行性数据（可选 NavMesh） + PhysX 胶囊检测 + Gameplay 地形规则。

NavMesh 是辅助判断“哪里适合站立或通行”，PhysX 是判断当前胶囊是否与实际 Collider 冲突。

二者不是替代关系。

### 4.4 如果所有候选落点都不合法？

我的建议是绝对不要提交一个没有验证通过的位置。

应根据技能配置处理：

* 保持原位置，Flash 失败。

* 退回到最近的合法位置。

* 仅移动到墙前安全点。

* 取消剩余 Flash，继续其他动作。

* 特殊技能选择另一个允许的落点策略。

还应该记录最近一个合法站立点，作为异常恢复备份，而不是正常每次 Flash 都依赖它。

这样可以显著降低角色因为一帧错误重定位而持续卡墙、穿地、无限下落的风险。

### 五、石头人大招撞墙后迅速出现：怎样实现这种手感？

你举的《英雄联盟》石头人 R 非常适合研究，因为它包含两个不同效果：

* 角色高速移动到目标区域。

* 若目标点与地形冲突，技能仍然尝试保持预期的释放手感。

![Malphite](https://images.openai.com/static-rsc-4/Hm8jtqYa15qjkbI1pfL-ENug428jGJjb_-BnM16RYllhJNkvV0CexLZeoxtUIVbNk0r0yv9nOpFKoMQEH9XUiBoW7OBTZFK2pfSGu76j1Q_l7oJXhy7mUl0wk0UUoRdKhot0bqaqE6G1X340Q9qkxzJtu4lSXm1Ruz8XCjVwFeeMaoDQYWSxOdlDz6E7K8_Y?purpose=fullsize)

League of Legends · 石头人 R

大招是高速突进类技能，可以跨越地形。社区技术资料还记录了朝墙体中间释放时，受最终落点调整影响，位移距离和速度表现可能发生变化的情况。League of Legends Wiki

但必须强调：公开资料并不足以证明石头人 R 的内部实现就是“先进入墙体，再由物理引擎连续推出”。它的实际代码结构没有公开供我们核实。

而且 LoL 的游戏逻辑主要是在二维平面上完成，角色高度与视觉表现并不完全对应真实三维碰撞；Riot 工程师在上述 AMA 中也谈到了这种二维逻辑与三维表现的差别。reddit.com

你要做的是真正的 3D ARPG，因此必须额外考虑：

* 角色胶囊高度。

* 墙体的真实厚度。

* 上下层地形。

* 空中位移。

* 斜坡、楼梯与悬崖。

* 凹形 MeshCollider。

* 动态平台。

### 5.1 我们可以实现类似体验，但不必照搬其可能的内部机制

我推荐以下方案：

第一阶段：高速冲刺

MotionProfile 按 ActionClock 推进，KCC 根据技能策略允许跨越指定的地形障碍。

第二阶段：终点解析

如果目标落在墙内，由 `TeleportLandingResolver` 计算一个附近合法落点。此时允许出现少量距离修正，修正上限由技能配置。

第三阶段：动画连续

即使最终落点发生修正，也不要重置大招动画的播放时间。角色应继续保持原来的突进或冲击姿态。

第四阶段：视觉表现

如果最终位置修正较小，可以使用几帧短暂的视觉偏移恢复、残影或冲击特效，减轻用户对位置调整的感知。

这时我们应明确区分：

P_{\\text{Actor}} = P_{\\text{KCC}}P_{\\text{Visual}} = P_{\\text{Actor}} + O_{\\text{visual}}

其中 是短暂的视觉修正偏移。

物理角色位置应该立即处于合法位置。 如果你希望表现“撞进墙后迅速挤出来”，优先让视觉层制造这种感觉，而不是让真实碰撞胶囊持续停留在墙里。

需要注意视觉偏移也有上限，不能让人物模型长期穿墙，或者使攻击判定、受击盒、相机位置和可见模型严重分离。

### 5.2 为什么这比直接使用 ComputePenetration 更好？

举一个厚墙场景：

角色从左边突进，结束时身体中心位于厚墙内部。

`ComputePenetration` 给出的可能只是某个局部接触的最小分离方向。

但游戏设计上希望：

* 如果已经冲过墙体中线，允许出现在右侧。

* 如果还没超过中线，留在左侧。

* 不能凭空把角色推到不相关的房间。

* 不能为了脱离墙体把角色推上天花板或地板下面。

这是游戏规则和空间搜索，而不只是接触物理。

我会将其称为：

Terrain-Aware Landing Resolution（地形感知落点求解）。

它既可服务 Flash，也可以服务高速 Dash、突刺、处决位移、击退与特殊传送。

### 六、如何保证 Flash 与连续 MotionProfile 在同一帧正确执行？

这里建议建立一个明确的 Ordered Motion Pipeline（有序运动命令管线）。

因为一帧的动作进度可能直接从 0.45 跳到 0.65，而闪现事件恰好位于 0.50。

如果先计算整帧的 MP 位移，再执行 Flash，最后结果在简单直线场景中可能一样，但遇到墙壁、旋转、不同碰撞策略时，结果就可能完全不同。

### 正确的处理顺序

假设：

u_0=0.45,\\qquad u_f=0.50,\\qquad u_1=0.65

则必须按时间顺序执行：

\\Delta D_1=D(0.50)-D(0.45)

然后执行 Flash，取得 KCC 的合法落点 。

最后：

\\Delta D_2=D(0.65)-D(0.50)

从 继续执行剩余运动。

```csharp

void AdvanceMotion(
    float previousAction01,
    float currentAction01)
{
    float cursor = previousAction01;

    foreach (var flash in GetFlashEvents(
        previousAction01,
        currentAction01))
    {
        // 先执行闪现前的连续位移。
        MoveContinuous(
            _motionProfile.Sample(flash.Time01)
            - _motionProfile.Sample(cursor));

        // KCC 计算合法终点并提交。
        ResolveAndCommitFlash(flash);

        cursor = flash.Time01;
    }

    // 继续执行闪现后的剩余位移。
    MoveContinuous(
        _motionProfile.Sample(currentAction01)
        - _motionProfile.Sample(cursor));
}
```

这是简化的算法结构，实际还需要事件去重、稳定排序、取消处理、朝向变换以及大位移分段处理。

Flash 应有执行实例标识，防止同一个时间节点因为帧率、重新求值或动画过渡重复触发。

你原来在 AD 的 0–1 Timeline 中放置 Flash 节点，我建议完全保留。MP 可以继续保存 Flash 的运动定义和参数，而 AD Timeline 决定它何时触发。

### 七、KineVance、MP 和 KCC 的 API 现在先确定职责，不冻结具体字段

我们之前已经确定 KineVance 的动画播放 API，没必要让它额外获得物理世界的管理权限。

目前建议的模块结构为：

独立插件与 ARPG 的协作边界

ActionData / Gameplay

Duration · Timeline · Flash 节点 · Cancel Rules

KineVance API

Play / Advance / Seek / Pose

Motion Runtime

MP 曲线 / Flash / 位移事件

Motion Coordinator

生成有序的连续运动、重定位命令

KCC / Terrain Resolver

物理查询、落点选择、实际位置权威

Motion Feedback → KineVance

实际速度、是否接地、是否闪现、姿态纠正上下文

KCC 可以向外部公开两类核心操作，但现阶段不必冻结方法签名。

```csharp

public interface ICharacterMotionExecutor
{
    // 连续运动：允许碰撞、滑动与地形响应。
    MotionResult SolveContinuous(
        in MotionRequest request);

    // 空间重定位：验证落点、应用地形策略。
    RelocationResult ResolveRelocation(
        in RelocationRequest request);
}
```

以后 `MotionResult` 可以提供实际移动距离、碰撞法线、Grounded 状态；`RelocationResult` 则可以提供请求位置、最终位置以及成功、修正或拒绝等结果。

KineVance 可以消费这些反馈来处理脚步、Root Offset、姿态恢复和特效同步，但不应该直接决定技能能否闪现穿墙。

### 八、是否需要额外开发地形 Mesh 系统？

需要研究地形数据，但第一版没必要重新开发一套地形碰撞引擎。

我建议分成三个层次：

| 层次     | 数据来源                                        | 作用                    |
| ------ | ------------------------------------------- | --------------------- |
| 物理碰撞层  | Unity Collider、MeshCollider、TerrainCollider | 人物能否占据某个 3D 空间        |
| 可站立表面层 | Ground Probe、可选 NavMesh                     | 高度、坡度、地形支持、楼层         |
| 地形语义层  | 可选的自定义 Terrain Profile                      | 特定墙体是否可被闪现穿越、禁止区、特殊落点 |

这些数据可以通过一个 Terrain Resolver 访问，但不必全部做成新的 Mesh 资产。

例如一堵普通的城墙，现有的 MeshCollider 已经足以进行基础碰撞和候选落点检测。

只有当我们需要大量地形边界查询、跨墙许可区域、空间加速或自动生成导航候选点时，才值得进一步研究预烘焙边界、导航网格或距离场等结构。

另外建议区别处理地形墙壁和动态角色、敌人。玩家 Flash 穿过敌人与 Flash 穿过墙壁，通常应采用不同的碰撞过滤及重定位规则。

### 九、首批 Unity 实验

| 实验                 | 目标                                  |
| ------------------ | ----------------------------------- |
| FL-01 连续位移叠加 Flash | 2m MP + 0.5m Flash，无遮挡时终点为 2.5m，无回弹 |
| FL-02 闪现到薄墙内部      | 自动选择最近合法侧，符合胶囊尺寸                    |
| FL-03 闪现到厚墙内部      | 超出修正上限时拒绝跨越或落墙前                     |
| FL-04 坡道和台阶        | 落点满足坡度、地面和头顶空间条件                    |
| FL-05 两层地图         | 不错误地把角色送到桥下或楼上                      |
| FL-06 高速技能撞墙       | 姿态时间持续，角色位置合法，不出现无限坠落               |
| FL-07 闪现后取消动作      | 旧 MP 按规则停止，新动作与当前真实位置保持一致           |
| FL-08 时间轴拖动预览      | 只预览位置和姿态，不真实提交物理重定位                 |

未来编辑器里应当支持红色显示非法 Flash 目标点、绿色显示合法落点，并在场景中绘制搜索候选、胶囊体、地面法线和修正位移。这会让你直接观察到底为什么角色被送到了墙的哪一侧。

### 十、技术报告与本轮决定

本轮已单独整理完整的 KCC / Flash / 地形落点架构评审，包含运动分段、地形搜索策略、Unity API 边界、LoL 工程师公开讨论、代码结构以及 14 项测试。

KineVance · 专题 05 技术评审

Unity PhysX KCC / Flash / Terrain-Aware Landing

Markdown · 架构决策、数学模型、地形策略、API 草案、测试矩阵

下载专题 05 完整技术报告

这次可以先确定的结论是：

连续位移使用 KCC 的 Sweep/Slide，瞬间重定位使用独立的安全落点求解，地形穿越规则由技能配置，KineVance 始终不直接管理角色物理位置。

尤其建议保留你最初的设计：MotionProfile 按归一化时间控制 X/Y/Z，Flash 作为时间轴中的独立空间事件叠加执行。 需要升级的是 KCC 对瞬间重定位的支持和合法性验证，而不是修改原有连续位移曲线来模拟闪现。

这些是基于 Unity 6 API 和公开资料形成的设计提案，尚未在 Unity 6 中执行实际碰撞测试。下一正式主线仍是第九轮：Preview、Inspector、Graph Editor 与可视化工作流，届时尤其值得把 Flash 落点、三轴位移、骨骼姿态和墙体碰撞放进同一个可调试预览窗口。

Q：LOL存在这样否机智，撞墙+位移伤害技能，例如凯隐的Q向前冲刺然后旋转，两段伤害，如果第一段唯一贴墙并且墙很厚不能穿过去，就会撞墙，撞墙会使得一段立即结束然后立即接二段旋转斩，这样就达到了快速打出伤害效果，这种机制在3D游戏中如何做，是否还需要地形烘焙或者网格

此外与墙体有关的机制要放在kcc还是放在哪里，这种机制是不是很难在游戏设计阶段敲定呢，还涉及技能动作系统

A：思考了 1m 2s

### KineVance × ARPG 专题 06：碰撞驱动的技能阶段切换

你举的凯隐 Q 是一个非常好的架构案例，因为它揭示了此前讨论 KCC 时尚未深入的一种机制：

碰撞不只是限制角色位移，还可以成为推动技能进入下一阶段的条件。

例如：

```text
凯隐 Q
  第一阶段：向前冲刺 + 第一段伤害
                 │
          ┌──────┴────────┐
          │               │
      正常完成         撞到不可穿越墙壁
          │               │
          └──────┬────────┘
                 ▼
  第二阶段：旋转斩 + 第二段伤害
                 ▼
              后摇结束
```

这不是传统意义上玩家输入触发的 Animation Cancel，而是 Collision-Driven Phase Transition（碰撞驱动的技能阶段切换）。

### 一、先确认《英雄联盟》凯隐 Q 的实际表现

![League of Legends Kayn](https://images.openai.com/static-rsc-4/oAtAOzwNBCOBXimbzkNUUpc2p2tpJrW-M1Fr_gNDzdnG_6aW8NmlrkkVy_QD_zve0NPIjlneihyFWR-904tgPr95UXzhrv_0mz5WyXT-CtG3PyLbPRFPC85ic85OOerTJ9fYYK33CO15alOG05E344Z7R-75Lz5TuM0eXMDrcu3knFRrQTj0RR_U3HUZLAl8?purpose=fullsize)

League of Legends · 凯隐 Q（Reaping Slash）

Q 包含向前冲刺与随后旋转攻击两个阶段。玩家社区长期使用贴墙 Q 的技巧，缩短冲刺阶段，使旋转斩更早发生，从而更快打出两段伤害。mobafire.com +2

不过有个重要细节：不能把它理解成碰到墙就无条件在同一帧结算两段伤害。 实际阶段仍可能存在最短动画锁定、命中时序和服务器判定规则。LoL 不同版本也可能调整相关行为；公开资料不足以证明其内部具体实现。

我们应该借鉴的是这种设计思想：

> 当第一阶段因世界环境而无法继续执行时，不必让角色原地等待整个冲刺动画结束，而可以提前进入下一个合法阶段。

这不仅适用于凯隐 Q，还适用于贴墙冲刺、撞墙重击、被阻挡的突刺、冲锋接横扫等动作。

### 二、最重要的职责划分：KCC 只报告碰撞，Action 决定后果

这个机制不应该完整地放在 KCC 内。

原因很简单：KCC 不知道角色正在使用凯隐 Q、普通 Dash、闪避还是盾牌冲锋。

同一堵墙，可能触发四种完全不同的结果：

| 动作    | 碰到墙后的设计         |
| ----- | --------------- |
| 普通移动  | 停止法向运动，允许沿墙滑动   |
| 凯隐式 Q | 提前结束冲刺，进入旋转斩    |
| 盾牌冲锋  | 停止冲锋，触发撞击特效或眩晕  |
| 可穿墙技能 | 根据穿越规则继续移动或调整终点 |

因此应建立这样的调用关系：

碰撞驱动技能切换的系统职责

ActionRuntime — Dash 阶段

当前处于哪个技能阶段、该阶段有哪些规则

MotionProfile

生成本帧期望的三轴位移

KCC + PhysX

Sweep / Slide / Grounding / Collision

MotionResult：Blocked

实际移动、碰撞法线、碰撞类型、受阻比例

Action Phase Resolver

查当前技能配置：Blocked → Spin

Combat

开启旋转斩伤害阶段

KineVance

Dash → Spin 姿态过渡

我建议明确两条规则：

规则一：KCC 不引用 ActionData。 它只返回运动结果，不负责修改战斗状态机。

规则二：ActionRuntime 不自己重新计算墙体碰撞。 它消费 KCC 已经求解的结果，决定技能如何响应。

这能避免未来同时维护两套碰撞判断，产生“角色已经撞墙，技能却认为还没撞”的问题。

### 三、在 3D ARPG 中，怎样实现撞墙立即进入下一阶段？

假设我们制作一套类似凯隐 Q 的技能：

| 阶段       | 正常时长   | 行为                 |
| -------- | ------ | ------------------ |
| Dash     | 0.35 秒 | 向前突进 2 米，沿途产生第一段伤害 |
| Spin     | 0.25 秒 | 原地旋转攻击，产生第二段伤害     |
| Recovery | 0.20 秒 | 姿态回收，逐渐开放取消权限      |

正常情况下：

正常释放

Dash · 0.35s

Spin · 0.25s

Recovery

撞墙提前切换

Dash

Spin · 0.25s

Recovery

假设 0.12 秒时撞墙，Dash 立即结束，总动作时长由 0.80 秒缩短至 0.57 秒。这是一种候选技能规则，不是凯隐的官方数值。

最关键的就是：

碰撞可以结束当前 Phase，而不必结束整个 Action。

### 3.1 原先的归一化 Action Timeline 怎么办？

你之前已经确定了 ActionData 使用 0–1 归一化时间轴。

这个设计可以保留，但加入一个概念：Phase-local Timeline（阶段局部时间轴）。

例如：

```text
Action: ReapingSlash
│
├── Phase 01: Dash
│   ├── MotionProfile: ForwardDash
│   ├── Animation: DashClip
│   ├── DamageTrack: DashHit
│   └── Transitions
│       ├── OnDurationEnd → Spin
│       └── OnMovementBlocked → Spin
│
├── Phase 02: Spin
│   ├── MotionProfile: None
│   ├── Animation: SpinClip
│   ├── DamageTrack: SpinHit
│   └── OnDurationEnd → Recovery
│
└── Phase 03: Recovery
    ├── Animation: RecoveryClip
    ├── CancelWindows
    └── OnDurationEnd → Complete
```

这不意味着以后所有技能必须分成多个 ActionDataSO。

一个 ActionData 内部可以包含多个语义阶段，每个阶段拥有自己的 0–1 时间轴，外部依然可以使用统一的 Action Timeline 编辑器。

当第一阶段提前结束时，只结束 Dash，进入 Spin。

这样做的好处是不会因为阶段切换而必须强行跳过整个 Action 的大量时间点。

### 3.2 特别注意：不能直接把 Action 进度从 0.15 改成 0.45

假设 Dash 占全局 Action Timeline 的 `0.0–0.45`。

角色在 0.15 撞墙。

如果直接执行：

```csharp
action.NormalizedTime = 0.45f;
```

就会产生一个危险问题：

系统可能认为动作已经经历了 0.15–0.45 之间的全部事件。

其中可能包含尚未执行的伤害、Flash、音效以及运动节点。

你之前设计的跨时间区间事件检测，本来是为了避免跳帧漏事件；在这里反而可能错误补发被跳过阶段的内容。

因此需要区分：

* `AdvanceTime`：动作真实经历了一段时间，需要检测区间事件。

* `SkipPhaseRemainder`：因碰撞提前终止该阶段，丢弃未发生的阶段事件。

* `EnterNextPhase`：建立新阶段的事件游标与时间起点。

这三种语义不能由一个 `SetNormalizedTime` 代替。

### 四、KCC 怎样判断“真的撞墙，应该提前结束冲刺”？

不能简单依靠：

```csharp
if (hit.collider != null)
    EndDash();
```

因为角色冲刺时可能触碰到：

* 斜坡。

* 楼梯。

* 地面。

* 墙体边缘。

* 可滑动的墙面。

* 敌人的碰撞体。

这些接触不一定应该终止冲刺。

### 4.1 建议 KCC 返回完整的运动结果

例如：

```csharp

public readonly struct MotionResult
{
    public readonly Vector3 RequestedDelta;
    public readonly Vector3 ActualDelta;

    public readonly bool HasBlockingContact;
    public readonly Vector3 BlockingNormal;

    public readonly Collider BlockingCollider;

    public readonly bool IsGrounded;
}
```

这是 API 方向示意，不是要现在冻结字段。

对于一次位移，可以计算沿期望运动方向的推进比例：

\\rho=
\\frac{
\\max(0,\\Delta\\mathbf p_{\\text{actual}}\\cdot\\hat{\\mathbf d})
}{
\\|\\Delta\\mathbf p_{\\text{requested}}\\|
}

其中 是期望位移的单位方向。分母接近零时，应该跳过该判定。

例如：

| 请求前移 | 实际前移  | 比例   | 解释    |
| ---- | ----- | ---- | ----- |
| 0.2m | 0.2m  | 1.00 | 正常    |
| 0.2m | 0.17m | 0.85 | 轻微受阻  |
| 0.2m | 0.04m | 0.20 | 明显受阻  |
| 0.2m | 0m    | 0.00 | 完全被阻挡 |

但仅有 还不够。

例如角色主动向墙边斜向冲刺，虽然有法向碰撞，但 KCC 通过 Slide 仍能沿墙移动。这时是否提前结束冲刺，属于技能规则。

我建议 KCC 首先完成 Step、Slide 等正常运动求解，然后向上层提供实际受阻情况。

对于凯隐式技能，阶段规则可以是：

> 当角色碰到属于阻挡地形的 Collider，且无法在期望冲刺方向获得足够推进时，结束 Dash 并进入 Spin。

在实际实现中，还需考虑碰撞法线、地面坡度、最小位移量以及微小接触误差，避免角色经过地面缝隙时错误触发旋转斩。

### 4.2 这一层需不需要自行烘焙地形？

普通的撞墙结束冲刺，不需要。

Unity PhysX 的 CapsuleCast、Overlap 和 Collider 就可以提供所需的基础碰撞信息。你现有的 Sweep + Slide KCC 已经拥有主要基础。Unity 官方的角色控制器示例也采用类似的碰撞法线和滑动求解思路。Scripting API: Physics.CapsuleCast +1

场景：冲刺被墙阻挡

只有当你需要实现“薄墙允许穿过、厚墙不允许穿过”“墙内目标自动调整到正确一侧”等行为时，才需要进一步研究障碍厚度、落点搜索和地形语义。

这属于我们上一轮的 `Terrain-Aware Landing Resolver`，不是凯隐式撞墙切阶段的最低前置条件。

### 五、如何保证碰撞后两段伤害都正确触发？

这个机制有一个容易忽略的陷阱：

冲刺被墙挡住，不代表第一段伤害应该自动命中敌人。

应将 Dash 伤害与 Spin 伤害分别处理。

例如：

DashDamage

根据 Dash 阶段实际扫过的攻击判定区域命中目标，并记录已命中的对象。

Blocked → Phase Change

结束第一阶段的剩余位移，不凭空补发未发生的伤害。

SpinDamage

使用第二阶段独立的近战判定区域，同一敌人可以再次被命中。

因此建议把 Hit Registry 按动作执行实例与伤害阶段管理。

例如：

```text
ActionExecution #125
├── DashDamage
│   ├── Enemy A : Hit
│   └── Enemy B : Hit
│
└── SpinDamage
    ├── Enemy A : Hit
    └── Enemy B : Hit
```

这样 Enemy A 可以分别承受 Dash 和 Spin 的伤害，但不会由于同一阶段发生多次碰撞求解而重复受到 DashDamage。

如果设计上希望贴墙 Q 在没有实际冲刺距离时也拥有第一段伤害，应当明确配置 Dash 开始时的攻击判定，而不是让 KCC 的墙体碰撞自动制造伤害。

### 同一帧完成阶段切换怎么办？

假设一帧对应的动作时间为 16.7 毫秒，角色在其中第 5 毫秒撞墙。

理想情况下：

* 前约 5 毫秒执行 Dash 运动与攻击检测。

* 碰撞发生时结束 Dash。

* 剩余时间由新 Spin 阶段根据自身规则推进。

但这要求运动求解器能够报告足够准确的碰撞发生比例，并允许 ActionRuntime 在同一个逻辑 Tick 中处理多个有序阶段。

第一版也可以选择碰撞后本帧结束 Dash、下一帧开始 Spin，只是会增加最多一个逻辑 Tick 的响应延迟。

对于高性能动作游戏，我建议最终支持同 Tick 阶段切换，并限制单帧最大阶段跳转次数，防止错误配置造成无限循环。

### 六、动画会不会因为提前切换而“瞬闪”？

这与你之前特别关心的动画姿态连续性直接相关。

角色正常 Dash 时，可能处于明显前倾、身体展开的姿态；Spin 动画的第 0 帧则可能是站直、准备旋转的姿态。

如果碰撞后立刻执行：

```csharp
DashAnimation.Stop();
SpinAnimation.Play();
```

就可能出现你说的身体突然闪一下。

正确的分层处理是：

Gameplay 阶段可以立即切换，但视觉姿态仍由 KineVance 决定如何衔接。

例如：

一次碰撞，不同系统的变化时序

| 系统            | 碰撞瞬间         | 后续处理                |
| ------------- | ------------ | ------------------- |
| MotionProfile | 立即停止 Dash 位移 | Spin 运动策略接管         |
| ActionRuntime | 进入 Spin      | 按 Spin 时间轨道执行       |
| KineVance     | 接收过渡请求       | 短 CrossFade 或姿态惯性修正 |
| Hit System    | 结束 Dash 判定   | 独立启动 Spin 判定        |

我们甚至可以为 `Dash → Spin` 配置一组专用过渡策略，而不是使用通用的攻击 CrossFade。

例如让角色在保持前倾的同时开始旋转，上半身先接入新姿态，骨盆与腿部稍后接管。

但这种分层过渡也要小心：如果武器旋转依赖骨盆，过度拆分反而会造成武器轨迹异常。

因此需要通过实际动作素材验证，而不是默认分层越复杂越好。

### 七、这些技能机制在游戏设计阶段很难一次确定吗？

确实很难，而且我不建议在框架阶段提前把所有技能碰撞行为定死。

例如，贴墙缩短动作会带来一个值得讨论的设计后果：玩家可能主动寻找墙壁，把原本需要 0.8 秒的技能压缩成更短时间，从而提高瞬间伤害。

这可能是一种很有趣的高级技巧，也可能是一种破坏平衡的漏洞。

你完全可以选择不同的规则：

| 碰撞后规则                   | 玩法结果                 |
| ----------------------- | -------------------- |
| ContinueTime            | 位移停止，但仍等到原 Dash 时间结束 |
| AdvanceImmediately      | 直接进入下一个阶段，鼓励贴墙技巧     |
| AdvanceAfterMinimumTime | 提前切换，但保证最短起手时间       |
| CancelAction            | 整个技能中断，作为碰撞惩罚        |
| BounceOrRebound         | 撞墙后反弹或触发另一段动作        |

框架要确定的是这些机制如何表达，而不是替游戏设计者决定哪一种最合理。

我建议采取三级设计。

第一层是稳定的通用事件语义，例如 `MovementBlocked`、`GroundContact`、`ReachedDestination`、`MovementCompleted`。

第二层是技能阶段的转换规则，例如“受到 MovementBlocked 后进入 Spin”。

第三层是具体角色的手感配置，例如最短冲刺时间、允许的提前切换时机、伤害是否保留，以及视觉过渡怎样处理。

这三层一旦分开，以后添加新技能就不必改写 KCC。

### 八、对 ActionData、MP、KCC 的最终建议

我建议把这个功能归入 ActionData 的阶段过渡规则，而不是塞进 MotionProfile。

```text
ActionData
├── Phase: Dash
│   ├── AnimationBinding
│   ├── MotionProfile
│   ├── DamageTrack
│   └── PhaseTransitions
│       ├── DurationEnd → Spin
│       └── MovementBlocked → Spin
│
├── Phase: Spin
│   ├── AnimationBinding
│   ├── DamageTrack
│   └── DurationEnd → Recovery
│
└── Phase: Recovery
    ├── AnimationBinding
    ├── CancelWindows
    └── DurationEnd → Complete
```

而 KCC 对外提供的是标准运动结果；MotionProfile 只负责生成期望位移；KineVance 只负责姿态播放、速度和过渡。

这四种能力都需要对外 API，但具体结构体和字段现在不必定案。

### 最值得先做的四个 Unity 实验

| 实验     | 场景           | 验收重点                  |
| ------ | ------------ | --------------------- |
| ACT-01 | 开阔区域正常 Q     | 完成 Dash→Spin→Recovery |
| ACT-02 | 紧贴厚墙释放 Q     | Dash 迅速结束，Spin 正常发生   |
| ACT-03 | 斜向墙壁释放 Q     | 区分滑动与真正受阻             |
| ACT-04 | 上坡、楼梯、墙角释放 Q | 不误判地面为墙、不穿地、姿态不闪      |

完成这些测试，再讨论是否加入薄墙穿越、特殊 Terrain Tag、落点烘焙和多层地形就更稳妥。

本次的核心架构结论：

> KCC 决定角色能否移动；MotionProfile 决定角色想怎样移动；ActionRuntime 决定移动被阻挡后技能发生什么；KineVance 决定技能变化怎样表现得自然。

这正是你重启 ARPG 框架时值得保留的一条边界。它使复杂动作系统能够拥有凯隐 Q 这样的环境交互机制，同时避免让 KCC 逐渐变成一个包含所有技能特殊规则的巨大类。

后续可以把这一专题的 `Collision-Driven Phase Transition` 正式纳入 Action Timeline 架构评审；既定的第九轮动画编辑器主线仍然保留。

Q：多个阶段语义在skillroute上实现过了，具体参考另一个gpt聊天项目（3D core drive）  
Skillroute包括skillsatge，每个stage持有一个ad，但是对于单阶段技能这样配置有些过于繁琐，并且之后有了Combat Flow Graph，我可以实现单键单阶段技能，连段 派生，多阶段技能（触发首段自动衔接的连段，一般连段需要前置战斗上下文和按键，在CFG中这样也能实现。我又有一个构想，就是有事件通知CFG一阶段结束，那么他就能自动的衔接下一段了啊，不过这些是构想，具体还需要结合CFG是重做，暂时不做过多结论）

可见战斗动作和动画紧密联动。对以上展开必要的开放性讨论后，继续KV插件设计和开发与pro v8.0源码研究

思考了 4m 17s

### KineVance · SkillRoute / Combat Flow Graph 协作评审与第九轮源码研究

你这次补充纠正了前面讨论中的一个重要偏差：我们不应该为了“撞墙后提前进入下一动作”，再设计一套独立于 SkillRoute 和 Combat Flow Graph（CFG）的技能阶段系统。

重新查阅「3D core drive」相关架构资料后，可以确认，你此前已经建立了以下设计基础：

* `SkillEntry → SkillRoute → SkillStage → ActionData`，每个 Stage 持有 ActionData。

* `SkillRouteRuntime` 已设计了 `Auto`、`OnInput`、`OnHit`、`OnRelease`、`OnTimer` 等推进触发方式。

* `CombatGraphRunner` 已被纳入旧工程的架构清单，CFG 用于表达动作之间的关系。

* `ActionTimeline` 负责动作归一化时间、事件和取消窗口，MotionProfile 负责位移。

旧架构文档还明确记录了 `NextStage` 和 `NextRoute` 两种推进方向。

因此，“一段动作结束后通知 CFG 自动进入下一段”并不是从零开始的新机制，而是值得在现有 `Auto` 转换逻辑上进一步统一的一种事件驱动方式。

不过，当前资料不足以证明你后来版本的 CFG 已完整支持全部自动衔接、碰撞触发与跨阶段状态迁移。下面会把它们作为重制版的候选设计，而不是已经实现的功能。

### 一、先解决 SkillRoute 和 CFG 的职责重叠

你面临的真实问题，不是功能不足，而是多个系统可能都在回答同一个问题：

> 当前 Action 结束后，下一步应该执行什么？

需要避免的双重流程控制

SkillRouteRuntime

Stage 推进、Transition、CD

CombatGraphRunner

动作节点、分支与连接

同一个 ActionComplete 事件

如果两个系统都独立提交下一动作，可能出现双重推进

我建议先保留两项核心原则：

第一：ActionRuntime 负责报告自身结束的事实，不负责决定下一动作是谁。

第二：同一时刻的下一动作，必须由一个确定的流程仲裁者统一提交。

这个仲裁者将来可能是 CFG Runner，也可能是 Route/CFG 共用的执行服务。现在不必冻结具体类型名，但必须避免 Route 和 CFG 同时执行 `EnterNextAction()`。

### 二、单阶段技能不应强制创建 SkillStage 和 SkillRoute

你现在不喜欢单阶段技能的配置负担，这个问题值得解决。但解决方式应该优先发生在资产编辑层，而不是急着废除已存在的运行时抽象。

| 使用场景      | 作者最直观的配置                | 运行时可以怎样处理       |
| --------- | ----------------------- | --------------- |
| 单键单阶段攻击   | 直接指定一个 ActionData       | 生成统一的单动作执行入口    |
| 普通连段      | CFG 连接 Action A、B、C     | 输入窗口和战斗上下文控制转移  |
| 自动多阶段技能   | CFG 连接多个 Action         | 前一动作完成后自动触发下一动作 |
| 盲僧式二段技能   | Route / CFG 加命中、输入和时间条件 | 保持跨阶段上下文与冷却语义   |
| 复杂蓄力、派生技能 | Route 与 CFG 的组合         | 使用统一流程仲裁，不重复执行  |

注意，表格中的“生成统一入口”并不要求烘焙出额外 SO。它可以是运行时适配对象，或者 CFG 的一个直接引用 ActionData 的节点。

从你旧项目的记录看，CFG 曾经采用过引用已有 Route/Action 资源，而不是生成新动作资产的设计。这个方向值得保留。

### 对自动衔接构想，我建议采用事件事实 + CFG 条件边

候选 CFG：一套图表达四种不同动作关系

例如，`Dash` 完成时发布一个内部执行事实：

```csharp
ActionFinished(
    executionId,
    actionId,
    completionReason);
```

`completionReason` 可以区分正常完成、受阻提前结束、玩家取消等情况。

CFG 接收这一事实后，评估是否存在合法的后继连接，并非接到消息就无条件自动切换。

这样一条边可以表达 `OnCompleted → Spin`，另一条边可以表达 `OnBlocked → Spin`。

但应注意：旧架构已经有 `Auto` 和 `OnHit` 等触发方式，新设计应当先复用已有 Transition Evaluator，避免仅仅换个名字又新建一套规则引擎。

还有一个重要边界：动作真正完成不等于动画 Clip 播完。 Action 的 Duration 可以独立于 ClipLength，动画甚至能在 Gameplay 切换后短暂淡出。因此自动衔接应由 ActionRuntime 的完成事实驱动，而不是由 KineVance 的 Animation End Event 直接驱动。

### 三、阶段结束通知应是同步执行事实，不是普通消息广播

你原来已经有用于 UI、音效等非热路径的消息分发机制。我不建议让 CFG 依赖这条通用消息总线推进战斗动作。

对于阶段切换，建议采用：

```text
ActionRuntime
   │
   ├─ 正常完成
   ├─ 撞墙提前完成
   ├─ 被外部动作取消
   └─ 执行失败
           │
           ▼
    Execution Fact
    ├─ ExecutionId
    ├─ ActionId
    ├─ CompletionReason
    └─ CombatContext
           │
           ▼
      Flow Resolver
    ├─ 时间窗口
    ├─ 输入缓冲
    ├─ 命中条件
    ├─ GameplayTags
    └─ 优先级
           │
           ▼
    唯一的转移提交
           │
           ├─ 下一 ActionRuntime
           ├─ MotionProfile 切换
           └─ KineVance 过渡请求
```

这里有三个值得提前规定的约束。

事件只能报告事实，不能替流程决策者做选择。 比如 `OnBlocked` 可以成为一条 CFG 边的触发条件，但不意味着所有受阻技能都自动进入下一阶段。

流程提交必须有防重入保护。 同一 Tick 中可能同时出现动作时间结束、撞墙和玩家输入。应先收集候选转换，再按明确的优先级选择一次，而不是每收到一个事件就立即改状态。

自动推进与玩家取消必须区分。 例如 Dash 撞墙正常进入 Spin，这是技能自身设计的内部转换；玩家闪避取消 Dash，则是外部动作抢占。它们的伤害、CD、资源和旧 MotionProfile 结算规则可能不同。

至于 CFG 是否完全替代 `SkillRouteRuntime` 的阶段推进，现阶段我倾向于统一执行权威，但暂不决定删掉哪一个模块。先通过三个场景验证：普通单动作、自动多段、需要输入与命中条件的派生动作。

### 第九轮：Animancer Pro 8.0 编辑器与预览源码剖析

这轮的主要问题是：

KineVance 应该先开发什么样的编辑器，才能真正达到你希望的商业插件质量，同时避免早期 ARPG 工程里 Inspector、SO 和 Graph 各自重复实现相同功能？

### 四、重新检查源码后的四个关键发现

| Animancer v8.0 文件                | 实际实现                                   | KineVance 应借鉴什么    |
| -------------------------------- | -------------------------------------- | ------------------ |
| TransitionPreviewWindow.cs       | 预览窗口继承 SceneView                       | 完整 Scene 交互和角色预览   |
| TransitionPreviewWindow.Scene.cs | 使用独立 Preview Scene                     | 不污染实际游戏场景          |
| TransitionPreviewPlayer.cs       | 播放 From/To Transition，手动计算过渡并 Evaluate | 可随机跳转的动作过渡实验室      |
| AnimancerPreviewRenderer.cs      | 使用 PreviewRenderUtility                | 轻量级 Inspector 模型预览 |
| TimelineGUI.cs                   | 显示事件标记、Fade 区间、时间刻度，支持拖动               | 动画时间轴编辑的基础交互       |
| TransitionLibraryWindow.cs       | 独立编辑过渡资产与修正配置                          | 过渡策略的集中可视化         |

这些都是重新从你上传的 v8.0.0 Package 中读取的文件。

其中有两个之前没有讲透的地方。

### 4.1 Animancer 实际使用两种预览路径

第一种是基于 SceneView 的 Transition Preview。 它使用独立的 `EditorSceneManager.NewPreviewScene()`，在自己的 Scene 中实例化角色。适合需要移动相机、查看场景对象的预览工具。

第二种是基于 PreviewRenderUtility 的紧凑预览。 它可以把一个角色渲染在 Inspector 或其他小型区域中，不需要为每个预览都打开完整 SceneView。

这是两种可以并存的方案，不需要只选择一种。

### 4.2 Animancer 的过渡预览不是简单等待真实时间播放

`TransitionPreviewPlayer.cs` 会根据用户所选的预览时间，重建当前应该出现的 From/To 状态、动画时间以及 Fade 权重，然后调用 `Graph.Evaluate()`。

这非常适合做编辑器拖动预览。

但是它也揭示了一项限制：

一个能够随机访问姿态的预览器，不自动等同于能准确模拟任意历史依赖系统的预览器。

例如 Inertialization 依赖上一段姿态和速度；Foot Lock 依赖历史接地点；Flash、KCC 和事件又依赖有序执行过程。

对于这些情况，直接把时间滑块从 0.2 拖到 0.8，不一定能得到与真实连续播放相同的结果。

所以 KineVance 不能只提供一种 Preview。

### 五、KineVance 的编辑器应该怎样组织？

我建议我们不再把动画编辑器设计成一个个彼此孤立的 Inspector，而是提供一个统一的 Animation Workspace。

KineVance Animation Workspace

界面布局概念

Character Preview

Pose / Simulate

Properties

Animation

Attack_Heavy

Clip Range

0.15 – 0.92

Timing

Fit to Duration

Transition

CrossFade

Unified Timeline

0.00 — 1.00

Clip

Rate

Markers

Motion

布局概念图：不同轨道可以统一预览，但具体内容来自各自的资产数据，不意味着由 KineVance 接管 Gameplay Timeline 或 MotionProfile。

与旧工程不同，我希望编辑器有三个清晰的工作模式。

| 模式             | 核心任务                                | 关键价值                      |
| -------------- | ----------------------------------- | ------------------------- |
| Pose Preview   | 拖动时间、查看骨骼和姿态                        | 快速编辑 ClipRange、时间曲线和 Mask |
| Transition Lab | 对比 A→B、硬切、CrossFade、Inertialization | 专门解决你关心的动作瞬闪              |
| Simulation Lab | 按真实顺序执行时间、事件、位移和碰撞                  | 检验 Dash 撞墙、自动衔接及 KCC 协同   |

这里我比较坚定的一点是：不要让 CFG 的开发进度阻挡 KineVance 编辑器的开发。

KineVance 应当能在没有 CFG、ActionData、MotionProfile 的普通 Unity 工程中独立完成动画预览和过渡测试。之后通过适配层读取 ActionData 中的 AnimationBinding，就可以自然接入 ARPG。

### 编辑器底层技术选型

* UI Toolkit：主窗口、Inspector、资产导航和布局。

* PreviewRenderUtility / 独立 Preview Scene：角色模型与动画预览。

* 专用 Timeline：Clip 裁剪、速率曲线、事件和骨骼相位标记。

* Graph Toolkit：作为后续节点编辑器候选，不让 Runtime 依赖它。

Unity 官方确认 Graph Toolkit 在 Unity 6.2 开始以实验性工具包推出，之后不同 Unity 6 版本仍存在较大演进。因此，建议先固定最小支持的 Unity 6 小版本，再决定具体 Graph Toolkit 适配方式。Unity Discussions +1

### 六、本轮还实际建立了一个原创开发原型

这次不只停留在架构讨论。我制作了一份独立的 KineVance Preview Lab 0.1 原型源码包，不依赖 Animancer，也不包含其商业源码。

KineVance Preview Lab — Prototype 0.1

Unity 6 · UPM 结构 · Runtime / Editor asmdef · 原创 C# 源码

下载 Unity 原型源码 ZIP

原型目前包含：

* `PiecewiseRateMap`：我们确定的分段线性速率曲线、解析积分、归一化时间映射。

* `KineVancePreviewLabWindow`：选择模型 Prefab 和 AnimationClip，通过 Unity Playables 手动采样姿态。

* 独立 Runtime / Editor 程序集定义。

* 曲线端点、单调性和非法倍率的 NUnit 测试草案。

可以作为 Unity 6 的本地 Package 导入。打开路径为 Window → KineVance → Preview Lab (Prototype)。当前仅支持单 Clip 和固定示例速率曲线。

我用离线数学检查验证了这条示例速率曲线的积分结果：

I=0.94,\\qquad F(0)=0,\\qquad F(1)=1

并验证了归一化后的时间映射保持单调、ZIP 文件结构完整。

但这里必须明确区分：源码已经生成，数学已离线验证；尚未在 Unity 6 中编译或运行预览窗口。 因此它是供后续集成与修正的研究原型，不是已经完成验收的产品功能。

这恰恰符合我们重启工程时应采取的节奏：每次增加一个独立、可以验证的小模块，而不是一口气扩展数万行框架代码。

### 七、第九轮的架构决策与开发优先级

| 决策               | 当前建议                                   | 状态     |
| ---------------- | -------------------------------------- | ------ |
| 单阶段技能入口          | 允许直接引用 ActionData，不强制创建 Route/Stage 资产 | 原则建议   |
| SkillRoute 与 CFG | 统一流程提交权威，保留已有机制直到迁移验证                  | 开放     |
| Action 完成通知      | 同步执行事实，由流程仲裁者评估                        | 原则建议   |
| KineVance 与 CFG  | Runtime 完全解耦，通过外部适配接口协作                | 建议确定   |
| 动画编辑器            | 优先 Pose Preview、Transition Lab         | 开始原型   |
| 复杂节点编辑器          | 推迟到基础 Runtime/Preview 稳定之后             | 待版本选型  |
| 自定义 Time Warp    | 使用积分归一化，保留独立 SeekPose 语义               | 数学验证完成 |

### 完整源码评审与架构报告

KineVance · 第九轮技术评审

SkillRoute / CFG 协同、Animancer Editor 源码、预览架构、API 边界、开发计划及测试矩阵

下载第九轮完整 Markdown 报告

### 八、下一步应该怎样推进？

本轮实际上让我们的研究方向更加明确了。

你的旧 ARPG 已经有相当完整的战斗动作编排经验，因此在重制时，不必急着让 KineVance 成为第二套 Combat Flow Graph，也不需要替旧 SkillRoute 再开发一套 Stage Runtime。

KineVance 应先把独立动画领域做好：Clip 播放、Time Warping、混合、过渡、骨骼分层、姿态诊断和高质量编辑器。

等这些基础稳定，再通过独立的 ARPG Adapter，把 ActionData 和 CFG 的动作请求转换为 KineVance 能理解的播放与过渡请求。

这样将来无论 CFG 选择重构、合并 SkillRoute，还是继续保留两者的协同，KineVance 都不需要跟着大规模重写。

第九轮已经完成静态源码研究和第一版预览原型交付。下一轮应进入既定的第十轮：运行时性能、Graph 生命周期、资源管理、UPM 商业插件结构与自动化测试。 但在大规模开发前，首要实践任务仍然是把本轮 Preview Lab 在实际 Unity 6 工程中编译、运行和修正。

之前项目开发使用节点处理器这个插件，nodeprocessor，大概是这个  
与graph toolkit相比哪个更好，反正之前的开发体验让我感觉不是很好

思考了 1m 22s

### 结论：KineVance 倾向选择 Graph Toolkit，但不能直接认定它比 NodeGraphProcessor 更好用

你说的应该是 [NodeGraphProcessor](https://github.com/alelievr/NodeGraphProcessor?utm_source=chatgpt.com)，作者是 Antoine Lelievre。它是基于 Unity UI Toolkit 和旧版 `GraphView` 的开源节点编辑框架，采用 MIT 许可证。GitHub

在你准备重制的 Unity 6 动画插件里，我的技术选择是：

优先验证 Unity Graph Toolkit；如果它无法满足动画缩略图节点、复杂自定义节点外观和运行时可视化调试的要求，再选择自研节点视图层，而不是直接回到 NodeGraphProcessor。

原因不是 NodeGraphProcessor 不好，而是 KineVance 的需求已经超过普通数据处理节点编辑器：你希望直接在节点中显示动作画面、预览混合过程、编辑 ClipRange 与过渡，还要支持姿态诊断。

不过我也要纠正一个可能的预期：Graph Toolkit 是新的官方框架，不代表它自动提供更好的 UX。 如果节点布局、资产选择、信息密度和调试工作流没有设计好，换底层框架仍然可能重复旧项目的问题。

### 一、先看两者的实际界面

![GitHub - alelievr/NodeGraphProcessor: Node graph editor framework focused on data processing using Unity UIElements and C# 4.6 · GitHub](https://images.openai.com/static-rsc-4/KMKt4aP3dcpugq6wxKEXexL8xX-d8k9rt7lJwXuYGje4a_CmPtd6Ju6hKJgnj37jamEbAbea1mFoiPPKbVgOWGFW3yQO27Vsdv8gt74hus_jTZI-iha2z1Xj_wzpWWy4IKRNuYhwGn8BVN_Ba6EsdJy8FJ2hp-EolduiGAXowo_xwB9Mk5QelLwhBw-6K54f?purpose=fullsize)

NodeGraphProcessor

成熟的通用节点连接界面，典型示例以数据端口、连线和字段为主。

![Unity’s Graph Toolkit (Experimental), AVAILABLE TODAY in Unity 6.2! - Page 21 - Visual Scripting - Unity Discussions](https://images.openai.com/static-rsc-4/1CoGMezHgXrM15L7IYgTdZ2YA1sLv4MyfwytaxA9xvOiSbb79FKuwD-E1zMiVjpY-N_wh6ZElnZNw7Xxs2JM7cAtA18olZnROi1UTi4uxRCfo6bey07K99atuH4nyjF2xtvX_ii5BKxVR-P9DZHmghdEmv_-C5Mj2ts14H04WJr-4g4LAdBriNHUwJOMi_M5?purpose=fullsize)

Unity Graph Toolkit

官方图编辑框架，具有图属性面板、搜索菜单、节点和其他组织工具。

这两者本质上都是提供节点编辑器的基础能力，而不是已经完成的动画编辑器。

它们都不会因为你给某个节点绑定 `AnimationClip`，就自动生成该动作的动态缩略图、与目标姿态的对比，以及动画播放进度显示。

那些才是 KineVance 真正需要设计的产品功能。

### 二、关键能力对比

| 比较维度                | NodeGraphProcessor       | Graph Toolkit               |
| ------------------- | ------------------------ | --------------------------- |
| 技术基础                | 旧 GraphView + UI Toolkit | Unity 官方新图框架                |
| 节点和连线               | 成熟，可高度自定义                | 官方统一模型与交互                   |
| 自定义节点 UI            | 比较直接，BaseNodeView 等扩展点   | 新版本大幅改善，尤其 6.7              |
| 序列化                 | 自带图资产与数据序列化              | 官方图模型和资产管理                  |
| Undo / Copy / Paste | 已有实现                     | 官方框架内置支持                    |
| 状态机式图               | 需要自己开发                   | 6.7 新增专门的 State Machine API |
| 动画缩略图节点             | 需要自行实现                   | 同样需要自行实现                    |
| Runtime 执行          | 提供图处理机制，但战斗逻辑仍需定制        | 不提供执行后端，需要自己实现              |
| Unity 版本跨度          | 旧版本兼容范围更宽                | 功能随 Unity 6 小版本快速变化         |
| 长期维护                | 依赖开源项目及自行适配              | 官方持续演进，但存在 API 迁移成本         |

两者最大的实际区别是：NodeGraphProcessor 给你较自由的节点视图扩展能力；Graph Toolkit 正在提供更完整的官方图数据模型和编辑工作流。GitHub +2

### 需要特别注意的版本差异

Unity 6.2–6.3

Graph Toolkit 仍主要作为实验性 Package 使用，节点外观深度定制受限。

Unity 6.4–6.6

成为 Editor 内置模块，逐步增加节点样式、工具栏、端口和图形自定义能力。

Unity 6.7 Beta

新增专门的 State Machine 模型和 NodeView<T>，允许向节点直接注入自定义 VisualElement。

尤其是 2026 年 9 月公布的 Unity 6.7 Beta，新增的 `NodeView<T>` 很值得关注。它开放节点根 `VisualElement`，使我们能够添加动画预览、滑块、按钮等自定义界面。Unity Discussions +1

这就意味着，你以前很想要的这种节点不再只是一个比较困难的绕行方案：

KineVance 理想的动画动作节点

Heavy Attack

Animated Pose Preview

0.43

Clip · Attack_Heavy

CrossFade

这是 KineVance 的 UI 目标示意，而不是 Graph Toolkit 已经提供的动画节点控件。

但是，6.7 目前是 Beta，不能为了 `NodeView<T>` 就要求所有购买插件的 Unity 开发者升级到测试版本。

这恰好是当前两种方案最大的取舍。

### 三、为什么你以前使用 NodeGraphProcessor 体验不好？

我认为需要把“框架不好用”和“编辑器产品设计不好用”分开判断。

结合你之前 ARPG 的可视化工具开发经历，主要有四种可能。

### 1\. 它更偏向数据处理图，而你需要的是动作编排图

NodeGraphProcessor 最初主要面向数据处理、节点依赖和条件计算。GitHub

但你的 Combat Flow Graph 更接近：

* 一段动作是什么。

* 在什么条件下能进入另一段。

* 从哪里开始播放目标动画。

* 哪些取消条件当前成立。

* 当前实际执行到哪个动作。

这并不需要每个节点都暴露大量数据输入输出端口。

比如：

```text
不理想：
AttackNode
  ├─ Duration Input
  ├─ Clip Input
  ├─ Speed Input
  ├─ Motion Input
  ├─ Damage Input
  ├─ Cancel Input
  └─ Next Output

更理想：
┌────────────────┐
│ Attack_Heavy   │
│ [动画预览图]    │
│ Duration 0.82s │
└────────────────┘
         │
    [OnCompleted]
         ▼
    Next Action
```

核心数据应该在 ActionData 和 AnimationBinding 中。图节点主要表达动作之间的关系，不应成为第二套完整 Inspector。

### 2\. 把所有东西都做成节点，反而增加编辑成本

对于 KineVance，我不建议以下功能默认采用节点图：

| 功能                   | 更适合的编辑器       |
| -------------------- | ------------- |
| Clip 裁剪、动画速度曲线       | Timeline      |
| 1D/2D BlendSpace     | 参数平面与权重预览     |
| 骨骼 Mask              | 骨骼树 + 三维角色热力图 |
| MotionProfile 三轴位移   | 曲线编辑器 + 运动轨迹  |
| Animation Transition | 过渡矩阵或小型节点图    |
| Combat Flow Graph    | 专门的流程图编辑器     |

你之前想要统一的，是视觉语言、资产操作、预览与调试体验，而不是强制所有功能使用同一种节点图。

### 3\. 运行时模型与图编辑器可能绑定得太紧

我认为这是重制时最应避免的问题。

应当采用：

```text
          Graph Editor
        (Graph Toolkit)
                │
                ▼
         Graph Authoring
         ├─ Node IDs
         ├─ Connections
         └─ Visual Layout
                │
                ▼
         Graph Compiler
                │
                ▼
        Runtime Graph Data
                │
                ▼
        CombatGraphRunner
```

Graph Toolkit 只是一种编辑前端，不应该成为 CombatGraphRunner 的运行时依赖。

实际上，Unity 官方也明确要求开发者自己实现 Runtime 执行逻辑；Graph Toolkit 只提供 Authoring 框架。Unity Editor

这样即使未来 Graph Toolkit API 发生变化，只要保持 Authoring 到 Runtime 的编译契约，我们也不必重写战斗系统。

### 4\. 旧 GraphView 技术本身存在长期维护风险

NodeGraphProcessor 基于 `UnityEditor.Experimental.GraphView`。Unity 的官方 API 文档仍将 GraphView 标注为实验性，并提醒未来可能发生变化或移除。Scripting API: GraphView

这不意味着 NodeGraphProcessor 现在不能正常工作，但对于计划商业化、需要长期适配 Unity 新版本的插件，需要把风险算进去。

同样，Graph Toolkit 也不是没有风险。它在 2025–2026 年持续增加新功能和调整接口，特别是自定义节点视图的能力。官方维护优势与版本迁移成本是同时存在的。

### 四、对 KineVance，我建议这样做技术选型

推荐：三层架构，不让图编辑框架决定 Runtime

KineVance.Runtime

PlayableGraph · Layer · Transition · Time Warp · Sync

KineVance.Authoring Model

稳定资产格式 · 验证规则 · 编译器 · GUID

KineVance.Editor

UI Toolkit

Timeline / Preview / Inspector

Graph Adapter

Graph Toolkit 候选

### 不急于决定最终方案，先做三个小型验证

| 原型        | 要求                      | 判断标准               |
| --------- | ----------------------- | ------------------ |
| G01 动画节点  | 在节点中显示动画缩略图、播放进度、选中状态   | 能否使用稳定公开 API 实现    |
| G02 自定义过渡 | 两个动作之间配置过渡策略和条件         | 连线操作是否直观，Undo 是否可靠 |
| G03 运行时调试 | Play Mode 高亮当前节点与刚发生的过渡 | 能否快速定位执行问题         |

建议使用同一批资产分别实现 G01，必要时再把 NodeGraphProcessor 作为对照组。

还要关注性能：20–50 个动画节点不能全部无条件实时播放动态预览。应先缓存代表性姿态缩略图，只有选中或悬停时才开启有限数量的动态预览，否则大量 RenderTexture 和 Graph 更新可能拖慢 Editor。

### 五、针对你的 Unity 6 重制计划，最终选择是什么？

我会根据目标最低 Unity 版本来决定：

| 目标                         | 我的选择                                               |
| -------------------------- | -------------------------------------------------- |
| 需要尽快发布、兼容 Unity 6.3 LTS    | 不强制依赖新 Graph Toolkit；先完成 UI Toolkit 专用编辑器，图形方案单独验证 |
| 允许要求较新的 Unity 6 版本         | 优先 Graph Toolkit                                   |
| 动画图片节点是硬性需求                | 优先验证 Unity 6.7 NodeView<T>                         |
| 必须近期在旧版 Unity 上实现高度自由的节点视图 | NodeGraphProcessor 仍有现实价值，但应隔离依赖                   |
| 面向长期商业插件                   | 自有稳定数据模型 + 可更换的 Graph 编辑适配层                        |

对你而言，我不建议因为 NodeGraphProcessor 的开发体验不好，就立即用 Graph Toolkit 重写整个 CFG。

更值得优先投入的是 KineVance 的 Animation Preview、Transition Lab、ClipRange/TimeWarp 编辑器，以及能实际显示动画姿态的节点原型。

等这套编辑体验经过验证，我们再决定 CFG 是否迁移到 Graph Toolkit；之前 SkillRoute 的数据模型和战斗运行时可以继续独立演进。

相关技术资料：

[NodeGraphProcessor GitHub 项目](https://github.com/alelievr/NodeGraphProcessor?utm_source=chatgpt.com)[Unity Graph Toolkit 官方文档](https://docs.unity.com/en-us/engine/6000.7/manual/extending-the-editor/gtk-index?utm_source=chatgpt.com)[Unity 6.7：State Machine 与 NodeView 更新](https://discussions.unity.com/t/graph-toolkit-update-in-unity-6-7-beta/1735612?utm_source=chatgpt.com)

一句话总结：NodeGraphProcessor 更自由，Graph Toolkit 的长期方向更值得关注；但真正能改善你旧项目开发体验的，是把动画、时间轴、节点图与 Runtime 的职责重新分开。


Q：思考了 7m 33s

### 一、Unity 6.6 中，动画缩略图节点的成熟做法

我建议采用 “静态姿态缩略图 + 选中节点实时预览 + 独立时间轴”，而不是让图上的每个节点都持续运行一个动画播放器。

三个独立的显示层次

节点缩略图

缓存代表性姿态，快速识别动作

实时预览

只播放选中动作，支持暂停、逐帧

时间轴

编辑裁剪、速率与事件标记

真正的实现流程是：

* 从项目引用角色 Prefab 和 `AnimationClip`，在隔离的 Editor 预览环境中创建角色实例。

* 使用 `AnimationClipPlayable` 采样指定时间的姿态。

* 通过 `PreviewRenderUtility` 渲染出缩略图，例如 256×144。

* 通过缓存键记录角色、Clip、裁剪区间、采样时间和预览外观设置，避免反复渲染同一张图。

* 将缩略图作为节点中的 `VisualElement` 背景或 `Image` 显示。选中节点时才启动高质量实时预览。

Unity 官方 Playables API 支持 Clip 采样，Unity 自己的编辑器预览也使用 `PreviewRenderUtility` 一类的隔离渲染机制。Unity Docs +1

### 为什么不直接全部交给 Graph Toolkit？

核对 Unity 官方 6.6 文档后，有一个非常具体的版本边界：

Unity 6.6 已支持通过 `NodeAttribute` 配置 USS，自定义节点外观；Unity 6.7 才新增更直接的 `NodeView<T>`，允许把自己的交互式 `VisualElement` 注入节点。 Unity Editor +1

因此这次实验源码采用：

* Unity 6.6： 使用 UI Toolkit 自建小型节点画布，实现真正可交互、可显示缩略图的节点，运行时数据独立。

* 未来 6.7： 将相同的节点数据和缩略图服务接入 `NodeView<T>`，不重做动画采样器与事件数据。

这是一个刻意控制迁移成本的方案，不是认为自建节点画布永远比 Graph Toolkit 更好。

### 二、实验源码已经生成：KineVance Node Preview Lab 0.2

Unity 6.6 · 原创节点预览实验包

Runtime / Editor 分离、可保存的节点资产、角色姿态采样、缩略图缓存、节点连接、Clip 事件编辑

下载 KineVance Node Preview Lab 0.2

这次不仅是窗口草图，源码包含：

| 模块                  | 实际提供的能力                                    |
| ------------------- | ------------------------------------------ |
| KVGraphAsset        | 保存节点、动画绑定、节点坐标和连接                          |
| KVPosePreviewEngine | 使用 PlayableGraph 从真实角色与 AnimationClip 采样姿态 |
| KVThumbnailCache    | 在内存中缓存缩略图，限制缓存数量                           |
| KVNodePreviewWindow | Unity 编辑器中的可拖动节点、连线、Inspector、大预览和时间轴      |
| KVClipMarkerTrack   | 单独保存可复用的 Clip 动画事件，不修改 FBX                 |
| KVMarkerEvaluator   | 按播放区间检测事件跨越；随机 Seek 不派发事件                  |

其中节点连接目前仅是编辑器的数据与视觉连接，不执行 Combat Flow Graph，也不偷偷引入另一套动作状态机。

源码已完成文件结构和 ZIP 完整性检查，但当前环境没有 Unity 6.6 Editor，因此尚未实际编译或运行验收。它是可导入、可继续开发的实验源码，不是已经验证可发布的商业插件。

### 三、AnimationBinding 应该支持动画事件，而且脚步事件值得作为一等能力

支持，并且应区分两种事件归属。

| 事件归属        | 例子                        | 最适合的存储位置                             |
| ----------- | ------------------------- | ------------------------------------ |
| Clip 原生语义事件 | 左脚触地、右脚触地、脚抬起、武器挥过某个关键姿态  | ClipMarkerTrack，可跨 Action 复用         |
| 动作专用表现事件    | 蓄力火焰开始、技能音效、特定攻击残影        | AnimationBinding 的局部表现轨道             |
| Gameplay 事件 | 攻击命中、取消窗口、伤害提交、Flash、阶段完成 | 你的 ActionData / CFG / ActionTimeline |

我特别建议将足部事件放在 Clip 级元数据里。

假设同一个 `RunForward` 动画在普通奔跑、持剑奔跑和技能结束后恢复奔跑时都被使用，左脚触地的动画位置并没有改变，没必要在每个 ActionData 里重复标记。

而某个技能独有的火焰特效，则可以只存在于它的 AnimationBinding 中。

### 脚步声应该怎样触发？

RunForward · ClipMarker

FootContact(Left) · Clip Time = 0.12

Marker Dispatcher

本帧采样区间跨越了左脚触地标记

Footstep Presenter

检查支撑状态、实际地面和脚的位置

Surface Audio / VFX

草地、石板、泥水、金属等不同音效与粒子

事件不是直接写死“播放石板脚步声”，而是报告“左脚在这个时间点触地”。至于脚踩在什么材质上，应交给地面检测与音效系统。

还有一个之前研究 Mixer 时留下的问题：

Walk 和 Run 正在同时混合时，不能让两段 Clip 的 FootContact 事件各自无条件播放声音。 否则一次实际落脚可能产生两声脚步声。

成熟做法是让步态同步组统一派发足部语义事件，或者明确选出主导动作并去重。仅按动画权重设置音量不一定能够解决重复触发问题。

Unity 原生 Animation Events 支持在动画上放置时间事件，但对 KineVance 这种自己控制时间重映射和 PlayableGraph 的插件，独立 Marker 轨道更容易统一 Seek、循环、淡出和步态同步行为。Unity Editor +1

常用动画事件可以包括：

| 类型    | 常见 Marker                               |
| ----- | --------------------------------------- |
| 步态    | LeftFootContact、RightFootContact、ToeOff |
| 武器    | SwingWhoosh、WeaponTrailOn/Off、Sheathe   |
| 环境互动  | HandGrab、ObjectRelease、DoorLatch        |
| 角色表现  | Breath、Blink、ClothRustle                |
| 运动    | Takeoff、LandingPose、TurnPlant           |
| 镜头与特效 | CameraImpulse、DustBurst、ImpactVFX       |

注意，`WeaponTrailOn/Off` 这样的表现窗口可以由动画 Marker 驱动；但真正伤害判定的开启与关闭，仍应由 Gameplay 时间轴最终裁决。

### 四、先直接体验节点编辑器

下面是可交互的 KineVance 编辑器 UX 原型。你可以选择节点、拖动位置、连接动作、播放预览、调整 Clip 裁剪区间、添加和选择脚步事件。这里的人物使用简化骨架示意；上面的 Unity 源码包才会从实际角色模型和 AnimationClip 渲染缩略图。

这个交互界面的目的，是先验证几个体验决策：节点应该显示多少信息、什么时候打开独立大预览、编辑事件时是否需要离开节点图，以及动画预览和 Gameplay 图连接是否应该放在同一个窗口。

我建议正式版继续坚持：节点上只放名称、代表性姿态、少量状态；复杂属性与时间轨道放在右侧详情区或专用编辑界面，避免重现 NodeGraphProcessor 时期的节点信息过载。

### 五、如何在 Unity 6.6 中安装和验收

将上面的 ZIP 解压后，在 Unity 中打开 Window → Package Manager → Add package from disk，选择解压目录中的 `package.json`。

然后打开：

`Window → KineVance → Node Preview Lab 0.2`

先创建一个 Preview Graph 资产，指定带有 Animator 的角色 Prefab，再添加 Animation 节点并选择 Clip。选择节点后，应能够在右侧看到大预览，调整 Clip 裁剪范围，并创建、编辑脚步 Marker。

建议首先用只有骨架、Animator、SkinnedMeshRenderer 的精简角色 Prefab 测试，避免预览对象中其他编辑器脚本产生副作用。

查看安装与测试说明

### 这版源码已经具备与尚未具备的功能

| 功能                              | 0.2 状态         |
| ------------------------------- | -------------- |
| 真实 AnimationClip 姿态采样           | 已编写，待 Unity 验收 |
| 节点缩略图缓存                         | 已编写            |
| 节点拖动、选择和连线                      | 已编写            |
| 大预览及时间拖动                        | 已编写            |
| ClipRange、Duration、BaseSpeed 字段 | 已编写            |
| Clip 级脚步事件的新增、编辑和删除             | 已编写            |
| Unity 动画事件与 Gameplay 事件隔离       | 已有基础结构         |
| 积分归一化 TimeWarp 与新窗口整合           | 尚未整合，保留上一版研究成果 |
| 完整的循环事件、倒放、FootSync             | 尚未实现           |
| Graph Toolkit 6.7 视图适配          | 尚未实现           |

这个阶段最需要避免的是为了快速展示效果，把未来的 Runtime、动作数据、节点 UI、事件和动画采样全部写入一个巨大 EditorWindow。

### 六、我建议最终的节点长什么样？

我建议每个动作节点采用三级信息密度：

默认卡片显示名称、一张有辨识度的动作姿态、Clip 名称和必要状态。例如攻击节点优先显示挥刀最明显的一帧，而不是机械地取动画中间帧。

展开卡片可以显示三张关键姿态：起手、动作峰值、结束。这样在不播放动画时，也能快速判断动作的方向和主要变化。

独立大预览则提供完整播放、骨骼、裁剪、权重、事件、姿态对比和慢放。

缩略图在正式版中还应允许作者手动选择代表帧，并把对应姿态与相机机位纳入缓存键；否则不同攻击动作都取 50% 帧，可能反而很难辨认。

对 FootContact 事件，我还建议最终增加一条 Foot Contact 双轨：左脚和右脚各有自己的接触、离地标记，并在角色预览中同步高亮对应脚掌。这一功能可以直接复用到第五轮研究的 Foot Phase Synchronization，而不必重新标记一套数据。

下一项最值得做的开发验收，是让 Unity 6.6 中一个真实的人形角色能够在三个节点里显示不同的动作姿态，并在 Walk/Run 预览中准确添加左右脚触地标记。 这一步稳定后，再把原来的积分 TimeWarp、动作过渡对比和 Graph Toolkit 适配接入。

这比立即开发完整 CFG 节点编辑器更能帮助我们确定 KineVance 的最终界面和底层架构。

Q：
隔离的编辑器场景创建角色并预览这一项技术请你重申一遍，做一次精讲，并给出实现原理源码（当做正式的来做）

思考了 7m 19s

### KineVance：隔离编辑器场景与动画预览系统

Unity 6.6 · 正式模块设计 · Preview Scene / PlayableGraph / PreviewRenderUtility

### 一、先明确：什么叫“隔离的编辑器场景”？

假设你正在制作一个 ARPG 动作编辑器，当前游戏场景里有玩家、敌人、相机和大量特效。

你希望选择 `Attack_Heavy` 动画后，编辑器立即显示一个角色，并允许你自由拖动时间轴、旋转镜头、查看骨骼和比较动作姿态。

正确做法不是在当前游戏 Scene 里临时生成一个角色，而是创建只供编辑器预览的独立 Scene。

游戏 Scene

MainScene.unity

Player

Enemies

Terrain / KCC

Combat Runtime

Preview Scene

编辑器临时创建

Preview Character

Preview Camera

Preview Lights

Preview PlayableGraph

RenderTexture → KineVance EditorWindow

只把画面显示在编辑器窗口中

Unity 官方的 `EditorSceneManager.NewPreviewScene()` 正是为这种编辑器工具设计的。预览场景不会像普通 Scene 一样显示在 Hierarchy 中，而且需要在结束后显式关闭。Unity Docs +1

它带来的主要好处是：

* 不向用户当前场景插入临时角色、相机或灯光。

* 不会因为拖动动画时间轴而修改正式角色的骨骼姿态。

* 不需要进入 Play Mode 就能采样 AnimationClip。

* 可以使用专门的相机、背景、灯光和模型显示设置。

* 同一份角色与动画资源可以用于节点缩略图、独立预览窗口和动画过渡实验室。

不过，Scene 隔离不等于脚本执行沙箱。如果模型 Prefab 上包含 `[ExecuteAlways]` 组件，实例化时仍可能触发编辑器生命周期回调。商业级工具应当优先接受精简的视觉预览 Prefab，并对可能有副作用的脚本采取明确限制。

### 二、Unity 中实际上有两条技术路线

| 路线                 | API                                     | 适合场景                    |
| ------------------ | --------------------------------------- | ----------------------- |
| 显式管理 Preview Scene | NewPreviewScene() / ClosePreviewScene() | 专门的场景编辑、空间交互工具          |
| 使用封装的预览渲染器         | PreviewRenderUtility                    | Inspector 预览、动画窗口、姿态缩略图 |

对于 KineVance，我建议正式采用第二条作为核心渲染方案。

这并不是放弃独立 Scene。重新核对 Unity 的 C# Reference 后可以确认，`PreviewRenderUtility` 内部就创建了自己的 Preview Scene，并管理预览相机与灯光；`Cleanup()` 负责销毁这些资源。GitHub +1

因此，不需要额外调用一次 `NewPreviewScene()`，再创建另一套场景并试图让两个系统共享渲染对象。

对于节点缩略图和动画预览，使用一个明确拥有资源的 `PreviewSession` 更简洁，也更容易避免隐藏场景泄漏。

### 三、正式实现的核心：`KVIsolatedPreviewSession`

这次我没有把所有功能写进一个巨大的 `EditorWindow`，而是独立实现了一个可复用的预览会话类。

`KVIsolatedPreviewSession` 负责资源所有权；`KVIsolatedPreviewWindow` 只负责用户交互。

### 3.1 创建预览角色

下面是正式源码中的核心逻辑简化展示：

```csharp

public bool TryLoadCharacter(
    GameObject prefabAsset,
    out string message)
{
    ThrowIfDisposed();
    UnloadCharacter();

    if (prefabAsset == null ||
        !EditorUtility.IsPersistent(prefabAsset) ||
        !PrefabUtility.IsPartOfPrefabAsset(prefabAsset))
    {
        message = "Please select a Prefab asset.";
        return false;
    }

    // 直接在 PreviewRenderUtility 的隔离 Scene 中创建。
    _instance = _preview.InstantiatePrefabInScene(
        prefabAsset);

    _animator = _instance
        .GetComponentInChildren<Animator>(true);

    if (_animator == null)
    {
        message = "Prefab has no Animator.";
        UnloadCharacter();
        return false;
    }

    // 只修改克隆对象。
    _animator.runtimeAnimatorController = null;
    _animator.applyRootMotion = false;
    _animator.cullingMode =
        AnimatorCullingMode.AlwaysAnimate;
    _animator.enabled = true;
    _animator.Rebind();

    message = "Preview character loaded.";
    return true;
}
```

注意最重要的一行：

```csharp
_preview.InstantiatePrefabInScene(prefabAsset);
```

它是直接在预览环境中生成 Prefab 实例，而不是去修改用户在游戏场景中的角色。

这一接口在 Unity 的 `PreviewRenderUtility` 公开实现中存在，内部会使用指定 Preview Scene 实例化 Prefab。GitHub

### 四、不使用 Animator Controller，怎样播放真实动画？

我们需要一个最小的 PlayableGraph。

AnimationClip

RunForward / AttackHeavy

AnimationClipPlayable

接收绝对采样时间 t

AnimationPlayableOutput

绑定预览克隆体的 Animator

Skeleton Pose

SkinnedMeshRenderer 显示正确的角色姿态

核心实现：

```csharp

_graph = PlayableGraph.Create(
    "KineVance / Isolated Pose Preview");

_graph.SetTimeUpdateMode(
    DirectorUpdateMode.Manual);

_clipPlayable = AnimationClipPlayable.Create(
    _graph, clip);

// 不让 Clip 自动累加时间。
_clipPlayable.SetSpeed(0);

var output = AnimationPlayableOutput.Create(
    _graph, "Pose Output", _animator);

output.SetSourcePlayable(_clipPlayable);

_graph.Play();

// 采样某个指定时刻。
_clipPlayable.SetTime(clipSeconds);
_graph.Evaluate(0f);
```

Unity 6.6 的官方 Playables 文档也展示了暂停自动推进、使用 `SetTime()` 控制动画时间的方法。Unity Editor

这意味着编辑器不必依赖正常游戏帧循环。

假设用户把时间轴拖到 0.73：

* 编辑器取得 `ActionNormalizedTime = 0.73`。

* 根据 ClipRange 和未来的积分 TimeWarp 计算真实 Clip 时间。

* 调用 `SetTime()`。

* 调用 `Evaluate(0)`，取得目标骨骼姿态。

* 将角色渲染到编辑器窗口中。

用户继续拖回 0.15，也可以立即重新采样，而不用先把前面的 0.58 秒动画播放一遍。

这正是我们后续开发动画节点缩略图、逐帧调试和 ClipRange 编辑器的基础。

### 五、角色已经摆出姿态，如何把画面放进编辑器？

`PreviewRenderUtility` 带有专用 Camera、Lights 和预览 RenderTexture。

```csharp

public void Draw(Rect rect)
{
    if (!HasCharacter ||
        Event.current.type != EventType.Repaint)
        return;

    PositionCamera(rect.width / rect.height);

    _preview.BeginPreview(rect, GUIStyle.none);

    try
    {
        // true: 允许使用项目当前 SRP，例如 URP。
        _preview.Render(true, true);
    }
    finally
    {
        _preview.EndAndDrawPreview(rect);
    }
}
```

这样就完成了：

`Preview Scene → Camera → RenderTexture → EditorWindow`

而且无需额外建立一个游戏 Camera，也不必进入 Play Mode。

对于 KineVance 的节点预览，未来可以复用同一个服务，调用 `CaptureThumbnail(256,144)` 把姿态渲染为静态 `Texture2D`，再使用缓存显示到节点中。

正式方案不会为每个动画节点都创建独立的 PlayableGraph 长期播放。我们会使用少量预览工作实例进行按需生成，节点保存缓存图像即可。

### 六、资源释放必须成为基础模块的一部分

这部分非常重要。编辑器工具经常在关闭窗口、脚本重新编译、切换 Play Mode、替换角色时发生资源泄漏。

本模块明确采用以下释放顺序：

1

Destroy PlayableGraph

先解除对 Animator 的动画输出绑定

2

Destroy Preview Character

销毁预览角色克隆，不触碰原始 Prefab

3

PreviewRenderUtility.Cleanup()

释放隐藏 Scene、相机灯光与渲染资源

源码还包含 `IDisposable`、窗口 `OnDisable()`、程序集重载通知，以及 Play Mode 切换时的会话释放。

之所以需要如此严格，是因为 Unity 自身的 `PreviewRenderUtility` 实现也会检查是否忘记调用 `Cleanup()`，并对可能造成 Preview Scene 泄漏的情况输出错误。GitHub

另外，这次还添加了实际可在 Unity Editor 内执行的隔离验证入口：

`Tools → KineVance → Preview → Validate Selected Prefab`

检查预览对象是否在 Preview Scene 中、活动 Scene 是否被切换、源 Prefab 的 Dirty 状态是否变化，以及释放后克隆对象是否仍存在。

### 七、完整源码交付

KineVance Isolated Animation Preview 1.0

Unity 6.6 · 独立 Editor-only UPM Package

9 个文件 · 原创实现 · Session / Window / Diagnostics / 技术文档

下载完整 Unity 源码包

查看中文技术设计说明

查看安装步骤与验收清单

解压后，在 Unity 6.6 中通过 Package Manager 的 Add package from disk 选择 `package.json`，然后打开：

`Window → KineVance → Isolated Animation Preview`

可以选择角色 Prefab 和 AnimationClip，拖动归一化时间、设置非破坏性 ClipRange、播放和暂停预览、旋转与缩放相机，以及保存 512×512 的 PNG 姿态图像。

### 当前模块的验收状态

| 项目                      | 状态                  |
| ----------------------- | ------------------- |
| Unity 6.6 API 核对        | 已完成文档及参考实现核对        |
| 源码与程序集结构                | 已生成并做静态检查           |
| ZIP 完整性                 | 已验证                 |
| Preview Scene 隔离验证工具    | 已编写，待运行             |
| 实际 Unity 编译             | 未验证                 |
| Humanoid / Generic 角色预览 | 待 Unity 实测          |
| URP 材质渲染                | 待 Unity 实测          |
| 重复创建/销毁泄漏测试             | 待 Unity Profiler 实测 |

这次我将它视为准备进入正式开发流程的模块源码，不再把它写成一次性演示；但没有 Unity Editor 实测，就不能宣称它已经达到发布级稳定性。

### 八、它将怎样成为 KineVance 的长期基础设施？

未来扩展时，建议严格保留核心边界：

* `KVIsolatedPreviewSession`：负责角色、骨骼动画采样、相机与渲染。

* `KVAnimationPreviewWindow`：负责播放、交互与显示。

* `KVThumbnailService`：负责节点姿态图像的请求、队列与缓存。

* `KVTransitionPreview`：负责两个动作之间的 CrossFade、Inertialization 和姿态连续性实验。

* `KVAnimationBindingEditor`：负责 ClipRange、TimeWarp、BoneMask 和 FootContact 等动画配置。

这些都是同一套预览基础设施的不同使用者，不应分别复制一份角色实例化、PlayableGraph 创建和相机代码。

最核心的设计成果，不是生成了一张人物动作图片，而是把“角色的隔离实例化、指定时间姿态求值、预览渲染、资源销毁”封装成一个可复用的编辑器服务。

这将是 KineVance 后续制作动画缩略图节点、动作过渡实验室和商业级可视化编辑器时最基础、也最值得先完成实际验收的模块。

思考了 5m 10s

### KineVance 第十轮：性能、资源生命周期与商业插件工程化

基于你上传的 Animancer Pro 8.0.0 源码 · 目标 Unity 6.6

这一轮不再增加新的战斗功能，而是研究一个商业级动画插件必须回答的问题：

当角色反复播放动作、频繁打断、切换角色、加载场景、关闭预览窗口时，PlayableGraph 和动画状态究竟如何创建、复用和销毁？

前九轮讨论的是能力，这一轮讨论的是能否长期稳定运行。

### 一、源码确认的第一个重要设计：Graph 与 Animation State 的生命周期不同

Animancer v8.0 在 `AnimancerComponent.cs` 中采用了延迟初始化：第一次访问 `Graph` 等功能时，如果尚未创建有效 Graph，就进行初始化。

同时，它提供了五种组件禁用策略：

| 禁用策略     | 含义                  | 对资源的影响                |
| -------- | ------------------- | --------------------- |
| Stop     | 停止并重置动画播放           | Graph 仍保留             |
| Pause    | 暂停动画                | 保留状态和播放进度             |
| Continue | 即使组件禁用也不主动停止        | 仍需考虑 Animator 与对象的有效性 |
| Reset    | 停止动画并重置 Animator 姿态 | Graph 仍保留             |
| Destroy  | 销毁 Graph 和动画状态      | 下次需要重新创建              |

源码位置：`Runtime/AnimancerComponent.cs:100–119, 308–365, 370–380`。

这里的关键结论是：

停止播放动画，不等于释放动画图。

例如角色暂停、隐藏或者暂时退出战斗时，不一定要销毁整套动画状态。因为下次再创建 Clip Playable、Mixer 和骨骼绑定，都有初始化成本。

但如果角色被真正销毁，或者编辑器预览会话被关闭，就必须有明确的资源释放路径。

这会成为 KineVance 的第一项正式约束：

> Graph 的生命周期由明确的 Owner 管理；ActionData、动画 Binding 和任何单独的 ActionRuntime 都不能私自销毁整套 Graph。

### 二、Graph 有两种所有权，必须区分

源码 `AnimancerGraph.cs:648–678` 明确区分：

* `Destroy()`：销毁整个底层 PlayableGraph。

* `DestroyPlayables()`：只销毁 Animancer 自己构建的子图，保留由其他系统拥有的 PlayableGraph。

第二种方式特别适合与 Unity Animation Rigging 等系统集成。

对 KineVance，我建议进一步把它明确成两种模式。

Owned Graph

KineVance 创建整套 PlayableGraph

KineVance Graph

Layers / States / Jobs

Animator Output

销毁时释放整个 Graph

Borrowed Graph

其他系统提供 PlayableGraph

External Graph Owner

KineVance Subgraph

Other Playables

只释放自己拥有的节点与资源

Unity 官方也明确规定，创建者需要管理 PlayableGraph 的销毁，未正确销毁可能产生错误。Unity Editor

对你的架构而言，默认角色使用 `Owned Graph` 即可，但底层 Kernel 从第一版就应该允许 Borrowed Graph，否则后续集成 RigBuilder、特殊动画作业链或其他系统时，很可能需要侵入式重构。

这里有一条必须守住的边界：借用外部 Graph 时，我们只能释放自己的节点、输出和原生内存，不能误删其他系统的节点。

### 三、源码暴露的第二个关键问题：资源复用和状态复用不能混为一谈

Animancer 8.0 通过 `AnimancerStateDictionary.GetOrCreate()` 复用已有动画状态，也通过 `FadeGroup` 对象池复用淡入淡出所需的数据结构。

这两种复用解决的是不同问题：

* State 复用：避免反复创建同一动画的 Playable。

* FadeGroup 池化：减少频繁发起、取消动画过渡时的临时对象分配。

源码证据分别位于：

`Runtime/Core/AnimancerStateDictionary.cs:227–291`

`Runtime/Core/Fades/FadeGroup.cs:379–405, 685–725`

### 这对你的 ActionData 尤其重要

想象同一个 `Attack_A` Clip 被两个不同的 ActionData 使用：

| 配置            | ActionData A | ActionData B |
| ------------- | ------------ | ------------ |
| AnimationClip | Attack_A     | Attack_A     |
| ClipRange     | 0.0–0.8      | 0.2–1.0      |
| Duration      | 0.8s         | 0.6s         |
| RateCurve     | 先慢后快         | 匀速           |
| 事件            | 普通挥刀声        | 强化攻击特效       |

如果 KineVance 仅以 `AnimationClip` 为 Key 缓存整个播放配置，那么这两个动作可能互相污染。

如果每次播放都创建新的 Playable，则又失去了状态复用带来的收益。

因此我建议分成三层：

AnimationClip Asset

可以由多个 Action 共享的资源

AnimationPlan

ClipRange、TimeWarp、事件、过渡等已验证配置

PlaybackInstance

每次播放自己的时间、权重、事件游标和句柄世代

这里特别要注意：共享 AnimationPlan 不代表共享可变的播放时间和事件状态。

对于同一角色，普通移动动画状态可以长期复用；但同一个攻击动作如果在旧实例淡出期间再次播放，需要明确允许创建第二个播放实例，或者有意识地复用并重新起播。

它们不能凭 Key 相同就自动覆盖彼此。

这也是你之前关心的连续攻击、移动取消后摇和动画瞬闪的性能基础：我们既要避免频繁分配，又要保证旧姿态可以正确参与 FadeOut。

### 四、一个必须针对 Unity 6.6 处理的新问题：Domain Reload

Unity 6.6 新项目默认可以在进入 Play Mode 时不进行 Domain Reload。这意味着静态字段、单例缓存和事件订阅不会像传统开发流程那样自动清空。Unity Editor +1

这对 KineVance 的以下模块尤其重要：

* 全局 ThumbnailCache。

* FadeGroup Pool。

* 编辑器预览会话注册表。

* Graph 诊断注册表。

* 静态事件回调列表。

* Runtime 的全局配置及测试状态。

如果没有明确的重置协议，开发者连续进入、退出 Play Mode 后，就可能出现陈旧角色引用、重复回调、缓存污染和 Native 资源遗留。

Animancer 8.0 的 `AnimancerGraphCleanup.cs:21–89` 已经有 Editor Graph 注册表，并监听程序集重载与 Play Mode 状态变化；它甚至专门处理了从未激活的 GameObject 没有正常走到 `OnDestroy` 的资源泄漏风险。

这给我们的启发是：只实现 `MonoBehaviour.OnDestroy()` 不足以覆盖所有编辑器生命周期。

但还要注意，Animancer 8.0 的这些实现不能直接等同于已经针对 Unity 6.6 默认关闭 Domain Reload 的全部情况通过测试。KineVance 需要自己建立验证矩阵。

### 五、第三个重要发现：Animancer 默认不会让所有动画节点永久连接

源码位置：

`Runtime/Core/AnimancerGraph.cs:293–333`

Animancer 8.0 的 `KeepChildrenConnected` 默认是 `false`。

它的目的不是销毁不活动的动画状态，而是让不需要参与混合的 Playable 暂时退出当前图的连接关系。

这里要区分：

| 操作            | State 对象 | Playable  | 后续播放     |
| ------------- | -------- | --------- | -------- |
| Weight = 0    | 存在       | 可以仍然连接    | 只需重新设置权重 |
| Disconnect    | 存在       | 不参与当前混合连接 | 需要重新连接   |
| Destroy State | 销毁       | 对应节点被销毁   | 需要重新创建   |

这实际上存在两种不同的成本。

永久保持连接： 可以减少反复连接节点的操作，但图中保留更多连接关系，可能增加动画求值成本。

按需断开： 可以减少不活动节点参与求值的机会，但高频切换时会带来连接管理成本。

Animancer v8.0 的更新说明也明确提及，`KeepChildrenConnected` 默认改为 `false`，不再假设 Generic Rig 长期保留连接一定更快。kybernetik.com.au

### 对 KineVance，不应该过早选择唯一策略

动画状态连接规模估算器

角色数量

16

每个角色已缓存 Clip 状态

12

每个角色同时参与混合的状态

3

全部保持连接（估算）

### 192

状态连接数

按需连接（估算）

### 48

活动状态连接数

仅用于估算图连接规模，不是 CPU 开销或真实 Unity 内存测量。实际 Graph 还包含 Mixer、Layer、Job 等其他节点。

对你未来的 ARPG：

* 玩家和队伍角色可能频繁切换动作，缓存大量 Clip。

* 普通敌人可能长期只使用少数几个动画。

* Boss 可能拥有几十段攻击、多个动画层和特殊过渡。

它们不一定适合完全相同的缓存与连接策略。

所以 KineVance 可以保留连接策略的配置扩展点，但首版先选一个稳定默认值，等 Profile 结果出来后再开放高级调节。不要为了“高度可配置”提前给用户几十个底层开关。

### 六、第四个重要发现：FadeGroup 的池化与释放协议

Animancer 的 `FadeGroup` 在结束或取消时，并不是简单把对象放回对象池。

源码明确处理了旧 Fade 引用、相关节点关系和更新注册，然后再归还池。

`Runtime/Core/Fades/FadeGroup.cs:379–405, 688–725`

这对于你之前描述的快速连段和连续打断尤其重要。

例如：

```text
Attack A
    ↓ CrossFade
Attack B
    ↓ 立刻闪避取消
Dodge
    ↓ 落地后立即攻击
Attack C
```

整个过程中，可能存在多个尚未完全结束的 Fade 关系。

KineVance 必须知道哪些过渡已经失效，哪些旧姿态仍然可以贡献权重，哪些临时对象可以安全地复用。

一个很重要的规则是：

对象池只应该复用干净的容器，不应该复用上一次执行留下的引用和事件。

特别是你原项目的 `ActionData` 可能含有不同攻击事件和 MotionProfile；旧动画状态的回调绝不能在下一次攻击中继续操作已经失效的 ActionRuntime。

我建议在调试面板加入 `Active Fade Count`、`Cached State Count`、`Graph Node Count`、`Playback Generation` 等指标，便于直接观察这些情况。

### 七、KineVance 的性能基准应该怎样制定？

与其现在争论“比 Animancer 快多少”，不如设计可复现的实验。

| 实验      | 主要场景                      | 测量内容                              |
| ------- | ------------------------- | --------------------------------- |
| PERF-01 | 1 个角色，Idle/Walk/Run       | 基础动画求值开销                          |
| PERF-02 | 高频 Attack/Cancel/Dodge    | Fade 创建、缓存与 GC                    |
| PERF-03 | 8 个角色交替执行动作               | 角色状态与 Graph 生命周期                  |
| PERF-04 | 32–64 个敌人                 | CPU、Worker Thread、内存              |
| PERF-05 | 上半身覆盖与逐骨骼 Mask            | AvatarMask 与 Animation Job 成本     |
| PERF-06 | 同 Clip、多 AnimationBinding | 缓存隔离、状态冲突                         |
| PERF-07 | 重复 1000 次 Play/Stop       | 状态与对象池是否异常增长                      |
| PERF-08 | 100 个动画缩略图节点              | 缩略图缓存、GPU/Editor 开销               |
| PERF-09 | 反复打开关闭预览窗口                | Graph、Preview Scene 和 Native 资源泄漏 |

对于 Unity 6.6，可以使用 `ProfilerMarker` 对 KineVance 的关键阶段打点，并利用 `ProfilerRecorder` 记录性能数据。Unity 官方已有对应 API 和使用说明。Unity Editor +1

我建议把预热之后的热路径托管内存分配为 0 B/frame作为首批目标之一。

但这仅仅是开发目标，不是已经实现的性能结论。首次初始化、动态加载、编辑器缩略图生成和资产导入都可能正常产生分配，不能为了一个“零 GC”标签而妨碍合理的资源管理。

### 八、正式 UPM 插件结构

为了让 KineVance 真正独立销售，我建议先统一代码包，而不是随着功能增加不停建立新的独立工程。

```text
com.kinevance.animation/
│
├── Runtime/
│   ├── Kernel/
│   ├── Timing/
│   ├── Mixing/
│   ├── Layers/
│   ├── Transitions/
│   ├── Events/
│   └── Diagnostics/
│
├── Editor/
│   ├── Preview/
│   ├── Timeline/
│   ├── BoneMask/
│   ├── TransitionLab/
│   └── GraphAdapter/
│
├── Tests/
│   ├── Editor/
│   └── Runtime/
│
├── Samples~/
│   ├── BasicAnimation/
│   ├── LocomotionBlend/
│   ├── UpperBodyAttack/
│   └── FootstepMarkers/
│
└── Documentation~/
```

Unity 6.6 的 UPM 官方文档也采用 Runtime、Editor、Tests、Samples 和 Documentation 的分离结构，并通过 `.asmdef` 管理程序集依赖。Unity Editor +1

这里尤其强调：KineVance.Runtime 不依赖 KCC、ActionData、SkillRoute、CFG。

你自己的 ARPG 可以通过单独的 Adapter 将它们接进来。这样一个开发者没有战斗系统，只想用 KineVance 制作角色动画，也能正常安装和使用。

### 九、研究结束后的正式开发顺序

这一轮我建议把工作从“继续扩展能力”切换为“建立可测试的稳定 Kernel”。

* GraphOwner 与资源生命周期

    先做自有和外借 Graph，验证角色销毁、场景卸载、未激活对象以及重复 Dispose。

* AnimationPlan 与 PlaybackInstance 分离

    重点验证同一个 Clip 被多个 ActionData 使用，以及旧动作尚在淡出时新动作重复播放。

* 统一时间映射与事件调度

    接入之前已确定的积分归一化 TimeWarp、ClipRange、Advance 与 Seek 独立语义。

* Fade、Layer 与 Mask 的真实性能基线

    在 Unity 6.6 的目标设备上测量，而不是依赖纯静态推断。

* 把此前生成的 Preview Lab 和隔离预览模块纳入测试

    先验证真实编译、渲染、资源释放，再整合节点预览与动画事件编辑。

### 第十轮完整研究报告

KineVance · 第十轮源码深度评审

Graph Ownership / Animation State / Performance / UPM / Test Plan

约 23 KB · 包含 17 项源码定位、性能矩阵、资源释放协议与工程化验收方案

下载完整 Markdown 技术报告

### 十、十轮研究之后的阶段性结论

经过这些源码研究，我们已经可以把 KineVance 的技术路线划分成三个层次：

已经比较明确的： 独立 PlayableGraph 动画运行时、动画配置与动作逻辑分离、外部 ActionClock、ClipRange 与积分 TimeWarp、动画 Marker、可选 Root Motion、骨骼分层、独立预览服务和统一资源所有权。

需要通过 Unity 6.6 原型验证的： Inertialization、连续过渡姿态质量、逐骨骼 Job 性能、Marker 与手动时间推进的协同、Foot Phase Synchronization，以及完整的 Graph 生命周期。

仍然保持开放的： CFG 是否完全接管 SkillRoute 的流程推进、Graph Toolkit 6.6 与 6.7 的迁移方式、Foot IK 最终求值顺序，以及复杂 Root Motion/KCC 混合策略。

我建议接下来不再无限延长纯理论的源码研究。下一阶段应该正式进入 KineVance Kernel 0.1 的测试驱动开发，首先实现并验证 GraphOwner、AnimationPlan、PlaybackInstance 和最小动画过渡。

这样才能将这十轮获得的架构经验转化为真正可靠、可供后续功能持续扩展的代码基础。

本轮状态：Animancer v8.0.0 源码已重新提取并核对，Unity 6.6 官方文档已查证；完整报告已生成。未执行 Unity Editor、Player、Profiler 或自动化性能测试，因此没有编造性能结果。


Q：有没有motion match机制的研究，这个机制是为了解决什么问题，不改向的strafe移动时脚步问题吗  
请你结合最新的状态机研究给出的一些结论，进一步完善kv的理论设计

A：思考了 2m 25s

### KineVance 专题 07：Motion Matching、Strafe 脚步问题与新版 ARPG 状态机

2026-11-29 · Unity 6.6 · Animancer Pro 8.0.0 · 最新 FSM 复盘联合评审

### 一、先给结论：Motion Matching 不只是为了解决 Strafe 脚步问题

Motion Matching（运动匹配）是一种基于动画数据库的姿态选择技术。

它主要解决的问题是：

> 当角色可以随时加速、减速、急停、反向、侧移或改变朝向时，怎样根据当前身体姿态和预期运动轨迹，选择一段最适合继续播放的动画？

你的理解抓住了其中一个非常典型的场景：角色朝向保持不变，但移动方向任意改变的 Strafe Locomotion。

不过，Motion Matching 并不是专门的脚步防滑算法，也不能单独保证脚掌永远贴地。

![- YouTube](https://images.openai.com/static-rsc-4/M-lKYrtMUDtvp0qez0pLqXVe6WPZrB2u6Mn8f_zK0yA5vD5DB69Fppt5AiUXA-grwNF4PTTmv9rgJEVeEc72nruJpK85s04a5Yif8ivnX_z7DdcjYELxZBlbFSw218CV4JPuYStZ0s_lKAZ3oXP2TL82Fu-Poag7JFdrDE_ACE7dwpYGzHWzMQgYO1higlN0?purpose=fullsize)

![Epic Games releases Game Animation Sample Project with over 500 free animations | Computer Graphics World](https://images.openai.com/static-rsc-4/YQsM4QzX5JpsdXQi_fP3g3ExSTt3vnApEKJXZ8a1WoD6pHHXtcYnmd89JBkh2KLJPkDk7DZOPUaSTcM3lZMgUjd40SB62lo0-0NiV5b_oc_JnL-MjDbJ2Qw3OmAe4WixeEYt39hFE6LWx4ySJkNV3PmZJyp--5AK9szcH8rB7_vp2gxMvQTe8DhHcMVDTTUN?purpose=fullsize)

![Game Animation Sample | Fab](https://images.openai.com/static-rsc-4/oGPxvLiZpmWVeZfybTI1zzHG5l23UrddaHG35AlfhF7lzYliH0GTNwsrjfD8KTMBNlxhj0ucog2YL4rksaQ2aZ-6Xf2d4QzzgBXlzquzWr1Yxif7zBn79rU8AgAhyCaA7W15hrqZne81WS7SNK1aNOUr9FGDqy4bUKIxxvLWR49mchTl0A4PiHYgrzOq9S2g?purpose=fullsize)

![Motion Matching Male Locomotion Set - Unreal Engine Asset](https://images.openai.com/static-rsc-4/yCedgfCph7iVAiyQxoOw-4PnsRO_-MyxVgAwBY_SgLl047Go66G3TgOYv2HbMPNr_X_r7M1DBiEq2s9s0sNm2EfN-TeUfu-wARhN5rcyznIBNcCM5MgfxbSzYgpcmW_DfXOkwJbkHe47ELIQvSzVU1kWS1nZMQMUYOlDU8WHKAYJsjsObvdp55l0pxyBmb_e?purpose=fullsize)

![Motion Matching: Replacing State Machines for locomotion- Unreal 5.5 — Michelle E. Molina](https://images.openai.com/static-rsc-4/jyyxJwMcyT6EshMkxankZGRECjJAUt3cV9hyUDjEhK8UeGiXyimixDqOfwKjwfKryEM8Q1DbtPlywIgcJ4sOf5liS-auMkD6866YL3c2ZbR9AqdlvnsIR3o7qWKPaQ28mbv22zjp7uVoIMWg2_Mm2Y5ohKuVxOpTdA2XlJGOw-p4cSxCGKrpIg-QxRokGFGB?purpose=fullsize)

![Motion Matching Locomotion System in Unreal Engine | Community tutorial](https://images.openai.com/static-rsc-4/aimjiPkafxbuiSw4yUmUzksnmVSvZepUIjK45D7zHYcDKkfy51r9QXAPc7pZ7NmJEMO1UjbffjyNTXLW9A7R_ReKVnpjEstPhYH84Dbs0qND3hQaWPxwmr4oYMAbIoOdrlR7pRi3hJvIbnl4RS2sPReTYQ9ejiIu5_0-1JMZu6unCHPasRblMh8Uur_ow9EN?purpose=fullsize)

![Tus primeros 60 minutos con Motion Matching | Tutorial](https://images.openai.com/static-rsc-4/quiPYbnBLZV8ShkdsKL4RvTJWjoZWoXWc2m6Y5TolMa4U7-0UWsEPQs62Pp17j5RLf54-nbdNN-5N6JGF-vOrdlL-cjg1F8pYPRvMp4AVjGK0eWesnmtcion0_s1IWkdCmCl8nr0J8_MCFP4kOqRZu2xL2YPLv938Jgpa8gOzclY-xKC5hmXr3icjLXBJ1rq?purpose=fullsize)

![MotionMatching | Fab](https://images.openai.com/static-rsc-4/fFf2AIFd5k8vEEZs8CtXH_PvwGS2TNzb2BCpsOl6sxTeIAuBP13h_NmEH1fdG7esdNbvaetC2CsYnc9HtL7Ahi-stS0DnFPgQVvzhYcpw3TkeoftVOE6xNLzibhWOvirsBynPyy-zS5B3eTRqhNVMGA2TFlcpgic5FGAwbB2cHIpYeSFL1Zl06aMU7Wer04I?purpose=fullsize)

![Tus primeros 60 minutos con Motion Matching | Tutorial](https://images.openai.com/static-rsc-4/yPL0-MYNSA6Dw8rtdwf8gCdQ9hXcqYbMKaqIJRRCF0Xh_EGUUcce_kStELFIXce7rkAKkWWovmeaTpMqxoWdqohIgJlwQAtwHoL_tO-wlY3GkfPPtqqC3djnchQgY7yHP6E_a9Twpx8ORLjLk9C69H_yr8eXLjhILeWSG5qOrcegSD2idmGvXy9UJlejGsJD?purpose=fullsize)

参考 Unreal Engine 的 Game Animation Sample：动作选择可以结合角色当前姿态和未来运动轨迹，而不是只根据速度与方向选择一段循环动画。Epic Developer Community

### 它与传统 BlendSpace 的区别

| 传统 BlendSpace       | Motion Matching             |
| ------------------- | --------------------------- |
| 依据速度、方向等参数计算动画权重    | 依据当前姿态、轨迹和其他特征搜索动画帧         |
| 通常在固定几个 Clip 之间混合   | 可以从动画数据库中选择某个 Clip 的任意合适时间点 |
| 对开始、停止和反向运动往往需要额外状态 | 可以利用数据库中的起步、急停、转向素材寻找合适的动作  |
| 更容易控制和调试            | 更依赖动画覆盖率、搜索配置与运行时诊断         |
| 对少量动画资源很友好          | 更适合拥有较丰富高质量动作库的项目           |

例如同样是从站立突然向左移动：

传统的 2D BlendSpace 可能立即将左移循环动画权重提高，导致角色从不合适的脚步相位开始侧移。

Motion Matching 则可以考虑当前哪只脚正在支撑、双脚的位置和速度，再寻找一段更适合开始向左迈步的动画。

但如果数据库根本没有合适的左侧起步动画，它仍然只能从不够合适的素材里选择。

Ubisoft 的 Motion Matching 研究也明确指出，它依赖已有动画数据，并不凭空组合出数据库未提供的复杂动作。ubisoft.com

### 二、Strafe 脚步问题其实包含五个不同问题

假设角色始终朝向敌人，玩家通过 WASD 前后左右移动。

| 问题       | 视觉表现           | 首选解决技术                                   |
| -------- | -------------- | ---------------------------------------- |
| 方向覆盖不足   | 向左移动却仍像向前跑     | Directional BlendSpace / Motion Matching |
| 脚步相位错乱   | 左右脚突然交换，出现踩空   | Phase Matching / Pose Matching           |
| 步幅与速度不一致 | 胶囊移动很快，脚却迈得很小  | Stride Warping                           |
| 支撑脚滑动    | 脚已经踩地，却继续沿地面滑行 | Foot Lock + IK                           |
| 角色转向突变   | 朝向变化时脚和骨盆突然拧动  | Orientation Warping / Turn-in-Place      |

因此，不能将这些问题全部归结为缺少 Motion Matching。

尤其是你此前特别关心的“角色反复扭头、急停、瞬间反向，但动画不能闪一下”，更需要一整条姿态连续性处理链。

Epic 的 Lyra 官方动画设计就同时使用了 Distance Matching、Stride Warping、Orientation Warping、Turn-in-Place 和动画分层，而不是只依赖一种技术。Epic Developer Community

### 我建议 KineVance 将它们定义为五个独立模块

```text
Locomotion Animation
    │
    ▼
Pose Selection
    ├── 1D / 2D BlendSpace
    ├── Phase-Matched Selection
    └── Motion Matching
    │
    ▼
Pose Transition
    ├── CrossFade
    └── Inertialization
    │
    ▼
Pose Correction
    ├── Stride Warping
    ├── Orientation Warping
    ├── Foot Lock / IK
    └── Pelvis Adjustment
    │
    ▼
Final Character Pose
```

Motion Matching 负责选得更对；Pose Transition 负责切得自然；Pose Correction 负责让最终姿态更符合真实移动和地面。

这三个职责不能合并成一个巨大的 MotionMatchingController。

### 三、结合最新 FSM 复盘：KineVance 不应该增加第二套 Gameplay FSM

我重新读取了你在 2026 年 11 月 29 日完成的《ARPG FSM：旧项目源码复盘与从零重建参考 v0.1》。

这份文档核对了旧仓库固定提交 `f8f8a0693d9ab066f2dab88c8fc5316277f79d67`，确认旧 `StateMachine<T>` 内核本身比较简单；复杂度主要堆积在约 1398 行的 `PlayerActionState`、约 630 行的 Locomotion 状态等业务代码中。旧系统还存在转换提交权分散、同状态重入通知不完整等风险。

这对 Motion Matching 的架构定位非常关键。

### 3.1 需要区分三种完全不同的状态

| 系统                      | 它回答的问题                  | 示例                                      |
| ----------------------- | ----------------------- | --------------------------------------- |
| Gameplay FSM            | 角色目前允许执行什么行为？           | Free / Executing / Traversal / Disabled |
| ActionSession / CFG     | 当前具体在执行哪个动作，何时结束、取消或派生？ | Attack、Dodge、Dash → Spin                |
| KineVance Pose Selector | 当前应该呈现哪段动画的哪一帧？         | RunLeft 第 0.37 秒                        |

其中第一行是当前讨论采用的新版候选状态模型，不是旧仓库已有的状态枚举。

Motion Matching 只改变第三行的决策方式。

因此，即使角色连续十次在 Walk、Strafe、RunStart、RunStop 和 Turn180 的不同动画帧之间搜索切换，Gameplay FSM 也不需要跟着发生十次状态转换。

这可以直接避免重新制造之前 `PlayerLocomotionState` 那种巨大业务状态。

### 3.2 推荐的新结构

Input / AI / Replay

Gameplay FSM + ActionSession

权限、动作、取消、时间轴、统一转换提交

Motor / KCC

真实速度、接地、期望轨迹、碰撞

Action Animation Request

Clip、Range、TimeWarp、层权重

KineVance Animation Runtime

Locomotion Pose Selector

BlendSpace / Phase / Motion Matching

Action Pose Player

受 ActionClock 与 Binding 控制

Transition → Layer Mixer → Pose Warping → Foot IK

需要特别强调：Gameplay 状态、Animation Selection Mode 与动画 Clip，都不应强制一一对应。

比如 `Executing` 状态中进行一个允许移动的上半身射击动作：

* ActionSession 决定射击的前摇、开火和后摇。

* KCC 继续处理角色移动。

* Motion Matching 继续选择腿部 Locomotion 姿态。

* Action AnimationBinding 覆盖上半身。

* KineVance 按 Mask、骨盆权重和 IK 规则组合最终姿态。

这也是为什么我们之前研究的 Hips 权重、逐骨骼 Mask、Animation Jobs 和 ActionClock 不能被 Motion Matching 替代。

### 四、Motion Matching 的核心算法：为什么它能找到更合适的脚步？

假设角色正在向前跑，右脚刚刚落地。

玩家突然输入左后方移动。

传统 BlendSpace 可能直接提高左后移动动画的权重，但目标动画此时可能恰好是左脚落地的姿态。

Motion Matching 则会在动画数据库中寻找同时满足两个条件的姿态：

* 当前双脚、骨盆和身体速度尽可能接近。

* 后续一小段动画轨迹尽可能符合左后方移动的目标。

因此，动画不一定从目标 Clip 的第一帧开始播放。

例如它可能选择：

`Strafe_BackLeft @ 0.37s`

因为这个时间点恰好具有较合适的支撑脚和运动趋势。

### 4.1 核心评分函数

可以用一个概念性的代价函数表达：

\\begin{aligned}
C(i)={}&w_pC_{\\text{pose}}(i)\\\\
&+w_vC_{\\text{velocity}}(i)\\\\
&+w_tC_{\\text{trajectory}}(i)\\\\
&+w_fC_{\\text{facing}}(i)\\\\
&+w_cC_{\\text{contact}}(i)\\\\
&+w_sC_{\\text{switch}}(i)
\\end{aligned}

| 项目         | 主要意义                   |
| ---------- | ---------------------- |
| Pose       | 当前手脚和骨盆位置与候选姿态有多相似     |
| Velocity   | 当前骨骼速度与候选姿态的运动速度有多接近   |
| Trajectory | 候选动画的未来运动轨迹与角色期望轨迹有多吻合 |
| Facing     | 动画朝向和期望面朝方向的匹配程度       |
| Contact    | 支撑脚与脚步接触状态是否匹配         |
| Switch     | 是否值得中断当前 Clip，切换到新的候选  |

这里的权重需要经过数据归一化和实验调节，不能直接将米、米/秒和角度差的原始值相加。

特别是 `Switch Cost`：如果只取每一帧的最低分，系统可能不断在几段相近动画间反复跳转。

所以成熟方案通常还需要继续播放偏置、最小切换收益、查询间隔等机制。Ubisoft 的研究就特别强调：选择新动画的收益必须足以证明这次切换值得发生。ubisoft.com

### 4.2 为什么搜索器不能自行控制角色的实际位移？

因为你的框架已经明确采用：

MotionProfile / Motor 生成位移请求 → KCC 求解真实位移。

MM 读取的未来轨迹应该是运动系统提供的预测结果，而不是由动画搜索器直接决定玩家走到哪里。

例如角色面向前方，玩家输入向左：

* FacingYaw 保持不变。

* DesiredVelocity 指向左方。

* KCC 提供最近的实际速度和接地状态。

* MM 搜索合适的左侧移动姿态。

* Foot IK 根据最终真实位置进行修正。

如果 KCC 因墙壁阻挡而无法左移，就需要更新预测轨迹，否则 MM 可能持续选择快速左移的动画，角色却一直贴墙原地踏步。

这一点也说明 Motion Matching 与我们此前研究的碰撞驱动技能切换是不同层级：碰撞产生运动事实，Gameplay 决定是否进入下一技能，而 MM 只根据新的运动上下文更新姿态。

### 五、完整 MM 与轻量级 Pose Matching，该选哪个？

我建议分三步，不要立即从完整 Motion Matching 起步。

![Pose Warping in Unreal Engine | Unreal Engine 5.7 Documentation | Epic Developer Community](https://images.openai.com/static-rsc-4/LbUYIEh41bD-jz6OOjFAMZZpJvDlT_hKNIDTIxvqPY-YnJCJZGNdmo3AqAPUTopbfbEma_H06-AkQwmjwasOigZWepF8tmmEdNYwgl8SsSqmRI0i4xhCAK3TxV8CxwN7MmGctykYWlLfK8FK2HpGdjh__qJGFLZM5SjCag_zltHOBCkMah43h9cr7Q2TWH2N?purpose=fullsize)

阶段 A：BlendSpace + 姿态修正

保留已有 2D BlendSpace，补齐左移、右移、后退、起步和急停素材；加入脚步相位匹配、Stride Warping、Orientation Warping、Foot Lock。

最适合立即解决 Strafe 的基础质量问题。

![Tus primeros 60 minutos con Motion Matching | Tutorial](https://images.openai.com/static-rsc-4/yPL0-MYNSA6Dw8rtdwf8gCdQ9hXcqYbMKaqIJRRCF0Xh_EGUUcce_kStELFIXce7rkAKkWWovmeaTpMqxoWdqohIgJlwQAtwHoL_tO-wlY3GkfPPtqqC3djnchQgY7yHP6E_a9Twpx8ORLjLk9C69H_yr8eXLjhILeWSG5qOrcegSD2idmGvXy9UJlejGsJD?purpose=fullsize)

阶段 B：Pose-Matched Transition

只对 Start、Stop、Pivot、180° Turn 等容易瞬闪的位置建立小型姿态数据库，选择更合适的 Clip 入口时间。

这是我最推荐优先进行的搜索算法实验。

![Game Animation Sample | Fab](https://images.openai.com/static-rsc-4/oGPxvLiZpmWVeZfybTI1zzHG5l23UrddaHG35AlfhF7lzYliH0GTNwsrjfD8KTMBNlxhj0ucog2YL4rksaQ2aZ-6Xf2d4QzzgBXlzquzWr1Yxif7zBn79rU8AgAhyCaA7W15hrqZne81WS7SNK1aNOUr9FGDqy4bUKIxxvLWR49mchTl0A4PiHYgrzOq9S2g?purpose=fullsize)

阶段 C：完整 Motion Matching

实现离线 Pose Database、未来轨迹搜索、特征权重、检索加速、动画重选和搜索调试器。

作为 KineVance 的可选高级 Locomotion 模块，而不是所有角色强制使用。

为什么先推荐 B？

因为你现在最希望解决的是动作切换瞬间的质量，而不是整个项目缺少大量可配置的 Locomotion 动画能力。

小型 Pose Matching 能够充分复用我们已经研究的：

* KineVance 的隔离角色预览和动画采样基础设施。

* AnimationClipPlayable、CrossFade、Inertialization。

* FootContact Marker 和动作相位。

* AnimationPlan、PlaybackInstance 和资源缓存。

它还可以独立测试，无须立即建立一个庞大的动作数据库。

### 六、值得实际研究的 Unity 开源项目

![\[Released\] Motion Matching for Unity - Advanced Character Animation - Page 6 - Community Showcases - Unity Discussions](https://images.openai.com/static-rsc-4/RwCQDMh7OEdOKU275cBVoH5FRnH69zTgU_C3hRcfRY1GF8ehu-CTE-oMg1v0TrFAAeZSHGW1yuwq1QED-BdesaRdNjnjJvJOyAQc8Nll5fS-sR_c6vtPHnHT061qOMEhX-MTBqfK89I0Xifg4OctAUbczfQGsi_Kd_MUI6tbZJKQ3_V0YrYVIlUaRT_3k8kI?purpose=fullsize)

[JLPM22 / MotionMatching](https://github.com/JLPM22/MotionMatching?utm_source=chatgpt.com)

适合研究完整 Unity MM 运行链：动画特征烘焙、姿态数据库、角色轨迹、Inertialization 和 Foot Lock。项目要求 Unity 6+，提供示例场景。GitHub

![Environment-aware Motion Matching - Jose Luis Ponton, Sheldon Andrews, Carlos Andujar, Nuria Pelechano | Academic Research](https://images.openai.com/static-rsc-4/nXQvHYxlkGjH5x6B6gb1o5kmHsN0iaOP8GuzAQnbiJ8LELegF4EQDx6kC1g6bVZihjAlKw5JNIv9lSwNilE01midp9ObJf_jxj8c5ID_jds45bLZvjVZczrOnbXtZdm02leQyCFT2KFQ0JS2DH7J_f3mOsyxIV44vtwtekf9XPHf7UcHVpnrrsasDohT_Td_?purpose=fullsize)

[Environment-aware Motion Matching](https://github.com/UPC-ViRVIG/Environment-aware-Motion-Matching?utm_source=chatgpt.com)

SIGGRAPH Asia 2025 研究实现，增加环境特征和障碍物惩罚，已在 Unity 6.2 测试。特别适合以后研究狭窄地形和障碍环境下的动画选择。GitHub

![Getting Started with Kinematica | Kinematica | 0.8.0-preview](https://images.openai.com/static-rsc-4/ySNjhodU1PynkEVDTPy4QC2JuQY45pEb42Is-q3LZBtlLqOi-4hhbtHTbMKR88ubty7wut7jKgBE0yZrRqmvp9bN4NDuXzbC6FLhgxcxoD_l4LRhkgmWeFlxd1e5YxU7QZsQXTczjA7n-HPPao-CSBwHLEjTH0VtF2IVW5lDkb7jq_C3oycBJGx8D_LFg_Kg?purpose=fullsize)

[Kinema Motion Matching](https://github.com/Nekuzaky/kinema-motion-matching?utm_source=chatgpt.com)

值得研究其 Burst 搜索、姿态与轨迹特征、Foot Phase 成本项、编辑器记录和调试工作流。具体性能仍需要在 Unity 6.6 自己测试。GitHub

另外，Unity 曾经开发过官方的 [Kinematica](https://docs.unity.cn/Packages/com.unity.kinematica@0.5/manual/Overview.html?utm_source=chatgpt.com) 运动匹配系统。它的技术文档仍然很有价值，尤其是离线动画采样、语义标签、未来轨迹和运行时查询的分工。但它是早期 Preview 技术资料，不能直接当作 Unity 6.6 的现成正式解决方案。

这轮还检查了你上传的 Animancer Pro 8.0.0 包目录：没有找到独立命名的 MotionMatching 或 PoseSearch 专项模块。Animancer 的播放、Mixer 和 Fade 机制可以成为实现 MM 的底层基础，但不能把它们直接等同于已经实现的动画姿态数据库搜索。

### 七、KineVance 理论架构需要正式新增的能力

我建议将以下接口概念加入 Runtime，现阶段只确定设计方向，不冻结字段。

```csharp

public interface ILocomotionPoseProvider
{
    PoseSelectionResult SelectPose(
        in PoseQueryContext query);
}
```

不同策略都可以实现这个接口：

```text
ILocomotionPoseProvider
├── BlendSpaceProvider
├── PhaseMatchedProvider
└── MotionMatchingProvider
```

输出的是一个姿态播放选择结果，概念上包含：

`AnimationClip + StartTime + SelectionReason + MatchingCost`

而不是 Gameplay 状态转换。

后续由 KineVance 已有的 Animation Runtime 接管播放、混合、事件和层权重。

对于完整 MM，我建议进一步增加：

| 模块                     | 核心职责                        |
| ---------------------- | --------------------------- |
| PoseDatabaseBaker      | 离线采样骨骼、速度、脚步和轨迹特征           |
| PoseSearchDatabase     | 保存可检索的只读姿态数据                |
| TrajectoryProvider     | 从 Motor 与角色朝向提供未来运动预测       |
| PoseSearchEngine       | 对候选进行过滤、评分和选择               |
| SelectionDiagnostics   | 记录为什么选择某段动画及其某一帧            |
| FootContactCoordinator | 保证脚步 Marker、Foot Lock 和音效一致 |

为了以后商业化，完整数据库搜索甚至可以作为独立的 `KineVance.MotionMatching` 可选模块安装。

另外，AnimationBinding 仍然应该保留 ClipRange、Duration、TimeWarp 和 Marker。MM 不应擅自修改一个攻击动作的播放持续时间或取消窗口。它优先服务 Locomotion；对于需要精确攻击姿态的 Action，继续让作者定义明确的动画绑定。

### 八、最值得验证的五项实验

| 实验            | 对照方案                                    | 验收重点                  |
| ------------- | --------------------------------------- | --------------------- |
| Strafe 左右快速切换 | 2D BlendSpace / Phase Matching / MM     | 支撑脚是否突然交换             |
| 180° 原地反转     | 普通 CrossFade / 姿态匹配入口                   | 是否出现你描述的姿态瞬闪          |
| 角色撞墙急停        | 普通循环 / Distance Matching / MM           | 动画是否继续原地跑步            |
| 攻击结束立刻侧移      | 普通 Fade / Pose-Matched Reentry          | 下肢姿态是否自然承接攻击          |
| 上半身攻击 + 下半身移动 | AvatarMask / Weighted Mask + Locomotion | Hips、腿部和 Foot IK 是否冲突 |

除了视觉效果，我建议量化足部滑动：

E_{\\text{foot}}=
\\int_{\\text{FootContact}}
\\left\\|\\mathbf v_{\\text{foot,horizontal}}(t)\\right\\|\\,dt

它表示足部处于接触状态时，在世界水平面上滑动的累计距离。

这个指标需要结合 FootContact 标记、最终 IK 姿态、角色世界移动和地面状态测量，才能进行公平对比。

### 九、本轮正式研究文档

KineVance 专题 07 · Motion Matching × FSM

数学模型、Strafe 问题分类、MotionProfile 协同、10 项 ADR、12 项测试，以及 Unity / Unreal / SIGGRAPH 资料

下载完整技术设计报告

### 本轮最终判断

我不建议我们把 KineVance 重做成一个完全由 Motion Matching 驱动的动画系统。

更好的长期设计是：

Gameplay FSM 管行为权限，ActionSession 管具体战斗动作，KCC 管实际运动，KineVance 管姿态选择、过渡、分层和修正；Motion Matching 是 KineVance 可选择的一种高级姿态搜索策略。

这与最新 FSM 复盘的核心教训是一致的：减少职责混杂，比增加状态机层数或堆叠高级算法更重要。

而从真正改善游戏手感的角度，我建议优先攻克 Strafe 相位匹配、Turn-in-Place、Foot Lock、Stride/Orientation Warping，以及攻击结束后的 Pose-Matched Reentry。

这些能力即使将来完整 Motion Matching 上线也不会过时；相反，它们会成为完整 MM 输出后进行姿态修正的必要基础。

Q：还是把MM机制的精讲写入技术文档，增加更多的技术细节和ai执行操作细节

A：思考了 3m 33s

已按照你上传的《长会话研究资料归档规范 Skill》，将本会话中可获得的 KineVance / Animancer Pro 8.0 研究资料整理为 ZIP 归档包。

KineVance 研究归档 · 截至 2026-12-03

ZIP · 约 10.9 MB · 42 个文件

下载完整研究资料包 ZIP

### 归档内容

| 内容               | 数量   |
| ---------------- | ---- |
| 可明确定位的逐轮研究问答     | 9 轮  |
| 较早研究阶段的原始技术文档    | 11 份 |
| 技术 Markdown 原件总数 | 17 份 |
| Unity 实验源码 ZIP   | 3 个  |
| 研究截图             | 1 张  |
| 已校验的原始文件         | 26 个 |
| ZIP 内文件总数        | 42 个 |

资料包包含逐轮问答目录、原始技术文档、实验源码、参考附件，以及章节映射、设计演进索引、SHA-256 校验表和机器可读 JSON 清单。

完整性说明： 已保留能够取得的原始技术文件，并验证 26 个原件的复制哈希一致、ZIP 完整性检查通过。但最早研究轮次的聊天全文无法完整获取；可定位的 9 轮保留了用户可见提问，AI 回答标注为非逐字整理稿，对应技术 Markdown 则完整附录。资料包中有专门的缺失来源说明，没有将整理稿冒充原始聊天记录。

建议解压后先打开 `00_总目录与阅读说明.md`。后续交给 Codex 或其他 AI 接续 KineVance 研发时，再结合 `09_设计决议与演进索引.md`，区分已经明确的架构原则与仍待验证的方案。



