🎮 **测试包内，三指同时点一下屏幕打开「测试指令」**。有键盘时按 `F10`。GM 指令（让测试者直接进入某个玩法步骤的快捷操作）和自动化使用同一个注册表。先搜功能或用途，点左边的一条，再按右侧参数提示执行。

## 🧭 按想测的功能找

📋 这份目录按当前 Unity Play 实际注册的 180 条指令编写。带「编辑器」标记的命令需要 Unity 编辑器，其余能力可从测试包的运行时面板按功能查找。

| 模块 | 常做的事 |
| --- | --- |
| [大厅、设置与测试包](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-%E5%A4%A7%E5%8E%85%E8%AE%BE%E7%BD%AE%E4%B8%8E%E6%B5%8B%E8%AF%95%E5%8C%85) | 查首屏、开放状态、音量、窗口和性能仪表 |
| [远征与战斗](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-%E8%BF%9C%E5%BE%81%E4%B8%8E%E6%88%98%E6%96%97) | 跳章、进入教学、手牌、棋盘、奖励、推进 |
| [Boss、棋子与表现](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-Boss%E6%A3%8B%E5%AD%90%E4%B8%8E%E8%A1%A8%E7%8E%B0) | 选 Boss、观测技能、调整棋子和数值 |
| [剧情、手账与鸦鸦](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-%E5%89%A7%E6%83%85%E6%89%8B%E8%B4%A6%E4%B8%8E%E9%B8%A6%E9%B8%A6) | 点播剧情、翻手账、体验小屋续篇和大厅互动 |
| [无尽模式](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-%E6%97%A0%E5%B0%BD%E6%A8%A1%E5%BC%8F) | 选棋阵、落子、升级、暂停、存档和结算 |
| [围棋、联机与决斗](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-%E5%9B%B4%E6%A3%8B%E8%81%94%E6%9C%BA%E4%B8%8E%E5%86%B3%E6%96%97) | 九路教学、本地与人机、搜索和邀请、服务器及决斗 |
| [自动化与性能](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-%E8%87%AA%E5%8A%A8%E5%8C%96%E4%B8%8E%E6%80%A7%E8%83%BD) | 查测试会话、隔离场景和只在 Unity 编辑器可用的专项工具 |

## ⌨️ 从一条查询开始

1. 🔎 在搜索框输入「开放状态」。选中 `测试包/开放状态`，点击执行。先看 `testPlayer` 和 `unlockedChapter`，再看插画、续篇和教学提示状态。
2. 🧪 有参数的命令按照表里给的顺序输入。多个参数用空格隔开，参数里有空格就加双引号。在游戏面板选中指令后，右边的输入框只填参数，示例里的完整名字用于查找。
3. ⏳ 「已接受」表示请求已经提交。进场、联机和异步播放要等状态或界面更新后，再执行依赖它的下一条命令。
4. 🛠️ 标有「二次确认」的指令会先显示本次命令，检查参数后再点一次。部分诊断只在 Unity 编辑器可用，各专题表里会标明。

📱 这里的测试包包括安卓、Windows 和 WebGL 构建。网页的生效能力随浏览器和设备变化，例如局域网 UDP 直连入口需要原生客户端。需要对照安卓邀请过程时，从修复记录里的双机步骤开始。 [《安卓同网能搜到设备为什么发不出邀请》](https://github.com/Yokino337088/RevGame/wiki/%E5%AE%89%E5%8D%93%E5%90%8C%E7%BD%91%E8%83%BD%E6%90%9C%E5%88%B0%E8%AE%BE%E5%A4%87%E4%B8%BA%E4%BB%80%E4%B9%88%E5%8F%91%E4%B8%8D%E5%87%BA%E9%82%80%E8%AF%B7)

🧩 面板、三指入口和玩法指令都能在本轮源码里对照。 [运行时面板](https://github.com/Yokino337088/RevGame/blob/b5fa924ec9ee05dedc98c1acc12b0346b476c4ac/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Diagnostics/GameGmPanel.cs) · [三指与键盘入口](https://github.com/Yokino337088/RevGame/blob/b5fa924ec9ee05dedc98c1acc12b0346b476c4ac/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmPanelLauncher.cs) · [玩法指令注册](https://github.com/Yokino337088/RevGame/blob/b5fa924ec9ee05dedc98c1acc12b0346b476c4ac/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/GameGmCommands.Modes.cs)
