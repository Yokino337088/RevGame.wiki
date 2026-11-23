🎮 电脑里明明有一张独显，开游戏时却有可能用的是核显。核显通常集成在处理器里，和处理器共用内存。独显通常是一块单独的图形芯片，有自己的显存（存放图片和绘图数据的内存）。**RevGame 启动时先确认这一局实际用的是哪张显卡，再决定怎样分配画面工作。** 两种显卡都能画图，区别在于各自适合接手多少工作。

🖥️ 游戏先向 Unity（游戏运行所用的引擎）问当前用的显卡，再拿它的硬件编号和 Windows 清单比对。只匹配到一项时，才读系统报告的类型。结果不明确就用通用画法。查询过程沿用 Windows 选好的显卡。在测试电脑上，系统把 RTX 4060 报为独显，把 UHD 770 报为核显。Unity 当时用的是 RTX 4060。 [显卡识别代码](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameWindowsGpu.cs) · [微软的显卡类型说明](https://learn.microsoft.com/en-us/windows/win32/api/dxcore_interface/ne-dxcore_interface-dxcoreadapterproperty)

## 怪物走路时，少重复算几个位置

想象一只怪物刚才在第 2 格，下一次算战斗时已经走到了第 4 格。两次计算之间，画面可以把它画到第 3 格，让走路看起来连贯。**这个把中间位置补出来的做法，叫插值。** 怪物实际占哪格、有没有打中，仍由战斗规则决定。

CPU 是平时所说的处理器，这里负责算战斗和准备画面。GPU 是负责画图的芯片。原画法里，CPU 常常要为每张画面算好每只怪物图的四个角，再交给 GPU 画。新画法等位置样本或要画的一批怪物变了，才准备并发送起点、终点和四个角相对中心的位置。画中间那几张图时，游戏通常只告诉 GPU「现在走了一半」，请 GPU 自己算四角。血条也用同一个进度，怪物走到哪，血条跟到哪。**怪物一多，省下的主要是反复传位置的工作。** [位置怎样交给显卡](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.cs) · [怪物的绘图程序](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Endless/EndlessBatch.shader) · [血条的绘图程序](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Endless/EndlessHpBar.shader)

```mermaid
flowchart TD
    A["战斗算出怪物走到哪"] --> B{"显卡支持新画法，而且要画的怪物够多？"}
    B -->|是| C["送出起点、终点和图的角"]
    C --> D["中间只告诉显卡走了几成"]
    D --> E["显卡画出怪物和血条"]
    B -->|条件不足| F["处理器算好图的位置"]
    F --> E
```

## 💡 哪些时候值得用新画法

- **用核显时**，处理器继续准备位置，核显负责画。省电档还会把普通弹道（例如飞出去的箭）的同时播放上限从 48 条收紧到 24 条，让画面少忙一些。棋心受击提示、范围技能和伤害结算仍各走原来的流程。
- **用符合条件的独显时**，这一批要画的外围怪物达到 192 只才启用新画法。启用后可以继续用到只剩 144 只，再少才切回原画法。这样从 192 只掉到 191 只时，游戏可以接着画，免得怪物刚倒下一只就忙着换画法。
- **小批怪物、显卡类型不明，或装的是旧资源包时**，原来的画法照常工作。资源包（项目里简称 AB）是游戏运行时用的一包图片、绘图程序等文件。窗口大小和分辨率由原来的设置管理。 [档位怎样选](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Core/Performance/GameBattleDevicePolicy.cs) · [画法何时切换](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs)

<details>
<summary>想查为什么这台独显没启用，可以看这些条件</summary>

Windows 高档要求至少 8 个逻辑处理器（系统能同时分配工作的处理通道）、8192 MB 内存和 4096 MB 显存。还要确认当前图形接口、新绘图程序及同平台资源包支持这种画法。Shader 是显卡画图时执行的小程序。新版资源包里要实际带有对应的 Shader 版本，程序才会启用。 [档位和绘图支持条件](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Core/Performance/GameBattleDevicePolicy.cs)

</details>

## 🧪 400 只怪物实测，省下的是什么

在 RTX 4060 上，用同一个 Windows 资源包，进无尽模式四次，每次都用相同条件放出 400 只敌人。两种画法各测两次。**每秒传给显卡的位置数据，从约 3.05 MB 降到 0.365 MB，少了约 88%。** MB 是衡量数据多少的单位。

帧间隔是两张相邻画面之间隔了多久，通常用毫秒来记，1 秒是 1000 毫秒。把间隔从短到长排，**P95 是大约 95% 的画面能在多久以内接上下一张**。P99 再往慢的那一端看，约 99% 的间隔落在它以内。比如 P95 是 6.34 毫秒，说明每 100 个间隔里约有 95 个在 6.34 毫秒以内，剩下几个还可能更长。**成组看，P95 从 6.34 毫秒降到 5.45 毫秒。这两种画法里，新画法下偏慢的画面通常能接得更快。**

四轮打到同一时间点时，心核都剩 100，场上都剩 139 只敌人，都击杀了 324 只。测试最后都能回到大厅。又用旧资源包重新启动过一次，原画法能正常开战和退出。这轮数据来自这一台电脑的编辑器短测。打包后的正式游戏、核显实战和长时间运行要各自测一轮。 [测试怎么切换画法](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs) · [画面位置检查](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessHordePresentationChecks.cs)

<details>
<summary>想复跑测试，可以展开看四轮数字和条件</summary>

测试代码版本 `f1686343`。记录的是游戏在编辑器里相邻两次更新的时间，显示器实际刷出的画面要另测。Unity 2022.3.15f1c1 编辑器，i7-13700、RTX 4060，D3D11（Windows 下和显卡交互的接口），1920 × 1080 游戏画面。Unity 报告已开启多线程绘图。用重新打包的 Windows 资源，检查文件映射后从头启动。每轮从 400 只敌人开局，用固定随机种子 1101（让每轮从同一串随机结果开始）。从游戏内时间约 2.5 秒测到 8.8 秒。表里「测了多久」用的是实际经过的秒数。「CPU」两轮由处理器准备位置，「GPU」两轮由显卡补画中间位置。四轮都用同一张独显出图。

| 四轮顺序 | 记录的画面数 | 测了多久（秒） | P95 / P99 帧间隔（毫秒） | 每秒传的位置等绘图数据（MB） | 用新画法的帧数 |
| --- | ---: | ---: | ---: | ---: | ---: |
| CPU 1 | 1640 | 6.260 | 6.28 / 13.03 | 3.325 | 0 |
| GPU 1 | 1697 | 6.249 | 5.70 / 11.83 | 0.364 | 1697 |
| GPU 2 | 1773 | 6.282 | 5.20 / 11.29 | 0.365 | 1773 |
| CPU 2 | 1453 | 6.235 | 6.40 / 12.54 | 2.772 | 0 |

每轮都读到了 63 次战斗位置更新，结尾随机状态都是 209253513。怪物外观的数据另算，出生特效当时能看到的绘制组数略有差异，因此按整轮传输量来比较。9 项无尽规则检查、15 项绘图和进出场检查都通过。最长一帧、超线次数、显卡单独耗时和温度需要另采。暂停在同一场切换两种画法，各留了一帧用来对照外观，这些操作都在计时结束之后。

以前在 Intel Iris Xe 核显上的测试，是独立 Windows IL2CPP 版的六章资源包样本。用 i7-12700H、1920 × 1080，并开启画面与屏幕同步（VSync=1），81 棋组 P95 约 18.09～18.23 毫秒。这个结果用来给核显重测找起点。它的设备、玩法和统计范围和这次 400 敌测试各有自己的条件。

复跑先按原流程重建 Windows 资源包，检查每个资源能映射到包里，再开游戏。进入无尽测试局后，用 `endless.horde-vertex-mode` 选 `cpu` 或 `gpu`。先查看返回结果，确认选中的画法生效，再开始计时。正式玩家的画法由游戏自动选择。 [Windows 独立包测量](https://github.com/Yokino337088/RevGame/wiki/Windows%E6%AD%A3%E5%BC%8F%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E6%B5%8B)

</details>

---

[设备目录](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%87) · [上一页 · 设备总论](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%87%E6%80%BB%E8%AE%BA) · [下一页 · 02. 安卓怎样兼顾帧率和发热](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%8702-%E5%AE%89%E5%8D%93%E6%80%8E%E6%A0%B7%E5%85%BC%E9%A1%BE%E5%B8%A7%E7%8E%87%E5%92%8C%E5%8F%91%E7%83%AD)
