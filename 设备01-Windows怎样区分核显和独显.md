🎮 玩家在双显卡电脑上跑游戏，设备列表里有两张卡。要判断能省哪些工作，先查 Unity 正在使用哪张。**把系统里有独显当成游戏用了独显，会让后续每一轮数据都记错设备。**

## 🖥️ 匹配正在跑的适配器

启动时从 Unity 读当前渲染设备的供应商 ID 和设备 ID，再在 Windows DXCore 的图形适配器列表里找唯一匹配。驱动的 `IsHardware` 排除软件适配器，`IsIntegrated` 区分核显和独显。未匹配、多重匹配或系统接口不可用时保留未知。**这段查询只读，沿用玩家与系统已选的显卡。** 本机直接调用真实 DXCore，RTX 4060 返回独显、UHD 770 返回核显，伪造的不匹配 ID 保持未知。Unity 实际使用的是 RTX 4060。 [Windows 识别代码](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Startup/GameWindowsGpu.cs) · [Microsoft DXCore 适配器属性](https://learn.microsoft.com/en-us/windows/win32/api/dxcore_interface/ne-dxcore_interface-dxcoreadapterproperty)

| 实际发现 | 生产策略 |
| --- | --- |
| 核显 | 保留紧凑 CPU 顶点流和共享批次。仍用 GPU 绘制，少持有一份插值端点缓冲，省电档把普通弹道容量收紧到 24。棋心预警、范围技和伤害回执照常 |
| 独显且较大预算 | 逻辑核、内存与显存提示达标，Shader、图形 API 和真实 AB 变体支持，实绘敌潮达到 192 只才启用顶点插值 |
| 未知与小批次 | 继续兼容双流，玩家窗口、分辨率和 VSync 仍由原宿主设置管理 |

阈值进入后有回落保护。原有 GPU 模式在 144 只及以上可以继续，避免 191 与 192 之间反复重传。所有队伍、血量和结算照原逻辑步推进。 [档位条件](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Core/Performance/GameBattleDevicePolicy.cs) · [渲染选择](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessArena.cs)

```mermaid
flowchart TD
    L["逻辑快照"] --> R["确定真实可见敌潮与血条"]
    R --> S{"当前设备、Shader 和批量达标"}
    S -->|通过| E["样本变更时上传起终点"]
    E --> B["中间帧只传比例"]
    B --> V["顶点 Shader 画身体与血条"]
    S -->|走兼容| C["CPU 计算四角并更新位置流"]
    C --> D["正常 Mesh 绘制"]
```

## 🎯 为什么把插值交给顶点 Shader

敌潮的位置固定由逻辑步提交。CPU 路径在许多画面上都会把相同轨迹重新展开成一组四角再写入 Mesh。新路径只在样本和可见范围变化时上传起点、终点与四角偏移。两次逻辑样本之间改变统一的插值比例，顶点 Shader 自己算当前画面四角，身体和血条共用该比例。**普通中间帧省掉的是几何数据搬运。** 保留绘制索引顺序、原来的深度、颜色和图集参数。旧 AB 缺参数或变体时自动保留 CPU 路径。 [顶点数据与上传](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Endless/EndlessQuadBatch.cs) · [敌潮 Shader](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Endless/EndlessBatch.shader) · [血条 Shader](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Endless/EndlessHpBar.shader)

## 🧪 Windows 真 AB 上的四轮对照

源码 f1686343，Unity 2022.3.15f1c1 Editor，i7-13700、RTX 4060、D3D11、1920 × 1080 GameView，读回 Unity 多线程渲染已开。Windows AB 重建并通过映射检查后冷启动。隔离无尽固定种子 1101，同样生成 400 敌，CPU → GPU → GPU → CPU。指标采集从约 2.5 模拟秒开始，四轮观测点均约 8.8 模拟秒。几何字节包括 GPU 端点流，外观字节另计。

| 顺序 | 有效帧数 | 观测秒数 | P95 / P99 帧间隔 ms | 几何上传 MB/s | GPU 命中帧 |
| --- | ---: | ---: | ---: | ---: | ---: |
| CPU 1 | 1640 | 6.260 | 6.28 / 13.03 | 3.325 | 0 |
| GPU 1 | 1697 | 6.249 | 5.70 / 11.83 | 0.364 | 1697 |
| GPU 2 | 1773 | 6.282 | 5.20 / 11.29 | 0.365 | 1773 |
| CPU 2 | 1453 | 6.235 | 6.40 / 12.54 | 2.772 | 0 |

**两组中位 P95 从 6.34 降至 5.45 毫秒，几何上传速率从约 3.05 降至 0.365 MB/s。** 每轮都记录了 63 次捕获，结尾心核 100、139 敌仍存活、累计击杀 324、随机状态 209253513。表现取样点之间出生特效的可见批次数略有差异，数字也因此用整窗口径读。GIF 或单一画面无法推导这份统计量。退出后均回到大厅，域内 Logic 数回零。9 项无尽规则断言和 15 项几何、生命周期断言通过。后续源码再用原来的旧 PC AB 冷启动，实装 GPU 变体缺失时拒绝 GPU 强制请求，CPU 路径正常开战并退场。 [无尽 A/B 及业务观察入口](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs) · [几何回归](https://github.com/Yokino337088/RevGame/blob/b848588a78f84e3063b12357a6be9bcb08f9b526/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessHordePresentationChecks.cs)

📌 四轮是短时 Editor 对照。既有 i7-12700H / Iris Xe 独立 Windows IL2CPP 的六章真 AB 样本使用 1920 × 1080 和 VSync=1，81 棋组 P95 约 18.09～18.23 毫秒。那个记录为核显提供复跑起点，和本次敌潮 A/B 各用自己的输入、设备和统计范围。发布 Player、核显实战、GPU 专用时间以及温度各用自己的窗口。这一轮的轻量采样只提供 P95/P99，最长帧及超线次数需另采。同场暂停切换两条路径各留一帧用于检查绘制，切换与截图都在性能窗口外。新代码出包时仍要按原流程重新构建同平台 AB，先验资源映射再启动。复跑时，进入无尽隔离局后可用 `endless.horde-vertex-mode` 固定 `cpu` 或 `gpu`，先查看回执确认实际选中。正式玩家不需要手动指定模式。 [Windows 独立包测量](https://github.com/Yokino337088/RevGame/wiki/Windows%E6%AD%A3%E5%BC%8F%E6%B8%B8%E6%88%8F%E5%8C%85%E6%80%8E%E4%B9%88%E6%B5%8B)

---

[设备目录](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%87) · [上一页 · 设备总论](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%87%E6%80%BB%E8%AE%BA) · [下一页 · 02. 安卓怎样兼顾帧率和发热](https://github.com/Yokino337088/RevGame/wiki/%E8%AE%BE%E5%A4%8702-%E5%AE%89%E5%8D%93%E6%80%8E%E6%A0%B7%E5%85%BC%E9%A1%BE%E5%B8%A7%E7%8E%87%E5%92%8C%E5%8F%91%E7%83%AD)
