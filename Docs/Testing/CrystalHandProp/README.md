# Starter Armature 临时右手道具

[前跑、挥击与混合三排预览](KV-CrystalWand-UpperBodyStrike-ThreeViews.mp4) · [第 28 帧](KV-CrystalWand-UpperBodyStrike-ThreeViews.png) · [文件校验](SHA256SUMS)

基于 PR #43 的 517bb25，实测提交 4d67c59d0736bb4f69ae937554baa9929be56d7e。水晶杖由项目代码生成，不需要付费或下载外部道具。角色和动作沿用[人形实验的本地输入及许可范围](../HumanoidStride/README.md)。动画仍由 KV 控制。没有改写源模型、动画、AvatarMask、正式角色 Prefab 或生产播放器。

## 挂点与未来替换

[PreviewHandProp](../../../Assets/Arpg/Sandbox/AnimationLab/PreviewHandProp.cs) 放在 Starter 模型实例的 Animator 节点上。进入 Play 时创建 PreviewRightHand，测试中可立即调用 Mount。要求有效 Humanoid、右手和食指与小指近端骨、均匀缩放。根据指根位置估算手掌中心与朝向，按 humanScale 调整显示大小。在当前 Starter 上实测长度 0.8083 米。指根位置仅在挂载时读取。挂点随右手骨变换，没有逐帧写入角色姿态。

- Visual Prefab 留空时自动生成水晶杖。可提供以手部连接点为原点的纯外观 Prefab，在挂载前配置 Offset、Rotation、Size。Replace(prefab) 复用挂点，Replace(null) 恢复默认外观。停用组件隐藏挂点，销毁组件释放挂点及它创建的网格与材质。
- 未来装备选择负责提供外观与姿态配置，挂点只负责显示。动作层继续输出骨骼姿态。先保留沙盒边界，正式模块不可反向依赖 Sandbox。尚无装备状态机、独立道具动画、左右手切换、手指 IK、碰撞或伤害逻辑。
- 仅验收了当前 Starter、默认水晶和同模型替换。其他骨架、手指闭合与穿模需人工检查。使用内置 Unlit/Color，视频为 PlayMode 真实变形网格离线着色，光晕为视频效果，未验收其他渲染管线。

## 实测

Unity 6000.7.0b11。新增 PreviewProp_FollowsHandAndLeavesPoseUnchanged 用例，复用前跑、全身挥击和混合三个独立实例。72 帧 × 3，检查右手父节点、外观替换、禁用与恢复、位置误差小于 0.0001 米和角度误差小于 0.1°。原有分层断言继续执行。另与上一批未挂道具时的[三排输出](../ThreeViewBlends/README.md)逐点比对，每帧 29,936 个角色顶点的最大位置差为 0，所有道具顶点的局部 Y 均在 0 以上。[逐排输出](MeshAudit.txt)

[PlayMode](PlayMode.xml) 53/53 · [EditMode](EditMode.xml) 32/32 · [.NET](Dotnet.trx) 20/20 · [编译日志节选](Editor.txt) · [回归比对](Regression.txt) · [目录检查](Layout.txt)。脚本编译、测试及检查均退出 0。定向测试不另计入总数。未做新检出、LTS、真机和平台构建。

## 复现

按[三排实验](../ThreeViewBlends/README.md)准备本地数据与临时编译符号。在运行 PlayMode 前另设 KV_PROP_VIEWS 指向空目录，保留 KV_THREE_VIEWS 作为无道具组。检查 XML 中的 PreviewProp 用例。渲染脚本仅适用于此版模型和道具。

```bash
unzip Docs/Testing/CrystalHandProp/CrystalPreviewRenderer.zip -d "$KV_PROP_VIEWS"
cd "$KV_PROP_VIEWS"
g++ -O3 -shared -fPIC render.cpp -o render.so
python3 check.py "$KV_THREE_VIEWS" "$KV_PROP_VIEWS"
OPENBLAS_NUM_THREADS=1 python3 render.py . movie
```

前 2.4 秒侧面正常播放，后 4.8 秒斜前方半速。1080×1920，30 fps。依赖与上批一致，完成后移出临时输入及响应文件。
