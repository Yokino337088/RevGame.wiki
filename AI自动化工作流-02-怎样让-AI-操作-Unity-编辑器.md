🕹️ 玩家从大厅点「远征」才能走到第一章。开发时，有人说「大厅按钮明明在 Prefab 里」，另一个人打开游戏却点不到。很可能一个在看磁盘上的模板，一个在看游戏里的对象。**先确认连到哪一个 Unity、它正处于什么状态、要检查的是资产还是运行中的对象。** 下面先读一次真的大厅按钮，再看什么时候可以把新脚本交给 Play（编辑器里的试玩模式）。

## 🔌 RevCLI 怎样把任务交给 Unity

RevCLI（Revolution 的命令行工具）是项目旁边的一个 Python 程序。它把「查场景」「看按钮属性」「保存 Prefab」这些动作传给工程里的 Editor Bridge（编辑器桥接代码）。Unity 在主线程执行注册过的动作，返回结构化回执，Agent 就能按字段核对结果。**装了 Python 或看到命令清单，只能证明工具在。动作能不能运行，要问目标 Unity。** [项目随附的 RevCLI 说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevCLI/README.md) · [Unity 桥实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationBridge.cs)

日常做场景和资源用 RevCLI，故障排查里的短查询也可以直接走它。RevGame 的多步业务验收优先用常驻 RevMCP（供 Agent 使用的自动化服务），由计划等游戏达到目标状态、核对条件并收尾。**编辑器负责确认东西做进工程，运行中的游戏负责证明玩家用得到。** [编辑器操作 Skill](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-unity-editor/SKILL.md) · [项目验收细则](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/project-acceptance.md)

## 找准工程，再看看谁正在使用它

从 **RevGame 仓库根目录**打开 PowerShell。下面让 Windows 的 Python 启动器给出解释器路径，后续直接用这个解释器。RevCLI 需要 Python 3.10 或更新版本，常规操作使用 Python 标准库。工程位置通过 `--project` 显式传入，`--mode live` 表示用这个工程的在线编辑器。 [连接配方](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-unity-editor/references/reconnect.md)

```powershell
$revPython = py -3 -c 'import sys; print(sys.executable)'
& $revPython --version
$revCli = 'RevGame_Client/UnityProject/Revolution.RevCLI/rev.py'
$revProject = (Resolve-Path 'RevGame_Client/UnityProject/RevGame.Unity').Path

& $revPython $revCli --project $revProject --mode live --full editor status
& $revPython $revCli --project $revProject --mode live --full scene list
& $revPython $revCli --project $revProject --mode live --full editor selection
```

- 🔎 **核对回执里的工程路径、编辑状态和现场。** `playing` 表示是否正在试玩，`compiling` 是正在编译，`updating` 是还在更新导入。`scene list` 里的 `dirty` 表示某个场景有未保存改动，`editor selection` 显示用户选中的对象。已有 Play 对局先交接，别把人家差一招的棋盘送走。只保存这次确实应该写入的目标。
- **连不上时先定位故障。** 用同一组路径执行 `doctor` 可以只读检查 Python、Unity 版本、桥和编译工具链。需要启动或恢复时，把脚本命令最后的 `editor status` 换为 `connect`。它会按需打开该工程、等待就绪、启动本机常驻服务并比对能力。读 `state`、`capabilityGap.missingInUnity` 和每步的 `fix`。已打开的项目继续用 live，第二个后台 Unity 会和原实例争工程锁。 [连接实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevCLI/revautomation/connect.py) · [故障排查](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-unity-editor/references/reconnect.md)
- 🧭 **查实际注册，再按契约传参数。** `commands --live --query prefab` 能筛出实际注册的 Prefab 动作，`commands --live --action prefab.inspect` 可进一步查允许的参数和运行环境。`commands.json` 是随工具附带的离线参考。如果离线有、在线没有，先查目标工程、快照版本和编译错误。 [RevCLI 参数分发](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevCLI/revautomation/cli.py)

## 🧪 读一次大厅按钮，练习怎样判断回执

Prefab（Unity 能重复加载的对象模板）里存的是组件和初始配置。下面在编辑态读大厅 `HomePanel.prefab` 下的 `btnPlay`，只查按钮组件的 `m_Interactable`（初始是否允许交互）。参数走 JSON（机器能读的参数表），对字段名和复杂参数比较稳妥。脚本临时传文件，退出时立即清理。 [具体动作实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationWorkspace.cs) · [大厅按钮资产](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/UI/Panel/HomePanel.prefab)

```powershell
$revPayload = [IO.Path]::GetTempFileName()
try {
    @{
        path = 'Assets/GameRes/UI/Panel/HomePanel.prefab'
        objectPath = 'btnPlay'
        type = 'UnityEngine.UI.Button'
        property = 'm_Interactable'
    } | ConvertTo-Json | Set-Content -LiteralPath $revPayload -Encoding UTF8

    & $revPython $revCli --project $revProject --mode live --full call prefab.inspect --json $revPayload
}
finally {
    Remove-Item -LiteralPath $revPayload
}
```

✅ 在 RevGame 的在线 Unity `2022.3.15f1c1` 编辑态复核时，活动场景是 `StartScene`，`dirty=false`。`prefab.inspect` 返回 `target.path=HomePanel/btnPlay`、`target.type=UnityEngine.UI.Button`，属性 `m_Interactable` 的值是 `"true"`。**这一次确认的是模板里的真实属性。** 玩家能否点中，还要在 Play 中看面板是否打开、有没有遮挡、点击事件是否到达，以及游戏是否进入选关。编辑器读到 `true` 就宣布第一章通关，那确实有点「李时珍的皮」了。 [运行态界面命中与编辑器查询的区别](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevCLI/README.md)

## ⏳ 改了脚本，怎样知道这版已经生效

当 C# 脚本、程序集定义（决定哪些脚本一起编译）、编译配置、脚本包或生成代码有变动时，先确认已交接用户对局、目标 Unity 是编辑态。最后一次写入之后按顺序执行以下命令。每行读完回执再继续。编译是把源码换成 Unity 实际能执行的代码，跨过这步才有资格验证新功能。 [RevGame 编译门槛](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/AGENTS.md) · [Unity 编译诊断实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationDiagnostics.cs)

```powershell
& $revPython $revCli --project $revProject --mode live --full editor refresh
& $revPython $revCli --project $revProject --mode live --full editor wait
& $revPython $revCli --project $revProject --mode live --full editor recompile
& $revPython $revCli --project $revProject --mode live --full editor wait
& $revPython $revCli --project $revProject --mode live --full editor compilation
```

1. **先导入，再重编。** `editor refresh` 让 Unity 看见磁盘改动，第一次 `editor wait` 等自动导入与可能触发的编译安定。忙的时候反复敲「编译」只会让排障更乱，没必要大力出奇迹。
2. 🧾 **抄下重编回执的 `id`。** 重编请求被接受之后，第二次 `editor wait` 等编辑器重新就绪。Unity 重载脚本域（重新装入脚本环境）后，旧对象标识和旧能力清单都要重新查询。
3. **拿本次编译结果核对。** 最后的 `editor compilation` 里，`data.requestId` 要等于重编回执的 `id`，`finished=true`、`compiling=false`、`failed=false`，并且 `messages` 没有 Error。ID 不同就继续核对当前请求与编译事件。遇到错误按回执的文件和行列修复，再走一轮。通过后重新发现实际能力，然后才进入 Play 或交付。验收中又动了脚本，也从最后一次写入后重新走。 [主动重编动作](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationScripts.cs) · [Editor Skill 的交付流程](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-unity-editor/SKILL.md)

## 顺序什么时候很要紧

几条互不依赖的短查询可以用 `batch.call` 减少往返。有先后依赖的工作，如导入后重编、Play 后等大厅可用，用显式等待的顺序计划（CLI 的 `pipeline` 或 RevMCP 的 `rev_run`）。**同一工程的写入、切场、构建和 Play 切换串行执行。** 长命令可用 `--detach` 返回后台工单编号，再用 `job <ID> --wait` 等终态。超时意味着这一趟没等到结果，先查原工单和实际状态。未知结果的写入直接重发，可能把一份改动做成两份。 [长工单与批量调用](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevCLI/README.md) · [等待、域失效和故障诊断](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-unity-editor/references/performance.md)

---

(AI自动化工作流-03-怎样让-AI-做出-Unity-资源)

[上一篇 · 01](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-01-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%8C%89%E9%A1%B9%E7%9B%AE%E8%A7%84%E7%9F%A9%E5%86%99%E4%BB%A3%E7%A0%81) · [回工作流目录](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81) · [下一篇 · 03](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-03-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E5%81%9A%E5%87%BA-Unity-%E8%B5%84%E6%BA%90)
