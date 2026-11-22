# Web 端优化

🌐 WebGL（浏览器给游戏用的画图方式）跑在网页里。**按钮点下去要等资源，画面卡住还可能在等浏览器。** 先从你看见的现象找文章。

## 🚪 点开面板、画布又大又卡

- 查大厅第一次开面板，哪些资源值得先拿，以及网页看着一样大、实际少画一些点能不能快一点。 [让网页版点得快、打得顺](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%A9%E7%BD%91%E9%A1%B5%E7%89%88%E7%82%B9%E5%BE%97%E5%BF%AB%E3%80%81%E6%89%93%E5%BE%97%E9%A1%BA) · [原始网页性能报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96/RevGame_Web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5_2026-11-21.html)
- 浏览器怎么报「现在可以画」，帧间隔和游戏用时各怎么读。 [网页游戏卡顿怎么量](https://github.com/Yokino337088/RevGame/wiki/%E7%BD%91%E9%A1%B5%E6%B8%B8%E6%88%8F%E5%8D%A1%E9%A1%BF%E6%80%8E%E4%B9%88%E9%87%8F)

- 🔬 用框架自带的页内桥和帧时拆分，在真实 WebGL 包里复测。 [网页卡顿怎么自动拆开测](https://github.com/Yokino337088/RevGame/wiki/%E7%BD%91%E9%A1%B5%E5%8D%A1%E9%A1%BF%E6%80%8E%E4%B9%88%E8%87%AA%E5%8A%A8%E6%8B%86%E5%BC%80%E6%B5%8B)

## 满盘战斗里的几种慢

- **第一枚炸弹才卡**。看首次准备特效的工作怎么挪进读条。 [第一枚炸弹为什么卡一下](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%95%BF%E5%B8%A7%E5%A4%8D%E7%9B%98)
- 🧪 **同一关有时 60 帧、有时 53.9 帧**。看如何固定 81 棋，把画布、画图和飘字（打中后跳出的数字）逐项对照。 [81 棋的控制变量压测](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E6%8E%A7%E5%88%B6%E5%8F%98%E9%87%8F%E5%8E%8B%E6%B5%8B)
- **打中了数字姗姗来迟**。先查为什么排到快半秒，再查队列快了以后，额外的长帧是谁在等。 [飘字等待优化](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E7%AD%89%E5%BE%85%E4%BC%98%E5%8C%96) · [回调内外的长帧复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E9%95%BF%E5%B8%A7%E5%BD%92%E5%9B%A0)

网页用到的棋盘背景办法也适用于其他平台的对应画法。 [《通用 → GPU》](https://github.com/Yokino337088/RevGame/wiki/GPU-%E5%B0%91%E7%94%BB%E7%9C%8B%E4%B8%8D%E5%88%B0%E7%9A%84%E4%B8%9C%E8%A5%BF) · [棋盘遮挡实测](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%A3%8B%E7%9B%98%E9%81%AE%E6%8C%A1%E8%83%8C%E6%99%AFGPU%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5)

[性能压测导论](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AF%BC%E8%AE%BA) · [回《性能优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96)
