# Web 端优化

🌐 WebGL（浏览器给游戏用的画图方式）跑在网页里。**按钮点下去要等资源，画面卡住还可能在等浏览器。** 先从你看见的现象找文章。

## 🧪 正式版性能验收

- [2026-12-06 公网正式版远征全章回与无尽性能验收](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E7%89%88%E8%BF%9C%E5%BE%81%E5%85%A8%E7%AB%A0%E5%9B%9E%E4%B8%8E%E6%97%A0%E5%B0%BD%E6%80%A7%E8%83%BD%E9%AA%8C%E6%94%B6-2026-12-06)

## 🚪 点开面板、画布又大又卡

- 🖼️ 大厅、回营进度条背后的画面在 4K 与超宽屏怎样失真，Windows 怎样复现，如何修复原画压缩、像素网格与画布预算。 [大屏大厅和转场为什么会糊](https://github.com/Yokino337088/RevGame/wiki/%E5%A4%A7%E5%B1%8F%E5%A4%A7%E5%8E%85%E5%92%8C%E8%BD%AC%E5%9C%BA%E4%B8%BA%E4%BB%80%E4%B9%88%E4%BC%9A%E7%B3%8A)

- 查大厅第一次开面板，哪些资源值得先拿，以及网页看着一样大、实际少画一些点能不能快一点。 [让网页版点得快、打得顺](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%A9%E7%BD%91%E9%A1%B5%E7%89%88%E7%82%B9%E5%BE%97%E5%BF%AB%E3%80%81%E6%89%93%E5%BE%97%E9%A1%BA) · [原始网页性能报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96/RevGame_Web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5_2026-11-21.html)
- 浏览器怎么报「现在可以画」，帧间隔和游戏用时各怎么读。 [网页游戏卡顿怎么量](https://github.com/Yokino337088/RevGame/wiki/%E7%BD%91%E9%A1%B5%E6%B8%B8%E6%88%8F%E5%8D%A1%E9%A1%BF%E6%80%8E%E4%B9%88%E9%87%8F)

- 🔬 用框架自带的页内桥和帧时拆分，在真实 WebGL 包里复测。 [网页卡顿怎么自动拆开测](https://github.com/Yokino337088/RevGame/wiki/%E7%BD%91%E9%A1%B5%E5%8D%A1%E9%A1%BF%E6%80%8E%E4%B9%88%E8%87%AA%E5%8A%A8%E6%8B%86%E5%BC%80%E6%B5%8B)

- 🖼️ 普通浏览器怎样选实际画布像素、试降、判断收益和归还清晰度。 [网页怎样给画布分配像素](https://github.com/Yokino337088/RevGame/wiki/%E7%BD%91%E9%A1%B5%E6%80%8E%E6%A0%B7%E7%BB%99%E7%94%BB%E5%B8%83%E5%88%86%E9%85%8D%E5%83%8F%E7%B4%A0)
- 🖥️ 从整屏发糊、单层背景重影和无尽光效跳步查起，看画布预算、取样、烘焙和时钟的逐行代码，再照实测步骤防复发。 [大屏画面清楚，小屏游戏跑得顺](https://github.com/Yokino337088/RevGame/wiki/%E5%A4%A7%E5%B1%8F%E7%94%BB%E9%9D%A2%E6%B8%85%E6%A5%9A%EF%BC%8C%E5%B0%8F%E5%B1%8F%E6%B8%B8%E6%88%8F%E8%B7%91%E5%BE%97%E9%A1%BA)

## 满盘战斗里的几种慢

- **第一枚炸弹才卡**。看首次准备特效的工作怎么挪进读条。 [第一枚炸弹为什么卡一下](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%95%BF%E5%B8%A7%E5%A4%8D%E7%9B%98)
- 🧪 **同一关有时 60 帧、有时 53.9 帧**。看如何固定 81 棋，把画布、画图和飘字（打中后跳出的数字）逐项对照。 [81 棋的控制变量压测](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E6%8E%A7%E5%88%B6%E5%8F%98%E9%87%8F%E5%8E%8B%E6%B5%8B)
- **打中了数字姗姗来迟**。先查为什么排到快半秒，再查队列快了以后，额外的长帧是谁在等。 [飘字等待优化](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E7%AD%89%E5%BE%85%E4%BC%98%E5%8C%96) · [回调内外的长帧复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E9%95%BF%E5%B8%A7%E5%BD%92%E5%9B%A0)

## 远征首领战实包抽测

🎮 **这次从真实网页开进远征第二章第 10 回合，玩家能看到连锁雷暴。** 固定使用 Windows 上的 Edge、Intel Iris Xe，浏览器通过 ANGLE D3D11（把网页绘图指令交给 Windows 显卡的一种方式）出图。Player 报 GLES3，画布实际 1600 × 899，DPR（一个网页像素对应的设备像素数）为 1.5。采样时页面可见且处于前台焦点。

📦 Unity 2022.3.15f1c1，IL2CPP（打包时提前编译 C#），构建 `25deabd942ad4bb38c37179380ca267d`，关闭 Development、显式启用 Automation，构建 0 错误、2 警告。WebGL AB（网页游戏使用的资源包）共 119 包，映射校验无差异。本机 HTTP 网页实际请求了 WebGL 主包、`shared_shaders`、`material_combat` 和 `battle_feedback`。这份 `shared_shaders` 的 SHA-256（核对文件内容的摘要）为 `b2d6bf96510d69774b379514f6e9cdcd8edfece35f581e34b9e6f3d8d892e681`。 [Boss 技能着色器案例](https://github.com/Yokino337088/RevGame/wiki/Boss%E6%8A%80%E8%83%BD%E7%9A%84%E9%80%8F%E6%98%8E%E8%BE%B9%E8%A7%92%E8%83%BD%E5%B0%91%E7%AE%97%E5%A4%9A%E5%B0%91)

第一轮合法落下 4 张牌后，准备增益还未完成。开战请求被正式入口拒绝，随后退回首页清理。复跑用同一包落下 4 张牌，等 `story.state.preparationGranted` 和 `prepareOpen` 都为真后才开战。第一次释放连锁雷暴用实际画面核对第 19 模式的图案。主将回到待机后，打开计时并再次释放同一招。

| 测量窗口 | 实绘帧数 | 平均 FPS | 帧间隔 P95／P99／最大 | 超过 25／50 毫秒 |
| --- | ---: | ---: | ---: | ---: |
| 连锁雷暴短窗，4.0065 秒 | 236 | 58.90 | 17.0／21.3／54.0 毫秒 | 2／1 次 |

P95 和 P99 表示约 95% 和 99% 的帧间隔落在对应耗时以内。最长间隔前的游戏回调（浏览器让游戏更新画面时运行的代码）用了 52.5 毫秒，回调之间的间隙为 1.5 毫秒。回调耗时 P95 为 11.2 毫秒，最长 52.5 毫秒。最长间隔对应的回调在第一笔绘制前就花了 50.9 毫秒。**这组是优化后单包短测，验证实际技能能画出来，并记录了一次较慢回调。** 同机前后差值、整场尾帧与 GPU 有效用时需另测。

✅ 按正式流程退回首页，过场结束，战斗逻辑对象、`PieceFrames` 资源引用、棋格与棋子画面对象计数都归 0。Unity 与 JavaScript 新增异常为 0。 [回《远征 Boss 战》](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81Boss%E6%88%98)

网页用到的棋盘背景办法也适用于其他平台的对应画法。 [《通用 → GPU》](https://github.com/Yokino337088/RevGame/wiki/GPU-%E5%B0%91%E7%94%BB%E7%9C%8B%E4%B8%8D%E5%88%B0%E7%9A%84%E4%B8%9C%E8%A5%BF) · [棋盘遮挡实测](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%A3%8B%E7%9B%98%E9%81%AE%E6%8C%A1%E8%83%8C%E6%99%AFGPU%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5)

[回《平台》](https://github.com/Yokino337088/RevGame/wiki/%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-%E5%B9%B3%E5%8F%B0) · [性能优化导论](https://github.com/Yokino337088/RevGame/wiki/%F0%9F%A7%AD-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AF%BC%E8%AE%BA) · [回《性能优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96)
