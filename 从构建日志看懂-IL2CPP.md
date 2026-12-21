⚙️ **【人话版摘要】**

### ❓ 核心问题：同样写 C#，为什么客户端要编 C++，服务端带着 DLL 就能跑？

**判断一段 C# 怎么执行，先问谁把它编成目标代码，再问这一步发生在出包时还是运行时。** RevGame 的 Windows 客户端和服务端都有 EXE，两边也都有 DLL，执行路径却完全不同。

- **Mono** 在 Unity 桌面编辑器里按需编译方法。改完落子规则，进入 Play 就能试。
- **IL2CPP** 在出包时把中间语言（IL）转成 C++，平台工具再编成原生代码或 WebAssembly。RevGame 的安卓、Windows、WebGL 正式客户端都走这条路。
- **CoreCLR** 是本次 RevGame 服务端随包携带的 .NET 运行时。它能在进程运行期间把 IL 编成机器码，还能为频繁执行的方法重新生成优化代码。

**编辑器里能跑，只证明这条逻辑在编辑器环境下成立。** 要判断正式包能否执行，还得看构建时保留了哪些代码、目标平台允许运行时做什么。

---

## 🔬 第一处分叉：谁把落子规则变成可执行代码？

以“判断交叉点是否已有棋子”为例。假设把同一个判断分别放进三个环境，C# 编译器都会先生成 IL。**即时编译（JIT）**把生成机器码的工作留到程序运行时，**提前编译（AOT）**把这一步移到发布前。图中比较的是执行机制，三个环境各自编译自己的工程。

```mermaid
flowchart TD
    A["C# 源码<br/>判断交叉点是否已占用"] --> B["Roslyn 编译器<br/>源码 → 带 IL 的程序集"]
    B --> M["Unity 编辑器 · Mono<br/>加载托管 DLL"]
    B --> I["RevGame 客户端 · IL2CPP<br/>UnityLinker 裁剪程序集"]
    B --> C["服务端 · CoreCLR<br/>随包发布 DLL 和运行时"]
    M --> M1["运行时 · Mono JIT<br/>按需将方法 IL 编成机器码"]
    M1 --> M2["后续调用<br/>复用已编译的机器码"]
    I --> I1["构建时 · IL2CPP<br/>保留的 IL → C++"]
    I1 --> I2["构建时 · 平台工具链<br/>C++ → 原生代码或 Wasm"]
    I2 --> I3["运行时 · Unity Player<br/>执行已发布的游戏逻辑"]
    C --> C1["进程启动 · .NET 宿主<br/>加载 CoreCLR 和程序集"]
    C1 --> C2["运行时 · RyuJIT<br/>按需编译 IL 方法"]
    C2 --> C3["分层编译开启时<br/>热点方法可换用优化代码"]
    style M1 fill:#c9ebfa,stroke:#24759a,color:#12364a
    style I1 fill:#ffe3af,stroke:#ad6100,color:#332000
    style I2 fill:#ffe3af,stroke:#ad6100,color:#332000
    style C2 fill:#c9ebfa,stroke:#24759a,color:#12364a
```

**蓝框是进程运行期间的编译，橙框是出包期间的编译。** 第一次判断棋位和第一万次判断棋位，区别就藏在这里。

| 追问 | Mono · Unity 桌面编辑器 | IL2CPP · 三端客户端 | CoreCLR · RevGame 服务端 |
|---|---|---|---|
| 第一次走到这个方法会怎样？ | 若尚未编译，Mono 可按需生成机器码。 | 构建时已生成目标代码，首次调用仍可能触发类型初始化。 | 对尚无可用机器码的 IL 方法，运行时调用 JIT 编译器。 |
| 调用一万次就编译一万次吗？ | 同一加载周期内通常复用已编译代码。 | 重复调用已有代码。浏览器另行编译或优化 Wasm。 | 通常复用代码。开启分层编译后，热点方法可能被重新优化。 |
| 改一行规则，时间花在哪？ | 重新编译受影响的程序集并重载脚本。 | 除 C# 编译外，还可能触发重新裁剪、C++ 转译、原生编译和链接。 | 常规发布要重新生成业务程序集，部署后由进程加载，通常无需为业务代码编译 C++。 |
| 谁管对象和内存？ | Unity 的 Mono 运行时与垃圾回收器。 | IL2CPP 运行时仍提供对象管理、类型信息和垃圾回收。 | CoreCLR 及其垃圾回收器。 |

**JIT、AOT 描述编译时机，Mono、CoreCLR 是运行时，IL2CPP 是 Unity 的脚本后端，包含转译工具和运行时支持。** Mono 也有 AOT 模式，CoreCLR 也能加载含预编译代码的 [ReadyToRun 程序集](https://learn.microsoft.com/en-us/dotnet/core/deploying/ready-to-run)。上表限定在本文场景。[微软的分层编译说明](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/compilation)解释了快速生成首版代码与后台优化的分工。

### 🧾 把两个 Windows 包拆开，哪条证据最硬？

本轮[客户端流水线固定使用 Unity 2022.3.15f1](https://github.com/Yokino337088/RevGame/blob/f9058f57377f0545904a129cd9d1cf9b8de0738c/.github/workflows/revgame-gameci-personal-release.yml#L463)。[该版本的 Unity 手册](https://docs.unity3d.com/2022.3/Documentation/Manual/scripting-backends.html)列出 Mono 和 IL2CPP 两种脚本后端，具体可选项受目标平台限制。**在这个版本的 Player Settings 里找不到第三个 CoreCLR 选项。** 服务端有自己的工程和发布命令。

| 同一次发布的证据 | 能下什么结论 |
|---|---|
| [客户端日志](https://github.com/Yokino337088/RevGame/actions/runs/50296458891/job/155139574567)出现 `Link_Win64_VS2022 …/GameAssembly.dll` | 链接器产出的是 x64 原生动态库。它和 C# 编译器产出的 `RevGame.Runtime.dll` **扩展名相同，内容和加载方式不同**。 |
| [服务端日志](https://github.com/Yokino337088/RevGame/actions/runs/50296458891/job/155139573463)在 12:37:14 执行 `dotnet publish … --self-contained true`，12:37:44 输出 `net10.0/win-x64/Main.dll` | 自包含发布把所需的 .NET 运行时一起交给服务器。**免装 .NET 和免除 JIT 是两件事。** |
| [服务端工程第 5、10 行](https://github.com/Yokino337088/RevGame/blob/f9058f57377f0545904a129cd9d1cf9b8de0738c/RevGame_Server/RevGame.Server/Server/Main/Main.csproj#L5-L10)指定 `net10.0` 和 `PublishAot=false`，[验包脚本](https://github.com/Yokino337088/RevGame/blob/f9058f57377f0545904a129cd9d1cf9b8de0738c/.github/workflows/revgame-server-package.yml#L145-L169)要求 Windows 带 `coreclr.dll`、Linux 带 `libcoreclr.so` | 这批服务端交付使用 CoreCLR，未启用 .NET Native AOT。构建日志能证明发布方式，不能证明某个落子方法在第几次调用时被优化。 |

### 🧨 为什么编辑器能跑，正式包却报找不到方法？

假设落子后要按配置里的类型名创建一个结算器。直接调用构造函数时，裁剪工具能沿引用找到它。类型名只写在配置里时，构建工具可能看不到这条依赖。**先区分代码被删、代码没生成和平台根本不支持这三种情况。**

| 发生了什么 | 怎么定位 | 对应处理 |
|---|---|---|
| 反射读取类型或构造函数失败 | 核对配置中的程序集名、类型名和构造函数签名，再检查裁剪后的程序集是否保留目标成员。 | 用显式引用、`[Preserve]` 或 `link.xml` 精确保留所需成员。 |
| 异常明确提示某个泛型方法缺少 AOT 代码 | 记下完整类型参数，检查该组合是否只通过反射或泛型虚调用出现。 | 让构建工具看见所需的具体泛型调用，并在目标包复验该路径。 |
| 依赖 `System.Reflection.Emit` 在运行时生成新方法 | 检查第三方库是否启用了动态代码生成。 | 改用构建期生成代码或预注册委托。保留更多程序集也无法给 IL2CPP 增加 JIT。 |

[Unity 的 AOT 限制说明](https://docs.unity3d.com/2022.3/Documentation/Manual/ScriptingRestrictions.html)区分了反射、泛型实例化和动态代码生成。**反射可以查找已有代码，动态生成要求创造新代码。** 两者混在一起排查，最容易把整个程序集都保留下来，包变大了，故障还在。

### ⏱️ 到底谁更快？

**拿编辑器帧率、手机帧率和服务端吞吐量排座次，测出来的是三套负载。** 比较 Mono 与 IL2CPP 的客户端表现，应在同一台设备上选用支持两种后端的目标平台，固定其余构建选项并回放同一盘棋，分别记录冷启动、首次落子、预热后每步耗时和 GC 分配。服务端另测相同并发量下的吞吐量与请求延迟。

本次日志记录的是构建过程。下文安卓日志中，从转译命令到链接完成相隔约八分钟。这个数字无法回答玩家落子有多快。

## 🗺️ 第二处分叉：IL2CPP 客户端怎样分别交付到三端？

**构建开始时就选平台，转成 C++ 后换用各自的编译器。** 图上半段把三次构建中相同的步骤合并画出。每个任务都按自己的平台设置执行，三端不会共用一份编译好的 DLL 或 C++ 目录。

每个框第一行是工具或执行阶段，第二行从输入读到输出。橙色框下方，沿任意一列读到底就是一个平台的交付过程。

```mermaid
flowchart TD
    A["GitHub Actions + GameCI<br/>提交 → 三个构建任务"]
    B["Unity 选择目标平台<br/>工程 → 脚本、宏和引用"]
    C["Roslyn · Csc<br/>C# 和引用 → IL 程序集"]
    D["UnityLinker<br/>DLL 和规则 → 精简 DLL"]
    E["IL2CPP 转译器<br/>精简 DLL → C++ 和元数据"]
    F{"按已选平台编译 C++<br/>同时接入 IL2CPP 运行时"}
    A --> B --> C --> D --> E --> F
    F -->|Android ARM64| G["NDK · Clang<br/>C++ → ARM64 .o"]
    F -->|Windows x64| H["VS 2022 · MSVC<br/>C++ → x64 .obj"]
    F -->|WebGL| I["Emscripten · Clang<br/>C++ → Wasm .o"]
    G --> J["NDK · LLD<br/>.o 和库 → libil2cpp.so"]
    H --> K["MSVC · link.exe<br/>.obj 和库 →<br/>GameAssembly.dll"]
    I --> L["Emscripten 链接<br/>.o 和库 → Wasm 和 JS"]
    J --> M["Unity 导出 Gradle 工程<br/>库和数据 → 安卓工程"]
    K --> N["Unity 组装 Player<br/>库和数据 → 游戏目录"]
    L --> O["Unity 模板和 Brotli<br/>代码和数据 → 站点目录"]
    M --> P["Gradle 构建和签名<br/>工程和签名配置 → APK"]
    P --> Q["验包并发布到 Releases<br/>APK → 正式版 APK"]
    N --> R["验包并发布到 Releases<br/>游戏目录 → Windows ZIP"]
    O --> S["验包并发布到 Releases<br/>站点目录 → WebGL ZIP"]
    O --> T["GitHub Pages<br/>同版站点 → 试玩网址"]
    style F fill:#ffe3af,stroke:#ad6100,color:#332000,stroke-width:2px
```

### 🧩 为什么选了平台，还要等到 C++ 才画出三条线？

[RevGame 构建入口](https://github.com/Yokino337088/RevGame/blob/f9058f57377f0545904a129cd9d1cf9b8de0738c/tools/UnityCI/RevGameGameCiRelease.cs#L29-L62)先检查目标，再把 Windows 的资源目录映射为 `PC`。例如，一段只写在 `#if UNITY_ANDROID` 内的代码，在 Windows 的 **C# 编译阶段**就被排除了。

**分叉处改变的是目标代码格式。** 同一个加分函数，安卓要在 ARM64 处理器上执行，Windows 版面向 x64 处理器，网页版交给浏览器的 WebAssembly 引擎执行。编译器先把各个源文件编成目标文件，链接器再把函数调用与对应实现连接起来。

### 🎨 棋子贴图和场景从哪里进入图中？

图中三列的“数据”都来自 Unity 的资源处理流程。Unity 将场景和直接依赖写入 Player 数据，RevGame 还会把同版、同平台的资源包（AssetBundle，简称 AB）随包交付。**贴图不会变成 C++**，脚本运行时根据资源路径加载它。

IL2CPP 生成的元数据记录类型和方法等信息，运行时会用它查找类型。**只复制链接器输出的动态库，既缺 Unity 引擎，也缺配套数据**，所以三列都要继续向下读。

## 🔍 跟着一份 DLL 看安卓出包

打开 RevGame [2026 年 12 月 18 日全平台发布](https://github.com/Yokino337088/RevGame/actions/runs/50296458891)的 [Android 正式包日志](https://github.com/Yokino337088/RevGame/actions/runs/50296458891/job/155139574781)，搜索下表中的关键词。三端源码均为 `f9058f57`。时间取日志记录的 UTC，省略路径和无关参数。

| 时间 | 日志片段 | 这一步改变了什么 |
|---|---|---|
| 12:51:04 | `Csc …/RevGame.Runtime.dll` | C# 编译器把业务脚本编成**含 IL 和类型信息的程序集**。这份 DLL 还没有 ARM64 机器码。 |
| 12:51:58 | `UnityLinker` | 从入口和保留规则出发，裁掉判定为无用的托管代码。下一步读取的是 **`ManagedStripped` 目录里的同名 DLL**。 |
| 12:52:53 | `il2cpp --convert-to-cpp` | 同一条命令的 `--assembly=…/ManagedStripped/RevGame.Runtime.dll` 指定输入，`--generatedcppdir=…/il2cppOutput/cpp` 指定 **C++ 源码输出目录**。 |
| 12:53:33 | `C_Android_arm64 …/f08lmae1uack.o` | Android NDK 的编译器分批生成 **ARM64 目标文件**。反复出现的 `.o` 文件名不同，每个只包含一部分代码。 |
| 13:01:04 | `Link_Android_arm64 …/libil2cpp.so` | 链接器解析各目标文件之间的函数引用，把游戏代码和 IL2CPP 运行时链接成**原生动态库**。运行时仍负责垃圾回收等工作。 |
| 13:01:04 | `CopyFiles …/jniLibs/arm64-v8a/libil2cpp.so` | 动态库进入 Gradle 工程的 ARM64 目录。Gradle 再将原生库、安卓启动代码、清单和游戏数据打包并签名。 |
| 13:02:12 | `118M … RevGame.apk` | 构建目录里已经有 **APK**。这里的 `118M` 是整包显示大小，不能用来估算脚本体积。 |

**怎么看出时间花在哪？** 12:52:53 已能看到转译命令，13:01:04 还在生成最后一批 `.o`。这段时间包含原生编译，不能全部算给 IL 转 C++。日志时间也不能当作各任务的独占耗时。

## 📦 Windows 和 WebGL 把代码放在哪里？

| 平台 | 同次发布的链接日志 | 玩家怎样运行 |
|---|---|---|
| [Windows x64](https://github.com/Yokino337088/RevGame/actions/runs/50296458891/job/155139574567) | 12:52:04，`Link_Win64_VS2022 …/GameAssembly.dll` | **游戏脚本的机器码在 GameAssembly.dll 里**。双击 `RevGame.exe` 启动，`UnityPlayer.dll` 提供引擎，`RevGame_Data` 存放游戏数据。分发时保留整个输出目录。 |
| [WebGL](https://github.com/Yokino337088/RevGame/actions/runs/50296458891/job/155139574132) | 12:48:51，`Link_WebGL_wasm …/build.js (+wasm)` | Emscripten 生成 **WebAssembly 和配套 JavaScript**。网站托管整套输出，浏览器打开 `index.html`，加载脚本、执行 `.wasm`、读取 `.data`。 |

WebGL 日志到 12:50:11 才出现完成记录 `Brotli …/RevGame.wasm.br`。**`.br` 表示传输压缩**，服务器需返回 `Content-Encoding: br`，浏览器解压后执行的仍是 WebAssembly。

## ✅ 从构建目录到下载页，还差哪些步骤？

[流水线验包步骤](https://github.com/Yokino337088/RevGame/blob/f9058f57377f0545904a129cd9d1cf9b8de0738c/.github/workflows/revgame-gameci-personal-release.yml#L610-L614)调用 `gameci_release.py verify`，按目标平台检查 Player、IL2CPP 产物和 AB。这次验包还分别核对了 Android、PC、WebGL 各 253 个 AB 清单文件。如果落子正常但棋子贴图缺失，先查该平台的资源映射和包内容。若连 `libil2cpp.so` 都没生成，先查原生编译和链接错误。

[Pages 任务](https://github.com/Yokino337088/RevGame/blob/f9058f57377f0545904a129cd9d1cf9b8de0738c/.github/workflows/revgame-bundle-release.yml#L266-L278)等 Release 公开后，直接读取同一轮已验收的 WebGL 构建产物。图中网页分支的两个出口复用同一份站点，无需再编译。

对照[这次发布的下载清单](https://github.com/Yokino337088/RevGame/releases/tag/revgame-bundle-50296458891)，可把构建日志里的文件名对应到玩家拿到的正式包。

| 正式包 | 下载后怎么用 | 如何判断交付完整 |
|---|---|---|
| `RevGame-android-release.apk` | 在兼容的安卓设备上安装 | 构建目录中的 `RevGame.apk` 发布时改名。可把 APK 当作 ZIP 查看，检查 `lib/arm64-v8a/libil2cpp.so`。 |
| `RevGame-windows-release.zip` | 完整解压后启动 `RevGame.exe` | 确认同目录保留 `GameAssembly.dll`、`UnityPlayer.dll` 和 `RevGame_Data`。ZIP 只负责分发。 |
| `RevGame-webgl-release.zip` | 将解压后的站点部署到 Web 服务器，或打开[试玩页](https://yokino337088.github.io/RevGame/) | 在浏览器网络面板检查加载脚本、Wasm 和数据请求。即使首页返回 200，后续文件也可能因路径或压缩配置错误而加载失败。 |

📚 Unity 2022.3 手册 · [IL2CPP 编译步骤](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html) · [Android 构建与签名](https://docs.unity3d.com/2022.3/Documentation/Manual/android-BuildProcess.html) · [WebGL 输出文件](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html)
