🎮 玩家按了「开始战斗」，加载条走到了头，又立刻按了一次。第一局到底开没开？第二次点击要接吗？如果退回大厅，旧棋盘的图集稍后才到，它该交给谁？这三个问题的答案要能从代码里找出来。**Revolution 官方范式给项目一套组织业务、归还资源和验证结果的办法，RevGame 用这一套办法管理真实的棋盘玩法。**

本文以 Revolution 官方规范及其配套指南为依据。规范初版标注 2026 年 10 月 16 日，源码和指南固定到框架主线 `30a02e0`。RevGame 实现固定到 `e0441363`，该版本嵌入的 Revolution 安装快照记录为 `40a8fd1`。查接口签名和运行行为时，先读项目实际使用的版本。 [Revolution 官方编程架构规范](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Revolution.Document/%E7%BC%96%E7%A8%8B%E8%8C%83%E5%BC%8F/Revolution%E5%AE%98%E6%96%B9%E7%BC%96%E7%A8%8B%E6%9E%B6%E6%9E%84%E8%A7%84%E8%8C%83.md) · [RevGame 安装快照](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/PACKAGE_VERSION.txt)


🔍 **本页容易漏掉的边界。** 先找持有者生命周期，再选择 FSM、Logic、服务与面板。订阅要和注销配对，跨域的迟到动作需要拒绝条件。

## 一句话讲出来，框架提供机制，项目写规则和编排

🧭 **业务先找公开门面，再写游戏自己的决定。** 门面就是框架承诺给业务调用的一组入口，比如 `RevUI` 开关面板，`RevResManager` 取得资源，`RevTask` 编排跨帧步骤。项目自己决定某章是否解锁、过场挡多久、什么时候允许落子、失败回哪里。切场时的等待、资源引用、事件分发与定时工作都有现成工具，业务在这些工具的入口表达条件和结果。官方示例里出现的 `GameFlow`、开局接口和玩法域名，都是项目自己实现的业务接线。 [官方总原则](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Revolution.Document/%E7%BC%96%E7%A8%8B%E8%8C%83%E5%BC%8F/Revolution%E5%AE%98%E6%96%B9%E7%BC%96%E7%A8%8B%E6%9E%B6%E6%9E%84%E8%A7%84%E8%8C%83.md#L9-L27) · [框架选型指南](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/decision-guide.md)

| 要解决的事 | 框架提供的入口 | 项目必须回答的问题 |
| --- | --- | --- |
| 游戏启动和共享能力 | `RevInitialize`、`RevStartupPlan`、`RevServices` | 哪些服务必备，哪个先装，谁创建与注销 |
| 屏幕与玩法阶段 | `RevLightFSM`、`RevLightStackFSM`、`RevScene` | 允许怎样切换，旧场景留多久，失败去哪儿 |
| 一局的工作归属 | `RevScope`、`RevLogic`、`RevLogicBase` | 哪些任务只活这一局，收尾由谁负责 |
| 界面与业务交互 | `RevUI`、`RevUIPanel`、状态与命令绑定 | 玩家想做什么，实际业务接受哪些请求，界面如何展示 |
| 跨帧等待、通知和时间 | `RevTask`、`RevEvent`、`RevTimer`，按需用域内请求 | 等到哪里才算有结果，退出后怎样取消，一份通知有哪些消费方 |
| 内容和保存 | `RevResManager`、`RevDataTableManager`、`RevFileSave`、`RevSaveCheckpoint` | 使用哪些逻辑键，数值组合是否合法，保存什么，怎么兼容旧档 |
| 开发态回归 | `RevGM`、`RevRuntimeAutomation`、`Revolution.RevMCP` | 哪些动作允许测试，按什么结果判断成功，如何复原 |

🔎 **选模块先问这份东西活多久。** 按钮选中态活到关窗，面板自己管。一局战斗的推进活到战斗退出，由该域的 Logic 驱动。音量偏好跨大厅、战斗和结算，由长期服务持有。两份棋局要使用同一个接口但各保留一份实现时，才考虑服务容器的 `CreateScope()`。`RevScope` 负责玩法工作归属，`CreateScope()` 负责服务实例隔离，两个范围各有自己的创建和结束入口。 [官方选型与生命周期](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/decision-guide.md) · [项目流程状态开关域](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs#L235-L348)

```mermaid
flowchart TD
    A["一份状态或一项工作"] --> B{"它需要活到什么时候"}
    B -->|"界面关掉前"| C["面板持有展示和交互状态"]
    B -->|"一段玩法结束前"| D["游戏域持有 Logic 与工作"]
    B -->|"跨阶段长期使用"| E["启动入口装配共享服务"]
    B -->|"并行实例各自独立"| F["显式创建服务容器作用域"]
```


🧩 **项目流程状态开关域。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
        // 先确认下一步要用的实例或数据是否实际取得。
        if (RevLogic.Start<BattleLogic>() == null)
        {
            // 报告本次具体错误，这条路径不继续走。
            throw new InvalidOperationException("无法启动战斗域逻辑");
        }
        // 先确认下一步要用的实例或数据是否实际取得。
        if (RevLogic.Start<CampaignYayaReactionLogic>() == null)
        {
            // 报告本次具体错误，这条路径不继续走。
            throw new InvalidOperationException("无法启动六章鸦鸦互动");
        }
    }
}
```

[原始源码 · GameFlow.cs 第 328–337 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs#L328-L337)

### 🔌 共享能力去哪里拿，谁把它放进去

RevGame 在 `GameBootstrap` 调用 `RevInitialize.Initialize()`，由 `RevStartupPlan` 登记 `IBattleService` 对应的 `BattleService`，同时声明 `GameFlow` 的启动依赖。使用方通过 `RevServices.GetRequired<IBattleService>()` 找到这份能力。类型注册可以延迟创建实例，图集服务却必须在 Unity 发出图集请求之前挂好监听，所以启动入口注册后主动获取一次。销毁时按登记的 owner（所有者）注销。**集中装配把创建时机和谁来收尾摆到了同一处。** [项目启动与注销](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L40-L182)

有明确所有者的简单计算可以直接传参数。业务服务的查找方式也有成本，方法体里到处 `GetRequired` 会让调用者看不清依赖，测试还得装配这张注册表。已有对象握着计算器时直接调用，纯函数可以接收参数，跨屏幕用的那份能力由启动入口集中登记。选用接口的价值来自替换、并行隔离或限定读写权限等具体需要。一种按钮样式只用到一个颜色，给它建服务确实能锻炼打字。 [框架直接调用、事件与定位器选型](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/decision-guide.md)


🧩 **项目启动与注销。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
                // 通过 nameof 执行这一层的动作；顺着实参查输入来自哪里。
                .AddService<GameFlow, GameFlow>(this, false, nameof(IBattleService), nameof(RevGame.Endless.EndlessService));
            // 通过 RunAsync 执行这一层的动作；顺着实参查输入来自哪里。
            services.RunAsync().GetAwaiter().GetResult();

// 此行区分适用的编译路径。
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
            // 自动化服务与启动宿主同寿命，才能从大厅跨场景跑到章节奖励；正式包完全不注册。
            // 执行器只模拟输入和观察结果，游戏规则仍由原来的GameFlow/BattleService决定。
            // 这一行继续填写同一调用的参数。参数位置按定义读取。
            RevServices.Register<RevGame.Automation.GameAutomationRunner, RevGame.Automation.GameAutomationRunner>(owner: this);
            // 通过 Register 执行这一层的动作；顺着实参查输入来自哪里。
            GameDomainChecks.Register(this);
            // 保存本步得到的 RevServices.GetRequired<GameFlow>().IsAutomationRunningForDevelopment，下面的计算或调用以它为输入。
            RevServices.GetRequired<GameFlow>().IsAutomationRunningForDevelopment =
```

[原始源码 · GameBootstrap.cs 第 109–117 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L109-L117)

## 🚦 游戏阶段、域和 Unity 场景各自解决一道题

有限状态机（FSM）保存当前阶段与允许的转移。游戏域（Scope）表达这段玩法拥有的工作。Unity 场景保存实际物体与组件。RevGame 的 `GameFlow` 持有 `RevLightFSM`，战斗状态进入时保存战斗域句柄、建立首回合、最后启动 `BattleLogic`。状态退出时用原句柄关域。项目里的战斗服务由启动入口注册，因此服务**实例**能跨阶段存在，这局的计时和域内工作仍应按这一局收尾。官方还给出栈式状态机，用来表达「进入下一层，返回时恢复底层」。暂停旧域 Tick 后，定时器和显式 owner 的回调依然需要业务按各自规则处理。 [官方流程与域规范](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Revolution.Document/%E7%BC%96%E7%A8%8B%E8%8C%83%E5%BC%8F/Revolution%E5%AE%98%E6%96%B9%E7%BC%96%E7%A8%8B%E6%9E%B6%E6%9E%84%E8%A7%84%E8%8C%83.md#L29-L62) · [RevGame 战斗域建立顺序](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs#L264-L346)

🧩 远征入场是「业务声明，框架执行」的完整示例。`RevSceneHandoffPlan` 把过场遮挡、图集预热、目标场景、表现宿主检查、流程提交、首屏等待和失败恢复写成阶段。`RevSceneHandoffExecution` 跟踪一道交接的执行和终态。RevGame 在提交后等待 `GamePresentation` 就绪，再整理预热引用和淡出遮挡。加载失败会给出原因与返回入口。**场景载入、状态提交、首屏可用和最终结案要分开查。** 重复请求会遇到在途交接的门禁，恢复还要看提交走到了哪一步。已经被服务器确认离开的房间，不能凭客户端把旧画面显示出来就当作恢复。 [业务自动交付契约](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/automatic-delivery.md) · [RevGame 场景计划](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs#L234-L399)

```mermaid
flowchart TD
    A["玩家申请进入远征"] --> B{"当前交接接单"}
    B -->|"接单"| C["遮挡和预热并加载场景"]
    B -->|"拒绝"| Z["原交接继续"]
    C --> D["确认表现宿主后提交流程"]
    D --> E["等待棋盘和首屏就绪"]
    E --> F["释放预热引用并揭幕"]
    F --> G["发布交接终态"]
    C -->|"准备或加载失败"| H["尝试清理并提供回退入口"]
    E -->|"首屏失败"| H
    H --> G
```


🧩 **RevGame 场景计划。** 对一个迟到回包，先比较等待前后是不是同一个对象。

```csharp
// 通过 Require 执行这一层的动作；顺着实参查输入来自哪里。
handoff.Resources.Require(RevResPath.UI_Panel_Loading, nameof(LoadingPanel), "GameFlow.LoadingCover", blocksFirstFrame: true);
// 这里可能跨过等待，读返回结果并复查原来的会话、房间或阶段仍然有效。
_loading = await RevUI.OpenAsync<LoadingPanel>();
// 负责本层持有的对象生命周期，结束后调用方要切换到新实例。
ThrowIfDisposed();
// 过场由流程持有，目标业务域提交时旧域不能收走遮挡。
// 通过 Detach 执行这一层的动作；顺着实参查输入来自哪里。
RevScope.Detach(_loading);
// 通过 ResetCover 执行这一层的动作；顺着实参查输入来自哪里。
_loading.ResetCover();
// 通过 Report 执行这一层的动作；顺着实参查输入来自哪里。
Report(0.02f, covering);
// 这里可能跨过等待，读返回结果并复查原来的会话、房间或阶段仍然有效。
await RevTask.Yield();
```

[原始源码 · GameFlow.Scenes.cs 第 256–263 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs#L256-L263)

## 🎛️ 面板传意图，服务提交事实

打开准备面板时，`OnBindView` 接控件，`OnRefreshView` 刷新画面，点刷新后由 `PreparePanel` 调 `BattleLogic.RefreshHand()`。面板先处理翻牌动画等交互条件，`BattleLogic` 检查过场与教学门禁，最终由战斗业务决定能不能刷新。点一下按钮有三个阶段都很合理，前提是每一层都处理一份不同的责任。**刷新后的手牌从业务状态读取，界面只维护画这副手牌需要的信息。** 下一次加键盘入口或开发态回归时，两边可以调用同一项业务。 [准备面板](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Battle/Preparation/PreparePanel.cs#L45-L138) · [战斗 Logic 的阶段门禁](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/Logic/BattleLogic.cs#L145-L162)

🔎 联机围棋把这种接线进一步写成可观察的快照与命令。快照是一张只供查询的当前状态记录，让一轮刷新使用同一份房间事实。`PvpPanel` 用 `CreateStateBinding` 读取 `RoomSnapshot`，把标题和双方文字绑定到控件，通过 `BindCommand` 连接停一手、确认数子、重连三项动作。按钮是否可点取自快照，收到玩家意图时服务还会在提交入口检查最新阶段和权限。下棋期间双方状态可能变化，旧的按钮亮色只说明那次刷屏时允许操作。界面里的按钮许可应和服务共用规则口径，权威结果由实际提交入口给出。 [房间快照与三个命令](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpPanel.cs#L427-L454)

有多个系统需要响应同一事实时，`RevEvent` 可以通知声音、飘字与界面刷新。需要知道请求是否受理、失败原因或结果时，直接调用返回有含义的结果。**事件发布前先提交规则，再让消费者读取。重开页面时主动读取当前状态。** 这样哪怕飘字迟到，血量仍有一个可信的来源。 [通知与依赖选型](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/decision-guide.md) · [界面和业务各管什么](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8403-%E7%95%8C%E9%9D%A2%E5%92%8C%E4%B8%9A%E5%8A%A1%E5%90%84%E7%AE%A1%E4%BB%80%E4%B9%88)


🧩 **房间快照与三个命令。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 保存本步得到的 _roomBinding，下面的计算或调用以它为输入。
_roomBinding = CreateStateBinding(() => Service.RoomSnapshot);
// 保存本步得到的 _roomBinding.Bind(room，下面的计算或调用以它为输入。
_roomBinding.Bind(room => room.Title, value => Set(_title, value));
// 保存本步得到的 _roomBinding.Bind(room，下面的计算或调用以它为输入。
_roomBinding.Bind(room => room.BlackText, value => Set(_black, value));
// 保存本步得到的 _roomBinding.Bind(room，下面的计算或调用以它为输入。
_roomBinding.Bind(room => room.WhiteText, value => Set(_white, value));
// 保存本步得到的 room，下面的计算或调用以它为输入。
_roomBinding.BindCommand("pass", _pass, room => room.Allows(PvpRoomAction.Pass),
    // 保存本步得到的 token)，下面的计算或调用以它为输入。
    (_, token) => SubmitBoundCommand(GoAction.Pass, token), PresentBoundCommandError);
// 保存本步得到的 room，下面的计算或调用以它为输入。
_roomBinding.BindCommand("confirmScore", _confirmScore, room => room.Allows(PvpRoomAction.ConfirmScore),
    // 保存本步得到的 token)，下面的计算或调用以它为输入。
    (_, token) => SubmitBoundCommand(GoAction.ConfirmScore, token), PresentBoundCommandError);
```

[原始源码 · PvpPanel.cs 第 432–439 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/PvpPanel.cs#L432-L439)

## ⏳ 跨帧任务有主人，迟到的东西有去处

`RevTask` 用来等待一帧、加载和编排后续步骤。等待期间，玩家仍可能关窗或退出。`RevScopedOperations<T>` 可以归属于实际域句柄，并支持显式共享的同键读取、有限等待与取消。退出时唤醒等待者，一个晚到结果若已经不能交给当前业务，可以交给 `discard`（废弃结果处理）释放。交付前的 `canDeliver` 可比对房间或业务版本。真正修改业务还要在提交点复核。联网写入已被服务端接纳时，则继续按权威返回处理，无论发起它的面板还开着多久。 [域内异步实现](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevTask/RevScopedOperations.cs#L49-L155) · [业务自动交付契约](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/automatic-delivery.md)

🧪 RevGame 的 `game.scoped-request-check` 在独立域内发两个允许共享的同键读取，随即关闭域，再投递旧回包。测试计划要求执行一次读取、两个等待者均取消、晚到值只回收一次、未结案请求为零。这个例子把「应该没残留」变成四个可以数出来的条件。通用的域回收按实际登记工作执行。借到的资源引用、显式 owner 以及跨域共享的资产还要跟各自的契约成对归还。 [域内请求测试实现](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameDomainChecks.cs#L109-L170) · [计划断言](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/automation/first-chapter-delivery.json#L5-L21)

```mermaid
sequenceDiagram
    participant A as 两个读取请求
    participant B as 域内请求组
    participant C as 异步操作
    A->>B: 同键共享读取两次
    B->>C: 只发出一次工作
    A->>B: 关闭所属域
    B-->>A: 两个等待者均收到取消
    C-->>B: 迟到的旧结果
    B->>B: 归还结果并复核在途数量
```


🧩 **域内异步实现。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 通过 ExecuteAsync 执行这一层的动作；顺着实参查输入来自哪里。
private async RevTask ExecuteAsync(Entry entry, Func<RevCancellationToken, RevTask<T>> work, Func<bool> canDeliver, Action<T> discard)
{
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    T value;
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    try
    {
        // 保存本步得到的 task，下面的计算或调用以它为输入。
        RevTask<T> task = default;
        // 先确认下一步要用的实例或数据是否实际取得。
        if (_owner != null)
        {
            // 保存本步得到的 _owner.StartOwned(()，下面的计算或调用以它为输入。
            _owner.StartOwned(() => task = work(entry.Cancellation.Token));
        }
```

[原始源码 · RevScopedOperations.cs 第 99–108 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevTask/RevScopedOperations.cs#L99-L108)

## 📦 配置、资源和存档各自有交付契约

数值表走资源门面，项目做业务校验。RevGame 的启动计划声明配置表依赖，`GameConfig.Initialize` 将加载的表装配成规则快照，并收集不合法的输入，让配置问题尽早暴露。例如章节与敌方名单要能对上，光能打开一张表还不够。图片与声音通过逻辑路径引用，使同一业务能在编辑器和 Player（发布的游戏程序）里调用同一入口。首次加载使用异步，资源约定明确声明谁持有、用完由谁释放。用逻辑键也能缩小排错范围，先核对映射与资源包，再看目标平台实际读到的内容。 [项目加载与依赖](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs#L430-L486) · [配置装配](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Data/Config/GameConfig.cs#L166-L247) · [资源从美术目录到玩家设备](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8408-%E8%B5%84%E6%BA%90%E4%BB%8E%E7%BE%8E%E6%9C%AF%E7%9B%AE%E5%BD%95%E5%88%B0%E7%8E%A9%E5%AE%B6%E8%AE%BE%E5%A4%87)

🔎 `RevFileSave` 提供主档、备份等文件保存机制，`RevSaveCheckpoint` 帮设置类数据合并写入。游戏还要决定存哪些字段、如何读旧档、哪个状态通过恢复校验，以及哪一刻必须提交。图集、字体、渲染和本地存储在不同环境可能遇到不同问题。**统一入口能让平台差异集中处理。实际资源包、设备输入、后台恢复和画面表现仍要在对应制品上验证。** [框架自动交付的配置与存档条款](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/automatic-delivery.md) · [项目资源与平台验收](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/.codex/skills/revgame-development/references/unity-and-assets.md)


🧩 **配置装配。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
        // 先确认下一步要用的实例或数据是否实际取得。
        if (snapshot == null)
        {
            // 报告本次具体错误，这条路径不继续走。
            throw new InvalidOperationException("配置表尚未装配：请先加载全部导表数据并调用 GameConfig.Initialize（正式游戏由 GameFlow 在启动加载阶段完成）");
        }
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return snapshot;
    }
}
/// <summary>清除当前配置（退出游戏或测试结束时调用）。之后再读取会立刻报错。</summary>
// 通过 Reset 执行这一层的动作；顺着实参查输入来自哪里。
public static void Reset()
```

[原始源码 · GameConfig.cs 第 181–189 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Data/Config/GameConfig.cs#L181-L189)

## ✅ 可测试的规则才方便交给工具，也方便交给下一位新人

官方架构规范初版的自动化段落记载了当时的桥接状态。后续选型指南记录 2026 年 10 月 22 日已提供 RevMCP、Unity 内控制台和开发态运行时桥。RevGame 的 `GameBootstrap` 在 `UNITY_EDITOR`、`DEVELOPMENT_BUILD` 或显式 `REV_AUTOMATION` 条件下注册受控能力。框架和工具负责发现、调用、等待与比较，项目提供安全可复位的动作及业务状态。**测试和玩家调用同一项能力，验收看实际状态及清理结果。** [后续自动化选型指南](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/decision-guide.md#L89-L100) · [项目开发态注册](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L110-L132)

🤖 把「测一下无尽能不能进」写成有前置和后置的任务。先确认大厅稳定，发现目标实例真实注册的动作。进场请求要有接纳字段，再等状态成为 `Endless`，并检查隔离模式。接着回大厅，最后用 `finally`（无论前面成败都执行的收尾）再核对回到安全状态。框架有这些回执，AI 才能区分「按了」「接单了」「首屏已经交接」以及「退出后仍有残留」。纯规则回归、Unity Play、真实 AB（AssetBundle，游戏资源包）和真机验证分别回答不同的问题。工具输出一句成功只算一种证据。 [真实交付计划](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/automation/first-chapter-delivery.json) · [怎样验证一次改动真的生效](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8410-%E6%80%8E%E6%A0%B7%E9%AA%8C%E8%AF%81%E4%B8%80%E6%AC%A1%E6%94%B9%E5%8A%A8%E7%9C%9F%E7%9A%84%E7%94%9F%E6%95%88)


🧩 **项目开发态注册。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 此行区分适用的编译路径。
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
            // 自动化服务与启动宿主同寿命，才能从大厅跨场景跑到章节奖励；正式包完全不注册。
            // 执行器只模拟输入和观察结果，游戏规则仍由原来的GameFlow/BattleService决定。
            // 这一行继续填写同一调用的参数。参数位置按定义读取。
            RevServices.Register<RevGame.Automation.GameAutomationRunner, RevGame.Automation.GameAutomationRunner>(owner: this);
            // 通过 Register 执行这一层的动作；顺着实参查输入来自哪里。
            GameDomainChecks.Register(this);
            // 保存本步得到的 RevServices.GetRequired<GameFlow>().IsAutomationRunningForDevelopment，下面的计算或调用以它为输入。
            RevServices.GetRequired<GameFlow>().IsAutomationRunningForDevelopment =
                // 保存本步得到的 ()，下面的计算或调用以它为输入。
                () => RevServices.Get<RevGame.Automation.GameAutomationRunner>()?.State == "running";
            // 通过 RegisterAll 执行这一层的动作；顺着实参查输入来自哪里。
            GameGmCommands.RegisterAll();
            // 通过 Register 执行这一层的动作；顺着实参查输入来自哪里。
            StoryAutomationCommands.Register();
```

[原始源码 · GameBootstrap.cs 第 112–120 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L112-L120)

### 🧪 用一个新按钮练习取舍

假设要给准备界面加「整理手牌」。若需求只是把同一组卡按类型重新摆一下，面板直接处理展示顺序。若整理会消耗次数、改变出牌可用性或需被其他入口使用，就从面板发意图，在战斗业务入口复核权限并提交，再让界面画新状态。验收可以检查合法时只消耗一次、阶段已关时仍保留原手牌，以及退出重进后沿当局规则重建。需要跨帧时，再补「离场后旧结果可否交付」。**新增的每一层都应该能说出自己负责的那一个失败条件。** 这就是小团队可以长期复用的写法。 [项目玩法职责与验收约定](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/.codex/skills/revgame-development/references/project-contracts.md)

---

[架构目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%84) · [上一页 · 10. 怎样验证一次改动真的生效](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8410-%E6%80%8E%E6%A0%B7%E9%AA%8C%E8%AF%81%E4%B8%80%E6%AC%A1%E6%94%B9%E5%8A%A8%E7%9C%9F%E7%9A%84%E7%94%9F%E6%95%88) · [下一页 · 12. 同一盘棋为什么要换一种写法](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8412-%E5%90%8C%E4%B8%80%E7%9B%98%E6%A3%8B%E4%B8%BA%E4%BB%80%E4%B9%88%E8%A6%81%E6%8D%A2%E4%B8%80%E7%A7%8D%E5%86%99%E6%B3%95)

🧩 **项目开发态注册。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
            // 通过 Register 执行这一层的动作；顺着实参查输入来自哪里。
            RevGame.Pvp.PvpAutomation.Register();
            // 诊断服务与启动宿主同寿命；正式包不注册，内部非开发包用显式REV_AUTOMATION。
            // 这一行继续填写同一调用的参数。参数位置按定义读取。
            RevServices.Register<RevGame.Automation.GamePerformanceMonitor, RevGame.Automation.GamePerformanceMonitor>(owner: this);
            // 这一行继续填写同一调用的参数。参数位置按定义读取。
            RevServices.GetRequired<RevGame.Automation.GamePerformanceMonitor>();
            // 这一行继续填写同一调用的参数。参数位置按定义读取。
            RevServices.Register<RevGame.Automation.GamePlayerPerformanceSession, RevGame.Automation.GamePlayerPerformanceSession>(owner: this);
            // 这一行继续填写同一调用的参数。参数位置按定义读取。
            RevServices.GetRequired<RevGame.Automation.GamePlayerPerformanceSession>();
// 此行区分适用的编译路径。
#endif
        }
```

[原始源码 · GameBootstrap.cs 第 125–132 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs#L125-L132)
