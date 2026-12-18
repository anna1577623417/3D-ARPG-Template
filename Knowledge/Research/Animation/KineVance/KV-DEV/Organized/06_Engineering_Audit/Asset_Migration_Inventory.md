# 哪些资源必须原样复现

SOURCE · bc39889。使用 Git 对象逐项核对，不能只看 Assets 当前目录。实验检出的 12 个 Robot 文件带 skip-worktree，主线 Git 对象仍包含它们。[GUID 与引用行](Guid_Consumers.csv) 统计可读文本的引用出现次数，包括嵌套 Prefab。0 次不代表可删，脚本字符串、子资源 fileID、动态装载和二进制引用另查 [类型消费者](Type_Consumers.csv)。本轮迁移数量为零。

|入口|读取关系与风险|迁移前后必须比对|
|---|---|---|
|SC_AnimationLab.unity 155–157|引用 PF_RobotExpressive、SO_Punch、SO_QuickJab。两份 SO 均指向脚本 12edc52490a408fa9960640bad625605|保留场景和 GUID，检查丢脚本与空字段，预览结束后场景无改动|
|SO_Punch 和 SO_QuickJab|共用 c5db79dfe93337168a2ad9d9a5f80569 的子资源 −4423720484003256081。前者约 0.8333334 s、全长等速、punch 在动作一半，后者 0.35 s、10%–65%、1→2、jab 同在动作一半|两者逻辑秒约 0.416667 与 0.175，源归一化分别 .5 与 79/240。旧 Marker 身份、端点顺序与接招不变|
|PF_RobotExpressive / GaitSample|三个 fileID 和四点见[素材表](../08_Construction_Plan/Golden_Locomotion_Asset_Set.md)。Idle 在旧数据也构造周期|三速及区间插值、起始/跨圈支撑、无 delta 调用者、全身和遮罩恢复分别比。任何接触冲突列为人工选择|
|独立检查器、ClipPreviewSession、PF_KineVancePreviewRig|预览和运行有不同宿主。图释放和预览骨架映射单独检查|重复开关、拖动不派发、域重载后无悬空对象。对 Inspector 序列化路径做同名检查|
|SuperheroMale 及四材质变体|仓库存在的其他模型，不能推出新实验应默认使用它们|不动源 FBX、导入器、材质与挂点。Starter 为授权环境中的目标演示角色|
|私有 Starter / K125 / GASP|动画索引与研究报告不能替代资源授权。Starter 的目标骨与 Robot 不同|独立导入清单、Avatar、尺度、脚底、右手槽位、头颈随移动与逐骨遮罩。缺输入填 Blocked|

建议先做只读解析，按 GUID + fileID + 有效域 + Rig + 数据版本分组。生成旧值、候选值、拒绝理由三列预览，遇同一来源的不同人工标记保留两个候选。只有用户另批后，才允许选一份副本迁移。运行两遍第二次应无差异，原有 .meta 与场景引用均不应漂移。失败按此次修改清单还原副本，保留失败报告。禁止对主工作树批量重导、清理或自动迁移。
