# ACTION-05 · 角色动作终态入口

[KV 与 Animancer 8.0.0、研究书的逐项盘点](KineVanceCapabilityAudit.md)

Unity 生成的角色变体为 Assets/Arpg/Content/Characters/RobotExpressive/PF_RobotExpressive.prefab。角色侧取得其 CharacterActionPlayer，以 StartClip 开始并持有动作 ID，由玩法时钟调用 Advance 或 Cancel。订阅 Marker 与 Finished 可观察末端标记和唯一终态。单入口串行运行一个动作，回调可开始新动作；移动恢复、主动替换以及动作资产配置留在后续切片。已有低层绑定继续为原有调用方提供同步结果。

实测源码 0b9c43814191d85cd1fcdbc7437671a6556ca55f。Unity 6000.7.0b11 复用本地导入缓存，全量 EditMode 31/31、PlayMode 32/32，退出码均为 0，无跳过；.NET 20/20、退出 0；目录治理 113 个文件、0 项违规。新增测试实例化正式角色 Prefab，末端 Marker 后完成回调立即启动第二拳，图保持有效，迟到的旧推进被拒，角色停用随后销毁仅收到第二拳的一次取消。场景视觉与大量角色性能仍待验证。

生成 Prefab 的一次性编辑器脚本首轮因默认程序集无法直接引用集成程序集而编译失败，改用类型查找后生成成功；临时脚本已移出工程。[实际错误](PrefabSetup.txt) · [编辑器日志节选](Editor.txt) · [EditMode](EditMode.xml) · [PlayMode](PlayMode.xml) · [.NET TRX](Dotnet.trx) · [基线比对](Comparison.txt) · [目录治理](Layout.txt)
