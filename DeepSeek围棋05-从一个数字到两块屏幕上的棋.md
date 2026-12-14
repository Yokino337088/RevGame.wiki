[📚 如何让DeepSeek帮你下围棋](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　分论 05　·　[RevGame 源码 8f6d012](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/)

## ⚫ 从一个数字到两块屏幕上的棋

🎥 请看这段旧版人机对局。先把目光放在即将落子的交叉点上，再看白棋什么时候出现。如果把录像停在刚亮起来的地方，你愿意把这一步记进正式棋谱吗？

![人机对局先亮格再落白棋](https://raw.githubusercontent.com/Yokino337088/RevGame/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E5%9B%B4%E6%A3%8B%E5%AF%B9%E5%B1%80%E4%BC%98%E5%8C%96%E6%B5%8B%E8%AF%95/%E4%BA%BA%E6%9C%BA%E5%8E%8B%E5%8A%9B_%E4%BA%AE%E6%A0%BC%E4%B8%8E%E7%99%BD%E6%A3%8B%E8%90%BD%E4%B8%8B.gif)

> 2026 年 11 月 7 日人机压力测试留存动图，展示预览与落地的先后。动画能说明显示顺序，无法识别这一手由本机还是云端选出。

**亮格只代表有个准备下的位置。** 接下来我们把视角切到程序内部。从角上那道题出发，假设轮到白棋，拿到的动作是普通落子，横坐标零，纵坐标一。联机白方和人机白方都可能拿到这个动作，却要走两段不同的路。把它们在纸上画成两根线，到正式提交处再合拢。

### 🚦 拿到答案后，第一处分岔

🔬 [PvpService.Agent.cs · L347-359](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L347-L359)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 347  把已经读懂的动作名记入轨迹，此时还没有改棋盘。
TraceAgent("response_valid", "", selected.Id);
// 348  取完答复就释放网络对象。
_agentRequest.Dispose();
// 349  清掉请求引用，后面持有的是选出来的行动。
_agentRequest = null;
// 350  保存从请求开始到现在的等待时长。
AgentLastSeconds = _clock.Elapsed.TotalSeconds - _requestStarted;
// 351  清掉上一次失败的原因。
AgentLastFailure = "";
// 352  连续失败次数归零。
_consecutiveFailures = 0;
// 353  只有人机局里的普通落子会进入这一段预览。
if (IsComputerGame && selected.Kind == GoAction.Play)
{
    // 355  把动作中的横纵坐标交给白棋预览队列。
    QueueComputerPlacement(selected.X, selected.Y);
    // 356  更新状态，告诉上层已经选好落点。
    AgentStatus = "Agent 已选定落点";
    // 357  这一趟先到这里，免得同一手又在下面提交。
    return;
}
// 359  联机代下或其他动作把种类、棋色和两个参数交给统一提交入口。
bool accepted = SubmitActor(selected.Kind, side, selected.X, selected.Y);
```

📋 看看最后一行带了什么。到了这里，那个编号七已经完成使命。它在原来那张表里找到一项，取出「下棋」、横坐标、纵坐标，再配上本机负责的颜色。对面即使完全不知道这张候选表长什么样，也能看懂「白棋下在零、一」。**两台电脑需要就发生了什么达成一致，没必要各自再问一次模型。**

这也解释了为什么「模型回了七」本身不能写成一份能重放的棋谱。下次搜索算法改了，同样的局面可能换一批候选，七可能变成另一手，甚至根本没有七号。记录动作和坐标，把临时选择还原成稳定的游戏语言，后面才有办法重走当时那一步。

### 💡 先看人机白棋怎样亮格

🔬 [PvpService.Computer.cs · L112-115](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L112-L115)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 112  记住准备落子时用的是哪一个棋局对象。
_previewPosition = Core;
// 113  把横纵坐标压成一个点号，方便画面找到它。
_previewPoint = y * GoCore.BoardSize + x;
// 114  用现在的时间加上预览长度，记下最早可以落子的时刻。
_previewDue = _clock.Elapsed.TotalSeconds + PreviewSeconds;
// 115  改动显示用的版本，提示界面有新情况。
Revision++;
```

🧮 在九路棋盘，纵坐标乘九再加横坐标。白棋选零、一，就排在点号九。假设此刻游戏内部计时读到二十秒，[PvpService.Computer.cs · L11-13](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L11-L13) 的预览长度是零点八秒，最早到二十点八秒才进入下一步。中途屏幕能画出光，规则盘上那一格仍然可以是空的。这里变动的显示版本和棋谱序号承担着不同的任务。

🔬 [PvpService.Computer.cs · L121-128](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L121-L128)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 121  从当前局面取预览点号。
int point = ComputerPreviewPoint;
// 122  没有有效点、暂时不能动或时间还没到，就继续等。
if (point < 0 || !CanAct || _clock.Elapsed.TotalSeconds < _previewDue)
{
    // 124  不满足执行条件，本轮就到此为止。
    return;
}
// 126  清掉预览对旧棋局的引用。
_previewPosition = null;
// 127  用负一表示队列里没有待落点了。
_previewPoint = -1;
// 128  把点号还原成坐标，再请白棋按普通规则行动。
ApplyComputer(GoAction.Play, point % GoCore.BoardSize, point / GoCore.BoardSize);
```

🔢 这里的百分号叫取余数。拿九个一排去摆九号点，前面刚好挤满一排，第二排前面空了零个位置，所以横坐标零。两个整数相除只取整排数，纵坐标一。换成二十三号点，能摆满两整排，还多五个位置，坐标就是五、二。现在你能把一枚棋子从两把尺换成一个号，又原样换回去了。

还有个很不起眼的保护。[PvpService.Computer.cs · L31](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L31-L31) 用对象身份判断这次预览是不是还挂在当前棋盘上。中途换了一份棋局，即使上面摆的黑白子肉眼看起来一样，旧预览也会读成负一。检查时间到了以后又先把队列清掉，再执行落子，这样下一轮来检查的同事就不会把同一张小票再结一次账。

### 🧑‍⚖️ 真正办落子手续时，先在副本上走

🪪 手动玩家和托管都要过这扇门。手动入口 [PvpService.cs · L878-892](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L878-L892) 会先防止托管期间再动手，接着把动作交给相同的提交逻辑。服务检查房间是否还在同步，棋色是否有效，联机时是不是这台设备自己的座位。即使你能构造一个漂亮的白方坐标，坐在黑方这边也无权替对手签字。

🔬 [PvpService.cs · L913-931](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L913-L931)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 913  询问规则，这种动作需不需要算棋钟。
bool timedAction = GoCore.UsesClock(action);
// 914  用当前时间减去本手起点，换成毫秒，非计时动作记零。
long elapsed = timedAction && Core.Phase == GoPhase.Playing ? (long)(Math.Max(0, _clock.Elapsed.TotalSeconds - _turnStarted) * 1000) : 0;
// 915  临到提交再看轮到这一方时是否已经耗尽时间。
if (timedAction && Core.Phase == GoPhase.Playing && side == Core.Turn && _goClock.IsTimedOut(side, elapsed / 1000.0))

// … 以下接另一处节选 …
    // 918  如果确实到时，动作改成超时。
    action = GoAction.Timeout;
    // 919  清掉本来打算下的横坐标。
    x = -1;
    // 920  纵坐标也作废，不能一边超时一边落子。
    y = -1;

// … 以下接另一处节选 …
// 927  拷贝现有规则状态，准备先推演。
var next = Core.Clone();
// 928  在副本尝试整步动作，取回规则给出的结果。
if (!next.TryApply(action, side, x, y, out GoPlayResult result))
{
    // 930  失败就把具体原因放进状态。
    Status = result.Error;
    // 931  当场退回，不在原棋盘上硬塞一颗子。
    return false;
```

⏳ 还记得上一章给请求留的八成时间吗？假如答卷来得很险，预览又占掉一点时间，正式提交时已经过线，这里能把原本想走的落子换成超时。因此事后核对不能只数「动作记录增加了一条」，还得检查新增记录的种类。你看到模型选得很漂亮，裁判却举了超时牌，这两件事可以同时为真。

⚪ 继续假设时间够。在副本上，白子摆到角上黑子的最后一口气。裁判按 [GoCore.cs · L298-357](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L298-L357) 检查轮次、边界、占用，提走无气的黑棋，再看白棋自己的气和过去的局面。现在副本上白棋多了一颗，黑棋少了一颗。原盘还没换。正是有了这两份状态，程序才能同时写出走之前和走之后的指纹。

🔬 [PvpService.cs · L933-934](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L933-L934)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 933  生成一条棋谱，带上新序号、执行方、动作类型和两个参数。
var move = new PvpMove { sequence = next.Sequence, side = (int)side, kind = (int)action, x = x, y = y,
    // 934  连同本手耗时，记录原局面和推演结果各自的指纹。
    elapsedMs = elapsed, before = Core.StateHash.ToString(), after = next.StateHash.ToString() };
```

### 🌐 有了棋谱条目，该交给谁

```mermaid
sequenceDiagram
    participant A as 本方 PvpService
    participant R as 副本 GoCore
    participant S as 对战服务器
    participant B as 另一端
    A->>R: TryApply 先推演
    R-->>A: 新序号和结果指纹
    A->>S: GoRelayCommand 发送游戏动作
    Note over A: 等待同步 不能凭发出就宣布落子
    S-->>A: 返回房间棋谱更新
    S-->>B: 同步房间棋谱
    A->>A: 检查历史或增量并应用
    B->>B: 用本端规则核对并应用
```

📡 上图只画服务器模式。注意这是两趟不同的网络往来。前面发给 DeepSeek 的是题面，收到的是选择。这一趟发给游戏服务器的是棋谱动作。你的朋友无需知道密钥，服务器也不用从一篇棋评里猜「左上再往下一点」到底在哪。看看命令里写的字段就能把两趟分清。

🔬 [PvpService.cs · L937-942](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L937-L942)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 937  记下正在等服务器同步。
_awaiting = true;
// 938  把正在等的序号保存下来，供回包时对照。
_pendingSequence = move.sequence;

// … 以下接另一处节选 …
// 940  通过游戏连接发出棋谱的身份和动作信息。
_server.Send(new GoRelayCommand { Sequence = move.sequence, Side = move.side, Kind = move.kind, X = x, Y = y,
    // 941  附带耗时和前后指纹，这个动作的附加文本留空。
    ElapsedMs = elapsed, PreviousHash = move.before, ResultHash = move.after, Payload = "" });
// 942  仍在等待也可能返回真，因此不能把返回真当成双方确认。
return _awaiting || Core.Sequence >= move.sequence;
```

🔁 对面送回的可能只有新的一步，也可能带着完整历史。只给变化的部分叫增量。[PvpService.cs · L610-642](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L610-L642) 先看本地是否有足够的前文。你才读到第三手，别人只寄来了以第五手为基础的消息，中间缺页就得补。完整历史也得核对前面已经承认的部分，旧的短记录不能把一盘正下着的棋倒带。

收到相同序号怎么办？[PvpService.cs · L760-781](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L760-L781) 会比较已经记下的动作。内容相同就不再落一遍，内容冲突则报错。[PvpService.cs · L666-674](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L666-L674) 根据等候的序号有没有被追上，决定是否还在等。网络消息有时会重复，棋盘上的白子却不该因此有一对双胞胎。

🏠 局域网和本机走另两条路。[PvpService.cs · L944-952](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L944-L952) 在局域网先尝试把消息发给对方，发送失败就退出，成功后继续在本端应用。远端从 [PvpService.cs · L489](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L489-L489) 进入自己的应用流程。纯本机省掉发送。局域网本机调用发送成功也不能替对方宣称它已画好画面，想确认同步，仍要两边对照。

### 📖 哪一行才真正改变了棋局

最后一道检查在 [PvpService.cs · L1002-1046](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L1002-L1046)。新序号得恰好接在当前后面，出发指纹一致，耗时合规。程序拿一份棋钟副本推进时间，再在棋盘副本重走动作。如果算出来的结果与记录中的目标指纹不同，这一步到此止步。这样即使消息来自另一台电脑，本机仍然能自己验算。

🔬 [PvpService.cs · L966-979](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L966-L979)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 966  先拿到核对通过的新棋盘和新棋钟，失败则不执行下方写入。
if (!TryPrepareMove(Core, _goClock, move, out GoCore next, out GoClock nextClock, out reason))

// … 以下接另一处节选 …
    // 969  校验没通过就退回，后面的正式写入只发生在成功路径。
    return false;

// … 以下接另一处节选 …
// 975  让当前对局正式指向核对后的那份棋盘。
Core = next;
// 976  棋钟也跟着切到与这一步配套的状态。
_goClock = nextClock;
// 977  把本步加入实际棋谱。
_moves.Add(move);
// 978  从眼下开始计算下一轮的用时。
_turnStarted = _clock.Elapsed.TotalSeconds;
// 979  清掉旧选择，免得把上一手的光标当成新指令。
SelectedPoint = -1;
```

🎨 到了画面这一头，[PvpBoardView.cs · L168-175](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpBoardView.cs#L168-L175) 分开传递亮格位置、落地位置和动画进度。[PvpBoardView.cs · L277](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpBoardView.cs#L277-L277) 才从棋盘读实际棋色。[PvpService.Computer.cs · L134-142](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L134-L142) 还会比较真实落子计数是否变化，再登记落地效果。这样一来，停一手有棋谱却不会从天上掉下一颗白棋。动画长短也不需要写进围棋规则里。

### 🧾 拿四手棋当场对账

把练习局的变化写在纸上。头三手摆好时，黑方有两颗，白方一颗，两边都没提过子。第四手白棋下在左下角的上方。如果看到白棋加了一颗就停止检查，你会漏掉最能暴露问题的那颗黑棋。把下面这两行分开读，先猜再对。

| 时刻 | 棋谱序号 | 盘上黑子 | 盘上白子 | 白方累计提子 | 轮到 |
| --- | --- | --- | --- | --- | --- |
| 回答通过，尚未应用 | 3 | 2 | 1 | 0 | 白 |
| 按练习题正式走完的推演 | 4 | 1 | 2 | 1 | 黑 |

🔢 两行盘上的棋子总数相同，都是三颗。这是特意挑这道题的另一个原因。若把「盘上棋子变多」当成自动下棋的成功条件，你会冤枉这步提子。仔细看，旧黑子腾出的地方现在是空的，白棋落在它的上方。检查坐标时，千万别把被吃的位置写成新落子的位置。

再用一支不同颜色的笔，把序号和轮次圈起来。[GoCore.cs · L673-687](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L673-L687) 的接受方法递增序号，落子规则还会把下一轮交给另一方。这样下一轮服务再来检查，刚才负责白棋的助手就会停下来。对面黑方若也开启了托管，它会根据同步后的局面独立出下一道题。**看起来两台机器一直聊得很开心，实际上一手结束后，是轮次把发问权交给了另一台机器。**

🔎 这张表是把固定题继续正式走完的纸上推演。项目原来的提示词检查只做到预演提子，还专门检查原棋局没有被改动。读到那里看到序号还在三，当然是对的。你是在检查负责出题的程序能否安分守己，还是检查正式落子能否生效，决定了你究竟期待哪一行。

🧪 给自己留一道排错题。两端都走到第四步，棋谱都写着白棋下在零、一，局面指纹也对得上，偏偏一边屏幕还显示角上的黑棋。优先查那一端是不是在回看旧步、有没有读最新棋盘、画面数据有没有更新。反过来，如果一端仍停在第三步，先查房间同步。光调白棋掉下来的速度，没法帮网络把缺的那一页送到。

---

← [04. 回信到了先别急着落子](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B04-%E5%9B%9E%E4%BF%A1%E5%88%B0%E4%BA%86%E5%85%88%E5%88%AB%E6%80%A5%E7%9D%80%E8%90%BD%E5%AD%90)　·　[回到目录](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　[如何让DeepSeek帮你下围棋总结](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B%E6%80%BB%E7%BB%93) →
