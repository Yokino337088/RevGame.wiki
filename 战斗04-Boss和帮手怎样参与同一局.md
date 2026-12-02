🎮 你的弓手刚从准星下面逃开，Boss 却在下一招让另一颗棋消失了。此时帮手朝敌军开火，先前的治疗线还缠在队友身边。看起来大家都有自己的脑子。程序里要一件件问清楚。**谁提出动作，谁改棋盘，谁决定什么时候真正生效。** 围绕同一份棋盘，同一小步里可以有指挥、单棋、主将和帮手四类决策，模型仍由服务提交。 [敌方机器种类和所有者](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Enemy/BattleService.EnemyAI.cs#L20-L148) · [主将宿主](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Boss/BattleService.BossAI.cs#L26-L154) · [帮手机器](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Helper/HelperAI.cs)


🔍 **本页容易漏掉的边界。** 六章 Boss 的新版自动施法依本章列表推进。冷却时保留顺位，回到可施法后继续当前招。帮手走自己的触发与统计入口。

![RevGame 已有实拍，供对照玩家界面](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/boss-live-action.png)

🖼️ 既有实拍用于认识玩家见到的界面。源码和回执用于核对该页讲到的规则。

## 🧠 把「选动作」和「执行动作」放到各自位置

状态机（根据角色当前情况挑一段行为并记住当前状态）收的是固定模拟秒数。普通敌方棋子有攻击、推进、等待、锁死、停止和死亡。每一步先查真死亡，再查是否还在战斗，再查当前攻击资格。条件许可时查询合法攻击目标。有目标进入攻击，没有目标且移动冷却已结束进入推进，剩下情况等待。**先感知再做动作，零气锁死这一小步就生效。** 若先运行上一步的「攻击」再查看现状，被围住的棋会白送一发。 [敌方状态感知顺序](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Enemy/EnemyStates.cs#L125-L220) · [可出手资格](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/Rules/MoveRules.cs#L333-L345)

切状态只管离开旧状态、进入新状态。普通敌棋的 `OnUpdate` 切完会显式取得当前状态，调用一次 `Act`，它也没有递归调用另一轮感知。`EnemyAttackState` 搭进度算次数，每一发再查一次目标。举例，第一发把弓手打死，第二发可以找新的合法对象。移动时 `EnemyTactics` 根据 AI 档位给候选位置评分，有需要时在副盘试走。试走半小时也只是试卷，真实盘要等宿主 `Board.Move` 成功才能变。 [敌棋以一次 Act 消费当前状态](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Enemy/EnemyStates.cs#L188-L287) · [试走评分](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Enemy/EnemyTactics.cs#L149-L265) · [真实移动适配](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Enemy/BattleService.EnemyAI.cs#L75-L89)

🧩 指挥机器管理开局布阵和战术补兵，单棋机器管理它自己的行为。同一个枚举便于复用状态机类型，词义仍按角色分开。`StepEnemyAI` 开头复制当前敌军名单到复用缓冲。若 Boss 在遍历到一半时召唤影卫，影卫会占格，但它不在本步开始取得的名单里，到下一步才能行动。这样既能保证遍历期间列表稳定，又给召唤对象明确上岗时刻。死亡已发生则强行进入终态，不必让棋子再自己猜一遍。结算、换轮与关域会释放敌军、玩家、主将、帮手和短效状态。**修机器泄漏时数机器和本局 ID，比数屏幕上的贴图靠谱。** [驱动缓冲、死亡和清理](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Enemy/BattleService.EnemyAI.cs#L152-L218)

```mermaid
flowchart TD
    A["固定模拟步复制敌军名单"] --> B{"当前身份"}
    B -->|普通士兵或护卫| C["本棋片的感知与状态"]
    B -->|主将| D["Boss 决策或技能阶段"]
    C --> E["给宿主提交攻击或合法移动"]
    D --> E
    D --> F["召唤可在本步登记新兵"]
    F --> G["新兵下一步进入行动缓冲"]
    H["敌方指挥机器"] --> I["开局前提交已预检阵容"]
    H --> J["仍在战斗时请求战术增援"]
    I --> A
    J --> G
```


🧩 **敌棋以一次 Act 消费当前状态。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
        // 保存本步得到的 best，下面的计算或调用以它为输入。
        BoardPos best = EnemyTactics.ChooseSafeMove(Owner.Board, actor, Targets, Owner.Intelligence);

        // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
        if (best != actor.Pos)
        {
            // 通过 Move 执行这一层的动作；顺着实参查输入来自哪里。
            Owner.Move(actor, best);
        }
    }
}
```

[原始源码 · EnemyStates.cs 第 275–282 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Enemy/EnemyStates.cs#L275-L282)

## ♟️ 玩家棋子也有自动判断，为什么还能自己挪

玩家棋自动行为会判断还活着、阶段和移动许可，决定守眼、封外围、破最后一眼或拉开远程距离。移动状态先让宿主提交真实坐标，再查询攻击。刚进入自己眼位的棋，当步就读更新后的增益。敌方最后一眼何时值得进入，由副盘试走验证。如果为了几步进攻拆散己方阵型，候选就可能被淘汰。驻眼保护、保留阵型和攻击范围可互相影响，所以几何变了要先刷规则再出手。 [玩家机器次序](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Player/PlayerAI.cs#L72-L136) · [玩家走位试盘](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Player/BattleService.PlayerAI.cs#L20-L103)

玩家主动换位走同一个模型提交，道路却适用玩家策略。准备或战斗可主动选择拆眼，已冻结或隐藏目标不能调整。战斗里的成功手动换位给 `NextMoveAt` 一段保护时间，整队和单棋战术尊重该时间。想做回归就记两份事实。玩家先把弓手挪到合法格，手动搬迁后坐标立即变。接着推进一个短步，看看 AI 有没有未经许可把它拉回。**手动操作和自动决策共用合格的棋面，又能各有合理的许可。** [主动换位](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Preparation/BattleService.Placement.cs#L34-L92) · [远程整队提交](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Formation/BattleService.Formation.cs#L16-L45) · [整队候选](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Formation/RangedFormationPlanner.cs)


🧩 **玩家走位试盘。** 对同一目标核对是否命中、生命差值和该次回执。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (piece.IsLocked || piece.EyeCount > 0 || _battleElapsed < Math.Max(Balance.PlayerMoveSeconds, piece.NextMoveAt))
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return false;
}
// 保存本步得到的 oldDistance，下面的计算或调用以它为输入。
int oldDistance = NearestEnemyDistance(piece.Pos, piece.Size);
// 保存本步得到的 attackRange，下面的计算或调用以它为输入。
int attackRange = Balance.AttackProfile(piece.Def.Kind).Range;
// 保存本步得到的 approaching，下面的计算或调用以它为输入。
bool approaching = piece.Def.IsRanged && oldDistance > attackRange;

// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (piece.Def.IsRanged && !approaching && oldDistance > Balance.PlayerRetreatDistance)
```

[原始源码 · BattleService.PlayerAI.cs 第 22–30 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Player/BattleService.PlayerAI.cs#L22-L30)

## 🔴 红圈何时生效，躲的是一格还是一颗棋

Boss 主将由自己的 `BossAI` 驱动。闲置阶段先看是否达到狂暴血线，再看技能公共间隔和各技能冷却。`BossTactics` 用章号、解锁门槛、技能权重、已施法次数、专属技能配额和当前可行目标筛选计划。配额满足时优先试本章专属，若专属没冷却好或找不到有效范围，回到另一组。组内先考虑实际用得少的招，再用评分比较，同分保持遍历顺序。统计实际进入技能的次数，计划阶段不把「考虑过」写成「放过」。**配置决定哪些招可以用，战术决定现在用哪招，状态推进决定何时兑现。** [主将闲置行为](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L65-L111) · [技能选组、冷却与评分](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossTactics.cs#L63-L144) · [技能导表列](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BossSkillConfig.txt#L1-L12)

进技能时把计划拿到状态实例，清技能计时并发预警。之后每来一个固定小步就累加。到蓄力门槛执行第一段，到下个间隔执行第二段。如果一步跨过了多段的到点时间，用段序号循环把应有的段都补上。技能结算以后才发布该段施放反馈。最后一段结束还要过收招窗口，记录具体招的下次可用时间、公共间隔和上一次技能。**补段依据是逻辑时钟。显示帧即使少画一次红圈，已经到点的规则段仍然会结算。** 用来数动画粒子的 `Count` 也不能直接推断伤害次数。弹幕风暴的表把 28 发粒子设作视觉数量，这个状态自己将实际命中段数设为 1。 [三段推进及冷却](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L217-L292) · [弹幕次数语义](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L352-L372) · [弹幕风暴的参数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BossSkillConfig.txt#L7)

```mermaid
sequenceDiagram
    participant T as BossTactics
    participant A as 主将技能状态
    participant B as 当前棋盘与服务
    participant V as 警告及反馈视图
    T-->>A: 交付合法计划
    A-->>V: 发布预警坐标和时间
    Note over A,B: 固定步累计到命中门槛
    loop 每个到点逻辑段
        A->>B: 按技能语义查目标并提交
        B-->>A: 当前段规则已结算
        A-->>V: 发布段编号与反馈
    end
    A->>A: 收招，登记技能及公共冷却
```

🔎 「躲掉一枪」得先知道技能锁的是谁。狙击计划保存 A 格，命中时重新看现在站在 A 格上的我方活棋。移走原目标后若换另一颗棋进去，新棋会吃枪。横扫在命中时查主将周围，退出范围即可避开。灵魂汲取在预警前收指定对象，命中重验对象当前是否还活着、仍属同一盘。**同样画一个红提示，有的绑定位置，有的绑定实体身份。** 读状态的 `Hit` 就知道玩家该怎么躲。给新技能写测试时，应至少有「原目标离开」「另一棋进入」「目标在中途死亡」中适用的分支。 [狙击与横扫](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L305-L355) · [灵魂汲取锁定](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L407-L446)

黑洞、冻结、灼烧还有一个叫持续状态的工作。以黑洞为例，棋子被隐藏会暂时失去行动与受伤资格，原编号和占格保留。别的棋不能趁动画没画便抢占那四格。冻结以模型上的结束时刻解冻，灼烧以自己的截止点和下一跳时间逐次走伤害。小步开头先处理过期，再让棋子决定动作。退场或结束整个回合会收短效工作。**动画能遮住棋子，模型才有权说棋子已经离开。** [隐藏、冻结和伤害租约](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Boss/BattleService.BossEffects.cs#L21-L77) · [到点清理](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/AI/Boss/BattleService.BossEffects.cs#L113-L197) · [黑洞时长配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BossSkillConfig.txt#L23)


🧩 **主将闲置行为。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (Owner.Elapsed >= Owner.NextSkillAt
        // 通过 TryChoose 执行这一层的动作；顺着实参查输入来自哪里。
        && BossTactics.TryChoose(Owner.Board, boss, Owner.Chapter, Owner.Intelligence, Owner.SkillReadyAt, Owner.Elapsed, Owner.LastSkill, out plan, Owner.SkillUseCounts))
    {
        // 保存本步得到的 Owner.PendingPlan，下面的计算或调用以它为输入。
        Owner.PendingPlan = plan;
        // 通过 ChangeTo 执行这一层的动作；顺着实参查输入来自哪里。
        ChangeTo(BossAI.StateOf(plan.Kind), "选择技能 " + plan.Kind + "（评分 " + plan.Score.ToString("0.#") + "）");
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return;
    }
    // ③ 没有技能可放：普通攻击/靠近。只有待机时才积攒攻击进度——放技能期间不会“偷偷攒普攻”。
    // 通过 NormalAction 执行这一层的动作；顺着实参查输入来自哪里。
    NormalAction(seconds);
}
```

[原始源码 · BossStates.cs 第 95–104 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L95-L104)

## 🛟 帮手为什么同时管开枪和救人

玩家点敌棋时选择一个目标编号，服务核对它确实还在场。帮手每次重新选目标：Boss 回合主将优先级最高，其次是玩家明确选的对象，再考虑远程、距离等因素，相同条件用较小编号稳定决策。随后 `HelperAI` 按顺序查是否还在交战、有没有目标、风暴资格、光束、移动、普通开火。一个小步最多调用一个普通状态动作，动作内部可能提交多发效果。开火消耗从当前能量账户核对并扣除，飞星晚到几帧也不用把财务室停工等快递。 [目标选择](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Support/Helper/BattleService.Helper.cs#L70-L125) · [帮手感知优先级](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Helper/HelperAI.cs#L70-L105) · [能量消费](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Support/Helper/BattleService.Helper.cs#L156-L185)

保护治疗是另一条责任，由战斗服务在主小步最前面驱动。普通回合只挑真实单棋幸存者，利用拓扑版本缓存人数边界。Boss 回合优先继续治疗当前有效伤员，需换人时优先受伤远程，再按血量比例和编号选。因为谁满血可以在原地改变，Boss 目标不能只靠占格版本缓存。治疗按最大生命比例、步长和小数余量累计，实际加到的血才记进治疗总量，满血或换人会清余量。保护线播放期间仍可能被致死一击全灭。**这根线证明帮手正在保护，胜负要看模型上的实际存活状态。** [防护目标及治疗](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Support/Helper/BattleService.HelperProtection.cs#L20-L137) · [治疗与攻击分别进入主循环](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Simulation/BattleService.cs#L535-L565) · [风暴资格与伤害](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Support/Helper/BattleService.HelperStorm.cs#L28-L121)

```mermaid
flowchart TD
    A["战斗固定小步"] --> B["开头推进保护治疗"]
    A --> C["处理双方与环境伤害"]
    B --> B1["按当前身份和真实缺血更新"]
    C --> D{"战局仍开放"}
    D -->|否| Z["结算并释放短效工作"]
    D -->|是| E["读当前敌军和目标编号"]
    E --> F["帮手按风暴、光束、移动、弹幕顺序选择"]
    F --> G["服务核对和消费能量，提交实际效果"]
    G --> H["发射、治疗、状态等反馈交视图"]
```

🧪 新手把问题改写成断言会很快上手。狙击预警后移动棋子，检查原棋是否掉血。Boss 召唤后检查新兵何时第一次行动。隐藏棋子暂离画面时试图占其原格，核对模型有没有把它出租给别人。帮手治疗后布置一道仍足以致死的攻击，验证真实失败。最后在 Unity 看预警是否及时可见、位移看起来是否合理、是否漏清光束。**用规则断言确认谁中招，用表现验收确认玩家看得懂这件事。** [主将技能断言](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Boss/BattleService.BossSkillChecks.cs) · [帮手治疗断言](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Helper/BattleService.HelperProtectionChecks.cs)

---

[战斗目录](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%97) · [上一页 · 03. 一次攻击怎样算成胜负](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%9703-%E4%B8%80%E6%AC%A1%E6%94%BB%E5%87%BB%E6%80%8E%E6%A0%B7%E7%AE%97%E6%88%90%E8%83%9C%E8%B4%9F) · [下一页 · 05. 无尽一局怎样不停推进](https://github.com/Yokino337088/RevGame/wiki/%E6%88%98%E6%96%9705-%E6%97%A0%E5%B0%BD%E4%B8%80%E5%B1%80%E6%80%8E%E6%A0%B7%E4%B8%8D%E5%81%9C%E6%8E%A8%E8%BF%9B)

🧩 **帮手感知优先级。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (next == HelperAIState.Barrage)
{
    // 通过 Barrage 执行这一层的动作；顺着实参查输入来自哪里。
    Owner.Barrage();
}
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
else

    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (next == HelperAIState.Beam)
    {
        // 通过 Beam 执行这一层的动作；顺着实参查输入来自哪里。
        Owner.Beam(seconds);
    }
```

[原始源码 · HelperAI.cs 第 95–104 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Helper/HelperAI.cs#L95-L104)

## 🔁 当前版 Boss 按章节顺位放招

🧭 原文旧版的评分与局面选择留作版本背景。现在每章加载独立的十招列表。**本招冷却时等待原招，收招完成才推进顺位。** 狂暴另看血线。真实命中由实际范围和目标判定。

```csharp
// 从空计划开始，拒绝路径不会交出旧计划。
plan = default;
// 按章节取已经按原表排好的招式列表。
IReadOnlyList<BossSkillKind> rotation = BossSkillCatalog.RotationFor(chapter);
// 游标需在本章技能范围内。
if (nextSkillIndex < 0 || nextSkillIndex >= rotation.Count)
{
    // 游标不合法时拒绝本次选择。
    return false;
}

// 取当前游标指定的一招。
BossSkillKind kind = rotation[nextSkillIndex];
// 冷却尚未结束，当前招式需要等待。
if (readyAt[(int)kind] > now)
{
    // 这次没有选中可施放技能，顺位继续由状态机管理。
    return false;
}
```

[核对真实源码](https://github.com/Yokino337088/RevGame/blob/3640a61dae8ea1bb5f8fd918d6fcd4f114630987/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossTactics.cs#L46-L57)
