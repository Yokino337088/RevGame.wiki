⚙️ **【人话版摘要】**

### ❓ 核心问题：同一段落子规则，为什么安卓拿到 APK，Windows 拿到一整个目录，浏览器只要一个网址？

**IL2CPP 是 Unity 的脚本后端。** Unity 先把 C# 编译成中间语言（IL），IL2CPP 再把 IL 转成 C++。各平台的编译器在发布前把 C++ 编成目标代码，这叫**提前编译（AOT）**。

落子规则走这条编译流程，棋子贴图走资源打包流程。**Unity 把代码、引擎和游戏数据组合起来**，安卓生成可安装的 APK，Windows 生成可运行的文件夹，WebGL 生成部署到网站的文件。

---

## 🗺️ 三端从哪一步开始分叉？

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
