# Windows 正式游戏包怎么测

🎮 Player（打包后能直接运行的游戏）适合回答「玩家用自己的电脑打开这版会卡吗？」**报告里先写清哪份包、哪种显卡、窗口多大，再比较两轮帧间隔。**

## 六章实测应该怎么看

以 PC 上的 IL2CPP（打包时先把 C# 转成平台可以运行的代码）测试包为例，先看每一章开场、长打时有多少棋子、攻击了几次。人少了自然轻松些，负载一样才有资格比。表里拿不到的显卡时间就读成「没量到」。 [IL2CPP 六章战斗性能压测报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E7%9C%9F%E6%9C%BA%E5%AE%9E%E6%B5%8B/IL2CPP%E5%85%AD%E7%AB%A0%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E5%8E%8B%E6%B5%8B%E6%8A%A5%E5%91%8A_2026-10-31.html)

🧪 **人数也要读到采样结束。** 10 月 31 日的 Windows 非开发独立包（Build `57f0ced867104716abece96448cf63a8`）使用 i7-12700H、Iris Xe、D3D11、1920 × 1080 窗口和默认垂直同步。每章预热 5 秒、采 30 秒，面板隐藏。以第四章为例，两段都采完并回到了大厅，实际棋数告诉我们各自能拿来比较什么。 [六章逐窗成绩和输入](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E7%9C%9F%E6%9C%BA%E5%AE%9E%E6%B5%8B/IL2CPP%E5%85%AD%E7%AB%A0%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E5%8E%8B%E6%B5%8B%E6%8A%A5%E5%91%8A_2026-10-31.html)

| 第四章的测试输入 | 开始 → 结束 | 平均 FPS | 整帧 P95／P99／最长 ms | 超过 33.33 ms | 样本用途 |
| --- | --- | ---: | --- | ---: | --- |
| 满盘重弩 | 81 → 81 | 59.87 | 18.23／21.99／29.78 | 0 次 | 固定满盘负载 |
| 混合阵容，战中增援 | 48 → 50 | 59.93 | 17.71／20.44／26.70 | 0 次 | 记录动态战况，固定 48 棋需重测 |

![Windows 独立包第四章混合棋阵实际人数](https://raw.githubusercontent.com/Yokino337088/RevGame/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E7%9C%9F%E6%9C%BA%E5%AE%9E%E6%B5%8B/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E5%8E%8B%E6%B5%8B_%E7%B4%A0%E6%9D%90/02_48%E6%A3%8B%E8%B4%9F%E8%BD%BD%E6%BC%82%E7%A7%BB%E7%8E%B0%E5%9C%BA.jpg)

*原报告的第四章取证画面。开场双方各 24 枚，记录增援后我方 26 枚、敌方 24 枚。六章的 48 棋组都发生了人数变化。重做前后对照时还要固定棋种和同步设置。*

## 🔁 还有哪份实验可以照着做

另一份是真实 AB（把图、音效等装在一起的游戏资源包）的 Mono（运行时再翻译 C# 中间代码的一种方式）独立包验证。它展示怎么接性能面板、保存每轮证据、让自动化（让程序照步骤重复测试）判断进场与退场是否成功。按同一组条件跑前后两版，不直接拿两个打包方式的数字当作改动前后。 [独立 Player 性能面板与自动化验收](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/2026%E5%B9%B410%E6%9C%8831%E6%97%A5%E7%8B%AC%E7%AB%8BPlayer%E8%87%AA%E5%8A%A8%E5%8C%96/%E7%8B%AC%E7%AB%8BPlayer%E6%80%A7%E8%83%BD%E9%9D%A2%E6%9D%BF%E4%B8%8E%E8%87%AA%E5%8A%A8%E5%8C%96%E9%AA%8C%E6%94%B6_2026-10-31.html) · [独立 Player 性能监测与 AI 测试](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E7%8B%AC%E7%AB%8BPlayer%E6%80%A7%E8%83%BD%E7%9B%91%E6%B5%8B%E4%B8%8EAI%E6%B5%8B%E8%AF%95.html)

打包参数之外，还需记绘制尺寸、图形接口（游戏和显卡沟通的方式）和同步设置（画面要不要等屏幕刷新）。遇到游戏已经算完、画面还没送到屏幕的情况，再看显示提交（把做好的画面交给系统）的等待。 [Windows 显示提交说明](https://learn.microsoft.com/en-us/windows/win32/direct3ddxgi/dxgi-flip-model)

[回《Windows 优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-Windows%E4%BC%98%E5%8C%96)
