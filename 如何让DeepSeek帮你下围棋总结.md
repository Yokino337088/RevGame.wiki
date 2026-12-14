[📚 如何让DeepSeek帮你下围棋](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　总结　·　[RevGame 源码 8f6d012](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/)

## 🧪 怎么证明这手棋真是它下的

🏁 两边电脑下完一盘，白棋赢了。有人说「DeepSeek 真强」，旁边有人小声问「你怎么知道刚才下棋的是它？」这位扫兴的朋友正好问到了整套程序最值得学的地方。**证明游戏下完、证明云端给过答案、证明游戏采用了那个答案，需要三份能对得上的材料。**

### 🔍 从一手有记录的棋开始

打开[真实双 Agent 逐手验收原件](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/%E8%BF%9B%E5%BA%A6%E5%90%8C%E6%AD%A5/DeepSeek%E7%9C%9F%E5%AE%9E%E5%8F%8CAgent%E9%80%90%E6%89%8B%E9%AA%8C%E6%94%B6-2026-11-07/DeepSeek%E7%9C%9F%E5%AE%9E%E5%8F%8CAgent%E9%80%90%E6%89%8B%E9%AA%8C%E6%94%B6_2026-11-07.html)。这是二〇二六年十一月七日的项目留档，用两份 Windows 独立客户端联网对局，模型请求走真实网络。浏览器如果展示的是网页源文件，用页面查找搜 `play_3_4`，也能定位到我们要读的第二手。下面把开头三行抄成容易看的样子。

| 棋谱序号 | 执棋方 | 动作 | 客户端等候 | 首次观察到数据 | HTTP |
| --- | --- | --- | --- | --- | --- |
| 1 | 黑 | `play_4_4` | 0.870 秒 | 0.856 秒 | 200 |
| 2 | 白 | `play_3_4` | 1.340 秒 | 1.312 秒 | 200 |
| 3 | 黑 | `play_5_4` | 0.815 秒 | 0.814 秒 | 200 |

📏 先把第一手摆在中央。第二手横坐标从四减成三，纵坐标仍是四，所以白棋落在它左边。第三手黑棋跑到了第一手右边。纸上现在从左到右是白、黑、黑。如果你画出上下三颗，回头检查横纵坐标的顺序。三行记录里没有哪一行让你去问模型「你还记得上局想落在哪吗」。

再看白的这一行。客户端第一次观察到数据比请求处理完早了零点零二八秒。[DeepSeekGoRequest.cs · L39-49](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L39-L49) 在检查进度时发现下载量大于零，才把当时读到的时间记下来。这里有程序何时来看一眼的影响，不能把这个差额说成模型写最后几个字花的时间。模型在远端思考多久，靠这两列也拆不出来。

### 🧨 最有用的材料，恰好是没通过的那一局

📉 同一份记录的基线里，十次网络往返全是成功状态，六份答卷却非法。诊断时反复见到模型选择已有棋子的 `play_4_2`。后来试过把可选名字一条条写进严格工具定义里，那次检查确认送出的八十个候选里没有被占用的位置，仍观察到了清单之外的名字。

这条证据很有价值。只看错棋，你可能以为是游戏把占用点放进去了。只看去信，你又可能以为严格格式一定挡得住。把两头放在一起看，才知道还得让本机亲自把答卷对回原表。**即使服务允许你把规则写在信里，执行动作的程序也得能独立说不。**

🔄 项目换成整数编号，限制范围，再在本机查同一份表。正式复测记录了五十九次真实请求，黑方三十次、白方二十九次，全部与提交的棋谱逐项匹配，记录里没有超时、非法响应或本地补救。两端最终指纹都是 `6631961973116224698`。这串数只属于那一盘，下一局换了棋谱，千万别拿它当兑奖号码。

![另一份客户端历史终局截图](https://raw.githubusercontent.com/Yokino337088/RevGame/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/%E8%BF%9B%E5%BA%A6%E5%90%8C%E6%AD%A5/DeepSeek%E7%9C%9F%E5%AE%9E%E5%8F%8CAgent%E9%80%90%E6%89%8B%E9%AA%8C%E6%94%B6-2026-11-07/20261107-111253-0ad8ea33/01-0dc457e4e7de4d0c8e50d4a26c3011b9.png)

> 2026 年 11 月 7 日，双端验收的另一份终局留档。两端结果应结合逐手表核对。文中数字来自历史报告，本系列没有新开付费对局。

🕰️ 还有一处会让细心的读者起疑。报告里五十五次落子、两次停手、两次确认，合起来正好五十九。今天按相同方式开局，为什么可能连确认按钮都等不到？版本往前走了。**旧报告证明当时那一局怎么结束，今天的结束条件得从今天的建局代码往下读。**

🔬 [GoCore.cs · L210-442](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L210-L442)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 210  这是创建比赛规则棋盘的入口，默认开启扩张。
public static GoCore CreateMatch(int komiHalfPoints, bool expansion = true)
{
    // 212  构造时第三个实参传真，这个位置控制自动计分。
    return new GoCore(komiHalfPoints, MatchPlacementLimit, true, expansion);

// … 以下接另一处节选 …
    // 399  连续停手达到两次，走进下面的计分分支。
    if (_passes == 2)
    {
        // 401  启动计分，后面还要分辨当前规则。
        BeginScoring();

// … 以下接另一处节选 …
    // 435  读取本局是否自动计分。
    if (AutomaticScoring)

// … 以下接另一处节选 …
        // 438  自动模式直接完成计分。
        FinishScoring();

// … 以下接另一处节选 …
        // 442  另一种规则才进入等待处理的数子阶段。
        Phase = GoPhase.Scoring;
```

沿 [PvpService.cs · L864-869](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L864-L869) 看，人机和这里的联机建局走比赛规则，同机双人另建规则盘。[GoCore.cs · L195-203](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L195-L203) 能核对第三个参数的含义。当前代码里仍然能看到助手处理确认的逻辑，这说明它能处理那种阶段，不能反过来证明每局都得走到那里。读项目时，先找是谁创建了这盘棋，再查分支，能少追许多根本不会触发的代码。

### 🧪 不开云端，先验证两件能算准的事

如果只是读课，到这里用纸就能完成两次检查。想在项目里核对，下面给已有开发环境的读者一条路。使用能打开开发调试面板的版本，进入九路围棋，等场景切换和配置加载完成。按键盘上的 F10，或在支持的触屏设备用三指打开 GM 面板。这里的 GM 就是项目提供的调试指令入口。普通发行版未必提供这些按钮。

| 在面板搜索完整名称 | 参数 | 用途 |
| --- | --- | --- |
| `测试/围棋/pvp.agent-schema-check` | 无 | 看两手示例实际生成的工具规格 |
| `测试/围棋/pvp.agent-check` | 无 | 在独立棋局检查选点、异常、取消和回退 |
| `围棋对战/状态` | 无 | 读当前对局的轮次、棋谱和连接 |
| `围棋对战/托管调用轨迹` | 无 | 对照代下记录和实际棋谱 |
| `围棋对战/返回大厅` | 无 | 自己的练习结束后退出对战 |

🔎 第一个例子，完整输入 `测试/围棋/pvp.agent-schema-check`，参数栏留空。[PvpAutomation.cs · L78-86](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAutomation.cs#L78-L86) 摆黑棋在中央，白棋在四、二，再给黑方出题。找 `expectedCount` 和 `wire`。这时空点七十九个，另有停手一项，所以八十个选项，最小零、最大七十九。**这里摆的是两手，前面角上提子的练习已经摆了三手。** 两个题目的答案差一很正常。

第二个例子，执行 `测试/围棋/pvp.agent-check`，同样不填参数。它用能控制何时返回、返回什么内容的替身代替远端网络请求。查看 `passed` 和说明文字。把答案安排成一直没到，才能稳定地问「重复检查时有没有又花一次钱」。故意安排它交一个不存在的坐标，才能每次都查本地救场。等真实模型碰巧出错，可比等公交车没谱多了。

🔬 [PvpAgentChecks.cs · L355-366](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAgentChecks.cs#L355-L366)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 355  让测试用的答复保持未完成。
response = new Response { Done = false };
// 356  检查一次，允许启动请求。
s.Poll();
// 357  把当前已发次数记下来。
int count = requests;
// 358  再给它一次更新机会。
s.Poll();
// 359  如果次数变多，就暴露了同一步重复发问的问题。
Assert(count == requests, "等待时不重复请求");

// … 以下接另一处节选 …
// 361  在等候中关闭这份练习配置。
s.ConfigureAgent("", "model", false);
// 362  检查在途对象是否已经被释放。
Assert(response.Disposed, "撤销云端授权取消在途请求");
// 363  现在故意让迟到的答复变成可读。
response.Done = true;
// 364  改开一盘新的本地棋局。
s.StartLocal();
// 365  让新棋局完成一次检查，给可能迟到的旧响应一次露面的机会。
s.Poll();
// 366  核对新棋谱仍从零开始。
Assert(s.Core.Sequence == 0, "旧请求不能污染重开棋局");
```

📎 两项检查的入口在 [GameGmCommands.TestActions.cs · L119-130](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.TestActions.cs#L119-L130) 和 [GameGmCommands.TestActions.cs · L239-241](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.TestActions.cs#L239-L241)，执行内容在 [PvpAutomation.cs · L78-100](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAutomation.cs#L78-L100)。可以对照[十一月九日固定局面复测](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/%E8%BF%9B%E5%BA%A6%E5%90%8C%E6%AD%A5/%E4%B9%9D%E8%B7%AF%E5%9B%B4%E6%A3%8BDeepSeek%E5%86%B3%E7%AD%96%E6%8F%90%E7%A4%BA%E5%A4%8D%E6%B5%8B_2026-11-09.html)。那次记录的云端请求数为零，验证了发送格式、气口、索引、提子预演和错误处理。它不能用来给模型棋力打分。上述两项指令本身无需真实密钥，也不用清掉自己的配置。已有云端授权的实局可能另有自动分析，想完全离线就别在已授权的实局里等待。

### 🧾 真有人代下，怎样在记录里认出来

```mermaid
flowchart TD
    A["确认本局和执棋方"] --> B["读托管调用轨迹"]
    B --> C{"本次记录是什么"}
    C -->|request_failed| D["查看原因 再查是否本地补救"]
    C -->|request_cancelled| E["核对离场或控制权变化"]
    C -->|response_valid| F["查同局下一序号的实际棋谱"]
    F --> G{"棋色 动作 坐标相符吗"}
    G -->|否| H["查预览 棋钟 同步或拒绝"]
    G -->|是| I["再比对双方同一步的状态指纹"]
```

🧭 在自己已决定使用云端的练习局里，先查「围棋对战/状态」。[PvpAutomation.cs · L374-386](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAutomation.cs#L374-L386) 能看到房间、自己的颜色、轮到谁、棋谱序号和状态指纹。再用「围棋对战/托管调用轨迹」。[PvpAutomation.cs · L87-88](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAutomation.cs#L87-L88) 返回当前配置是否就绪、当前请求工厂是否使用真实传输、记录以及棋谱。工厂就是负责创建请求的那段代码。**眼下接着真实网络，不代表历史上每一笔也都用了真实网络。** 最好开始前先记下已有记录，过程中别切换替身。

🔬 [PvpService.Agent.cs · L70-80](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L70-L80)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 70  最多保留五百一十二条，满了会进入淘汰分支。
if (_agentTrace.Count >= 512)
{
    // 72  移除最早的一条，别把这个列表当永久档案。
    _agentTrace.RemoveAt(0);

// … 以下接另一处节选 …
    // 76  记录当前已有的棋谱序号和列表编号。
    ["index"] = _agentTrace.Count + 1, ["baseSequence"] = Core?.Sequence ?? 0,
    // 77  同一条还会写谁在操作、结果类别及原因。
    ["side"] = _requestSide.ToString(), ["outcome"] = outcome, ["reason"] = reason,
    // 78  保存选中的动作名和客户端耗时。
    ["action"] = action, ["seconds"] = Math.Max(0, _clock.Elapsed.TotalSeconds - _requestStarted),
    // 79  保留等待预算与网络状态码。
    ["budgetSeconds"] = _decisionBudget, ["httpStatus"] = metrics?.HttpStatus ?? 0,
    // 80  补充响应大小、失败时的工具规格和首次观察到数据的时间。
    ["responseBytes"] = metrics?.ResponseBytes ?? 0, ["sentSchema"] = outcome == "request_failed" ? metrics?.SchemaJson ?? "" : "", ["firstByteSeconds"] = metrics?.FirstByteSeconds ?? -1
```

🔢 举个**教学对账例子**，记录时原序号为三，颜色白，结果是有效答复，动作写着 `play_0_1`。去本局棋谱找序号四，核对是不是白方普通落子，横零纵一。再看两端都走到第四步时的状态指纹。三处能接上，才有理由认领这手。记录自己的列表编号不能当棋谱序号，取消和失败也会记一条，列表还会淘汰旧项目。

遇到失败后棋局仍在推进，别把本地补救算进云端成功率。只有取消记录，先问是否刚按了停止或退出。只有有效答复迟迟没有下一手，查亮格有没有结束、提交是否被拒、服务器是否还在同步。结束练习，先停托管，再按需要关闭并清除自己的云端配置，最后返回大厅。调试信息只分享必要字段，别带密钥和请求头。

### 🌱 把这一课带到别的游戏

假设你要给一个背包小助手安排任务。玩家说「帮我把药放到快捷栏」。先在本机找出确实拥有、当前能用的药和可放的位置，把每一种允许的组合编号。给模型看名称、效果和使用目标，收回编号以后再看背包有没有变化。刚刚已用掉的那瓶药，哪怕模型说得天花乱坠，也不能重新冒出来。

🎒 到了执行这一步，调用玩家自己拖放时用的那条正式操作。检查快捷栏有没有更新，背包数量有没有按规则变化。若答案迟到或物品没了，可以停下来请玩家重新选择。围棋有棋钟，适合在授权范围内用本地策略接手。换成消耗稀有道具或花钱，猜一个替代决定的代价就变了。

**把可以做的事列清楚，让模型选，让游戏复核，最后用发生过的变化验收。** 回到左下角那颗黑棋，如果有人问「到底是哪一行代码让人工智能学会了提子」，你现在可以拿起纸，给他出一道七号题了。

---

← [05. 从一个数字到两块屏幕上的棋](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B05-%E4%BB%8E%E4%B8%80%E4%B8%AA%E6%95%B0%E5%AD%97%E5%88%B0%E4%B8%A4%E5%9D%97%E5%B1%8F%E5%B9%95%E4%B8%8A%E7%9A%84%E6%A3%8B)　·　[回到目录](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)
