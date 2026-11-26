☁️ **可以把出包交给 GitHub。** 开发者把代码和资源推到仓库，GitHub 在一台临时机器上下载这一版工程，启动固定版本的 Unity，打完后把包放到本次运行的下载区。2026 年 11 月 26 日，RevGame 用 Unity 个人版在约 15 分钟内跑通了 Windows 正式包。第一次使用，从下面的授权和导入开始。 [Windows 成功记录](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

## 📂 为什么本地能打开 Unity，出包还会卡住

🧩 本地打包要让好几套工具接力。Unity 负责导入资源和编译脚本。Android 的 JDK 提供 Java 工具，SDK 提供安卓系统接口和验包工具，NDK 负责原生代码编译，Gradle 最后把代码和资源装进 APK（安卓安装包）。Windows 使用 Visual Studio 的 C++ 工具来完成 IL2CPP（把 Unity 的 C# 游戏代码转换成可编译的 C++）。一台机器上这些工具各自装对了，组合起来仍可能报错。

| 本机常见卡点 | RevGame 遇到的情况 | 云端怎样收住差异 |
| --- | --- | --- |
| 工程、Unity 或工具路径里有中文 | 工程绝对路径含中文时，Unity 的 Android 构建检查直接退出。另一次 Unity 安装路径含中文，NDK 链接器找不到文件。光把 APK 输出到英文目录，前面的工具仍会走原路径。 | 托管机器用 GitHub 的工作区和镜像里的工具目录，开发者个人文件夹的路径不会带进去。 |
| 工具各自升级，版本组合失配 | 本地一次构建中，SDK 35 的 `android.jar` 在项目所用的 D8（把 Java 代码转换成 Android 可运行格式的工具）阶段失败。那次测试用 SDK 33 跑通。 | 工作流固定 Unity 版本、镜像及其平台模块，出错时能追到实际运行的版本。 |
| 上一次的文件混进这次包 | `StreamingAssets`（随游戏原样发出的文件夹）里可能同时留有 PC、Android、WebGL 资源。切换构建目标时，Unity 会把留在其中的文件一并打进包。 | 每个目标独立检出，先移开其他平台资源，再重建本目标的 AB（贴图、音效等游戏资源包），最后从成品里反查。 |

🔎 中文路径和 SDK 35 的问题来自本项目的具体工具组合。遇到自己的项目构建失败，先看日志指向工程路径、原生库还是 Gradle。 [本地 Android 踩坑实录](https://github.com/Yokino337088/RevGame/wiki/%E5%B7%A5%E7%A8%8B%E8%B7%AF%E5%BE%84%E6%9C%89%E4%B8%AD%E6%96%87%EF%BC%8C%E5%AE%89%E5%8D%93%E5%8C%85%E6%80%8E%E4%B9%88%E5%B0%B1%E6%89%93%E4%B8%8D%E5%87%BA%E6%9D%A5)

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

1. 🖥️ **先打 Windows。** 打开 **Actions → RevGame GameCI 个人版 IL2CPP 出包 → Run workflow**，选 `main` 和 `windows`。Windows 只需要前面的三项 Unity Secrets。 [GameCI 出包工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-release.yml)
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

3. ▶️ 回到出包工作流，选 `android` 只构建 Android，选 `both` 依次构建两个平台。Android 构建目标是 ARM64（当前常见的 64 位 Android 手机架构）IL2CPP APK。两个平台顺序跑，可以避免这次任务并发使用同一个 Unity 许可。 [出包工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-release.yml)
4. 📥 成功后，点进这一次运行，在 **Summary → Artifacts** 下载产物。Windows 解压整个目录后双击 `RevGame.exe`。Android 取 `RevGame.apk`，按项目的设备验收流程安装。当前流程设置产物保留 3 天，需要长期保留就及时下载。 [成功运行的 Artifacts](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

## 🔎 任务变红时，从第一条失败往下查

| 第一个失败的位置 | 先查什么 |
| --- | --- |
| 「检查 GameCI 个人版凭据」 | 看缺的 Secret 名称。第一次运行只拿到许可证，邮箱和密码为空，所以连 checkout（检出仓库文件）都没开始。日志里 `***` 表示对应值被 GitHub 遮盖。 [第 1 次运行](https://github.com/Yokino337088/RevGame/actions/runs/45813527617) |
| Unity 激活返回 `401` | 流程拿到了凭据，但 Unity 拒绝了这次登录。核对邮箱、当前密码和许可证是不是同一账号，再触发一次。更新密码后，下一次导入通过。 [登录失败的运行](https://github.com/Yokino337088/RevGame/actions/runs/45813689030) · [通过的运行](https://github.com/Yokino337088/RevGame/actions/runs/45815582082) |
| Unity 输出 `error CS...` | 沿第一条编译错误查文件、行号和程序集。这次出包脚本放在无法引用 Revolution Editor 的程序集，另有 API 33 枚举名在所用版本中不存在。把入口放进有引用的程序集并使用 API 数值后，编译通过。 [Windows 首轮编译](https://github.com/Yokino337088/RevGame/actions/runs/45817428539) · [编译修复](https://github.com/Yokino337088/RevGame/commit/08a9f1b770f2c801d20780c32fcbcabdabca6731) |
| 资源重建提示「字库输入变更」 | 新剧情改了 `StoryBook.asset`，提交里的旧字库清单还对应旧内容。用 `python tools/font-subset.py --check` 复查，再按项目固定的工具版本重建。出包继续检查，能在发布前拦下缺字。 [资源构建日志](https://github.com/Yokino337088/RevGame/actions/runs/45819150524) · [修正字库和清单](https://github.com/Yokino337088/RevGame/commit/18dce4fa62e30d153087b1ab5c87ecfa583d8db0) |
| Windows 报找不到 `docker_engine` | Docker（用来启动固定 Unity 环境的工具）在该台 runner 上还没就绪。流程现在会检查已停止的服务、尝试启动并等待服务端响应，再交给 GameCI。 [对应失败](https://github.com/Yokino337088/RevGame/actions/runs/45821533787) · [GitHub runner 记录](https://github.com/actions/runner-images/issues/13729) |
| 出包完成，验包或上传失败 | 先看失败的是资源清单、原生库、签名还是上传。本轮能给人下载的包以 **Artifacts** 实际出现为准。 |

## ⚙️ 给维护者看，GitHub 为什么能接手

- 📄 **工作流跟源代码一起版本管理。** 这两份 YAML（描述任务顺序和参数的配置文件）放在 `.github/workflows/`。导入保留手动入口并对相关提交触发，出包可手动选平台。当前出包工作流在 `main` 上只有相关工作流或构建入口变化才自动触发 Windows。日常想打最新版本，先让目标改动进入 `main` 再手动运行，并在运行摘要里核对提交号。 [导入 YAML](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-gameci-personal-smoke.yml) · [出包 YAML](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-gameci-personal-release.yml)
- 🧱 **环境由任务准备。** RevGame 固定 GameCI action 版本和 Unity 镜像摘要（用来确认镜像内容的指纹）。Windows 用 `windows-2022`，Android 用 `ubuntu-22.04`。国际版的编辑器版本写入本轮临时检出的版本文件。机器从已经推送的提交读取脚本、场景和资源，本机编辑器可以关着。 [工程准备与验包脚本](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/gameci_release.py)
- 🔍 **验包走实际文件。** 出包入口先让 Revolution 生成目标平台 AB，再构建正式 Player（玩家运行的程序）。验包读取 Unity 的 BuildReport（构建结果报告），检查包内资源是否与本轮清单一致，并核对原生库。Android 任务还会检查 APK 签名。 [Unity 出包入口](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/RevGameGameCiRelease.cs) · [项目构建说明](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)

🧰 其他 Unity 仓库要接这类流程时，在默认分支提交自己的工作流文件，填入实际的 Unity 工程目录、编辑器版本、目标平台和构建方法。仓库的 **Settings → Actions → General** 要允许所用的 Actions。先配 Unity Secrets 跑导入，再接项目自己的打包、验包和上传步骤。 [GitHub 工作流语法](https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax)

💡 **固定环境能减少本地差异，也能让失败更容易复现。** Unity 授权、项目编译、资源和签名仍需各自通过，镜像和依赖下载也可能受网络影响。RevGame 这次使用标准 GitHub 托管 runner。按 GitHub 的规则，公开仓库使用这类 runner 的计算用量免费。私有仓库用量、较大型 runner 和存储有各自的计费规则。 [GitHub Actions 计费说明](https://docs.github.com/en/billing/concepts/product-billing/github-actions)

## ✅ 这次实测到哪一步

- 🖥️ **Windows 已从云端构建、验包并上传。** 提交 `1a62d96b` 用时约 15 分钟，验包核对了 IL2CPP、决斗原生库和 241 个 PC AB 清单文件。这里验的是出包流程和包内容，游戏运行表现要用单独的玩法验收确认。 [成功的 Windows 运行](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)
- 📱 **Android 已接入流程。** 截至这次记录，仓库还缺正式签名的四项 Secrets，云端正式 APK 仍待验。 [出包工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-release.yml)

[返回《云端自动出包》](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85) · [返回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
