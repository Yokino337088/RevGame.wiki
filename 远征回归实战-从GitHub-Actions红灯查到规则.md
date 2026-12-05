**连续三个 GitHub 提交都亮红灯，最后查到的是同一个缺失类型。远征测试程序还没编译出来，Boss 连棋盘都没上。** 依赖补好后，又检查了另一类问题。旧用例把部分手感数值写死，合法调表也可能被判错。这次拿两套输入做对照。调换首招、把狙击蓄力改为六秒、冷却改为一百八十秒，完整回归照样通过。再单独去掉狙击要遵守的技能冷却，程序直接指出它提前了多少。 [原失败记录](https://github.com/Yokino337088/RevGame/actions/runs/47371497395/job/145175281951) · [修复后的云端回归](https://github.com/Yokino337088/RevGame/actions/runs/47480806561/job/145551023644)

- [从第一条错误查到离线宿主](#-从第一条错误查到离线宿主)
- [从导表算出这局的正确答案](#-从导表算出这局的正确答案)
- [沿模拟时间验预警蓄力和收招](#-沿模拟时间验预警蓄力和收招)
- [用合法调参和提前出招做对照](#-用合法调参和提前出招做对照)
- [把工作流逐行读一遍](#-把工作流逐行读一遍)
- [下次照着这套顺序做](#-下次照着这套顺序做)

## 🔍 从第一条错误查到离线宿主

GitHub 页从大到小有三层。**工作流**是一份 YAML（带缩进的配方），这次叫「RevGame 规范检查」。**任务**是同一台执行机上的一组工作，这次红在 `offline-rules`。**步骤**是任务中的单项命令，原来叫「远征规则全量回归」，实际执行的是 `dotnet run`。那个命令通常会先编译再运行，步骤名称虽然写着回归，失败可能发生在更早的时候。点开红色步骤，向上找第一条具体错误。底部「退出码 1」只证明命令失败，前面的文件、行号和错误编号告诉你该往哪里走。 [最早一次失败的任务日志](https://github.com/Yokino337088/RevGame/actions/runs/47354504275/job/145115332424) · [dotnet run 的构建与运行行为](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-run#description)

老日志找到 `RevHeavyFsm.cs(125,51)`，旁边有 `CS0246` 和名字 `RevLogLevel`。这箭头指向状态机收日志的方法声明。编译器在翻译程序的时候，连这个参数是什么类型都不知道，所以后面的生命、出招顺序和伤害断言统统没开始。原流程的围棋步骤也被跳过。把那一步的灰色斜线当成围棋测完了，或者把红色任务当成 Boss 平衡有问题，都会把排查带到另一处。 [最新一次旧流程的实际结果](https://github.com/Yokino337088/RevGame/actions/runs/47371497395/job/145175281951)

把连续提交按完整 SHA（Git 给某次提交的唯一编号）对齐，分别打开实际任务。最早的框架快照把状态机日志换到了带级别的接口。后续两个提交改了远征和无尽的性能，同一套离线编译依赖随提交传了下来。**三次都看到同一个 `RevLogLevel` 缺失，第一件事是修掉共同的依赖，再看断言真实能否跑起来。** 反复重跑旧提交，只会再次编译同一份仍然缺依赖的代码。 [状态机接口开始变化的提交](https://github.com/Yokino337088/RevGame/commit/bc30998894ede072f9d02f5e164ea66863b4a142)

| 提交与实际日志 | 首个具体错误 | 后面的围棋步骤 |
| --- | --- | --- |
| [bc309988](https://github.com/Yokino337088/RevGame/actions/runs/47354504275/job/145115332424) | `CS0246` 缺少 `RevLogLevel` | 跳过 |
| [d947b317](https://github.com/Yokino337088/RevGame/actions/runs/47366920716/job/145159101921) | `CS0246` 缺少 `RevLogLevel` | 跳过 |
| [847f662d](https://github.com/Yokino337088/RevGame/actions/runs/47371497395/job/145175281951) | `CS0246` 缺少 `RevLogLevel` | 跳过 |
| [047381a0](https://github.com/Yokino337088/RevGame/actions/runs/47477191361/job/145539349739) | 日志依赖补齐，旧流程的远征步骤通过 | 通过 |

### 同一份游戏源码，为什么 Unity 和 .NET 会有不同的编译结果

RevGame 把战斗规则的真实 C# 文件也交给一个小控制台程序编译。它不用打开 Unity 场景就能摆棋、推进逻辑和查事件。这套做法速度快，编译范围由 `CombatAttackRegression.csproj` 明确列出。Unity 工程会按自己的程序集组织收进整套框架。控制台工程只挑这一批规则和它们的纯 C# 依赖。框架新增一个参数类型，Unity 的完整程序集可以看见它，小控制台还得在工程的编译清单里找到它。脚本旁边有同名文件只能证明仓库里有，得被本次编译收进去才算数。 [远征控制台工程](https://github.com/Yokino337088/RevGame/blob/047381a0bcbbd1718f70df1c51d5630aa45a92e2/RevGame_Client/Tests/CombatAttackRegression/CombatAttackRegression.csproj#L1)

**修补点分成两处。** 工程清单把框架里真实的日志级别定义编进控制台，避免在测试中另外抄一份枚举。离线宿主（给控制台提供缺少的框架接口）实现新签名的 `IsEnabled` 和 `Log`。原来的错误行为仍有意义。状态机报告错误级别时，控制台应该能让本次回归失败，直接用空方法补签名会漏掉这类问题。下面是包含本次改变的连续清单和完整日志适配类，附加注释说明各行负责的事情。 [新增日志定义的文件](https://github.com/Yokino337088/RevGame/blob/047381a0bcbbd1718f70df1c51d5630aa45a92e2/RevGame_Client/Tests/CombatAttackRegression/CombatAttackRegression.csproj#L29) · [离线日志门面](https://github.com/Yokino337088/RevGame/blob/047381a0bcbbd1718f70df1c51d5630aa45a92e2/RevGame_Client/Tests/CombatAttackRegression/OfflineHost.cs#L45)

```xml
<!-- 解析器和事件派发也链接框架原文件；没有伪造伤害、目标或攻击通知。 -->
<!-- 链接真实数据表读取核心。回归从导表装配，沿用游戏的解析逻辑。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevDataLoad/Core/*.cs" />
<!-- 同时纳入解析器的接口定义，保留框架原始类型。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevDataLoad/Interfaces/*.cs" />
<!-- 加入事件系统公开入口。测试能订阅真实预警和伤害。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevEventSystem/Facade/*.cs" />
<!-- 加入事件实现中的相关核心代码，事件顺序仍由生产派发决定。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevEventSystem/Core/*.cs" />
<!-- 关联框架单例基础类型，满足这些源码的依赖。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevSingleton/RevSingleton.cs" />
<!-- 状态机通过统一日志接口传入级别，离线宿主直接使用框架的纯 C# 定义。 -->
<!-- 新增的依赖。直接编译生产的纯 C# 日志定义，获取同一份 RevLogLevel。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevLog/Core/RevLogDefines.cs" />
<!-- 重用生产的重量状态机。这个文件里现在有新的日志签名。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevStateMachine/Heavyweight/*.cs" />
<!-- 关联真实异步任务的类型定义，供已编入的业务代码使用。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevTask/RevTask.cs" />
<!-- 关联任务取消类型，余下 Unity 调度由离线宿主的约定处理。 -->
<Compile Include="$(GameAssets)/Revolution/Runtime/RevTask/RevCancellation.cs" />
```

```csharp
// 在这个离线进程提供 RevLog 门面，业务链接代码按原签名调用。
public static class RevLog
{
    /// <summary>所有标签都从告警级别开始记录，让状态机在拼接调试文本前就能跳过。</summary>
    // 接收级别与标签。离线只用统一的级别过滤，标签沿用框架签名。
    public static bool IsEnabled(RevLogLevel level, string tag = null)
    {
        // 警告及以上保留，调试和普通信息可以静默。
        return level >= RevLogLevel.Warn;
    }

    /// <summary>接收状态机的统一日志调用，错误沿用离线宿主的异常行为，告警和异常文本写到标准错误。</summary>
    // 为状态机的新统一接线提供 Log 入口。
    public static void Log(RevLogLevel level, string message, string tag = null)
    {
        // 错误级别有特别的失败行为，优先判定。
        if (level == RevLogLevel.Error)
        {
            // 走已有的 Error，把业务错误转成异常。
            Error(message, tag);
        }
        // 其它通过过滤的级别走控制台输出。
        else if (IsEnabled(level, tag))
        {
            // 保留日志标签及正文，方便读到是哪个入口报告告警。
            Warn(message, tag);
        }
    }

    // 复用原先的离线契约。抛异常让测试顶层有机会返回失败，签名与原门面一致。
    public static void Error(string message, string tag = null) { throw new InvalidOperationException(message); }
    // 普通信息入口保持可调用，空方法体让默认回归输出更清楚。
    public static void Info(string message, string tag = null)
    {
    }

    // 告警由输出接收，供诊断查看。
    public static void Warn(string message, string tag = null)
    {
        // 写到标准错误，保留标签和原消息。
        Console.Error.WriteLine("[" + tag + "] " + message);
    }

    // 提供框架调用的异常记录入口，接收原异常对象。
    public static void Exception(Exception error, string message, string tag = null)
    {
        // 同时写出说明和原异常，能定位调用栈。
        Console.Error.WriteLine("[" + tag + "] " + message + ": " + error);
    }
}
```

遇到类似编译失败，可以先在那个文件上找方法和参数的声明，再查它来自哪个命名空间和源码。打开报错末尾那个 `.csproj`，查看 `Compile` 的通配路径有没有包括声明。还要查控制台有没有同名的替代门面，以及它的方法是否与框架当前版本对得上。**声明缺席就接入真实声明，宿主缺签名就补适配。** 把真实战斗算法也抄一份进测试，会让两个版本各跑各的，生产规则改了以后测试很可能只是在验它自己的副本。 [项目的离线宿主边界与回归入口](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.codex/skills/revgame-development/references/github-actions.md)

### 红了先确认停在哪一层

能启动程序以后，先读取导表、建立隔离棋局，才轮到玩法检查。比如修改了技能表，日志报重复主键，应该先找对应导表行。成功造完局后，某一拍收到的技能编号与预期不同，这时才找队首、状态机与回执。一次排查先固定提交和输入，把第一条偏差讲清楚。需要猜三处时，就先找一个小用例把它们分开。这样查比挨个给技能加日志省时间，尤其是在日志自己刚把编译弄红的时候。

| 首个信号 | 已经走到哪一步 | 去核对什么 |
| --- | --- | --- |
| 找不到类型、方法或项目引用 | 编译器刚在组织程序 | 源定义、工程显式引用、离线宿主、编译符号 |
| 程序启动后指出表名、错误行或无法造局 | 代码可编译，输入或前置有问题 | 本次导表目录、章节归属、测试棋局条件 |
| 出现 `CombatAttackRegression FAILED`，日志列技能与时刻 | 已经运行到真实规则 | 输入配置、当步事件、期望与实测的第一处差 |
| Unity 导入或脚本编译另一个任务失败 | Unity 工程还有自己的依赖 | 同次提交、Unity 版本、该任务第一处错误 |
| 出包门禁等不到某个检查 | 正式包前置要核对已有结果 | 所选完整 SHA、任务名、检查结论与实际回写 |

## 📋 从导表算出这局的正确答案

回归的职责是确认改动之后，约定保住了。**可调的输入从本次表里读，玩法约定写在断言里。** 例如策划把第一章的狙击移到横扫前面，本章的第一招就该跟新行序走。旧测试如果永远要求第一招是横扫，就会把这项合法调整拦下来。另一边，如果队首应该等冷却，状态机绕过它偷偷挑了下一招，改过行序的测试仍得抓住错误。历史上确实改过一条只看旧第一章技能范围的用例，并换成当前章节的轮转规则检查。 [历史轮转用例修订](https://github.com/Yokino337088/RevGame/commit/58b7f2238b96fa26865b7ad7b68b173ac830e689) · [当前实际代码](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/BossRegression.cs#L89)

这次做法是**用生成的表类重新读取原始行序作期望，再与运行时整理过的轮转比较**。测试和运行时复用解析器，免得五种分隔符倒把测试变成第二个导表工具。读出的原始行先判断归属章。专属章字段填了正数时用专属章，否则用解锁章。当前规则里狂暴是血线事件，不进入主动列表。剩下本章的技能按表的出现顺序追加到期望列表。运行时返回的队列则作为实际结果。这样同时验证了归属和顺序，哪怕两队的招数和每个名字都一样，顺序错了也会报。 [真实源表及列定义](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BossSkillConfig.txt) · [按原表读取的实现](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/BossRegression.cs#L89)

看一个简单例子。原表前两招是横扫、狙击，改表先写狙击再写横扫，独立生成的期望列表也应先狙击再横扫。如果运行时有人把队列排序成了枚举顺序，两个列表的元素依旧相同，但位置先后会错。这里用 `SequenceEqual`，它逐个位置比较。用集合查成员适合回答「有没有这招」，轮转还必须回答「下一招是谁」。失败日志把两份列表都写出来，一眼就能看到第一处错位。 [原始行序与实际列表对照](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/BossRegression.cs#L120)

**数值约定也要分清基准和换算。** 普通冷却用表内基准乘章节因子，最后保留半秒下限。狂暴冷却在应用下限前乘狂暴系数。伤害倍率按当前章从基准倍率换算。把章节冷却缩短率填成零，两个章节的同一基准冷却可以相等，把狂暴倍率填成一，狂暴前后的冷却也可以相等。断言去比较推导后应得的值。小数对比仅保留处理浮点存储的微小容差。章号、技能、字段、期望和实际都在错误里，看到偏差就能分辨这是某个字段读错，还是整个章节因子用错。 [平衡参数导表](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BalanceRule.txt#L64) · [数值比对代码](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/BossRegression.cs#L111)

```csharp
// 使用本次给程序的导表目录，核对章节、排队顺序和数值计算。
private static void VerifyChapterDifficulty(string dataDirectory)
{
    // 用生成表和生产解析器重新读取行序，期望值与运行时整理后的 RotationFor 各自独立。
    // 新建生成的技能表类，让期望读取原始表的行序。
    var table = new BossSkillConfigTable();
    // 用项目解析器读出本次导出的同一份文本，保留解析错误数。
    table.LoadText(File.ReadAllText(Path.Combine(dataDirectory, table.ResourceName + ".txt")), out int errors);
    // 有坏行就立即失败，避免半张表继续跑。
    Assert(errors == 0, $"Boss 导表的原始轮转数据必须可完整解析（错误行={errors}）");
    // 每一章独立验证，范围取项目章节数。
    for (int chapter = 1; chapter <= Consts.ChapterCount; chapter++)
    {
        // 按表顺序追加，列表用来保留前后顺位。
        var expected = new List<BossSkillKind>();
        // 依次读取原始行，循环顺序就是导表给出的顺序。
        foreach (BossSkillConfig row in table.All)
        {
            // 把表中技能名转换为正式枚举，业务也用同一组技能标识。
            BossSkillKind kind = Enum.Parse<BossSkillKind>(row.Skill, ignoreCase: true);
            // 专属章优先，否则取表里的归属章。
            int assignedChapter = row.ExclusiveChapter > 0 ? row.ExclusiveChapter : row.UnlockChapter;
            // 普通轮转只收本章的主动招，狂暴另走血线触发。
            bool belongsToRotation = kind != BossSkillKind.Enrage && assignedChapter == chapter;
            // 比较运行时的可用判断与从原始行推出来的规则。
            Assert(BossSkillCatalog.IsUnlocked(kind, chapter) == (belongsToRotation || kind == BossSkillKind.Enrage),
                // 失败直接带章号、技能和表里的所属章。
                $"第{chapter}章 {kind} 的可用状态与表内归属一致（所属章={assignedChapter}）");
            // 不在这一章的主动轮转里时，当前行已经做完归属检查。
            if (!belongsToRotation)
            {
                // 跳过后面的轮转和数值比对，继续处理下一行。
                continue;
            }

            // 追加到这一章的预期列表。追加顺序与原表相同。
            expected.Add(kind);
            // 用基础数值和规则公式算期望。系数为零或触及冷却下限时，合法的相等也应通过。
            // 第一章偏移为零，后续章再计算难度递增。
            int chapterOffset = chapter - 1;
            // 从表中的基准冷却算这一章的期望，保留可配置的缩短率。
            float baseCooldown = row.Cooldown * (1f - chapterOffset * Balance.BossCooldownPerChapter);
            // 同样以原表伤害倍率为输入，乘当前章的独立倍率。
            float expectedPower = row.Power * (1f + chapterOffset * Balance.BossPowerPerChapter);
            // 普通冷却按规则保留半秒下限，再与运行时的普通冷却比较。
            CheckTunedValue(chapter, kind, "冷却", Math.Max(.5f, baseCooldown), BossSkillCatalog.CooldownFor(kind, chapter, false));
            // 狂暴乘入本次配置的缩放，随后也应用半秒下限。
            CheckTunedValue(chapter, kind, "狂暴冷却", Math.Max(.5f, baseCooldown * Balance.BossEnrageCooldownScale),
                // 实际值来自运行时专门的狂暴冷却入口。
                BossSkillCatalog.CooldownFor(kind, chapter, true));
            // 计算得到的伤害倍率与游戏传出的倍率比较。
            CheckTunedValue(chapter, kind, "伤害倍率", expectedPower, BossSkillCatalog.PowerFor(kind, chapter));
        }
        // 向业务读取实际轮转队列，接下来和原表逐项对比。
        IReadOnlyList<BossSkillKind> rotation = BossSkillCatalog.RotationFor(chapter);
        // 期望队列应有招式，实际两队列必须按位置相同。
        Assert(expected.Count > 0 && expected.SequenceEqual(rotation),
            // 同时打印期望和实际队列，调序或跨章会显示错在哪。
            $"第{chapter}章主动轮转须保留导表的归属和行序（期望={string.Join(",", expected)}，实际={string.Join(",", rotation)}）");
    }
}

/// <summary>比较单项配置公式，并在失败时报告具体章节、技能和两个数值。</summary>
// 统一检查单项数值，参数保留足够的业务上下文。
private static void CheckTunedValue(int chapter, BossSkillKind kind, string field, float expected, float actual)
{
    // 用小容差处理浮点表示细节，数值差异与指定招式照实报出。
    Assert(Math.Abs(expected - actual) <= .00001f, $"第{chapter}章 {kind} {field}（期望={expected:R}，实际={actual:R}）");
}
```

期望和实测要从两条路走。像 `Assert(CooldownFor(...) == CooldownFor(...))` 这样的断言，两边都问同一个函数，函数算错也会给出同一个错数。当前用法是把原表基准和明确的倍率公式写在期望一侧，另一侧调用运行时。存在重做公式的需求时，先明确新规则，再更新对照和造局。测试重复描述的部分应是玩法承诺，例如「普通冷却至少半秒」或「轮到什么就播什么」。把动画时长、技能名单和固定步数全部钉在用例里，以后开一次调参会就得排两次查错会。

读取表还有一个早期判断。表中有重复主键、不能解析的字段或者缺行时，继续依据残缺数据推导预期会把问题伪装成某个技能不会释放。在读完时先检查错误数，运行入口本身也通过正式配置装配校验。有效输入是绿灯和红灯都能被解释的前提。遇到“这一章队列突然空了”，先检查试的是哪份表、是不是用项目生成结果、配置加载时有没有异常，再改业务里的技能选择条件。 [控制台配置入口](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/Program.cs#L23) · [项目回归入口说明](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.codex/skills/revgame-development/references/github-actions.md)

## ⏱ 沿模拟时间验预警蓄力和收招

同一个 `Snipe` 到底什么时候算放了？看到预警只是申请了一段动作，第一段提交回执说明这段已经结算。空放也会有提交，真正命中要靠受击回执判断。等状态回到待机才算收招。远征断言观察真正的状态机和事件。**先有预警，在蓄力阶段等够本招配置的时间，再收到第一段，最后回归待机。** 四件事都可以用模拟帧去驱动和核对。要是只在结尾查“有一个技能事件”，就有可能漏掉一开战先打人，过几帧才亮危险格的错误。玩家来不及躲，测试还能绿。

### 电脑跑得快，Boss 的六秒还是六秒

这里的秒数来自模拟时钟，也就是试验程序每次调用时主动推进的时间。机器花多久执行一千个逻辑步，是运行耗时。棋局走过多久，是每个逻辑步推进量的总和。给热机器和慢机器同一份输入，用同样的步长就能观察同一拍。调整蓄力后，观察的最长时间也应该随输入调整。旧代码里有写死的循环次数，蓄力更长或段数更多时，循环早早耗尽，测试只看见一场还在照章执行的演出，妄下结论说它卡住。

`AdvanceUntil` 把配置秒数除以本局步长并向上取整，再加两个小步，为离散时间对齐和交接留余量。**上界保证测试不会死等，另有断言检查动作最早允许发生的时间。** 靠近边界的取整余量只用于观察。提前出招不会因为你多等了两步就变得合法。对于多段招式，合法的播放上界还要加上段与段之间的间隔，再给最后的收招留时间。三段招式有两段间隔。表中某些招式的 `Count` 表示目标数等用途，通用上界可以估得宽一些，实际段数与单段语义仍由针对这个技能的断言核对。 [固定步等待和播放窗口](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/BossRegression.cs#L133)

```csharp
// 把配置定义的模拟秒数转换为有限的推进次数，目标条件由调用方提供。
private static bool AdvanceUntil(BattleService battle, float seconds, Func<bool> reached)
{
    // 除以当前固定步长并向上取整，再给阶段交接留两步。
    int steps = (int)Math.Ceiling((double)seconds / Step) + 2;
    // 每一小步之前先查目标是否已达，达到了就停止继续推进。
    for (int i = 0; i < steps && !reached(); i++)
    {
        // 用现有夹具实际推进一帧战斗规则，Boss 状态机照常运转。
        battle.RunRegressionEnemyAI(Step);
    }
    // 跑到上界仍无事件时返回 false，交由调用方报告具体阶段。
    return reached();
}

/// <summary>用配置给技能完整播放留出上界。Count 表示目标数时同样容得下该招的单段播放。</summary>
// 取得一招完整播放所需的配置窗口。
private static float CastWindow(BossSkillDef definition)
{
    // 蓄力加上相邻各段的间隔与收招。N 段之间有 N 减一段间隔。
    return definition.Windup + (definition.Count - 1) * definition.Interval + Balance.BossRecoverSeconds;
}
```

控制台用隔离棋局摆出一颗主将和可用的玩家目标。入场等待、本章队首、预警记录、技能伤害、命中提交和回待机都能读到。**最早时间和最多等待时间是两条不同的线。** 过早触发会报错，到了上界还没触发也会报错。棋局中的普通攻击和技能命中分开记，避免普通攻击替技能抢领通过。收招时检查真实的前后状态，对着日志里某个中文词句去匹配，会让一次文案调整变成误报。以下展开的是完整首招用例，含满血即到血线时先播独立狂暴的分支，失败时也会撤销监听并停止本局敌方 AI。 [首招阶段断言](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/BossRegression.cs#L150)

<details>
<summary>展开完整首招回归和逐行注释</summary>

```csharp
// 在真实 AI 上验证从开场等待到首招收招的流程。
private static void VerifySkillRhythm()
{
    // 建立第一章的隔离测试棋局，读本章真实配置。
    BattleService battle = BattleService.CreateBossRegressionFixture(1);
    // 放入带王冠的主将，走正式占格。
    Piece boss = battle.AddRegressionBoss(new BoardPos(3, 6), 2);
    // 给主将提供一个高生命的玩家目标，让测试能稳定观察多个阶段。
    battle.AddRegressionPiece(PieceKind.Shield, StarTier.One, GameSide.Player, new BoardPos(3, 5), 1000f);
    // 刷新棋盘围棋状态，使用和业务相同的气眼规则。
    battle.RefreshRegressionGoState();
    // 保存预警回执。
    var telegraphs = new List<BossSkillInfo>();
    // 保存各段实际提交的回执。
    var casts = new List<BossSkillInfo>();
    // 单收技能命中，区分战斗过程中可能存在的普攻。
    var skillHits = new List<BattleHitInfo>();
    // 为这次测试创建订阅归属，最后能成组撤销。
    object owner = new object();
    // 订阅预警，把原始事实记下来。
    RevEvent.AddEventListener<BossSkillInfo>(Events.BossSkillTelegraph, telegraphs.Add, owner: owner);
    // 订阅出招事件，用于检查第一个阶段何时提交。
    RevEvent.AddEventListener<BossSkillInfo>(Events.BossSkillCast, casts.Add, owner: owner);
    // 受击事件含实际攻击类型，后面的条件筛选本用例需要的命中。
    RevEvent.AddEventListener<BattleHitInfo>(Events.BattleHit, hit =>
    {
        // 只收技能引起的实际伤害。
        if (hit.FromSkill)
        {
            // 存下这一拍的数据供断言。
            skillHits.Add(hit);
        }
    // 受击订阅也挂在同一测试所有者。
    }, owner: owner);
    // 从这段起，断言失败也会经过后面的清理。
    try
    {
        // 取得实际驱动主将的状态机。
        BossAI ai = battle.RegressionBossAI(boss);
        // 普通开场时，第一招最早时间由导表决定。
        float earliestOpening = Balance.BossFirstSkillSeconds;
        // 从真正的主动队列读首招，允许策划改行序。
        BossSkillKind openingSkill = BossSkillCatalog.RotationFor(1)[0];
        // 先观察当前满血是否已达到配置的狂暴线。
        if (boss.HpRatio <= Balance.BossEnrageHpRatio)
        {
            // 满血即到狂暴线时，先完成独立狂暴，再按其收招后的公共间隔等待首招。
            // 实际推进并检查首个预警。血线满足时，独立狂暴有优先权。
            Assert(AdvanceUntil(battle, Step, () => telegraphs.Count > 0) && telegraphs[0].Kind == BossSkillKind.Enrage,
                // 失败时说明第一拍应处理狂暴。
                "达到血线时狂暴可以先于首招");
            // 按狂暴自己的配置窗口等待其收招与状态归还。
            Assert(AdvanceUntil(battle, CastWindow(BossSkillCatalog.Get(BossSkillKind.Enrage)), () => ai.State == BossAIState.Idle),
                // 给这个等待步骤独立的失败诊断。
                "开场狂暴完成并归还状态");
            // 狂暴恰好提交一次，事件要带狂暴标记，期间没有技能伤害。
            Assert(casts.Count == 1 && casts[0].Enraged && skillHits.Count == 0, "开场狂暴只提交一次状态，不造成技能伤害");
            // 狂暴收招后，首个普通轮转按公共间隔重算最早时刻。
            earliestOpening = battle.BattleElapsed + Balance.BossSkillGapSeconds;
            // 清空已核毕的狂暴预警，下面只观察主动轮转。
            telegraphs.Clear();
            // 同样清空狂暴提交记录，免得把前一拍误认成首招。
            casts.Clear();
        }
        // 在最早开场时刻之前逐步推进，不跨过应该检查的边界。
        while (battle.BattleElapsed + Step < earliestOpening)
        {
            // 让真实状态机走一小步。
            battle.RunRegressionEnemyAI(Step);
        }
        // 等待期间还应待机，既无提前预警也无提前伤害。
        Assert(telegraphs.Count == 0 && ai.State == BossAIState.Idle && skillHits.Count == 0, "等待首个轮转技能时没有技能伤害");
        // 算还剩多少模拟秒数，恰好到点时从零等待起步。
        float openingWait = Math.Max(0f, earliestOpening - battle.BattleElapsed);
        // 在有限窗口里等一个预警，重复广播也会失败。
        Assert(AdvanceUntil(battle, openingWait, () => telegraphs.Count > 0) && telegraphs.Count == 1,
            // 失败日志带最早时间、当前时间与预警条数。
            $"第1章首招没有在开场等待后单次预警（最早={earliestOpening:R}秒，当前={battle.BattleElapsed:R}秒，预警={telegraphs.Count}）");
        // 单独判断不能提前。等待上界放宽以后，最早的合法时刻仍然明确。
        Assert(battle.BattleElapsed >= earliestOpening, $"第1章首招提前预警（最早={earliestOpening:R}秒，实际={battle.BattleElapsed:R}秒）");
        // 读取本次实际收到的首招。
        BossSkillKind kind = telegraphs[0].Kind;
        // 首招必须等于本章真实队首。换了表，期望也跟着换。
        Assert(kind == openingSkill, $"第1章首招与轮转一致（期望={openingSkill}，实际={kind}）");
        // 进入相应的技能状态，而且蓄力中的动作尚未提交。
        Assert(ai.State == BossAI.StateOf(kind) && casts.Count == 0 && skillHits.Count == 0, "预警期间状态正确且尚未造成技能伤害");
        // 读正在演出的那一招自己的配置。
        BossSkillDef definition = BossSkillCatalog.Get(kind);
        // 从捕获预警的模拟时间开始计蓄力。
        float castStart = battle.BattleElapsed;
        // 在这招的蓄力窗口里等第一段提交。
        Assert(AdvanceUntil(battle, definition.Windup, () => casts.Count > 0),
            // 超时带技能、Windup 和当前状态，能直接找到卡住的阶段。
            $"第1章 {kind} 蓄力超时（Windup={definition.Windup:R}秒，当前={ai.State}）");
        // 校验第一段的技能、序号与最早时间，时间容差只覆盖固定步。
        Assert(casts[0].Kind == kind && casts[0].Index == 0 && battle.BattleElapsed - castStart >= definition.Windup - Step * 1.01f,
            // 记录配置时间与实测耗时，方便区分提前和滞后。
            $"第1章 {kind} 第一段须在蓄力后提交（配置={definition.Windup:R}秒，实际={battle.BattleElapsed - castStart:R}秒）");
        // 继续推进到这招按配置收招，检查最终进入待机。
        Assert(AdvanceUntil(battle, CastWindow(definition), () => ai.State == BossAIState.Idle),
            // 等待失败时记录实际还在什么状态。
            $"第1章 {kind} 完成预警、分段和收招后回到待机（当前={ai.State}）");
        // 拿到真实的状态切换历史。
        var history = ai.History;
        // 通过前态和后态核对交接，不依赖日志里一段措辞。
        Assert(history.Length > 0 && history[history.Length - 1].From == BossAI.StateOf(kind) && history[history.Length - 1].To == BossAIState.Idle,
            // 这条失败信息定位到具体出招。
            $"第1章 {kind} 的收招记录应交接到待机");
    }
    // 因断言提前结束时也走同一条清理路径。
    finally
    {
        // 撤销本次隔离棋局注册的事件。
        RevEvent.RemoveAllByOwner(owner);
        // 停止敌方 AI 的生命周期，下一场重新装配。
        battle.StopEnemyAI();
    }
}
```

</details>

### 等冷却从哪一拍开始

**这套规则从实际收招时算独立冷却。** 先看游戏真正写入的三件事。当前技能写自己的最早就绪时刻，所有主动技再共享一段公共间隔，普通轮转只有收招才推进到下一项。狂暴、指定技能和未放完的技能不会提前占用下一项。最初的用例只比较两次预警之间隔了多久。长蓄力和长收招都被加进去了，即使实现少等了一部分真正的冷却，两次预警的距离也可能碰巧够长。把锚点换到实际收招，检查的就是玩法约定的那一段。 [状态机的收招提交](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L295)

```csharp
// 最后一段与收招等完后，生产状态机在这里提交冷却和循环进度。
private void Finish()
{
    // 把当前收招时刻加本招冷却，得到该技能下一次可用的绝对模拟时刻。
    Owner.SkillReadyAt[(int)Kind] = Owner.Elapsed + BossSkillCatalog.CooldownFor(Kind, Owner.Chapter, Owner.Enraged);
    // 另外写一个所有主动招式共用的最早出招时刻。
    Owner.NextSkillAt = Owner.Elapsed + Balance.BossSkillGapSeconds;
    // 只有正在播标准轮转的一招需要推进在列表里的位置。
    if (Plan.IsRotationCast)
    {
        // 读取当前章实际的轮转长度。
        int count = BossSkillCatalog.RotationFor(Owner.Chapter).Count;
        // 向下一项推进，走到表尾时从头开始。
        Owner.NextSkillIndex = (Owner.NextSkillIndex + 1) % count;
    }
    // 完成写入后切回待机。测试观察这个状态来取实际收招时刻。
    ChangeTo(BossAIState.Idle, Kind + " 收招");
}
```

把测试跑在当前六章上时，逐章读取真实轮转，跑两整圈并观察第三圈开门的那一招。**每次预警按顺位核对，重复出现的技能再查上一回实际收招存下的最早时间。** 存的是当时的绝对时刻和当时的倍率。主将后来进入狂暴，会缩短随后按新倍率结算的冷却，测试仍要保留此前已经记录的最早时间。若招式现在等得够久，它会开始。若队首正在冷却，站在队尾的技能也不能插队。缺目标时仍按当前顺位空放、发预警，完成收招以后交给下一位。冷却占位、非法顺位和空放都有单独的选招查询检查。 [实际轮转与查询边界](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Boss/BattleService.BossPacingChecks.cs#L18) · [队首冷却和空放的检查](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Boss/BattleService.BossPacingChecks.cs#L143)

```mermaid
sequenceDiagram
    participant Sim as 固定步驱动
    participant Boss as BossAI
    participant Events as RevEvent
    participant Check as 离线断言
    Sim->>Boss: 推进这一拍
    Boss->>Events: 发本招真实预警
    Events->>Check: 只把技能编号收进列表
    Boss-->>Sim: Tick 返回
    Sim->>Check: 在外层校验队首与最早时间
    Boss-->>Sim: 后续模拟步中完成收招回 Idle
    Sim->>Check: 保存本招最早再用时刻
```

把断言从回调挪到推进外层，还有一个实用收获。`RevEvent` 会隔离一个监听者抛出的异常，让别的监听者继续工作。最初的试验把“不该提前”的断言写在监听回调里，日志能看到异常，回归循环却可能继续跑，后面又报“两圈没走完”。读日志的人得翻过一页后果再找第一件错事。**现在回调只收集发生了什么。每次 `Tick` 返回后，外层立即验证。** 真出错时直接把章号、技能、最早合法时刻与实际时刻交给程序的失败出口。下面的完整调度回归还展示了怎样保存当前活动技能、推导最长观察时间和退出时清理。 [事件隔离异常的位置](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevEventSystem/Facade/RevEvent.cs#L259) · [调度与有限窗口](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Boss/BattleService.BossPacingChecks.cs#L18)

<details>
<summary>展开两圈轮转、收招冷却与清理的逐行讲解</summary>

```csharp
// 以可注入断言验证真实 Boss AI。控制台把 Assert 传进来。
public static string VerifyBossPacingRules(Action<bool, string> check)
{
    // 保留每章验收摘要。
    var summaries = new List<string>(Consts.ChapterCount);
    // 逐章运行同一验收流程，覆盖项目当前的全部章节。
    for (int chapter = 1; chapter <= Consts.ChapterCount; chapter++)
    {
        // 用固定种子建独立战斗服务。
        var battle = new BattleService(false, 1029);
        // 创建本次事件订阅的所有者。
        object eventOwner = new object();
        // 即使夹具、事件或边界断言失败，也执行下面的 finally。
        try
        {
            // 按照本章实际的 Boss 回合准备战场。
            check(battle.StartRound(chapter, Balance.BossRoundIndex), "节奏夹具建立章节" + chapter);
            // 通过项目夹具准备合法预警和目标。
            check(battle.LoadBossSkillPreview(chapter), "节奏夹具预警与合法目标" + chapter);
            // 取这次隔离棋局的实际主将。
            Piece boss = battle._enemyPieces[0];
            // 读取这一章的主动轮转。
            IReadOnlyList<BossSkillKind> rotation = BossSkillCatalog.RotationFor(chapter);
            // 主动队列必须非空，放入集合后的数量相同表示没有重复。
            check(rotation.Count > 0 && new HashSet<BossSkillKind>(rotation).Count == rotation.Count,
                // 失败时列当前章节与整份实测队列。
                $"第{chapter}章轮转应有主动技能且无重复，实际={string.Join(",", rotation)}");
            // 先覆盖选招查询的冷却占位、非法下标及无目标空放。
            VerifyBossChooseRotation(battle, boss, chapter, rotation, check);

            // 进入真实战斗阶段，启动模拟推进。
            battle.Phase = GamePhase.Battle;
            // 给 Boss AI 配上这局的正式宿主。
            var owner = new BossOwner(battle, boss);
            // 目标是两圈走完再预警第三圈首招，圈长来自实际队列。
            int target = rotation.Count * 2 + 1;
            // 依次记录已经发生的主动预警。
            var starts = new List<BossSkillKind>(target);
            // 以技能为键，存每招收招后算出的下一次最早时间。
            var readyAfterFinish = new Dictionary<BossSkillKind, float>();
            // 保存开局首招的最早绝对时间，随后每次收招都会更新。
            float nextRotationAt = battle._battleElapsed + Balance.BossFirstSkillSeconds;
            // 记录刚开始且还可能正在播放的招式。
            BossSkillKind? activeSkill = null;
            // 狂暴独立计数。
            int enrageStarts = 0;
            // 记录已覆盖的重复招式冷却检查次数。
            int cooldownChecks = 0;
            // 暂存当前模拟步收到的预警。
            var telegraphs = new List<BossSkillKind>(1);
            // 订阅真实预警，回调负责留下观察值。
            RevEvent.AddEventListener<BossSkillInfo>(Events.BossSkillTelegraph, info =>
            {
                // 只接本局该主将的预警事实。
                if (info.BossId == boss.Id)
                {
                    // 把技能编号留下，暂时不下结论。
                    telegraphs.Add(info.Kind);
                }
            // 订阅归这个隔离用例，finally 可以成组清除。
            }, owner: eventOwner);

            // 创建真正的 Boss 状态机，退出作用域时释放。
            using (var ai = new BossAI(owner))
            {
                // 只用配置决定观察窗口。每个预警的顺序与时间仍各自严格检查。
                // 配置推导的有限窗口防止卡住的测试无限跑。
                float deadline = battle._battleElapsed + BossPacingWindow(rotation, chapter);
                // 按当前血线挑一个存活的低血量边界，最少保留一点生命。
                int enrageHp = Math.Max(1, (int)(boss.MaxHp * Balance.BossEnrageHpRatio * .5f));
                // 极低血线下活棋可能达不到触发条件。这局应该观察零次狂暴。
                bool canEnrage = enrageHp / (float)boss.MaxHp <= Balance.BossEnrageHpRatio;
                // 记录夹具有没有真的把主将送进狂暴范围。
                bool enteredEnrageRange = false;
                // 到目标招数或超过本局允许时间就退出循环。
                while (battle._battleElapsed < deadline && starts.Count < target)
                {
                    // 观察半圈后安排跨血线，等真实无敌段结束再扣血。
                    if (canEnrage && !enteredEnrageRange && starts.Count >= rotation.Count / 2 && !boss.BossInvulnerable)
                    {
                        // 冰封蓄力的无敌必须真实结束，避免夹具把被拒的扣血当成跨过血线。
                        // 只在生命还高于测试目标时扣血。
                        if (boss.Hp > enrageHp)
                        {
                            // 用实际受伤入口将这局推进到造局所需血量。
                            boss.TakeDamage(boss.Hp - enrageHp);
                        }
                        // 实际血量符合才记为进入血线，动作被拒绝时仍可等待。
                        enteredEnrageRange = boss.HpRatio <= Balance.BossEnrageHpRatio;
                    }
                    // 把战斗时钟增加一个真实固定步。
                    battle._battleElapsed += Balance.BattleSimulationStepSeconds;
                    // 提交这一小步的 Boss 持续效果。
                    battle.TickBossEffects();
                    // 推进真实 Boss AI。预警会在这个调用中发到事件记录。
                    ai.Tick(Balance.BattleSimulationStepSeconds);
                    // 派发负责收集事件。断言在这一模拟步的外层执行，失败会直接返回具体招式与时间。
                    // AI 返回以后，再在回归调用栈里逐条做判断。
                    foreach (BossSkillKind kind in telegraphs)
                    {
                        // 把这一拍的技能记为当前活动招式。
                        activeSkill = kind;
                        // 狂暴由血线驱动，主动轮转的索引另算。
                        if (kind == BossSkillKind.Enrage)
                        {
                            // 狂暴由血线触发，主动轮转仍要保持前一顺位。
                            // 观察狂暴插入了几次。
                            enrageStarts++;
                            // 保留当前的轮转顺位，继续处理其余事件。
                            continue;
                        }
                        // 按已开始招数对圈长取余，得到这次该释放的键位。
                        BossSkillKind expected = rotation[starts.Count % rotation.Count];
                        // 实测招式必须等于本章当前位置的期望招。
                        check(kind == expected,
                            // 失败附章节、第几招、双方键值和时刻。
                            $"第{chapter}章第{starts.Count + 1}招（期望={expected}，实际={kind}，时间={battle._battleElapsed:R}秒）");
                        // 观测并检查首招等待或两招之间的公共间隔。
                        check(battle._battleElapsed >= nextRotationAt,
                            // 把本次最早合法时刻与实际时刻一起列入失败。
                            $"第{chapter}章 {kind} 应遵守首招等待或公共间隔（最早={nextRotationAt:R}秒，实际={battle._battleElapsed:R}秒）");
                        // 这条预警参与主动轮转计数，便于下一次判断。
                        starts.Add(kind);
                        // 某技能之前收过招时，才有一份可检查的独立冷却。
                        if (readyAfterFinish.TryGetValue(kind, out float readyAt))
                        {
                            // 即使公共间隔已经够了，也必须通过这招自己的冷却。
                            check(battle._battleElapsed >= readyAt,
                                // 失败直接提供最早时间和实际开始时间。
                                $"第{chapter}章 {kind} 应从实际收招时计冷却（最早={readyAt:R}秒，实际={battle._battleElapsed:R}秒）");
                            // 记录这一轮确实覆盖了一个重复招式的边界。
                            cooldownChecks++;
                        }
                    }
                    // 清空本步回执，后续只验证新发生的事件。
                    telegraphs.Clear();
                    // 有活动技能且状态机回到 Idle 时，观察到实际收招。
                    if (activeSkill.HasValue && ai.State == BossAIState.Idle)
                    {
                        // 以真实回待机的时刻为锚。冷却乘数取收招时的狂暴状态。
                        // 读取刚收完的技能编号。
                        BossSkillKind finished = activeSkill.Value;
                        // 最早可再用时刻从这一步的收招开始计，并采用此时的狂暴状态。
                        readyAfterFinish[finished] = battle._battleElapsed + BossSkillCatalog.CooldownFor(finished, chapter, owner.Enraged);
                        // 同时记录公共间隔的下一条边界。
                        nextRotationAt = battle._battleElapsed + Balance.BossSkillGapSeconds;
                        // 结束后清标记，待机多帧时也不会不断把冷却向后推。
                        activeSkill = null;
                    }
                }
                // 必须真的覆盖两圈、第三圈首招和足够的重复冷却。
                check(starts.Count == target && cooldownChecks == target - rotation.Count,
                    // 卡住时报告已到的招数、检查次数、当前状态与上界。
                    $"第{chapter}章两圈及第三圈首招（期望={target}，实际={starts.Count}，冷却检查={cooldownChecks}，状态={ai.State}，上限={deadline:R}秒）");
                // 按本局实际可否跨血线客观给出零或一次的期望。
                int expectedEnrage = canEnrage ? 1 : 0;
                // 检查独立狂暴出现次数与状态标记相符。
                check(enrageStarts == expectedEnrage && owner.Enraged == canEnrage,
                    // 失败信息带当前配置的血线。
                    $"第{chapter}章独立狂暴（配置血线={Balance.BossEnrageHpRatio:R}，期望={expectedEnrage}次，实际={enrageStarts}次）");
                // 预警第三圈首招后还没收招，游标此时仍应指向第一项。
                check(owner.NextSkillIndex == 0, $"第{chapter}章第三圈首招收招前顺位保持为0，实际={owner.NextSkillIndex}");
                // 把本章实测轮转和计数留在最终摘要。
                summaries.Add("ch=" + chapter + ",starts=" + starts.Count + ",enrage=" + enrageStarts + ",rotation=" + string.Join(",", rotation));
            }
        }
        // 任何异常都走复位，不串到后续夹具。
        finally
        {
            // 移除当前这次隔离棋局的订阅。
            RevEvent.RemoveAllByOwner(eventOwner);
            // 回收这次造局的敌方状态机。
            battle.StopEnemyAI();
        }
    }
    // 把六章真正跑过的摘要交回调用方。
    return string.Join("\n", summaries);
}

/// <summary>按两轮完整播放、最长轮转冷却、插入狂暴和固定步取整估算观察上界。</summary>
// 给循环测试估算有界等待，输入是本章实际队列和章号。
private static float BossPacingWindow(IReadOnlyList<BossSkillKind> rotation, int chapter)
{
    // 读取当前固定模拟步长。
    float step = Balance.BattleSimulationStepSeconds;
    // 在各招之间预算收招、公共间隔及两步状态交接余量。
    float betweenCasts = Balance.BossRecoverSeconds + Balance.BossSkillGapSeconds + step * 2f;
    // 累加完整一圈各招可能用到的时间。
    float round = 0f;
    // 保存全圈可能用到的最长独立冷却。
    float longestCooldown = 0f;
    // 遍历实际主动队列，逐招读配置。
    foreach (BossSkillKind kind in rotation)
    {
        // 取得这招的蓄力、分段和间隔数据。
        BossSkillDef definition = BossSkillCatalog.Get(kind);
        // 加上段间时间及收招间隔，给这一段的阶段边界留位置。
        round += definition.Windup + (definition.Count - 1) * definition.Interval + betweenCasts;
        // 考虑正常倍率时该招的有效冷却。
        longestCooldown = Math.Max(longestCooldown, BossSkillCatalog.CooldownFor(kind, chapter, false));
        // 也考虑狂暴倍率，使用两种情况下观测到的最长配置。
        longestCooldown = Math.Max(longestCooldown, BossSkillCatalog.CooldownFor(kind, chapter, true));
    }
    // 从开场开始，两圈都留出真实出招与最慢冷却的预算。
    return Balance.BossFirstSkillSeconds + 2f * (round + longestCooldown)
        // 为独立插入的狂暴和最后一次边界观察留余量。
        + BossSkillCatalog.Get(BossSkillKind.Enrage).Windup + betweenCasts + step * 2f;
}
```

</details>

## 🧪 用合法调参和提前出招做对照

**“没有调查，没有发言权”**。说新测试既能跟表、又能抓到错误，得让两种情况都执行。有一次配方改得比较明显。第一章把狙击排到横扫前面，狙击单招的冷却改为一百八十秒，蓄力改成六秒。还调整了首招等待、公共间隔与狂暴血线，把章节冷却和伤害增量归零，把狂暴冷却倍率设成一。这些输入用可单独加载的导表目录送进真实控制台。程序仍然逐章验证真实回执，第一章摘要确实是狙击先出场。场景总量和断言条数与正式导表的全量运行一致。说明合法的这组配方已经走到了玩法检查，绿灯来自完成了测试。

狂暴另跑了两个边界。血线设成零，活棋有至少一点生命，无法在存活时踩到该线，摘要里狂暴为零。把血线设成一，一开始满血也满足此时的触发条件，独立狂暴先走，后面普通队列仍照原顺位。两个用例走同一个 Boss 单项入口。它们帮忙抓出写死“削掉七成血后一定狂暴”的旧习惯。实际期望要从配置、主将的最大生命和真实受击结果推出来。

| 用的哪份输入 | 实际执行范围 | 得到的结果 |
| --- | --- | --- |
| 正式导表，提交 `1a5101a3` | 远征默认全量 | 219 个场景、5,620 条断言通过 |
| 改行序、狙击冷却与蓄力以及若干平衡值 | 远征默认全量 | 同样 219 个场景、5,620 条断言通过，第一章先狙击 |
| 狂暴血线改为 `0` 或 `1` | 分别执行 `boss` 单项 | 9 个场景分别完成，断言数为 1,117 和 1,120，狂暴次数符合各自条件 |
| 保留合法调参，临时关掉技能独立冷却 | `boss` 单项，编译成功后运行 | 第一章狙击提前，程序返回 `1` |

### 让一次真正错误的狙击提前

第二轮只破坏一个条件。在临时编译副本里，原来给本招写的是「当前收招时刻加上本招冷却」，把它改成「当前收招时刻」就结束。公共间隔、原来的出招逻辑和这份合法的新表都照常保留。于是同样的第一章要继续跑两圈，狙击会早早走到准备释放的位置。测试从上次收招拿到的是 `6.875` 秒，加配置的 `180` 秒，得到 `186.875` 秒。实际在 `60` 秒就收到了下一次狙击预警，直接触发如下错误。 [当前冷却断言](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Battle/Diagnostics/Boss/BattleService.BossPacingChecks.cs#L84)

```text
CombatAttackRegression FAILED: System.InvalidOperationException: Boss 回归失败：第1章 Snipe 应从实际收招时计冷却（最早=186.875秒，实际=60秒）
```

这一条失败有具体对象、实际时刻、期望边界和退出码。**测试真正抓到了“收招后没等够”。** 观察前要确认反例的项目编译也成功。最初试过往项目里再加一份临时源码，旧文件还在，编译器报类重复。控制台也是红色，连技能逻辑都没启动。后来改为在临时工程的编译列表里排除原文件，再加入修改过的副本，才得到上面这条行为失败。做反例时，这个小坑和最初的 `RevLogLevel` 是同一类分辨能力。每次都去看最先失败的真实阶段。

**“这种态度，就是实事求是的态度。”** 调参会不会误报，由同一提交的合法输入对照回答。会不会漏过真正的规则错误，由编译成功后的行为反例回答。一组数字能说明这两类变化都被区分出来，也能说明实测范围。9 个 Boss 场景适合找招式调度问题，默认全量还覆盖普通攻击、占格、反馈和其它组合。实装画面、手感、正式包首屏分别在有关的实际入口取证。 [本次云端离线任务](https://github.com/Yokino337088/RevGame/actions/runs/47480806561/job/145551023644) · [同一提交的 Unity 脚本编译](https://github.com/Yokino337088/RevGame/actions/runs/47480806555/job/145551023981)

### 为什么 GitHub 能看到断言失败

回归的 `Assert` 先记录这一条断言，再把失败抛给控制台入口。入口写错误详情和调用栈，返回非零退出码，最后清理这一轮装配的数据。Runner（实际执行命令的机器）收到失败状态，于是给这个步骤标红。这里还有一个常见的假通过。脚本后面再加一条总能运行的命令，或者用忽略退出码的方式把失败变绿，流水线会留下一个漂亮的运行结果，唯一丢掉的是它原来要告诉你的问题。 [基本断言](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/Program.cs#L764) · [失败退出与配置复位](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/Program.cs#L143)

```csharp
// 接收一个已计算好的真假和失败原因。真表示预期与观察匹配。
private static void Assert(bool condition, string message)
{
    // 记录实际走到的断言数量。
    _assertions++;

    // 只有条件为假才进入失败出口。
    if (!condition)
    {
        // 抛出带业务信息的异常，避免继续走后面的成功出口。
        throw new InvalidOperationException(message);
    }
}
```

```csharp
// 顶层统一接住配置加载或规则运行抛出的异常。
catch (Exception error)
{
    // 把首个失败原因和调用栈写到标准错误，Runner 可以采集。
    Console.Error.WriteLine("CombatAttackRegression FAILED: " + error);
    // 把本次失败通过非零退出码交给 dotnet 和 Actions。
    return 1;
}
// 无论成功或失败都运行这里。
finally
{
    // 归还装配过的配置，避免后续进程内用例沿用旧表。
    GameConfig.Reset();
}
```

## ⚙ 把工作流逐行读一遍

开始修工作流前，要先决定希望红灯说明什么。原来用一个 `dotnet run` 同时编译、运行，名字又只写“远征规则全量回归”。新流程先设「编译远征离线测试」，通过以后再跑同一个产物的默认全量入口，把故障层直接摆到 Actions 左侧。查错时点击第一处红色步骤就能分清是程序没生成，还是已经进入棋局并发现有规则不对。编译和运行用同一项目、同一 Release 配置，后一步用 `--no-build` 运行刚才的产物。复现时如果改过代码，先重新编译，免得在本机追一份旧程序的结果。 [本次真实工作流](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.github/workflows/revgame-policy.yml#L63) · [dotnet run 参数说明](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-run#options)

### 工作流什么时候运行

这个文件头决定哪些事会派发检查。向 `main` 推送，或提交面向 `main` 的拉取请求，都可以触发。原生库和 AB（资源包）回写也有同步通知，所以另接两种 `repository_dispatch`。每个对应任务读通知里的 SHA，和它这次要检查的提交对上才运行。**源码提交、同步产物提交、后续检查回执要看成相互对应的三份信息。** 比如资源文件刚回写到一个新提交，出包要选含这批资源的新提交并查它的检查结果。旧提交的绿色截图用来帮助回顾，代替不了新提交的回执。 [触发配置与任务条件](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.github/workflows/revgame-policy.yml#L1)

```yaml
# Actions 页面显示的工作流名字。
name: RevGame 规范检查

# 下面列出会启动这套检查的事件。
on:
  # 有面向 main 的拉取请求时触发。
  pull_request:
    # 匹配目标分支 main。
    branches: [main]
  # 有提交推送时触发。
  push:
    # 这里只监听推到 main 的普通提交。
    branches: [main]
  # 也接收仓库的同步事件。
  repository_dispatch:
    # 只接原生库和三端 AB 回写完成后发送的这两类通知。
    types: [revgame-native-synced, revgame-ab-synced]
  # 在 Actions 界面还可以手工启动这套规范检查。
  workflow_dispatch:

# 声明工作流使用的默认权限。
permissions:
  # 读仓库内容即可执行这一组检查。
  contents: read

# 从这里开始是具体工作任务。
jobs:
```

### offline-rules 这个任务具体做了什么

下面把这个任务从名字到最后一个围棋命令完整列出。它同时承担远征和围棋两套离线规则，因此**围棋失败与远征失败要能分别观察**。以前先跑的远征报错，后一个围棋被默认跳过。这次把围棋的条件写清楚。执行环境能装好 .NET，而且整个工作流还未取消，就让围棋自己的命令跑出一个结果。远征前面报的错误仍决定这个任务要标红。 [实际 offline-rules 定义](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.github/workflows/revgame-policy.yml#L63)

```yaml
# 这个 job 的标识。后面的发布门禁也按这个名字查验。
offline-rules:
  # 普通事件直接进任务。同步通知按负载中的 SHA 核对当前运行的提交。
  if: github.event_name != 'repository_dispatch' || github.event.client_payload.sha == github.sha
  # 把这项离线规则回归分派给 Ubuntu runner。
  runs-on: ubuntu-latest
  # 按顺序执行下列步骤，每一步都有自己的结果。
  steps:
    # 检出工作流选定的提交，后面读这份源码和导表。
    - uses: actions/checkout@v4
    # 给 SDK 安装步骤一个稳定的引用 ID。
    - id: offline-dotnet
      # 调用官方 .NET SDK 安装动作。
      uses: actions/setup-dotnet@v4
      # 下面传入此动作的配置。
      with:
        # 选择 .NET 10 系列，和离线测试工程的目标框架一致。
        dotnet-version: '10.0.x'
    # 编译单列一步，缺类、缺方法等错误归到这里。
    - name: 编译远征离线测试
      # 构建远征控制台程序的 Release 配置，便于与本机命令对齐。
      run: dotnet build RevGame_Client/Tests/CombatAttackRegression/CombatAttackRegression.csproj -c Release
    # 运行默认全量远征断言，无需猜选哪个子模式。
    - name: 远征规则全量回归
      # 运行刚编译的同一产物。之前的编译失败时，这步按默认条件跳过。
      run: dotnet run --project RevGame_Client/Tests/CombatAttackRegression/CombatAttackRegression.csproj -c Release --no-build
    # 另一套围棋规则的回归入口，使用自己的工程文件。
    - name: 围棋规则回归
      # 运行未取消且 SDK 安装成功就继续，远征失败也能取得独立围棋结果。
      if: ${{ !cancelled() && steps.offline-dotnet.outcome == 'success' }}
      # 编译并运行围棋控制台回归，它自己的退出码照常记录。
      run: dotnet run --project tools/PvpRulesChecks/PvpRulesChecks.csproj -c Release
```

新手读到三个小词很容易混。`id: offline-dotnet` 是给“装 SDK”这一步起的固定引用名。`steps.offline-dotnet.outcome` 读取该步骤真实的运行结果。`!cancelled()` 则要求当前运行没有被取消。Actions 没有显式的状态判断时通常会自动要求先前步骤成功。所以围棋新增这一行后，可以在远征编译或断言失败时独立给反馈。若检出或 SDK 安装本身失败，安装结果不满足条件，围棋也无需在坏环境里盲跑一遍。没使用遮掉真实失败的 `continue-on-error`，两个结果都有自己的颜色，便利的是查错，门禁仍能挡住有问题的提交。 [GitHub 状态表达式](https://docs.github.com/en/actions/reference/workflows-and-actions/expressions#status-check-functions) · [读取 steps 的 outcome](https://docs.github.com/en/actions/reference/workflows-and-actions/contexts#steps-context)

### 为什么发包要查同一次提交的任务

规范检查与 Unity 脚本编译各有工作流，离线构建成功只覆盖这一个控制台入口。RevGame 的正式出包门禁读取目标 SHA 的常规检查回执。它在规范检查工作流中查规范、离线规则和决斗预测，在 Unity 工作流中再查脚本编译。遇到同步回写使用的是该提交对应的通知运行。即使工作流总体显示绿色，也要确认指定任务确实执行并完成，不能把被跳过的检查算过了。这里是一份任务名单，修改某个任务的名字时要一起搜一遍它的消费者。 [发布门禁要求](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/tools/UnityCI/release_checks.py#L12) · [按 SHA 和任务结果做匹配](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/tools/UnityCI/release_checks.py#L60)

```python
# 把出包依赖的工作流文件和任务显示名明确列在一起。
REQUIRED = {
    # 一个规范工作流同时提供规则检查、离线任务和原生决斗预测。
    "revgame-policy.yml": ("revgame-policy", "offline-rules", "duel-prediction"),
    # Unity 脚本编译从另一个工作流读取结果。
    "revgame-gameci-personal-smoke.yml": ("Unity 脚本编译",),
}
```

本轮目标提交 `1a5101a3` 的离线任务确实出现三项通过，分别是编译远征、远征全量回归、围棋规则回归。规范检查和决斗预测也通过。另一个工作流在同一提交通过 Unity 脚本编译。这些可以从两条云端记录直接打开。今后排查到运行仍在排队、失败或已取消时，就把该状态如实记下来，从当前 SHA 找补跑或修复。找一个昨天的绿色结果截图贴上去，最可能先骗过的是自己。 [规范与离线结果](https://github.com/Yokino337088/RevGame/actions/runs/47480806561/job/145551023644) · [同一提交的 Unity 编译](https://github.com/Yokino337088/RevGame/actions/runs/47480806555/job/145551023981)

## 🧭 下次照着这套顺序做

下面按一次改动的顺序来走。每一步都能在 RevGame 仓库根找到入口。先用 `git rev-parse HEAD` 记当前验收起点。读线上任务时看它使用的提交，以及第一个失败步骤。只拿电脑上还能跑起来的旧提交和 Actions 上的新提交对比，容易把两份源代码的差异认成平台问题。

### 1　先把官方输入跑一遍

项目使用 .NET 10 SDK。以下是 Windows PowerShell 的一套命令，与 Actions 离线步骤的项目、Release 配置和运行入口一致。第一次执行就看哪一条先失败。修改以后重新从编译开始跑，最后核对实际场景和断言数量。若机器列出多个 SDK，还可以用 `dotnet --version` 在仓库根查看这次选中的版本。 [控制台回归约定与命令](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.codex/skills/revgame-development/references/github-actions.md)

```powershell
# 记下当前提交以及终端能用的 SDK。
git rev-parse HEAD
dotnet --list-sdks

# 对照 Actions，构建和运行同一个 Release 工程。
$project = 'RevGame_Client/Tests/CombatAttackRegression/CombatAttackRegression.csproj'
dotnet build $project -c Release
if ($LASTEXITCODE -ne 0) { throw '编译失败，先看输出中第一条错误' }

# 不传应用参数，运行完整远征回归。
dotnet run --project $project -c Release --no-build
if ($LASTEXITCODE -ne 0) { throw '远征失败，保留第一处偏差' }

# 围棋工程单独执行。需要排查两套结果时也可直接单跑本命令。
dotnet run --project tools/PvpRulesChecks/PvpRulesChecks.csproj -c Release
if ($LASTEXITCODE -ne 0) { throw '围棋回归失败' }
```

定位编译时，复制文件名、行号和 `CS` 编号，别先记最后一句“失败”。定位规则时，先把原始错误抄出四个值，哪一章、哪一招、应该发生什么、实际发生什么。若程序连配置也没建好，就报告具体表和错误行。要改的是一项策划数值时，检查用例的预期有没有随合法输入走。要改的是真正的规则约定时，把新约定写成可检查的前后条件，再继续修改战斗和测试。

### 2　在独立的导表副本里调一次

把本次正式导出的数据目录复制到仓库忽略的 `.codex/work`。下面创建一份唯一的目录，正式目录仍可以继续供默认回归用。对照导表的字段名修改副本。改表后使用 `--` 把参数传给控制台应用。第一个参数是数据目录，第二个可选参数表示只跑某个专题。输入有空格时给路径加引号。可以先用 `boss` 读清各章轮转，再去掉这个参数用同一份导表跑全量。 [运行模式和配置路径](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/Tests/CombatAttackRegression/Program.cs#L23)

```powershell
# 把导出的目录复制到新路径，供本次对照使用。
$sourceData = (Resolve-Path 'RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data').Path
$work = (New-Item -ItemType Directory -Path '.codex/work' -Force).FullName
$variant = Join-Path $work ('expedition-tuned-' + [Guid]::NewGuid().ToString('N'))
Copy-Item -LiteralPath $sourceData -Destination $variant -Recurse
Write-Output $variant
```

在这个副本的 `BossSkillConfig.txt` 里找到 `Snipe` 行，把它放到 `Cleave` 行之前，单看列名就能找到 `Cooldown` 和 `Windup`。分别填 `180` 和 `6`，其余列照原样保留。然后在同一目录的 `BalanceRule.txt` 里按键改值，保持每行的制表符分隔。下面是本次对照所用的其余参数，一项不清楚可以先改一个，再比两次结果。 [技能导表的实际字段](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BossSkillConfig.txt) · [章节和平衡参数](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BalanceRule.txt#L64)

| 要改的键 | 本次值 | 测的是哪一类变化 |
| --- | --- | --- |
| `Boss.FirstSkillSeconds` | `0` | 主动首招的开场可配为零等待 |
| `Boss.SkillGapSeconds` | `2.3` | 公共间隔单独生效 |
| `Boss.EnrageHpRatio` | `0.12` | 测试按实际血线造局 |
| `Boss.EnrageCooldownScale` | `1` | 狂暴冷却可以等于普通冷却 |
| `Boss.CooldownPerChapter` | `0` | 跨章冷却可以没有数值差 |
| `Boss.PowerPerChapter` | `0` | 跨章伤害倍率可以相等 |

```powershell
# 先找清第一章首招和重复冷却，再核对其它交互仍能跑通。
dotnet run --project $project -c Release --no-build -- "$variant" boss
if ($LASTEXITCODE -ne 0) { throw 'Boss 专项回归失败' }
dotnet run --project $project -c Release --no-build -- "$variant"
if ($LASTEXITCODE -ne 0) { throw '调参后的全量回归失败' }
```

### 3　亲手做一次能编译的反例

继续使用刚才的那份合法调参，保持 `$variant` 指向它。下面这段练习适合在 Windows PowerShell 从同一仓库根执行。需要 Python 和 .NET SDK。它在忽略目录里建立独立的控制台工程，只把本次编译用的状态机副本改坏。编译成功以后，才检查这次红灯是否由第一章狙击提前导致。临时编译目录随脚本结束回收，前面那份可反复练习的导表副本留在它原来的位置。

判断有效反例同时看三件事。**临时项目能生成，程序确实跑到了指定规则，退出码也确实为非零。** 看到缺类型、重复类或打不开配置，就先修试验的装配。实际输出中出现狙击冷却的期望时刻和实测时间，才算复现到这一处。试完再用同一份导表跑一次原有控制台程序，绿灯应该回来。这样可以把数据变化、测试环境和玩法错误各自定位到具体步骤。

<details>
<summary>展开可复制的临时反例练习</summary>

```powershell
# 从仓库根运行，$variant 是已调过狙击的导表副本。
$OutputEncoding = [Text.UTF8Encoding]::new($false)
@'
from pathlib import Path
from tempfile import TemporaryDirectory
from xml.etree import ElementTree as ET
import subprocess
import sys

# 实际工程用于读生产文件，自己建一个一次性的编译目录。
root = Path.cwd()
variant = Path(sys.argv[1]).resolve(strict=True)
scratch = (root / ".codex/work").resolve()
scratch.mkdir(parents=True, exist_ok=True)
assert variant.is_relative_to(scratch)
assets = (root / "RevGame_Client/UnityProject/RevGame.Unity/Assets").resolve()
project = (root / "RevGame_Client/Tests/CombatAttackRegression/CombatAttackRegression.csproj").resolve()
source = "GameScripts/Battle/AI/Boss/BossStates.cs"

with TemporaryDirectory(prefix="boss-cooldown-fault-", dir=scratch) as name:
    home = Path(name).resolve()
    assert home.parent == scratch

    # 只在这个目录写一份临时状态机，去掉单招的冷却累加。
    original = (assets / source).read_text(encoding="utf-8-sig")
    good = "Owner.SkillReadyAt[(int)Kind] = Owner.Elapsed + BossSkillCatalog.CooldownFor(Kind, Owner.Chapter, Owner.Enraged);"
    assert original.count(good) == 1
    mutant = home / "BossStates.WithoutCooldown.cs"
    mutant.write_text(original.replace(good, "Owner.SkillReadyAt[(int)Kind] = Owner.Elapsed;"), encoding="utf-8")

    # 复制测试项目配置并将链接路径指回原来的代码。
    temp_project = ET.parse(project).getroot()
    temp_project.find("./PropertyGroup/GameAssets").text = assets.as_posix()
    for item in temp_project.findall("./ItemGroup/Compile"):
        include = item.attrib["Include"]
        if "$(" not in include:
            item.set("Include", ";".join((project.parent / path).as_posix() for path in include.split(";")))
        elif include == "$(GameAssets)/GameScripts/Battle/**/*.cs":
            # 排除原文件，让编译器只看同名类型的临时版本。
            item.set("Exclude", "$(GameAssets)/" + source)

    # 这份工程里只替换这一份生产文件。
    items = ET.SubElement(temp_project, "ItemGroup")
    ET.SubElement(items, "Compile", Include=mutant.as_posix())
    isolated = home / project.name
    ET.ElementTree(temp_project).write(isolated, encoding="utf-8")

    # 先要求成功生成，才能把后续程序红灯解释成行为反例。
    subprocess.run(["dotnet", "build", str(isolated), "-c", "Release"], check=True)
    binary = home / "bin/Release/net10.0/CombatAttackRegression.dll"

    # 把同一份合法调参送入临时程序，核对真实规则失败的内容。
    run = subprocess.run(["dotnet", str(binary), str(variant), "boss"],
                         capture_output=True, text=True, encoding="utf-8")
    print(run.stdout)
    print(run.stderr, file=sys.stderr)
    assert run.returncode == 1 and "Snipe 应从实际收招时计冷却" in run.stderr
'@ | python - $variant
```

</details>

### 4　提交后核对这次运行的每个结果

本地首先跑当前正式导表的默认全量。专项是定位工具，跑完一招之后仍要把同一提交下其他规则跑全。框架接口、配置或出招机制变更时，一起核查对应引用、夹具和断言。提交前运行项目的 `RevPolicy/check.py --staged`，核对本次范围。推送后在 Actions 找到目标 SHA，先看编译，再看远征全量，最后看围棋各自的结果。涉及 Unity 脚本的变更，跟到同提交的脚本编译。 [继续进阶看第 05 篇](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-05-%E6%80%8E%E6%A0%B7%E8%AE%A9%E5%9B%9E%E5%BD%92%E6%B5%8B%E8%AF%95%E7%9C%9F%E7%9A%84%E4%BC%9A%E5%88%A4%E5%8D%B7) · [出包门禁与同提交回执](https://github.com/Yokino337088/RevGame/wiki/%E4%BB%8E%E6%8F%90%E4%BA%A4%E6%A3%80%E6%9F%A5%E5%88%B0%E5%85%A8%E5%B9%B3%E5%8F%B0%E5%8F%91%E5%B8%83)

把一份能传给同事的结果写成五个具体项。**提交是哪个，跑了哪份表，哪条边界是期望，实际日志看到了什么，结果在哪个 job。** 若下次再报红，别人可以用同一个输入复现并开始定位。到这里，团队既能把合法调参顺利推过去，又能对真的提前出招、错乱顺位和迟迟不收招保留明确的失败。读完整工作流与发布路线时，按仓库随版本维护的开发技能查。 [RevGame 开发技能中的工作流和回归入口](https://github.com/Yokino337088/RevGame/blob/1a5101a37433f705feacf04cf8d85f366d5c4c14/.codex/skills/revgame-development/references/github-actions.md) · [返回 AI 自动化工作流](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81)
