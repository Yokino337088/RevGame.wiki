☁️ GitHub 托管 runner（GitHub 临时提供的构建机器）已经用国际版 Unity `2022.3.15f1` 激活个人版、编译 RevGame 脚本并导入启动场景。第一次看到红叉时，任务停在凭据检查，连工程都还没下载。 [通过的运行](https://github.com/Yokino337088/RevGame/actions/runs/45815582082)

## 🔎 先看哪个步骤变红

| 日志看到什么 | 发生了什么 |
| --- | --- |
| 「检查 GameCI 个人版凭据」提示 `UNITY_EMAIL UNITY_PASSWORD` | 这次任务没有拿到这两个值。`UNITY_LICENSE: ***` 表示 GitHub 已把许可证内容遮盖。后面的检出、导入都还没开始。 |
| 凭据检查通过，激活时提示 `UnityConnectLoginRequest: Failed to login` 和 HTTP `401` | GitHub 拿到了凭据，Unity 国际站拒绝了这次登录。先核对激活个人版的 Unity 账号和当前密码。 |
| 编辑器启动后出现 `error CS...` | Unity 已进入 C# 编译。用第一条错误里的文件、行号和错误码定位代码。 |

🧪 实际跑了三次。第一次缺两个仓库机密，第二次进入 Unity 激活后收到 401。更新密码后重新触发，第三次通过。 [第 1 次](https://github.com/Yokino337088/RevGame/actions/runs/45813527617) · [第 2 次](https://github.com/Yokino337088/RevGame/actions/runs/45813689030) · [第 3 次](https://github.com/Yokino337088/RevGame/actions/runs/45815582082)

## 🧰 怎样从头验证一次

1. 🔐 打开仓库的 Actions Secrets（供构建任务使用的机密配置）。`UNITY_LICENSE` 填个人版 `.ulf` 许可证全文，`UNITY_EMAIL` 和 `UNITY_PASSWORD` 填同一个 Unity 账号的邮箱与当前密码。 [RevGame Actions Secrets](https://github.com/Yokino337088/RevGame/settings/secrets/actions)
2. ▶️ 从 `main` 手动触发「RevGame GameCI 个人版导入验证」。使用新的一次运行核对最新凭据。 [授权与导入流程](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml)
3. ✅ 找到最后的「核对 Unity 导入证据」。编辑器必须报告 `2022.3.15f1`，加载项目实际使用的 GameFlow 类型，并从 AssetDatabase（Unity 的资源索引）找到启动场景，流程才会变绿。 [导入验证代码](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/RevGameGameCiImportProbe.cs)

## 📦 导入通过后怎样接出包

🧩 GameCI（在 CI 机器上启动 Unity 的工具）用固定的编辑器镜像，只在 runner 本次检出里准备国际版工程。出包任务按目标重建 AB（游戏资源包），再以 IL2CPP（把 C# 编译成本机代码的方式）构建 Player（玩家运行的游戏）。 [出包流程](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-release.yml)

📱 Android 正式包沿用原发布签名。四个签名机密和 Unity 激活机密各有用途，仓库的构建说明列明了对应字段。 [配置与产物核对说明](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/README.md)

## 🛠️ Windows 出包第一轮还会看到哪些错误

- 🧩 如果报找不到 `RevAutomationActions`，检查出包脚本放在哪个编辑器程序集。GameCI 暂时把它复制进 `RevGame.ResourceBuild.Editor`，这个程序集已经引用 Revolution 的编辑器接口。同一轮暴露的 Android API 33 枚举名也改成了 Unity 接受的 API 数值。 [首次 Windows 编译](https://github.com/Yokino337088/RevGame/actions/runs/45817428539) · [修复提交](https://github.com/Yokino337088/RevGame/commit/08a9f1b770f2c801d20780c32fcbcabdabca6731)
- 🔤 如果报「字库输入变更」，先用 `python tools/font-subset.py --check` 验证对应提交。九路教学剧情更新后，`StoryBook.asset` 与精简字库清单的内容指纹不同。用仓库规定版本的 FontTools 在干净检出中重新生成，拿到对齐的字库和清单，再重跑。 [资源构建日志](https://github.com/Yokino337088/RevGame/actions/runs/45819150524) · [重新生成的字库](https://github.com/Yokino337088/RevGame/commit/18dce4fa62e30d153087b1ab5c87ecfa583d8db0)
- 🔌 如果看见 `docker_engine` 管道连接不上，任务卡在 runner 上的 Docker（用来启动 Unity 环境的容器工具）。Windows 出包步骤会启动已停止的服务，并等待服务端返回 Windows 类型，再启动 GameCI。 [对应运行](https://github.com/Yokino337088/RevGame/actions/runs/45821533787) · [GitHub Runner 已知问题](https://github.com/actions/runner-images/issues/13729)

## ✅ 实际出包结果

🖥️ `1a62d96b` 在 GitHub 托管 `windows-2022` 上通过个人版激活、PC AB 重建和 Windows IL2CPP 构建。验包核对了可执行文件、IL2CPP 及决斗原生库，逐一验证了 241 个 PC AB 清单文件。任务从开始到完成用时约 15 分钟。到本次运行的 Artifacts 下载，解压完整目录后运行 `RevGame.exe`。 [成功的 Windows 运行](https://github.com/Yokino337088/RevGame/actions/runs/45821961606)

📱 Android 正式包入口已经接入。实际出包仍需仓库配置原有 Android 发布签名。
