📦 **四个文件像是网页游戏的开机材料。** 有一个负责张罗开机，另几个分别装着浏览器用的代码、游戏自己的代码和开场会用的东西。一个个认，比盯着后缀猜快。

[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

这里看实际的 `RevGame_Client/Publish/Web/Build`。WebGL（网页向显卡下达画图命令的方式）游戏靠网页入口把四个文件接起来。开头的 Web 是构建名。末尾 `.br` 表示 Brotli（一种把文件压小的办法），真正的文件类型看前面的后缀。JavaScript（浏览器直接理解的脚本）、Wasm（浏览器可以运行的指令）和游戏数据各干各的事。KiB／MiB 是按 1024 进位的大小单位。

## 四个文件各干什么活？

| 文件 | 本地磁盘大小 | 用途 |
| --- | ---: | --- |
| `Web.loader.js` | 20.19 KiB | 网页先跑这个 JavaScript。它提供 `createUnityInstance`，按入口给的地址准备文件，回报加载进度。 |
| `Web.framework.js.br` | 74.00 KiB | 解压后是 JavaScript 运行支持代码和网页插件代码。它把 Unity 接到浏览器上，并协助启动 Wasm。 |
| `Web.wasm.br` | 8.12 MiB | 解压后是 `Web.wasm`，里面有浏览器能执行的游戏和引擎代码。 |
| `Web.data.br` | 10.26 MiB | 解压后是 Unity 启动数据，包含场景、打进 Player 的资源和脚本类型相关信息。 |

总大小是 **18.46 MiB**。往上一级的 `index.html`（启动网页）先找到 Player（可以运行的游戏）。`StreamingAssets/WebGL/` 里是运行时才按需读的 AB（AssetBundle，把图、声音等东西装在一起的资源包），如大厅用的 `ui_lobby`。 [Unity WebGL 构建目录说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html)

## 🔎 C# 的 DLL 去哪儿了？

`C# 源码 → 托管 DLL（IL）→ IL2CPP 转成 C++ → Emscripten 编成 Wasm → Brotli 压缩`

C#（写游戏规则的语言）的脚本先成一份托管 DLL（还要由运行环境翻译的一组代码），里面是 IL（接下来要翻译的中间指令）。工程缓存的 `RevGame.Rules.dll` 就是这个阶段的例子。出包时按设置裁掉不需要的部分，IL2CPP（把这批指令转为 C++ 的工具）接棒，再由 Emscripten（把 C/C++ 做成浏览器程序的工具）编成 `Web.wasm`。在打包阶段先做这次翻译叫 AOT（提前编译）。浏览器打开游戏时，再把 Wasm 变成这台设备能执行的指令。 [Unity IL2CPP 编译流程](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)

解开 `Web.data.br`，`ScriptingAssemblies.json` 里还能找到 `RevGame.Rules.dll` 这个名字。`global-metadata.dat` 则是元数据（告诉程序有哪些类型和方法的说明）。**名字和说明还在，真正执行的代码在 Wasm 里。**

## 三种 C# 跑法怎么比

| 方式 | C# 代码什么时候翻译 | 典型交付文件 |
| --- | --- | --- |
| Unity Mono，Windows 示例 | 启动后由 Mono 读 IL，运行到相应代码时做 JIT，即即时编译 | `游戏名_Data/Managed/` 下的托管 DLL |
| Unity IL2CPP，Windows 或 Android | 构建时做 AOT，编成相应平台的本机代码 | Windows `GameAssembly.dll` 或 Android APK 内的 `libil2cpp.so` |
| Unity IL2CPP，WebGL | 同样提前编译，输出适合浏览器的 Wasm | 网页入口、JavaScript、Wasm 和启动数据 |
| CoreCLR，普通 .NET 桌面或服务端示例 | 现代 .NET 运行时通常读 IL，再由 JIT 执行所需的翻译 | 常见的是目录里的托管 DLL，单文件发布时会将依赖收进可执行文件 |

🎯 目标平台回答「在哪跑」，脚本后端（负责执行 C# 的那套工具）回答「怎么跑」。Mono（Unity 曾常用的一套运行工具）通常到运行时才翻译用到的指令，叫 JIT（用到时编译）。CoreCLR（现代 .NET 常用的运行工具）也常用即时翻译。RevGame 的 Unity 2022.3 网页版走 IL2CPP。Unity 6.7 Beta 文档里列的是桌面的实验 CoreCLR。Windows 的 `GameAssembly.dll` 装的是本机指令，所以**看到同样的 .dll 后缀，还得结合包的目标和内容来读。** [Unity 2022.3 脚本后端](https://docs.unity3d.com/2022.3/Documentation/Manual/scripting-backends.html) · [Unity 6.7 Beta 的 CoreCLR 后端](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/coreclr) · [.NET 发布方式](https://learn.microsoft.com/en-us/dotnet/core/deploying/)

## 🎮 最后浏览器怎样把棋子画出来

网页入口叫 loader（启动游戏的脚本）找好文件。Wasm 里的代码判断这手棋能不能下，再用 WebGL 把图画进 `<canvas>`（网页中给游戏画图的区域）。网络、声音和保存进度也走浏览器提供的方式。 [WebAssembly](https://webassembly.org/) · [WebGL 2.0 规范](https://registry.khronos.org/webgl/specs/2.0.0/)

🔎 本机双击 `RevGame_Client/Publish/Web/启动网页游戏.cmd`，从 `http://127.0.0.1:17890/` 进游戏。卡在加载时按 F12，在 Network（浏览器记下的文件请求）先看 URL（请求的地址）和状态码（服务是否成功的返回编号）。再看 `Content-Encoding`（有没有压缩）、`Content-Type`（是什么类型的文件）和资源目录。改了 C#，网页上跑起来需要重新构建。 [打开与部署的检查顺序](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97_2026-11-21.html)
