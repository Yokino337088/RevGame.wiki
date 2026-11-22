🚀 **本机玩得好，发上网还要检查玩家实际拿到的文件。** 网站更新时让网页入口、运行代码和资源包配套，旧窗口也能把自己那局打完。

[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

`main`（主代码分支）存源码、模板和工具。`gh-pages`（供试玩站使用的发布分支）存网站要给玩家的文件。GitHub Pages（GitHub 帮项目提供网页的方法）按设定从那一处读取。**日常更新先做出并验好一套静态站产物（网页可以直接请求的一套文件）。** [公开试玩页](https://yokino337088.github.io/RevGame/)

## 📦 先把本机成品整理成网站能读的文件

在项目目录运行下面命令。第一个参数是已验证的本机包，里面应有同一版的 `index.html`（启动页）、`Build/`（程序和初始化数据）、`StreamingAssets/WebGL/`（网页版资源包）和模板需要的 `TemplateData/`。第二个参数使用新的临时输出目录。

```powershell
node tools/WebGLPreview/prepare-github-pages.mjs "RevGame_Client/Publish/Web" ".codex/work/web-pages-ready"
```

转换脚本按页面写的真文件名处理。把三个 Brotli（已压小的文件）还原为 `Web.data`、`Web.framework.js`、`Web.wasm`，连页面上引用的地址一起改。文件到了静态站，传输压缩由 HTTP（网页从网站取文件的方式）来决定。本机的原始压缩包仍用 `Content-Encoding: br`（告诉浏览器文件的压缩方式）。 [发布转换脚本](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/tools/WebGLPreview/prepare-github-pages.mjs) · [Unity WebGL 部署说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)

🧾 脚本按清单对摘要（根据文件内容算的一串值，用来查两个文件是否一样）。它能处理 UTF-8 BOM（有些 Windows 工具给文字文件加的开头几个标记字节）。每版 AB（游戏资源包）放到各自的 `StreamingAssets/<版号>/WebGL/`，代码等启动文件的 URL（网页请求的地址）加 `?v=`（用于区分所请求的内容）。**旧网页还能读到它那版资源，相同文件也可以从缓存（浏览器之前留在本机的副本）接着用。**

## 第一次发和已经上线后怎么发

1. 首次把完整目录提交到 `gh-pages`，含 `.nojekyll`（让 Pages 按原目录提供这套文件）。在 GitHub **Settings → Pages → Deploy from a branch**，选这个分支的 `/ (root)`（最上层目录）。 [GitHub Pages 发布来源设置](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)
2. 更新时从最新 `gh-pages` 建工作树（同一 Git 仓库的另一份工作目录），把新 `index.html`、`Build/`、模板和本版资源一起提交。旧目录保留供旧页面继续读。
3. **网页里用 `Build/` 这样的相对地址（从当前页面位置算路径）。** 网站在 `/RevGame/` 下，写成 `/Build/` 会去域名最上层找，可能遇到 404（指定文件没找到）。
4. ✅ 推后看远端提交和部署状态。用未登录浏览器，从 Network（网页请求的记录）逐个检查入口、loader（启动脚本）、数据、Wasm（浏览器执行的游戏代码）和资源。最后亲自进大厅、开始一关。

```powershell
git fetch origin gh-pages
git worktree add --detach ".codex/work/revgame-live-pages" origin/gh-pages
# 将通过转换校验的整套网页产物更新到独立工作树，检查差异并提交。
git -C ".codex/work/revgame-live-pages" push origin HEAD:refs/heads/gh-pages
git ls-remote origin refs/heads/gh-pages
```

## 🔎 推送没回话，先看远端收到了没

曾遇到 `unexpected disconnect while reading sideband packet`（推送过程中断开）。**用 `git ls-remote` 读远端分支指向的提交，先确认对方收到哪一版。** 当时还是旧版，才用下面的一次性设置重推同一个已检查的提交。随后查看日志里的 `Content-Length`（响应或请求声称的长度）和 HTTP 200（网站成功响应）。 [Git HTTP 配置说明](https://git-scm.com/docs/git-config#Documentation/git-config.txt-httppostBuffer)

```powershell
$siteTree = '.codex/work/revgame-live-pages'
git -C $siteTree -c http.version=HTTP/1.1 -c http.postBuffer=67108864 `
  -c "http.extraHeader=Expect:" -c http.lowSpeedLimit=2048 -c http.lowSpeedTime=75 `
  push --progress origin HEAD:refs/heads/gh-pages
```

## 线上还有怪事，看这里排查

| 现象 | 核对内容 |
| --- | --- |
| 本机双击就报 `file://` | 用 `启动网页游戏.cmd` 开本机 HTTP。公开版从带 HTTPS（加密的网页连接）的地址进。 |
| 请求 200，游戏仍解码失败 | 看 MIME（网站告诉浏览器文件属于哪一类）、压缩头、地址和实际回来的内容。转换后的 Wasm 用 `application/wasm`。 |
| `Build` 或 AB 404 | 查 `/RevGame/` 子路径、文件名大小写、发布分支的最上层目录和文件版号。 |
| 发布后一直拿到旧文件 | 核对网页入口实际回来的版号和 `?v=`，与已完成的 Pages 部署对应。 |
| 清单 JSON 首字符报错 | JSON（按约定格式记数据的文本）可能带 BOM。用项目的转换脚本处理。 |
| 推送被大文件挡住 | 分别查单个文件和全站大小。首次正式站点 259 个文件合计 163,570,222 字节，最大 `Web.wasm` 为 48,240,699 字节。 [GitHub 仓库限制](https://docs.github.com/en/repositories/creating-and-managing-repositories/repository-limits) |

首发、原生决斗与退出、网页直进与缓存各有独立发布提交。比对线上版本时，用实际提交和当时的验收记录定位。 [首发提交](https://github.com/Yokino337088/RevGame/commit/b3b1f8bf7c8051043df489ebb6ce0bcd0278b96e) · [原生决斗与退出发布](https://github.com/Yokino337088/RevGame/commit/633c23dcf68cd2dceba06268e492b99fba593e28) · [直进与缓存发布](https://github.com/Yokino337088/RevGame/commit/5eb13ff4128f84547ef97280e9673de5922bb36e)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/GitHubPages%E9%83%A8%E7%BD%B2WebGL%E5%AE%9E%E6%88%98%E6%8C%87%E5%8D%97_2026-11-21.html)
