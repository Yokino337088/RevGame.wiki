📦 **第一次打开 Unity 网页游戏，先找到 `index.html` 和它旁边的两个目录。** 网页会照着首页里的地址去取 JavaScript、Wasm 和游戏资源。找对目录，浏览器才有机会把游戏打开。

[《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日实测

**Unity 所说的 WebGL 构建，就是把工程做成一套浏览器能加载的文件。** Wasm（WebAssembly，浏览器能运行的程序格式）负责执行游戏代码。WebGL（浏览器让显卡画图的接口）负责绘制，画面落在 HTML 的 `canvas`（网页给游戏留的画布）里。JavaScript（浏览器运行的脚本）把 Unity 和网页接起来。 [Unity WebGL 构建说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html)

<a id="open-web-player" name="open-web-player"></a>

## 🖱️ 先用浏览器打开一份现成的包

1. 📥 在 GitHub 的这次运行中点 **Summary → Artifacts**，下载并完整解压。用本机已有的包时，直接找到它的网页目录。 [云端成品从哪下载](https://github.com/Yokino337088/RevGame/wiki/GitHub%E4%BA%91%E7%AB%AF%E6%80%8E%E6%A0%B7%E6%8A%8ARevGame%E6%89%93%E6%88%90%E6%B8%B8%E6%88%8F%E5%8C%85#run-and-download)
2. 📂 **找到同时含有 `index.html`、`Build/` 和 `StreamingAssets/WebGL/` 的那一层。** RevGame 云端产物把它命名为 `RevGame/`，旁边的 `rev-build.json` 记录构建编号和结果。历史本机包在 `RevGame_Client/Publish/Web`。
3. 🎮 **从 HTTP 地址开游戏。** 有 `启动网页游戏.cmd` 的本机包，直接用这个启动器。手里只有从云端下载的原始包时，把仓库的两个本机预览文件一起放进刚找好的网页目录。 [启动器](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/%E5%90%AF%E5%8A%A8%E7%BD%91%E9%A1%B5%E6%B8%B8%E6%88%8F.cmd) · [预览服务](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/tools/WebGLPreview/WebPreview.ps1)

```powershell
# 在 RevGame 仓库根目录执行。把这里换成解压后实际含 index.html 的那层。
$player = '.codex/work/webgl-artifact/RevGame'
# 服务脚本从自己所在的目录取游戏文件，也处理 .br、.gz 的响应头。
Copy-Item -LiteralPath 'tools/WebGLPreview/WebPreview.ps1' -Destination $player
# 启动器负责打开脚本和浏览器。它和脚本得在同一目录。
Copy-Item -LiteralPath 'tools/WebGLPreview/启动网页游戏.cmd' -Destination $player
# 从 http://127.0.0.1:17890/ 进入，预览期间保留这个窗口。
& (Join-Path $player '启动网页游戏.cmd')
```

🌐 **直接双击 HTML 时，地址通常以 `file://` 开头。** 切到上面的 HTTP 地址后，浏览器就能和真正的网站一样逐个请求文件。若本机端口已被占用，停止前一次预览再启动。 [Unity 2022.3 WebGL 开发与部署](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)

## 🧰 我手里只有 Unity 工程，怎么做出第一份网页包

1. 🔧 **给实际用的 Unity Editor 装 WebGL Build Support。** 它包含 WebGL 所需的构建支持。Unity 2022.3 的 **File → Build Settings** 里可以看到 WebGL 目标。如果缺模块，先在 Unity Hub 给这个 Editor 补装。 [Unity 2022.3 WebGL 前置条件](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-gettingstarted.html)
2. 🎮 **先核对启动场景和平台。** Unity 的 Scenes In Build 让你选打进游戏的场景，Switch Platform 把当前构建目标切到 WebGL。RevGame 用在线 RevCLI 查 `build settings` 和目标，走项目已有的启动流程和正式 `RevGameFullscreen` 模板。 [Unity 构建 WebGL 应用](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html) · [RevGame 的平台准备步骤](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.codex/skills/revgame-development/references/webgl-delivery.md)
3. 📦 **把 WebGL 资源准备齐，再生成 Player。** RevGame 把当前目标的 AB 放进 `Assets/StreamingAssets/WebGL/`。在本机用项目的 RevCLI 构建入口和一份新输出目录。要从云端做第一份包，可以在 GitHub Actions 先手动运行 WebGL 测试包，从 Artifacts 下载给自己的浏览器验收。 [云端构建与下载](https://github.com/Yokino337088/RevGame/wiki/GitHub%E4%BA%91%E7%AB%AF%E6%80%8E%E6%A0%B7%E6%8A%8ARevGame%E6%89%93%E6%88%90%E6%B8%B8%E6%88%8F%E5%8C%85#run-and-download)
4. 🔎 **生成后回到上一节，用实际 HTTP 地址打开。** 先看 Unity 构建报告，再看浏览器有没有拿到首页、启动数据、Wasm 和项目用到的资源。出包途中报错时，从对应的构建阶段找第一条错误。 [看看打包卡住时如何查](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98)

<a id="build-files" name="build-files"></a>
<a id="四个文件各干什么活" name="四个文件各干什么活"></a>

## 📂 四个文件各干什么活？

2026 年 11 月 21 日的本机例子里，`Build/` 的构建名前缀是 `Web`。云端构建常见的是 `RevGame`，以这份包的 `index.html` 写的文件名为准。`.br` 表示 Brotli（压缩文件的一种格式），前面的后缀才说明解压出来的文件是什么。KiB／MiB 是按 1024 进位的大小单位。

| 文件 | 本地磁盘大小 | 用途 |
| --- | ---: | --- |
| `Web.loader.js` | 20.19 KiB | 网页先跑这个 JavaScript。它提供 `createUnityInstance`，按入口给的地址准备文件，回报加载进度。 |
| `Web.framework.js.br` | 74.00 KiB | 解压后是 JavaScript 运行支持代码和网页插件代码。它把 Unity 接到浏览器上，并协助启动 Wasm。 |
| `Web.wasm.br` | 8.12 MiB | 解压后是 `Web.wasm`，里面有浏览器能执行的游戏和引擎代码。 |
| `Web.data.br` | 10.26 MiB | 解压后是 Unity 启动数据，包含场景、打进 Player 的资源和脚本类型相关信息。 |

📊 **18.46 MiB 是表里四个压缩后文件的合计。** `index.html` 位于上一层，负责把 Player（玩家实际打开的游戏）启动起来。`.data` 是随 Player 启动的数据。`StreamingAssets/WebGL/` 里是 AB（AssetBundle，把图、声音等装在一起的资源包），进大厅、开新章节时可以按需读，像大厅的 `ui_lobby`。看完整包体和实际首屏流量时，还要计入浏览器收到的那些资源。 [Unity WebGL 构建目录说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html)

🔎 **想知道打开这一版时会请求哪些文件，先看首页里的配置。** 下段摘自 RevGame 模板。Unity 出包时会把三对大括号里的名称换成实际文件名。 [入口和地址的源码](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html#L214-L301)

```javascript
// 相对于当前网页，从同级 Build/ 找引擎和程序，发布到 /RevGame/ 也能找到。
const buildUrl = "Build/";
// 它是 Unity 之后按需找资源时使用的相对目录。
const streamingAssetsUrl = "StreamingAssets";
// 这里摘出三个必读文件和 AB 根目录。末尾模板内容由 Unity 生成。
const config = {
  dataUrl: buildUrl + "{{{ DATA_FILENAME }}}", // 先读启动数据。
  frameworkUrl: buildUrl + "{{{ FRAMEWORK_FILENAME }}}", // 浏览器运行支持与插件代码。
  codeUrl: buildUrl + "{{{ CODE_FILENAME }}}", // 浏览器执行的 Wasm。
  streamingAssetsUrl, // 进游戏后按需找资源。
};
// 浏览器先下载这个脚本。它提供 createUnityInstance 来启动 Unity。
loader.src = buildUrl + "{{{ LOADER_FILENAME }}}";
```

## 🔎 C# 的 DLL 去哪儿了？

`C# 源码 → 托管 DLL（IL）→ IL2CPP 转成 C++ → Emscripten 编成 Wasm → Brotli 压缩`

C#（写游戏规则的语言）的脚本先成一份托管 DLL（还要由运行环境翻译的一组代码），里面是 IL（接下来要翻译的中间指令）。工程缓存的 `RevGame.Rules.dll` 就是这个阶段的例子。出包时按设置裁掉不需要的部分，IL2CPP（把这批指令转为 C++ 的工具）接棒，再由 Emscripten（把 C/C++ 做成浏览器程序的工具）编成 `Web.wasm`。在打包阶段先做这次翻译叫 AOT（提前编译）。浏览器打开游戏时，再把 Wasm 变成这台设备能执行的指令。 [Unity IL2CPP 编译流程](https://docs.unity3d.com/2022.3/Documentation/Manual/IL2CPP.html)

解开 `Web.data.br`，`ScriptingAssemblies.json` 里还能找到 `RevGame.Rules.dll` 这个名字。`global-metadata.dat` 则是元数据（告诉程序有哪些类型和方法的说明）。**名字和说明还在，真正执行的代码在 Wasm 里。**

<a id="三种-c-跑法怎么比" name="三种-c-跑法怎么比"></a>

## 🧩 C# 在桌面和网页上什么时候编译

| 方式 | C# 代码什么时候翻译 | 典型交付文件 |
| --- | --- | --- |
| Unity Mono，Windows 示例 | 启动后由 Mono 读 IL，运行到相应代码时做 JIT，即即时编译 | `游戏名_Data/Managed/` 下的托管 DLL |
| Unity IL2CPP，Windows 或 Android | 构建时做 AOT，编成相应平台的本机代码 | Windows `GameAssembly.dll` 或 Android APK 内的 `libil2cpp.so` |
| Unity IL2CPP，WebGL | 同样提前编译，输出适合浏览器的 Wasm | 网页入口、JavaScript、Wasm 和启动数据 |
| CoreCLR，普通 .NET 桌面或服务端示例 | 现代 .NET 运行时通常读 IL，再由 JIT 执行所需的翻译 | 常见的是目录里的托管 DLL，单文件发布时会将依赖收进可执行文件 |

🎯 目标平台回答「在哪跑」，脚本后端（负责执行 C# 的那套工具）回答「怎么跑」。Mono（Unity 的一种脚本运行环境）和 .NET 的 CoreCLR（.NET 的运行环境）会按对应配置翻译 IL。RevGame 的 Unity 2022.3 网页版走 IL2CPP。Windows 的 `GameAssembly.dll` 装的是本机指令，所以**看到同样的 .dll 后缀，还得结合包的目标和内容来读。** [Unity 2022.3 脚本后端](https://docs.unity3d.com/2022.3/Documentation/Manual/scripting-backends.html) · [.NET 发布方式](https://learn.microsoft.com/en-us/dotnet/core/deploying/)

⚔️ **项目原本就用 C++ 写的决斗内核走另一条输入。** 同一套 Emscripten 把 `RevGameCore` 编成适合 Web 的静态库，Unity 在最后把它和 IL2CPP 生成的代码一起链接进 Wasm。 [跟着源码看 C++ 怎样进包](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke#core-build)

## 🎮 最后浏览器怎样把棋子画出来

网页入口叫 loader（启动游戏的脚本）找好文件。Wasm 里的代码判断这手棋能不能下，再用 WebGL 把图画进 `<canvas>`（网页中给游戏画图的区域）。网络、声音和保存进度也走浏览器提供的方式。 [WebAssembly](https://webassembly.org/) · [WebGL 2.0 规范](https://registry.khronos.org/webgl/specs/2.0.0/)

🔎 卡在加载时按 F12，再在 **Network**（浏览器记下的文件请求）刷新。先看请求地址和状态码，再看 `Content-Encoding`（文件压缩方式）和 `Content-Type`（文件类型）。`.br` 文件要声明 `br`，Wasm 的内容类型是 `application/wasm`。改了 C# 或 C++ 后，需要重建并替换同一版的全部程序文件。 [下一篇 · WebGL 构建踩坑复盘](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98) · [进阶 · 自动部署到 Pages](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages)

![WebGL Player 在 Edge 打开到 RevGame 大厅](media/webgl-pages-save-check-20261203.png)

*图为历史包 `96022aef` 在本地 HTTP 的隔离 Edge 中启动。能看到大厅之后，可以继续用 Network 查这一版后续请求的资源。*

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97_2026-11-21.html)
