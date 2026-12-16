☁️ **先走通一份安卓测试包。** 准备一个已经提交目标资源的 `main` 版本，给仓库配置授权，选 **Actions → RevGame GameCI Android 测试包 → Run workflow**。验包和上传都变绿后，打开同一条运行的 **Summary → Artifacts**，下载 ZIP，从中取出 `RevGame.apk` 安装。第一次接自己的工程，从下面的密钥和文件开始。已有可用入口，可以直接跳到运行与下载。 [配置密钥](#build-secrets) · [要提交哪些文件](#build-files) · [运行与下载](#run-and-download)

<a id="build-secrets" name="build-secrets"></a>

## 🔐 第一次配仓库，先准备 Unity 授权和安卓签名

🧰 让仓库管理员在 **Settings → Actions → General** 确认允许使用所需的 GitHub Actions 和 `game-ci/unity-builder`。随后进入 **Settings → Secrets and variables → Actions → Repository secrets → New repository secret**。下表每一行各建一项，左栏原样填进 **Name**，右栏对应的真实内容填进 **Secret**，点 **Add secret**。密钥值只交给 GitHub 的 Secret 输入框与有权限的构建步骤。 [RevGame 的配置入口](https://github.com/Yokino337088/RevGame/settings/secrets/actions) · [GitHub 的 Secrets 使用说明](https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-secrets)

| Name，注意大小写 | Secret 填什么 | 哪次要用 |
| --- | --- | --- |
| `UNITY_LICENSE` | 对应 Unity 个人版许可的 **`.ulf` 文件全文**，包括原有换行。 | 三个平台和导入验证 |
| `UNITY_EMAIL` | 激活该许可的 Unity 账号邮箱。 | 同上 |
| `UNITY_PASSWORD` | 同一账号的当前密码。 | 同上 |
| `REVGAME_ANDROID_KEYSTORE_B64` | 现有签名库 `.jks` 或 `.keystore` 的完整字节，转成单行 Base64 文本。 | Android 测试包、正式包 |
| `REVGAME_ANDROID_STORE_PASS` | 打开这个签名库的密码。 | 同上 |
| `REVGAME_ANDROID_KEY_ALIAS` | 这个库里用于签名的密钥别名。 | 同上 |
| `REVGAME_ANDROID_KEY_PASS` | 使用该别名对应密钥的密码。 | 同上 |

🔑 **许可证从哪来？** 在国际版 Unity Hub 用相应账号打开 **Preferences → Licenses → Add**，完成该账号适用的 Personal 激活流程，再找到生成的 `.ulf`。Windows 上常见位置是 `C:\ProgramData\Unity\Unity_lic.ulf`。RevGame 的这套 GameCI 流程使用表中三项 Unity Secrets。若走仓库另设的中国版序列号流程，则按那篇的授权说明操作。 [GameCI 的 Personal 激活步骤](https://game.ci/docs/github/activation/) · [另一套正式包流程](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-%E6%80%8E%E4%B9%88%E7%94%A8GitHub%E6%89%93%E6%AD%A3%E5%BC%8F%E5%8C%85)

📲 **签名库从哪来？** 已经对外分发的 APK，向发布负责人取与已有应用匹配的签名库、别名及密码。新应用可以由发布负责人在 Unity 的 Android **Publishing Settings → Keystore Manager** 创建并备份这套凭据。Base64 只是把二进制表示成文字，这份文字也按签名库保管。下面是本机 PowerShell 示例，在自己的签名库目录中运行，粘贴到对应的 Secret 即可。 [Android 应用签名](https://developer.android.com/studio/publish/app-signing)

```powershell
$keyFile = (Resolve-Path -LiteralPath '.\release.keystore').Path  # 换成自己的签名库路径，取出完整文件名。
[Convert]::ToBase64String([IO.File]::ReadAllBytes($keyFile)) | Set-Clipboard  # 复制单行文件内容，粘贴到 REVGAME_ANDROID_KEYSTORE_B64。
```

✅ **三项 Unity Secrets 可以先单独验。** 打开 **RevGame Unity 编译检查 → Run workflow → main → editor**。成功时，Unity 编译脚本，探针能加载启动场景并找到游戏类型，宿主读到本轮生成的回执。Android 纯导入预热也只用这三项，四项签名值在真正制作 APK 时才需要。 [检查入口](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml) · [探针源码](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiImportProbe.cs) · [通过的运行](https://github.com/Yokino337088/RevGame/actions/runs/45815582082)

<a id="build-files" name="build-files"></a>

## 📁 哪些文件要跟工程一起提交

📄 **YAML 是用缩进表示层级的任务说明。** GitHub 去仓库根的 `.github/workflows/` 找它。RevGame 有六个薄入口和一个共用流程。准备文件、进 Unity 打包、最后验包各由下表中的代码负责。复用项目实现时用链接里的完整文件，节选旁的行注用于对照阅读。

| 文件或目录 | 谁在什么时候读 | 它解决的问题 |
| --- | --- | --- |
| `.github/workflows/revgame-gameci-test-*.yml`、`revgame-gameci-personal-{android,windows,webgl}.yml` | GitHub 展示对应的按钮，启动所选平台和包型。 | 下文给出完整 Android 测试包入口。 [六个入口所在目录](https://github.com/Yokino337088/RevGame/tree/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows) |
| `revgame-gameci-personal-release.yml` | 上述入口通过 `workflow_call` 调用。 | 选机器和镜像，依次预检、恢复缓存、启动构建、验包、收尾、上传。 [共用 YAML](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml) |
| `tools/UnityCI/gameci_release.py`、`release.py` | Runner 上的 Python 3.11。 | 前者负责本次检出的 `prepare / verify / restore`，后者提供清单、哈希及各平台成品校验。 [流程脚本](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/gameci_release.py) · [共同验包函数](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/release.py#L111-L231) |
| `tools/UnityCI/RevGameGameCiRelease.cs` | 预检将它放进工程的 Editor 程序集，由容器中的 Unity 调用。 | 选择平台、包型、签名和输出路径，交给 Revolution 的 `build.player`。 [项目 C# 入口](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiRelease.cs) · [实际调用 Unity 的构建代码](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationPlayerBuild.cs) |
| `revgame-gameci-personal-smoke.yml`、`tools/UnityCI/RevGameGameCiImportProbe.cs` | 推送、PR 或手动导入检查。 | 快速发现脚本或启动场景问题。手动 `android-cache` 另走出包共用流程的预热入口。 [检查 YAML](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-smoke.yml) · [普通导入探针](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiImportProbe.cs) |

🧩 工程自己的 `Assets`、`Packages`、`ProjectSettings` 和目标平台 AB 也要在所选提交里。移植到自己的仓库时，先改共用流程限定的**仓库名和分支**，再对齐工程相对路径、Unity 与镜像、构建方法、应用 ID、签名、成品位置和校验条件。RevGame 的 C# 入口依赖项目已有的 Revolution 编辑器程序集，其它 Unity 工程可用自己的 Editor 方法调用同一套 Unity 构建 API。 [GameCI Builder 的项目和构建方法参数](https://game.ci/docs/github/builder/)

## 🖱️ 第一层 YAML，写出 Actions 左边的按钮

🧩 读 YAML 时先看缩进，同一列就是同一层。`on` 写何时启动，`jobs` 写有哪些任务。`uses` 调现成动作或共用工作流，`run` 执行一段命令。`with` 传参数，`env` 给步骤设置环境变量。看到 `${{ … }}`，就是 GitHub 会在本次运行中算出这里的值。 [GitHub 工作流语法](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax)

下面是一份完整入口。保存位置是仓库根目录下的 `.github/workflows/revgame-gameci-test-android.yml`。左边接收参数的名字，右边从本仓库的 Secrets 取值。 [revgame-gameci-test-android.yml 第 1–22 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-test-android.yml#L1-L22)

```yaml
name: RevGame GameCI Android 测试包  # Actions 左栏显示的任务名。

on:  # 列出触发事件。
  workflow_dispatch:  # 让维护者在网页上点 Run workflow。

permissions:  # 声明这一轮获得的仓库权限。
  contents: read  # 允许读取这次提交的文件。

jobs:  # 从这里定义任务。
  android:  # 这个任务在入口内叫 android。
    uses: ./.github/workflows/revgame-gameci-personal-release.yml  # 把整项任务交给同一提交里的共用工作流。
    with:  # 给共用工作流传普通输入。
      platform: android  # 选择 Android 平台。
      test_package: true  # 选择测试配置，开启测试桥与帧时采样。
    secrets:  # 下面显式传递机密输入。
      UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}  # Unity 个人版许可证的全文。
      UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}  # 这个许可证对应的账号邮箱。
      UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}  # 这个账号的密码。
      REVGAME_ANDROID_KEYSTORE_B64: ${{ secrets.REVGAME_ANDROID_KEYSTORE_B64 }}  # 以 Base64 文本传入签名库文件。
      REVGAME_ANDROID_STORE_PASS: ${{ secrets.REVGAME_ANDROID_STORE_PASS }}  # 打开签名库的密码。
      REVGAME_ANDROID_KEY_ALIAS: ${{ secrets.REVGAME_ANDROID_KEY_ALIAS }}  # 选择库内用于签名的那把密钥。
      REVGAME_ANDROID_KEY_PASS: ${{ secrets.REVGAME_ANDROID_KEY_PASS }}  # 使用这把密钥的密码。
```

<details>
<summary>展开共用 YAML，查看每个参数和 Secret 怎样声明</summary>

`workflow_call` 是两份 YAML 的连接处。下面声明哪些普通参数和 Secrets 可以传进来。 [revgame-gameci-personal-release.yml 第 3–32 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml#L3-L32)

```yaml
on:  # 定义事件。
  workflow_call:  # 接受其它工作流调用。
    inputs:  # 普通输入放在这里。
      platform:  # 入口传来的平台简写。
        description: 来自手动入口的固定构建目标  # 给平台参数写一行用途。
        required: true  # 调用方必须给平台。
        type: string  # 平台是字符串。
      import_only:  # 是否只做导入预热。
        description: 对相同目标执行导入验证并预热缓存  # 说明这一档任务的意图。
        type: boolean  # 开关用布尔值。
        default: false  # 默认走完整出包。
      test_package:  # 是否生成测试包。
        description: 生成带 Revolution 自动化和帧时采样的测试包  # 说明测试包会带哪些能力。
        type: boolean  # 包型也是布尔开关。
        default: false  # 省略时按正式配置。
    secrets:  # 机密输入单列。
      UNITY_LICENSE:  # 接收 Unity 许可证。
        required: true  # 三个平台都要传。
      UNITY_EMAIL:  # 接收 Unity 账号邮箱。
        required: true  # 三个平台都要传。
      UNITY_PASSWORD:  # 接收 Unity 账号密码。
        required: true  # 三个平台都要传。
      REVGAME_ANDROID_KEYSTORE_B64:  # 接收 APK 签名库。
        required: false  # 通用接口允许省略，Android 出包时另做必填检查。
      REVGAME_ANDROID_STORE_PASS:  # 接收库密码。
        required: false  # Windows、WebGL 和纯导入可省略。
      REVGAME_ANDROID_KEY_ALIAS:  # 接收密钥别名。
        required: false  # 按任务类型决定是否需要。
      REVGAME_ANDROID_KEY_PASS:  # 接收别名对应的密码。
        required: false  # 完整 Android 出包在准备阶段检查它。
```

</details>

| 想做哪种包 | 测试包入口 | 正式包入口 | 解压后给玩家什么 |
| --- | --- | --- | --- |
| Android | [test-android](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml) | [personal-android](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml) | `RevGame.apk`，ARM64。测试 ID 为 `com.Tangmen.RevGameTest`，正式 ID 为 `com.Tangmen.RevGame`。 |
| Windows | [test-windows](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-windows.yml) | [personal-windows](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-windows.yml) | 整个目录，保留 `RevGame_Data/`、`UnityPlayer.dll`、`GameAssembly.dll` 及其它配套文件，再打开 `RevGame.exe`。 |
| WebGL | [test-webgl](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-webgl.yml) | [personal-webgl](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml) | `RevGame/` 下的 `index.html`、`Build/`、`StreamingAssets/`，用支持该包压缩格式的 HTTP 服务整套提供。 |

## ☁️ 第二层 YAML，工程怎么到了云端那台机器

🧭 **CI 是持续集成（Continuous Integration）**，意思是大家把改动合到一起时，让机器重复执行编译、检查等步骤。GitHub Actions 负责接收事件并派发工作。Runner 是接到任务的临时机器。**GameCI 提供自动启动 Unity 的动作和配好目标模块的镜像。真正编译游戏的是镜像中获授权的 Unity Editor。** [GitHub 持续集成](https://docs.github.com/en/actions/get-started/continuous-integration) · [GitHub 托管执行机](https://docs.github.com/en/actions/concepts/runners/github-hosted-runners) · [GameCI 镜像](https://game.ci/docs/docker/docker-images/)

下面是一次成功出包从按钮到下载区的路线。任一构建或验包步骤失败时，日志会停在相应位置，临时资源由收尾步骤处理。

```mermaid
flowchart TD
    A["在 Actions 选 main、平台和包型"] --> B["GitHub 分配 Runner，检出这次提交"]
    B --> C["Python 核对 AB，移出其它平台资源"]
    C --> D["Runner 尝试恢复 Unity 导入缓存"]
    D --> E["GameCI 启动固定镜像，容器中的 Unity 构建 Player"]
    E --> F["Runner 打开成品，核对报告、原生程序和资源"]
    F --> G["归还暂存资源，上传这个目标的完整目录"]
    G --> H["在这次运行的 Artifacts 下载"]
```

| 选择 | Runner 宿主 | 容器内的 Unity 2022.3.15f1 要用什么 |
| --- | --- | --- |
| Windows | `windows-2022`，先确认 Windows Docker 服务就绪 | Windows IL2CPP 模块、Visual C++ 工具与 Windows SDK，生成 x64 程序和 DLL。 |
| Android | `ubuntu-22.04` | Android Build Support、SDK、NDK、JDK 和 Gradle 工具链，在 Linux 上为 ARM64 手机编译、链接、组装 APK。 |
| WebGL | `ubuntu-22.04` | WebGL 模块及其 Emscripten 工具链，把程序生成浏览器可加载的 WebAssembly。 |

<details>
<summary>展开 Runner、目标和三个镜像摘要的实际配置</summary>

这些行位于 `jobs.release`。`runs-on` 选宿主机，`REVGAME_EDITOR_IMAGE` 从三个固定摘要中选容器环境。 [revgame-gameci-personal-release.yml 第 44–51 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml#L44-L51)

```yaml
if: github.repository == 'Yokino337088/RevGame' && github.ref == 'refs/heads/main' && (inputs.platform == 'windows' || inputs.platform == 'android' || inputs.platform == 'webgl')  # 只在指定主仓库的 main 上接收这三个目标。迁移时改为自己的仓库名和交付分支。
runs-on: ${{ inputs.platform == 'windows' && 'windows-2022' || 'ubuntu-22.04' }}  # Windows 目标用 Windows 2022，另外两个目标用 Ubuntu 22.04。
timeout-minutes: 320  # 为任务设最长运行时间。
env:  # 以下值供本任务的各步骤共用。
  REVGAME_TARGET: ${{ inputs.platform }}  # 保留入口用的平台简写。
  REVGAME_BUILD_TARGET: ${{ fromJSON('{"windows":"StandaloneWindows64","android":"Android","webgl":"WebGL"}')[inputs.platform] }}  # 把简写翻成 Unity 认识的构建目标。
  REVGAME_EDITOR_IMAGE: ${{ fromJSON('{"windows":"unityci/editor@sha256:b3be4bb2ac15241bf932efa0f5d00d2f93f41afadc74a4b07656985fb7113ea2","android":"unityci/editor@sha256:509ad2bbc977d029a9c8d642f1b6cc10f42e2d66e307befa73ebe359a3db58a9","webgl":"unityci/editor@sha256:ddbda695dbb05dbc7fd7bc8f88a4da19846bb0c0f8d9921f459a95df76d1d600"}')[inputs.platform] }}  # 按平台选定完整镜像摘要，精确到镜像内容。
  PYTHONIOENCODING: utf-8  # 让 Python 日志按 UTF-8 读写。
```

</details>

准备任务先检出代码，再运行项目自己的预检。下列步骤在 Runner 上执行。 [revgame-gameci-personal-release.yml 第 94–107 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml#L94-L107)

```yaml
- uses: actions/checkout@v5  # 把触发这个任务的 Git 提交检出到 Runner 工作目录。
  with:  # 给检出动作传选项。
    persist-credentials: false  # 检出完成后不把仓库凭据留给后续 Git 命令。
- uses: actions/setup-python@v6  # 准备宿主侧的 Python。
  with:  # 指定解释器选项。
    python-version: '3.11'  # 仓库脚本使用 Python 3.11。
- uses: actions/setup-node@v6  # 在宿主侧准备 Node。
  if: inputs.platform == 'webgl'  # 只在网页目标需要这一项。
  with:  # 给 Node 设置版本。
    node-version: '22'  # Node 22 用于核验网页包，包括解压 Brotli 格式的 Wasm。

- name: 核对已提交 AB 并隔离其它平台资源  # 开始核对本轮已提交的目标资源。
  id: prepare  # 标记步骤，收尾时用它判断是否需要恢复。
  run: python -B tools/UnityCI/gameci_release.py prepare --target ${{ inputs.platform }}  # 调用 Python 的 prepare，参数取自入口。
```

🔌 Runner 将工作区交给 Docker 容器使用。所以 Unity 能打开 `RevGame_Client/UnityProject/RevGame.Unity`，容器写出的 `build/` 在后面的宿主步骤也读得到。本机工作区里没推送的改动留在开发机上。`prepare` 如何查目标 AB、临时移出其它平台，见第二篇。 [GameCI Builder](https://game.ci/docs/github/builder/) · [目标资源的准备与恢复](https://github.com/Yokino337088/RevGame/wiki/%E6%80%8E%E6%A0%B7%E8%AE%A9%E4%B8%8B%E4%B8%80%E6%AC%A1%E4%BA%91%E7%AB%AF%E5%87%BA%E5%8C%85%E6%9B%B4%E5%BF%AB#reuse-ab)

Python 在临时检出里做这五行准备。工程的 `ProjectVersion.txt` 在本仓库的忽略规则中，云端由这里写出。`ENTRY` 位于工程的 `Assets/Editor/RevGame/ResourceBuild/`。 [gameci_release.py 第 68–72 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/gameci_release.py#L68-L72)

```python
version = release.PROJECT / "ProjectSettings/ProjectVersion.txt"  # 定位本轮工程的编辑器版本文件。
version.write_text("m_EditorVersion: 2022.3.15f1\nm_EditorVersionWithRevision: 2022.3.15f1 (b58023a2b463)\n",  # 写入国际版编辑器的完整版本和修订号。
                   encoding="utf-8")  # 以 UTF-8 保存上一行的内容。
shutil.copyfile(Path(__file__).with_name(ENTRY.name), ENTRY)  # 把仓库 tools/UnityCI 中的 C# 入口放进有正确程序集引用的 Editor 目录。
entry_meta.write_text(f"fileFormatVersion: 2\nguid: {ENTRY_GUID}\n", encoding="utf-8")  # 给临时脚本写固定的 Unity 资源 ID，预热和出包使用相同身份。
```

## ⚙️ Unity 怎样把这一版 C# 做成可运行的游戏

这一段启动 GameCI。`customImage` 和 `buildMethod` 分别回答「用哪套 Unity」和「打开工程后调用哪个方法」。 [revgame-gameci-personal-release.yml 第 140–162 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml#L140-L162)

```yaml
- name: ${{ inputs.import_only && '验证 Unity 导入并预热缓存' || '激活个人版并使用现有 AB 构建 Player' }}  # 根据预热、测试、正式三种用途给日志步骤命名。
  # 固定支持 Node.js 24 的 GameCI v5.0.1 发布提交，各平台各自使用实际编辑器模块。
  uses: game-ci/unity-builder@adaf7cd8f42fd48fbbf2d4f5f67ca30d87f819f1  # 执行固定提交的 GameCI Unity Builder v5.0.1。
  env:  # 向这个步骤提供 Unity 激活信息。
    UNITY_LICENSE: ${{ secrets.UNITY_LICENSE }}  # 交给 GameCI 的许可证。
    UNITY_EMAIL: ${{ secrets.UNITY_EMAIL }}  # 提供同一账号的邮箱。
    UNITY_PASSWORD: ${{ secrets.UNITY_PASSWORD }}  # 提供该账号的密码。
  with:  # 以下是 Builder 的输入。
    unityVersion: 2022.3.15f1  # 需要运行的国际版 Unity Editor。
    projectPath: RevGame_Client/UnityProject/RevGame.Unity  # 从检出的仓库根目录定位 Unity 工程。
    targetPlatform: ${{ env.REVGAME_BUILD_TARGET }}  # 使用先前映射的 Unity 平台名。
    customImage: ${{ env.REVGAME_EDITOR_IMAGE }}  # 拉取或使用该平台固定摘要的 Unity 容器镜像。
    buildMethod: ${{ inputs.import_only && 'RevGame.Editor.RevGameGameCiRelease.VerifyImport' || 'RevGame.Editor.RevGameGameCiRelease.Build' }}  # 导入预热调用 VerifyImport，整包调用项目的 Build。
    buildName: RevGame  # 统一的构建基础文件名。
    buildsPath: build  # 输出落在工作区的 build 下，供后续验包和上传。
    versioning: None  # 沿用工程版本设置，关闭 GameCI 自动版本编号。
    allowDirtyBuild: true  # 允许前面为本次检出写入的版本文件和 Editor 脚本。
    customParameters: ${{ inputs.test_package && !inputs.import_only && '-revGameCiTestPackage' || '' }}  # 只给实际测试包传入测试参数。
    androidKeystoreName: ${{ inputs.platform == 'android' && !inputs.import_only && 'revgame-gameci-release.keystore' || '' }}  # 仅 Android 完整出包需要这个临时签名库名。
    androidKeystoreBase64: ${{ inputs.platform == 'android' && !inputs.import_only && secrets.REVGAME_ANDROID_KEYSTORE_B64 || '' }}  # 把签名库文件内容传给 Android 构建。
    androidKeystorePass: ${{ inputs.platform == 'android' && !inputs.import_only && secrets.REVGAME_ANDROID_STORE_PASS || '' }}  # 把签名库密码传给 Android 构建。
    androidKeyaliasName: ${{ inputs.platform == 'android' && !inputs.import_only && secrets.REVGAME_ANDROID_KEY_ALIAS || '' }}  # 为 Android 选定库内别名。
    androidKeyaliasPass: ${{ inputs.platform == 'android' && !inputs.import_only && secrets.REVGAME_ANDROID_KEY_PASS || '' }}  # 传入该别名对应的密钥密码。
```

## 🧠 一段 C# 怎样变成三端能跑的代码？

🎮 假设你写了「棋子被打中时扣血」的 C# 脚本。**你继续写 C#，Unity 在出包期间自动生成中间的 C++。** IL2CPP 的意思是把 IL（中间语言）转成 C++。顺着这段脚本走一遍，就知道日志里的两次编译各在做什么。 [Unity 2022.3 的 IL2CPP 流程](https://docs.unity3d.com/cn/2022.3/Manual/IL2CPP.html#HowItWorks)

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

🛠️ **“首先来说研究现状。”** 在这个工程里，C# 的 `Build()` 会核对正在运行的国际版 Editor、脚本编译状态和当前平台。读取 `-revGameCiTestPackage` 就能区分包型。Android 取本轮的签名，Windows、WebGL 走各自输出。测试包启用 `REV_AUTOMATION` 和帧时统计，两种包型都走 IL2CPP。 [进入 Build 的实际检查](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiRelease.cs#L19-L72) · [请求的默认脚本后端](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiRelease.cs#L201-L218)

<details>
<summary>展开 Android 的 ARM64、SDK、APK 与签名代码</summary>

Android 入口先选手机架构和交付格式。下面是 `Build()` 内的真实设置。 [RevGameGameCiRelease.cs 第 93–101 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiRelease.cs#L93-L101)

```csharp
PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;  // 只生成 ARM64 原生库。
// 国际版 2022.3.15f1 的枚举没有 API 33 的成员名，Unity 设置保存的是 API 数值。
PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)33;  // 该项目选 API 33，国际版这里使用枚举的数值。
PlayerSettings.Android.forceInternetPermission = true;  // 为 Player 请求网络权限。
PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;  // 设置游戏的默认横屏方向。
PlayerSettings.defaultScreenWidth = 1920;  // 设定默认宽度。
PlayerSettings.defaultScreenHeight = 1080;  // 设定默认高度。
EditorUserBuildSettings.buildAppBundle = false;  // 选 APK 输出。
EditorUserBuildSettings.exportAsGoogleAndroidProject = false;  // 让 Unity 直接完成构建。
```

接着在本次构建的 `try` 代码块中设置签名并调用 Player 构建。后面的 `finally` 清除临时签名设置。 [RevGameGameCiRelease.cs 第 104–109 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiRelease.cs#L104-L109)

```csharp
PlayerSettings.Android.useCustomKeystore = true;  // 使用本次指定的签名库。
PlayerSettings.Android.keystoreName = key;  // 把已经准备好的签名库路径交给 Unity。
PlayerSettings.Android.keystorePass = ReadArgument("-androidKeystorePass");  // 读取 GameCI 传入的库密码。
PlayerSettings.Android.keyaliasName = ReadArgument("-androidKeyaliasName");  // 读取选定的别名。
PlayerSettings.Android.keyaliasPass = ReadArgument("-androidKeyaliasPass");  // 读取该别名的密钥密码。
BuildPlayer(target, output, testPackage);  // 按目标和包型继续打 Player。
```

</details>

<details>
<summary>展开 RevGame 把平台、包型和输出交给 Revolution 的 C# 方法</summary>

RevGame 的 `BuildPlayer` 处理完产品名与应用 ID 后，通过这段代码调用 Revolution 的编辑器构建入口。请求里的 `backend` 默认值是 `il2cpp`。 [RevGameGameCiRelease.cs 第 163–187 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/RevGameGameCiRelease.cs#L163-L187)

```csharp
private static void RunPlayerBuild(BuildTarget target, string output, bool testPackage)  // 接收 Unity 平台、输出路径和测试开关。
{  // 进入这次同步构建。
    if (RevAutomationActions.Execute(new RevAutomationRequest  // 调用 Revolution 已登记的编辑器动作。
    {  // 开始填写构建请求。
        id = Guid.NewGuid().ToString("N"),  // 为本次请求生成唯一编号。
        action = "build.player",  // 选择构建玩家程序的动作。
        payloadJson = JsonUtility.ToJson(new PlayerRequest  // 把平台和输出选项序列化给该动作。
        {  // 开始填写 Player 参数。
            target = target.ToString(),  // 传 Unity 的目标名。
            path = output,  // 传 GameCI 指定的实际输出位置。
            automation = testPackage,  // 测试包加入项目的自动化能力。
            frameTiming = testPackage  // 测试包同时开启帧时间统计。
        })  // 结束参数对象并生成 JSON。
    }) is not RevAutomationOperation operation)  // 要求返回可读取结果的构建操作。
    {  // 进入未拿到操作对象时的处理。
        throw new InvalidOperationException("Revolution 没有返回本轮 Player 构建结果。");  // 抛出异常，让这次 CI 任务显示失败。
    }  // 结束返回类型检查。
    using (operation)  // 在限定作用域内读取并释放构建操作。
    {  // 进入结果检查。
        if (!operation.Tick() || !operation.Success)  // 检查同步操作已经完成且成功。
        {  // 进入构建未通过的处理。
            throw new InvalidOperationException("Revolution IL2CPP Player 构建失败，请查看 Unity BuildReport。");  // 把失败交还给 GameCI，原因从 Unity 日志追。
        }  // 结束失败分支。
    }  // 结束操作作用域。
}  // 结束这个构建方法。
```

</details>

最终制作文件的是 Unity 的公开 API。场景来自项目构建设置中已启用的场景，项目在调用前已选好 IL2CPP 后端。 [RevAutomationPlayerBuild.cs 第 94–99 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationPlayerBuild.cs#L94-L99)

```csharp
BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions  // 开始实际打包，并接收 Unity 的 BuildReport。
{  // 开始填写 Unity 的构建选项。
    scenes = scenes, target = target, locationPathName = path,  // 指定场景、目标平台和本次产物路径。
    options = p.development ? BuildOptions.Development : BuildOptions.None,  // 按构建参数设置 Development 标志，本流程的两种包型都使用非开发构建。
    extraScriptingDefines = p.automation ? new[] { "REV_AUTOMATION" } : Array.Empty<string>()  // 对测试包额外加入 REV_AUTOMATION，正式包传空数组。
});  // 提交这些选项给 Unity。
```

📋 Unity 返回的 BuildReport 里有成功状态、错误数、Build ID（这一次生成的游戏身份）等信息。项目在成功并且错误数为零时，把摘要写到产物旁的 `rev-build.json`。**Git 提交号告诉同事原料是哪一版，Build ID 能与实际运行起来的那份游戏核对。** [报告的写入位置](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Editor/RevAutomation/RevAutomationPlayerBuild.cs#L104-L117)

## 📤 谁验成品，谁把包交给 GitHub

验包脚本先读 Unity 在成功构建后写出的报告。下面节选 `verify()`，随后它还会打开对应平台的实际文件。 [gameci_release.py 第 102–107 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/gameci_release.py#L102-L107)

```python
output = release.REPO / "build" / build_target  # 找到 Builder 对应该平台的输出目录。
report = json.loads((output / "rev-build.json").read_text(encoding="utf-8-sig"))  # 读取 Unity 写入的构建摘要。
if (report["result"] != "Succeeded" or report["errors"] != 0 or report["backend"] != "IL2CPP"  # 要求成功、零错误，并检查脚本后端。
        or report["target"] != build_target or report["unityVersion"] != "2022.3.15f1"  # 同一条件还要对上目标和国际版 Unity 版本。
        or report["development"] or report["automation"] != test_package or report["frameTiming"] != test_package):  # 核对 Development、自动化和帧时标志与所选包型吻合。
    raise ValueError("Unity BuildReport 与本轮 IL2CPP 包的测试能力配置不匹配。")  # 任何一项不符合本轮请求，立即停在验包步骤。
```

🔎 完整的 `verify` 还会重新核对本轮资源清单。Windows 看 `GameAssembly.dll`、决斗原生库和 `RevGame_Data/StreamingAssets/PC`。Android 打开 APK，查 `lib/arm64-v8a/` 中的原生库及 `assets/Android/` 的实际字节，再用 `aapt` 读应用身份、用 `apksigner` 验签。WebGL 检查入口实际引用的加载器、数据、框架及 Wasm，并核对网页目录中的 WebGL AB。 [三端成品校验](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/release.py#L142-L231) · [Android 身份和证书检查](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/gameci_release.py#L119-L140)

这条链的最后几行把验包、收尾和上传连起来。正常出包时，上传位于验包成功之后。 [revgame-gameci-personal-release.yml 第 182–196 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml#L182-L196)

```yaml
- name: 核验 IL2CPP、目标平台 Player 及 AB  # 开始核对最终成品。
  if: '!inputs.import_only'  # 纯导入任务跳过成品验证。
  run: python -B tools/UnityCI/gameci_release.py verify --target ${{ inputs.platform }} ${{ inputs.test_package && '--test-package' || '' }}  # 调用 verify，测试包另外传包型标志。

- name: 恢复平台资源并清除临时签名  # 准备归还其他平台资源并清理临时签名。
  if: always() && (steps.prepare.outcome == 'success' || steps.prepare.outcome == 'failure')  # 只要 prepare 实际尝试过，成功和失败路径都安排收尾。
  run: python -B tools/UnityCI/gameci_release.py restore --target ${{ inputs.platform }}  # 用同项目脚本执行 restore。

- uses: actions/upload-artifact@v6  # 调用 GitHub 的产物上传动作。
  if: '!inputs.import_only'  # 完整出包才发布可下载文件。
  with:  # 传上传选项。
    name: RevGame-gameci-${{ inputs.platform }}${{ inputs.test_package && '-test' || '' }}-il2cpp-${{ github.sha }}  # 名称含平台、可选的 test 标志和本轮 Git 提交号。
    path: build/${{ env.REVGAME_BUILD_TARGET }}/  # 上传该目标的完整目录，包含 rev-build.json。
    if-no-files-found: error  # 找不到输出文件就让任务报错。
    retention-days: 3  # 本仓库的可下载产物保留 3 天。
```

📮 Runner 上的上传动作把这个平台目录作为一份归档，用本次 Actions 任务的临时凭据传给 GitHub 的产物服务。上传成功会得到 **Artifact ID**，在这次运行的概要页就能按名字下载。Git 提交号标识源码，Build ID 标识游戏，Artifact ID 标识这次上传，交接时三者可以对上。 [GitHub 的工作流产物](https://docs.github.com/en/actions/concepts/workflows-and-actions/workflow-artifacts) · [上传动作](https://github.com/actions/upload-artifact)

<a id="run-and-download" name="run-and-download"></a>

## ▶️ 写完了，怎么手动跑、自动跑、拿到包

1. 📌 **先推一份能交付的提交。** 源代码、源资产、目标平台已更新的资源包和清单一起推送。到 Actions 选上表六个入口之一。工作流需要已经存在于默认分支，发起人要有仓库写权限。RevGame 的出包任务检查 `main`。 [GitHub 手动运行的条件](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)
2. 🖱️ **点 Run workflow → 选 main → 再点 Run workflow。** 打开新出现的运行，先记提交号，再看资源预检、Builder、验包、上传。点击控件的过程很短，真正要花时间的是展开后的那几步。
3. 📥 **点这次运行的 Summary → Artifacts → 带提交号的产物名。** 登录 GitHub 后下载 ZIP 并完整解压。Android 测试包 #15 的产物名是 `RevGame-gameci-android-test-il2cpp-2b8c2b6e5c50d6125b8ff8f1178d3ef0764cdb40`，日志记录校验了 245 项，上传 ID `15394658226`。本流程保留 3 天，要长期交付的文件及时归档。 [该次运行](https://github.com/Yokino337088/RevGame/actions/runs/46450468699) · [GitHub 下载产物](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/download-workflow-artifacts)
4. 🌐 如果这次跑的是 **WebGL 正式包**，上传后会自动接着更新试玩站。想拿文件就去 Artifacts，想确认上线就等 **发布到 GitHub Pages** 通过。 [从正式包到试玩网址的工作流和脚本](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages)

🔍 下载后，把这次 Run 的提交、解压后的 `rev-build.json` 和实际设备的 Build ID 对起来。 [拿到游戏包怎么验](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%8B%E8%BD%BD%E5%88%B0%E7%9A%84%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E9%AA%8C)

![Android 测试包的手动按钮和可点开的历史运行](media/gameci-build-guide-20261203/android-test-run.png)

*图中的 #15 是运行记录。点它进入概要页，Artifacts 在那一轮自己的页面上。Windows 和 WebGL 可以分别看这些成功记录。 [Windows 正式包](https://github.com/Yokino337088/RevGame/actions/runs/45821961606) · [WebGL 测试包](https://github.com/Yokino337088/RevGame/actions/runs/46152358842) · [WebGL 正式包](https://github.com/Yokino337088/RevGame/actions/runs/46152366991)*

🧪 **把测试包交给测游戏的同事。** Windows 测试包可以用 `-revAutomation` 启动测试桥，另加 `-revTestSession` 进入隔离会话。安卓测试台连 `com.Tangmen.RevGameTest`。WebGL 测试页通过 `?revAutomation=1` 启用页内测试接口。测试端拿到当前 Build ID 后，再按实际发现的业务入口检查游戏。 [项目测试包说明](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/tools/UnityCI/README.md) · [网页版打开与运行](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97)

<details>
<summary>RevGame 当前会自动跑什么？看实际编译检查 YAML</summary>

现有编译检查同时支持自动事件与网页按钮。这里的 `target` 是手动检查的选择项。 [revgame-gameci-personal-smoke.yml 第 3–14 行](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-smoke.yml#L3-L14)

```yaml
on:  # 声明本工作流监听的事件。
  push:  # 监听分支推送。
    branches: ['**']  # 所有匹配的分支推送可以触发编译检查。
  pull_request:  # 也监听拉取请求。
    branches: [main]  # 检查以 main 为目标的 PR。
  workflow_dispatch:  # 另给人保留手动运行入口。
    inputs:  # 为手动入口定义输入。
      target:  # 字段名称为 target。
        description: 选择普通导入验证或 Android 出包缓存预热  # 告诉操作者这两个选项的用途。
        type: choice  # 显示成单选框。
        default: editor  # 默认做普通编辑器导入检查。
        options: [editor, android-cache]  # 也可以显式选 Android 缓存预热。
```

</details>

🔁 **如果是你自己的仓库，想让可信的 `main` 每次推送也打测试包**，可将**测试包入口**的 `on` 替换成下面的教学示例，其余 `jobs` 仍调用共用出包任务，并把共用任务的仓库名改成自己的。RevGame 当前让普通推送和面向 `main` 的 PR 触发编译检查，六个游戏出包入口按需手动启动。外部 fork 的 PR 会先做来源检查，维护者可把已审查的内容放进仓库内分支再送检。 [GitHub 工作流触发事件](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows)

```yaml
on:                  # 在自己的测试包入口声明两种触发方式。
  workflow_dispatch: # 保留网页上的手动按钮。
  push:              # 收到分支推送时也启动这条工作流。
    branches: [main] # 只监听可信的交付分支 main。
```

<a id="build-troubleshooting" name="build-troubleshooting"></a>

## 📦 Android 完整离线压缩怎么选

**想让玩家一次安装就拥有全部资源**，打开 [Android 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml)、[Android 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml) 或 [全平台总出包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-bundle-release.yml)，在 Run workflow 中勾选 `offline_android`。默认关闭，普通包继续使用入库的原始 AB。总出包只把这个选项交给 Android 测试包和正式包，Windows、WebGL、导入预热和推送后的三端资源补包不启用。

### 体积究竟少了多少

2026 年 12 月 16 日，用资源版本 `b324abdba81316dc35968afe52df2a4c38132fbe23ca56c7771cf744546e3cb4` 的 Android 产物做交付副本。下表按实际文件字节计数，1 MB 等于 1,000,000 字节，不含 Unity 的 .meta。

| 项目 | 仓库原件 | 离线交付副本 |
| --- | ---: | ---: |
| Android 业务包数 | 125 | 125 |
| 业务包总字节数 | 122,374,258 | 92,237,757 |
| 含主包和清单的完整目录 | 122,594,398 | 92,474,099 |
| 无尽场地 endless_arena | 26,029,583 | 17,071,228 |
| 战斗图集 atlas_uibattle | 8,094,194 | 5,703,979 |
| 回忆录 ui_yaya_memories | 7,073,358 | 4,794,479 |

保留了原始资源质量，66 个业务包换成 LZMA 容器，其余 59 个维持原文件。Unity 编辑器实际完成 66 份 LZMA → LZ4 → 未压缩内容的 CRC 复核。两个目录各 253 个文件，变化的是 66 个业务包和 BuildManifest.json。业务 AB 节省 30,136,501 字节，算上额外校验记录后目录净省 30,120,299 字节。

**92.47 MB 仅是资源目录。** [历史正式包 #8](https://github.com/Yokino337088/RevGame/releases/tag/revgame-bundle-49096844384) 的 APK 为 156,184,421 字节，其中 Android 资源目录以外约 36 MB。如果这部分规模接近，完整 APK 仍可能约 128 MB。此处未生成新 APK。100 MB 设为告警线，80 MB 仍是目标。最终读 Actions 验包步骤的签名 APK 字节数，不以估计值作验收。

### 为什么旧流水线还能验

```mermaid
flowchart TD
    A[先核对目标平台入库清单和 SHA-256] --> B{Android 出包并显式勾选}
    B -->|否| C[保留原始目录]
    B -->|是| D[生成独立副本并核对解码字节]
    D -->|候选不可用且原件复验通过| C
    D -->|通过| E[暂存原件并切换交付副本]
    C --> F[GameCI 构建及签名]
    E --> F
    F --> G[验实际文件集合与摘要、ABI、产品身份和签名]
    G --> H[恢复原件并清除临时密钥]
```

[准备和恢复脚本](https://github.com/Yokino337088/RevGame/blob/4fa45545/tools/UnityCI/offline_delivery.py) 在同一 Actions 临时检出中工作。源包校验失败时必须停止。可选候选生成失败时重新核对原件，确认无误才允许走普通包，日志会给出警告。选择压缩副本后，构建前的原件摘要和交付摘要分别留存。验收时再读两套文件，逐个核对展开的节点、内容和依赖，最后检查 APK 里的实际字节。验包失败不放行。无论构建成败，都由工作流的恢复步骤处理隔离目录。需要回退时下次手动运行取消勾选即可。

### 玩家第一次打开会发生什么

[首屏入口](https://github.com/Yokino337088/RevGame/blob/4fa45545/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.Scenes.cs) 先显示加载面板。工具沿 ui_loading 的依赖保留加载图集、字库、材质与共用着色器。玩家看到准备进度时，客户端从 APK 逐个提取资源，在本地转换为 LZ4 缓存。这个流程不需要 CDN，不降低图片分辨率，不重新编码音乐，也不要求进入玩法后再下载。

安装包更小意味着多一份运行缓存。首次打开需要额外时间和可写磁盘空间，第二次会读盘核对已有缓存。缓存失败时仍可读取 APK 内的原生包，可能增加加载开销。这个开关只针对资源交付，联网对战本身仍需要网络。

### 真机交付时怎么复核

1. 先看本次运行的提交号、开关、封装日志与签名 APK 大小。若出现候选回退警告，按普通包记录。
2. 在专用测试设备上断网冷启动，进入大厅、远征、无尽和回忆录，确认资源没有缺失。开发版打开 GM 执行 `资源/离线首包状态`，记录 total、created、reused、active。整套缓存接管时应是 ready 且 active 等于 total。
3. 重启后核对 reused，再检查首次准备中断、磁盘不足和版本更新。只处理测试用缓存，不清玩家进度。记录冷启动、二次启动及磁盘占用，两者的收益和成本都要报告。

[Revolution 原生离线包制作和复核命令](https://github.com/Yokino337088/Revolution/wiki/资源加载系统使用说明#-android-全资源离线压缩)

## 🧯 红在哪一步，就从哪一步查

| 最先出问题的地方 | 下一步看什么 |
| --- | --- |
| 没有按钮，或任务显示 Skipped | 查默认分支上有没有入口 YAML、Actions 是否启用、账号权限、`github.repository` 和 `github.ref` 条件。 |
| 提示缺少 Secret，或 Unity 登录返回 401 | 先核对七个名字中本轮需要的那几项，再核对许可、邮箱、密码是否匹配。RevGame 曾先缺邮箱和密码，补齐后又碰到登录失败，改正账号配置才跑通。 [缺项](https://github.com/Yokino337088/RevGame/actions/runs/45813527617) · [登录失败](https://github.com/Yokino337088/RevGame/actions/runs/45813689030) · [导入通过](https://github.com/Yokino337088/RevGame/actions/runs/45815582082) |
| Windows 提示 `docker_engine` 不可用 | 展开等待 Docker 的步骤。共用流程会检查服务状态并等 Windows 容器服务端响应，最长 90 秒。 [原故障](https://github.com/Yokino337088/RevGame/actions/runs/45821533787) · [处理代码](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.github/workflows/revgame-gameci-personal-release.yml#L74-L92) |
| Unity 报 `CSxxxx` 或原生链接失败 | 从最早的文件、行号、工具名往下查。Editor 入口要在能引用 Revolution.Editor 的程序集里，原生阶段则核对模块、SDK 和实际路径。 [历史编译故障](https://github.com/Yokino337088/RevGame/actions/runs/45817428539) · [本地路径和工具链案例](https://github.com/Yokino337088/RevGame/wiki/%E5%AE%89%E5%8D%9364%E4%BD%8D%E5%8C%85%E4%B8%BA%E4%BB%80%E4%B9%88%E5%8D%A1%E5%9C%A8%E6%9C%80%E5%90%8E%E4%B8%A4%E6%AD%A5) |
| 资源摘要不符、验包失败、下载区为空 | 查所选提交的目标 AB 和清单，再看 Python 校验和 upload 步骤。下载区的保留期限、运行选择的包型也要对上。 [项目交付约定](https://github.com/Yokino337088/RevGame/blob/b8b07d2a6b940e4d19bed047a63ff61d4567abe4/.codex/skills/revgame-development/references/gameci-build-delivery.md) |

✅ **“通过实践而发现真理”**。交付给同事时，发同一轮的**平台、包型、提交号、Build ID 和产物链接**。下一次再点按钮嫌它慢，就沿时间最长的步骤继续查。 [第二篇 · 怎样让下一次云端出包更快](https://github.com/Yokino337088/RevGame/wiki/%E6%80%8E%E6%A0%B7%E8%AE%A9%E4%B8%8B%E4%B8%80%E6%AC%A1%E4%BA%91%E7%AB%AF%E5%87%BA%E5%8C%85%E6%9B%B4%E5%BF%AB) · [构建总论](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA%E6%80%BB%E8%AE%BA) · [云端自动出包目录](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85)
