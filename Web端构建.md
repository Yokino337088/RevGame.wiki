🌐 **先看为什么一条 Web 链接能让不同系统的玩家尝试同一款游戏，再动手开包和发布。** 手里已经有游戏包，可以直接看《WebGL 打包新手指南》。正在维护 RevGame 的正式站，可以去最后一篇对照工作流。 [回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · [打开 RevGame 试玩站](https://yokino337088.github.io/RevGame/)

## 🧭 按这条路线读

| 现在想弄懂什么 | 从哪篇开始 | 读完能做什么 |
| --- | --- | --- |
| **导读 · 为什么 Web 端是万金油** | [Web 构建总论](https://github.com/Yokino337088/RevGame/wiki/Web%E6%9E%84%E5%BB%BA%E6%80%BB%E8%AE%BA) | 看懂同一个试玩网址怎样跨系统，分清普通网页、微信和抖音小游戏的运行环境，知道兼容性该怎么验。 |
| **1. 拿到一个文件夹，网页游戏怎么跑起来** | [WebGL 打包新手指南](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97) | 用本机 HTTP 打开成品。认出首页、启动脚本、运行库、Wasm、启动数据和按需资源。 |
| **2. 打包中途报错，或者文件都在却打不开** | [WebGL 构建踩坑复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98) | 用构建结果、浏览器的请求和实际操作判断卡在哪一步。 |
| **3. 点进决斗时，C# 怎么找到 C++** | [进决斗报错、退出没反应](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke) | 用 Unity 配套工具编出 `libRevGameCore.a`，查六个接口，追到最终 WebAssembly。 |
| **4. 想让别人用网址打开，也要看准线上版号** | [把网页游戏发上 GitHub Pages](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL) | 读懂站点目录、手动发布与回退，核对线上文件和同地址存档。 |
| **5. 正式出包后让流程接着上线** | [WebGL 正式包怎样自动发布到 GitHub Pages](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages) | 逐行读出包入口、成品转换、分支推送、Pages 部署和公网验收的代码。 |

<a id="server" name="server"></a>

🖥️ **想了解联机服务的交付，也从这里进。** RevGame 的网页文件由 GitHub Pages 提供。需要常驻运行的游戏服务由服务器执行，另有 Windows 和 Linux 的构建、验包和 Release（正式版本下载页）流程。 [服务端怎样从出包走到正式发布](https://github.com/Yokino337088/RevGame/wiki/%E6%9C%8D%E5%8A%A1%E7%AB%AF%E6%80%8E%E6%A0%B7%E4%BB%8E%E5%87%BA%E5%8C%85%E8%B5%B0%E5%88%B0%E6%AD%A3%E5%BC%8F%E5%8F%91%E5%B8%83)

## 📂 先认清桌面上的三种目录

| 你手里的东西 | 看哪一层 | 谁来用 |
| --- | --- | --- |
| Unity 工程 | `RevGame_Client/UnityProject/RevGame.Unity` | 开发者用来修改脚本、场景和资源。 |
| Unity 做出来的 WebGL 包 | Artifacts（工作流的可下载成品）里，`rev-build.json` 跟 `RevGame/` 同级 | 构建报告用来识别本轮。打开游戏时，从 `RevGame/index.html` 这一层开始提供网页文件。 |
| GitHub Pages 使用的发布目录 | `gh-pages` 分支根目录，含 `index.html`、`Build/` 和本版 `StreamingAssets/` | GitHub 把文件发给浏览器。浏览器下载后执行游戏代码。 |

🎮 **一次核对一个边界。** 在本机能打开，说明这份成品在这台浏览器启动过。GitHub 的构建绿灯说明交付的包通过验包。让试玩地址返回同版首页和资源清单，才算确认在线的实际文件也换过了。 [怎样验云端成品](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%8B%E8%BD%BD%E5%88%B0%E7%9A%84%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E9%AA%8C) · [在线验收](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#verify-live-pages)

![历史 WebGL 正式包换版后在 Edge 中启动到 RevGame 大厅](media/webgl-pages-save-check-20261203.png)

*2026 年 12 月 3 日，隔离的 Edge 在同一地址从历史正式版 `5eb13ff4` 换到 `96022aef`。图中是换版后打开的大厅，测试文件由浏览器存档回读记录证实。* [复查测试条件](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#keep-browser-saves)

## 🧪 用三件事检查自己有没有读懂

- 🔎 看见 `.wasm.br`，能说出浏览器运行的是 Wasm（浏览器可执行的程序），并知道去 Network（浏览器的请求记录）找压缩声明和文件类型。
- 🧩 在同一份包里，分得清启动时读入的 `.data`、后续按需下载的 AB（AssetBundle，装图片和声音等内容的资源包），以及早已链接进 Wasm 的 C++ 内核。
- 🚀 在一条正式出包运行里，能指出源码提交、Unity Build ID（这次构建的编号）、`gh-pages` 提交和实际试玩网址分别在哪里。

[先跑一个本地包](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97#open-web-player) · [直接看自动发布代码](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages#workflow-start)
