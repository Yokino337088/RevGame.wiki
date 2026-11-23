# Windows 编辑器里怎么查卡顿

🔎 Unity 编辑器（开发人员改场景、边改边试的工具）好找原因。**先在这里抓哪一步慢，再用玩家拿到的包核对。** 编辑器自己的绘制和检查也会占时间。

## 先把「同一局」说具体

在同一关卡固定棋子数、视角、绘制尺寸和 AB（游戏实际读取的资源包）。先跑同一个包多次，留一份较慢样本。全六章报告、81 棋满盘和后续接着测的报告各有设定。 [六章战斗性能压测报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E5%85%AD%E7%AB%A0%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E5%8E%8B%E6%B5%8B%E6%8A%A5%E5%91%8A_2026-10-25.html) · [六章 81 棋满盘弹幕火拼性能压测](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E5%85%AD%E7%AB%A081%E6%A3%8B%E6%BB%A1%E7%9B%98%E5%BC%B9%E5%B9%95%E7%81%AB%E6%8B%BC%E6%80%A7%E8%83%BD%E5%8E%8B%E6%B5%8B_2026-10-30.html) · [81 棋低端机与技能峰值分帧优化实测](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/2026%E5%B9%B410%E6%9C%8830%E6%97%A5%E5%A4%A7%E8%8C%83%E5%9B%B4%E4%BC%98%E5%8C%96%E6%80%BB%E7%BB%93/81%E6%A3%8B%E4%BD%8E%E7%AB%AF%E6%9C%BA%E4%B8%8E%E6%8A%80%E8%83%BD%E5%B3%B0%E5%80%BC%E5%88%86%E5%B8%A7%E4%BC%98%E5%8C%96%E5%AE%9E%E6%B5%8B_2026-10-31.html) · [战斗性能优化续测报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/2026%E5%B9%B410%E6%9C%8831%E6%97%A5%E7%BB%AD%E6%B5%8B/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E7%BB%AD%E6%B5%8B%E6%8A%A5%E5%91%8A_2026-10-31.html)

## 🧪 每次只问一个问题

怀疑显卡（负责画画的硬件）在算无用的背景，就比遮住前后的同一张图；怀疑敌潮移动在挤时间，就只开关插值（用中间位置补出平滑移动），核对画面和帧间隔。全场景报告适合看从大厅到玩法都走了些什么。 [棋盘盖住的背景能少画多少？](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%A3%8B%E7%9B%98%E9%81%AE%E6%8C%A1%E8%83%8C%E6%99%AFGPU%E4%BC%98%E5%8C%96%E5%AE%9E%E8%B7%B5) · [本机战斗 CPU、GPU 与内存瓶颈诊断](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/%E6%88%98%E6%96%97%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E8%A7%84%E5%88%99/%E6%9C%AC%E6%9C%BA%E6%88%98%E6%96%97CPU_GPU%E4%B8%8E%E5%86%85%E5%AD%98%E7%93%B6%E9%A2%88%E8%AF%8A%E6%96%AD_2026-10-29.html) · [全场景性能优化实测](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E5%85%A8%E5%9C%BA%E6%99%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96/%E5%85%A8%E5%9C%BA%E6%99%AF%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96%E5%AE%9E%E6%B5%8B_2026-11-19.html) · [无尽敌潮插值性能提升报告](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E6%97%A0%E5%B0%BD%E6%A8%A1%E5%BC%8F%E6%80%A7%E8%83%BD%E6%8F%90%E5%8D%87%E6%B5%8B%E8%AF%95/%E6%97%A0%E5%B0%BD%E6%95%8C%E6%BD%AE%E6%8F%92%E5%80%BC_%E6%80%A7%E8%83%BD%E6%8F%90%E5%8D%87%E6%8A%A5%E5%91%8A_2026-11-19.html) · [无尽敌潮插值自动化验收](https://github.com/Yokino337088/RevGame/blob/942dffb2cd22f336e61edd8910429cadba67236c/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E6%97%A0%E5%B0%BD%E6%A8%A1%E5%BC%8F%E6%80%A7%E8%83%BD%E6%8F%90%E5%8D%87%E6%B5%8B%E8%AF%95/%E6%97%A0%E5%B0%BD%E6%95%8C%E6%BD%AE%E6%8F%92%E5%80%BC_%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A_2026-11-19.html)

## 🧪 远征第四章 81 棋与技能峰值复测

2026 年 11 月 23 日。Windows 的 Unity Editor 2022.3.15f1c1，Core i7-12700H、Intel Iris Xe、Direct3D11，画面 1124 × 632。 两版用同一真实资源包和隔离进度，关闭垂直同步与帧率上限。每版进第四章 81 棋局各两轮，战斗就绪后量约 14 秒。约第 2 秒触发炸弹，第 8 秒触发区域波动。改前是 `d1592a7e`，改后是 `362d160e`。 [采样与技能触发源码](https://github.com/Yokino337088/RevGame/blob/362d160e0482ea1f21f79f789eb3c62d81ddabb8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/GameBattleMeasuredChecks.cs#L468)

FPS 是每秒画的帧数。把帧间隔从短到长排，P95 和 P99 分别表示约 95% 和 99% 的帧用时在这个数字以内。最后一列统计帧间隔超过 33.3 毫秒的次数。

| 版本 | 轮次 | 采样秒 | 帧数 | FPS | P95 毫秒 | P99 毫秒 | 最长毫秒 | 超 33.3 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 改前 | 1 | 14.00 | 1,030 | 73.6 | 22.4 | 35.8 | 47.1 | 15 |
| 改前 | 2 | 14.00 | 630 | 45.0 | 43.8 | 61.6 | 127.5 | 91 |
| 改后 | 1 | 14.01 | 1,477 | 105.5 | 16.9 | 26.9 | 64.5 | 7 |
| 改后 | 2 | 14.00 | 1,095 | 78.2 | 20.7 | 34.6 | 54.1 | 15 |

四轮都是 81 棋与 81 个棋子视图、1,044 次出手、3,237 次命中回执、259,147 点累计实际伤害。其中炸弹有 45 笔伤害，区域波动 16 笔。每版作业都回到大厅并确认战斗逻辑和棋子图集引用归零，错误计数为 0。

**本机这次组合复测的 P95 从 22.4–43.8 毫秒到 16.9–20.7 毫秒。** 最慢一帧仍有波动，改前第一轮为 47.1 毫秒，改后第一轮为 64.5 毫秒。表里保留了这些样本。数值覆盖三项代码一起运行时的整个编辑器，局部工作量和验收见各案例。 [战斗表现与界面案例](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%97%E8%A1%A8%E7%8E%B0%E4%B8%8E%E7%95%8C%E9%9D%A2)

在隔离进度的编辑器大厅，发现 `game.perf.begin` 后提交 `first=4`、`last=4`、`pieces=81`、`seconds=14`、`repeats=2`、`skillSpikes=true`。用 `game.perf.state` 查唯一作业完成、两轮段数和清理结果。这次改前作业编号为 `20261123-134625-b6d87ada`，改后为 `20261123-135637-394328c0`。该组数据的设备范围是本机 Windows Editor。

## 🛡️ 无尽 400 敌的守护名单对照

2026 年 11 月 23 日。Windows 的 Unity Editor 2022.3.15f1c1，Intel Core i7-12700H、Iris Xe，GameView 1124 × 632。两版用同一真 AB、CPU 敌潮插值、炎环阵和种子 1101，分别跑两轮。用 `endless.enter` 的 `formation=1` 和 `endless.stress` 的 `enemies=400` 造局。游戏超过 2.5 秒开始采样，第一次读到超过约 8.4 游戏秒的状态时记表。改前 `362d160e`，改后 `b994a53e`。 [帧间隔和局部计数取样](https://github.com/Yokino337088/RevGame/blob/b994a53e3d409a01ed6fcbcc7916f76d00ef7ff2/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs#L354)

| 版本 | 轮次 | 游戏终点秒 | 采样实秒 | 帧数 | FPS | P95 毫秒 | P99 毫秒 | 最长毫秒 | 超 33.3 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 改前 | 1 | 8.8 | 6.24 | 481 | 77.0 | 19.6 | 139.3 | — | — |
| 改前 | 2 | 8.5 | 5.92 | 527 | 89.0 | 18.3 | 54.8 | — | — |
| 改后 | 1 | 8.8 | 13.69 | 186 | 13.6 | 143.2 | 2,217.8 | 2,667.7 | 54 |
| 改后 | 2 | 9.8 | 8.49 | 113 | 13.3 | 274.5 | 345.7 | 381.2 | 82 |

改前读数提供 P95 与 P99，最终脚本还记录最长帧和大于 33.3 毫秒的次数。第 1 轮两个版本都在 8.8 游戏秒读回棋心 100、击杀 371、外围 93 敌、棋盘 8 个演员和相同的随机状态。四轮都沿正式入口回大厅。

**本机整帧复测出现了更长的停顿，表里保留完整读数。** 同一检查点的两轮，逻辑步最长读数也从 19.9 到 95.7 毫秒。可归因的收益用同一份演员数据单测。

### 同数据单测筛选

在成功升星后的同一份 5 演员名单上，先分别预热，然后按重建、复用、复用、重建的顺序各测 12,000 次。每组都在同一次引擎调用中执行，量实际重新筛选一遍和命中版本后直接复用。纳秒是十亿分之一秒。 [局部 benchmark 代码](https://github.com/Yokino337088/RevGame/blob/b994a53e3d409a01ed6fcbcc7916f76d00ef7ff2/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.Guard.cs#L283)

| 顺序 | 处理同一份名单 | 单次平均纳秒 |
| --- | --- | ---: |
| 1 | 重建两份名单 | 207.3 |
| 2 | 版本命中直接复用 | 47.0 |
| 3 | 版本命中直接复用 | 44.6 |
| 4 | 重建两份名单 | 324.3 |

同一批实际采样帧中，两轮全量候选访问分别由旧循环折算的 2,976、1,808 次，降到真实测得的 40、48 次，分别少 98.7% 与 97.3%。统计对象是名单筛选。手机和网页的整帧表现需在各自目标上量。 [名单的生命周期与真实升星验收](https://github.com/Yokino337088/RevGame/wiki/%E7%9B%BE%E7%89%8C%E5%92%8C%E6%8A%A4%E7%9B%BE%E6%8C%89%E5%90%8D%E5%8D%95%E7%BB%98%E5%88%B6)

[回《Windows 优化》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A-%E6%80%A7%E8%83%BD%E4%BC%98%E5%8C%96-Windows%E4%BC%98%E5%8C%96)
