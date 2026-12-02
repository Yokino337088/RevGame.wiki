🎮 **第 21 帧，黑方没有再按技能，白方按了左移。等这一步结算完，黑方往前冲了 66 个坐标单位，白方走了 140 个单位，血量从 300 掉到 285。** 黑方这一击是第 17 帧就起手的招式。先跟着这帧走一遍，就能看懂 RevGameCore 怎样把输入变成画面。

[上一篇｜CSharp 怎样把命令交给 RevGameCore](https://github.com/Yokino337088/RevGame/wiki/CSharp%E6%80%8E%E6%A0%B7%E6%8A%8A%E5%91%BD%E4%BB%A4%E4%BA%A4%E7%BB%99RevGameCore) · [第 5 篇，共 8 篇](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜预测错了怎么回滚](https://github.com/Yokino337088/RevGame/wiki/%E9%A2%84%E6%B5%8B%E9%94%99%E4%BA%86%E6%80%8E%E4%B9%88%E5%9B%9E%E6%BB%9A)

🧭 想知道为什么要让 C++ 单独算决斗，先看 [为什么要把战斗内核单独拆出来](#为什么要把战斗内核单独拆出来)。想看一拳怎样从按键算到屏幕，直接跟下面的第 21 帧。


🔍 **本页容易漏掉的边界。** 内核用固定顺序和显式舍入写入状态。跨平台数据从命令编号、随机状态直到生命都要一致。

## 跟着实际执行的第 21 帧走一遍

🧪 下面的数据来自一次 Windows x64 **离线复跑**。使用 RevGame `e0441363` 的默认规则和角色，固定局标识为 `revgame-core-wiki-frame-21`。由项目的 `DuelAuthority`（封帧并保存正式结果的权威实例）提交两席输入。另一个 `DuelCorePipe`（C# 到 C++ 的调用桥）用同样的整帧逐步复算，两份原生实例的帧指纹一致。Unity 的播放缓存也用项目类实际采样。最后怎样画角色、血条和特效，沿 Unity 源码对照这些值。 [本地权威封帧](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L156-L173) · [角色距离与开局规则](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L81-L101) · [原生步进](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L177-L241)


🧩 **本地权威封帧。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
        // 通过 ValidInput 执行这一层的动作；顺着实参查输入来自哪里。
        !DuelCorePipe.ValidInput(black) || !DuelCorePipe.ValidInput(white))
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return false;
    }
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    packed = Seal(black, white);
    // 通过 ScheduleNextLocalFrame 执行这一层的动作；顺着实参查输入来自哪里。
    ScheduleNextLocalFrame(now);
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return true;
}
```

[原始源码 · DuelFrames.cs 第 166–173 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L166-L173)

### 先知道第 20 帧留下了什么

**逻辑帧是内核按规则算的一步。** 本局固定每步 50 毫秒。横向位置 `X` 和离地高度 `Y` 都用**千分格**记账，1000 个单位是一格。开局黑方绯焰在 `X=-1700`，白方鸦鸦在 `X=1700`。输入字 `2` 表示右移，`1` 表示左移，`8` 表示只按技能一（招式槽 2 左移两位），`0` 表示这席没有新方向、招式或跳跃指令。

| 逻辑帧 | 黑方、白方输入字 | 原生实际读回的状态 |
| --- | --- | --- |
| 1～2 | 第 1 帧 `2、1`。第 2 帧 `2、0` | 黑右移两步，白左移一步，坐标成为 `-1420、1560` |
| 3～16 | `0、0` | 两席停在原位。第 16 帧末，黑方能量到 16 |
| 17 | `8、0` | 黑方开始技能一，`Action=2`，`Age=0`，原地起手 |
| 18～20 | `0、0` | 招式每帧变老一格。黑方 `X` 依次是 `-1355、-1210、-1066`，年龄依次是 `1、2、3` |
| **21** | **`0、1`** | **黑方前冲到 `-1000`，白方左移到 `1420`，黑方年龄到 4，白方血量变为 285** |
| 22 | `0、0` | 黑方年龄到 5，双方位置保持。两席本帧命中均为 0，白方血量仍是 285 |

📌 **招式年龄 `Age` 从起手那帧的 0 开始，表示这招已经推进了几步。** 第 17 帧只把技能启动。第 21 帧虽然黑方输入为 0，C++ 实例里仍存着上一帧的 `Action=2、Age=3`。内核用自己的已有状态接着算。表里的第 20 帧是观察这份状态的记录。 [开局位置与血量](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L61-L73) · [六位输入和动作槽](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L32-L50) · [默认规则和技能一配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L5-L12)


🧩 **开局位置与血量。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
    // 按循环定义读取候选的顺序和范围；每项还要过内部条件。
    for (const Seat seat : SeatOrder)
    {
        // 保存本步得到的 fighter，下面的计算或调用以它为输入。
        Fighter& fighter = Fighters[seat];
        // 保存本步得到的 fighter.Facing，下面的计算或调用以它为输入。
        fighter.Facing = seat == Black ? 1 : -1;
        // 保存本步得到的 fighter.X，下面的计算或调用以它为输入。
        fighter.X = FixedPoint::FromRaw(-fighter.Facing * Config[4]);
        // 保存本步得到的 fighter.Hp，下面的计算或调用以它为输入。
        fighter.Hp = Config[0];
    }
    // 保存本步得到的 Valid，下面的计算或调用以它为输入。
    Valid = true;
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return true;
}
```

[原始源码 · DuelWorld.cpp 第 64–73 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L64-L73)

### 📦 第 21 帧怎样进 C++

权威的 `Seal` 用低六位放黑方意图、接下来的六位放白方意图。这帧是 `0 | (1 << 6) = 64`。它叫**整帧**，因为两席的输入都明确给了，即使黑方填的是 0。C# 的 `DuelCorePipe.Append(21, 64)` 将两席再拆开，写成五个 32 位整数，依次是协议版本 9、操作号 2（执行帧）、帧号 21、黑方 0、白方 1。

```text
09 00 00 00 | 02 00 00 00 | 15 00 00 00 | 00 00 00 00 | 01 00 00 00
     版本         操作号         帧号          黑方          白方
```

`15` 是十六进制的 21。这是本次从生产 C# 调用桥读回的 20 字节。每个整数按**小端**排列，也就是最低位字节在前。原生的 `GameCore_Write` 核对帧长、连续帧号和两席意图，全部通过才把 `21、0、1` 放进输入队列。紧接着宿主调用 `GameCore_Read`，其中的 `Drain` 才按队列顺序调用 `DuelWorld::Advance(21, 0, 1, ...)`。**写入成功表示这帧已接纳，读回同号结果才表示它已执行。** [权威打包和保存历史](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L363) · [C# 写入和读回](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223) · [C++ 校验与入队](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L152) · [读取与执行队列](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L64-L81) · [原生读回](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L155-L176)


🧩 **C++ 校验与入队。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 按实际逻辑帧判定能否继续，保持顺序和范围。
if (frame != static_cast<uint32_t>(pipe->LastSealed + 1) ||
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    first > (RevGameCore::InputMask | RevGameCore::NoDamageFrameBit) || second > RevGameCore::InputMask ||
    // 通过 ValidSeatInput 执行这一层的动作；顺着实参查输入来自哪里。
    !RevGameCore::ValidSeatInput(static_cast<int>(first) & RevGameCore::InputMask) ||
    // 通过 ValidSeatInput 执行这一层的动作；顺着实参查输入来自哪里。
    !RevGameCore::ValidSeatInput(static_cast<int>(second)))
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return -1;
}
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (pipe->InputCount == Capacity)
```

[原始源码 · GameCoreExport.cpp 第 135–142 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L135-L142)

### 🏃 两席先把本帧的位置走完

`Advance` 通过连续帧校验后，对黑白各调用一次 `MoveAndStart`。这一步先算跳跃与重力，再看旧的受击硬直（受击后暂时无法移动或出招的逻辑步数）。两席都在地面，`Y=0`，旧硬直均为 0，因此可以各走下面的分支。 [校验和两席推进](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L177-L203) · [跳跃和受击硬直](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L97-L116)

1. **黑方继续第 17 帧开始的技能。** 进入时技能一还在执行期间（`3 < 12`），这帧没有新的招式请求。代码走 `recovering && !starts`，先把年龄加到 4。技能前冲总长为 420，命中年龄为 4。`AdvanceAt` 用同一个整数公式算截至各年龄的累计前冲距离。例如把年龄 3 代入公式得到 354.375，整数除法截掉小数后是 354。年龄 4 时正好走满 420，所以这一步只走 `420 - 354 = 66`。黑方面向右，`X=-1066+66=-1000`。加的是这一帧的增量，前面已经走过的 354 不会重复加入。
2. **白方执行这帧的左移。** 白方没有正在执行的招式，输入字 1 解析出方向 `-1`。默认步长为 140，`X=1560-140=1420`，动作和年龄还是 0。白方此时还没受到这帧的伤害，所以这一步会先走完。
3. 🔎 **两席走完才统一定朝向。** 黑仍在白左侧，朝向还是黑 `+1`、白 `-1`。这时才有一组同帧的最终位置供命中判断读取。黑方和白方在结算前的间距是 `1560 - (-1066) = 2626`。两次位移后间距成为 **`1420 - (-1000) = 2420`**。

[技能累计位移公式](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L13-L19) · [黑方继续出招的分支](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L118-L145) · [白方按方向移动的分支](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L146-L174) · [两席走完后定朝向](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L190-L202)


🧩 **黑方继续出招的分支。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 保存本步得到的 step，下面的计算或调用以它为输入。
const int step = AdvanceAt(distance, fighter.Age, duration) - AdvanceAt(distance, fighter.Age - 1, duration);
// 保存本步得到的 fighter.X，下面的计算或调用以它为输入。
fighter.X = std::clamp(fighter.X + FixedPoint::FromRaw(fighter.Facing * step),
    // 通过 FromRaw 执行这一层的动作；顺着实参查输入来自哪里。
    FixedPoint::FromRaw(-Config[1]), FixedPoint::FromRaw(Config[1]));
// 坠枪的命中年龄同时落地。下扎发生在伤害阶段前，确保地面目标可被同帧判中。
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (fighter.Action == 4 && fighter.Age == Config[AttackOffset(4) + 2])
{
    // 保存本步得到的 fighter.Y，下面的计算或调用以它为输入。
    fighter.Y = ground;
    // 保存本步得到的 fighter.VerticalSpeed，下面的计算或调用以它为输入。
    fighter.VerticalSpeed = ground;
}
```

[原始源码 · DuelWorld.cpp 第 135–143 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L135-L143)

### 💥 用新的 2420 判命中，再扣血

进入 `ResolveDuelDamage` 时，双方血量还都是 300。代码先对黑白分别调用 `EvaluateHit`，把命中伤害放进临时数组 `hits`。黑方这一击逐项通过：

| 判断 | 第 21 帧的实际值 | 结论 |
| --- | --- | --- |
| 有没有招式正在执行 | 黑方 `Action=2` | 按绯焰技能一查规则 |
| 是否到了命中年龄 | 当前年龄 `4`，配置命中年龄 `4` | 这一帧触发技能的命中检查 |
| 对方是否在身前且够近 | 朝向乘上横向位置差，`+1 × 2420 = 2420`，落在 `0～2520` | 用的是移动后的 2420 |
| 高度是否够近 | 两席 `Y=0`，高度差 `0 ≤ 480` | 在垂直范围内 |
| 白方是否打出一击 | 白方 `Action=0` | 白方本帧打出 0 |

**先得到 `hits = [15, 0]`，再一起改血量。** 数组下标是出招方。黑方减去白方打出的 0，剩 300。白方减去黑方打出的 15，剩 **285**。这里没有开启开发用的免伤标记。若误用第 20 帧的间距 2626，反而会错判为打不到。 [命中条件](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L8-L25) · [先收集后扣血](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L28-L45) · [技能数值](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L5-L12)

随后 `Advance` 给黑方记一次连击，设定白方受击硬直为 12。能量按每步回 1、打中再回 12 结算，因此黑方 `4 → 17`，白方 `20 → 21`。受击分支把白方动作和年龄设为 0，这一帧它们本来就是 0。白方已做完的左移保留。两人都没倒下，`Result=0`，这局继续。**下一帧白方才带着这 12 步硬直进入移动逻辑。** 实跑的第 22 帧白方硬直减到 11，血量仍是 285，黑方招式年龄已越过命中年龄 4，本帧命中值回到 0。 [记连击、能量，最后实施受击与判胜](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L203-L241)


🧩 **记连击、能量，最后实施受击与判胜。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 保存本步得到的 hits，下面的计算或调用以它为输入。
hits = ResolveDuelDamage(Fighters, Config, noDamage);
// 通过 size 执行这一层的动作；顺着实参查输入来自哪里。
std::array<int32_t, SeatOrder.size()> stun{};
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (const Seat seat : SeatOrder)
{
    // 保存本步得到的 fighter，下面的计算或调用以它为输入。
    Fighter& fighter = Fighters[seat];
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (hits[seat] != 0)
    {
        // 保存本步得到的 fighter.Landed，下面的计算或调用以它为输入。
        fighter.Landed = true;
        // 更新维护的索引或计数，下一次从新的位置读取。
        ++fighter.ComboHits;
```

[原始源码 · DuelWorld.cpp 第 205–213 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L205-L213)

### 为什么要等两拳都算完才扣血

🥊 **两个人都只剩 1 滴血，同一帧各打中对方 9 点，应该一起倒下。** 如果程序先算黑方、马上扣白方的血并清掉白方的招式，再去问白方打中没有，就会算成黑方赢。把循环倒过来，又变成白方赢。黑方只是排在数组第一个，居然还有「先算先赢」会员？

**RevGameCore 把战斗扣血集中在 `ResolveDuelDamage`。两边的命中都算齐了，它才动血量。** 用一场双方初始血量为 1 的原生离线复跑，看第 14 帧怎样结账：

| 做到哪一步 | 这一步算了什么 | 黑方、白方血量 |
| --- | --- | --- |
| 先判两拳 | 用双方移动完的位置查命中，记下黑打白 9、白打黑 9 | `1、1` |
| 再统一扣血 | 两边各减 9，扣到 0 为止 | `0、0` |
| 最后看胜负 | 两边都倒下，判平局（`Result=3`） | `0、0` |

🧾 **一个出口管谁能扣血，两趟计算管什么时候扣。** `EvaluateHit` 只算「这一拳中了没有、打几点」。`ResolveDuelDamage` 先把双方打出的数字放进 `hits`，第二趟才写双方血量。之后 `Advance` 根据这份结果算连击、回能量、打断和胜负。黑白都按同一个时点的状态出拳，循环先读谁就不会决定谁赢。 [只读判命中](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L8-L25) · [两趟循环](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L28-L45) · [处理受击和胜负](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L203-L241)

🔎 **所有招式共用扣血规则，修规则只需要查一处。** 第 21 帧的技能一报 `[15, 0]`，互击的两次普攻报 `[9, 9]`，两种情况都从同一个出口扣血，最低扣到 0。在仓库的另一场回归里，开启免伤的第 14 帧两拳各报 9，双方血量仍是 300。恢复正常扣血后，第 23 帧同样各报 9，双方血量降到 291。快照因此分开记录「打出了多少」和「还剩多少血」。 [免伤与正常扣血的互击回归](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L513-L544)

**动画只按结算结果播受击，血条只读结算后的血量。** 观众看到谁先闪白，取决于表现怎么播。两端按同一组输入重算，能对上哪一帧各打几点、各剩多少血。查第 21 帧的 15 点去了哪里，也只需顺着 `hits` 和那一处写血量的代码看。 [快照中的当帧命中](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L232-L241) · [Unity 读取命中播放反馈](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L410-L439)


🧩 **处理受击和胜负。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 保存本步得到的 hits，下面的计算或调用以它为输入。
hits = ResolveDuelDamage(Fighters, Config, noDamage);
// 通过 size 执行这一层的动作；顺着实参查输入来自哪里。
std::array<int32_t, SeatOrder.size()> stun{};
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (const Seat seat : SeatOrder)
{
    // 保存本步得到的 fighter，下面的计算或调用以它为输入。
    Fighter& fighter = Fighters[seat];
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (hits[seat] != 0)
    {
        // 保存本步得到的 fighter.Landed，下面的计算或调用以它为输入。
        fighter.Landed = true;
        // 更新维护的索引或计数，下一次从新的位置读取。
        ++fighter.ComboHits;
```

[原始源码 · DuelWorld.cpp 第 205–213 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L205-L213)

### 📸 C++ 把第 21 帧交还给 C#

`Produce`（把结算结果复制成快照的函数）写好双方的位置、血量、招式年龄等值，再计算世界指纹。`Advance` 把这一帧的两席命中填到快照下标 14、15。**位置和血量是截至这一帧的状态，15 和 0 是这一帧各自打出的伤害。** 下一帧仍可读到 285，但不能把第 21 帧的命中再播放一次。

原生把快照的 25 个整数依序写成 100 字节。C# 读回后先用第 0 个整数核对确实是第 21 帧，再解码成 `DuelSnapshot`（一份可独立读取的结算结果）。下面列的是实际字节中的几个字段，偏移从 0 开始。

| 读取位置 | 实际字节或数值 | C# 接住的字段 |
| --- | --- | --- |
| 第 0 项，偏移 0 | `15 00 00 00`，即 21 | `Frame` |
| 第 2 项，偏移 8 | `18 FC FF FF`，按有符号数读为 -1000 | `FirstX` |
| 第 5、6 项，偏移 20、24 | `2、4` | `FirstAction`、`FirstAge` |
| 第 8、9 项，偏移 32、36 | `1420、285`。285 的字节是 `1D 01 00 00` | `SecondX`、`SecondHealth` |
| 第 14、15 项，偏移 56、60 | `15、0` | `FirstHit`、`SecondHit` |
| 第 16 项，偏移 64 | `1234417769` | `Hash`（本实例用的固定局标识下的状态校验值） |
| 第 24 项，偏移 96 | `12` | `SecondStun` |

[原生快照与当帧命中](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L237-L259) · [指纹和余下字段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L260-L295) · [原生逐字节写出](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L55-L62) · [C# 按相同下标解码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L270-L296)


🧩 **C# 按相同下标解码。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 保存本步得到的 Snapshot，下面的计算或调用以它为输入。
    Snapshot = new DuelSnapshot { Frame = Read(0), Result = Read(1), FirstX = Read(2), FirstHealth = Read(3),
        // 保存本步得到的 FirstEnergy，下面的计算或调用以它为输入。
        FirstEnergy = Read(4), FirstAction = Read(5), FirstAge = Read(6), FirstFacing = Read(7),
        // 保存本步得到的 SecondX，下面的计算或调用以它为输入。
        SecondX = Read(8), SecondHealth = Read(9), SecondEnergy = Read(10), SecondAction = Read(11),
        // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
        SecondAge = Read(12), SecondFacing = Read(13), FirstHit = Read(14), SecondHit = Read(15), Hash = Read(16),
        // 保存本步得到的 FirstY，下面的计算或调用以它为输入。
        FirstY = Read(17), SecondY = Read(18), FirstOptions = Read(19), SecondOptions = Read(20),
        // 保存本步得到的 FirstCombo，下面的计算或调用以它为输入。
        FirstCombo = Read(21), SecondCombo = Read(22), FirstStun = Read(23), SecondStun = Read(24) };
}
```

[原始源码 · DuelCorePipe.cs 第 273–279 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L273-L279)

### 🎬 Unity 怎么把这一帧画出来

游戏里，`PvpService.AcceptDuelFrame` 在 `Append` 成功后，将新快照放进 `DuelPlayback`（按帧号暂存最近结果的播放缓存）。渲染入口 `PvpDuelView.LateUpdate` 读的是缓存当前播到的两张快照。**逻辑算完第 21 帧，与屏幕播到第 21 帧，是两个时刻。** 缓存采样会随本地时间推进，落后或接近上界时小幅调速。

| 本地播放游标 | 这一张画面读什么 |
| --- | --- |
| **20.5**（第 20 与 21 帧之间，插值比例 0.5） | 在两帧的坐标中取中间位置，黑方 `(-1066-1000)/2=-1033`，白方 `(1560+1420)/2=1490`。血量仍取当前的第 20 帧，白方显示 300 |
| **21.0**（播放到第 21 帧） | 用黑 `-1000`、白 `1420` 作位置。白方血量读 285，血条填充 `285/300=95%`。黑方动画读 `Action=2、Age=4`，白方因 `Stun=12` 进入受击姿态 |
| **首次跨到 21** | `PaintDuelEvents` 看到 `FirstHit=15`，用黑方技能一对第二席播命中特效和受击闪光，并触发镜头冲击。后续画面仍在第 21 帧时，`_seenFrame` 防止重复播放 |

📐 **插值只负责把人物画在两个已知位置之间。** `ActorPosition` 把插值后的横坐标乘上 `ArenaScale=0.195`，交给 `PaintActor` 更新 UI 角色的位置。例如 21.0 时黑方的横向绘制坐标是 `-195`，白方约为 `276.9`。血条和受击用第 21 帧的结算值。动画以 `21 - 4 = 17` 找到这次招式的起手帧，按播放小数继续采样。角色画到哪里、动画播到哪里，都不会进入下一帧的命中公式。 [服务记录快照](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L641-L654) · [播放游标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPlayback.cs#L44-L74) · [视图消费与防重播](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L223-L295) · [位置换算系数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L47-L50) · [命中特效和位置落屏](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L410-L460) · [动作姿态和起手帧](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/DuelActorAnimator.cs#L205-L233) · [血条与数值](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Pvp/DuelHud/DuelHudPanel.cs#L103-L121)

✅ **可以用这张表回查任何一个环节。** 调试时先拿帧 20 的 `X=-1066/1560`、黑方年龄 3，对照帧 21 的输入 `0/1`。然后查移动后间距 2420、`hits=15/0`、白方血量 285，最后确认视图的播放游标已走到 21。本轮离线复跑用真实播放缓存取到了 `20/21、fraction=0.5`，继续推进后读到 `view.Frame=21、SecondHealth=285`。屏幕绘制的部分以上面链接的 Unity 调用为依据。

🧭 **内核和画面各自走自己的进度。** 这场离线例子中，权威在 1050 毫秒到期封第 21 帧，确认副本执行后把结果存起来。此后画面单独用本机经过的时间推进播放游标。已有第 21 帧时，从 20.00 连续取两次 25 毫秒的画面，会先到 20.50，再因播放调速走到 20.97。两次画面都用第 20、21 帧的位置做插值，血量仍读第 20 帧，直到游标过了整数 21。 [逻辑如何推进](https://github.com/Yokino337088/RevGame/wiki/%E9%80%BB%E8%BE%91%E5%B8%A7%E5%92%8C%E8%A1%A8%E7%8E%B0%E5%B8%A7%E6%80%8E%E4%B9%88%E5%88%86%E5%BC%80%E8%B7%91#%E9%80%BB%E8%BE%91%E5%B8%A7%E5%88%B0%E5%BA%95%E6%98%AF%E8%B0%81%E6%8E%A8%E8%BF%9B%E7%9A%84) · [播放如何调速和取样](https://github.com/Yokino337088/RevGame/wiki/%E9%80%BB%E8%BE%91%E5%B8%A7%E5%92%8C%E8%A1%A8%E7%8E%B0%E5%B8%A7%E6%80%8E%E4%B9%88%E5%88%86%E5%BC%80%E8%B7%91#%E8%81%94%E6%9C%BA%E7%95%99%E4%B8%80%E7%82%B9%E6%92%AD%E6%94%BE%E4%BD%99%E9%87%8F)


🧩 **服务记录快照。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 通过 Append 执行这一层的动作；顺着实参查输入来自哪里。
    _duelPipe.Append(frame, packed);
    // 保存本步得到的 _duelLastPacked，下面的计算或调用以它为输入。
    _duelLastPacked = packed;
    // 通过 Record 执行这一层的动作；顺着实参查输入来自哪里。
    DuelDisplay.Record(_duelPipe.Snapshot);
    // 保存本步得到的 DuelPreviousSnapshot，下面的计算或调用以它为输入。
    DuelPreviousSnapshot = before;
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    RecordDuelHashSample(before);
}
```

[原始源码 · PvpService.Duel.cs 第 649–654 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L649-L654)

## 🧭 RevGameCore 是什么，打开哪些文件

**RevGameCore 是一套用 C++17 写的独立决斗内核。** 给它这一局的配置、种子和完整帧，就能算出双方的站位、跳跃、招式、伤害与胜负，离开 Unity 也能运行。权威、客户端确认副本和预测沙盒调用同一套规则。C# 负责安排帧、联机、界面与表现。 **三份实例可以用同样的算法，每份实例只改自己的世界。**

| 读这个文件 | 关注它拥有的事 |
| --- | --- |
| [`DuelTypes.h`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L11-L109) | 黑白席位顺序、输入槽、角色状态、规范快照大小 |
| [`DuelWorld.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L22-L73) | 验证开局数值，推进全局帧，使两席移动与出招，统一收束到结果 |
| [`DuelDamage.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L8-L45) | 根据定点位置、招式年龄和配置判断命中，先收集两席再扣血 |
| [`FixedPoint.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L7-L42) | 规定坐标刻度、负数截断和溢出边界 |
| [`DeterministicRandom.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DeterministicRandom.cpp#L7-L63) | 管局内伪随机序列、状态双字和恢复 |
| [`DuelCheckpoint.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L10-L72) | 确定哪些字段是能继续算一帧的完整状态，如何验证和恢复 |
| [`GameCoreExport.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L19-L81) | 接受版本化整帧，保留输入、输出队列和实例，向宿主返回值 |
| [`PipeChecks.cpp`](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L455-L511) | 真正加载 C++ 库，用多个实例比对确定性和原生桥 |

🔎 从 `DuelWorld::Advance` 开始读能最快看见这局如何推进。读到 `MoveAndStart` 时只关注单席，读完两席再进伤害模块。这样就能把一帧分成**各席准备、全局结算、产出结果**，对应大规模对战中常见的「先收集意图，再执行相互作用，最后统一产出」。


🧩 **GameCoreExport.cpp。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
        // 按实际逻辑帧判定能否继续，保持顺序和范围。
        if (!pipe.World.Advance(input.Frame, input.First, input.Second, output))
        {
            // 保存本步得到的 pipe.Fault，下面的计算或调用以它为输入。
            pipe.Fault = true;
            // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
            return;
        }
        // 保存本步得到的 pipe.ReadInput，下面的计算或调用以它为输入。
        pipe.ReadInput = (pipe.ReadInput + 1) % Capacity;
        // 更新维护的索引或计数，下一次从新的位置读取。
        --pipe.InputCount;
        // 更新维护的索引或计数，下一次从新的位置读取。
        ++pipe.OutputCount;
    }
}
```

[原始源码 · GameCoreExport.cpp 第 72–81 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L72-L81)

## 为什么要把战斗内核单独拆出来

🎮 **假设 A 在第 100 个逻辑帧附近遇到 GC（垃圾回收），B 到了第 110 帧才遇到。** 两台都可能卡一两张画面，但卡的时刻不同。A 看着动作突然定住，B 还在打。等 B 卡的时候，A 又在补帧。玩家只按了一次键，电脑倒是挑了个好时候搞卫生。

**定点数、统一随机种子和确定性的物理规则，管的是「拿到同一帧的输入，能不能算出同一个结果」。GC 会占掉宿主处理输入、计算和画画的时间，管的是「来不来得及拿到和执行那一帧」。** RevGame 把规则内核做成独立 C++ 项目，能明确控制这部分内存什么时候申请、复用和释放，也能把这套规则拿到服务器和离线工具上跑。


🧩 **DuelWorld.cpp。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 保存本步得到的 Random，下面的计算或调用以它为输入。
Random = DeterministicRandom(seed);
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (const Seat seat : SeatOrder)
{
    // 保存本步得到的 fighter，下面的计算或调用以它为输入。
    Fighter& fighter = Fighters[seat];
    // 保存本步得到的 fighter.Facing，下面的计算或调用以它为输入。
    fighter.Facing = seat == Black ? 1 : -1;
    // 保存本步得到的 fighter.X，下面的计算或调用以它为输入。
    fighter.X = FixedPoint::FromRaw(-fighter.Facing * Config[4]);
    // 保存本步得到的 fighter.Hp，下面的计算或调用以它为输入。
    fighter.Hp = Config[0];
}
// 保存本步得到的 Valid，下面的计算或调用以它为输入。
Valid = true;
```

[原始源码 · DuelWorld.cpp 第 63–71 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L63-L71)

### Mono 和 IL2CPP 都要收垃圾

**GC 会检查由脚本运行时管理的对象，回收已经用不到的内存。** 对局每帧改坐标、血量和技能计时，可以写在复用的数据里。若每步还顺手新建一批命令对象、临时列表、结果数组，托管分配就会累积。集合扩容、组包与预测重算也有各自的内存开销。两台机器的分配历史和运行负载不同，回收可能落在不同的时刻。

🔎 **Unity 2022.3 的 Mono 和 IL2CPP 都使用 Boehm GC。** IL2CPP 会把脚本转换为 C++ 再编译，但转换后的脚本仍保有 C# 对象的托管内存语义。Unity 的增量模式把回收工作分摊到多张画面，每张只做一部分。大块的停顿通常能变小，回收仍会占用 CPU 时间。举例说，在 60 FPS（每秒画 60 张）的屏幕上，一两张画面的时间约为 16.7～33.3 毫秒。RevGame 的一**逻辑**帧代表 50 毫秒。两组数字描述的是不同的进度。 [Unity 2022.3 的脚本后端和 GC](https://docs.unity3d.com/cn/2022.3/Manual/overview-of-dot-net-in-unity.html) · [Unity 的增量回收说明](https://docs.unity3d.com/2022.3/Documentation/Manual/performance-incremental-garbage-collection.html) · [决斗固定步长](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L44)


🧩 **决斗固定步长。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 通过 ActionDuration 执行这一层的动作；顺着实参查输入来自哪里。
public static int ActionDuration(int action)
{
```

[原始源码 · DuelConfig.Generated.cs 第 52–53 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L52-L53)

### GC 卡了一下，画面和结果分别会怎样

| 卡在什么地方 | 能看到什么 | 游戏怎么处理 |
| --- | --- | --- |
| 客户端来不及处理已到的权威命令 | A 的画面和本地确认帧可能暂时落后，B 继续播。暂停时刻不同，也可能表现为一边先卡 | 主线程恢复后按编号消费历史。两台执行到**同一个帧号**再对账 |
| 按键的采集、发出或权威接收被拖晚 | 玩家原本想赶第 100 帧，消息过了封帧时刻才交到权威。动作可能落到 101 或更晚 | 权威决定真正写在哪一帧，双方消费同一份整帧。已经封好的那帧保持原样 |
| 工程把卡了多久拿去改战斗规则 | 一端按 50 毫秒算，另一端直接按 83 毫秒算。也可能有一端跳帧或偷偷补一帧空输入 | 这样才会让两份模拟真的分歧。应按原帧编号、原输入、原步长补算 |

📬 **卡的是应用处理命令的时间。** 例如客户端 `PvpService.Poll` 晚被调用，网络事件就晚被业务处理，随后要交给内核的整帧也晚了。底层可能仍在收包，卡顿本身没有证明丢包。查现场时先记三列：权威封到哪、本机算到哪、画面播到哪。同一刻的画面各慢半拍，和同号帧算出两个血量，是两种现象。 [业务轮询与传输](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L950-L980) · [补帧与确认快照](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L610-L654) · [迟到的按键如何落到后续帧](https://github.com/Yokino337088/RevGame/wiki/%E9%A2%84%E6%B5%8B%E9%94%99%E4%BA%86%E6%80%8E%E4%B9%88%E5%9B%9E%E6%BB%9A) · [逻辑和表现的不同进度](https://github.com/Yokino337088/RevGame/wiki/%E9%80%BB%E8%BE%91%E5%B8%A7%E5%92%8C%E8%A1%A8%E7%8E%B0%E5%B8%A7%E6%80%8E%E4%B9%88%E5%88%86%E5%BC%80%E8%B7%91#%E9%80%BB%E8%BE%91%E5%B8%A7%E5%88%B0%E5%BA%95%E6%98%AF%E8%B0%81%E6%8E%A8%E8%BF%9B%E7%9A%84)


🧩 **业务轮询与传输。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 通过 PollAnalysis 执行这一层的动作；顺着实参查输入来自哪里。
PollAnalysis();
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (_leaving)
{
    // 先确认下一步要用的实例或数据是否实际取得。
    if (!_leaveSent && _server != null && _server.Connected && !_server.Busy)
    {
        // 通过 Leave 执行这一层的动作；顺着实参查输入来自哪里。
        _server.Leave();
        // 保存本步得到的 _leaveSent，下面的计算或调用以它为输入。
        _leaveSent = true;
    }
    // 保存本步得到的 now，下面的计算或调用以它为输入。
    double now = _clock.Elapsed.TotalSeconds;
```

[原始源码 · PvpService.cs 第 960–968 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L960-L968)

### 一个大型对战项目为什么这样拆

拆分时，先把规则计算与画面表现分开。**内核接收带编号的完整输入帧，输出规则快照，宿主按自己的播放时钟绘制画面。** 如果固定步中的状态更新、临时数据和队列迁入独立 C++ 模块，这部分可以用原生对象和定长容器管理，避免为它们产生托管分配。RevGameCore 用每局一份世界和双向定长队列落实这个边界。与引擎解耦的同一套规则也能在服务端运行，或用离线工具复算。需要独立调度时，要定义帧投递、快照交接和退出的线程规则。评估性能时，分别量原生单步耗时、宿主处理耗时和画面帧间隔，整场帧率还受渲染与宿主调度影响。 [原生世界与定长帧队列](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L14-L54) · [宿主按播放时钟取样](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L222-L250) · [原生战斗内核技术复盘](https://cloud.tencent.com/developer/article/1184066)

🧩 从能核对到的宿主调用看，命令先按帧处理完，再公布原生内核允许执行到哪一帧。这个边界让规则与 Unity 的场景、动画和脚本对象分开。**独立项目的价值是把「算这场战斗」这件事做成可单独构建、调用和验证的模块。** RevGame 的版本由 CMake 单独构建 C++ 库。Windows 服务端工程也引用同一套决斗桥接源码并带上对应 DLL，离线检查同样可调用它。 [RevGameCore 构建目标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/CMakeLists.txt#L1-L27) · [Windows 服务端引用同一决斗库](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Entity.csproj#L16-L20)


🧩 **宿主按播放时钟取样。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 保存本步得到的 secondMove，下面的计算或调用以它为输入。
    secondMove = view.SecondX.CompareTo(previous.SecondX);
}
// 出招按权威朝向绘制。跑动朝向取自正在播放的位移区间，松手或转向时不会被旧目标拉住。
// 保存本步得到的 firstFacing，下面的计算或调用以它为输入。
int firstFacing = view.FirstAction == 0 && firstMove != 0 ? firstMove : view.FirstFacing;
// 保存本步得到的 secondFacing，下面的计算或调用以它为输入。
int secondFacing = view.SecondAction == 0 && secondMove != 0 ? secondMove : view.SecondFacing;
// 保存本步得到的 firstPosition，下面的计算或调用以它为输入。
Vector2 firstPosition = ActorPosition(view.FirstX, view.FirstY, next.FirstX, next.FirstY, fraction);
// 保存本步得到的 secondPosition，下面的计算或调用以它为输入。
Vector2 secondPosition = ActorPosition(view.SecondX, view.SecondY, next.SecondX, next.SecondY, fraction);
// 镜头跟随两张已确认快照；预测只影响当前操作者的角色层坐标。
// 保存本步得到的 confirmedFirstX，下面的计算或调用以它为输入。
float confirmedFirstX = firstPosition.x;
```

[原始源码 · PvpDuelView.cs 第 242–250 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L242-L250)

### RevGameCore 怎么控制这一帧的内存

| 什么时候 | 源码里怎么做 | 这一招省在哪里 |
| --- | --- | --- |
| 创建内核实例 | `GameCore_Create` 创建一个独立的 `Pipe`，里面装规则状态和两块定长数组。输入和输出各有 128 个槽位 | 一次备好空间，后续按帧复用。一个实例只管自己的状态 |
| 执行下一帧 | 经过完整帧校验后拷入已有槽位，输出也写到已有槽位。队列满会返回背压（空间不足，等消费后再处理）或暂停内部推进 | 管住容量，减少执行时临时申请。还没交出的结果保留在队列里 |
| 跨 C# 和 C++ | `DuelCorePipe` 备好 20 字节的普通帧写缓冲和 100 字节的读缓冲，反复使用。预测也复用检查点和轨迹缓冲 | 每帧在固定格式的缓冲间交接，减少托管临时对象 |
| 实例退出 | 宿主 `Dispose`（按生命周期归还资源），由 `SafeHandle` 调 `GameCore_Destroy` 回收原生实例 | 明确谁拥有、谁释放，配得上开局时的创建 |

[定长的原生槽位与生命周期](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L14-L94) · [队列满的处理](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L176) · [桥接缓冲与原生句柄](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L92-L112) · [预测复用缓冲](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L8-L19) · [托管端退出释放](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L298-L303)

📌 **这里移走的是 C++ 规则运行那部分的托管 GC 负担。** Unity 的 UI、表现、网络封装和宿主对象仍会分配。当前 RevGame 的 `Append` 也是由宿主同步写入、读取并驱动原生步进。宿主主线程一忙，照样可能晚送命令、晚调用内核、晚画出结果。C++ 自己的堆分配、扩容、锁和 I/O 也会花时间。把内存寿命安排清楚、把每步的工作控制在预算里，这些才是拆出来后能继续优化的地方。贴图、声音等 Unity 资产继续由宿主管理，和原生战斗实例的释放各有入口。 [宿主同步调用](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223) · [原生读回驱动执行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L155-L176) · [联机回复仍会构造对象与数组](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L268-L289)


🧩 **预测复用缓冲。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 得到或使用带有正确版本与帧号的状态恢复点。
private readonly byte[] _checkpoint = new byte[DuelCorePipe.MaxCheckpointBytes];
// 沙盒原生句柄，和服务持有的权威回放句柄互不共享状态。
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
private readonly DuelCorePipe _sandbox;
```

[原始源码 · DuelPrediction.cs 第 17–19 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L17-L19)

### 让两份副本在不同帧停一下，再对账

🧪 本轮在 Windows x64 的 .NET 8 离线程序里，用预先规定的 120 帧命令驱动真实的 RevGameCore。A 暂停消费 100、101，B 暂停消费 110、111，恢复时都从自己最后算完的帧往后补。命令流包含第 21 帧的真实命中，以及第 100 帧的起跳。这里人为停的是消费，专门验证追帧和同帧规则。

| 权威已经到 | A 已算到 | B 已算到 |
| ---: | ---: | ---: |
| 100 | 99 | 100 |
| 102 | 102 | 102 |
| 110 | 110 | 109 |
| 112 | 112 | 112 |
| 120 | 120 | 120 |

**两份副本最终各执行了 120 帧，每次到同号帧都与权威的指纹一致。** 这张表证明的是在同一份已封口历史下，不同的消费时机可以追平。真实 Unity Player 的回收时长、端到端输入延迟和长帧分布，要在目标设备看 Profiler（性能分析器）的分配和回收时间线，并对齐命令到达、封帧、消费和显示。 [怎样查同一逻辑帧](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%A4%E5%8F%B0%E6%9C%BA%E5%99%A8%E4%B8%8D%E5%90%8C%E6%AD%A5%EF%BC%8C%E5%85%88%E6%9F%A5%E5%93%AA%E4%B8%80%E5%B8%A7) · [内存与回收的检查方法](https://github.com/Yokino337088/RevGame/wiki/%E5%86%85%E5%AD%98-%E6%9F%A5%E6%B8%85%E8%B0%81%E5%80%9F%E8%B0%81%E8%BF%98)

✅ 现有回归还有一个更直接的内存对比。同一个原生内核，预热后以相同空输入跑 400 帧，本次 .NET 8 当前线程的托管分配量，逐席构造请求与回复的路径为 **128,096 字节**，本地直接提交完整帧的路径为 **0 字节**，末帧指纹一致。这个数值只覆盖那段循环内当前线程的新托管分配。回收停顿和原生内存要另量。**托管代码也可以做确定性帧同步，用预分配给 GC 减负。** RevGame 选择把规则做成独立 C++ 库，以便明确控制规则数据的内存寿命，并让不同宿主共用同一套计算。 [400 帧分配对比与断言](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L281-L319)


🧩 **400 帧分配对比与断言。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (direct)
{
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    Check(authority.TrySealLocalFrame(0, 0, now, out _), "本机直交按固定节拍封帧");
}
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
else
{
    // 通过 Exchange 执行这一层的动作；顺着实参查输入来自哪里。
    authority.Exchange(2, new DuelRequest
    {
        // 用当前输入或状态的指纹核对是否来自同一份基线。
        operation = DuelAuthority.Input, fingerprint = DuelConfig.Fingerprint, afterFrame = frame - 1, inputFrame = frame
```

[原始源码 · Program.cs 第 301–309 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L301-L309)

## 📋 帧 0 确定起跑线

宿主开局时交给内核一组已经排好的配置字和同局种子（伪随机序列的起点）。内核的 `Start` 先验证范围和对应关系，例如场地边界、出生位置、固定步长、跳跃速度和招式的命中与取消窗口。规则规定取消至少要等到命中年龄之后，避免一个招式都没到应判定的时刻就被下一招覆盖。

**所有检查通过后才开始改实例。** 初始场地中心是 0，黑方从负坐标朝右，白方从正坐标朝左。生成配置的默认出生偏移为 1700 个千分格，初始生命为 300 点，横向移动每步为 140 个千分格。当前规则时间上限为 0，表示普通对局以击倒判胜。已有逻辑也支持配置非零上限的测试。 [开局范围与角色初始化](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L22-L73) · [规则数值](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L1-L16) · [时间上限语义](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L68-L75)

📌 **相同源码只是一个前提，同一帧还需要同阵容、同一组实际配置字和同一个种子。** 两席选到相同角色时，仍各有独立状态。C# 在开局把角色的命中距离填进相应的座位槽，原生只按固定黑白下标读。若一端把同一角色的距离写到错误的座位，会在特定距离上先分歧，哪怕之前几百帧都碰巧一致。 [选角后的配置布局](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L81-L101) · [原生的座位距离下标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L53-L64)


🧩 **开局范围与角色初始化。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
// 通过 Start 执行这一层的动作；顺着实参查输入来自哪里。
bool DuelWorld::Start(const Settings& settings, uint64_t seed)
{
    // 保存本步得到的 frameLimit，下面的计算或调用以它为输入。
    const int32_t frameLimit = settings[3];
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (Valid || settings[0] < 1 || settings[0] > 10000 || settings[1] < 1000 || settings[1] > 100000 ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        settings[2] < 1 || settings[2] > 1000 || (frameLimit != 0 && (frameLimit < 10 || frameLimit > 10000)) ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        settings[4] < 1 || settings[4] >= settings[1] || settings[5] < 1 || settings[5] > 1000 ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        settings[6] < 0 || settings[6] > settings[5] || settings[7] < 0 || settings[7] > settings[5] ||
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        settings[8] != FrameMilliseconds)
```

[原始源码 · DuelWorld.cpp 第 23–30 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L23-L30)

## 🧮 定点数、帧号和顺序怎样让结果可复算


🧩 **开局范围与角色初始化。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return false;
    }
}
// 保存本步得到的 Config，下面的计算或调用以它为输入。
Config = settings;
// 保存本步得到的 InitialSeed，下面的计算或调用以它为输入。
InitialSeed = seed;
// 保存本步得到的 Random，下面的计算或调用以它为输入。
Random = DeterministicRandom(seed);
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (const Seat seat : SeatOrder)
{
    // 保存本步得到的 fighter，下面的计算或调用以它为输入。
    Fighter& fighter = Fighters[seat];
```

[原始源码 · DuelWorld.cpp 第 58–66 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L58-L66)

### 决斗坐标用千分格记账

**定点数**可以理解为把一整格切成固定的小格，用整数数格子。RevGame 用每整格 1000 个原始单位，`140` 表示 0.14 格。判断距离是否刚好落在命中边缘时，两台按同一个整数边界比较。只有显示时才换成 Unity 可用的小数坐标。

| 运算 | 内核统一做法 | 可手算的例子 |
| --- | --- | --- |
| 两个位置相加或求差 | 原始整数先扩成 64 位，再加减，最终结果夹入 32 位有符号范围 | 1700 − 140 = 1560 |
| 两个定点数相乘 | 两个原始值相乘后除去一次刻度，向零截断，再限制范围 | −1235 × 500 ÷ 1000 得 −617 |
| 从整格转定点 | 先扩成宽整数乘 1000，再做范围检查 | 1 格变为原始值 1000 |
| 取绝对值 | 先扩大数值宽度以容纳负边界的相反数 | 最小 32 位整数的绝对值超界时饱和到最大值 |

⚠️ **全部改成整数也要明确宽度、单位和边界。** 一端把 `-617.5` 写成向下取整的 `-618`，另一端向零取整成 `-617`，差一个单位就可能把碰巧在边缘的一招判成另一种结果。越界时还要明确是拒绝还是夹住数值。当前 `FixedPoint` 统一走有界转换，规则配置也在开局验过范围。 [定点实现](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L7-L42) · [位置转成绘制坐标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L442-L446)


🧩 **定点实现。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
// 通过 FromInt 执行这一层的动作；顺着实参查输入来自哪里。
FixedPoint FixedPoint::FromInt(int32_t value)
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return FromWide(static_cast<int64_t>(value) * Scale);
}

// 用同一刻度直接加原始值，再走统一的范围检查。
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
FixedPoint FixedPoint::operator+(FixedPoint other) const
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return FromWide(static_cast<int64_t>(Raw) + other.Raw);
}
```

[原始源码 · FixedPoint.cpp 第 15–24 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L15-L24)

### 用帧数记年龄，用固定席位记顺序

每个逻辑步固定代表 50 毫秒，也就是每秒 20 步。原生的步进入口接收帧号和两席输入，不接收 Unity 这一张画面经过了多少时间。招式从年龄 0 开始，推进时才增长年龄。**第几帧命中、还能硬直几帧、哪一帧可接连招，都属于内核数据。** 玩家这一张图掉帧时，角色显示可以跳过一些中间演出，接下来的整帧仍各推进固定的一步。

两席状态放在固定大小的数组。所有逻辑阶段都按 `SeatOrder = 黑、白` 遍历。固定一套处理顺序防止两台机器因输入到达顺序、容器遍历或线程抢先而算出不同结果。**顺序明确还要有明确的结算段。** 黑先枚举不意味着黑先把白打死。双方命中使用同一个阶段结束后的场面。 [两席数组](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L11-L30) · [执行顺序](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L178-L241)


🧩 **执行顺序。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 按实际逻辑帧判定能否继续，保持顺序和范围。
if (!Valid || Frame == std::numeric_limits<int32_t>::max() || frame != Frame + 1 ||
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    first < 0 || first > (InputMask | NoDamageFrameBit) ||
    // 通过 ValidSeatInput 执行这一层的动作；顺着实参查输入来自哪里。
    !ValidSeatInput(first & InputMask) || !ValidSeatInput(second))
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return false;
}
// 保存本步得到的 Frame，下面的计算或调用以它为输入。
Frame = frame;
// 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
DuelHits hits{};
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (Result == 0)
```

[原始源码 · DuelWorld.cpp 第 180–188 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L180-L188)

## 🚦 一帧从进门到发布，逐段看

| 顺序 | 处理位置 | 该步读取和写入什么 |
| --- | --- | --- |
| 1. 预检 | `Advance` 开头 | 是否初始化、帧号是否为 `Frame + 1`、黑白意图是否合法。先查齐再更新帧号 |
| 2. 两席动作准备 | 按黑白调用 `MoveAndStart` | 用各自上一步的状态处理跳跃、硬直、普攻续段、技能许可、能量、位移 |
| 3. 统一朝向 | 看移动后的两个横坐标 | 已经移动到对手另一侧就依据当帧最后位置定朝向。重合时保留旧朝向 |
| 4. 收集并提交命中 | `ResolveDuelDamage` | 同一份移动后状态算完双方命中。两份齐了才扣血 |
| 5. 连击、加能量、打断 | 两个分开的席位遍历 | 按本帧命中更新状态、记录应施加的硬直、加能量。再对应席位打断和清理动作 |
| 6. 判胜与输出 | `Advance` 末尾与 `Produce` | 决定胜负，生成显示快照和状态指纹，另写本帧两席打出的伤害 |

```mermaid
flowchart TD
    A["验证完整帧与两个座位"] --> B["各席更新跳跃、移动与招式年龄"]
    B --> C["按最终相对位置重算朝向"]
    C --> D["在同一阶段求黑打白与白打黑"]
    D --> E["统一扣血，记连击、能量与硬直"]
    E --> F["判胜并形成快照、当帧命中与指纹"]
```

[步进主流程](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L178-L241) · [先取两席命中再扣血](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L28-L45)


🧩 **步进主流程。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 通过 Advance 执行这一层的动作；顺着实参查输入来自哪里。
bool DuelWorld::Advance(int32_t frame, int32_t first, int32_t second, Snapshot& snapshot)
{
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (!Valid || Frame == std::numeric_limits<int32_t>::max() || frame != Frame + 1 ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        first < 0 || first > (InputMask | NoDamageFrameBit) ||
        // 通过 ValidSeatInput 执行这一层的动作；顺着实参查输入来自哪里。
        !ValidSeatInput(first & InputMask) || !ValidSeatInput(second))
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return false;
    }
    // 保存本步得到的 Frame，下面的计算或调用以它为输入。
    Frame = frame;
```

[原始源码 · DuelWorld.cpp 第 178–186 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L178-L186)

### 第一段先处理重力，再处理当前可做的事

🏃 当前默认规则起跳速度为每步 540 个千分格，重力每步将速度减 68。满足起跳条件时设置速度，再用本步速度增加高度。以地面合法起跳且没有下扎动作的情况为例，第一步是高度 540、下步速度 472。第二步高度 1012、下步速度 404。**当前高度和下一步速度都属于权威状态。** 落地时高度和速度回零。处于受击硬直的角色仍会先算重力，然后减硬直并跳过该步的输入，避免被打就悬停。

🧪 把相同的起跳帧重放两次，再让 Unity 分别以较低和较高的刷新率画。可以看到不同数量的中间姿势，帧 1 的高度和后续落地帧要以 C++ 状态相同为准。画面里的高度小数无法还原核心的垂直速度。 [起跳、积分与硬直](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L97-L116) · [跳跃参数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L6-L8)


🧩 **起跳、积分与硬直。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (ground < fighter.Y || ground < fighter.VerticalSpeed)
{
    // 保存本步得到的 fighter.Y，下面的计算或调用以它为输入。
    fighter.Y = std::max(ground, fighter.Y + fighter.VerticalSpeed);
    // 保存本步得到的 fighter.VerticalSpeed，下面的计算或调用以它为输入。
    fighter.VerticalSpeed = fighter.Y == ground ? ground : fighter.VerticalSpeed - FixedPoint::FromRaw(Config[25]);
}
// 受击仍推进重力，剩余硬直帧的移动与技能意图均不执行。
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (fighter.Stun > 0)
{
    // 更新维护的索引或计数，下一次从新的位置读取。
    --fighter.Stun;
```

[原始源码 · DuelWorld.cpp 第 106–114 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L106-L114)

### 招式年龄决定前摇、命中和可接的下一招

玩家的普攻一直使用输入槽 1。内核在可取消时看到当前是第一段，就把下一段设为 5。看到当前是 5，就可进入 6。**能不能接续由最新的实际动作、动作年龄、已用技能、命中资格和能量一起决定。** 网络只发 1，不允许直接注入 5、6。

- **前摇**是起手到判定命中的那段等待。默认普攻第一段的命中年龄是 3。如果第 11 帧开招（年龄 0），未被打断时第 14 帧才检查命中。
- 💡 **取消窗口**允许一招还在收招时接下一招。普攻的相应续段可在空挥后继续。需要实际命中的技能取消会检查 `Landed`。一轮里已经用过的技能通过 `UsedSkills` 屏蔽重复。能量够不够再在开始动作时检查。
- **前冲和落地**也走帧号。核心计算某年龄已经走过的累计距离，两年龄相减得到这一帧位移。若总距 90、命中年龄 3，用同一公式手算累计位置为 0、23、66、90，三步为 23、43、24，最后正好走 90。实际位移仍受场地边界和受击打断限制。坠枪在命中时先落地再进入伤害计算。

[招式许可](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L75-L95) · [续段与位移实现](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L118-L174) · [累计位移计算](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L13-L19) · [默认招式参数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L8-L16)


🧩 **招式许可。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return fighter.Landed ? options : options & jabSlot;
}
```

[原始源码 · DuelWorld.cpp 第 94–95 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L94-L95)

### 命中看真实位置、当步年龄和朝向

`EvaluateHit` 要求招式已到**恰好该判定的年龄**。横向距离以攻方朝向计算，负数代表对手在背后。非负且未超过角色所用的横向范围，双方的高度差也未超过配置阈值，才取招式伤害。横向和高度的上边界都用包含等号的比较。把这段判断接到动画播到某一帧的回调上，会让命中随渲染或资源状态变化。 [实际命中条件](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L8-L25)

💥 两席的位置都更新后才判命中，两席的命中都记好后才扣血。双方只剩 1 滴血的互击复跑演示了这个顺序为什么影响胜负。 [为什么要等两拳都算完才扣血](#为什么要等两拳都算完才扣血)


🧩 **实际命中条件。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 通过 EvaluateHit 执行这一层的动作；顺着实参查输入来自哪里。
int32_t EvaluateHit(Seat seat, const Fighter& attacker, const Fighter& defender, const Settings& config)
{
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (attacker.Action == 0)
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return 0;
    }
    // 保存本步得到的 offset，下面的计算或调用以它为输入。
    const int offset = AttackOffset(attacker.Action);
    // 将横向差值投到攻击者朝向，负数表示对手在背后。高度使用绝对差，恰好在边界也算命中。
    // 保存本步得到的 distance，下面的计算或调用以它为输入。
    const auto distance = (defender.X - attacker.X) * FixedPoint::FromInt(attacker.Facing);
```

[原始源码 · DuelDamage.cpp 第 9–17 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L9-L17)

## 🎲 随机和隐藏状态也属于战斗事实

**确定性**要求同一起点、同一规则、同一步输入、同样的状态更新顺序，得到完全相同的输出。眼睛看不到的状态也要跟上。比如两个角色都在高度 540，一个正上升，另一个在落下。若还原时漏了垂直速度，两张图看着一样，但下一帧高度和是否命中都会不同。

RevGameCore 用 `SplitMix64` 从种子扩出两个 64 位状态，再用 `xorshift128+` 产生伪随机序列。当前决斗的命中和伤害没有概率分支。加入概率技能时，**什么时候抽第几个数也成了规则**。Unity 的特效随机单独处理。读 `StateWords` 做哈希只读取当前随机状态，不再抽样。恢复时检查随机双字，拒绝会把序列锁在零里的全零状态。 [随机推进与恢复](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DeterministicRandom.cpp#L7-L63) · [世界指纹读取随机状态](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L260-L295)

| 未来一步可能用到的隐藏字段 | 漏了会发生什么 |
| --- | --- |
| `VerticalSpeed` | 同高度的角色可能在相反方向继续移动 |
| `Age` 与 `Landed` | 恢复后命中年龄错过，或把空挥当作允许取消 |
| `Stun`、`UsedSkills`、`ComboHits` | 提前挣脱、一个技能在连段里循环使用，或连段面板出错 |
| 配置、初始种子、两字伪随机状态 | 同一种技能查到不同的范围，或下一次概率结算抽到不同值 |

📦 **完整状态能续跑，显示快照用来画，帧哈希用来快速对账。** 保存或恢复应选择完整的帧边界，包含黑白双方和所有未来会用到的数据。不同帧的哈希本来就可能不同。定位真分歧要核对同帧输入与字段。 [检查点字段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L45-L72) · [完整的对账算法](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%A4%E5%8F%B0%E6%9C%BA%E5%99%A8%E4%B8%8D%E5%90%8C%E6%AD%A5%EF%BC%8C%E5%85%88%E6%9F%A5%E5%93%AA%E4%B8%80%E5%B8%A7#%E4%B8%80%E5%B8%A7%E7%9A%84%E5%93%88%E5%B8%8C%E5%80%BC%E6%98%AF%E6%80%8E%E4%B9%88%E7%AE%97%E5%87%BA%E6%9D%A5%E7%9A%84)


🧩 **检查点字段。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        fighter.Stun, fighter.Landed ? 1 : 0, fighter.UsedSkills, fighter.ComboHits};
    // 按循环定义读取候选的顺序和范围；每项还要过内部条件。
    for (std::size_t i = 0; i < values.size(); ++i)
    {
        // 通过 WriteWord 执行这一层的动作；顺着实参查输入来自哪里。
        WriteWord(data + i * 4, static_cast<uint32_t>(values[i]));
    }
}

// 从固定下标解码一个临时角色。调用方验证合法性之后才替换当前世界。
// 通过 ReadFighter 执行这一层的动作；顺着实参查输入来自哪里。
Fighter ReadFighter(const uint8_t* data)
```

[原始源码 · DuelCheckpoint.cpp 第 51–59 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L51-L59)

## 🛠 自己写同款内核，从哪一层开始

1. **一个无引擎、可多开的世界。** 先只有两席、固定整数坐标、帧 0 和 `Advance`。用完整的黑白输入推进，版本、空帧、坏序号的行为先写清。两个实例从同一起点跑相同的帧，逐帧比坐标。
2. **一个按阶段结算的战斗。** 接入起跳、动作年龄、能量和命中。每加一种规则先决定它读哪一个阶段、写在哪一个阶段。例如先齐算双方命中，再改任何一方血条。
3. 🧪 **一套可恢复的字段格式。** 给开局和每步结果做固定顺序的字节编码。穷举边界用例，再加检查点。对比连续跑到 100 帧和在 40 处恢复后跑到 100 帧的结果。
4. **一条宿主调用和显示路径。** 把引擎依赖留外面，固定跨语言宽度，完整帧执行后交只读值。先离线对接，再让本地人机、LAN 或服务端成为不同的输入来源。
5. ✅ **为每个新规则留对账证据。** 加定时器、飞行物或碰撞时，要一起设计固定顺序、谁分配身份、同一帧谁先落地、哪些隐藏字段影响将来，以及回放如何续跑。当前 RevGame 决斗只验证仓库里的规则，架构扩展以独立测试证明。


🧩 **世界指纹读取随机状态。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    hash = Fnv1aWord(hash, static_cast<uint32_t>(fighter.ComboHits));
    // 保存本步得到的 seat]，下面的计算或调用以它为输入。
    snapshot[19 + seat] = ActionOptions(fighter);
    // 保存本步得到的 seat]，下面的计算或调用以它为输入。
    snapshot[21 + seat] = fighter.ComboHits;
    // 保存本步得到的 seat]，下面的计算或调用以它为输入。
    snapshot[23 + seat] = fighter.Stun;
}
// 随机状态的高低字按固定顺序混入。读取状态不抽样，避免对账改变战斗结果。
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (const uint64_t word : Random.StateWords())
{
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    hash = Fnv1aDoubleWord(hash, word);
}
```

[原始源码 · DuelWorld.cpp 第 284–293 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L284-L293)

## 改一招时同时去哪里看

| 想改的东西 | 查哪段 | 最小保底检查 |
| --- | --- | --- |
| 命中年龄、距离、耗能、硬直或可接槽 | 规则 JSON、生成器、两端生成配置 | 走目标和边界位置，含命中、空挥、同时打中、受击打断 |
| 角色间不同的范围 | 两席的配置写入和原生座位索引 | 换边、同角色、默认角色都核对，测试不要只写黑方 |
| 加一种影响未来的状态 | `Fighter` 更新、哈希、检查点编码与校验 | 正常连续运行、从任意有效帧恢复、拒绝错误版本 |
| 改计算顺序或协议布局 | 同帧阶段、原生包、录像版本、制品 | 两个真实内核实例逐帧比，旧内容按版本边界处理 |

🔎 项目的原生测试有定点负边界、双角色距离与派生招、同帧伤害、检查点和不限时对局。托管检查还通过 C# 真实调用库跑普攻三段、两种技能顺序、空挥和电脑操作。要重跑可以沿构建说明在独立输出路径编译。运行检查时保留实际使用的库版本，不能用上一次编好的库去证明刚改的 C++。 [原生检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L455-L511) · [托管入口](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L9-L20) · [构建说明](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/README.md#L14-L21) · [从空工程开始的实操](https://github.com/Yokino337088/RevGame/wiki/%E4%BB%8E%E9%9B%B6%E5%AE%9E%E7%8E%B0%E4%B8%80%E5%9C%BARevGame%E5%B8%A7%E5%90%8C%E6%AD%A5%E5%86%B3%E6%96%97)

[上一篇｜CSharp 怎样把命令交给 RevGameCore](https://github.com/Yokino337088/RevGame/wiki/CSharp%E6%80%8E%E6%A0%B7%E6%8A%8A%E5%91%BD%E4%BB%A4%E4%BA%A4%E7%BB%99RevGameCore) · [回《帧同步》](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜预测错了怎么回滚](https://github.com/Yokino337088/RevGame/wiki/%E9%A2%84%E6%B5%8B%E9%94%99%E4%BA%86%E6%80%8E%E4%B9%88%E5%9B%9E%E6%BB%9A)

🧩 **托管入口。** 对同一目标核对是否命中、生命差值和该次回执。

```csharp
    // 通过 CheckJournalOverflow 执行这一层的动作；顺着实参查输入来自哪里。
    CheckJournalOverflow();
    // 通过 CheckComboBranches 执行这一层的动作；顺着实参查输入来自哪里。
    CheckComboBranches();
    // 通过 CheckComputerCombo 执行这一层的动作；顺着实参查输入来自哪里。
    CheckComputerCombo();
    // 通过 CheckLocalCadence 执行这一层的动作；顺着实参查输入来自哪里。
    CheckLocalCadence();
    // 通过 CheckLocalFrameAllocations 执行这一层的动作；顺着实参查输入来自哪里。
    CheckLocalFrameAllocations();
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    Console.WriteLine("DUEL_PREDICTION_PASS lateJump, rollback, anchorHash, bufferedAttack, duplicate, catchUp, staleAnchor, reconnect, journalOverflow, blackAndWhite, computerCombo");
}
```

[原始源码 · Program.cs 第 14–20 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L14-L20)
