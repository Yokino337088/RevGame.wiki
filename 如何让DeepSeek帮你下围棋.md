⚫ 你说「帮我吃掉左下角那颗黑棋」，DeepSeek 只交了一个数字。**RevGame 怎样把这个数字变成白棋落下、黑棋被提走、对面也看到同一步？**

拿一张纸、一支笔就能跟完全程。不用先学编程，也不用先买 API 额度。整套课从一局三颗棋的练习讲起，带你读懂游戏怎样请模型做选择，再用真实对局记录检查它到底有没有照着下。

## 🧭 总论

[如何让DeepSeek帮你下围棋总论](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B%E6%80%BB%E8%AE%BA)　从十封网络成功的回信里找出六张废卷。先弄清楚谁出题、谁选择、谁真正动手。

## 🧩 分论

**[01. 让它陪我下还是替我下](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B01-%E8%AE%A9%E5%AE%83%E9%99%AA%E6%88%91%E4%B8%8B%E8%BF%98%E6%98%AF%E6%9B%BF%E6%88%91%E4%B8%8B)**　沿着「Agent设置」找到密钥和模型。分清人机白方、联机托管、落子建议与自动分析，学会停止和清除。

**[02. 把九路棋盘变成一道选择题](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B02-%E6%8A%8A%E4%B9%9D%E8%B7%AF%E6%A3%8B%E7%9B%98%E5%8F%98%E6%88%90%E4%B8%80%E9%81%93%E9%80%89%E6%8B%A9%E9%A2%98)**　拿纸摆三颗棋，算出白棋吃角为什么选七号。再换到人机局，看本地搜索怎样把名单缩到最多三项。

**[03. 把这道题寄给DeepSeek](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B03-%E6%8A%8A%E8%BF%99%E9%81%93%E9%A2%98%E5%AF%84%E7%BB%99DeepSeek)**　从一句 JSON 读起，拆开系统消息、工具参数和授权头，跟到 Unity 发出请求的那一行。

**[04. 回信到了先别急着落子](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B04-%E5%9B%9E%E4%BF%A1%E5%88%B0%E4%BA%86%E5%85%88%E5%88%AB%E6%80%A5%E7%9D%80%E8%90%BD%E5%AD%90)**　棋钟剩十秒，助手为什么只等八秒？试四张坏答卷，再看过期取消、失败冷却和本地补救。

**[05. 从一个数字到两块屏幕上的棋](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B05-%E4%BB%8E%E4%B8%80%E4%B8%AA%E6%95%B0%E5%AD%97%E5%88%B0%E4%B8%A4%E5%9D%97%E5%B1%8F%E5%B9%95%E4%B8%8A%E7%9A%84%E6%A3%8B)**　先看白棋亮格，再跟着游戏检查规则、发出棋谱、确认同步，找出真正改变棋局的那一行。

## 🧪 总结

[如何让DeepSeek帮你下围棋总结](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B%E6%80%BB%E7%BB%93)　用双端实战的逐手表和不花额度的固定题交叉核对。最后给背包小助手设计同样的选择与执行流程。

## 🪜 从你的问题出发

- 🎮 想马上找按钮，先读第一篇。想弄懂我们说的「气」，从第二篇开头摆一次棋。
- 💻 已经会写程序，想对照请求和回包，连读第三、四篇。代码框里双斜线后面的数字对应原文件行号，点上方蓝色链接可以看上下文。
- 🔎 明明收到了成功回复，棋盘却没动，先去第五篇找提交点，再到总结查实际棋谱。

📌 按 [RevGame 8f6d012 的 PVP 源码](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp) 讲解。纸上推演、接口示例与历史验收各自标注。真正启用云端会使用你自己的 DeepSeek API 额度。

[← 技术实战](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%98)　·　[回到 Wiki 首页](https://github.com/Yokino337088/RevGame/wiki)　·　[Bug修复记录 →](https://github.com/Yokino337088/RevGame/wiki/Bug%E4%BF%AE%E5%A4%8D%E8%AE%B0%E5%BD%95)
