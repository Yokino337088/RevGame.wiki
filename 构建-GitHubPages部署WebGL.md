[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

RevGame 的 `main` 保存游戏源码、模板和发布工具。`gh-pages` 根目录提供实际试玩页面。日常更新从验证过的 Unity WebGL 包生成一份静态站产物，再推送游戏发布分支。[公开试玩页](https://yokino337088.github.io/RevGame/)

## 从本机包准备发布目录

从 RevGame 仓库根运行。输入目录需包含同一版的 `index.html`、`Build/`、`StreamingAssets/WebGL/`，以及实际模板用到的 `TemplateData/`。第二个参数用新的暂存目录。

```powershell
node tools/WebGLPreview/prepare-github-pages.mjs "RevGame_Client/Publish/Web" ".codex/work/web-pages-ready"
```

脚本读取 HTML 里的真实文件名，将三个预压缩的启动文件解为 `Web.data`、`Web.framework.js`、`Web.wasm`，并同步改写页面引用。这样静态站可直接提供这些文件，由 HTTP 服务决定传输压缩。本机原始 Brotli 包仍由启动器发送 `Content-Encoding: br`。[发布转换脚本](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/tools/WebGLPreview/prepare-github-pages.mjs) · [Unity WebGL 部署说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)

脚本按清单核对平台主包与全部业务 AB 的摘要，处理 Windows 产生的 UTF-8 BOM，再按内容摘要输出 `StreamingAssets/<版号>/WebGL/`。启动文件 URL 带各自的 `?v=`。旧页面继续从其版本目录取 AB，同一份内容可复用版本和缓存键。

## 首发和更新

1. 首次发布把完整的静态目录提交到 `gh-pages`，包含 `.nojekyll`。GitHub 仓库的 **Settings → Pages** 选 **Deploy from a branch**，来源设为 `gh-pages` 的 `/ (root)`。公开 HTTPS 入口可同时挂在仓库 README。 [GitHub Pages 发布来源设置](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)
2. 已上线的版本从最新远端 `gh-pages` 建独立工作树。把同一次生成的 `index.html`、`Build/`、模板静态文件和本版 AB 作为一组提交。保留已有的版本化 AB 目录，方便旧页面读完自身资源。
3. 页面用 `Build/` 和 `StreamingAssets/` 这类相对 URL。本站部署在 `/RevGame/` 下，`/Build/` 会访问域名根目录，容易产生 404。
4. 推送后核对远端引用、Pages 部署状态和公开地址返回的真实内容。打开未登录浏览器，用 Network 看入口、Loader、数据、Wasm、平台主包与实际触发的业务资源，再从真实入口进入大厅或开始闯关。

```powershell
git fetch origin gh-pages
git worktree add --detach ".codex/work/revgame-live-pages" origin/gh-pages
# 将通过转换校验的整套网页产物更新到独立工作树，检查差异并提交。
git -C ".codex/work/revgame-live-pages" push origin HEAD:refs/heads/gh-pages
git ls-remote origin refs/heads/gh-pages
```

## 推送断连时怎么确认

当时代理连接报 `unexpected disconnect while reading sideband packet`。客户端输出结束后，先用 `git ls-remote origin refs/heads/gh-pages` 查远端到底有没有收到提交。确认引用仍在旧版后，用以下一次性参数重试同一个已检查的发布提交。该次 HTTP 日志记录了 `Content-Length` 和 HTTP 200。[Git HTTP 配置说明](https://git-scm.com/docs/git-config#Documentation/git-config.txt-httppostBuffer)

```powershell
$siteTree = '.codex/work/revgame-live-pages'
git -C $siteTree -c http.version=HTTP/1.1 -c http.postBuffer=67108864 `
  -c "http.extraHeader=Expect:" -c http.lowSpeedLimit=2048 -c http.lowSpeedTime=75 `
  push --progress origin HEAD:refs/heads/gh-pages
```

## 上线后遇到的现象

| 现象 | 核对内容 |
| --- | --- |
| 本机双击就报 `file://` | 用 `启动网页游戏.cmd` 起本地 HTTP。公开版从项目 HTTPS 地址进入。 |
| 请求返回 200，Loader 仍然解码失败 | 查看 MIME、压缩头、URL 对应文件与响应体。发布转换后的 Wasm 应按 `application/wasm` 返回。 |
| `Build` 或 AB 404 | 核对项目子路径、大小写、`gh-pages` 根目录和页面中的版本化地址。 |
| 发布后还在加载旧版文件 | 查看入口实际返回的版本、`?v=` 和 AB 目录，核对远端提交与已完成的 Pages 部署。 |
| 清单 JSON 首字符解析失败 | 查看 `BuildManifest.json` 是否有 UTF-8 BOM，使用带 BOM 处理的项目转换脚本。 |
| 推送拒绝大文件 | 分别核对单文件与整站体积。首次正式站点 259 个文件合计 163,570,222 字节，最大的 `Web.wasm` 为 48,240,699 字节。[GitHub 仓库限制](https://docs.github.com/en/repositories/creating-and-managing-repositories/repository-limits) |

首发、原生决斗与退出、网页直进与缓存各有独立发布提交。比对线上版本时，用实际提交和当时的验收记录定位。 [首发提交](https://github.com/Yokino337088/RevGame/commit/b3b1f8bf7c8051043df489ebb6ce0bcd0278b96e) · [原生决斗与退出发布](https://github.com/Yokino337088/RevGame/commit/633c23dcf68cd2dceba06268e492b99fba593e28) · [直进与缓存发布](https://github.com/Yokino337088/RevGame/commit/5eb13ff4128f84547ef97280e9673de5922bb36e)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/GitHubPages%E9%83%A8%E7%BD%B2WebGL%E5%AE%9E%E6%88%98%E6%8C%87%E5%8D%97_2026-11-21.html)
