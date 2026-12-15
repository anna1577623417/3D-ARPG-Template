---
id: AUDIO-SP03-PRODUCT-SCOPE-20261206
title: GameAudio 产品定位、核心能力与 DAW 边界技术设计报告
type: Research
topic: Audio
status: Proposed
source_agent: ChatGPT
created: 2026-12-06
updated: 2026-12-06
source: 本轮 SP-03 讨论；CH01–08、SP01–02 研究；Audacity、Unity、FMOD 官方资料
implementation_status: NotStarted
---

# GameAudio 产品定位、核心能力与 DAW 边界技术设计报告

> ADR 候选：ADR-AUDIO-SP03。独立设计提案，不是批准的施工蓝图。本报告新增工程约束与验收建议，区别于 [本轮回答](../Discussions/SP03_声音系统核心价值与产品定位.md)。旧研究原文不改写。目标 Unity 6.7 具体构建仍需锁定验证。

## 1. 产品使命与成功标准

GameAudio 是面向 Unity 游戏的音频行为创作及执行基础设施（Game Audio Behavior Authoring & Runtime），其输入是制作完成的声音素材、策划配置和运行时游戏事实；输出是经过选择、调度、控制、路由的音频表现与诊断证据。它不是音频波形生产工具，不替代 Audacity，不重造 Unity Native Audio。

玩家侧价值是听觉反馈的及时性、辨识度、空间感及一致性；开发侧价值是减少重复代码、配置路径、查错成本，以及跨玩法系统的耦合。商业化价值应建立在可重复的内容生产闭环与可靠运行时上，而非编辑器窗口数量、类数量或能否模仿专业 DAW 的外观。

## 2. 职责与数据所有权

| 层 | 拥有的数据 | 负责 | 明确不负责 |
|---|---|---|---|
| Audacity | AUP3 工程、源录音、编辑轨道、导出素材 | 剪辑、修复、固定混音、音色塑造、变体制作 | 游戏事实、空间监听、声音并发、玩家设置 |
| GameAudio Studio | Authoring SO、引用、配置索引、预览会话 | 配置、试听、引用反查、校验、Bake | 原始 PCM 非破坏性编辑、完整 DAW 插件生态 |
| GameAudio Runtime | 实例、句柄、状态、参数、资源引用 | 选择、调度、并发、生命周期、总线路由、动态混音协调 | 伤害判定、动作判定、UI 布局、剧情推进 |
| Unity Native Audio | AudioClip、AudioSource、Mixer、Listener、DSP | 解码、实际音频播放、信号处理与设备输出 | 项目语义、策划资产治理 |
| 业务系统与 Adapter | 已确认玩法事实与业务资产绑定 | 决定何时触发、提供上下文和拥有者 | 直接管理池化 AudioSource、擅自写共享 Mixer 参数 |

核心包不强依赖 KV、Combat、Input、UI、VFX 或 Audacity。Audacity 工程是外部创作源，不进入 Player 的运行时依赖图。原始素材的版本管理与许可单独制定，不把 AUP3、录音工程或商业素材默认公开上传。

## 3. 预渲染与动态组合决策

### 3.1 固定组合优先离线合成

若多个音轨始终在固定相对时间、固定比例、固定效果下播放，导出完成的一个或多个变体 Clip。单个变体仍是 AudioEvent 的叶子素材；Runtime 不必知道其制作时用了几条音轨。变体保留原始 AUP3 以便重新制作。

典型：UI 点击、固定挥剑破风、普通碰撞。对固定枪口瞬态+机械+低频组合，可以预先制作五份完整变体。不要为了展示编辑器多层能力，把本来固定的声音拆成四个 Voice。

### 3.2 保留独立层的条件

任一条件成立才考虑拆分：独立开始/结束；不同空间位置；不同分类或总线；需要游戏参数独立调制；随机/条件选择；不同循环边界或资源生命周期；跨事件复用有可测收益。存在条件不意味着必须分层：例如消音器仅二选一，直接制作正常/消音两套完整事件也可能更简单。

| 案例 | 离线资产 | 动态责任 | 建议 |
|---|---|---|---|
| 剑挥动 | 多个完成的 Slash Clip | 动作 Marker、武器选择、位置 | 单层随机 |
| 完美弹反 | 完成的 Parry Clip | 真实弹反结果、音乐 Ducking、优先级 | 单层 + MixRequest；动态层按需 |
| 自动射击 | 若干 Shot Clip、可选 Tail | ShotConfirmed、射速、FireSession 结束 | 单次事件优先，连续模型按需 |
| 蓄力 | Start、Loop、Release、Cancel | 蓄力进度、释放和打断 | SustainedAudio 生命周期 |
| 脚步 | 各表面声音变体 | 表面、角色状态、足部位置 | Context Resolver |
| 近远枪声 | 近/远素材（确有需要时） | 距离、衰减、切换策略 | 优先原生空间衰减，再验证远近素材 |
| Boss 音乐 | 完整段落或同步 Stem | 状态、DSP 量化、过渡 | 先基础 BGM，按需求增加 |

禁止机械地按照 Audacity 音轨数量创建 AudioLayer。反例：固定四层的枪声若每次均独立播放，十次开火产生四十个逻辑声音层请求，而预合成只需要十个；这不是实际同时活跃 Voice 数量或性能测量，生命周期、长度、原生虚拟化和编解码均会影响实测结果。

### 3.3 音频素材交接协议

建议以无损 PCM WAV 作为编辑器导入母版；项目可选择 48 kHz、16/24 bit 等一致交付规格，实际 Unity 导入压缩格式、Load Type、采样率和声道由目标平台测试决定，不强制所有素材同一格式。点声源优先考虑单声道，立体声环境和音乐按需求保留；预留合理峰值余量，不制定未经试听验证的全局响度目标。音频素材清单记录稳定资产身份、角色/武器/表面、用途、时长、循环边界、来源及许可证；不要使用文件名作为运行时主键。音乐 Stem 需共享明确时间原点、节拍网格与循环长度。Audacity 导出多轨混音与独立素材均可，保留工程便于修订。

## 4. Editor：工作台最小功能模型

Editor 的中心对象不是音频轨道，而是 AudioEvent 及其业务引用关系。优先提供统一工作台而非多个孤立工具。

| 能力 | 必需交互 | V1 验收 |
|---|---|---|
| Assets | 搜索、分类、原生素材预览、定位 | 能在素材库找到并试听所需 Clip |
| Events | 创建事件、拖入变体、增益/音调/选择模式、空间配置、必要的层 | 不修改代码即可完成事件配置 |
| Bindings | 局部强类型槽位、选择/创建/替换、反查 | 枪 Fire 槽位与 KV 标记可明确定位到事件 |
| Routing | Category → Bus → VolumeSetting；校验与批量分类 | 新增可见音量项不改 UI 代码 |
| Diagnostics | 事件实例、拒绝原因、活动 Voice、生命周期、上下文 | 无声时能够区分未触发/被拒绝/被静音等 |
| Preview | 单 Clip、真实 Event、Mock Scenario | 使用同一运行时解析和调度路径验证完整声音 |

波形采用只读分析缓存；可编辑的是触发时间、播放区域/循环边界元数据及事件层延迟，而不是对原始 PCM 执行裁剪、拼接、频谱修复、音频效果烘焙等生产操作。波形与时间轴首版按实际需要建设，不是核心运行时的前置依赖。复杂音乐工作区、对白工作区和高级空间声学工作区暂不强制独立成完整编辑器。

P1 Source Preview 可优先复用 Unity 原生预览；P2/P3 完整预览采用独立 Play Mode Audio Lab。Edit Mode 内部试听接口、压缩 Clip 的 PCM 读取等能力须针对目标 Unity 版本验证，不将不稳定内部 API 作为产品必要依赖。KV 负责动作时间，集成 Adapter 负责 marker payload 转换；Audio 不依赖 KV Core。

## 5. Runtime：请求、实例、参数和控制边界

最小执行链：

```text
Gameplay fact → Adapter → AudioPlayRequest
  → Event resolver → Admission/concurrency
  → Voice allocation → Unity backend
  → Lifecycle/diagnostics → Release
```

AudioEvent 定义不可变的作者配置；每次 Play 建立独立实例，运行时状态不写回共享 SO。逻辑 AudioHandle 代表整个事件，VoiceHandle 代表底层播放槽位，均需所属 Runtime/Session 身份与代次验证。初期单层直接使用一个 Voice，动态复合事件才展开多层。持续声音另有 start/loop/end/cancel 语义；不会因任意 owner 被销毁而留下孤立循环实例。

接口草案（非已编译代码，类型名称需与最终契约合并）：

```csharp
public interface IAudioService
{
    AudioPlayResult TryPlay(
        AudioEventSO audioEvent,
        in AudioPlayContext context,
        out AudioHandle handle);

    bool Stop(AudioHandle handle);
    bool IsAlive(AudioHandle handle);
}

public interface IAudioVolumeService
{
    float GetVolume(AudioVolumeSettingSO setting);
    bool SetVolume(AudioVolumeSettingSO setting, float normalizedGain);
}
```

PlayResult 区分未配置、资源未就绪、并发限制、容量不足、成功等。逻辑事件身份不依赖全局内容 enum/string；有限协议状态使用 enum 合理。普通播放使用对象引用，业务语义通过局部槽位表达；Mixer 参数字符串限制于后端绑定配置。接口示例不强制所有事件具有 Handle（例如真正无需控制的一次性表现可以隐藏 Handle），但 Runtime 必须仍能正确释放内部实例。

Unity AudioSource 负责实际声源和空间属性，AudioMixerGroup 负责信号路由；统一 VolumeService 控制已暴露参数，使现在和未来正确路由的实例响应用户设置。用户音量、场景 Snapshot、临时 Reactive Mix 的所有权分离。串联线性增益乘积等价于 dB 相加，但并行 Send 与非线性效果不能套用此简化公式。用户设置变更实时作用于 Mixer，不重启音源；保存与实时应用分离。

音乐、对白与普通 SFX 可以共享基础设施，但其调度、资源和生命周期有不同需求。高阶 DSP、通用插件宿主和任意声学引擎不纳入首版。

## 6. 最小用例：一次完美弹反

1. Combat 确认 PerfectParry，提供位置、拥有者和事实 ID。
2. Feedback Adapter 从当前角色/武器的强类型配置选择 Parry AudioEvent 与可选 MixProfile。
3. Audio Runtime 校验事件、选择变体、检查并发和优先级、分配 Voice。
4. 将输出路由至 Weapon 或 CriticalFeedback 等有效总线；原生空间属性处理位置和距离。
5. 如需要，独立 MixHandle 临时降低音乐；多个请求按照既定策略合成，释放不影响其他请求。
6. UI 音量调整独立通过 VolumeService；当前声音不需重启。
7. 播放结束或取消后回收句柄与资源；记录结果及拒绝原因。

Audio 不判断弹反是否成立，也不决定 HitStop/VFX/Camera 的时机。Feedback 协调层消费同一事实并向对应模块请求表现；各模块彼此不强依赖。

## 7. 优先级与范围门禁

| 阶段 | 内容 | 进入下一阶段的条件 |
|---|---|---|
| P0 | AudioEvent、Clip/变体选择、Play/Stop/Handle、池和基础并发、Category/Bus、基础 3D、通用音量控制、最小配置与试听、诊断 | 空白项目可运行；UI 点击、挥剑、脚步、完美弹反四类样例完成闭环 |
| P1 | 持续声音与参数、动态混音、真实 KV/Combat/UI Adapter、基础音乐与对白 | Mock → Real Adapter 验收；资源及生命周期正确 |
| P2 | 高级声音层图、复杂 DSP 音乐量化、完整音乐/对白工作区、高级声学、按需资源加载与编辑增强 | 由内容真实需求、测量与用户批准驱动 |

P0/P1/P2 是候选优先级，不是已批准排期。初期允许直接使用 SO，待路由继承、配置完整度和内容规模确有需要时加入 Catalog/Baker；构建校验不能依赖过期生成数据。普通素材替换不引起脚本重新编译；新增玩法行为允许合理加代码。

明确不做：完整 Audacity/DAW、原始波形破坏性或非破坏性编辑、通用 VST 宿主、独立 PCM 解码引擎、任意音频脚本语言、为无条件固定音效强制使用多层轨道、为了统一外观先实现九个复杂工作区。若将来需要独立媒体制作产品，另行立项。

## 8. 验收与可测价值

| ID | 用例 | 通过标准 |
|---|---|---|
| SP03-01 | Audacity 导出预合成挥剑变体 | Unity 创建单层事件，连续播放选择符合配置 |
| SP03-02 | 不同武器配置 | 替换 Fire/Slash 槽位，无需改玩法代码 |
| SP03-03 | 动作声音标记 | Mock KV 真实时间推进触发；Seek 默认不补播历史短音效 |
| SP03-04 | 动态蓄力 | Start/Loop/Release/Cancel 顺序与回收正确 |
| SP03-05 | 并发压力 | 重复触发不超业务预算，重要声音策略可验证 |
| SP03-06 | 分类音量 | 调整 UI 滑块，已播放与后续正确路由的声音实时变化 |
| SP03-07 | 诊断 | 无声请求能区分缺失绑定、拒绝、资源、静音等可观测原因 |
| SP03-08 | 预合成 A/B 对比 | 同场景、同素材听感目标下记录 CPU、GC、内存、Voice 和人工试听，不预设胜出 |
| SP03-09 | 生产效率 | 记录新建事件、替换素材、定位引用及试听耗时/操作数，与直接 Inspector 配置比较 |
| SP03-10 | 独立性 | 无 KV/Combat/UI 包的空白工程运行 Audio Lab，Mock 与真实 Adapter 使用同一基本契约 |

测试规模、性能目标和可接受听感差异需在实际设备与 Unity 构建上确定。当前均未执行；不将提案或示意图视为测试结果。

## 9. 与既有研究的关系及未决事项

CH08 的五个核心工作区保持方向，但 SP03 建议进一步降低波形、通用时间线、复杂音乐工具的初期优先级；CH03 的 AudioLayer 继续保留，默认单层优先；SP01 的强类型绑定与试听闭环、SP02 的分类及音量控制继续作为核心。CH04 的动态混音与 CH06 的持续声音保留为有明确游戏价值的扩展。前八篇研究不应整体转成第一阶段开发清单。正式采用前需用户批准，并由统一 Architecture / Contracts / Blueprints 解决跨篇命名及数据所有权差异。

归档缺口：CH01–03 完整历史正文尚未取得，其他旧篇仅部分转写；本报告不是对全部历史原文的逐句一致性审计。新报告仅基于本轮讨论、已知研究设计及下列公开资料。源码/Unity 实机编译、播放与性能测试未执行。

## 10. 本轮公开来源

查阅日期：2026-12-06。

| 来源 | 支持的事实 |
|---|---|
| [Audacity Mixing Audio Tracks](https://manual.audacityteam.org/man/mixing.html) | 多轨混音与导出、固定组合可以渲染 |
| [Audacity Export Audio](https://manual.audacityteam.org/man/file_export_dialog.html) | 混音导出及分轨/多文件输出能力 |
| [Audacity Envelope Tool](https://manual.audacityteam.org/man/envelope_tool.html) | 音量包络编辑 |
| [Audacity Audio Tracks](https://manual.audacityteam.org/man/audio_tracks.html) | 多轨及 Clip 独立编辑 |
| [Unity AudioSource](https://docs.unity3d.com/cn/6000.0/ScriptReference/AudioSource.html) | 播放、空间属性、输出总线 |
| [Unity AudioMixer](https://docs.unity3d.com/cn/current/ScriptReference/Audio.AudioMixer.html) | 暴露参数与 Snapshot 控制边界 |
| [FMOD Studio Concepts](https://www.fmod.com/docs/2.04/studio/fmod-studio-concepts.html) | 游戏驱动的参数与事件行为 |
| [FMOD Studio API Guide](https://fmod.com/docs/2.04/api/studio-guide.html) | 可实例化事件、播放与参数控制 |

以上来源支持工具能力和行业机制。GameAudio 的模块划分、优先级、数据模型、具体用例及验收指标是本轮分析与设计提案，并非来源宣称的现成实现。
