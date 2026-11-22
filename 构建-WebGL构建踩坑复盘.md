🧰 **看到打包报错，先确认卡在切平台、造文件，还是浏览器读文件。** 三段都可能说「失败」，查的证据各有各的名字。

[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

Unity 2022.3.15f1c1 用 IL2CPP（打包时把 C# 转为可编译的 C++）生成 WebGL Player（浏览器里实际能运行的游戏）。工单（系统给一次构建的任务编号）用于认出「正在忙的是哪一次」。下面这些是当时遇到的问题。

## 🧾 切平台、记工单、让编译跑完

| 现象 | 到底出了什么事 | 怎么处理 |
| --- | --- | --- |
| `build.target` 报 `DirectoryNotFoundException`，路径结尾是 `target-started` | 内存工单（任务只在程序运行时记着）用了磁盘工单的路径。切平台会重载（重新装载编辑器的代码环境），那段路径当时读不到。 | Editor `SessionState`（让编辑器在这次会话里留下记录）记下原工单编号。重载后仍查它，同时用 `build settings` 回读目标。遇到 `JobNotFound` 时核对实际目标和编译状态。 |
| Emscripten（编网页程序的工具）先报 `UnicodeDecodeError: 'gbk'`，随后报 `IndexError` | 配套 Python 用 cp936（Windows 常见的中文文字编码）解读 `llvm-nm` 的输出，遇到表示方式不同的文字。 | 用 `PYTHONUTF8=1` 让编译按 UTF-8（另一种统一的文字表示方式）读取。框架只在该次 Windows WebGL 构建期间设置，结束恢复。在含中文的路径复测通过。 |
| 客户端显示超时 | Unity 还在打包。那次花了 2,165.135 秒，最终出了包。 | 长任务用 `--detach`（提交后让任务自己继续），记工单编号，再用 `job <工单ID> --wait` 等它，最后读 BuildReport（Unity 的最终构建报告）。 |
| 正式版报 `CS1061`，找不到重看序章和教学 | 开发宏（只在特定出包条件下保留这段代码的开关）把正式大厅需要的方法挡住。 | `GameFlow.ReplayOpeningStory`、`ReplayTutorial` 随 Release（玩家运行的正式构建）编译。GM（开发测试命令）仍在开发配置开启。内容开放、通关和领奖各自按规则验收。 |

## 包打完了，网页怎么还打不开？

- 📁 原始包复制了 PC、Android、WebGL 三个平台的 StreamingAssets（随游戏一起交付的资源目录）。从 **276,056,357 字节**整理到 **114,816,045 字节**。按清单核对 WebGL 主包以及 119 个 AB（游戏用的资源包），再连同页面、代码和用到的模板文件一起交付。
- 双击 `index.html` 看到 `Failed to download file Build/Web.data.br` 时，检查地址是不是以 `file://`（浏览器直接读磁盘上的文件）开头。用 `启动网页游戏.cmd` 开本机 HTTP（网页正常取文件的方式）。如果部署原始 Brotli（预先压小的文件），响应要用 `Content-Encoding: br` 说明压缩方式，Wasm（浏览器里的游戏代码）用 `Content-Type: application/wasm`。Network（浏览器的文件请求记录）里看到 200，还要确认回来的确实是文件。 [Unity 2022.3 压缩与部署](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)
- 旧 `RevInput`（输入管理工具）把按键按同名查找。Unity 2022.3 用 `KeyCode.Print`，框架补 `PrintScreen` 到 `Print` 的对应关系。实测先让玩家动手，再听 BGM（背景音乐）和落子音，检查鼠标和键盘。 [Unity WebGL 音频](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-audio.html)
- 🖥️ 画布（网页负责画游戏的区域）铺满可见窗口。点击「全屏」时才向浏览器申请，退出来还可以再次申请。 [网页模板源码](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html)

## 游戏开了，再查保存、退出和资源归还

| 部分 | 做法 |
| --- | --- |
| AB 正在加载，人却离开战斗 | `ReleaseAll`（归还当前范围的资源）停止旧请求再试。记包名、结果和 HTTP 返回信息。谁借来用，谁在自己的范围内归还。 |
| 保存进度 | 主档和备份写好后，排队写回 IndexedDB（浏览器给站点存数据的本地小数据库）。用同一站点和页面路径验游戏提交和浏览器真正存下来这两步。 |
| 文件日志和自动化 | 先问当前运行环境能做什么，再决定能否开桌面写文件线程（另外一条专门处理工作的队伍）。网页和小游戏按各自能力运行。 |
| 声音和 Editor | 选了 WebGL 作为打包目标，编辑器自己还跑在桌面上。按程序此刻在哪儿运行决定音频走法。 |

[Revolution WebGL 技术参考](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/.codex/skills/revolution-framework/references/webgl-delivery.md)

## ✅ 怎样确认当时真的能运行

- **看构建结果。** 一次正式 WebGL BuildReport 用 22 分 08 秒，0 个错误，1 条既有 Fantasy `CS1998` 警告。主包、119 个 AB 和实际目录均核验。
- **走真实玩家路径。** 本机 Edge 从序章走过教学、进大厅并落子，检查输入、背景音和操作音。
- 🧪 **核对外围变化。** 分别验证 WebGL 编译、存档插件是否编进包、数据有没有写回。原报告给出各自构建编号和工单。完毕后编辑器回到 `StandaloneWindows64`（64 位 Windows 构建目标）。

下一次出包时先检查 WebGL 资源目标，再检查 Player BuildReport，最后用实际 HTTP 地址走玩家路径。[RevGame 网页版交付规范](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/.codex/skills/revgame-development/references/webgl-delivery.md)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98_2026-11-21.html)
