🎮 **远征打到 Boss（关底头目）回合，玩家得看清哪里会被打、棋子掉了多少血。** 区域技能同时覆盖多格，要更新规则和画面。这里记录实战中哪些工作可以省，以及怎样确认危险提示、结算与退场都照常。

普通回合的满盘对射、能量炸弹压测和 Boss 正式回合有不同的技能节奏。复测时记清章节、回合、技能和硬件条件，才能找到该查的数据。 [Boss 和帮手怎样参与同一局](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%9704-Boss%E5%92%8C%E5%B8%AE%E6%89%8B%E6%80%8E%E6%A0%B7%E5%8F%82%E4%B8%8E%E5%90%8C%E4%B8%80%E5%B1%80) · [远征棋格和弹道怎样按变化刷新](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81%E6%A3%8B%E6%A0%BC%E5%92%8C%E5%BC%B9%E9%81%93%E6%80%8E%E6%A0%B7%E6%8C%89%E5%8F%98%E5%8C%96%E5%88%B7%E6%96%B0)

## 从技能现象找文章

- 🧠 **冻住、灼烧、领域消失，棋盘什么时候要重算？** [Boss 放出持续技能后棋盘怎么算](https://github.com/Yokino337088/RevGame/wiki/Boss%E6%94%BE%E5%87%BA%E6%8C%81%E7%BB%AD%E6%8A%80%E8%83%BD%E5%90%8E%E6%A3%8B%E7%9B%98%E6%80%8E%E4%B9%88%E7%AE%97)
- ✨ **地面一片危险格都要亮，哪些绘图准备能一起做？** [Boss 的危险格怎样一起亮起来](https://github.com/Yokino337088/RevGame/wiki/Boss%E7%9A%84%E5%8D%B1%E9%99%A9%E6%A0%BC%E6%80%8E%E6%A0%B7%E4%B8%80%E8%B5%B7%E4%BA%AE%E8%B5%B7%E6%9D%A5)
- 🧵 **普通远征和 Boss 的危险格怎样少算，Android 和 WebGL 各用哪条路？** 本篇附 Jobs 与 Burst 的选择方法和同负载数据。 [远征和 Boss 危险格怎样少算一遍](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81%E5%92%8CBoss%E5%8D%B1%E9%99%A9%E6%A0%BC%E6%80%8E%E6%A0%B7%E5%B0%91%E7%AE%97%E4%B8%80%E9%81%8D)
- 🎨 **透明的技能边角还在算什么？** [Boss 技能的透明边角能少算多少](https://github.com/Yokino337088/RevGame/wiki/Boss%E6%8A%80%E8%83%BD%E7%9A%84%E9%80%8F%E6%98%8E%E8%BE%B9%E8%A7%92%E8%83%BD%E5%B0%91%E7%AE%97%E5%A4%9A%E5%B0%91)

## 同一回合换设备怎样看

**技能的预警、命中和固定步在各设备上用同一套规则。** 游戏的现有设备策略另外负责出图。Windows 先确认实际用的是核显还是独显。安卓按屏幕刷新率请求帧率，按热状态和连续交火表现调整画面预算。普通浏览器可以对照改变实际画布像素量，试调没有改善时恢复原画质。Windows 或安卓高档的敌潮插值是无尽外围敌人使用的方案，远征本次的格面与技能规则没有借这个方案计算。 [设备预算怎样分工](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%87%E6%80%BB%E8%AE%BA) · [设备代码](https://github.com/Yokino337088/RevGame/blob/6b22f9d32ea3de92e95bd7ab7d6ef9af2745e53e/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBattleDeviceSettings.cs)

| 设备 | 连续打 Boss 时重点记录的证据 |
| --- | --- |
| 🖥️ Windows 核显、独显 | 每台机器单独固定窗口、显示刷新、同步和图形接口，先查真资源包，再读慢帧、GPU 有效样本和游戏提交后的等待。编辑器的诊断数据另列。 [Windows 优化](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-Windows%E4%BC%98%E5%8C%96) |
| 📱 安卓低档、高档 | 同一实际安装包在各目标机分别量冷开、首次危险区和热起来后的连续交火。记录实际帧率、热等级、出图档与退场内存。 [安卓优化](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-%E5%AE%89%E5%8D%93%E4%BC%98%E5%8C%96) |
| 🌐 普通浏览器 | 明确浏览器是否用实际硬件绘图。固定画布实际像素与真实负载，分别量首次技能和连续交火。看到长帧时先拆游戏实际工作与下一回调等待。 [Web 端优化](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-web%E7%AB%AF%E4%BC%98%E5%8C%96) |

✅ **本次已在这台 Windows 核显机器上跑过真实资源包。** 六章整轮通过 59 招，剩余 1 招修正隔离靶场后单独过关。CPU 局部对照与线程分配来自这台电脑的引擎外规则。安卓目标资源包已通过构建与映射核对，USB 设备列表为空。真实 Edge 已验证第二章第 10 回合连锁雷暴、帧时采样与清理。Windows 独立包、高档设备、安卓热态和浏览器长战的同负载前后对照仍待补齐。 [Web 实包短窗](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-web%E7%AB%AF%E4%BC%98%E5%8C%96#%E8%BF%9C%E5%BE%81%E9%A6%96%E9%A2%86%E6%88%98%E5%AE%9E%E5%8C%85%E6%8A%BD%E6%B5%8B) [Windows 的实战回执](https://github.com/Yokino337088/RevGame/wiki/Boss%E7%9A%84%E5%8D%B1%E9%99%A9%E6%A0%BC%E6%80%8E%E6%A0%B7%E4%B8%80%E8%B5%B7%E4%BA%AE%E8%B5%B7%E6%9D%A5)

[Revolution 官方性能技能](https://github.com/Yokino337088/Revolution/blob/86752406cddb61d81a3a7faa0af31f16ce487497/Skills/revolution-performance/SKILL.md) · [回《通用》](https://github.com/Yokino337088/RevGame/wiki/%E9%80%9A%E7%94%A8%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96) · [回《性能优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96)
