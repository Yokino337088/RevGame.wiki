⚙️ **【人话版摘要】**

### ❓ 核心问题：同一段落子规则，为什么安卓拿到 APK，Windows 拿到一整个目录，浏览器只要一个网址？

**IL2CPP 是 Unity 的脚本后端。** Unity 先把 C# 编译成中间语言（IL），IL2CPP 再把 IL 转成 C++。各平台的编译器在发布前把 C++ 编成目标代码，这叫**提前编译（AOT）**。

落子规则走这条编译流程，棋子贴图走资源打包流程。**Unity 把代码、引擎和游戏数据组合起来**，安卓生成可安装的 APK，Windows 生成可运行的文件夹，WebGL 生成部署到网站的文件。

---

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

**AB（AssetBundle）是资源包**。这次验包还分别核对了 Android、PC、WebGL 各 253 个 AB 清单文件。如果落子正常但棋子贴图缺失，先查该平台的资源映射和包内容。若连 `libil2cpp.so` 都没生成，先查原生编译和链接错误。

📚 Unity 2022.3 手册 · [IL2CPP 编译步骤](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html) · [Android 构建与签名](https://docs.unity3d.com/2022.3/Documentation/Manual/android-BuildProcess.html) · [WebGL 输出文件](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html)
