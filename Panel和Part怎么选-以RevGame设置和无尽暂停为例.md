⚙️ 在大厅打开设置，关掉后还是大厅。在无尽模式点暂停，点继续后还是同一局。**这两个例子都有一个已经开着的页面，临时内容由那页持有。** 用这条线就能判断一块 UI 是独立的 Panel，还是页面里的 Part。

## 🧩 Panel 和 Part 分别是什么

- 🏠 **Panel 是可以独立开关的页面。** 首页、选关页和无尽 HUD（战斗里的常驻信息层）都是例子。界面框架管理页面的打开、关闭、层级和是否加入返回栈。返回栈记着按返回时该处理哪个页面。
- ⚙️ **Part 是页面里面的一块内容，有一个宿主。** 宿主就是当前挂着它、管理它何时出现的面板。设置卡可以挂在首页、选关或战斗里。每次挂载都有一个宿主，关闭卡片后那个页面仍能用。
- 📦 **一份预制体也可以是 Part。** 预制体是 Unity 保存的一组控件和布局。设置有自己的一份预制体，便于多个页面加载。无尽暂停会直接利用 HUD 预制体里已经排好的控件。

## 🔎 选型先找负责打开和关闭的人

| 先问什么 | 能独立负责一段页面流程 | 已经有面板负责这段流程 |
| --- | --- | --- |
| 谁决定打开和返回 | 由流程通过 RevUI 打开，有自己的一次关闭与返回行为 | 由宿主装配或显示，返回可以先处理子内容 |
| 谁给它数据 | 页面读取业务状态或接收页面参数，再决定要显示哪些内容 | 宿主传来标题和按钮文案，或由 Part 观察共享设置 |
| 点按钮由谁执行 | 页面将实际命令交给对应的服务 | Part 转发点了哪个按钮，宿主结合当前阶段处理 |
| 结束后谁收尾 | 框架关闭页面，同时通知子组件清理 | Part 停动画、解除订阅，按装配方式隐藏或归还资源 |

🎯 **按所有权选，界面长成弹窗还是大屏幕是布局问题。** 一张玩家能独立进出的选关页适合当 Panel。已有页面里的设置、阶段选项和页签内容适合当 Part。哪怕当前只有一个宿主，寿命明确也能用 Part。需要多个页面用同一块布局时，预制体级 Part 会更方便。

## 🧭 核心设计理念

- 🧹 **一块内容有一个主人。** 谁装配它，谁负责它的显示条件和退场。这样离开战斗时，迟到的加载和上一局的回调有明确的清理位置。
- 🧾 **一份业务数据有一个写入口。** 滑杆、百分比和声音总线都跟着同一份音量偏好。无尽是否暂停、是否保存成功、是否已经结算，由对局服务记录。
- 🎛️ **点按钮先表达意图，规则随后决定结果。** 「点了中间」由 Part 告诉 HUD。HUD 知道当前是在暂停还是结算，再解释成「保存并退出」或「返回大厅」。
- 🔁 **复用控件和接线方式，数据归当前页面或服务。** 暂停和结算可以用同一组按钮。设置的布局跨页面共用，当前偏好从常驻服务读取。

## 🔊 Demo 一 · 把同一份设置卡挂到当前页面

1. 🏠 **打开。** 玩家点设置，`GameFlow.OpenAudioSettings` 挑选已经打开的宿主。首页挂在首页，选关挂在选关，第一章准备时挂到准备面板。用 `RevUIPart.Create<AudioSettingsPart>(host, callback)` 读原设置预制体并挂上。第一次从 AB（资源包）加载时，等回调拿到有效实例。
2. 📖 **传数据。** `OnPartOpen` 取得 `GameAudioSettings.Model`。先画一次当前音量与静音，再接收后续变化。RevModel 提交新值后，`RenderSettings` 更新变化的字段。
3. 🖱️ **点按钮。** 拖动滑杆调用 `SetVolume`，服务处理音量并提交。模型通知后，百分比和声音各自更新。点恢复默认也通过同一服务。
4. 🧹 **关闭回收。** 点关闭或走返回，都先收起设置卡，再调用 `ClosePart()`。关闭时解除监听、停滑杆动画并请求保存。宿主先离开时，`ReleaseOnHostClose` 让设置随宿主立即归还资源。

[设置流程](https://github.com/Yokino337088/RevGame/blob/9b770cd050d4b04c411d6997c6273ba1a166d638/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Flow/States/GameFlow.AudioSettings.cs#L22) · [设置 Part](https://github.com/Yokino337088/RevGame/blob/9b770cd050d4b04c411d6997c6273ba1a166d638/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Lobby/AudioSettingsPart.cs#L62)

## ⏸️ Demo 二 · 用无尽 HUD 里已有的控件显示暂停

1. 🧩 **装配与打开。** HUD 用 `RevUIPart.Attach<EndlessRunModalPart>(this, _modal)` 把既有弹层节点交给 Part。玩家点暂停时，HUD 请求服务暂停，再根据对局阶段让 Part 显示。
2. 📝 **传数据。** HUD 调 `Present(...)` 交来标题、左中右按钮的文字以及关闭和重抽按钮是否显示。Part 使用这些输入画当前内容。
3. 🎯 **点按钮。** Part 用 `NotifyHost()` 转发操作。HUD 的 `OnPartChanged` 在暂停时把点击交给继续、保存或结束流程。保存成功后返回，结束先让玩家确认。
4. ♻️ **关闭回收。** 继续后隐藏弹层并停动画，同一节点可用于后续结算。HUD 退场时关闭 Part，新一局重新按当前阶段显示。

[无尽 HUD](https://github.com/Yokino337088/RevGame/blob/9b770cd050d4b04c411d6997c6273ba1a166d638/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Endless/EndlessHudPanel.cs#L149) · [无尽弹层 Part](https://github.com/Yokino337088/RevGame/blob/9b770cd050d4b04c411d6997c6273ba1a166d638/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Endless/EndlessRunModalPart.cs#L65) · [暂停选择与保存](https://github.com/Yokino337088/RevGame/blob/9b770cd050d4b04c411d6997c6273ba1a166d638/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Endless/EndlessHudPanel.cs#L562)

## 🧪 怎么确认这次选型有效

Windows Unity Editor 的真实 AB 隔离验收基于 RevGame `9b770cd0` 和 Revolution `33d10f1`。下面记录的是实际行为。

| 验收操作 | 实际结果 |
| --- | --- |
| 在首页把音量改到 23%，进入选关再打开设置 | 选关里的设置显示 23%。返回只关设置，宿主页面保留 |
| 在第一章准备页打开设置，再退回大厅 | 旧设置实例随原宿主收尾 |
| 无尽暂停后继续，重复进入暂停，取消结束再确认 | 界面按当前对局阶段更新，暂停和结算复用了同一个中间按钮 |
| 无尽保存退出再重进 | 退场后旧弹层隐藏并回收，重进从新局面显示 |

🔎 **自己排查时按顺序看。** 确认 Part 挂在当前有效宿主下，首开已经拿到实例且画了初值。点按钮后查宿主有没有收到意图，再查业务是否接受。退场时检查监听、动画及仍在加载的资源怎样结束。这样能分别找到装配、显示、业务和回收的问题。

[RevUI 使用说明](https://yokino337088.github.io/Revolution/UI系统/UI系统使用说明.html#panel-part) · [RevUI 架构解析](https://yokino337088.github.io/Revolution/UI系统/UI系统架构解析.html#panel-part) · [界面和业务各管什么](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%8403-%E7%95%8C%E9%9D%A2%E5%92%8C%E4%B8%9A%E5%8A%A1%E5%90%84%E7%AE%A1%E4%BB%80%E4%B9%88) · [返回栏目](https://github.com/Yokino337088/RevGame/wiki/Panel%E5%92%8CPart%E7%9A%84%E6%A6%82%E5%BF%B5%E5%8C%BA%E5%88%86)
