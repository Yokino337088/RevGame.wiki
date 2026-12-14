[📚 如何让DeepSeek帮你下围棋](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　分论 01　·　[RevGame 源码 8f6d012](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/)

## 🎮 让它陪我下还是替我下

🎮 如果你在「本地人机」里找了五分钟的托管按钮，恭喜，你已经把这块界面看得比写它的人还仔细了。程序专门写了一行代码，进本地局就把它藏起来。**决定云端能不能用的是一处设置，决定它替谁下的还有另一处开关。**

### 🔑 第一次打开，先认清两格字

大厅里点进围棋对战。如果先出现教学选择，处理完教学提示，再找「Agent设置」。模式页的这个按钮和对局里的设置入口都通向同一块面板。标题写着「DeepSeek Agent 设置」。你在这里交给游戏两样东西，一样回答「凭什么用这个账户」，另一样回答「想请哪个模型」。

![项目保存的设置页，密钥位置显示掩码](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/deepseek-credential-storage/windows-fixture.png)

> Windows 编辑器历史截图，来自[三端加密保存案例](https://github.com/Yokino337088/RevGame/wiki/DeepSeek-Key%E6%80%8E%E6%A0%B7%E5%9C%A8%E4%B8%89%E7%AB%AF%E5%8A%A0%E5%AF%86%E4%BF%9D%E5%AD%98)。图中填的是隔离测试用假值。看输入框和底下两个按钮，别抄图中的内容。

🧾 第一格填自己的 API Key，也叫密钥。真要试云端，先看 [DeepSeek 首次调用说明](https://api-docs.deepseek.com/zh-cn/)，从其中的开放平台入口登录并创建自己的密钥。它允许程序带着你的账户资格发请求。不要填聊天网站的登录密码，也别把密钥贴到讨论区给人「帮忙看看」。没准备实际调用，看到这里就能接着往下读。

第二格是模型名。这个版本在 [PvpAgentSettings.cs · L13-17](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/PvpAgentSettings.cs#L13-L17) 给的默认值是 `deepseek-flash`。先照原样用，别把产品介绍里带空格的展示名称抄进来。服务商可能调整名称和价格，试用前看一眼[模型与计费说明](https://api-docs.deepseek.com/zh-cn/quick_start/pricing/)。送进去的棋面和收到的答复都会产生用量。只回一个小数字，去信可装了整整一盘棋。

💡 先想清楚这台机器归谁用。按「保存并授权云端调用」会让程序以后还能恢复配置。借来的电脑、公共浏览器尤其要留意。密码框里出现小星星，证明旁边的人不容易看见你敲了什么。至于关掉再开能不能找回，要看下一个步骤有没有成功。

### 🧰 从按钮一路走到保存完成

看代码先认识两个字面值。`true` 表示是，`false` 表示否。名字后面的圆括号有时夹着好几样东西，用逗号隔开，程序会按约定顺序把它们交给下一位。同一段处理代码可以接到两种任务，靠这个是或否来区分。

🔬 [PvpAgentSettingsPanel.cs · L106-120](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpAgentSettingsPanel.cs#L106-L120)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 106  把界面上名为 enable 的点击交给下面的方法。
[RevButtonClick("enable")]

// … 以下接另一处节选 …
    // 112  普通客户端从输入框拿到密钥，网页版走上面的独立读取分支。
    string key = _key.text;

// … 以下接另一处节选 …
    // 114  第二个值传是，开始保存流程，按钮不用守在原地等。
    ApplyCloudSettings(key, true).Forget();

// … 以下接另一处节选 …
    // 120  这是另一个按钮的处理行，传空串和否，请求关闭与清除。
    ApplyCloudSettings("", false).Forget();
```

📦 游戏先把准备保存的内容装进一份临时配置。两端多打的空格会削掉，夹在中间的换行会被拒绝。密钥最长五百一十二个字符，模型名最长一百二十八个字符。启用时两格都得有内容。**这一步只查表格怎么填，服务商还没见过你的密钥。** 把一串随手打的英文填进去，完全可能通过这次检查，等真正联网才收到认证错误。

🔬 [PvpService.Agent.cs · L159-194](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L159-L194)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 159  新建一份临时设置，避免半成品覆盖正在用的设置。
var candidate = new PvpAgentSettings();
// 160  试填，叹号表示取反，填不成才进入下面的错误分支。
if (!candidate.TrySet(key, model, enabled, out string reason))
{
    // 162  把失败原因放进面板能读取的状态。
    AgentStatus = reason;
    // 163  结束这次操作，旧配置没有在这里被换掉。
    return false;

// … 以下接另一处节选 …
        // 171  等平台保存成功，再往下走。
        await PvpAgentSettingsStore.Save(candidate);
        // 172  把刚存好的密钥和模型交给运行中的对战服务。
        ConfigureAgent(candidate.Key, candidate.Model, true);
        // 173  现在才有依据告诉玩家下次可以恢复。
        AgentStatus = "Key 已加密保存，下次打开自动恢复";

// … 以下接另一处节选 …
    // 194  无论成功还是抛错，最后都要解除保存忙碌状态。
    AgentStorageBusy = false;
```

⏳ `await` 可以读成「这一步完成以后再接着办」。等待期间界面可能已经关了，[PvpAgentSettingsPanel.cs · L132-147](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpAgentSettingsPanel.cs#L132-L147) 会在回来后检查面板还在不在。别把关闭弹窗理解成撤销已经开始的存储。下次启动，[GameBootstrap.cs · L121](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L121-L121) 会请服务恢复本地配置。重新打开面板时，它也会等存储忙完，避免刚读到的旧值和你正输入的新值打架。

如果点完却显示无法确认保存，先查本机或浏览器能否持久保存，别急着换模型。反过来，看到「Key 已加密保存」也不用宣布联网成功。去看 [PvpAgentSettings.cs · L25](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/PvpAgentSettings.cs#L25-L25)，那里的就绪条件只有启用、密钥非空、模型名非空。**程序能把信寄出去和收信人认可你的身份，还有一次往返的距离。**

### 🪑 谁坐在哪边，由开局方式决定

```mermaid
flowchart TD
    A["围棋模式"] -->|本地双人| B["同一设备轮流操作"]
    A -->|本地人机| C["玩家黑棋 电脑白棋"]
    C -->|已启用云端| D["白方可以请求选点"]
    C -->|未启用| E["白方用本地程序"]
    A -->|联机| F["房间分配 MySide"]
    F -->|具备配置并点托管| G["代下自己的颜色"]
    G -->|停止托管| F
```

🖤 先走人机路线。选「本地人机 · 离线练习」，拿黑棋点一个空交叉点。如果第一次只有预览，再点同一点确认。新手配置会把第一次点击留给你看后果，[PvpService.cs · L1083-1093](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L1083-L1093) 里有这次提前返回。只有黑棋真的下完，轮次才会交给白棋。你一直换地方预览，对面只好一直欣赏你的鼠标走位。

🔬 [PvpService.cs · L209-214](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L209-L214)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 209  先记下对局在本机进行。
Mode = PvpConnectionMode.Local;
// 210  再记录另一边是不是由电脑负责。
IsComputerGame = computer;
// 211  问号前的条件成立就选黑方，否则此模式不固定个人棋色。
MySide = computer ? GoSide.Black : GoSide.Empty;

// … 以下接另一处节选 …
// 214  座位分好了才建立新棋局。
NewGame();
```

🌐 联机路线可以从「局域网联机 · 同一 Wi-Fi」跟朋友建好对局，或从服务器入口进入已匹配的棋局。双方先约好可以用助手。确认自己的棋色，再点「Agent托管」。切成「停止托管」表明代操作开关已开。此时如果轮到对方，助手仍然要等。对方没下就一直问模型怎么办，除了让账单长个儿，对棋局毫无帮助。

🔬 [PvpPanel.cs · L476-479](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpPanel.cs#L476-L479)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 476  读出连接模式，判断这一局是不是本地。
bool localGame = service.Mode == PvpConnectionMode.Local;
// 477  取反后决定显示，所以两种本地模式都看不到托管钮。
Show(_agent.gameObject, !localGame);
// 478  按房间当前允许的动作决定能否点击。
_agent.interactable = room.Allows(PvpRoomAction.Agent);
// 479  从房间取按钮文字，显示下一次点击会做什么。
Set(_agentLabel, room.AgentLabel);
```

🔎 **按钮没出现，先查模式。按钮出现却灰了，再查房间与授权。** [PvpService.RoomSnapshot.cs · L291-293](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.RoomSnapshot.cs#L291-L293) 把本地、没开局、已结束、缺少关键状态、未配置区分开。点下去后 [PvpPanel.cs · L258-265](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpPanel.cs#L258-L265) 会把当前开关翻转。服务还要独立核对能不能开，免得有人绕过界面，直接把人机局的黑棋也塞给电脑。

📱 两个人都想试托管时，先让一端保持手动，另一端开启。手动方走完，看对方是否只接管自己的颜色。等走回手动方，棋局应该留给这个人决定下一步。再让他也点开，才能观察连续轮转。这样分两步试，假如其中一端从头没拿到可用配置，第一轮就知道该检查哪台设备。

### 🧯 我想自己下，应该关哪一个

联机托管生效后，手动提交普通棋会被拦住。想抢救自己心爱的一角，先点「停止托管」，再看现在轮到谁。[PvpService.Agent.cs · L113-125](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L113-L125) 会取消当前等待，调整本方控制权。已经写进棋谱的招数仍然算数。你可以从下一次有权行动的位置继续，时间不会倒转。

💬 还有两种情况容易认错。点建议时，程序可能给你标一个位置，最终由你决定下不下。自动分析则可能在你考虑时显示形势。它们都可能用到云端。[PvpService.Analysis.cs · L53-84](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Analysis.cs#L53-L84) 里能看到，托管期间会挡住这条分析路径，恢复手动后条件满足就有机会再开。**停止托管只回答谁来动手。**

🔌 真想让游戏停止使用这份云端配置，回设置点「关闭云端并清除Key」。[PvpService.Agent.cs · L175-195](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L175-L195) 先关当前调用，再等本地存储删除。读到「清除失败」就重试并检查结果，尤其别在公用设备上把关窗当作收尾。清掉的是游戏保存的这份副本。若曾经公开过密钥，还要到开放平台处理泄露的那一把。

🧪 做一道不用联网的检查题。甲说「我点了保存，现在怎么还要我下黑棋」，乙说「我明明停了托管，怎么还有胜率更新」。先让甲看模式，人机执黑本来就要自己动手。让乙看设置，座位交还以后，分析功能可能仍有授权。两个人都看对了屏幕，差别只在于把哪一个开关当成了总电源。

### 🧭 再看一个很像托管的按钮

![历史对局里的建议与落点](https://raw.githubusercontent.com/Yokino337088/RevGame/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E5%9B%B4%E6%A3%8B%E5%AF%B9%E5%B1%80%E4%BC%98%E5%8C%96%E6%B5%8B%E8%AF%95/Agent%E5%BB%BA%E8%AE%AE%E5%92%8C%E8%90%BD%E7%82%B9.jpg)

> 2026 年 11 月 7 日围棋对局优化记录。把注意力放在助手给出的提示和棋盘上。旧版布局供辨认现象，当前按钮行为以源码为准。

👆 把手指放在「隐藏辅助」上，猜猜按下去能不能阻止云端替你下。沿 [PvpPanel.cs · L632-643](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpPanel.cs#L632-L643) 看，建议按钮走的是请求提示，显示开关走的是切换辅助。再往上找托管按钮，它把请求送到了控制座位的另一个方法。界面上的几颗按钮离得近，背后管的事隔得挺远。靠隐藏图标控制联网，跟闭上眼睛给电表省电差不多。

🔬 试着独立读一次决定棋色的代码。先在纸上把「电脑局」写成是，把「启用」写成是，再把「接管我的座位」写成否。程序用下面三行处理这几个答案。

🔬 [PvpService.Agent.cs · L110-243](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L110-L243)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 110  两个条件都满足，才把人机白方当作云端对手。
private bool UseCloudOpponent => IsComputerGame && AgentSettings.Enabled;

// … 以下接另一处节选 …
    // 242  电脑局取白方，其他情况看当前玩家自己的座位。
    GoSide side = IsComputerGame ? GoSide.White : MySide;
    // 243  两条途径有一条成立，就值得继续检查能否代下。
    bool active = UseCloudOpponent || AgentControlsHumanSeat;
```

把第一项改成否，后两项保留。现在授权还在，控制座位的开关没开，两个途径都不成立。再假设你进了联机房间，分到黑方，亲手打开托管。最后一项变成是，程序便拿着黑方身份继续检查。这就是程序员常说的「布尔值」，它只能取是或否。把每个开关各写一张纸，比在脑子里同时转三组条件轻松得多。

🧩 最后别漏掉「资格」和「时机」的区别。即使最后一行算出来是，离场、断线、终局或此刻该另一方走，都可能让这趟检查提前结束。判断一个账号为什么迟迟没发请求，先把你这台设备负责的颜色、当前轮次、连接状态记在纸上。下一篇开始，假设三项都对得上，打开这台设备真正要寄出的题目。

---

← [如何让DeepSeek帮你下围棋总论](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B%E6%80%BB%E8%AE%BA)　·　[回到目录](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　[02. 把九路棋盘变成一道选择题](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B02-%E6%8A%8A%E4%B9%9D%E8%B7%AF%E6%A3%8B%E7%9B%98%E5%8F%98%E6%88%90%E4%B8%80%E9%81%93%E9%80%89%E6%8B%A9%E9%A2%98) →
