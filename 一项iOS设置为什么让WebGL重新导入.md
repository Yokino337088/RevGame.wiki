🌐 2026 年 12 月 10 日，RevGame 一次 WebGL 正式包花了 **26 分 12 秒**。慢的其中一段发生在打包之前。Unity 拿不到以前处理图片、图集等资源的结果，只好重新处理 **6,330 项**。追到最后，触发条件居然是一个 iOS 的高刷开关。恢复导入缓存后的正式包用了 **18 分 01 秒**，项目首次刷新只实际重导 **10 项**。以后推送 `main`，三端会自动检查缓存，只补缺的那一端。 [故障运行](https://github.com/Yokino337088/RevGame/actions/runs/48462862222/job/148867432573) · [恢复后的正式包](https://github.com/Yokino337088/RevGame/actions/runs/48468076179)

![恢复后的 WebGL 正式包通过 Chromium 首屏验证，显示围棋大作战主菜单](media/gameci-cache-incident-20261210/webgl-first-screen.png)

*图 1．正式包提交 `c866cb6f`，GitHub 托管 Chromium 从本轮产物加载的实际首屏。画面证明成品可以打开。导入项数、缓存命中和耗时要回到下文的 Actions 日志核对。* [首屏任务](https://github.com/Yokino337088/RevGame/actions/runs/48468076179/job/148892831851)

📖 [看故障证据](#evidence) · [理解缓存键](#keys) · [理解 Bee 权限](#bee) · [看推送后如何预热](#warm) · [判断文件是否入库](#storage) · [下次怎么排查](#checklist)

<a id="evidence"></a>

## 🔎 先证明是哪一段慢

**“没有调查，没有发言权”**。打开 Actions 的 WebGL 正式包任务，先看「复用本平台 Unity 资源导入缓存」「复用同平台同包型的 Bee 构建缓存」，再展开实际运行 Unity 的步骤。在第一条日志里确认有没有取回缓存，在后面搜索 `InitialRefreshV2` 和下一行的 `Imports: total`。**缓存步骤变绿表示查询完成，`Cache not found` 表示本次没有取回数据。** 这两条信息可以同时出现。

| 核对的阶段 | 12 月 9 日的 WebGL 正式包 | 12 月 10 日的故障包 | 12 月 10 日恢复后的正式包 |
| --- | ---: | ---: | ---: |
| 项目首次刷新 | 44.7 秒，实际导入 268 项 | 250.9 秒，实际导入 6,330 项 | 44.8 秒，实际导入 10 项 |
| WebGL 出包任务 | 17 分 29 秒 | 26 分 12 秒 | 18 分 01 秒 |

📏 表格第一行取的是 **正式项目的首次刷新**，同一份日志前面还有编辑器授权阶段的小工程刷新。第二行从平台 Job 开始算到验包、上传和收尾。三次运行的 Unity 版本和 WebGL 镜像相同，提交和 Runner 有变化。**故障轮比前一轮多了约 3 分 26 秒项目刷新，WebGL 后端构建也多了约 4 分 37 秒。** 后端差额不能全部算在导入缓存上，两轮的 Bee 缓存都没命中。 [前一轮](https://github.com/Yokino337088/RevGame/actions/runs/48204103977/job/147963596908#step:11:1) · [故障轮](https://github.com/Yokino337088/RevGame/actions/runs/48462862222/job/148867432573#step:11:1) · [恢复轮](https://github.com/Yokino337088/RevGame/actions/runs/48468076179/job/148885154717#step:12:1)

<a id="keys"></a>

## 🗝️ 为什么 iOS 的开关会影响 WebGL

💡 Unity 导入会把源图片、声音、字体和材质等制作成编辑器能使用的格式。GitHub 托管 Runner（临时执行机）每轮重新检出项目，Actions 得靠**缓存键，也就是给一份缓存取的名字**，才能找到上次留下的导入结果。名字要包含真正影响导入的条件，譬如目标平台、编辑器镜像和项目的导入配置。目标平台仍要分开，因为同一张图在 Android 和 WebGL 上可以选择不同的格式。

🔬 旧工作流对整个 `Packages` 和 `ProjectSettings` 计算哈希。这个哈希同时进入**精确键和兼容回退前缀**。精确键找到同一批输入的缓存。兼容前缀在资源版本变动时找能作起点的旧缓存，再由 Unity 检查差量。提交 `7c695d44` 只把 `appleEnableProMotion` 从 `0` 改成 `1`。对旧规则而言，文件字节变了，兼容前缀也变了。**即使旧 WebGL 缓存仍在，精确键和兼容前缀都已找不到它。** 从前一轮出包提交到故障提交，两处配置目录的可追溯差异只有这一行。 [实际设置变更](https://github.com/Yokino337088/RevGame/commit/7c695d44199302007c61258a57bd4a99fe4316cb) · [旧工作流的哈希和回退](https://github.com/Yokino337088/RevGame/blob/47d81444b3407dd9c38105db44ddebba328e5291/.github/workflows/revgame-gameci-personal-release.yml#L217-L269)

```mermaid
flowchart LR
    PM["只改 iOS ProMotion"] --> Old["旧规则哈希整个设置文件"]
    Old --> Lose["WebGL 精确键和兼容前缀一起变化"]
    Lose --> Cold["旧缓存无法恢复，Unity 冷导入"]
    PM --> Now["新规则对该字段作归一化"]
    Now --> Keep["平台和导入配置相同，缓存身份稳定"]
    Keep --> Reuse["恢复缓存，交给 Unity 检查实际变化"]
```

🛠️ 修复集中在 `tools/UnityCI/gameci_cache.py`。**只把已确认无关的 ProMotion 行排除在外**，保留其余设置和依赖；兼容键仍按操作系统、架构、平台和固定镜像分组。下面是决定正确性的几行，旁注为讲解补写。 [取配置的源码](https://github.com/Yokino337088/RevGame/blob/eb3e3b77aa493d6a1c85484151b33374040896bc/tools/UnityCI/gameci_cache.py#L29-L42) · [生成键和迁移的源码](https://github.com/Yokino337088/RevGame/blob/eb3e3b77aa493d6a1c85484151b33374040896bc/tools/UnityCI/gameci_cache.py#L45-L61)

```python
inputs = git_output(repo, "ls-tree", "-rz", "HEAD", "--",
                    f"{PROJECT}/Packages", f"{PROJECT}/ProjectSettings")
# 用提交里的路径与 Git 对象建立配置清单，避开工作区临时生成文件。

settings = git_output(repo, "cat-file", "blob", object_id.decode("ascii"))
# 只有命中 PlayerSettings 文件才读内容，其他配置继续按 Git 对象处理。
settings = re.sub(rb"(?m)^  appleEnableProMotion:[^\r\n]*(?:\r?\n|\Z)", b"", settings)
# 哈希之前删除这一整行，改动任何其他设置仍会改变配置指纹。

prefix = f"revgame-import-v3-{context}-{compatibility}-"
# 把镜像、平台环境和配置指纹拼成回退范围，再由 Assets 树和入口脚本细分精确键。
```

🧪 对已经存在的旧缓存做过一次安全迁移。用版本对照证明 Android 的旧配置只差 ProMotion 后，才允许当前已验证的配置指纹回退到那批 v2 缓存。Android 恢复旧缓存、重导 **534 项**并写出 v3；下一台 Runner 精确命中 v3，项目首次刷新实际重导 **0 项**。Windows 冷轮记录了约 6,300 项导入，热轮实际重导也是 **0 项**。兼容回退时 `cache-hit=false` 也可能已经成功恢复，**查实际恢复的键比只盯一个布尔值更可靠**。 [Android 迁移](https://github.com/Yokino337088/RevGame/actions/runs/48473453303) · [Android 精确命中](https://github.com/Yokino337088/RevGame/actions/runs/48474620489) · [Windows 精确命中](https://github.com/Yokino337088/RevGame/actions/runs/48468811383)

<a id="bee"></a>

## 🧰 Bee 为什么报权限错误

🐝 Bee 是 Unity 的增量构建工具，负责安排脚本编译、IL2CPP（把 C# 转成 C++ 后交给原生工具链）等工作。导入缓存和 Bee 产物存放在不同位置。前者命中后，仍可能要编译 C#、链接 Wasm（浏览器运行的二进制程序）或者做 Brotli 压缩。

🔍 Linux 上，GameCI 用 Docker 容器运行 Unity。容器里写文件的身份和外面负责归档的 Runner 身份可能不同。最初每轮打完才看到 `EACCES: permission denied, lstat`，说明**Runner 连原候选目录的元信息都读不到**。第一次修权限后，检查又发现指定的机器级目录没有可归档的数据。Unity 本轮实用的编译对象位于 **项目内的 `Library/Bee/artifacts`**。只把目录读通，不能证明里面有实际可复用的文件。 [旧 Bee 保存日志](https://github.com/Yokino337088/RevGame/actions/runs/48462862222/job/148867432573#step:30:1) · [Unity 2022.3 增量构建说明](https://docs.unity3d.com/2022.3/Documentation/Manual/incremental-build-pipeline.html)

```bash
sudo chown -Rh -- "$(id -u):$(id -g)" "$REVGAME_BEE_DIRECTORY"
# 用当前 Runner 的用户和组接回 Bee 目录，不沿符号链接改外部文件。
chmod -R u+rwX -- "$REVGAME_BEE_DIRECTORY"
# 让 Runner 能遍历目录并读取容器留下的对象。
test -n "$(find "$REVGAME_BEE_DIRECTORY/artifacts" -type f -print -quit)"
# 先证实实际对象存在。通过后，缓存 Action 才在指定范围打包。
```

📦 实际归档范围是编译对象和 Tundra（Bee 的执行后端）状态，Gradle 工程和签名数据在范围之外。通过**目标平台、导入预热／测试包／正式包**区分这些缓存，避免导入预热生成的精确键抢占正式包缓存。WebGL 和 Android 在 Linux Runner 上均完成过真实写入和跨 Runner 还原，这组证据覆盖 Bee 的归档与恢复。正式 IL2CPP 构建的热态耗时需要用下一组正式包计时。 [权限与保存入口](https://github.com/Yokino337088/RevGame/blob/eb3e3b77aa493d6a1c85484151b33374040896bc/.github/workflows/revgame-gameci-personal-release.yml#L478-L502) · [WebGL 写入](https://github.com/Yokino337088/RevGame/actions/runs/48470855852) · [WebGL 恢复](https://github.com/Yokino337088/RevGame/actions/runs/48471448796) · [Android 恢复](https://github.com/Yokino337088/RevGame/actions/runs/48474620489)

<a id="warm"></a>

## 🚦 推送以后怎样只补还没预热的缓存

🔁 **每次推送 `main`，在 Actions 打开「RevGame 推送后预热三端 Unity 缓存」**。工作流按 Windows、Android、WebGL 分三个作业，同一平台的预热排队，三个平台互不等待。共享流程先校验本轮目标 AB，再计算缓存键，用 `lookup-only: true` 分别查询导入和 Bee 预热的精确键。这一步只问缓存服务有没有对应记录，无需下载压缩包或拉 Unity 镜像。

- ✅ **两份都精确命中**时，查看「记录已预热的平台」和 Job 摘要。结果会显示缓存均已就绪，实际导入步骤会显示跳过。
- 📦 **任一份缺失**时，工作流取回已有的精确或兼容缓存，再启动该平台的 Unity。应看到项目导入回执，缓存首次生成时再看 `Cache saved with key`。
- 🔧 若想手动复查导入，在 **RevGame Unity 编译检查 → Run workflow** 选 `main`，再选 `windows-cache`、`android-cache` 或 `webgl-cache`。手动入口会实际跑导入验证。正式包继续从对应平台的出包工作流启动。

```mermaid
flowchart LR
    Push["推送 main"] --> Matrix["Windows、Android、WebGL 各自查键"]
    Matrix --> Probe{"导入与 Bee 两份精确键均存在？"}
    Probe -->|"是"| Hit["写摘要，跳过下载和 Unity"]
    Probe -->|"否"| Miss["恢复能用的缓存，运行 Unity 导入"]
    Miss --> Verify["检查平台、版本和导入回执"]
    Verify --> Save["保存缺少的精确缓存"]
```

🧩 入口的 `import_only: true` 选择实际导入验证方法，`skip_if_warm: true` 才启用两份缓存的查询。两个查询都用和恢复步骤相同的路径，缓存存储会结合这些路径识别版本。查询失效时，流程仍走正常导入。**预热有独立队列，正式包继续检查自己同一提交的 CI 和目标 AB。** [触发入口](https://github.com/Yokino337088/RevGame/blob/eb3e3b77aa493d6a1c85484151b33374040896bc/.github/workflows/revgame-gameci-cache-warm.yml#L4-L29) · [查询和跳过条件](https://github.com/Yokino337088/RevGame/blob/eb3e3b77aa493d6a1c85484151b33374040896bc/.github/workflows/revgame-gameci-personal-release.yml#L159-L194) · [Actions 的首次自动运行](https://github.com/Yokino337088/RevGame/actions/runs/48476246777)

🧪 首次自动运行时，**Android、WebGL 的两个键都命中，直接跳过 Unity**。Windows 命中已有导入缓存，Bee 预热缓存缺失，于是复用导入缓存启动编辑器，项目首次刷新实际重导 **0 项**，并保存了该平台的 Bee 预热缓存。 [Android 的跳过回执](https://github.com/Yokino337088/RevGame/actions/runs/48476246777/job/148912403649) · [WebGL 的跳过回执](https://github.com/Yokino337088/RevGame/actions/runs/48476246777/job/148912404172) · [Windows 的补齐日志](https://github.com/Yokino337088/RevGame/actions/runs/48476246777/job/148912404147)

✅ 重跑同一次推送的缓存工作流后，**三端都记录了两个精确键命中，许可证检查和 Unity 导入全部跳过**。这是判断「已预热就不重复」的实测口径。 [Windows 复测](https://github.com/Yokino337088/RevGame/actions/runs/48476246777/job/148916431502) · [Android 复测](https://github.com/Yokino337088/RevGame/actions/runs/48476246777/job/148916432027) · [WebGL 复测](https://github.com/Yokino337088/RevGame/actions/runs/48476246777/job/148916432182)

### 🧰 Windows 预热在 Unity 授权处退出 199

🔎 在失败的 Windows 作业里，先找「验证 Unity 导入并预热缓存」。账号登录已经通过，容器也启动了 `LicensingClient`。编辑器等待 `LicenseClient-ContainerAdministrator` 的本地通信通道，5 秒后仍没连上，最终退出 199。GameCI 步骤最后显示的是外层退出码 1。此时项目的导入方法还没运行，所以排查应从容器里的许可证连接开始。Android 和 WebGL 两个作业在同一轮成功。 [故障日志](https://github.com/Yokino337088/RevGame/actions/runs/48510190307/job/149026163423) · [GameCI 的同类故障](https://github.com/game-ci/unity-builder/issues/651)

🛠️ Windows 确实需要启动 Unity 做预热时，流程单独检出相同的 GameCI v5.0.1 提交。在该次 Runner 的许可证模板中，把 `clientConnectTimeoutSec` 从 5 秒恢复为 Unity 默认的 60 秒。GameCI 继续生成并挂载实际配置，照常验证许可，再调用 `VerifyImport`。精确缓存均命中时仍直接跳过。Android、WebGL 和 Player 构建走各自原有入口。 [工作流改动](https://github.com/Yokino337088/RevGame/commit/3db7a640a1f42e3a377082be136d6a262751a7e5)

🧪 要确认完整路径，在 Windows 日志依次找 60 秒配置、激活成功以及「核对本轮导入回执和资产缓存」。回执里的编辑器版本、平台和本轮导入标识应与运行一致，`Artifacts`、`ArtifactDB`、`SourceAssetDB` 都应具备。两个精确键都命中时，可通过「Unity 编译检查」的 `windows-cache` 手动入口实际验证授权和导入。这条入口专用于导入预热。 [修复提交的预热运行](https://github.com/Yokino337088/RevGame/actions/runs/48513410148)

✅ 修复提交的 Windows 单平台复验实际进入容器。Unity 日志读到了 60 秒设置，随后记录授权成功。复用精确导入缓存时，编辑器仍完成项目导入并通过本轮回执与缓存检查。 [Windows 真实复验日志](https://github.com/Yokino337088/RevGame/actions/runs/48514167642/job/149039783461)

<a id="storage"></a>

## 🗃️ 缓存到底要不要入库

📁 **Unity 的 `Library`、Bee 中间结果、Gradle 工作区都留在构建端。** 这些目录用编辑器和项目输入可以重建，而且跨操作系统、Unity 版本或目标平台时，原机器生成的索引未必有用。把它们提交进 Git 会放大每次检出和历史存储费用，还可能让本机生成的旧对象混入云端。Actions 缓存可以被淘汰，淘汰后下一次预热或出包能从同一套输入重建。不要把授权文件、令牌和签名密钥放进任何缓存目录。 [仓库忽略规则](https://github.com/Yokino337088/RevGame/blob/main/.gitignore) · [GitHub 缓存范围、权限和淘汰规则](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching)

🎮 **Git 要存的是生成输入，以及 RevGame 约定交付的同版 AB。** 源码、源资产、`.meta` 和项目配置给 Unity 足够的重建信息。目标平台的 `Assets/StreamingAssets/<平台>` 是项目交付给 Player 的正式资源包，配套清单用于校验字节，照现有交付流程提交。下载用的完整 Player 则从对应运行的 **Artifacts** 或发布页领取。这样任何人都能用同一提交重建，交付验包仍有正式依据。 [项目资源交付约定](https://github.com/Yokino337088/RevGame/blob/main/.codex/skills/revgame-development/references/gameci-build-delivery.md)

<a id="checklist"></a>

## 🧪 下次同样变慢，按这四步查

1. 🔎 **先对时间和输入。** 核对两轮提交、目标平台、编辑器镜像、包型。分别量检出、缓存恢复、项目首次刷新、Player 编译和产物上传。用 `Imports: total`、`actual` 和 `BuildPlayer: start` 找到导入与正式构建的边界。
2. 🗝️ **精确键没命中，再查兼容前缀。** 找 `Cache restored from key`。若连兼容缓存也没有，核对旧记录是否还在、镜像或依赖是否真的改变、缓存是否被淘汰。若只改了与目标无关的设置，先用最小差量证明它不影响导入，再写出回归断言。保留对真正影响导入的配置变化的失效条件。
3. 🛠️ **看到权限错或空目录，查实际产物位置。** 在容器退出后用 Runner 身份读取目标目录，再看保存日志。用新的 Runner 确认恢复。一次绿色的出包 Job 可以同时伴随缓存告警，继续核对实际缓存记录的键、体积和最后访问时间。
4. 📏 **结果写成可复验的差异。** 给出冷轮与热轮的同口径数据。导入项下降可以证明少重做资源，Bee 写入与恢复可以证明跨机器拿到了编译对象。需要证明原生编译少了多久，就比较同输入的两次完整 Player 构建。 [回归用例](https://github.com/Yokino337088/RevGame/blob/eb3e3b77aa493d6a1c85484151b33374040896bc/tools/UnityCI/test_release_gameci_cache.py) · [Actions 缓存列表](https://github.com/Yokino337088/RevGame/actions/caches)

**“交流经验，及时纠正错误，发扬成绩。”** 把这四步留给下一次排障。遇到新的平台配置，先证明它影响哪一段，再决定要改缓存键、调整 Runner 权限，还是减少真正重复的编译工作。 [回《云端自动出包》](https://github.com/Yokino337088/RevGame/wiki/%E4%BA%91%E7%AB%AF%E8%87%AA%E5%8A%A8%E5%87%BA%E5%8C%85) · [读第二篇《怎样让下一次云端出包更快》](https://github.com/Yokino337088/RevGame/wiki/%E6%80%8E%E6%A0%B7%E8%AE%A9%E4%B8%8B%E4%B8%80%E6%AC%A1%E4%BA%91%E7%AB%AF%E5%87%BA%E5%8C%85%E6%9B%B4%E5%BF%AB)
