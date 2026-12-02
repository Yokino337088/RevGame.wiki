🎮 **从空文件夹写出第一条逻辑帧，再亲手让两份客户端在第 111 帧算出同一次右跳。** 可以先写一份 C++17 小内核，再接上真实的 RevGame 封帧器和战斗内核，跑一场有晚到输入的决斗。两份练习都给了完整代码，标为源码节选的段落可以点回 RevGame 的公开版本 `e0441363`。

RevGame 里有围棋，也有从棋局发起的**实时双人决斗**。这次从一个简单现象入手。白方站着，黑方的右跳错过了第 110 帧，到第 111 帧才离地。跟着练习，可以亲自验证两席怎样拿到同一个开局、为什么一边先 Ready 也要等、晚到的按键怎样进入下一帧。

[回《攻坚》](https://github.com/Yokino337088/RevGame/wiki/%E6%94%BB%E5%9D%9A) · [回《帧同步》专题](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [帧同步总论](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5%E6%80%BB%E8%AE%BA)

| 想做什么 | 从这里读 |
| --- | --- |
| 想亲手复现第 111 帧右跳 | [从同一个第 0 帧跑到同帧哈希验收](#用第-111-帧右跳跑一场-revgame-决斗) |
| 想让本机先跳，再跟上权威结果 | [第 111 帧的预测回滚练习](#104-用第-111-帧右跳练习预测回滚) |
| 想接回断线的一段，或从存档续跑 | [从第 99 帧补帧和续跑录像](#124-从第-99-帧补帧和续跑录像) |
| 刚听说帧同步，想先亲手做一份 | [01 到 05 · 打地基和离线练习](#01-先把一局游戏想明白) |
| 已经写了离线战斗，想接 Unity 和联机 | [06 到 09 · 跨语言接口、开局、封帧和画面](#06-让-c-和-c-说同一种话) |
| 已经联机，想处理延迟、不同步和掉线 | [10 到 13 · 预测、对账、补帧和验收](#10-本机可以先画一步预测错了就重算) |
| 想照着清单从空工程实现 | [14 · 从零实现路线](#14-总结从零实现一套帧同步) |

🧭 第一次遇到「逻辑帧」和「表现帧」，可以先用两张快照手算一次屏幕位置，再回来编译小练习。 [逻辑帧和表现帧怎么分开跑](https://github.com/Yokino337088/RevGame/wiki/%E9%80%BB%E8%BE%91%E5%B8%A7%E5%92%8C%E8%A1%A8%E7%8E%B0%E5%B8%A7%E6%80%8E%E4%B9%88%E5%88%86%E5%BC%80%E8%B7%91)


🔍 **本页容易漏掉的边界。** 搭建时每增加一层就核对它的输入和回执。先让离线内核稳定，再接整帧和恢复，最后接显示。

## 01 先把一局游戏想明白

假设两个人坐在不同房间，各有一张一模一样的棋盘。裁判喊「第 1 步，黑走一格，白原地」时，两人各自摆一下。第 2 步又收到同样的指令，继续摆。两张棋盘之所以能对得上，是因为**开局一致、规则一致、每一步的输入一致、执行顺序一致**。和录下每次摆完的照片比，记下「这一格怎么走」能让另一台机器把过程重演出来。游戏里的**帧同步（每台机器用同一串完整、按顺序的指令，各自算出一局战斗）**就是这个想法。后面会真正用程序把两张棋盘分别算出来。

⏱️ 先把三种容易混在一起的进度掰开。**逻辑帧（战斗规则向前算一次）**有固定编号。RevGame 决斗每一步代表 50 毫秒的战斗时间，所以理想节拍是一秒算 20 步。**表现帧（画面实际刷新一次）**由本机决定，一台机器一秒可以画 60 张，另一台可能画 30 张。有些画面只是把上一张状态和下一张状态之间的中间位置画出来。**输入序号（这条连接发出的第几份输入）**给网络收件用。玩家的第 7 次提交可能落在第 121 逻辑帧，也可能进第 122 帧。三套数字都能增加，把其中任意两个当成同一个计数器，网络一抖就会把操作塞错地方。 [决斗固定步长配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json)

🙋 再认识两个人。**权威（给这一局排好正式步骤、决定这一步用哪些输入的一方）**就像裁判。联网由服务器的 Battle 房间承担，局域网由黑席宿主承担，本地人机由本机承担。**客户端（玩家手里这份游戏）**收到裁判发来的正式步骤，自己再算一遍。双方第 121 帧的输入已经由权威定稿，就统一按第 121 帧结算。你在网络卡顿时提前按了跳跃，本机画面可以先动一下，但「第 121 帧有没有跳成功」得看正式步骤。这一区分会在做回滚时救命。

想成一条做事顺序。**收按钮 → 排进某个完整逻辑帧 → 交给规则内核结算 → 得到新状态 → 让 Unity 按自己的节拍画出来。** 玩家点一下攻击，是入口发生了一次操作。对手血量减少，是规则计算产生了一次结果。攻击火花，是画面根据结果播放的一段效果。把这三件事写进同一个按钮回调，两台机器一旦收到消息快慢不同，就很难说清谁的扣血算数。我们接下来沿这条顺序给各层安排自己的工作。

```mermaid
flowchart LR
    Input["本机按键"] --> Authority["权威把两席输入封成第 N 帧"]
    Authority --> Judge["权威 C++ 世界执行第 N 帧"]
    Judge --> History["成功后记进历史"]
    History --> Replica["客户端 C++ 重演第 N 帧"]
    Replica --> Draw["Unity 读快照来画"]
```

📝 第一个纸上练习可以用两张纸做。分别写上黑方位置、白方位置和双方血量。由一人读「第 1 帧，双方前进」「第 2 帧，双方攻击」。两张纸独立算完每一步再对照。故意少念第 1 帧，然后直接念第 2 帧，看看两张纸会发生什么。这个小事故解释了后面为什么要坚持「**等到缺的那帧，再继续算**」。


🧩 **C# 按目标选库名。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 此行区分适用的编译路径。
#if UNITY_WEBGL && !UNITY_EDITOR
        // 保存本步得到的 Library，下面的计算或调用以它为输入。
        private const string Library = "__Internal";
// 此行区分适用的编译路径。
#else
        // 桌面、Android 与服务端使用各自平台安装的动态库。
        // 保存本步得到的 Library，下面的计算或调用以它为输入。
        private const string Library = "RevGameCore";
// 此行区分适用的编译路径。
#endif
        // 每席占六位：两位方向、三位招式、一位跳跃。
        // 保存本步得到的 InputBits，下面的计算或调用以它为输入。
        public const int InputBits = 6;
```

[原始源码 · DuelCorePipe.cs 第 74–81 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L74-L81)

## 02 动手前先写一份开局约定

📋 先把「同一场」写成一份**开局契约（双方事先约好且必须一致的一组数据）**。这里的「同一场」有具体内容。两端都得知道本局叫什么，谁是黑谁是白，黑白各选了谁，从第几帧开始，使用哪个版本的规则，每一步代表多长时间，还有**随机种子（伪随机数序列的起点）**。轮到某招随机时，两份内核应该沿相同顺序抽同一串数字。种子一样也要用同一种随机数实现，并在相同的时机取数，否则第二次抽数很快就不一样了。

先把一帧的入参和出参写在纸上。**入参**是「这一帧的编号、黑席输入、白席输入」。没有新按钮照样要写上这一席的正式取值，方向是继续、归零还是承接尚未过期的意图由权威安排。**出参**是「执行到的帧号、位置、血量、能量、动作、胜负等，以及这一帧发生的命中」。**快照（某个逻辑帧结算完的一份状态副本）**让画面有东西可读。某次按键已经收到手，和整帧已经执行完，是两张不同的收据。我们到第 06 节会看到 RevGame 分别拿到了这两张。

| 要固定的东西 | 忘了会怎样 |
| --- | --- |
| 对局标识、座位顺序和双方角色 | 一个人以为手里是黑席，另一个把这串按键当白席，第一步就对不上 |
| 协议版本和规则配置 | 同一招在一边消耗 10 点能量，另一边消耗 11 点，晚一点才看见分歧 |
| 步长和初始状态 | 一边走二十步、一边走六十步，角色用同一速度却走出不同距离 |
| 随机种子、随机算法和抽取顺序 | 第一帧看似一样，触发概率事件才发现历史已经分岔 |
| 只吃连续的双席完整帧 | 第 10 帧没到就算第 11 帧，后到的内容没有合法的执行位置 |

**确定性（同样的起点和同样的输入，每次都算出同样的结果）**可以拆成几个普通的编码纪律。规则别直接读系统时间或 Unity 每张图间隔多久。用于攻击顺序的集合必须有稳定的遍历次序。两人同帧互打时先读双方条件、统一改血，别让先遍历的人占规则便宜。位置和速度的表示、溢出处理、舍入方向都要定好。将这个约定写成两份独立实例的测试，用每一个逻辑帧核对一次，会比偶尔用肉眼看一段录像牢靠。


🧩 **开局配置和种子。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (_handle.IsInvalid || GameCore_Write(_handle, start, start.Length) != 1)
    {
        // 负责本层持有的对象生命周期，结束后调用方要切换到新实例。
        _handle.Dispose();
        // 报告本次具体错误，这条路径不继续走。
        throw new InvalidOperationException("原生决斗配置校验失败。");
    }
    // 保存本步得到的 Snapshot，下面的计算或调用以它为输入。
    Snapshot = new DuelSnapshot { FirstX = -DuelConfig.SpawnOffset, SecondX = DuelConfig.SpawnOffset,
        // 保存本步得到的 FirstHealth，下面的计算或调用以它为输入。
        FirstHealth = DuelConfig.Health, SecondHealth = DuelConfig.Health, FirstFacing = 1, SecondFacing = -1,
        // 保存本步得到的 FirstOptions，下面的计算或调用以它为输入。
        FirstOptions = 15, SecondOptions = 15 };
}
```

[原始源码 · DuelCorePipe.cs 第 168–176 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L168-L176)

## 03 为什么战斗内核单独建一个 C++ 项目

RevGameCore 是一个**能单独编译、独立创建实例的战斗规则工程**。想象你在写一段「第十八帧枪刺到没有」的测试。一种做法是打开编辑器、进一局、手动等到正确时机按键、看角色掉没掉血。另一种做法是创建一个世界（这份对局所有规则状态的容器），喂给它十八条完整帧，直接核对第十八条输出。独立工程让第二种做法变成正常工作流，刚改完一行命中规则就能用同一组输入重跑。报错时，你可以把局面缩成两个角色和几帧输入来排除音效、动画和场景加载的影响。

🧱 **项目把规则一处维护，把引擎接线留给 C#。** Unity 负责按键、网络接线、显示和资源生命周期。服务器也能通过 C# 复用同一套开局配置、封帧和 C++ 规则。预测再开一个独立原生实例就有了一张试算用的棋盘。回放工具也能喂旧输入拿快照。这样一次改动有没有传错黑白席、同帧互击有没有坏掉，可以在把代码接回场景前先发现。项目的 CMake（告诉编译器该把哪些文件编成什么产物的项目描述）直接列出源文件，并单独注册离线测试程序。

**RevGame 源码节选（片段）** · [CMakeLists.txt 第 1～11 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/CMakeLists.txt#L1-L11)

```cmake
cmake_minimum_required(VERSION 3.20)
project(RevGameCore LANGUAGES CXX)
add_library(RevGameCore SHARED
    Source/GameCoreExport.cpp
    Source/DuelWorld.cpp
    Source/DuelCheckpoint.cpp
    Source/DuelDamage.cpp
    Source/FixedPoint.cpp
    Source/DeterministicRandom.cpp)
target_compile_features(RevGameCore PRIVATE cxx_std_17)
target_include_directories(RevGameCore PRIVATE Include)
```

上面每个文件都有能说清的活。`GameCoreExport.cpp` 处理外面能调用哪些函数和字节怎样进出。`DuelWorld.cpp` 负责走一步。`DuelDamage.cpp` 负责命中和扣血。`DuelCheckpoint.cpp` 负责保存可续算的状态。定点数和确定性随机数有自己的文件。把代码编成 Windows x64 的动态库（运行时可以加载的一组有名字的函数）只是其中一种交付方式。Android 用匹配设备架构的原生库。WebGL（这里指在浏览器里跑的 Unity 版本）的调用名称使用 `__Internal`，内核要进相应的 Web 原生链接流程。三端看到的游戏规则应来自同一份工程，每个目标的编译、插件加载、跨语言接口依然要分别核对。 [C# 按目标选库名](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L70-L87)

也要记住代价。C# 调 C++ 需要一份精确的字节约定、清楚的句柄所有权，以及各平台的打包验收。原生日志和 C# 异常也要能串起来看。**确定性来自计算规则和验收方法。** 如果你的客户端和服务端都能运行同一份纯 C# 规则，开始时完全可以把它做成独立的 C# 库，沿用这里的世界、步进、回放和对账设计。RevGame 这条路线值得借的是**先把规则变成能独自运行和验收的东西**，再根据工程的复用和交付条件选择语言。

服务端复用这份 C# 战斗骨架的方式也很具体。项目文件把 Unity 目录下的 `Pvp/Duel/*.cs` 加入服务端编译。两端能用同一份 `DuelAuthority`（封帧器）、`DuelInputMailbox`（输入邮箱）和 `DuelCorePipe`（原生桥）。服务端把它们接到房间身份和定时器上，客户端把它们接到输入、协议和画面上。看文件分工时，先找一份代码在哪里被编译，再找是谁创建它、谁给它喂下一步、谁负责销毁。

**RevGame 源码节选（片段）** · [Entity.csproj 第 16～19 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Entity/Entity.csproj#L16-L19)

```xml
    <!-- Battle 与 Unity 使用同一份纯围棋规则。 -->
    <Compile Include="../../../../RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Core/*.cs" Link="GoCore/%(Filename)%(Extension)" />
    <Compile Include="../../../../RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/*.cs" Link="Duel/%(Filename)%(Extension)" />
    <None Include="../../../../RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/x86_64/RevGameCore.dll" Link="RevGameCore.dll" CopyToOutputDirectory="PreserveNewest" Condition="'$(OS)' == 'Windows_NT'" />
```


🧩 **C# 按目标选库名。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
        // 保存本步得到的 Library，下面的计算或调用以它为输入。
        private const string Library = "__Internal";
// 此行区分适用的编译路径。
#else
        // 桌面、Android 与服务端使用各自平台安装的动态库。
        // 保存本步得到的 Library，下面的计算或调用以它为输入。
        private const string Library = "RevGameCore";
// 此行区分适用的编译路径。
#endif
        // 每席占六位：两位方向、三位招式、一位跳跃。
        // 保存本步得到的 InputBits，下面的计算或调用以它为输入。
        public const int InputBits = 6;
        // 截取一席的输入，防止把另一席的方向和招式读进来。
        // 保存本步得到的 InputMask，下面的计算或调用以它为输入。
        public const int InputMask = (1 << InputBits) - 1;
```

[原始源码 · DuelCorePipe.cs 第 75–83 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L75-L83)

## 04 从空文件夹做出第一条逻辑帧

🧪 先只做水平移动和同帧互击。两席各有坐标和血量，都从 30 点血开始。一个刻度代表一个千分格，黑席从 −400 出发，白席从 400 出发。第一帧都朝中间走一步。第二帧同时走一步并攻击，距离 400 就能打中，双方各掉 10。第三帧没有活动。**这份教学练习只依赖 C++17，在独立文件夹里就能复现。** 等它稳定后，再接真实规则、网络和动画。

把下面整段保存为 `main.cpp`。`Frame` 在这里是一张「三列的工作单」，用两个独立的 `World` 实例来模拟两台机器。`Apply` 返回布尔值（真表示这张单被执行，假表示被拒绝）。开头特意先投递一条第 2 帧，测试第 1 帧缺失时世界会停住。

<!-- tutorial:mini-duel-source -->
```cpp
#include <algorithm>
#include <cstdlib>
#include <iostream>

// 一名棋手当前的逻辑状态。位置单位是千分格。
struct Fighter
{
    int x;
    int hp;
};

// 一席的输入。方向只能是 -1、0 或 1。
struct Input
{
    int direction;
    bool attack;
};

// 一张完整的双席指令单，编号从 1 开始。
struct Frame
{
    int number;
    Input black;
    Input white;
};

// 一场独立的演练用决斗。所有状态跟着这个实例走。
struct World
{
    int frame = 0;
    Fighter black{-400, 30};
    Fighter white{400, 30};

    // 检查整帧、移动、收集命中、统一扣血，再提交帧号。
    bool Apply(const Frame& row)
    {
        if (row.number <= 0 || row.number - 1 != frame || row.black.direction < -1 || row.black.direction > 1 ||
            row.white.direction < -1 || row.white.direction > 1)
        {
            return false;
        }

        black.x = std::clamp(black.x + row.black.direction * 100, -1000, 1000);
        white.x = std::clamp(white.x + row.white.direction * 100, -1000, 1000);
        const bool inRange = std::abs(black.x - white.x) <= 400;
        const int damageToWhite = row.black.attack && inRange && black.hp > 0 ? 10 : 0;
        const int damageToBlack = row.white.attack && inRange && white.hp > 0 ? 10 : 0;
        white.hp = std::max(0, white.hp - damageToWhite);
        black.hp = std::max(0, black.hp - damageToBlack);
        frame = row.number;
        return true;
    }
};

// 两份实例吃同一份输入，在每一步核对全部教学状态。
int main()
{
    World a;
    World b;
    if (a.Apply({2, {0, false}, {0, false}}) || a.frame != 0)
    {
        return 1;
    }

    const Frame rows[] = {
        {1, {1, false}, {-1, false}},
        {2, {1, true}, {-1, true}},
        {3, {0, false}, {0, false}},
    };
    for (const Frame& row : rows)
    {
        if (!a.Apply(row) || !b.Apply(row) || a.frame != b.frame ||
            a.black.x != b.black.x || a.white.x != b.white.x ||
            a.black.hp != b.black.hp || a.white.hp != b.white.hp)
        {
            return 2;
        }
        std::cout << a.frame << ' ' << a.black.x << ' ' << a.white.x << ' '
                  << a.black.hp << ' ' << a.white.hp << '\n';
    }
}
```

同一目录新建 `CMakeLists.txt`，告诉工具我们要生成一个可从终端运行的程序。Windows 段的 `/utf-8` 参数让编译器按 UTF-8 读带中文注释的源文件。

<!-- tutorial:mini-duel-cmake -->
```cmake
cmake_minimum_required(VERSION 3.20)
project(MiniDuel LANGUAGES CXX)
add_executable(MiniDuel main.cpp)
target_compile_features(MiniDuel PRIVATE cxx_std_17)
if(MSVC)
    target_compile_options(MiniDuel PRIVATE /utf-8)
endif()
```

在有 CMake 和 Visual Studio 2022 C++ 工具链的 Windows 终端里进入这个文件夹，依次运行下面三行。第一行生成编译工程，第二行编译，第三行运行。文件夹里的 `build` 是这份练习的输出目录。

```powershell
cmake -S . -B build -G "Visual Studio 17 2022" -A x64
cmake --build build --config Release
.\build\Release\MiniDuel.exe
```

输出五列分别是帧号、黑坐标、白坐标、黑血量、白血量。第二行两席同时掉 10，第三行静止。能把这三行逐行用纸算出来，这一步就懂了。

```text
1 -300 300 30 30
2 -200 200 20 20
3 -200 200 20 20
```

可以加两次故障练习。第一，把第 2 帧改成只给 `b` 的白席传「停下且不攻击」，看比较在哪里失败。目标是抓到**第一条不同的打印记录**。第二，把双方初始血量改成 10。用现在的「先收集再扣血」，第 2 帧双方同时归零。如果改成「黑先伤害白，白存活才攻击」，你会算出黑席还剩 10。没有引擎、没有网络，这也会出错，原因就是规则提交顺序。把这一条写成回归用例（以后改代码仍然要重跑的检查），组件加多了仍能抓同一类错。


🧩 **C# 按目标选库名。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    public sealed class DuelCorePipe : IDisposable
    {
        // WebGL 静态链接同一 C ABI。编辑器即使切到 WebGL 目标也仍加载桌面库。
// 此行区分适用的编译路径。
#if UNITY_WEBGL && !UNITY_EDITOR
        // 保存本步得到的 Library，下面的计算或调用以它为输入。
        private const string Library = "__Internal";
// 此行区分适用的编译路径。
#else
        // 桌面、Android 与服务端使用各自平台安装的动态库。
        // 保存本步得到的 Library，下面的计算或调用以它为输入。
        private const string Library = "RevGameCore";
// 此行区分适用的编译路径。
#endif
```

[原始源码 · DuelCorePipe.cs 第 71–79 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L71-L79)

### 用第 111 帧右跳跑一场 RevGame 决斗

🧪 刚才用两份小棋盘练会了「一条整帧，两边各算一次」。现在开一个新目录，**用真实 RevGame 内核，让三份独立的世界从第 0 帧一路算到第 111 帧**。一份权威负责决定这一步用什么输入，黑白两份客户端副本各自拉取历史、自己重算。你写的是开局、封帧时序和客户端重演的接线，招式和物理直接跑 RevGameCore。 [前一篇开局复跑](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%80%E5%B1%80%E5%86%B3%E6%96%97%E6%80%8E%E4%B9%88%E5%BC%80%E5%A7%8B) · [第 111 帧右跳的收包记录](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7#%E6%99%9A%E5%88%B0%E7%9A%84%E8%B7%B3%E8%B7%83%E6%80%8E%E6%A0%B7%E8%BF%9B%E5%85%A5%E7%AC%AC-111-%E5%B8%A7)

记住这场戏的三个数字就够了。**第 0 帧是同一起点。第 1 帧两个人都没动，但战斗已经走了一步。第 111 帧黑方才离地。** 白方全程没按键，很适合在旁边监督两台机器有没有算劈叉。


🧩 **双 Ready 设置首帧时间。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 按实际逻辑帧判定能否继续，保持顺序和范围。
if (!DuelCorePipe.ValidInput(request.input) || request.inputFrame < 1 ||
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    (!_networked && request.inputFrame > Frame + 1))
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return new DuelReply { error = "决斗输入帧不在接收窗口。" };
}
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (_networked)
{
    // 通过 Stage 执行这一层的动作；顺着实参查输入来自哪里。
    _networkInputs[seat].Stage(request.inputFrame, request.input, Frame);
}
```

[原始源码 · DuelFrames.cs 第 245–253 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L245-L253)

#### 先准备两份文件

💻 准备 **Windows x64 和 .NET 8 SDK**。用 RevGame 提交 `e0441363` 里的 C# 和随仓库提交的 `RevGameCore.dll`，两者都取同一版。复跑在一台电脑上创建三个原生实例，直接向权威交准备消息和输入。测试时钟决定消息何时到达，每次运行都能重复同一个顺序。 [下载 .NET 8 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) [固定的 RevGame 源码与 Windows x64 内核](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/x86_64/RevGameCore.dll) · [项目已有的跨语言检查工程](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/DuelPredictionChecks.csproj#L7-L12)

<details>
<summary>手上还没有同版源码时怎样获取</summary>

装好 Git 后，在 PowerShell 粘贴下面一段。它把练习用的 C# 和 x64 插件取到临时目录的一个新文件夹，最后进入这个源码根目录。有同版源码的读者可以从下一段开始。

<!-- tutorial:duel111-fetch -->
```powershell
$revGameSource = Join-Path $env:TEMP ('RevGameDuelSource-' + [guid]::NewGuid().ToString('N'))
git init $revGameSource
git -C $revGameSource remote add origin https://github.com/Yokino337088/RevGame.git
git -C $revGameSource config remote.origin.promisor true
git -C $revGameSource config remote.origin.partialclonefilter blob:none
$assets = 'RevGame_Client/UnityProject/RevGame.Unity/Assets'
git -C $revGameSource sparse-checkout set "$assets/GameScripts/Pvp/Duel" "$assets/GameScripts/Pvp/Core" "$assets/Plugins/RevGameCore/x86_64"
git -C $revGameSource fetch --depth=1 --filter=blob:none origin e04413638d9bd3fdec5d203e1bc4d30945446c8a
git -C $revGameSource checkout --detach FETCH_HEAD
Set-Location -LiteralPath $revGameSource
```

</details>

在 **RevGame 源码根目录** 的 PowerShell 中执行下一段。`git rev-parse HEAD` 的开头应是 `e0441363`。命令会打印新建的练习目录，接下来的两个文件保存在那里。后面运行继续用这个 PowerShell 窗口，这样 `$revGameSource` 还指向源码。

<!-- tutorial:duel111-directory -->
```powershell
git rev-parse HEAD
$revGameSource = (Get-Location).Path
$duel111Exercise = Join-Path $env:TEMP ('RevGameDuel111-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $duel111Exercise | Out-Null
Set-Location -LiteralPath $duel111Exercise
Get-Location
```

新建 `Duel111.csproj`，粘贴下面整段。`.csproj` 告诉 .NET 编译哪些 C# 文件，也会把 C++ 的 DLL（运行时加载的库）复制到可执行程序旁边。

<!-- tutorial:duel111-project -->
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <PlatformTarget>x64</PlatformTarget>
    <UnityAssets>$(RevGameRoot)/RevGame_Client/UnityProject/RevGame.Unity/Assets</UnityAssets>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="$(UnityAssets)/GameScripts/Pvp/Core/*.cs" />
    <Compile Include="$(UnityAssets)/GameScripts/Pvp/Duel/*.cs" />
    <None Include="$(UnityAssets)/Plugins/RevGameCore/x86_64/RevGameCore.dll"
          Link="RevGameCore.dll" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

再新建 `Program.cs`。**把下面四段 C# 按顺序接进同一个文件。** 第一段负责开局，第二段负责 Ready 和空帧，第三段让右跳迟到，最后一段定义发请求、重演和验收用到的方法。前三段会用到最后一段定义的方法，贴齐以后再运行。


🧩 **项目已有的跨语言检查工程。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```xml
    <!-- 保存本步得到的 Include，下面的计算或调用以它为输入。 -->
    <None Include="$(GameAssets)/Plugins/RevGameCore/x86_64/RevGameCore.dll" Link="RevGameCore.dll" CopyToOutputDirectory="PreserveNewest" Condition="'$(OS)' == 'Windows_NT'" />
  <!-- 这项是构建参数或编译输入，决定实际产物包含什么。 -->
  </ItemGroup>
<!-- 这项是构建参数或编译输入，决定实际产物包含什么。 -->
</Project>
```

[原始源码 · DuelPredictionChecks.csproj 第 10–12 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/DuelPredictionChecks.csproj#L10-L12)

#### 第一步 三份内核开出同一个第 0 帧

先把两个选角页可见、两边锁角、场景加载进度送给权威。300 毫秒时黑方报 100%，白方还在 65%，阶段仍是 `Loading`。500 毫秒白方也报 100%，才收到 `Released`（可以激活场景）和最终阵容，Ready 值仍是 0。黑绯焰、白鸦鸦，站哪边由座位决定。 [权威准备阶段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPreparation.cs#L85-L161)

两份副本都用权威公布的 `id` 和黑白角色构造 `DuelCorePipe`。**同一个局号派生同一个随机种子，同一阵容取同一份规则配置**。最后对照三份检查点（能让内核接着算的完整状态）的全部 432 字节。刚创建的 C# 显示快照里 `Hash=0` 是初始字段值，开局一致靠这里的原生检查点来验。 [开局配置和种子](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L142-L188) · [导出内核检查点](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L225-L240) · [从选角到两端的第 0 帧](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%80%E5%B1%80%E5%86%B3%E6%96%97%E6%80%8E%E4%B9%88%E5%BC%80%E5%A7%8B#%E4%B8%89%E4%BB%BD%E7%AC%AC-0-%E5%B8%A7%E6%80%8E%E6%A0%B7%E9%AA%8C%E6%88%90%E4%B8%80%E6%A0%B7)

<!-- tutorial:duel111-opening -->
```csharp
using System;
using RevGame.Pvp.Duel;

// 与系列前几篇复跑共用局号，内核从这里派生随机种子。
const string duelId = "wiki-triage-late-input";

// 权威约定黑席编号为 1，白席编号为 2。
const int blackSeat = 1;
const int whiteSeat = 2;

// 用测试时钟安排第二次 Ready，单位是毫秒。
const long bothReadyAt = 700;
bool badReplay = args.Length == 1 && args[0] == "--bad-replay";

// 三份原生世界相互独立，离开程序时各自释放句柄。
using var authority = new DuelAuthority(duelId, networked: true);
Send(authority, blackSeat, DuelAuthority.PrepVisible, 10);
Send(authority, whiteSeat, DuelAuthority.PrepVisible, 40);
Send(authority, blackSeat, DuelAuthority.PrepLock, 80, value: (int)DuelRole.Ember);
Send(authority, whiteSeat, DuelAuthority.PrepLock, 100, value: (int)DuelRole.Yaya);
Send(authority, whiteSeat, DuelAuthority.PrepLoad, 240, value: 65);
DuelReply loading = Send(authority, blackSeat, DuelAuthority.PrepLoad, 300, value: 100);
Check(loading.preparation?.phase == DuelPrepPhase.Loading && loading.readyMask == 0,
    "黑方先到 100% 时还在加载阶段");

DuelReply release = Send(authority, whiteSeat, DuelAuthority.PrepLoad, 500, value: 100);
DuelPrepState roster = release.preparation ?? throw new InvalidOperationException("权威未返回开局阵容");
Check(roster.phase == DuelPrepPhase.Released && release.readyMask == 0, "双 100% 只放行场景");

// 各副本用权威公布的局号、黑白角色和同版配置开局，再比较完整内核状态。
using var black = new DuelCorePipe(release.id, roster.black, roster.white);
using var white = new DuelCorePipe(release.id, roster.black, roster.white);
byte[] start = authority.SaveCheckpoint();
Check(authority.Frame == 0 && black.Snapshot.Frame == 0 && white.Snapshot.Frame == 0, "三份状态都从第 0 帧开始");
Check(start.Length == 432 && start.AsSpan().SequenceEqual(black.SaveCheckpoint()) &&
    start.AsSpan().SequenceEqual(white.SaveCheckpoint()), "三份第 0 帧检查点要逐字节相同");
Console.WriteLine($"F0 bytes={start.Length} X={black.Snapshot.FirstX}/{black.Snapshot.SecondX} " +
    $"HP={black.Snapshot.FirstHealth}/{black.Snapshot.SecondHealth}");
```


🧩 **权威准备阶段。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
else if (operation == DuelAuthority.PrepLoad && _state.phase == DuelPrepPhase.Loading &&
    // 通过 Progress 执行这一层的动作；顺着实参查输入来自哪里。
    value <= 100 && value > _state.Progress(side))
{
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (side == 1)
    {
        // 保存本步得到的 _state.blackLoad，下面的计算或调用以它为输入。
        _state.blackLoad = value;
    }
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    else
```

[原始源码 · DuelPreparation.cs 第 148–155 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPreparation.cs#L148-L155)

#### 第二步 等双 Ready 到点封第 1 帧

550 毫秒黑方 Ready，权威在 650 毫秒仍只看到黑方到场。700 毫秒白方 Ready，`readyMask` 变成 3（黑方占 1、白方占 2）。联机权威把首次封帧（确定两席输入、算完再写入历史）的时刻定为 `700 + 50 = 750` 毫秒。749 毫秒去催也没用，裁判的表还差一格。 [双 Ready 设置首帧时间](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L235-L257) · [到点取两席输入并固定步进](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L302-L321)

第 1 帧的回复是 `afterFrame=0`、`frames=[0]`，意思是「第 0 帧后有一条正式记录，黑白两席输入都是 0」。**列表的 0 是一条空输入整帧，可以推进逻辑。** 所以两人脚都没挪，能量照样各涨到 1。接着每隔 50 毫秒拉一条，直到第 110 帧。 [计算成功后写入历史](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L363) · [按游标返回历史](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L267-L289)

<!-- tutorial:duel111-ready -->
```csharp
// 单席到场后先试着推进。第二席到场后再试一次还没到点的时刻。
DuelReply oneReady = Send(authority, blackSeat, DuelAuthority.Ready, 550);
authority.AdvanceNetwork(650);
Check(oneReady.readyMask == 1 && authority.Frame == 0, "单席 Ready 时停在第 0 帧");

DuelReply bothReady = Send(authority, whiteSeat, DuelAuthority.Ready, bothReadyAt);
long firstAt = bothReadyAt + DuelConfig.FrameMs;
authority.AdvanceNetwork(firstAt - 1);
Check(bothReady.readyMask == 3 && authority.Frame == 0, "双 Ready 后也要等到首帧时间");
Console.WriteLine($"READY t=650 mask={oneReady.readyMask} F0 | t=749 mask={bothReady.readyMask} F0");

authority.AdvanceNetwork(firstAt);
DuelReply first = PullAndCheck(authority, black, white, firstAt);
Check(black.Snapshot.Frame == 1 && first.afterFrame == 0 &&
    first.frames.Length == 1 && first.frames[0] == 0, "第 1 帧有一条整帧记录，两席输入都为 0");
Check(black.Snapshot.Hash == 1413719097, "第 1 帧哈希应与教程基线一致");
Console.WriteLine($"F1 t={firstAt} frames=[{first.frames[0]}] y={black.Snapshot.FirstY} " +
    $"energy={black.Snapshot.FirstEnergy}/{black.Snapshot.SecondEnergy} hash={black.Snapshot.Hash}");

// 每次权威走一个固定步，两个副本只重算它刚确认的整帧。
for (int frame = 2; frame <= 110; frame++)
{
    long now = bothReadyAt + frame * DuelConfig.FrameMs;
    authority.AdvanceNetwork(now);
    DuelReply idle = PullAndCheck(authority, black, white, now);
    Check(idle.frames.Length == 1 && idle.frames[0] == 0, $"第 {frame} 帧应为两席空输入");
}

Check(authority.Frame == 110 && black.Snapshot.FirstY == 0, "第 110 帧封完时黑方还站在地上");
long frame110At = bothReadyAt + 110 * DuelConfig.FrameMs;
Console.WriteLine($"F110 t={frame110At} frames=[0] y={black.Snapshot.FirstY} hash={black.Snapshot.Hash}");
```


🧩 **双 Ready 设置首帧时间。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (_networked && _readyMask == 3 && _nextSeal == 0)
    {
        // 把这次席位输入封为正式帧，之后按封好的内容复算。
        _nextSeal = now + DuelConfig.FrameMs;
    }
}
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
else if (request.operation == Input && _readyMask == 3 && Snapshot.Result == 0)
{
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (!DuelCorePipe.ValidInput(request.input) || request.inputFrame < 1 ||
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        (!_networked && request.inputFrame > Frame + 1))
```

[原始源码 · DuelFrames.cs 第 238–246 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L238-L246)

#### 第三步 把右跳送迟十毫秒

第 110 帧在 6200 毫秒封好，第 111 帧要等到 6250 毫秒。现在把黑席的右跳送到中间的 **6210 毫秒**。方向 2 向右，跳跃位是 32，按位合起来是 `34`。这条上行的序号是 1，由权威决定它用在哪个逻辑帧。第 110 帧已进历史，有些客户端可能早就算完了。**6210 毫秒时只暂存，回执还在 `110/0`。6250 毫秒真正封进去，回执才变成 `111/1`。** `frames=[]` 表示现在无新历史，副本原地等就行。 [输入先进入本席邮箱](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L243-L257) · [按封帧后的状态返回回执](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L267-L289) · [第 111 帧右跳的收包记录](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7#%E6%99%9A%E5%88%B0%E7%9A%84%E8%B7%B3%E8%B7%83%E6%80%8E%E6%A0%B7%E8%BF%9B%E5%85%A5%E7%AC%AC-111-%E5%B8%A7)

<!-- tutorial:duel111-arrival -->
```csharp
// 方向 2 表示右，跳跃位为 32。输入序号 1 只用来认领这条上行。
int rightJump = 2 | DuelCorePipe.Jump;
long arrivedAt = frame110At + 10;
DuelReply staged = Send(authority, blackSeat, DuelAuthority.Input, arrivedAt,
    after: black.Snapshot.Frame, sequence: 1, value: rightJump);
Check(authority.Frame == 110 && staged.frames.Length == 0 &&
    staged.inputAckFrame == 110 && staged.inputAckSequence == 0, "右跳刚到，只进邮箱，回执还停在旧帧");
Console.WriteLine($"ARRIVE t={arrivedAt} seq=1 value={rightJump} frames=[] " +
    $"ack={staged.inputAckFrame}/{staged.inputAckSequence}");

// 下一次封帧才让跳跃穿过 C# 和 C++ 边界。可选故障只改白方手里的副本输入。
long frame111At = frame110At + DuelConfig.FrameMs;
authority.AdvanceNetwork(frame111At);
DuelReply final = PullAndCheck(authority, black, white, frame111At, badReplay);
Check(black.Snapshot.Frame == 111 && final.frames.Length == 1 && final.frames[0] == 34 &&
    final.inputAckFrame == 111 && final.inputAckSequence == 1, "第 111 帧确认黑席序号 1 的右跳");
Check(black.Snapshot.FirstY == 540 && black.Snapshot.Hash == 2038915718, "第 111 帧高度及哈希应与教程基线一致");
Console.WriteLine($"F111 t={frame111At} frames=[{final.frames[0]}] " +
    $"ack={final.inputAckFrame}/{final.inputAckSequence} y={black.Snapshot.FirstY} hash={black.Snapshot.Hash}");
Console.WriteLine("PASS: authority, black and white matched on F1..F111");
```


🧩 **按封帧后的状态返回回执。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 保存本步得到的 count，下面的计算或调用以它为输入。
int count = Math.Min(MaxBatch, Frame - request.afterFrame);
// 保存本步得到的 frames，下面的计算或调用以它为输入。
int[] frames = count == 0 ? Array.Empty<int>() : new int[count];
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (int i = 0; i < count; i++)
{
    // 保存本步得到的 frames[i]，下面的计算或调用以它为输入。
    frames[i] = _frames[request.afterFrame + i].Packed;
}
// 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
int matched = Math.Min(_hashAccepted[0], _hashAccepted[1]);
// 终局 Read 会低频重询。即使共同确认的首个回包丢了，也能拿回相同上界。
// 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
int announce = request.hashFrame > 0 || request.operation == Read || matched > _hashAnnounced[seat] ? matched : 0;
```

[原始源码 · DuelFrames.cs 第 268–276 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L268-L276)

#### 第四步 各拉各的历史 到同一帧才对账

🔎 这段是你自己写的客户端接收逻辑。用副本的 `Snapshot.Frame` 请求 `afterFrame`，意思是「我算到这里了，请给我后面的整帧」。检查局号和游标后，用 `afterFrame + i + 1` 还原帧号，逐条 `Append` 给 C++。正式客户端遇到重叠回复会跳过已经算过的记录，本练习每步同步拉取，要求回复刚好从本端游标开始。 [RevGame 的连续消费入口](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L610-L654) · [写整帧、读回同号快照](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223) · [第 111 帧的 C# 与 C++ 字节实跑](https://github.com/Yokino337088/RevGame/wiki/CSharp%E6%80%8E%E6%A0%B7%E6%8A%8A%E5%91%BD%E4%BB%A4%E4%BA%A4%E7%BB%99RevGameCore)

每算完一帧，先让**权威、黑端副本、白端副本都报同一个帧号**，再比三份 `Snapshot.Hash`。原生哈希（把一帧的状态按固定顺序算成的指纹）还纳入了垂直速度、硬直和随机状态等画面看不全的内容。这里直接在终端取三份结果逐帧核对。正式联机通常每 40 帧上报一次哈希，进行中的 `DuelReply.finalHash` 为 0，到终局才随回复给出终局值。第 111 帧的验收要读实际的 `Snapshot.Hash`。 [内核生成同帧哈希](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L260-L296) · [线上采样间隔](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L43-L48) · [权威回执中的终局字段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L278-L289) · [实际联机的同帧对账](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%A4%E5%8F%B0%E6%9C%BA%E5%99%A8%E4%B8%8D%E5%90%8C%E6%AD%A5%EF%BC%8C%E5%85%88%E6%9F%A5%E5%93%AA%E4%B8%80%E5%B8%A7)

<!-- tutorial:duel111-replay -->
```csharp
// 模拟一条到达权威的请求。after 是本端已算的帧，sequence 是该席输入序号。
static DuelReply Send(DuelAuthority authority, int seat, int operation, long now, int after = 0,
    int sequence = 0, int value = 0)
{
    var request = new DuelRequest
    {
        operation = operation,
        fingerprint = DuelAuthority.NetworkFingerprint,
        afterFrame = after,
        inputFrame = sequence,
        input = value
    };
    DuelReply reply = authority.Exchange(seat, request, now);
    Check(reply.error.Length == 0, reply.error);
    return reply;
}

// 两席分别用自己的连续帧号取历史。确认三份帧号一致，再比较原生哈希。
static DuelReply PullAndCheck(DuelAuthority authority, DuelCorePipe black, DuelCorePipe white, long now,
    bool badReplay = false)
{
    DuelReply blackHistory = Send(authority, 1, DuelAuthority.Read, now, after: black.Snapshot.Frame);
    DuelReply whiteHistory = Send(authority, 2, DuelAuthority.Read, now, after: white.Snapshot.Frame);
    Replay(black, blackHistory);
    Replay(white, whiteHistory, badReplay);

    DuelSnapshot expected = authority.Snapshot;
    Check(black.Snapshot.Frame == expected.Frame && white.Snapshot.Frame == expected.Frame, "还有副本没追到同一帧");
    Check(black.Snapshot.Hash == expected.Hash && white.Snapshot.Hash == expected.Hash,
        $"F{expected.Frame} hash mismatch: authority={expected.Hash} black={black.Snapshot.Hash} white={white.Snapshot.Hash}");
    return blackHistory;
}

// 只接本局从当前游标起的连续历史。每条整帧交给 C++ 计算，空列表就保持原位。
static void Replay(DuelCorePipe replica, DuelReply reply, bool omitJump = false)
{
    Check(reply.id == replica.DuelId && reply.afterFrame == replica.Snapshot.Frame, "局号或历史游标对不上");
    for (int i = 0; i < reply.frames.Length; i++)
    {
        int packed = reply.frames[i];
        if (omitJump)
        {
            // 故障试验清掉黑席跳跃位，保留右移。只影响这份副本的局部变量。
            packed &= ~DuelCorePipe.Jump;
        }
        replica.Append(reply.afterFrame + i + 1, packed);
    }
}

// 验收条件不满足就停止，给终端返回失败，让改坏的练习无法打印 PASS。
static void Check(bool condition, string reason)
{
    if (!condition)
    {
        throw new InvalidOperationException(reason);
    }
}
```


🧩 **RevGame 的连续消费入口。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
        // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
        (DuelSnapshot.Result != reply.result || DuelSnapshot.Hash != reply.finalHash))
    {
        // 保存本步得到的 DuelError，下面的计算或调用以它为输入。
        DuelError = "决斗同帧指纹不一致。";
    }
}
// 通过 catch 执行这一层的动作；顺着实参查输入来自哪里。
catch (Exception error)
{
    // 保存本步得到的 DuelError，下面的计算或调用以它为输入。
    DuelError = error.Message;
}
```

[原始源码 · PvpService.Duel.cs 第 629–637 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L629-L637)

#### 跑一遍正确的 再故意算错一次

✅ 保存两个文件后，在练习目录里运行。

<!-- tutorial:duel111-run -->
```powershell
dotnet run --project Duel111.csproj -c Release "-p:RevGameRoot=$revGameSource"
```

这是用固定版本里的 **Windows x64 DLL 和真实的 `DuelAuthority`** 跑出的输出。这里的时刻都是练习传入的值，等待和迟到都可以按原样重演。`y` 是黑方高度，单位是千分格。`ack` 的两列是「确认到的逻辑帧／黑席处理到的输入序号」。

<!-- tutorial:duel111-output -->
```text
F0 bytes=432 X=-1700/1700 HP=300/300
READY t=650 mask=1 F0 | t=749 mask=3 F0
F1 t=750 frames=[0] y=0 energy=1/1 hash=1413719097
F110 t=6200 frames=[0] y=0 hash=1844864042
ARRIVE t=6210 seq=1 value=34 frames=[] ack=110/0
F111 t=6250 frames=[34] ack=111/1 y=540 hash=2038915718
PASS: authority, black and white matched on F1..F111
```

验收看三件事。**第 0 帧三份检查点逐字节相同，第 1 和第 110 帧都是 `[0]`，第 111 帧才收到了 `[34]`。** 程序在第 1 到第 111 帧逐帧核对三份哈希。第 111 帧黑方高度是 **540 千分格**，哈希是 **`2038915718`**。跳早一帧、晚一帧，或者有人漏算跳跃，检查都会失败。

🧪 再加一个故障开关跑同一局。白端重演第 111 帧时漏掉黑席命令 `34` 的跳跃标记，只剩向右移动的 `2`。原来的权威历史仍是 `[34]`。

<!-- tutorial:duel111-fault -->
```powershell
dotnet run --project Duel111.csproj -c Release "-p:RevGameRoot=$revGameSource" -- --bad-replay
```

这次应看到以下报错，程序以失败退出。前 110 帧都通过，到第 111 帧白方副本才报出不同的哈希。它和裁判都翻到了第 111 页，只有它把「跳」看漏了。去掉参数复跑，就能恢复正常输出。

<!-- tutorial:duel111-fault-output -->
```text
F111 hash mismatch: authority=2038915718 black=2038915718 white=1544764731
```

下一步让黑端在空帧回包以前就跳起来，等正式结果到了再重演。 [接着做预测回滚练习](#104-用第-111-帧右跳练习预测回滚)


🧩 **RevGame 的连续消费入口。** 对同一目标核对是否命中、生命差值和该次回执。

```csharp
// 按实际逻辑帧判定能否继续，保持顺序和范围。
if ((packed & DuelCorePipe.NoDamageFrame) != 0 && (Mode != PvpConnectionMode.Local || !IsComputerGame))
{
    // 报告本次具体错误，这条路径不继续走。
    throw new InvalidOperationException("联机决斗收到本地测试帧。");
}
// 保存本步得到的 before，下面的计算或调用以它为输入。
DuelSnapshot before = _duelPipe.Snapshot;
// 通过 Append 执行这一层的动作；顺着实参查输入来自哪里。
_duelPipe.Append(frame, packed);
// 保存本步得到的 _duelLastPacked，下面的计算或调用以它为输入。
_duelLastPacked = packed;
// 通过 Record 执行这一层的动作；顺着实参查输入来自哪里。
DuelDisplay.Record(_duelPipe.Snapshot);
// 保存本步得到的 DuelPreviousSnapshot，下面的计算或调用以它为输入。
DuelPreviousSnapshot = before;
```

[原始源码 · PvpService.Duel.cs 第 644–652 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L644-L652)

## 05 把练习升级成 RevGame 的真实规则

先看坐标。**定点数（先约好小数刻度，再用整数保存它）**让 1.25 格可以存成 1250 千分格。加减直接对整数做。两数相乘时，刻度跟着乘了两次，要除掉一次。RevGame 用更宽的 64 位类型计算中间值，再截回规定范围。两个整数已经超过 32 位范围才转成 64 位，之前丢掉的位数找不回来，所以扩宽放在乘法前。

**RevGame 源码节选（片段）** · [FixedPoint.cpp 第 7～18 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L7-L18)

```cpp
    // 先限制在 int32 的闭区间再窄化，防止越界转换在不同编译器上得出不同结果。
    FixedPoint FixedPoint::FromWide(int64_t value)
    {
        return FromRaw(static_cast<int32_t>(
            std::clamp<int64_t>(value, std::numeric_limits<int32_t>::min(), std::numeric_limits<int32_t>::max())));
    }

    // 整格转千分格。先扩宽再乘，避免中间值溢出。
    FixedPoint FixedPoint::FromInt(int32_t value)
    {
        return FromWide(static_cast<int64_t>(value) * Scale);
    }
```

**RevGame 源码节选（片段）** · [FixedPoint.cpp 第 32～36 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L32-L36)

```cpp
    // 两个千分格相乘带了两次刻度，除去一次后才能作为普通定点坐标使用。
    FixedPoint FixedPoint::operator*(FixedPoint other) const
    {
        return FromWide(static_cast<int64_t>(Raw) * other.Raw / Scale);
    }
```

如果用纸算，0.25 格乘 0.40 得 0.10 格。按千分格，计算 `250 × 400 ÷ 1000 = 100`，意思完全一样。分不尽时也要遵守同一个截断规则。写反向移动或撞边界的测试时，最好同时喂正数和负数。只测从左向右走，会错过取整和取绝对值的边界。画面把 100 再转成 0.10 用于 Unity 定位。规则继续保存整数值。

⚙️ 第二点是配置。**协议（双方约定每个编号、字节和单位是什么意思）**覆盖「动作几号、判定时第几个数字是什么」「规则格式是哪一版」。RevGame 的 JSON 规则表（给人编辑的一份文本配置）生成 C++ 和 C# 共用的配置定义。C# 开局根据黑白席的角色拼成同样的 72 项整数，交给原生校验。地图边界、出生距离、招式阶段、能量、跳跃量统一从这份资料来。改表时同时更新生成内容，两个端一起换版本，再回放同一段内容验证。 [规则表](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json) · [规则生成脚本](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/GenerateDuelConfig.py)

⚔️ 第三点是动作随帧走。**起手（按下招式后开始做准备动作）、有效帧（招式真能判到对方的时刻）、后摇（打完后收招、还不能马上任选动作的一小段时间）、硬直（吃到攻击后一段时间不能照常行动）**都要在规则里有数值。Unity 播动作时知道处在哪一段，可按进度画。两边逻辑只会以动作编号、动作年龄（这招已经过去多少个逻辑帧）、双方位置和条件做决定。RevGame 还记录已经用过的技能、连招命中数、是否命中和空中速度，这些字段会影响未来某一帧能不能接出下一招。

🎲 **伪随机（给相同的起点就会产生相同数字序列）**也要有明确的所有者。RevGame 每场的开局种子会扩成两个 64 位整数，原生随机器每抽一次就推进这两个值。你将来加一项随机伤害时，只有规则算到相同的步骤才抽同一次。把同一个随机源交给画面抽粒子颜色，会让画面多刷几次的那端先把数字抽走。读随机状态、保存检查点和算哈希时只复制值。这份公开版本里，决斗世界初始化并保存随机状态。当前判伤可沿 `ResolveDuelDamage` 直接查，它按确定的招式条件计算。

**RevGame 源码节选（片段）** · [DeterministicRandom.cpp 第 18～32 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DeterministicRandom.cpp#L18-L32)

```cpp
    // 两次调用依次推进同一个局部种子，生成完整的双字初始状态。
    DeterministicRandom::DeterministicRandom(uint64_t seed) : State0(SplitMix64(seed)), State1(SplitMix64(seed))
    {
    }

    // 用旧双字计算新状态与输出。移位和加法都在无符号类型内执行。
    uint64_t DeterministicRandom::NextUInt64()
    {
        uint64_t first = State0;
        const uint64_t second = State1;
        State0 = second;
        first ^= first << 23;
        State1 = first ^ (first >> 17) ^ second ^ (second >> 26);
        return State1 + second;
    }
```

**RevGame 源码节选** · [DuelWorld.cpp 第 177～242 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L177-L242)

```cpp
    // 先验整帧再推进世界。胜负确定后，继续接收连续帧但冻结战斗状态。
    bool DuelWorld::Advance(int32_t frame, int32_t first, int32_t second, Snapshot& snapshot)
    {
        if (!Valid || Frame == std::numeric_limits<int32_t>::max() || frame != Frame + 1 ||
            first < 0 || first > (InputMask | NoDamageFrameBit) ||
            !ValidSeatInput(first & InputMask) || !ValidSeatInput(second))
        {
            return false;
        }
        Frame = frame;
        DuelHits hits{};
        if (Result == 0)
        {
            const std::array<int32_t, SeatOrder.size()> inputs{first, second};
            for (const Seat seat : SeatOrder)
            {
                MoveAndStart(Fighters[seat], inputs[seat]);
            }
            // 两席都先完成移动，再重算朝向。交叉换边时按同一帧最终位置处理，避免先遍历的座位抢判。
            Fighter& black = Fighters[Black];
            Fighter& white = Fighters[White];
            if (!(black.X == white.X))
            {
                black.Facing = black.X < white.X ? 1 : -1;
                white.Facing = -black.Facing;
            }
            // 命中模块先收集双方伤害再统一扣血，之后统一加能量和判胜。
            const bool noDamage = (first & NoDamageFrameBit) != 0;
            hits = ResolveDuelDamage(Fighters, Config, noDamage);
            std::array<int32_t, SeatOrder.size()> stun{};
            for (const Seat seat : SeatOrder)
            {
                Fighter& fighter = Fighters[seat];
                if (hits[seat] != 0)
                {
                    fighter.Landed = true;
                    ++fighter.ComboHits;
                    stun[Opponent(seat)] = Config[ChainOffset(fighter.Action) + 1];
                }
                fighter.Energy = std::min(Config[5], fighter.Energy + Config[6] + (hits[seat] ? Config[7] : 0));
            }
            // 双方命中都已取值后才打断动作，同帧对打不会因遍历顺序丢失一个命中。
            for (const Seat seat : SeatOrder)
            {
                if (!noDamage && stun[seat] > 0)
                {
                    Fighter& fighter = Fighters[seat];
                    fighter.Stun = std::max(fighter.Stun, stun[seat]);
                    fighter.Action = 0;
                    fighter.Age = 0;
                    fighter.Landed = false;
                    fighter.UsedSkills = 0;
                    fighter.ComboHits = 0;
                }
            }
            if (black.Hp == 0 || white.Hp == 0 || ReachedTimeLimit(Config, Frame))
            {
                Result = black.Hp == white.Hp ? 3 : black.Hp > white.Hp ? 1 : 2;
            }
        }
        Produce(snapshot);
        // 命中是这一帧的离散输出。检查点恢复的基线不重新发出旧命中。
        snapshot[14] = hits[Black];
        snapshot[15] = hits[White];
        return true;
    }
```

读这段时先盯住 `Frame + 1` 和先后顺序。前面的检查通过了才改帧号。两席都移动完才重算朝向，再集中处理命中。后面还会加能量、施加受击硬直、按血量或时限判输赢，最终写快照。轮到黑席先遍历和黑席有优先权，是完全不同的两件事。比如双方同一帧擦身换边，决定面朝哪边要看这一步走完的最终位置。

**RevGame 源码节选** · [DuelDamage.cpp 第 28～46 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L28-L46)

```cpp
    // 接收双方都已完成位移的状态，先计算双方命中，再统一扣血。
    DuelHits ResolveDuelDamage(DuelFighters& fighters, const Settings& config, bool noDamage)
    {
        DuelHits hits{};
        for (const Seat seat : SeatOrder)
        {
            hits[seat] = EvaluateHit(seat, fighters[seat], fighters[Opponent(seat)], config);
        }
        // 先收集再提交，黑方先遍历不会使同帧被击倒的白方失去已经命中的攻击。
        if (!noDamage)
        {
            for (const Seat seat : SeatOrder)
            {
                Fighter& target = fighters[seat];
                target.Hp = std::max(0, target.Hp - hits[Opponent(seat)]);
            }
        }
        return hits;
    }
```

⚔️ 看命中函数的两个循环。第一个循环只算两边各打出多少伤害。第二个循环才把对手伤害从自己血量扣掉。同帧对打时，后遍历的那席还是拿本帧扣血前的资格。`noDamage` 是本地测试权威使用的免伤标记，开启时伤害数字仍可作为这一帧的输出，血量会保留。已经结算胜负后，核心还能吃合法连续编号，战斗状态保持冻结。**帧号照着单子走，规则状态按胜负条件走。** 这也为回放核对后续记录留了清楚的行为。


🧩 **DuelDamage.cpp 第 28～46 行。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
// 通过 ResolveDuelDamage 执行这一层的动作；顺着实参查输入来自哪里。
DuelHits ResolveDuelDamage(DuelFighters& fighters, const Settings& config, bool noDamage)
{
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    DuelHits hits{};
    // 按循环定义读取候选的顺序和范围；每项还要过内部条件。
    for (const Seat seat : SeatOrder)
    {
        // 保存本步得到的 hits[seat]，下面的计算或调用以它为输入。
        hits[seat] = EvaluateHit(seat, fighters[seat], fighters[Opponent(seat)], config);
    }
    // 先收集再提交，黑方先遍历不会使同帧被击倒的白方失去已经命中的攻击。
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (!noDamage)
```

[原始源码 · DuelDamage.cpp 第 29–37 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L29-L37)

## 06 让 C# 和 C++ 说同一种话

🔌 现在把独立世界交给 Unity 用。两门语言各自懂对象和数组，直接看对方内存却很容易会错意。位置字段用了多少字节？这个数组归谁释放？C++ 编译器会不会给结构体偷偷留几个对齐用的空字节？RevGame 用 **C ABI（约定跨语言函数叫什么、参数怎么传、值怎么返回的接口规则）**解决调用问题，用定长字节包解决数据排版。C# 用 **P/Invoke（从 C# 调用原生库中某个函数的方式）**进来。两边都只认句柄、字节和长度。 [Microsoft 原生互操作文档](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices)

**RevGame 源码节选** · [GameCoreExport.h 第 14～38 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/GameCoreExport.h#L14-L38)

```c
#ifdef __cplusplus
extern "C" {
#endif

// 每局一个不透明句柄。宿主线程独占；托管数组只借用到函数返回。
GAME_CORE_API void* GameCore_Create(void);
// 只接受本库创建的句柄。销毁后调用方不能再读写该实例。
GAME_CORE_API void GameCore_Destroy(void* handle);
// 全包写入；1 成功、0 背压、-1 非法。背压时调用方保留原包并稍后重试。
GAME_CORE_API int32_t GameCore_Write(void* handle, const uint8_t* data, int32_t size);
// 读取一条完整输出；0 无输出，-1 缓冲不足或内核故障。失败不会吃掉输出。
GAME_CORE_API int32_t GameCore_Read(void* handle, uint8_t* data, int32_t capacity);

// 仅在已开局、两个 FIFO 均已消费时保存帧边界。返回写入字节数，0 忙，-1 非法。
// data 为空且 capacity 为 0 时查询所需字节数，查询不推进世界。
GAME_CORE_API int32_t GameCore_SaveCheckpoint(void* handle, uint8_t* data, int32_t capacity);

// 已开局的同配置、同种子实例可恢复。1 成功并写出完整表现基线，0 忙，-1 非法。
// 恢复后的下一条输入必须是检查点帧号加一。失败时实例、FIFO 和调用方基线均保持原值。
GAME_CORE_API int32_t GameCore_RestoreCheckpoint(
    void* handle, const uint8_t* data, int32_t size, uint8_t* snapshot, int32_t capacity);

#ifdef __cplusplus
}
#endif
```

**句柄（拿来找回某个原生世界的一张凭据）**由 `GameCore_Create` 创建。C# 把它交给 `SafeHandle`（负责安全收尾的句柄类型），由 `GameCore_Destroy` 释放。C# 的数组在调用过程中借给原生读写，函数返回后就收回。一个确定世界只交给一个宿主线程控制。权威实例、客户端确认实例和本机预测实例各有自己的句柄，一份状态动起来，其它两份不会被顺手改掉。比如本机试跳时，你把预测实例丢掉，正式的帧号和血量还在自己的实例里。

实际可照着下面的纸面格式调试。每一格都是四个字节，**小端（低位字节先放）**。例如整数 258 写成 `02 01 00 00`。字节内容相同，各平台才拿到同一个数字。

| 往哪边 | 布局 | 这份版本的大小 |
| --- | --- | --- |
| C# 写开局 | 内核协议 9、操作号 1、72 个配置整数、种子低 32 位、种子高 32 位 | 304 字节 |
| C# 写整帧 | 内核协议 9、操作号 2、逻辑帧号、黑席字、白席字 | 20 字节 |
| C++ 返回 | 25 个小端整数，含帧号、胜负、黑白状态、命中和指纹等 | 100 字节 |

**RevGame 源码节选（片段）** · [DuelCorePipe.cs 第 156～172 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L156-L172)

```csharp
            _handle = new Handle();
            int[] settings = DuelConfig.CreateCoreWords(firstRole == DuelRole.Yaya, secondRole == DuelRole.Yaya);
            byte[] start = new byte[(settings.Length + 4) * 4];
            // 开局消息写协议版本、操作号、完整配置与种子，队列两端不能依赖托管类型的内存排版。
            Write(start, 0, DuelConfig.CoreProtocol);
            Write(start, 1, 1);
            for (int i = 0; i < settings.Length; i++)
            {
                Write(start, i + 2, settings[i]);
            }
            Write(start, settings.Length + 2, unchecked((int)seed));
            Write(start, settings.Length + 3, unchecked((int)(seed >> 32)));
            if (_handle.IsInvalid || GameCore_Write(_handle, start, start.Length) != 1)
            {
                _handle.Dispose();
                throw new InvalidOperationException("原生决斗配置校验失败。");
            }
```

上面 `Write(start, 序号, 数值)` 里的序号是第几个四字节整数槽。开局种子从 `duelId`（本局标识）按固定算法算出。项目对同一字符串逐个读取 UTF-16 代码单元（这门语言把字符串拆成的固定宽度单位），每个先混入低字节再混入高字节。这样显式规定种子来源，服务端、回放和预测就能传同一个标识复算。问「为什么两台机器抽到的数不同」时，第一件可以量化的事是把初始种子、种子高低字和对局标识逐一打印出来比。

**RevGame 源码节选** · [DuelCorePipe.cs 第 203～223 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223)

```csharp
        // 写入完整帧后取回同号快照。只有权威、确认副本或隔离沙盒能调用，原生失败时停止使用该实例。
        public void Append(int frame, int packed)
        {
            if ((packed & ~(NoDamageFrame | (NoDamageFrame - 1))) != 0)
            {
                throw new InvalidOperationException("封帧包含未知标记。");
            }
            Write(_frame, 0, DuelConfig.CoreProtocol);
            Write(_frame, 1, 2);
            Write(_frame, 2, frame);
            // 原生 FIFO 用黑方字的第 6 位承载双席免伤标记。
            Write(_frame, 3, (packed & InputMask) | ((packed & NoDamageFrame) >> InputBits));
            Write(_frame, 4, (packed >> InputBits) & InputMask);
            // 一次送一整帧并及时消费结果，输入和输出 FIFO 都有固定容量。
            if (GameCore_Write(_handle, _frame, _frame.Length) != 1 ||
                GameCore_Read(_handle, _output, _output.Length) != _output.Length || Read(0) != frame)
            {
                throw new InvalidOperationException("原生 FIFO 拒绝封帧或输出序号分歧。");
            }
            ReadSnapshot();
        }
```

📤 再看 `Append`。先把连同黑白位的整帧拆成五格，复用已经分配好的数组。原生 `Write` 返回 1，表示已经接下这张单。随后的 `Read` 拿到完整 100 字节，且第一个整数等于提交的帧号，C# 才替换自己公开的快照。这段代码把**收件与结算**都核对了。比如某处把版本、操作号的顺序对调，原生会拒绝。若某处把上一帧的输出当成新帧，最后的同号检查会把错误抓住。调接口时同时打出来五个输入字、返回字节数和输出帧号，常见问题不用进战斗动作里找。

**RevGame 源码节选（片段）** · [GameCoreExport.cpp 第 132～152 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L132-L152)

```cpp
    const auto frame = ReadWord(data + 8);
    const auto first = ReadWord(data + 12);
    const auto second = ReadWord(data + 16);
    if (frame != static_cast<uint32_t>(pipe->LastSealed + 1) ||
        first > (RevGameCore::InputMask | RevGameCore::NoDamageFrameBit) || second > RevGameCore::InputMask ||
        !RevGameCore::ValidSeatInput(static_cast<int>(first) & RevGameCore::InputMask) ||
        !RevGameCore::ValidSeatInput(static_cast<int>(second)))
    {
        return -1;
    }
    if (pipe->InputCount == Capacity)
    {
        // 尚未接纳本包。保留旧的 LastSealed，调用者能用相同帧号安全重试。
        return 0;
    }
    // 只有全包校验通过，才能把该帧放入 FIFO 并提升连续上界。
    pipe->Input[(pipe->ReadInput + pipe->InputCount) % Capacity] =
        InputPacket{static_cast<int32_t>(frame), static_cast<int32_t>(first), static_cast<int32_t>(second)};
    ++pipe->InputCount;
    ++pipe->LastSealed;
    return 1;
```

**RevGame 源码节选** · [GameCoreExport.cpp 第 155～176 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L155-L176)

```cpp
// 读取最老输出，返回字节数、0 无结果或 -1 失败。短缓冲不会消费结果。
int32_t GameCore_Read(void* handle, uint8_t* data, int32_t capacity)
{
    auto* pipe = static_cast<Pipe*>(handle);
    if (!pipe || !data || capacity < OutputBytes || pipe->Fault)
    {
        return -1;
    }
    Drain(*pipe);
    if (pipe->Fault)
    {
        return -1;
    }
    if (pipe->OutputCount == 0)
    {
        return 0;
    }
    WriteSnapshot(data, pipe->Output[pipe->ReadOutput]);
    pipe->ReadOutput = (pipe->ReadOutput + 1) % Capacity;
    --pipe->OutputCount;
    return OutputBytes;
}
```

📥 原生有**先入先出队列（先收到的先取出来处理）**，输入和输出分别容纳 128 条。`LastSealed` 是「已接纳的连续帧到哪儿」，读返回的快照是「已执行的帧到哪儿」。`Read` 里的 `Drain`（把等待处理的输入逐步结算）在调用时同步执行，C++ 自己没有定时开一条战斗线程。队列满的返回 0 叫**背压（现在装不下，请调用方腾出空间再交）**，原生保留旧上界。通用调用方按接口可先消费，再重交原编号。RevGame 的常用桥每次提交一条立刻消费，所以任何拒绝、短输出或错号都直接当故障处理。你自己重写时，先做四个用例：空读返回 0，第 2 帧抢到第 1 帧前被拒，短缓冲不吃掉输出，队列腾空后相同编号能重交。这样可以把跨语言的手滑和战斗规则错误分开。


🧩 **GameCoreExport.cpp 第 155～176 行。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
    // 通过 WriteSnapshot 执行这一层的动作；顺着实参查输入来自哪里。
    WriteSnapshot(data, pipe->Output[pipe->ReadOutput]);
    // 保存本步得到的 pipe->ReadOutput，下面的计算或调用以它为输入。
    pipe->ReadOutput = (pipe->ReadOutput + 1) % Capacity;
    // 更新维护的索引或计数，下一次从新的位置读取。
    --pipe->OutputCount;
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return OutputBytes;
}
```

[原始源码 · GameCoreExport.cpp 第 172–176 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L172-L176)

## 07 一局从棋盘走到开打

先把场景切换画在纸上。玩家下着棋，符合资格才可发起决斗。联网时 **Gate（负责认证客户端、核对会话并把请求转到正确房间的服务器入口）**知道谁在这间房、坐哪一席，接着把请求转给 **Battle（拥有这场战斗的服务器房间）**。Battle 按确认的棋盘序号和挑战条件判定能不能开启，并持有这一局的权威。这样玩家提交黑席还是白席，来源是房间已认证的身份。输入数据只需要说这一席做了什么。 [Gate 转发与会话检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoDuelHandler.cs#L12-L105) · [棋盘挑战校验](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoBattleComponentSystem.cs#L146-L162)

🚪 **允许挑战、锁定角色、资源备好、场景能接收战斗，是四道门。** RevGame 的选角准备在双方到场后开始。选角窗口为 15 秒。角色锁定后，权威只有在第 0 帧才允许按黑白已选角色更换原生配置。两席加载完成后准备阶段进入 `Released`（可以进场），随后客户端场景和 HUD（战斗画面上的状态和操作面板）准备好，再发一次 `Ready`。两席都发过才能打开封帧器。网络包乱一点，有人催你马上算第一帧，权威也可以看当前门开到哪一道。 [准备阶段代码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPreparation.cs#L79-L119) · [帧零换角色配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L291-L300)

**RevGame 源码节选（片段）** · [DuelFrames.cs 第 233～242 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L233-L242)

```csharp
            // 从已认证的 1/2 座位换算到掩码位，输入包本身不能指定替谁操作。
            int bit = 1 << (side - 1);
            if (request.operation == Ready)
            {
                _readyMask |= bit;
                if (_networked && _readyMask == 3 && _nextSeal == 0)
                {
                    _nextSeal = now + DuelConfig.FrameMs;
                }
            }
```

🚦 **这道 `Ready` 怎么看？** 黑和白各占一个位，黑是 1、白是 2，两边都已就绪就是 3。重复送一次黑 `Ready`，按位「或」后的结果还是 1。等变成 3，权威才安排第一个到期时刻。联网的协议检查另用含规则与准备条件的联机指纹，防止不同版本先混在一起打。这个指纹和每一帧的状态指纹各有用途。它适合开局先查「两端是否在玩同一版」。帧号这一刻还在零，内核第一步会从 1 开始。

接入新工程时，可以先做一个两人坐同机的假房间。一个按钮模拟黑席准备，一个模拟白席准备。黑席点两遍、白席不点时，逻辑停在 0。白席加载完成后，第一条提交的仍是第 1 帧。之后把两按钮换成真客户端请求。局域网模式把这个房间搬到黑席宿主，服务器模式把它搬到 Battle。本地人机仍能从本机采玩家输入和电脑意图，跟随同样的规则引擎。**换的是谁拿裁判哨，黑白坐哪和每一步怎么算仍由共同的约定负责。**

🧩 查 C# 代码时可以这样顺着走。场景和输入在 `PvpDuelView`。跨场景收口在 `GameFlow.Pvp`。连接模式、发送意图、确认副本和播放数据在 `PvpService.Duel`。`DuelAuthority` 归执哨者，`DuelCorePipe` 归每个模拟实例，`DuelPlayback` 归本机的显示数据。写自己的版本时，把「服务知道这一局是谁、到哪儿」「内核知道规则怎么算」「场景知道怎么画」拆成三个简单对象，第一次调试就能看见信息在哪一步断了。 [切进决斗场景的入口](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Pvp.cs#L64-L94)


🧩 **切进决斗场景的入口。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 通过 MarkDuelSceneReady 执行这一层的动作；顺着实参查输入来自哪里。
    service.MarkDuelSceneReady();
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return;
}
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (Screen != GameScreen.Pvp || IsTransitioning || RevScene.CurrentName != PvpSceneName ||
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    service.DuelId.Length == 0 || service.DuelError.Length != 0)
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return;
}
// 保存本步得到的 IsTransitioning，下面的计算或调用以它为输入。
IsTransitioning = true;
```

[原始源码 · GameFlow.Pvp.cs 第 72–80 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Pvp.cs#L72-L80)

## 08 把零碎按键封成连续整帧


🧩 **Gate 转发与会话检查。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (room.WorkerReleased || (creating && (room.Finished || room.StepPending || room.DuelOpeningInFlight || !room.HasDuelPeers())) ||
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    (!creating && room.DuelId.Length == 0))
{
    // 保存本步得到的 response.ErrorCode，下面的计算或调用以它为输入。
    response.ErrorCode = 31;
    // 保存本步得到的 response.Reason，下面的计算或调用以它为输入。
    response.Reason = "当前房间尚未进入决斗或无法发起挑战。";
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return;
}
// 保存本步得到的 seat，下面的计算或调用以它为输入。
int seat = side - 1;
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (room.DuelRequestsInFlight[seat] >= 8)
```

[原始源码 · GoDuelHandler.cs 第 33–41 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoDuelHandler.cs#L33-L41)

### 08.1 先弄懂一份按键装什么

一席的按键有**六个位（六个取值为 0 或 1 的小开关）**。最低两位是左右，接着三位存招式槽，最高一位放跳跃。向左值 1、向右值 2，左右都按的值 3 无效。招式槽写成 `action << 2`（向高位挪两格），跳跃值 32。用简单例子算一遍：黑席向左、按普通攻击槽 1、同时跳，得到 `1 + 4 + 32 = 37`。白席只向右得到 2。权威把白席往左挪六位，黑白各占一段，整帧输入就是 `37 | (2 << 6) = 165`。把 165 交给 C# 读回去，低六位还原 37，高六位还原 2。免伤测试位另占完整输入的第 12 位，联机确认路径会拒绝这种本地测试帧。

🧺 **输入邮箱（权威为一席暂存还没写进正式帧的按键状态）**知道哪些动作可以沿用、哪些只发生一次。方向在短窗内可延续，直到新方向替换或到期。跳跃用**边沿（这一回确实按下的瞬间）**记一次，下一帧必定只取一次。招式则可能遇上刚出招还在收动作，先暂存一个有期限的招式，等上一帧的快照说能接招才取出。窗口里有新招式时按接纳规则替换当前槽。方向或招式短窗以四帧为界，方向包不会冲掉已收的跳跃边沿。已经收到较新的输入序号时，旧包和同号重发不再改邮箱。

**RevGame 源码节选（片段）** · [DuelFrames.cs 第 431～486 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L431-L486)

```csharp
        // 接纳序号更新的一席输入。方向包不会抹掉之前收到、尚未封口的按钮边沿。
        public void Stage(int sequence, int packed, int frame)
        {
            if (sequence <= Sequence)
            {
                return;
            }
            Sequence = sequence;
            RestoreDirection(packed & 3, frame);
            int action = DuelCorePipe.ReadActionInput(packed);
            if (action != 0)
            {
                RestoreAction(sequence, action, frame + HoldFrames);
            }
            _jump |= (packed & DuelCorePipe.Jump) != 0;
        }

        // 用最近一次确认的方向启动预测。与新输入一样只能保留短窗，等待本机新采样替换。
        public void RestoreDirection(int direction, int frame)
        {
            _direction = direction;
            _directionUntil = frame + HoldFrames;
        }

        // 从权威回执恢复唯一还在缓冲的招式，沿用原到期帧，不能在重演时给它续期。
        public void RestoreAction(int sequence, int action, int untilFrame)
        {
            ActionSequence = sequence;
            _action = action;
            ActionUntil = untilFrame;
        }

        // 根据步进前快照选择下一帧输入。跳跃消费一次，攻击只在原生恢复期结束或过期时移出邮箱。
        public int Take(DuelSnapshot before, bool black)
        {
            int next = before.Frame + 1;
            int packed = next <= _directionUntil ? _direction : 0;
            if (_jump)
            {
                packed |= DuelCorePipe.Jump;
                _jump = false;
            }
            if (_action != 0)
            {
                if (next > ActionUntil)
                {
                    RestoreAction(0, 0, 0);
                }
                else if (before.CanTakeAction(black, _action))
                {
                    packed |= _action << 2;
                    RestoreAction(0, 0, 0);
                }
            }
            return packed;
        }
```

比如权威刚算完 100 帧，收到了「往右走，按攻击」。往右可以沿用到 104 帧。如果 101 还在硬直、102 已经可攻击，攻击进入 102。若到 104 都不能攻击，105 就清掉它。松手送新方向 0 会更新方向。**有期限的意图让卡住一个包时人物不会一直自己跑，也让手快半拍按下的招式有机会接上。** 改这段窗口可以用同一份带延迟的输入做对照，核对动作落进哪一帧，再看手感有没有变化。


🧩 **DuelFrames.cs 第 431～486 行。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (next > ActionUntil)
    {
        // 通过 RestoreAction 执行这一层的动作；顺着实参查输入来自哪里。
        RestoreAction(0, 0, 0);
    }
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    else if (before.CanTakeAction(black, _action))
    {
        // 保存本步得到的 |，下面的计算或调用以它为输入。
        packed |= _action << 2;
        // 通过 RestoreAction 执行这一层的动作；顺着实参查输入来自哪里。
        RestoreAction(0, 0, 0);
    }
}
```

[原始源码 · DuelFrames.cs 第 475–484 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L475-L484)

### 08.2 用权威时钟决定何时交这一单

⏲️ 联网按 **单调时钟（只往前走的计时器）**到点封帧。Battle 每 10 毫秒检查一次，逻辑每 50 毫秒才到期一次。没有新包时，它照样从两席邮箱取合法值，得到一份完整帧。**空输入也是权威发出的正式输入。** 本地人机则由本机收真人、生成电脑意图，再按自己的本地节拍提交。不要从 Battle 的回调频率推断角色已经走了多少步。原生只看它收到的连号帧和每步应完成的规则。

**RevGame 源码节选** · [DuelFrames.cs 第 302～323 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L302-L323)

```csharp
        // 宿主在自己的线程按单调毫秒推进。即使某席没有输入，也由权威端产生可回放的完整帧。
        public void AdvanceNetwork(long now)
        {
            if (!_networked || _readyMask != 3 || _nextSeal == 0 || Stopped)
            {
                return;
            }
            for (int i = 0; i < MaxCatchUpFrames && now >= _nextSeal && !Stopped; i++)
            {
                DuelSnapshot before = Snapshot;
                Seal(_networkInputs[0].Take(before, black: true), _networkInputs[1].Take(before, black: false));
                // Take 先消费按钮，Seal 成功后再发布回执。连续帧与回执由同一宿主线程按这个顺序写入。
                _sealedInputs[0] = _networkInputs[0];
                _sealedInputs[1] = _networkInputs[1];
                _nextSeal += DuelConfig.FrameMs;
            }
            if (now >= _nextSeal)
            {
                // 超过本次预算时重定时墙钟，逻辑帧号仍然连续，每步仍是固定的 50 毫秒。
                _nextSeal = now + DuelConfig.FrameMs;
            }
        }
```

**RevGame 源码节选** · [DuelFrames.cs 第 351～363 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L363)

```csharp
        private int Seal(int black, int white)
        {
            int packed = black | (white << DuelCorePipe.InputBits);
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
            if (DebugNoDamage)
            {
                packed |= DuelCorePipe.NoDamageFrame;
            }
#endif
            _judge.Append(Frame + 1, packed);
            _frames.Add(new DuelReplayFrame(packed, Snapshot));
            return packed;
        }
```

一次回调落后时，联网权威最多补三步。还来不及追上就把下一次墙钟期限放到将来，帧号继续连号，每一步仍代表固定 50 毫秒。比如宿主停了一秒，它恢复时会把本轮工作控制在三步的预算里，随后继续有节拍地推进。这样能避免定时器一醒就把一大堆工作压进一轮。`Seal` 的顺序同样重要。**原生先执行成功，才把这一帧加进可查询的历史。** 此后对手问缺什么，可以得到做完的一整条记录。


🧩 **DuelFrames.cs 第 302～323 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 按循环定义读取候选的顺序和范围；每项还要过内部条件。
for (int i = 0; i < MaxCatchUpFrames && now >= _nextSeal && !Stopped; i++)
{
    // 保存本步得到的 before，下面的计算或调用以它为输入。
    DuelSnapshot before = Snapshot;
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    Seal(_networkInputs[0].Take(before, black: true), _networkInputs[1].Take(before, black: false));
    // Take 先消费按钮，Seal 成功后再发布回执。连续帧与回执由同一宿主线程按这个顺序写入。
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    _sealedInputs[0] = _networkInputs[0];
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    _sealedInputs[1] = _networkInputs[1];
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    _nextSeal += DuelConfig.FrameMs;
}
```

[原始源码 · DuelFrames.cs 第 309–317 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L309-L317)

### 08.3 客户端落后了怎样拿回原件

🧾 **消费游标（本端已经确认算到的最后一个逻辑帧）**会随请求带上，字段叫 `afterFrame`。权威返回它之后的连续历史，每包最多 64 条。比如本机已消费到 10，回包从 8 之后送来 9～13，本机跳过已有的 9、10，继续执行 11、12、13。若回包说从 11 之后开始，说明 11 还缺，本机停在 10 再请求。乱序包和重发包可以正常发生，**每个原生世界只执行一遍每个合法编号**。

**RevGame 源码节选（片段）** · [PvpService.Duel.cs 第 612～626 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L612-L626)

```csharp
            // 同局的 Ready 只增加；重连补发时不能被迟到的早期回复清掉。
            _duelReadyMask |= reply.readyMask;
            int current = DuelSnapshot.Frame;
            if (reply.afterFrame > current || reply.frames == null)
            {
                // 留在现有连续上界，下一次请求会从本地已消费的帧重新取补帧。
                return;
            }
            try
            {
                // 回复可能和本端历史重叠。从第一条未消费的位置继续，不重复调用 C++。
                for (int i = current - reply.afterFrame; i < reply.frames.Length; i++)
                {
                    AcceptDuelFrame(reply.afterFrame + i + 1, reply.frames[i]);
                }
```

还有两项会用于预测。`inputFrame` 在联网请求里是本席输入序号。`inputAckFrame` 是这份回执锚定的已执行逻辑帧，`inputAckSequence` 是权威到这帧为止已收进邮箱的序号水位。含在回执里的待用招式，有自己的序号和原有到期帧。追帧包只有能让客户端抵达权威当前帧时才附这份输入回执。比如客户端还只拿到 90 帧的状态，第 100 帧的回执不能用来删掉它 91 以后的本地输入。做联机第一版时，可以先把这条完整历史走通，再考虑周转速度。

📡 **RPC（客户端发出一个请求，等待远端回一份数据）**这里用来上报意图和取一段连续帧。联机传输层有独立的决斗窗口，最多 8 个请求在途（请求已发、结果还没回来）。`ExchangeDuel` 返回真只表明请求发出，确认得等这条输入真的进入哪一帧。旧连接的异步回包还要核对**连接代际（标记当前是哪一条连接的编号）**，回包过关之后先复制需要长期使用的数据，再归还复用的响应对象。这样重连后迟到的旧响应不会写进新实例。 [联机协议字段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Tools/NetworkProtocol/Outer/GoRelay.proto#L112-L154) · [回包及连接检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/FantasyGoTransport.cs#L189-L225)

**RevGame 源码节选** · [FantasyGoTransport.cs 第 176～187 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/FantasyGoTransport.cs#L176-L187)

```csharp
        /// <summary>决斗使用独立 RPC 窗口；围棋同步与心跳不能覆盖它的输入回执。</summary>
        // 连接有效且独立窗口有空位即可发起。返回 true 只表示上行，真正确认来自封帧回执。
        public bool ExchangeDuel(DuelRequest request, Action<DuelReply> onReply)
        {
            if (!Connected || _duelInFlight >= DuelExchangeWindow || _session == null || _session.IsDisposed)
            {
                return false;
            }
            _duelInFlight++;
            ExchangeDuelAsync(request, onReply, _generation).Coroutine();
            return true;
        }
```


🧩 **回包及连接检查。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
            // 保存本步得到的 inputAckFrame，下面的计算或调用以它为输入。
            inputAckFrame = response.InputAckFrame, inputAckSequence = response.InputAckSequence,
            // 保存本步得到的 pendingActionSequence，下面的计算或调用以它为输入。
            pendingActionSequence = response.PendingActionSequence, pendingActionUntil = response.PendingActionUntil,
            // 保存本步得到的 preparation，下面的计算或调用以它为输入。
            preparation = preparation });
    }
}
// 通过 catch 执行这一层的动作；顺着实参查输入来自哪里。
catch (Exception error)
{
    // 通过 Fail 执行这一层的动作；顺着实参查输入来自哪里。
    Fail(generation, "决斗通信中断：" + error.Message);
}
```

[原始源码 · FantasyGoTransport.cs 第 210–218 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/FantasyGoTransport.cs#L210-L218)

## 09 逻辑二十步，画面怎么画顺

🎞️ 逻辑快照每 50 毫秒来一份。在 60 帧的屏幕上，中间通常还有几次画画机会。**插值（在两张已知状态之间，按进度算一个中间数）**能让人物平滑移动。假设已确认第 50 帧的位置是 100，第 51 帧位置是 160，画面播放到 50.25 时，位置画成 115。播放到 50.50 时画成 130。核心账本只有 50、51 这两个整数帧。115 和 130 是屏幕上的中间取值，按正常帧流不会回写给命中判断。

**RevGame 源码节选** · [DuelPlayback.cs 第 44～75 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPlayback.cs#L44-L75)

```csharp
        // 根据本地秒数推进小数帧，在两张已执行快照之间采样。缺新帧时最多走到最后一张。
        public bool Sample(float deltaSeconds, bool networked, out DuelSnapshot current, out DuelSnapshot next, out float fraction)
        {
            current = next = default;
            fraction = 0;
            if (_latest < 0)
            {
                return false;
            }

            double delay = networked ? NetworkDelayFrames : 1;
            int earliest = Math.Max(0, _latest - Capacity + 1);
            if (!_started || _latest - _cursor > MaxDisplayLagFrames)
            {
                _cursor = Math.Max(earliest, _latest - delay);
                _started = true;
            }
            else
            {
                // 小幅加减速吸收网络抖动。终局时恢复正常速度，播完最后一段再显示结果。
                double rate = Get(_latest).Result == 0
                    ? 1 + Math.Max(-.10, Math.Min(.20, (_latest - _cursor - delay) * .12))
                    : 1;
                _cursor = Math.Min(_latest, _cursor + Math.Max(0, deltaSeconds) * 1000 / DuelConfig.FrameMs * rate);
            }
            int frame = (int)_cursor;
            // 对手使用两张已执行的快照。到连续上界时 next 等于 current，不用当前方向猜未来位置。
            current = Get(frame);
            next = Get(Math.Min(frame + 1, _latest));
            fraction = (float)(_cursor - frame);
            return true;
        }
```

`DuelPlayback` 用**环形缓冲（位置循环复用，只留最新一段记录的固定大小数组）**留最近 32 张快照。用帧号对 32 取余定位。第 32 帧能覆盖帧零的槽。因此读取之前必须确认还在有效窗口。它有自己的小数播放位置。联网把目标设在最新确认帧后约 1.5 帧，也就是约 75 毫秒的**播放垫子（给下一张已确认快照留出的余量）**。本地目标落后一帧。玩家从按键到看见反馈的总时间还取决于网络来回、权威封口、当前播放进度和本机预测，不能拿这个 75 毫秒直接当总延迟。

播放器每次画面更新用本机经过的秒数推进。小抖动用一点加速或减速把垫子带回目标。最前面没有新快照时，当前和下一张就拿同一张，停住坐标。落后超过六帧时，它跳回最近可显示的位置。**游戏结算会逐帧补齐。画面允许快进。** 比如刚补回二十帧，短时特效最多消费最近四帧。角色血量按确认值显示，无须为了补播很久以前的火花，让刚重连的玩家看一串过期击中动画。

**RevGame 源码节选（片段）** · [PvpDuelView.cs 第 247～275 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L247-L275)

```csharp
            Vector2 firstPosition = ActorPosition(view.FirstX, view.FirstY, next.FirstX, next.FirstY, fraction);
            Vector2 secondPosition = ActorPosition(view.SecondX, view.SecondY, next.SecondX, next.SecondY, fraction);
            // 镜头跟随两张已确认快照；预测只影响当前操作者的角色层坐标。
            float confirmedFirstX = firstPosition.x;
            float confirmedSecondX = secondPosition.x;
            int firstAltitude = view.FirstY;
            // 白方的贴图和屏幕坐标使用同一插值高度，起跳与触地不会错开一帧。
            int secondAltitude = Mathf.RoundToInt(Mathf.Lerp(view.SecondY, next.SecondY, fraction));
            // 只替换自己这一席的运动表现。下方血量、出招、命中特效和结果继续消费原来的权威播放头。
            if (service.Mode != PvpConnectionMode.Local)
            {
                if (service.MySide == GoSide.Black)
                {
                    PaintLocalMotion(service, view.FirstAction, ref firstPosition, ref firstMove, ref firstFacing, ref firstAltitude);
                }
                else if (service.MySide == GoSide.White)
                {
                    PaintLocalMotion(service, view.SecondAction, ref secondPosition, ref secondMove, ref secondFacing, ref secondAltitude);
                }
            }
            bool newFrame = _seenFrame != view.Frame;
            if (newFrame)
            {
                // 正常跨帧时依序消费特效；重连或长停顿后只保留最近四帧的短时表现。
                for (int frame = Mathf.Max(_seenFrame + 1, view.Frame - 3); frame <= view.Frame; frame++)
                {
                    PaintDuelEvents(service.DuelDisplay.Get(frame), frame > 0 ? service.DuelDisplay.Get(frame - 1) : default);
                }
                _seenFrame = view.Frame;
```

🎮 HUD、伤害特效和胜负读取确认快照。相机使用双方确认位置，联机操作者的视觉位置可以用接下来要写的预测。练习时开两个客户端，把另一个窗口的渲染上限设低。检查两边确认的第 80 帧是否相同，再分别看画面有没有跳格。第一项用于验规则，第二项用来调播放器。把二者分开测，你会很快知道「没画顺」该去改谁。


🧩 **DuelPlayback.cs 第 44～75 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
        // 保存本步得到的 _cursor，下面的计算或调用以它为输入。
        _cursor = Math.Min(_latest, _cursor + Math.Max(0, deltaSeconds) * 1000 / DuelConfig.FrameMs * rate);
    }
    // 保存本步得到的 frame，下面的计算或调用以它为输入。
    int frame = (int)_cursor;
    // 对手使用两张已执行的快照。到连续上界时 next 等于 current，不用当前方向猜未来位置。
    // 保存本步得到的 current，下面的计算或调用以它为输入。
    current = Get(frame);
    // 保存本步得到的 next，下面的计算或调用以它为输入。
    next = Get(Math.Min(frame + 1, _latest));
    // 保存本步得到的 fraction，下面的计算或调用以它为输入。
    fraction = (float)(_cursor - frame);
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return true;
}
```

[原始源码 · DuelPlayback.cs 第 67–75 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPlayback.cs#L67-L75)

## 10 本机可以先画一步，预测错了就重算


🧩 **DuelPlayback.cs 第 44～75 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
        // 通过 Max 执行这一层的动作；顺着实参查输入来自哪里。
        ? 1 + Math.Max(-.10, Math.Min(.20, (_latest - _cursor - delay) * .12))
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        : 1;
    // 保存本步得到的 _cursor，下面的计算或调用以它为输入。
    _cursor = Math.Min(_latest, _cursor + Math.Max(0, deltaSeconds) * 1000 / DuelConfig.FrameMs * rate);
}
// 保存本步得到的 frame，下面的计算或调用以它为输入。
int frame = (int)_cursor;
// 对手使用两张已执行的快照。到连续上界时 next 等于 current，不用当前方向猜未来位置。
// 保存本步得到的 current，下面的计算或调用以它为输入。
current = Get(frame);
// 保存本步得到的 next，下面的计算或调用以它为输入。
next = Get(Math.Min(frame + 1, _latest));
// 保存本步得到的 fraction，下面的计算或调用以它为输入。
fraction = (float)(_cursor - frame);
```

[原始源码 · DuelPlayback.cs 第 65–73 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPlayback.cs#L65-L73)

### 10.1 手感慢的地方在哪里

🌐 一次跳跃从手指到对手屏幕，要跨过好几道门。你先在本地采到按钮，把意图发给权威。权威等自己的封口时间，把它送进某张整帧。回包到了，本机消费同号帧，再等播放器显示到那张图。即使网络通畅，把自己的身影和对手完全按同一条显示延迟处理，也会让手感慢一点。**客户端预测（本机用已知资料先试算接下来可能发生什么）**用来给自己的移动、方向和跳跃更快的反应。得到了正式版本再核对。**回滚（回到一个可信状态，再把还需要的操作重算一次）**负责收尾。

🧱 先分清三份状态放在哪。第一份是权威端已提交的整帧账本。第二份是客户端收到整帧后重演出的确认状态。第三份是本机临时试算的预测状态。RevGame 为预测单独创建一个原生世界，称为**沙盒（可以放开试算的独立副本）**。把一份正式检查点（足以继续计算的完整存档）复制到沙盒，给它喂少量未来输入，再把**自己的运动**给画面用。猜出来的命中、血量和胜负留在沙盒里，等正式帧再发事件。这样玩家很少会看到「先判对方被击倒、过一会儿对方又站起来」的视觉反复。


🧩 **开局配置和种子。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
    // 通过 Write 执行这一层的动作；顺着实参查输入来自哪里。
    Write(start, settings.Length + 3, unchecked((int)(seed >> 32)));
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (_handle.IsInvalid || GameCore_Write(_handle, start, start.Length) != 1)
    {
        // 负责本层持有的对象生命周期，结束后调用方要切换到新实例。
        _handle.Dispose();
        // 报告本次具体错误，这条路径不继续走。
        throw new InvalidOperationException("原生决斗配置校验失败。");
    }
    // 保存本步得到的 Snapshot，下面的计算或调用以它为输入。
    Snapshot = new DuelSnapshot { FirstX = -DuelConfig.SpawnOffset, SecondX = DuelConfig.SpawnOffset,
        // 保存本步得到的 FirstHealth，下面的计算或调用以它为输入。
        FirstHealth = DuelConfig.Health, SecondHealth = DuelConfig.Health, FirstFacing = 1, SecondFacing = -1,
        // 保存本步得到的 FirstOptions，下面的计算或调用以它为输入。
        FirstOptions = 15, SecondOptions = 15 };
}
```

[原始源码 · DuelCorePipe.cs 第 167–176 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L167-L176)

### 10.2 跟着序号 7 跳一次

🦘 把时间放慢。假设黑席已经拿到第 120 帧的可信状态，权威回执覆盖到黑席的第 6 个输入。此刻玩家按跳，本地将它排成序号 7。为了手感，本机可以在沙盒的第 121 帧先试跳。这时权威也许已经封掉第 121 帧，新的跳跃要等第 122 帧才进来。

1. **预测阶段**。沙盒用第 120 帧完整状态做**锚点（开始重算的一份可信状态）**，模拟第 121 步时带上自己的跳跃。画面可以先抬高一点。
2. **正式的第 121 帧回来了**。先让客户端确认实例按真实输入执行。它还站在地面，且回执只到序号 6。若第 121 帧也在本机刚才的预测轨迹里，就比较两个**同号**的指纹。
3. **锚点移到 121**。序号 7 大于 6，留在本地待重演的记录中。正式确认的方向、已用掉的跳跃已经算进了 121 帧，不应再加一次。动作还有一个特例：权威明确说某个已经收到的招式仍在等待，就把那次招式放回等候槽，沿用原来的到期帧。
4. **从新锚点再试一次**。沙盒从 121 恢复，在接下来的少量帧里重演序号 7，再看人画在哪。如果第 122 帧后来确认接纳这次跳跃，本地就根据新回执收掉序号 7。视觉可以小幅把轨迹带回正确位置。

**RevGame 源码节选** · [DuelPrediction.cs 第 92～151 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L92-L151)

```csharp
        // 将沙盒基线推进到已消费的权威回执帧。先比同号帧，再裁剪输入，最后保存完整状态供下一次重演。
        public bool Rebase(DuelCorePipe authoritative, DuelReply reply, int packed)
        {
            DuelSnapshot confirmed = authoritative.Snapshot;
            if (reply.inputAckFrame <= _anchor.Frame || reply.inputAckFrame != confirmed.Frame)
            {
                return false;
            }
            if (confirmed.Frame > int.MaxValue - MaxLead || reply.inputAckSequence < 0 ||
                reply.pendingActionSequence < 0 || reply.pendingActionSequence > reply.inputAckSequence ||
                (reply.pendingActionSequence != 0 && reply.pendingActionUntil < confirmed.Frame))
            {
                throw new InvalidOperationException("决斗预测回执的序号、到期帧或可预测范围无效。");
            }

            int previousIndex = confirmed.Frame - _pathStart;
            if (_pathStart >= 0 && previousIndex > 0 && previousIndex <= MaxLead)
            {
                DuelSnapshot predicted = _path[previousIndex];
                if (predicted.Hash != confirmed.Hash)
                {
                    RollbackCount++;
                    if (LocalX(predicted) != LocalX(confirmed) || LocalY(predicted) != LocalY(confirmed))
                    {
                        MotionCorrections++;
                    }
                }
            }

            // 已确认的方向和跳跃不再执行。只恢复权威还明确保留的那次招式，且保留原到期帧。
            _confirmedMailbox = default;
            int retained = 0;
            for (int i = 0; i < _count; i++)
            {
                PendingInput input = _pending[i];
                if (input.Sequence > reply.inputAckSequence)
                {
                    _pending[retained++] = input;
                }
                else if (input.Sequence == reply.pendingActionSequence)
                {
                    _confirmedMailbox.RestoreAction(input.Sequence, DuelCorePipe.ReadActionInput(input.Packed), reply.pendingActionUntil);
                    // 招式可能跨多次回执等待。保留该输入字供下一次恢复，只从待重演方向和跳跃里排除。
                    _pending[retained++] = input;
                }
            }
            _count = retained;
            if (_lostThrough != 0 && reply.inputAckSequence >= _lostThrough &&
                (reply.pendingActionSequence == 0 || _confirmedMailbox.ActionSequence == reply.pendingActionSequence))
            {
                _lostThrough = 0;
            }
            _confirmedMailbox.Sequence = reply.inputAckSequence;
            _confirmedMailbox.RestoreDirection((packed >> (_black ? 0 : DuelCorePipe.InputBits)) & 3, confirmed.Frame);
            _otherDirection = (packed >> (_black ? DuelCorePipe.InputBits : 0)) & 3;
            _anchor = confirmed;
            _checkpointBytes = authoritative.SaveCheckpoint(_checkpoint);
            _dirty = true;
            return true;
        }
```

📍 上面的 `Rebase`（换一个新的可信起点）先确认回执帧更新了，且恰好等于已经消费完的那一帧。索引 `confirmed.Frame - _pathStart` 表示「这次正式帧对应旧的预测轨迹第几格」。能找到该格才进行实际比较。指纹不同时计一次 `RollbackCount`。本席横坐标或高度也不同，才计一次 `MotionCorrections`（对本机运动发生了一次修正）。两个计数可以不同。例如对手确认了新招式，局面指纹变了，但本机坐标恰好没变。也可能一次追帧跳得很远，已经超出预测轨迹，就先暂停，等新锚点再开。**用同帧同值比较旧猜测和新事实，计数才有意义。**


🧩 **DuelPrediction.cs 第 92～151 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 通过 Rebase 执行这一层的动作；顺着实参查输入来自哪里。
public bool Rebase(DuelCorePipe authoritative, DuelReply reply, int packed)
{
    // 保存本步得到的 confirmed，下面的计算或调用以它为输入。
    DuelSnapshot confirmed = authoritative.Snapshot;
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (reply.inputAckFrame <= _anchor.Frame || reply.inputAckFrame != confirmed.Frame)
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return false;
    }
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (confirmed.Frame > int.MaxValue - MaxLead || reply.inputAckSequence < 0 ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        reply.pendingActionSequence < 0 || reply.pendingActionSequence > reply.inputAckSequence ||
```

[原始源码 · DuelPrediction.cs 第 93–101 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L93-L101)

### 10.3 预测窗口为什么要有限

**RevGame 源码节选** · [DuelPrediction.cs 第 188～226 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L188-L226)

```csharp
        // 恢复完整状态，再按预计帧和上行顺序重演有限步。沙盒的伤害、命中和终局不会交给表现消费者。
        private void Rebuild()
        {
            if (!_sandbox.TryRestoreCheckpoint(_checkpoint, _checkpointBytes))
            {
                throw new InvalidOperationException("决斗预测无法恢复完整原生检查点。");
            }
            _pathStart = _anchor.Frame;
            _path[0] = _anchor;
            DuelInputMailbox local = _confirmedMailbox;
            int pendingIndex = 0;
            int limit = _anchor.Frame + MaxLead;
            // 预览排在已送意图之后。最迟只在预测窗最后一帧试算，绝不占用权威时钟。
            int previewFrame = Math.Max(_anchor.Frame + 1, Math.Min(limit, _previewFrame));
            if (_count > 0)
            {
                previewFrame = Math.Max(previewFrame, Math.Min(limit, _pending[_count - 1].Frame));
            }
            for (int step = 1; step <= MaxLead; step++)
            {
                int frame = _anchor.Frame + step;
                while (pendingIndex < _count && Math.Min(limit, _pending[pendingIndex].Frame) <= frame)
                {
                    PendingInput input = _pending[pendingIndex++];
                    local.Stage(input.Sequence, input.Packed, frame - 1);
                }
                if (frame == previewFrame)
                {
                    // 预览没有真实序号，用只在本次重演有效的最大值。它不会进入日志或网络。
                    local.Stage(int.MaxValue, _preview, frame - 1);
                }
                // 对手只猜方向，两席六位字按真实封帧顺序进入同一个 C++ 入口。
                int own = local.Take(_sandbox.Snapshot, _black);
                int packed = _black ? own | (_otherDirection << DuelCorePipe.InputBits) : _otherDirection | (own << DuelCorePipe.InputBits);
                _sandbox.Append(frame, packed);
                _path[step] = _sandbox.Snapshot;
            }
            _dirty = false;
        }
```

在重建时，预测从原生检查点开始，先把等待的已发送输入放回本席邮箱，再把尚未上行的预览输入作为一次临时记录试算。源码里的 `int.MaxValue` 只给这次沙盒预览用，网络和真实输入日志用真正的序号。对手只沿用最近确认的方向，不代替对手猜下一次攻击。窗口最多往前四个逻辑帧，按 50 毫秒一步相当于约 200 毫秒的逻辑跨度。**这是本机能猜多远的上限，和实际测得的网络来回时间是两个数。** 日志留 24 条。已经挤出未确认的输入就先停预测，等回执覆盖丢掉的范围再开。

🛑 RevGame 还给锚点设了新鲜度。超过 250 毫秒没收到有效的新锚点、出现长追帧、双方未准备、对局结束或确认状态报错时，按相应条件暂停或重建。小位置误差可在画面上用约 85 毫秒消掉，差得太远就直接贴回确认轨迹。这个小滑动是表现层的过渡，内核已经从正确的起点继续。**先把预测副本断开，游戏仍应能靠确认帧打完**，这是检查你是否把预测藏进了规则里的简单办法。 [预测停用条件](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L290-L313) · [画面修正](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L370-L400)

🧪 做自己的第一版时，按这个顺序验收。先确保两端不开预测也能打完一段。然后让第 7 次跳跃提前给本机预览，故意延迟它的正式回包。对照同号快照、输入回执和重演结果。再加一个用例：本机攻击在收招期间被暂存，多来一两次回执它仍保留原期限。最后让网络静默，检查不会跑出四步外。每一次试验只动一个条件，很容易说清是画面提前了，还是正式输入真的落进了另一帧。


🧩 **DuelPrediction.cs 第 188～226 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
            // 通过 Stage 执行这一层的动作；顺着实参查输入来自哪里。
            local.Stage(int.MaxValue, _preview, frame - 1);
        }
        // 对手只猜方向，两席六位字按真实封帧顺序进入同一个 C++ 入口。
        // 保存本步得到的 own，下面的计算或调用以它为输入。
        int own = local.Take(_sandbox.Snapshot, _black);
        // 保存本步得到的 packed，下面的计算或调用以它为输入。
        int packed = _black ? own | (_otherDirection << DuelCorePipe.InputBits) : _otherDirection | (own << DuelCorePipe.InputBits);
        // 通过 Append 执行这一层的动作；顺着实参查输入来自哪里。
        _sandbox.Append(frame, packed);
        // 保存本步得到的 _path[step]，下面的计算或调用以它为输入。
        _path[step] = _sandbox.Snapshot;
    }
    // 保存本步得到的 _dirty，下面的计算或调用以它为输入。
    _dirty = false;
}
```

[原始源码 · DuelPrediction.cs 第 217–226 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L217-L226)

### 10.4 用第 111 帧右跳练习预测回滚

🎮 接着[第 04 节的第 111 帧右跳练习](#用第-111-帧右跳跑一场-revgame-决斗)。**黑方会先在自己的屏幕上跳起来。权威送回第 110 帧时，正式身高却还是 0。** 按键还在路上。你会让黑端用一个独立 C++ 沙盒先试跳，拿到空帧后从可信状态重算，等第 111 帧真正确认了，再把这次右跳从待确认日志里划掉。脚可以着急，回执照样得排队。 [预测和回滚是怎样配合的](https://github.com/Yokino337088/RevGame/wiki/%E9%A2%84%E6%B5%8B%E9%94%99%E4%BA%86%E6%80%8E%E4%B9%88%E5%9B%9E%E6%BB%9A)

| 测试时刻（毫秒） | 权威和确认副本 | 黑端的沙盒与待确认输入 |
| ---: | --- | --- |
| 6160 | 正式算到第 109 帧，黑方高度 0 | 从第 109 帧试算第 110 帧，先跳到 540。送出的右跳记为序号 1 |
| 6200 | 第 110 帧是 `[0]`，高度 0，回执 `110/0` | 发现同号帧猜错，改用第 110 帧作锚点。保留序号 1，重演后的第 111 帧预测高度 540 |
| 6210 | 权威收到序号 1，回包 `frames=[]`、`110/0` | 仍有 1 条待确认，重演起点仍为第 110 帧 |
| 6250 | 第 111 帧是 `[34]`，真实高度 540，回执 `111/1` | 锚点前移到第 111 帧，待确认变成 0，累计回滚 1 次 |


🧩 **DuelPrediction.cs 第 188～226 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (!_sandbox.TryRestoreCheckpoint(_checkpoint, _checkpointBytes))
{
    // 报告本次具体错误，这条路径不继续走。
    throw new InvalidOperationException("决斗预测无法恢复完整原生检查点。");
}
// 保存本步得到的 _pathStart，下面的计算或调用以它为输入。
_pathStart = _anchor.Frame;
// 保存本步得到的 _path[0]，下面的计算或调用以它为输入。
_path[0] = _anchor;
// 保存本步得到的 local，下面的计算或调用以它为输入。
DuelInputMailbox local = _confirmedMailbox;
// 保存本步得到的 pendingIndex，下面的计算或调用以它为输入。
int pendingIndex = 0;
// 保存本步得到的 limit，下面的计算或调用以它为输入。
int limit = _anchor.Frame + MaxLead;
```

[原始源码 · DuelPrediction.cs 第 191–199 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L191-L199)

#### 把预测接到第 109 帧

🧪 先把[第 04 节的第 111 帧右跳练习](#用第-111-帧右跳跑一场-revgame-决斗)跑通。接着在同一个 `Program.cs` 里，**从 `// 每次权威走一个固定步，两个副本只重算它刚确认的整帧。` 开始，选到旧的 `Console.WriteLine("PASS: authority, black and white matched on F1..F111");` 为止**，把首尾两行一起用下面整段替换。下一段 `// 模拟一条到达权威的请求` 开始的辅助方法接在它后面。`Duel111.csproj` 已经把 `DuelPrediction.cs` 编进来了，可以直接调用它。

`anchor` 是回滚锚点，也就是**已经确认、能用完整检查点继续算的逻辑帧**。`pending` 是本机已交给发送队列、还在等权威确认的输入条数。`ack=110/0` 读作「第 110 帧的回执，黑席已处理到的输入序号为 0」。`TrySample` 的第二个参数是采样用的表现时间增量。本练习两次都传 `0f`，游标跟着锚点取到下一整数帧，直接读出第 110 和 111 帧的预测高度。表里的毫秒数由测试安排，用来固定权威封帧和包到达的顺序。 [原生预测取样与播放游标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L153-L185) · [发送队列接纳后才记输入](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L491-L507)

<!-- tutorial:duel111-rollback -->
```csharp
// 推进到第 109 帧，把黑端收到的最后一份空帧回执留下来。
DuelReply anchor109 = first;
for (int frame = 2; frame <= 109; frame++)
{
    long now = bothReadyAt + frame * DuelConfig.FrameMs;
    authority.AdvanceNetwork(now);
    anchor109 = PullAndCheck(authority, black, white, now);
    Check(anchor109.frames.Length == 1 && anchor109.frames[0] == 0, $"第 {frame} 帧应为两席空输入");
}
Check(black.Snapshot.Frame == 109 && anchor109.inputAckFrame == 109 &&
    anchor109.inputAckSequence == 0, "第 109 帧已经确认，黑席还没有输入回执");

// 用同局同阵容开一个独立沙盒，从黑端已确认的第 109 帧保存完整起点。
using var prediction = new DuelPrediction(black.DuelId, black: true,
    firstRole: black.FirstRole, secondRole: black.SecondRole);
Check(prediction.Rebase(black, anchor109, anchor109.frames[0]) && prediction.AnchorFrame == 109,
    "先建立第 109 帧预测锚点");

// 本机先试跳，随后模拟发送队列接纳序号 1。权威要到 6210 毫秒才收到它。
int rightJump = 2 | DuelCorePipe.Jump;
const int jumpSequence = 1;
long frame109At = bothReadyAt + 109 * DuelConfig.FrameMs;
long pressAt = frame109At + 10;
DuelSnapshot beforeJump = black.Snapshot;
Check(prediction.TrySample(rightJump, 0f, out var early) && early.Y == 540,
    "第 110 帧预测高度应为 540");
Check(black.Snapshot.Equals(beforeJump) && black.Snapshot.FirstY == 0 && authority.Frame == 109,
    "沙盒试跳期间，权威和黑端确认状态仍在地面上的第 109 帧");
prediction.RecordSent(jumpSequence, rightJump);
Check(prediction.PendingCount == 1, "先记下已经送出、还等权威确认的右跳");
Console.WriteLine($"PREVIEW t={pressAt} anchor={prediction.AnchorFrame} " +
    $"previewF110Y={early.Y} confirmedY={black.Snapshot.FirstY} pending={prediction.PendingCount}");

// 先执行权威的第 110 帧空输入，再拿这个同号结果与沙盒的旧预测对账。
long frame110At = frame109At + DuelConfig.FrameMs;
authority.AdvanceNetwork(frame110At);
DuelReply empty110 = PullAndCheck(authority, black, white, frame110At);
Check(empty110.frames.Length == 1 && empty110.frames[0] == 0 && empty110.inputAckFrame == 110 &&
    empty110.inputAckSequence == 0 && black.Snapshot.FirstY == 0 && black.Snapshot.Hash == 1844864042,
    "正式第 110 帧还没跳，三份确认状态应对上空帧");
Check(prediction.Rebase(black, empty110, empty110.frames[0]) && prediction.AnchorFrame == 110 &&
    prediction.RollbackCount == 1 && prediction.PendingCount == 1,
    "预测第 110 帧被校正一次，序号 1 仍然要等确认");
Console.WriteLine($"ROLLBACK t={frame110At} frames=[{empty110.frames[0]}] " +
    $"ack={empty110.inputAckFrame}/{empty110.inputAckSequence} anchor={prediction.AnchorFrame} " +
    $"confirmedY={black.Snapshot.FirstY} hash={black.Snapshot.Hash} " +
    $"rollbacks={prediction.RollbackCount} pending={prediction.PendingCount}");

// 预览只给方向 2。沙盒从第 110 帧的完整检查点恢复，跳跃来自仍在日志里的序号 1。
Check(prediction.TrySample(2, 0f, out var replayed) && replayed.Y == 540 &&
    replayed.CorrectionVersion == 1 && black.Snapshot.FirstY == 0,
    "重演还没确认的跳跃后，只有沙盒的第 111 帧先离地");
Console.WriteLine($"REPLAY anchor={prediction.AnchorFrame} previewF111Y={replayed.Y} " +
    $"correction={replayed.CorrectionVersion} pending={prediction.PendingCount}");

// 权威收到按钮但还没封下一帧。原来的回执既不会换锚点，也不会删输入。
long arrivedAt = frame110At + 10;
DuelReply staged = Send(authority, blackSeat, DuelAuthority.Input, arrivedAt,
    after: black.Snapshot.Frame, sequence: jumpSequence, value: rightJump);
Check(authority.Frame == 110 && staged.frames.Length == 0 && staged.inputAckFrame == 110 &&
    staged.inputAckSequence == 0 && !prediction.Rebase(black, staged, empty110.frames[0]) &&
    prediction.PendingCount == 1, "接到上行以后仍要等第 111 帧确认");
Console.WriteLine($"ARRIVE t={arrivedAt} frames=[] " +
    $"ack={staged.inputAckFrame}/{staged.inputAckSequence} pending={prediction.PendingCount}");

// 权威与两端都算过第 111 帧，新的同号回执才允许把序号 1 从待确认里划掉。
long frame111At = frame110At + DuelConfig.FrameMs;
authority.AdvanceNetwork(frame111At);
DuelReply final = PullAndCheck(authority, black, white, frame111At, badReplay);
Check(final.frames.Length == 1 && final.frames[0] == 34 && final.inputAckFrame == 111 &&
    final.inputAckSequence == jumpSequence && black.Snapshot.Frame == 111,
    "第 111 帧正式确认序号 1 的右跳");
Check(prediction.Rebase(black, final, final.frames[0]) && prediction.AnchorFrame == 111 &&
    prediction.PendingCount == 0 && prediction.RollbackCount == 1,
    "已确认的右跳从待确认日志删除，无需再回滚一次");
Check(!prediction.Rebase(black, staged, empty110.frames[0]) && prediction.PendingCount == 0,
    "迟到的旧回执不能恢复已经删掉的输入");
Check(black.Snapshot.FirstY == 540 && black.Snapshot.Hash == 2038915718,
    "第 111 帧三份确认状态对齐教程的真实高度和哈希");
Console.WriteLine($"CONFIRM t={frame111At} frames=[{final.frames[0]}] " +
    $"ack={final.inputAckFrame}/{final.inputAckSequence} anchor={prediction.AnchorFrame} " +
    $"confirmedY={black.Snapshot.FirstY} hash={black.Snapshot.Hash} " +
    $"rollbacks={prediction.RollbackCount} pending={prediction.PendingCount}");
Console.WriteLine("PASS: one rollback, one confirmed jump, all confirmed hashes match through F111");
```


🧩 **原生预测取样与播放游标。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (_checkpointBytes == 0 || _lostThrough != 0 || _anchor.Result != 0)
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return false;
}
// 保存本步得到的 limit，下面的计算或调用以它为输入。
int limit = _anchor.Frame + MaxLead;
// 保存本步得到的 _cursor，下面的计算或调用以它为输入。
_cursor = Math.Min(limit, Math.Max(_anchor.Frame + 1, _cursor + Math.Max(0, deltaSeconds) * 1000.0 / DuelConfig.FrameMs));
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (preview != _preview)
{
    // 保存本步得到的 _preview，下面的计算或调用以它为输入。
    _preview = preview;
```

[原始源码 · DuelPrediction.cs 第 157–165 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L157-L165)

#### 看一次回滚是怎样完成的

1. **先给自己画一个起跳。** `TrySample(34, 0f, ...)` 用第 109 帧的完整检查点试算。黑端从沙盒读到第 110 帧高度 540。确认副本仍在第 109 帧、原地高度 0。练习随后调用 `RecordSent(1, 34)`，把这次发送和本地预计落点记在一起。 [记录待确认输入](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L72-L90) · [用同一个 C++ 内核生成未来轨迹](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L188-L224)
2. **用真正的第 110 帧校正，再重演没确认的按钮。** `PullAndCheck` 先让确认副本执行 `[0]`。`Rebase` 拿确认帧的哈希和旧轨迹里**同为第 110 帧**的哈希对账，记一次回滚，存下第 110 帧完整检查点。回执只到序号 0，所以序号 1 留下。紧跟着的 `TrySample(2, 0f, ...)` 让沙盒恢复这个检查点，从第 111 帧开始重演。这里给的 **2 只有方向**。重演能跳到 540，靠的正是那条留下来的序号 1。 [先执行连续历史再处理回执](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L619-L650) · [比较同号帧并保存新锚点](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L106-L150) · [恢复检查点并重演](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L188-L224)
3. **上一帧的收据划不掉这一跳。** 6210 毫秒收到的仍是 `110/0`。到 6250 毫秒，两端已经用 `[34]` 算完第 111 帧，`111/1` 才能清掉序号 1。这时重演的第 111 帧恰好和正式结果一致，所以累计回滚还是 1。练习最后再送一次旧回执，验证它无法把已清掉的输入放回来。 [回执绑定已消费的帧](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L92-L118) · [按已确认序号裁剪输入](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L121-L150)

🔎 终端里的“高度 0”是**第 110 帧的确认值**。Unity 绘制时会用重演后的本机运动轨迹，并按纠偏版本平滑小幅位置差。血量、命中效果和胜负沿确认快照播放。这里在终端观测的是 Unity 会读的 `DuelPredictedMotion`，以及两个确认副本的实际原生快照。 [本机角色的位置校正](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L369-L400) · [确认帧的事件、动画和血量](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L252-L303)


🧩 **本机角色的位置校正。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 保存本步得到的 predicting，下面的计算或调用以它为输入。
bool predicting = service.TrySampleDuelMotion(delta, out DuelPredictedMotion predicted);
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (predicting)
{
    // 保存本步得到的 position，下面的计算或调用以它为输入。
    position = new Vector2(predicted.X * ArenaScale, predicted.Y * HeightScale);
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (confirmedAction == 0)
    {
        // 保存本步得到的 move，下面的计算或调用以它为输入。
        move = predicted.Movement;
        // 保存本步得到的 altitude，下面的计算或调用以它为输入。
        altitude = Mathf.RoundToInt(predicted.Y);
        // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
        if (move != 0)
```

[原始源码 · PvpDuelView.cs 第 372–380 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L372-L380)

#### 运行并用同帧哈希验收

✅ 保存 `Program.cs` 后，在练习目录执行同一条命令。换过 PowerShell 窗口时，先把 `$revGameSource` 设成同版 RevGame 的源码根目录。下面是 Windows x64、.NET 8 直接运行真实 `DuelAuthority`、`DuelPrediction` 和仓库自带原生库得到的输出。`y` 的单位都是千分格。

<!-- tutorial:duel111-rollback-run -->
```powershell
dotnet run --project Duel111.csproj -c Release "-p:RevGameRoot=$revGameSource"
```

<!-- tutorial:duel111-rollback-output -->
```text
F0 bytes=432 X=-1700/1700 HP=300/300
READY t=650 mask=1 F0 | t=749 mask=3 F0
F1 t=750 frames=[0] y=0 energy=1/1 hash=1413719097
PREVIEW t=6160 anchor=109 previewF110Y=540 confirmedY=0 pending=1
ROLLBACK t=6200 frames=[0] ack=110/0 anchor=110 confirmedY=0 hash=1844864042 rollbacks=1 pending=1
REPLAY anchor=110 previewF111Y=540 correction=1 pending=1
ARRIVE t=6210 frames=[] ack=110/0 pending=1
CONFIRM t=6250 frames=[34] ack=111/1 anchor=111 confirmedY=540 hash=2038915718 rollbacks=1 pending=0
PASS: one rollback, one confirmed jump, all confirmed hashes match through F111
```

最后核对两件事。**第 111 帧的已确认哈希在权威、黑端、白端都是 `2038915718`，待确认日志里剩 0 条。** 第 110 帧的确认哈希也对在一起，都是 `1844864042`。黑端在那一帧猜错会触发一次重演，两份确认副本仍各自算对了权威历史。用第 04 节原来的 `--bad-replay` 再跑一次，白端漏掉跳跃，程序就会在第 111 帧报告确认哈希不同。 [项目里的晚到跳跃回归用例](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L50-L93)

接下来让黑端停在第 99 帧，再用同一次右跳检查补帧和录像。 [接着做断线补帧与录像练习](#124-从第-99-帧补帧和续跑录像)


🧩 **项目里的晚到跳跃回归用例。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 保存本步得到的 confirmed，下面的计算或调用以它为输入。
var confirmed = Exchange(authority, 1, DuelAuthority.Input, 160, after: 2, sequence: 1, packed: jumpRight);
// 通过 Apply 执行这一层的动作；顺着实参查输入来自哪里。
Apply(replica, prediction, confirmed);
// 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
Check(confirmed.inputAckSequence == 1 && prediction.PendingCount == 0 && replica.Snapshot.FirstY > 0,
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    "仅封口回执裁剪输入");
// 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
Check(!prediction.Rebase(replica, staged, 0) && prediction.AnchorFrame == 3, "旧回执不可把预测基线拉回");
// 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
Check(prediction.TrySample(2, 0, out var flying) && flying.Y > replica.Snapshot.FirstY,
    // 这一行继续填写同一调用的参数。参数位置按定义读取。
    "检查点保留垂直速度，可在空中按原生物理续算");

// 通过 AdvanceNetwork 执行这一层的动作；顺着实参查输入来自哪里。
authority.AdvanceNetwork(200);
```

[原始源码 · Program.cs 第 80–88 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L80-L88)

## 11 给每一步算个指纹


🧩 **项目里的晚到跳跃回归用例。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
    Check(prediction.TrySample(2, 0, out var flying) && flying.Y > replica.Snapshot.FirstY,
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        "检查点保留垂直速度，可在空中按原生物理续算");

    // 通过 AdvanceNetwork 执行这一层的动作；顺着实参查输入来自哪里。
    authority.AdvanceNetwork(200);
    // 保存本步得到的 next，下面的计算或调用以它为输入。
    var next = Exchange(authority, 1, DuelAuthority.Read, 200, after: 3);
    // 通过 Apply 执行这一层的动作；顺着实参查输入来自哪里。
    Apply(replica, prediction, next);
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    Check((next.frames[0] & DuelCorePipe.Jump) == 0 && replica.Snapshot.Hash == authority.Snapshot.Hash &&
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        prediction.RollbackCount == 1, "重复包不重跳，空中重演与下一权威整帧一致");
}
```

[原始源码 · Program.cs 第 85–93 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L85-L93)

### 11.1 为什么对位置和血量还不够

🔎 **帧哈希（把一帧的规则状态按固定顺序算成一个便于对照的数字）**像查账时先看一张校验单。两台机器的位置和血量碰巧一样，白席的跳跃速度也许已经不同。下一帧两个人会落在不同高度，再下一帧一个能吃到地面攻击，一个避过了。把垂直速度、硬直、招式资格和随机源状态也记进来，分歧能更早露头。代码里的画面插值、动画、镜头、粒子颜色属于屏幕自己的工作，输入相同的战斗世界理应能在不同显示帧率下得到相同的校验单。


🧩 **开局配置和种子。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
        // 报告本次具体错误，这条路径不继续走。
        throw new InvalidOperationException("原生决斗配置校验失败。");
    }
    // 保存本步得到的 Snapshot，下面的计算或调用以它为输入。
    Snapshot = new DuelSnapshot { FirstX = -DuelConfig.SpawnOffset, SecondX = DuelConfig.SpawnOffset,
        // 保存本步得到的 FirstHealth，下面的计算或调用以它为输入。
        FirstHealth = DuelConfig.Health, SecondHealth = DuelConfig.Health, FirstFacing = 1, SecondFacing = -1,
        // 保存本步得到的 FirstOptions，下面的计算或调用以它为输入。
        FirstOptions = 15, SecondOptions = 15 };
}

// 权威和回放副本从同一个对局 ID 派生种子。明确按 UTF-16 小端字节处理，避免本机哈希和编码差异。
// 通过 SeedFor 执行这一层的动作；顺着实参查输入来自哪里。
private static ulong SeedFor(string duelId)
```

[原始源码 · DuelCorePipe.cs 第 171–179 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L171-L179)

### 11.2 按字节算一遍 FNV-1a

**FNV-1a（一种把输入字节逐个混进数字里的散列算法）**从一个固定初值开始。每喂一个字节先做异或（按位不同取 1），再乘一个固定常数，只取乘积的低 32 位，继续处理下一字节。整数 1 按小端喂进去是 `01 00 00 00`，总共四次，后面三个零也都要参与乘法。负数 −2 按 32 位整数的原始位编码，字节依次是 `FE FF FF FF`。64 位种子分成低字和高字，先喂低字的四个字节。换字节顺序能改变读数。 [FNV-1a 算法规格](https://www.rfc-editor.org/rfc/rfc9923.html#section-2)

**RevGame 源码节选（片段）** · [Fnv1a.h 第 8～34 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/Fnv1a.h#L8-L34)

```cpp
    // FNV-1a 的 32 位初始值。帧指纹和检查点校验各自从同一个初值开始。
    constexpr uint32_t Fnv1aOffsetBasis = 0x811c9dc5u;
    // FNV-1a 的固定乘数，改变它会改变所有帧和检查点的校验结果。
    constexpr uint32_t Fnv1aPrime = 0x01000193u;

    // FNV-1a 每次只混入一个字节，乘法按无符号 32 位回绕。
    constexpr uint32_t Fnv1aByte(uint32_t hash, uint8_t value)
    {
        return (hash ^ value) * Fnv1aPrime;
    }

    // 将逻辑字段按小端字节依次混入，与 CPU 大小端和结构体布局无关。
    constexpr uint32_t Fnv1aWord(uint32_t hash, uint32_t value)
    {
        for (int shift = 0; shift < 32; shift += 8)
        {
            hash = Fnv1aByte(hash, static_cast<uint8_t>(value >> shift));
        }
        return hash;
    }

    // 64 位种子和随机状态先混低字，再混高字，保留全部位。
    constexpr uint32_t Fnv1aDoubleWord(uint32_t hash, uint64_t value)
    {
        hash = Fnv1aWord(hash, static_cast<uint32_t>(value));
        return Fnv1aWord(hash, static_cast<uint32_t>(value >> 32));
    }
```

🧮 下面这段教学代码使用 Python 3。把它保存为 `hash_one_word.py` 再运行。第一行输出四字节算完的值，第二行模拟 RevGame 最后保留低 31 位，便于用非负的 32 位整数传输。**这两个值只来自示例里的一项数字。** 一局真的决斗还要继续把后面的所有字段按顺序喂进去。

<!-- tutorial:fnv-one-word -->
```python
value = 1
digest = 0x811C9DC5
for byte in value.to_bytes(4, "little", signed=True):
    digest = ((digest ^ byte) * 0x01000193) & 0xFFFFFFFF

assert digest == 0xFB69B604
print(f"{digest:#010x}")
print(f"{digest & 0x7FFFFFFF:#010x}")
```

在 RevGame 里，具体顺序是下表。**两端必须用同一张清单，以相同宽度、相同次序喂值。** 比如把双方各自的血量放在本方第一个字段，意味着黑客户端和白客户端用的字段顺序不同，明明血量一致也会对不上。

| 喂入顺序 | 加入的值 |
| --- | --- |
| 1 | 快照第 0～13 槽，先帧号和胜负，再按黑席、白席依次放横坐标、血量、能量、动作、动作年龄、朝向 |
| 2 | 固定次序的 72 个配置整数 |
| 3 | 开局种子的低字、高字 |
| 4 | 先黑后白。每席依次加入高度、垂直速度、硬直、是否命中、已经用过的技能、连招命中数 |
| 5 | 随机源的两个 64 位状态字，每个仍按低字、高字。最后只在输出时保留低 31 位 |

**RevGame 源码节选** · [DuelWorld.cpp 第 244～296 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L244-L296)

```cpp
    // 把快照字段按固定次序写出；插值、粒子等表现数据不进入指纹。
    void DuelWorld::Produce(Snapshot& snapshot) const
    {
        snapshot[0] = Frame;
        snapshot[1] = Result;
        for (const Seat seat : SeatOrder)
        {
            const auto& fighter = Fighters[seat];
            const auto offset = 2 + seat * 6;
            snapshot[offset] = fighter.X.RawValue();
            snapshot[offset + 1] = fighter.Hp;
            snapshot[offset + 2] = fighter.Energy;
            snapshot[offset + 3] = fighter.Action;
            snapshot[offset + 4] = fighter.Age;
            snapshot[offset + 5] = fighter.Facing;
        }
        // 按帧号和胜负、黑白席可见字段、配置、开局种子、垂直状态、完整随机状态的顺序对账。
        // 整数按小端拆成四个字节，逐字节执行 FNV-1a 混合。
        uint32_t hash = Fnv1aOffsetBasis;
        for (int i = 0; i < 14; ++i)
        {
            hash = Fnv1aWord(hash, static_cast<uint32_t>(snapshot[i]));
        }
        for (auto word : Config)
        {
            hash = Fnv1aWord(hash, static_cast<uint32_t>(word));
        }
        hash = Fnv1aDoubleWord(hash, InitialSeed);
        // 高度会被 HUD 读取，速度虽不展示，但会改变未来落点，因此同样参与指纹。
        snapshot[17] = Fighters[Black].Y.RawValue();
        snapshot[18] = Fighters[White].Y.RawValue();
        for (const Seat seat : SeatOrder)
        {
            const Fighter& fighter = Fighters[seat];
            hash = Fnv1aWord(hash, static_cast<uint32_t>(fighter.Y.RawValue()));
            hash = Fnv1aWord(hash, static_cast<uint32_t>(fighter.VerticalSpeed.RawValue()));
            // 连招资格与硬直会改变下一帧输入结果，因此纳入同帧指纹。
            hash = Fnv1aWord(hash, static_cast<uint32_t>(fighter.Stun));
            hash = Fnv1aWord(hash, fighter.Landed ? 1u : 0u);
            hash = Fnv1aWord(hash, static_cast<uint32_t>(fighter.UsedSkills));
            hash = Fnv1aWord(hash, static_cast<uint32_t>(fighter.ComboHits));
            snapshot[19 + seat] = ActionOptions(fighter);
            snapshot[21 + seat] = fighter.ComboHits;
            snapshot[23 + seat] = fighter.Stun;
        }
        // 随机状态的高低字按固定顺序混入。读取状态不抽样，避免对账改变战斗结果。
        for (const uint64_t word : Random.StateWords())
        {
            hash = Fnv1aDoubleWord(hash, word);
        }
        // 快照和联机消息沿用非负 int32。只在输出时截去最高位，不缩短内部混合。
        snapshot[16] = static_cast<int32_t>(hash & 0x7fffffffu);
    }
```

命中数字是这一帧另外写出的离散结果，放在快照槽 14 和 15。它们没在可见字段那一段直接喂给帧哈希。录像重演会逐帧校验指纹，**另外比较两边打出的命中数字**。有三个容易混淆的校验数字可以这样记：配置指纹看两端是不是同一版规则。帧哈希看同一帧的规则状态是否对得上。文件校验和（对一段存档或录像文件算出的检查值）帮加载器发现文件字节损坏。相同的帧哈希适合作为一次快速核对，遇到疑难仍要比实际字段，因为短数字有**碰撞（不同状态恰巧得到同一个数字）**的可能。


🧩 **DuelWorld.cpp 第 244～296 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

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

### 11.3 实际联网多久对一次账

📨 联网每 40 个逻辑帧取一个样本，满速大约两秒一次，终局另对账。已确认的样本在本地排队，回执没来时从最早那条继续，重试间隔约 0.5 秒。协议用「样本帧号为 0」表示没带样本。真实的非零帧能恰好算出 0 这个指纹。权威用历史数组按帧号找回自己的指纹，核对同一编号。对过的样本重复来可再次确认，每席的已核对水位不会重复记。双方都完成到哪儿，取两席已确认帧号中较小的那个。

**RevGame 源码节选** · [DuelFrames.cs 第 365～402 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L365-L402)

```csharp
        // 在收输入之前，用记录的同帧原生指纹核对样本。重复报文可重新确认，但不会增加已核对数量。
        private bool AcceptHashSample(int seat, DuelRequest request)
        {
            int frame = request.hashFrame;
            if (frame == 0)
            {
                return request.hash == 0;
            }
            bool finished = Snapshot.Result != 0;
            if (frame < 0 || frame > request.afterFrame || request.hash < 0 ||
                (frame % DuelConfig.HashSampleFrames != 0 && (!finished || frame != Frame)))
            {
                return false;
            }
            int accepted = _hashAccepted[seat];
            int next = accepted + DuelConfig.HashSampleFrames;
            if (finished)
            {
                next = Math.Min(next, Frame);
            }
            if (frame > accepted && frame != next)
            {
                return false;
            }
            if (_frames[frame - 1].Hash != request.hash)
            {
                _hashMismatchFrame = frame;
                return true;
            }
            if (frame > accepted)
            {
                _hashAccepted[seat] = frame;
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
                _hashReportsForCheck[seat]++;
#endif
            }
            return true;
        }
```

假设第 40 帧双方一致。第 80 帧白席的值不同，权威记录 80 并停止这一局的正常推进，再把分歧帧告诉双方。**80 是首个报告分歧的采样点。** 真正的错误可能从 47 帧开始。对同一条完整输入历史做离线逐帧校验，才能找到第一个变坏的地方。接下来我们先弄到能重演的材料。


🧩 **DuelFrames.cs 第 365～402 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
            // 按实际逻辑帧判定能否继续，保持顺序和范围。
            if (frame > accepted)
            {
                // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
                _hashAccepted[seat] = frame;
// 此行区分适用的编译路径。
#if UNITY_EDITOR || DEVELOPMENT_BUILD || REV_AUTOMATION
                // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
                _hashReportsForCheck[seat]++;
// 此行区分适用的编译路径。
#endif
            }
            // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
            return true;
        }
```

[原始源码 · DuelFrames.cs 第 394–402 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L394-L402)

## 12 断线补帧、检查点和录像怎么用


🧩 **DuelFrames.cs 第 365～402 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 按实际逻辑帧判定能否继续，保持顺序和范围。
if (frame < 0 || frame > request.afterFrame || request.hash < 0 ||
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    (frame % DuelConfig.HashSampleFrames != 0 && (!finished || frame != Frame)))
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return false;
}
// 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
int accepted = _hashAccepted[seat];
// 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
int next = accepted + DuelConfig.HashSampleFrames;
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (finished)
```

[原始源码 · DuelFrames.cs 第 374–381 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L374-L381)

### 12.1 连线断掉，权威留住已经算过的部分

🔌 联网遇到一次丢包，客户端继续带自己已消费的帧号拉历史。换连接则还要保护座位。**席位代际（座位每次换连接就升级的编号）**像一张更新后的门禁卡。Gate 和 Battle 检查代际，防止上一条连接迟到的输入混进来。发现掉线或更换连接时，权威清空还没封口的意图，让换线的一席重新就绪，已经执行的帧继续留在历史里。客户端走重建连接时会清本地决斗实例，拿回本局标识、席位和角色后，从自己的连续游标补帧。重新建出来的实例从帧零开始。这样拿到的是权威的旧步骤，每一步依然通过同一个原生执行入口。 [Battle 更换连接核对](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoBattleComponentSystem.cs#L164-L178) · [客户端关闭连接的重置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L1089-L1100)

📚 例如权威现在停在 137 帧，重连新副本的游标是零。先回 1～64，再回 65～128，最后回 129～137。每批成功之后才移动游标。追完可以让画面跳到附近，过时的输入不会跨连接补发成新攻击。如果本端等到第 2 批的回复时第 1 批还没落地，就再问一次从当前有效游标之后的历史。**网络可以多交几份，确认世界仍只盖一遍章。** 这条恢复路径依赖权威房间及其历史还在，房间本身的持久化和跨宿主交接需要额外设计。


🧩 **客户端关闭连接的重置。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```csharp
// 清理本轮不再保留的暂存，防止旧值混入下次。
ClearAnalysis();
// 保存本步得到的 AgentControlsHumanSeat，下面的计算或调用以它为输入。
AgentControlsHumanSeat = false;
// 保存本步得到的 IsComputerGame，下面的计算或调用以它为输入。
IsComputerGame = false;
// 保存本步得到的 previousServer，下面的计算或调用以它为输入。
FantasyGoTransport previousServer = _server;
// 保存本步得到的 _server，下面的计算或调用以它为输入。
_server = null;
// 负责本层持有的对象生命周期，结束后调用方要切换到新实例。
previousServer?.Dispose();
// 负责本层持有的对象生命周期，结束后调用方要切换到新实例。
Lan?.Dispose();
```

[原始源码 · PvpService.cs 第 1094–1100 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L1094-L1100)

### 12.2 检查点为什么比显示快照多

🧊 一张显示快照像看到了棋盘的照片。你能看到两个角色离地多高，却不一定知道他们正往上还是往下。**检查点（能恢复并继续执行下一帧的一整份逻辑状态）**必须把会影响未来的东西一并存好。这个版本是小端布局 2，大小 432 字节。最前面记录标记、布局版本、内核协议、帧号、胜负和完整种子，接着 72 个配置字、黑白各 12 个状态字、两个 64 位随机字，末尾加文件校验字。输出已经读完且两个队列都空，才允许保存或恢复，确保存的是执行完成的一步。

**RevGame 源码节选** · [DuelCheckpoint.cpp 第 165～216 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L165-L216)

```cpp
    // 恢复时使用临时对象完成全部检查，之后一次提交，允许沙盒多次回到相同权威帧。
    bool DuelWorld::RestoreCheckpoint(const uint8_t* data, Snapshot& baseline)
    {
        if (!Valid || ReadWord(data) != CheckpointMagic || ReadWord(data + 4) != CheckpointSchema ||
            ReadWord(data + 8) != WireVersion || ReadDoubleWord(data + 20) != InitialSeed ||
            ReadWord(data + ChecksumOffset) != Checksum(data))
        {
            return false;
        }
        // 配置属于开局契约，恢复不能换种子、招式数值或时钟步长。
        for (std::size_t i = 0; i < Config.size(); ++i)
        {
            if (ReadSignedWord(data + ConfigOffset + i * 4) != Config[i])
            {
                return false;
            }
        }
        const int32_t frame = ReadSignedWord(data + 12);
        const int32_t result = ReadSignedWord(data + 16);
        if (frame < 0)
        {
            return false;
        }
        // 先重建临时黑白状态，再核对两席之间的朝向、胜负及随机状态。
        DuelFighters fighters{};
        for (const Seat seat : SeatOrder)
        {
            const uint8_t* fighterData = data + FightersOffset + seat * FighterBytes;
            fighters[seat] = ReadFighter(fighterData);
            if (ReadWord(fighterData + 36) > 1 || !ValidFighter(fighters[seat], Config, seat, frame))
            {
                return false;
            }
        }
        DeterministicRandom random(InitialSeed);
        const std::array<uint64_t, 2> randomWords{ReadDoubleWord(data + RandomOffset),
                                                  ReadDoubleWord(data + RandomOffset + 8)};
        if (!ValidOutcome(fighters, Config, frame, result) || (frame == 0 && randomWords != random.StateWords()) ||
            !random.RestoreState(randomWords))
        {
            return false;
        }

        // 所有检查都通过才替换当前状态。基线不附带旧命中事件，恢复后只消费后续的新命中。
        Fighters = fighters;
        Random = random;
        Frame = frame;
        Result = result;
        baseline = Snapshot{};
        Produce(baseline);
        return true;
    }
```

恢复代码先校验版本、标记、种子、配置和数据完整性。先把角色和随机状态读到临时对象，连字段范围和双方关系也要查。所有条件过了才替换。比如把第 40 帧存进同一局新沙盒，恢复完的快照帧号是 40，下一条必须交第 41 帧。新基线不会重复发第 40 帧的命中特效。试一下改动检查点里的一个字节再恢复，返回失败时原来的世界应该还能读到之前的同一帧。**检查点把预测沙盒拉回可信起点，也可以给离线重演当起点。** 当前决斗的正常联网补帧走可查询的整帧历史。


🧩 **DuelCheckpoint.cpp 第 165～216 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return false;
}

// 所有检查都通过才替换当前状态。基线不附带旧命中事件，恢复后只消费后续的新命中。
// 保存本步得到的 Fighters，下面的计算或调用以它为输入。
Fighters = fighters;
// 保存本步得到的 Random，下面的计算或调用以它为输入。
Random = random;
// 保存本步得到的 Frame，下面的计算或调用以它为输入。
Frame = frame;
// 保存本步得到的 Result，下面的计算或调用以它为输入。
Result = result;
// 保存本步得到的 baseline，下面的计算或调用以它为输入。
baseline = Snapshot{};
```

[原始源码 · DuelCheckpoint.cpp 第 205–213 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L205-L213)

### 12.3 录像是指令册，重新照着执行

📼 **逻辑录像（把哪帧喂了什么输入连同校验信息记下来）**保留开局资料和连续整帧。新格式的头部有对局标识、角色、规则指纹、内核版本和步长。每条有五个整数：帧号、黑白压好的输入、帧哈希、黑方命中数值、白方命中数值。电脑玩家当时的意图已经在那条输入里。回放时可以直接再现当时它的选择。导入时按一小时逻辑帧的上限校验输入，20 步每秒对应 72,000 帧，这限制的是录像导入分配。 [录像的格式和长度限制](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L39-L58)

**RevGame 源码节选** · [DuelReplay.cs 第 178～204 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L178-L204)

```csharp
        // 若逐帧对账失败，调用方应丢弃这个播放实例。
        public void ReplayInto(DuelCorePipe target, Action<DuelSnapshot>? onFrame = null)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            int cursor = target.Snapshot.Frame;
            if (!string.Equals(target.DuelId, DuelId, StringComparison.Ordinal) || target.FirstRole != FirstRole ||
                target.SecondRole != SecondRole || cursor < 0 || cursor > FrameCount ||
                (cursor > 0 && target.Snapshot.Hash != _frames[cursor - 1].Hash))
            {
                throw new InvalidDataException("决斗录像与恢复基线不一致。");
            }
            for (int i = cursor; i < FrameCount; i++)
            {
                // 从恢复帧的下一帧开始。重新执行输入才能验证命中，直接复制显示快照不能证明恢复正确。
                DuelReplayFrame expected = _frames[i];
                target.Append(expected.Frame, expected.Packed);
                DuelSnapshot actual = target.Snapshot;
                if (actual.Hash != expected.Hash || actual.FirstHit != expected.FirstHit || actual.SecondHit != expected.SecondHit)
                {
                    throw new InvalidDataException("决斗录像在逻辑帧 " + expected.Frame + " 分歧。");
                }
                onFrame?.Invoke(actual);
            }
        }
```

▶️ 读 `ReplayInto` 可以看到开局一致、恢复点相符和后续逐帧比对三道检查。拿一段 1～180 帧的录像做练习。先从零跑完 180 帧。再从同局第 40 帧的检查点恢复，继续喂 41～180。逐帧对比指纹和命中输出，两趟尾段都一样，才证明保存内容足够继续算。如果加载到第 40 帧的指纹就不对，先验检查点、种子、角色和版本，再看后面的帧。旧录像的规则版本与当前不合时，把对应版本的规则环境准备齐再分析。


🧩 **DuelReplay.cs 第 178～204 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 保存本步得到的 onFrame，下面的计算或调用以它为输入。
public void ReplayInto(DuelCorePipe target, Action<DuelSnapshot>? onFrame = null)
{
    // 先确认下一步要用的实例或数据是否实际取得。
    if (target == null)
    {
        // 报告本次具体错误，这条路径不继续走。
        throw new ArgumentNullException(nameof(target));
    }
    // 保存本步得到的 cursor，下面的计算或调用以它为输入。
    int cursor = target.Snapshot.Frame;
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (!string.Equals(target.DuelId, DuelId, StringComparison.Ordinal) || target.FirstRole != FirstRole ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        target.SecondRole != SecondRole || cursor < 0 || cursor > FrameCount ||
```

[原始源码 · DuelReplay.cs 第 179–187 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L179-L187)

### 12.4 从第 99 帧补帧和续跑录像

🔌 接着上一节的右跳。这次让**黑端停在第 99 帧**，权威和白端接着算。第 111 帧的右跳照常记入历史。黑端回来补一轮，再开一个全新内核读录像。两条路都要在第 111 帧跳到 **540 千分格**，算出和权威相同的哈希。漏了哪一步，裁判手里都有原来的记录可查。 [断线与录像的完整流程](https://github.com/Yokino337088/RevGame/wiki/%E6%96%AD%E7%BA%BF%E6%80%8E%E6%A0%B7%E8%A1%A5%E5%B8%A7%EF%BC%8C%E5%BD%95%E5%83%8F%E6%80%8E%E6%A0%B7%E7%BB%AD%E8%B7%91)

| 练习时刻 | 权威和白端在做什么 | 黑端手里有什么 |
| --- | --- | --- |
| 第 99 帧算完 | 三份已确认状态一致，黑方高度 0 | 第 99 帧及其 432 字节检查点 |
| 6210 毫秒 | 已封第 110 帧。收到右跳上行，先暂存 | 夹具丢掉这次下行的 11 条历史，游标仍是 99 |
| 6250 毫秒 | 第 111 帧封入右跳 `34`。随后权威收到黑席断线通知，暂停在 111 | 还在第 99 帧 |
| 6310 毫秒 | 黑席重新 Ready，权威按 `afterFrame=99` 返回 100～111 | 逐条补完，黑方在第 111 帧高度为 540 |

**`afterFrame=99` 表示「我已经算完 99，请把第 100 帧开始的历史发给我」。** 本练习先让黑端收不到下行，右跳的上行包仍按原来的时间到达。随后直接调用真正的 `DisconnectNetworkSeat`，让权威确认掉线。这个调用会暂停推进，所以放在第 111 帧封好之后。重连时练习保留了黑端的第 99 帧内核，重新报 Ready 就能带着游标 99 取历史。服务器实装的重连还会校验连接和席位，并回收旧的客户端内核。新内核从第 0 帧起算，此时游标就填 0。**游标取自本机最后一帧连续确认状态。** [权威推进和断线暂停](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L302-L342) · [权威按游标回历史](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L267-L289) · [旧连接关闭时释放决斗副本](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.cs#L1088-L1102) · [新请求读取本端确认游标](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L374-L379)


🧩 **权威按游标回历史。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return new DuelReply { id = Id, readyMask = _readyMask, afterFrame = request.afterFrame, frames = frames,
        // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
        result = Snapshot.Result, finalHash = Snapshot.Result != 0 ? Snapshot.Hash : 0,
        // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
        hashAckFrame = request.hashFrame, hashMatchedFrame = announce,
        // 保存本步得到的 inputAckFrame，下面的计算或调用以它为输入。
        inputAckFrame = includesReceipt ? Frame : 0, inputAckSequence = receipt.Sequence,
        // 保存本步得到的 pendingActionSequence，下面的计算或调用以它为输入。
        pendingActionSequence = receipt.ActionSequence, pendingActionUntil = receipt.ActionUntil, preparation = draft };
}
```

[原始源码 · DuelFrames.cs 第 284–289 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L284-L289)

#### 在原来的练习里替换一段

🧪 打开[第 04 节的右跳练习](#用第-111-帧右跳跑一场-revgame-决斗)的 `Program.cs`。找到打印 `F1 t=` 的 `Console.WriteLine`，它占两行。**从这条打印之后选到 `// 模拟一条到达权威的请求` 这行之前，把中间那一段全部换成下面的代码。** 基础版和预测版都可以这样接。`Duel111.csproj` 和下面的发请求、重演、断言方法继续沿用。

<!-- tutorial:duel111-recovery -->
```csharp
// 先让三个确认世界算到第 99 帧，再留一份可以离线恢复的完整状态。
for (int frame = 2; frame <= 99; frame++)
{
    long now = bothReadyAt + frame * DuelConfig.FrameMs;
    authority.AdvanceNetwork(now);
    PullAndCheck(authority, black, white, now);
}

DuelSnapshot at99 = black.Snapshot;
byte[] checkpoint99 = black.SaveCheckpoint();
Check(at99.Frame == 99 && checkpoint99.Length == 432, "黑端已经算完第 99 帧并保存了检查点");
Console.WriteLine($"HOLD black={at99.Frame} y={at99.FirstY} hash={at99.Hash} checkpoint={checkpoint99.Length}");

// 模拟黑端下行收不到。权威还没有收到掉线通知，白端继续逐帧执行。
for (int frame = 100; frame <= 110; frame++)
{
    long now = bothReadyAt + frame * DuelConfig.FrameMs;
    authority.AdvanceNetwork(now);
    DuelReply whiteHistory = Send(authority, whiteSeat, DuelAuthority.Read, now, after: white.Snapshot.Frame);
    Replay(white, whiteHistory);
}

long frame110At = bothReadyAt + 110 * DuelConfig.FrameMs;
Check(black.Snapshot.Equals(at99) && authority.Frame == 110 &&
    white.Snapshot.Frame == 110 && white.Snapshot.FirstY == 0, "黑端还在 99，权威的第 110 帧已封成空帧");

// 仍沿用 6210 毫秒到达的黑席右跳。权威接纳上行，夹具丢掉黑端收到的历史回复。
int rightJump = 2 | DuelCorePipe.Jump;
long arrivedAt = frame110At + 10;
DuelReply dropped = Send(authority, blackSeat, DuelAuthority.Input, arrivedAt,
    after: black.Snapshot.Frame, sequence: 1, value: rightJump);
Check(dropped.afterFrame == 99 && dropped.frames.Length == 11 && dropped.inputAckSequence == 0,
    "右跳先暂存，回复里的 11 条旧记录模拟丢失");
Console.WriteLine($"ARRIVE t={arrivedAt} authority={authority.Frame} black={black.Snapshot.Frame} dropped={dropped.frames.Length}");

long frame111At = frame110At + DuelConfig.FrameMs;
authority.AdvanceNetwork(frame111At);
DuelReply white111 = Send(authority, whiteSeat, DuelAuthority.Read, frame111At, after: white.Snapshot.Frame);
Replay(white, white111, badReplay);
DuelSnapshot expected111 = authority.Snapshot;
Check(black.Snapshot.Equals(at99) && expected111.Frame == 111 &&
    expected111.FirstY == 540 && expected111.Hash == 2038915718, "第 111 帧照常确认右跳，黑端仍停在 99");

// 直到第 111 帧算完才通知权威黑席断线。暂停新封帧，已经执行的历史继续可读。
authority.DisconnectNetworkSeat(blackSeat);
long pausedAt = frame111At + DuelConfig.FrameMs;
authority.AdvanceNetwork(pausedAt);
DuelReply paused = Send(authority, whiteSeat, DuelAuthority.Read, pausedAt, after: white.Snapshot.Frame);
Check(paused.readyMask == 2 && authority.Frame == 111, "只剩白端 Ready，权威停在第 111 帧");
Console.WriteLine($"DISCONNECT t={pausedAt} ready={paused.readyMask} authority={authority.Frame} black={black.Snapshot.Frame}");

// 恢复同一黑席。本练习保留了本机确认内核，所以用它的真实游标 99 请求历史。
long reconnectAt = pausedAt + 10;
DuelReply missing = Send(authority, blackSeat, DuelAuthority.Ready, reconnectAt, after: black.Snapshot.Frame);
Check(missing.readyMask == 3 && missing.afterFrame == 99 && missing.frames.Length == 12 &&
    missing.frames[^1] == 34, "重连收到第 100 到 111 帧，共 12 条，最后一条才是右跳");
for (int i = 0; i < missing.frames.Length - 1; i++)
{
    Check(missing.frames[i] == 0, $"第 {missing.afterFrame + i + 1} 帧的整帧输入应为 0");
}
Replay(black, missing);
Check(black.Snapshot.Frame == 111 && white.Snapshot.Frame == 111, "两端都已追到同一个确认帧");
Check(black.Snapshot.Hash == expected111.Hash && white.Snapshot.Hash == expected111.Hash,
    $"F111 hash mismatch: authority={expected111.Hash} black={black.Snapshot.Hash} white={white.Snapshot.Hash}");
Check(black.Snapshot.FirstY == 540 && white.Snapshot.FirstY == 540, "补完后黑方跳跃高度一致");
Console.WriteLine($"CATCHUP after={missing.afterFrame} range={missing.afterFrame + 1}..{black.Snapshot.Frame} " +
    $"count={missing.frames.Length} last={missing.frames[^1]} y={black.Snapshot.FirstY} hash={black.Snapshot.Hash}");

// 录像和检查点分别保存。让一个全新的原生实例从录像里读出局号、角色，再恢复第 99 帧。
byte[] recording = authority.CaptureReplay().Serialize();
DuelReplay tape = DuelReplay.Deserialize(recording);
using var playback = new DuelCorePipe(tape.DuelId, tape.FirstRole, tape.SecondRole);
Check(tape.FrameCount == 111 && playback.Snapshot.Frame == 0 &&
    playback.TryRestoreCheckpoint(checkpoint99) && playback.Snapshot.Frame == at99.Frame &&
    playback.Snapshot.Hash == at99.Hash, "新内核已恢复到录像里的同一个第 99 帧");
Console.WriteLine($"RESTORE frame={playback.Snapshot.Frame} hash={playback.Snapshot.Hash} tapeFrames={tape.FrameCount}");

// ReplayInto 自带逐帧哈希和命中检查。回调确认第一条是 100，共续跑 12 条。
int replayed = 0;
tape.ReplayInto(playback, snapshot =>
{
    Check(snapshot.Frame == 100 + replayed, "录像从检查点的下一帧开始逐条执行");
    if (snapshot.Frame == 110)
    {
        Check(snapshot.FirstY == 0 && snapshot.Hash == 1844864042, "录像里的第 110 帧仍然是空帧");
    }
    replayed++;
});
Check(replayed == 12 && playback.Snapshot.Frame == 111 &&
    playback.Snapshot.FirstY == expected111.FirstY && playback.Snapshot.Hash == expected111.Hash,
    "录像、补帧和实时权威在最后一帧对上");
Console.WriteLine($"REPLAY from=100 to={playback.Snapshot.Frame} count={replayed} " +
    $"y={playback.Snapshot.FirstY} hash={playback.Snapshot.Hash}");

// 做一次反例。把真正的 C# 画面快照拷成字节，只用来检查存档恢复入口会不会接收它。
DuelSnapshot picture111 = playback.Snapshot;
byte[] pictureBytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(new[] { picture111 }.AsSpan()).ToArray();
bool pictureAccepted = playback.TryRestoreCheckpoint(pictureBytes);
Check(pictureBytes.Length == 100 && !pictureAccepted && playback.Snapshot.Equals(picture111),
    "画面值不能恢复成内核状态，拒绝后仍保留第 111 帧");
playback.Append(112, 0);
int rise = playback.Snapshot.FirstY - picture111.FirstY;
Check(rise == 472 && playback.Snapshot.FirstY == 1012, "即使下一帧没按跳，原来的垂直速度仍会接着把角色带高");
Console.WriteLine($"PICTURE bytes={pictureBytes.Length} accepted={pictureAccepted} nextF112Y={playback.Snapshot.FirstY} rise={rise}");
Console.WriteLine("PASS: catch-up and checkpoint replay match authority at F111");
```


🧩 **权威推进和断线暂停。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (!_networked || side < 1 || side > 2)
{
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return;
}
// 保存本步得到的 &，下面的计算或调用以它为输入。
_readyMask &= ~(1 << (side - 1));
// 把这次席位输入封为正式帧，之后按封好的内容复算。
_nextSeal = 0;
// 保存本步得到的 other，下面的计算或调用以它为输入。
int other = 2 - side;
// 保存本步得到的 otherSequence，下面的计算或调用以它为输入。
int otherSequence = _networkInputs[other].Sequence;
// 清理本轮不再保留的暂存，防止旧值混入下次。
Array.Clear(_networkInputs, 0, _networkInputs.Length);
```

[原始源码 · DuelFrames.cs 第 328–336 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L328-L336)

#### 补帧和续跑共用同一段正式历史

1. **联网补帧用现成的第 99 帧。** 权威存着已经执行的整帧记录。`afterFrame=99` 收到的第一条是第 100 帧，编号用 `afterFrame + i + 1` 还原。前 11 条是 `0`，也要各算一次。最后一条才是 `34`。补完先确认权威、黑端、白端都在第 111 帧，再比较高度和哈希。 [每包最多带 64 条历史](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L98-L104) · [记录在原生执行成功后写入](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L362) · [正式客户端从连续游标接着算](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L610-L638)
2. **录像续跑先用检查点把新内核恢复到第 99 帧。** 练习把两份材料放在内存。`SaveCheckpoint` 保存当时的完整内核状态，`CaptureReplay().Serialize()` 保存局号、角色和已经执行的 111 条整帧。读回录像后，用同局同阵容创建新内核并恢复检查点。`ReplayInto` 先对第 99 帧的哈希，再从第 100 帧开始，每算一条就核对这条的哈希与命中数值。回调数出来正好执行了 12 条。 [独立导出检查点和录像](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L175-L185) · [录像实际写入的字段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L79-L110) · [对上恢复帧才从下一条续跑](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L177-L204)
3. 📸 **画面快照记下这一帧的结果，存档还要保存会影响下一帧的状态。** 第 111 帧黑方高度是 540。这个高度看不出角色正在上升还是下落。内核下一步先用垂直速度更新高度，再按重力改速度。实跑给录像内核的第 112 帧一个空输入，黑方还是往上走了 **472**，到了 **1012**。垂直速度、完整随机状态等资料保存在检查点里。画面快照里的哈希也只是对账用的指纹。练习把 C# 的 `DuelSnapshot` 值拷成 100 字节当作反例，恢复接口拒绝了它，已经算完的第 111 帧仍然可用。角色拍照时可以定格，重力续跑还得知道速度。 [C# 解出的可见字段](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L270-L279) · [检查点写角色的垂直速度](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L45-L55) · [检查点写完整随机状态](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelCheckpoint.cpp#L142-L163) · [下一帧按垂直速度推进高度](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L98-L110) · [恢复入口校验长度并产出基线](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L199-L222)


🧩 **对上恢复帧才从下一条续跑。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 保存本步得到的 onFrame，下面的计算或调用以它为输入。
public void ReplayInto(DuelCorePipe target, Action<DuelSnapshot>? onFrame = null)
{
    // 先确认下一步要用的实例或数据是否实际取得。
    if (target == null)
    {
        // 报告本次具体错误，这条路径不继续走。
        throw new ArgumentNullException(nameof(target));
    }
    // 保存本步得到的 cursor，下面的计算或调用以它为输入。
    int cursor = target.Snapshot.Frame;
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (!string.Equals(target.DuelId, DuelId, StringComparison.Ordinal) || target.FirstRole != FirstRole ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        target.SecondRole != SecondRole || cursor < 0 || cursor > FrameCount ||
```

[原始源码 · DuelReplay.cs 第 179–187 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L179-L187)

#### 跑通以后对第 111 帧验收

✅ 保存 `Program.cs` 后，在练习目录里运行。换过 PowerShell 窗口时，先把 `$revGameSource` 设成同版 RevGame 的源码根目录。实测使用 Windows x64、.NET 8 和仓库里的 RevGameCore，终端脚本直接调用权威类，模拟准备、收发和断线通知的顺序。

<!-- tutorial:duel111-recovery-run -->
```powershell
dotnet run --project Duel111.csproj -c Release "-p:RevGameRoot=$revGameSource"
```

<!-- tutorial:duel111-recovery-output -->
```text
F0 bytes=432 X=-1700/1700 HP=300/300
READY t=650 mask=1 F0 | t=749 mask=3 F0
F1 t=750 frames=[0] y=0 energy=1/1 hash=1413719097
HOLD black=99 y=0 hash=1713067183 checkpoint=432
ARRIVE t=6210 authority=110 black=99 dropped=11
DISCONNECT t=6300 ready=2 authority=111 black=99
CATCHUP after=99 range=100..111 count=12 last=34 y=540 hash=2038915718
RESTORE frame=99 hash=1713067183 tapeFrames=111
REPLAY from=100 to=111 count=12 y=540 hash=2038915718
PICTURE bytes=100 accepted=False nextF112Y=1012 rise=472
PASS: catch-up and checkpoint replay match authority at F111
```

先看 `CATCHUP` 和 `REPLAY` 的范围都是 **100～111**。再看两条输出的黑方高度 **540**、第 111 帧哈希 **`2038915718`** 都与权威一致。`RESTORE` 的第 99 帧哈希 **`1713067183`** 对上了 `HOLD`。最后 `PICTURE` 报 `accepted=False`，这是反例按预期未被接纳。


🧩 **录像实际写入的字段。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    writer.Write(frame.Hash);
    // 通过 Write 执行这一层的动作；顺着实参查输入来自哪里。
    writer.Write(frame.FirstHit);
    // 通过 Write 执行这一层的动作；顺着实参查输入来自哪里。
    writer.Write(frame.SecondHit);
}
// 通过 Flush 执行这一层的动作；顺着实参查输入来自哪里。
writer.Flush();
// 通过 Write 执行这一层的动作；顺着实参查输入来自哪里。
writer.Write(Checksum(output.GetBuffer(), (int)output.Length));
// 通过 Flush 执行这一层的动作；顺着实参查输入来自哪里。
writer.Flush();
// 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
return output.ToArray();
```

[原始源码 · DuelReplay.cs 第 103–110 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelReplay.cs#L103-L110)

## 13 两台机器不同步，第一步查什么


🧩 **导出内核检查点。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 得到或使用带有正确版本与帧号的状态恢复点。
int size = GameCore_SaveCheckpoint(_handle, null, 0);
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (size <= 0 || size > MaxCheckpointBytes)
{
    // 报告本次具体错误，这条路径不继续走。
    throw new InvalidOperationException("决斗检查点大小无效或仍有待消费帧。");
}
// 得到或使用带有正确版本与帧号的状态恢复点。
var checkpoint = new byte[size];
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (SaveCheckpoint(checkpoint) != size)
{
    // 报告本次具体错误，这条路径不继续走。
    throw new InvalidOperationException("决斗检查点保存失败。");
}
```

[原始源码 · DuelCorePipe.cs 第 228–237 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L228-L237)

### 13.1 先问「哪一份状态、哪一个时刻」

🕵️ 先把报告写成一句能核对的话。**「黑方第 80 帧的确认指纹和权威第 80 帧不同」**比「我这边画面怪怪的」更容易解决。预测的 81 帧、正式的 80 帧和播放进度 78.5 都可能同时存在。判断规则有没有分歧时，只拿**同一局、同一逻辑帧的确认值**。单纯画面恰好晚播一点，去查画面播放头、网络收到最新帧的时间和预测启用状态。客户端确认日志里也是两个值不同，再往下钻。

如果两边都在不断请求 11，但只有 12 往后到，先修连续补帧。若原生回执帧号正确，指纹却变了，才查开局与规则。若确认指纹始终一样，摄像机或命中特效时机不同，就沿显示快照、插值、表现事件游标找。入口不同，排查要看不同的数字。下面是一份可以照填的问题记录。

| 问题记录 | 需要的原始值 |
| --- | --- |
| 在查哪场 | 对局标识、黑白角色、连接模式、规则指纹、内核协议、原生产物版本与目标架构 |
| 查比较的同一步 | 上一个一致样本和第一个不一致样本，双方帧号与两边的哈希 |
| 查到没到 | 权威已执行上界、本机已消费上界、回包起点、这包带回了几条 |
| 查哪份按键生效 | 实际封口的原始整帧输入、解开的黑白输入、收到的输入序号和对应回执帧 |
| 查规则哪一步先变 | 变化前后的位置、高度和速度、动作与年龄、能量、受击、命中和随机状态 |


🧩 **双 Ready 设置首帧时间。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
else if (request.operation == Input && _readyMask == 3 && Snapshot.Result == 0)
{
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (!DuelCorePipe.ValidInput(request.input) || request.inputFrame < 1 ||
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        (!_networked && request.inputFrame > Frame + 1))
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return new DuelReply { error = "决斗输入帧不在接收窗口。" };
    }
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (_networked)
```

[原始源码 · DuelFrames.cs 第 243–250 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L243-L250)

### 13.2 用一次完整重演挤出第一处差异

🔍 拿「40 对、80 错」继续做。先固定同一份开局和整帧记录。尽量取两个端在 41～80 帧**实际喂入**的包，两边连号逐条比较。只拿权威导出的录像重跑一遍，能检查规则，却可能错过某个客户端把第 47 帧的高低位读反了。保存原始包，再做一次「两端都喂权威原件」能回答另一件事：**输入一致后，规则是否还会分歧**。如果实际喂入的第 47 帧不同，而权威原件在两个端都能得到一致结果，优先查第 47 帧输入的编码、解码或谁改包了。

如果第 47 帧两端收到的输入相同，找第 46 帧的完整逻辑状态，再跑第 47 帧。一次只打开一段记录，依次比「两席移动以后」「重算朝向以后」「收集命中以后」「统一扣血以后」。例如第 46 帧高度相同、垂直速度不同，继续往前找第一次改变速度的那一步。如果状态到第 47 帧移动完都一样，收集命中时只有白席不同，就查两席位置、招式范围、动作年龄、层高和硬直。拿相同输入把原始错误复现出来之后，再动一个公式。**从完整流程缩到一帧，再缩到一个阶段、一个字段，修完之后把原来的触发条件留进回归测试。**

🔬 这是一套能反复使用的测法。**控制变量法（一次只变一个条件）**可以先固定同一二进制、开局和整帧，仅延后一条跳跃回包，观察回执和预测是否正确。**对照法（用一份已知正确的运行做参照）**可以同时看权威、确认副本和关闭预测的画面。**故障注入（有意制造一个可重复的错误来检验防护）**可以在开发模式改坏一个对账值，看看双方是否都报告预定帧。**回归验证（修复后重新跑原来会失败的输入，再跑常见正常路径）**让你知道这次修的是根因，且没有顺手把原来的正确行为改坏。记录每次改变的条件、输入、输出和失败的帧。「我连打三场都挺顺」没有提供能继续定位的帧号。

**RevGame 源码节选（片段）** · [PipeChecks.cpp 第 480～509 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L480-L509)

```cpp
    Check(GameCore_Write(first, config.data(), int(config.size())) == 1);
    Check(GameCore_Write(second, config.data(), int(config.size())) == 1);
    // 在首帧缺失时先投帧 2，拒绝后仍能从帧 1 开始。
    auto gap = Encode(std::array<int32_t, 5>{WireVersion, 2, 2, 0, 0});
    Check(GameCore_Write(first, gap.data(), int(gap.size())) == -1);
    DisplayBytes left{}, right{};
    for (int frame = 1; frame <= 128; ++frame)
    {
        auto input = Encode(std::array<int32_t, 5>{WireVersion, 2, frame, frame == 1 ? (JumpInput | 2) : frame < 11 ? 2 : 4, frame < 11 ? 1 : 12});
        Check(GameCore_Write(first, input.data(), int(input.size())) == 1);
        Check(GameCore_Write(second, input.data(), int(input.size())) == 1);
    }
    auto excess = Encode(std::array<int32_t, 5>{WireVersion, 2, 129, 0, 0});
    // 两个环的容量是固定的。第 129 帧遇到背压后保留原包，消费完再提交。
    Check(GameCore_Write(first, excess.data(), int(excess.size())) == 0);
    Check(GameCore_Read(first, left.data(), 1) == -1);
    for (int frame = 1; frame <= 128; ++frame)
    {
        Check(GameCore_Read(first, left.data(), int(left.size())) == int(left.size()));
        Check(GameCore_Read(second, right.data(), int(right.size())) == int(right.size()));
        Check(left == right && left[0] == frame);
        // 字节偏移 68 对应黑方高度的低位；首帧跳跃不能仍然贴地。
        if (frame == 1)
        {
            Check(left[68] != 0 || left[69] != 0);
            // 额外覆盖第一帧黑方起跳后的高度和隐藏垂直速度。
            Check(ReadWord(left.data() + 64) == 0x63ada13fu);
        }
    }
    Check(GameCore_Write(first, excess.data(), int(excess.size())) == 1);
```

这段测试同时考两个层面。它先故意发跳号整帧，检查返回非法。接着让第一个实例的队列装满，再核对满时返回 0。最后逐条读两个实例，比较完整输出，确认满队列和短缓冲都没吞掉某帧。这样还没拉起服务器，就能知道原生入口的「不中断、不重算、不丢单」是否真的成立。


🧩 **PipeChecks.cpp 第 480～509 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
    // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
    Check(GameCore_Read(second, right.data(), int(right.size())) == int(right.size()));
    // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
    Check(left == right && left[0] == frame);
    // 字节偏移 68 对应黑方高度的低位；首帧跳跃不能仍然贴地。
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (frame == 1)
    {
        // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
        Check(left[68] != 0 || left[69] != 0);
        // 额外覆盖第一帧黑方起跳后的高度和隐藏垂直速度。
        // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
        Check(ReadWord(left.data() + 64) == 0x63ada13fu);
    }
}
```

[原始源码 · PipeChecks.cpp 第 499–508 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L499-L508)

### 13.3 用真实测试把主要故障都过一遍

**RevGame 源码节选** · [Program.cs 第 50～93 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L50-L93)

```csharp
    private static void CheckLateJumpAndRollback()
    {
        const string id = "prediction-late-jump";
        using var authority = new DuelAuthority(id);
        using var replica = new DuelCorePipe(id);
        using var prediction = new DuelPrediction(id, black: true);
        ReadyBoth(authority);
        authority.AdvanceNetwork(50);
        Apply(replica, prediction, Exchange(authority, 1, DuelAuthority.Read, 50));
        int firstHash = replica.Snapshot.Hash;

        int jumpRight = DuelCorePipe.Jump | 2;
        Check(prediction.TrySample(jumpRight, 0, out var early) && early.Y > 0 && early.X > replica.Snapshot.FirstX,
            "本机在跳跃发出前立即使用原生试算位移");
        prediction.RecordSent(1, jumpRight);
        Check(replica.Snapshot.Frame == 1 && replica.Snapshot.Hash == firstHash && replica.Snapshot.FirstY == 0,
            "预测没有污染已确认原生副本");

        authority.AdvanceNetwork(100);
        Apply(replica, prediction, Exchange(authority, 1, DuelAuthority.Read, 100, after: 1));
        Check(prediction.RollbackCount == 1 && prediction.MotionCorrections == 1 && prediction.PendingCount == 1,
            "同号空帧触发回滚，未确认点按保留");
        Check(prediction.TrySample(2, 0, out var replayed) && replayed.Y > 0,
            "回滚从完整检查点重演尚未确认的跳跃");

        // 权威刚收包尚未封口。旧帧回执和重复请求都不能让这个跳跃执行第二次。
        var staged = Exchange(authority, 1, DuelAuthority.Input, 125, after: 2, sequence: 1, packed: jumpRight);
        Check(staged.inputAckFrame == 2 && staged.inputAckSequence == 0 && staged.frames.Length == 0,
            "收包不等于权威确认");
        authority.AdvanceNetwork(150);
        var confirmed = Exchange(authority, 1, DuelAuthority.Input, 160, after: 2, sequence: 1, packed: jumpRight);
        Apply(replica, prediction, confirmed);
        Check(confirmed.inputAckSequence == 1 && prediction.PendingCount == 0 && replica.Snapshot.FirstY > 0,
            "仅封口回执裁剪输入");
        Check(!prediction.Rebase(replica, staged, 0) && prediction.AnchorFrame == 3, "旧回执不可把预测基线拉回");
        Check(prediction.TrySample(2, 0, out var flying) && flying.Y > replica.Snapshot.FirstY,
            "检查点保留垂直速度，可在空中按原生物理续算");

        authority.AdvanceNetwork(200);
        var next = Exchange(authority, 1, DuelAuthority.Read, 200, after: 3);
        Apply(replica, prediction, next);
        Check((next.frames[0] & DuelCorePipe.Jump) == 0 && replica.Snapshot.Hash == authority.Snapshot.Hash &&
            prediction.RollbackCount == 1, "重复包不重跳，空中重演与下一权威整帧一致");
    }
```

🧪 这段 C# 测试把时钟直接设到 50、100、125、150 等毫秒，可以每次造出同一个迟到现场。抓三个判断就能读懂。第一，预览有高度，正式副本还是第 1 帧的地面位置。第二，权威到了 100 毫秒又给了一帧空输入，本机记了一次回滚，仍保留尚未确认的跳跃。第三，125 毫秒刚收到输入时回执还停在旧序号。150 毫秒真的封进一帧后，才把待重演记录删除。末尾再重复交同一输入，下一帧没有第二次起跳。这个例子用内存里的权威和 C# 入口复现弱网顺序，时间参数可重复。

开发态进 Unity 时，可用 RevMCP（用来发现和调用项目实际测试接口的开发工具）先运行 `rev_discover` 选出本项目，再查看正常注册的诊断。`pvp.duel-state` 能读当前场景、准备状态和原生快照。`pvp.duel-lan-hash-check` 验证两个 UTP（Unity 的网络传输层）实例能完成局域网对账。`pvp.duel-lan-hash-mismatch-check` 把白方第一个样本的一个位改掉，验两边都报告分歧。`pvp.duel-recovery-check` 在隔离实例中核对本地人机检查点与封帧历史。正式记录应同时保存调用的场景、两席状态、预期帧和实际帧。 [项目实际注册的诊断入口](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAutomation.Duel.cs#L85-L109)


🧩 **Program.cs 第 50～93 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
    Check(!prediction.Rebase(replica, staged, 0) && prediction.AnchorFrame == 3, "旧回执不可把预测基线拉回");
    // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
    Check(prediction.TrySample(2, 0, out var flying) && flying.Y > replica.Snapshot.FirstY,
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        "检查点保留垂直速度，可在空中按原生物理续算");

    // 通过 AdvanceNetwork 执行这一层的动作；顺着实参查输入来自哪里。
    authority.AdvanceNetwork(200);
    // 保存本步得到的 next，下面的计算或调用以它为输入。
    var next = Exchange(authority, 1, DuelAuthority.Read, 200, after: 3);
    // 通过 Apply 执行这一层的动作；顺着实参查输入来自哪里。
    Apply(replica, prediction, next);
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    Check((next.frames[0] & DuelCorePipe.Jump) == 0 && replica.Snapshot.Hash == authority.Snapshot.Hash &&
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        prediction.RollbackCount == 1, "重复包不重跳，空中重演与下一权威整帧一致");
}
```

[原始源码 · Program.cs 第 84–93 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L84-L93)

### 13.4 怎样在自己的电脑跑本篇同款检查

要单独核对开局和晚到右跳，先跑本页两文件的练习。下面的 CMake 和 C# 命令则会重编内核，再运行项目已有的预测、回滚等检查。 [用第 111 帧右跳跑一场 RevGame 决斗](#用第-111-帧右跳跑一场-revgame-决斗)

✅ 本篇在 Windows x64 用固定源码版本新编了内核。原生 `DuelPipe` 测试 1/1 通过。C# 端用这次编好的 DLL 通过了晚到跳跃、回滚、锚点哈希、缓冲攻击、重包、追帧、锚点过期、重连及日志溢出等用例。此外，把文中 MiniDuel 和 Python 哈希练习从 Markdown 代码块取出分别执行，两份输出都与教程一致。**这组数据验证离线规则、字节接口和输入时序。** 真正的双端网络、移动端和 WebGL 插件运行各自需要对应环境的证据。

💻 有同版源代码、CMake、Visual Studio C++ 工具链和 .NET 8 SDK（编译和运行这份 C# 检查所用的工具包）或兼容版本时，在仓库根目录执行下面的 PowerShell。目录放到系统临时目录的独立子目录。`Copy-Item` 那一行让 C# 测到的是刚编好的本机库。C# 检查项目平时也可以从 Unity 插件目录复制一份已有的库。你可以在复制前后用 `Get-FileHash` 核对目标文件确实是这次编好的版本。

```powershell
$lessonRoot = Join-Path $env:TEMP ('RevGameFrameSync-' + [guid]::NewGuid().ToString('N'))
$nativeBuild = Join-Path $lessonRoot 'native'
$managedOut = Join-Path $lessonRoot 'managed'

cmake -S RevGame_Client/RevGameCore -B $nativeBuild -G "Visual Studio 17 2022" -A x64
cmake --build $nativeBuild --config Release
ctest --test-dir $nativeBuild -C Release --output-on-failure

dotnet build tools/DuelPredictionChecks/DuelPredictionChecks.csproj -c Release -o $managedOut
Copy-Item (Join-Path $nativeBuild 'Release/RevGameCore.dll') (Join-Path $managedOut 'RevGameCore.dll')
dotnet (Join-Path $managedOut 'DuelPredictionChecks.dll')
```

按顺序看每条命令的退出结果。原生检查的摘要应出现 `DuelPipe` 通过。C# 输出应出现 `DUEL_PREDICTION_PASS`。第一条失败时先处理它。例如 C# 无法找到动态库，查目标目录和架构。若原生测试在读输出时失败，打印提交的帧号和实际返回值。见到两份确认指纹不同，再按 13.2 的流程对字段。把每一次改动的「输入、输出、第一处差异」写进日志，下一位同事也能接着你查。


🧩 **Program.cs 第 50～93 行。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 通过 AdvanceNetwork 执行这一层的动作；顺着实参查输入来自哪里。
    authority.AdvanceNetwork(200);
    // 保存本步得到的 next，下面的计算或调用以它为输入。
    var next = Exchange(authority, 1, DuelAuthority.Read, 200, after: 3);
    // 通过 Apply 执行这一层的动作；顺着实参查输入来自哪里。
    Apply(replica, prediction, next);
    // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
    Check((next.frames[0] & DuelCorePipe.Jump) == 0 && replica.Snapshot.Hash == authority.Snapshot.Hash &&
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        prediction.RollbackCount == 1, "重复包不重跳，空中重演与下一权威整帧一致");
}
```

[原始源码 · Program.cs 第 88–93 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/tools/DuelPredictionChecks/Program.cs#L88-L93)

### 13.5 真实项目是怎么一路长到现在的

🗂️ 和上面的教学路线对照，RevGame 的提交历史能串起几个落地节点。11 月 7 日先接入围棋切进的原生决斗。次日补定点数学、随机和伤害结算。11 月 10 日把权威时钟从操作和画面解开，同日加入预测与回滚。11 月 12 日把双人选角、同步加载的开局门补上。11 月 14 日把服务器决斗权威迁到 Battle。11 月 21 日接上 WebGL 原生决斗。教学先让你在空文件夹里亲手体验一次每个契约，再重走这些接线。 [首次接入原生决斗](https://github.com/Yokino337088/RevGame/commit/deb105800a2edf49d691a9335a47f27921d4df4b) · [完善确定性和判伤](https://github.com/Yokino337088/RevGame/commit/22ccba98d260b3c7285d02b7ee3e4785c9b466db) · [独立权威时钟](https://github.com/Yokino337088/RevGame/commit/4e12875abc2c35de5c197a64c152391ddc1c16d8) · [预测回滚](https://github.com/Yokino337088/RevGame/commit/5e76f40a1a43b7c3e0e858c86b39dd6e8a8fbb2b) · [选角与加载](https://github.com/Yokino337088/RevGame/commit/391bae6457ce37b3511ad79a4f07e50f0005d94c) · [迁移到 Battle](https://github.com/Yokino337088/RevGame/commit/52194c20fec57158b272a908c5c5a6960ace7c38) · [WebGL 接入](https://github.com/Yokino337088/RevGame/commit/578eae45e67e4bb09490b42c8ae31fea033222e7)


🧩 **计算成功后写入历史。** 对同一目标核对是否命中、生命差值和该次回执。

```csharp
            // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
            if (DebugNoDamage)
            {
                // 保存本步得到的 |，下面的计算或调用以它为输入。
                packed |= DuelCorePipe.NoDamageFrame;
            }
// 此行区分适用的编译路径。
#endif
            // 通过 Append 执行这一层的动作；顺着实参查输入来自哪里。
            _judge.Append(Frame + 1, packed);
            // 通过 Add 执行这一层的动作；顺着实参查输入来自哪里。
            _frames.Add(new DuelReplayFrame(packed, Snapshot));
            // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
            return packed;
        }
```

[原始源码 · DuelFrames.cs 第 355–363 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L355-L363)

## 14 总结从零实现一套帧同步

🛠️ **从一张能独自算对的棋盘开始，每一层跑通再接下一层。** 把自己当成刚接手一个空工程的人，可以把下面八步当成第一个迭代清单。每做完一项，留下一个能反复执行的验收结果。

1. **先写开局契约和第一步。** 定义对局标识、黑白顺序、起点、规则、步长和种子。写一个世界类，只有创建状态、执行整帧和读输出三个动作。第一份整帧可以只带左右移动。给这张工作单写正经编号，第 11 帧还在路上，第 12 帧就先排队。给这张工作单写正经编号，第 11 帧还在路上，第 12 帧就先排队。验收用两份独立世界读同一组三帧，完整对照位置和血量。乱送第 2 帧，两份都应该拒绝。
2. **把真实规则逐个搬进内核。** 加定点坐标、朝向、跳跃、攻击起手和受击，沿着双方先读取、下一阶段统一提交的顺序写。先做「同帧互击」和「角色擦肩换边」两个小场景，再扩到连招、超时和终局。验收时记录每帧状态。改判伤前后只改一个公式，定位分歧用阶段日志。
3. **把世界接到宿主。** 做创建和销毁的句柄，定义开局包、整帧包和输出包，用固定宽度和次序写出。C# 先写一帧、读一帧，至少检查帧号、输出长度和返回码。用同一条输入各走一次原生测试与 C#。两边的输出对齐后，再接 Unity 的按钮及 HUD。
4. **立一个真正的权威和两个确认副本。** 选好谁执哨，做好座位、协议、准备和帧钟。每席写邮箱，权威取两席材料、执行这一步、记录历史。两个客户端从同一个编号后拉历史，连续执行。把一条消息故意重复，把第 11 帧故意丢一轮，验证仍能按 10、11、12 的顺序每条只算一次。权威没到点、两边没就绪时分别验证。
5. **让画面先能读快照。** 独立播放器从确认的两张图里插值，离散事件依序消费。两个客户端改成不同的渲染帧率，再核对同一逻辑帧。看报表里场景显示是否平滑，和规则算错在哪一帧，分别记录。现在就能交付一版能玩的确认链。
6. **接着写快照检查点和确定性回放。** 打包所有会影响未来状态的字段，先校验再一次恢复，用同一局第 40 帧续跑后半段。对照从零跑完的每一条哈希和命中数字，故意改坏一个字节，确认恢复被拒且旧状态还能用。有了这条回放，稍后回滚就有同一个基础能力。
7. **只给本机运动加可关闭的预测。** 用另外一个世界，最多向前试算一小窗，用同号回执建立锚点，重演尚未确认的输入。先造一次迟到的跳跃，再造连续丢包、过期和挂起的招式。验收要求「预测快一点、关掉也能打」，且伤害、血条、结局照旧只读取确认结果。
8. **接全对账、重连和各端验收。** 逐帧离线核对完再使用网络采样。做一次错误哈希和一次连接更换，证明定位得出缺帧和首个分歧。分别跑目标桌面、移动和 Web 构建，验证原生链接、同一份指令重演和实际网络。保留测试输入、出错帧和可回放片段，以后修一个规则就有地方重跑。

🎯 给自己交个小作业。空文件夹建第一份 `MiniDuel`，让两份世界每帧相同。再把三个输入从硬编码变成三行可保存的记录。接着故意少给一行，修到只在补齐后继续。最后加一个状态指纹、存一下结果再重跑。做到这里，你已经亲手打通了 RevGame 帧同步里最重要的一圈。**下一次改跳跃、加角色或换一条网络线时，你手里会有同一份开局、同一串整帧和一套定位到具体逻辑帧的办法。**

🧩 **到点取两席输入并固定步进。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    Seal(_networkInputs[0].Take(before, black: true), _networkInputs[1].Take(before, black: false));
    // Take 先消费按钮，Seal 成功后再发布回执。连续帧与回执由同一宿主线程按这个顺序写入。
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    _sealedInputs[0] = _networkInputs[0];
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    _sealedInputs[1] = _networkInputs[1];
    // 把这次席位输入封为正式帧，之后按封好的内容复算。
    _nextSeal += DuelConfig.FrameMs;
}
// 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
if (now >= _nextSeal)
```

[原始源码 · DuelFrames.cs 第 312–318 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L312-L318)
