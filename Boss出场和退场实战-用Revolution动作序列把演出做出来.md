**第四章沼泽的主将从泥雾里露面，镜头掠过双刀再切到面罩。退场时，身体沉向画面下方，泥雾里还有水纹和气泡。演完再按当前战斗阶段交还棋盘。** 这篇把这一进一出拆到代码。第一次做演出的同学，可以先读分镜与控场，再直接运行文末的脚本。已经在工程里追 Bug 的同学，可以从症状表跳到对应的方法。六章成片和镜湖动图另有一页。 [六章主将的出场、退场和施法演出](https://github.com/Yokino337088/RevGame/wiki/%E5%85%AD%E7%AB%A0%E4%B8%BB%E5%B0%86%E7%9A%84%E5%87%BA%E5%9C%BA%E9%80%80%E5%9C%BA%E5%92%8C%E6%96%BD%E6%B3%95%E6%BC%94%E5%87%BA)

- [先看第四章的三帧](#-先看第四章的三帧)
- [先定最后一帧，再往前排分镜](#-先定最后一帧再往前排分镜)
- [让 Revolution 按业务顺序播](#-让-revolution-按业务顺序播)
- [相机、Boss 和场景怎样对上同一拍](#-相机boss-和场景怎样对上同一拍)
- [退场之后谁继续接管](#-退场之后谁继续接管)
- [纯代码最小 Demo](#-纯代码最小-demo)
- [实测、排查与复用清单](#-实测排查与复用清单)

## 🎞 先看第四章的三帧

| 入场 · 双刀和面罩先读清楚 | 退场 · 身体沉下，环境留半拍 |
| --- | --- |
| ![第四章沼泽主将放大到画面中央，两把交叉的刀刃接光](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/boss-sequence-tutorial/swamp-entry.webp) | ![第四章退场预演的后段，主将轮廓沉入泥雾，前景可见水纹与圆形气泡](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/boss-sequence-tutorial/swamp-exit.webp) |

![第四章预演结束，棋盘恢复全景，准备手牌和主将血条重新显示](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/boss-sequence-tutorial/swamp-settle.webp)

三张图来自 2026 年 12 月 5 日原 RevGame 工程的 Unity Game View，分辨率均为 1920 × 1080，转成 WebP 保持完整取景。前两张取自**第四章第 10 回合的出场重播与退场预演**。末图是**预演后恢复的准备回合**，右侧血条仍为 `46771 / 46771`。“实测、排查与复用清单”一节列出了抓图和只读回执的区别，以及正式胜利需要额外通过的业务断言。

观察三张图时，可以先不看颜色。拿角色的头、刀和右侧面板当参照。入场里眼睛和刀足够大，因为相机压小了正交取景范围。退场余留的亮圈属于另一个渲染层，它可以在身体淡出后留半拍。第三张才是玩家真正能落棋的构图。**一场成功的演出，最后一帧还得把游戏交回来。** 否则 Boss 倒下去了，玩家的鼠标还在片场等下班。

## ✍ 先定最后一帧，再往前排分镜

做之前写两句玩家要看懂的话。入场是“这是本章主将，他现在占在这里”。退场是“刚才那个主将确实败了，这个章节可以结算”。两句说清，再画首尾构图。先把演出结束时的角色姿态、武器方向、相机和舞台摆好。看得清最后要交还给玩家什么，再往前安排第一镜如何露面。RevGame 的活动区域是二维棋盘，最终构图还必须看清棋盘、手牌和交互入口。

可以照下面的顺序制作。前三步拿几何体和临时背景就能试，画师还在画双刀，程序员照样可以开工。

1. **锁终点。** 入场后棋盘中心、主将本来的占格、HUD 和手牌都正常。正式退场后旧主将视图交还资源，结算有路继续。先在没有特效的情况下确认这两个结果。
2. **给每镜一个任务。** 一镜讲沼泽有多低、多湿，下一镜讲刀从哪里过来，再看眼睛，最后看清全身。若每个镜头都负责“震撼”，评审时大家通常只能说“挺晃的”。
3. **定接触帧和走向。** 标出武器掠过、刀口接光、泥线越过身体等节拍。在特写前后各留一点阅读时间。先让运镜和临时音色对上，再加粒子、材质和最终声部。
4. **给环境分层。** 背景交代地点，身体表面显形，前景遮挡或擦镜，地板把力道传回棋盘。先分别开关看作用，再叠起来，主将的脸被亮雾全部盖住就减一层亮度。
5. **验交接。** 从完整播放、重复触发、取消、换场各走一次。把镜头、HUD、输入、声音、特效和资源归属逐项勾掉。演出看了五秒，玩家发现手牌永远点不动，这个结尾值得先修。

同一套编排顺序可以给六章复用，节拍与题材各自设计。下面列的是每章读画的目标，声音别名可直接在后面的 `ContactAt` 中找到。 [六章分镜、关键帧和声音表](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L22) · [原版六章展示](https://github.com/Yokino337088/RevGame/wiki/%E5%85%AD%E7%AB%A0%E4%B8%BB%E5%B0%86%E7%9A%84%E5%87%BA%E5%9C%BA%E9%80%80%E5%9C%BA%E5%92%8C%E6%96%BD%E6%B3%95%E6%BC%94%E5%87%BA)

| 章节 | 入场应该先看见什么 | 退场主要看什么 |
| --- | --- | --- |
| 1 · 星河 | 星尘掠过银刃，再认清全身 | 断刃与星尘的去向 |
| 2 · 烈阳 | 先读日缘，再读弓和箭 | 火羽落下，日冕余焰撤开 |
| 3 · 镜湖 | 水面倒影、水线、杖心先后入画 | 原画与倒影一起向水眼收拢 |
| 4 · 沼泽 | 泥雾里的低位剪影，跟刀背，交刃过面罩 | 连续泥线吞没身体，气泡和水纹接棒 |
| 5 · 极地 | 先看地平线，再看盾脚和角冠 | 盾沿结霜，冰屑分层坠落 |
| 6 · 神殿 | 先认对称柱廊，再看侧窗和发光杖心 | 看衣袍熄光、叶片上浮和杖心余光 |

第三章特别适合练读画。入场动图先找水面和水线，再找杖心。退场动图盯住倒影和角色边缘，看它们怎样朝同一个水眼走。两段动图沿用六章展示页的历史实录，用来观察连续运动。 [镜湖实录及采样说明](https://github.com/Yokino337088/RevGame/wiki/%E5%85%AD%E7%AB%A0%E4%B8%BB%E5%B0%86%E7%9A%84%E5%87%BA%E5%9C%BA%E9%80%80%E5%9C%BA%E5%92%8C%E6%96%BD%E6%B3%95%E6%BC%94%E5%87%BA)

| 镜湖 · 从水面切到杖心 | 镜湖 · 角色连同倒影退出 |
| --- | --- |
| ![镜湖入场实录，水面倒影、水线和杖心依次进入镜头](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/boss-showcase/lake-entry.gif) | ![镜湖退场实录，主将和倒影朝水眼收拢](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/boss-showcase/lake-exit.gif) |

### 先列制作顺序，再把每条轨接到同一次播放

开工先做一张**可以复拍的最后画面**。用第四章的活主将、原棋盘机位和准备界面定一帧。写下中心格、画幅、手牌可点和镜头的角度。入场的最后要回到这套状态，正式退场的最后要看到能继续的结算。拿这两张结束画面倒推，越接近结束，镜头和玩家的控制权越要交回给当前场景。

然后只做出战斗步骤 **准备事件 → 就绪 → 聚焦 → 主体 → 拉回 → 可操作**。在主体阶段随便放一束临时光，成功时能看见，取消时会关。用一次真实落牌去核对恢复。角色、灯、相机可以先用占位物。做到这儿先去点一张牌。牌仍处于冻结状态时，团队至少可以少画五章蒙眼特写来猜原因。

确定步骤可来回跑之后，再依次装配四条表现轨。**先接主将中心和相机，接着接原画帧，最后把场景与音效放到具体拍点。** 镜头每加一个关键点，就暂停在那里确认脸或武器有足够空间。换帧时同时换掉这张原画的武器罩。雾、刀光与声音需要的是同一拍的输入，不需要分别抄一套秒数。最后在正向与中途取消两种结束各验一轮，逐项检查镜头、角色、面板和声音。

第四章的资源单可以缩成五行。以后修改时可以逐行查这份资源的来源、写入环节和归还时机。图里看到的波纹、交刃和泥雾都能追到一项具体写入。

| 装配项 | 实际来源 | 进度消费位置 |
| --- | --- | --- |
| 主将世界锚点 | 战斗给出的真实格坐标与体型 | 相机相对锚点取景，格面波浪也由此出发 |
| 身体和武器表面 | 当前章的八帧原画与遮罩数据 | 同一帧同时提交颜色、透明轮廓和武器标记 |
| 当章舞台 | 棋盘已载入的原画、舞台元素页 | 身体层、环境层读取同一个主体进度 |
| 相机关键帧 | 按章分别编排的入场与退场表 | 聚焦、硬切、镜内缓动、归还棋盘 |
| 声音与结束条件 | 该章武器或解体的接触键、战斗阶段 | 只触发一次的声部和结束时的一次业务交接 |

## 🔧 让 Revolution 按业务顺序播

先认清三个名字。**定义** `RevSequenceDefinition` 是整条演出步骤，构建一次。**运行器** `RevSequenceRunner` 负责每帧推进。**句柄** `RevSequenceHandle` 标记这一次运行，离场可以停止它。眼下更重要的问题是，**谁告诉你可以开始**。入场等真实的 Boss 准备回合，退场等战斗的胜负事实。掉血、棋子死亡与积分归战斗业务，镜头、Shader、音效与横幅归演出。两个部门各自签字，省得一段镜头给存档又发一次奖励。 [动作序列公开门面](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevActionSequence/Facade/RevSequence.cs#L36) · [战斗胜利事实](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Simulation/BattleService.cs#L769)

```mermaid
flowchart TD
    A["Boss 回合进入准备"] --> B["等待棋盘、原画与真实主将就绪"]
    B --> C["相机聚焦、显形、完整拉回"]
    C --> D["登场横幅与棋盘舞动"]
    D --> E["还输入，正常布阵与战斗"]
    E --> F["战斗规则产生 Boss 击败事件"]
    F --> G["接管留下的主将视图"]
    G --> H["慢动作特写、独立退场、棋盘波浪"]
    H --> I["横幅、章节尾声、开放真实结算"]
    C -. "取消或失败" .-> J["清理本次镜头、声音、UI 与视图"]
    H -. "取消或失败" .-> J
```

### 生产代码一 · 入场定义逐行读

下面摘自 `GameFlow.BossIntro.cs`，为每步补上中文注释。`WaitTask` 接收一个返回任务的函数，以及步骤名。带 `Async` 的方法仍是业务自己的代码。Revolution 保证步骤相接、失败处理与收尾。“刀应该在哪一帧”“相机向哪偏”由各步骤实现。 [入场动作序列源码](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L16)

```csharp
// 缓存一份入场定义。同一 GameFlow 重复触发时，以同源拒绝策略保护正在运行的这条。
private static readonly RevSequenceDefinition BossIntroSequence = RevSequence.Create("Boss回合入场", RevSequenceConcurrency.RejectPerSource)
    // 等棋盘、章节背景与活主将到齐，任何等待失败交给取消收尾。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroReadyAsync(), "等待真实棋盘与场景", cancelOnFailure: true)
    // 先拉至特写机位，对焦这一场真实主将。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroFocusAsync(), "主将特写", cancelOnFailure: true)
    // 从这一步开始推进主体时钟，武器光、镜头和原画同拍。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroRevealAsync(), "武器接光与主将落位", cancelOnFailure: true)
    // 等镜头完整回到棋盘，再给后续横幅留出画面。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroReturnCameraAsync(), "镜头完整拉回", cancelOnFailure: true)
    // 配合格面舞动显示登场反馈，等待这一段结束。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroAnnounceAsync(), "闪烁登场与棋盘舞动", cancelOnFailure: true)
    // 正常结束和取消都把面板、声音和镜头通过同一条清理路径归还。
    .Finally(f => f.Do("恢复准备UI与镜头", ctx => ctx.SourceAs<GameFlow>().CleanupBossIntro()))
    // 正常完成标记为 completed，解除入场门禁。
    .OnCompleted(run => run.Context.SourceAs<GameFlow>().FinishBossIntro(true))
    // 取消标记为 cancelled，同样交还流程，并封存整张定义表。
    .OnCancelled(run => run.Context.SourceAs<GameFlow>().FinishBossIntro(false)).Build();
```

`Play(BossIntroSequence, this)` 把触发者传给序列。回调中的 `ctx.SourceAs<GameFlow>()` 正是从本次上下文取回它。`OnBossPrepare` 先终止旧演出，再看当前是否在 Boss 战斗场景，设置运行标志并挂上更新。`TickBossIntro` 用 `Time.unscaledDeltaTime` 推进。这个值是帧走过的真实秒数，不随 `Time.timeScale` 减速。这样，是否允许玩家布阵由业务门禁决定，演出几秒播完由演出定义决定。 [触发与更新方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L43) · [Unity 对 unscaledDeltaTime 的定义](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Time-unscaledDeltaTime.html)

**场景加载完成、出现了一个 Sprite、精灵已经绑住像素**是三个不同的检查。`IntroReadyAsync` 等待过场、棋盘和章节背景，随后从敌方棋子数据里找活着的真实主将。棋盘持有 `PieceView`，图集加载和引擎绑定像素之间也可能相隔几帧。`BeginPortrait` 在更换材质之前还会防守 `sprite.texture == null`。这类错误用 `WaitTask(..., cancelOnFailure: true)` 中止，让准备回合恢复。给某台开发机凑出“先等 0.5 秒”的写法，换一台设备可能刚好就能看见主将先闪一帧、再消失、再登场。 [入场就绪屏障](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L69) · [图集像素绑定防守](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L134)

**只把面板做成透明，按钮依旧可能拦住点击。** RevGame 的 `SetPrepareHidden` 同时设置 `CanvasGroup.alpha`、`interactable` 和 `blocksRaycasts`，保留准备面板和已经装好的手牌。恢复时归还三项。随后 `IsGameplayBlocked` 联合检查入场、胜利、剧情、过场等状态，给真正的战斗逻辑和输入一份答案。另开一个“演出版准备面板”只会让两套面板一起等着接手。 [准备面板三项设置](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L205) · [业务门禁](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs#L165)

### 从准备事件拿到这一局的镜头和角色

入场定义存的是一份步骤表，**真正能改场景的是已经开始播放的那次运行**。事情从 `OnBossPrepare` 做起。它先处理旧演出，把这一局传给运行器，然后让更新回调带非缩放的帧间隔推进。下面是完整事件入口，逐行可以对上屏幕何时禁止操作、什么时候等资源、怎么保留这次播放的句柄。 [OnBossPrepare 完整入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L44)

```csharp
// 进入准备回合时收到事件。回合号由战斗发来，能否登场以实际业务状态为准。
private void OnBossPrepare(int round)
{
    // 先让上一条入场归还镜头和面板，避免两个流程同时写。
    CancelBossIntro();
    // 取真实战斗服务，读取当前回合的主将标志。
    var battle = RevServices.GetRequired<IBattleService>();

    // 只有仍在战斗且确为 Boss 回合时接手。
    if (_disposed || Screen != GameScreen.Battle || !battle.IsBossRound)
    {
        // 其它回合走普通准备流程。
        return;
    }
    // 先立门禁，让准备输入和计时感知正在演出。
    IsBossIntroPlaying = true;
    // 将等待状态交给只读取证与调试界面。
    BossIntroStage = "waiting";
    // 加一代编号，为这一轮的异步等待留下身份。
    ++_introVersion;
    // 尽早隐藏准备按钮和手牌交互，面板仍保留供就绪检查。
    SetPrepareHidden(true);
    // 首次创建本流程的运行器，以后复用。
    _introRunner ??= new RevSequenceRunner();
    // 注册带所有者的更新，使运行器有时钟来源。
    RevMono.AddUpdate(TickBossIntro, owner: this);
    // 播放定义，并把当前实例作为 Source 传入，留下句柄供停止。
    _introHandle = _introRunner.Play(BossIntroSequence, this);
}
```

准备事件发出来的那一帧，场景还没挂齐。继续看完整的 `IntroReadyAsync`。先等渲染与流程的条件，再取真实主将。这里的等待用实际状态，避免动画开播的秒数靠开发机速度碰运气。打开关卡和资源真正就绪之间就算慢了几秒，分镜仍从自己的零点开始。 [IntroReadyAsync 实际就绪屏障](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L69)

```csharp
// 等待正在进入的场景，读取实际在棋盘上的活主将。
private async RevTask IntroReadyAsync()
{
    // 保存这一次播放的代号，等待期间一直核对它。
    int version = _introVersion;
    // 用真实秒设置等待上限，设备再慢也有结束路径。
    float deadline = Time.realtimeSinceStartup + 40;
    // 每一帧重查上一个异步阶段有没有完成。
    while (true)
    {
        // 换场、取消或下一次重播都会使这次等待失效。
        CheckIntroVersion(version);

        // 当前真实时间超过截止点就进入失败分支。
        if (Time.realtimeSinceStartup > deadline)
        {
            // 异常交给 WaitTask 的取消路径，最终恢复准备操作。
            throw new TimeoutException("Boss入场等待资源超时");
        }
        // 取场景实际装配的棋盘视图，准备事件发出时它可能还在加载。
        var board = UnityEngine.Object.FindObjectOfType<BoardView>();

        // 先要求正在切换和加载的流程结束，棋盘与呈现服务都存在。
        if (!IsTransitioning && _loading == null && board != null && board.IsReady && _activePresentation != null
            // 背景原画还得就绪，剧情也已经让出屏幕。
            && _activePresentation.IsChapterBackgroundReady && !IsStoryPlaying)
        {
            // 记下通过上述检查的棋盘，后面几步都用同一个实例。
            _introBoard = board;
            // 同样记下本次演出使用的呈现组件。
            _introPresentation = _activePresentation;
            // 就绪后离开等待循环，开始找主将。
            break;
        }
        // 让出当前帧，给加载和界面刷新执行机会。
        await RevTask.Yield();
    }
    // 从真实战斗读敌方棋子，来源与正常玩法一致。
    var battle = RevServices.GetRequired<IBattleService>();
    // 按这场敌方阵容寻找活主将。
    foreach (var piece in battle.EnemyPieces)
    {
        // 主将标记和存活两项都成立才采用。
        if (piece.IsKing && piece.IsAlive)
        {
            // 保存章号、回合、身份、占格、体型和章节积分，后续使用这份事实。
            _introInfo = new BossDefeatedInfo(battle.Chapter, battle.Round, piece.Id, piece.Pos, piece.Size, battle.ChapterScore, false);
            // 已经找到本回合的主将，结束查找。
            break;
        }
    }

    // 视图就绪但规则没有提供活主将，也是明确的失败状态。
    if (_introInfo == null)
    {
        // 及时走异常清理，避免后面的运镜读取空主将。
        throw new InvalidOperationException("入场没有真实主将");
    }
    // 异步装好的准备面板也重新经过隐藏规则。
    SetPrepareHidden(true);
    // 让棋盘借当前活棋开始显形，并绑定本章背景。
    _introBoard.BeginBossIntro(_introInfo, _introPresentation);
}
```

新人可以在首次进一章和热重播各观察一次 `waiting → focus → reveal`。首次进入时资源需要时间，第二次复用已有棋盘。对照两次的主体进度，确认刀光都在相同的局部拍点触发。需要缩短等待时再看采样，区分哪个资源没好、页面切换在进行、还是剧情还持有屏幕。把门禁一删，玩家能快一拍点手牌，镜头可能紧接着一把切走，现场像同时拿了两个鼠标。

## 🎥 相机、Boss 和场景怎样对上同一拍

入场放大相机的过渡是 `0.4` 秒，第四章主体显形是 `3.79` 秒，归还镜头是 `0.45` 秒。之后才进入等横幅和 `2.4` 秒的舞动。这个组合包含多个时段，**分镜表的 0～1 只对应主体显形那一段**。例如第四章入场 `t=.43` 的切点约在主体段开始后 `1.63` 秒，前面还有 `0.4` 秒聚焦和最长 40 秒的资源等待。用全段的播放秒数直接读分镜，声音总会在不该响的地方响起。 [分段时长与横幅](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L118) · [六章主体段时长](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L68)

```mermaid
sequenceDiagram
    participant Seq as Revolution 运行器
    participant Flow as GameFlow 主体步骤
    participant Boss as 主将原画与舞台材质
    participant Cam as 正交相机
    participant Audio as 武器与解体音效
    Seq->>Flow: 等待就绪与聚焦后，推进主体步骤
    loop 每帧给出同一个 0 到 1 的进度
        Flow->>Boss: t 选原画帧、轮廓、接光与遮镜
        Flow->>Cam: t 选机位、景别和横滚
        Flow->>Audio: 首次越过本章接触点时播放
    end
    Flow-->>Seq: 主体段完成，可进入拉回和后续反馈
```

### 生产代码二 · 同一条进度给画面和声音

下面是 `IntroRevealAsync` 的核心。内部用 DOTween `SetUpdate(true)` 和 `Ease.Linear` 生成一段独立于慢动作的线性进度，不同的视觉轨可以各自用不同曲线。两层工具各有任务。动作序列决定**哪段在执行、接下来去哪**，补间决定**这一帧已经走了多少**。 [主将显形与联动](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L122) · [非缩放补间与完成检查](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L175)

```csharp
// 前一段聚焦完成后，进入会真正推进分镜进度的主体段。
private async RevTask IntroRevealAsync()
{
    // 挂出 reveal 阶段，便于只读工具抓主体。
    BossIntroStage = "reveal";
    // 先播放本段的入场底音，句柄由本场持有。
    _introSound = RevSound.Play("BossEntrance", volume: .36f);
    // 一次播放单独留一面旗，武器重音最多触发一次。
    bool sounded = false;
    // 按当前章节的主体时长，用独立真实秒补间提供 t。
    await IntroTweenAsync(_introBoard.BossIntroSeconds, t =>
    {
        // 角色按同一 t 换帧、调整武器光并更新舞台。
        _introBoard.SetBossIntroProgress(t);
        // 相机混合保持完整特写，进度 t 选入场轨的机位。
        _introPresentation.SetBossFocus(IntroCenter, _introInfo.BodySize, 1f, _introInfo.Chapter, t, false);
        // 首次到达或越过接触关键点才进入，跳过若干帧也仍能响。
        if (!sounded && BossPortraitShot.ContactAt(_introInfo.Chapter, false, t) is string cue)
        {
            // 先记录这一场已播放重音，下一帧不会重复起播。
            sounded = true;
            // 启动章节重音并保存本次声音句柄。
            _introContact = RevSound.Play(cue, volume: .38f);
        }
    // 等待这一整段推进完，再由序列进入拉回。
    });
    // 把活棋的渲染和待机监听交还棋盘。
    _introBoard.EndBossIntroVisual();
}
```

`ContactAt` 返回的是“走到或越过关键点就取得音色”。这给低帧率留了余地。譬如从 `.42` 直接走到 `.46`，仍能命中 `.43` 的音效。把它写成 `t == .43f`，测到正好响一次可以去买彩票。正式退场用自己的关键点和音色，同样只起播一次。第四章入场接触用 `Boss_HydraFangs`，退场解体用 `Boss_SwampMaw`。 [接触点、键位索引和声音别名](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L84)

### 生产代码三 · 镜头先找谁，再决定看多大

**棋盘下标、世界坐标、画面 UV 各有单位。** 主将可能占多格，`Position.ToWorldPosition(...)` 先把占位起点换成 Unity 世界坐标，再加上 `(BodySize - 1) × CellSize / 2` 的横纵偏移，才到身体中心。比如从占位起点算起、边长为两格的主将，两个方向各补半格。近景直接对住占位起点，就可能郑重其事地给脚边空地一个大特写。

`BossPortraitShot.Sample` 返回 `Vector4(x, y, z, w)`。`x/y` 是按角色取景尺度计的横纵偏移，`z` 是正交景别的倍率，`w` 是屏幕平面里的旋转角（横滚）。这些值相对于主将中心写。下次把同一个 Boss 布到棋盘另一边，可以原样使用同一份偏移表。 [中心锚点](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L109) · [机位数据结构](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L8)

下面是完整的 `SetBossFocus`。前半截开发态代码保存实际提交前的机位和镜号，末尾读取提交后的结果。中间真正调整镜头的代码还会在第一次接管时保留原旋转与 HUD。拿它调第四章时，分清 `blend` 是接管多少，`progress` 是分镜到了哪一拍。 [相机参数计算与实镜统计](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.BossFocus.cs#L31)

```csharp
// 输入主将世界中心、占格边长、接管权重、章号、主体进度和入退场方向。
public void SetBossFocus(Vector3 position, int bodySize, float blend, int chapter, float progress, bool exiting)
{
    // 用本章分镜得到横纵偏移、景别倍率和横滚。
    Vector4 shot = BossPortraitShot.Sample(chapter, exiting, progress);
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
    // 开发态记住选中这台棋盘相机。
    Camera measured = boardCamera;
    // 记下提交之前的真实相机位置，用于现场取样。
    Vector3 previous = measured == null ? Vector3.zero : measured.transform.position;
    // 同样读取实际的正交大小。
    float previousSize = measured == null ? 0f : measured.orthographicSize;
    // 记录屏幕平面绕 Z 轴的朝向。
    float previousRoll = measured == null ? 0f : measured.transform.eulerAngles.z;
    // 从同一分镜数据读实际应到的镜号。
    int shotNumber = (int)BossPortraitShot.Montage(chapter, exiting, progress).x;
    // 尚未接管原旋转时，说明这一段的统计也要从头开始。
    if (!_ownsPortraitRotation)
    {
        // 清空上一段的镜号。
        _measuredPortraitShot = 0;
        // 清空历史切镜计数。
        ObservedPortraitCuts = 0;
        // 清空上次报告的位置和景别跳变。
        LastPortraitJump = 0;
        // 清空上次报告的横滚跳变。
        LastPortraitRollJump = 0;
    }
#endif
    // 把体型换成取景尺度，小体型至少保留 1.25 个世界单位的基础值。
    float size = Mathf.Max(1.25f, bodySize * .83f);
    // 用相对偏移乘尺度，再加到主将中心上。
    _bossFocusPosition = position + new Vector3(shot.x, shot.y, 0) * size;
    // 用分镜景别倍率乘基础尺度，得到特写目标。
    _bossFocusSize = size * shot.z;
    // 接管权重限到 0～1，保证始终在全景和特写之间。
    _bossFocusBlend = Mathf.Clamp01(blend);
    // 本次第一次接管且能拿到真实相机时，才保存快照。
    if (!_ownsPortraitRotation && boardCamera != null)
    {
        // 保存原始世界旋转。连续调用时不能覆盖成演出中的角度。
        _beforePortraitRotation = boardCamera.transform.rotation;
        // 记住一起调整显隐的战斗 HUD。
        _portraitHud = Revolution.RevUI.Get<RevGame.UI.BattleHudPanel>();
        // 标记这条表现流程现在拥有相机横滚的写入权。
        _ownsPortraitRotation = true;
    }
    // 横滚按接管权重缩放，拉回时也会平滑归零。
    _portraitRoll = shot.w * _bossFocusBlend;
    // HUD 有可能当时还没打开，空值时相机可以照常工作。
    if (_portraitHud != null)
    {
        // 按同一接管权重调整需要淡出的战斗读数。
        _portraitHud.SetPortraitBlend(_bossFocusBlend);
    }
    // 用当前棋盘布局和演出参数合成，再一次提交给真实相机。
    FitCamera();
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
    // 只有观察到镜号确实前进时，才统计切镜幅度。
    if (measured != null && _measuredPortraitShot > 0 && shotNumber > _measuredPortraitShot)
    {
        // 位置位移与正交大小变化合计为这一处的跳变量。
        LastPortraitJump = Vector3.Distance(previous, measured.transform.position) + Mathf.Abs(previousSize - measured.orthographicSize);
        // 用最短角度差算横滚，避免跨过 0 度时算成转了一整圈。
        LastPortraitRollJump = Mathf.Abs(Mathf.DeltaAngle(previousRoll, measured.transform.eulerAngles.z));
        // 开发验收有可观察阈值。位置与景别合计过 .05，或横滚超过 2 度。
        if (LastPortraitJump > .05f || LastPortraitRollJump > 2f)
        {
            // 符合阈值才记一次真实跳变，单独镜号变化不能充数。
            ObservedPortraitCuts++;
        }
    }
    // 把当前镜号留给下一帧比较。
    _measuredPortraitShot = shotNumber;
#endif
}
```

正交相机的 `orthographicSize` 是画面在世界单位里的**一半高度**。从 `6.23` 改到 `1.20`，世界里可见的竖直范围从约 `12.46` 缩到 `2.40`，所以角色在画面里变大。把这种相机沿 Z 推近，物体的投影大小不会因此改变。生产 `FitCamera` 先按分辨率、安全区和棋盘宽高求基础构图，再将能量震动与主将特写按顺序合成，最后只提交发生变化的位置、大小与旋转。缩放时顺手跟随重算背景构图，狭长窗口也有对应的基础布局。 [Unity 正交相机大小](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Camera-orthographicSize.html) · [棋盘相机合成](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.cs#L161)

**镜头之间可以切，镜头之内可以走。** 第四章入场有三处 `CutIn`，在 `.21`、`.43` 和 `.73`。前一镜还在低处，到了切点可以直接跳到刀背或面罩的视角。下面的 `Sample` 说明了不连续的机位怎么做。 [第四章入场数据](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L42) · [Sample 原实现](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L129)

```csharp
// 给出章节、演出方向和这段已经走过的比例，返回一帧相机姿态。
internal static Vector4 Sample(int chapter, bool exiting, float time)
{
    // 先选入场或退场，再用从零开始的下标取章节。
    Key[] track = (exiting ? Exits : Entries)[chapter - 1];
    // 从第二个键开始找区间，因为每个区间都需要前一个键。
    for (int i = 1; i < track.Length; i++)
    {
        // 第一个时间还大于当前进度的键，就是这一段的右端。
        if (time < track[i].Time)
        {
            // 右端如果是切点，中间这段留在前一个姿态。
            if (track[i].CutIn)
            {
                // 到切点前保持上一镜。等于切点时，外层严格小于的条件会跳过此分支。
                return track[i - 1].Pose;
            }
            // 把当前进度映射成两个键之间的 0 到 1，例如半程得到 .5。
            float local = Mathf.InverseLerp(track[i - 1].Time, track[i].Time, time);
            // 镜内逐项插值。三次曲线让位移、景别和横滚在两端放慢。
            return Vector4.LerpUnclamped(track[i - 1].Pose, track[i].Pose, local * local * (3f - 2f * local));
        }
    }
    // 抵达最后的键后，保持这一镜的姿态。
    return track[track.Length - 1].Pose;
}
```

`time == track[i].Time` 时，`<` 条件已过，这一帧从新镜头起采样。`Montage` 用同一份 `CutIn` 找当前镜号和最近切点，并输出遮镜强度、擦过进度与切点编号。Shader 按这些值画经过镜头的泥雾，当机位跳变时，屏幕上也正好有一个能读懂的前景动作。**机位数据和遮镜共用切点。** 调 `.43` 到 `.46` 时，不用跑去另一个倒计时改一次“差不多”的数字。 [遮镜参数计算](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L99) · [按章节擦镜](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossCinematicFields.cginc#L50)

### 横屏构图好看了，换个窗口再试一次

把开发机上的一张大图审过，再把同一段放进更宽和更窄的画面。固定 `chapter`、`t` 和角色尺寸，先看首个镜头的主体是否进入安全区。切到最紧的一镜时，确认能同时读到武器和动作方向。最后检查棋盘两列边缘是否完整。按住屏幕中间只看脸，很容易错过手牌在侧边被裁掉。正交相机的横向世界范围等于纵向范围乘屏幕宽高比。比例缩小一截，横向留白也少一截。入场时已经占据全屏的大刀，在窄画面里最先出界。布局和镜头关键帧在这里一起决定结果。 [棋盘宽高比和安全区计算](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.cs#L168)

新章节作者还要把武器锚点画在对应坐标系里。Shader 特写里的 `WeaponPivot()` 是原画内的局部位置，适合算哪片像素先亮。玩法特效的 `BossPortraitShot.Weapon(chapter)` 也查章节锚点，用到发射位置时还要跟着精灵变换，最后才能投到屏幕。两个入口可以都服务于同一把刀，屏幕像素、图内位置和世界坐标要各翻译一次。排查时先把锚点画成一个静止点，单看一帧是否钉在刀锋上，再开动画。 [原画里的武器点](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L39) · [武器世界挂点入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L74)

### 生产代码四 · 主将看起来动了，坐标究竟动了哪一个

RevGame 这个实际效果用 **二维原画换帧、Shader 取样偏移和相机变化**。入场先借用棋盘里那个真实 `PieceView`，占格和碰撞规则继续认原来的棋子。`HoldBossDefeat` 停止旧待机和移动更新，暂停血条、底座等附属渲染。`SetPortraitProgress` 每帧决定眼下取八帧原画中的哪一张，与镜头一起改变角色的视觉位置。完成后，活棋恢复普通材质、帧序和监听。正式击败有单独的死亡视图生命周期，下一节接着讲。 [借现有主将视图](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossIntro.cs#L17) · [保留与隐藏附属层](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L95)

下面是完整的 `SetPortraitProgress`。从入口检查、原画换帧、舞台显隐，到给两个渲染器提交参数，都发生在同一次更新里。最值得对照的是，**换帧时，原画像素和武器数据必须换成同一张**。一张显示第三帧，另一张还在给第二帧的刀刃照灯，会在画面上表现为发光跑出刀口。 [身体帧、表面数据与完整提交](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L237)

```csharp
// 把当前进度同步给身体原画与舞台两个渲染器。
public void SetPortraitProgress(float progress)
{
    // 未开始演出或身体渲染器不存在时跳过本帧。
    if (!_bossDeathActive || bodyRenderer == null)
    {
        // 旧的回调到达这里，不能把新阶段重新改成特写。
        return;
    }
    // 把传入进度限制到 Shader 和分镜都能使用的范围。
    float time = Mathf.Clamp01(progress);
    // 入场用正弦跨帧再回落，退场随时间向前取整数步数。
    int stride = _bossArriving ? Mathf.RoundToInt(Mathf.Sin(time * Mathf.PI) * 6f) : Mathf.FloorToInt(time * 6f);
    // 把帧号折回 0 到 7，超过末帧时按往返顺序折返。
    int index = 7 - Mathf.Abs((_portraitFirstFrame + stride) % 14 - 7);
    // 身体、武器数据与场景轮廓都用这个实际帧号。
    Sprite frame = _bossArt.Frames[index];
    // 换到新帧才改两个 Sprite 引用，连续帧可复用。
    if (bodyRenderer.sprite != frame)
    {
        // 身体渲染器换到新原画。
        bodyRenderer.sprite = frame;
        // 舞台需要原画轮廓时，读取同一帧。
        _bossDeathAura.sprite = frame;
    }
    // 从 Unity 取这张图在精灵图集里的外边界。
    Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(frame);
    // 清空上次的参数值，重用这块内存，避免沿用前一拍的背景。
    _bossDeathProperties.Clear();
    // 把入场或退场的选择给 Shader，两种状态各读自己的轨道。
    _bossDeathProperties.SetFloat(ArrivalId, _bossArriving ? 1f : 0f);
    // 把统一进度给着色程序，武器、溶解和环境都由它决定。
    _bossDeathProperties.SetFloat("_Progress", time);
    // 让大舞台知道它与角色原画的缩放比。
    _bossDeathProperties.SetFloat("_ShellScale", PortraitRoomScale);
    // 用同一方向和时间计算遮镜数据，把最近切点交给舞台。
    _bossDeathProperties.SetVector("_Montage", BossPortraitShot.Montage(_bossArt.Chapter, !_bossArriving, time));
    // 用实际精灵和编号找表面数据矩形，保证武器光贴住刀口。
    _bossDeathProperties.SetVector(SurfaceTileId, SurfaceRect(frame, index));
    // 章节背景装配完成时才提供给舞台采样。
    if (_portraitScenery != null)
    {
        // 写入这局已经加载的章节原画纹理。
        _bossDeathProperties.SetTexture("_StageScenery", _portraitScenery);
        // 同时写入原画在纹理中的有效区域，防止背景串格。
        _bossDeathProperties.SetVector("_SceneryRect", _portraitSceneryRect);
    }
    // 主体接近首尾时关舞台，避免占着画面影响交接。
    _bossDeathAura.enabled = time > .001f && time < .999f;
    // 把外边界转换为左下坐标与宽高，让 Shader 在当前帧矩形内反查。
    _bossDeathProperties.SetVector("_FrameUV", new Vector4(uv.x, uv.y, uv.z - uv.x, uv.w - uv.y));
    // 提交精灵实际绑定的图集纹理。
    _bossDeathProperties.SetTexture("_MainTex", bodyRenderer.sprite.texture);
    // 让身体沿用共享演出材质，读取本棋子的临时参数。
    bodyRenderer.SetPropertyBlock(_bossDeathProperties);
    // 把同一快照交给舞台层，使轮廓、背景和身体对在同一拍。
    _bossDeathAura.SetPropertyBlock(_bossDeathProperties);
}
```

如果主将真的要走进场，先定用途。**演出专用代理或显示子节点**可以用 `MoveTo` 改世界位置，文末的胶囊就是这种方案。进了战斗的主将要从 A 格走到 B 格，则由规则系统确认落格和碰撞，再让视图追过去。把 `MoveTo` 直接指向战斗棋子的根节点，能让画面位置、可选中位置、攻击距离各说各话。定位时给格中心加可视参照，盯住占格记录与显示节点，先看是哪一处在移动。

在原画上做位移的关键是**反向查像素**。想让某一点看起来向右走，屏幕当前位置就去原画更左的地方找颜色。Shader 还需了解这张精灵在图集上的矩形。`PortraitSource` 先把局部 `q` 映射到 `_FrameUV`，再把局部越界的像素变透明。这样位移不会把隔壁精灵拽过来。第四章入场用交刃时段 `sweep` 改身体和刀周围的取样，轨道走到末尾时回到原图。退场 `ExitCoordinates` 在 `t=.14` 之后加大向上的取样偏移，所以画面里可见轮廓向下沉，同时给横向一点随高度变化的晃动。 [图集内的像素反查](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L14) · [入场和退场坐标轨](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L56)

下面把生产的两套坐标函数列全。`uv` 是片元（等待计算颜色的画面点）在角色图上的局部位置，Shader 返回的位置才用于反查源图。计算结果越偏，画面看起来动得越多。同一个 `t` 的入退场时间都正向推进，选择哪一种位移由正在播放的轨道决定。阅读时可以先沿第四章的分支，再对照镜湖的杖心为什么要写成环绕。 [入场反向取样坐标](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L57) · [独立的解体坐标](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L83)

```hlsl
// 返回屏幕这一点应该去源图哪里取样。t 从入场头正向走到尾。
float2 ArrivalCoordinates(float2 uv, float t)
{
    // 开始保留大幅偏移，到 .77 左右归零，最后能与原画对齐。
    float left = 1 - smoothstep(.02,.77,t);
#if SHOWCASE_CHAPTER == 1
    // 星辰先偏向斜线一侧，再用高度和正弦带出沿剑的轻扭。
    return uv - float2(-.20,.15)*left - float2(.065,-.024)*sin(3.14159*t)*left*(uv.y-.24);
#elif SHOWCASE_CHAPTER == 2
    // 烈阳拉弓的短波，早段升起再落回。
    float draw = sin(3.14159*saturate(t/.52)) * .12;
    // 放弦后增加另一段短促回弹。
    float recoil = sin(3.14159*saturate((t-.46)/.25)) * .046;
    // 合上斜入的位移、靠近弓身的形变和回弹。
    return uv + float2(.15*left + draw*(1-saturate(abs(uv.y-.5)*2)) - recoil, .035*left);
#elif SHOWCASE_CHAPTER == 3
    // 镜湖绕杖心移动，先把取样坐标换成以杖心为原点。
    float2 p = uv-WeaponPivot();
    // 按距杖心远近改变旋转量，再给同一拍的水流加一段扰动。
    return WeaponPivot()+DeathRotate(p, left*(.19-length(p)*.28)) + float2(sin(uv.y*18-t*9)*.026,.10)*left;
#elif SHOWCASE_CHAPTER == 4
    // 沼泽交刃波形从 .19 升起，.44 后回落，尾段完整归零。
    float sweep = smoothstep(.19,.43,t) - smoothstep(.44,.65,t);
    // 按原画高度修改横移方向和幅度，叠加交刃剪切与小幅竖移。
    return uv + float2((.24-.36*smoothstep(.25,.70,uv.y))*left + .10*sweep*(uv.y-.46), .052*left);
#elif SHOWCASE_CHAPTER == 5
    // 极地的盾击短波从 .47 左右起，约 .23 个主体进度后消退。
    float strike = sin(3.14159*saturate((t-.47)/.23));
    // 让盾击期间角色在宽高上受压并归位。
    return float2((uv.x-.5)/(1+.058*strike)+.5, (uv.y-.12)/(1-.09*strike)+.12+.20*left);
#else
    // 神殿把杖心作为形变支点。
    float2 pivot = WeaponPivot();
    // 把坐标改成相对支点的偏移。
    float2 p = uv-pivot;
    // 加入轻微倾斜与上移，再放回原图支点。
    return pivot + float2(p.x/(1-left*.26)-left*.12*p.y,p.y+left*.08);
#endif
}
```

```hlsl
// 正式退场使用独立变形，t 从完整角色正向走到消失。
float2 ExitCoordinates(float2 uv, float t)
{
    // 前 .14 先读清角色，随后逐渐增大散开或沉没的幅度。
    float drift = smoothstep(.14,1,t);
    // 准备以原画中心为基准的坐标，供部分章节切片。
    float2 p=uv-.5;
#if SHOWCASE_CHAPTER == 1
    // 星辰把主将沿斜向划为多条碎片带。
    float band = floor((p.x*.62+p.y)*12);
    // 每条带带着不同横纵偏移，形成星尘分离。
    return uv - float2(.28,.17)*(frac(band*.618+.34)-.23)*drift;
#elif SHOWCASE_CHAPTER == 2
    // 烈阳用另一个斜向网格分出火羽。
    float feather = floor((p.x*.48+p.y)*9);
    // 让各组像素朝不同方向下落。
    return uv + float2((frac(feather*.618)-.44)*.28, .12+frac(feather*.414)*.27)*drift;
#elif SHOWCASE_CHAPTER == 3
    // 在镜湖原画下方定位漩涡中心。
    float2 drain = float2(.51,.36);
    // 把从屏幕点到中心的距离放大去取样，画面上会见到图像缩到中心。
    p = (uv-drain)/lerp(1,.24,drift);
    // 不同半径用不同旋转量，让原画带着扭转卷进去。
    return drain + DeathRotate(p, drift*(2.6-saturate(length(p))*1.8));
#elif SHOWCASE_CHAPTER == 4
    // 沼泽往原画上方反查，让看见的身体下沉，并按高度轻摆。
    return uv + float2(sin(uv.y*19+t*7)*.027*drift,drift*.40);
#elif SHOWCASE_CHAPTER == 5
    // 极地把原画分块。
    float2 tile=floor(float2(uv.x*6.8+uv.y*1.9,uv.y*5));
    // 同一块用固定散列值，让位移在相邻帧稳定。
    float seed=DeathHash(tile);
    // 用这个数给冰片不同的横向偏移与落下幅度。
    return uv+float2((seed-.46)*.24, (.07+.48*seed)*drift)*drift;
#else
    // 神殿按斜向分出叶片带。
    float leaf=floor((uv.x+uv.y*.33)*11);
    // 让各组沿不同距离上浮，后段逐渐远离身体。
    return uv-float2(sin(leaf*2.4+drift*2)*.15,.10+.31*frac(leaf*.618))*drift;
#endif
}
```

若自己做一段三维主将进场，画面真的需要从门口走到中间，就把时间轴的 `MoveTo` 接到演出代理。脚底接地高度固定，武器位置跟随子节点，结束落到一份事先约定的站位。正式规则的移动则通过格坐标和合法性来提交。核对是否“移对了”时，画一个不会跟随原画动的格中心，边看角色相对它的位移，边读棋盘视图的占位。两条数据对上后，再接落地光和地面烟。

### 生产代码五 · 场景里哪些东西分别在动

特写开始时，身体的 SpriteRenderer 换到当前章节的演出材质。`BossDeathAura` 是单独的 SpriteRenderer，排序低身体一层，按 `PortraitRoomScale` 放大，特写前后都可以关掉。`SetPortraitProgress` 同时交给两层这几个数据，身体的高光和后面景物的变化于是对上同一拍。 [舞台层创建与排序](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L149) · [第四章材质输入](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/Chapter04_Swamp.shader#L4)

| 输入 | 这一项控制什么 | 调试时做什么 |
| --- | --- | --- |
| `_FrameUV` / `_MainTex` | 当前原画帧在精灵图集里的像素范围、轮廓与颜色 | 先停在单帧，确认角色没有串图 |
| `_ShowcaseMap` / `_SurfaceTile` | 八帧表面数据页中的相应一格，角色浮雕光与武器遮罩 | 暂时关舞台，只看刀光是否贴刀 |
| `_StageFields` | 六章共用一页排布的独立元素数据 | 固定同一个进度，检查章号和取样格 |
| `_StageScenery` / `_SceneryRect` | 当前真实章节背景及其有效矩形 | 看色彩、折射和扰动是否取到本章的风景 |
| `_Progress` / `_Arrival` / `_Montage` | 主体时钟、入退场选择及遮镜时序 | 先记下分镜号，再查画面里是哪一层时间偏了 |

下面从 `ShowcaseFrag` 摘出两组相关行。正式技能的分支在完整源文件里另有判断。特写的身体与舞台都读 `t`，所以可以让人物淡了、泥水还留着。 [着色器的流程分支](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L298)

```hlsl
float t = saturate(_Progress);   // GPU 把 C# 提交的主体进度限制到 0～1。
float2 screen = StageScreenUV(i.vertex); // 转成当前画面的归一化位置，场景擦镜用它。
// 此处略去正式技能全屏效果的独立分支。
float2 uv = DeathLocal(i.texcoord); // 把图集坐标转换成当前棋子图内坐标。
if (_Overlay > .5) return PortraitRoom(i, (uv - .5) * _ShellScale, screen, t, _Arrival > .5);
                                 // 大舞台层画章节原画、漂移、前景遮镜和余波。
if (_Arrival > .5) return ArrivalBody(i, uv, screen, t);
                                 // 身体层入场，从武器一侧显形并接光。
return ExitBody(i, uv, screen, t); // 身体层退场，使用独立的位移与消失顺序。
```

看第四章的一道水纹。先由距脚下的椭圆形距离减去随时间扩大的半径，得到波峰位置。两道 `smoothstep` 算主环和较弱的副环，再乘一份噪声，让波纹断成几段。最后，波峰一方面略微挪动章节原画的采样位置，另一方面给湿泥加一点反射。分别关掉偏移和上色来调，很容易看出场景水纹和角色被雾遮住的区别。镜湖章多一步，水线以下还按当前棋子帧作倒影并扭曲。两个章节可以共用进度与材质入口，画出的运动各有原因。 [第四章背景波纹、真实原画取样](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L213) · [第三章倒影取样](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L241)

**棋盘上的波浪交给棋盘，而水纹留在 Shader。** 入场 `SetBossIntroDance` 用 `sin(πt)` 把起点和终点的高度压回零，再按各格本来的行、列加错开的相位。退场 `SetVictoryBoardWave` 则从主将到每格算距离，近格先起、远格后起。格子只挪可见层，碰撞和格坐标稳在原地。活动格面会暂停静态深度遮挡，结束后先归位再恢复深度，背后的原画才能跟着正确裁切。 [入场格子错拍](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossIntro.cs#L54) · [退场波浪与深度复位](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossVictory.cs#L105) · [格面的可见层](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Cells/BoardCellView.Victory.cs#L70)

开发时还可以重点看**大面积透明像素画了几层**。舞台虽然由一张 SpriteRenderer 画，接近满屏时每个画面像素仍要过一遍片元着色。复制三张雾层，不能按“就三个物体，应该很便宜”来估。保持静止段关掉舞台，读取纹理时复用已绑定的章节材质、背景和属性块。若要加厚雾或增加采样，在同机同镜头用 GPU 时间、绘制事件和真机实录对比。只数 Draw Call 很容易漏掉这里的成本。 [演出舞台启闭和共享属性](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L154)

### 从目前这一帧的背景提取颜色

下面是生产中的完整 `StageLandscape`。`p` 是靠近主将的局部位置，`screen` 是当前视口位置，`t` 是入场或退场共用的主体进度。聚焦后还能看见同章的场景，是因为 `_StageScenery` 仍指向加载好的真实原画。环境函数先计算当前章的光色、轻微屏幕扰动和前景遮挡，再把这些结果合进采样。它可以扭动背景看起来的位置，棋盘的实际背景节点仍接受正常布局管理。 [StageLandscape 完整方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L199)

```hlsl
// 给出角色附近坐标、屏幕坐标、主体进度、入退场方向和主题光，返回这一点的场景颜色。
half3 StageLandscape(float2 p,float2 screen,float t,bool entering,half3 key)
{
    // 把这章的元素数据、分镜遮挡和同一个进度算成颜色、密度、扰动和前景。
    StageField element=ElementStage(SHOWCASE_CHAPTER,screen,p,t,_Montage,entering);
    // 景别改变时远处地平线只轻微跟随镜头。宽景保留边缘的屋顶、岸线和柱廊。
    // 将跟屏幕的宽构图与附近局部坐标混合。镜头越近，背景也只轻微跟随。
    float2 q=lerp(float2(.5,.50)+(screen-.5)*float2(.96,.91),float2(.5,.48)+p*float2(.25,.33),.23);
    // 用贴近脚下的局部高度控制每种地面效果。
    float foot=p.y+.38;
    // 先把额外反光清为零，各章在自己的分支决定如何添加。
    half air=0;
#if SHOWCASE_CHAPTER == 1
    // 星辰用一条随时间横斜移动的光带。
    air=(1-smoothstep(.014,.11,abs(p.y-p.x*.56-.38+t*.35)))*.16;
#elif SHOWCASE_CHAPTER == 2
    // 烈阳用随位置和时间变化的正弦做微弱的热光。
    air=smoothstep(.70,.97,sin(p.x*3.8+p.y*1.9+t*.85))*.12;
#elif SHOWCASE_CHAPTER == 3
    // 镜湖用波形偏移背景的横向取样位置，水面随这一拍抖动。
    q.x+=sin(q.y*34-t*5)*.005;
    // 让靠脚下的环纹更明显，离开水面后快速衰减。
    air=(1-smoothstep(.012,.048,abs(frac(length(float2(p.x,foot*3))*2.4-t*1.7)-.5)))*exp2(-abs(foot)*8)*.32;
#elif SHOWCASE_CHAPTER == 4
    // 沼泽在横向原画取样加入微小波动。
    q.x+=sin(q.y*24+t*4)*.004;
    // 用椭圆距离取水纹位置，退场时水纹中心轻微移动。
    float pool=length(float2(p.x,(foot+(entering?0:t*.15))*3.3));
    // 让波峰半径从 .12 长到 .83，再加入横向轻微摆动。
    float crest=pool-lerp(.12,.83,t)+.022*sin(p.x*16+t*2);
    // 用两个窄带形成主环和较弱的副环。
    float ripple=(1-smoothstep(.004,.028,abs(crest)))+.44*(1-smoothstep(.005,.019,abs(crest+.064)));
    // 用局部噪声保留一些断开的波纹段。
    float broken=smoothstep(.27,.78,DeathNoise(p*float2(7,13)+t*.32));
    // 波峰主要扭动泥水原画，只在迎光的断弧上留下微小反射。
    // 波峰经过时沿竖向微调背景取样，只在演出包络内生效。
    q.y+=ripple*broken*.013*Envelope(t);
    // 逐渐远离脚底时减弱这些波纹的反光。
    air=ripple*broken*exp2(-abs(foot)*5)*.13;
#elif SHOWCASE_CHAPTER == 5
    // 极地高亮靠近脚下、随时间向外移动的冰裂。
    air=(1-smoothstep(.01,.10,abs(foot+.045*sin(p.x*11))))*exp2(-abs(abs(p.x)-t*.84)*5)*.43;
#else
    // 神殿从材质读主束与外光宽度，最少留出可见范围。
    float aperture=max(.025,_BeamWidth)+max(.03,_BeamGlowWidth);
    // 求当前点在一束周期性光中的相对位置。
    float shaft=abs(frac((p.x+p.y*.14-t*.065)/max(.5,_AuraScale))-.5);
    // 用光宽和输入亮度确定这一束的局部强度。
    air=(1-smoothstep(aperture*.15,aperture,shaft))*saturate(_BeamBrightness*.28)*.18
        // 按高度和长度裁掉远离光源的部分。
        *smoothstep(-.65,-.65+max(.2,_BeamLength),p.y);
#endif
    // 扰动全算完再映射到本章背景矩形，限制在纹理格内沿。
    float2 uv=_SceneryRect.xy + clamp(q+element.warp,.008,.992)*_SceneryRect.zw;
    // 到已加载的实际章节原画采颜色。
    half3 painting=tex2D(_StageScenery,uv).rgb;
    // 按 RGB 权重计算一份亮度，后面可染成章节光色。
    half value=dot(painting,half3(.29,.57,.14));
    // 从中心向外围拉低曝光，让演员更易读。
    half exposure=.72-smoothstep(.32,1.8,length(p*float2(.67,1)))*.38;
    // 计算脚底接触区的暗部，把人物放回地面。
    half contact=exp2(-p.x*p.x*12-foot*foot*180)*.50;
    // 混合章节染色与原画颜色，再应用曝光。
    half3 landscape=lerp(value*(.33+key*.58),painting,.79)*exposure;
    // 按元素密度混入本章环境色。
    landscape=lerp(landscape,element.color,saturate(element.density));
    // 叠加靠近观众的材质颜色，屏幕里能看见前后层次。
    landscape=lerp(landscape,element.color*.68+key*.11,element.front*.73);
    // 应用接触阴影，再把随时间开关的章节反光加回来。
    return landscape*(1-contact)+lerp(key,_Primary.rgb,.25)*air*Envelope(t);
}
```

要调第四章余波时，先在同一拍降低 `q.y` 的扰动大小，观察背景是否还像水面动。再只改 `air` 的强度，观察断开的亮弧。这两个量分别管取样位置和反光。如果只是嫌主将脸太亮，先查身体的表面材质，调暗整个景深层可能连脚下的水线也一起看不见。

## 🧹 退场之后谁继续接管

入场与退场各有自己的 `RevSequenceDefinition`。前者讲“谁来了”，后者讲“已经发生了什么，并把结果交还给玩家”。退场的相机从完整主将起拍，之后找身体退出的方向，最后回棋盘。把入场曲线倒过来，只能得到“主将从来时那边走回去”。战斗里真正需要的是把注意力从主将交给棋盘和结算。 [独立退场分镜](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L57) · [退场步骤定义](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L16)

**退场定义把顺序也写进了代码。** 游戏先得出胜负，外部表现依序等聚焦、解体、棋盘回拍和横幅，最后才交剧情。每个 `WaitTask` 都可以调用一个跨帧的方法。只要前一步还占着镜头，后一段就没有机会先把横幅弹到主将脸上。 [BossVictorySequence 完整定义](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L16)

```csharp
// 为这份流程定义退场步骤，同一个 GameFlow 同时只能播一条相同序列。
private static readonly RevSequenceDefinition BossVictorySequence = RevSequence.Create("Boss击败章节演出", RevSequenceConcurrency.RejectPerSource)
    // 先聚焦并取得真实死亡视图或预演借用的活棋。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().VictoryFocusAsync(), "慢动作主将特写", cancelOnFailure: true)
    // 等待本章的镜头、解体、武器重音一起跑完。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().VictoryDeathAsync(), "本章专属死亡", cancelOnFailure: true)
    // 让视线随着棋盘波浪回到正常构图。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().VictoryWaveAsync(), "棋盘胜利波浪", cancelOnFailure: true)
    // 世界视图复位以后再显示胜利和章节积分。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().VictoryBannerAsync(), "击败与章节积分", cancelOnFailure: true)
    // 正式胜利接剧情，预演直接跳过这一步。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().VictoryStoryAsync(), "章节收尾剧情", cancelOnFailure: true)
    // 两种结束都立即归还时间、镜头、声音和视图。
    .Finally(f => f.Do("恢复时间镜头与视图", ctx => ctx.SourceAs<GameFlow>().CleanupVictoryVisuals()))
    // 完成后把正常结果交给流程处理。
    .OnCompleted(run => run.Context.SourceAs<GameFlow>().FinishVictory(true))
    // 取消时也通知流程。已经发生的胜利继续走真实结算。
    .OnCancelled(run => run.Context.SourceAs<GameFlow>().FinishVictory(false))
    // 创建可重复播放的定义，后续每次调用 Play 才开一次运行。
    .Build();
```

### 生产代码六 · 死亡表现从真实战斗结果接手

正式战斗里，`BattleService` 先定胜负、刷新积分和结算阶段。玩家在 Boss 回合获胜时，`BossDefeatedInfo` 保存本次的章节、回合、主将编号、格坐标、体型、积分和是否仍活着，作为演出事实。比如残血达标的擒王，主将模型仍可能活着，表现层可以借它原来的视图演出。等表现结束，结算仍使用早已确认的胜负。 [战斗事实与事件顺序](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Simulation/BattleService.cs#L762) · [擒王视图交接](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossVictory.cs#L29)

这段是正式击败事件到达的入口。`RecordClear` 写入章节通关进度，后面的演出取消也不再重做战斗。 [真实胜利入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L52)

```csharp
private void OnBossDefeated(BossDefeatedInfo info)
{
    if (_disposed || IsBossVictoryPlaying || Screen != GameScreen.Battle)
    {
        return; // 已销毁、正在播、已离开三种情况都不接第二次。
    }
    RevServices.GetRequired<YayaMemoryProgress>().RecordClear(info.Chapter); // 先记录已经发生的通关事实。
    _victoryPreview = false; // 这次是正经打赢。之后可播章节尾声、通知真实结算。
    StartVictorySequence(info); // 带同一份事实去找画面和相机。
}
```

正式死亡之前，棋盘会摘下可演出的主将视图，停止生命同步与普通移动，由 `_victoryBoss` 持有到主体退场结束。预演通过 `BorrowVictoryBossForPreview` 借活棋，棋盘活棋字典继续认它。退场结束时，两条路径根据自己的归属归还。这几行在真结算和工具预演里共用，按钮按下去时差别就在这儿。 [借活棋与释放视图](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossVictory.cs#L55)

```csharp
// 把持有中的演出视图交还给活棋或对象池。
public void ReleaseVictoryBoss()
{
    // 用局部变量保住本次要处理的对象。
    PieceView view = _victoryBoss;
    // 先清空字段，事件回调或重复收尾进来也不会再归还同一张视图。
    _victoryBoss = null;
    // 保存这次是不是借活棋。
    bool preview = _victoryBossPreview;
    // 清掉借用标志，避免影响下一轮正式死亡。
    _victoryBossPreview = false;

    // 中途取消时可能还没借到棋，空引用可直接结束。
    if (view != null)
    {
        // 预演结束后应恢复仍在战场上的活棋。
        if (preview)
        {
            // 归还原材质和待机监听，显示库存还是原来的活棋。
            view.FinishBossBirth();
        }
        // 正式战斗的演出视图已经从活棋显示字典摘出。
        else
        {
            // 把临时持有的视图返回对象池，由回池路径做归位。
            RevPool.Return(view, 0);
        }
    }
}
```

相机与慢动作的分工也在这里。`StartVictorySequence` 记住进入前的 `Time.timeScale`，`VictoryFocusAsync` 在聚焦段用原倍率乘 `.7`。`VictoryDeathAsync` 用本章退出轨，仍按真实时间推进，结束后归还原倍率。`VictoryWaveAsync` 用 `1.7` 秒推开棋盘上的波浪，前四分之一段把镜头先拉回去，之后才显示 `2.2` 秒的结算横幅。正式演出再播 `boss_after_章节号` 的剧情。预演会跳过剧情，且保留准备界面和活着的主将。 [慢动作、退场、波浪与剧情](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L89)

### 借来的东西，要有明确的还法

1. **镜头。** 保存原始旋转。`ClearBossFocus` 把混合权重和横滚归零，恢复旋转、HUD 和棋盘构图。如果玩家在看特写时调整了窗口尺寸，按当前布局再算全景，原先那一帧的 XY 和景别未必还可用。 [镜头归还](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.BossFocus.cs#L97)
2. **补间和慢动作。** 先停止本次的 Tween。取消用 `Kill(false)`，避免强跳到结束画面。恢复进入前的时间倍率。进入时若是 `0.8`，结束就归还 `0.8`。写死 `1` 会顺手替别的系统取消慢动作。 [入场清理](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L224) · [退场清理](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L228)
3. **晚到的资源和 UI。** 每次运行有版本号。异步预载完回到 Unity 主线程时，先比对版本，再决定是否可写入。`RevUI.OpenAsync` 本身也会等待，回来后还要核对。发现过期时，用 `ReferenceEquals(panel.Data, snapshot)` 辨认本次打开的实例，免得上一场晚到的回调把下一场横幅关了。 [横幅加载和过期收尾](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L142)
4. **图集。** 章节棋盘在读取引用 Sprite 的配置前先拿图集租约，换章时按代次采用新资产，并等消融的旧视图交回后再放旧图集。渲染器借用的背景与材质引用也会按生命周期清掉。一块亮白的 Boss 有时只是原图早退了，先查是谁把资产放掉。 [章节图集装配与换代](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossArt.cs#L152) · [视图清理](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L288)
5. **声音和输入。** 演出只停止本次持有的声音句柄，归还本次占用的准备输入。关掉材质或 GameObject 处理不了音频，也处理不了 `CanvasGroup` 的射线拦截。 [入场声音与准备面板](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L205)
6. **胜利继续。** `Finally` 两种结果都收视觉，`FinishVictory` 再看是否为真实战斗。演出失败但胜利已经发生，仍开放真实结算。预演标志则阻止演出完成事件被当成一次真实通关。 [正式结算恢复](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L256) · [结算界面监听](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/BattlePresentation.cs#L144)

一个容易踩的细节是 `handle.Stop()` 只登记取消。生产入场与退场在取消入口接一个 `runner.Tick(0)`，把这一轮的收尾落下去。`Finally` 放立刻能完成的操作，长等待应在运行步骤里做。文末 Demo 独占一个运行器，直接用 `StopAll()` 收尾，所以禁用组件后也能立即还镜头。 [句柄停止与清理顺序](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevActionSequence/Implementation/RevSequenceRunner.cs#L181) · [退场取消入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L288)

### 主体退场结束这一刻，演出和战斗如何交接

`VictoryDeathAsync` 是退场的主体段。典型战斗下，胜负已经确认，镜头和解体不会再发一次伤害。这个方法让身体、环境和相机读同一条正向进度。离开主体段之前，要释放手里的视图，恢复进段前保存的真实时间倍率，再由下一步带着棋盘上的波浪回全景。 [VictoryDeathAsync 完整方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L111)

```csharp
// 已进入主将死亡表现，使用退场轨和本章真实时长。
private async RevTask VictoryDeathAsync()
{
    // 记下解体阶段，供验收工具读取。
    BossVictoryStage = "death";
    // 切到本章死亡材质并绑定当前战场背景，继续使用此前持有的视图。
    _victoryBoard.BeginVictoryDeath(_victoryInfo, _victoryPresentation);
    // 启动短退场音，音源稍后由此流程归还。
    _victorySound = RevSound.Play("BossExit", volume: .33f);
    // 每次退场单独记录解体重音是否响过。
    bool sounded = false;
    // 按当前章的死亡时间提供一段 0～1 的真实进度。
    await VictoryTweenAsync(_victoryBoard.VictoryDeathSeconds, value =>
    {
        // 主将原画、破碎和环境跟这一个值推进。
        _victoryBoard.SetVictoryDeathProgress(value);
        // 保持特写接管，最后一个参数为 true 以读取独立退场分镜。
        _victoryPresentation.SetBossFocus(VictoryCenter, _victoryInfo.BodySize, 1f, _victoryInfo.Chapter, value, true);
        // 跑到此章解体接触点首次返回的声音别名时起播。
        if (!sounded && BossPortraitShot.ContactAt(_victoryInfo.Chapter, true, value) is string cue)
        {
            // 在启动音效前标记已触发。
            sounded = true;
            // 记住这个声部，离场时可以只停自己的声音。
            _victoryContact = RevSound.Play(cue, volume: .34f);
        }
    // 主体段走完，才允许回收视图并接棋盘波浪。
    });
    // 依据正式胜利或预演归还当前持有的主将视图。
    _victoryBoard.ReleaseVictoryBoss();
    // 交还这场开始前的倍率，后面的波浪继续走真实秒。
    Time.timeScale = _victoryOldTimeScale;
}
```

**身体一消失，玩家的视线还需要有人引回棋盘。** 下面是中间的波浪步骤。`value` 是波浪局部的进度，`value * 4` 让镜头只花前四分之一段就回来，波浪还可以向远格继续传播。照搬时，把格子动画和相机各自的混合值都写清。想把拉回延长一倍，可以改变混合计算的速度，格子还是按原来的走。 [VictoryWaveAsync 完整方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L130)

```csharp
// 主体退场完成后，将反馈转到整盘，先给相机一个回全景的时段。
private async RevTask VictoryWaveAsync()
{
    // 记录棋盘波浪阶段，现有调试指令可以读取。
    BossVictoryStage = "wave";
    // 在 1.7 秒真实时间里连续推进棋盘反馈。
    await VictoryTweenAsync(1.7f, value =>
    {
        // 用前四分之一把接管权重降到零，镜头保持退场轨终点直到交还。
        _victoryPresentation.SetBossFocus(VictoryCenter, _victoryInfo.BodySize, 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01(value * 4)), _victoryInfo.Chapter, 1f, true);
        // 棋盘用这次胜利的世界中心和完整波浪进度计算每格动作。
        _victoryBoard.SetVictoryBoardWave(value, VictoryCenter);
    // 等待这一段完成以后，才能打开结算横幅。
    });
    // 强制把格面全部归位并恢复静态深度遮挡。
    _victoryBoard.ClearVictoryBoardWave();
    // 胜利弹幕也只在镜头回到棋盘全景之后显示。
    // 归还相机和 HUD 的写入权，横幅入口得到稳定全景。
    _victoryPresentation.ClearBossFocus();
}
```

### 中途返回时沿同一个入口收干净

正在切镜时离开要停止补间，正在等面板时离开要使旧请求过期。**先让旧代号失效，再让运行器走到收尾。** `Stop` 只登记取消，随后用零时间推进这次运行器，能在当前调用流程里真正触发收尾。恢复镜头和时间也就不依赖下一帧还会不会来。 [CancelBossVictory 完整方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L288)

```csharp
// 这个入口负责中途离场或终止当前退场演出。
private void CancelBossVictory()
{
    // 这条退场没有在播时，离场不需要再碰它。
    if (!IsBossVictoryPlaying)
    {
        // 保持重复取消可以安全返回。
        return;
    }
    // 先让那些还没返回的等待、UI 请求全部过期。
    ++_victoryVersion;
    // 让对应运行句柄登记一次停止。
    _victoryHandle.Stop();
    // 以 0 秒推进运行器，把收尾立刻落下，时间不再往前推进。
    _victoryRunner?.Tick(0);
}
```

**Finally 适合当场能完成的归还。** 对同一次播放，正常的主体段已经归还过角色，取消时则可能只播到一半。清理函数都从当前字段知道自己手里还有什么，角色归还可以安全重复调用。保存原倍率以后，游戏其他系统设成的速度也能在离场时接回原值。 [CleanupVictoryVisuals 完整方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L229)

```csharp
// 演出完成或取消后，同一个 Finally 都会执行这段。
private void CleanupVictoryVisuals()
{
    // 停止本片的补间，不强跳到结束帧。
    _victoryTween?.Kill(false);
    // 放开引用，后面再清一次也找不到旧补间。
    _victoryTween = null;
    // 停止本片退场底音。
    RevSound.Stop(_victorySound);
    // 再停止独立的解体重音。
    RevSound.Stop(_victoryContact);
    // 清除重音句柄。
    _victoryContact = default;
    // 清除底音句柄。
    _victorySound = default;
    // 交还退场底音的加载引用。
    RevSound.Unload("BossExit");
    // 慢动作交还到进入前的原倍率。
    Time.timeScale = _victoryOldTimeScale;

    // 相机即使在中途离场也要给仍存在的呈现组件归还。
    if (_victoryPresentation != null)
    {
        // 放回原相机旋转、棋盘构图和 HUD。
        _victoryPresentation.ClearBossFocus();
    }
    // 已经拿到棋盘时，再做视觉和对象收尾。
    if (_victoryBoard != null)
    {
        // 正式视图归池，预演视图还活棋。
        _victoryBoard.ReleaseVictoryBoss();
        // 清掉临时抬起的格面，恢复静止背景遮挡。
        _victoryBoard.ClearVictoryBoardWave();
    }
    // 关闭本次的胜利横幅。
    RevUI.Close<BossVictoryPanel>();

    // 预演借过准备 UI，正式战斗的结算由后续业务接手。
    if (_victoryPreview)
    {
        // 准备面板归还透明度、交互和射线状态。
        SetPrepareHidden(false);
    }
}
```

镜头回到棋盘时有个容易误解的点。退出画幅按**当下**的屏幕和安全区重新计算。相机的原始旋转需要记下来，位置和正交大小由当前布局重新生成，测试时可以在特写中调整 Game View 宽高比再返回。手动存一个固定全景坐标，宽屏可能没问题，窄窗口最后一列就莫名失踪了。 [ClearBossFocus 完整方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.BossFocus.cs#L97)

```csharp
// 把取景权和 HUD 恢复给当前布局。
public void ClearBossFocus()
{
    // 接管权重归零，棋盘布局重新决定画面范围。
    _bossFocusBlend = 0;
    // 先撤掉横滚叠加，避免沿用最后一个镜头的倾角。
    _portraitRoll = 0;
    // 只在这一场曾保存过旋转且相机仍在时写回。
    if (_ownsPortraitRotation && boardCamera != null)
    {
        // 写回借用前的实际旋转。
        boardCamera.transform.rotation = _beforePortraitRotation;
    }
    // 取消相机写入权，后续普通布局可照常推进。
    _ownsPortraitRotation = false;
    // 有借来的 HUD 就归还可见度。
    if (_portraitHud != null)
    {
        // 让准备和战斗读数回到完整显示。
        _portraitHud.SetPortraitBlend(0f);
        // 放开本次引用，避免下场继续动旧面板。
        _portraitHud = null;
    }

    // 换场时相机可能已销毁，有效时才布局。
    if (boardCamera != null)
    {
        // 按此刻分辨率和安全区重算正常棋盘，窗口尺寸中途改过也能复原。
        FitCamera();
    }
}
```

## 🧪 纯代码最小 Demo

**一个 C# 文件就能创建相机、主将、舞台和脚底光盘。** 主将先从左边走进来，相机同时推近。走到标记时脚底亮一下，然后回看全场。全段约 `2` 秒，和第四章用同一套动作序列来安排顺序。示例用胶囊来展示真正的 `Transform.position` 位移，便于把代码换成自己的原创角色。

1. 在装有 Revolution 的 Unity 2022.3 工程建一个空测试场景，删掉新场景模板自带的相机和灯。示例已有自己的相机和灯。用默认 3D 材质可用的 Built-in 流水线，保证第一次跑就看见三个几何体。
2. 把下面的代码保存到 Unity 工程 `Assets` 下，文件名为 `CodeBossEntranceDemo.cs`。建一个位置和旋转全为零、缩放全为一的空物体，挂上 `CodeBossEntranceDemo`。
3. 进入 Play，自动播放一次。结束后从组件右上角菜单点“播放 Boss 入场”可以重播。再次重播时，趁特写还在点“取消 Boss 入场”，看胶囊隐藏、光盘消失、相机回全景。还可在运行中取消组件勾选来测同一个收尾。
4. 先改 `BossStart` 看出发方向。再改 `CloseView` 或 `orthographicSize` 的近景值看运镜。最后把光盘改成自己的粒子系统，保留“走到标记以后才亮”和“取消时关”这两个检查。

示例调用 Revolution 的 `RevSequence`、`MoveTo`、`ScaleTo` 和 `Tween`，场景靠 `GameObject.CreatePrimitive` 生成。你可以下载同一份 .cs 或直接复制。 [下载 CodeBossEntranceDemo.cs](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/boss-sequence-tutorial/CodeBossEntranceDemo.cs) · [Unity 移动和缩放扩展方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevActionSequence/Support/RevSequenceUnityExtensions.cs#L64)

```csharp
using Revolution;  // 动作序列、运行器、句柄和缓动都来自 Revolution。
using UnityEngine;  // 相机、灯光、坐标和基础模型都由 Unity 提供。

// 把脚本挂到原点的空物体，测试舞台在 Awake 里用代码创建。
public sealed class CodeBossEntranceDemo : MonoBehaviour
{
    private static readonly Vector3 BossStart = new Vector3(-3.4f, 1f, 0f);     // 从画面左侧出发，脚贴地。
    private static readonly Vector3 BossMark = new Vector3(0f, 1f, 0f);        // 到达舞台中央，保持相同高度。
    private static readonly Vector3 WideView = new Vector3(0f, 2.55f, -9f);     // 全景机位。
    private static readonly Vector3 CloseView = new Vector3(0f, 2.2f, -9f);     // 特写机位，构图向下微调。
    private static readonly Vector3 PulseStart = new Vector3(.18f, .035f, .18f); // 压扁圆柱，形成脚下光盘。
    private static readonly Vector3 PulseEnd = new Vector3(3.2f, .035f, 3.2f);  // 只在 X、Z 方向铺开。

    // 定义构建一次。每次播放时，从 ctx.Source 取得本次要控制的组件。
    private static readonly RevSequenceDefinition Entrance = RevSequence
        // 用同一宿主重播时，拒绝覆盖当前还在运行的序列。
        .Create("Boss 走进舞台", RevSequenceConcurrency.RejectPerSource)
        // 先重置角色、光盘和相机，再允许会跨帧的动作开始。
        .Do("准备镜头和起点", ctx => ctx.SourceAs<CodeBossEntranceDemo>().ResetRun())
        // 把位移和镜头组成并行步骤，同一运行器负责两条轨的时间。
        .Parallel("Boss 走近，同时推镜", group => group
            // MoveTo 启动时读取 Boss 当前世界坐标，0.9 秒走到脚下标记。
            .MoveTo("走到标记", BossMark, .9f, RevEase.OutQuad,
                // 指向本次播放的 Boss 显示节点，位置插值写在它自己的 Transform 上。
                target: ctx => ctx.SourceAs<CodeBossEntranceDemo>()._boss)
            // 镜头也用 0.9 秒。两个子步骤都跑完，才到下一行点亮地面。
            .Tween("运镜至特写", .9f,
                // 使用缓动后的 t 混合远近镜头，镜头两端的速度平缓。
                (ctx, t) => ctx.SourceAs<CodeBossEntranceDemo>().SetCameraBlend(t), RevEase.InOutQuad))
        // 角色与相机都到标记后，才开颜色醒目的地面反馈。
        .Do("到达时点亮地面", ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse.gameObject.SetActive(true))
        // 扩大光盘局部缩放，开始扩得快，临近边缘减速。
        .ScaleTo("光盘向外铺开", PulseEnd, .45f, RevEase.OutQuad,
            // 缩放只写光盘，舞台地板保持静止。
            target: ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse)
        // 光盘铺开的等候结束后，马上关掉这一层。
        .Do("光盘熄灭", ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse.gameObject.SetActive(false))
        // 另开一段 .65 秒的补间，逐步恢复全景构图。
        .Tween("把全景交还给玩家", .65f,
            // t 从 0 到 1，特写权重从 1 到 0，回程复用同一个相机函数。
            (ctx, t) => ctx.SourceAs<CodeBossEntranceDemo>().SetCameraBlend(1f - t), RevEase.InOutQuad)
        // 两种结束路径都关灯、归还镜头。取消另有一步，负责把未走完的 Boss 藏起来。
        .Finally(cleanup => cleanup.Do("归还机位与灯效", ctx => ctx.SourceAs<CodeBossEntranceDemo>().RestoreStage()))
        // 完成时胶囊留场，取消时藏好尚未完成位移的胶囊。
        .OnCancelled(run => run.Context.SourceAs<CodeBossEntranceDemo>().HideBoss())
        // 封存本次步骤表。真正播放发生在组件的 PlayEntrance。
        .Build();

    private readonly RevSequenceRunner _runner = new RevSequenceRunner();  // 该组件独占一个运行器。
    private RevSequenceHandle _active;   // 用当前句柄挡住重复点击。
    private Camera _camera;             // 示例自己创建并拥有的相机。
    private Transform _boss;            // 黄色胶囊的视觉节点。
    private Transform _pulse;           // 青色脚下光盘的视觉节点。

    // 为示例创建一套可独立运行的舞台。三个形体都用 Unity 内置网格。
    private void Awake()
    {
        _camera = new GameObject("Demo Camera", typeof(Camera)).GetComponent<Camera>(); // 创建并取到镜头组件。
        _camera.transform.SetParent(transform, false); // 挂到宿主下面，销毁宿主时一并回收。
        _camera.transform.rotation = Quaternion.Euler(8f, 0f, 0f); // 略微俯看，能看清脚下光盘。
        _camera.orthographic = true; // 景别交给 orthographicSize 控制。
        _camera.clearFlags = CameraClearFlags.SolidColor; // 空舞台用纯色填背景。
        _camera.backgroundColor = new Color(.07f, .09f, .14f); // 暗背景方便看亮色主角。
        SetCameraBlend(0f); // 初始画面能同时容纳出发点和终点。

        Light key = new GameObject("Demo Light", typeof(Light)).GetComponent<Light>(); // 用一盏光看清轮廓。
        key.transform.SetParent(transform, false); // 与示例相机使用同一生命周期。
        key.type = LightType.Directional; // 平行光只由旋转决定照射方向。
        key.transform.rotation = Quaternion.Euler(42f, -30f, 0f); // 从斜上方打亮胶囊和地板。

        // 地板顶面在 Y=0，靠近地面的薄圆柱放在 Y=.05 以免和地板重叠。
        MakeShape(PrimitiveType.Cube, "Stage", new Vector3(0f, -.1f, 0f),
            new Vector3(9f, .2f, 4f), new Color(.28f, .31f, .39f)); // 让地板横向够宽，留出清楚的入口。
        // 创建角色代理并保存它的 Transform，后续由 MoveTo 推进。
        _boss = MakeShape(PrimitiveType.Capsule, "Boss", BossStart, Vector3.one, new Color(1f, .64f, .22f));
        // 舞台中央准备一个独立光盘，随后只更改显隐与缩放。
        _pulse = MakeShape(PrimitiveType.Cylinder, "Ground Pulse", new Vector3(0f, .05f, 0f),
            PulseStart, new Color(.22f, .92f, 1f)); // 初始光盘很小，从胶囊脚下铺开。
        HideBoss(); // 等 ResetRun 把它摆回起点才亮相。
        _pulse.gameObject.SetActive(false); // 等 MoveTo 完成才显示光盘。
    }

    // 进入 Play 后自动播一遍。也可以用组件菜单手动重播。
    private void Start() => PlayEntrance();

    // 用真实帧间隔推进。项目有慢动作时，这条演出仍按自己的秒数走。
    private void Update() => _runner.Tick(Time.unscaledDeltaTime);

    // 把入口挂到 Inspector 的组件菜单，方便重复比较。
    [ContextMenu("播放 Boss 入场")]
    public void PlayEntrance()
    {
        // 在编辑态、组件禁用或序列已经在播时，忽略菜单触发。
        if (!Application.isPlaying || !isActiveAndEnabled || _active.IsValid)
        {
            return; // 保住当前正在播的演出，下次空闲时可以重播。
        }
        // this 随运行上下文交给步骤，返回句柄用于挡住再次触发。
        _active = _runner.Play(Entrance, this);
    }

    // 用同一个入口测试手动停止和组件禁用两种路径。
    [ContextMenu("取消 Boss 入场")]
    public void CancelEntrance()
    {
        // 单个 Stop 只记下取消请求。专用运行器的 StopAll 会在安全点执行收尾。
        _runner.StopAll();
    }

    // 禁用后没有 Update，因此在这里主动收尾。
    private void OnDisable() => CancelEntrance();

    // Awake 创建的对象都是子节点，由 Unity 随宿主一起销毁。
    private void OnDestroy() => _runner.Dispose();

    // 重播每次都从同一起点，镜头和光盘尺寸也回到初值。
    private void ResetRun()
    {
        RestoreStage(); // 先还全景并关光盘。
        _pulse.localScale = PulseStart; // 重播时从小光盘开始。
        _boss.position = BossStart; // 先摆好，再显示，避免闪出上一轮终点。
        // 站位重置完成后再显示角色，让下一帧从正确的位置起播。
        _boss.gameObject.SetActive(true);
    }

    // blend 为 0 时是全景，为 1 时是特写。景别和位置分别插值。
    private void SetCameraBlend(float blend)
    {
        _camera.transform.position = Vector3.Lerp(WideView, CloseView, blend); // 第一条插值改机位。
        _camera.orthographicSize = Mathf.Lerp(3.2f, 1.8f, blend); // 第二条插值改能看见的世界高度。
    }

    // 清理允许重复调用，卸载场景时也能应对子节点先被销毁。
    private void RestoreStage()
    {
        // 卸载场景时相机可能先被清掉，只归还仍存活的对象。
        if (_camera != null)
        {
            // 接管权重为零，位置和正交大小一起回到全景。
            SetCameraBlend(0f);
        }
        // 临时光盘也独立检查，便于收尾重复到达。
        if (_pulse != null)
        {
            _pulse.gameObject.SetActive(false); // 收掉尚未播完的地面反馈。
        }
    }

    // 成功时 Boss 留在舞台中央。只有取消路径会再次隐藏它。
    // 角色归属仍是这个示例，取消时只改它的可见状态。
    private void HideBoss()
    {
        if (_boss != null)
        {
            // 取消后隐藏在半途的角色，下一次从起点重新显示。
            _boss.gameObject.SetActive(false);
        }
    }

    // 创建视觉节点，通过渲染器属性块上色，沿用内置网格和共享材质。
    private Transform MakeShape(PrimitiveType shape, string label, Vector3 position, Vector3 scale, Color color)
    {
        GameObject visual = GameObject.CreatePrimitive(shape); // Unity 内置网格配默认渲染器。
        visual.name = label; // 在 Hierarchy 里能认出是地板、Boss 还是光盘。
        visual.transform.SetParent(transform, false); // 宿主统一管理创建出的节点。
        visual.transform.position = position; // 舞台标记采用世界坐标。
        visual.transform.localScale = scale; // 只调整这个形体的比例。
        visual.GetComponent<Collider>().enabled = false; // 形体负责展示，物理无需参与。

        // Built-in Standard 用 _Color，URP Lit 用 _BaseColor。只在建舞台时提交。
        MaterialPropertyBlock tint = new MaterialPropertyBlock(); // 每个新节点设置一次自己的颜色。
        tint.SetColor("_Color", color); // 给使用 _Color 的材质读取。
        tint.SetColor("_BaseColor", color); // 给使用 _BaseColor 的材质读取。
        visual.GetComponent<Renderer>().SetPropertyBlock(tint); // 交给渲染器，不复制材质。
        return visual.transform; // 后续序列只需要这个节点的位置、缩放和显隐。
    }
}
```

### 把示例逐行对回画面

| 代码里这一行或这一组 | 播出来发生什么 |
| --- | --- |
| `BossStart / BossMark` | 同一个 Y 保持脚底高度。只改 X 就横向走。用这条轨接真实游戏角色时，把目标给演出视觉节点。 |
| `WideView / CloseView` 和 `SetCameraBlend` | 第一个插值改取景位置，第二个改正交景别。近景从 `3.2` 缩到 `1.8`，近处角色约放到原来 `1.78` 倍。 |
| `PulseStart / PulseEnd` | Y 比 X、Z 小很多，圆柱成了贴地光盘。扩张时厚度不变。 |
| `Create` 与第一条 `Do` | `Do` 这一步一到就执行，把上一次的结果重置成下一次的开头。 |
| `Parallel` 里的 `MoveTo` 与 `Tween` | 两步同时推进。`MoveTo` 已含位置插值，`Tween` 给出曲线处理后的 `t`，交给 `SetCameraBlend`，免了两个各走各的 Update。 |
| `Do` 点亮、`ScaleTo`、`Do` 熄灭 | 前一个并行组跑完后才进入。灯亮时读到正确的脚下位置。`ScaleTo` 改的是本地缩放。 |
| `SetCameraBlend(1f - t)` | 把镜头权重从 1 降到 0。同一个函数可管推近和拉回。Boss 继续留在终点。 |
| `Finally` 的 `Do`、`OnCancelled` | `Finally` 先归还相机和灯效。取消时额外把 Boss 隐藏。正常结束时角色能继续留场。 |
| `Awake`、`MakeShape` | 相机、灯、地板、胶囊、光盘各创建一次，都是宿主子节点。关掉基础形体自带的 Collider，让演出物件没有额外碰撞。颜色在准备时通过参数块提交。 |
| `Start`、`Update`、`PlayEntrance` | `Start` 发起一次，`Update` 推进，`IsValid` 防止多次点击启动重叠演出。`SourceAs` 取回本次组件，复用定义时不会写到另一组对象。 |
| `CancelEntrance`、`OnDisable`、`OnDestroy` | 取消要在停止每帧更新之前收尾。销毁时再释放运行器。Unity 会随宿主销毁它的子物体。 |

改成真正的三维 Boss 时，可以把 `_boss` 指向角色的演出父节点，动画驱动它的子层，碰撞与规则仍由游戏对象管理。要在 `.9` 秒内同时张翅、推镜和点灯，用并行步骤。同一支光要从进度 `.35` 开，给同一次进度做阈值触发。把前半段增加到 `2` 秒时，这一拍自然落到 `.7` 秒。以后想加一个武器特写镜头，可以提取本章的机位表，逐拍检查本地时间，而非把整段塞进最后一个长 `Tween`。

## 🔍 实测、排查与复用清单

**“没有调查，没有发言权”**。录演出先锁章节、回合、分辨率和相机状态，然后核对运行中的采样。第四章本次用原工程的隔离 Play，Unity `2022.3.15f1c1`、Direct3D 11、Built-in、1920 × 1080。用真实关卡入口进入第 10 回合，等待准备完成，再使用实装的入场重播和退场预演，两段都回到了准备回合。以下回执是读取和截图各自的时点。 [开发端查询与重播入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.BossChapters.cs#L56)

| 验证 | 实际观察 |
| --- | --- |
| 主体段读取 | 入场读到 `stage=entry`、`t≈0.199`、原画第 6 帧。退场读到 `stage=exit`、`t≈0.293`、原画第 4 帧。两次读取均报告场景原画已绑定，表面数据与原画帧匹配。 |
| 游戏帧截取 | 顶部入场图取景 `orthographicSize≈1.20`。退场图取景约 `2.10`，截取时倍率 `0.70`。复原图取景约 `6.23`，倍率回到 `1.00`。读取主体进度与抓图是先后两次请求，进度数值以采样回执为准。 |
| 预演回到游戏 | 前后都是第 4 章第 10 回合 `Prepare`，81 格和 15 枚敌棋，六张手牌，主将 `46771 / 46771`。门禁释放，准备面板重新可用。 |
| 离场清理 | 测试结束正常返回首页，退出隔离 Play，恢复编辑态。 |
| Demo | 文章与下载件是同一份源码，使用该项目的 Revolution.Runtime 和 Unity 2022.3 运行时程序集作编译验证。Live Play 取证针对上面的实际远征演出。 |

**“这种态度，就是实事求是的态度。”** 图中预演的主将会恢复，刚好方便反复查镜头和材质。要验真实结算，再从正常战斗打出一次击败或达成擒王，检查结算前置事实、通关记录、结算事件和流程推进，搭配一次中途离场。关卡回执中的 `accepted` 表示命令已接收，`completed` 表示演出完成，真实胜利由正常战斗的结果判定。 [关卡与演出状态定义](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.BossChapters.cs#L96) · [Boss 胜利业务验证入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Boss/BattleService.BossVictoryChecks.cs#L12)

### 在开发版里按顺序亲手复看

1. 用 `RevGame/进入Boss关卡 4` 进入第四章，等 `RevGame/Boss关卡就绪 4` 返回 `ready`。零基础读者可以先确认看得到棋盘、主将与手牌，才开始重播。
2. 执行 `RevGame/Boss出场测试`，在特写中调用 `RevGame/Boss分镜取样 4`。看 `stage=entry`、`shot` 和 `sourceFrame`。想对某次切镜的真实数值取证，可重复播放，在同一个切点两侧各留一帧。
3. 用 `RevGame/Boss演出状态` 等到 `playing=False`，再输入 `RevGame/Boss退场测试`。在主将退场时重复分镜取样，这次会读到 `stage=exit`。等它结束，看准备手牌和活主将回到原位。
4. 跟着同一条开发入口再做一遍，观察到入场进入显形阶段后，用开发指令 `RevGame/返回主界面` 中断。回到大厅后重新进入第四章，确认新演出从首镜起步、上一场的横幅与环境都没有闯进来。工具的 `accepted` 只表示请求通过第一步，验收要等实际回执。 [实际注册的开发版指令](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.BossChapters.cs#L56) · [返回大厅时取消演出](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs#L126)

### 现场遇到症状，先观察哪个值

| 症状 | 第一步查什么 | 改完怎样复验 |
| --- | --- | --- |
| 一开场主将先完整闪出来再消失 | `PrimeBossIntro` 有没有在贴图绑定后及时隐藏。准备期是否已经进入 `waiting`。 | 用冷加载重进。同一构图看等待期、首帧、首个切镜。 |
| 刀光在脸上，原画在旁边 | `sourceFrame` 和 `surfaceMatches`。确认采样矩形与主将的第几帧对应。 | 暂时冻结同一拍，逐帧对图，再打开镜头和环境光。 |
| 每个切点都感觉相机在赶路 | `CutIn`，前后两个机位、真实位置和 `orthographicSize` 有没有跳变。 | 在切点前后分别抓帧，检查机位跳变与遮镜落在同一段。横滚用度数核对。 |
| 血量没问题，棋子却点不到 | 先读 `blocked`，再读 `CanvasGroup.interactable` 与 `blocksRaycasts`。透明面板也可能吞点击。 | 播完点一张手牌，在棋盘放下或取消。再走中途取消、换场。 |
| 主将倒下后游戏一直慢 | 演出开始前的倍率、`Finally` 和实际停止时点。 | 从 `1` 和其他倍率各跑一遍，再测死亡途中中断。最终值要和原值相同。 |
| 退场最后尸体发白或重生 | 正式持有、预演借用是否分清。检查回池前的图集以及 `_victoryBossId` 防反复生成。 | 正常击败和 GM 退场各跑一遍。预演回活棋，正式路径只保留结算需要的状态。 |
| 切到手机某一步明显卡顿 | 分开看资源首次读取、CPU 主线程与 GPU 满屏透明覆盖。 | 固定同机、同章、同画质和同一拍，先得到基线，再关一层特效对照。 |

### 把这套做法搬进自己的项目

1. **先写触发与收尾。** 谁发“可以登场”，谁发“已经打赢”，完成后玩家能做什么。把冻结输入、借相机、还输入的三个断言先写出来。
2. **用灰模做三拍。** 全景交代地点，切一镜看武器，再回完整可玩的视图。每个镜头的主题写成一个短句。看不清这句，先缩小特效的职责。
3. **给每段定一个时钟。** `WaitTask` 等就绪，`Parallel` 同时推多个独立轨，主体的 `t` 供需要对拍的镜头、原画与声音一起读取。新特效先指定用哪个 `t`。
4. **保存真实基线。** 先读原相机和时间倍率，明确哪个对象持有主将视图，哪条路归池，哪条路还活棋。每次异步回来都核对自己还是不是这一轮。
5. **先看动作，再验撤场。** 对同一进度的录像看角色位置、镜头和效果。再查完成、取消、重复、换场四条路。场景原画、声音、手牌、镜头均归还后，再加更多镜头。
6. **让日志能回答一个具体问题。** 记录阶段、镜号、进度、主将帧号、景别和实际开关。下次有人说“第二刀没声音”，就能直接定位第二刀接触点是否跨过、音效是否只发过一次，以及有没有在收尾前被过早停掉。

下一次做新 Boss，可以直接从 Demo 的两行 `MoveTo / Tween` 开始。把“到达标记、镜头同拍、取消能复原”看清了，再给角色加刀光、独立退场、章节环境与战斗交接。 [回到技术美术栏目](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [看六章成片](https://github.com/Yokino337088/RevGame/wiki/%E5%85%AD%E7%AB%A0%E4%B8%BB%E5%B0%86%E7%9A%84%E5%87%BA%E5%9C%BA%E9%80%80%E5%9C%BA%E5%92%8C%E6%96%BD%E6%B3%95%E6%BC%94%E5%87%BA)
