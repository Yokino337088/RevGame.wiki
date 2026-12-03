🧰 **看到打包报错，先确认卡在切平台、造文件，还是浏览器读文件。** 三段都可能说「失败」，查的证据各有各的名字。

[《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日实测

本机复盘使用 Unity 2022.3.15f1c1。现行云端 WebGL 正式包在 GameCI 容器（装好指定工具的构建环境）里使用 Unity 2022.3.15f1。两条路都会用 IL2CPP（把 C# 转为可编译的 C++）生成 WebGL Player（浏览器实际运行的游戏）。**本机看 RevCLI 工单号，云端看 Actions 的运行编号与 Git 提交。** 两边最后都用构建报告核对到底产出了哪一版。 [从四个文件开始](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97#build-files) · [云端出包设置](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-release.yml#L140-L162)

## 🔎 先分清是哪一步没过

| 手边看到的结果 | 先看这一份证据 | 下一步 |
| --- | --- | --- |
| 切平台或编译时中断 | 本机 RevCLI 工单、编辑器目标、Unity 日志第一条错误 | 先核对 WebGL 支持模块、实际版本和构建结果。 |
| Actions 的打包或验包任务失败 | 展开首次报红的步骤，核对 Git 提交、BuildReport（Unity 的构建结果）和包内清单 | 在准备 AB、运行 Unity、验证文件这三步中定位错误。 |
| 包已经有了，游戏地址仍进不去 | 浏览器 F12 的 Network 与 Console（网页和脚本报错） | 从首页、加载脚本、Wasm 到 AB 顺着找第一个出错的请求。 |
| 大厅能进，某个玩法或退出出错 | 实际按钮和运行日志 | 进入对应玩法确认 C++ 接口、保存和退出。 |

## 🧾 切平台、记工单、让编译跑完

| 现象 | 到底出了什么事 | 怎么处理 |
| --- | --- | --- |
| `build.target` 报 `DirectoryNotFoundException`，路径结尾是 `target-started` | 内存工单（任务只在程序运行时记着）用了磁盘工单的路径。切平台会重载（重新装载编辑器的代码环境），那段路径当时读不到。 | Editor `SessionState`（让编辑器在这次会话里留下记录）记下原工单编号。重载后仍查它，同时用 `build settings` 回读目标。遇到 `JobNotFound` 时核对实际目标和编译状态。 |
| Emscripten（编网页程序的工具）先报 `UnicodeDecodeError: 'gbk'`，随后报 `IndexError` | 配套 Python 用 cp936（Windows 常见的中文文字编码）解读 `llvm-nm` 的输出，遇到表示方式不同的文字。 | 用 `PYTHONUTF8=1` 让编译按 UTF-8（另一种统一的文字表示方式）读取。框架只在该次 Windows WebGL 构建期间设置，结束恢复。在含中文的路径复测通过。 |
| 客户端显示超时 | Unity 还在打包。那次花了 2,165.135 秒，最终出了包。 | 长任务用 `--detach`（提交后让任务自己继续），记工单编号，再用 `job <工单ID> --wait` 等它，最后读 BuildReport（Unity 的最终构建报告）。 |
| 正式版报 `CS1061`，找不到重看序章和教学 | 开发宏（只在特定出包条件下保留这段代码的开关）把正式大厅需要的方法挡住。 | `GameFlow.ReplayOpeningStory`、`ReplayTutorial` 随 Release（玩家运行的正式构建）编译。GM（开发测试命令）仍在开发配置开启。内容开放、通关和领奖各自按规则验收。 |

🧪 **“没有调查，没有发言权”**。本机客户端先超时但 Unity 工单还有记录，就回读原工单和 `rev-build.json`。正式版少方法时，用实际正式配置编译一次，再按玩家入口点开对应内容。用于选择平台的宏负责让不同宿主编出各自代码，正式大厅所用的玩法代码要能走到构建后的包里。 [项目 RevCLI 及工单等待](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/UnityProject/Revolution.RevCLI/README.md)

## 包打完了，网页怎么还打不开？

- 📁 原始包复制了 PC、Android、WebGL 三个平台的 StreamingAssets（随游戏一起交付的资源目录）。从 **276,056,357 字节**整理到 **114,816,045 字节**。按清单核对 WebGL 主包以及 119 个 AB（游戏用的资源包），再连同页面、代码和用到的模板文件一起交付。
- 双击 `index.html` 看到 `Failed to download file Build/Web.data.br` 时，检查地址是不是以 `file://`（浏览器直接读磁盘上的文件）开头。用 `启动网页游戏.cmd` 开本机 HTTP（网页正常取文件的方式）。如果部署原始 Brotli（预先压小的文件），响应要用 `Content-Encoding: br` 说明压缩方式，Wasm（浏览器里的游戏代码）用 `Content-Type: application/wasm`。Network（浏览器的文件请求记录）里看到 200，还要确认回来的确实是文件。 [Unity 2022.3 压缩与部署](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)
- 旧 `RevInput`（输入管理工具）把按键按同名查找。Unity 2022.3 用 `KeyCode.Print`，框架补 `PrintScreen` 到 `Print` 的对应关系。实测先让玩家动手，再听 BGM（背景音乐）和落子音，检查鼠标和键盘。 [Unity WebGL 音频](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-audio.html)
- 🖥️ 画布（网页负责画游戏的区域）铺满可见窗口。点击「全屏」时才向浏览器申请，退出来还可以再次申请。 [网页模板源码](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html)

🌐 **请求有 200 也要看内容。** `Build/` 输错大小写时，服务可能返回一页 HTML。展开该请求的 **Headers** 看压缩方式和文件类型，再用 **Response** 确认响应长什么样。发到 `/RevGame/` 后，首页引用的 `Build/` 会跟着项目路径走，写成 `/Build/` 会先从域名根目录找。 [GitHub Pages 的线上检查](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#verify-live-pages)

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

🧩 **现行云端出包在开打之前就隔离其他平台 AB。** Unity 使用检出提交里已经存在的 WebGL 资源，验包再对资源的字节、目标和数量。历史本机包的 276,056,357 字节与清理后的 114,816,045 字节来自两次目录状态，今日自动发布以这轮工作流实际验过的资源清单为准。 [现行网页版交付规范](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.codex/skills/revgame-development/references/webgl-delivery.md) · [下一篇 · 决斗的 C++ 怎样打进 WebGL](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke#core-build)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98_2026-11-21.html)
