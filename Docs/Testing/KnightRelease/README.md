# K103 · 骑士剑与蓄力攻击 01 释放

[前跑](KV-ForwardRun-Knight-ChargedRelease01.mp4) · [后跑](KV-BackwardRun-Knight-ChargedRelease01.mp4) · [跳跃](KV-Jump-Knight-ChargedRelease01.mp4) · [前跑手部近景](detail.png)

基于 #45，在 Unity 6000.7.0b11 验证代码 51c7d7f5b402d17738039531a0cc8851e4eb61cb。三排分别为移动、K103 单独播放、MASK-02 混合。橙色代表动作区域，蓝色代表移动区域，按蒙皮主骨骼分区。头颈局部动画保留移动，仍继承胸部世界旋转。先侧面常速，再斜前方半速。视频使用 Unity PlayMode 逐帧采集的 Starter 蒙皮和道具网格，离线着色，贴图取三角形中心色。没有游戏镜头或根位移验收。

本轮默认仅针对 Humanoid 编辑器道具演示。K103 取主手 charged_attack_01_release，保留 K125 旧测试。生成本地 PF_KnightPreview 后，显式指定其他预制体优先，未生成时默认水晶。MountRelease 在 K103 首帧一次性拟合右手四指，随后槽位固定于手骨。未添加 Look 层、碰撞、手指 IK 或 MOVE。近景按道具局部方向裁切，局部手指重叠仍可见。按用户决定保持该版本，后续换角色再评估。复跑旧 MASK 视频导出请使用 #45 的输入目录，不含骑士剑预制体，旧渲染器只认识水晶拓扑。

## 验证

[编辑器摘录](Editor.txt) · [PlayMode 59/59](PlayMode.xml) · [EditMode 32/32](EditMode.xml) · [.NET 20/20](Dotnet.trx) · [回归](Regression.txt) · [目录](Layout.txt)

预制体生成、PlayMode、EditMode 均退出 0。.NET 首次因测试器本地套接字受限中止，开放本地通信后使用已编译程序集重跑。与 #45 比较新增 3 条用例，无丢失用例。每组 72 帧，断言局部腿部旋转与移动、满权重上臂与前臂旋转与 K103 相符，误差均小于 0.1°。槽位相对手部平移误差小于 0.0001 Unity 单位、旋转误差小于 0.1°。没有逐三角形碰撞断言。沿用云端缓存，未做干净机复现、实机或打包。

## 私有输入与复现

[Gravy Assets](https://gravyassets.itch.io/low-poly-sword-pack) 的 LowPoly_Sword_Pack_v1.zip，SHA-256 为 bc78cc27cbce87620fa119e0f0417e4e2691aaebd019f4b8e0792e9ca5365375。包内 LICENSE.txt 允许项目、影片与修改，禁止单独再分发原版或修改后的模型与贴图。只提交脚本、校验值与演示结果。

1. 按[三排实验](../ThreeViewBlends/README.md)准备本地 Armature 和移动输入，另放同一授权动画包 K103 FBX 与原 meta（GUID d4fcc6da733f1b3458da71ac40af1f46），从作者包放入 [FBX 和 PNG](Inputs.sha256)。全部留在忽略目录 Assets/KvLocalHumanoid。对 Armature 与骑士剑 FBX 启用 Read/Write。
2. Unity 菜单 Tools/ARPG/Build local Knight preview 生成材质和嵌套预制体，不覆盖已有预制体。临时 Assets/csc.rsp 两行分别为 -define:KV_HUMANOID_PREVIEW 和 -define:KV_KNIGHT_PREVIEW。环境变量 KV_KNIGHT_CAPTURE 指向空目录，执行完整 PlayMode 和 EditMode。确认 KnightPreview 三项出现。结束移走临时响应文件与 meta。
3. 在私有渲染目录解压 [Renderer.zip](Renderer.zip)，放入 T_Longsword_Knight.png，沿用上批 Python、Pillow、NumPy、Noto CJK、FFmpeg。执行下列命令。不要上传逐帧模型和 UV。

```bash
g++ -O3 -shared -fPIC render.cpp -o render.so
OPENBLAS_NUM_THREADS=1 python detail.py "$KV_KNIGHT_CAPTURE"
OPENBLAS_NUM_THREADS=1 python render.py "$KV_KNIGHT_CAPTURE" movies
```
