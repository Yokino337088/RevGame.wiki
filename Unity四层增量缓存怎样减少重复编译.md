⏱️ **【人话版摘要】**

## 🎯 核心问题｜换图后为什么还要编译，只改代码又为什么可以少跑三端预热？

假设你昨天已经打过一个安卓测试包，今天只把“开始游戏”的按钮换了个颜色。新图片需要重新处理，可昨天编好的代码，今天还能接着用吗？

**能不能接着用，要看这一步依赖的东西变没变。** 云端每次可能换一台机器干活，RevGame 就把上次做好的结果分成四份保存，下次按需取回。

预热会提前准备资源和脚本。换了按钮图，第一层要更新，第二、三层仍可能命中。真正生成安装包时还有额外工作，Unity 也会检查取回的结果是否适用。**看到“缓存命中”，只能确认找到了保存的结果。**

**只改普通游戏脚本时，规范检查仍会启动 Unity 验证编译，三端预热可以省下。** 如果已经选定要发布的版本，想让出包当天少等一会儿，可以提前给要发的平台单独预热。换了源图或导入环境，系统仍会自动检查三端缓存。

---

[云端自动出包 · 系列目录](https://github.com/Yokino337088/RevGame/wiki/云端自动出包) · [回到《构建》](https://github.com/Yokino337088/RevGame/wiki/构建) · [云端出包入门](https://github.com/Yokino337088/RevGame/wiki/GitHub云端怎样把RevGame打成游戏包) · [本次改造 588b0c08](https://github.com/Yokino337088/RevGame/commit/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48)

## 🧱 四层增量构建缓存架构图

实线表示本轮构建流程，虚线表示下次可复用的结果。Windows、Android、WebGL 各自缓存，平台产物互不混用。

```mermaid
flowchart TB
    P["推送 main · 命中预热输入"] --> K["各平台独立计算指纹<br/>源码、资源、配置、Unity 镜像"]
    M["手动出包 · 选平台和包型"] --> K
    K --> D{"自动预热且前三层全部精确命中？"}
    D -->|是| S["直接结束预热 · 省去启动 Unity"]
    D -->|否| R["按各层的键查找可用结果"]
    subgraph GH["GitHub Actions Cache · 跨构建保留"]
      A["① 资源导入<br/>Artifacts 与索引"]
      B["② 编辑器程序集<br/>ScriptAssemblies"]
      C["③ 工程 Bee<br/>编译对象与依赖状态"]
      E["④ 机器 Bee<br/>可复用的原生组件"]
    end
    R --> A
    R --> B
    R --> C
    R -->|仅出包| E
    A --> U["Unity 检查输入变化<br/>缺失或过期的部分重新生成"]
    B --> U
    C --> U
    E --> U
    U -->|预热| I["验证编辑器导入回执"]
    U -->|出包| T["目标平台 C# 编译与裁剪"]
    T --> V["IL2CPP 转换、C++ 编译与链接"]
    V --> Z["生成游戏包并验包"]
    I -.->|成功后供下一轮使用| W["按需保存可用结果<br/>预热写①②③ · 出包写①③④"]
    Z -.-> W
    classDef cache fill:#e1f3eb,stroke:#16705c,color:#103c32
    classDef build fill:#e6efff,stroke:#3563a5,color:#15365e
    classDef finish fill:#fff0cf,stroke:#b17717,color:#653c00
    class A,B,C,E cache
    class U,T,V build
    class S,I,Z,W finish
```

**为什么分四层？** 纹理导入依赖图片和导入设置，C# 编译依赖源码和程序集引用，Bee 负责跟踪构建任务及其依赖。若共用整个 Assets 目录的指纹，机器人只补交 Android 资源包，也会让 Windows 代码缓存失效。

| 层 | 最可能省下的工作 | 哪种修改能受益 | 去哪里验证 |
|---|---|---|---|
| ① 资源导入 | 重新解码、转换纹理和音频，重建导入结果 | 只改战斗脚本，大部分美术资源未动 | 看资源缓存恢复步骤，加上 Unity 导入和刷新耗时 |
| ② Editor DLL | 编辑器启动时重复生成未变化的托管程序集 | 只换播放图标，脚本和插件未变 | 对照启动前后的 DLL 和 Csc 编译动作 |
| ③ 工程 Bee | 重跑输入未变的编译、后处理及原生对象生成任务 | 只改一组规则，其他模块输入未变 | 看工程 Bee 恢复来源、实际启动的节点和累计任务时间 |
| ④ 机器 Bee | 重新构建引擎支持复用的组件，例如部分 libIL2CPP 产物 | 同平台、同包型再次出包，工具链和原生输入保持一致 | 看机器目录是否有内容、下次是否命中，再比较 Player 构建时间 |

**预热后为什么还要编译？** 编辑器和游戏程序（Player）使用的接口和编译宏不同。生成 APK 时，Unity 仍要检查目标代码、裁剪程序集，再由 IL2CPP 转成 C++，交给平台工具链编译、链接。后两层缓存可以复用其中部分工作。

## 🎨 实例一　换图和改代码分别影响哪些缓存

![PC 真包模式下的决斗对局回放列表](media/revgame-compile-cache-20261217/ListLive.png)

*图 1　RevGame 的 [50bcc7b4 回放改版](https://github.com/Yokino337088/RevGame/commit/50bcc7b456f7cbe078665863e6f020c92aac50a3)，Windows Editor 加载 PC 资源包，隔离样例。看左边的播放图标和中间的日期。它们在同一张卡片上，构建时却来自不同的输入。*

在大厅打开「玩家对战 → 决斗对局回放」。同一张卡片上，两处改动会触发不同的工作。

- **只换播放图标。** 覆盖 `DuelReplayRow.png` 后，Unity 要重新导入图片、更新图集和相关资源包（AssetBundle，简称 AB）。显示昵称和日期的 C# 代码仍可复用。
- **只改日期格式。** 从“年月日”改成“月日”，要重新编译生成日期字符串的脚本所在程序集，再由 Bee 检查依赖。图标无需跟着重导。

这两种情况是拆开讲的。**原提交还改了制作预制体的 Editor 脚本**，不能用来测单独换图的耗时。排查时先看提交的 Files changed，确认是否同时生成了 C# 文件。

### 🔍 只改一段界面代码，为什么不再每次预热三端？

[回忆书宽屏修复 c3a158d1](https://github.com/Yokino337088/RevGame/commit/c3a158d1) 只改了 `GameBookOpening.cs`。画面两边的山景重复，修复靠的是布局计算，图片本身没有动。旧规则看到 Unity 工程有变化，就安排三个平台各打开一次编辑器。后来即使只想打 Android 包，Windows 和 WebGL 也已经做完了准备。

| 平台 | 整个预热任务 | 其中的 Unity 导入预热步骤 |
| --- | ---: | ---: |
| Windows | 9 分 46 秒 | 7 分 29 秒 |
| Android | 4 分 53 秒 | 3 分 37 秒 |
| WebGL | 5 分 53 秒 | 4 分 18 秒 |

[旧流程的三端实测](https://github.com/Yokino337088/RevGame/actions/runs/51963137651)里，三台机器累计运行 **20 分 32 秒**。它们并行工作，最长的一项用了 **9 分 46 秒**。导入步骤还包含启动和授权。这里量到的是这次提前准备的成本，正式出包能省多少时间要另测。

把这次提交与父提交 `57c331d6` 放在同一平台和镜像下，用[项目的键计算代码](https://github.com/Yokino337088/RevGame/blob/edb9f569/tools/UnityCI/gameci_cache.py)逐层比较，三个平台得到相同的判断。

| 层 | 只改这段 C# 后 | 下一次正式出包怎么做 |
| --- | --- | --- |
| ① 资源导入 | 脚本属于 Assets，精确键变化，兼容前缀相同 | 可恢复旧导入数据库，由 Unity 复核变化。之前的图片仍有机会复用。 |
| ② Editor DLL | 源码变了，旧 DLL 不能精确命中 | 只有成功预热才单独保存此层。没有同版记录时，出包要承担必要的编辑器编译。 |
| ③ 工程 Bee | 精确键和预热候选键变化，同包型前缀相同 | 先找同平台、同包型的历史记录，再找同代码的预热记录。Bee 逐个检查依赖，复用有效节点。 |
| ④ 机器 Bee | 原生输入和环境相同，键保持一致 | 只有真正构建 Player 时才读写。C# 改动仍可能改变 IL2CPP 生成的 C++，受影响的部分要重新编译。 |

**为什么值得把编译检查和预热分开？** 假设上午连改六次界面，下午只给最后一版打 Android 包。每次编译检查都能及时发现代码错误，但前五版的 Editor DLL 都无法供第六版精确恢复。每版都预热，还要上传中间版本的缓存，占用有限的缓存空间。现在把三端提前导入留给更可能影响大量资源或构建环境的改动。

```mermaid
flowchart TD
    A["推送 main"] --> B["规范检查读取整次 Git 差异"]
    B --> C{"脚本、编译依赖或启动场景变化？"}
    C -->|是| D["Unity 编译并验证启动场景"]
    C -->|否| E["记录免编译依据"]
    B --> F{"源资源、编辑器、插件或导入环境变化？"}
    F -->|否| G["跳过三端预热"]
    F -->|是| H["三端分别查前三层精确键"]
    H -->|全部命中| I["该平台跳过导入"]
    H -->|有缺项| J["该平台导入并核对回执"]
    J --> K["矩阵成功后统一维护一次"]
```

图中两条判断独立进行。只改回忆书的布局，走 **D 和 G**。如果同一次还换了回忆书的源图，就走 **D 和 H**。单独更新平台 AB 成品仍要核验资源，跳过预热。只改脚本时，即使没有三端预热，正式出包仍要核对同一提交的编译结论。

[触发规则源码](https://github.com/Yokino337088/RevGame/blob/edb9f569/tools/UnityCI/policy_scope.py)用 Git 路径排除普通运行时 `.cs` 和 `.cs.meta`，覆盖 `GameScripts`、`Revolution/Runtime`、`Revolution.Gal/Runtime` 和 `Revolution/Generation`。只对预热判断排除三个平台的交付目录。**混合提交中只要还有一个需要预热的输入就会触发**，包括源图、材质、Shader、程序集定义、Editor 脚本、插件、Packages 和工程设置。整个 Editor 目录按可能影响导入处理，避免漏掉自定义导入器。

### 🚀 怎样减少正式出包当天的等待？

**先看离出包还有多久、准备打几次，再决定是否提前占用机器。** 图中上半段是推送时的自动判断，下半段由开发者在 Actions 里手动选择。普通编译检查负责验证代码，单平台预热负责提前准备目标平台的缓存。

```mermaid
flowchart TD
    A["推送 main"] --> B["RevGame 规范检查 · 读取整次提交差异"]
    B --> C{"编译输入变化？"}
    C -->|是| D["Unity 编译并核对启动场景"]
    C -->|否| E["记录免编译依据"]
    B --> F["按业务输入选择回归"]
    B --> G{"资源或导入环境变化？"}
    G -->|否| H["结束预热判断"]
    G -->|是| I["三端各查前三层 · 缺项才实际导入"]
    I -->|矩阵成功且至少一端完成导入| J["统一维护一次缓存"]
    D --> K["记录同一提交的检查结果"]
    E --> K
    F --> K
    K -.-> L{"开发者什么时候需要包？"}
    L -->|日常迭代| M["继续开发"]
    L -->|临时要测试包| N["直接选择目标平台测试包"]
    L -->|计划正式发布| O{"冻结版本后有空档？"}
    O -->|有且预计重复出包| P["提前只预热目标平台 · 准备①②③"]
    O -->|直接开始| Q["手动启动正式包 · 核对同一 SHA 的门禁"]
    P --> Q
    N --> R["按平台和包型恢复①②③④"]
    Q --> R
    R --> S["Unity 复核依赖 · 增量构建并验包"]
```

#### 🛠️ 场景 A · 一天连续改六次业务代码

上午依次调整玩家对战界面、AI 托管、决斗操作、角色动画、棋盘布局和屏幕适配。假如六次都只动普通业务脚本，就照常推送六次。每次都能从规范检查里看到编译结果，相关业务回归按文件选择。**六次提交都跳过三端自动预热**。其中一次如果同时换了正式图片，就单独为那次改动检查三端缓存。

#### 📱 场景 B · 现在就想拿到一个 Android 测试包

确认所选提交已有同版 Android AB，直接打开 [Android 测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml)，选 main 和需要的包型。工作流自己查四层缓存，缺哪一部分就由 Unity 补哪一部分。临时只打一次包，先串行等一轮预热会把这段等待也放进交付时间。

#### 📦 场景 C · 晚上要连续出几个正式包

最后一笔代码合入、资源回写完成后，记下准备发布的 SHA。在 [手动预热单平台缓存](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml) 点 **Run workflow**，选 main，按计划只选一个目标。利用发布前的空档运行，等实际导入回执通过，再核对正式出包时的 SHA。

| 准备交付 | 预热参数 | 正式出包入口 |
|---|---|---|
| Windows | `windows-cache` | [Windows 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-windows.yml) |
| Android | `android-cache` | [Android 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml) |
| WebGL | `webgl-cache` | [WebGL 正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-webgl.yml) |

例如周五上午只预热 Android，晚上仍要执行正式包的脚本裁剪、IL2CPP、链接和验包。若下午又改了 C#，即使第一层还能复用，第二层的精确键也会变化。**临时出包可以直接启动，重复出包才更值得提前准备**。正式包、测试包和离线变体沿用各自的工程 Bee 和机器 Bee，预热只准备前三层。

衡量影响时，选同一平台、同一包型和镜像，固定离线选项与提交。对照有无提前预热时的缓存来源、Editor 启动到脚本就绪、Player 构建时间和最终交付时间。单独记录预热用时，并控制两次试验的初始缓存，避免第一轮新写入的记录让第二轮虚快。下文的编译日志读法可以用来拆开这些时间。

[改动提交 edb9f569](https://github.com/Yokino337088/RevGame/commit/edb9f569) 的[云端运行](https://github.com/Yokino337088/RevGame/actions/runs/51967662454)只涉及 CI 脚本和说明，**1 条工作流，21 秒通过**，Unity 编译与下游分发都跳过。另用相同规则在本地重放 `c3a158d1` 的真实文件差异，得到 `unity=true`、`warm=false`。图和代码一同改变的 `8b3957de` 则同时命中编译、资源与预热。前者是云端运行记录，后两项是本地范围判断。本次尚未测量同版本正式出包的时间差。

### 🗂️ 缓存存在哪里？

**一条流水线里有四份不同的存储。** Runner 是 GitHub 分配来执行任务的机器，GameCI 在里面启动带 Unity 的容器。Runner 能保存的内容取决于容器把哪些目录映射了回来。下表对应 [公共工作流的恢复步骤](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/.github/workflows/revgame-gameci-personal-release.yml#L291-L387) 和 [保存步骤](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/.github/workflows/revgame-gameci-personal-release.yml#L592-L651)。

| 摘要里看到的层 | 实际保存位置 | 下一轮如何使用 |
|---|---|---|
| 资源导入 | 工程 Library 下的 Artifacts、ArtifactDB、SourceAssetDB | 按资源与工程环境找候选，Unity 重新核对需要导入的内容 |
| Editor DLL | 工程 Library/ScriptAssemblies | 仅成功预热可写入，只恢复精确键，避免删掉的脚本又从模糊匹配里回来 |
| 工程 Bee | 工程 Library/Bee 下的 artifacts、TundraBuildState.state 系列、tundra.digestcache | 保存构建中间文件、依赖状态和摘要，同包型可以回退。首次构建还可以利用相同编译输入的预热状态 |
| 机器 Bee | Windows 和 Android 使用工作区 `Library/bee_cache`，WebGL 使用映射用户目录下的 `.cache/unity3d/bee` | 给实际 Player 构建复用可缓存的原生组件，预热不读写此层。目录为空就不保存 |

### 🔑 哪些文件会改变缓存键？

```mermaid
flowchart TD
  A["读取提交、目标平台和镜像"] --> B["独立计算资源键与编译键"]
  B --> C{"自动预热且导入、程序集、工程 Bee 三个精确键都命中？"}
  C -->|是| D["写入跳过原因，不启动 Unity"]
  C -->|否| E["尝试恢复导入结果和精确匹配的 Editor DLL"]
  E --> F["先找本包型工程 Bee，再找同代码的预热记录"]
  F --> G{"实际构建 Player？"}
  G -->|是| H["尝试恢复机器 Bee，由 Unity 验证各编译节点"]
  G -->|否| I["执行导入探针，核对回执"]
  H --> J["核对构建报告、包型与包内资源"]
  J --> K["成功后按层保存可用缓存"]
  I --> K
```

**读核心代码时，从键的来源开始。** 打开 [gameci_cache.py 第 72 至 104 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/gameci_cache.py#L72-L104)。下面是其中的连续片段，右边是逐行阅读提示。前面的 `environment` 已经把运行系统、架构、平台、Unity 镜像、缓存代号、Packages、ProjectSettings 和构建入口纳入了指纹。

```python
tree = git_output(repo, "ls-tree", "-rz", "HEAD", "--", f"{PROJECT}/Assets")  # 读取已提交的路径和对象标识
for record in tree.split(b"\0"):  # 用零字节拆记录，文件名中有空格也不会拆坏
    if not record:  # 忽略结尾的空记录
        continue  # 不再尝试从空记录里取路径
    path = record.split(b"\t", 1)[1].lower().removesuffix(b".meta")  # 分类时让元数据跟随原文件
    if b"/streamingassets/" in path:  # 游戏携带的已发布资源另有版本检查
        continue  # 机器人只回写 AB，不改变这份编译指纹
    if path.endswith(MANAGED) or b"/analyzers/" in path or b"/plugins/" in path:  # 收集脚本、插件等
        managed.update(record + b"\0")  # 摘要中仍包含原路径和对象标识，能看到 .meta 内容变化
    if path.endswith(NATIVE) or path.endswith(b"/link.xml") or b"/webgltemplates/" in path:  # 原生与裁剪输入
        native.update(record + b"\0")  # 单独更新原生侧摘要
code = managed.hexdigest()  # 转成可放进缓存名的十六进制文本
```

**注意两处细节。** 分类时去掉 `.meta` 后缀，计算摘要时仍使用完整记录，因此修改插件的平台勾选也会影响缓存。脚本读取的是 `HEAD`，排查时要对照 Actions 的提交号。

**正式包和测试包怎么隔开？** [第 94 至 104 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/gameci_cache.py#L94-L104) 先用托管摘要生成 Editor 的候选键，再把包型、离线选项和原生摘要加入工程 Bee 的键。测试包编入自动化能力，正式 WebGL 也有自己的网页诊断入口，具体设置可查 [构建入口第 162 至 176 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/RevGameGameCiRelease.cs#L162-L176)。正式包找不到本包型记录时，可从同平台、同代码的纯导入记录起步，不能直接借测试包的 Player 对象。Android 离线封装替换的是交付副本，因此可读同一份预热 Editor DLL，包型相关的 Bee 存储各自独立。

### 🧪 第一层精确键能否跨普通脚本修改复用？（待评审）

**当前线上仍按 v3 计算。** 跳过一次自动预热只改变何时启动任务。后来点击出包，第一层仍会计算 Assets 指纹。Android 已单独排除三个平台的交付目录，Windows 和 WebGL 仍计算整棵 Assets 树。这与上文“只改平台 AB 跳过预热”是两个独立判断。

可以考虑为第一层引入独立的 v4 键。先限定在 `Assets/GameScripts`，只忽略既有普通业务 `.cs` 文件的内容摘要，保留路径、文件模式与整份 `.meta`。新增、删除、改名、GUID 变化仍改变指纹。Editor、导入器及其依赖、程序集定义、插件、框架和其他资源继续按内容计算。若编辑器工具读取某个业务类来生成资源，应把它列为导入依赖，继续跟踪内容。**目录只能筛选候选文件，无法证明代码与导入行为无关。**

| 历史改动 | 模拟第一层资源指纹 | 必须继续执行的工作 |
|---|---|---|
| `c3a158d1`、`2c7ab521` 只改既有业务脚本 | 三端分别保持原值 | 第二、三层仍读真实代码，Unity 重新检查脚本及依赖 |
| `8b3957de` 同时换正式图片 | 三端都变化 | 重导相关资源并核对图集 |
| `57def2dc` 更新 DLL | 三端都变化 | 核对插件和程序集 |
| `6a2e4f9f` 仅回写平台 AB | Android 保持原值，Windows 和 WebGL 变化 | 沿用现有平台差异及成品校验 |

这张表是对 Git 树重新计算候选摘要的结果。**精确命中只说明找到了同名归档。** 归档中的 SourceAssetDB 可能记录旧脚本，恢复后仍须让 Unity 扫描当前检出、编译变化并处理依赖。GitHub 已有缓存无法用同一个键原地覆盖，连续多次修改可能重复刷新同一批旧记录。现有兼容回退已经能借用旧资源，收益主要可能来自减少重复上传及存储，实际出包速度需要测量。[Unity 刷新机制](https://docs.unity3d.com/2022.3/Documentation/Manual/AssetDatabaseRefreshing.html) · [GitHub 缓存规则](https://docs.github.com/en/actions/reference/workflows-and-actions/dependency-caching)

若批准试验，先保留 v3 作为可回退版本。用相同基线分别测普通方法体、序列化字段、导入器依赖和换图，检查新行为、引用、导入日志、包内资源与出包耗时。验证通过前继续使用现行键。**任何引用错误、旧逻辑残留或重复刷新造成的明显减速，都应停用候选键并复查依赖。**

## ⏱️ 实例二　用编译日志判断到底省了多少时间

![PC 真包模式关闭样例再打开后的回放空页](media/revgame-compile-cache-20261217/EmptyLive.png)

*图 2　同一版回放页，关闭样例再打开，隔离目录没有存档。两张图显示不同的内容，使用的是同一版程序。画面能证明 UI 是否符合预期，不能证明有没有重编。*

回放列表为空时，先查存档目录。要确认 Unity 是否重新编译，去 [Actions](https://github.com/Yokino337088/RevGame/actions) 查对应提交的构建记录。

1. **定位任务。** 先看「RevGame 规范检查」中的编译与分发任务。触发了预热再打开「RevGame 推送后预热三端 Unity 缓存」，核对提交号和目标平台。
2. **按需手动预热。** 在 [RevGame 手动预热单平台缓存](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml) 选择 main 和 `windows-cache`、`android-cache` 或 `webgl-cache`。在[规范检查](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-policy.yml)选 `editor` 可单独验证编译和启动场景。预热不生成游戏包。
3. **确认 Unity 是否启动。** 自动预热在前三层全部精确命中时[提前结束](https://github.com/Yokino337088/RevGame/blob/588b0c08/.github/workflows/revgame-gameci-personal-release.yml#L177-L223)。手动预热默认仍执行 Unity。

4. **先读表格，再读步骤。** 「精确命中」表示找到了同名缓存。「同包型兼容回退」表示找到了这个包型的历史工程记录，需要 Unity 重新判断哪些节点有效。「同代码预热起步」表示第一次做这一包型时用上了纯导入记录。新版摘要还会区分「兼容回退」「未命中」「未执行」和「恢复异常」。遇到旧版的「无精确命中回执」，点开对应步骤核对原因。

5. **找回执。** 真正打 Player 后，查看「核验 IL2CPP、目标平台 Player 及 AB」和构建报告里的 Build ID。Android 还要看最终 APK 的签名、包名与包内资源。编译快了但验包失败，这一轮仍不具备交付条件。若缺的是新版本 AB，先等相应回写提交，再从含同版资源的提交手动启动出包。

### 📊 任务耗时和编译耗时怎么读？

```mermaid
sequenceDiagram
  participant R as Runner
  participant C as Actions 缓存
  participant U as Unity 与 Bee
  R->>R: start 记录准备起点
  R->>C: 查询和恢复各层
  C-->>R: 返回命中情况与可用文件
  R->>R: ready 记录 Editor DLL 摘要与修改时间
  R->>U: 调用 GameCI
  U-->>R: 留下编译记录，出包时另有 BuildReport
  R->>R: built 再读 DLL 并记录调用结束
  R->>R: 核验产物并恢复隔离目录
  opt 验收成功且有可保存内容
    R->>C: 显式保存所需编译缓存
  end
  R->>R: summary 写任务摘要
```

对照[统计脚本](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/compile_metrics.py#L100-L167)，`start → ready` 包含缓存查询和环境准备，`ready → built` 还可能包含拉镜像、授权和重试。`summary` 写在上传前。**比较整轮耗时要算上检出、上传成品和保存缓存。**

下面三份记录来自 Windows Editor 2022.3.15f1c1 构建 PC 资源时的同一轮 Bee 任务，仅用于演示日志读法。

| 文件 | 本轮读到什么 | 能解释什么 |
|---|---|---|
| Editor.log | Tundra build success，93.55 秒，514 项更新，617 项评估 | 该轮 Bee 构建经过的时间 |
| Library/Bee/tundra.log.json | ScriptAssembliesAndTypeDB，46 个 Csc 动作、36 个 IL 后处理动作 | 日志里启动了哪些工作 |
| Library/Bee/fullprofile.json | Csc 任务累计 280.725 秒，IL 后处理累计 455.259 秒 | 多个线程上的任务持续时间之和 |

**为什么实际只过了 93.55 秒，Csc 却累计了 280.725 秒？** 多个编译任务并行执行，时间会重叠。617 项评估还包括复制文件、生成响应文件等工作，不能用 617 减 514 推算程序集缓存命中数。

从 [compile_metrics.py 第 35 至 85 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/compile_metrics.py#L35-L85) 可以核对下面几条语句。这里拆开讲解，省略了读取文件与处理异常的外层代码。

```python
if event.get("msg") == "runNodeAction":  # 只数启动记录，排队、完成回执不再各数一次
    command = event.get("annotation", "").split()  # 例如 Csc 后面跟着程序集路径
    if command:  # 跳过缺少动作名的记录
        counts[command[0].lower()] += 1  # 按动作类别计数，不把它说成独立 DLL 数

if event.get("ph") == "X" and "dur" in event:  # 在另一份跟踪里只取有持续时间的完整事件
    totals[event["name"].lower()] += event["dur"]  # 保留微秒，最后除以一百万换算成秒
```

Unity 可能多次调用 Bee，后一次会覆盖部分日志。**摘要中的破折号表示没有可用读数。** 可能是阶段未执行、文件缺失或超出读取预算，不能当成零。

### 🧪 怎样做对照实验？

**怎么做一次公平的对照？** 固定提交、平台、包型、镜像和 Android 离线选项。先记录一次没有编译缓存的任务，再记录一次写入和一次恢复，尤其别把首次上传的代价漏掉。若维护者需要严格比较，可以在仓库 Settings → Secrets and variables → Actions → Variables 下设置下面的仓库变量。变量影响后续使用公共工作流的任务，先和正在出包的人协调。日常查看摘要无需操作这些开关。

| 变量 | 怎么用 | 怎样恢复 |
|---|---|---|
| `REVGAME_DISABLE_COMPILE_CACHE` | 设为 `true`，跳过 Editor DLL、工程 Bee、机器 Bee 的跨任务复用。资源导入缓存仍可用，不能把这轮叫作完全冷启动 | 删除该变量或改回 `false` |
| `REVGAME_CACHE_EPOCH` | 填一个新的代号，例如 `board-study-01`，让这三层从新的一组键开始。保持代号不变再测恢复 | 需要回到原组时恢复原值；旧缓存可能已被淘汰 |

遇到机器 Bee 一直没有可归档内容时，查 [固定版本 GameCI 的容器映射](https://github.com/game-ci/unity-builder/blob/adaf7cd8f42fd48fbbf2d4f5f67ca30d87f819f1/src/model/docker.ts#L76-L142)。Windows 和 Android Player 都显式设置 `BEE_CACHE_DIRECTORY`。WebGL 仍从映射到容器 `/root` 的 `_github_home` 读取 `.cache/unity3d/bee`。如果镜像改变用户目录或覆盖环境变量，先查实际落点和读写权限，**不要把整个用户目录、签名文件、Gradle 工程或最终游戏包加进缓存**。这套机制必须允许一次缓存未命中，不能用旧成品来填补新构建的失败。

<a name="android-cache-case"></a>

## 📱 实例三　Android 预热过了，怎么还在导入昨天的图片？

打开 [Android 测试包任务](https://github.com/Yokino337088/RevGame/actions/runs/50284583681/job/155099400650)，展开「激活个人版并使用现有 AB 构建 Player」。现场截图里这一步已经跑了 **55 分 38 秒**，日志还在逐张处理棋子、Boss 和剧情背景。搜 `Start importing` 就能定位到这一段。比如 `HeartPeakReturn.png` 那一次用了 2.489 秒。这个数只对应一张图，不能拿它乘以全部图片数量。

**已经有 AB，为什么还会导图？** 游戏运行时读取 AB，编辑器打开工程时仍要核对源文件、导入设置和本机导入结果。两者分别存储。

### ⏳ 先把计时器对齐

下表只计算同名 GameCI 步骤从开始到结束的时间，包含启动、授权、导入和构建。日期按北京时间记录。

| Android 包型 | 2026 年 12 月 17 日 | 12 月 18 日 | 能得出的结论 |
|---|---|---|---|
| 正式包 | [45 分 25 秒](https://github.com/Yokino337088/RevGame/actions/runs/50062494196/job/154336898169) | [56 分 05 秒](https://github.com/Yokino337088/RevGame/actions/runs/50284583681/job/155099400527) | 两次都成功，后一次多用 10 分 40 秒，约 23.5% |
| 测试包 | [44 分 39 秒](https://github.com/Yokino337088/RevGame/actions/runs/50062494196/job/154336898534) | [71 分 51 秒时取消](https://github.com/Yokino337088/RevGame/actions/runs/50284583681/job/155099400650) | 55 分 38 秒是中途读数，取消时也没有得到完整构建耗时 |

两次运行的提交分别为 `588b0c08` 和 `7fbf2937`，都早于下面的修复。源码、资源和云端机器负载可能不同。**这组记录证明正式包变慢了，不能把多出的 640 秒全部算给缓存，也不能拿它当修复后节省的时间。**

### 🔍 第一层为什么借不到预热结果

旧版把 `-offline-v1` 拼进了导入缓存的镜像标识。预热没有这个尾巴，离线包有。即使底下跑着相同的 Android 编辑器，两边拿着不同的名字去查缓存。打开「复用本平台 Unity 资源导入缓存」看到绿色对勾，只能说明查询步骤执行成功。

按当时保存的缓存清单重算 `7fbf2937` 的键，限定同一分支、缓存版本和任务恢复前已创建的记录。旧离线前缀与同版普通资源各有 **0 份**候选，放宽到同镜像、同工程配置后有 **7 份**。清单只能说明哪些记录可选，无法证明该任务实际下载了哪一份。

[第一次修复 d3656472](https://github.com/Yokino337088/RevGame/commit/d3656472) 增加兼容回退。[第二次修复 f9058f57](https://github.com/Yokino337088/RevGame/commit/f9058f57) 让预热和出包从一开始就查同一个导入键。下图只画 Android Player 的第一层。

```mermaid
flowchart TD
    A["Android Player"] --> B{"找到预热共用的精确键？"}
    B -->|是| C["恢复一份导入缓存"]
    B -->|否| D["依次查同版资源、旧离线前缀、普通兼容前缀、旧版迁移键"]
    D -->|有候选| C
    D -->|都没有| E["冷启动导入"]
    C --> F["Unity 核对文件和导入设置，按需重做"]
    E --> G["继续构建并验证 APK"]
    F --> G
```

对照 [RevGame 的导入键计算](https://github.com/Yokino337088/RevGame/blob/f9058f57/tools/UnityCI/gameci_cache.py#L45-L81) 和 [恢复顺序](https://github.com/Yokino337088/RevGame/blob/f9058f57/.github/workflows/revgame-gameci-personal-release.yml#L302-L326)，下面把分散在函数里的关键判断简化成一段示例。

```python
# 先记住旧离线标识，迁移期仍能找到过去存下来的候选。
offline_context = context if android and image.endswith("-offline-v1") else ""
# 只在 Android 导入层去掉这个尾巴，保留真实镜像摘要和平台。
if android:
    context = context.removesuffix("-offline-v1")
# 同一资源版本可以按前缀找到 AB 任务的记录，精确键仍区分 AB 与 Player 入口。
same_assets = f"{prefix}{assets}-" if android else ""
```

**机器人回写 AB 会让导入缓存失效吗？** Android 导入指纹已排除 `StreamingAssets` 下的 PC、Android、WebGL 发布目录及对应目录元数据。只回写这些产物时，导入键不变。改公共配置或源贴图时，导入键仍会变。

### 📦 压缩自动开启，编译结果怎样分开

在 [测试包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-test-android.yml)、[正式包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-android.yml) 或 [全平台总出包](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-bundle-release.yml) 选择包含修复的 main 发起新运行即可。界面已移除旧勾选项。[共享流程](https://github.com/Yokino337088/RevGame/blob/f9058f57/.github/workflows/revgame-gameci-personal-release.yml#L144-L168) 只给实际 Android Player 传入 `--offline`。预热和自动补 AB 不做这次压缩。要确认 APK 最终用了压缩副本，继续查逐包还原结果、节省字节数和回退警告。[候选生成及复核](https://github.com/Yokino337088/RevGame/blob/f9058f57/tools/UnityCI/offline_delivery.py#L15-L44)

- **第二层**只读相同托管编译输入的 Editor DLL。测试包的自动化宏在构建 Player 时加入，不需要为它再存一份相同的预热 DLL。
- **第三层**先查本包型精确键，再查同包型历史记录，最后尝试相同代码的预热记录。正式包用 `official-lzma`，测试包用 `test-lzma`，两者都能从 `import-standard` 起步。[编译键与预热来源](https://github.com/Yokino337088/RevGame/blob/f9058f57/tools/UnityCI/gameci_cache.py#L91-L144)
- **第四层**在 12 月 18 日成功的正式包里，「保存有实际产物的机器 Bee 缓存」被跳过了。仅凭跳过不能确定目录为空，精确命中后也无需重存。现在[容器启动脚本](https://github.com/Yokino337088/RevGame/blob/f9058f57/.github/workflows/revgame-gameci-personal-release.yml#L398-L408) 显式把机器 Bee 指向工作区 `Library/bee_cache`。Actions 在同一位置恢复、收回目录权限并检查内容。下次排查先看是否精确命中，再看目录有没有可归档文件和权限步骤是否成功。

### ✅ 下一轮怎样判断真的快了

1. **先确认能复用。** 找同一提交的 Android 自动或手动预热，确认导入、Editor DLL 和工程 Bee 已写入或精确命中。若只回写了平台 AB，也可比较回写前后的导入键。首次迁移可能先走兼容回退。
2. **再做同条件比较。** 用同一提交、同一包型、相同镜像连续两次成功构建。记录四层摘要、缓存准备时间、GameCI 步骤时间、BuildReport 的 Player 时间和整项任务耗时。把取消、重试和排队单独标出。正式包与测试包不能互作冷热对照。
3. **看时间花在哪里。** 如果 GameCI 变慢而 BuildReport 基本不变，回看镜像拉取、授权、导入和构建前准备。如果 Player 本身也变慢，再对照 Bee 动作、IL2CPP 和 Gradle 日志。并行节点耗时不能直接相加当作用户等待时间。
4. **最后核对成品。** 检查离线资源还原、签名和 APK 验收。缓存下载与保存也要花时间。只有成品验收通过、相同条件下总等待时间确实减少，才能报告加速幅度。

本次本地通过 49 项发布工具测试和 12 种工作流条件组合检查，并用实际仓库确认了预热、正式包和测试包的导入键与 Editor DLL 键相同、两种 Player 的 Bee 键分离。[回归用例](https://github.com/Yokino337088/RevGame/blob/f9058f57/tools/UnityCI/test_release_gameci_cache.py) 覆盖了平台 AB 回写、公共配置变化和换图。**截至本次记录，尚无修复后两次同条件云端 APK 构建的实测提速数据。**

[继续读旧版导入缓存与实际案例](https://github.com/Yokino337088/RevGame/wiki/怎样让下一次云端出包更快) · [回《构建》目录](https://github.com/Yokino337088/RevGame/wiki/构建)
