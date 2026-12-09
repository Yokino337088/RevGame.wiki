🎮 **无尽模式一下来了上千只怪，每只怪的小图都要摆到棋盘上。** 摆一张图要先算出四个角。固定 1,024 张图就是 4,096 个角。RevGame 把这批坐标交给 Unity Jobs 分着算，再用 Burst 加快每份计算。

🧪 **固定 1,024 个四边形，准备顶点并提交给 Unity 的中位用时从 57.90 微秒降到 19.26 微秒，约少 67%。** 实际对局中，约 95% 的帧前后都在 5 毫秒左右或以内。想先看功能时，在 RevGame 的 Unity 编辑器点 Play，进入无尽隔离测试局，生成敌人后查看「无尽/敌潮顶点状态」的并行提交计数。文末有完整操作步骤。

![Windows 编辑器无尽隔离压力局，两侧敌潮按原顺序绘制](media/endless-render-jobs-20261208/endless-jobs-pc.png)

📷 这是 Windows 编辑器 1920×1080 的真实压力局。开局生成了 1,024 只敌人，截图前的状态查询读到 884 个身体绘制方块。敌人会重叠，也会被击杀，网格里有多少方块要看状态查询。肉眼适合看站位、颜色和遮挡，耗时要看下面的对照表。

[性能优化](https://github.com/Yokino337088/RevGame/wiki/攻坚-性能优化) → [通用](https://github.com/Yokino337088/RevGame/wiki/通用性能优化) → [CPU](https://github.com/Yokino337088/RevGame/wiki/CPU-少做重复计算)

## 🧠 Jobs 管谁来算，Burst 管怎么算得快

| 它叫什么 | 说人话 | 这局里谁用它 |
| --- | --- | --- |
| 主线程 | 游戏执行常规脚本、更新界面和调用许多 Unity API 的线程 | 读取战斗状态、更新光环盾牌、把顶点交给网格 |
| Unity Job System（任务系统） | 把一大批能独立完成的小活交给一组现成的 CPU 工作线程 | 用 `IJobParallelFor` 描述「每个编号的敌人各算一次」 |
| Burst | 把符合条件的 C# 数值代码编译成 CPU 能高效执行的机器指令 | 处理坐标加减、插值和数组读写 |
| Unity 渲染线程 | 引擎把中间绘图命令翻译成图形接口命令所用的线程 | Windows DX11 实测模式为 `MultiThreaded`，脚本提供的网格数据随后进入引擎绘制流程 |

🧩 **Jobs 把工作分出去。Burst 帮忙把每份工作做快。** 可以单独用 Jobs，也能让 Burst 优化串行数值计算。这场对照测的是两者合用后的效果。Burst 擅长数字和连续数组。工作线程拿到的是敌人的坐标数据，游戏对象、材质和网格的操作留在主线程。 [Unity Jobs](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Unity.Jobs.IJobParallelFor.html) · [Burst 1.8 手册](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/index.html) · [引擎渲染线程模式](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Rendering.RenderingThreadingMode.html)

🔎 **“没有调查，没有发言权”**。腾讯的早期复盘把 Unity 多线程渲染列为后续方向。先查 RevGame 自己的运行状态，确认引擎已经在用渲染线程，再查还有哪段工作挤在游戏脚本的主线程上。这次选中的就是提交网格之前的四角计算。 [腾讯技术复盘](https://cloud.tencent.com/developer/article/1184066) · [RevGame 的渲染模式回读](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBattleDeviceSettings.cs#L141-L145)

🎨 **把敌人小图画出来要经过三步。** 网格是告诉 Unity 哪些坐标组成图形的数据，每个敌人用四个角连成两个三角形。索引是三角形引用的角编号，UV 则告诉显卡每个角该从贴图哪里取样。主线程把数据交给 Unity，渲染线程准备图形命令，GPU 给三角形覆盖的像素上色。这次动的是第一步里那一段重复的四角计算。 [实际顶点布局与索引](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.cs)

## 🛠️ 用四个数字跑一次 Jobs + Burst

🧪 在 Unity 2022.3 的练习工程里，先在 Package Manager 确认 **Burst** 已安装且启用。RevGame 的同版工程已经使用 Burst 1.8.11。把以下脚本保存为 `JobWidthDemo.cs`，挂到空物体上，再点 Play。Console 会输出 `第 4 个完整宽度 = 8`。四个数字只够看懂流程，性能比较用下面的大批次。 [Unity 的创建与运行 Job 教程](https://docs.unity3d.com/2022.3/Documentation/Manual/JobSystemCreatingJobs.html) · [RevGame 的 Burst 包版本](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Packages/packages-lock.json#L44-L50)

<details>
<summary>展开可运行的练习脚本</summary>

```csharp
using Unity.Burst;       // 提供 BurstCompile 标记
using Unity.Collections; // 提供 NativeArray 和读写标记
using Unity.Jobs;        // 提供调度与任务句柄
using UnityEngine;      // 提供组件入口和 Console 输出

public sealed class JobWidthDemo : MonoBehaviour
{
    [BurstCompile] // 让 Burst 编译下面的数值任务
    private struct WidthJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float> HalfWidths; // 所有任务共用的半宽输入
        [WriteOnly] public NativeArray<float> Widths;   // 每个编号只写自己的结果

        public void Execute(int index)
        {
            Widths[index] = HalfWidths[index] * 2f; // 左右各一个半宽
        }
    }

    private void Start()
    {
        var input = new NativeArray<float>(4, Allocator.TempJob); // 临时输入
        NativeArray<float> output = default; // 先记为未创建
        try
        {
            output = new NativeArray<float>(4, Allocator.TempJob); // 临时输出
            for (int i = 0; i < input.Length; i++)
            {
                input[i] = i + 1; // 在主线程填好输入 1、2、3、4
            }

            var job = new WidthJob { HalfWidths = input, Widths = output };
            JobHandle handle = job.Schedule(input.Length, 1); // 安排四个编号，批次参数为 1
            handle.Complete(); // 读结果前，先把任务收回来
            Debug.Log($"第 4 个完整宽度 = {output[3]}"); // 下标从 0 开始，第 4 个在下标 3
        }
        finally
        {
            if (output.IsCreated) // 万一输出申请失败，仍可释放已经申请到的输入
            {
                output.Dispose();
            }
            input.Dispose(); // 在取完结果后归还临时内存
        }
    }
}
```

</details>

🧰 `NativeArray` 是一块能交给工作线程的连续内存。把输入和输出分开，每个编号有自己的写入位置。先 `Schedule` 安排工作，再在真正需要结果的位置 `Complete`。练习里马上要打印答案，所以立刻收工。实战里这段空档还能做同一帧的其他工作。

🔢 即使编号 3 比编号 0 先算完，输出顺序也仍是 2、4、6、8，因为每个编号写自己的位置。调度时复制的是 Job 结构体，里面的 `NativeArray` 句柄继续指向同一片内存。**主线程等任务完成再读结果或释放它。** 四次乘法一派出去就要等，先拿正确的 8 练流程；要判断值不值得分工，再去测实际负载。 [Unity 原生容器](https://docs.unity3d.com/2022.3/Documentation/Manual/JobSystemNativeContainer.html)

## ⚙️ 逐行看 RevGame 怎样算四个角

📐 把一只敌人的图当成一张小方片。已知它的中心、半宽、半高和绘制深度，就能还原四个角。比如中心在 `(4, 2)`，半宽和半高都是 `0.25`，左下角就是 `(3.75, 1.75)`。敌人正从一个位置往下一个位置移动时，`CenterAt` 先用当前帧的比例取中间位置。这一步俗称**插值**，也就是从两个已知位置之间取一点。 [串行和并行共用的位置公式](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.cs#L31-L52)

🧮 从 `(4, 2)` 到 `(5, 2)` 只差 `(1, 0)`，比例为 `0.25` 时中心就在 `(4.25, 2)`，左下角变成 `(4, 1.75)`。**这个坐标只画在该帧。** 战斗规则继续推进敌人的真实位置，Jobs 只消费已发布的显示样本。被独立出生视图接管的敌人会从身体网格的输入里跳过。 [敌潮批次及出生视图](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs#L659-L699)

🧩 **编号 0 写顶点 0～3，编号 1 写 4～7。** 各自只有四个格子。谁先算完由 Jobs 决定，最后放回数组的位置由编号决定。下面是项目原有的核心语句，补上了逐行解释。 [真实作业源码 L129–154](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.Parallel.cs#L129-L154)

```csharp
[BurstCompile(FloatMode = FloatMode.Strict)] // 严格浮点模式，便于和串行结果逐项核对
private struct CpuPositionsJob : IJobParallelFor // Execute 对每个方块编号各执行一次
{
    [ReadOnly] internal NativeArray<QuadMotion> Motion; // 读取主线程已经准备好的轨迹
    [WriteOnly, NativeDisableParallelForRestriction] internal NativeArray<Vector3> Positions; // 只写输出，每只敌人占四个连续下标
    internal float Blend; // 本帧共用的插值比例，0 到 1

    public void Execute(int index) // index 是这只敌人在绘制数组里的编号
    {
        QuadMotion motion = Motion[index]; // 取出它自己的位置轨迹和尺寸
        Vector2 center = motion.CenterAt(Blend); // 算这一帧看见的中心
        int start = index * 4; // 给这只敌人找到连续四个顶点的起点
        float left = center.x - motion.Extent.x; // 中心往左退一个半宽
        float right = center.x + motion.Extent.x; // 中心往右走一个半宽
        float bottom = center.y - motion.Extent.y; // 中心往下退一个半高
        float top = center.y + motion.Extent.y; // 中心往上走一个半高
        Positions[start] = new Vector3(left, bottom, motion.Z); // 左下，带原深度
        Positions[start + 1] = new Vector3(right, bottom, motion.Z); // 右下
        Positions[start + 2] = new Vector3(right, top, motion.Z); // 右上
        Positions[start + 3] = new Vector3(left, top, motion.Z); // 左上，接回原三角形顺序
    }
}
```

⚠️ `NativeDisableParallelForRestriction` 放宽的是默认的并行下标限制。**每个作业只写 `[4i, 4i + 3]`，最后一下写到 `count * 4 - 1`，数组必须装得下。** 给起点漏乘 4，编号 0 和 1 就会同时改下标 1～3。敌人的四个角可能一半来自隔壁，截图偶尔看不出来，逐顶点比对才容易抓住。 [Unity 的独立索引与批次说明](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Unity.Jobs.IJobParallelFor.html)

## 🧵 什么时候分出去，什么时候收回来

🔧 主线程在新样本到来或有效范围变大时，才把用得到的轨迹复制到原生数组。同一段移动里，下一张画面通常只换 `Blend`。两个缓冲在首次需要时申请，场地退出时释放，避免每画一张图都重新分配。 [缓冲申请和样本失效条件](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.Parallel.cs#L48-L78)

```csharp
if (_parallelMotionDirty || _parallelMotionCount < count) // 轨迹有改动，或这次需要更多位置
{
    NativeArray<QuadMotion>.Copy(_motion, 0, _parallelMotion, 0, count); // 只复制有效的前 count 份
    _parallelMotionCount = count; // 记住当前数组里多少份可直接复用
    _parallelMotionDirty = false; // 当前版本已经交给任务
}
_parallelPositionJob = new CpuPositionsJob // 把任务句柄留下，提交 Mesh 前还要用
{
    Motion = _parallelMotion, // 工作线程只读的轨迹
    Positions = _parallelPositions, // 工作线程各写自己四格的输出
    Blend = blend // 本帧的插值比例
}.Schedule(count, CpuJobBatchSize); // 提交 count 个编号，批次参数为 64
_parallelPositionCount = count; // 记下本次任务对应的方块数
_parallelPositionBlend = blend; // 记下本次任务对应的显示时刻
JobHandle.ScheduleBatchedJobs(); // 把已排队的任务推给工作线程，接着更新光环和盾牌
```

📌 调度发生在 `EndlessArena.UpdateHordeAndSupportEffects`。这里先核对本帧确实要提交、敌人图集已就绪、当前用 CPU 插值，再走自动开关。**Windows 自动档从 512 个实际入网格的四边形开始，并要求 Burst 可用、Unity 至少有两个工作线程。** 小批次保留串行，已有的 GPU 插值由设备策略选择。光环和盾牌在主线程继续更新，`finally` 会收尾并提交本帧，避免任务遗留到下一帧。 [阈值与平台判断](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs#L348-L361) · [同帧更新和提交](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs#L606-L649) · [工作线程条件](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.Parallel.cs#L34-L45)

| 正式源码行 | 这一步怎样接上下一步 |
| --- | --- |
| 609–614 | 样本、绘制归属或图集变化才重建身体和血条所用的批次。下一帧只变显示比例时可以复用轨迹。 |
| 617–621 | 选好 CPU 或 GPU 插值。确有提交、图集就绪且属于 CPU 才尝试派任务，失败时后面的提交仍可用串行。 |
| 625–626 | 主线程先更新光环和盾牌，顶点作业可以同时算。 |
| 628–641 | `finally` 走同帧提交。身体收回自己的任务，血条单独提交并使用同一位置比例。 |

🖥️ 批次参数 64 是 Unity 分领工作的粒度，实际用了几个线程由 Unity 决定。Windows 的 512 只对应本文这条绘制路径。其它设备要拿同版开发包测自己的门槛。 [对应的高密度画面](media/endless-render-jobs-20261208/endless-jobs-pc.png)

```mermaid
sequenceDiagram
    participant A as EndlessArena 主线程
    participant J as CpuPositionsJob 工作线程
    participant M as Unity Mesh
    A->>J: Schedule 轨迹和本帧比例
    par 后台准备位置
        J->>J: 每个方块写自己的四个角
    and 主线程继续
        A->>A: 更新光环和盾牌
    end
    A->>J: Complete 等结果可以读取
    A->>M: SetVertexBufferData 提交位置流
```

🏁 `Complete` 成功返回后，主线程才读输出数组。最后还要确认这份坐标仍对应本帧，避免把过期输出送进网格。下面的代码从「已经有待收回任务」处开始。 [完整的判定和提交](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.Parallel.cs#L92-L107)

```csharp
_parallelPositionJob.Complete(); // 到这里才等工作线程完成，读写权回到主线程
bool sameSample = _parallelPositionCount == count && _parallelPositionBlend == blend && !_parallelMotionDirty; // 数量、比例和轨迹都要对得上
_parallelPositionCount = 0; // 清掉本次待收回的记录
if (sameSample) // 对得上才交给本帧的 Mesh
{
    Mesh.SetVertexBufferData(_parallelPositions, 0, 0, count * 4, stream: 0, flags: MeshUpdateFlags.DontRecalculateBounds); // 写位置流，沿用已有包围盒
}
return sameSample; // 对不上时，Submit 会回到原有位置计算
```

🧹 退出场地时，`ReleaseCpuPositions` 先收回可能仍挂着的任务，再分别 `Dispose` 轨迹和位置数组。下次进场可以重新申请。原生缓冲分配失败时，这次场地租用会走串行，避免每帧试着再申请一次。 [场地回池](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs#L730-L739) · [原生内存释放](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.Parallel.cs#L109-L127)

🔁 **CPU 的两种准备方式都写同一个位置流。** `UploadPreparedCpuPositions` 返回成功时，`Submit` 跳过主线程展开四角和重复上传。方块数、位置比例对不上，或者轨迹又有改动，就用当前数据重算。UV 和颜色走另一条流，只在外观或有效范围变动时提交。切到 GPU 插值或者退场提交 0 个方块时，代码也会收回可能尚在运行的任务。 [实际提交与串行回退](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.cs#L211-L270)

## 📊 快了多少，为什么帧时间差别很小

💡 **有三笔账可以省。** 第一，敌人的四角互相独立，可以同时算。第二，Burst 能优化这段密集的数值与数组操作。第三，主线程安排完任务后还能更新光环和盾牌，越晚需要结果，越少空等。启动任务、传数据和等待都要花时间，所以 4 个数字适合练手，几百个敌人才值得拿计时器说话。 [Unity 官方网格作业示例](https://github.com/Unity-Technologies/MeshApiExamples)

⏱ 首先量**固定位置样本的准备与提交**。环境是 Unity 2022.3.15f1c1 Windows Editor、i7-13700、RTX 4060、DX11。预热后交替先测串行、并行，每组提交 48 次并改变插值比例。每次实验取 9 组里排中间的单次平均用时，再取三次实验的中位数。计时包含调度、等待和交给 Unity 网格的调用。首次创建网格、原生缓冲和写入初始轨迹在准备或预热阶段。真实战斗里的持续换样本和 GPU 绘制再用局内窗口观察。 [基准循环和网格读回](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessHordePresentationChecks.cs#L117-L228)

| 同批四边形 | 串行每次（微秒） | Jobs + Burst 每次（微秒） | 耗时减少 |
| ---: | ---: | ---: | ---: |
| 256 | 14.65 | 12.84 | 约 12% |
| 512 | 29.51 | 14.52 | 约 51% |
| 768 | 44.10 | 17.89 | 约 59% |
| 1,024 | 57.90 | 19.26 | 约 67% |

🧮 1,024 档一次省 **38.64 微秒，也就是 0.03864 毫秒**。256 档的中位值略快，部分并行组的耗时超过了对应串行测试中的最高组值。512 档的余量更明显，因此项目把 512 选作 Windows 的自动门槛。这个数字来自这里的网格与实测机型，换项目时要重新找分界线。

📦 每个四边形的 4 个顶点各用 3 个 4 字节坐标，1,024 个四边形的 CPU 位置流一次都是 **49,152 字节**。验收逐项读回的位置、索引、UV、颜色和位置流提交字节数一致。这里省的是生成位置的 CPU 用时；提交字节是 Unity 接口计数，显卡实际带宽需要另量。 [位置流布局与提交计数](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.cs#L67-L127)

🎮 再量**真实对局的整帧**。同棋阵从正式出生入口创建 1,024 只敌人，1920×1080 下每轮预热 0.7 秒、记录 3 秒，顺序为串行、并行、并行、串行。P95 是约 95% 的帧用时所在的上界，P99 则看更靠后的慢帧。

| 局内顺序 | 帧数 | P50（毫秒） | P95（毫秒） | P99（毫秒） | 最长帧（毫秒） | 超过 16.67 毫秒 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 串行 1 | 1,000 | 2.65 | 4.99 | 8.19 | 23.97 | 2 帧 |
| 并行 1 | 997 | 2.70 | 5.05 | 8.29 | 16.79 | 1 帧 |
| 并行 2 | 991 | 2.69 | 4.99 | 8.26 | 15.33 | 0 帧 |
| 串行 2 | 1,031 | 2.59 | 5.04 | 7.89 | 15.58 | 0 帧 |

📍 **两条路径的整帧 P95 都在 5 毫秒左右，局部收益已经验证，整帧提升尚未测出。** 一帧还要跑玩法、更新界面、执行图形命令并等待显示。省下的 0.039 毫秒在整帧里只占很小一段。自动档独立一轮记录到 1,360 次并行位置提交，小批次和 GPU 插值分流都跑通，相关回归运行错误为零。当前收益数据来自 Windows Editor，Android 真机和正式 Windows 游戏包还缺同条件对照。 [原局内证据与对照口径](https://github.com/Yokino337088/RevGame/wiki/技术美术12-无尽怎么画成群敌人和护盾)

## 🧪 在自己的机器上怎么验证

1. 🧮 **单测网格。** 在 RevGame 的开发环境点 Play，在游戏里按 F10 打开 GM（开发测试面板），运行「无尽/敌潮顶点测量」。先看 `identical` 是否为 `true`，再比各档的 `serialP50Us` 和 `jobsP50Us`。如果项目提示工作线程不足，先核对编辑器的 Burst 开关和真实设备能力。
2. 🎮 **看局内有没有用上。** 从大厅执行「无尽/选择棋阵测试局」，输入 0 开弩雨。用「无尽/敌潮顶点模式」选 1（主线程）、2（并行）或 0（自动），再执行「无尽/压力生怪」，输入同一个敌人数。查「无尽/敌潮顶点状态」的 `gpuInterpolation`、`bodyQuads` 和 `cpuJobSubmissions`。要比 CPU 的两种做法，先确认 `gpuInterpolation` 为 `false`。自动档在密集批次里并行次数会上升。
3. 🔁 **重新开局，换顺序再量。** 回大厅后用同棋阵、敌人数、分辨率和采样时长复跑。顺便试一轮 240 只，检查自动档能走小批次。要判断玩家能不能感到差别，还要录整帧 P95。 [GM 注册与参数](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.Modes.cs#L96-L137) · [Windows 编辑器怎么查卡顿](https://github.com/Yokino337088/RevGame/wiki/Windows编辑器里怎么查卡顿)

🔎 原实战对照通过 RevMCP（项目的游戏自动化接口）调用 `endless.horde-vertex-mode`，传 `{"mode":"cpu"}` 固定 CPU 插值。只改「敌潮顶点模式」会切换 CPU 分支内部的准备方式。若 `gpuInterpolation` 为 `true`，先查设备路径；并行真正用于提交时，`cpuJobSubmissions` 才增加。自动档独立一轮同样固定了 CPU 插值，用来验证方块数门槛。 [插值模式切换](https://github.com/Yokino337088/RevGame/blob/a9026d4cd7a9fa9ef6e9325b44d234e628da44db/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs) · [真实压力局](media/endless-render-jobs-20261208/endless-jobs-pc.png)

## 🧰 把这套办法搬到另一批网格

1. 🎯 **选一批真实工作做基线。** 记实际入网格数量、顶点数、尺寸、材质、绘制顺序和图形接口。先量串行的位置准备与提交，再量完整帧。若主要时间花在 GPU 绘制或等待送屏，从对应阶段找原因。
2. 📦 **做一份输入和一份可验证输出。** 给每个编号固定输出下标，与串行版逐项核对坐标、索引、UV、颜色及可见顺序。出现错位，先查下标和样本归属。再试取消、换图集以及退场重开，观察任务是否收回、下一局能否重新申请缓冲。
3. 🧵 **分开量编译和并行。** 用同一公式分别试普通串行、串行 Burst、Jobs + Burst。预热后从小到大换负载，把准备、调度、等待、合并与提交都算进去，首次分配和换样本另记。若主线程总卡在 `Complete`，查能否在等之前留出独立工作。调度压过计算的小批次保留串行路线。
4. ✅ **按目标设备定门槛。** 交替测多轮，覆盖低于阈值、刚跨阈值、压力量和切回原路径。记录设备、包版本、有效数量、局部 P50、整帧 P95/P99、最慢帧、画面一致性和资源归还。**“真理的标准只能是社会的实践。”** 门槛取目标设备上反复有收益的规模，整帧在原有波动内就按局部收益记录。

🧪 同样的办法搬到 81 格的 Boss 棋盘里，分行 Jobs 的开销反而盖过了计算。这里有普通远征裁边、移动端与网页的做法，以及一套可以照做的优化步骤。 [远征和 Boss 危险格怎样少算一遍](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81%E5%92%8CBoss%E5%8D%B1%E9%99%A9%E6%A0%BC%E6%80%8E%E6%A0%B7%E5%B0%91%E7%AE%97%E4%B8%80%E9%81%8D)
