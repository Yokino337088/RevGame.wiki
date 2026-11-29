⚔️ **网页能进大厅，点了决斗才会碰到这次故障。** 算决斗用到 C++（这里用来写战斗计算的语言），退出又需要把网页里的游戏停下来。这里用玩家真的会做的两项操作来查。

[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

原生插件（为当前设备直接执行而编好的额外代码）在这个项目负责算决斗。C++17 是使用的 C++ 语言版本。宿主（把这套游戏带起来的编辑器、游戏包或浏览器）不同，接入用的文件也不同。

## 📦 同一份战斗代码，三个平台怎么装

| 宿主 | 内核文件与加载方式 |
| --- | --- |
| Windows Editor、桌面 Player | `RevGameCore.dll`，由宿主按库名加载 |
| Android Player | 对应 CPU 架构的 `libRevGameCore.so` |
| WebGL Player | Unity 的 Emscripten 将 C++17 编为 wasm32 对象，再打成 `libRevGameCore.a`，IL2CPP 链接时并入 `Web.wasm` |

Player（实际运行的游戏）用哪套 Unity 编译工具，这个插件就用同一套。Emscripten（把 C/C++ 编成浏览器代码的工具）里的 `em++` 编译，`emar` 把文件装进归档。`wasm32` 指采用 32 位地址的 Wasm，Wasm 是浏览器可执行的指令。构建还用 Node（不用开网页也能跑 JavaScript 的工具）查 FIFO（先进去的先出来）和检查点（保存一个能继续打的位置）。Unity 只给 WebGL 导入 `.a`（编译好的代码包）和 `.jslib`（Unity 调网页用的一小段脚本）。 [Unity WebGL 原生插件说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-native-plugins-with-emscripten.html)

```powershell
# 将编辑器路径换成实际出包的 Unity.exe。
$editor = 'D:/Unity/2022.3.15f1c1/Editor/Unity.exe'
$archive = 'RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/WebGL/libRevGameCore.a'
py -3.13 -X utf8 RevGame_Client/RevGameCore/BuildWebGL.py --unity $editor --output $archive
$emscripten = Join-Path (Split-Path -Parent $editor) 'Data/PlaybackEngines/WebGLSupport/BuildTools/Emscripten'
& (Join-Path $emscripten 'llvm/llvm-nm.exe') --defined-only --extern-only $archive
```

## 🔎 C# 去哪里找 C++ 的创建方法？

P/Invoke（C# 调用原生程序的方法）要先找到名字。`extern "C"` 让 C++ 用 C 的命名方式。六个导出（留给外部调用的方法名）都要核对。创建和清理用 `GameCore_Create`、`GameCore_Destroy`，传递和读取数据用 `GameCore_Write`、`GameCore_Read`，保存和恢复用 `GameCore_SaveCheckpoint`、`GameCore_RestoreCheckpoint`。

接口使用指针（把数据存放地址传过去）、定宽整数（明确数字占多少位）和长度。`DuelCorePipe` 通过 `SafeHandle`（帮助按时归还对象的凭据）持有本局，离场用 `Dispose`（主动结束并清理）释放。 [DuelCorePipe 源码](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs)

```csharp
#if UNITY_WEBGL && !UNITY_EDITOR
private const string Library = "__Internal";
#else
private const string Library = "RevGameCore";
#endif

[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
private static extern IntPtr GameCore_Create();
```

| 报错或现象 | 先查哪里 |
| --- | --- |
| `DllNotFoundException` | 实际运行的是 WebGL Player 还是 Editor，以及 P/Invoke 的分支是否正确。 |
| `undefined symbol: GameCore_*` | `extern "C"`、`llvm-nm` 的导出、Plugin Inspector 平台选择和 IL2CPP 的实际链接输入。 |
| 链接器读不了归档 | 工具链与 Unity 是否同版，归档里的对象是否为 wasm32，线程配置是否对应。 |
| 符号绑定成功，首次调用失败 | 指针宽度、整数类型、数组方向、长度配对及实例所有权。 |

## 退出以后，怎么让网页也停下来

早期只叫 Unity 自己退出，浏览器标签页还在，画面也留在最后一张。**先保存，等正在执行的游戏代码返回，再交给网页收尾。** 当时的网页模板收到 `RevGameBrowser.jslib` 发来的 `revgame:quit`，接着调用 `unityInstance.Quit()`，最多等 1,500 毫秒并请求关闭标签页。浏览器保留普通标签页时，`?exit=1` 显示「已退出游戏」，点「重新进入」才重建游戏实例。 [当时的网页模板](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html) · [浏览器关闭窗口规则](https://html.spec.whatwg.org/multipage/nav-history-apis.html#dom-window-close-dev)

### 💾 确认浏览器写入之后再离开

🔎 **游戏把文件写进内存之后，浏览器还有一次真正入库的工作。** WebGL 通过 IndexedDB（浏览器的本地数据库）保存游戏进度、设置和无尽续档。这版 Unity 会用定时器补做排队中的同步，退出收尾又会清除定时器，所以代码请求保存之后，还要等浏览器确认。浏览器按网址所在的位置恢复原来的存档。 [Unity 存档目录](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Application-persistentDataPath.html) · [Emscripten 文件同步](https://emscripten.org/docs/api_reference/Filesystem-API.html)

🧰 **现在先提交待保存的设置和积分，等 Player 停止，再等原先在途的事务结束并确认最后一次写回。** 页面只有拿到写入成功的回调才会关页或显示「已保存并退出游戏」。写入失败时，保留这一页供玩家重试。重新打开同一浏览器的同一试玩地址，就沿用原来的站点存档。 [退出与存档修复](https://github.com/Yokino337088/RevGame/commit/f3288d243d37cdccb3b2154dd8daca5a01fc3306) · [正式 WebGL 构建](https://github.com/Yokino337088/RevGame/actions/runs/46182314963)

## ✅ 当时到决斗里查了什么

- 构建编号（指定是哪份游戏包）`b58c2f7cc4774be28faf627438b4f5c1`，0 个错误和 1 条既有警告。FIFO、检查点和 Windows 决斗预测回归（改完重新跑旧测试）通过，六个方法和退出消息进入了正式链接（把各段代码拼进游戏）。
- 🎮 本机 Edge 实际玩 50 手，在「和对面爆了」后选角并进入决斗。对手连续攻击，黑方从 300 生命降到 30。说明游戏把这局创建、把每步指令交出、并读到了实际战斗结果。
- 退出从试玩入口及网页直进方式分别验证。浏览器允许关的标签页可关闭，拒绝关的显示「已退出游戏」。模板也检查重复点击、等待超时和拒绝关闭三种情况。 [GitHub Pages 发布记录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98_2026-11-21.html) · [原生构建脚本](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/RevGameCore/BuildWebGL.py)
