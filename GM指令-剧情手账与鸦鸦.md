📖 **手动回看可以走 `剧情/篇章清单` → `剧情/播放篇章` → `剧情/状态`**。先复制想播的篇章 ID（配置里的稳定名字，例如 `opening`），再选下一句或跳过。等背景和对白就绪后操作。

🪶 大厅的「鸦鸦点滴」可直接打开或交给 GM 点击。进入小屋交互剧情用 `RevGame/旮旯给木/打开`，逐句检查字幕和节点后以 `RevGame/旮旯给木/返回大厅` 收尾。

## 🔓 在 Editor Play 直接看六章

🧪 在 Unity 里按 Play，从大厅点击「远征」。六个章节按钮都显示「开始挑战」。同一次 Play 的起始手牌池包含 **9 种配置棋子**。大厅还开放六章插画和小屋续篇，并提供「回看序章」「重玩教学」两个入口。

![Editor Play 的六章按钮均可交互](media/lobby-book-flat-2026-12-06/editor-chapters-image.png)

🔎 用 GM `测试包/开放状态` 查看 `editorPreview`、`unlockedChapter` 和棋种数。这里的开放指**访问许可**。通关、插画已阅和续篇访问位仍按各自的真实流程记账。需要回归原有门禁时，在编辑态启用 `game.story.test-arm` 的隔离存档。单独传 `openContent=true` 可在同一内存档测试 Editor 的开放访问。结束 Play 后执行 `game.story.test-disarm`。

## 📋 指令表

| 完整指令 | 参数顺序 | 用途 |
| --- | --- | --- |
| `测试包/开放状态` | — | 查看 Editor 预览、章节、棋种、插画和续篇开放状态 |
| `剧情/篇章清单` | — | 只读当前StoryBook所有篇章ID、标题和背景章节 |
| `剧情/重播开场` | — | 正式开场重播，不改首次存档或启动实操教学；accepted表示接受 |
| `剧情/播放篇章` | 篇章ID&#124;文本(默认 opening) | 按篇章配置原地预览对白与背景，不写进度。ID见剧情/篇章清单 |
| `剧情/下一句` | — | 与剧情点击共用入口，末句正常结束；未播放时明确拒绝 |
| `剧情/跳过` | — | 与右上角跳过按钮共用正式收尾，解除输入锁；不伪造棋盘实操完成 |
| `剧情/状态` | — | 只读当前篇章、行号、门禁、立绘/背景就绪与布局 |
| `RevGame/播放初始剧情` | — | 重播开场剧情；保留首次进度，不自动进入教学，accepted仅表示请求已接受 |
| `RevGame/剧情下一句` | — | 与剧情继续按钮相同；不跳过战斗或改进度存档 |
| `RevGame/旮旯给木/打开` | 播放打字机&#124;开关(默认 true) | 在独立场景从开头预览续篇，参数决定是否播放打字机 |
| `RevGame/旮旯给木/下一句` | 当前节点ID&#124;文本(可空) | 与继续按钮共用推进。可传当前节点 ID 防止重复推进 |
| `RevGame/旮旯给木/状态` | — | 只读当前场景、节点、落屏状态和过场锁 |
| `RevGame/旮旯给木/返回大厅` | — | 取消正在加载的剧情，或按正式流程从剧情返回大厅 |
| `RevGame/鸦鸦点滴/解锁六章` | — | 在当前 Editor Play 会话预览全部六章插画，不写入通关存档 **编辑器**。 |
| `RevGame/鸦鸦点滴/打开` | — | 从大厅左上角的真实按钮打开收藏书 |
| `RevGame/鸦鸦点滴/翻页` | 方向&#124;整数(默认 1) | 点击实际翻页按钮，方向1下一页、-1上一页；锁页保留提示 |
| `RevGame/鸦鸦点滴/拖页` | 方向&#124;整数(默认 1) → 幅度&#124;小数(默认 0.5) → 松手&#124;开关(默认 true) | 隔离Play模拟书角拖拽，方向±1，幅度0～1；保持后可继续拖或松手 |
| `RevGame/鸦鸦点滴/合上` | — | 点击收藏书原位合上按钮，动画结束后归还图层 |
| `RevGame/鸦鸦点滴/状态` | — | 只读实际通关、已阅位图、大厅提示和活动书页 |
| `鸦鸦/互动状态` | — | 只读当前评价、是否弹出、气泡和图片租约 |
| `鸦鸦/测试评价` | 档位&#124;整数(默认 1) | 仅隔离局输入1夸奖/2鞭策/3嘲讽事实窗口，经正式控频与资源播放 |

## 📖 大厅书本怎样逐页摊开

🪶 打开「鸦鸦点滴」或「项目开源」，**封面从第一帧铺满阅读区**。封面揭开后，四张纸依次从右向左绕书脊翻过。点击「合上书」，四张纸从左向右翻回，封面合拢后返回大厅。完整开书与合书各 **0.91 秒**，封面、纸页和阅读交接一起按 **2 倍速度**播放。开书途中按返回，从当前页姿态向后播放。

![项目开源开书中间帧，纸页从右侧抬起，四角与书脊固定](media/lobby-book-flat-2026-12-06/project-opening-image.png)

![鸦鸦点滴合书中间帧，纸页向右翻回，书框仍填满画面](media/lobby-book-flat-2026-12-06/yaya-closing-image.png)

🔎 先前的入场画面缩放了整本书，并用带透视的坐标绘纸。现在 `GameBookOpening` 固定在阅读区，开合共用一条时间轴，`GameBookOpeningGraphic` 只生成在途纸页的弯折几何。阅读页重新出现时，临时纸面在相同位置交接。大厅使用开窗票据识别早退，再由面板回收翻页与贴图引用。 [开合时间轴](https://github.com/Yokino337088/RevGame/blob/01125b69612cb8e92a8edcc47f07bd90b7e5abfd/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/GameBookOpening.cs#L17) · [纸面网格](https://github.com/Yokino337088/RevGame/blob/b8d408003079e099117e3e8a286d18966ce2ae66/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/GameBookOpeningGraphic.cs#L42)

🧪 在 Unity 2022.3.15f1c1、Direct3D11 的原工程中，从大厅运行 `RevGame/鸦鸦点滴/打开`，或给 `RevGame/点击` 传 `HomePanel/btnProjectOpenSource`。通过 `memories.state` 和 `project-book.state` 检查 `entrance`。两处摊平时均为 **4 张已起动、4 张已落下**。反向合书过程中方向变为 `LeftToRight`。项目总览可以进入作者页。收藏书六张插画都能实际加载，关闭后六章贴图引用均归零。

![鸦鸦点滴正常摊开并显示第一章实际插画](media/lobby-book-flat-2026-12-06/yaya-reading-image.png)

🛠️ 在 `ta.frame-events` 里定位 `Canvas.RenderOverlays`，再用 `ta.frame-analyze` 查看纸面对应的绘制。在项目书代表性开合帧中，**颜色目标均为 1920 × 1080**，纸底和两张正在卷动的纸共用一次 `UI/Default` 绘制、80 个顶点，绑定 `OpenBook`。摊平后由 `RevGame/YayaMemories/PaperCurl` 的纸面绘制接手。这里的顶点数只描述所选绘制事件。对照两本书每个转场的四个 64 × 64 角块，16,384 个像素中只有 5 个出现色值差异，最大通道差值为 1。 [纸面 Shader](https://github.com/Yokino337088/RevGame/blob/b8d408003079e099117e3e8a286d18966ce2ae66/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/YayaMemories/YayaBookPaper.shader#L20) · [UnityBookPageCurl](https://github.com/Dandarawy/UnityBookPageCurl) · [StPageFlip](https://github.com/Nodlik/StPageFlip)

↩️ [返回《GM指令对照表》](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4%E5%AF%B9%E7%85%A7%E8%A1%A8)
