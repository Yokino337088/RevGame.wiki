两个人连上同一个 Gate，为什么其中一组开局以后，服务器还能让另一组继续排队？**RevGame 把大厅和对局计算放进不同的 Fantasy Scene，给它们各自的状态，再通过消息交接一手棋。**


🔍 **本页容易漏掉的边界。** 实体持有数据，System 执行规则。异步等待归来之后先核对 RuntimeId 和场景归属。

📐 图按本页第一段源码的条件与调用整理。名称能在后面的源码定位。

```mermaid
flowchart LR
    A["GoLobbyComponent"] --> B["读取本段输入"] --> C["按源码路径交出结果"]
```

## 🧩 先用 Unity 经验认三个词

Fantasy 把服务端代码按 ECS（把实体、组件和处理逻辑按职责分开放）组织。熟悉 Unity 的读者可以从“给一个对象加组件”想起，具体的创建、运行和销毁由 Fantasy 管。

| 名词 | 先用这句记住 | RevGame 的例子 |
| --- | --- | --- |
| Entity（实体） | 框架管理的一份对象，有自己的身份，归属于一个 Scene | `GoPlayerEntity` 记匿名玩家状态，`GoRoomEntity` 记房间、座位和分到的计算位置 |
| Component（组件） | 挂在某个 Entity 上的一份数据。Fantasy 的组件本身也是 Entity | `GoLobbyComponent` 挂 Gate 上，记玩家、房间和排队索引；`GoSessionComponent` 挂玩家连接上，记这条连接绑定的玩家 |
| System（系统逻辑） | 一段负责操作状态或响应框架事件的代码 | `GoLobbyComponentSystem` 有入队、落子转发等方法；`GoLobbyComponentAwakeSystem` 在大厅组件准备好时启动计时器 |

**先找数据归谁，再找哪段代码改数据。** 例如看到“等匹配”的玩家，先看 `GoLobbyComponent.Waiting` 存了什么，再到 Hotfix 找队列的入队和清理。像玩家、房间这类由框架管理的对象，项目用 `Entity.Create<T>(scene, ...)` 创建；给现有实体装组件则用 `AddComponent<T>()` 或 `GetOrAddComponent<T>()`。RevGame 的 `GoBattleRoom` 也说明什么时候用普通 C# 类型就够了，它放在 Battle 组件的字典里，随业务增删；需要由 Fantasy 调用清理逻辑的决斗则用 `GoBattleDuel : Entity`。 [Fantasy ECS 官方说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/CoreSystems/01-ECS.md) · [RevGame 大厅数据](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Pvp/GoLobbyComponent.cs#L9-L64) · [房间与连接数据](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Pvp/GoLobbyComponent.cs#L72-L132) · [Battle 数据](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Pvp/GoBattleComponent.cs#L8-L53)


🧩 **RevGame 大厅数据。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
public LinkedListNode<GoPlayerEntity>? WaitingNode;
/// <summary>当前限流窗口开始时的 UTC Unix 毫秒。</summary>
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
public long LastRequestAt;
/// <summary>当前限流窗口已计入的请求数，进入下一窗口时归零。</summary>
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
public int RequestCount;
/// <summary>已认证的执子方，0 未入座、1 黑方、2 白方。</summary>
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
public int Side;
/// <summary>断线后保留身份的时长，单位毫秒。</summary>
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
public long ReconnectWindowMs;
```

[原始源码 · GoLobbyComponent.cs 第 51–59 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Pvp/GoLobbyComponent.cs#L51-L59)

## 🔎 Scene 管的是哪份状态

**一个 Fantasy Scene 负责自己这份实体和组件的生命周期（从创建到销毁），也有自己的执行上下文（谁顺序处理这份工作）。** RevGame 配置的 Gate 和四个 GoBattle 根 Scene 都用 `MultiThread`（各自独立的线程）。这里的线程可以先理解成各自排好顺序的执行队伍，彼此需要交接时走消息。

- **Gate 管“人怎么进局”。** 它持有客户端的 Session（代表一条活动连接的对象）、等待队列和房间记录。匹配时会选一个 Battle，记下它的 Address（Fantasy 给运行目标使用的内部地址）。
- **Battle 管“这一手在规则上行不行”。** 相应 GoBattle Scene 持有用于裁决的棋盘状态。收到内部消息后，由这边计算并返回结果。
- 同一个 GoBattle Scene 能照管多个房间，房间号用于区分各自的状态。Fantasy 也有 SubScene（运行时从父 Scene 创建的子容器），可用来单独管理场景实例。RevGame 此处在四个已配置的根 Scene 内用房间数据承载多局。 [Fantasy Scene 与 SubScene 说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/CoreSystems/03-Scene.md) · [RevGame 五个 Scene 的配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Fantasy.config#L131-L145) · [大厅挑选计算位置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLobbyComponentSystem.cs#L199-L282) · [Battle 读写棋盘](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoBattleHandlers.cs#L39-L91)


🧩 **Battle 读写棋盘。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 先确认下一步要用的实例或数据是否实际取得。
if (room == null)
{
    // 保存本步得到的 Board，下面的计算或调用以它为输入。
    battle.Rooms.Add(request.RoomId, new GoBattleRoom { Board = next, LastStep = step });
}
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
else
{
    // 保存本步得到的 room.Board，下面的计算或调用以它为输入。
    room.Board = next;
    // 保存本步得到的 room.Scratch，下面的计算或调用以它为输入。
    room.Scratch = board;
    // 保存本步得到的 room.LastStep，下面的计算或调用以它为输入。
    room.LastStep = step;
}
```

[原始源码 · GoBattleHandlers.cs 第 72–81 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoBattleHandlers.cs#L72-L81)

## 组件什么时候开始工作，什么时候收尾

`OnCreateScene` 是框架发布的场景创建事件（告诉订阅者“某件事发生了”）。`OnCreateScene_InitializeGoLobby` 订阅它，看到 Gate 就挂大厅组件，看到 GoBattle 就挂战斗组件。Fantasy 有 `EventSystem<T>` 和 `AsyncEventSystem<T>`，分别用于普通和可等待的事件处理。这里通知发生在服务端内部。玩家用网络发来的请求则交给对应的消息处理器。 [Fantasy 事件说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/CoreSystems/04-Event.md) · [Fantasy 场景创建事件](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/01-Server/04-OnCreateScene.md) · [RevGame 场景初始化](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLifecycle.cs#L8-L44)

⏱️ **谁启动计时器，销毁时就要能停掉它。** RevGame 的 `AwakeSystem<GoLobbyComponent>` 在创建组件时启动每秒一次的扫尾任务，检查断线过期的玩家，也复查等得更久、条件可以放宽的排队。对应的 `DestroySystem<GoLobbyComponent>` 先标记关闭并取消计时器，再把还在等的操作唤醒，最后清掉索引。落子由收到操作来触发，扫尾任务专管它自己的事。 [RevGame 大厅创建与销毁](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLifecycle.cs#L80-L116) · [Fantasy 计时器说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/CoreSystems/11-Timer.md)

连接销毁也有类似的收尾。玩家可能已握着新连上的 Session，这时候旧 Session 才触发销毁。**先检查玩家还归不归这条旧连接，再决定是否标记断线**，否则重连成功的人会被迟到的清理误伤。对于会被对象池（留给下一次借用的对象）复用的实体，也要在销毁时重置会影响下一个使用者的字段。 [RevGame 连接、玩家和房间销毁代码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLifecycle.cs#L119-L194)


🧩 **RevGame 场景初始化。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 把这次席位输入封为正式帧，之后按封好的内容复算。
public sealed class OnCreateScene_InitializeGoLobby : AsyncEventSystem<OnCreateScene>
{
    /// <summary>框架创建 Scene 时按根场景类型挂载业务组件，并建立 Gate 可分配的节点索引。</summary>
    // 通过 Handler 执行这一层的动作；顺着实参查输入来自哪里。
    protected override async FTask Handler(OnCreateScene value)
    {
        // 保存本步得到的 scene，下面的计算或调用以它为输入。
        var scene = value.Scene;
        // 只在根场景装配大厅或对局组件，子场景不重复接管该职责。
        // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
        if (scene.SceneRuntimeType == SceneRuntimeType.Root)
```

[原始源码 · GoLifecycle.cs 第 9–16 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLifecycle.cs#L9-L16)

## 等一手棋判完时，Gate 还能做别的事吗？

可以。Fantasy 服务端的可等待工作用 `FTask`（框架自己的异步结果类型）。Gate 把一手棋发给 Battle 后用 `await` 等结果，会暂停这次处理流程，把执行机会交回 Scene。**这间房只放行一条还在等待结果的操作，其他房间仍可继续处理自己的请求。** 否则同一份棋谱可能收到两手各自以为轮到自己的棋，回来时顺序也容易错。等待之后还要重新确认房间、操作编号或连接是否依然有效，因为它们在等待期间可能已经改变。这里的 `await` 负责让出等结果的时间，实际规则计算仍由 Battle 执行。 [RevGame 等待裁决和复核状态](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLobbyComponentSystem.cs#L338-L439) · [批量内部调用](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoBattleBatch.cs#L12-L76)


🧩 **RevGame 等待裁决和复核状态。** 对一个迟到回包，先比较等待前后是不是同一个对象。

```csharp
// 这里可能跨过等待，读返回结果并复查原来的会话、房间或阶段仍然有效。
var result = await GoBattleBatch.Submit(self, workerAddress, new GoBattleStepInput
{
    // 保存本步得到的 RoomId，下面的计算或调用以它为输入。
    RoomId = room.RoomId, Komi = player.Komi, Sequence = command.Sequence, Side = command.Side,
    // 保存本步得到的 Kind，下面的计算或调用以它为输入。
    Kind = command.Kind, X = command.X, Y = command.Y, ElapsedMs = command.ElapsedMs,
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    Payload = command.Payload ?? "", PreviousHash = command.PreviousHash ?? "", ResultHash = command.ResultHash ?? ""
});
// 先确认下一步要用的实例或数据是否实际取得。
if (timing != null)
{
    // 保存本步得到的 timing.Returned，下面的计算或调用以它为输入。
    timing.Returned = Stopwatch.GetTimestamp();
}
```

[原始源码 · GoLobbyComponentSystem.cs 第 381–390 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLobbyComponentSystem.cs#L381-L390)

### 🧭 以后碰到 Roaming 和服务发现怎么办？

Fantasy 的 Address 消息适合已经知道要找哪个运行目标的场景。Roaming 是一组为「玩家的后端处理位置会变化」设计的路由机制，服务发现则帮助多进程或多机器环境找到在线的目标。**RevGame 这里从本地配置取同 World 的 GoBattle 地址，分配房间时记住选中的地址，再按该地址交接。** 先读懂这条实际链路，就能分辨什么时候才需要学习框架的更多工具。 [RevGame 加载 Battle 地址](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLifecycle.cs#L18-L41) · [官方 Address 说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/NetworkDevelopment/06-Address%E6%B6%88%E6%81%AF.md) · [官方 Roaming 说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/NetworkDevelopment/08-Roaming.md) · [官方服务发现说明](https://github.com/qq362946/Fantasy/blob/2026.1.2003/Docs/04-Advanced/NetworkDevelopment/11-ServiceDiscovery.md)

[服务端目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9C%8D%E5%8A%A1%E7%AB%AF) · [上一篇 · 服务端程序从哪里启动](https://github.com/Yokino337088/RevGame/wiki/%E6%9C%8D%E5%8A%A1%E7%AB%AF01-%E6%9C%8D%E5%8A%A1%E7%AB%AF%E7%A8%8B%E5%BA%8F%E4%BB%8E%E5%93%AA%E9%87%8C%E5%90%AF%E5%8A%A8) · [下一篇 · 两端怎样约定和处理一条消息](https://github.com/Yokino337088/RevGame/wiki/%E6%9C%8D%E5%8A%A1%E7%AB%AF03-%E4%B8%A4%E7%AB%AF%E6%80%8E%E6%A0%B7%E7%BA%A6%E5%AE%9A%E5%92%8C%E5%A4%84%E7%90%86%E4%B8%80%E6%9D%A1%E6%B6%88%E6%81%AF)

🧩 **RevGame 加载 Battle 地址。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 保存本步得到的 Battle节点，下面的计算或调用以它为输入。
    Log.Info($"[PVP/大厅] 围棋大厅已就绪 Battle节点={lobby.WorkerLoads.Count}");
}
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
else if (scene.SceneType == SceneType.GoBattle)
{
    // 规则棋盘归 GoBattle 自己的场景组件所有，Gate 通过消息访问。
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    scene.AddComponent<GoBattleComponent>(false);
    // 保存本步得到的 地址，下面的计算或调用以它为输入。
    Log.Info($"[PVP/节点] 围棋对局节点已就绪 地址={scene.Address}");
```

[原始源码 · GoLifecycle.cs 第 35–41 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoLifecycle.cs#L35-L41)
