# 一次真实漏包怎样自动回写三端 AB

🧪 **同一句提示，Windows 和安卓已换成新版，WebGL 还念着旧版。** 这次用声音设置面板走了一遍真实的 `main`（主分支）推送。改完原预制体后先打 Windows 和 Android 两端 AB（Unity 资源包），把 WebGL 留在原版。GitHub 的检测只点到 WebGL，三个构建任务随后都运行，最后由机器人提交到主分支。 [首推提交](https://github.com/Yokino337088/RevGame/commit/f6ec556b2a37427591ab4641d7ecf8f42c3ad38d) · [从检测到回写的 Actions](https://github.com/Yokino337088/RevGame/actions/runs/47275918850)

## 👀 怎么证明真的漏了一端

🎛️ 改动落在 `GameRes/UI/Panel/Settings/AudioSettingsPanel.prefab`。新文案是「背景音乐音量立即生效，关闭设置时保存」。本地从同一份源资源打两端，在对应 `ui_settings` 包里实际读取了设置文字。推送后又直接从 Git 提交读包，三端的状态如下。

| 平台 | 首推提交里的文字 | 回写提交里的文字 | 新包目录 |
| --- | --- | --- | --- |
| Windows | 新版 | 新版 | `Assets/StreamingAssets/PC` |
| Android | 新版 | 新版 | `Assets/StreamingAssets/Android` |
| WebGL | 旧版 | 新版 | `Assets/StreamingAssets/WebGL` |

📦 **这个表来自包里的组件文字。** 每份 `ui_settings` 本身的 SHA-256（文件内容算出的摘要）也与同目录清单对应。可以按两个 Git 提交逐端对照，声音设置预制体只在首次推送时改了一行。 [首次推送](https://github.com/Yokino337088/RevGame/commit/f6ec556b2a37427591ab4641d7ecf8f42c3ad38d) · [最终资源提交](https://github.com/Yokino337088/RevGame/commit/abd12d88ab69bd6f4456f89ed865ea03a1d1b8a2)

## 🔎 检测任务凭什么只点到 WebGL

🧾 第一关检出现在的 `main`，读取 `GameRes` 资源树和它的目录 `.meta` 的 Git 记录，算出本版资源指纹。新版 `BuildManifest.json` 会记住这个指纹。任务还逐个看包头、摘要和配对的 `.meta`。这样漏文件、拿错平台、只改清单时间，都会留下不同的失败理由。

🕰️ **旧清单没有资源指纹时，用最近一次资源提交前后的实际包作对照。** 这次 Windows、Android 的新清单能对上指纹。WebGL 仍是旧清单和旧包，检测输出只有 `待补建平台 WebGL`。这个字段回答哪端缺，后面的矩阵仍然会展开 Windows、Android、WebGL 三个任务。 [检测作业和实际输出](https://github.com/Yokino337088/RevGame/actions/runs/47275918850/job/144849511888) · [检测脚本](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/release_asset_bundles.py)

## ⚙️ 为什么三台机器要锁定同一提交

📌 **检测 job 交给后面的不是“去找现在最新的 main”，而是一串已经核对的提交 SHA。** 等到三个 runner（执行任务的机器）都拿到任务，主分支可能已经有别的更新。它们先按 SHA 检出相同源码，再启动带对应平台模块的 Unity 2022.3.15f1。这样安卓的图片和 Windows 的材质来自同一次提交。

```yaml
# 检出检测任务选定的源码，三端都用这个值。
ref: ${{ needs.detect.outputs.source }}
# 当前任务负责的 Unity 构建目标，例如 Android。
targetPlatform: ${{ matrix.target }}
# 调用项目正常分包、验映射、写清单、发布 AB 的入口。
buildMethod: RevGame.Editor.GameResourceBuild.BuildForCi
```

🎧 这一关复用同平台的 Unity 导入缓存，仍会用新源码重新构建成品。项目检查图集归属、章节依赖、字库和音频体积。WebGL 的音频预算按 AAC 实测校准。三端每端这次都生成 **121 个 AB**，验过后将包、清单、`.meta` 和源码回执上传供最后一关使用。 [工作流源码](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-asset-bundles.yml) · [Unity 构建方法](https://github.com/Yokino337088/RevGame/blob/main/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/ResourceBuild/GameResourceBuild.cs)

🔑 Windows 第一轮停在 Unity 许可证进程启动超时。用同一次运行的 **Re-run failed jobs** 重试 Windows 后通过，安卓和 WebGL 沿用了各自已验过的产物。原运行仍记录这次 push，第二次尝试也保留同一个源码 SHA。 [Windows 首次失败日志](https://github.com/Yokino337088/RevGame/actions/runs/47275918850/job/144849655104) · [两次尝试](https://github.com/Yokino337088/RevGame/actions/runs/47275918850)

## 📤 最后谁负责推回 main

🔍 **发布 job 要亲自把三份包合验一遍。** 它对三份源码回执、文件列表、字节摘要和配对元文件逐项检查。公共资源映射会先验证压缩正文的长度和摘要，再比较解压后的文字。Windows 与 Linux 的 gzip 头可以不同，游戏查找资源用到的内容必须一致。

🧪 发布任务把产物写到它自己的 Git 检出并暂存，运行 RevPolicy（RevGame 的仓库检查）。这次检查覆盖 **981 个变更，0 个问题**。随后它重新核对 `main` 的当前位置。若主分支已前进，就请求重新检测。正常推送也会拒绝覆盖后来的提交。

✅ **实际推送成功的记录在最后一步。** `github-actions[bot]` 创建了 `abd12d88`，把三端一起写回 `main`，然后通知常规规范检查和脚本编译。把源码提交、构建日志和这条回写提交串起来，就能回答到底打的是哪版资源、补了哪些目录、为什么能拿去出游戏包。 [发布作业日志](https://github.com/Yokino337088/RevGame/actions/runs/47275918850/job/144857108724) · [回写提交](https://github.com/Yokino337088/RevGame/commit/abd12d88ab69bd6f4456f89ed865ea03a1d1b8a2) · [回写后规范检查](https://github.com/Yokino337088/RevGame/actions/runs/47278477330) · [回写后 Unity 编译](https://github.com/Yokino337088/RevGame/actions/runs/47278477400)

## 🧩 放到别的 Unity 项目时先对应什么

🛠️ 先对应项目实际存素材的目录、平台的 AB 输出路径、编辑器分包方法和每平台的验包标准。再把检测记录、构建来源和分支回写连起来。每端都能基于同一输入单独构建，最后一个任务才具备写仓库的权限。日常从 [素材推送后怎样自动补齐三端 AB](https://github.com/Yokino337088/RevGame/wiki/%E7%B4%A0%E6%9D%90%E6%8E%A8%E9%80%81%E5%90%8E%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E8%A1%A5%E9%BD%90%E4%B8%89%E7%AB%AFAB) 查操作入口。

[回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
