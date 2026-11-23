🎮 玩家从大厅点进第一章。手快连点两下，屏幕只该换一回。测试员发现按钮没灰，又从开发入口试了一次，也应由同一套规则判断能不能开局。倘若 AI 在每个按钮里各写一遍判断，今天两处凑巧一样，明天加条件就容易出现两套规则。**RevGame 让 AI 先找负责这件事的业务入口，再按同一条路径写代码和验证。** [选关界面](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Lobby/LevelSelectPanel.cs) · [场景与页面流程](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs)

## 📚 打开项目后，先读哪几份东西

| 名称 | 大白话 | 在 RevGame 里做什么 |
| --- | --- | --- |
| `AGENTS.md` | 放在仓库里的工作说明 | 告诉 AI Unity 工程在哪、业务能用什么入口、最后要怎样验证，以及哪些现有改动要保留。 |
| Skill（技能） | 遇到某类任务时翻开的操作手册 | `revgame-development` 先按任务找专题。涉及流程找框架使用约定，做资源找编辑器操作，测游戏找实际验收。 |
| 插件 | 把技能、工具和相关接线装到 Codex 的安装包 | **Revolution** 提供框架通用技能、RevCLI（编辑器命令行工具）及 RevMCP（Agent 调用注册动作的服务）。**RevGame** 把 Agent 指回这个项目的本地规则和同类实现。 |
| Hook（钩子） | 某个时刻自动运行的一小段程序 | 会话开始时提醒读项目约定，Git 提交前检查即将提交的内容。这是两个触发点。 |

🧭 在 Codex 中打开并信任 **RevGame 仓库根目录**。项目的插件来源会列出 Revolution 和 RevGame，`.codex/config.toml` 默认启用这两个插件。如果界面仍显示未安装，从这个来源装好。安装后打开新会话，按提示在 **Review hooks** 审核项目使用的会话钩子，随插件更新而变化的钩子也按提示重新审核。机器上给插件启动工具的 Python 要达到 3.10。连接 Unity 的时候再绑定工程绝对路径并查询当次能力。**插件安装成功，只说明 Codex 有了调用入口。当前工程能调哪些动作，由正在运行的 Unity 桥和游戏的实际注册表决定。** [项目插件说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/README.md) · [项目配置](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/config.toml) · [插件来源清单](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.agents/plugins/marketplace.json) · [插件安装与同步](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Plugin/README.md)

### 会话钩子到底帮了什么

RevGame 的 `SessionStart`（会话起始钩子）会在获准运行的会话启动、恢复或上下文压缩等事件发生时执行。脚本从工作目录向上找，同时看到 `AGENTS.md`、`.codex/rev-policy.json` 和项目开发技能，就补一句项目入口、先例和中文注释提醒。Revolution 的通用会话钩子识别到同一套 RevGame 标记时会主动跳过，免得开工提示贴两遍。**压缩以后能重新找回规矩，仍要打开对应 Skill 和源码，确认本次任务的实际做法。** 纯正文里一句「已按规范」跟「我作业写了，忘带了」差不多，交付得拿改动和回执说话。 [RevGame 钩子配置](https://github.com/Yokino337088/Revolution/blob/3bd3adc2090f942b97463fcfd56a6ddba7fbbd72/Plugin/revgame/hooks/hooks.json) · [RevGame 提示实现](https://github.com/Yokino337088/Revolution/blob/3bd3adc2090f942b97463fcfd56a6ddba7fbbd72/Plugin/revgame/hooks/session.py) · [Revolution 跳过重复提示的实现](https://github.com/Yokino337088/Revolution/blob/41eecc7615930f6e8ee0c04d40410bf356f2de91/Plugin/revolution/hooks/session.py)

🔎 工作目录开错、插件没装、钩子未获准，都会使预期的提醒看不到。先核对工作目录、插件来源和 **Review hooks**。也可以直接让 Agent 从 `AGENTS.md` 进入项目开发技能，再按表选当前命中的专题。**规则和操作依据随仓库版本走，查到的同类代码要跟本次任务和当前工程对上。** [RevGame 仓库规则](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/AGENTS.md) · [按任务选技能](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/SKILL.md)

## 从「点第一章」把架构读出来

1. **先说明观众能看到什么。** 以现有流程为练习，玩家从大厅点远征，打开选关，点第一章进战斗，随后能回大厅。动手前用 `git status --short` 和 `git diff --cached --stat` 了解已有改动，避免把别人的活顺带动了。项目 Unity 业务代码在 `Assets/GameScripts`，先查相邻实现再确定改动文件。 [实现与交付细则](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/implementation-workflow.md)
2. 🔎 **从按钮找到业务的唯一入口。** `HomePanel` 接到 `btnPlay` 点击后调用 `GameFlow.OpenLevels()`。选关页 `LevelSelectPanel` 负责显示解锁情况并提交章号。`GameFlow.EnterBattle(chapter)` 根据当前页面、过场与章节解锁状态判断能否接单。界面里的灰按钮给玩家提示，实际许可由流程入口再检查一次。 [大厅按钮](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Lobby/HomePanel.cs) · [选关按钮](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Lobby/LevelSelectPanel.cs) · [业务接单](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.cs)
3. **等真正交接，并说明谁来收尾。** 当前流程先记下在途状态，再启动场景交接。返回 `true` 的意思是接单成功，战斗何时准备好要看交接与界面状态。涉及跨帧等待的业务用 `RevTask`（框架的等待方式），界面走 `RevUI`，加载走 `RevResManager` 的逻辑路径（给资源取的稳定名字）。状态机负责现在在哪一段，`RevScope`（一段玩法的工作范围）帮助按生命周期收尾。**界面管显示和提交，业务管许可和提交结果，框架管通用执行。** [业务自动交付契约](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revolution-framework/references/automatic-delivery.md) · [RevGame 的场景交接](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs) · [架构范式导读](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8411-Revolution%E6%8E%A8%E8%8D%90%E6%80%8E%E6%A0%B7%E5%86%99%E6%B8%B8%E6%88%8F%E4%B8%9A%E5%8A%A1)
4. ✍️ **方法体改了，也回头看看方法的说明。** RevGame 要求对本次新增或修改的手写类型、接口、字段、属性、方法和回调逐项写中文注释。短逻辑一句话，关键步骤写为什么要这么排、什么时候才算完成、失败和退出怎么收尾。`EnterBattle` 的注释就明确写了「已接单」和去哪里查结果。类、方法、属性与条件分支的大括号独占一行。改完逐文件读差异和新文件。 [新手注释守则](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/code-and-comments.md) · [仓库格式规则](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/AGENTS.md)

🧩 `Assets/Revolution` 是框架导出到项目里的版本快照。修 RevGame 的业务先用已有公开入口，确实要改通用能力时到 Revolution 源仓库修改、验证，再按项目流程导出和同步。企图用一个按钮解决一整层架构，有点「大力出奇迹」。把问题放回负责它的一层，以后同一条规则才跟得上需求变化。 [框架快照版本](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/PACKAGE_VERSION.txt) · [框架选型指南](https://github.com/Yokino337088/Revolution/blob/30a02e0f3e7faac6a3a3534759ab4b1e05d7d56d/Skills/revolution-framework/references/decision-guide.md)

## 🧪 从工作区查到 GitHub，再去 Unity 验证

在 RevGame 仓库根目录运行，按当前阶段选一条。检查器叫 RevPolicy，规则配置在 `.codex/rev-policy.json`，需要 Python 3.10+ 和 Git，涉及手写 C# 还需要 .NET 8 SDK。Git 的暂存区就是「这次准备提交的清单」，因此同一个文件工作区里的最新内容，可能与暂存中的版本不同。 [检查器说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/README.md) · [本项目的规则配置](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/rev-policy.json)

```powershell
# 检查手头工作区，包含新的未跟踪文件
python tools/RevPolicy/check.py

# 检查即将提交的 Git 索引
python tools/RevPolicy/check.py --staged

# 比较 origin/main 与当前 HEAD 的共同祖先到当前 HEAD 的提交内容
python tools/RevPolicy/check.py --base origin/main
```

- **终端随时检查。** `REV200` 针对手写业务和项目 Editor 的条件分支格式，`REV203` 检出规则识别的直接资源加载，`REV205` 检出规则识别的直接切场调用。资产也会查目录、`.meta`（Unity 保存资产身份和导入设置的配套文件）和 GUID（Unity 用来找回那份资产的唯一编号）。看到报告先按编号、文件和行列找原因，再改对应入口。返回码 `0` 通过，`1` 有违规，`2` 是检查本身没能完成。 [Python 检查器](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/tools/RevPolicy/check.py) · [C# 规则实现](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/tools/RevPolicy/CSharp/Program.cs)
- 🪝 **Git 提交时检查暂存内容。** 用 `git config --get core.hooksPath` 查看当前钩子路径。没有自己的 hook 时可按项目说明执行 `git config --local core.hooksPath .githooks`。已有自己的 `pre-commit` 就接入同一条 `--staged` 检查。Git 会在创建提交前执行脚本，脚本用检查返回码决定能否继续。改完工作区后记得重新暂存该文件并复查，否则提交清单仍可能装着上一版。 [仓库提交钩子](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.githooks/pre-commit) · [接入说明](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/README.md)
- **推送或开 PR 后由 CI 再跑一遍。** CI（在服务器上自动跑的检查）会在向 `main` 推送或提交面向 `main` 的 PR 时，核对插件市场清单 JSON 和本次提交范围，失败时会标出违规位置。是否强制挡住合并，由仓库维护者配置必需状态检查。 [GitHub Actions 工作流](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.github/workflows/revgame-policy.yml)

✅ RevPolicy 负责能从文件和差异判定的事。**业务是否跑对，要用 Unity 的编译、真实玩家入口和回归来回答。** 第一章的例子至少要看接单后能否等到战斗就绪、连点是否只形成一次有效交接、返回后是否真回到大厅。注释质量、玩法工作归属、配表是否合法、Prefab 引用和资源包依赖，也各有实际审查或验证入口。 [项目验收细则](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/.codex/skills/revgame-development/references/project-acceptance.md) · [第一章交付计划](https://github.com/Yokino337088/RevGame/blob/d1592a7e1a1962a864d0740a610a41912c0fb38b/tools/automation/first-chapter-delivery.json)

## 一段能直接交给 Agent 的练习

> 在 RevGame 中沿大厅的「远征」追到第一章入场和返回大厅。先读根 AGENTS.md 与项目开发技能，标出界面入口、业务许可、接单后的交接结果和退回后的状态。这轮只读，输出文件和方法位置，并说明正式修改后准备怎样做规范检查、在目标 Unity 重编译以及验收正常、连点、返回和重入。保留当前工作区与暂存。

---

(AI自动化工作流-02-怎样让-AI-操作-Unity-编辑器)

[上一篇 · 总论](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81%E6%80%BB%E8%AE%BA) · [回工作流目录](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81) · [下一篇 · 02](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-02-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%93%8D%E4%BD%9C-Unity-%E7%BC%96%E8%BE%91%E5%99%A8)
