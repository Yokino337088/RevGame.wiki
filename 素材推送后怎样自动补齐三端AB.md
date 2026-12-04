# 素材推送后怎样自动补齐三端 AB

🧩 **你换了一张游戏里的图片，代码推上去了，结果安卓包里还是旧图。** 玩家拿到的是游戏包里已经装好的那份资源。RevGame 把贴图、音效、界面等装进 AB（AssetBundle，Unity 的资源包）。Windows、Android、WebGL 各有一份。只漏一份，也会有一个平台继续用旧东西。

📦 **现在素材推到 `main` 后，GitHub 会查三份包。漏任何一端，就用同一个提交各打一次，三端一起验完再提交。** 开发时仍可按项目流程把新 AB 和资源一起推送。三端已经齐备时，自动检查直接结束。 [自动补包工作流](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-asset-bundles.yml) · [本地构建、查映射和发布 AB](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-04-%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%AF%BC%E8%A1%A8%E6%89%93%E5%8C%85%E5%92%8C%E6%9E%84%E5%BB%BA)

## 👀 推送后到哪里看

1. 🖼️ 把 `Assets/GameRes` 的素材与 Unity 生成的 `.meta` 一起提交。`.meta` 保存资源在 Unity 里的身份和导入设置。新增素材也要有正确的分包归属，图集素材按项目要求一起配置。
2. 🔎 到仓库的 **Actions → RevGame 自动补齐三端资源包 → 检查 main 的资源与三端清单**。日志写明检查了哪个 Git 提交，以及 PC、Android、WebGL 哪端需要补。
3. 📦 有平台缺包时，等三个 **构建资源包** 任务和最后的 **验收三端并回写 main**。回到仓库的提交记录，查找「自动补齐 RevGame 三端资源包」。提交说明里的 `RevGame-AB-Source` 是本轮用来打包的源码提交。
4. 🎮 要交给玩家玩，等补包提交的常规 CI 通过，再按需要选择测试包或正式包。这样 Player（真正可以运行的游戏）才能拿到这批资源。 [云端自动出包](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85)

💡 想先试跑一轮，在这条工作流点 **Run workflow**，选 `main`，保持 `publish` 未勾选。三端照样构建、上传并一起过校验。产物可在本轮 **Artifacts** 查看。勾选 `publish` 后，验收通过的资源会尝试提交到 `main`。

## 🔎 它怎么发现哪端没跟上

🧾 **构建清单写明有哪些包、它们属于哪个平台、每份文件的 SHA-256（由文件内容算出的摘要）。** 检查任务拿清单逐个核对实际文件和配对的 `.meta`。新清单还写了 `revGameResourceInput`，用它对照 Git 中当前 `GameRes` 与目录 `.meta` 的版本。旧清单还没有这项记录，检查会比较最近一次资源变化前后的实际 AB。只改清单时间或元文件，旧包仍会被查出来。

| 推送后的状态 | Actions 怎么做 |
| --- | --- |
| 三端的包、清单与当前素材都对得上 | 检查结束 |
| 只有 Windows 和 Android 的新包，WebGL 没更新 | 让同一份源码重建三端 |
| 只推了素材，三端包都没换 | 让同一份源码重建三端 |
| 包损坏、清单对不上，或者少了配对的 `.meta` | 标出有问题的平台，再构建三端 |

## 🛠️ 三台机器分别做了什么

⚙️ **GitHub 给三个构建任务分配环境。它们用同一个 Git 提交，分别启动带对应 Unity 模块的 GameCI 镜像。** RevGame 的 `GameResourceBuild.BuildForCi` 调用项目的资源核对及 Revolution 的 AB 构建和发布入口。过程中检查图集归属、字体、章节包的依赖和音频预算，再生成游戏运行时要用的资源映射。各平台会把成品、清单和源码回执上传给最后一关。 [工作流 YAML](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-asset-bundles.yml) · [RevGame 构建入口](https://github.com/Yokino337088/RevGame/blob/main/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/ResourceBuild/GameResourceBuild.cs)

📥 三端分别读取同平台正式出包留下的导入缓存。镜像和 Unity 项目配置都对得上才复用，Unity 仍会核对本次提交的资源并重新构建 AB。

```yaml
# GameCI 启动编辑器，matrix.target 是这台机器负责的 Unity 平台。
targetPlatform: ${{ matrix.target }}
# 进入 RevGame 自己的资源检查、构建和发布代码。
buildMethod: RevGame.Editor.GameResourceBuild.BuildForCi
# 入口再核对一次过来的平台，避免把错平台的包交给最后一关。
customParameters: -revGameAbTarget ${{ matrix.target }}
```

📁 **验收任务把三份产物放到 `Assets/StreamingAssets/PC`、`Android` 和 `WebGL`。** 它确认三端来自同一提交、公共资源映射相同，再运行 RevPolicy（RevGame 的项目检查）。任一平台验收失败，本轮回写停止，从对应任务的报错查起。 [检测、收集与验收脚本](https://github.com/Yokino337088/RevGame/blob/main/tools/UnityCI/release_asset_bundles.py)

## 🔁 打包时又有人推送怎么办

⏳ **回写前重新读取 `main`。** 如果主分支已经走到另一个提交，这轮请求再检查一次最新的 `main`。即使更新刚好出现在检查和推送之间，Git 也会拒绝覆盖新提交。三份新包总是一起提交，提交成功后会补跑规范和 Unity 编译检查。

🧯 **看到红灯先点进失败的那一关。** 图集、漏标或资源映射报错，按日志修正项目里的资源和导入设置，再推送。字库预检会报告 `GameRes` 新增的缺字，这时用 `python tools/font-subset.py` 生成新版字库和清单，两份一起提交。构建成功但没有回写时，查本轮是否是手动验收，以及发布步骤里有没有提示 `main` 已前进。

🔑 GameCI 如果在 `Activating` 阶段报许可证进程连接超时，可以先在该次运行上选 **Re-run failed jobs**。重试继续用原提交，已经验过的其它平台可以沿用。 [Windows 许可证超时的实际日志](https://github.com/Yokino337088/RevGame/actions/runs/47263244114/attempts/1)

## 🧪 从真实运行看结果

🔎 流水线第一次随提交 `34aa25e3` 跑起来时，三个已入库的包都符合检查，日志显示 **待补建平台 无**。另用临时 Git 仓库复现了两次 `main` 更新。先发现更新会请求重新检测，推送时遇到更新则由 Git 拒绝旧提交，随后同样请求重新检测。 [第一次自动检查](https://github.com/Yokino337088/RevGame/actions/runs/47260549814)

📦 本地用已入库的实际包在一份临时 Git 检出重走归集、验包和暂存。每端 **245 份清单文件及其配对 `.meta`** 都通过校验。三份公共映射一致，加入源资源指纹后只有三个构建清单发生变动，RevPolicy 检查通过。

🧾 **字库预检直接读取当前资源。** 首轮云端运行发现原有字库制作校验还需要工程外的清单和全量文案。补齐清单的检出后，补包任务使用原有的字符提取规则检查 GameRes，并在 Unity 核对已入库字体的摘要和导入后的字形。基线对照覆盖了 **96 份素材文本里的 1,509 个字符**。在临时素材里加上字库缺少的字符，预检会报告缺字并停止。 [字库校验实现](https://github.com/Yokino337088/RevGame/blob/main/tools/font-subset.py)

🎧 **音频包也要按平台验体积。** WebGL 会将音频导入为 AAC。第一章音乐在已入库的 WebGL AB 中占 **2,668,064 字节**，云端重新构建是 **2,683,839 字节**，均高于 Windows 和 Android 原用的 **2,028,336 字节**上限。按已入库的 21 个网页音频包以及实测校准后，WebGL 继续按时长逐包验收，第一章音乐的新上限是 **2,775,137 字节**。 [Unity 2022.3 WebGL 音频说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-audio.html) · [首次 WebGL 音频门禁回执](https://github.com/Yokino337088/RevGame/actions/runs/47261811809/job/144803068038)

🗺️ **公共资源映射要看实际内容。** Windows 和 Linux 云端产物的 gzip（压缩封装）头部有不同字节。拿到三份包后，查过格式、长度和压缩正文的 SHA-256，再解压对照，三份运行时映射正文和生成路径代码完全相同。合验随后改成按这个顺序检查，再保留一份验证通过的公共映射。 [三端构建回执与首次合验日志](https://github.com/Yokino337088/RevGame/actions/runs/47263244114)

✅ 修订后，用三端各 **121 个 AB** 的同一批云端产物，在临时 Git 检出重新走完归集与暂存。RevPolicy 对 **981 个实际文件变更**报告 **0 个问题**。最后一轮 Actions 使用 `publish` 关闭的验收模式，可展开末尾的作业核对三端归集和 RevPolicy。 [修订后的云端验收](https://github.com/Yokino337088/RevGame/actions/runs/47266621502)

## 🧪 真实推送时只漏 WebGL

🖼️ **改的是声音设置面板真正打进 `ui_settings` 的提示语。** 提交 `f6ec556b` 把它改成「背景音乐音量立即生效，关闭设置时保存」，一并交了 Windows 和 Android 的新 AB。从提交里的包读回文字，两端已经显示这句，WebGL 包里仍是旧句。 [首次推送](https://github.com/Yokino337088/RevGame/commit/f6ec556b2a37427591ab4641d7ecf8f42c3ad38d)

🔎 **Actions 只报 WebGL 待补，然后构建了三端。** Windows 首次遇到 Unity 许可证进程启动超时，从同一次运行重试失败任务后通过，沿用了安卓和 WebGL 已验过的产物。三个目标各完成 **121 个 AB**，合验的 RevPolicy 检查 **981 个变更、0 个问题**。 [检测回执](https://github.com/Yokino337088/RevGame/actions/runs/47275918850/job/144849511888) · [整次自动触发与验收](https://github.com/Yokino337088/RevGame/actions/runs/47275918850)

✅ **最后一关由 `github-actions[bot]` 提交并推送 `abd12d88`。** 这个提交的三个 `StreamingAssets` 平台目录都更新了。从 Git 提交直接读各端的 `ui_settings`，三个包都含新文案。逐端的 SHA-256 与构建清单相符，清单也都标记了本次的 `GameRes` 版本。 [实际回写提交](https://github.com/Yokino337088/RevGame/commit/abd12d88ab69bd6f4456f89ed865ea03a1d1b8a2) · [合验及推送日志](https://github.com/Yokino337088/RevGame/actions/runs/47275918850/job/144857108724)

[回《构建》](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
