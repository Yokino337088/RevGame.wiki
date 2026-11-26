☁️ **可以把出包交给 GitHub。** 开发者把代码和资源推到仓库，GitHub 在一台临时机器上下载这一版工程，启动固定版本的 Unity，打完后把包放到本次运行的下载区。2026 年 11 月 26 日，RevGame 用 Unity 个人版在约 15 分钟内跑通了 Windows 正式包。准备好要交付的版本后，按下面的顺序核对资源、配置授权、手动出包。 [Windows 成功记录](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

## 📂 为什么本地能打开 Unity，出包还会卡住

🧩 本地打包要让好几套工具接力。Unity 负责导入资源和编译脚本。Android 的 JDK 提供 Java 工具，SDK 提供安卓系统接口和验包工具，NDK 负责原生代码编译，Gradle 最后把代码和资源装进 APK（安卓安装包）。Windows 使用 Visual Studio 的 C++ 工具来完成 IL2CPP（把 Unity 的 C# 游戏代码转换成可编译的 C++）。一台机器上这些工具各自装对了，组合起来仍可能报错。

| 本机常见卡点 | RevGame 遇到的情况 | 云端怎样收住差异 |
| --- | --- | --- |
| 工程、Unity 或工具路径里有中文 | 工程绝对路径含中文时，Unity 的 Android 构建检查直接退出。另一次 Unity 安装路径含中文，NDK 链接器找不到文件。光把 APK 输出到英文目录，前面的工具仍会走原路径。 | 托管机器用 GitHub 的工作区和镜像里的工具目录，开发者个人文件夹的路径不会带进去。 |
| 工具各自升级，版本组合失配 | 本地一次构建中，SDK 35 的 `android.jar` 在项目所用的 D8（把 Java 代码转换成 Android 可运行格式的工具）阶段失败。那次测试用 SDK 33 跑通。 | 工作流固定 Unity 版本、镜像及其平台模块，出错时能追到实际运行的版本。 |
| 上一次的文件混进这次包 | `StreamingAssets`（随游戏原样发出的文件夹）里可能同时留有 PC、Android、WebGL 资源。切换构建目标时，Unity 会把留在其中的文件一并打进包。 | 每个目标独立检出，先移开其他平台资源，直接使用同一次提交已经生成的目标 AB（贴图、音效等游戏资源包），最后从成品里反查。 |

🔎 中文路径和 SDK 35 的问题来自本项目的具体工具组合。遇到自己的项目构建失败，先看日志指向工程路径、原生库还是 Gradle。 [本地 Android 踩坑实录](https://github.com/Yokino337088/RevGame/wiki/%E5%B7%A5%E7%A8%8B%E8%B7%AF%E5%BE%84%E6%9C%89%E4%B8%AD%E6%96%87%EF%BC%8C%E5%AE%89%E5%8D%93%E5%8C%85%E6%80%8E%E4%B9%88%E5%B0%B1%E6%89%93%E4%B8%8D%E5%87%BA%E6%9D%A5)

## 📋 选好要交付的代码和资源

1. 🎮 确认这次要给玩家什么版本。日常提交可以包含开发中的内容。提交和 PR 照常跑 RevGame 规范检查，Unity 云端导入和出包使用手动入口。 [规范检查实测](https://github.com/Yokino337088/RevGame/actions/runs/45840941383)
2. 📂 核对目标平台的 AB 已经和对应代码、配置一起提交。Windows 用 `StreamingAssets/PC`，Android 用 `StreamingAssets/Android`。如果这一版更新了字库、剧情、界面或其他进包资源，先在项目中重新生成受影响的目标 AB，连同清单提交。 [RevGame 项目规范](https://github.com/Yokino337088/RevGame/blob/main/AGENTS.md)
3. 🔎 只有在本次需要交付包时，才按目标触发出包。任务先逐个对照 `BuildManifest.json` 和 SHA-256（按文件内容计算的指纹），记录本轮读到的文件。构建完成后再核对成品中的字节与这份记录一致。这项检查验证资源完整传入包中。对应玩法和文案是否完整，在生成 AB 和准备交付版本时验收。 [预检与验包脚本](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/gameci_release.py)

## 🖱️ 第一次配置，先把授权和导入跑绿

1. 🔐 用国际版 Unity Hub 登录准备给 GameCI 使用的 Unity 账号。在 **Preferences → Licenses → Add** 激活 Personal 许可证，找到生成的 `.ulf` 文件。Windows 常见位置为 `C:\ProgramData\Unity\Unity_lic.ulf`。GameCI 是本项目用来自动启动 Unity 和管理构建步骤的工具。 [GameCI 个人版授权说明](https://game.ci/docs/github/activation/#personal-license)
2. 🧰 到 RevGame 的 **Settings → Secrets and variables → Actions**，在 **Repository secrets** 下点 **New repository secret**，为下表每个名字各建一项。Secret（由 GitHub 保管的机密配置）只在受信任的工作流中使用。 [RevGame 配置入口](https://github.com/Yokino337088/RevGame/settings/secrets/actions) · [GitHub Secrets 说明](https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-secrets)

| Name | Secret 填什么 |
| --- | --- |
| `UNITY_LICENSE` | 在 Unity Hub 激活后生成的 `.ulf` 文件全文。 |
| `UNITY_EMAIL` | 激活该个人版许可的 Unity 账号邮箱。 |
| `UNITY_PASSWORD` | 同一个 Unity 账号的当前密码。 |

3. ▶️ 打开 **Actions → RevGame GameCI 个人版导入验证 → Run workflow**，选 `main`，再点绿色按钮提交。GitHub 会从这个分支取工程，在 Ubuntu 托管 runner（GitHub 为本轮任务提供的临时机器）里运行国际版 `2022.3.15f1`。 [导入验证工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml)
4. ✅ 等到「核对 Unity 导入证据」变绿。它会核对编辑器版本、游戏启动逻辑的类型能否加载，以及 Unity 能否从自己的资源索引找到启动场景。到这里已经证实授权、C# 编译和启动场景导入，接下来再打玩家能运行的包。 [实测通过的运行](https://github.com/Yokino337088/RevGame/actions/runs/45815582082) · [导入检查代码](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/RevGameGameCiImportProbe.cs)

## 📦 选 Windows 或 Android，开始出包

1. 🖥️ **要 Windows 包就选 Windows 入口。** 在 **Actions → RevGame GameCI Windows 手动出包 → Run workflow** 选择 `main`。Windows 只需要前面的三项 Unity Secrets。 [Windows 手动出包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-windows.yml)
2. 📱 **打正式 Android 前配好签名。** 如果已有发布包，从发布负责人处取原签名文件和密码，在同一个 GitHub Secrets 页面再建下表四项。签名用于 Android 核对安装包的发布身份。持续分发 APK 时，应沿用既有应用 ID 和正式发布密钥，并按 Android 的版本规则递增版本。仅供测试的 Android Debug 签名应留在测试环节。 [配置入口](https://github.com/Yokino337088/RevGame/settings/secrets/actions) · [Android 应用签名说明](https://developer.android.com/studio/publish/app-signing)

| Name | Secret 填什么 |
| --- | --- |
| `REVGAME_ANDROID_KEYSTORE_B64` | 原发布 `.keystore` 或 `.jks` 文件的单行 Base64。Base64 把文件字节变成能粘贴的文本。 |
| `REVGAME_ANDROID_STORE_PASS` | 打开发布密钥库的密码。 |
| `REVGAME_ANDROID_KEY_ALIAS` | 选中库内那把发布密钥的名字。一个库可能有多个别名，可用 `keytool -list -v -keystore 文件路径` 查看并对照证书指纹。 |
| `REVGAME_ANDROID_KEY_PASS` | 使用选中发布密钥时所需的密码，可能和密钥库密码相同。 |

🪟 在 PowerShell 里把示例路径换成自己的原发布文件。这条命令把整段 Base64 送到剪贴板，直接粘贴到对应 Secret。发布密钥和密码应保存在 GitHub Secrets 与私有备份中。

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes('D:\Signing\RevGame-release.keystore')) | Set-Clipboard
```

3. ▶️ **要 APK 就选 Android 入口。** 在 **Actions → RevGame GameCI Android 手动出包 → Run workflow** 选择 `main`。它生成 ARM64（常见的 64 位 Android 手机架构）IL2CPP APK。两个平台有各自独立的任务、runner、并发组和下载区，可按需要只运行其中一个。只有一个可用 Unity 许可席位时，先等使用该席位的任务结束。 [Android 手动出包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml)
4. 📥 成功后，点进这一次运行，在 **Summary → Artifacts** 下载产物。Windows 解压整个目录后双击 `RevGame.exe`。Android 取 `RevGame.apk`，按项目的设备验收流程安装。当前流程设置产物保留 3 天，需要长期保留就及时下载。 [成功运行的 Artifacts](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

## 🔎 任务变红时，从第一条失败往下查

| 第一个失败的位置 | 先查什么 |
| --- | --- |
| 「检查 GameCI 个人版凭据」 | 看缺的 Secret 名称。第一次运行只拿到许可证，邮箱和密码为空，所以连 checkout（检出仓库文件）都没开始。日志里 `***` 表示对应值被 GitHub 遮盖。 [第 1 次运行](https://github.com/Yokino337088/RevGame/actions/runs/45813527617) |
| Unity 激活返回 `401` | 流程拿到了凭据，但 Unity 拒绝了这次登录。核对邮箱、当前密码和许可证是不是同一账号，再触发一次。更新密码后，下一次导入通过。 [登录失败的运行](https://github.com/Yokino337088/RevGame/actions/runs/45813689030) · [通过的运行](https://github.com/Yokino337088/RevGame/actions/runs/45815582082) |
| Unity 输出 `error CS...` | 沿第一条编译错误查文件、行号和程序集。这次出包脚本放在无法引用 Revolution Editor 的程序集，另有 API 33 枚举名在所用版本中不存在。把入口放进有引用的程序集并使用 API 数值后，编译通过。 [Windows 首轮编译](https://github.com/Yokino337088/RevGame/actions/runs/45817428539) · [编译修复](https://github.com/Yokino337088/RevGame/commit/08a9f1b770f2c801d20780c32fcbcabdabca6731) |
| 资源重建提示「字库输入变更」 | 新剧情改了 `StoryBook.asset`，提交里的旧字库清单还对应旧内容。用 `python tools/font-subset.py --check` 复查，再按项目固定的工具版本重建。需要重新生成资源时，先校验项目字库，再提交新的目标 AB 和清单。 [资源构建日志](https://github.com/Yokino337088/RevGame/actions/runs/45819150524) · [修正字库和清单](https://github.com/Yokino337088/RevGame/commit/18dce4fa62e30d153087b1ab5c87ecfa583d8db0) |
| Windows 报找不到 `docker_engine` | Docker（用来启动固定 Unity 环境的工具）在该台 runner 上还没就绪。流程现在会检查已停止的服务、尝试启动并等待服务端响应，再交给 GameCI。 [对应失败](https://github.com/Yokino337088/RevGame/actions/runs/45821533787) · [GitHub runner 记录](https://github.com/actions/runner-images/issues/13729) |
| 构建页出现 `Library folder does not exist` | 本轮从空导入缓存开始，Unity 会从提交的资源重新导入。看看后面的编译、验包和上传是否成功。 [Unity 导入缓存说明](https://docs.unity3d.com/2022.3/Documentation/Manual/AssetDatabaseCustomizingWorkflow.html) |
| 构建页出现 Node.js 20 弃用告警 | 这是 GitHub 执行出包 Action 时使用的运行时。GameCI 出包和导入验证的相关依赖已升级到支持 Node.js 24 的版本，Windows 重跑的告警已消失。 [升级后 Windows 运行](https://github.com/Yokino337088/RevGame/actions/runs/45828281177) |
| 预检提示 AB 文件缺失或摘要不符 | 核对目标平台，以及资源包和清单是不是从同一次生成中一起提交。修正对应版本的资源后，再从目标入口手动触发。 |
| 出包完成，验包或上传失败 | 先看失败的是资源清单、原生库、签名还是上传。本轮能给人下载的包以 **Artifacts** 实际出现为准。 |

## ⚙️ 给维护者看，GitHub 为什么能接手

- 📄 **工作流跟源代码一起版本管理。** 在 `.github/workflows/` 中，Windows、Android 和导入验证各自使用 `workflow_dispatch`（手动运行）。两个出包入口传入固定目标，共用一份构建步骤。普通推送和 PR 仍由 RevGame 规范检查监听。在任务摘要里核对本轮实际检出的提交号。 [共用出包 YAML](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-gameci-personal-release.yml) · [规范检查 YAML](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-policy.yml)
- 🧱 **环境由任务准备。** RevGame 固定 GameCI action 版本和 Unity 镜像摘要（用来确认镜像内容的指纹）。Windows 用 `windows-2022`，Android 用 `ubuntu-22.04`。国际版的编辑器版本写入本轮临时检出的版本文件。机器从已经推送的提交读取脚本、场景和资源，本机编辑器可以关着。 [工程准备与验包脚本](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/gameci_release.py)
- 🔍 **验包走实际文件。** Unity 使用预检确认过的目标 AB，构建正式 Player（玩家运行的程序）。验包读取 Unity 的 BuildReport（构建结果报告），把包内资源和启动 Unity 前记录的 SHA-256 逐一比对，并核对原生库。Android 同时检查应用 ID、桌面名称与 APK 签名。 [Unity 出包入口](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/RevGameGameCiRelease.cs) · [项目构建说明](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)

🧰 其他 Unity 仓库要接这类流程时，在默认分支提交自己的工作流文件，填入实际的 Unity 工程目录、编辑器版本、目标平台和构建方法。仓库的 **Settings → Actions → General** 要允许所用的 Actions。先配 Unity Secrets 跑导入，再接项目自己的打包、验包和上传步骤。 [GitHub 工作流语法](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax)

💡 **固定环境能减少本地差异，也能让失败更容易复现。** Unity 授权、项目编译、资源和签名仍需各自通过，镜像和依赖下载也可能受网络影响。RevGame 这次使用标准 GitHub 托管 runner。按 GitHub 的规则，公开仓库使用这类 runner 的计算用量免费。私有仓库用量、较大型 runner 和存储有各自的计费规则。 [GitHub Actions 计费说明](https://docs.github.com/en/billing/concepts/product-billing/github-actions)

## ⏱️ 已经有 AB，为什么还会在这里等

🧩 预生成 AB 省下的是再次制作资源包的时间。GitHub 新机器第一次打开项目时，Unity 还要为 Player 导入工程里的源图集、纹理、脚本及内置场景。日志出现 `Start importing`、`Processing Atlas` 和 `Packing completed`，就是 Unity 在做资源导入。Android 这次慢在这个阶段。截图中 `TownMarketAtlas` 单是生成纹理和渲染数据就用了约 39.3 秒。 这轮完成后的 Unity 日志记录首次工程导入用了 35 分 31 秒。52 次图集纹理与渲染数据生成的记录耗时合计约 21 分 35 秒。之后 ARM64 IL2CPP 原生阶段用了 7 分 17 秒，Gradle 组装用了约 1 分 08 秒。 [Android 冷构建记录](https://github.com/Yokino337088/RevGame/actions/runs/45841049182) · [Unity 资源导入缓存](https://docs.unity3d.com/2022.3/Documentation/Manual/AssetDatabaseCustomizingWorkflow.html)

🔍 同一段日志的 `Source Texture ... is using compressed format` 是图集源图片已经压缩过的提示。图集处理的耗时看 `took ... sec`，出包成败继续看 Unity BuildReport 和包内校验结果。

⚡ 后续手动出包按平台保存资源导入缓存。Windows 与 Android 的缓存各用各的。缓存只保存 Unity 的导入产物和索引，签名、Gradle 工作区和成品留在本次任务的机器上。第一次成功出包会建立缓存，后续使用相同工具链和项目设置时，Unity 可复用已导入的资源。缓存失效时会重新导入，再按原有门禁验包。 [缓存配置](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-gameci-personal-release.yml)

## 🚀 提前填好 Android 的导入缓存

🧪 在 **RevGame GameCI 个人版导入验证** 手动选择 `android-cache`，就能提前准备 Android 出包用的缓存。它采用正式 Android 任务的同一镜像、版本、目标平台和工程输入，只核对脚本编译与启动场景导入。这一步只需 Unity 授权。 [手动导入入口](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml)

⏱️ **实测同一提交从 38 分 57 秒缩到 5 分 19 秒。** 两次都在 GitHub 标准 Ubuntu runner 上导入 `47d3b06e`。首次写入约 176 MB 的缓存，第二次日志确认精确命中。Unity 首次刷新从约 34 分 46 秒缩到 42 秒，图集纹理与渲染数据生成从 52 次降到 0 次。上述时间是导入验证，同样导入的耗时节省可用于分析后续出包，完整 APK 仍需经过编译、Gradle、签名和验包。 [首次导入](https://github.com/Yokino337088/RevGame/actions/runs/45850603409) · [命中缓存](https://github.com/Yokino337088/RevGame/actions/runs/45856926165)

🧩 缓存按系统、架构、目标平台、镜像、依赖和项目设置隔离。普通资源或 CI 入口代码修改后，任务还能从兼容缓存起跑，由 Unity 更新改动项。构建流程的文字或步骤调整本身也可以继续使用相同导入数据。

## 🧰 给自动化和性能压测准备测试包

🎮 按需手动选择 **RevGame GameCI Windows 测试包** 或 **RevGame GameCI Android 测试包**。产品名为「围棋大作战test」，应用 ID 为 `com.Tangmen.RevGameTest`。测试包沿用 IL2CPP，按平台读取已提交资源。测试包开启 Revolution 自动化和帧时采样，验包会核对 BuildReport 的实际能力标志和成品名称。 [Windows 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-windows.yml) · [Android 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml)

🔌 Windows 用 `-revAutomation` 显式启动测试桥，Android 用 Revolution.Android 选中测试应用并通过 ADB 启动。连接后用 `rev_discover` 确认实际注册的测试与采样接口。 [项目构建说明](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)

## ✅ 这次实测到哪一步

- 🖥️ **Windows 已从云端构建、验包并上传。** 提交 `1a62d96b` 用时约 15 分钟，验包核对了 IL2CPP、决斗原生库和 241 个 PC AB 清单文件。这里验的是出包流程和包内容，游戏运行表现要用单独的玩法验收确认。 [成功的 Windows 运行](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)
- 🔄 **普通推送已验证。** 改完触发规则后，提交 `ec4b721e` 自动完成了 RevGame 规范、远征与围棋规则、原生决斗预测三组检查。Windows、Android 和导入验证的入口等待手动触发。两端已提交的 AB 各通过 241 个清单文件的校验。 [规范检查记录](https://github.com/Yokino337088/RevGame/actions/runs/45840941383)
- 📱 **Android 已切换到手动入口。** 旧流程从进入 GameCI 步骤到 AB 发布完成用了约 54 分钟，包含镜像启动、Unity 导入与资源重建。日志记录发布了 119 个 AB，随后进入 Android Gradle 工程生成和 IL2CPP。约第 59 分钟，随着出包规则切换，我们主动取消了旧任务。新入口直接使用已提交 AB，并在上传前核对「围棋大作战」及 `com.Tangmen.RevGame`。 [旧 Android 运行](https://github.com/Yokino337088/RevGame/actions/runs/45831242004) · [本次 Android 运行](https://github.com/Yokino337088/RevGame/actions/runs/45841049182)

- 📱 **新 Android 入口实际出包通过。** 手动运行 `ec4b721e` 直接使用检出里的 Android AB，验过 241 个清单文件、ARM64 IL2CPP 原生库和 APK 签名。成品显示「围棋大作战」，应用 ID 为 `com.Tangmen.RevGame`，证书与此前的测试 APK 一致。记录中的冷构建还未启用后续新增的导入缓存，本次用时可作为之后观察缓存命中的基线。 [成功的 Android 运行](https://github.com/Yokino337088/RevGame/actions/runs/45841049182)

[返回《云端自动出包》](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85) · [返回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
