# GameAudio 专题研究 · SP-02

# 声音分类、总线映射、策划配置与 UI 实时音量控制

> 归档说明（新增）：当前会话可见正文的节选，不是完整聊天导出。选取原有小节及代码；省略交互组件、部分正文、图表及内部引用标记。历史提案未实机验证。

本篇属于第04篇《游戏音频混音系统》的延伸专题，不占用原定八篇主线的篇章编号。当前主线研究进度仍为 **6/8（75%）**。

你提出的需求，我认为可以进一步提炼为：

**让策划能够在游戏内容逐渐完善的过程中，自由组织声音类别、建立音量控制关系，并决定哪些类别暴露给玩家设置界面。玩家修改音量时，正在播放和未来播放的所有相关声音都应受到影响。**

而且这一过程不应该要求程序每增加一种声音类别，就修改全局枚举、AudioManager、设置面板及存档代码。

这是一个非常适合数据驱动的功能。

## 二、最重要的设计：声音分类与音量控制分类不是一回事

假设项目中最终拥有 3,000 个 AudioEvent。

从声音资产管理的角度，我们可以将它们划分成几十甚至上百种类别。

但是玩家显然不需要几十个音量滑块。

因此需要建立三套不同层次的分类。

| 分类层 | 用途 | 示例 |
|---|---|---|
| Audio Category | 资源检索、策划管理、诊断 | Sword、Gunfire、Footstep、Monster |
| Audio Bus | 实际信号路由、混音与处理 | Weapon、Enemy、Music、UI |
| Volume Setting | 暴露给玩家的音量控制项 | 主音量、音乐、战斗音效 |

它们之间不是严格的一一对应关系。

[归档缺口：原分类映射图未收录。]

这么做有一个非常大的优势。

开发初期，Sword、Gunfire、Parry 等类别可以统一交给 SFX 总线控制。

游戏开发后期，如果希望额外暴露一个武器音量滑块，只需要调整总线配置并增加一个 Volume Setting 资产，而不必修改所有武器播放代码。

这正符合你说的：**声音内容可以先完善，音量控制体系在后期再根据实际需要细化。**

但是，从开发初期就应该保留声音分类和路由入口。否则等积累了几千份音效之后，再逐个找出它们属于哪个类别，会成为一次代价很高的重构。

## 5.1 AudioCategorySO：声音的策划分类

以前我们可能这样写：

```csharp
public enum AudioCategory
{
    Music,
    SFX,
    UI,
    Voice,
    Weapon,
    Footstep
}
```

但这会导致每增加一种内容分类就必须修改代码。

建议改成：

```csharp
using UnityEngine;

[CreateAssetMenu(
    menuName = "GameAudio/Category")]
public sealed class AudioCategorySO
    : ScriptableObject
{
    [SerializeField]
    private string displayName;

    [SerializeField]
    private AudioCategorySO parent;

    [SerializeField]
    private AudioBusSO defaultBus;

    public string DisplayName => displayName;

    public AudioCategorySO Parent => parent;

    public AudioBusSO DefaultBus => defaultBus;
}
```

现在策划可以直接创建分类资产。

[归档缺口：原分类树交互示意未收录。]

例如新增一种忍龙风格的霸体提示声音：

```text
SFX
└── CombatFeedback
    └── SuperArmor
```

只需要创建相应分类资产并配置默认总线。

如果它没有指定 DefaultBus，就可以向父级 Category 查找默认总线。

注意：**Category 父子关系不自动等同于 Mixer 父子关系。** 前者是逻辑分类与默认路由继承，后者才是真正的信号处理拓扑。

## 5.2 AudioBusSO：封装真正的输出总线

```csharp
using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(
    menuName = "GameAudio/Bus")]
public sealed class AudioBusSO
    : ScriptableObject
{
    [SerializeField]
    private AudioMixerGroup outputGroup;

    [SerializeField]
    private string volumeParameter;

    public AudioMixerGroup OutputGroup
        => outputGroup;

    public string VolumeParameter
        => volumeParameter;

    public AudioMixer Mixer
        => outputGroup != null
            ? outputGroup.audioMixer
            : null;
}
```

这份资产承担了两项职责。

第一，播放声音时，提供真正的 AudioMixerGroup 对象引用。

第二，修改玩家音量设置时，提供对应的 Exposed Parameter。

[归档缺口：原 Inspector 示例未收录。]

这里虽然仍然存在一个字符串字段 `volumeParameter`，但这个字符串已经被封装在底层 Mixer 适配层。

UI、武器、战斗系统都不需要知道它是什么。

这比强行消灭所有字符串更合理，因为 Unity 原生 API 本来就通过参数名称进行访问。

## 5.3 AudioEventSO：声音事件如何指定自己的类别？

对第03篇的事件资产进行小幅扩展：

```csharp
[SerializeField]
private AudioCategorySO category;

[SerializeField]
private AudioBusSO busOverride;
```

声音事件默认使用分类对应的 Bus。

如果某个事件需要特殊路由，则可以显式覆盖。

例如普通刀剑碰撞声走 Weapon Bus，而非常重要的完美弹反提示走 CriticalFeedback Bus。

建议解析顺序：

```text
Layer Bus Override
        ↓ 未配置
Event Bus Override
        ↓ 未配置
Category Default Bus
        ↓ 未配置
Parent Category Default Bus
        ↓ 未配置
Project Default Bus
```

最终运行时得到一个确定的 `AudioMixerGroup`。

```csharp
source.outputAudioMixerGroup =
    resolvedBus.OutputGroup;
```

不应该每帧重新遍历 Category 层级。

可以在配置加载或构建阶段完成解析，将最终结果缓存到运行时事件数据中。

这样新增分类不会给高频音效播放带来不必要的层级查找。

# 六、AudioVolumeSettingSO：真正暴露给 UI 的配置

这是你本次提出的需求中最值得重点建设的一层。

声音分类可以很多，但哪些分类应该成为玩家可调节的音量选项，应该由独立的配置资产决定。

```csharp
using UnityEngine;

[CreateAssetMenu(
    menuName = "GameAudio/Volume Setting")]
public sealed class AudioVolumeSettingSO
    : ScriptableObject
{
    [SerializeField]
    private string stableId;

    [SerializeField]
    private string displayName;

    [SerializeField]
    private AudioBusSO[] targetBuses;

    [SerializeField, Range(0f, 1f)]
    private float defaultVolume = 1f;

    [SerializeField]
    private bool visibleInSettings = true;

    [SerializeField]
    private int displayOrder;

    public string StableId => stableId;
    public string DisplayName => displayName;

    public AudioBusSO[] TargetBuses => targetBuses;

    public float DefaultVolume => defaultVolume;
    public bool VisibleInSettings => visibleInSettings;
    public int DisplayOrder => displayOrder;
}
```

这份 SO 就代表设置界面中的一个可控制项目。

需要注意，`StableId` 应由 Editor 创建并维护，不应该由策划随意修改。它主要用于存档身份，不用于播放声音时的字符串查找。

## 6.2 一个滑块可以控制多个 Bus

例如我们希望增加一个名为“战斗音效”的设置项。

它可能同时控制：

```text
VOL_Combat
├── BUS_PlayerCombat
├── BUS_EnemyCombat
└── BUS_Weapon
```

这里可以通过一次逻辑设置，写入多个 Mixer 参数。

但需要注意两个问题：

**不能重复控制相互嵌套的总线。**

如果 PlayerCombat 是 Combat Bus 的子级，同时修改父 Bus 与子 Bus 都为 50%，最终子级声音会受到两次 0.5 增益，得到 25%，而不是预期的 50%。

**不能让多个设置项直接写入同一个参数。**

例如“武器音效”和“战斗音效”如果都直接写入 `User_Weapon`，就会互相覆盖。

推荐优先通过 Mixer 父子结构解决这种多级控制需求。如果确实存在交叉分类，则应通过专门的 Gain Resolver 计算多个逻辑控制项的合成结果，再由唯一写入者设置 Mixer 参数。

V1 不建议开发任意复杂的多对多混音图。

## 10.2 最小核心服务

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class AudioVolumeService
{
    private readonly Dictionary<
        AudioVolumeSettingSO, float> values = new();

    public event Action<
        AudioVolumeSettingSO, float> VolumeChanged;

    public float GetVolume(
        AudioVolumeSettingSO setting)
    {
        return values.TryGetValue(
            setting, out float value)
            ? value
            : setting.DefaultVolume;
    }

    public bool SetVolume(
        AudioVolumeSettingSO setting,
        float value)
    {
        if (setting == null ||
            float.IsNaN(value) ||
            float.IsInfinity(value))
            return false;

        value = Mathf.Clamp01(value);

        float db =
            AudioVolumeUtility.LinearToDb(value);

        var buses = setting.TargetBuses;

        if (buses == null || buses.Length == 0)
            return false;

        // V1 assumes all bindings have been validated.
        // Validate targets before applying changes.
        foreach (var bus in buses)
        {
            if (bus == null ||
                bus.Mixer == null ||
                !bus.Mixer.GetFloat(
                    bus.VolumeParameter, out _))
            {
                return false;
            }
        }

        bool success = true;

        foreach (var bus in buses)
        {
            success &= bus.Mixer.SetFloat(
                bus.VolumeParameter,
                db
            );
        }

        if (!success)
            return false;

        values[setting] = value;

        VolumeChanged?.Invoke(setting, value);

        return true;
    }

    public bool ResetToDefault(
        AudioVolumeSettingSO setting)
    {
        return SetVolume(
            setting,
            setting.DefaultVolume
        );
    }
}
```

这份代码已经展示出核心设计：

UI 使用 VolumeSettingSO，而不是 Mixer 参数字符串。

运行时只需要修改对应 Bus 的增益。正在播放的声音无需重启。

但它仍然只是 V1 设计骨架，多目标写入如果中途失败，可能发生部分参数已经修改的情况。正式版本需要记录旧值、提供尽力回滚和失败诊断，或者通过初始化验证与统一参数提交机制进一步限制失败条件。

[归档缺口：本小节最后一段及引用未收录。]

# 十八、技术设计报告：ADR-AUDIO-SP02

| 决策项 | 推荐方案 |
|---|---|
| 声音逻辑分类 | AudioCategorySO |
| 分类继承 | Parent Category + DefaultBus |
| 实际声音路由 | AudioMixerGroup |
| 总线配置 | AudioBusSO |
| 玩家音量设置 | AudioVolumeSettingSO |
| UI 暴露方式 | VisibleInSettings + Runtime Catalog |
| UI 构建方式 | 通用设置行模板动态实例化 |
| 配置编译 | Editor Baker，生成运行时数据 |
| 音量实时修改 | AudioMixer.SetFloat |
| 正在播放的声音 | 通过总线实时受到影响 |
| 稳定存档身份 | StableId |
| 用户音量持久化 | Settings Repository |
| 音频素材归类 | 可视化批量配置 |
| 动态混音隔离 | User / Scene / Reactive |
| 构建校验 | Audio Configuration Validator |
| 独立验证 | Volume Settings Lab |

# 十九、什么时候应该开发这些功能？

你提出声音分类音量控制通常是在声音内容比较完善之后再做，这个判断总体合理，但需要区分哪些东西可以晚做，哪些基础不能晚做。

| 开发阶段 | 建议完成内容 |
|---|---|
| Audio Kernel 初期 | 每个声音可以正确路由到 AudioMixerGroup |
| AudioEvent 开发期 | 建立 Category 与默认 Bus 引用 |
| 声音内容积累期 | 支持分类管理、批量修改和引用反查 |
| UI 系统开发期 | 建立 VolumeService 和通用设置行 |
| 内容相对成熟期 | 确定最终暴露给玩家的音量分类 |
| 商业化交付前 | Catalog 生成、迁移、校验、完整试听 |

**可以推迟决定玩家最终需要多少个音量滑块，但不要推迟声音的分类与路由基础建设。**

这样在游戏后期，你需要做的是重新组织现有声音，而不是重写整个播放系统。
