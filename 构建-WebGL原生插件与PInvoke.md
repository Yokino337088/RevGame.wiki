⚔️ **网页能进大厅，点了决斗才会碰到这次故障。** 算决斗用到 C++（这里用来写战斗计算的语言），退出又需要把网页里的游戏停下来。这里用玩家真的会做的两项操作来查。

[《Web 端构建》](https://github.com/Yokino337088/RevGame/wiki/Web%E7%AB%AF%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日实测

原生插件（为当前设备直接执行而编好的额外代码）在这个项目负责算决斗。C++17 是使用的 C++ 语言版本。宿主（把这套游戏带起来的编辑器、游戏包或浏览器）不同，接入用的文件也不同。

<a id="core-build" name="core-build"></a>

## 📦 同一份 C++，怎么装进三个平台

| 宿主 | 内核文件与加载方式 |
| --- | --- |
| Windows Editor、桌面 Player | `RevGameCore.dll`，由宿主按库名加载 |
| Android Player | 对应 CPU 架构的 `libRevGameCore.so` |
| WebGL Player | Unity 的 Emscripten 将 C++17 编为 wasm32 对象，再打成 `libRevGameCore.a`。Unity 构建 Player 时把库静态链接进这一版的 `.wasm` |

🧩 Player（实际运行的游戏）用哪套 Unity 编译工具，这个插件就选同版 Emscripten（把 C/C++ 编成浏览器代码的工具）。`em++` 把每份源码编成 `.o`（只完成编译的一块代码），`emar` 把这些文件装成 `.a`（静态库，最终构建会从库中拿代码）。`wasm32` 表示目标使用 32 位地址。链接就是把游戏、引擎和插件代码拼成最终可以加载的程序。**浏览器只请求最终的 `.wasm`，Unity 已经把这个库链接进去。** [Unity WebGL 原生插件说明](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-native-plugins-with-emscripten.html)

## 🛠️ 改了 C++ 之后，怎样重建那份库

📁 C++ 的真正源码在 `RevGame_Client/RevGameCore/Source/`，对外约定在 `Include/GameCoreExport.h`。从仓库根目录运行下面的 PowerShell 示例。`BuildWebGL.py` 使用 Windows 安装中 Unity WebGL 模块附带的 Python、Emscripten 和 Node（能在命令行运行 JavaScript 的工具）。 [头文件](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/RevGameCore/Include/GameCoreExport.h#L14-L38) · [工具链定位](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/RevGameCore/BuildWebGL.py#L10-L25)

```powershell
# 换成自己机器上实际用于出包、已安装 WebGL Build Support 的 Unity.exe。
$editor = 'D:/Unity/2022.3.15f1c1/Editor/Unity.exe'
# 这是 Unity 按 WebGL 导入的库。随库提交原有 .meta 才能保留平台选择。
$archive = 'RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/WebGL/libRevGameCore.a'
# 脚本先在临时目录编译并跑原生回归，全部通过才写这个目标文件。
py -3.13 -X utf8 RevGame_Client/RevGameCore/BuildWebGL.py --unity $editor --output $archive
# 按实际 Editor 的位置反找它配套的 WebGL 工具链。
$emscripten = Join-Path (Split-Path -Parent $editor) 'Data/PlaybackEngines/WebGLSupport/BuildTools/Emscripten'
# 只列归档中已定义的外部符号，便于逐个认出六个 GameCore_* 方法。
& (Join-Path $emscripten 'llvm/llvm-nm.exe') --defined-only --extern-only $archive
```


🧪 **脚本为什么先试这个库，再把它交给 Unity？** 它把同一个归档连给 `Tests/PipeChecks.cpp`，用 Unity 配套的 Node 验证先写先读（FIFO）和检查点（保存一段能继续打的对局状态），再用临时文件替换正式归档。任一进程失败就抛错，原归档仍在。关键实现逐行如下。 [归档、测试与替换源码](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/RevGameCore/BuildWebGL.py#L22-L49)

```python
# 摘自 build 函数。其余变量由前面的工具链和临时目录初始化。
compiler = [str(python), str(emscripten / "em++.py"), "-std=c++17", "-O2", "-I", str(core / "Include")]
objects = []  # 用来收集本轮编好的对象文件。
for source in sorted((core / "Source").glob("*.cpp")):  # 只取生产源码，按文件名稳定排序。
    obj = folder / (source.stem + ".o")  # 每份源码写一个编译后的对象文件。
    subprocess.run([*compiler, "-c", str(source), "-o", str(obj)], check=True, env=environment)
    objects.append(str(obj))  # 成功的对象才加入归档清单。
subprocess.run([str(python), str(emscripten / "emar.py"), "rcs", str(archive), *objects],
               check=True, env=environment)  # 把对象写进静态库，并建立供链接器查找的索引。
probe = folder / "RevGameCoreChecks.js"  # 给 Node 跑这一轮的测试入口。
subprocess.run([*compiler, str(core / "Tests/PipeChecks.cpp"), str(archive),
                "-s", "ENVIRONMENT=node", "-s", "SINGLE_FILE=1", "-o", str(probe)],
               check=True, env=environment)  # 测试程序链接的是刚才实际生成的归档。
subprocess.run([str(node), str(probe)], check=True, env=environment)  # 回归失败会停在这里。
```

📦 **让 Unity 能导入并让云端拿到同一份库。** `libRevGameCore.a.meta` 中只有 WebGL 平台启用，Windows Editor 继续读桌面库。若改了内核，把源码、更新后的静态库和对应平台配套改动随同一提交交付。当前 GameCI 从仓库取这份已提交的 WebGL 静态库，调用 Unity 构建 Player 时链接进去。本机的 Python 脚本用于重建库，`prepare-github-pages.mjs` 用于后来整理网页文件。 [WebGL 导入配置](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/WebGL/libRevGameCore.a.meta) · [GameCI 构建调用](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/.github/workflows/revgame-gameci-personal-release.yml#L140-L157)

## 🔎 C# 去哪里找 C++ 的创建方法？

P/Invoke（C# 调用原生程序的方法）要先找到名字。`extern "C"` 让 C++ 用 C 的命名方式。六个导出（留给外部调用的方法名）都要核对。创建和清理用 `GameCore_Create`、`GameCore_Destroy`，传递和读取数据用 `GameCore_Write`、`GameCore_Read`，保存和恢复用 `GameCore_SaveCheckpoint`、`GameCore_RestoreCheckpoint`。

🧩 下面两个声明摘自真正的头文件。**符号名、返回值和参数要与 C# 一一对应。** `GAME_CORE_API` 按目标平台定义方法的可见性，`extern "C"` 给链接器保留 C# 约定要找的名字。 [C++ 公开声明](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/RevGameCore/Include/GameCoreExport.h#L4-L38)

```cpp
// 这组声明也允许 C 使用。只有 C++ 需要 extern "C"。
#ifdef __cplusplus
extern "C" {
#endif
// 创建一局，返回指向这一局原生状态的地址。
GAME_CORE_API void* GameCore_Create(void);
// 把当初得到的地址还给库，由库销毁本局和队列。
GAME_CORE_API void GameCore_Destroy(void* handle);
#ifdef __cplusplus
}
#endif
```

接口使用指针（把数据存放地址传过去）、定宽整数（明确数字占多少位）和长度。`DuelCorePipe` 通过 `SafeHandle`（管理原生对象何时归还的 C# 类型）持有本局，离场用 `Dispose`（主动结束并清理）释放。 [DuelCorePipe 源码](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L70-L131)

```csharp
#if UNITY_WEBGL && !UNITY_EDITOR
// 最终的网页包从自己链接进去的原生代码中找这个方法。
private const string Library = "__Internal";
#else
// Editor 和其它平台按各自的动态库名查找。把 Editor 切到 WebGL 目标也走这里。
private const string Library = "RevGameCore";
#endif

// C# 按 C 的调用约定对接同名方法，参数及返回值对应 C++ 头文件。
[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
// C++ 把该局的 void* 指针交回来，SafeHandle 会在收尾时调用 GameCore_Destroy。
private static extern IntPtr GameCore_Create();
```

| 报错或现象 | 先查哪里 |
| --- | --- |
| `DllNotFoundException` | 实际运行的是 WebGL Player 还是 Editor，以及 P/Invoke 的分支是否正确。 |
| `undefined symbol: GameCore_*` | `extern "C"`、`llvm-nm` 的导出、Plugin Inspector 平台选择和 IL2CPP 的实际链接输入。 |
| 链接器读不了归档 | 工具链与 Unity 是否同版，归档里的对象是否为 wasm32，线程配置是否对应。 |
| 符号绑定成功，首次调用失败 | 指针宽度、整数类型、数组方向、长度配对及实例所有权。 |

🎮 **从三个地方收证据。** `llvm-nm` 能看到六个名字，说明库准备好了。Unity 的 WebGL 构建报告成功，说明 Player 完成链接。实际浏览器里点玩家对战、进入决斗并看到交火，才能检查托管层传入的帧和返回结果。 [怎样先打开网页版](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E6%89%93%E5%8C%85%E6%96%B0%E6%89%8B%E6%8C%87%E5%8D%97#open-web-player)

## 退出以后，怎么让网页也停下来

早期只叫 Unity 自己退出，浏览器标签页还在，画面也留在最后一张。**先保存，等正在执行的游戏代码返回，再交给网页收尾。** 当时的网页模板收到 `RevGameBrowser.jslib` 发来的 `revgame:quit`，接着调用 `unityInstance.Quit()`，最多等 1,500 毫秒并请求关闭标签页。浏览器保留普通标签页时，`?exit=1` 显示「已退出游戏」，点「重新进入」才重建游戏实例。 [当时的网页模板](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html) · [浏览器关闭窗口规则](https://html.spec.whatwg.org/multipage/nav-history-apis.html#dom-window-close-dev)

### 💾 确认浏览器写入之后再离开

🔎 **游戏把文件写进内存之后，浏览器还有一次真正入库的工作。** WebGL 通过 IndexedDB（浏览器的本地数据库）保存游戏进度、设置和无尽续档。这版 Unity 会用定时器补做排队中的同步，退出收尾又会清除定时器，所以代码请求保存之后，还要等浏览器确认。浏览器按网址所在的位置恢复原来的存档。 [Unity 存档目录](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Application-persistentDataPath.html) · [Emscripten 文件同步](https://emscripten.org/docs/api_reference/Filesystem-API.html)

🧰 **现在先提交待保存的设置和积分，等 Player 停止，再等原先在途的事务结束并确认最后一次写回。** 页面只有拿到写入成功的回调才会关页或显示「已保存并退出游戏」。写入失败时，保留这一页供玩家重试。重新打开同一浏览器的同一试玩地址，就沿用原来的站点存档。 [退出与存档修复](https://github.com/Yokino337088/RevGame/commit/f3288d243d37cdccb3b2154dd8daca5a01fc3306) · [正式 WebGL 构建](https://github.com/Yokino337088/RevGame/actions/runs/46182314963)

## ✅ 当时到决斗里查了什么

- 构建编号（指定是哪份游戏包）`b58c2f7cc4774be28faf627438b4f5c1`，0 个错误和 1 条既有警告。FIFO、检查点和 Windows 决斗预测回归（改完重新跑旧测试）通过，六个方法和退出消息进入了正式链接（把各段代码拼进游戏）。
- 🎮 本机 Edge 实际玩 50 手，在「和对面爆了」后选角并进入决斗。对手连续攻击，黑方从 300 生命降到 30。说明游戏把这局创建、把每步指令交出、并读到了实际战斗结果。
- 退出从试玩入口及网页直进方式分别验证。浏览器允许关的标签页可关闭，拒绝关的显示「已退出游戏」。模板也检查重复点击、等待超时和拒绝关闭三种情况。 [GitHub Pages 发布记录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL)

📮 当前正式包验包之后会继续走网站发布。如果部署前要另外了解常驻联机服务的正式产物，同一栏目也可以看服务端的构建和 Release 步骤。 [下一篇 · 把网页游戏发上 GitHub Pages](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-GitHubPages%E9%83%A8%E7%BD%B2WebGL) · [选读 · 服务端怎样从出包走到正式发布](https://github.com/Yokino337088/RevGame/wiki/%E6%9C%8D%E5%8A%A1%E7%AB%AF%E6%80%8E%E6%A0%B7%E4%BB%8E%E5%87%BA%E5%8C%85%E8%B5%B0%E5%88%B0%E6%AD%A3%E5%BC%8F%E5%8F%91%E5%B8%83)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98_2026-11-21.html) · [原生构建脚本](https://github.com/Yokino337088/RevGame/blob/b0cb2b4b5e10c72bfaf56473aec42bea1375fe24/RevGame_Client/RevGameCore/BuildWebGL.py)
