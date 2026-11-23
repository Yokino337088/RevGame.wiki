🎮 **Boss（关底头目）抬手，地上一整片危险格就该一起亮。** 这些格必须贴着真正会打到的位置，旁边的光束和中心光晕还要按各自的节奏播放。这次发现，同一段预警的许多格子在用同一块图、同一个颜色和同一条变化曲线，却各自重新准备一份绘图参数。

## 🔎 先把这一段要画的格装好

预警、专属技能及后续新增技能仍按各自的规则函数算出危险格。每格的图片、位置、颜色、前后顺序和弹跳动画继续照原设定。**同一段的格片用一条进度轨（从 0 走到 1 的动画计时），整招搭好后再交第一份完整参数。** 中心光、外环、闪光和光束仍用各自的时间轨。比如黑洞中心继续使用不透明暗色，地面的紫色格保留预警用途。 [基础格面与统一提交](https://github.com/Yokino337088/RevGame/blob/6b22f9d32ea3de92e95bd7ab7d6ef9af2745e53e/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.cs#L728) · [专属技能](https://github.com/Yokino337088/RevGame/blob/6b22f9d32ea3de92e95bd7ab7d6ef9af2745e53e/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.Exclusive.cs) · [后续拓展技能](https://github.com/Yokino337088/RevGame/blob/6b22f9d32ea3de92e95bd7ab7d6ef9af2745e53e/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.Expanded.cs)

## 参数可以共用，实际图集照常读

一组格子使用同样的 **MaterialPropertyBlock（把一组绘图参数交给渲染器的临时容器）**。程序用首格准备实际纹理、图集坐标、颜色和进度，依次交给每个 SpriteRenderer（把一张精灵图画出来的组件）。Unity 会复制提交的内容，因此临时容器可以继续复用。换到另一份图集绑定（正在用的图片所在的那张大图）时重读贴图和坐标。技能结束或战斗中止时停止该时间轴、清除格片和引用，再把对象交回可复用的池。 [参数、图集与回池实现](https://github.com/Yokino337088/RevGame/blob/6b22f9d32ea3de92e95bd7ab7d6ef9af2745e53e/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.cs#L753)

## 🧪 把少做的工作数出来

下表是按源码追踪的**同一段实际创建 N 个格片**时的局部调用次数。首帧只数搭建到首个有效参数交付，活动更新只数共同进度变化所触发的工作。中心和光束按独立片单列。

| 观察点 | 旧路径 | 新路径 |
| --- | ---: | ---: |
| 同一段格片的进度轨 | N 条 | 1 条 |
| 预警建立时给渲染器提交参数 | 3 × N 次 | N 次 |
| 命中建立时给渲染器提交参数 | 2 × N 次 | N 次 |
| 同段进度变化时准备参数 | N 次 | 1 次 |
| 同段进度变化时给各格渲染器提交 | N 次 | N 次 |

**节省的是 CPU（处理规则和准备画面的处理器）准备与重复提交的工作。** 相同的格片都还在画，Draw Call（向显卡发起的绘制调用）和 GPU（负责画图的处理器）用时要在实际图形平台单独采样。 [《通用 → GPU》](https://github.com/Yokino337088/RevGame/wiki/GPU-%E5%B0%91%E7%94%BB%E7%9C%8B%E4%B8%8D%E5%88%B0%E7%9A%84%E4%B8%9C%E8%A5%BF)

本次检查以 `6b22f9d3` 的 Windows Unity Editor 2022.3.15f1c1 运行真 PC 资源包。Core i7-12700H、Intel Iris Xe、Direct3D11，启用了渲染线程。设备自检为省电档并固定压测的显示条件。编辑态重编译请求 `ad069c05525140919a43dd951605832e` 已完成，返回 0 条错误。进隔离大厅再启动 `game.boss-impact.begin`，它按正式开发入口进各章第 10 回合，保留受击、声音和退场流程。 [六章实际 Play 检查](https://github.com/Yokino337088/RevGame/blob/6b22f9d32ea3de92e95bd7ab7d6ef9af2745e53e/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/GameBossImpactPlayChecks.cs#L55)

⚠️ 第一轮从隔离大厅开始，第一章还没有产出技能结论时，编辑器进程在 Unity 原生反序列化阶段退出。调用栈含 `ProfilerSymbolsDelayedDeletion::AddCloneObject` 和 `ThreadDeserializer`。记录这次中断并重新启动编辑器。具体触发原因尚未验证。

重启后跑完六章 60 个技能案例。59 个通过，共通过 853 条断言，收到 133 次施法段和 437 条实际命中回执。单轮最多观测到 81 个正在动的棋格、同一帧启动 12 个格面效果、同时 3 个 Boss 特效对象。回执确认从隔离对局退回大厅，Unity 和音频错误计数都是 0。

🧪 第五章「绝对零域」在开发指令尝试开始施法时被拒绝，该例未到达预警或绘制。全量套件仍记为失败。单独复查结果见下。

单独重跑第五章同一招时，原夹具的 19 条断言都通过，收到 1 段施法、2 次真实扣血，Unity 和音频错误为 0，随后退回大厅。**绝对零域是单段技能，只打离中心两格的边框。** 备战时最高攻击的棋子变了，原夹具恰好可能让整个边框空着。

| 在真实规则中逐步复现 | 计划中心 | 实际边框目标 | 正式施法入口 |
| --- | --- | ---: | --- |
| 贴身靶为一星 | `(1, 2)` | 2 | 接受 |
| 把 `(4, 6)` 的贴身靶升到二星 | `(4, 6)` | 0 | 拒绝，Boss 仍在等待 |
| 从 `(1, 2)` 把另一枚靶子移到 `(4, 4)` | `(4, 6)` | 1 | 接受 |

固定遍历随机种子（决定一局随机结果的数字）0～255，在真实战斗服务中让准备增益照常结算。旧夹具找到合法目标 254 次。种子 90 与 196 把 `(4, 6)` 的弓手升到二星，两次都复现空边框。开发测试现在先查询正式的施法计划。当前摆法没有合法边框目标时，夹具才用真实棋盘点击入口移动一枚靶子，再检查原几何。两条失败种子重跑都能施法，整组达到 256／256。正式玩法的选人和伤害仍走原规则。 [固定靶场的调整](https://github.com/Yokino337088/RevGame/blob/6e06ffbf7d7763a07987b2922c4f84ca96595a36/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/GameBossImpactPlayChecks.cs#L419)

✅ **靶位修正后，绝对零域在 Windows Editor 单招复测通过。** 重编译请求 `eefdaaa9b5ff4823b3b13e39c39415f6` 完成，返回 0 条错误。真资源测试 `233558-ch5-5` 用约 4.34 秒观察到 1 段施法、2 次真实扣血、特效和音效，19 条断言通过，新增 Unity 和音频错误都是 0，退场完成。六章整轮 59 例通过，余下的第 60 例由这次单招补验。

## ✅ 实战时核对哪里亮、什么时候结束

核对预警格与命中格使用同一套规则定义。多段技能的预警可亮出整个计划，在单次命中时只结算该段。再查第一张画图时拿到正确纹理、每格仍按原节奏弹跳、中心效果正常退去。连续播放两次、换回合或直接回大厅时，上一段动画的结束回调与图集引用也要随原来一局一起收好。

[回《远征 Boss 战》](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81Boss%E6%88%98) · [Boss 放出持续技能后棋盘怎么算](https://github.com/Yokino337088/RevGame/wiki/Boss%E6%94%BE%E5%87%BA%E6%8C%81%E7%BB%AD%E6%8A%80%E8%83%BD%E5%90%8E%E6%A3%8B%E7%9B%98%E6%80%8E%E4%B9%88%E7%AE%97)
