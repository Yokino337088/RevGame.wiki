**第四章沼泽的主将从泥雾里露面，镜头掠过双刀再切到面罩。击败时，身体沉进画面下方，只剩水纹和气泡。最后棋盘归位，手牌可以继续点。** 这篇把这一进一出拆到代码。第一次做演出的同学，可以先读分镜与控场，再直接运行文末的脚本。已经在工程里追 Bug 的同学，可以从症状表跳到对应的方法。六章成片和镜湖动图另有一页。 [六章主将的出场、退场和施法演出](https://github.com/Yokino337088/RevGame/wiki/%E5%85%AD%E7%AB%A0%E4%B8%BB%E5%B0%86%E7%9A%84%E5%87%BA%E5%9C%BA%E9%80%80%E5%9C%BA%E5%92%8C%E6%96%BD%E6%B3%95%E6%BC%94%E5%87%BA)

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

做之前写两句玩家要看懂的话。入场是“这是本章主将，他现在占在这里”。退场是“刚才那个主将确实败了，这个章节可以结算”。两句说清，再画首尾构图。用 HeroSkin 技术美术常用的审片办法，先把最后的角色姿态、武器方向、相机和舞台摆好，然后倒推怎么揭晓。RevGame 的活动区域是二维棋盘，最终构图还必须看清棋盘、手牌和交互入口。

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
// 保存不可变定义。重复播放时复用步骤，给每次运行单独的上下文。
private static readonly RevSequenceDefinition BossIntroSequence = RevSequence
    // 同一定义与同一来源已经在播时，拒绝再开一条。
    .Create("Boss回合入场", RevSequenceConcurrency.RejectPerSource)
    // 等棋盘、章节背景、主将视图和过场。异常时走取消与收尾。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroReadyAsync(), "等待真实棋盘与场景", cancelOnFailure: true)
    // 先从正常棋盘构图拉到特写，分镜此时停在第一个机位。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroFocusAsync(), "主将特写", cancelOnFailure: true)
    // 角色、镜头、武器接光共享同一次进度，声音在接触点起播。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroRevealAsync(), "武器接光与主将落位", cancelOnFailure: true)
    // 恢复棋盘构图后，才允许横幅占屏幕空间。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroReturnCameraAsync(), "镜头完整拉回", cancelOnFailure: true)
    // 加载本次横幅，配合棋盘格舞动，然后关掉横幅。
    .WaitTask(ctx => ctx.SourceAs<GameFlow>().IntroAnnounceAsync(), "闪烁登场与棋盘舞动", cancelOnFailure: true)
    // 收尾分组里的 Do 立即执行，完成与取消都归还被借走的状态。
    .Finally(f => f.Do("恢复准备UI与镜头", ctx => ctx.SourceAs<GameFlow>().CleanupBossIntro()))
    // 正常结束。释放运行门禁，记录 completed。
    .OnCompleted(run => run.Context.SourceAs<GameFlow>().FinishBossIntro(true))
    // 取消结束。释放同一扇门，记录 cancelled。
    .OnCancelled(run => run.Context.SourceAs<GameFlow>().FinishBossIntro(false))
    .Build(); // 封存定义，真正开始要等 runner.Play。
```

`Play(BossIntroSequence, this)` 把触发者传给序列。回调中的 `ctx.SourceAs<GameFlow>()` 正是从本次上下文取回它。`OnBossPrepare` 先终止旧演出，再看当前是否在 Boss 战斗场景，设置运行标志并挂上更新。`TickBossIntro` 用 `Time.unscaledDeltaTime` 推进。这个值是帧走过的真实秒数，不随 `Time.timeScale` 减速。这样，是否允许玩家布阵由业务门禁决定，演出几秒播完由演出定义决定。 [触发与更新方法](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L43) · [Unity 对 unscaledDeltaTime 的定义](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Time-unscaledDeltaTime.html)

**场景加载完成、出现了一个 Sprite、精灵已经绑住像素**是三个不同的检查。`IntroReadyAsync` 等待过场、棋盘和章节背景，随后从敌方棋子数据里找活着的真实主将。棋盘持有 `PieceView`，图集加载和引擎绑定像素之间也可能相隔几帧。`BeginPortrait` 在更换材质之前还会防守 `sprite.texture == null`。这类错误用 `WaitTask(..., cancelOnFailure: true)` 中止，让准备回合恢复。给某台开发机凑出“先等 0.5 秒”的写法，换一台设备可能刚好就能看见主将先闪一帧、再消失、再登场。 [入场就绪屏障](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L69) · [图集像素绑定防守](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L134)

**只把面板做成透明，按钮依旧可能拦住点击。** RevGame 的 `SetPrepareHidden` 同时设置 `CanvasGroup.alpha`、`interactable` 和 `blocksRaycasts`，保留准备面板和已经装好的手牌。恢复时归还三项。随后 `IsGameplayBlocked` 联合检查入场、胜利、剧情、过场等状态，给真正的战斗逻辑和输入一份答案。另开一个“演出版准备面板”只会让两套面板一起等着接手。 [准备面板三项设置](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L205) · [业务门禁](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs#L165)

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
private async RevTask IntroRevealAsync()
{
    BossIntroStage = "reveal"; // 记录实际阶段，开发工具能查到。
    _introSound = RevSound.Play("BossEntrance", volume: .36f); // 手里留住本段声音的句柄。
    bool sounded = false; // 接触点可能跨过很多帧，允许触发一次。
    await IntroTweenAsync(_introBoard.BossIntroSeconds, t =>
    {
        _introBoard.SetBossIntroProgress(t); // 本次进度下的身体、武器和舞台。
        _introPresentation.SetBossFocus(IntroCenter, _introInfo.BodySize, 1f, _introInfo.Chapter, t, false);
        // 上一行的 1f 保持完整特写，t 才是分镜进度，false 选择入场轨。
        if (!sounded && BossPortraitShot.ContactAt(_introInfo.Chapter, false, t) is string cue)
        {
            sounded = true; // 先记账，下帧音效不会再起一次。
            _introContact = RevSound.Play(cue, volume: .38f); // 播当前章对应的武器音。
        }
    });
    _introBoard.EndBossIntroVisual(); // 主体结束，活棋恢复待机画面与监听。
}
```

`ContactAt` 返回的是“走到或越过关键点就取得音色”。这给低帧率留了余地。譬如从 `.42` 直接走到 `.46`，仍能命中 `.43` 的音效。把它写成 `t == .43f`，测到正好响一次可以去买彩票。正式退场用自己的关键点和音色，同样只起播一次。第四章入场接触用 `Boss_HydraFangs`，退场解体用 `Boss_SwampMaw`。 [接触点、键位索引和声音别名](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L84)

### 生产代码三 · 镜头先找谁，再决定看多大

**棋盘下标、世界坐标、画面 UV 各有单位。** 主将可能占多格，`Position.ToWorldPosition(...)` 先把占位起点换成 Unity 世界坐标，再加上 `(BodySize - 1) × CellSize / 2` 的横纵偏移，才到身体中心。比如从占位起点算起、边长为两格的主将，两个方向各补半格。近景直接对住占位起点，就可能郑重其事地给脚边空地一个大特写。

`BossPortraitShot.Sample` 返回 `Vector4(x, y, z, w)`。`x/y` 是按角色取景尺度计的横纵偏移，`z` 是正交景别的倍率，`w` 是屏幕平面里的旋转角（横滚）。这些值相对于主将中心写。下次把同一个 Boss 布到棋盘另一边，可以原样使用同一份偏移表。 [中心锚点](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossIntro.cs#L109) · [机位数据结构](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L8)

下面摘取 `SetBossFocus` 的计算部分，中间的开发态统计、旋转借用和 HUD 代码在原文件。 [相机参数计算与实镜统计](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.BossFocus.cs#L31)

```csharp
Vector4 shot = BossPortraitShot.Sample(chapter, exiting, progress); // 从本章正向入场或退场表取四个数。
float size = Mathf.Max(1.25f, bodySize * .83f);                      // 小 Boss 也留足画面，防止近景裁掉轮廓。
_bossFocusPosition = position + new Vector3(shot.x, shot.y, 0) * size; // 相对身体中心算 XY，原来相机的 Z 留给合成器。
_bossFocusSize = size * shot.z;                                     // 值越小，单位角色在画面占得越大。
_bossFocusBlend = Mathf.Clamp01(blend);                              // 把演出占比限制到 0～1。
_portraitRoll = shot.w * _bossFocusBlend;                           // 从全景进入时，横滚也随占比加上来。
FitCamera();                                                        // 用当前棋盘布局算出实际相机结果。
```

正交相机的 `orthographicSize` 是画面在世界单位里的**一半高度**。从 `6.23` 改到 `1.20`，世界里可见的竖直范围从约 `12.46` 缩到 `2.40`，所以角色在画面里变大。把这种相机沿 Z 推近，物体的投影大小不会因此改变。生产 `FitCamera` 先按分辨率、安全区和棋盘宽高求基础构图，再将能量震动与主将特写按顺序合成，最后只提交发生变化的位置、大小与旋转。缩放时顺手跟随重算背景构图，狭长窗口也有对应的基础布局。 [Unity 正交相机大小](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Camera-orthographicSize.html) · [棋盘相机合成](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.cs#L161)

**镜头之间可以切，镜头之内可以走。** 第四章入场有三处 `CutIn`，在 `.21`、`.43` 和 `.73`。前一镜还在低处，到了切点可以直接跳到刀背或面罩的视角。下面的 `Sample` 说明了不连续的机位怎么做。 [第四章入场数据](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L42) · [Sample 原实现](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L129)

```csharp
internal static Vector4 Sample(int chapter, bool exiting, float time)
{
    Key[] track = (exiting ? Exits : Entries)[chapter - 1]; // 章节从 1 开始，数组从 0 开始。
    for (int i = 1; i < track.Length; i++)                   // 每次看相邻两枚拍点，所以从第 2 枚找起。
    {
        if (time < track[i].Time)                          // 找到第一枚还没到的关键点。
        {
            if (track[i].CutIn)                             // 下一枚是切镜。
            {
                return track[i - 1].Pose;                  // 切点之前留在上一镜，省略两机位之间的路。
            }
            float local = Mathf.InverseLerp(track[i - 1].Time, track[i].Time, time);
            // 把整段的 t 重算成相邻两枚关键点之间的 0～1。
            return Vector4.LerpUnclamped(track[i - 1].Pose, track[i].Pose, local * local * (3f - 2f * local));
            // 三次 SmoothStep 让镜内移动在起点和终点放慢。
        }
    }
    return track[track.Length - 1].Pose;                    // 越过最后关键点，保持最后一个构图。
}
```

`time == track[i].Time` 时，`<` 条件已过，这一帧从新镜头起采样。`Montage` 用同一份 `CutIn` 找当前镜号和最近切点，并输出遮镜强度、擦过进度与切点编号。Shader 按这些值画经过镜头的泥雾，当机位跳变时，屏幕上也正好有一个能读懂的前景动作。**机位数据和遮镜共用切点。** 调 `.43` 到 `.46` 时，不用跑去另一个倒计时改一次“差不多”的数字。 [遮镜参数计算](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L99) · [按章节擦镜](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossCinematicFields.cginc#L50)

### 横屏构图好看了，换个窗口再试一次

把开发机上的一张大图审过，再把同一段放进更宽和更窄的画面。用同样的 `chapter`、`t` 和角色尺寸比较三处：首个镜头的主体有没有进入安全区，最紧的一镜能不能同时读到武器和动作方向，返回棋盘后左右两列是否完整。按住屏幕中间只看脸，很容易错过手牌在侧边被裁掉。正交相机的横向世界范围等于纵向范围乘屏幕宽高比。比例缩小一截，横向留白也少一截。入场时已经占据全屏的大刀，在窄画面里最先出界。布局和镜头关键帧在这里一起决定结果。 [棋盘宽高比和安全区计算](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/GamePresentation.cs#L168)

新章节作者还要把武器锚点画在对应坐标系里。Shader 特写里的 `WeaponPivot()` 是原画内的局部位置，适合算哪片像素先亮。玩法特效的 `BossPortraitShot.Weapon(chapter)` 也查章节锚点，用到发射位置时还要跟着精灵变换，最后才能投到屏幕。两个入口可以都服务于同一把刀，屏幕像素、图内位置和世界坐标要各翻译一次。排查时先把锚点画成一个静止点，单看一帧是否钉在刀锋上，再开动画。 [原画里的武器点](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L39) · [武器世界挂点入口](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L74)

### 生产代码四 · 主将看起来动了，坐标究竟动了哪一个

RevGame 这个实际效果用 **二维原画换帧、Shader 取样偏移和相机变化**。入场先借用棋盘里那个真实 `PieceView`，占格和碰撞规则继续认原来的棋子。`HoldBossDefeat` 停止旧待机和移动更新，暂停血条、底座等附属渲染。`SetPortraitProgress` 每帧决定眼下取八帧原画中的哪一张，与镜头一起改变角色的视觉位置。完成后，活棋恢复普通材质、帧序和监听。正式击败有单独的死亡视图生命周期，下一节接着讲。 [借现有主将视图](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossIntro.cs#L17) · [保留与隐藏附属层](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L95)

这段是 `SetPortraitProgress` 的重点。原实现还会检查入口状态、控舞台可见性并提交图集矩形。最值得对照的是，**换帧时，原画像素和武器数据必须换成同一张**。一张显示第三帧，另一张还在给第二帧的刀刃照灯，会在画面上表现为发光跑出刀口。 [身体帧、表面数据与完整提交](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/Boss/PieceView.BossDeath.cs#L237)

```csharp
float time = Mathf.Clamp01(progress); // 统一合法时间范围。
int stride = _bossArriving ? Mathf.RoundToInt(Mathf.Sin(time * Mathf.PI) * 6f)
                           : Mathf.FloorToInt(time * 6f);
                                     // 入场帧序先往前再回来，退场帧序沿正时间递进。
int index = 7 - Mathf.Abs((_portraitFirstFrame + stride) % 14 - 7);
                                     // 把起帧加步数折回 0～7，走到末帧后折返。
Sprite frame = _bossArt.Frames[index]; // 当前章实际显示的原画。
if (bodyRenderer.sprite != frame)
{
    bodyRenderer.sprite = frame;     // 身体采这张图。
    _bossDeathAura.sprite = frame;   // 舞台层在需要轮廓时也采同一张。
}
_bossDeathProperties.Clear();                                   // 重用当前视图的参数块。
_bossDeathProperties.SetFloat(ArrivalId, _bossArriving ? 1f : 0f);   // 一位开关选择两套正向画法。
_bossDeathProperties.SetFloat("_Progress", time);               // 本帧唯一的主体时间。
_bossDeathProperties.SetFloat("_ShellScale", PortraitRoomScale); // 舞台网格的缩放比例。
_bossDeathProperties.SetVector("_Montage", BossPortraitShot.Montage(_bossArt.Chapter, !_bossArriving, time));
                                     // 把同一分镜导出的遮镜时序交给 Shader。
_bossDeathProperties.SetVector(SurfaceTileId, SurfaceRect(frame, index));
                                     // 查出这张原画在表面数据页里的格子。
bodyRenderer.SetPropertyBlock(_bossDeathProperties);  // 每个渲染器拿一份参数，沿用章节共享材质。
_bossDeathAura.SetPropertyBlock(_bossDeathProperties); // 舞台和主将同时知道这一拍的角色数据。
```

如果主将真的要走进场，先定用途。**演出专用代理或显示子节点**可以用 `MoveTo` 改世界位置，文末的胶囊就是这种方案。进了战斗的主将要从 A 格走到 B 格，则由规则系统确认落格和碰撞，再让视图追过去。把 `MoveTo` 直接指向战斗棋子的根节点，能让画面位置、可选中位置、攻击距离各说各话。定位时给格中心加可视参照，盯住占格记录与显示节点，先看是哪一处在移动。

在原画上做位移的关键是**反向查像素**。想让某一点看起来向右走，屏幕当前位置就去原画更左的地方找颜色。Shader 还需了解这张精灵在图集上的矩形。`PortraitSource` 先把局部 `q` 映射到 `_FrameUV`，再把局部越界的像素变透明。这样位移不会把隔壁精灵拽过来。第四章入场用交刃时段 `sweep` 改身体和刀周围的取样，轨道走到末尾时回到原图。退场 `ExitCoordinates` 在 `t=.14` 之后加大向上的取样偏移，所以画面里可见轮廓向下沉，同时给横向一点随高度变化的晃动。 [图集内的像素反查](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L14) · [入场和退场坐标轨](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/BossDeath/BossShowcaseStage.cginc#L56)

```hlsl
// 摘自 ExitCoordinates。这个分支在第四章的材质使用的 Shader 中编译。
float drift = smoothstep(.14, 1, t); // 先让观众认清是谁，再把下沉幅度平滑增大。
return uv + float2(
    sin(uv.y * 19 + t * 7) * .027 * drift, // 不同高度的像素横向摆动略有不同。
    drift * .40);                         // 去原画更上方取样，画面上的原画像素就往下移。
```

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

## 🧹 退场之后谁继续接管

入场与退场各有自己的 `RevSequenceDefinition`。前者讲“谁来了”，后者讲“已经发生了什么，并把结果交还给玩家”。退场的相机从完整主将起拍，之后找身体退出的方向，最后回棋盘。把入场曲线倒过来，只能得到“主将从来时那边走回去”。战斗里真正需要的是把注意力从主将交给棋盘和结算。 [独立退场分镜](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/BossPortraitShot.cs#L57) · [退场步骤定义](https://github.com/Yokino337088/RevGame/blob/847f662dd12b6ddfc6138b83abed007f0afeb527/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/Boss/GameFlow.BossVictory.cs#L16)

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
PieceView view = _victoryBoss;    // 先在本地保存本次持有的视图。
_victoryBoss = null;             // 清空持有字段，收尾重复进入也拿不到老视图。
bool preview = _victoryBossPreview;
_victoryBossPreview = false;     // 标志和对象一同交接。
if (view != null)
{
    if (preview)
    {
        view.FinishBossBirth(); // 复用活棋恢复方法，找回待机材质和计时。
    }
    else
    {
        RevPool.Return(view, 0); // 正式胜利的临时演出视图归池。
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
        .Create("Boss 走进舞台", RevSequenceConcurrency.RejectPerSource)
        .Do("准备镜头和起点", ctx => ctx.SourceAs<CodeBossEntranceDemo>().ResetRun())
        .Parallel("Boss 走近，同时推镜", group => group
            // MoveTo 启动时读取 Boss 当前世界坐标，0.9 秒走到脚下标记。
            .MoveTo("走到标记", BossMark, .9f, RevEase.OutQuad,
                target: ctx => ctx.SourceAs<CodeBossEntranceDemo>()._boss)
            // 镜头也用 0.9 秒。两个子步骤都跑完，才到下一行点亮地面。
            .Tween("运镜至特写", .9f,
                (ctx, t) => ctx.SourceAs<CodeBossEntranceDemo>().SetCameraBlend(t), RevEase.InOutQuad))
        .Do("到达时点亮地面", ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse.gameObject.SetActive(true))
        .ScaleTo("光盘向外铺开", PulseEnd, .45f, RevEase.OutQuad,
            target: ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse)
        .Do("光盘熄灭", ctx => ctx.SourceAs<CodeBossEntranceDemo>()._pulse.gameObject.SetActive(false))
        .Tween("把全景交还给玩家", .65f,
            (ctx, t) => ctx.SourceAs<CodeBossEntranceDemo>().SetCameraBlend(1f - t), RevEase.InOutQuad)
        // 两种结束路径都关灯、归还镜头。取消另有一步，负责把未走完的 Boss 藏起来。
        .Finally(cleanup => cleanup.Do("归还机位与灯效", ctx => ctx.SourceAs<CodeBossEntranceDemo>().RestoreStage()))
        .OnCancelled(run => run.Context.SourceAs<CodeBossEntranceDemo>().HideBoss())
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
            new Vector3(9f, .2f, 4f), new Color(.28f, .31f, .39f));
        _boss = MakeShape(PrimitiveType.Capsule, "Boss", BossStart, Vector3.one, new Color(1f, .64f, .22f));
        _pulse = MakeShape(PrimitiveType.Cylinder, "Ground Pulse", new Vector3(0f, .05f, 0f),
            PulseStart, new Color(.22f, .92f, 1f));
        HideBoss(); // 等 ResetRun 把它摆回起点才亮相。
        _pulse.gameObject.SetActive(false); // 等 MoveTo 完成才显示光盘。
    }

    // 进入 Play 后自动播一遍。也可以用组件菜单手动重播。
    private void Start() => PlayEntrance();

    // 用真实帧间隔推进。项目有慢动作时，这条演出仍按自己的秒数走。
    private void Update() => _runner.Tick(Time.unscaledDeltaTime);

    [ContextMenu("播放 Boss 入场")]
    public void PlayEntrance()
    {
        // 在编辑态、组件禁用或序列已经在播时，忽略菜单触发。
        if (!Application.isPlaying || !isActiveAndEnabled || _active.IsValid)
        {
            return;
        }
        _active = _runner.Play(Entrance, this);
    }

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
        if (_camera != null)
        {
            SetCameraBlend(0f);
        }
        if (_pulse != null)
        {
            _pulse.gameObject.SetActive(false);
        }
    }

    // 成功时 Boss 留在舞台中央。只有取消路径会再次隐藏它。
    private void HideBoss()
    {
        if (_boss != null)
        {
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
