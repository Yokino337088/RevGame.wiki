🎮 **两个人同时挥拳，双方都只剩一滴血。如果先扣白方的血，再问白方还能不能打，先遍历的黑方就白赚一场。** RevGameCore 先让两席走完这一帧的动作，再把两份命中都算出来，最后统一扣血和判胜。这个顺序和输入一样，都是规则。

[上一篇｜CSharp 怎样把命令交给 RevGameCore](https://github.com/Yokino337088/RevGame/wiki/CSharp%E6%80%8E%E6%A0%B7%E6%8A%8A%E5%91%BD%E4%BB%A4%E4%BA%A4%E7%BB%99RevGameCore) · [第 5 篇，共 8 篇](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜预测错了怎么回滚](https://github.com/Yokino337088/RevGame/wiki/%E9%A2%84%E6%B5%8B%E9%94%99%E4%BA%86%E6%80%8E%E4%B9%88%E5%9B%9E%E6%BB%9A)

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

## 📋 帧 0 确定起跑线

宿主开局时交给内核一组已经排好的配置字和同局种子（伪随机序列的起点）。内核的 `Start` 先验证范围和对应关系，例如场地边界、出生位置、固定步长、跳跃速度和招式的命中与取消窗口。规则规定取消至少要等到命中年龄之后，避免一个招式都没到应判定的时刻就被下一招覆盖。

**所有检查通过后才开始改实例。** 初始场地中心是 0，黑方从负坐标朝右，白方从正坐标朝左。生成配置的默认出生偏移为 1700 个千分格，初始生命为 300 点，横向移动每步为 140 个千分格。当前规则时间上限为 0，表示普通对局以击倒判胜。已有逻辑也支持配置非零上限的测试。 [开局范围与角色初始化](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L22-L73) · [规则数值](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L1-L16) · [时间上限语义](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L68-L75)

📌 **相同源码只是一个前提，同一帧还需要同阵容、同一组实际配置字和同一个种子。** 两席选到相同角色时，仍各有独立状态。C# 在开局把角色的命中距离填进相应的座位槽，原生只按固定黑白下标读。若一端把同一角色的距离写到错误的座位，会在特定距离上先分歧，哪怕之前几百帧都碰巧一致。 [选角后的配置布局](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L81-L101) · [原生的座位距离下标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L53-L64)

## 🧮 定点数、帧号和顺序怎样让结果可复算

### 决斗坐标用千分格记账

**定点数**可以理解为把一整格切成固定的小格，用整数数格子。RevGame 用每整格 1000 个原始单位，`140` 表示 0.14 格。判断距离是否刚好落在命中边缘时，两台按同一个整数边界比较。只有显示时才换成 Unity 可用的小数坐标。

| 运算 | 内核统一做法 | 可手算的例子 |
| --- | --- | --- |
| 两个位置相加或求差 | 原始整数先扩成 64 位，再加减，最终结果夹入 32 位有符号范围 | 1700 − 140 = 1560 |
| 两个定点数相乘 | 两个原始值相乘后除去一次刻度，向零截断，再限制范围 | −1235 × 500 ÷ 1000 得 −617 |
| 从整格转定点 | 先扩成宽整数乘 1000，再做范围检查 | 1 格变为原始值 1000 |
| 取绝对值 | 先扩大数值宽度以容纳负边界的相反数 | 最小 32 位整数的绝对值超界时饱和到最大值 |

⚠️ **全部改成整数也要明确宽度、单位和边界。** 一端把 `-617.5` 写成向下取整的 `-618`，另一端向零取整成 `-617`，差一个单位就可能把碰巧在边缘的一招判成另一种结果。越界时还要明确是拒绝还是夹住数值。当前 `FixedPoint` 统一走有界转换，规则配置也在开局验过范围。 [定点实现](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L7-L42) · [位置转成绘制坐标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L442-L446)

### 用帧数记年龄，用固定席位记顺序

每个逻辑步固定代表 50 毫秒，也就是每秒 20 步。原生的步进入口接收帧号和两席输入，不接收 Unity 这一张画面经过了多少时间。招式从年龄 0 开始，推进时才增长年龄。**第几帧命中、还能硬直几帧、哪一帧可接连招，都属于内核数据。** 玩家这一张图掉帧时，角色显示可以跳过一些中间演出，接下来的整帧仍各推进固定的一步。

两席状态放在固定大小的数组。所有逻辑阶段都按 `SeatOrder = 黑、白` 遍历。固定一套处理顺序防止两台机器因输入到达顺序、容器遍历或线程抢先而算出不同结果。**顺序明确还要有明确的结算段。** 黑先枚举不意味着黑先把白打死。双方命中使用同一个阶段结束后的场面。 [两席数组](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelTypes.h#L11-L30) · [执行顺序](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L178-L241)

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

### 第一段先处理重力，再处理当前可做的事

🏃 当前默认规则起跳速度为每步 540 个千分格，重力每步将速度减 68。满足起跳条件时设置速度，再用本步速度增加高度。以地面合法起跳且没有下扎动作的情况为例，第一步是高度 540、下步速度 472。第二步高度 1012、下步速度 404。**当前高度和下一步速度都属于权威状态。** 落地时高度和速度回零。处于受击硬直的角色仍会先算重力，然后减硬直并跳过该步的输入，避免被打就悬停。

🧪 把相同的起跳帧重放两次，再让 Unity 分别以较低和较高的刷新率画。可以看到不同数量的中间姿势，帧 1 的高度和后续落地帧要以 C++ 状态相同为准。画面里的高度小数无法还原核心的垂直速度。 [起跳、积分与硬直](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L97-L116) · [跳跃参数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L6-L8)

### 招式年龄决定前摇、命中和可接的下一招

玩家的普攻一直使用输入槽 1。内核在可取消时看到当前是第一段，就把下一段设为 5。看到当前是 5，就可进入 6。**能不能接续由最新的实际动作、动作年龄、已用技能、命中资格和能量一起决定。** 网络只发 1，不允许直接注入 5、6。

- **前摇**是起手到判定命中的那段等待。默认普攻第一段的命中年龄是 3。如果第 11 帧开招（年龄 0），未被打断时第 14 帧才检查命中。
- 💡 **取消窗口**允许一招还在收招时接下一招。普攻的相应续段可在空挥后继续。需要实际命中的技能取消会检查 `Landed`。一轮里已经用过的技能通过 `UsedSkills` 屏蔽重复。能量够不够再在开始动作时检查。
- **前冲和落地**也走帧号。核心计算某年龄已经走过的累计距离，两年龄相减得到这一帧位移。若总距 90、命中年龄 3，用同一公式手算累计位置为 0、23、66、90，三步为 23、43、24，最后正好走 90。实际位移仍受场地边界和受击打断限制。坠枪在命中时先落地再进入伤害计算。

[招式许可](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L75-L95) · [续段与位移实现](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L118-L174) · [累计位移计算](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L13-L19) · [默认招式参数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L8-L16)

### 命中看真实位置、当步年龄和朝向

`EvaluateHit` 要求招式已到**恰好该判定的年龄**。横向距离以攻方朝向计算，负数代表对手在背后。非负且未超过角色所用的横向范围，双方的高度差也未超过配置阈值，才取招式伤害。横向和高度的上边界都用包含等号的比较。把这段判断接到动画播到某一帧的回调上，会让命中随渲染或资源状态变化。 [实际命中条件](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L8-L25)

💥 设两席都只有 1 点生命，这一步都满足命中条件。第一趟循环只得到「黑打白 9，白打黑 9」两个结果。第二趟将双方生命夹到 0。之后才统一做硬直和判胜，结果为平局。如果改成计算一方后立即扣血、清招，就把遍历优先级偷塞进了互击规则。这个例子用的是手算生命值，源代码的收集与提交顺序可直接核对。 [双方统一扣血](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L28-L45) · [终局判断](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L203-L241)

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

## 🛠 自己写同款内核，从哪一层开始

1. **一个无引擎、可多开的世界。** 先只有两席、固定整数坐标、帧 0 和 `Advance`。用完整的黑白输入推进，版本、空帧、坏序号的行为先写清。两个实例从同一起点跑相同的帧，逐帧比坐标。
2. **一个按阶段结算的战斗。** 接入起跳、动作年龄、能量和命中。每加一种规则先决定它读哪一个阶段、写在哪一个阶段。例如先齐算双方命中，再改任何一方血条。
3. 🧪 **一套可恢复的字段格式。** 给开局和每步结果做固定顺序的字节编码。穷举边界用例，再加检查点。对比连续跑到 100 帧和在 40 处恢复后跑到 100 帧的结果。
4. **一条宿主调用和显示路径。** 把引擎依赖留外面，固定跨语言宽度，完整帧执行后交只读值。先离线对接，再让本地人机、LAN 或服务端成为不同的输入来源。
5. ✅ **为每个新规则留对账证据。** 加定时器、飞行物或碰撞时，要一起设计固定顺序、谁分配身份、同一帧谁先落地、哪些隐藏字段影响将来，以及回放如何续跑。当前 RevGame 决斗只验证仓库里的规则，架构扩展以独立测试证明。

## 改一招时同时去哪里看

| 想改的东西 | 查哪段 | 最小保底检查 |
| --- | --- | --- |
| 命中年龄、距离、耗能、硬直或可接槽 | 规则 JSON、生成器、两端生成配置 | 走目标和边界位置，含命中、空挥、同时打中、受击打断 |
| 角色间不同的范围 | 两席的配置写入和原生座位索引 | 换边、同角色、默认角色都核对，测试不要只写黑方 |
| 加一种影响未来的状态 | `Fighter` 更新、哈希、检查点编码与校验 | 正常连续运行、从任意有效帧恢复、拒绝错误版本 |
| 改计算顺序或协议布局 | 同帧阶段、原生包、录像版本、制品 | 两个真实内核实例逐帧比，旧内容按版本边界处理 |

🔎 项目的原生测试有定点负边界、双角色距离与派生招、同帧伤害、检查点和不限时对局。托管检查还通过 C# 真实调用库跑普攻三段、两种技能顺序、空挥和电脑操作。要重跑可以沿构建说明在独立输出路径编译。运行检查时保留实际使用的库版本，不能用上一次编好的库去证明刚改的 C++。 [原生检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L455-L511) · [托管入口](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L9-L20) · [构建说明](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/README.md#L14-L21) · [从空工程开始的实操](https://github.com/Yokino337088/RevGame/wiki/%E4%BB%8E%E9%9B%B6%E5%AE%9E%E7%8E%B0%E4%B8%80%E5%9C%BARevGame%E5%B8%A7%E5%90%8C%E6%AD%A5%E5%86%B3%E6%96%97)

[上一篇｜CSharp 怎样把命令交给 RevGameCore](https://github.com/Yokino337088/RevGame/wiki/CSharp%E6%80%8E%E6%A0%B7%E6%8A%8A%E5%91%BD%E4%BB%A4%E4%BA%A4%E7%BB%99RevGameCore) · [回《帧同步》](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜预测错了怎么回滚](https://github.com/Yokino337088/RevGame/wiki/%E9%A2%84%E6%B5%8B%E9%94%99%E4%BA%86%E6%80%8E%E4%B9%88%E5%9B%9E%E6%BB%9A)
