# GPU · 少画看不到的东西

🎨 GPU（负责把画面画出来的处理器）要给很多像素（组成画面的小色点）上色。背景、棋盘和几层亮光堆在一起时，屏幕最后只显示混合后的颜色，中间的画法仍会花时间。

## 👀 先问这一笔画出来谁能看到

**被完全盖住的背景可以少算，半透明边和缝里的背景还得画。** RevGame 先标记棋盘真正挡严实的地方，再让对应背景绕开计算。先用同一张画面逐点比较颜色，再比较显卡用时。 [棋盘盖住的背景能少画多少？](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%A3%8B%E7%9B%98%E9%81%AE%E6%8C%A1%E8%83%8C%E6%99%AFGPU%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5)

## 🧱 还可以少传哪些顶点

🎮 用实际敌潮验证位置、颜色和图集坐标的局部提交。对照 CPU 串行与 GPU 插值，并核对同一暂停画面。 [密集战斗怎样只上传变化的顶点](https://github.com/Yokino337088/RevGame/wiki/%E5%AF%86%E9%9B%86%E6%88%98%E6%96%97%E6%80%8E%E6%A0%B7%E5%8F%AA%E4%B8%8A%E4%BC%A0%E5%8F%98%E5%8C%96%E7%9A%84%E9%A1%B6%E7%82%B9)

## 多层效果从哪里查

过度绘制（同一个像素反复画好几次）常见于半透明弹幕、大片光晕或全屏效果。固定镜头和棋局，改一项范围、层数或显示门槛，检查打击和提示仍看得清。画面上少几个效果，并不自动告诉你显卡究竟省了多少。 [战报计分阈值与弹幕 GPU 优化详解](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E6%88%98%E6%8A%A5%E8%AE%A1%E5%88%86%E9%98%88%E5%80%BC%E4%B8%8E%E5%BC%B9%E5%B9%95GPU%E4%BC%98%E5%8C%96%E8%AF%A6%E8%A7%A3_2026-10-30.html)

**查 GPU 用时和查整帧等待是两次读数。** 有些工具在目标包里拿不到显卡计时，要把「未取得」写出来。 [独立 Player 性能监测与 AI 测试](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E7%8B%AC%E7%AB%8BPlayer%E6%80%A7%E8%83%BD%E7%9B%91%E6%B5%8B%E4%B8%8EAI%E6%B5%8B%E8%AF%95.html)

🌊 第四章有两种不同的尝试。一次在游玩时先画一张水流图，三路轮换后保留了当时的直接绘制。后来在制作时提前算好光雾，照样打开完整背景，再量实包。 [提前算沼泽水纹，显卡为什么反而更忙](https://github.com/Yokino337088/RevGame/wiki/%E6%8F%90%E5%89%8D%E7%AE%97%E6%B2%BC%E6%B3%BD%E6%B0%B4%E7%BA%B9%EF%BC%8C%E6%98%BE%E5%8D%A1%E4%B8%BA%E4%BB%80%E4%B9%88%E5%8F%8D%E8%80%8C%E6%9B%B4%E5%BF%99) · [章节背景和棋盘的渲染优化](https://github.com/Yokino337088/RevGame/wiki/%E7%AB%A0%E8%8A%82%E8%83%8C%E6%99%AF%E5%92%8C%E6%A3%8B%E7%9B%98%E7%9A%84%E6%B8%B2%E6%9F%93%E4%BC%98%E5%8C%96)

🖼️ 遇到绘制批次多，还可以固定画面查看贴图、材质和排序怎样打断合批，再检查图集是不是带进了额外内存。 [把小图拼成图集，为什么内存反而变大了](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%8A%E5%B0%8F%E5%9B%BE%E6%8B%BC%E6%88%90%E5%9B%BE%E9%9B%86%EF%BC%8C%E4%B8%BA%E4%BB%80%E4%B9%88%E5%86%85%E5%AD%98%E5%8F%8D%E8%80%8C%E5%8F%98%E5%A4%A7%E4%BA%86)

[回《通用》](https://github.com/Yokino337088/RevGame/wiki/%E9%80%9A%E7%94%A8%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96)

## V · 无尽密集渲染分层采样

进入隔离炎环阵，执行 `性能/无尽渲染造局`，待出生视图交还后执行 `性能/无尽渲染采样`，用 `性能/无尽渲染结果` 读到 done。三条均无参数。24 道三星剑气、12 个环绕盾、480 名受伤敌人和 480 根血条的固定场景里，32×18 采样网格峰值为 22 层剑气。RTX 4060 DX11 重启复测的单批中位数依次为 0.2934、0.0463、0.0192、0.0067 毫秒，组合 0.3615 毫秒。计时只覆盖指定透明批次，不含整帧和动态技能。退出隔离局恢复正常流程。

![无尽压力局](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-v/arena.png)

*Windows Editor，1920×1080，合成后期密度布阵局。观察棋心附近交叠的剑气和两侧敌群。*

[RevGame 1fbbd6de](https://github.com/Yokino337088/RevGame/commit/1fbbd6de) · [Revolution ae827c1](https://github.com/Yokino337088/Revolution/commit/ae827c1)

## R · 剑气外圈按贡献计算

光环权重为零时跳过极角与流动短划线计算。相同负载下剑气中位数由 0.2934 降到 0.2857 毫秒，复测 0.2821 毫秒。固定相位四层组合图 RGB 完全一致，一个像素的 Alpha 相差一级。结果只适用于这次设备与负载。

[RevGame fb7f6141](https://github.com/Yokino337088/RevGame/commit/fb7f6141) · [Revolution c0f9b54](https://github.com/Yokino337088/Revolution/commit/c0f9b54)

## S · 剑气外切几何对照

同一局按 `性能/剑气几何 false`、true、false 做对照。剑气中位数 0.2816、0.2852、0.2826 毫秒。十六边形在 1080p 组合图有 6235 个像素 RGB 改变，18 个像素至少一个通道差值大于三级。恢复四角后逐像素相同。因此正式版本保留四角。

[RevGame 0c8460eb](https://github.com/Yokino337088/RevGame/commit/0c8460eb) · [Revolution 87ad25f](https://github.com/Yokino337088/Revolution/commit/87ad25f)

## U · 敌群图集透明边界实测

用 `性能/敌群裁边 true` 查看每帧安全包围盒保留面积。本机三帧返回 [1,1,1]，原图与候选的敌群中位数均为 0.018944 毫秒，组合图逐点相同。当前资源保留原边界，编辑器工具供换图后复验。

[RevGame a9db689f](https://github.com/Yokino337088/RevGame/commit/a9db689f) · [Revolution 3b04605](https://github.com/Yokino337088/Revolution/commit/3b04605)

## Y · 无尽敌群视口保守裁剪

同一局执行 `性能/敌群视口 false` 和 `性能/敌群视口 true`，分别采样。120 名移到屏外的敌人及血条被安全排除，提交量各从 480 降至 360，组合图四通道逐点相同。两次敌群 GPU 中位数均为 0.014592 毫秒。普通压力局 240 敌推进 100 步，246 次击杀、297 条攻击回执、541 条受击回执，状态指纹 994ca3636dff15fe。

[RevGame ab5a0cad](https://github.com/Yokino337088/RevGame/commit/ab5a0cad) · [Revolution bb29c66](https://github.com/Yokino337088/Revolution/commit/bb29c66)

## T · 剑刃缓存与能量场分层对照

**同一组剑气绘制用时下降约 55%，长相位画面仍有差异，正式场景保留原实现。**

![本次单局压力造景](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-t/arena.png)

*Unity 2022.3.15f1c1，RTX 4060，DX11，1920×1080。24 道三星剑气、12 盾、480 敌和 480 根血条。此图是场景本身，临时变体只在独立目标绘制。*

从隔离布阵局执行 `性能/无尽渲染造局`，等出生接管结束。先执行 `性能/剑气分层 0 1250 0`，轮询 `性能/无尽渲染结果`，确认 done 和有效样本。再执行 `性能/剑气分层 256 1250 0`，取同相位结果。三项参数依次为缓存边长、时钟毫秒和闪光百分数。最后返回大厅再退出隔离 Play。

| 1.25 秒相位 | 剑气 P50 | 剑气 P95 | 组合 P50 | 首次缓存 GPU |
|---|---:|---:|---:|---:|
| 原绘制 | 0.284416 | 0.294656 | 0.356608 | 无 |
| 四向 RGBA8 | 0.127232 | 0.127744 | 0.197888 | 0.020480 |

时间单位均为毫秒。每组预热四轮后取二十四个样本，一批四次重绘再折算单次。组合只包含上图所列四层。另试了 512 至 4096 的双通道预合成，1024 时剑气中位数为 0.1344 毫秒，但有 41793 个像素颜色不同。2048 时用时已升到 0.3681 毫秒。

四向方案在 1.25 秒仅 404 个像素颜色不同，最大差三级。50% 闪光时取 1233、1250、1267 毫秒三个相邻相位，都维持约 0.126 毫秒。把时钟直接设到 3600000 毫秒，出现 117970 个不同颜色像素，最大差十一级。这是着色器相位对照，不代表持续运行一小时。对比[参考图](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-t/reference.png)与[四向图](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-t/packed.png)。正式路径另跑一百个固定步，战斗指纹仍为 994ca3636dff15fe。

[RevGame 06784a92](https://github.com/Yokino337088/RevGame/commit/06784a92) · [Revolution bf3feea](https://github.com/Yokino337088/Revolution/commit/bf3feea)

## T2 · 逐刃独立方向与长相位验收

**Windows DX11 正式启用逐刃独立采样。** 原来把四个方向共用一次旋转坐标的实验仍保留为 256 对照。它能省掉大约 55% 的剑气时间，但在大角度下，各方向的浮点舍入不同，旧图会逐渐偏离。现在保留原先每片剑刃和近远拖尾的独立角度，先把原贴图的透明度绘到一张 256×256 的线性 R8 纹理，单位圆内直接钳制采样。适用条件和释放见 [PrepareBladeMask](https://github.com/Yokino337088/RevGame/blob/deade456/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.Feel.cs#L652)。

![本次实际压力局](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-t2/arena.png)

*Windows Unity 2022.3.15f1c1，RTX 4060，DX11，1920×1080。沿用 24 名三星剑士、12 盾、480 敌和 480 根血条。峰值 22 层为圆形覆盖估计。*

按上面的 V 造局。执行 `性能/剑气分层 0 3600000 0`，读完 `性能/无尽渲染结果` 后执行 `性能/剑气分层 262 3600000 0`。第二条采样用场地当前材质，必须确认 productionR8 为真。第二个参数是着色器相位毫秒，第三个是闪光百分数。用 [同相位原图](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-t2/reference.png) 和 [实际路径图](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/assets/endless-gpu-t2/actual.png) 逐通道核对。

十一组相位和闪光条件各取二十四个有效样本。剑气各组 P50 的中位数从 0.283392 降到 0.271872 毫秒，四层组合从 0.350208 降到 0.338688 毫秒。十组首次四通道完全相同，两小时满闪组首次极少量像素相差一级，交换先后顺序后相同，原图自比也有同样波动。长相位由指定时钟采样，不代表实际连续运行两小时。另跑种子 1101 的一百个固定步，击杀 246，攻击和受击回执 297、541，指纹 994ca3636dff15fe。

[RevGame deade456](https://github.com/Yokino337088/RevGame/commit/deade456) · [Revolution bf4fd6d](https://github.com/Yokino337088/Revolution/commit/bf4fd6d)

- [无尽与远征交火时显卡在画什么](https://github.com/Yokino337088/RevGame/wiki/无尽与远征交火时显卡在画什么)

- [为什么两支相同的箭有时不能一起画](https://github.com/Yokino337088/RevGame/wiki/为什么两支相同的箭有时不能一起画)

- [齐射时怎样把箭身轮廓和拖尾一起测](https://github.com/Yokino337088/RevGame/wiki/齐射时怎样把箭身轮廓和拖尾一起测)

- [伤害数字和四层描边能否一起画](https://github.com/Yokino337088/RevGame/wiki/伤害数字和四层描边能否一起画)

- [箭在飞，哪些数据可以复用](https://github.com/Yokino337088/RevGame/wiki/箭在飞，哪些数据可以复用)

- [伤害数字提前画好能省多少时间](https://github.com/Yokino337088/RevGame/wiki/伤害数字提前画好能省多少时间)
