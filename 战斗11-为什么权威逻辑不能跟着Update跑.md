🎮 同一张地图、同一手牌，换高刷屏就多出几次伤害。这种错误通常没异常日志，下次按同样按钮也未必重现。**让 Update 负责采样和表现，让固定周期的业务入口负责权威结算。** 碰撞、命中、扣血、奖励和胜负都由负责本局事实的服务提交。

🧭 [返回战斗目录](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%97)。源码核对版本为 RevGame `3640a61d`。

```mermaid
flowchart LR
    A["Update 采集显示或操作"] --> B["实际玩家动作入口"]
    C["RevTimer 的固定小步"] --> D["BattleLogic.OnFixedTick 门禁"]
    B --> E["BattleService 合法提交"]
    D --> E
    E --> F["已提交状态和回执"]
    F --> G["界面与表现消费者"]
```

📐 读图时分开看左边的两条入口。玩家命令先过自己的合法性，模拟只按固定小步推进，表现读取已提交的事实。

## 每次 Update 扣一次血，会把刷新率卖给攻速

🔬 拿 500 点血、每次扣 1 点做纸算。若直接在 `Update` 结算，30 FPS 的设备一秒剩 470，120 FPS 的设备只剩 380。若每次调用还抽一次 1% 暴击，至少触发一次的概率会分别约为 26% 和 70%。金币、技能、召唤与随机序列随之分岔。实际入口把攻击机会挂到有约定步长的时钟上。

```csharp
// 进入局内 Logic 后装配规则推进。
protected override void OnStart()
{
    // 以配置给出的固定秒数登记回调。这个间隔是业务步长。
    Every(Balance.BattleSimulationStepSeconds, OnFixedTick);

    // 检查是否还没有开始章节回合。
    if (Battle.Round == 0)
    {
        // 只在当前局需要时发起第一章。
        Battle.BeginCampaign(1);
    }
}
```

[查看原始源码 · BattleLogic.cs](https://github.com/Yokino337088/RevGame/blob/3640a61dae8ea1bb5f8fd918d6fcd4f114630987/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/Logic/BattleLogic.cs#L106-L115)

## 长帧跨过两个条件时，先结束还是先再加一批敌人

📐 把一次 600 ms 卡顿直接加到计时器，0.4 秒该结束的当前局和 0.5 秒该增援的分支同时满足条件。遍历先后会决定是否复活一局。小步使每个临界点有自己的条件和写入顺序。RevGame 每步先完成攻击和终局判断，终局成立后离开循环。只把伤害乘 `deltaTime` 可以改变累计伤害近似，触发次数、目标快照、碰撞和事件顺序仍需独立设计。

```csharp
// 从配置读处理任意一小步的秒数。
float stepSeconds = Balance.BattleSimulationStepSeconds;
// 积累的时间足够、当前仍在战斗才推进。
while (_tickAccumulator >= stepSeconds && Phase == GamePhase.Battle)
{
    // 先从待处理时间中消费一小段。
    _tickAccumulator -= stepSeconds;
    // 用相同步长记录本局已经推进时长。
    _battleElapsed += stepSeconds;
    // 处理本步帮手保护。
    TickHelperProtection(stepSeconds);
    // 按约定顺序结算当前小步。
    ResolveOneStep(stepSeconds);

    // 完成本步后立即判定是否已经结束。
    if (HasBattleEnded())
    {
        // 如果已经结束，提交本局终态。
        EndBattle();
        // 终态后停止继续追赶之前积下的时间。
        break;
    }
```

[查看原始源码 · BattleService.cs](https://github.com/Yokino337088/RevGame/blob/3640a61dae8ea1bb5f8fd918d6fcd4f114630987/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Simulation/BattleService.cs#L557-L570)

## 暂停、双监听和重播会把小错变成偶发错

🧠 如果两个能启停的表现对象都进 `Update` 修改同一生命值，复开面板和对象回池就可能多注册一次。再碰上延迟回调，旧局结算会写进新局，排行榜多一条记录，或尸体仍占坑。对战回滚还可能让奖励、声音和网络回包随重演重复派发。局内业务先明确持有者、输入、时间及副作用的确认点，再独立验退出和重入。

```csharp
// 这是同一个 Logic 收到的固定小步回调。
private void OnFixedTick()
{
    // 取得本次流程宿主，检查它是否允许继续玩法。
    GameFlow flow = RevServices.Get<GameFlow>();

    // 过场或停止条件出现时让流程保有控制权。
    if (flow != null && flow.IsGameplayBlocked)
    {
        // 跳过本次推进。
        return;
    }
    // 读取在本作用域登记的教学 Logic。
    var lesson = RevLogic.Get<TutorialLogic>();

    // 教学未到就绪步骤时保持当前盘面。
    if (flow != null && flow.IsTutorialActive && lesson != null && lesson.Step != TutorialStep.Ready)
    {
        // 不触发受教学阻挡的那次推进。
        return;
    }
    // 进入实际 Tick 前，还要检查本局阶段。
    if (Battle.Phase == GamePhase.Battle || Battle.Phase == GamePhase.Prepare)
```

[查看原始源码 · BattleLogic.cs](https://github.com/Yokino337088/RevGame/blob/3640a61dae8ea1bb5f8fd918d6fcd4f114630987/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/Logic/BattleLogic.cs#L125-L143)

## Update 放什么，回归又要怎样写

🧪 在 `Update` 读输入、播放动画、消费只读结果、补间显示都很合适。自定义驱动器也可在 `Update` 累积时间，再调用同一个固定步规则入口。复杂物理仍需显式约定碰撞顺序、数值格式与跨平台确定性。复测用同一份初始状态和输入序列，在 30 与 120 张表现帧条件下对照终局、每小步指纹、奖励写入次数和退出回收。

```csharp
// 这是显示每张画面时的视图入口。
private void Update()
{
    // 没有 HUD 或当前运行在后台时先跳过。
    if (HudPanel == null || (!Application.isEditor && RevAppLifecycle.IsBackground))
    {
        // 本帧不继续读取界面操作。
        return;
    }
    // 读本次实际的按键边沿，供 UI 操作判断。
    if (Input.GetKeyDown(KeyCode.Escape))
```

[查看原始源码 · PvpDuelView.cs](https://github.com/Yokino337088/RevGame/blob/3640a61dae8ea1bb5f8fd918d6fcd4f114630987/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L169-L176)

![RevGame 既有远征实际就绪画面](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/chapter-ready.png)

🖼️ 这张实拍用于认出关卡就绪时的界面。规则步长和最后结算以源码及相应回执复查。

📖 [Unity 的脚本事件执行顺序](https://docs.unity3d.com/2022.3/Documentation/Manual/ExecutionOrder.html) · [项目离线规则回归](https://github.com/Yokino337088/RevGame/tree/3640a61dae8ea1bb5f8fd918d6fcd4f114630987/RevGame_Client/Tests/CombatAttackRegression)

📚 回到项目里，先找谁推进正式规则。把一个会偶发的 Bug 拆成「旧局退出、迟到结果、重进」三个动作，加上离线固定输入和回执，就有了稳定复现办法。
