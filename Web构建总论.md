🌐 **Web 端是万金油，因为一个试玩网址能让更多玩家进游戏。** RevGame 给 Windows 和安卓准备了各自的游戏包，也把一份网页游戏放到了公开试玩站。手里是 Mac、Linux 电脑或 iPhone 的玩家，可以先试同一个网址。这个办法省去了为每套系统单独提供安装包的门槛，实际能玩到什么程度，要看那台设备上的浏览器。 [打开 RevGame 试玩](https://yokino337088.github.io/RevGame/) · [回《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA)

### 🗣️ 作者原话

> 为什么说是万金油呢，因为游览器就相当于一个小型的操作系统了（虽然这样说可能会有失偏颇），RevGame这个项目只适配了windows、安卓、web端这三个平台，那IOS、mac、Linux等系统的玩家怎么办呢，很简单，那直接让他们去web端上面玩就行了，游览器总有吧

![RevGame 的实际 WebGL 游戏大厅](media/webgl-pages-save-check-20261203.png)

*这是 RevGame 的历史 WebGL 正式包 `96022aef` 在隔离的 Edge 浏览器中启动后的大厅。该次验证还在同一个地址换过一整套网页文件，并读回了浏览器里的测试存档。* [回读记录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#keep-browser-saves)

<a id="browser-runtime" name="browser-runtime"></a>

## 🖥️ 浏览器凭什么像个小型操作系统

🎮 **想一想，落一颗棋需要浏览器做什么。** 它先接收鼠标或触摸输入，把落子交给游戏逻辑，然后画出棋子、播放音效。要打开下一关时，它还可以下载这一关的资源。退出再回来时，它能为这个网站恢复已经保存的数据。对游戏来说，浏览器提供了一套**共同的运行环境**。

| 游戏需要做的事 | 一份典型 Unity 网页包用到的东西 |
| --- | --- |
| 启动并接好网页功能 | `index.html` 给游戏留出画布（网页里显示游戏的区域）。JavaScript（浏览器执行的脚本）加载程序、接收输入并调用网页能力。 |
| 算棋局、规则和动画状态 | WebAssembly，简称 Wasm，是浏览器可以执行的程序格式。RevGame 把 Unity 游戏逻辑和决斗用的 C++ 内核构建进这一版的 Wasm。 |
| 画棋盘和特效 | WebGL（浏览器提供的图形接口）把绘制指令交给当前设备的图形系统，在画布上显示。 |
| 读资源、放声音、保存进度 | HTTP（浏览器向网站取文件的方式）传游戏资源，浏览器的音频接口播放声音，IndexedDB（网页可用的本地数据库）保存站点数据。 |

🧩 **“小型操作系统”这个比喻，抓住的是共同接口。** Windows 和 macOS 的系统服务各有实现，游戏代码可以通过浏览器请求同样的画图、输入和存储能力。浏览器再借用所在系统的显卡、网络和文件服务，把网页限制在站点获准使用的范围内。比如游戏可以把进度写到这个站点的存储里，想读玩家磁盘上的文件，要走浏览器提供的文件选择等授权入口。 [WebAssembly 的可移植性](https://webassembly.org/docs/portability/) · [Unity WebGL 构建和文件用途](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-building.html) · [C++ 内核怎样进 Wasm](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke#core-build)

```mermaid
flowchart LR
    A["试玩站提供同一版网页文件"] --> B["浏览器下载并启动游戏"]
    B --> C["Wasm 算游戏规则，WebGL 画棋盘"]
    C --> D["浏览器使用当前系统的显卡、声音与输入"]
```

<a id="revgame-platforms" name="revgame-platforms"></a>

## 🌍 同一个 RevGame 链接，能让哪些人先试

📦 RevGame 的现有客户端出包入口是 **Windows、Android 和 WebGL**。Windows 玩家可以运行桌面包，安卓玩家可以装 APK（安卓安装包）。WebGL 是第三条交付路径。GitHub Pages 发出网页文件，**游戏跑在玩家自己那台机器的浏览器里**。把链接发给 Mac 或 Linux 玩家时，可以直接从同一份 Web 产物开始验证。 [RevGame 出包入口与产物](https://github.com/Yokino337088/RevGame/wiki/GitHub%E4%BA%91%E7%AB%AF%E6%80%8E%E6%A0%B7%E6%8A%8ARevGame%E6%89%93%E6%88%90%E6%B8%B8%E6%88%8F%E5%8C%85) · [GitHub Pages 怎样提供站点](https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages)

| 玩家手里的设备 | 可以从哪里进 | 体验是否可用，查什么 |
| --- | --- | --- |
| Windows 电脑 | 桌面包或公开试玩网址 | 项目已有 Windows 与桌面 Edge 的不同实测。核对自己打开的是哪一种包。 |
| 安卓手机 | 安卓包。需要分享时也可让玩家在浏览器试开链接 | 浏览器这条路要另外查触摸、首屏加载、内存和实际能否完成一局。 |
| Mac 或 Linux 电脑 | 在支持 WebGL 2 和 Wasm 的桌面浏览器打开试玩网址 | 先试进大厅和一局游戏，再记录实际系统、浏览器及版本。 |
| iPhone 或 iPad | 可以先用 Safari 打开同一个网址实测 | Safari 的图形能力、设备内存、触摸和当前 Unity 版本都影响结果。以这份 RevGame 网页包在实机上的结果为准。 |

🔎 **有浏览器就有机会打开，实际能玩要看两个条件。** 一是那个浏览器本身提供游戏需要的能力。比如 Safari 15 已有 WebGL 2（WebGL 的第二版图形接口）。二是引擎和游戏这一版能在那台设备上稳定运行。RevGame 这套 Web 构建使用 Unity 2022.3，该版本给出的 WebGL 支持范围是符合条件的桌面浏览器，手机和平板要按实际设备尝试。项目现有的桌面 Edge 记录验证了启动、本地对局和存档回读，其他设备可拿同一链接各自复查。 [Unity 2022.3 浏览器兼容性](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-browsercompatibility.html) · [WebKit 的 Safari 15 图形能力](https://webkit.org/blog/11989/new-webkit-features-in-safari-15/) · [项目实包记录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke)

🚀 **链接还把“给大家更新”这件事变简单了。** 正式 WebGL 包验好后，工作流更新 GitHub Pages 上成套的网页、程序和资源。发布完成，玩家在原试玩地址重新打开就会请求这一版的文件。首开仍要下载游戏代码、启动数据和资源，所以小团队常会先用链接扩大试玩覆盖，再按真实设备的首开时间和游玩体验继续调。 [RevGame 正式包怎样自动发布](https://github.com/Yokino337088/RevGame/wiki/WebGL%E6%AD%A3%E5%BC%8F%E5%8C%85%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%8F%91%E5%B8%83%E5%88%B0GitHubPages)

<a id="mini-games" name="mini-games"></a>

## 🧩 微信和抖音小游戏为什么也用这套技术

> 并且像微信小游戏、抖音小游戏这些平台的本质也是web端

📱 **从技术看，三个入口能复用不少东西。** JavaScript 可以跑游戏逻辑，Canvas（用于画图的区域）和 WebGL 可以提供渲染能力。Unity 的小游戏适配方案还可以利用 Wasm。普通网页由浏览器带起来。微信、抖音小游戏由各自 App 内的**小游戏宿主**带起来，也就是由平台提供执行环境、画布、文件和其他接口。 [微信小游戏 Unity 适配 SDK](https://github.com/wechat-miniprogram/minigame-tuanjie-transform-sdk) · [抖音的 Unity WebGL 适配原理](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/game-engine/rd-to-SCgame/open-capacity/overview-and-compatibility/sc_webgl_overview)

| 看哪一件事 | 普通 Web 游戏 | 微信或抖音小游戏 |
| --- | --- | --- |
| 怎么进入 | 点击 HTTPS 试玩网址，浏览器从 `index.html` 开始加载。 | 从对应 App 的小游戏入口打开，由平台识别并启动小游戏产物。 |
| 谁准备画布 | 浏览器读取网页里的 `<canvas>`，或让脚本通过 `document`（网页的内容对象）创建。 | 平台提供 `wx.createCanvas()` 或 `tt.createCanvas()`。如果引擎需要网页对象，转换或适配层可补出引擎所需的那部分接口。 |
| 谁提供保存、登录和分享 | 网页按站点使用浏览器存储，账户或分享能力由网页和应用服务接入。 | 通过对应平台提供的接口接入本地存储、登录和分享，按自己的小游戏环境验证。 |
| 怎么发给玩家 | 部署成网页站点，把链接发出去。 | 用引擎的对应导出或转换工具生成小游戏工程，再走平台的真机预览和发布流程。 |

🔧 **举个能马上看懂的适配例子。** 引擎要“建一块画布”。浏览器从网页里拿，微信用 `wx`，抖音用 `tt`。画好一颗棋子的上层逻辑可以复用，取画布的代码由宿主适配。在微信聊天里打开一个 HTTPS 试玩链接，走的是网页入口。启动微信里的小游戏时，走的是微信提供的小游戏接口。 [微信画布与适配示例](https://staticintl.cloudcachetci.com/doc/pdf/product/pdf/1219_68005_zh.pdf#page=20) · [抖音引擎适配](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/game-engine/cocos-laya-egret) · [抖音小游戏开发与预览](https://developer.open-douyin.com/docs/resource/zh-CN/mini-game/develop/guide/dev-guide/bytedance-mini-game)

💾 **RevGame 也有一处分宿主处理的例子。** 随项目同步的 Revolution 框架，在普通 WebGL 的文件保存代码里安排向浏览器写回存档。围绕这段代码的编译条件区分了普通浏览器、微信和抖音小游戏环境。移植时，棋局规则、场景和资源可以作为复用的起点，下载、存档、输入和登录按要接入的平台验证。当前 RevGame 的出包记录覆盖 Windows、安卓与普通 WebGL，小游戏这里讲的是接入原理。 [框架中针对浏览器的存档写回](https://github.com/Yokino337088/RevGame/blob/18608fa77f223696244d801ed15d232faae51fc4/RevGame_Client/UnityProject/RevGame.Unity/Assets/Revolution/Runtime/RevSave/RevFileSave.cs#L124-L146) · [微信小游戏工程预览](https://github.com/wechat-miniprogram/minigame-unity-wechat-preview)

<a id="real-device-check" name="real-device-check"></a>

## 🧪 从“网址能打开”走到“玩家能玩一局”

🔎 **“没有调查，没有发言权”**。要向朋友说“你的 Mac、Linux 或 iPhone 可以玩”，就让他手头的设备走一次真实流程。从公开链接进大厅，选关，落一手棋，听到操作音，再退出或刷新确认原进度。每次记下系统、设备、浏览器版本和游戏版本，结果才查得回来。

| 第一次试，优先看什么 | 怎么验证 |
| --- | --- |
| **多久能玩** | 用空缓存记录打开链接到大厅能点击的时间，再刷新比较已有缓存的情况。遇到读条停住，先看哪个文件的请求卡住。 |
| **能不能好好操作** | 用手指和鼠标各走真实的操作。试屏幕旋转、按钮位置、全屏和第一次点击后的声音。 |
| **打一局会不会卡** | 大厅打开后再进战斗，观察密集棋子和特效下的卡顿。记录设备和实际绘制分辨率。 |
| **刷新后进度还在吗** | 从同一网址、同一个浏览器配置重开。换设备后需要同步时，另核对项目实际有哪些账户和跨端存档功能。 |
| **有联机需求怎么办** | 连真实后端打一局。RevGame 的原生联机使用 KCP（基于 UDP 的传输方式）。网页联机要配合浏览器可用的接口（如 WebSocket）和对应的游戏服务，试玩站负责向浏览器提供客户端文件。 |

🔗 RevGame 已经在 Edge 从本地人机走过选角和决斗。联机入口另取实际浏览器和兼容的游戏服务器核对。 [网页人机与 C++ 决斗实测](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke) · [Unity 浏览器网络能力](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-networking.html) · [RevGame 服务端联机部署](https://github.com/Yokino337088/RevGame/blob/18608fa77f223696244d801ed15d232faae51fc4/RevGame_Server/README.md#L46-L56) · [浏览器存档验证](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL#keep-browser-saves)

![RevGame 在 Edge 运行的第四章战斗](media/cross-platform-background-20261201/webgl-chapter04.png)

*这张图来自第四章的 WebGL 实包试跑。大厅打开以后才到这一步。排查时可以对照棋盘、战斗特效和右侧沼泽雾。* [第四章网页实包与画面对照](https://github.com/Yokino337088/RevGame/wiki/%E7%AB%A0%E8%8A%82%E8%83%8C%E6%99%AF%E5%92%8C%E6%A3%8B%E7%9B%98%E7%9A%84%E6%B8%B2%E6%9F%93%E4%BC%98%E5%8C%96)

📊 **同一个网址下面，仍有优化可做。** RevGame 在同一份网页包的第四章 81 棋短测里，实际绘制尺寸从 2732 × 1536 调到 1600 × 899，平均帧率从 **49.9 提到 59.1**。这个数字属于当时的桌面设备与测试条件。它给出的办法可以换设备重做：保持场景和负载一致，一次只改一项。 [Web 端绘制与开场实测](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%A9%E7%BD%91%E9%A1%B5%E7%89%88%E7%82%B9%E5%BE%97%E5%BF%AB%E3%80%81%E6%89%93%E5%BE%97%E9%A1%BA)

### 🎯 自己做游戏时，先拿这个问题做决定

🧭 **“调查就是解决问题”**。先想清楚你要让谁点开，想让他接着做什么。为了把可试玩版本发给不同系统的朋友，一条普通 Web 链接往往是成本较低的入口。要在微信或抖音内被找到、使用平台账号和分享，就把对应小游戏当作一个要单独出包和验收的目标。需要原生插件，或者要交付适合离线分发的版本时，按这些玩家的系统准备安装包，再实地验证。

🎮 回到 RevGame 的例子，**Web 提供了一条共同的试玩路，验证这条路时要走到一局结束。** 知道自己要验哪一项之后，就可以从网页包的文件、启动和发布一步步看下去。 [下一篇 · WebGL 打包新手指南](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97) · [Web 端构建目录](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA)
