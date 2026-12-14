[📚 如何让DeepSeek帮你下围棋](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　分论 02　·　[RevGame 源码 8f6d012](https://github.com/Yokino337088/RevGame/tree/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/)

## 🧩 把九路棋盘变成一道选择题

✏️ 拿张方格纸，画九条横线、九条竖线。落子放在交叉点上。左下角点一颗黑子，紧挨着它往右点一颗白子，正中央再点一颗黑子。现在轮白。给你两个问题，**白棋下在哪儿能吃掉角上那颗黑棋？如果游戏只收一个选项编号，你该报几号？**

### 🫧 给角上的黑棋找出口

围棋里，沿着线一步就能走到的相邻空点叫气。斜对角隔着一道弯，够不着。相邻同色棋连成一块，共用周围的空点。围住一块棋，让它一口气都不剩，就能把它从盘上拿走，这叫提子。眼下角上的黑棋本来只有上和右两条出路，右边已经被堵住。白棋再堵住上边，就能把它拿走。

![项目气口显示的历史画面](https://raw.githubusercontent.com/Yokino337088/RevGame/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/%E6%96%87%E6%A1%A3/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E6%B5%8B%E8%AF%95%E6%8A%A5%E5%91%8A/%E5%9B%B4%E6%A3%8B%E5%AF%B9%E5%B1%80%E4%BC%98%E5%8C%96%E6%B5%8B%E8%AF%95/%E6%B0%94%E5%8F%A3%E5%A4%8D%E6%B5%8B_%E9%BB%91%E5%9C%88%E4%B8%8E%E9%BB%91%E7%99%BD%E5%85%B1%E7%94%A8%E6%B0%94%E5%8F%A3.jpg)

> 2026 年 11 月 7 日气口复测截图，用来认相邻空点和气口标记。下面的小棋形取自代码里的独立练习，和截图是两盘不同的棋。

📏 先给纸加两把尺。横向从左往右写零到八，纵向从下往上也写零到八。坐标先读横、再读纵。左下角叫 `(0,0)`，向右一格叫 `(1,0)`，向上一格叫 `(0,1)`。正中央的两条线都是从零数到四。以后读到 `play_0_1`，把两个下划线看成隔开动作和两把尺的分隔线就行。

```text
             x → 0 1 2 3 4 5 6 7 8
          y=4    · · · · ● · · · ·
          y=3    · · · · · · · · ·
          y=2    · · · · · · · · ·
          y=1    ★ · · · · · · · ·
          y=0    ● ○ · · · · · · ·
          ● 黑   ○ 白   ★ 要找的空点     更高四行也全空
```

🧪 这是项目用来检查提示词的固定题。下面三句都把棋真正下在**练习用的棋局**里。外面包的 `Assert` 是检查员，只要里面一步没走成，就不能假装已经摆出了这道题继续往下算。

🔬 [PvpAgentChecks.cs · L317-321](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAgentChecks.cs#L317-L321)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 317  由黑方在左下角开局，末尾的下划线表示此处不用保留详细结果。
Assert(core.TryPlay(GoSide.Black, 0, 0, out _), "建立左下角黑棋");
// 318  白棋紧挨着它落在右边，把黑棋逼到只剩一口气。
Assert(core.TryPlay(GoSide.White, 1, 0, out _), "白棋叫吃黑棋");
// 319  黑棋没补角，跑去中央，轮到白棋。
Assert(core.TryPlay(GoSide.Black, 4, 4, out _), "黑棋脱先");
// 320  留下题目开始前的局面指纹，最后要拿来对账。
ulong hash = core.StateHash;
// 321  请游戏给白棋出题，这里没有传入精选名单。
var position = GoAgentPosition.Create(core, GoSide.White);
```

### 📝 怎样把一张图写成一串字

模型拿到的题面叫提示词，英文是 Prompt。游戏给每个交叉点编了简单的记号，空是零、黑是一、白是二。先写清楚每个符号的意思，再把刚才那张图按行抄下来。最容易抄反的是第一行。纸上左下是起点，文字却把纵坐标最小的那一行最先写。读消息要看行号，别按屏幕上下猜方向。

🔬 [GoAgentPosition.cs · L74-90](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L74-L90)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 74  把棋谱走到哪一步和当前状态的指纹留在本机，用于认回这道题。
var result = new GoAgentPosition { _sequence = core.Sequence, _hash = core.StateHash };
// 75  复制一份局面，后面的试算有了独立起点。
GoCore snapshot = core.Clone();

// … 以下接另一处节选 …
// 83  外层循环固定一条横线，从零起，每次加一，遇到九就停。
for (int y = 0; y < 9; y++)
{
    // 85  在每行前面写明纵坐标，防止读者把棋盘倒过来。
    text.Append("y=").Append(y).Append(':');
    // 86  内层从这行最左边开始，一个点一个点往右走。
    for (int x = 0; x < 9; x++)
    {
        // 88  读出交叉点的棋色，转成数字接在文字后头。
        text.Append((int)snapshot.GetStone(x, y));
    }
    // 90  写完九个点才另起一行。
    text.Append('\n');
```

```text
y=0:120000000
y=1:000000000
y=2:000000000
y=3:000000000
y=4:000010000
y=5:000000000
y=6:000000000
y=7:000000000
y=8:000000000
```

🔍 用手指在第一行数一下，开头的一和二连着，表明左下是黑、右邻是白。中央那一行有四个零才出现一。接着看 [GoAgentPosition.cs · L199-227](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L199-L227)。游戏还会把只剩一两口气的棋块拎出来，写明代表它的棋子和每个气口。轮到模型看题时，角上的告急通知已经送到它眼前。

这里有个巧妙的分工。数相邻点、查哪一块只剩一口气，规则程序有明确算法。到底现在救这一块还是去别处争更大的利益，才需要比较后果。**把能算准的事实先算出来，能让一次选点少承担几件容易数错的活。** 在这道题里，程序甚至会同时写出旁边白棋的两口气，供对照复核。

### 🔢 同一个空点，为什么答案是七

光有题面还不够。要是只让模型从所有空处随便挑，有的地方填上就会让自己没气，有的会使整盘回到出现过的形状。RevGame 在完整列表这条路上拿出一张试算盘，每试一个点就还原到相同起点，请正式规则裁一遍。合法才登记。要是忘了还原，它就会带着前面试出来的棋继续试，最后一位考生拿到的题已经被前面八十个人涂满了。

🔬 [GoAgentPosition.cs · L115-127](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L115-L127)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 115  准备可反复使用的规则对象，供每个交叉点试下。
GoCore trial = snapshot.CreateEmptyReplay();
// 116  先定纵坐标，决定哪一行先入表。
for (int y = 0; y < 9; y++)
{
    // 118  再沿这一行增加横坐标。
    for (int x = 0; x < 9; x++)
    {
        // 120  把试算盘恢复到原题，包括判断重复局面需要的历史。
        trial.CopyPositionFrom(snapshot);
        // 121  尝试按正式落子规则走这一步，成功才进入登记分支。
        if (trial.TryApply(GoAction.Play, side, x, y, out _))
        {
            // 123  在列表末尾放进名字、动作种类和坐标，后面查表就能取回。
            result._actions.Add(new GoAgentAction { Id = "play_" + x + "_" + y, Kind = GoAction.Play, X = x, Y = y });
        }
    }
}
// 127  所有点都试完后，单独补一项停一手。
result._actions.Add(new GoAgentAction { Id = "pass", Kind = GoAction.Pass });
```

🧮 数给自己听。第零行最左边两个位置已经有人了，跳过。横坐标从二到八一共七个合法点。程序给第一项编零，最后一个编六。下一行最左边恰好是我们要的地方，排在第八位，所以编号是七。程序员把「从表头往后走几步」叫索引。你脚下这一项离自己零步，这就是从零数的直觉。

```text
候选索引       0          1          2      …      6          7          8
动作名字   play_2_0   play_3_0   play_4_0   …   play_8_0   play_0_1   play_1_1
棋盘点号       2          3          4      …      8          9         10
```

🎯 **七是选项号，九是棋盘点号。** 后者把九个点一行排直，纵坐标乘九再加横坐标。前者会略过不能下的交叉点。项目的检查没有把七写死，[PvpAgentChecks.cs · L326-331](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAgentChecks.cs#L326-L331) 用名字找它今天排在哪儿，再拿那个号码读回动作，最后预演提掉一子。这里的七是沿当前循环手算出来的值，改成另一道题当然得重数。

```mermaid
flowchart LR
    A["GoAgentPosition.Create"] -->|普通对弈且无短名单| B["逐点 TryApply"]
    B --> C["合法落点再加 pass"]
    A -->|人机白方正式选点| D["读取筛好的落点"]
    C --> E["按列表顺序编号"]
    D --> E
    E --> F["Prompt 写题面 本机保留动作表"]
```

### 🧑‍⚖️ 跟裁判把这一子真的试一遍

到目前为止，你知道七号排在什么地方。还有个小漏洞，凭什么断言它一定能进表？现在把手指放到左下角上方的星星上，暂时当作一颗白子。先看挨着它的对方棋，再看这一手下完以后自己还有没有气。这个顺序值得单独试一次。

🔬 [GoCore.cs · L314-353](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L314-L353)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 314  先把原来的棋复制到工作区，后面即便驳回也有退路。
Array.Copy(_board, _working, PointCount);
// 315  在工作区临时摆上本手的棋色。
_working[index] = (byte)side;

// … 以下接另一处节选 …
    // 331  沿着紧邻的敌棋找出整块，顺便数清气口。
    int count = CollectGroup(_working, next, out int liberties);
    // 332  如果还留有气，就跳过这一块，不提走它。
    if (liberties != 0)

// … 以下接另一处节选 …
        // 339  对确实没气的那一块，逐颗把占用改为空。
        _working[removed] = 0;

// … 以下接另一处节选 …
// 346  处理完敌棋以后再数新落下的己方棋块还有几口气。
CollectGroup(_working, index, out int ownLiberties);

// … 以下接另一处节选 …
// 353  最后核对有没有回到曾经出现的局面。
if (_positions.Contains(candidate))
```

🫧 白子刚放下，角上黑棋的上方和右方都被白棋堵住。另两边在棋盘外面，也不能呼吸。它被提走后，原来的黑点变成了白棋的一口气。假如改成先检查自己再移除对手，在一些四周挤满敌棋的局面中，看起来无处呼吸的一步，恰好能靠提子腾出地方。顺序一错，救命棋就会被从选项里删掉。

此处有两层草稿。里面那层让裁判能先摆再决定收不收，外面那层让出题者能在刚才那一步成功后，仍然回到同一道题去试别的点。读到 [GoCore.cs · L357-375](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L357-L375) 的写入不要惊慌，真正要问的是「被写的那份棋盘归谁」。在候选循环里，它归试算用的对象。真实玩家面前的棋局没有把这几十手都走一遍。

🧪 把中央那颗黑棋挪到星星上，重新试题。此时白棋想下的地方已经有子，[GoCore.cs · L308-312](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/GoCore.cs#L308-L312) 会更早挡住它，连尝试提子都轮不上。原表中紧跟在它后面的行动便可能向前挪一格。由此还能看出一件事，题面的数字和选项必须来自同一份棋局，不能拿上一轮算好的候选表，配一张刚更新的棋盘图来凑。

🔎 你还可以查一次颜色。把白棋改成黑棋再去试，纵使星星空着，当前轮次也不属于黑方。规则入口会先核对谁能动，再去碰棋盘。这个检查让「这里能不能下」有了完整的主语，准确的问题应当是「轮到眼前这一方时，它能不能在这里下」。

### 🥢 单选题怎么只剩一个选项了

人机正式云端对手在普通落子阶段会先请本机程序打分。[GoTacticalSearch.cs · L75-114](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoTacticalSearch.cs#L75-L114) 从空点出发试着落子，接着考虑对面的应手。[GoTacticalSearch.cs · L117-135](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoTacticalSearch.cs#L117-L135) 按应手评分把靠前的选项放进目标数组。这个数组就是一排固定大小的盒子，[PvpService.cs · L112](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L112-L112) 只准备了三个。**最多三个可以再缩，更没有保证一定保留我们刚才想吃的那一手。**

🔬 [PvpService.Agent.cs · L304-317](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L304-L317)　源码节选，双斜线后标出原行号和讲解。

```csharp
// 304  只在人机普通对弈且使用正式请求入口时这样筛选。
if (IsComputerGame && Core.Phase == GoPhase.Playing && AgentRequestFactory == DeepSeekGoRequest.Start)
{
    // 306  先看要不要停手，否则请本地搜索把靠前的点写进数组。
    int count = ComputerShouldPass() ? 0 : RankComputerMoves(_computerHints, out _);
    // 307  看还剩几个可选位置。
    if (count == 0)
    {
        // 309  没有候选时白方直接停手，这一支不必把空卷寄出去。
        ApplyComputer(GoAction.Pass, -1, -1);
        // 310  停手后就结束这一趟。
        return;
    }
    // 312  只要还有多项并且末项落后头名超过六分，就继续筛。
    while (count > 1 && _computerHints[0].Score - _computerHints[count - 1].Score > 6)
    {
        // 314  把有效长度减一，末项仍在内存里却不再属于本轮题目。
        count--;
    }
    // 316  连同有效长度交给出题程序，避免把上次残留的数据寄出去。
    _agentPosition = GoAgentPosition.Create(Core, side, shortlist: _computerHints, shortlistCount: count);
// 317  短名单准备完毕，接下来可用它发起请求。
}
```

🍱 假设三项分数是二十、十四、十三。尾项差七，出局。剩下的尾项刚好差六，保留。于是可选编号只有零和一。换成二十、十三、十二，最后只剩头一项。这个分数属于程序内部排序，不能读成棋盘上赢了几目。只剩一项仍能走到发问，源码在这里省掉的是零项请求。

查 [PvpService.Computer.cs · L87-95](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Computer.cs#L87-L95) 还能看到，已经有连续停手记录时，如果本地估分判白方占优，白方可以直接跟着停。短名单分支只抄选中的落点，不额外补停手。这样做让模型少遇到离谱选项，代价是没进名单的妙手也没有机会翻身。遇到「它怎么老看不上这个点」，先查它有没有见过这道选项，再去琢磨棋风。

### 🧱 突然轮到扩张，表格还管用吗

![扩张选择范围的历史示意](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/go-expansion-gold-area-20261211/gold-upper-right.png)

> [项目扩张案例](https://github.com/Yokino337088/RevGame/wiki/%E4%B9%9D%E8%B7%AF%E5%9B%B4%E6%A3%8B%E6%80%8E%E6%A0%B7%E5%9C%A8%E7%AC%AC13%E6%89%8B%E5%90%9E%E5%AD%90%E6%89%A9%E5%BC%A0)里的方向选择画面。看两行两列的范围。这一回要选哪颗棋往哪边长，光报空点已经说不清了。

🔄 [GoAgentPosition.cs · L171-195](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/GoAgentPosition.cs#L171-L195) 先挑已有的己方普通棋，再试四个方向。合法的扩张会记录锚点和方向，还会写出能吞几子、融合后还有几口气。代下可以有跳过扩张这一项，给人的建议在有可用方案时会省掉跳过。更早的 [PvpService.Expansion.cs · L145-154](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Expansion.cs#L145-L154) 发现完全没有方向可选时，还会直接替当前方跳过。

📌 现在换你出题。把零号写成跳过扩张，会不会让模型把白棋摆在左下角？不会。下游取走的是表中完整的一项，里面已经写明动作种类。**让编号只承担选择，让动作自己携带执行所需的资料。** 下一篇把这张带编号的表交给远端，看看怎样让模型只交一张能读的答卷。

---

← [01. 让它陪我下还是替我下](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B01-%E8%AE%A9%E5%AE%83%E9%99%AA%E6%88%91%E4%B8%8B%E8%BF%98%E6%98%AF%E6%9B%BF%E6%88%91%E4%B8%8B)　·　[回到目录](https://github.com/Yokino337088/RevGame/wiki/%E5%A6%82%E4%BD%95%E8%AE%A9DeepSeek%E5%B8%AE%E4%BD%A0%E4%B8%8B%E5%9B%B4%E6%A3%8B)　·　[03. 把这道题寄给DeepSeek](https://github.com/Yokino337088/RevGame/wiki/DeepSeek%E5%9B%B4%E6%A3%8B03-%E6%8A%8A%E8%BF%99%E9%81%93%E9%A2%98%E5%AF%84%E7%BB%99DeepSeek) →
