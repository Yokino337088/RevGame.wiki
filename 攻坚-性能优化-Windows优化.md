# Windows 优化

🖥️ **先想清楚你要看玩家拿到的游戏，还是你要在开发工具里找原因。** 同一台电脑，两种跑法都会给你数字，回答的问题各有侧重。

- **玩家拿到的正式游戏包**。看帧率、长帧（两张画面隔得比平常久）和真实资源包。 [正式游戏包怎么测](https://github.com/Yokino337088/RevGame/wiki/Windows%E6%AD%A3%E5%BC%8F%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E6%B5%8B)
- 🔎 **Unity 编辑器里的排查**。适合快速重现、看哪段代码或哪批绘制拖慢，再回到正式包验证。 [编辑器里怎么查卡顿](https://github.com/Yokino337088/RevGame/wiki/Windows%E7%BC%96%E8%BE%91%E5%99%A8%E9%87%8C%E6%80%8E%E4%B9%88%E6%9F%A5%E5%8D%A1%E9%A1%BF)

- 🎮 **机器装了两张显卡时**，用适配器编号确认这一局使用核显还是独显。 [Windows 怎样识别实际使用的核显和独显](https://github.com/Yokino337088/RevGame/wiki/Windows%E6%80%8E%E6%A0%B7%E8%AF%86%E5%88%AB%E5%AE%9E%E9%99%85%E4%BD%BF%E7%94%A8%E7%9A%84%E6%A0%B8%E6%98%BE%E5%92%8C%E7%8B%AC%E6%98%BE)

- 🧵 **想看 Windows DX11 中密集敌潮的 CPU 顶点准备。** 同条件对照量了局部提交，也量了真实对局的整帧，用来判断收益能传到哪里。 [无尽 Jobs + Burst 实测](https://github.com/Yokino337088/RevGame/wiki/%E6%97%A0%E5%B0%BD%E6%95%8C%E6%BD%AE%E6%80%8E%E6%A0%B7%E7%94%A8Jobs%E5%92%8CBurst%E5%B9%B6%E8%A1%8C%E5%87%86%E5%A4%87%E9%A1%B6%E7%82%B9#-快了多少为什么帧时间差别很小)

[回《平台》](https://github.com/Yokino337088/RevGame/wiki/%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-%E5%B9%B3%E5%8F%B0) · [性能优化导论](https://github.com/Yokino337088/RevGame/wiki/%F0%9F%A7%AD-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AF%BC%E8%AE%BA) · [回《性能优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96)
