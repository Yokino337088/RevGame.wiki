☁️ **点一下 Run workflow，GitHub 就会分一台临时机器，取出你指定的版本，启动 Unity，验完包再把文件放进 Actions。** 用已经准备好的 RevGame 提交，你只要能操作仓库的 Actions 页面，就能从浏览器发起构建。

## 🚀 第一次云端出包，先选玩家用的平台

1. 🔐 **确认要交付的代码和对应平台资源已经推到 RevGame 的 `main`。** AB 是把贴图、音效、预制件等装在一起的资源包。仓库维护者提前配好 Unity 授权，Android 还要配好安装包签名。发起运行需要仓库启用 Actions，且你的账号有仓库写权限。 [GitHub 手动运行说明](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
2. 🖱️ 打开仓库的 **Actions**，在左侧选一个平台的工作流。点右侧 **Run workflow**，分支选 **`main`**，再按弹窗里的 **Run workflow**。项目用不同的入口选平台和包型。
3. 🔎 打开列表里刚出现的那次运行。**先看提交号，再看下面的任务。** 你后面再推一次 `main`，已经启动的这一轮仍沿自己的提交构建。点开任务后，可以依次展开资源预检、Unity 构建、验包和上传。
4. 📥 **看到验包和上传都变绿**，回本次运行的概要页，在 **Artifacts（这次任务留下来的文件）** 找带同一提交号的产物。解压后，`rev-build.json` 记录构建结果和包型，再按下面各平台的方式打开游戏。

### 🧭 换平台就换对应入口

| 想拿到什么 | 测试包 | 正式包 | 解压后找哪里 |
| --- | --- | --- | --- |
| Android | [安卓测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml) | [安卓正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml) | `RevGame.apk`，手机安装文件 |
| Windows | [Windows 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-windows.yml) | [Windows 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-windows.yml) | `RevGame.exe` 和同级的配套目录，整份解压后运行 |
| WebGL | [WebGL 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-webgl.yml) | [WebGL 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml) | `RevGame/`，里面有 `index.html`、`Build/` 和 `StreamingAssets/` |

🧪 **测试包用来复现和测量，正式包用来交付。** 测试包启用项目自动化和帧时采样（记录每帧花了多久）。Android 测试包使用单独的应用 ID，WebGL 测试页可加 `?revAutomation=1` 显式开启页内测试接口。正式包按正式配置启动。网页正式包上传到 Actions 后，网页上线继续走站点发布流程。 [项目出包规范](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/gameci-build-delivery.md) · [GitHub Pages 发布实录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

### 📱 打一个 Android 包

📲 **给测试同事装手机时，选「RevGame GameCI Android 测试包」。** 要走正式配置时选「RevGame GameCI Android 手动出包」。两条入口都从 `main` 发起，并带走 `StreamingAssets/Android` 里对应的资源。解压后把 `RevGame.apk` 装到支持 ARM64（64 位 ARM 处理器架构）的安卓设备。测试包的应用 ID 是 `com.Tangmen.RevGameTest`，正式包是 `com.Tangmen.RevGame`，同一台手机可以把两者识别为不同应用。 [安卓测试包实跑](https://github.com/Yokino337088/RevGame/actions/runs/46147780830)

### 🖥️ 打一个 Windows 包

💻 **给同事在 Windows 上试玩时，选「RevGame GameCI Windows 测试包」。** 要走正式配置时选「RevGame GameCI Windows 手动出包」。Unity 会带上 `StreamingAssets/PC` 对应的资源。下载后先完整解压，再双击 `RevGame.exe`。旁边的 `RevGame_Data/`、`UnityPlayer.dll` 和 `GameAssembly.dll` 都是游戏启动要用的文件，分享时把整份目录一起交付。 [Windows 正式包实跑](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

### 🚀 先打一个 WebGL 测试包

🌐 **需要浏览器试玩时，选「RevGame GameCI WebGL 测试包」。** 成品的入口在 `RevGame/index.html`，用 HTTP 服务打开并按网页包要求提供压缩文件。并行试玩测试包和正式包时，可以给两份网页各用一个端口，隔开浏览器存档。 [WebGL 测试包实跑](https://github.com/Yokino337088/RevGame/actions/runs/46152358842) · [网页打开方式](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/webgl-delivery.md)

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

### 📱 Android YAML 多传了一组签名信息

🔏 **`platform: android` 选择安卓工具链，`test_package: true` 选择安卓测试配置。** 下面节选了 Android 测试包的 `jobs`，省略三项共用的 Unity 授权。四项 Android Secrets 传给共用流程，再由 GameCI 交给 Unity。签名用的密钥库保存签名密钥，别名让 Unity 找到其中本次使用的那把密钥。 [Android 测试包 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-test-android.yml)

```yaml
jobs:
  android:
    uses: ./.github/workflows/revgame-gameci-personal-release.yml
    with:
      platform: android
      test_package: true
    secrets:
      REVGAME_ANDROID_KEYSTORE_B64: ${{ secrets.REVGAME_ANDROID_KEYSTORE_B64 }}
      REVGAME_ANDROID_STORE_PASS: ${{ secrets.REVGAME_ANDROID_STORE_PASS }}
      REVGAME_ANDROID_KEY_ALIAS: ${{ secrets.REVGAME_ANDROID_KEY_ALIAS }}
      REVGAME_ANDROID_KEY_PASS: ${{ secrets.REVGAME_ANDROID_KEY_PASS }}
```

📦 Android 正式包入口也传这四项签名信息。它的 `with` 只写 `platform: android`，因此包型使用共用流程的默认值 `false`。共用流程在 `inputs.platform == 'android' && !inputs.import_only` 成立时要求签名并把参数传给 GameCI。两种包都由 C# 构建入口设置 ARM64 和各自的应用 ID，随后交给 Unity 出 APK。验包会回读应用 ID，并用 `apksigner` 检查成品签名。 [Android 正式包 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-android.yml) · [共用流程的签名参数](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L158) · [C# 构建入口](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/tools/UnityCI/RevGameGameCiRelease.cs)

### 🖥️ Windows YAML 用同一个流程，换成 Windows 目标

🧰 **`platform: windows` 映射到 `StandaloneWindows64`。** 下面节选 Windows 测试包的 `jobs`，省略 Unity 授权。Windows 正式包入口同样只写 `platform`，沿用 `test_package: false`。两个完整入口的 `secrets` 都传那三项 Unity 授权。 [Windows 测试包 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-test-windows.yml) · [Windows 正式包 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-windows.yml)

```yaml
jobs:
  windows:
    uses: ./.github/workflows/revgame-gameci-personal-release.yml
    with:
      platform: windows
      test_package: true
```

🖥️ 进入共用流程后，**Windows 任务先等 Docker 服务能运行 Windows 容器**，脚本用 `docker version` 查服务端系统，并设置 90 秒等待期限。就绪后再检出源码、检验 PC 资源、启动 Unity。Android 任务用 Ubuntu 上的 Android 构建镜像，镜像里的工具链会为手机的 ARM64 处理器生成代码，所以云端机器的系统和玩家设备的系统可以不同。 [平台和镜像选择](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L40) · [Windows Docker 等待步骤](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L74)

### 🛠️ 第二层决定在哪台机器上、按什么顺序打

🧭 **`on.workflow_call` 接住上一层传来的参数。** 共用文件接收 `platform`、`test_package` 和用于导入预热的 `import_only`。正常出包走 `RevGameGameCiRelease.Build`。共用任务的 `if` 限定 RevGame 主仓库的 `main`。`concurrency.group`（同组任务如何排队）按平台分组，测试包和正式包同为 WebGL 时共用这条队列。 [共用 YAML](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml)

📍 共用 YAML 里可以找到下面这些原行。读 `runs-on` 时，先看前半句是否成立。选 Windows 时取 `windows-2022`，另外两个目标取 `ubuntu-22.04`。`group` 会拼上平台名，例如 `revgame-gameci-personal-windows`。同组新运行到来时，`cancel-in-progress: false` 让正在跑的那次继续。

```yaml
concurrency:
  group: revgame-gameci-personal-${{ inputs.platform }}
  cancel-in-progress: false

jobs:
  release:
    runs-on: ${{ inputs.platform == 'windows' && 'windows-2022' || 'ubuntu-22.04' }}
```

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

🏗️ **这段 C# 构建入口把工作交给 Revolution 的 `build.player`，最终执行 Unity 的 `BuildPipeline.BuildPlayer`。** RevGame 选用 IL2CPP（Unity 的一种脚本构建方式）。Unity 同时把本轮的 `StreamingAssets` 带进游戏，构建成功时把 BuildReport（Unity 的实际构建结果）写成 `rev-build.json`。 [Player 构建操作](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationPlayerBuild.cs)

## 🧠 一段 C# 怎样变成三端能跑的代码？

🎮 假设你写了「棋子被打中时扣血」的 C# 脚本。**你继续写 C#，Unity 在出包期间自动生成中间的 C++。** IL2CPP 的意思是把 IL（中间语言）转成 C++。顺着这段脚本走一遍，就知道日志里的两次编译各在做什么。 [Unity 2022.3 的 IL2CPP 流程](https://docs.unity3d.com/cn/2022.3/Manual/IL2CPP.html#how-il2cpp-works)

1. 📝 **C# 先编成 IL。** Unity 用 Roslyn（C# 编译器）把脚本和所需的包代码编成 .NET 程序集。程序集通常是 `.dll`，里面有 IL 指令，也有类名、方法等类型信息。C# 写错变量名或方法签名，通常就在这一步报 `CSxxxx`。
2. ✂️ **UnityLinker 先收拾 .NET 代码。** 它按入口和引用分析，剥离构建中可删的代码，降低包体。反射（运行时按名字查找类型或方法）用到的代码，需要让裁剪器知道该保留什么。某个功能只在实包里缺类型时，可以从这一步查。 [Unity 托管代码裁剪](https://docs.unity3d.com/cn/2022.3/Manual/ManagedCodeStripping.html)
3. 🔄 **IL2CPP 把保留下来的 IL 转成 C++。** 这一步由 Unity 执行。后续还会一起编译 IL2CPP 的运行时支持代码，负责对象管理等游戏运行时要做的事。
4. ⚙️ **目标平台的工具链把 C++ 编好，再链接起来。** 编译器把每个 C++ 文件做成中间小块。链接器把这些小块、运行时和所需的库拼起来，把「这个函数在哪个库里」这类引用对上。最后由 Unity 和对应平台的打包工具把程序、资源和配置一起交付。 [Unity 的编译步骤](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)

### 🎯 为什么 Unity 要走 C++ 这一步？

⏩ **因为 Unity 要在发包之前，就把 C# 业务变成目标平台可执行的程序。** 这叫 **AOT（提前编译）**。理解它可以从时间上区分。Mono 后端在支持的平台上用 **JIT（游戏运行时，按需把代码编成机器指令）**。有些平台限制运行时生成代码，提前编译就很重要。Unity 2022.3 的 WebGL Player（玩家运行的网页版）走 IL2CPP，游戏在出包时就已经编成浏览器能加载的代码。 [Mono 后端](https://docs.unity3d.com/cn/2022.3/Manual/Mono.html) · [Unity 平台脚本限制](https://docs.unity3d.com/cn/2022.3/Manual/ScriptingRestrictions.html)

🧰 **C++ 让 Unity 能接上各平台已有的编译器和链接器。** 同一份 C# 规则可以留在项目里，构建时由目标工具链生成对应的指令、文件格式和调用约定。你可以把它理解为把扣血规则提前做好三种交付版本。多了 C++ 生成、编译和链接，构建就多了几段工作，也多了需要对齐版本的工具。 [IL2CPP 的适用条件与构建耗时](https://docs.unity3d.com/cn/2022.3/Manual/IL2CPP.html)

### 🖥️📱🌐 Windows、Android、WebGL 分别编出了什么？

🔀 **决定产物的是构建目标和它的工具链。** 比如 Ubuntu 上的 Android NDK 能生成手机的 ARM64 代码。这叫交叉编译（在一台机器上，为另一种运行环境编程序）。

| RevGame 的目标 | C++ 接下来去哪儿 | 玩家拿到什么 |
| --- | --- | --- |
| **Windows x64** | Visual Studio 的 C++ 工具（MSVC）和 Windows SDK（给 Windows 构建用的接口和库）编译、链接 Windows 64 位代码。 | 脚本转成的本机代码主要在 `GameAssembly.dll`，Unity 引擎在 `UnityPlayer.dll`。双击 `RevGame.exe` 时，它会使用配套库和 `RevGame_Data/`。 [Unity 的 Windows 构建要求](https://docs.unity3d.com/2022.3/Documentation/Manual/windows-requirements-and-compatibility.html) |
| **Android ARM64** | Android NDK（安卓的 C/C++ 工具包）里的 Clang 编译、链接 ARM64 本机代码，输出 `libil2cpp.so`（安卓可加载的动态库）。随后 Gradle（安卓构建工具）结合 JDK（Java 工具包）和 Android SDK（安卓平台构建工具），把应用清单、代码、库和资源装进 APK，再按配置签名。 | `RevGame.apk`。打开包可看到 `lib/arm64-v8a/libil2cpp.so`、Unity 库和项目的原生决斗库。 [Unity 的 Android 工具配置](https://docs.unity3d.com/2022.3/Documentation/Manual/android-sdksetup.html) · [Unity 的 Android 装包步骤](https://docs.unity3d.com/cn/2022.3/Manual/android-BuildProcess.html) |
| **WebGL** | Unity 配套的 Emscripten（面向浏览器的 C/C++ 工具链）用 Clang 和 LLVM 编译、链接出 Wasm（浏览器可执行的一种二进制格式），再配上 JavaScript 加载代码。 | `index.html`、`Build/` 里的 Wasm 和加载文件，以及资源目录。浏览器加载 Wasm，网页通过 WebGL 图形接口画出游戏。 [Unity 的 WebGL 工具链](https://docs.unity3d.com/cn/2022.3/Manual/webgl-native-plugins-with-emscripten.html) |

🧩 **同叫 DLL，也要看它在流程的哪一步。** C# 编译后得到的 .NET DLL 里装着 IL 和类型信息，Windows 成品中的 `GameAssembly.dll` 里已经装着编好的 Windows 本机代码。

## 📤 Unity 构建成功之后，还要过验包和上传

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

📱 **Android 测试包**可以找 `Android 应用 围棋大作战test (com.Tangmen.RevGameTest)`。这行来自成品的应用身份检查。随后还能看到 `IL2CPP 验包通过，核对 241 个 Android AB 清单文件。` 和 `Artifact ID is 15265514703`。 [Android 测试包日志](https://github.com/Yokino337088/RevGame/actions/runs/46147780830)

🖥️ **2026 年 11 月 26 日的 Windows 正式包**，前段出现 `Windows Docker 服务已就绪。`，说明 Windows 容器环境已可用。后段出现 `windows IL2CPP 验包通过，核对 241 个 PC AB 清单文件。` 和 `Artifact ID is 15119026846`，分别对应成品检查和上传。 [Windows 正式包日志](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

## 🧯 为什么本地明明能 Play，一打 IL2CPP 就报错？

🔧 **编辑器里能玩，说明编辑器那条运行路线能走通。** 出包还要找到目标平台的编译器、系统库和打包工具，并确认每一步都能读到上一环的文件。**定位时先记住失败在哪一段，再顺着最早报错查。**

| 最早看到的问题 | 先查哪一段 |
| --- | --- |
| `CSxxxx` 或明确的 C# 文件与行号 | 查 C# 编译。先修这条脚本错误，再跑后面的构建。 |
| Windows 报找不到 C++ 工具、`cl.exe` 或 Windows SDK | 查 Windows 原生工具链。核对 Visual Studio 的 C++ 工具组件、Windows SDK，以及 Unity 实际找到的是哪一套。 [Unity 的 Windows 要求](https://docs.unity3d.com/2022.3/Documentation/Manual/windows-requirements-and-compatibility.html) |
| `Invalid project path` 或 `contains non-ASCII characters` | 查 Unity 实际打开工程的完整路径。RevGame 当时的版本在这里查到了中文目录。把 APK 输出放到英文目录，只改到了构建最后写文件的位置，Unity 在前面仍从原来的工程路径读文件。 [RevGame 安卓路径实录](https://github.com/Yokino337088/RevGame/wiki/%E5%B7%A5%E7%A8%8B%E8%B7%AF%E5%BE%84%E6%9C%89%E4%B8%AD%E6%96%87%EF%BC%8C%E5%AE%89%E5%8D%93%E5%8C%85%E6%80%8E%E4%B9%88%E5%B0%B1%E6%89%93%E4%B8%8D%E5%87%BA%E6%9D%A5) |
| Android `ld.lld` 找不到 `crtbegin_so.o` 或 `baselib.a` | 查 NDK 的链接环节，核对 Unity 安装路径、实际 NDK 目录和日志中的完整文件路径。RevGame 当时的另一次尝试里，Unity 安装目录本身也含中文。 [RevGame 安卓链接实录](https://github.com/Yokino337088/RevGame/wiki/%E5%B7%A5%E7%A8%8B%E8%B7%AF%E5%BE%84%E6%9C%89%E4%B8%AD%E6%96%87%EF%BC%8C%E5%AE%89%E5%8D%93%E5%8C%85%E6%80%8E%E4%B9%88%E5%B0%B1%E6%89%93%E4%B8%8D%E5%87%BA%E6%9D%A5) |
| Gradle 日志在 `DexFileDependenciesWorkerAction` 或 D8 出错 | 查 Android 装包工具。D8 负责把 Java 字节码转换成 Android 运行所需的 DEX 格式。RevGame 的历史故障发生在当时的工具处理 SDK 35 的 `android.jar` 时，现场用 SDK 33 配合那套工具跑通。 [RevGame 安卓装包实录](https://github.com/Yokino337088/RevGame/wiki/%E5%B7%A5%E7%A8%8B%E8%B7%AF%E5%BE%84%E6%9C%89%E4%B8%AD%E6%96%87%EF%BC%8C%E5%AE%89%E5%8D%93%E5%8C%85%E6%80%8E%E4%B9%88%E5%B0%B1%E6%89%93%E4%B8%8D%E5%87%BA%E6%9D%A5) |

☁️ **RevGame 把正式交付用的环境固定在 GitHub Actions 上。** 工作流指定 Runner 系统、Unity **2022.3.15f1** 和带目标工具链的镜像，统一从云端工作目录读取同一个 Git 提交。开发者用本机继续写代码和试玩，需要交付时让这套已验证的云端环境执行出包，再看预检、Unity 构建、验包和上传四步。团队共用一套 C++ 和 SDK 配置、一套路径，遇到代码、资源或原生插件问题也能顺着同一份日志定位。 [RevGame 共用工作流](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml) · [项目云端出包规范](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/gameci-build-delivery.md)

## 🧯 第一次配仓库，或者第一次失败，先查哪里？

- 🔑 **授权检查报「请配置 Actions Secrets」**。由维护者到仓库 **Settings → Secrets and variables → Actions** 设置 `UNITY_LICENSE`、`UNITY_EMAIL` 和 `UNITY_PASSWORD`。Android 还需要 `REVGAME_ANDROID_KEYSTORE_B64`、`REVGAME_ANDROID_STORE_PASS`、`REVGAME_ANDROID_KEY_ALIAS`、`REVGAME_ANDROID_KEY_PASS`。BASE64 是把密钥库文件转成文本的编码，转好也放在 Secrets。 [项目授权配置实录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-Unity%E4%B8%AA%E4%BA%BA%E7%89%88%E6%80%8E%E6%A0%B7%E5%9C%A8GitHub%E9%80%9A%E8%BF%87%E6%8E%88%E6%9D%83) · [GameCI 授权说明](https://game.ci/docs/github/activation/)
- 📁 **日志停在「缺少目标 AB 目录」「资源文件校验失败」**。先看动作里选的平台，再看这一提交里该平台的 `StreamingAssets`。改过素材就用项目的 AB 入口重新生成、检查映射、同步并推送该平台的资源，再发起新运行。文件指纹能证明字节一致，资源是否反映本次素材改动靠这一步确认。 [WebGL 资源生成](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/webgl-delivery.md) · [各平台出包规范](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.codex/skills/revgame-development/references/gameci-build-delivery.md)
- 🚦 **页面没有 Run workflow，或者 Job 显示跳过**。先确认入口 YAML 已经在默认分支、自己有仓库写权限，选的是 `main`。复用到自己的仓库时，维护者用自己的授权和签名配置，并按自己的仓库名、默认分支更新共用 YAML 的限制。 [手动触发的条件](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow) · [RevGame 的 Job 条件](https://github.com/Yokino337088/RevGame/blob/6e5f7bbb4107a1da3904cebdd961b19783b92500/.github/workflows/revgame-gameci-personal-release.yml#L41)
- 🔎 **某个步骤红了，先展开最早失败的那一步。** 预检看资源和授权，Unity 步骤看第一个编译或工具链错误，验包看报告和包内实际文件，上传看构建输出路径。底部的「任务失败」只告诉你结果，前面第一次报错才容易定位原因。

✅ 第一次自己跑时，记下 **提交号、平台、测试或正式包型、验包结果和 Artifact ID**。把这几项发给同事，对方就能找到同一份游戏。

[回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · [云端自动出包与历史排查](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85)
