📦 要发给玩家 Windows 正式包或 Android 安装包，可以从 GitHub 的 Actions（执行构建任务的页面）开始。Windows 用 IL2CPP，Android 用 IL2CPP ARM64。IL2CPP 是 Unity 将 C# 代码提前转换并编译成本机代码的方式。 [RevGame 出包流程](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-il2cpp-release.yml)

## 🖱️ 在哪里点出包

☁️ 本页下方的「RevGame IL2CPP 正式出包」使用仓库保留的中国版 Unity 授权流程。读《构建总论》看到的是国际版 GameCI 的三平台入口，个人版的许可、Android 签名和点击步骤在第一篇。 [GameCI 首次配置和出包](https://github.com/Yokino337088/RevGame/wiki/GitHub%E4%BA%91%E7%AB%AF%E6%80%8E%E6%A0%B7%E6%8A%8ARevGame%E6%89%93%E6%88%90%E6%B8%B8%E6%88%8F%E5%8C%85) · [两篇云端教程](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85)

1. 🧰 仓库的发布管理员先按说明配置 Unity 构建授权。出 Android 正式包时同时配置已有发布签名。签名是 Android 核对应用发布身份的凭据，覆盖安装必须沿用它。 [授权和签名配置](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)
2. ▶ 在 Actions 打开「RevGame IL2CPP 正式出包」，从 `main` 点 **Run workflow**。从 `windows` 和 `android` 中选本次需要的一个目标。
3. 📥 构建和验包都通过后，从本次运行的 **Artifacts** 下载文件。Windows 解压完整目录再启动 `RevGame.exe`，Android 下载 `RevGame.apk`。

## 📂 为什么每个包只带一套资源

🧩 AB（把贴图、声音、预制件等装起来的资源包）按平台生成。Unity 出包时会把 `StreamingAssets` 里的文件带进 Player（玩家实际运行的游戏）。如果 Windows 和 Android 资源同时留在里面，另一个平台也会跟着进入安装包。

🔧 云端每个平台都取一份独立工程。出包前把其他平台目录和对应的 `.meta`（Unity 用来认领资源 ID 的文件）移到这份工程之外，记录本次已提交的目标 AB 对应的哈希。Unity 直接把这批 AB 带进包，构建结束或失败时原路恢复其它平台目录和 ID。

🔎 上传前会从实际的 exe 配套目录或 APK 中逐项点名。从构建清单核对每个文件的 SHA-256（按内容计算的指纹），同时核对 IL2CPP 和原生决斗库。Windows 包只带 `PC` AB，Android 包只带 `Android` AB。

## 🧪 这次验了什么

✅ 在独立检出检查了 PC、Android 各 241 个清单文件。六项回归覆盖失败后的恢复、目录名伪装的 AB、文件内容变动和两端误带外平台资源。 [出包实现](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)

☁️ 这次历史运行通过了流式资源隔离预检，两个正式 Player Job 都在「检查授权和签名配置」处停止。使用国际版 Unity 个人版时，沿当前已跑通的 GameCI 平台入口交付。 [历史中国版运行](https://github.com/Yokino337088/RevGame/actions/runs/45791970313) · [GameCI 下载与验包](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%8B%E8%BD%BD%E5%88%B0%E7%9A%84%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E9%AA%8C)

## 🔍 提交 PR 时先看脚本能不能编译

🧭 从当前提交的 Checks 找原生、规则和 Unity 三类结果，照着真实失败日志定位。 [提交以后怎么读懂构建检查](https://github.com/Yokino337088/RevGame/wiki/%E6%8F%90%E4%BA%A4%E4%BB%A5%E5%90%8E%E6%80%8E%E4%B9%88%E8%AF%BB%E6%87%82%E6%9E%84%E5%BB%BA%E6%A3%80%E6%9F%A5#first-failed-check)

🧪 PR 是请求把某个分支的改动合进主线。提交到 `main` 的同仓 PR 会自动跑 **Unity 脚本编译**。GitHub 先拼好合并候选提交，GameCI 再用 `2022.3.15f1` 编译游戏运行时与编辑器脚本，并核对启动场景。错误可以在 PR 的 Checks 里打开对应运行，查 Unity 报出的文件、行号和错误码。

🔒 外部 fork 的改动需要维护者审核后放到仓库内的分支送检。Unity 授权凭据仅进入可编译的仓库内分支。将 **Unity 脚本编译** 配为 `main` 的必过状态检查后，编译失败的 PR 就无法合并。 [GitHub 分支保护说明](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches)

✅ 用同一个验收 PR 加入一条 C# 编译错误、再撤回。第一轮命中 `CS1029`，撤回后编译和场景探针通过。 [故障回归](https://github.com/Yokino337088/RevGame/actions/runs/45963369495) · [修复复测](https://github.com/Yokino337088/RevGame/actions/runs/45964089140)

⚙️ 检查已部署到 RevGame 的主分支。仓库管理员在 **Settings → Branches** 编辑主分支保护，勾选必过状态检查并加入 **Unity 脚本编译**。本次写入保护设置的账号只有仓库写权限，规则仍待管理员启用。 [编译工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml)

## 🧭 资源和代码放对位置再提 PR

📂 编辑器脚本放 `Assets/Editor`，游戏脚本放 `Assets/GameScripts`，Shader、计算着色器和 include 放 `Assets/GameShader`。运行时程序集里的编辑器诊断受 `UNITY_EDITOR` 保护。原生决斗库按已入库的平台和架构路径放置。

🧩 `StreamingAssets` 按平台分别发布。检查会用 `BuildManifest.json` 对照实际文件、配对元数据和 SHA-256（文件内容的指纹）。夹带的文档、缺文件、放错的平台清单、包内容变化都会报错。

🔒 第三方插件文件与包依赖以 `main` 的基线为准。CI 从 GitHub 提供的目标提交读取检查器和配置，PR 改自己的规则也要按这套基线受检。

🧪 云端验收故意提交错目录脚本和 Shader、错平台 DLL、额外流式资源以及新的 UPM 依赖。`REV120` 至 `REV124` 五类检查全部返回，探针未合并。 [验收作业](https://github.com/Yokino337088/RevGame/actions/runs/45970267901/job/140408689454)

⚙️ 管理员在 `main` 的必过状态检查中同时选择 **revgame-policy** 和 **Unity 脚本编译**，这样规范或编译失败都会阻止合并。 [分支设置](https://github.com/Yokino337088/RevGame/settings/branches)

[返回构建目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
