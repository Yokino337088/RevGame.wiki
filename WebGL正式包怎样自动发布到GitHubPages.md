🚀 **想更新 RevGame 的官方试玩站，在 Actions 点一次正式 WebGL 出包就够了。** 打好的包还可以在这轮运行里下载。验包通过后，同一条工作流整理网页文件、整套更新 `gh-pages`、请求 GitHub Pages 部署，再去玩家的试玩地址取文件对照。 [进入《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA) · [打开正式出包工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml)

## 🧪 让正式网页接入 Edge 测试

🌐 **包含 Revolution Edge 的版本完成正式出包和 Pages 部署后，站点会多一个 `/RevGame/automation/` 测试入口。** 普通试玩继续使用原网址。转换器为测试目录生成一个入口 HTML，两个入口共享同一轮的 Unity 程序和 WebGL AB。正式出包的 Pages 任务会同时核对两个公网首页与资源清单。 [同一成品的转换规则](https://github.com/Yokino337088/RevGame/blob/main/tools/WebGLPreview/prepare-github-pages.mjs) · [发布和公网回读任务](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-webgl-publish-pages.yml)

🎮 **打开测试入口，再在当前 Edge 确认绑定。** 测试入口传入隔离会话启动参数，RevGame 才会装配正式包中的测试 GM 和性能服务。配对后用项目 RevMCP 发现 `RevGame/流程状态`、`web.viewport` 和已获准的 `web.input`，把输入、业务断言和退出回收组合在同一个计划里。 [在已打开的 Edge 中接线](https://github.com/Yokino337088/Revolution/wiki/%E5%9C%A8%E5%B7%B2%E6%9C%89Edge%E6%A0%87%E7%AD%BE%E9%A1%B5%E9%87%8C%E6%B5%8B%E8%AF%95WebGL) · [RevGame 交付说明](https://github.com/Yokino337088/RevGame/blob/main/.codex/skills/revgame-development/references/webgl-delivery.md)

🧪 **本次接线以转换回归检查共用文件与独立目录，按相同流程部署的公网版本要用该轮 Actions 及真实浏览器回执复核。** 两轮出包可以分别从 WebGL 正式包或全平台总出包入口启动。 [转换回归](https://github.com/Yokino337088/RevGame/blob/main/tools/WebGLPreview/test-github-pages.mjs) · [总出包入口](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-bundle-release.yml)

## 🖱️ 先跟着现成的工作流走一遍

1. 📌 **把准备好的源码和 WebGL AB 推到 `main`。** AB（AssetBundle，装图片、声音等内容的资源包）放在 Unity 工程的 `Assets/StreamingAssets/WebGL/`。本轮改过的资源连同映射和清单一起提交，云端构建才会读到它。 [WebGL 交付约定](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.codex/skills/revgame-development/references/webgl-delivery.md)
2. 🖱️ 到 **Actions → RevGame GameCI WebGL 正式包 → Run workflow**，选择 **main**，再点一次按钮确认。GitHub 创建一条 Run（这一轮运行的记录），页面上有本轮源码的 Git 提交号。 [GitHub 手动运行工作流](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
3. 📥 **同一提交的常规 CI 查绿后才开始出包。** 出包、验包、上传通过后，进这轮 Summary → Artifacts 拿网页成品。解压后找 `rev-build.json` 和同级的 `RevGame/`。 [云端成品核对](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%8B%E8%BD%BD%E5%88%B0%E7%9A%84%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E9%AA%8C#inspect-player)
4. 🌐 **玩家要在线试玩，等同一轮里的「发布到 GitHub Pages」通过。** 运行摘要会给出试玩网址、源码提交、Unity Build ID（这次游戏构建的编号）及网页分支提交。点摘要里的地址，可从 F12 的 Network（浏览器的请求日志）核对加载到的文件。 [线上核对办法](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#verify-live-pages)

![RevGame 仓库的 Actions 工作流列表，分别显示 WebGL 正式包和测试包入口](media/gameci-build-guide-20261203/workflows.png)

*这是仓库已有的 Actions 入口列表。这里选 WebGL 正式包来走公开站点发布，测试包入口用于下载和内测。* [实际工作流入口](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml)

```mermaid
flowchart TD
    A[维护者点击正式出包] --> B[读取同一提交已有的 CI 回执]
    B -->|全绿| C[GameCI 构建、验包并上传本轮正式成品]
    B -->|有红灯或未完成| X[摘要列出检查链接]
    C --> D[Chromium 验证同一成品的大厅首屏]
    D --> E[发布任务校验成品并更新 gh-pages]
    E --> F[等本轮 Pages 部署完成并核对公网首页和资源清单]
```

### 🔎 先查这一版的检查，再看浏览器首屏

🟢 **发布门禁读的是本轮 Git 提交号已有的检查回执。** 它查询 `main` 推送发起的规范、离线规则、决斗预测和 Unity 编译。绿色提交 `18608fa7` 用现成的四项回执放行。`2f43262c` 的远征规则报红时，即使 Unity 编译已经成功，也会停在开包之前。检查仍在跑时，打开本轮门禁摘要里的链接，等同一提交转绿后重试正式包。 [查询门禁源码](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/release_checks.py) · [真实红灯](https://github.com/Yokino337088/RevGame/actions/runs/46842979037)

🧪 **出包以后，Chromium 从本轮成品的 `/RevGame/` 打开游戏。** 它检查引擎代码、Wasm（浏览器运行的编译文件）、启动资源和大厅资源是否真正下载，再从浏览器截图辨认大厅右侧菜单。用网页分支 `96022aef` 的既有成品实测，程序等到了大厅。暂时移开 Wasm 或 `ui_lobby`，任务能指出具体的 404 路径。托管 Runner 上先以观察方式运行，成败记入摘要，浏览器截图附件保留三天。发布任务按自身的成品与站点校验判定。 [首屏脚本](https://github.com/Yokino337088/RevGame/blob/main/tools/WebGLPreview/smoke-github-pages.mjs)

![Chromium 打开已有的 WebGL 正式成品，右侧已显示围棋大作战大厅的菜单按钮](media/webgl-release-ci-20261203/chromium-lobby.png)

🎮 **看右侧菜单是否真正露出。** 这张图取自本地 Chromium 和仓库里已发布过的网页文件，可以复核首屏判断。新的托管任务随下一次正式 WebGL 出包留下该轮证据。 [网页成品提交](https://github.com/Yokino337088/RevGame/commit/96022aef)

<a id="workflow-start" name="workflow-start"></a>

## ⚙️ 仓库先准备好这些东西

🧰 **先让试玩站有自己的发布分支。** RevGame 用 `main` 放工程和构建工具，`gh-pages` 放网站成品。给第一次发的仓库准备一个有完整网页文件的 `gh-pages` 分支，在 GitHub **Settings → Pages → Source** 选 **Deploy from a branch**，再选 **gh-pages → / (root)** 并保存。站点从分支最上层找 `index.html`，把文件按该处规定的相对地址发给浏览器。RevGame 的设置读回为 `build_type: legacy`、`source.branch: gh-pages`、`source.path: /`。 [第一次放网页文件](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#manual-publish) · [GitHub Pages 发布来源](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)

🔐 **Unity 授权去仓库的 Settings → Secrets and variables → Actions 配置。** RevGame 的 WebGL 构建对应三项仓库密钥。Unity 容器用它们完成个人版授权，发布任务用 GitHub 为当次任务生成的 `GITHUB_TOKEN` 访问同一仓库。两组凭据各在需要的任务中注入。 [项目 Unity 授权和配置位置](https://github.com/Yokino337088/RevGame/wiki/GitHub%E4%BA%91%E7%AB%AF%E6%80%8E%E6%A0%B7%E6%8A%8ARevGame%E6%89%93%E6%88%90%E6%B8%B8%E6%88%8F%E5%8C%85#build-secrets) · [GitHub 的任务令牌](https://docs.github.com/en/actions/concepts/security/github_token)

| WebGL 授权配置名 | 存放的内容 |
| --- | --- |
| `UNITY_LICENSE` | 用于这套 GameCI 流程的 Unity Personal 授权内容。 |
| `UNITY_EMAIL` | 对应 Unity 账号的邮箱。 |
| `UNITY_PASSWORD` | 对应账号的密码。 |

📂 **看文件名就能找到责任所在。** 以下代码取自 RevGame 提交 [`b0cb2b4b`](https://github.com/Yokino337088/RevGame/commit/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24)。折叠块按原文件顺序抄出实现与增补的行注释，带文件及行号的链接是可直接对照或复制的版本。

| 文件 | 在流程里做什么 |
| --- | --- |
| [`.github/workflows/revgame-gameci-personal-webgl.yml`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml) | 正式出包按钮、两个任务的前后关系，以及下载、推送、部署和公网确认。 |
| [`.github/workflows/revgame-gameci-personal-release.yml`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-release.yml) | 统一选平台、准备已有资源、启动 Unity、验包和上传。 |
| [`tools/UnityCI/gameci_release.py`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/UnityCI/gameci_release.py#L46-L116) 与 [`tools/UnityCI/release.py`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/UnityCI/release.py#L177-L217) | 计算清单摘要，暂存其它平台资源，核对实际的 WebGL 游戏目录。 |
| [`tools/UnityCI/RevGameGameCiRelease.cs`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/UnityCI/RevGameGameCiRelease.cs#L124-L186) | GameCI 调用的 Unity Editor C# 入口，设定正式身份并拿到 Revolution 的构建结果。 |
| [`tools/WebGLPreview/prepare-github-pages.mjs`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/prepare-github-pages.mjs) | 把验过的 Unity 网页包变成可由 Pages 提供的文件目录。 |
| [`Assets/WebGLTemplates/RevGameFullscreen/index.html`](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html#L214-L301) | 生成首页的 Unity 模板。它告诉浏览器去哪里找启动代码、数据、Wasm 和资源。 |

📌 给自己的游戏接同样流程时，按实际仓库改 **项目路径、固定 Unity 版本和镜像、目标平台资源、正式产物名称、发布分支和试玩网址**。`if` 中的仓库名和 `main` 是 RevGame 的限制。转换器会识别本项目模板里的 `buildUrl`、`streamingAssetsUrl` 和四个文件角色，换模板时对照自己的实际 HTML。已经有玩家存档的站点先确定要沿用的网址，再设发布任务的地址校验。 [现有页面能认哪些引用](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/prepare-github-pages.mjs#L8-L16) · [网址和浏览器旧档](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#keep-browser-saves)

🖱️ **把两份 YAML 放进仓库的 `.github/workflows/`，脚本按表中的路径一起提交到默认分支。** GitHub 需要在默认分支上读到 `workflow_dispatch`，有仓库写权限的人才能从网页按钮手动运行。复制 RevGame 的文件到另一个仓库时，调用方和共享工作流声明的参数与密钥名也要成对。 [Run workflow 按钮的前置条件](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)

## 🧩 第一步写入口，让正式包和发布处在同一轮

🖱️ **一个存进 `.github/workflows/` 的工作流 YAML 对应 Actions 里的一条工作流。** 它下面可以有多个 Job（独立任务），每个任务又有多个 Step（在这个任务的执行机上顺序跑的动作）。`uses`（调用别人已写好的动作或工作流）与 `run`（在执行机上直接运行命令）经常配合。RevGame 正式入口用 `workflow_dispatch`（由人点按钮触发），先用 `uses` 调共享出包。 [工作流语法入门](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA%E6%80%BB%E8%AE%BA) · [正式入口源码 1–23 行](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml#L1-L23)

<details>
<summary>逐行看手动触发、排队、权限和调用共享 YAML</summary>

```yaml
# 这个名字会出现在仓库的 Actions 列表里。
name: RevGame GameCI WebGL 正式包

# on 写这份 YAML 接收哪些事件。下面登记手动按钮这一个入口。
on:
  # 选择 main 后再按 Run workflow 时，GitHub 发出这个事件。
  workflow_dispatch:

# 每次正式出包和它的发布任务一起排队，避免两轮同时替换同一个网站。
concurrency:
  # 这组规则覆盖正式构建到发布的整条运行，避免两轮同时改同一个站点。
  group: revgame-webgl-pages-release
  # 让正在运行的那轮继续完成。
  cancel-in-progress: false

permissions:
  # 默认令牌只有读取仓库的权限。构建只需要读取。
  contents: read

# jobs 下面是这条工作流里的任务。
jobs:
  # webgl 是第一个任务的 ID，后面的 needs 用这个名字找到它。
  webgl:
    # 调用仓库里的共享出包工作流，由共享文件安排 Unity 的 Runner 和步骤。
    uses: ./.github/workflows/revgame-gameci-personal-release.yml
    # 接下来传给共享工作流的参数要和它的 workflow_call.inputs 对上。
    with:
      # 让共享工作流选 Unity 的 WebGL 目标。
      platform: webgl
      # 正式包的布尔开关为 false，项目产品名为围棋大作战。
      test_package: false
    # 只把本轮 Unity 授权所需的三个仓库 Secrets 传给构建任务。
    secrets:
      # Unity Personal 授权内容。
      UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
      # 与该授权配套的 Unity 账户邮箱。
      UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}
      # 与该授权配套的 Unity 账户密码。
      UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}
```

</details>

⚙️ **GitHub 提供 Runner（一台拿来跑任务的机器），GameCI 提供带 Unity 的构建工具。** RevGame 的 WebGL 构建任务选 `ubuntu-22.04`。它从本轮 Git 提交检出工程，用仓库已入库的 WebGL AB，校验摘要并临时把 PC、Android 资源移开。随后 GameCI 在固定镜像摘要（用内容指纹指定的一份容器环境）中运行 Unity 2022.3.15f1。Unity 的 WebGL 模块已经在镜像里，工程和输出所在目录交给容器使用，跑完回到原 Runner 继续验包和上传。 [共享工作流实际目标和镜像](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-release.yml#L41-L51) · [GameCI Unity Builder](https://game.ci/docs/github/builder)

<details>
<summary>逐行看打包前怎样让 Unity 只带 WebGL 资源</summary>

```yaml
      # 打包之前把同一提交里 WebGL AB 的文件和 SHA-256 记下来，并临时挪开其它平台的包。
      - name: 核对已提交 AB 并隔离其它平台资源
        # 给这一步取 ID，后面的恢复步骤用它判断本轮有没有开始准备。
        id: prepare
        # python -B 调用仓库脚本，-B 让 Python 不生成字节码缓存文件。
        run: python -B tools/UnityCI/gameci_release.py prepare --target ${{ inputs.platform }}
```

</details>

<details>
<summary>逐行看 GameCI 怎样找到 Unity 工程并启动构建</summary>

```yaml
      - name: ${{ inputs.import_only && '验证 Unity 导入并预热缓存' || '激活个人版并使用现有 AB 构建 Player' }}
        # 固定支持 Node.js 24 的 GameCI v5.0.1 发布提交，各平台各自使用实际编辑器模块。
        # 固定 GameCI 的发布提交。这个 Action 在 Runner 上启动带 Unity 的容器。
        uses: game-ci/unity-builder@adaf7cd8f42fd48fbbf2d4f5f67ca30d87f819f1
        # 环境变量把授权交给 GameCI 激活这次构建的 Unity。
        env:
          # Unity Personal 授权内容。
          UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}
          # 与授权配套的邮箱。
          UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}
          # 与授权配套的密码。
          UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}
        with:
          # 云端 Unity 的实际版本。
          unityVersion: 2022.3.15f1
          # 从检出的仓库根目录找到 Unity 工程。
          projectPath: RevGame_Client/UnityProject/RevGame.Unity
          # 共享任务在 env 中把 webgl 转成引擎接受的 WebGL。
          targetPlatform: ${{ env.REVGAME_BUILD_TARGET }}
          # 使用前面固定摘要的 WebGL Editor 镜像，里面带 WebGL 支持模块。
          customImage: ${{ env.REVGAME_EDITOR_IMAGE }}
          # 普通出包调用 Build，导入预热模式才调用 VerifyImport。
          buildMethod: ${{ inputs.import_only && 'RevGame.Editor.RevGameGameCiRelease.VerifyImport' || 'RevGame.Editor.RevGameGameCiRelease.Build' }}
          # 成品内的游戏文件可用 RevGame 作为构建名。
          buildName: RevGame
          # 成品写到 build/，WebGL 目标下会有 build/WebGL/。
          buildsPath: build
          # 让项目按现有版本设置出包，GameCI 不另算版本号。
          versioning: None
          # 准备 AB 时会调整 Runner 检出的工作区，允许用这个准备好的目录出包。
          allowDirtyBuild: true
          # 只有非预热的测试包会加 -revGameCiTestPackage。
          customParameters: ${{ inputs.test_package && !inputs.import_only && '-revGameCiTestPackage' || '' }}
```

</details>

🔎 **Unity 里的 C# 怎么拿到构建结果？** GameCI 把 `RevGame.Editor.RevGameGameCiRelease.Build` 当作构建方法。该入口根据本轮目标准备输出路径，临时设置产品名，然后通过 Revolution 的 `build.player` 生成 IL2CPP Player。Unity 报告没有成功时方法抛错，实际出来的文件还要经过 Python 的验包。WebGL 要对上目标、版本、后端、包型、网页引用、Wasm 文件头和投入构建时的 AB 内容。 [C# 出包入口](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/UnityCI/RevGameGameCiRelease.cs#L124-L186) · [Python 验包](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/UnityCI/gameci_release.py#L94-L118) · [专门核对 WebGL 文件](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/UnityCI/release.py#L177-L217)

<details>
<summary>逐行看通过哪几关后才上传可供发布的成品</summary>

```yaml
      # 先验包。读取构建报告、网页引用、Wasm 和实际带入的目标资源。
      - name: 核验 IL2CPP、目标平台 Player 及 AB
        # 预热只证明 Unity 能导入，完整出包才走这一关。
        if: '!inputs.import_only'
        # 共享入口按参数决定验哪种目标和包型。正式 WebGL 等于执行 verify --target webgl。
        run: python -B tools/UnityCI/gameci_release.py verify --target ${{ inputs.platform }} ${{ inputs.test_package && '--test-package' || '' }}

      # 还原这次为构建而临时挪开的平台资源，清理临时签名文件。
      - name: 恢复平台资源并清除临时签名
        # 准备步骤曾执行，就在成功或失败的收尾阶段恢复。
        if: always() && (steps.prepare.outcome == 'success' || steps.prepare.outcome == 'failure')
        # restore 只处理本轮 prepare 创建的暂存内容。
        run: python -B tools/UnityCI/gameci_release.py restore --target ${{ inputs.platform }}

      # 把构建结果上传为这轮 Actions 的 Artifacts，供人下载和发布任务接手。
      - uses: actions/upload-artifact@v6
        # 只上传真正的游戏包。
        if: '!inputs.import_only'
        with:
          # 产物名由平台、包型和本轮源码提交拼出来。正式版的可选 -test 部分为空。
          name: RevGame-gameci-${{ inputs.platform }}${{ inputs.test_package && '-test' || '' }}-il2cpp-${{ github.sha }}
          # 把 build/WebGL/ 的目录内容上传，包括 rev-build.json 和 RevGame/。
          path: build/${{ env.REVGAME_BUILD_TARGET }}/
          # 目录没生成时让任务失败，这样后面的发布步骤接不到空包。
          if-no-files-found: error
          # RevGame 把这类可下载产物保留 3 天。
          retention-days: 3
```

</details>

📦 **Artifact（保存在 GitHub 的一份成品）让两台执行机能交接。** Unity 写在第一台机器的 `build/WebGL/`，第二台发布机按上传动作的名字从 GitHub 下载。正式包上传名和下载名最终都是 `RevGame-gameci-webgl-il2cpp-${{ github.sha }}`。测试包的名字含 `-test`，有自己的工作流入口。 [GitHub 产物怎样在任务间交接](https://docs.github.com/en/actions/concepts/workflows-and-actions/workflow-artifacts) · [正式包的下载配置](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml#L25-L67)

## 📥 第二步只拿本轮已验包的正式成品

🎯 `publish-pages` 有 `needs: webgl`，这是两个任务的先后约定。`webgl` 成功后，另一个 Ubuntu Runner 检出同一源码版本的发布工具、装 Node.js 22、下载这次运行的正式包。解压根目录跟着 Unity 产物保持 `rev-build.json` 和 `RevGame/` 同级。此时可以从回执里取 Build ID，也能把 `RevGame/` 这一层交给转换器。 [发布任务的入口、下载和转换步骤](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml#L25-L67)

<details>
<summary>逐行看依赖、写权限、下载、Build ID 和临时目录</summary>

```yaml
  # 发布任务的 ID。它和构建是同一条运行里的两个任务。
  publish-pages:
    # 在运行页面展开任务时看到的中文名。
    name: 发布到 GitHub Pages
    # 先等 webgl 任务成功，验包或上传失败时这边不会接手。
    needs: webgl
    # 把生产发布限制在 RevGame 的 main 实际运行中。
    if: github.repository == 'Yokino337088/RevGame' && github.ref == 'refs/heads/main'
    # 给发布任务分配一台 Ubuntu 托管机，安装/使用这里的静态转换和 Git 工具。
    runs-on: ubuntu-latest
    # 给转换、推送、部署等待和公网回读留出最多 20 分钟。
    timeout-minutes: 20
    # 下面两项写权限只给这个发布任务。
    permissions:
      # 给 Git 推 gh-pages 使用。
      contents: write
      # 给 Pages API 请求构建和读取状态使用。
      pages: write
    # 每个 - 开头的项是一道按顺序执行的步骤。
    steps:
      # 取工作流正在运行的源码版本，转换工具和成品来自同一次构建。
      - name: 取本轮提交的网页转换工具
        # checkout 默认检出本轮事件使用的代码提交。
        uses: actions/checkout@v5
        with:
          # 相对于 Runner 工作区建 release-source 目录。
          path: release-source
          # 只检出所需的转换工具目录，减少下载。
          sparse-checkout: tools/WebGLPreview
          # 这处检出用于读源码，Git 不在这里保存写凭据。
          persist-credentials: false

      # 给下面的 .mjs 转换脚本准备 Node.js。
      - uses: actions/setup-node@v6
        with:
          # 使用仓库这条工作流明确选择的 Node 22。
          node-version: '22'

      # 共享构建任务已验过正式身份及 WebGL AB。本轮按完整产物名下载同一次运行的文件。
      - name: 下载已验包的 WebGL 正式成品
        # 从本次运行的产物服务下载，Action 固定到 v7.0.0 对应的提交。
        uses: actions/download-artifact@37930b1c2abaa49bbe596cd826c3c89aef350131 # v7.0.0
        with:
          # 必须和前面上传的正式包名称逐字相符，末尾是同一轮的 github.sha。
          name: RevGame-gameci-webgl-il2cpp-${{ github.sha }}
          # 在本次 Runner 的临时目录放解压好的文件。
          path: ${{ runner.temp }}/revgame-webgl-artifact

      - name: 转换成 GitHub Pages 静态文件
        # 后续通过 steps.prepare.outputs 引用本步的输出。
        id: prepare
        # 竖线起一段多行脚本。这个 Ubuntu 任务用 Bash 执行。
        run: |
          # 把下载动作使用的临时路径写成便于阅读的变量。
          artifact="$RUNNER_TEMP/revgame-webgl-artifact"
          # 为转换后的可发布文件选一个独立目录，整个 job 都能读它。
          site="$RUNNER_TEMP/revgame-pages-ready"
          # jq 只取构建报告的 buildId。-e 让取不到合法 ID 时立即失败。
          build_id=$(jq -er '.buildId | select(test("^[0-9a-fA-F]{32}$"))' "$artifact/rev-build.json")
          # 传写好的 RevGame/ 游戏目录进去，输出发站点用的一整套文件。
          node release-source/tools/WebGLPreview/prepare-github-pages.mjs "$artifact/RevGame" "$site"

          # 转换器把本轮资源落到一个按内容命名的目录，部署后用这一份清单对照线上字节。
          # 用 Bash 数组接住转换后按版号命名的资源清单。
          manifests=("$site"/StreamingAssets/*/WebGL/BuildManifest.json)
          # 必须匹配且实际存在一份 BuildManifest.json，后面才能准确对照公网文件。
          if [[ ${#manifests[@]} != 1 || ! -f "${manifests[0]}" ]]; then
            # 让 Actions 的运行页面在这里显示中文错误。
            echo '::error::发布目录需要且只允许一份本轮 WebGL 资源清单。'
            # 用非零退出让准备失败，阻止后续推送。
            exit 1
          fi
          # 把构建编号、去掉暂存目录前缀的清单相对路径写进本步输出。
          printf 'build_id=%s\nmanifest=%s\n' "$build_id" "${manifests[0]#"$site/"}" >> "$GITHUB_OUTPUT"
```

</details>

## 🗂️ 第三步把 Unity 原包整理成 Pages 会提供的文件

🌐 **浏览器能不能解码一个文件，还要看网站怎么回它。** Unity 原包中的 `.br` 是 Brotli（压缩后的字节），`.gz` 是 Gzip。提供原样文件的服务器要用 `Content-Encoding` 告诉浏览器压缩方式。RevGame 的 Pages 发布副本在准备阶段解压这些程序和启动数据，恢复成 `.framework.js`、`.wasm`、`.data`，保留原包供下载。Wasm 使用 `application/wasm`。 [Unity 2022.3 的压缩与响应头](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)

```text
下载根 revgame-webgl-artifact/            生成的 revgame-pages-ready/
  rev-build.json                           index.html
  RevGame/                                 .nojekyll
    index.html                             Build/
    Build/                                   loader、framework、Wasm、启动数据
      loader 和可能压缩的程序文件            StreamingAssets/<资源内容版号>/WebGL/
    StreamingAssets/WebGL/                  可选 TemplateData/
      WebGL 主包、各 AB、BuildManifest.json
```

🔧 **Node 脚本接收两个路径。** 第一项指向真正有 `index.html` 的游戏目录。第二项是位于源包外的空目录，或父目录已经存在的新目录。脚本检查目标目录、网页引用、文件类型和大小，再写站点。RevGame 采用的 Git 分支交付要同时留意解压后的 GitHub 单文件限制和整站限制。 [转换命令入口](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/prepare-github-pages.mjs#L172-L190) · [GitHub 的单文件限制](https://docs.github.com/en/repositories/working-with-files/managing-large-files/about-large-files-on-github) · [GitHub Pages 站点限制](https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits)

```powershell
# 在仓库根目录试转换。第一项是解压后的游戏目录，第二项是留给站点的新目录。
node tools/WebGLPreview/prepare-github-pages.mjs '.codex/work/webgl-artifact/RevGame' '.codex/work/web-pages-ready'
# 从站点目录起本机 HTTP，打开 http://127.0.0.1:17891/ 验首页、Wasm 与资源。
py -3 -m http.server 17891 --bind 127.0.0.1 --directory '.codex/work/web-pages-ready'
```

<details>
<summary>脚本一 · 逐行读怎样选 Brotli、Gzip 和原始文件</summary>

```javascript
function readBuildFile(source, name)
{
    // 从原包的 Build 子目录打开入口指向的文件。
    const path = join(source, "Build", name);
    // 保证读到的是普通文件，并拒绝两个目录位置。
    if (name === "." || name === ".." || !lstatSync(path).isFile())
    {
        throw new Error(`Unity 构建引用无效：${name}`);
    }
    // 原始字节先读到内存。下面由扩展名判断怎样处理。
    const bytes = readFileSync(path);
    // Unity 预压缩为 Brotli 的文件，Pages 目录写入时先还原。
    if (name.endsWith(".br"))
    {
        return brotliDecompressSync(bytes);
    }
    // 同样允许 Unity 输出 Gzip。
    if (name.endsWith(".gz"))
    {
        return gunzipSync(bytes);
    }
    // 原本就是普通文件时沿用其字节。
    return bytes;
}
```

</details>

🧾 **资源版号由这一份 WebGL 资源集合算出。** `BuildManifest.json` 提供平台名和每个资源包的 SHA-256（从文件内容算出的指纹）。脚本先从实际文件重新算一遍，再按名称排序，把各个摘要合在一起。每版的资源目录与入口里的地址一起换。 [清单读取及资源版本生成](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/prepare-github-pages.mjs#L58-L106)

<details>
<summary>脚本二 · 逐行读 AB 校验和内容版号</summary>

```javascript
function bundleVersion(streaming, manifest)
{
    // 把平台主包 WebGL 也纳入摘要核对。
    const files = new Map([["WebGL", manifest.mainSha256]]);
    // 再遍历清单记录的每个 AB。
    for (const bundle of manifest.bundles)
    {
        // 按 / 分出目录和文件名。
        const parts = bundle.name.split("/");
        // 只接收合法、互不重复的清单路径。
        if (parts.some(part => !/^[\w.-]+$/.test(part) || part === "." || part === "..") || files.has(bundle.name))
        {
            throw new Error(`WebGL 清单包含重复或无效包名：${bundle.name}`);
        }
        // 记下这个包的预期 SHA-256。
        files.set(bundle.name, bundle.sha256);
    }
    // 准备一个把全部名称和摘要组合起来的计算器。
    const version = createHash("sha256");
    // 按名字先排序。JSON 清单里书写顺序变化时，内容版号仍能复现。
    for (const name of [...files.keys()].sort())
    {
        // 从本轮 WebGL 资源目录定位实际文件。
        const path = join(streaming, ...name.split("/"));
        // 核对类型，确保它确实是一个文件。
        if (!lstatSync(path).isFile())
        {
            throw new Error(`WebGL AB 不是普通文件：${name}`);
        }
        // 从实际文件内容算 SHA-256。
        const digest = createHash("sha256").update(readFileSync(path)).digest("hex");
        // 实际字节对不上 Unity 生成的清单，就拒绝准备网站。
        if (digest !== files.get(name))
        {
            throw new Error(`WebGL AB 与清单摘要不符：${name}`);
        }
        // 名称和文件摘要都纳入整体计算。
        version.update(name + ":" + digest + "\n");
    }
    // 把整个资源集合的摘要缩为 16 个十六进制字符，做目录名。
    return version.digest("hex").slice(0, 16);
}
```

</details>

🔗 **分析首页里实际写的名字，然后把浏览器的请求地址改到新文件。** `preparePages` 找到四个必需引用 `loader.src`、`dataUrl`、`frameworkUrl`、`codeUrl`，依据解压后的真实字节给文件 URL 加 `?v=` 版号。模板可选的内存或调试文件有引用也一起整理。最后输出新版 `index.html`、本版资源和空的 `.nojekyll`，让 Pages 直接按静态文件发布。 [网页的原始引用位置](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html#L263-L301) · [脚本的转换与写入](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/prepare-github-pages.mjs#L108-L169)

<details>
<summary>脚本三 · 逐行读怎样替换入口里的文件名和 ?v= 版号</summary>

```javascript
    // 从网页配置解析构建名。改扩展名的同时核对加载器、数据、框架和 Wasm 是否齐全。
    // 一边处理引用，一边记录哪些角色已经找到了。
    const references = new Set();
    // 按输出文件名收好发布要用的字节。
    const outputs = new Map();
    // buildReference 匹配网页模板里写出的角色、相对路径和真实文件名。
    const site = html.replace(buildReference, (_match, role, prefix, name) => {
        // 记下看到的角色，比如 codeUrl。
        references.add(role);
        // 解压后要用与实际类型相符的标准扩展名。
        const file = name.replace(/\.(br|gz)$/, "");
        // 两个不同输入写到同名输出时要先失败。
        if (file === "." || file === ".." || outputs.has(file))
        {
            throw new Error(`Unity 构建文件名冲突：${file}`);
        }
        // 读取这个角色指向的原始文件，按需要解压。
        const bytes = readBuildFile(source, name);
        // 用解压后的大小检查 GitHub Git 的单文件限制。
        if (!bytes.length || bytes.length > maxGitFileBytes)
        {
            throw new Error(`构建文件为空或超过 GitHub 单文件上限：${file}`);
        }
        // 把要写入站点的最终字节记下来。
        outputs.set(file, bytes);
        // 文件名沿用标准扩展名。内容变动时浏览器走新 URL，不会把旧 Loader 与新 Wasm 混用。
        // 给程序文件算内容版号，浏览器以后按新地址取新内容。
        const version = createHash("sha256").update(bytes).digest("hex").slice(0, 16);
        // 保留角色和相对路径，把内容摘要接进查询参数。
        return `${role}${prefix}${file}?v=${version}"`;
    });
    // 这四个角色必须全。可选的 memory 或 symbols 只在模板引用时处理。
    for (const role of ["dataUrl", "frameworkUrl", "codeUrl", "loader.src"])
    {
        // 入口引用漏掉了必用文件，当前准备工作失败。
        if (!references.has(role))
        {
            throw new Error(`找不到 Unity 发布模板中的 ${role} 引用。`);
        }
    }
```

</details>

<details>
<summary>脚本四 · 逐行读真正写哪些文件到 Pages 目录</summary>

```javascript
    // 前面已拒绝非空目录、原包子目录和其它不合适的目标，现在建 Build/。
    mkdirSync(join(target, "Build"));
    // 写入刚才按网页实际引用收集起来的全部程序和启动数据。
    for (const [file, bytes] of outputs)
    {
        writeFileSync(join(target, "Build", file), bytes);
    }
    // 只从原始 WebGL 目录复制这版 AB，发布目录下带内容版号。
    copyDirectory(streaming, join(target, "StreamingAssets", packageVersion, "WebGL"));
    // 如果 Unity 生成 TemplateData，发布时一起保留页面所需的文件。
    const template = join(source, "TemplateData");
    if (existsSync(template))
    {
        copyDirectory(template, join(target, "TemplateData"));
    }

    // 浏览器通过相对路径从仓库子路径取包。文件协议入口改为跳转说明。
    // 找到双击文件时显示的说明区。
    const guide = /(<div id="file-guide" hidden>\s*<div class="panel">\s*<h1>[^<]*<\/h1>)[\s\S]*?(\s*<\/div>)/;
    // 入口和 StreamingAssets 版号同步更新。下一行的说明会给出在线试玩链接。
    const landing = site.replace(streamingReference, `const streamingAssetsUrl = "StreamingAssets/${packageVersion}";`)
        .replace(guide, `$1\n        <p>请通过 GitHub Pages 打开游戏。 <a href="${pagesUrl}">在线试玩</a></p>$2`);
    // 写出发布版首页，旧原包仍保留。
    writeFileSync(join(target, "index.html"), landing);
    // 让 Pages 按已整理好的静态文件提供站点。
    writeFileSync(join(target, ".nojekyll"), "");
```

</details>

## 📤 第四步把通过转换的整套文件提交到 gh-pages

📂 **同一台发布机上的两次 checkout 对应两个独立目录。** `release-source/` 放本轮源码，`pages-branch/` 是当前网站分支的副本。后续 Git 命令在第二个目录执行。一个提交把新首页、程序、资源和模板同时带上去，之前版本的网页仍能从 Git 历史找回。 [实际推送代码](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml#L69-L114)

💾 **已经保存的游戏数据跟着原试玩地址走。** 在动分支之前用 Pages API 核对分支根目录和固定的 `https://yokino337088.github.io/RevGame/`。Unity WebGL 根据网页所在目录选存档位置，浏览器用 IndexedDB（本地数据库）保存。换游戏文件或资源目录的版号，会继续在原地址打开同一存档位置。 [Unity 网页端存档路径](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Application-persistentDataPath.html) · [全量换版读旧档的回归](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#keep-browser-saves)

🔁 **同内容跑第二次仍是一份网站提交。** 推送前用 `git diff --cached` 看有无文件差异。已有更新轮次的自动发布时，旧运行重跑会在改分支前停下。若有人在 checkout 之后推进了同一分支，普通推送可能被 Git 拒绝，先查看远端分支再继续。 [全量替换、重跑检查和推送](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml#L96-L114)

<details>
<summary>逐行看第二次 checkout、网址检查、全量替换和推送</summary>

```yaml
      # 取得当前线上分支的副本。技术上是第二次 checkout。
      - name: 取当前 gh-pages 网站
        uses: actions/checkout@v5
        with:
          # 这里只选发布分支 gh-pages。
          ref: gh-pages
          # 放在独立目录，避免把源码检出和网站混在一起。
          path: pages-branch

      # 在这一道合并预检、替换文件、提交和推送。
      - name: 把新版网站推送到 gh-pages
        # 让后面使用 steps.publish.outputs 读取发布提交号和网站地址。
        id: publish
        # 下面 Git 命令都在网站副本里执行。
        working-directory: pages-branch
        env:
          # gh CLI 用当前 job 的临时凭据访问仓库 Pages API。
          GH_TOKEN: ${{ github.token }}
          # 从转换步骤拿到 Unity 的 Build ID，后面写进提交说明。
          BUILD_ID: ${{ steps.prepare.outputs.build_id }}
        run: |
          # 确认本站仍从这个分支的根目录发布，再改线上分支。
          # 读站点设置。API 回来的四个字段通过 jq 格式化成一行带制表符的文字。
          settings=$(gh api "repos/$GITHUB_REPOSITORY/pages" --jq '[.build_type, .source.branch, .source.path, .html_url] | @tsv')
          # 用制表符切成发布方式、分支、目录、网址四个变量。
          IFS=$'\t' read -r build_type branch folder site_url <<< "$settings"
          # legacy 是分支来源。这里同时核对 gh-pages 和根目录 /。
          if [[ "$build_type" != legacy || "$branch" != gh-pages || "$folder" != / ]]; then
            # 把应该去哪里核对设置写在错误信息里。
            echo '::error::请核对 Settings → Pages 的发布来源为 gh-pages 的 /(root)。'
            # 任何条件不符就停在写分支之前。
            exit 1
          fi
          # Unity WebGL 按网址所在目录选存档位置。域名或 /RevGame/ 路径变化时先停在推送之前。
          # 去掉已有的尾斜杠再补一个，统一同一个网址的书写。
          site_url="${site_url%/}/"
          # 保护既有试玩地址，避免旧存档因新域名或新目录而读不到。
          if [[ "$site_url" != 'https://yokino337088.github.io/RevGame/' ]]; then
            # 把地址发生变更的原因打印出来。
            echo '::error::试玩网址已变化，请先核对浏览器存档的访问地址。'
            # 保持原来的线上分支。
            exit 1
          fi

          # 在 Actions 里重跑旧记录时，阻止它覆盖已由更新一轮发布的网页。
          # 读发布提交里的运行轮次。旧版人工提交没有这一条时得到空值。
          published_run=$(git log -1 --format='%(trailers:key=RevGame-WebGL-Run,valueonly)')
          # 当前重跑的轮次比已经发布的轮次小，就停止。
          if [[ "$published_run" =~ ^[1-9][0-9]*$ ]] && (( published_run > GITHUB_RUN_NUMBER )); then
            # 日志告诉读者已经有更新的正式包运行。
            echo "::error::gh-pages 已由更新的正式包运行 #$published_run 发布。"
            # 保持远端的新版文件。
            exit 1
          fi

          # 整套替换网页文件，移除旧程序、模板和各旧版 AB。浏览器 IndexedDB 独立于这些托管文件。
          # 删本地网站副本中已被 Git 跟踪的旧程序、模板和资源目录。不存在某项也能继续。
          git rm -rq --ignore-unmatch -- Build TemplateData StreamingAssets
          # 将刚刚验过的完整站点复制进来，包括首页和隐藏的 .nojekyll。
          cp -R -- "$RUNNER_TEMP/revgame-pages-ready/." .
          # 把删除、更新和新加文件一并放入这个 Git 提交的待提交区。
          git add -A
          # 只在文件确有差异时创建发布提交。同内容重跑会继续用原提交。
          if ! git diff --cached --quiet; then
            # 下一组连续行是一条 git commit。临时指定 Actions 机器人为提交作者，再写源码提交、Build ID、Run 链接和轮次。
            git -c user.name='github-actions[bot]' -c user.email='41898282+github-actions[bot]@users.noreply.github.com' \
              commit -m "发布 RevGame WebGL $GITHUB_SHA" -m "Build ID $BUILD_ID" \
              -m "$GITHUB_SERVER_URL/$GITHUB_REPOSITORY/actions/runs/$GITHUB_RUN_ID" \
              -m "RevGame-WebGL-Run: $GITHUB_RUN_NUMBER"
            # 普通推送更新远端 gh-pages。若分支已被他人改动导致推送被拒，job 停止。
            git push origin HEAD:refs/heads/gh-pages
          fi
          # 把现在的网站分支提交和站点地址交给后两步使用。
          printf 'commit=%s\nsite_url=%s\n' "$(git rev-parse HEAD)" "$site_url" >> "$GITHUB_OUTPUT"
```

</details>

## 🌐 第五步显式请求 Pages 部署，等本站对应的提交

⏳ **推到 `gh-pages` 和对外提供这版游戏是两个状态。** GitHub 会跳过工作流内置令牌推送所触发的 Pages 自动构建。RevGame 保留分支发布配置，由同一个发布任务用 `pages: write` 调用 `POST /repos/{owner}/{repo}/pages/builds`，明确请 Pages 构建站点。然后读部署记录，**提交号相同、状态达到 `built`** 才过这一关。 [GitHub 令牌及触发条件](https://docs.github.com/en/actions/concepts/security/github_token#when-github_token-triggers-workflow-runs) · [请求与查询 Pages 构建](https://docs.github.com/en/rest/pages/pages#request-a-github-pages-build)

<details>
<summary>逐行看远端提交检查、POST 请求、等待与失败处理</summary>

```yaml
      - name: 请求 Pages 构建并等待分支提交上线
        # 沿用网站副本的 Git 远端。
        working-directory: pages-branch
        env:
          # 当前 job 的 pages: write 令牌用于显式请求部署。
          GH_TOKEN: ${{ github.token }}
          # 接收刚才产生或复用的 gh-pages 提交。
          PAGES_SHA: ${{ steps.publish.outputs.commit }}
        run: |
          # 从远端读取现在的 gh-pages，防止取到已经被下一次推送换掉的版本。
          remote_ref=$(git ls-remote --exit-code origin refs/heads/gh-pages)
          # ls-remote 回来的是提交加制表符和分支名。取前半段与本轮提交比较。
          if [[ "${remote_ref%%$'\t'*}" != "$PAGES_SHA" ]]; then
            # 分支已变化时给清楚的错误。
            echo '::error::gh-pages 已被更新，请先核对该分支上的发布提交。'
            # 在请求站点构建之前停下来。
            exit 1
          fi

          # 这是 GitHub Pages 的分支构建接口位置。
          endpoint="repos/$GITHUB_REPOSITORY/pages/builds"
          # 每次读取取提交号、状态和记录地址，分隔方式与上一步相同。
          fields='[.commit, .status, .url] | @tsv'
          # 先看已经存在的最新部署记录。
          latest=$(gh api "$endpoint/latest" --jq "$fields")
          # 读出的字段随后用于决定能不能直接沿用那次构建。
          IFS=$'\t' read -r commit status build_url <<< "$latest"
          # 默认没有需要过滤的旧记录。
          previous_build=''
          # 工作流令牌推送后要显式请求 Pages。重跑时复用同一提交进行中或成功的构建。
          # 如果已经有本提交的排队、构建中或成功记录，就接着等它。
          if [[ "$commit" != "$PAGES_SHA" || ! "$status" =~ ^(queued|building|built)$ ]]; then
            # 需要发新请求时，暂记旧记录的地址，以免把它的终态错当成新部署。
            previous_build="$build_url"
            # 用 POST 明确请求 GitHub 构建当前站点。打印排队结果。
            gh api --method POST "$endpoint" --jq '.status'
          fi

          # 新请求可能还在排队。跳过旧记录，只接受与本次 gh-pages 提交相符的终态。
          # 从此时起给 Pages 构建预留 600 秒。
          deadline=$((SECONDS + 600))
          # 没到截止时间就继续查询。
          while (( SECONDS < deadline )); do
            # 每次查询也限 20 秒。一次查询失败时，下一轮还能再试。
            if latest=$(timeout 20s gh api "$endpoint/latest" --jq "$fields"); then
              # 把这一轮查询的记录拆回三列。
              IFS=$'\t' read -r commit status build_url <<< "$latest"
              # 只有部署提交对得上，地址也不是刚才要跳过的旧记录，才认终态。
              if [[ "$commit" == "$PAGES_SHA" && "$build_url" != "$previous_build" ]]; then
                # 在 shell 中按状态选择退出结果。
                case "$status" in
                  # built 表示这次部署构建完成，接着跑后面的公网校验。
                  built) echo "Pages 已部署 $PAGES_SHA"; exit 0 ;;
                  # errored 表示本轮失败，把对应的记录地址写出来。
                  errored) echo "::error::Pages 部署失败，请查看 $build_url"; exit 1 ;;
                esac
              fi
            fi
            # 每轮之间等 10 秒，避免反复刷新接口。
            sleep 10
          done
          # 一直等不到本版就报超时。
          echo "::error::等待 Pages 部署 $PAGES_SHA 超时。"
          # 发布任务返回失败。
          exit 1
```

</details>

<a id="live-check" name="live-check"></a>

## ✅ 第六步去玩家实际访问的网址取文件

🔎 **“没有调查，没有发言权”**。Pages 报告这轮 `built` 后，公网缓存可能还要一点时间才返回新文件。发布任务用 `curl`（命令行下载工具）从试玩网址取首页和本版 `BuildManifest.json`，再用 `cmp` 对比每一个字节。拿到两份对应的文件，再写进本轮 Actions 的运行摘要。这个检查能发现文件路径、部署提交、旧首页和错误清单问题。 [线上回读脚本](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml#L156-L181)

<details>
<summary>逐行看公网回读及运行摘要</summary>

```yaml
      - name: 从试玩网址核对首页和游戏资源清单
        env:
          # 密钥之外的普通环境变量，由之前步骤的输出提供。
          SITE_URL: ${{ steps.publish.outputs.site_url }}
          # 公网请求用网页分支的 SHA 标识所要查的版本。
          PAGES_SHA: ${{ steps.publish.outputs.commit }}
          # 从转换步骤拿到实际的 StreamingAssets/<版号>/WebGL/BuildManifest.json 相对路径。
          MANIFEST: ${{ steps.prepare.outputs.manifest }}
          # 把 Unity 的 Build ID 带进交付摘要。
          BUILD_ID: ${{ steps.prepare.outputs.build_id }}
        run: |
          # 刚生成的发布目录作为比对的原件。
          site="$RUNNER_TEMP/revgame-pages-ready"
          # Pages 标记已构建后，公网缓存仍可能短暂返回旧网页。按实际下载的字节确认版本。
          # 最多等公网刷新 180 秒。
          deadline=$((SECONDS + 180))
          # 给 CDN 短时间同步新文件的机会，然后重复同样的检查。
          while (( SECONDS < deadline )); do
            # 这四行合起来是一次检查。下载首页 → 逐字节比首页 → 下载版号清单 → 逐字节比清单。每次请求最多 15 秒。
            if curl -fs --max-time 15 "${SITE_URL}index.html?rev=$PAGES_SHA" -o "$RUNNER_TEMP/pages-index.html" &&
               cmp -s "$site/index.html" "$RUNNER_TEMP/pages-index.html" &&
               curl -fs --max-time 15 "$SITE_URL$MANIFEST?rev=$PAGES_SHA" -o "$RUNNER_TEMP/pages-build-manifest.json" &&
               cmp -s "$site/$MANIFEST" "$RUNNER_TEMP/pages-build-manifest.json"; then
              # 四项都成功才打开这个写入运行摘要的命令组。
              {
                # 这个标题出现在本次 Actions 的 Summary。
                echo '### WebGL 正式包已发布'
                # printf 下一行把网址、源码提交、Build ID 和指向网站提交的链接写清楚。
                printf '\n- 试玩网址 <%s>\n- 源码提交 `%s`\n- Unity Build ID `%s`\n- 网页分支提交 [%s](%s/%s/commit/%s)\n' \
                  "$SITE_URL" "$GITHUB_SHA" "$BUILD_ID" "$PAGES_SHA" "$GITHUB_SERVER_URL" "$GITHUB_REPOSITORY" "$PAGES_SHA"
              # 将上面的标题和信息追加到 GitHub 提供的摘要文件。
              } >> "$GITHUB_STEP_SUMMARY"
              # 公网两份文件已经对上，整条发布任务成功。
              exit 0
            fi
            # 站点仍暂时返回旧文件或请求失败。等 10 秒再检查。
            sleep 10
          done
          # 始终对不上这一版就让本次发布验收亮红灯。
          echo '::error::试玩网址返回的首页或 WebGL 资源清单与本轮产物不同。'
          # 用非零状态结束。
          exit 1
```

</details>

📋 **交接时把三个编号分别贴出来。** 源码提交回答「拿哪份工程打的」，Build ID 回答「启动的是哪份 Unity 游戏」，`gh-pages` 提交回答「站点发布的文件是哪一版」。在实际浏览器里用同一个试玩地址检查首屏、落子和退出，涉及存档时再读一次原来的进度。 [线上请求和玩法检查](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#verify-live-pages)

## 🧯 看到红灯，先从哪一步查

| 失败的位置 | 先查什么 | 怎样继续 |
| --- | --- | --- |
| 构建、资源预检或验包 | 这轮日志第一条错误，AB 的目标和 SHA-256，Unity 报告 | 处理对应失败，验收通过后再出包。 |
| 下载找不到产物 | 本轮 Artifacts 标题里的平台、包型和源码提交，产物保留期 | 修正上传和下载同名的约定。成品过期时出新一轮包。 |
| 转换失败 | `index.html` 实际引用的文件、解压是否成功、文件大小和 AB 清单 | 修正模板或成品输入。转换本身可以在本机用原始包和一个新目录先重试。 |
| 推送报错 | Pages 发布源、固定网址和远端 `gh-pages` 指向的提交 | 查明设置或并发推送，再用同一轮已确认的产物继续。 |
| Pages 卡住或回读失败 | 部署记录的 `commit` 与工作流的网页分支提交，公开网址返回的真实内容 | 查对应部署和 Network。还处于同一版时可以重跑发布任务。 |

🔁 **签收的包还在，站点尚未发布更新一轮时，可以在当前 Run 点 Re-run failed jobs。** 用户可下载的原包会留在这一轮 Artifacts 中。站点文件已推上去时，脚本会继续使用同一个发布提交检查部署和公网。 [重跑失败任务](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/re-run-workflows-and-jobs)

```powershell
# 查看正式包最近的运行记录及对应源码提交号。
gh run list --repo Yokino337088/RevGame --workflow revgame-gameci-personal-webgl.yml --limit 5 --json databaseId,headSha,conclusion,url
# 只读 Pages 最新一次构建的状态和网页分支提交。
gh api repos/Yokino337088/RevGame/pages/builds/latest --jq '{status,commit,url}'
# 读取试玩站首页里实际要加载的 Wasm 地址和资源版号。
$home = (Invoke-WebRequest -UseBasicParsing 'https://yokino337088.github.io/RevGame/index.html').Content
$home -split '\r?\n' | Select-String '^\s*codeUrl\s*:|^\s*const streamingAssetsUrl\s*='
```

## 🧪 2026 年 12 月 3 日实际查到哪里

📦 有一份历史云端正式包，用来核对正式出包的目标、产物和真实 Run。对应的线上历史发布提交是 `96022aef`，公网首页与该提交同字节，资源清单列出 119 个包。 [历史 WebGL 正式出包](https://github.com/Yokino337088/RevGame/actions/runs/46182314963) · [对应历史 Pages 部署](https://github.com/Yokino337088/RevGame/actions/runs/46205710383)

🧪 **新流程在隔离仓库跑了成功、失败和重跑的路径。** 校验失配时停止，旧版程序和资源整套移除，地址变更时在推送前中止，模拟 Pages 返回旧首页会继续重试。使用两个真实历史网页包在同一个本地 Edge 配置和地址换版，旧资源地址取不到，新版读回了完整测试存档并启动到大厅。 [换版回归与截图](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#keep-browser-saves) · [接入自动发布的提交](https://github.com/Yokino337088/RevGame/commit/621e062b50392fe1cc301ec0254b1a59319b9402) · [部署工作流当前版本](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-webgl.yml)

![隔离 Edge 完成静态文件换版后到达 RevGame 大厅](media/webgl-pages-save-check-20261203.png)

*图中的包为 `96022aef`，验证的是历史实包替换后浏览器恢复存档的路径。2026 年 12 月 3 日撰写时，线上站点仍是这个历史发布提交，新配置的正式上线记录以之后手动启动的 WebGL 正式包运行和它的发布摘要为准。*

[回《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA) · [回看网页文件和 C#、C++ 怎样进入 Wasm](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97#build-files)
