# web端优化

先在实际浏览器和 WebGL 包里跑。记录浏览器、图形后端、真实画布尺寸、资源包版本和采样时间。切场、开战和持续交火是不同的采样窗口。遇到“同一个包这次顺、上次卡”，也把跑慢的轮次留下。

## 优化与两分钟复测

- 🔎 拆开超过 25 毫秒的间隔，判断是队列做得久，还是已经申请下一帧后还在等。复用同批飘字的占用范围，轻量验收三轮接近 60 帧，其中两轮最慢飘字压进了约 184 毫秒。 [WebGL 第 4 章 81 棋飘字长帧归因](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E9%95%BF%E5%B8%A7%E5%BD%92%E5%9B%A0)

- 大厅入口预热、网页战斗帧率与真实画布设置。 [Web 端性能优化实践](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-Web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5) · [网页性能实践报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96/RevGame_Web%E7%AB%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5_2026-11-21.html)
- 用真实 WebGL 包抓首次炸弹为何慢，把着色程序准备放到读条里。 [WebGL 第 4 章 81 棋长帧复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%95%BF%E5%B8%A7%E5%A4%8D%E7%9B%98)
- 固定第 4 章、81 棋、同一画布和攻击量，逐项对照画布、绘制、飘字分帧和字形预热。 [WebGL 第 4 章 81 棋控制变量压测](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E6%8E%A7%E5%88%B6%E5%8F%98%E9%87%8F%E5%8E%8B%E6%B5%8B)
- 满盘交火时怎样缩短命中到飘字启动的等待，逐轮对照帧率和尾部停顿。 [WebGL 第 4 章 81 棋飘字等待优化](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E7%AD%89%E5%BE%85%E4%BC%98%E5%8C%96)
- 网页实际绘制和另一种验证方法。用同一个 Player 切换棋盘遮挡，观察画面、GPU 和帧间隔。 [棋盘遮挡背景 GPU 优化实践](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%A3%8B%E7%9B%98%E9%81%AE%E6%8C%A1%E8%83%8C%E6%99%AFGPU%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5)

## 首包、设备和浏览器准备

- 第一次跑 WebGL 或怀疑资源包、脚本和原生插件有问题，先核对交付路径。 [《构建》WebGL 出包与发布](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · [WebGL 原生插件与 P/Invoke 复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke)
- 浏览器什么时候给画画机会，以及怎样在一帧里追到主线程活动。 [浏览器动画帧规范](https://html.spec.whatwg.org/multipage/imagebitmap-and-animations.html#animation-frames) · [Chrome DevTools 性能时间线](https://developer.chrome.com/docs/devtools/performance/reference/)

[性能压测导论](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AF%BC%E8%AE%BA) · [《性能优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96) · [《攻坚》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A)
