[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

拿 `RevGame_Client/Publish/Web/Build` 这份实物来说，浏览器靠网页入口找到四个文件。开头的 `Web` 是构建名。末尾的 `.br` 表示用 Brotli 压小了文件，读内容时先看它前面的后缀。

## 四个文件分别做什么

| 文件 | 本地磁盘大小 | 用途 |
| --- | ---: | --- |
| `Web.loader.js` | 20.19 KiB | 网页先跑这个 JavaScript。它提供 `createUnityInstance`，按入口给的地址准备文件，回报加载进度。 |
| `Web.framework.js.br` | 74.00 KiB | 解压后是 JavaScript 运行支持代码和网页插件代码。它把 Unity 接到浏览器上，并协助启动 Wasm。 |
| `Web.wasm.br` | 8.12 MiB | 解压后是 `Web.wasm`，里面有浏览器能执行的游戏和引擎代码。 |
| `Web.data.br` | 10.26 MiB | 解压后是 Unity 启动数据，包含场景、打进 Player 的资源和脚本类型相关信息。 |

四个文件的磁盘大小合计 18.46 MiB。往上一级还有启动页 `index.html`，业务 AB 在 `StreamingAssets/WebGL/`。例如 `ui_lobby` 是大厅相关的资源包。网页先加载 Player，再由游戏使用这些资源。[Unity WebGL 构建目录说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html)

## 为什么看不到 C# 的程序集

`C# 源码 → 托管 DLL（IL）→ IL2CPP 转成 C++ → Emscripten 编成 Wasm → Brotli 压缩`

Unity 先把一组 C# 脚本编成托管 DLL。这个 DLL 带有 IL，也就是还需要翻译的中间指令。工程缓存 `Library/ScriptAssemblies/` 里的 `RevGame.Rules.dll` 就是一个例子。正式构建按设置裁剪后，IL2CPP 把保留的代码读出来转成 C++，再由 Unity 配套的工具链编成 `Web.wasm`。打包时提前做这段翻译叫 AOT。浏览器打开游戏时会再把 Wasm 转成设备能执行的指令。[Unity IL2CPP 编译流程](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)

解开这份 `Web.data.br`，`ScriptingAssemblies.json` 里还能找到 `RevGame.Rules.dll` 这个名字，`Il2CppData/Metadata/global-metadata.dat` 也保存了类型和方法的描述信息。真正执行的方法代码已经编进 Wasm。

## Mono、IL2CPP 和 CoreCLR 怎么对照

| 方式 | C# 代码什么时候翻译 | 典型交付文件 |
| --- | --- | --- |
| Unity Mono，Windows 示例 | 启动后由 Mono 读 IL，运行到相应代码时做 JIT，即即时编译 | `游戏名_Data/Managed/` 下的托管 DLL |
| Unity IL2CPP，Windows 或 Android | 构建时做 AOT，编成相应平台的本机代码 | Windows `GameAssembly.dll` 或 Android APK 内的 `libil2cpp.so` |
| Unity IL2CPP，WebGL | 同样提前编译，输出适合浏览器的 Wasm | 网页入口、JavaScript、Wasm 和启动数据 |
| CoreCLR，普通 .NET 桌面或服务端示例 | 现代 .NET 运行时通常读 IL，再由 JIT 执行所需的翻译 | 常见的是目录里的托管 DLL，单文件发布时会将依赖收进可执行文件 |

目标平台回答游戏在哪儿跑，脚本后端回答 C# 怎么跑。RevGame 的 Unity 2022.3 对 WebGL 走 IL2CPP。Unity 6.7 Beta 文档把 CoreCLR 列为桌面实验后端。Windows 的 `GameAssembly.dll` 里是本机代码，看到 `.dll` 时还要看文件内容和构建目标。[Unity 2022.3 脚本后端](https://docs.unity3d.com/2022.3/Documentation/Manual/scripting-backends.html) · [Unity 6.7 Beta 的 CoreCLR 后端](https://docs.unity.com/en-us/engine/6000.7/manual/programming-environment/scripting-backends/coreclr) · [.NET 发布方式](https://learn.microsoft.com/en-us/dotnet/core/deploying/)

## 在浏览器里发生什么

浏览器取到 `index.html`，用 Loader 启动 Unity。Wasm 里的逻辑判断这一手棋能不能下，Unity 通过 WebGL 图形接口把棋子画进网页的 `<canvas>`。网页的网络、声音和存储也经由浏览器提供的接口。[WebAssembly](https://webassembly.org/) · [WebGL 2.0 规范](https://registry.khronos.org/webgl/specs/2.0.0/)

本机双击 `RevGame_Client/Publish/Web/启动网页游戏.cmd`，通过 `http://127.0.0.1:17890/` 打开。卡在加载时按 F12 看 Network（网络），先查 URL、状态码、`Content-Encoding` 和 Wasm 的 `Content-Type`，再查 `StreamingAssets`。改完 C# 后需要重新构建 WebGL Player。[打开与部署的检查顺序](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97_2026-11-21.html)
