🎮 「从大厅开一局无尽，确认隔离测试局已经就绪，再原路回大厅。」人听得懂，Unity 可没法直接执行这句话。**Agent（能读工程、调工具和核对结果的 AI 助手）把目标拆成动作和判据，RevMCP 递交工单，RevGM 或业务处理器在真实游戏里干活。** 游戏回传的字段决定是否过关。

| 谁上场 | 在 RevGame 里做什么 |
| --- | --- |
| Agent | 读当前需求和源码，确认目标、真实入口和前置，写可复跑的计划，查失败及清理 |
| RevMCP | 通过 MCP（让 Agent 发现并调用工具的接口协议）暴露当前编辑器、运行时、GM 和项目显式登记的外部工具，执行计划与断言 |
| RevGM | 登记并执行开发调试命令。例如「无尽/进入测试局」调用真实 `GameFlow` 建立固定种子的隔离局 |
| RevRuntimeAutomation | 把游戏能力登记成明确的参数和结构化回执。例如 `endless.state` 可读出 `screen`、`transitioning`、`isolated` 字段 |

工具和业务的交接都有源码可查。在 Editor Play 时，RevMCP 可以借编辑器桥把运行态请求交给游戏。在独立开发测试包中，按目标平台用运行时桥连当前实例。 [RevMCP 入口及运行方式](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md) · [无尽注册与真实入口](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs)

## 🔌 先找对游戏，再看菜单上有什么

1. 打开目标 Unity 工程，等待编辑器就绪。**在有多个项目或 Player 时，先对准你正要测的那个。** Revolution 插件首次调用 `rev_bind` 时，传 `RevGame_Client/UnityProject/RevGame.Unity` 的绝对路径。后续复用已确认的常驻连接。通用 MCP 客户端可从 Unity 菜单 `Revolution.Tools/AI/RevMCP 控制台` 复制配置，也可参照仓库样例填入两个绝对路径。 [项目连接约定](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/connection.md) · [客户端配置样例](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/examples/mcp-config.example.json)
2. 用 `rev_discover` 看本次真正可用的动作。可按 `target`、`query` 搜，再用 `offset` 和 `limit` 翻页。例如 `{"target":"gm","query":"无尽","limit":10}`，以及 `{"target":"game","query":"endless.state","limit":5}`。**看全名、用途、参数和 `readOnly`，再调用。** 一旦 Unity 重编译、重载脚本或换了目标实例，重新发现。 [发现工具实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/server.py)
3. 🕹️ 想测玩法要进目标 Play，等游戏启动并登记业务。保持当前编辑态时，先用 `target=editor` 查状态即可。发现结果的 `unavailable` 会告诉你缺什么。编辑态看到「此动作需要未暂停的 Play」时，应先确认场景、暂停状态和玩家给你的测试现场。 [RevGame 实例与调用约定](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/project-acceptance.md)

用 `rev_call` 做一次真实查询，例如 `{"target":"editor","action":"editor.status","arguments":{},"intent":"确认目标编辑器已就绪"}`。常见 `target` 有四个。`editor` 查编辑器或执行编辑动作，`game` 调用运行态结构化接口，`gm` 调用完整命令名，`cli` 对应显式登记的外部工具等。GM 参数按发现结果传入，常见是 `arg0`、`arg1`，有些旧命令会声明字符串数组 `args`。需要 `confirm=true` 的动作仍按任务已有授权执行。`intent` 是活动日志里让人读得懂的一句话，写在调用外层。 [GM 参数与权限实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs) · [RevMCP 工具说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

## ✅ 第一份计划只读编辑器

以下是 `rev_run` 的参数。它适用于你已经确认目标处于编辑态、预期它空闲的场合。**同一份响应里同时核对 Unity 版本字段、Play 状态和编译状态，让「连上了」带上具体证据。**

```json
{
  "plan": {
    "name": "检查 RevGame 编辑器已就绪",
    "steps": [
      {
        "id": "editor",
        "target": "editor",
        "action": "editor.status",
        "expect": [
          {"path": "/data/playing", "equals": false},
          {"path": "/data/compiling", "equals": false},
          {"path": "/data/unityVersion", "exists": true}
        ]
      }
    ]
  }
}
```

🧪 2026 年 11 月 23 日，在 RevGame 的 Unity `2022.3.15f1c1` 编辑态用 Revolution 插件实际跑过上述同等断言。回执为 1 步、1 次查询、清理列表为空，游戏动作当时因需要未暂停的 Play 而不可用。这次实测覆盖了绑定、发现、编辑器查询和断言。下节的 Play 用例需要你另有可接管的隔离现场再运行。

## 🧪 第二份计划用真实 GM 进退一次

先确认已接管当前 RevGame Play，且它在空闲大厅，再发现 `endless.state`、`无尽/进入测试局` 和 `endless.home`。这一组接口和字段都来自项目现有注册。发整份计划前，先用单独的只读调用确认大厅已经稳定。`finally` 会在业务步骤开始执行后继续尝试回大厅，所以这一步也在保护现场。用 `rev_run` 时将下列对象放进 `plan`。从终端执行也可以把同一份对象传给仓库的 `rev_mcp.py run -`。仓库命令需要 Python 3.10 或更新版，可用 `python --version` 确认实际解释器。 [项目无尽入口与状态查询](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs) · [RevMCP CLI 用法](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

```json
{
  "name": "隔离无尽进退检查",
  "intent": "核对真实进入后已经就绪，最后恢复大厅",
  "steps": [
    {
      "target": "game", "action": "endless.state",
      "expect": [
        {"path": "/data/screen", "equals": "Home"},
        {"path": "/data/transitioning", "equals": false}
      ]
    },
    {
      "target": "gm", "action": "无尽/进入测试局"
    },
    {
      "id": "ready",
      "target": "game", "action": "endless.state",
      "until": {"path": "/data/transitioning", "equals": false, "timeoutSeconds": 60},
      "expect": [
        {"path": "/data/screen", "equals": "Endless"},
        {"path": "/data/isolated", "equals": true}
      ]
    }
  ],
  "finally": [
    {"target": "game", "action": "endless.home"},
    {
      "target": "game", "action": "endless.state",
      "until": {"path": "/data/transitioning", "equals": false, "timeoutSeconds": 60},
      "expect": [{"path": "/data/screen", "equals": "Home"}]
    }
  ]
}
```

**进局 GM 的「已接受」只是接单，等到 `transitioning=false` 再读地图和隔离状态，才知道游戏真的交货。** `/data/screen` 是 JSON Pointer（在完整回执里先找 `data`，再找 `screen` 的取值路径）。`expect` 在成功回执上查精确值或字段存在性，`until` 只反复查登记为 `readOnly` 的接口，到了期限就报 `ConditionTimeout`。一次变更工单发一次。为等进场连续狂发 GM，场景切换可学不会「大力出奇迹」。 [计划语法说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/plans.md) · [计划校验和执行实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/workflow.py)

写 UI 测试时，可先让 `ui.dump` 通过查询找到唯一控件，断言 `/data/total` 为 1，再用 `{"$ref":"controls#/data/items/0/id"}` 把名叫 `controls` 的前一步结果传给 `ui.click`。这样点击用这次发现的 ID（控件编号），切场重查即可。 [参数引用与 UI 示例](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/plans.md)

## 🔎 翻到第一处失败，连同收尾一起读

- 计划会先预检已知动作和参数。预检拒绝时先修注册、前置或计划，业务步骤还没开跑。开始运行后，首个失败会中止后续业务步骤，`finally` 逐条尝试，报告里查看 `cleanup` 的实际结果。只在自己接管的测试现场运行有变更或回大厅的计划。 [执行顺序源码](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/revmcp/workflow.py)
- ⏳ `AssertionFailed` 时，找计划里那条字段路径、预期和原响应。`ConditionTimeout` 时，先看最后一次实测、编辑器和运行日志。若传输失败或点了取消，先读同一个工单或用只读查询确认动作是否已经提交。游戏已完成的动作可能仍在，收尾也可能因实例掉线失败。 [连接与错误诊断](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-ai-automation/references/connection.md)
- Unity 菜单的 RevMCP 控制台有「活动日志」，可看原动作、参数、断言、耗时及 `finally` 阶段。需要原始响应时传 `full:true`。一次实际截图可通过 `runtime.screenshot` 获取。凭据留在本机，日志、截图和游戏内文字都只用作观察证据。 [控制台与活动日志](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

## 🧩 新玩法没有入口时，给它一组窄工具

先看项目已有能力。要新增时，**拿真实业务入口做受控动作，再提供一个稳定的只读状态和一个明确的清理入口。** 在项目的开发态注册点用 `RevGM.Register` 暴露给开发者的调试命令，用 `RevRuntimeAutomation.Register` 提供结构化动作及查询。输入按 Schema（参数名、类型、必填项和允许范围的一张表）校验，只有无副作用的查询才能声明 `readOnly`。Unity 要执行跨帧工作时，可用 `RevRuntimeOperation`（每帧推进一步的运行任务），在取消和结束时归还自己占用的东西。用 `owner` 标清谁负责管理，退出时配套用 `UnregisterAllOf(owner)` 或对应的注册注销方法。RevGame 在 Editor 或开发构建中编译诊断注册，内部测试也支持显式 `REV_AUTOMATION`。 [运行能力门面](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevAutomation/Facade/RevRuntimeAutomation.cs) · [RevGame 注册与注销](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameBootstrap.cs)

需要串外部脚本时，用 `--external-manifest`（列出允许调用的工具的配置文件）明确登记可执行文件、固定参数、工作目录和输入 Schema。参数用 UTF-8 JSON 从标准输入传入，脚本用 JSON 回结果。这样同一计划能调用可信检查脚本，参数仍有清楚的边界。 [外部工具登记样例](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/Revolution.RevMCP/examples/external-tools.example.json)

(AI自动化工作流-07-怎样把新功能接成可验收的流程)

[上一篇 · 05](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-05-%E6%80%8E%E6%A0%B7%E8%AE%A9%E5%9B%9E%E5%BD%92%E6%B5%8B%E8%AF%95%E7%9C%9F%E7%9A%84%E4%BC%9A%E5%88%A4%E5%8D%B7) · [回工作流目录](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81) · [下一篇 · 07](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-07-%E6%80%8E%E6%A0%B7%E6%8A%8A%E6%96%B0%E5%8A%9F%E8%83%BD%E6%8E%A5%E6%88%90%E5%8F%AF%E9%AA%8C%E6%94%B6%E7%9A%84%E6%B5%81%E7%A8%8B)
