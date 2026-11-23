🎮 玩家点「第一章」，看见过场一闪，棋盘出来了。手牌没出来，按钮也点不动。Agent（会读代码、执行工具和检查结果的 AI）却递来一句「任务完成，编译通过」。这份成绩单能证明代码编过，离「这关能玩」还差一盘棋。**Revolution 的 AI 自动化把做功能、改资产、出包和验收接到同一套真实入口上。RevGame 用它把那一盘棋查明白。**

## 🧭 一次改动怎么走到玩家手里

假设策划提了一个任务：调整第一章入口的显示和准备阶段的数据，玩家仍须从大厅顺利进战场，返回后还能再来一次。先和代码里的真实入口对上。查大厅如何把「点第一章」交给游戏流程，查配置从哪里来，再看首屏由谁宣告就绪。边改边明确每一步可以拿什么结果验收。 [场景交接与首屏源码](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs) · [RevGame 的业务接入](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/automatic-delivery.md)

```mermaid
flowchart LR
    Need["玩家需求与验收条件"] --> Rules["AGENTS.md 和 Skill<br/>决定改哪一层"]
    Rules --> Work["写业务代码<br/>RevCLI 改 Unity 资产"]
    Work --> Compile["需要时先导表<br/>刷新并核对最后一次编译回执"]
    Compile --> Assets["涉及打包资源时<br/>按目标验证并出 AB"]
    Compile --> Play["Editor Play 业务回归"]
    Assets --> Play
    Play --> Release["需要时构建并验目标游戏包"]
    Play --> Fix["留证据、查源码、复测"]
    Fix --> Work
```

📋 每次只按本任务经过需要的关卡。比如只改一条战斗规则，可能先用引擎外用例检查，再进 Editor Play（在编辑器里运行游戏）。改了首屏用的图或表，得额外验资源。**开发迭代默认用 Editor Play。只有交付要求或目标设备上的问题需要独立 Player（打包后可直接运行的游戏）时，才走游戏包流程。** [项目验收与交付约定](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/project-acceptance.md)

| 读到的词 | 它在 RevGame 里干什么 | 当场核对什么 |
| --- | --- | --- |
| `AGENTS.md`、Skill（给 Agent 看的一份专题操作指南） | 仓库规则先定边界，命中专题后读框架和本项目的做法 | 某段功能的真入口、代码放哪儿、谁有权提交和清理 |
| 插件、钩子（在指定时刻触发的脚本） | RevGame 插件补目标工程上下文。Revolution 插件提供框架专题和工具；Git 提交钩子会检查暂存改动 | 工作目录是否属于本项目、实际加载了什么、检查器查的是哪批文件 |
| RevCLI（从终端发指令的工具） | 找场景、改预制体、创建数据资产、导表、查编译和构建 | 真实注册的动作、目标工程、工单结果、落盘后的资产 |
| AB（AssetBundle，资源包） | 把图、声音、配置等按平台装好，让游戏按约定的名字取到 | 目标平台、资源映射、包依赖和本次实际替换的文件 |
| RevMCP（把工具接给 Agent 的接口） | 发现当前实例的能力，调用工具，执行有断言与清理的计划 | 回执身份、业务字段、错误、退出是否完成 |
| RevGM（开发态 GM 命令入口） | 按注册的命令布置隔离测试条件或走项目已有动作 | 命令完整名、作用范围、改变了什么、怎么归还 |

💡 **框架提供通用能力，RevGame 定义“这款游戏怎样算成功”。** 比如场景加载框架能等 Unity 完成切换。哪些手牌和画面齐了才允许操作，场景失败如何回大厅，哪些进度需要保存，都由项目业务写清楚。碰到旧任务还在回调或两个请求抢着进场，用已有门面接许可、等待和退场。**AI 可以加快查找和执行，项目里的规则仍要能让任何一个同事从源码追到结果。** [项目协作规定](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/AGENTS.md) · [框架自动交付契约](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-framework/references/automatic-delivery.md)

## 🔎 第一章到底要验哪三件事

1. **玩家能触发。** 从大厅正常点章节入口。看选中的是第一章，过场只接一次，首屏出现且准备期能交互。
2. **资源和规则真到了。** 看真实运行状态、棋盘、手牌与错误日志。改过资源就用正式 AB 加载跑冷启动（先退出 Play 再启动，按真实包重新加载）。如需证明整章规则，再按关卡需求验每轮、结算和解锁。
3. **离场和重入有交代。** 回大厅后检查前一局的界面、资源归属、任务是否收尾。重新进入同一章，确认旧局的迟到工作不会跑到新局。

🧪 RevGame 有两条可参照的线路。`first-chapter-delivery.json` 的外层先测无尽进退、域与隔离存档，末段用专用夹具（给测试准备并回收环境的现成用例）验证第一章真实 AB 的进退。另有第一章玩家业务流程样例，走章节、手牌、开战、结算和返回。看清它的加载方式和测试倍率，再决定哪一份证据能回答手上的问题。 [真实 AB 交付计划](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/tools/automation/first-chapter-delivery.json) · [第一章业务流程用例及范围](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/Tests/BusinessFlowAutomation/README.md)

😄 「大力出奇迹」适合喊口号。遇到加载，看**请求是否受理、什么时候真可玩、退出有没有收尾**。把三件事合成一个「成功」，就像看到快递显示「已揽收」，转身就去客厅开箱。

## ✅ 本文核对过哪一层

2026 年 11 月 23 日，使用 Revolution 插件对 RevGame 的在线 Unity `2022.3.15f1c1` 调用 `rev_bind` → `rev_discover` → `rev_call`。`editor.status` 回执显示工程身份匹配，`playing=false`、`compiling=false`。随后用 `rev_run` 执行一条只读计划，核对两个状态和 Unity 版本字段，三条断言通过。在该编辑态发现游戏动作时返回需要未暂停的 Play。**这次只验证连接、发现与断言机制。章节实战、导表和构建请按各篇步骤在自己的目标环境验收。** 源码引用以 RevGame 提交 `d1592a7` 为主。 [去第 06 篇看完整计划](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-06-%E6%80%8E%E6%A0%B7%E8%AE%A9-Agent-%E7%94%A8-RevMCP-%E5%92%8C-RevGM-%E6%B5%8B%E6%B8%B8%E6%88%8F)

[回工作流目录](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81) · [下一篇 · 怎样让 AI 按项目规矩写代码](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-01-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%8C%89%E9%A1%B9%E7%9B%AE%E8%A7%84%E7%9F%A9%E5%86%99%E4%BB%A3%E7%A0%81)
