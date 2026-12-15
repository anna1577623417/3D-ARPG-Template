# KV 多阈值一维移动混合

本批在 PR #36 的播放速率切片上扩展 ClipPlayback。调用方按 m/s 从小到大提供两个或更多带速度阈值的 Clip。区间内仅相邻两段参与线性混合，越界时使用端点。相同的有序 Clip 集合保留全部采样时钟，包括权重为零的输入。更换样本集合则从头采样。各 Clip 按自身时长循环。

## 验收

实测代码提交 `b83cc41`。使用已有云端工作区和锁定的 Unity 6000.7.0b11。两个新增 PlayMode 用例通过真实 Animator 检查 Marker 的局部高度、跨区间时间连续性、切入 CrossFade 的首帧姿态以及无效配置后的状态保留。三点速度为 −2、0、6 m/s，覆盖两端外推钳制、内部阈值和不等宽区间。

EditMode 与 PlayMode 的 Editor 进程均退出 0。原始用例结果见 [EditMode](EditMode.xml)、[PlayMode](PlayMode.xml) 和 [.NET](Dotnet.trx)。[回归比对](Comparison.txt) 核对上批所有具名用例，[目录检查](Layout.txt) 和 [Editor 日志节选](Editor.txt) 随附。

## 后续任务

1. 将三点移动配置接入正式角色 Prefab，允许通过资源指定速度和 Clip。
2. 将步态接触相位采样扩展到多个移动样本，在不同片长下对齐落脚点。
3. 在出拳完成、取消和回调衔接的 PlayMode 用例中验证恢复三点移动的速度和相位。

本批验证范围是播放器 API 和可测姿态。角色足滑及移动观感待人工验收，LTS 环境待复验。
