🎮 **人机算棋变快了，玩家少等了多久？** 这次把九路、远征和无尽放回 Unity，同一局各跑改前和改后。先核棋和战果，再看帧间隔与动作反馈。**九路、无尽的少数长帧减少，远征满盘交火的长尾没有稳定改善。三种操作都没有测到明显更短的等待。**


🔍 **本页容易漏掉的边界。** 同样输入比较开关前后的实际逻辑结果与分段耗时。阶段统计变化还要看是否以相同工作量计时。

📐 图按本页第一段源码的条件与调用整理。名称能在后面的源码定位。

```mermaid
flowchart LR
    A["MathAbRun"] --> B["Ceiling"] --> C["按源码路径交出结果"]
```

## 🔎 把两边的负载锁在同一局

同一个 Windows 编辑器进程，Unity 2022.3.15f1c1，i7-13700、RTX 4060、Direct3D 11，游戏视图 1920×1080，画质档 5，Unity 中垂直同步设置为 1，目标帧率为 -1。走真实 Windows AB（加载图片、音效和数据的资源包）。对照旧版本 `0afad844` 与新版本 `8b08ed0a`，每次退出 Play 后只切换两个版本里有差异的五个 Unity C# 文件，核对内容再全量编译。两个版本都用相同的测量脚本和实际游戏时间，`captureDeltaTime=0`。 [旧版源码](https://github.com/Yokino337088/RevGame/tree/0afad84420903db8275d428f003b47762fc1f46a) · [本次算法改动](https://github.com/Yokino337088/RevGame/commit/8b08ed0a0a8b00ef5d551ab206c3dc14af2ee359) · [共用墙钟采样](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/MathAbRun.cs)

| 玩法 | 相同的输入和观察窗 | 结束时逐项核对 |
| --- | --- | --- |
| 九路本地人机 | 测试按相同顺序提交八手黑棋。白棋由正式本地人机选点，使用该机默认四组。画面就绪后量完 16 手 | 每手的前后棋规指纹、颜色、交叉点、棋谱序号、提子，预告和落子显示的位置 |
| 远征第三章 | 种子 1028，通过实际准备面板按下并松开开战按钮。81 枚高血重弩固定阵容，双方 36/45。前 8 步预热，量第 8 到第 40 个规则步之间的整帧 | 真实攻击、命中、扣血和积分，81 枚棋各自的血量、位置、盾及本段战斗状态 |
| 无尽炎环 | 种子 1101、8 枚玩家棋、240 只初始外围敌人。前 20 步预热，量第 20 到第 100 步，第 24 步点选当时的盾战所在格 | 棋心血量、分区、活着的敌人、击杀、计分、随机状态和所选规则字段指纹 |

顺序是改后 → 改前 → 改后。每次切代码并进 Play 后，三种玩法各完整预热一局。随后改前和改后每种玩法各保留 3 局，过场、读条和离场都在采样窗外。每次读回结果后从正式入口返回大厅，并核对遗留逻辑数量。秒表都在同一进程中，工具只在预计结束后读取状态，不把命令往返时间算入玩家等待。 [九路棋盘与反馈](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/MathAbScenarios.Pvp.cs) · [远征开战按键与固定阵](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/MathAbScenarios.Campaign.cs) · [无尽驻守和绿格](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/MathAbScenarios.Endless.cs)


🧩 **共用墙钟采样。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
            // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
            return new Dictionary<string, object>
            {
                // 保存本步得到的 ["n"]，下面的计算或调用以它为输入。
                ["n"] = _count, ["elapsedMs"] = total, ["unfocused"] = _unfocused,
                // 保存本步得到的 ["meanMs"]，下面的计算或调用以它为输入。
                ["meanMs"] = _count > 0 ? total / _count : 0,
                // 保存本步得到的 ["p95Ms"]，下面的计算或调用以它为输入。
                ["p95Ms"] = _count > 0 ? ordered[(int)Math.Ceiling(_count * .95) - 1] : 0,
                // 保存本步得到的 ["p99Ms"]，下面的计算或调用以它为输入。
                ["p99Ms"] = _count > 0 ? ordered[(int)Math.Ceiling(_count * .99) - 1] : 0,
                // 保存本步得到的 ["maxMs"]，下面的计算或调用以它为输入。
                ["maxMs"] = _count > 0 ? ordered[_count - 1] : 0,
                // 保存本步得到的 ["over16Ms"]，下面的计算或调用以它为输入。
                ["over16Ms"] = overBudget, ["over33Ms"] = overDouble
            };
        }
    }
}
```

[原始源码 · MathAbRun.cs 第 306–317 行](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/MathAbRun.cs#L306-L317)

## 🧪 实战帧间隔少了多少

帧间隔是 Unity 两次帧采样之间用秒表量到的时间。把一局的帧间隔从短到长排，P95 指大约 95% 的帧落在这个时长以内，P99 用同样方法看更少、更慢的那一截。下表的 P95、P99 分别取每版各局的中位数，最长帧和超过参考线的次数保留全部测量局。60 帧每秒给了一条 16.67 毫秒参考线，33.33 毫秒是它的两倍。它们描述的是编辑器整帧间隔。

| 玩法 | 采样帧数 | P95（毫秒） | P99（毫秒） | 最长帧（毫秒） | 超过 16.67 毫秒 | 超过 33.33 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 九路人机 | 12,977 → 13,228 | 2.59 → 2.41 | 4.85 → 4.71 | 21.69 → 13.71 | 3/12,977 → 0/13,228 | 0 → 0 |
| 远征 81 棋 | 6,192 → 6,166 | 7.50 → 7.60 | 15.13 → 14.45 | 28.78 → 50.91 | 19/6,192 → 20/6,166 | 0 → 2 |
| 无尽 240 敌 | 6,806 → 7,095 | 4.96 → 4.51 | 13.08 → 12.52 | 24.22 → 21.33 | 5/6,806 → 1/7,095 | 0 → 0 |

所有箭头都从改前指向改后。每版三局合计大约量了九路 27.3 秒、远征 30.0 秒、无尽 24.0 秒。帧样本量不同是实际出帧速度不同形成的。

- **九路有小幅变化。** 单局 P95 范围从 2.47–2.69 毫秒到了 2.41–2.44 毫秒。三局改前合计 3 帧超过 16.67 毫秒，三局改后为 0。改前本来也只有 3 帧超线，这一点差异值得记录，离明显的手感变化还有距离。
- **远征的长尾还在。** P99 中位数小了 0.67 毫秒，P95 中位数略升，超 16.67 毫秒从 19 帧到了 20 帧。改后第一局中出现 50.91 毫秒长帧，另有两局的最高值约 21–22 毫秒。看这组数据，无法说满盘交火整体更稳，也无法把某次慢帧归给某条公式。
- **无尽在这组三局里少了几次长帧。** P95 中位数约少 0.45 毫秒，超过 16.67 毫秒的帧从 5 次到了 1 次。单局 P95 范围有重叠，超线样本也只有几帧。点选时共四枚近战分到区，压力与上一章用于量局部算法的 64 枚可动近战不同。日常阵容不必每张画面都做大规模驻守规划。


🧩 **远征开战按键与固定阵。** 对同一目标核对是否命中、生命差值和该次回执。

```csharp
// 按实际逻辑帧判定能否继续，保持顺序和范围。
if (!framesStarted && step >= CampaignWarmSteps)
{
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (step != CampaignWarmSteps || !prepareClosed || !firstDamageVisible)
    {
        // 报告本次具体错误，这条路径不继续走。
        throw new InvalidOperationException("稳态窗口开始前未观测到完整的开战反馈");
    }
    // 通过 BeginFrames 执行这一层的动作；顺着实参查输入来自哪里。
    run.BeginFrames();
    // 保存本步得到的 framesStarted，下面的计算或调用以它为输入。
    framesStarted = true;
}
```

[原始源码 · MathAbScenarios.Campaign.cs 第 174–182 行](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/MathAbScenarios.Campaign.cs#L174-L182)

## ⏱️ 动作之后的等待

九路看棋盘渲染器收到白棋预告和落子参数。远征用实际的松手事件起表，量到准备面板撤下、首条实际伤害字进入渲染帧，另从首笔规则扣血量到那条伤害字。无尽从选择盾战的游戏入口起表，量到绿格渲染状态启用。这三类都是应用内的不同观察点。物理按键或触屏到显示器出光的整段延迟需要另用传感器测量。 [Unity 帧末尾的定义](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/WaitForEndOfFrame.html)

| 动作到反馈 | 每版次数 | 改前中位（范围） | 改后中位（范围） | 中位差 |
| --- | ---: | ---: | ---: | ---: |
| 九路 · 黑棋提交到白棋预告 | 24 | 350.08（170.37–356.72） | 350.45（187.80–355.31） | 多 0.36 |
| 九路 · 黑棋提交到白棋落子 | 24 | 1151.76（970.55–1156.99） | 1151.10（988.31–1158.24） | 少 0.66 |
| 远征 · 松手到准备面板撤下 | 3 | 10.37（10.07–20.69） | 10.44（9.88–10.52） | 多 0.07 |
| 远征 · 松手到第一条伤害字 | 3 | 948.63（944.77–949.16） | 947.62（947.38–948.17） | 少 1.02 |
| 远征 · 首笔扣血到伤害字 | 3 | 12.18（11.04–14.01） | 11.74（11.60–12.33） | 少 0.43 |
| 无尽 · 点选盾战到绿格亮起 | 3 | 2.39（2.37–2.44） | 2.45（2.29–2.86） | 多 0.06 |

表内时间单位都是毫秒。范围给出最小到最大值，差值用四舍五入前的数算。远征和无尽每版只有三次操作，直接保留范围便于看到波动。

九路预告的中位数多了 0.36 毫秒，落子的中位数少了 0.66 毫秒。落子等待的 P95 从 1,153.36 到 1,157.03 毫秒，慢端没有一起缩短。电脑有出手轮询节奏，预告亮起后还会按原规则等约 0.8 秒再落子。局部试算省下来的时间只占这段等待的一小块。 [九路预告与落子时序](https://github.com/Yokino337088/RevGame/blob/8b08ed0a0a8b00ef5d551ab206c3dc14af2ee359/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs)

远征第一条伤害字的中位数少约 1 毫秒，两边时间范围重叠。旧版有一次准备面板 20.69 毫秒才撤下，改后三次在 9.88–10.52 毫秒之间，这个单个旧样本保留在结果里。无尽点选绿格两边都约 2.4 毫秒。**这组数据没有显示三类操作的等待能稳定缩短。**


🧩 **九路预告与落子时序。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (AndroidTacticalTrial is { } trial)
{
    // 保存本步得到的 limit，下面的计算或调用以它为输入。
    int limit = trial.Limit(trial.RequestedGroups);
    // 保存本步得到的 ??，下面的计算或调用以它为输入。
    _tacticalSearch ??= new GoTacticalSearch(Core, maxPartitions: 4);
    // 保存本步得到的 start，下面的计算或调用以它为输入。
    long start = Stopwatch.GetTimestamp();
    // 保存本步得到的 count，下面的计算或调用以它为输入。
    int count = _tacticalSearch.Rank(Core, destination, out bait, partitionLimit: limit);
    // 保存本步得到的 AndroidTacticalSearchMs，下面的计算或调用以它为输入。
    AndroidTacticalSearchMs = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return count;
}
```

[原始源码 · PvpService.Computer.cs 第 57–65 行](https://github.com/Yokino337088/RevGame/blob/8b08ed0a0a8b00ef5d551ab206c3dc14af2ee359/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L57-L65)

## ✅ 棋谱和战果

三种玩法的对照记录都逐项一致，18 局测量、9 局预热均完成。两边每次回大厅时逻辑数归零，三段 Play 的控制台均无错误。

- **九路** 16 手的棋谱、白棋预告点和实际落点都一致。最后一手的棋规校验值是 `11122832533821899427`。
- **远征** 同样推进到第 40 步，都是 981 次出手、2,908 次命中、累计扣血 8,156、回合分 66,422。81 枚棋的最终记录逐项相同，事件指纹为 `c0eb8745f6d185b0`。终点处战斗仍在进行，记录的是固定负载的阶段战果。
- **无尽** 第 100 步都是棋心 100、外围击杀 284、入侵棋击杀 2、积分 310、剩 28 只外围敌人。驻守和存活实体等规则字段汇总后，指纹均为 `a7e1c07593c3f77b`。

<details>

<summary>逐轮帧样本与尾部</summary>

| 玩法 | 轮次 | 帧数 | 采样时长（秒） | P95（毫秒） | P99（毫秒） | 最长帧（毫秒） | >16.67 毫秒 | >33.33 毫秒 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 九路人机 | 改后 B1 | 4,457 | 9.15 | 2.41 | 4.71 | 13.71 | 0 | 0 |
| 九路人机 | 改前 A1 | 4,391 | 9.10 | 2.47 | 4.94 | 17.32 | 1 | 0 |
| 九路人机 | 改前 A2 | 4,221 | 9.04 | 2.69 | 4.85 | 17.64 | 1 | 0 |
| 九路人机 | 改前 A3 | 4,365 | 9.09 | 2.59 | 4.42 | 21.69 | 1 | 0 |
| 九路人机 | 改后 B2 | 4,425 | 9.09 | 2.41 | 4.99 | 12.04 | 0 | 0 |
| 九路人机 | 改后 B3 | 4,346 | 9.06 | 2.44 | 4.61 | 12.93 | 0 | 0 |
| 远征 81 棋 | 改后 B1 | 2,007 | 9.99 | 7.60 | 14.45 | 50.91 | 7 | 2 |
| 远征 81 棋 | 改前 A1 | 2,020 | 9.99 | 7.50 | 14.48 | 24.89 | 6 | 0 |
| 远征 81 棋 | 改前 A2 | 2,028 | 10.00 | 7.67 | 15.13 | 28.78 | 6 | 0 |
| 远征 81 棋 | 改前 A3 | 2,144 | 9.99 | 6.97 | 15.43 | 17.93 | 7 | 0 |
| 远征 81 棋 | 改后 B2 | 2,106 | 9.99 | 7.23 | 14.05 | 21.09 | 4 | 0 |
| 远征 81 棋 | 改后 B3 | 2,053 | 9.99 | 7.61 | 14.87 | 21.91 | 9 | 0 |
| 无尽 240 敌 | 改后 B1 | 2,255 | 8.00 | 4.93 | 12.52 | 16.57 | 0 | 0 |
| 无尽 240 敌 | 改前 A1 | 2,240 | 8.00 | 4.96 | 13.05 | 16.05 | 0 | 0 |
| 无尽 240 敌 | 改前 A2 | 2,338 | 8.00 | 4.75 | 13.08 | 21.19 | 2 | 0 |
| 无尽 240 敌 | 改前 A3 | 2,228 | 8.00 | 5.07 | 14.30 | 24.22 | 3 | 0 |
| 无尽 240 敌 | 改后 B2 | 2,425 | 8.00 | 4.42 | 12.05 | 15.09 | 0 | 0 |
| 无尽 240 敌 | 改后 B3 | 2,415 | 7.99 | 4.51 | 13.25 | 21.33 | 1 | 0 |

</details>


🧩 **九路预告与落子时序。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
            // 先确认下一步要用的实例或数据是否实际取得。
            if (AndroidTacticalTrial != null)
            {
                // 负责本层持有的对象生命周期，结束后调用方要切换到新实例。
                AndroidTacticalTrial.Dispose();
                // 保存本步得到的 AndroidTacticalTrial，下面的计算或调用以它为输入。
                AndroidTacticalTrial = null;
                // 保存本步得到的 _tacticalSearch，下面的计算或调用以它为输入。
                _tacticalSearch = null;
            }
            // 保存本步得到的 AndroidTacticalSearchMs，下面的计算或调用以它为输入。
            AndroidTacticalSearchMs = 0;
        }
// 此行区分适用的编译路径。
#endif
```

[原始源码 · PvpService.Computer.cs 第 153–161 行](https://github.com/Yokino337088/RevGame/blob/8b08ed0a0a8b00ef5d551ab206c3dc14af2ee359/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L153-L161)

## 自己重跑时用哪些入口

这一轮远征记下的 50.91 毫秒只有整帧数据。后续用同阵容把新采到的慢帧拆开，并独立量了首笔扣血与伤害字。 [远征 81 棋的长帧和首条伤害字](https://github.com/Yokino337088/RevGame/wiki/%E7%AE%97%E6%B3%95%E4%BC%98%E5%8C%96-%E8%BF%9C%E5%BE%8181%E6%A3%8B%E7%9A%84%E9%95%BF%E5%B8%A7%E5%92%8C%E9%A6%96%E6%9D%A1%E4%BC%A4%E5%AE%B3%E5%AD%97)

在隔离的编辑器 Play 中发现 `mathab.start`、`mathab.state` 与 `mathab.cancel`。九路先关闭本次会话的云对手，通过 `pvp.duel-enter-computer` 开空盘，并等 `pvp.presentation.battleReady`。无尽用 `endless.enter` 选 `formation=1` 并等布阵画面。远征的工单可以从大厅自行走到第三章。然后调用 `mathab.start`，给 `mode` 填 `pvp`、`campaign` 或 `endless`，`variant` 填 `before` 或 `after`。版本标签要和实际编译的源码一致。完成后读 `mathab.state` 的 `frame`、`feedback`、`rules` 与 `environment`。失败时用 `mathab.cancel` 停止采样，再通过正式返回动作收尾。 [测试动作及输出字段](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/MathAbRun.cs)

[回《算法优化》](https://github.com/Yokino337088/RevGame/wiki/%E7%AE%97%E6%B3%95%E4%BC%98%E5%8C%96) · [九路局部计时](https://github.com/Yokino337088/RevGame/wiki/%E7%AE%97%E6%B3%95%E4%BC%98%E5%8C%96-%E6%A3%8B%E7%9B%98%E7%9A%84%E9%82%BB%E5%B1%85%E5%92%8C%E6%8C%87%E7%BA%B9%E6%80%8E%E6%A0%B7%E5%B0%91%E7%AE%97) · [倍率查表计时](https://github.com/Yokino337088/RevGame/wiki/%E7%AE%97%E6%B3%95%E4%BC%98%E5%8C%96-%E6%B4%BB%E6%A3%8B%E7%81%AB%E5%8A%9B%E6%80%8E%E6%A0%B7%E6%9F%A5%E8%A1%A8) · [无尽选区局部计时](https://github.com/Yokino337088/RevGame/wiki/%E7%AE%97%E6%B3%95%E4%BC%98%E5%8C%96-%E6%97%A0%E5%B0%BD%E5%AE%88%E5%86%9B%E9%80%89%E5%8C%BA%E6%80%8E%E6%A0%B7%E6%9F%A5%E8%A1%A8)

🧩 **测试动作及输出字段。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 保存本步得到的 options，下面的计算或调用以它为输入。
const string options = "{\"type\":\"object\",\"properties\":{\"mode\":{\"type\":\"string\",\"enum\":[\"pvp\",\"campaign\",\"endless\"]},\"variant\":{\"type\":\"string\",\"enum\":[\"before\",\"after\"]},\"controlledClock\":{\"type\":\"boolean\"}},\"required\":[\"mode\",\"variant\"],\"additionalProperties\":false}";
// 通过 Register 执行这一层的动作；顺着实参查输入来自哪里。
RevRuntimeAutomation.Register("mathab.start", "启动本地隔离的玩法对照，完成后读 mathab.state", options,
    // 保存本步得到的 json，下面的计算或调用以它为输入。
    json => StartRun(JsonUtility.FromJson<Args>(json)), owner: Owner);
// 通过 Register 执行这一层的动作；顺着实参查输入来自哪里。
RevRuntimeAutomation.Register("mathab.state", "只读当前对照是否完成、帧样本和规则、反馈摘要", empty,
    // 保存本步得到的 _，下面的计算或调用以它为输入。
    _ => _current == null ? new Dictionary<string, object> { ["finished"] = false, ["active"] = false } : _current.State(),
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    readOnly: true, owner: Owner);
// 保存本步得到的 _，下面的计算或调用以它为输入。
RevRuntimeAutomation.Register("mathab.cancel", "结束本轮采样并恢复模型时间设置", empty, _ =>
{
    // 先确认下一步要用的实例或数据是否实际取得。
    if (_current != null && !_current._finished)
```

[原始源码 · MathAbRun.cs 第 91–99 行](https://github.com/Yokino337088/RevGame/blob/5aeb3524f41207910c0a7fbadb80407abf533347/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/MathAbRun.cs#L91-L99)
