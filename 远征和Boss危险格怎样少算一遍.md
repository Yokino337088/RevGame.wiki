🎮 **远征弹出一片 4×4 的危险区，只需要找 16 个格子。** 改动前，画面要把整张 9×9 棋盘的 81 格挨个问一遍。Boss 一道横竖交叉的光束落下来，棋格波浪和地面网格又分别问了一遍「打到了哪儿」。有时候 CPU 忙，是我们把同一个问题问了两遍。

🧪 **普通远征先圈出矩形再找格子，Boss 则让两种画法共用同一份覆盖。** Android 可以用 Burst 加快这份计算，WebGL 用普通 C# 走相同的少算路线。实际测完才决定要不要派 Jobs。对这张 81 格的棋盘，分行派任务反而更慢。

[《性能优化》](https://github.com/Yokino337088/RevGame/wiki/攻坚-性能优化) → [《通用》](https://github.com/Yokino337088/RevGame/wiki/通用性能优化) → [《远征 Boss 战》](https://github.com/Yokino337088/RevGame/wiki/远征Boss战)

## 🎮 先看懂两种危险格

🟪 在第六章普通回合落子、开战，打开一次区域波动，就能看到 [4×4 紫色危险格](media/campaign-boss-geometry-20261208/campaign-region.png)。再看 [第六章十字天罚命中](media/campaign-boss-geometry-20261208/boss-impact.png)，亮的是横竖两条线。**区域波动要回答「给定矩形，棋盘内有哪些格」，十字天罚要回答「按这一招的规则，哪些格会亮」**。先数清画面上的格形，再去看 Jobs 的快慢，才知道两条路线有没有把工作量偷偷改掉。可重复的 GM 操作在文末。

♟️ 本文用「覆盖」表示某次表现占用了哪些格子。预警先告诉玩家去哪儿躲，命中再播当前一段的效果。Boss 招式可能分几段，一个格子可以在预警时亮一次，后来只在对应段上播命中。**这张格子表供表现层使用，战斗服务按原规则决定实际扣血。**

## 🧭 三个平台，各能在哪一步出力

🧠 **Jobs 管怎么分活，Burst 管数值代码怎么编译，渲染线程管引擎的图形命令。** 工作线程能算坐标和范围。主线程继续拿着棋盘对象、材质和网格，按原时机提交给引擎。先分清这三份工作，才知道一张卡顿图里该量哪里。 [Unity Job System](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Unity.Jobs.IJobParallelFor.html) · [Burst 1.8](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/index.html) · [Unity 渲染线程模式](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.RenderingThreadingMode.html)

| 目标 | RevGame 这次使用的做法 | 证据到哪一步 |
| --- | --- | --- |
| Windows | 远征剪矩形，Boss 共用覆盖后由 Burst 直接编译数值计算 | Windows Editor、DX11、正式 PC 资源包下实测。回执确认实际执行了 Burst 版本 |
| Android | 同样剪矩形和共用覆盖。支持 Burst 的构建走直接计算；开发包可用诊断实测 Jobs 的交叉点 | Unity Burst 1.8 支持 Android ARM 的提前编译。覆盖代码通过 Android 宏分支编译，真机时间与温度等待同版包实测 |
| WebGL | 用相同的 C# 数值公式生成覆盖，靠缩小遍历和复用结果省时间 | Unity 2022.3 的 Web Player 只有一条 C# 线程。WebGL 宏分支通过源码编译，C# 路线也在 Editor 跑了等价和计时测试 |

📌 项目锁定的是 **Unity 2022.3.15f1c1 与 Burst 1.8.11**。Web Player 的原生 C/C++ 线程设置另有用途，这个版本的 C# Jobs 不能靠它获得后台并行。仓库的 `webGLThreadsSupport` 为 0。Android 的引擎多线程渲染已经开启，移动端的 Jobs 收益还取决于同版游戏在真实设备上的负载、核心调度和发热。 [Unity 2022.3 Web 技术概览](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-technical-overview.html#multithreading-support) · [Burst 1.8 Android 构建支持](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/building-projects.html) · [本项目平台设置](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/ProjectSettings/ProjectSettings.asset)

## 🟪 普通远征，先把矩形裁到棋盘里面

![普通远征真实区域波动的 4×4 紫色危险格](media/campaign-boss-geometry-20261208/campaign-region.png)

🔎 **“没有调查，没有发言权”**。区域预警事件已经给了左下角和方形边长，正式棋盘也是按行加载格子的。假如预警从左起第二列画 4 列，前面的 1 列和后面的 4 列都没有必要逐个打开。把矩形和棋盘求交集，再按行直接下标访问。

📐 **裁边只决定这次访问哪些格子，原点继续决定动画延迟。** 假设区域从 `(-1, 2)` 开始，棋盘最左可见格 `(0, 2)` 在原区域里排第 1，仍应该晚一个格距才亮。如果裁完把它重编号成第 0，边上的波浪会提前启动，外轮廓也会多画一条线。 [区域裁边与实际入队代码](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Feedback/BoardView.CombatPacing.cs#L34-L74)

🔢 具体算一遍。左下角 `(-1, 2)`、边长 4 并入 9×9 棋盘后，访问的 x 为 0～2、y 为 2～5，共 12 格。格 `(0, 2)` 的原区域列号是 `0 - (-1) = 1`，行号是 0。若预警等待 1.5 秒、每格隔 0.05 秒，它的请求延迟就是 1.55 秒。它也不满足左边高亮的 `localX == 0`，所以不会凭空多出一条边。

```csharp
int left = Mathf.Clamp(info.Origin.X, 0, Consts.BoardSize); // 可访问的第一列夹在 0 到棋盘宽度内
int bottom = Mathf.Clamp(info.Origin.Y, 0, Consts.BoardSize); // 第一行同理
int right = (int)System.Math.Min((long)info.Origin.X + info.Size, Consts.BoardSize); // 从原点算右边界，先用 long 加，右边界不包含在范围内
int top = (int)System.Math.Min((long)info.Origin.Y + info.Size, Consts.BoardSize); // 上边界也不包含
return new RectInt(left, bottom, Mathf.Max(0, right - left), Mathf.Max(0, top - bottom)); // 没有交集时面积为零
```

🧩 上面是 `RegionWarningArea` 的裁边部分。函数入口先把边长不合法的请求当作空区域。下面才按行读画面对象。如果棋盘还在逐格加载，`_cells.Count - row` 会截住尚未加载的尾部。**裁的是访问范围，入队用的还是原坐标。** [面积检查和裁边源码](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Feedback/BoardView.CombatPacing.cs#L60-L72)

```csharp
RectInt area = RegionWarningArea(info); // 本次表演能在棋盘内看到的矩形
for (int y = area.yMin; y < area.yMax; y++) // 从下往上，右上界都不包含在范围内
{
    int row = y * Consts.BoardSize; // 找到这一行在格子列表里的起点
    int end = Mathf.Min(area.xMax, _cells.Count - row); // 只拿已加载的格子
    for (int x = area.xMin; x < end; x++)
    {
        int localX = x - info.Origin.X; // 用原区域列号判断轮廓和延迟
        int localY = y - info.Origin.Y; // 即使区域贴边，这个行号也保留原值
        Vector4 edges = new Vector4(localX == 0 ? 1 : 0, localX == info.Size - 1 ? 1 : 0,
            localY == 0 ? 1 : 0, localY == info.Size - 1 ? 1 : 0); // 标出原方形的四条外边
        float delay = info.WarningSeconds + (localY * info.Size + localX) * info.CellDelaySeconds; // 维持原传播顺序
        QueueHazardTile(_cells[row + x], delay, delay + .85f, edges); // 排这格的动画，伤害由战斗服务结算
    }
}
```

🎮 图中是第六章第 1 回合，按真实入口触发区域波动，回读到 **16 个正在播的危险格**。对完整 4×4 区域，候选访问 **81 → 16，减少 80.2%**。另用 **1,125 个**跨边界、中心点、空区域和不同尺寸的纯计算用例，逐格核对了是否选中以及原来的传播序号。实际入队和动画效果由实战截图与 16 格回执佐证。 [对照测试源码](https://github.com/Yokino337088/RevGame/blob/22b20cff7afa5bc53150cd3352df31d472651dfa/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/CampaignGroundGeometryChecks.cs)

## 🟨 Boss 一招两种画法，共用同一张格子表

| 第六章第 10 回合的真实预警 | 同一段十字天罚的实际命中 |
| --- | --- |
| ![十字天罚进入预警，横纵轨道开始亮起](media/campaign-boss-geometry-20261208/boss-warning.png) | ![十字天罚命中，横纵格网亮起](media/campaign-boss-geometry-20261208/boss-impact.png) |

🎬 **两个消费者要的是同一份几何。** 棋格波浪要知道哪些格子抬起来，批量网格要知道哪些格子画发光面。两边以前都扫 81 格问一遍技能公式。现在一段命中只算一次，再把覆盖快照同时交给波浪和网格。这里的快照只保存本次结果，异步取到的特效实例也拿着原先那份值。 [命中事件接线](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossSkills.cs#L102-L147) · [池回调与退出校验](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossSkills.cs#L187-L228)

```csharp
BossTileCoverage? coverage = info.Kind >= BossSkillKind.MeteorShower || BossSkillCatalog.IsSpecial(info.Kind)
    ? BossTileCoverageBuilder.Capture(info, false) : (BossTileCoverage?)null; // 几何招式只计算当前命中段
PlayBossBoardWave(info, coverage); // 发给同一段的棋格波浪
SpawnBossFx(info, false, coverage); // 按值带进池回调，晚些回来的实例仍读这次结果
```

🧮 **一格只存一个开关。** 一行 9 格就是 9 位，最低位表示最左一格。低位整数放行索引 0～6（63 位），高位整数放 7～8（18 位）。这是两枚整数大小的值，不需要为每招分配 81 个对象。预警把所有段的覆盖合在一起，某格中任一段就点亮一次；命中只读 `info.Index` 对应的段。三套既有命中公式仍由原来的几何模块提供，玩法照正式状态机结算。 [覆盖布局、查询输入和分段公式](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossTileCoverage.cs)

🔢 把一行的开关写成二进制，最右边是第 0 列。第 1 列亮是 `000000010`，第 4 列亮是 `000010000`，合在一起就是 `000010010`。`|`（按位或）让任一边的 1 留下来，重复点亮同一格也还是 1。十字天罚一横 9 格、一竖 9 格，交叉格只记一次，所以是 **9 + 9 − 1 = 17**。

```csharp
ulong lower = 0; // 前七行的开关，起点全关
ulong upper = 0; // 后两行的开关，起点也全关
for (int y = 0; y < Consts.BoardSize; y++)
{
    BossTileCoverage.PackRow(y, BuildRow(query, y), ref lower, ref upper); // 算一行，放进它固定的位段
}
return new BossTileCoverage(lower, upper); // 交给两种表现，同时保留行列顺序
```

🧩 真正判断某格是否会亮的是 `BuildRow`。预警把段范围设为 `[0, Count)`，命中设为 `[Index, Index + 1)`。以下是内层计算的正式摘录。 [查询与分段范围](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossTileCoverage.cs#L98-L112) · [内层几何源码](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossTileCoverage.cs#L159-L181)

```csharp
var cell = new BoardPos(x, y); // 在这一行找到当前受检格
for (int index = query.First; index < query.End; index++) // 段区间左边包含，右边不包含
{
    bool affected = query.Shape == Geometry.Expanded // 已从施法快照选出规则分支
        ? BossExpandedGeometry.Contains(query.Kind, query.A, query.B, query.C, query.Radius, index, cell) // 扩展几何用锁定的三个落点及半径
        : query.Shape == Geometry.Exclusive // 继续判断是否用专属几何
            ? BossExclusiveGeometry.Contains(query.Kind, query.A, query.B, query.C, query.Radius, index, cell) // 专属技能沿原有公式
            : BossPatternGeometry.Contains(query.Kind, query.Origin, query.OriginSize, plan, query.Radius, index, cell); // 普通图案还需要起点和身体大小
    if (affected) // 任一段覆盖该格
    {
        row |= 1 << x; // 第 x 列置 1，其它列维持原状
        break; // 同一格后续各段不用再查
    }
}
```

🔍 **读覆盖时把一行还原。** `Row(y)` 先选保存这一行的整数，再把那一行右移到最低 9 位，用掩码只取这 9 位。`Contains` 取目标列用按位与（`&`）询问对应开关。棋格波浪用它查一个格；地面网格按行取覆盖，整行是 0 可跳过。这两处沿相同的行列约定，获取对象回来的时候仍用当初那一份结果。 [行解包与单格查询](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossTileCoverage.cs#L29-L55) · [地面网格消费](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.Tiles.cs#L112-L152)

```mermaid
flowchart LR
    A["BossSkillInfo 锁定这次的位置与段号"] --> B["BossTileCoverageBuilder 调用既有几何公式"]
    B --> C["两枚整数保存本次覆盖"]
    C --> D["棋盘波浪查询受影响的格"]
    C --> E["地面网格按同一行列顺序出顶点"]
```

🎯 **这次对照逐格检查 522 组 Boss 施法快照。** 边缘、中央、多段预警和每段命中都覆盖到。第六章十字天罚的实际预警、命中分别读到 17 格，修改前后相同。一轮实战从本章十招跑到下一圈首招，11 条施法和对应音效都通过。回到大厅后格面批次归零，运行错误为 0。 [真实网格按行消费快照](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.Tiles.cs#L112-L152)

## 🧵 Android 能派 Jobs，为什么这次让 Burst 直接算

⚙️ **Burst 优化的是判断这一格是否受技能影响的数值代码。** 用静态直接调用，函数可以在当前 CPU 线程里完成。Unity Editor 里如果这段还没用上 Burst，仍能走托管版本。诊断的 `nativeCompiled` 来自函数内部的标记。下面的 `MarkManagedExecution` 只在托管路径执行，Burst 会省略它。这比只看菜单的开关更能确认当次跑了哪条路。 [实际编译入口](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossTileCoverage.cs#L123-L154) · [Burst 的直接调用机制](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/csharp-calling-burst-code.html)

```csharp
[BurstCompile] // Unity 能把这段纯数字函数编成机器码
internal static void BuildNative(in Query query, out BossTileCoverage coverage, out int compiled)
{
    int executed = 1; // 原生版本保留这个值
    MarkManagedExecution(ref executed); // 托管回退时才会改成 0
    coverage = Build(query); // 两条路都使用同一套范围计算
    compiled = executed; // 回执给测试夹具读
}
```

🧰 `Capture` 在主线程先把施法参数装成只含值的 `Query`，原生入口不需要再去找游戏对象。WebGL Player 的编译分支直接调用 `Build(query)`，Windows 或 Android 的这条代码路径尝试 `BuildNative`。Editor 选了 WebGL 作为构建目标时，它本身仍走 Editor 分支。要确认网页上走了哪里，应在实际 WebGL Player 的诊断回执里看。`nativeCompiled` 是这个测试调用的探针；是否有工作线程、是否用了引擎渲染线程是另外两项。 [正式分支](https://github.com/Yokino337088/RevGame/blob/4032d1c9b76793cf362bf6dd6aa4cc875b008a00/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossTileCoverage.cs#L115-L143)

🧩 为确认 Jobs 是否值得派，我们另做了**按行分工**的诊断。9 个行任务各写数组的一个下标，主线程等齐，再把各行打包。表里把派工、等待和回读全算进去。小棋盘的数字已经很快，9 行刚分好，串行 Burst 早算完了。**Jobs 的开销要算在整段里，单看工作线程里的循环会高估收益。** [同一输入的分行试验](https://github.com/Yokino337088/RevGame/blob/22b20cff7afa5bc53150cd3352df31d472651dfa/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/CampaignGroundGeometryChecks.cs)

🌐 WebGL 则在编译时选到同一个 `Build(query)` 的 C# 版本。它同样只算一份覆盖、同样剪小扫描范围。Android 的高密度无尽模式可以在开发包用已有 CPU Jobs 对照开关测实际收益，发布阈值要跟着目标设备的数据走。上一次 PC 的 1,024 个四边形是另一种规模，能说明批量大时为什么值得派工。 [大批量无尽 Jobs 实测](https://github.com/Yokino337088/RevGame/wiki/无尽敌潮怎样用Jobs和Burst并行准备顶点)

## 📊 具体省了哪里，实战能看出多少

⏱️ 统一条件为 **Unity 2022.3.15f1c1、Windows Editor、i7-13700、RTX 4060、DX11**。局部对照用已登记的 4×4 区域和第六章的「终极律令」。每条路线从同一份技能事件开始，Boss 的时间包括准备查询参数和读取覆盖。预热后轮换路线，每轮对每条路线重复 128 次，共 9 轮，取中位组的单次平均值。整个试验独立执行三次，再取中位结果。表里是 **CPU 选择范围的微秒**。棋格动画装配、Mesh 上传和 GPU 绘制分别属于后续阶段。 [计时循环与输入](https://github.com/Yokino337088/RevGame/blob/22b20cff7afa5bc53150cd3352df31d472651dfa/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/CampaignGroundGeometryChecks.cs)

| 局部工作量 | 改动前（微秒） | 共用结果的 C#（微秒） | 共用结果的单线程 Burst（微秒） | 分行 Jobs + Burst（微秒） |
| --- | ---: | ---: | ---: | ---: |
| 普通远征 4×4 区域选择 | 0.473 | **0.041，少 91.4%** | — | — |
| Boss 一段命中，两处表现 | 3.300 | **0.932，少 71.8%** | **0.580，少 82.4%** | 5.330，多 61.5% |
| Boss 三段预警并集，一处表现 | 2.301 | **1.533，少 33.4%** | **0.756，少 67.1%** | 3.956，多 72.0% |

🔍 **两种减少要分清。** 普通远征是少访问了 65 个候选格。Boss 命中是让两处表现共用一次范围，再用更快的数值实现算出它。百分比用 `(旧耗时 - 新耗时) / 旧耗时 × 100%`。表里的 C# 列是同一电脑对网页所用实现的对照数字。浏览器与手机都要从同版包重新量。

📉 Boss 命中分行 Jobs 三次中位值为 **11.467、5.330、4.111 µs**，连其中最快的一次也超过旧版中位值 3.300 µs。串行 Burst 的三次中位值为 **0.616、0.580、0.576 µs**。这比较的是同一段小工作在不同准备方式下的总成本；通知了 9 个行任务，还得同步、打包和读取，省下的逐格计算填不平这笔账。

🎮 **第六章 Boss 的整帧 P95 从 4.79 毫秒到 4.84 毫秒。** 两轮都在首次十字命中后预热 0.5 秒，再记 4 秒，分辨率 1920×1080。P95 指约 95% 的帧都在这个用时以内；P99 更关注末尾的慢帧。下面是同一段实战中观察到的样本。

| Boss 实战窗口 | 帧数 | P50 毫秒 | P95 毫秒 | P99 毫秒 | 最长帧毫秒 | 超过 16.67 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 修改前 | 1,184 | 3.10 | 4.79 | 8.17 | 10.99 | 0 帧 |
| 修改后 | 1,143 | 3.18 | 4.84 | 8.94 | 35.16 | 1 帧 |

📌 **这轮验证了局部计算和画面正确性。整帧数据没有给出稳定的提速证据。** 一毫秒等于 1,000 微秒，缩短几微秒的技能准备，画面还照样要跑攻击、动画和其它绘制。普通远征用真实出牌和交火验证了 16 格预警。修改前后的普通样本分别有 4 名和 3 名己方棋子，因此那两段整帧数字留在回执里，不拿来算收益。

## 🧪 在 RevGame 上怎么重测

1. 🧰 开带开发自动化的同版游戏。从 GM（游戏内开发测试面板）运行「测试/远征/campaign.ground-geometry-check」，编辑器游玩时可按 F10 打开。看 `regionCases`、`bossCases` 与 `nativeCompiled`，再对比 `regionUs`、`impactUs`、`warningUs` 的 `p50`。WebGL 结果只列 C# 路线；本机有足够工作线程并开启 Burst 时才会额外列 `rowJobs`。
2. 🟪 进第六章普通回合，正常落子、开战。在隔离测试里用「RevGame/区域波动」触发一次正式区域事件，读取「RevGame/Boss棋盘特效状态」的 `hazardCells`，核对实际画面和 16 格计数。截屏和日志读取安排在计时窗之外。
3. 🟨 从大厅用「RevGame/进入Boss关卡」选择第 6 章，等待准备面板出现，再落子并开战。看十字天罚的 `warningCells` 和 `impactCells`。回大厅后两类格面应归零。编辑器里的「测试/远征/campaign.boss-rotation」还可检查十招、下一圈首招与音效。
4. 🔁 在目标设备单独做等负载对照。Android 记设备型号、图形接口、实际编译状态、温度和是否降频。WebGL 记 Unity 版本、浏览器、实际画布像素与标签页是否前台。把局部计时、整帧 P95 和画面一致性一起记录。 [业务入口与 GM 接线](https://github.com/Yokino337088/RevGame/blob/22b20cff7afa5bc53150cd3352df31d472651dfa/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/CampaignGroundGeometryChecks.cs) · [Android 测量口径](https://github.com/Yokino337088/RevGame/wiki/攻坚-性能优化-安卓优化) · [WebGL 测量口径](https://github.com/Yokino337088/RevGame/wiki/攻坚-性能优化-web端优化)

## 🧰 一套可以照着做的 Unity Jobs + Burst 优化方法

### 1. 先把慢的画面钉在一个可复现的输入上

🎯 选一个操作和一段真实画面。记设备、图形接口、分辨率、棋子或粒子数量、招式和是否锁帧。用 Profiler 把玩法、绘制准备、GPU 和等待送屏分开。保存一份**相同输入的串行基线**，包括中位耗时和整帧 P95。GPU 或送屏时间占大头时，先处理对应阶段，多派 CPU 工作线程很难把那一段变短。 [Unity CPU Profiler](https://docs.unity3d.com/2022.3/Documentation/Manual/ProfilerCPU.html)

### 2. 先问这份活有没有必要做

✂️ 看能不能**缩范围、按变化重算、同一答案复用**。被遮住的区域可以先筛掉，坐标没变就复用旧数据，两处表现问的是同一件事就共用结果。重新计一次串行版本。这样即使以后需要关掉 Jobs，容易移植的省时部分也跟着保留下来。

### 3. 把能独立计算的部分变成干净输入和输出

📦 把规则已经确认的状态拷成数组或小结构体，只保留计算必需的编号、坐标、尺寸和版本。大批量数据可以放进预分配的 `NativeArray`。让每个编号只写自己的结果位置；如果两项都想写同一个格子，先让任务分别产出记录，等主线程按原顺序合并。GameObject、材质、网格提交和伤害结算放在各自拥有它们的线程或正式入口，画面快照晚到也不能覆盖新回合。 [Unity 原生容器与并发读写](https://docs.unity3d.com/2022.3/Documentation/Manual/JobSystemNativeContainer.html)

### 4. 用同一算法量三种路线，再选门槛

🧪 让**普通串行、串行 Burst、并行 Jobs + Burst** 共用输入和输出口径。对比时把准备输入、复制、`Schedule`、`Complete`、合并和最终提交按实际用到的步骤计入。先跑日常量，再按 2 倍、4 倍扩到压力量。像远征这类一小块棋盘，直接算往往划算；像无尽里几百个独立方块，再尝试分批交给多核。门槛由本设备在可重复的规模上跑出来。Burst 支持哪些代码和目标，要用项目的锁定版本查证。 [Burst 的 C# 支持范围](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/csharp-language-support.html)

### 5. 排队以后做别的，结果用完再收干净

🧵 `Schedule` 后先做同一帧其他独立工作。真正需要结果时 `Complete`，核对本次结果对应的关卡、对象和输入版本，再提交。不要在工作线程写旧视图还持有的内存。取消、回池或切场时也先收回任务，再 `Dispose` 原生缓冲。WebGL 的回退分支里复用同一套公式，保证正确性测试可以跨两条路径用。

### 6. 正确性与收益分别签字

✅ **“真理的标准只能是社会的实践。”** 先核对逐顶点、格子顺序、命中段与画面。故意试一次裁边、空数据、切场和重复进局。再交替跑至少两组前后对照，记录局部中位数、整帧 P95/P99、最慢帧、GC 分配和样本数。Android 额外看热态，网页额外看画布像素和前台状态。**如果快的是基准里的微秒，就发布微秒；如果真实整帧也稳定下降，再谈帧率。**

| 实测现象 | 下一次怎么查 |
| --- | --- |
| Jobs 里的计算很快，主线程一到 `Complete` 还是卡 | 把输入复制、排队和等待分开计时，检查是否能提前调度，以及等结果之前有多少独立工作 |
| Editor 计时很漂亮，手机跑一阵反而慢 | 固定同版包和画质，重复长窗，记热态和工作线程数，然后提高启用门槛或选回串行 |
| 小批变慢、大批变快 | 保留小批串行路线，记录并行持续领先的最小业务规模 |
| `nativeCompiled` 为 `false` | 检查当前构建目标、Burst 开关和编译结果，按托管路径记录本轮数据 |
| 样子差不多，偶尔多亮一格 | 对相同快照逐格比对，查裁边、下标重叠和是否拿了上一段技能的结果 |

📋 复用时至少留一行记录「设备和构建、固定输入、实际路径、有效工作量、局部前后 P50、整帧 P95/P99、形状或顺序断言、超线次数、退出后的状态」。比如本例先填「17 → 17 格、回大厅后批次数为 0」，再填时间。格子数相同仍可能位置或顺序不同，要保留逐格断言；局部变快但整帧波动时，统计上仍只记录局部收益。

[阅读无尽的 Jobs + Burst 零基础练习与顶点实例](https://github.com/Yokino337088/RevGame/wiki/无尽敌潮怎样用Jobs和Burst并行准备顶点)
