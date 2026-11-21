[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

早期 Web 包可以进大厅，进入决斗才会创建 C++ 内核。WebGL 适配从实际决斗入口验证原生代码，退出则从大厅「我不玩了」走完整的网页清理。

## 同一份 C++17 源码怎么交付

| 宿主 | 内核文件与加载方式 |
| --- | --- |
| Windows Editor、桌面 Player | `RevGameCore.dll`，由宿主按库名加载 |
| Android Player | 对应 CPU 架构的 `libRevGameCore.so` |
| WebGL Player | Unity 的 Emscripten 将 C++17 编为 wasm32 对象，再打成 `libRevGameCore.a`，IL2CPP 链接时并入 `Web.wasm` |

使用生成 Player 的那套 Unity 工具链。`BuildWebGL.py` 用 `em++` 编译、`emar` 归档，用 Node 执行同库的 FIFO 和检查点回归后更新归档。Unity 只给 WebGL 导入该归档及网页 `.jslib`，各平台插件继续使用各自的导入设置。[Unity WebGL 原生插件说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-native-plugins-with-emscripten.html)

```powershell
# 将编辑器路径换成实际出包的 Unity.exe。
$editor = 'D:/Unity/2022.3.15f1c1/Editor/Unity.exe'
$archive = 'RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/WebGL/libRevGameCore.a'
py -3.13 -X utf8 RevGame_Client/RevGameCore/BuildWebGL.py --unity $editor --output $archive
$emscripten = Join-Path (Split-Path -Parent $editor) 'Data/PlaybackEngines/WebGLSupport/BuildTools/Emscripten'
& (Join-Path $emscripten 'llvm/llvm-nm.exe') --defined-only --extern-only $archive
```

## P/Invoke 在哪儿找函数

C++ 用 `extern "C"` 保留可供链接的名称。检查 `GameCore_Create`、`GameCore_Destroy`、`GameCore_Write`、`GameCore_Read`、`GameCore_SaveCheckpoint` 和 `GameCore_RestoreCheckpoint` 六个导出。接口使用指针、定宽整数和显式长度。`DuelCorePipe` 用 `SafeHandle` 持有本局实例，结束时由 `Dispose` 释放。[DuelCorePipe 源码](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs)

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

## 为什么退出停在原画面

早期只调用 `Application.Quit()`，浏览器仍然持有网页和最后一帧。当前流程先从 `GameFlow.RequestQuit` 尝试提交存档相关设置，经 `RevGameBrowser.jslib` 在当前画布派发 `revgame:quit`，让原来的 Wasm 回调先返回。网页再调用一次 `unityInstance.Quit()`，等待最多 1,500 毫秒并请求关闭标签页。浏览器保留普通标签页时，页面进入 `?exit=1`，显示「已退出游戏」，玩家点击「重新进入」时才建新实例。[网页模板源码](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html) · [浏览器关闭窗口规则](https://html.spec.whatwg.org/multipage/nav-history-apis.html#dom-window-close-dev)

## 当时怎么验证

- Emscripten 的 FIFO、检查点回归以及 Windows 决斗预测回归通过。该次 WebGL Release 的 Build ID 为 `b58c2f7cc4774be28faf627438b4f5c1`，0 个错误及 1 条既有编译警告，六个原生导出和退出桥均进入实际链接。
- 本机 Edge 完成本地人机 50 手后，通过「和对面爆了」进入选角和决斗。对手连击使黑方生命从 300 降到 30，覆盖了托管层创建内核、提交封帧和读取结果。
- 早期发布曾验证从试玩入口打开的标签页可以关闭。后续直进方式保留浏览器拒绝关闭时的「已退出游戏」页面，模板断言覆盖重复退出、等待超时和拒绝关闭的回退。[GitHub Pages 发布记录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98_2026-11-21.html) · [原生构建脚本](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/RevGameCore/BuildWebGL.py)
