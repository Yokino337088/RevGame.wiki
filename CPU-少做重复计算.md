# CPU · 少做重复计算

[⚡ 把单核空闲时间用在下一步棋上](https://github.com/Yokino337088/RevGame/wiki/%E2%9A%A1-%E6%8A%8A%E5%8D%95%E6%A0%B8%E7%A9%BA%E9%97%B2%E6%97%B6%E9%97%B4%E7%94%A8%E5%9C%A8%E4%B8%8B%E4%B8%80%E6%AD%A5%E6%A3%8B%E4%B8%8A)。用同一盘棋看懂怎样把计算分到主线程的空闲时间里，再用每手最重一次、整手总时长与落子等待检验效果。

[⏲️ 备战时先算什么，开战时怎样准时交付](https://github.com/Yokino337088/RevGame/wiki/%E5%A4%87%E6%88%98%E6%97%B6%E5%85%88%E7%AE%97%E4%BB%80%E4%B9%88%EF%BC%8C%E5%BC%80%E6%88%98%E6%97%B6%E6%80%8E%E6%A0%B7%E5%87%86%E6%97%B6%E4%BA%A4%E4%BB%98)。从摆棋、首击到行军和白棋预告，按实际交付点检查预算、失效和同步补算。

[🏹 无尽齐射和第一章卡顿怎么分开查](https://github.com/Yokino337088/RevGame/wiki/%F0%9F%8F%B9-%E6%97%A0%E5%B0%BD%E9%BD%90%E5%B0%84%E5%92%8C%E7%AC%AC%E4%B8%80%E7%AB%A0%E5%8D%A1%E9%A1%BF%E6%80%8E%E4%B9%88%E5%88%86%E5%BC%80%E6%9F%A5)。从同一批飞箭和第一章的慢帧看懂怎样少做启动工作，分清战斗、反馈与写盘等待。

[🎯 第一章首击和无尽齐射怎样提前准备](https://github.com/Yokino337088/RevGame/wiki/%F0%9F%8E%AF-%E7%AC%AC%E4%B8%80%E7%AB%A0%E9%A6%96%E5%87%BB%E5%92%8C%E6%97%A0%E5%B0%BD%E9%BD%90%E5%B0%84%E6%80%8E%E6%A0%B7%E6%8F%90%E5%89%8D%E5%87%86%E5%A4%87)。从首批 32 次真实请求学会区分对象不足和首次显示慢，再检查等待有没有挪到进场。

[🧠 远征无尽和对弈怎样分帧算重活](https://github.com/Yokino337088/RevGame/wiki/%F0%9F%A7%A0-%E8%BF%9C%E5%BE%81%E6%97%A0%E5%B0%BD%E5%92%8C%E5%AF%B9%E5%BC%88%E6%80%8E%E6%A0%B7%E5%88%86%E5%B8%A7%E7%AE%97%E9%87%8D%E6%B4%BB)。看懂整队、领主预警、围棋扩张和决斗回放如何分帧准备。

🧠 CPU（负责算规则、给画面准备数据的处理器）要判断攻击是否命中、扣多少血、哪颗棋子先动。**如果同一帧查了十次同一颗棋子，先确认九次是不是白忙。**

## 先拿一项有名字的工作来量

挑一局同样密的战斗，用性能分析器（能按步骤记耗时的工具）看最慢的一帧。主线程（游戏按顺序做许多核心工作的那条队伍）在比较棋子、改界面，还是把画面交给显卡？把这几段用时记开。**每秒出几帧能告诉你慢，分段计时才能告诉你在哪慢。** [RevGame 实测记录方法](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/.codex/skills/revolution-performance/references/measurement.md) · [本机战斗 CPU、GPU 与内存瓶颈诊断](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E6%9C%AC%E6%9C%BA%E6%88%98%E6%96%97CPU_GPU%E4%B8%8E%E5%86%85%E5%AD%98%E7%93%B6%E9%A2%88%E8%AF%8A%E6%96%AD_2026-10-29.html)

## 🧺 结果能用几次，要先定好期限

缓存（把算好的答案留一会儿）适合处理重复查找。例如棋盘状态没变，几次查询可以共用一次结果。棋子移动、受伤或退出当前关卡时，按项目实际依赖重新计算。**缓存的失效时机（旧答案什么时候作废）和缓存本身一样重要。** [战斗性能热点与缓存优化](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E7%83%AD%E7%82%B9%E4%B8%8E%E7%BC%93%E5%AD%98%E4%BC%98%E5%8C%96_2026-10-30.html) · [81 棋数量与 ECS（用组件组织游戏对象）架构审查](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E6%88%98%E6%96%97%E6%A3%8B%E5%AD%90%E6%95%B0%E9%87%8F%E4%B8%8EECS%E6%9E%B6%E6%9E%84%E5%AE%A1%E6%9F%A5_2026-10-30.html)

♟️ 远征的射界缓存有两份验收。一份量 4,800 次查询用了多久，另一份重放 180 回合，核对沿用目标名单后有没有改变战果。九路和无尽的算法改动也保留了同输入整局对照。 [棋子能打到谁，什么时候要重新算](https://github.com/Yokino337088/RevGame/wiki/%E6%A3%8B%E5%AD%90%E8%83%BD%E6%89%93%E5%88%B0%E8%B0%81%EF%BC%8C%E4%BB%80%E4%B9%88%E6%97%B6%E5%80%99%E8%A6%81%E9%87%8D%E6%96%B0%E7%AE%97) · [算法优化的整局对照](https://github.com/Yokino337088/RevGame/wiki/%E7%AE%97%E6%B3%95%E4%BC%98%E5%8C%96-%E5%90%8C%E4%B8%80%E5%B1%80%E5%9C%A8Unity%E9%87%8C%E5%88%B0%E5%BA%95%E5%BF%AB%E4%BA%86%E5%A4%9A%E5%B0%91)

## 能等一帧的东西，才适合分到下一帧

分帧（把一串可以拆开的工作分到几张画面里做）适合伤害数字等已经算完的显示任务。扣血、占格和计分要按规则顺序完成。测试时既量每帧省了多少，也量玩家多等多久。RevGame 就遇到过画面稳了，伤害数字却晚了快半秒。 [伤害数字晚出来的复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-WebGL%E7%AC%AC4%E7%AB%A081%E6%A3%8B%E9%A3%98%E5%AD%97%E7%AD%89%E5%BE%85%E4%BC%98%E5%8C%96)

🎮 棋子外观、技能队列和界面文字是三条实际的少做重复工作的路径。 [战斗表现与界面](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%97%E8%A1%A8%E7%8E%B0%E4%B8%8E%E7%95%8C%E9%9D%A2)

🧪 九路人机的候选互相独立，达到工作量门槛后可以分给多个核心。实测少了多少等待、哪些盘面直接算更快，都有同盘对照。 [九路人机怎样把试算分给多个核心](https://github.com/Yokino337088/RevGame/wiki/%E4%B9%9D%E8%B7%AF%E4%BA%BA%E6%9C%BA%E6%80%8E%E6%A0%B7%E6%8A%8A%E8%AF%95%E7%AE%97%E5%88%86%E7%BB%99%E5%A4%9A%E4%B8%AA%E6%A0%B8%E5%BF%83)

💾 11 月 26 日的复盘把无尽创建敌潮、写档和九路人机放在一起看。满池落盘另外量了读回校验与文件操作。 [无尽保存和九路试算怎样减少卡顿](https://github.com/Yokino337088/RevGame/wiki/%E6%97%A0%E5%B0%BD%E4%BF%9D%E5%AD%98%E5%92%8C%E4%B9%9D%E8%B7%AF%E8%AF%95%E7%AE%97%E6%80%8E%E6%A0%B7%E5%87%8F%E5%B0%91%E5%8D%A1%E9%A1%BF)

♟️ 无尽的排序、可见位置与上传怎样少做一遍。 [无尽敌潮怎样少排序和少传位置](https://github.com/Yokino337088/RevGame/wiki/%E6%97%A0%E5%B0%BD%E6%95%8C%E6%BD%AE%E6%80%8E%E6%A0%B7%E5%B0%91%E6%8E%92%E5%BA%8F%E5%92%8C%E5%B0%91%E4%BC%A0%E4%BD%8D%E7%BD%AE)

🧵 敌潮顶点彼此独立，达到足够规模再交给 Unity Jobs 和 Burst。先动手跑一个小练习，再读 RevGame 的逐行实现和实测。 [无尽敌潮怎样用 Jobs 和 Burst 并行准备顶点](https://github.com/Yokino337088/RevGame/wiki/%E6%97%A0%E5%B0%BD%E6%95%8C%E6%BD%AE%E6%80%8E%E6%A0%B7%E7%94%A8Jobs%E5%92%8CBurst%E5%B9%B6%E8%A1%8C%E5%87%86%E5%A4%87%E9%A1%B6%E7%82%B9)

🧪 同一张棋盘怎样少数几遍职业，没人阵亡时怎样跳过成千上百个敌潮槽。沿实际计时读版本缓存、死亡索引和连锁顺序的逐行讲解。 [远征和无尽怎样少做两种重复计算](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81%E5%92%8C%E6%97%A0%E5%B0%BD%E6%80%8E%E6%A0%B7%E5%B0%91%E5%81%9A%E4%B8%A4%E7%A7%8D%E9%87%8D%E5%A4%8D%E8%AE%A1%E7%AE%97)

🔎 已经缓存的目标名单，怎样避免为了读一个真假而整体复制。敌潮显示怎样只采活动槽，同时按原顺序还出生视图。 [远征怎样少抄目标名单，无尽怎样少扫空槽](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81%E6%80%8E%E6%A0%B7%E5%B0%91%E6%8A%84%E7%9B%AE%E6%A0%87%E5%90%8D%E5%8D%95%EF%BC%8C%E6%97%A0%E5%B0%BD%E6%80%8E%E6%A0%B7%E5%B0%91%E6%89%AB%E7%A9%BA%E6%A7%BD)

[回《通用》](https://github.com/Yokino337088/RevGame/wiki/%E9%80%9A%E7%94%A8%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96)
