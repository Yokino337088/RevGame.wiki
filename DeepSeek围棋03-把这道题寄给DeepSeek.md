[📚 如何让DeepSeek帮你下围棋](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　分论 03　·　[RevGame 源码 8f6d012](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/)

## 📮 把这道题寄给DeepSeek

📬 你刚给白棋列好选项。现在遇到一位特别热情的棋友，你问「几号」，他从布局讲到人生，末尾深情地说「总之要看情况」。人听了还能追问，游戏却没法把「看情况」摆在棋盘上。**接入 DeepSeek 的第一件事，是事先约定一张机器能读的答题卡。**

### 🧩 先读一封只有一行的回信

```json
{"actionIndex":7}
```

这里用到的写法叫 JSON。把大括号看作一张登记表。带双引号的英文是栏目名，冒号右边是填进去的值。`actionIndex` 就是「选项编号」。数字七没有套引号，表示它是整数。如果写成 `"7"`，拿到的就成了一段文字。人眼看来差两撇，后面核对格式的程序会把它们分开处理。

🧰 这张小表属于一个名叫 `choose_go_action` 的工具，可以读成「选择一项围棋行动」。工具调用是模型用约好的名字和参数，告诉应用它想做什么。在这个项目里，模型可以说想选第七号，**把第七号换成棋盘动作的那张表一直留在玩家这台设备上**。模型拿不到能让它直接修改棋局的遥控器。

先来拆去信。它分成寄往哪个网址、随信带哪些说明、正文写什么三部分。程序员把它们叫地址、请求头、请求体。下图把去信和回信画在一起。顺着箭头看一遍，留心谁知道密钥、谁知道棋盘。

```mermaid
sequenceDiagram
    participant S as PvpService
    participant P as GoAgentPosition
    participant R as DeepSeekGoRequest
    participant D as DeepSeek
    S->>P: 当前局面与棋色
    P-->>S: 题面和本机动作表
    S->>R: Start 传入设置和本手题目
    R->>R: BuildBody 拼消息与答题格式
    R->>D: POST 请求头带授权 正文带题目
    R-->>S: 先交还可查询进度的请求对象
    D-->>R: 稍后返回工具名称和参数
    S->>R: 完成后 ReadContent 读参数
```

### 🗣️ 正文里为什么要有两个人说话

📖 发给模型的消息分角色。系统消息写长期任务和行为要求，用户消息装这一手的题面。这位叫「用户」的发言者，在这里由程序代笔。你没有坐在键盘前输入「我执白」，游戏照样能把白方身份写进去。下次轮到它时，会重新组织当时的棋盘和候选，上一轮的编号不靠聊天记忆继承。

🔬 [DeepSeekGoRequest.cs · L219-220](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L219-L220)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 219  从配置取出模型名，配上这一手题目，组装并转成文本。
string serialized = BuildBody(settings.Model, position);
// 220  把完整文本交给发送方法，同时摘一份工具定义供出错时对照，末尾的否表示走选棋路径。
return Send(settings, serialized, ExtractSchema(serialized), false);
```

🔍 沿着 `BuildBody` 往下找。系统消息在 [DeepSeekGoRequest.cs · L53-64](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L53-L64)。它让模型先看哪块棋很危险，设想对方最强的应对，再比较角边和全局收益。到了收尾，先确认还有没有能改善结果的棋。只允许从本次候选里选一个编号。这样的文字能指导思路，**能不能下仍由候选表和本地规则负责**。

🔬 [DeepSeekGoRequest.cs · L272-282](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L272-L282)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 272  先准备一张说明工具允许填写哪些字段的表。
var parameters = new Parameters { properties = new Properties
{
    // 274  最小值写零，最大值用这张表的长度减一，含两端。
    actionIndex = new ActionIndexSchema { minimum = 0, maximum = position.CopyActionIds().Length - 1 }
} };
// 276  写明本次用的模型名。
var body = new Body { model = model,
    // 277  给工具装上参数要求，然后开始填写消息列表。
    tools = new[] { new Tool { function = new FunctionDefinition { parameters = parameters } } }, messages = new[]
{
    // 279  第一条告诉模型怎样权衡这盘棋。
    new Message { role = "system", content = SystemPrompt },
    // 280  第二条提供当下棋面、棋色和带编号的选项。
    new Message { role = "user", content = position.Prompt }
} };
// 282  把内存中填好的对象按 JSON 规则转成一整段文字。
return JsonUtility.ToJson(body);
```

🧮 接着上篇的角上提子题。盘上共有八十一个交叉点，三个有子，剩下七十八个在这个局面都可下，再加一次停手，共七十九项，允许从零到七十八。假如切换成人机对手，筛选只留下两个点，最大值就得改成一。**答题范围取决于这一次交出去多少项，写死成棋盘大小会凭空造出一堆空座位。**

### 📋 读一遍工具的规格表

下面是按源码字段重排的**教学缩写**，为了让你一眼看到结构，只展示工具定义和指定工具的部分。两项候选的例子允许选零或一。它没有完整消息和模型名，不能单独作为请求发送。

```json
{
  "tools": [{
    "type": "function",
    "function": {
      "name": "choose_go_action",
      "strict": true,
      "parameters": {
        "type": "object",
        "properties": {
          "actionIndex": {"type": "integer", "minimum": 0, "maximum": 1}
        },
        "required": ["actionIndex"],
        "additionalProperties": false
      }
    }
  }],
  "tool_choice": {
    "type": "function",
    "function": {"name": "choose_go_action"}
  }
}
```

🗂️ 方括号代表一排东西，英文叫数组。最外面的工具清单只摆一种工具。里面的规格表常叫 Schema。先读 `properties`，它说表上有哪些栏目。再读 `required`，它点名哪一栏不能空。最后读 `additionalProperties`，值为否表示不接受顺手加一栏长篇棋评。配合整数和上下限，答案该长成什么样已经很明确了。

同一个工具名怎么出现两遍？想象你去办事，第一处贴在墙上，介绍窗口有哪些业务，第二处印在你手里这张号票上，指定你去哪一个窗口。`strict` 表示要求服务按规格生成工具参数。项目把这种调用送往带 `beta` 的地址，能和 [DeepSeek 官方工具调用说明](https://api-docs.deepseek.com/zh-cn/guides/tool_calls/) 对上。读到这里仍要给坏答卷留一条退路。

🔬 [DeepSeekGoRequest.cs · L171-177](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L171-L177)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 171  选棋正文默认附带指定工具的要求。
public ToolChoice tool_choice = new ToolChoice();

// … 以下接另一处节选 …
// 173  这版项目使用关闭显式思考的设置，具体取值见上方定义。
public Thinking thinking = new Thinking();

// … 以下接另一处节选 …
// 175  将本次输出的计量单位上限定为一百二十八。
public int max_tokens = 128;

// … 以下接另一处节选 …
// 177  这个布尔字段默认是假，本次不要求边生成边分段返回。
public bool stream;
```

🧠 这里的计量单位叫 Token。模型会把文字分成小片来处理，数字、标点、词都可能占用。别把一百二十八读成一百二十八个汉字，更别读成一百二十八秒。关闭显式思考也是这个版本做出的请求设置，和玩家看到「正在思考」不冲突。后者只是说游戏正在等它选完。

### 🚚 Unity 怎么把信送出去

![设置截图中的模型名和密钥输入位置](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/deepseek-credential-storage/windows-fixture.png)

> 项目留存的 Windows 设置页，使用假密钥。对照下面的代码追两格内容，模型名进正文，密钥在发送时进授权头。

📨 在网上按约定送消息常用的协议叫 HTTP。这里使用有加密保护的 HTTPS，`POST` 表示这次要给指定地址交一份内容。Unity 是运行游戏的引擎，它提供了负责发送和接收的请求对象。看下面每次出现的 `result._request`，可以把它读作「眼下正在准备的这一封」。

🔬 [DeepSeekGoRequest.cs · L251-260](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L251-L260)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 251  判断是不是形势分析，问号后给分析地址，冒号后给选棋的 beta 地址。
string url = analysis ? "https://api.deepseek.com/chat/completions" : "https://api.deepseek.com/beta/chat/completions";
// 252  按上一步的地址建一个提交正文的请求。
result._request = new UnityWebRequest(url, "POST");
// 253  把文字按 UTF-8 编成字节，交给上传部分，中文棋面也能一起送走。
result._request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(serialized));
// 254  准备接收返回内容的缓冲区，等后面整体读取。
result._request.downloadHandler = new DownloadHandlerBuffer();
// 255  分析用十二秒，选棋使用独立的网络超时常量。
result._request.timeout = analysis ? 12 : RequestTimeoutSeconds;
// 256  不跟随跳转去另一个地址。
result._request.redirectLimit = 0;
// 257  告诉接收方正文用 JSON 写成。
result._request.SetRequestHeader("Content-Type", "application/json");
// 258  在授权头里放入约定前缀、空格和用户密钥。
result._request.SetRequestHeader("Authorization", "Bearer " + settings.Key);
// 259  真正启动发送，程序从这里开始等待网络结果。
result._request.SendWebRequest();
// 260  立即交回请求对象，供后续检查是否完成。
return result;
```

🔐 `Bearer` 是授权头里约定的前缀，后面留一个空格才接密钥。前面组装正文用的是模型名和题目，到了这一行才用到密钥。复述请求时只画出结构即可，别打印整封带头的信。调试自己写的游戏时，也别把开发者的公共付费密钥硬塞进每份安装包。这里让玩家自行授权，解决的是玩家自己的配置问题。

如果还没来得及发就出了异常怎么办？[DeepSeekGoRequest.cs · L244-266](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L244-L266) 先查配置就绪，再准备请求。准备或启动中途抛错，就把已经分配的请求清掉，接着把错误交给调用者。否则每次失败都可能留下一套没人再用的收发对象。清理跟把问题报告出去是两件事，两件都得做。

### 🪆 中文棋盘怎么塞进一行消息

先把两行棋面写在纸上。现在要把它放进一个叫内容的字符串里，字符串就是一段当作文字读的东西。网络正文有自己的书写规矩，文字里一旦混入双引号，读者就可能把句子中间的引号错当成了句尾。代码最后请统一的转换工具来处理这类特殊字符，程序员称这个过程为序列化。

```json
{"role":"user","content":"y=0:120000000\ny=1:000000000"}
```

🔠 这是只保留两行棋面的写法示例。反斜线和字母连在一起表示这里要换行。服务把外层登记表读完，取出消息内容，模型得到的就是两行文字。假如你在调试窗口看到了带反斜线的写法，先问当前看的到底是整份网络正文，还是拆开之后的内容。不要上来就把反斜线全删掉，删完两行很可能粘成一条贪吃蛇。

🧷 这种「一张表里藏着另一段文字」的写法还会在回信里再见一次。先认清外面的字段名，再取里面的值，你就能解释为什么网络记录里有很多引号，到最后的选点方法手里却只剩下一小段参数。

### 📊 同样在问棋，为什么另一个网址少了一截

🧭 沿 [DeepSeekGoRequest.cs · L224-235](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L224-L235) 看自动形势分析。它用普通的 `/chat/completions`，要的是可以读成结构化资料的文本。[DeepSeekGoRequest.cs · L186-198](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L186-L198) 设定了 JSON 对象形式，输出上限一百六十。选棋走 `/beta/chat/completions`，要的是指定工具调用。**同一把密钥能服务两个目标，收件时却要拆两种不同的信封。**

再看手动建议。[PvpService.Presentation.cs · L171-206](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Presentation.cs#L171-L206) 有机会调用与选棋相同的请求工厂，却把结果用来提示玩家。它还可能直接采用本地建议。抓到一次选棋工具调用，只能说明有程序想要一个选择。要分辨它有没有代你动手，就要看回信交给的是提示处理还是托管处理。光凭网址区分所有用途会漏掉这个交叉点。

🧪 最后做一道读信练习。现在表里只有两个位置，来信写了七。先核对送出的最大值有没有写成一。若写成七十八，查组装时到底用了哪份列表。若清清楚楚是一，下一站就去看本机如何拒收。不要把上限偷偷放宽来消灭报错，扩到再大也不会让桌上的两个选项长出第八个。

🔧 想核对真正送出的规格，还能沿 [DeepSeekGoRequest.cs · L285-295](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/DeepSeekGoRequest.cs#L285-L295) 看项目怎么摘取已经转成文字的工具定义。它在成品里找工具段的起止位置。为什么不只看填写前的对象？因为你在表格草稿上写了必填，交出去的打印件却可能漏了一栏。验打印件才知道对方实际看到了什么。如果连分隔位置都找不到，这个辅助方法只给一个空对象，此时也别贸然认定线上就一定没带工具。

---

← [02. 把九路棋盘变成一道选择题](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B02-%E6%8A%8A%E4%B9%9D%E8%B7%AF%E6%A3%8B%E7%9B%98%E5%8F%98%E6%88%90%E4%B8%80%E9%81%93%E9%80%89%E6%8B%A9%E9%A2%98)　·　[回到目录](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　[04. 回信到了先别急着落子](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B04-%E5%9B%9E%E4%BF%A1%E5%88%B0%E4%BA%86%E5%85%88%E5%88%AB%E6%80%A5%E7%9D%80%E8%90%BD%E5%AD%90) →
