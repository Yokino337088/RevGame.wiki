☁️ **点一下 Run workflow，GitHub 就会分一台临时机器，取出你指定的版本，启动 Unity，验完包再把文件放进 Actions。** 用已经准备好的 RevGame 提交，你只要能操作仓库的 Actions 页面，就能从浏览器发起构建。

## 🚀 先打一个 WebGL 测试包

1. 🔐 **确认手里的版本已经推到 RevGame 的 `main`。** 仓库要启用 Actions，你需要仓库写权限。这个例子使用已提交的 WebGL AB（把贴图、音效、预制件等装在一起的资源包），Unity 授权也由仓库维护者事先配置。 [GitHub 手动运行说明](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
2. 🖱️ 打开仓库的 **Actions**，左侧选 **RevGame GameCI WebGL 测试包**。点右侧 **Run workflow**，分支选 **`main`**，再按弹窗里的 **Run workflow**。入口已经写好平台和包型。 [WebGL 测试包入口](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-webgl.yml)
3. 🔎 打开列表里刚出现的那次运行。**先看提交号，再看下面的任务。** 你后面再推一次 `main`，已经启动的这一轮仍沿自己的提交构建。点开任务后，可以依次展开资源预检、Unity 构建、验包和上传。
4. 📥 **看到验包和上传都变绿**，回本次运行的概要页，在 **Artifacts（这次任务留下来的文件）** 找带同一提交号的产物。下载解压后，`rev-build.json` 记录构建版本和包型，WebGL 的网页在 `RevGame/index.html`。用 HTTP 服务打开网页。并行试跑测试包和正式包时，可以给两份网页各用一个端口，隔开浏览器存档。 [这个例子的成功运行](https://github.com/Yokino337088/RevGame/actions/runs/46152358842) · [网页打开方式](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/webgl-delivery.md)

### 🧭 换平台就换对应入口

| 想拿到什么 | 测试包 | 正式包 | 解压后找哪里 |
| --- | --- | --- | --- |
| Android | [安卓测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml) | [安卓正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml) | `RevGame.apk`，手机安装文件 |
| Windows | [Windows 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-windows.yml) | [Windows 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-windows.yml) | `RevGame.exe` 和同级的配套目录，整份解压后运行 |
| WebGL | [WebGL 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-webgl.yml) | [WebGL 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml) | `RevGame/`，里面有 `index.html`、`Build/` 和 `StreamingAssets/` |

🧪 **测试包用来复现和测量，正式包用来交付。** 测试包启用项目自动化和帧时采样（记录每帧花了多久）。Android 测试包使用单独的应用 ID，WebGL 测试页可加 `?revAutomation=1` 显式开启页内测试接口。正式包按正式配置启动。网页正式包上传到 Actions 后，网页上线继续走站点发布流程。 [项目出包规范](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/gameci-build-delivery.md) · [GitHub Pages 发布实录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

## 🧩 点下按钮后，究竟谁在干活？

🖥️ **GitHub Actions 负责派活，Runner 负责执行。** Runner（执行工作流任务的机器）在这里是 GitHub 提供的临时虚拟机。它把提交检出（把那一版的文件取到工作目录），逐条执行 YAML（用缩进表示配置层级的文本）里的步骤。本机上的 Unity、个人目录和未提交文件都留在本地。 [GitHub 托管 Runner](https://docs.github.com/en/actions/concepts/runners/github-hosted-runners)

⚙️ **GameCI 在这台机器上启动 Unity。** 它使用 Docker 镜像（预装了 Unity 和目标工具链的一套环境），把工程和输出目录交给 Unity。Unity 以批处理模式运行（用命令执行构建），从启用的场景、脚本、插件和资源生成 Player（玩家实际运行的游戏）。RevGame 的 Python 验包脚本随后打开成品，再由 Actions 上传。 [GameCI 构建说明](https://game.ci/docs/github/builder/)

```mermaid
flowchart TD
    A["选 main 和包型，点 Run workflow"] --> B["GitHub Runner 检出本轮提交"]
    B --> C["校验目标 AB，暂移其他平台 AB"]
    C --> D["尝试恢复资源导入缓存"]
    D --> E["GameCI 启动获授权的 Unity，生成 Player"]
    E --> F["对照构建报告，打开实际成品验包"]
    F --> G["恢复工作区，把通过验收的文件上传到 Artifacts"]
```

## 📄 读两层 YAML，先看入口，再看共用流程

### 🖱️ 第一层接收按钮，把平台和包型传下去

打开 WebGL 测试包的入口文件，可以找到这段。省略了授权的传参。 [WebGL 测试包 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-test-webgl.yml)

```yaml
name: RevGame GameCI WebGL 测试包
on:
  workflow_dispatch:

permissions:
  contents: read

jobs:
  webgl:
    uses: ./.github/workflows/revgame-gameci-personal-release.yml
    with:
      platform: webgl
      test_package: true
```

- 👆 **`on.workflow_dispatch` 让页面有 Run workflow。** `name` 是你在 Actions 左边看到的名字，`jobs.webgl` 是这份入口要执行的任务。
- 🔗 **这里的 `uses` 把整个任务交给共用 YAML。** `with` 传两个选择。`platform: webgl` 选网页工具链，`test_package: true` 选测试配置。正式包入口传的是 `false`。同仓库的共用文件跟入口一起取自本轮提交。 [GitHub 可复用工作流](https://docs.github.com/en/actions/how-tos/reuse-automations/reuse-workflows)
- 🔒 `permissions: contents: read` 给任务读取仓库内容的权限。完整文件还用 `secrets:` 把仓库配置的 Unity 授权值传给共用流程。上传产物是向这次 Actions 运行发文件，源代码依然通过 Git 提交维护。 [正式包入口 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-webgl.yml)

### 🛠️ 第二层决定在哪台机器上、按什么顺序打

🧭 **`on.workflow_call` 接住上一层传来的参数。** 共用文件接收 `platform`、`test_package` 和用于导入预热的 `import_only`。正常出包走 `RevGameGameCiRelease.Build`。共用任务的 `if` 限定 RevGame 主仓库的 `main`。`concurrency.group`（同组任务如何排队）按平台分组，测试包和正式包同为 WebGL 时共用这条队列。 [共用 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml)

| 从 YAML 看到 | 在这条流程里的意思 |
| --- | --- |
| `runs-on` | Windows 包使用 `windows-2022`。Android 和 WebGL 使用 `ubuntu-22.04`。Windows 开工前会确认 Windows Docker 服务可用。 |
| `REVGAME_BUILD_TARGET` 和 `REVGAME_EDITOR_IMAGE` | 把入口的简写映射成 Unity 目标与对应镜像。`windows` 对应 `StandaloneWindows64`，`android` 对应 `Android`，`webgl` 对应 `WebGL`。镜像用 `@sha256:…` 固定到具体内容。 |
| `steps` 下的 `uses` 和 `run` | `uses` 调现成动作，例如检出或上传。`run` 在 Runner 上执行命令，例如跑项目的 Python 预检。 |
| `${{ inputs.platform }}`、`${{ github.sha }}` | `${{ … }}` 中的表达式由 Actions 求值。前者取任务输入，后者取本次运行的提交号。 |

### 🔍 构建前，两次对齐版本

1. 🔐 **先检查授权和目标签名，再检出本轮提交。** GitHub 的 `actions/checkout` 把工程放到 Runner 的工作目录，工程位置是 `RevGame_Client/UnityProject/RevGame.Unity`。各平台都有 Unity 授权检查。Android 出包还会检查 APK 签名（让手机核对发布者身份）所需的配置。
2. 📦 **`prepare` 点名要带走的资源。** `gameci_release.py prepare --target …` 读取目标目录的 `BuildManifest.json`，比对文件名单和 SHA-256（由文件内容算出的指纹），再把其他平台的 AB 及其 `.meta`（Unity 用来认领资源 ID 的文件）暂移到工程外。本轮拿 WebGL 举例，119 个资源包加各自的清单，再加主包、主包清单和总清单，共 241 个文件。**因此成品可以追到同一提交里确切的资源字节。** [准备脚本](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/tools/UnityCI/gameci_release.py#L46) · [资源清单校验](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/tools/UnityCI/release.py#L111)
3. 🗃️ **`actions/cache` 尝试复用导入结果。** 这条流程缓存 Unity `Library` 中的资源导入数据和索引。缓存按平台、镜像、工程设置和源码版本识别。同类版本可尝试恢复兼容缓存，再由 Unity 检查实际变化。遇到 `Cache not found`，这轮会重新导入。 [缓存步骤](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L109)

### ⚙️ Unity 真正把程序和资源装到一起

🔧 **GameCI 用固定的 Editor 版本和镜像来跑工程。** 共用 YAML 固定了 GameCI 动作的提交、Unity **2022.3.15f1** 和各目标的镜像。预检会在临时检出里对齐这个 Editor 版本，并装入本轮使用的 C# 构建入口。GameCI 用 `buildMethod` 调用 `RevGame.Editor.RevGameGameCiRelease.Build`。测试包的 `customParameters` 还会带上 `-revGameCiTestPackage`，让 C# 入口选用测试配置。 [GameCI 步骤](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L140) · [C# 构建入口](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/tools/UnityCI/RevGameGameCiRelease.cs)

🏗️ **C# 入口交给 Revolution 的 `build.player`，最终执行 Unity 的 `BuildPipeline.BuildPlayer`。** IL2CPP（把编译后的 C# 代码转成 C++ 再交给目标工具链）在这里生成对应目标的可执行代码。Windows 得到 exe 和配套库，Android 得到 ARM64 APK，WebGL 得到浏览器可运行的 Wasm（网页执行的二进制代码）和配套文件。Unity 同时按本轮的 `StreamingAssets` 布置资源，构建成功时把 BuildReport（Unity 的实际构建结果）写成旁边的 `rev-build.json`。 [Player 构建操作](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationPlayerBuild.cs)

### 📤 Unity 构建成功之后，还要过验包和上传

- 🧪 **`verify` 查看包里的实际内容。** 它先查报告的目标、Unity 版本、IL2CPP、错误数和包型，再逐项比对包内 AB。Android 检查实际 APK 的应用 ID、ARM64 原生库和签名，Windows 查 exe 和配套原生库，WebGL 查网页引用、产品名称以及 Wasm 的文件内容。 [成品验收入口](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/tools/UnityCI/gameci_release.py#L94)
- 🧹 **`restore` 负责收尾。** YAML 用 `always()` 让清理在预检成功或失败后都能运行。它归还挪开的平台资源和元文件，清掉本轮的临时构建入口与签名文件。成功的产物留在输出目录。 [清理与上传步骤](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L181)
- 📎 **`upload-artifact` 把通过验包的输出放到本次运行。** 它读取 `build/<Unity 目标>/`，产物名带平台、包型和 Git 提交号。项目设置的保留期是 3 天，找不到待上传文件时该步骤会报错。 [产物配置](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L190)

🔎 共用 YAML 最后把这几项传给上传动作。以这次 WebGL 测试包为例，`REVGAME_BUILD_TARGET` 展开为 `WebGL`，包型表达式展开为 `-test`。看到 ZIP 名里的 `webgl-test` 和提交号，就能回到它的运行记录。

```yaml
- uses: actions/upload-artifact@v6
  if: '!inputs.import_only'
  with:
    name: RevGame-gameci-${{ inputs.platform }}${{ inputs.test_package && '-test' || '' }}-il2cpp-${{ github.sha }}
    path: build/${{ env.REVGAME_BUILD_TARGET }}/
    if-no-files-found: error
    retention-days: 3
```

## 🧾 打开真实日志，哪几行最值得看？

👀 以 **2026 年 11 月 28 日的 WebGL 测试包**为例。按顺序看到下面这几行，你就能认出它已经走到哪一步。表里省略了时间戳，长串摘要也只写前缀。 [测试包完整运行](https://github.com/Yokino337088/RevGame/actions/runs/46152358842)

| 日志里的话 | 你现在知道了什么 |
| --- | --- |
| `本轮直接使用检出中的 WebGL AB，已核对 241 个清单文件。` | 本次检出的资源名单和实际指纹一致，可以交给 Unity。 |
| `Cache not found for input keys:` | 测试包本轮未命中导入缓存。正式包随后出现 `Cache restored from key:`，表明它恢复了同一键的导入缓存。 [正式包完整运行](https://github.com/Yokino337088/RevGame/actions/runs/46152366991) |
| `Build Finished, Result: Success.` | Unity 已完成 Player 构建。接着看项目验包是否通过。 |
| `webgl IL2CPP 验包通过，核对 241 个 WebGL AB 清单文件。` | 验包脚本打开了实际产物，入口、代码格式、包型和资源均通过检查。 |
| `SHA256 digest of uploaded artifact zip is da06e522…`、`Artifact ID is 15266394550` | Actions 已保存这份 ZIP 的指纹和产物编号。用它们可以对应到本次运行。 |

⏱️ 两次 WebGL 都来自 `6e5f7bbb`。从 Job 开始到完成，测试包用时 **24 分 29 秒**，随后命中导入缓存的正式包用时 **17 分 03 秒**。这两轮的包型和导入条件不同，时间可用来了解一次构建的等待尺度。Android 测试包也走了同样的预检、Unity 构建、验包和上传顺序。 [WebGL 测试包](https://github.com/Yokino337088/RevGame/actions/runs/46152358842) · [WebGL 正式包](https://github.com/Yokino337088/RevGame/actions/runs/46152366991) · [安卓测试包](https://github.com/Yokino337088/RevGame/actions/runs/46147780830)

## 🧯 第一次配仓库，或者第一次失败，先查哪里？

- 🔑 **授权检查报「请配置 Actions Secrets」**。由维护者到仓库 **Settings → Secrets and variables → Actions** 设置 `UNITY_LICENSE`、`UNITY_EMAIL` 和 `UNITY_PASSWORD`。Android 还需要 `REVGAME_ANDROID_KEYSTORE_B64`、`REVGAME_ANDROID_STORE_PASS`、`REVGAME_ANDROID_KEY_ALIAS`、`REVGAME_ANDROID_KEY_PASS`。BASE64 是把密钥库文件转成文本的编码，转好也放在 Secrets。 [项目授权配置实录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-Unity%E4%B8%AA%E4%BA%BA%E7%89%88%E6%80%8E%E6%A0%B7%E5%9C%A8GitHub%E9%80%9A%E8%BF%87%E6%8E%88%E6%9D%83) · [GameCI 授权说明](https://game.ci/docs/github/activation/)
- 📁 **日志停在「缺少目标 AB 目录」「资源文件校验失败」**。先看动作里选的平台，再看这一提交里该平台的 `StreamingAssets`。改过素材就用项目的 AB 入口重新生成、检查映射、同步并推送该平台的资源，再发起新运行。文件指纹能证明字节一致，资源是否反映本次素材改动靠这一步确认。 [WebGL 资源生成](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/webgl-delivery.md) · [各平台出包规范](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/gameci-build-delivery.md)
- 🚦 **页面没有 Run workflow，或者 Job 显示跳过**。先确认入口 YAML 已经在默认分支、自己有仓库写权限，选的是 `main`。复用到自己的仓库时，维护者用自己的授权和签名配置，并按自己的仓库名、默认分支更新共用 YAML 的限制。 [手动触发的条件](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow) · [RevGame 的 Job 条件](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L41)
- 🔎 **某个步骤红了，先展开最早失败的那一步。** 预检看资源和授权，Unity 步骤看第一个编译或工具链错误，验包看报告和包内实际文件，上传看构建输出路径。底部的「任务失败」只告诉你结果，前面第一次报错才容易定位原因。

✅ 第一次自己跑时，记下 **提交号、平台、测试或正式包型、验包结果和 Artifact ID**。把这几项发给同事，对方就能找到同一份游戏。

[回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · [云端自动出包与历史排查](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85)
