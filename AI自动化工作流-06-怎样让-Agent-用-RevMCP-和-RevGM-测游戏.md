🎮 「从大厅开一局无尽，确认隔离测试局已经就绪，再原路回大厅。」人听得懂，Unity 可没法直接执行这句话。**Agent（能读工程、调工具和核对结果的 AI 助手）把目标拆成动作和判据，RevMCP 递交工单，RevGM 或业务处理器在真实游戏里干活。** 游戏回传的字段决定是否过关。

- 🗺️ [工程架构图和每层职责](#ai-ready-architecture)
- 📝 [先写验收条件，再接测试接口与 RevGM](#acceptance-contract)
- 🔬 [章回就绪实例、时序图与可执行计划](#shared-ready-check)
- 🧪 [真实输入、失败用例与退出清理](#coverage-and-cleanup)
- 🔌 [第一次绑定和运行 RevMCP](#using-live-game-tools)

| 谁上场 | 在 RevGame 里做什么 |
| --- | --- |
| Agent | 读当前需求和源码，确认目标、真实入口和前置，写可复跑的计划，查失败及清理 |
| RevMCP | 通过 MCP（让 Agent 发现并调用工具的接口协议）暴露当前编辑器、运行时、GM 和项目显式登记的外部工具，执行计划与断言 |
| RevGM | 登记并执行开发调试命令。例如「无尽/进入测试局」调用真实 `GameFlow` 建立固定种子的隔离局 |
| RevRuntimeAutomation | 把游戏能力登记成明确的参数和结构化回执。例如 `endless.state` 可读出 `screen`、`transitioning`、`isolated` 字段 |

工具和业务的交接都有源码可查。在 Editor Play 时，RevMCP 可以借编辑器桥把运行态请求交给游戏。在独立开发测试包中，按目标平台用运行时桥连当前实例。 [RevMCP 入口及运行方式](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md) · [无尽注册与真实入口](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs)

<a name="ai-ready-architecture"></a>

## 🧭 适合 AI 自动化的工程架构是什么

📌 新增架构与章回示例按 RevGame `55cf8e46` 的源码核对。切换版本或测试实例后，先读实际注册再照着练。

> 写完了一个需求之后，必须要为这个需求预留好用于测试的接口，然后再用RevGM来调用这些测试接口，提供给RevMCP和AI来进行对应的自动化测试

🎯 把这段话落到日常开发，**测试入口、GM 指令、可以检查的结果和收尾方式，都跟功能一起交付。** 开工时就先写好通过条件。比如玩家说「要能下棋」，你先和他约定「落在合法空格后出现所选棋子，手牌少一张，点占用格时原棋和手牌都保住」。等写完功能再问该怎么验，最容易只剩一张看上去挺正常的截图。 [框架的验收契约](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/.codex/skills/revolution-framework/references/automation-integration.md#L15)

📮 **测试接口是项目留给验收的一扇小门。** 背后还是游戏自己的流程、规则和状态。RevGM 是门牌，登记完整命令名、参数和用途。人工从 GM 面板使用这扇门，AI 通过 RevMCP 找到同一个命令。RevRuntimeAutomation 可以另外登记一条只读窗口，把实际状态用字段交出来。于是玩家、人工调试和 AI 都有一条清楚的路，出了问题也知道该去哪个地方查。

### 🗺️ 工程架构图

~~~mermaid
flowchart TD
    Player["玩家的鼠标或触屏"] --> UI["Unity 输入与 RevUI 面板"]
    Human["开发者的 GM 面板"] --> GM["RevGM 命令注册表"]
    Agent["AI Agent<br/>准备、执行、断言和清理"] --> MCP["RevMCP<br/>发现、调用、编排和回执"]
    MCP -->|target=gm 按完整命令名| GM
    GM --> Test["项目测试接口<br/>受控准备、动作、查询和复位"]
    Test -->|复用正式入口| Business["GameFlow / Service / Logic<br/>流程与玩法规则"]
    UI -->|玩家操作| Business
    MCP -->|UI 用例走真实输入| UI
    Business --> State["游戏真实状态<br/>棋盘、手牌、进度、当前域"]
    State --> Snapshot["只读快照<br/>读实际业务和就绪条件"]
    Snapshot --> Runtime["RevRuntimeAutomation<br/>注册结构化查询与 Schema"]
    MCP -->|target=game 调用| Runtime
    Runtime -->|返回字段交给断言| MCP
    Agent -->|在编辑器工作时| CLI["RevCLI --mode live"]
    CLI --> Editor["Unity 编辑器<br/>导入、编译、进出 Play"]
~~~

🔍 从下往上读图更好懂。**真正改棋盘的规则只放在业务层。** 面板接收输入，流程负责切换，服务决定这手棋能否提交。断言在回执上实际读棋盘、手牌和进度。GM 不需要自己发明一套“测试落子规则”，AI 也不用把每个界面和字段名猜一遍。开发者需要补的是足够窄、能重复调用的测试接口。 [RevGame 的业务分层](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8411-Revolution%E6%8E%A8%E8%8D%90%E6%80%8E%E6%A0%B7%E5%86%99%E6%B8%B8%E6%88%8F%E4%B8%9A%E5%8A%A1) · [界面与规则如何分工](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8403-%E7%95%8C%E9%9D%A2%E5%92%8C%E4%B8%9A%E5%8A%A1%E5%90%84%E7%AE%A1%E4%BB%80%E4%B9%88)

🎮 两条入口测的内容有所不同。**验玩法规则时，GM 可以准备一局，再调用与玩家共用的服务。验界面时，从真实按钮或指针进去。** GM 帮你站到关卡门口，按钮能不能被点到还得亲手或用输入工具验。按钮被全屏遮罩挡住时，直接调服务照样可能成功，玩家在屏幕上却一颗棋也下不去。测试目标写清楚，失败才知道属于接线还是规则。 [RevGame 的实际指针输入](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Automation/Input/GamePointerInput.cs) · [进场画面和可操作状态怎样核对](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%9808-%E4%B8%BA%E4%BB%80%E4%B9%88%E5%85%B3%E5%8D%A1%E5%BC%80%E4%BA%86%E8%BF%98%E4%B8%8D%E8%83%BD%E9%A9%AC%E4%B8%8A%E8%90%BD%E5%AD%90)

![项目既有游戏实录，大厅、加载和准备回合依次出现](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/chapter-entrance.gif)

🎞️ 这段是 RevGame Wiki 已发表的第三章实录。你可以看到按钮按下、加载遮挡出现、棋盘和手牌落屏。图里的可见顺序，正是后面把一次进场拆成**接单、就绪、交还玩家操作**三个判据的依据。具体章回另外从该次业务回执核对。 [原始游戏画面与准备门禁复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%9808-%E4%B8%BA%E4%BB%80%E4%B9%88%E5%85%B3%E5%8D%A1%E5%BC%80%E4%BA%86%E8%BF%98%E4%B8%8D%E8%83%BD%E9%A9%AC%E4%B8%8A%E8%90%BD%E5%AD%90)

### 🧱 每一层在项目里该放什么

| 工程位置或职责 | 适合放的代码 | 自查问题 |
| --- | --- | --- |
| 🏁 `GameFlow` 和启动装配 | 进关、退场、准备、开始流程，装配和清理当前玩法域 | 离开该玩法后，哪些异步工作和资源要跟着结束？ |
| ♟️ `Service` / `Logic`、业务模型 | 规则和状态提交，例如校验落点、扣牌、保存 | 从玩家入口和受控测试入口走，是否用到同一份规则？ |
| 🖱️ `UI`、`View`、输入 | 收按钮、触屏与拖动，把业务结果显示出来 | 面板关闭后，玩法数据的负责人还明确吗？ |
| 🧪 `Bootstrap/Diagnostics` 等项目诊断入口 | 选隔离数据、接测试接口、登记命令和只读查询 | 是否能说明入口的前置、参数、实际返回结果和复位方式？ |
| 🤖 RevMCP 计划 | 发现目标、调用、等待、比较实测、执行 `finally` | 换到同一版本另一台机器，拿同一份契约还能验吗？ |

🔗 **目录跟业务所有权走。** 独立写一个测试接口就够了，别为了 GM 让面板直接暴露一串可任意修改的字段。常规用例应当复用现在的 Service、Logic 或流程门面。只有难以复现的专门条件，例如固定种子、模拟一次资源准备失败，才放到有门禁的开发夹具里。夹具负责准备这些条件，真实业务照样负责判断该交付什么结果。 [项目诊断的装配与注销](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L154) · [真实业务交付案例](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-07-%E6%80%8E%E6%A0%B7%E6%8A%8A%E6%96%B0%E5%8A%9F%E8%83%BD%E6%8E%A5%E6%88%90%E5%8F%AF%E9%AA%8C%E6%94%B6%E7%9A%84%E6%B5%81%E7%A8%8B)

<a name="acceptance-contract"></a>

## 📝 开工先填一张验收表，写完功能照表交付

📋 **把「测一下」翻译成具体到能判错的条件。** 比如远征准备回合，先写明你打算从隔离大厅进哪一章、第几回合，准备哪一张牌，从哪个入口落子，读哪个格子的结果。然后给失败留一个真正会被拒绝的输入，例如已占用的格子。这样写服务的时候会自然想到要保留拒绝原因、相应的状态查询，以及最后怎样退出。

| 先写哪一列 | 用 RevGame 的落子举例 |
| --- | --- |
| 🏠 开始状态 | 空闲大厅，测试进度和玩家日常进度隔离。指定章回，等到可操作，记录实际手牌和目标格。 |
| 🎮 正常操作 | 选定当前手牌，沿业务落子入口或实际玩家输入落到合法空格。 |
| 🧪 成功时能看到什么 | 目标格出现这颗棋。以本次读到的手牌总数为起点，恰好消耗一张，所选牌编号也从手里消失。 |
| 🧱 拒绝时能看到什么 | 拿另一张牌试放到占用格。真实规则返回失败或给出拒绝提示，之前的棋子和当前手牌数都保持原样。 |
| 🚪 退出时要交还什么 | 从正式入口回大厅，等场景切换结束。需要核对资源所有权时，再读本局对象、引用或监听的清理情况。 |
| 🔁 重进用什么数据 | 回大厅后重新准备同样的条件。新一局重新查当前牌编号、目标格和 UI 控件。 |

🔬 **测试接口尽量做到动作和查询分开。** 准备接口能开隔离测试局，动作接口能提交或请求一件事，查询接口只读实际数据，清理接口能在安全范围内重复收尾。刚开始可以写在同一个诊断类，按职责区分方法即可。比如点击开始后先让流程受理，再用只读查询报告当前状态。这样自动化可以等待真正的完成，不用为了等画面而重复按按钮。

🎚️ **固定的是会影响这条判据的输入。** 测第一次落子，用同一章节、同一准备阶段和合法点，读当前手牌作为基线。怀疑随机抽牌影响复现时，再固定种子。测「手牌少一张」要比自己的前后值。测「当前已能落子」要验准备阶段、面板、棋盘和可操作门禁。测试想覆盖真实触屏，还要核对点下去的控件和实际焦点。每加一个固定条件，都应该能回答它是为了排除哪一种干扰。 [回归怎么写判据](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-05-%E6%80%8E%E6%A0%B7%E8%AE%A9%E5%9B%9E%E5%BD%92%E6%B5%8B%E8%AF%95%E7%9C%9F%E7%9A%84%E4%BC%9A%E5%88%A4%E5%8D%B7) · [真实手牌、棋盘和合法落点的只读入口](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/StoryAutomationCommands.cs#L47)

### 🛠️ 先找到业务动作，再把它登记成 GM

🧩 以 RevGame 的 `RevGame/跳转章回` 为例。项目在已有的开发态注册点使用 `RegisterCommand`，它内部接 `RevGM.Register` 并跟踪注销。处理函数先确认测试进度隔离，再取章节和回合、校验导表中确实有这个章回，最后调用 `GameFlow.EnterChapterRoundForDevelopment` 走真实准备流程。接单后只返回 `accepted`。关卡是否加载好，需要另问真正的就绪接口。 [跳转章回和章回就绪的实际注册](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.CampaignTesting.cs#L25) · [项目对 RevGM.Register 的封装](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.cs#L585) · [真实开发态进章回流程](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossDevelopment.cs#L43)

~~~csharp
RequireIsolatedCampaignTest();                          // 只在允许的测试进度造局。
int chapter = args.Int(0), round = args.Int(1);           // 读取注册声明中的章节、回合。
ValidateTestRound(chapter, round);                      // 先查导表中的实际章回。
var flow = RevServices.GetRequired<GameFlow>();          // 取得这个工程在用的流程服务。
if (!flow.EnterChapterRoundForDevelopment(chapter, round))
{
    throw new RevGMUsageException(flow.LastError);      // 使用实际失败原因。
}
return "accepted";                                      // 进场请求已受理，稍后查询状态。
~~~

👀 **给使用者留齐一份命令说明。** 至少有完整命令名、用途、参数类型和顺序、测试前置、接受回执、拒绝表现、完成时读什么、最后怎么回到安全状态。示例把实际能执行的一组参数写出来，比如 `RevGame/跳转章回 1 1`。用户在 Play 的 GM 面板输入这个名字，AI 在 `rev_discover` 找到同名能力。这里的两个参数来自声明的 `RevGMArg.Int`，当前桥给它们的字段名是 `arg0` 和 `arg1`。其他项目打开自己的实际注册看，按发现出来的类型和名称传参。 [GM 参数 Schema 与执行回执](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs#L145)

🔐 **能发现这条命令，前提是目标实例允许它。** RevGame 的开发接口由启动处登记，结束时走解绑。需要隔离进度的敏感夹具在处理函数里也会检查自己的前置。测试包和发布用游戏分别核对实际能力。发现的确认字段只是说明这个调用要求什么参数，权限仍由项目、环境和本次明确的任务决定。不要把一个调试工具变成能随意写玩家档案的通用入口。 [启动和销毁时成对处理诊断](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L154) · [主线程、Play、Schema 和确认字段的校验](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs#L164)

<a name="shared-ready-check"></a>

## 🔬 一份就绪判定，两种用法

📬 **玩家看见棋盘和手牌，还要等游戏真正交还操作。** 单看当前场景叫什么，也许它还在加载；单看面板显示，也许剧情还在挡输入。RevGame 的 `CampaignRoundReadiness` 同时看切场、目标章回、准备阶段、面板和棋盘，Boss 关还要等相应的视图资源。把这些条件集中到同一个查询，人工和 AI 就不用各猜一次。 [CampaignRoundReadiness 和真实准备门禁](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.CampaignTesting.cs#L120)

~~~csharp
// 人工调试端，输出能直接读懂的状态文字。
RegisterCommand("RevGame/章回就绪",
    "只读目标章回的 loading、ready、not-target 或当前阶段",
    args => (string)CampaignRoundReadiness(args.Int(0), args.Int(1))["status"],
    RevGMArg.Int("章节"), RevGMArg.Int("回合"));

// AI 轮询用的结构化端，读取同一份状态。
RevRuntimeAutomation.Register("campaign.round.ready", "只读指定章回的真实准备状态，可等待 ready=true",
    roundSchema, json =>
    {
        var args = JsonUtility.FromJson<CampaignRoundArgs>(json);
        return GameGmCommands.CampaignRoundReadiness(args.chapter, args.round);
    }, readOnly: true, owner: Owner);
~~~

🧰 两段代码分别来自项目的 GM 注册和结构化注册。第一段把两个位置参数交给同一查询，取 `status` 给人看。第二段先按 `roundSchema` 接受带名字的整数参数，反序列化后调用同一查询，返回含 `ready`、`chapter`、`round` 等字段的状态。**`readOnly: true` 让执行器可以反复问这个查询。** `owner` 让退出时能把该模块的能力成组注销。开新局、扣手牌、切场之类的动作有副作用，测试计划每次有意提交一次，再等查询回执。 [GM 端就绪入口](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.CampaignTesting.cs#L39) · [结构化就绪查询及字段 Schema](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/StoryAutomationCommands.cs#L45) · [只读注册和注销接口](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs#L96)

### ⏳ 从接单到可操作，再到归还现场

~~~mermaid
sequenceDiagram
    actor AI as AI 或开发者
    participant M as RevMCP
    participant G as RevGM
    participant F as GameFlow
    participant Q as 章回就绪查询
    AI->>M: 先发现目标实例的能力
    M->>G: 跳转章回，指定章和回合
    G->>F: 检查隔离并提交真实准备流程
    G-->>M: accepted
    loop until ready 或达到时限
        M->>Q: 只读查询目标章回
        Q->>F: 读取当前流程和可操作条件
        Q-->>M: loading 或 ready，加上实际章回
    end
    M-->>AI: 核对目标已就绪，保留真实字段
    M->>G: finally 返回主界面
    G->>F: 退出当前域
    M-->>AI: 回读大厅和切换状态
~~~

🎮 把图里的步骤搬进计划之前，先用 RevCLI 在原工程进入隔离 Play，确认你接管的是一份空闲测试局。单独读 `story.state` 核对 `isolated=true`，再读 `endless.state` 确认大厅和切换状态。本项目这一路径的命令发现顺序见下方的「先找对游戏」。需要从头接线的同学，可以按新手路线的第 5 站准备。**计划运行后，断言失败也会尝试执行 `finally`，所以接管和隔离在提交计划前先确认。** [新手路线和隔离 Play 准备](https://github.com/Yokino337088/RevGame/wiki/%E6%96%B0%E6%89%8B%E5%AD%A6%E4%B9%A0%E8%B7%AF%E7%BA%BF-%E4%BB%8E%E7%AC%AC%E4%B8%80%E6%AC%A1%E8%90%BD%E5%AD%90%E5%88%B0%E4%BA%A4%E4%BB%98%E4%B8%80%E9%A1%B9%E6%94%B9%E5%8A%A8) · [story.state 的注册](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/StoryAutomationCommands.cs#L45)

🧪 下面是章回路径的练习。把对象交给 `rev_run` 的 `plan` 参数。第一步核对大厅，第二步只提交一次 GM 并核对接单文字，第三步等真实可操作并核对两项编号。`finally` 先等待已有切换停稳，然后走项目的正式归还入口，再确认大厅已稳定。这个例子回答「确实能进指定回合，也能回来」。想验落子，把输入和盘面核对接在就绪之后。 [计划执行与清理回执](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/workflow.py#L81) · [正式返回大厅入口](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs#L126)

~~~json
{
  "name": "隔离远征进场和退场",
  "steps": [
    {
      "target": "game", "action": "endless.state",
      "expect": [
        {"path": "/data/screen", "equals": "Home"},
        {"path": "/data/transitioning", "equals": false}
      ]
    },
    {
      "id": "request", "target": "gm", "action": "RevGame/跳转章回",
      "arguments": {"arg0": 1, "arg1": 1},
      "expect": [{"path": "/data/message", "equals": "accepted"}]
    },
    {
      "id": "ready", "target": "game", "action": "campaign.round.ready",
      "arguments": {"chapter": 1, "round": 1},
      "until": {"path": "/data/ready", "equals": true, "timeoutSeconds": 60},
      "expect": [
        {"path": "/data/chapter", "equals": 1},
        {"path": "/data/round", "equals": 1}
      ]
    }
  ],
  "finally": [
    {
      "target": "game", "action": "endless.state",
      "until": {"path": "/data/transitioning", "equals": false, "timeoutSeconds": 60}
    },
    {"target": "gm", "action": "RevGame/返回主界面"},
    {
      "target": "game", "action": "endless.state",
      "until": {"path": "/data/transitioning", "equals": false, "timeoutSeconds": 60},
      "expect": [{"path": "/data/screen", "equals": "Home"}]
    }
  ]
}
~~~

![已发表的 RevGame 远征准备画面，可核对棋盘和手牌](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/chapter-ready.png)

🖼️ 这是 Wiki 已发布的准备回合画面，用来认识要等什么。截图能证明棋盘和手牌画出来了。本轮到底在哪个章、哪个回合、操作门禁是否释放，要分别从该次查询回执读。通过后还要看 `cleanup`，确认退出这一侧也有证据。 [既有准备画面与对应案例](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%9808-%E4%B8%BA%E4%BB%80%E4%B9%88%E5%85%B3%E5%8D%A1%E5%BC%80%E4%BA%86%E8%BF%98%E4%B8%8D%E8%83%BD%E9%A9%AC%E4%B8%8A%E8%90%BD%E5%AD%90)

<a name="coverage-and-cleanup"></a>

## 🧪 还要补三件事，才交得出靠谱的自动化

### 🎮 按要回答的问题选入口

🔎 **“没有调查，没有发言权”**。收到「玩家点了牌却没反应」，先要确认究竟是按钮没收到输入、棋盘未就绪，还是规则拒绝了落点。查纯规则时，可以用隔离输入走同一份服务，再比原始棋盘和手牌。查真实触屏时，先用 `ui.dump` 找到这一轮的控件，再按当前注册的输入走点击或拖动，读实际命中和业务后置。**同一需求可以有两个测试，分别回答两种问题。** 否则看到规则用例通过，就容易误以为实际按钮也接好了。 [真实 UI 与指针输入路径](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Automation/Input/GamePointerInput.cs) · [从规则到界面的验证方式](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8410-%E6%80%8E%E6%A0%B7%E9%AA%8C%E8%AF%81%E4%B8%80%E6%AC%A1%E6%94%B9%E5%8A%A8%E7%9C%9F%E7%9A%84%E7%94%9F%E6%95%88)

![项目已发表的升星操作完成画面](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/drag-committed.png)

🖼️ 这张图来自实际拖牌案例，能看到松手后棋盘呈现的结果。练同一类操作时，再用前后读数核对扣牌、星级和目标格。若只想定位遮挡问题，可以在截图前保留当前命中的控件，避免切完场又用上一局的编号去点。 [真实拖动与确认升星的回执](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%9809-%E6%8B%96%E7%89%8C%E9%A2%84%E8%A7%88%E6%80%8E%E6%A0%B7%E5%8F%98%E6%88%90%E7%9C%9F%E6%AD%A3%E5%8D%87%E6%98%9F)

🧩 **同一条测试可以分几层跑。** 纯规则适合先做离线回归。跨场景、手牌能不能真的被点到，放在 Unity Play 里验。打包以后又多了资源、屏幕尺寸、输入设备和启动方式，要到目标测试包上发现真实能力再选对应入口。一个可复用的计划保存的是「怎样做、读哪些值、怎样收尾」，连的是这次启动的 Editor 或 Player。报告写出用的是哪一份版本和宿主，旁人才能复测。 [不同设备的验证口径](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-08-%E6%80%8E%E6%A0%B7%E5%9C%A8%E4%B8%8D%E5%90%8C%E8%AE%BE%E5%A4%87%E4%B8%8A%E6%8A%8A%E7%BB%93%E6%9E%9C%E6%B5%8B%E5%87%86)

### 🧯 故意让它失败一次，才知道测试会不会判错

🧪 正例通过后，在自己的隔离测试计划副本里，只把章回示例的目标断言 `/data/chapter` 的预期改成 `2`。跳转参数仍是第一章第一回合，`until` 仍然等待同一局就绪。这一轮应先拿到真的准备状态，再在核对章号时出现 `AssertionFailed`。翻到 `cleanup`，确认测试失败之后也回到了大厅。把预期改回 `1` 后复跑正例。**这个训练只改计划中的期望值，游戏规则和真实数据仍沿原入口运行。** [错误断言仍然清理的执行器测试](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/Revolution.RevMCP/tests/test_revmcp.py#L117)

📋 常见的失败有三个不同现场。**预检阶段缺少动作或者参数不合规**，先修注册、绑定或 Schema，实际变更还没开始。**接单后等不到终态**，看 `until` 的最后一次读数和错误原因，比如准备权限被门禁拦住。**终态读到了但字段对不上**，按 `expect` 的实际值找发生差异的业务环节。若回执是切场中途掉线，先重新确认实例和当前状态，再决定下一步。对会改变状态的动作盲目重试，可能让原局的证据消失。 [预检、等待、断言和清理顺序](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/workflow.py#L15)

### 🧹 把生命周期也写进验收

🚪 **这次用例借来的东西，由这次用例归还。** 测试局退出属于业务收尾，平时玩家也会走 `GameFlow.ReturnHome`。和业务域有关的计时器、事件订阅、异步请求与资源引用，沿各自的域和所有者一并收起来。全局诊断工具退出时注销临时登记，保留下一次还会用到的全局服务。跟着已有域的清理路径接测试，也就不用另写一套规则来强行把棋盘设回零。 [场景退出的项目入口](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs#L126) · [宿主诊断注册及注销](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L154)

🛟 `finally` 会尝试清理，每一步仍要读回执。正式退回大厅可能需要等待。只读回执说已经到大厅，再看切场有没有结束。用例还动过画质、测试种子、输入状态或隔离开关时，把需要还原的原值留在本轮上下文里。若机器断开导致清理失败，把这条失败记在正例结果旁，先恢复已知状态，再运行下一轮。重进时要换新的 UI 编号和实际牌号，下一轮才算拥有独立的起点。

📌 **每次交付给别人一条可以复跑的证据链。** 最短的记录可以用下面这个样子。测试过程如果使用 GM 造局，要在记录里写明真实操作从何处开始。保留一张玩家实际看到的画面可以解释操作发生在哪儿，盘面、扣牌和退出规则仍然用字段交卷。 **“真理的标准只能是社会的实践。”** 一个计划能在原场景重复运行，故意写错又确实会报出第一处偏差，才说明验收契约已经连到实际业务了。 [交接实战和验收证据](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-07-%E6%80%8E%E6%A0%B7%E6%8A%8A%E6%96%B0%E5%8A%9F%E8%83%BD%E6%8E%A5%E6%88%90%E5%8F%AF%E9%AA%8C%E6%94%B6%E7%9A%84%E6%B5%81%E7%A8%8B)

~~~text
版本 / 实例 / 隔离前置
玩家入口和正式的 Service 或 GameFlow 方法
测试接口、完整 GM 名、参数及拒绝原因
受理回执 / 就绪查询 / 真实输入 / 可核对的状态差
一次正例结果、一次拒绝测试的证据
finally 做过什么、退出后读到了什么、怎么重进复跑
~~~

✅ **验收前最后过一遍。** 人工可以从 GM 面板读到并运行同名指令，AI 能通过 RevMCP 发现它，格式和默认参数符合实际注册。正例有真实状态差，失败用例给明确证据，退出能确认清理。代码里只实现当前验收所需的最小接口。以后补需求，沿着这份结构补业务和判据，新同事接过来看源码和回执就能动手。 [框架完整的设计与交付定义](https://github.com/Yokino337088/RevGame/blob/55cf8e4605f1c1501811ec1a8ecf68332a5615a0/.codex/skills/revolution-framework/references/automation-integration.md#L15)

<a name="using-live-game-tools"></a>

## 🔌 先找对游戏，再看菜单上有什么

1. 打开目标 Unity 工程，等待编辑器就绪。**在有多个项目或 Player 时，先对准你正要测的那个。** Revolution 插件首次调用 `rev_bind` 时，传 `RevGame_Client/UnityProject/RevGame.Unity` 的绝对路径。后续复用已确认的常驻连接。通用 MCP 客户端可从 Unity 菜单 `Revolution.Tools/AI/RevMCP 控制台` 复制配置，也可参照仓库样例填入两个绝对路径。 [项目连接约定](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/connection.md) · [客户端配置样例](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/examples/mcp-config.example.json)
2. 用 `rev_discover` 看本次真正可用的动作。可按 `target`、`query` 搜，再用 `offset` 和 `limit` 翻页。例如 `{"target":"gm","query":"无尽","limit":10}`，以及 `{"target":"game","query":"endless.state","limit":5}`。**看全名、用途、参数和 `readOnly`，再调用。** 一旦 Unity 重编译、重载脚本或换了目标实例，重新发现。 [发现工具实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/server.py)
3. 🕹️ 想测玩法要进目标 Play，等游戏启动并登记业务。保持当前编辑态时，先用 `target=editor` 查状态即可。发现结果的 `unavailable` 会告诉你缺什么。编辑态看到「此动作需要未暂停的 Play」时，应先确认场景、暂停状态和玩家给你的测试现场。 [RevGame 实例与调用约定](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/project-acceptance.md)

用 `rev_call` 做一次真实查询，例如 `{"target":"editor","action":"editor.status","arguments":{},"intent":"确认目标编辑器已就绪"}`。常见 `target` 有四个。`editor` 查编辑器或执行编辑动作，`game` 调用运行态结构化接口，`gm` 调用完整命令名，`cli` 对应显式登记的外部工具等。GM 参数按发现结果传入，常见是 `arg0`、`arg1`，有些旧命令会声明字符串数组 `args`。需要 `confirm=true` 的动作仍按任务已有授权执行。`intent` 是活动日志里让人读得懂的一句话，写在调用外层。 [GM 参数与权限实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs) · [RevMCP 工具说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

## ✅ 第一份计划只读编辑器

以下是 `rev_run` 的参数。它适用于你已经确认目标处于编辑态、预期它空闲的场合。**同一份响应里同时核对 Unity 版本字段、Play 状态和编译状态，让「连上了」带上具体证据。**

```json
{
  "plan": {
    "name": "检查 RevGame 编辑器已就绪",
    "steps": [
      {
        "id": "editor",
        "target": "editor",
        "action": "editor.status",
        "expect": [
          {"path": "/data/playing", "equals": false},
          {"path": "/data/compiling", "equals": false},
          {"path": "/data/unityVersion", "exists": true}
        ]
      }
    ]
  }
}
```

🧪 2026 年 11 月 23 日，在 RevGame 的 Unity `2022.3.15f1c1` 编辑态用 Revolution 插件实际跑过上述同等断言。回执为 1 步、1 次查询、清理列表为空，游戏动作当时因需要未暂停的 Play 而不可用。这次实测覆盖了绑定、发现、编辑器查询和断言。下节的 Play 用例需要你另有可接管的隔离现场再运行。

## 🧪 第二份计划用真实 GM 进退一次

先确认已接管当前 RevGame Play，且它在空闲大厅，再发现 `endless.state`、`无尽/进入测试局` 和 `endless.home`。这一组接口和字段都来自项目现有注册。发整份计划前，先用单独的只读调用确认大厅已经稳定。`finally` 会在业务步骤开始执行后继续尝试回大厅，所以这一步也在保护现场。用 `rev_run` 时将下列对象放进 `plan`。从终端执行也可以把同一份对象传给仓库的 `rev_mcp.py run -`。仓库命令需要 Python 3.10 或更新版，可用 `python --version` 确认实际解释器。 [项目无尽入口与状态查询](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs) · [RevMCP CLI 用法](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

```json
{
  "name": "隔离无尽进退检查",
  "intent": "核对真实进入后已经就绪，最后恢复大厅",
  "steps": [
    {
      "target": "game", "action": "endless.state",
      "expect": [
        {"path": "/data/screen", "equals": "Home"},
        {"path": "/data/transitioning", "equals": false}
      ]
    },
    {
      "target": "gm", "action": "无尽/进入测试局"
    },
    {
      "id": "ready",
      "target": "game", "action": "endless.state",
      "until": {"path": "/data/transitioning", "equals": false, "timeoutSeconds": 60},
      "expect": [
        {"path": "/data/screen", "equals": "Endless"},
        {"path": "/data/isolated", "equals": true}
      ]
    }
  ],
  "finally": [
    {"target": "game", "action": "endless.home"},
    {
      "target": "game", "action": "endless.state",
      "until": {"path": "/data/transitioning", "equals": false, "timeoutSeconds": 60},
      "expect": [{"path": "/data/screen", "equals": "Home"}]
    }
  ]
}
```

**进局 GM 的「已接受」只是接单，等到 `transitioning=false` 再读地图和隔离状态，才知道游戏真的交货。** `/data/screen` 是 JSON Pointer（在完整回执里先找 `data`，再找 `screen` 的取值路径）。`expect` 在成功回执上查精确值或字段存在性，`until` 只反复查登记为 `readOnly` 的接口，到了期限就报 `ConditionTimeout`。一次变更工单发一次。为等进场连续狂发 GM，场景切换可学不会「大力出奇迹」。 [计划语法说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/plans.md) · [计划校验和执行实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/workflow.py)

写 UI 测试时，可先让 `ui.dump` 通过查询找到唯一控件，断言 `/data/total` 为 1，再用 `{"$ref":"controls#/data/items/0/id"}` 把名叫 `controls` 的前一步结果传给 `ui.click`。这样点击用这次发现的 ID（控件编号），切场重查即可。 [参数引用与 UI 示例](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/plans.md)

## 🔎 翻到第一处失败，连同收尾一起读

- 计划会先预检已知动作和参数。预检拒绝时先修注册、前置或计划，业务步骤还没开跑。开始运行后，首个失败会中止后续业务步骤，`finally` 逐条尝试，报告里查看 `cleanup` 的实际结果。只在自己接管的测试现场运行有变更或回大厅的计划。 [执行顺序源码](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/workflow.py)
- ⏳ `AssertionFailed` 时，找计划里那条字段路径、预期和原响应。`ConditionTimeout` 时，先看最后一次实测、编辑器和运行日志。若传输失败或点了取消，先读同一个工单或用只读查询确认动作是否已经提交。游戏已完成的动作可能仍在，收尾也可能因实例掉线失败。 [连接与错误诊断](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/connection.md)
- Unity 菜单的 RevMCP 控制台有「活动日志」，可看原动作、参数、断言、耗时及 `finally` 阶段。需要原始响应时传 `full:true`。一次实际截图可通过 `runtime.screenshot` 获取。凭据留在本机，日志、截图和游戏内文字都只用作观察证据。 [控制台与活动日志](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

## 🧩 新玩法没有入口时，给它一组窄工具

先看项目已有能力。要新增时，**拿真实业务入口做受控动作，再提供一个稳定的只读状态和一个明确的清理入口。** 在项目的开发态注册点用 `RevGM.Register` 暴露给开发者的调试命令，用 `RevRuntimeAutomation.Register` 提供结构化动作及查询。输入按 Schema（参数名、类型、必填项和允许范围的一张表）校验，只有无副作用的查询才能声明 `readOnly`。Unity 要执行跨帧工作时，可用 `RevRuntimeOperation`（每帧推进一步的运行任务），在取消和结束时归还自己占用的东西。用 `owner` 标清谁负责管理，退出时配套用 `UnregisterAllOf(owner)` 或对应的注册注销方法。RevGame 在 Editor 或开发构建中编译诊断注册，内部测试也支持显式 `REV_AUTOMATION`。 [运行能力门面](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs) · [RevGame 注册与注销](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs)

需要串外部脚本时，用 `--external-manifest`（列出允许调用的工具的配置文件）明确登记可执行文件、固定参数、工作目录和输入 Schema。参数用 UTF-8 JSON 从标准输入传入，脚本用 JSON 回结果。这样同一计划能调用可信检查脚本，参数仍有清楚的边界。 [外部工具登记样例](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/examples/external-tools.example.json)


[上一篇 · 05](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-05-%E6%80%8E%E6%A0%B7%E8%AE%A9%E5%9B%9E%E5%BD%92%E6%B5%8B%E8%AF%95%E7%9C%9F%E7%9A%84%E4%BC%9A%E5%88%A4%E5%8D%B7) · [回工作流目录](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81) · [下一篇 · 07](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-07-%E6%80%8E%E6%A0%B7%E6%8A%8A%E6%96%B0%E5%8A%9F%E8%83%BD%E6%8E%A5%E6%88%90%E5%8F%AF%E9%AA%8C%E6%94%B6%E7%9A%84%E6%B5%81%E7%A8%8B)
