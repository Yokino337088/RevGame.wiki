[《构建》目录](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA) · 2026 年 11 月 21 日

这次用 Unity 2022.3.15f1c1 和 IL2CPP 生成正式 WebGL Player。下面按故障发生的位置记录当时的现象、原因和复用方法。

## 构建工单与编译

| 现象 | 当时的原因 | 处理 |
| --- | --- | --- |
| `build.target` 报 `DirectoryNotFoundException`，路径结尾是 `target-started` | 内存工单沿用了磁盘工单的标记路径。切平台跨域重载时读不到这个目录。 | Revolution 用 Editor `SessionState` 保存原工单标识。重载后查同一工单，同时用 `build settings` 回读实际目标。若原工单回 `JobNotFound`，以目标和编译状态确认已完成的阶段。 |
| Emscripten 先报 `UnicodeDecodeError: 'gbk'`，随后是 `IndexError` | Unity 配套 Python 默认按 cp936 解读 `llvm-nm` 的输出。 | 用 `PYTHONUTF8=1` 的编译进程环境重跑。框架 Windows WebGL 构建入口在构建期间设置并恢复这个变量，实际中文路径下复跑成功。 |
| 客户端等待超时 | Unity Editor 中的构建仍在继续。该次长构建最终耗时 2,165.135 秒并成功出包。 | 长任务用 `--detach`，保存工单 ID。用 `job <工单ID> --wait` 等原任务，并回读最终 BuildReport。 |
| 正式版 `CS1061` 找不到重看序章或教学的方法 | 大厅引用的 `GameFlow.ReplayOpeningStory` 和 `ReplayTutorial` 被开发宏挡住。 | 大厅的正式入口随 Release 编译，GM 注册与开发诊断继续由开发宏保护。内容开放、实际通关和奖励领取各自按业务条件验证。 |

## 资源与网页运行

- Unity 原始 Player 目录一并复制了 PC、Android 和 WebGL 的 StreamingAssets。原始目录为 276,056,357 字节，当次正式交付目录为 114,816,045 字节。最终按清单核对 WebGL 平台主包和 119 个业务 AB 的摘要，再把同一版的入口、`Build/`、模板依赖和 WebGL 资源交付出去。
- 双击 `index.html` 时出现 `Failed to download file Build/Web.data.br`。页面以 `file://` 打开，加载器请求在游戏启动前就失败。用 `启动网页游戏.cmd` 启动本机 HTTP 服务。部署原始 Brotli 包时用 `Content-Encoding: br`，Wasm 用 `Content-Type: application/wasm`。查看 Network 的实际响应，状态码为 `200` 时也要留意是否误回了 HTML。[Unity 2022.3 压缩与部署](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-deploying.html)
- 旧 `RevInput` 按同名查枚举，Unity 2022.3 使用 `KeyCode.Print`。框架补了 `PrintScreen` 到 `Print` 的兼容映射，保留既有绑定值。浏览器验收在玩家实际操作后分别听 BGM 和落子音效，并检查落子与键盘输入。[Unity WebGL 音频](https://docs.unity3d.com/2022.3/Documentation/Manual/webgl-audio.html)
- 当前模板把画布铺满视口。点击「全屏」时再申请浏览器原生全屏，退出后可以再次请求。[网页模板源码](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/UnityProject/RevGame.Unity/Assets/WebGLTemplates/RevGameFullscreen/index.html)

## Revolution 运行时审计

| 位置 | 沿用的处理 |
| --- | --- |
| AB 请求与退场 | `ReleaseAll` 后让旧代的在途请求中止并停止重试，记录包名、请求结果和 HTTP 状态，消费者在自己的作用域释放资源。 |
| 存档 | 主档和备份提交后排队写回 IndexedDB。验证时用同一站点与页面目录，分别核对虚拟文件的提交和浏览器写回。 |
| 文件日志和自动化 | 通过能力探测后再建桌面文件线程。浏览器及已接入小游戏的 Player 使用各自可用的能力。 |
| 声音和 Editor | 区分「Build Target 选了 WebGL」与「程序实际跑在网页里」。桌面 Editor 继续按桌面宿主处理音频。 |

[Revolution WebGL 技术参考](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/.codex/skills/revolution-framework/references/webgl-delivery.md)

## 当日记录中的验收

- 一次正式 WebGL BuildReport 为 22 分 08 秒，0 个错误和 1 条 Fantasy `CS1998` 警告。该包的 AB 清单、主包和交付目录已核验。
- 早期 Web Player 用本机 HTTP 和 Edge 从序章走过教学、进入大厅并实际落子，分别观察了输入、BGM 和操作音。
- 同日的框架改动另有 WebGL 编译、存档插件链接及写回测试证据。用原报告内各自的构建 ID 和工单区分 Player 对局与框架验证。构建后在 Editor 回读到 `StandaloneWindows64`。

下一次出包时先检查 WebGL 资源目标，再检查 Player BuildReport，最后用实际 HTTP 地址走玩家路径。[RevGame 网页版交付规范](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/.codex/skills/revgame-development/references/webgl-delivery.md)

[仓库中的 HTML 原稿](https://github.com/Yokino337088/RevGame/blob/35ddce219bf8549274665f8214e8c6f1f4cb5043/RevGame_Client/%E6%96%87%E6%A1%A3/%E5%AE%89%E5%8D%93%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E6%8A%A5%E5%91%8A/WebGL%E6%9E%84%E5%BB%BA%E8%B8%A9%E5%9D%91%E5%A4%8D%E7%9B%98_2026-11-21.html)
