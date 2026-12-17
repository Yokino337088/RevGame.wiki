[回到《构建》](https://github.com/Yokino337088/RevGame/wiki/构建) · [云端出包入门](https://github.com/Yokino337088/RevGame/wiki/GitHub云端怎样把RevGame打成游戏包) · [本次改造 588b0c08](https://github.com/Yokino337088/RevGame/commit/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48)

**换一张普通 UI 贴图，Unity 要重新处理这张图，但没必要因此把所有 C# 脚本再编一轮。** RevGame 把资源导入、编辑器程序集、工程编译状态和机器级编译产物分开保存。下一台构建机器可以取回仍然适用的那几份结果，再由 Unity 检查哪些工作确实需要重做。

## 四层增量构建缓存架构图

**从上往下读实线，沿虚线看下次能复用什么。** Windows、Android、WebGL 各自走一遍图中的流程，互相不借用平台产物。四层都给 Unity 提供输入，可以分别命中。比如图片变化后，第一层需要更新，第二、三层仍可能精确命中。

```mermaid
flowchart TB
    P["推送 main · 自动预热三端"] --> K["各平台独立计算指纹<br/>源码、资源、配置、Unity 镜像"]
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

**为什么要分四层？** 它们失效的原因不同。图片导入器关心纹理内容，C# 编译器关心源码和程序集引用，负责安排构建任务的 Bee 还要知道旧对象如何生成、依赖了谁。如果四者共用整个 Assets 目录的指纹，机器人只补交了 Android 资源包，Windows 的代码缓存也会跟着换名字。分开计算后，资源照常更新，代码仍有机会直接找到上次结果。

| 层 | 最可能省下的工作 | 哪种修改能受益 | 去哪里验证 |
|---|---|---|---|
| ① 资源导入 | 重新解码、转换纹理和音频，重建导入结果 | 只改战斗脚本，大部分美术资源未动 | 看资源缓存恢复步骤，加上 Unity 导入和刷新耗时 |
| ② Editor DLL | 编辑器启动时重复生成未变化的托管程序集 | 只换播放图标，脚本和插件未变 | 对照启动前后的 DLL 和 Csc 编译动作 |
| ③ 工程 Bee | 重跑输入未变的编译、后处理及原生对象生成任务 | 只改一组规则，其他模块输入未变 | 看工程 Bee 恢复来源、实际启动的节点和累计任务时间 |
| ④ 机器 Bee | 重新构建引擎支持复用的组件，例如部分 libIL2CPP 产物 | 同平台、同包型再次出包，工具链和原生输入保持一致 | 看机器目录是否有内容、下次是否命中，再比较 Player 构建时间 |

**为什么不能把 Editor DLL 直接塞进 APK？** 编辑器要加载制作工具，手机要运行游戏，两边可用的接口和编译宏不同。即使编辑器秒开，实际出包仍要检查目标代码、裁剪、转换、链接和签名。图里的 IL2CPP 和 C++ 是构建阶段，工程 Bee 与机器 Bee 可以帮它们复用部分工作。项目没有另外承诺整套 C++ 输出可以原封不动地跨平台搬运。

**举一个容易误读的例子。** 周一，Android 预热成功写入前三层。周二，只换普通回放图标，资源键变化，自动预热会启动 Unity 处理图片。这时即使工程 Bee 精确命中，也要核对导入结果。周三，第一次手动构建 Android 正式包，工程 Bee 可以从相同代码的预热记录起步，机器 Bee 可能还是空的。等下一次同条件出包，才适合观察第四层有没有省时间。**只跑预热，不能验证 APK 提速。**

**怎么算真正节省的时间？** 先比较同一提交、平台和包型的完整任务时长，再用下方的分阶段记录解释差异。例如少编译了 90 秒，恢复和保存缓存多花了 30 秒，其他步骤相同且这些时间没有重叠，维护者实际少等 60 秒。这是算例。本文后面的 93.55 秒来自本机旧日志，不能当成本次云端改造的节省量。


**先学会找答案。** 打开 [RevGame 的 Actions](https://github.com/Yokino337088/RevGame/actions)，按提交号找到「RevGame 推送后预热三端 Unity 缓存」。点进一次运行，打开 **Summary（摘要）**。找「Unity 编译缓存 · android / import」。想看 Windows 或 WebGL，就看同名的另一张表。如果只有一行提示三个缓存都已就绪，说明这次自动预热直接跳过了 Unity，去找一次实际启动过 Unity 的运行。

第一次读，只问三个问题。**这台机器拿回了什么？Unity 还做了哪些编译？人从点击到拿到游戏，究竟等了多久？** 它们分别要看缓存表、Bee 记录和 Actions 任务时间。只读一行 Cache hit 就宣布游戏快了十分钟，很容易把电脑的工作量算成自己的等候时间。

## 实例一　换图和改代码分别影响哪些缓存

![PC 真包模式下的决斗对局回放列表](media/revgame-compile-cache-20261217/ListLive.png)

*图 1　RevGame 的 [50bcc7b4 回放改版](https://github.com/Yokino337088/RevGame/commit/50bcc7b456f7cbe078665863e6f020c92aac50a3)，Windows Editor 加载 PC 资源包，隔离样例。看左边的播放图标和中间的日期。它们在同一张卡片上，构建时却来自不同的输入。*

在游戏大厅点「玩家对战」，再点「决斗对局回放」。假设美术同学只把播放三角从浅黄改成金黄，覆盖原来的 `DuelReplayRow.png`。图片要重新导入，图集和有关的 AssetBundle（下文简称 AB，也就是给游戏加载的资源包）要更新。显示双方昵称、格式化时间的 C# 代码一行没动。现在换一道题，如果把日期格式从年月日改成月日，就该查生成日期字符串的脚本，光换背景图解决不了。

这里用的是**两个单独假设**。当时真实提交还改了制作预制体的 Editor 脚本，不能拿那笔混合提交充当只换图片的性能实验。想把问题查清楚，第一步就是去提交的 Files changed 看清实际改了哪些文件。这也解释了为什么有时美术说只换了一张图，流水线却看见了刚生成的一份 C# 常量文件。

**“没有调查，没有发言权”**。先拆开这两个肉眼看起来一样的修改，再看旧流程干了什么。Git 给目录里的文件名和内容算出一个能代表整棵目录的标识。以前工程 Bee 缓存的精确名称借用了资源导入键，里面包含整个 Assets 目录的标识。换一张图、机器人补交另一个平台的 AB，都会改变它。旧流程还有按前缀找历史缓存的机会，所以精确键改变也不意味着一定从头编译。问题是明明代码相同，机器却得先从一批较宽泛的历史记录里挑候选。

**DLL 到底是什么？** 把一组 C# 源文件交给编译器，生成的托管程序集通常以 `.dll` 结尾。项目里的 `.asmdef` 文件规定哪些代码放在一起，以及它可以引用谁。Editor 要先加载工具脚本才能运行出包入口，之后才给玩家的程序编译目标平台所需的代码。项目里还有一个同样以 DLL 结尾的 Windows 原生决斗库，它由 C++ 工具链生成，有自己的回执。两者不能互相代替。

如果把编辑器编出来的同名 DLL 再扔进 Assets/Plugins，原来的源码还在，Unity 可能看到两个相同名字的程序集。即使引用恰巧能解开，Editor 里能调用的编辑器接口也未必能装进手机。RevGame 这次把可再生的结果留在 **GitHub Actions Cache** 里，源码、程序集定义和资源版本仍由 Git 管理。临时机器没拿到缓存时，仍能从本次检出的源码构建。

**一条流水线里有四份不同的存储。** Runner 是 GitHub 分配来执行任务的机器，GameCI 在里面启动带 Unity 的容器。Runner 能保存的内容取决于容器把哪些目录映射了回来。下表对应 [公共工作流的恢复步骤](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/.github/workflows/revgame-gameci-personal-release.yml#L291-L387) 和 [保存步骤](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/.github/workflows/revgame-gameci-personal-release.yml#L592-L651)。

| 摘要里看到的层 | 实际保存位置 | 下一轮如何使用 |
|---|---|---|
| 资源导入 | 工程 Library 下的 Artifacts、ArtifactDB、SourceAssetDB | 按资源与工程环境找候选，Unity 重新核对需要导入的内容 |
| Editor DLL | 工程 Library/ScriptAssemblies | 仅成功预热可写入，只恢复精确键，避免删掉的脚本又从模糊匹配里回来 |
| 工程 Bee | 工程 Library/Bee 下的 artifacts、TundraBuildState.state 系列、tundra.digestcache | 保存构建中间文件、依赖状态和摘要，同包型可以回退。首次构建还可以利用相同编译输入的预热状态 |
| 机器 Bee | Windows 工作区 Library/bee_cache，Linux 映射的用户目录下 .cache/unity3d/bee | 给实际 Player 构建复用可缓存的原生组件，预热不读写此层。目录为空就不保存 |

Bee 是 Unity 用来安排构建工作的工具。可以把它理解成一张待办清单，里面写着“这组脚本要生成哪个 DLL”“这份对象文件依赖哪些输入”。流水线挑到一份历史记录后，**最终哪些任务还要做，由 Unity 和 Bee 结合本轮输入判断**。即便 C# 程序集能复用，Unity 仍可能根据场景引用裁剪代码，随后 IL2CPP 把托管代码转换成 C++，平台编译器再生成手机、电脑或者浏览器能执行的结果。机器缓存能否复用 libIL2CPP 等组件，取决于引擎实际产生的数据。[Unity 增量构建说明](https://docs.unity3d.com/2022.3/Documentation/Manual/incremental-build-pipeline.html) · [IL2CPP 各阶段](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)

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

这里有两个新手很容易看漏的细节。第一，去掉文件名结尾的 `.meta` 只发生在分类时。真正加入摘要的是完整记录，所以插件平台勾选改了，哪怕插件二进制没变也会影响缓存。第二，代码读的是 HEAD，表示本轮固定的提交。你在电脑上保存了一个脚本却没提交，GitHub 的机器看不到它。测试时先对照 Actions 页面上的提交号，能少查很多冤枉问题。

**正式包和测试包怎么隔开？** [第 94 至 104 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/gameci_cache.py#L94-L104) 先用托管摘要生成 Editor 的候选键，再把包型、离线选项和原生摘要加入工程 Bee 的键。测试包编入自动化能力，正式 WebGL 也有自己的网页诊断入口，具体设置可查 [构建入口第 162 至 176 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/RevGameGameCiRelease.cs#L162-L176)。正式包找不到本包型记录时，可从同平台、同代码的纯导入记录起步，不能直接借测试包的 Player 对象。Android 离线封装替换的是交付副本，因此可读同一份预热 Editor DLL，包型相关的 Bee 存储各自独立。

## 实例二　用编译日志判断到底省了多少时间

![PC 真包模式关闭样例再打开后的回放空页](media/revgame-compile-cache-20261217/EmptyLive.png)

*图 2　同一版回放页，关闭样例再打开，隔离目录没有存档。两张图显示不同的内容，使用的是同一版程序。画面能证明 UI 是否符合预期，不能证明有没有重编。*

**“通过实践而发现真理”**。遇到图二先别清缓存。列表消失可能只是当前回放目录没有数据。想查界面改动有没有生效，先看是不是同一份存档、同一平台、同一份 AB。想查编译有没有省时间，则要打开运行记录，把下面几步走一遍。没有发布权限的同学直接读已有记录即可。

1. **先找同一个提交。** 在 Actions 点开「RevGame 推送后预热三端 Unity 缓存」，看运行标题旁边的短提交号，进入对应平台的任务。不要把 Windows 和 Android 的时间直接相减，它们使用不同的镜像、工具链和 Runner。
2. **想主动预热时，只运行预热。** 有权限的维护者可以打开 [RevGame Unity 编译检查](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-gameci-personal-smoke.yml)，点 Run workflow，选择 main。下拉项 `editor` 用于普通导入验证，另外三个选项 `windows-cache`、`android-cache`、`webgl-cache` 才会进入这篇介绍的公共流程。以 Android 为例，选择 `android-cache`，检查提交号后运行。它会占用 Runner 和 Unity 授权，但不会生成 APK，更不会公开 Release。
3. **看自动跳过的条件。** main 推送触发的预热会查资源导入、Editor DLL、工程 Bee 三层。全部精确命中时会提前结束。手动预热默认不走这个快捷出口，因此可以在同一提交上重新观察 Unity 的实际执行。机器 Bee 给 Player 使用，不能把没有 APK 的预热统计当成完整安卓出包的结果。[预热探测与跳过条件](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/.github/workflows/revgame-gameci-personal-release.yml#L177-L223)
4. **先读表格，再读步骤。** 「精确命中」表示找到了同名缓存。「同包型兼容回退」表示找到了这个包型的历史工程记录，需要 Unity 重新判断哪些节点有效。「同代码预热起步」表示第一次做这一包型时用上了纯导入记录。「无精确命中回执」也可能来自跳过、服务异常或没有返回结果，点开相应恢复步骤看具体原因。
5. **找回执。** 真正打 Player 后，查看「核验 IL2CPP、目标平台 Player 及 AB」和构建报告里的 Build ID。Android 还要看最终 APK 的签名、包名与包内资源。编译快了但验包失败，这一轮仍不具备交付条件。若缺的是新版本 AB，先等相应回写提交，再从含同版资源的提交手动启动出包。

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

读图时把几个时间点和 [统计脚本第 100 行起](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/compile_metrics.py#L100-L167) 对上。`start` 在资源准备之后，`ready` 在启动 GameCI 之前。两者之差还包括缓存查询、环境和容器准备。`built` 在 GameCI 返回后记录，期间可能拉镜像、激活许可证或重试。`summary` 写在上传游戏包之前。**Actions 整个任务的耗时还包括检出、上传成品、作业结束时自动保存导入缓存等工作。** 有时编译确实少做了，下载一个很大的缓存却把省下来的时间花光了。最后要看整轮耗时。

**看一份有数字的真实例子。** 这次从原工程既有的 Windows Editor 2022.3.15f1c1 记录中读取了 PC 资源构建期间的一次脚本和类型信息生成。下面是同一轮留下的三个观察窗口。它们用于说明怎样读数，云端 GameCI 用的是 2022.3.15f1，不能把这组数填进云端改造前后成绩表。

| 文件 | 本轮读到什么 | 能解释什么 |
|---|---|---|
| Editor.log | Tundra build success，93.55 秒，514 项更新，617 项评估 | 该轮 Bee 构建经过的时间 |
| Library/Bee/tundra.log.json | ScriptAssembliesAndTypeDB，46 个 Csc 动作、36 个 IL 后处理动作 | 日志里启动了哪些工作 |
| Library/Bee/fullprofile.json | Csc 任务累计 280.725 秒，IL 后处理累计 455.259 秒 | 多个线程上的任务持续时间之和 |

**为什么 93.55 秒能做完累计 280.725 秒的编译？** 想象三个人同时各干十分钟，钟表走了十分钟，账本上却能记三十人分钟。编译器的并行任务也会重叠。一条动作可能还包含等待，所以不能把这些数字当成 CPU 使用时间。更不能把三列相加，或者用 617 减 514 后宣布这是程序集缓存命中数。那 617 项中还包括复制文件、生成响应文件等其它工作。

从 [compile_metrics.py 第 35 至 85 行](https://github.com/Yokino337088/RevGame/blob/588b0c0827a4ffcaf18f949e8e81bf4b6dd37a48/tools/UnityCI/compile_metrics.py#L35-L85) 可以核对下面几条语句。这里拆开讲解，省略了读取文件与处理异常的外层代码。

```python
if event.get("msg") == "runNodeAction":  # 只数启动记录，排队、完成回执不再各数一次
    command = event.get("annotation", "").split()  # 例如 Csc 后面跟着程序集路径
    if command:  # 跳过缺少动作名的记录
        counts[command[0].lower()] += 1  # 按动作类别计数，不把它说成独立 DLL 数

if event.get("ph") == "X" and "dur" in event:  # 在另一份跟踪里只取有持续时间的完整事件
    totals[event["name"].lower()] += event["dur"]  # 保留微秒，最后除以一百万换算成秒
```

这里的 Csc 是 C# 编译器动作。Unity 一次运行可能多次调用 Bee，后一次会覆盖部分文件。**摘要只能描述最后保留下来的记录。** 某行是破折号，可能是这个阶段没有运行、名称无法识别、文件缺失，或者跟踪文件超过读取预算。看到破折号不要填成零。Editor DLL 前后内容摘要和修改时间都没变，也只能说明该文件在两次采样间看起来没有变化。别用这个数字算命中率。

**怎么做一次公平的对照？** 固定提交、平台、包型、镜像和 Android 离线选项。先记录一次没有编译缓存的任务，再记录一次写入和一次恢复，尤其别把首次上传的代价漏掉。若维护者需要严格比较，可以在仓库 Settings → Secrets and variables → Actions → Variables 下设置下面的仓库变量。变量影响后续使用公共工作流的任务，先和正在出包的人协调。日常查看摘要无需操作这些开关。

| 变量 | 怎么用 | 怎样恢复 |
|---|---|---|
| `REVGAME_DISABLE_COMPILE_CACHE` | 设为 `true`，跳过 Editor DLL、工程 Bee、机器 Bee 的跨任务复用。资源导入缓存仍可用，不能把这轮叫作完全冷启动 | 删除该变量或改回 `false` |
| `REVGAME_CACHE_EPOCH` | 填一个新的代号，例如 `board-study-01`，让这三层从新的一组键开始。保持代号不变再测恢复 | 需要回到原组时恢复原值；旧缓存可能已被淘汰 |

在同一提交上先比较稳定性，再分开做两次修改。一次只改普通 UI 图片，一次只改一段 C# 方法。每次记下提交号、Runner、包型、缓存命中、恢复用时、Csc 动作、BuildReport 秒数、整轮时间和验包结论。每种条件尽量留多轮，比较中位数，把重试、排队或异常下载单独注明。**只看测试包和正式包之间的时间差，不能推算缓存收益。** 真正游戏出包依旧由维护者手动选择，本篇不要求为了读懂缓存去发一次正式版。

遇到机器 Bee 一直没有可归档内容时，查 [固定版本 GameCI 的容器映射](https://github.com/game-ci/unity-builder/blob/adaf7cd8f42fd48fbbf2d4f5f67ca30d87f819f1/src/model/docker.ts#L76-L142)。Windows 显式设置 `BEE_CACHE_DIRECTORY`，Linux 把 Runner 临时目录下的 `_github_home` 挂到容器的 `/root`。本项目查找 Linux 默认的 `.cache/unity3d/bee` 子目录。如果镜像改变用户目录或覆盖环境变量，先查实际落点和读写权限，**不要把整个用户目录、签名文件、Gradle 工程或最终游戏包加进缓存**。这套机制必须允许一次缓存未命中，不能用旧成品来填补新构建的失败。

**把经验带到下一个项目。** 先选一个你能在游戏中指出来的变化，找到它对应的源文件。再查究竟是哪一层根据这个文件换了缓存键，接着看引擎实际执行的任务，最后用同条件的整轮时间和游戏结果判断是否值得保留。当前版本已经能记录这些观察值，实际三端节省多少时间仍需新工作流跑出可比数据。把实测和预期分开写，下一位接手的人才能复现你的结论。

[继续读旧版导入缓存与实际案例](https://github.com/Yokino337088/RevGame/wiki/怎样让下一次云端出包更快) · [回《构建》目录](https://github.com/Yokino337088/RevGame/wiki/构建)
