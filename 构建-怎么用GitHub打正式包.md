📦 要发给玩家 Windows 正式包或 Android 安装包，可以从 GitHub 的 Actions（执行构建任务的页面）开始。Windows 用 IL2CPP，Android 用 IL2CPP ARM64。IL2CPP 是 Unity 将 C# 代码提前转换并编译成本机代码的方式。 [RevGame 出包流程](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-il2cpp-release.yml)

## 🖱️ 在哪里点出包

☁️ 使用 Unity 个人版时，可以先试国际版 GameCI 工作流，确认激活和工程导入都通过。 [Unity 个人版怎样在 GitHub 通过授权](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-Unity%E4%B8%AA%E4%BA%BA%E7%89%88%E6%80%8E%E6%A0%B7%E5%9C%A8GitHub%E9%80%9A%E8%BF%87%E6%8E%88%E6%9D%83)

1. 🧰 仓库的发布管理员先按说明配置 Unity 构建授权。出 Android 正式包时同时配置已有发布签名。签名是 Android 核对应用发布身份的凭据，覆盖安装必须沿用它。 [授权和签名配置](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)
2. ▶ 在 Actions 打开「RevGame IL2CPP 正式出包」，从 `main` 点 **Run workflow**。`windows` 只打 Windows，`android` 只打 Android，`both` 依次打两端。
3. 📥 构建和验包都通过后，从本次运行的 **Artifacts** 下载文件。Windows 解压完整目录再启动 `RevGame.exe`，Android 下载 `RevGame.apk`。

## 📂 为什么每个包只带一套资源

🧩 AB（把贴图、声音、预制件等装起来的资源包）按平台生成。Unity 出包时会把 `StreamingAssets` 里的文件带进 Player（玩家实际运行的游戏）。如果 Windows 和 Android 资源同时留在里面，另一个平台也会跟着进入安装包。

🔧 云端每个平台都取一份独立工程。出包前把其他平台目录和对应的 `.meta`（Unity 用来认领资源 ID 的文件）移到这份工程之外，重建本轮的 AB。构建结束或失败时用原文件恢复目录和 ID。

🔎 上传前会从实际的 exe 配套目录或 APK 中逐项点名。从构建清单核对每个文件的 SHA-256（按内容计算的指纹），同时核对 IL2CPP 和原生决斗库。Windows 包只带 `PC` AB，Android 包只带 `Android` AB。

## 🧪 这次验了什么

✅ 在独立检出检查了 PC、Android 各 241 个清单文件。六项回归覆盖失败后的恢复、目录名伪装的 AB、文件内容变动和两端误带外平台资源。 [出包实现](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)

☁️ 修正 Windows 日志编码后，GitHub 托管 runner 已通过两端的资源隔离预检。正式 Player 任务还需要通过 Unity 授权和目标平台签名检查。 [实际运行](https://github.com/Yokino337088/RevGame/actions/runs/45791970313)

[返回构建目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
