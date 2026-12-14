[📚 如何让DeepSeek帮你下围棋](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　分论 04　·　[RevGame 源码 8f6d012](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/)

## 📬 回信到了先别急着落子

⏰ 还剩十秒。你把棋交给助手，心里默念「快点快点」。第八秒，它决定不等了。翻开网络代码，超时明明写着六十五秒。到底是谁偷偷拨快了表？

先把三只钟分开。网络那只管一次请求可以等多久，助手那只管这一手值得等多久，棋盘那只管你还有没有资格继续走。**愿意等多久和还能活多久是两道题。** 比赛的钟一直在走，游戏得给本地补救和提交留出机会。

### ⏱️ 一秒检查好多次，会不会发好多封信

看 [PvpService.Agent.cs · L240-257](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L240-L257)，程序先认自己负责的颜色。离场、已经结束、联机断开、普通对弈轮到别人，都不能继续本次代下。接着它找桌上有没有已经寄出去的请求。计算机里常用 `null` 表示这里没有对象。你可以把这个变量当成一个只能夹一张快递单的小夹子。

🔬 [PvpService.Agent.cs · L294-340](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L294-L340)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 294  夹子里没单据，才考虑新开一笔请求。
if (_agentRequest == null)

// … 以下接另一处节选 …
    // 322  题目准备好后记下起始时刻，后面拿它计算等待。
    _requestStarted = _clock.Elapsed.TotalSeconds;

// … 以下接另一处节选 …
    // 327  抄下本次授权和操作所处的代次。
    _requestGeneration = _agentGeneration;
    // 328  再抄下这次具体替哪一方问。
    _requestSide = side;
    // 329  发起请求，保存返回的对象，下次更新用它查进度。
    _agentRequest = AgentRequestFactory(AgentSettings, _agentPosition);

// … 以下接另一处节选 …
// 338  如果请求还没完成，就走下面的提前返回。
if (!_agentRequest.IsDone)
{
    // 340  本轮检查结束，夹子里的单据继续保留。
    return;
```

🎞️ 因而画面更新很多次，完全可以只问一次。请求对象的 `IsDone` 取自 Unity 对下载是否已结束的判断。没结束时暂时交还控制权，下一轮再来。结束也可能是出错结束。就像你在物流页面看到「已结束」，点开详情还有可能是「包裹退回」。

### 🧮 把那八秒算出来

从 [GoClock.cs · L82-90](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoClock.cs#L82-L90) 看，棋钟先扣掉这手已经用掉的时间，主时间还有就看主时间，用完后看当前读秒段剩余。读秒可以先理解成主时间耗尽后规则另给的一小段思考时间。这里不会把所有未来可能用的读秒段一股脑儿相加。

🔬 [PvpService.Agent.cs · L41-326](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L41-L326)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 41  单次决策预算的上限是六十秒。
private const double DecisionDeadlineSeconds = 60;

// … 以下接另一处节选 …
            // 324  先分辨现在是不是普通对弈阶段。
            _decisionBudget = Core.Phase == GoPhase.Playing
                // 325  普通对弈按读到的余量取八成，至少零点零五秒，最多六十秒。
                ? Math.Min(DecisionDeadlineSeconds, Math.Max(.05, _goClock.PeekRemaining(side, _requestStarted - _turnStarted) * .8))
                // 326  其他阶段直接采用六十秒这条上限。
                : DecisionDeadlineSeconds;

// … 以下接另一处节选 …
    // 263  已花的时间达到或者超过预算，就进入失败处理。
    if (_agentRequest != null && _clock.Elapsed.TotalSeconds - _requestStarted >= _decisionBudget)
    {
        // 265  记录等待预算用尽，不再靠这一封信决定本手。
        AgentFailure("达到本手等待预算");
```

🔢 读这一长行有个小窍门，先算最里面的一对括号。假设刚轮到你时还有十二秒，切到托管前想了两秒，读出来就只剩十秒。取八成是八秒。和零点零五比，取大的，还是八。和六十比，取小的，还是八。换成一百秒，八十会压到六十。网络原本肯等六十五秒，也轮不到它拍板了。

倘若只余很短一瞬，最低等待值也不会给比赛续命。[PvpService.Agent.cs · L281-290](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L281-L290) 在执行本地补救前还看棋钟。真到时就取消等待，提交超时动作。程序在更新时检查时间，实际发现越线的时刻可能比预算稍晚。**八成是留出余地的做法，不能保证任何情况下都抢得回来。**

### 🪪 回信写对了七号，先查这是不是它的题

🧠 想象你刚取消托管又立刻打开。棋子原地没动，轮到的还是你。只看棋盘，上一封信仿佛完全合用，可你已经撤回过一次授权。再想另一个极端，刚重开一局，双方又把前三手摆得一模一样。只对照手数，也分不清这两次委托。

🔬 [GoAgentPosition.cs · L68-68](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L68-L68)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 68  当前棋局必须存在，棋谱序号和状态指纹也要同时吻合。
return core != null && core.Sequence == _sequence && core.StateHash == _hash;
```

🔬 [PvpService.Agent.cs · L333-345](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L333-L345)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 333  核对题目是否匹配、代次是否改变、请求颜色是否仍是这一方，任一出错就作废。
if (!_agentPosition.Matches(Core) || _requestGeneration != _agentGeneration || _requestSide != side)
{
    // 335  一次性收走旧题和请求。
    CancelAgent();
    // 336  结束这一趟，不继续拆信。
    return;

// … 以下接另一处节选 …
// 342  到这里才从已结束的网络请求取出内容。
string content = _agentRequest.ReadContent();
// 343  交给出题的同一个对象认领行动。
if (!_agentPosition.TryReadAction(content, out GoAgentAction selected))
{
    // 345  认不出就报告拒绝原因，让统一的错误分支接手。
    throw new GoAgentRequestException(_agentPosition.RejectionReason(content));
```

📇 指纹是把很多对局资料算成一个方便比较的数。[GoCore.cs · L165-185](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L165-L185) 把棋面历史、轮次、阶段、停手、提子等都算进去。同样一盘黑白子，换个人走，意义就可能不同。代次则像办事窗口重新发的号牌。[PvpService.Agent.cs · L222-234](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L222-L234) 取消时让号牌往前走，终止请求、清空题目和旧的补救标记。它们分别防的是局面变了和委托变了。

```mermaid
flowchart TD
    A["PollAgent 有在途请求"] --> B{"题目仍匹配吗"}
    B -->|否| C["CancelAgent 作废旧请求"]
    B -->|是| D{"达到等待预算吗"}
    D -->|是| E["AgentFailure 标记本地补救"]
    D -->|否且仍能行动| F{"代次与棋色正确且已完成吗"}
    F -->|尚未完成| G["留到下一轮检查"]
    F -->|代次或棋色变了| C
    F -->|可以读| H["ReadContent 再查原表"]
    H -->|格式或编号错误| E
    H -->|有效| I["交给预览或提交"]
```

### 📬 拆一封完整到足够看清层次的回信

下面是按接收类写的教学样例，省去与本例无关的元数据。故意把参数里面的引号保留下来。先从最外层开始读，每找到一层就把手指移到下一行，别跳到七就急着宣布成功。

```json
{
  "choices": [{
    "finish_reason": "tool_calls",
    "message": {
      "tool_calls": [{
        "type": "function",
        "function": {
          "name": "choose_go_action",
          "arguments": "{\"actionIndex\":7}"
        }
      }]
    }
  }]
}
```

🔬 [DeepSeekGoRequest.cs · L315-331](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L315-L331)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 315  把网络返回的整段文字还原成可以逐层取字段的答复对象。
Reply reply = JsonUtility.FromJson<Reply>(_request.downloadHandler.text);
// 316  分析要正常文本结束，代下要工具调用结束。
string finish = _analysis ? "stop" : "tool_calls";
// 317  要求恰好一份答复，并核对结束原因。
if (reply?.choices == null || reply.choices.Length != 1 || reply.choices[0]?.finish_reason != finish)

// … 以下接另一处节选 …
// 325  进入消息，取出工具调用清单。
ToolCall[] calls = reply.choices[0].message?.tool_calls;
// 326  只收一次调用，类型和函数名也必须对得上。
if (calls == null || calls.Length != 1 || calls[0].type != "function" || calls[0].function?.name != "choose_go_action")

// … 以下接另一处节选 …
// 331  将工具里的参数字符串交给下一层，外面的信封到此为止。
return calls[0].function.arguments;
```

🪆 注意最内层那串反斜线。外层读完，里面拿到的是 `{"actionIndex":7}` 这段文字。`choices` 里的一份答复、`tool_calls` 里的一次调用、行动表里的第七号，分别属于三张表。别拿七去找第八份答复，也别去普通聊天正文里搜第一个出现的数字。前面要是写着「九路围棋」，你就可能捞到一个完全无关的九。

🔬 [GoAgentPosition.cs · L275-309](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L275-L309)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 275  空白或者长度超过四千零九十六个字符的内容，先挡住。
if (string.IsNullOrWhiteSpace(content) || content.Length > 4096)

// … 以下接另一处节选 …
// 280  用固定的文字模式核对整份参数，取出编号那一段数字。
var match = System.Text.RegularExpressions.Regex.Match(content, "^\\s*\\{\\s*\"actionIndex\"\\s*:\\s*(\\d+)\\s*\\}\\s*$");

// … 以下接另一处节选 …
    // 283  尝试把这串数字转成整数，转成了才拿它查表。
    return int.TryParse(match.Groups[1].Value, out int index) && TryGetAction(index, out action);

// … 以下接另一处节选 …
// 308  编号必须从零起且小于本表长度，否则拿到空值。
action = index >= 0 && index < _actions.Count ? _actions[index] : null;
// 309  确实取到一项才能向外报告成功。
return action != null;
```

🚧 看看旁边的兼容分支 [GoAgentPosition.cs · L285-302](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L285-L302)。如果没走通单个索引的匹配形式，程序还会尝试读取旧的动作名字 `actionId`，逐一比对本手已有选项。它不能借此自造一个坐标。阅读时要分清项目今天要求模型填写的字段，和本机仍愿意辨认的旧写法。

### 🧫 用四份坏答卷找出哪一步丢了分

把允许的范围固定在零和一，其他条件都不动。第一次只把结束原因换成普通聊天的正常结束。消息就算恰好写着「我选零号」，也走不到查表那一步。选棋代码约定收工具调用，收到了一篇作文，就该先查是不是拿了分析用的正文去请求，又让选棋代码来拆。

🧩 第二次改回正确的结束原因，把同一个工具复制成两份。两份都选零也要拒绝。也许有人会想，相同就取第一份呗。这样做等于替对方补了一条没有商量过的规则。下回两份不同时，到底先下哪个？在读回信时把次数限制住，后面的程序就只需要处理一个决定。

第三次只给数字套上引号，不附带旧名字。那个看起来像密码的长表达式叫正则表达式，可以当成给文字挖好形状的模具。它容许一些空白，数字的位置却要求一串数字，外面多出一对引号就套不进去。此时也找不到可信的旧动作名，最后仍会拒绝。第四次写一个非常长的正整数，哪怕形状对，转成程序能容纳的整数时也可能失败。

🔍 这四道题还有个共同前提，网络已经成功。若连回信都没取到，先读 [DeepSeekGoRequest.cs · L308-314](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L308-L314) 的分类。四〇一和四〇三在这里归入认证失败，先查账号与密钥。四〇二去看额度。四二九说明服务在限制请求频率，继续猛点只会增加麻烦。五百及以上这条分支归到服务端错误。不要把每一种红字都翻译成「模型棋力不够」。

🌐 再往前一步，如果连有效的网络状态码都拿不到，[DeepSeekGoRequest.cs · L335-350](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L335-L350) 会尝试从错误文字区分等待过久、网址名字解析不了、证书问题或其他连接故障。此时还没有一张可供检查的答卷。先让通信恢复，再查提示词。碰到证书错误也不要把验证关掉来求个绿勾，你正准备送出的是能动用自己账户额度的凭据。

### 🛟 失败了，谁来接手

![项目人机白方落子前的亮格](https://raw.githubusercontent.com/Yokino337088/RevGame/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E5%9B%B4%E6%A3%8B%E5%AF%B9%E5%B1%80%E4%BC%98%E5%8C%96%E6%B5%8B%E8%AF%95/%E4%BA%BA%E6%9C%BA%E5%8E%8B%E5%8A%9B_%E7%99%BD%E6%A3%8B%E8%90%BD%E5%AD%90%E5%89%8D%E9%AB%98%E4%BA%AE.jpg)

> 2026 年 11 月 7 日人机压力测试的预览画面。正常选点和本地补救都可能走进这一步，光看亮格不能判断请求是否成功。

🧪 给只有两项的题硬塞一个七。若强行用七除以二取余数，得到一，这一手貌似就合法了。可模型根本没说选一。这样干会把一次错误包装成模型的决定，往后分析棋力和成功率全乱。项目让查表失败显露出来，专门交给另一条路径处理。

🔬 [PvpService.Agent.cs · L89-101](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L89-L101)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 89  记录请求失败和原因，趁请求还在读取相关指标。
TraceAgent("request_failed", reason);
// 90  连续失败数加一。
_consecutiveFailures++;
// 91  达到三次就启动下面的冷却。
if (_consecutiveFailures >= 3)
{
    // 93  从当前时刻往后六十秒，代下暂用本地策略。
    _cooldownUntil = _clock.Elapsed.TotalSeconds + 60;

// … 以下接另一处节选 …
// 97  释放这次请求。
_agentRequest?.Dispose();
// 98  清空引用，后续不会再读它。
_agentRequest = null;

// … 以下接另一处节选 …
// 100  记住要补救的是哪一步。
_fallbackSequence = Core.Sequence;
// 101  再记住该由谁来走这一步。
_fallbackSide = _requestSide;
```

🔧 [PvpService.Agent.cs · L379-400](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L379-L400) 里按情况分工。扩张挑本地方案，数子确认走确认路径，人机白方用本地搜索排队。联机普通对弈先看上一手是否停手，若是就也停手，否则尝试本地提示的第一项，没有提示再停。助手没交卷时，本地程序也得遵守当前阶段和座位规则。

注意两个时刻。预算检查发现超时，后面条件满足时，本轮就可能走到补救。拆信中途抛出错误，走到方法末尾的异常处理，往往要等下一轮。拿到有效动作后 [PvpService.Agent.cs · L347-352](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L347-L352) 会释放请求并清零连续失败数。**答卷有效就会清零，棋谱此时还不一定写进去了。**

🚪 最后演一回主动离开。[PvpService.cs · L1232-1244](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L1232-L1244) 先取消代下、清分析，再开始退出连接。[DeepSeekGoRequest.cs · L354-361](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L354-L361) 会中止并释放请求。假设你是房间管理员，此刻最不该做的就是「网络没等完，热心地替走一手」。人已经走了，取消要作废这次委托，失败补救则以委托仍然有效为前提。把这两件事分开，重开时才不会平白收到上一盘棋的回礼。

---

← [03. 把这道题寄给DeepSeek](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B03-%E6%8A%8A%E8%BF%99%E9%81%93%E9%A2%98%E5%AF%84%E7%BB%99DeepSeek)　·　[回到目录](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　[05. 从一个数字到两块屏幕上的棋](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B05-%E4%BB%8E%E4%B8%80%E4%B8%AA%E6%95%B0%E5%AD%97%E5%88%B0%E4%B8%A4%E5%9D%97%E5%B1%8F%E5%B9%95%E4%B8%8A%E7%9A%84%E6%A3%8B) →
