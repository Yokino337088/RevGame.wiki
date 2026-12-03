🌐 **把一份 WebGL 成品变成玩家能打开的网址，再确认网址提供的是这一版。** 这里讲目录怎样放、站点怎样验、旧档和回退怎么处理。需要现行正式包的自动发布代码，可以从同一栏目进入专项。 [逐行读自动发布](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages)

[《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日首发复盘，2026 年 12 月 3 日补充全量换版

`main`（主代码分支）存源码、模板和工具。`gh-pages`（供试玩站使用的发布分支）存网站要给玩家的文件。GitHub Pages（GitHub 帮项目提供网页的方法）从发布分支最上层读取。 [公开试玩页](https://yokino337088.github.io/RevGame/)

<a id="auto-publish" name="auto-publish"></a>

## 🚀 正式包打完，试玩网址怎么自动更新

🖱️ 在 **Actions → RevGame GameCI WebGL 正式包** 点 **Run workflow**，选 **main**。验包过后，同一次运行的 **发布到 GitHub Pages** 会整套替换网页文件，主动请求部署，然后回读线上首页和资源清单。等发布任务亮绿灯，再把运行摘要的试玩地址交给玩家。 [打开正式工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml) · [完整 YAML、脚本和重跑方法](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages)

<a id="keep-browser-saves" name="keep-browser-saves"></a>

## 💾 网页整套换新，玩家怎么接着读旧档

📂 游戏程序和资源由服务器提供，**已经保存的进度由玩家自己的浏览器保管**。Unity WebGL 根据网页所在目录找到持久化目录，浏览器通过 IndexedDB（网页可以使用的本地数据库）存下游戏数据。正式发布锁定同一个试玩网址 `https://yokino337088.github.io/RevGame/`。域名或 `/RevGame/` 路径变动时，流程会在推送前停下。 [Unity 的网页存档路径](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Application-persistentDataPath.html) · [正式试玩页](https://yokino337088.github.io/RevGame/)

🧪 **用两个历史正式包实际换了一次。** 在隔离的 Edge 配置里，先从本地 `/RevGame/` 地址启动 `5eb13ff4`，在它的 IndexedDB 放入一份测试存档。再让同一地址只提供 `96022aef` 的网页文件。旧包的 Wasm 和资源清单请求都返回 404。新版 Unity 启动时读回了原样的测试存档字节。遇到旧页面跨过更新时间，可以等游戏内保存完成，再刷新原来的试玩地址。 [旧版网页产物](https://github.com/Yokino337088/RevGame/commit/5eb13ff4128f84547ef97280e9673de5922bb36e) · [替换用的网页产物](https://github.com/Yokino337088/RevGame/commit/96022aef55778f383165be0c3123cf40e188f97a)

![整套替换网页文件后，隔离浏览器打开 RevGame 大厅](media/webgl-pages-save-check-20261203.png)

*2026 年 12 月 3 日，替换后的 `96022aef` 打开到大厅。浏览器日志在启动时记录了测试存档的回读。*

<a id="-先把本机成品整理成网站能读的文件" name="-先把本机成品整理成网站能读的文件"></a>

## 📦 手动发布时，先把成品整理成网站能读的文件

📥 **需要手动恢复或整理历史包时，可以下载当时的正式成品。** 到运行的 **Artifacts** 下载已验过的 WebGL 正式包，完整解压。示例把它放到 `.codex/work/webgl-artifact`，实际传给转换脚本的目录是里面的 **`RevGame/`**，那一层应该能同时看到 `index.html`、`Build/` 和 `StreamingAssets/WebGL/`。本机已经验过的成品可以沿用 `RevGame_Client/Publish/Web`。转换输出选一个独立的新目录。 [核对下载包的平台、包型和版号](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%8B%E8%BD%BD%E5%88%B0%E7%9A%84%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E9%AA%8C) · [历史 WebGL 正式包](https://github.com/Yokino337088/RevGame/actions/runs/46182314963)

```powershell
node tools/WebGLPreview/prepare-github-pages.mjs ".codex/work/webgl-artifact/RevGame" ".codex/work/web-pages-ready"
```

🔧 脚本按入口实际引用的文件处理 `.br` 或 `.gz` 压缩，生成 Pages 可直接提供的文件，更新 `index.html` 和资源版本路径。以前的本机包叫 `Web.wasm`，GameCI 成品可以叫 `RevGame.wasm`，以本次入口为准。转换目录与本轮验过的源包分别留存。 [转换脚本的读入和写出](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/WebGLPreview/prepare-github-pages.mjs#L90-L169) · [Unity 的 WebGL 部署说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)

🧾 脚本按清单对摘要（根据文件内容算的一串值，用来查两个文件是否一样）。它能处理 UTF-8 BOM（有些 Windows 工具给文字文件加的开头几个标记字节）。本版 AB 放到 `StreamingAssets/<版号>/WebGL/`，代码等启动文件的 URL（网页请求的地址）加 `?v=`。**文件内容一变，地址上的版号也会变**，刷新后浏览器就能按新地址取文件。

🔎 **发布前可以先把转换结果当作一个本地静态站。** 这种目录的程序文件已经解压，可用 Python 自带的 HTTP 小服务打开。下面先换一个预览端口，打开显示的地址，验证结束可用 Ctrl+C 关掉服务。GameCI 原始包继续用能处理 Brotli 响应头的项目预览服务。 [第一次打开原始包](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97#open-web-player)

```powershell
# 让本机浏览器从刚才新生成的站点目录取文件。这个服务只监听本机。
py -3 -m http.server 17891 --bind 127.0.0.1 --directory '.codex/work/web-pages-ready'
# 浏览器打开 http://127.0.0.1:17891/ 并看看 Network 中的首页、Wasm、资源请求。
```

<a id="manual-publish" name="manual-publish"></a>

## 第一次发和已经上线后怎么发

1. 首次把完整目录提交到 `gh-pages`，含 `.nojekyll`（让 Pages 按原目录提供这套文件）。在 GitHub **Settings → Pages → Deploy from a branch**，选这个分支的 `/ (root)`（最上层目录）。 [GitHub Pages 发布来源设置](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)
2. 更新时从最新 `gh-pages` 建工作树（同一 Git 仓库的另一份工作目录）。用新成品整套替换 `index.html`、`Build/`、模板和 `StreamingAssets/`，再放到同一个提交里。
3. **网页里用 `Build/` 这样的相对地址（从当前页面位置算路径）。** 网站在 `/RevGame/` 下，写成 `/Build/` 会去域名最上层找，可能遇到 404（指定文件没找到）。
4. ✅ 推后看远端提交和部署状态。用未登录浏览器，从 Network（网页请求的记录）逐个检查入口、loader（启动脚本）、数据、Wasm（浏览器执行的游戏代码）和资源。最后亲自进大厅、开始一关。

```powershell
# 取得最新的发布分支。
git fetch origin gh-pages
# 本机主代码留在原处，另在这个目录准备网站文件。
git worktree add --detach ".codex/work/revgame-live-pages" origin/gh-pages
# 将通过转换校验的整套网页产物更新到独立工作树。检查差异并提交后才执行下面两行。
git -C ".codex/work/revgame-live-pages" push origin HEAD:refs/heads/gh-pages
# 从远端确认分支指向的那个提交号。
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

<a id="verify-live-pages" name="verify-live-pages"></a>

## 🌐 网站真的更新了吗？从部署记录查到网页字节

1. 🔖 **认准 `gh-pages` 的发布提交。** 客户端的构建 Run 对应 `main` 的代码来源。Pages 的 **pages-build-deployment** 对应这次网页文件的 `gh-pages` 提交。两者连同 Build ID 写进交接，查问题时就知道是源包、转换还是网站部署哪一步变了。
2. ✅ 在部署 Run 里等 **deploy** 通过。从公开地址取回 `index.html`，核对它引用的 `Build/` 文件的 `?v=` 和实际 `StreamingAssets/<版号>/WebGL/`。可以先用下面三行只读查询，再开浏览器的 Network 检查文件状态与类型。
3. 🎮 **从公开页面走一次本轮要验的玩法。** 桌面与手机各按交付需求检查入口、首屏、落子和退出。涉及存档格式的改动，用同一浏览器配置和试玩网址调查旧档在新版里的恢复结果。如果要回退，从 Git 历史恢复同一版的入口、程序和资源，提交到 `gh-pages` 后重新核对公开入口。 [同地址读回浏览器存档](#keep-browser-saves)

```powershell
gh api repos/Yokino337088/RevGame/pages/builds/latest --jq '{status,commit,url}'
$landing = (Invoke-WebRequest -UseBasicParsing 'https://yokino337088.github.io/RevGame/index.html').Content
$landing -split '\r?\n' | Select-String '^\s*const streamingAssetsUrl\s*=|^\s*codeUrl\s*:'
```

📊 **“可是现在有了证据了。”** 这次回读的公开网页与 `gh-pages` 提交 `96022aef` 的入口字节一致。入口引用 `StreamingAssets/4825ad3d251b6ffc`，网站返回的 WebGL 清单与该提交中的文件相同，列了 119 个包。对入口里的 Wasm 地址发起读取，响应类型为 `application/wasm`，文件头符合 Wasm 格式。这几项用来确认网站返回的是哪一版，再进网页验证实际玩法。 [这次 Pages 部署](https://github.com/Yokino337088/RevGame/actions/runs/46205710383) · [对应发布提交](https://github.com/Yokino337088/RevGame/commit/96022aef55778f383165be0c3123cf40e188f97a) · [该版公开清单](https://yokino337088.github.io/RevGame/StreamingAssets/4825ad3d251b6ffc/WebGL/BuildManifest.json)

🧾 人看发布任务时也按同一份证据交接。记下 **源码提交、Build ID、网页分支提交和试玩网址**。先从该提交读 `index.html` 和资源版号，再把公开站点实际收到的文件对上。 [下一篇 · 让 GitHub 工作流自动做这些检查](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages#live-check)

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
