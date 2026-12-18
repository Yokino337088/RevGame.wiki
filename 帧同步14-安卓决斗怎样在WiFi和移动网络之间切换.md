> ⚡ 从 `329514c5` 起，满足条件的在线换网可以保留就绪位和输入序号。下文重新就绪流程仍适用于普通恢复。参见[第 15 篇](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A515-%E6%8C%89%E9%94%AE%E6%80%8E%E6%A0%B7%E6%8F%90%E5%89%8D%E5%8F%91%E9%80%81%E5%92%8C%E6%8D%A2%E7%BD%91%E6%97%B6%E6%80%8E%E6%A0%B7%E7%BB%A7%E7%BB%AD%E5%B0%81%E5%B8%A7)。

📱 **手机还亮着 WiFi 图标，决斗里的角色却停住了。** 这时再开一条连接，两个连接可能一起堵在同一个无线接入点上。安卓服务器决斗现在可以向系统申请另一种网络，先从那里读一次原房间的历史，再决定是否把本席的操作交给新连接。

[返回帧同步目录](https://github.com/Yokino337088/RevGame/wiki/帧同步) · [上一篇｜弱网时怎样切换读链并只补缺段](https://github.com/Yokino337088/RevGame/wiki/帧同步13-弱网时怎样切换读链并只补缺段)

## 🧭 先看手机能不能走另一条路

这里的网卡指系统交给应用的网络通道。WiFi 通过无线接入点联网，移动网络使用运营商提供的数据连接。玩家需要打开移动数据并允许游戏联网。**探测和切换后继续对战都会使用流量**，系统拒绝提供蜂窝网络时，游戏不能替玩家打开开关。

📋 先看下面的适用范围。安卓版本决定能读到哪些网络能力，运营商、设备厂商和系统策略也会影响请求结果。即使两张网都能浏览网页，游戏网关使用的 UDP 端口仍可能只在其中一张网上可达。

| 环境 | 当前处理 |
| --- | --- |
| Android 9 及以上 | 允许选择通过系统验证的 WiFi，或符合条件的非漫游蜂窝网络 |
| Android 6 至 8.1 | 可查询默认网络、选择 WiFi，未开放主动选择蜂窝路径 |
| Android 6 以下 | 保留原有会话处理 |
| 默认网络为 VPN | 停止直接选取底层网络，关闭已持有的绑定路径，必要时重新连接 |
| 局域网、本地人机、录像 | 不申请跨网卡接管 |

🔐 [平台代码](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/DuelAndroidRoute.java#L35-L122)检查互联网验证、网络类型、默认 VPN 和流量节省状态。蜂窝路径要求系统明确报告非漫游，开启受限的后台流量节省时也不主动选用。这里的检查决定应用是否申请和采用候选网络，不能替代运营商计费提醒。系统网络在整个对局中都可能变化。

## ⏱️ 什么时候考虑离开 WiFi

[客户端轮询](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/FantasyGoTransport.cs#L341-L414)只在服务器决斗双方就绪、尚未结束且当前连接仍可用时参与决策。它约每 250 毫秒检查一次。上一章的连续进度统计报告阻塞，或者主链距上次成功回复已达到 200 毫秒，都会把本次观察标成异常。连续异常维持至少 350 毫秒后才尝试申请另一种网络。短暂的乱序仍由接收窗口负责。

🧮 举一个按轮询间隔计算的例子。假定主链最后一次回复在零毫秒，之后完全没有回复，观察恰好落在 250、500、750 毫秒。第一次观察开始累计异常时间，第二次只过去了 250 毫秒，到第三次才满足持续条件。**350 毫秒是持续异常门槛，不能把它当作从丢包到切换完成的总时间。** 系统分配网络、解析地址、建立连接和恢复身份还会各自用时。

📶 如果旧网络已经消失或失去验证，程序可以直接尝试当前可用的默认网络。移动网络仍能正常对战时，若系统重新把 WiFi 选为默认网络，要连续观察到它稳定五秒才主动回切。切换后有 2.5 秒冷却，取消候选后有三秒冷却。候选等待超过六秒会被撤销。通过这些限制，用户在路由器覆盖边缘来回走动时，不必每次图标变化都重新登录。

## 🔌 怎样让新连接真的走指定网卡

安卓提供的 [ConnectivityManager.requestNetwork](https://developer.android.com/reference/android/net/ConnectivityManager) 用来请求符合指定条件的网络。项目在清单里声明查询和请求网络所需的权限，仍由操作系统决定能否满足请求。网络回调到达后，在该网络上解析游戏服务器地址，创建 UDP 套接字，再通过 [Network.bindSocket](https://developer.android.com/reference/android/net/Network) 绑定该套接字。**先绑定再连接**，只改变这条通信路径，其他模块继续遵循系统网络设置。

```mermaid
flowchart TD
    A["独立的 KCP 会话"] --> B["手机本机环回端口"]
    B --> C["双向转发原始 UDP 数据报"]
    C --> D["绑定到指定 Network 的外侧套接字"]
    D --> E["当前对局网关"]
    E --> D
    D --> C
    C --> B
    B --> A
```

🧰 项目当前的 KCP 客户端在内部创建和连接套接字。为了保留既有可靠传输规则，[安卓转发代码](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/DuelAndroidRoute.java#L165-L282)在手机本机提供一个环回端口。环回地址只能从本机访问，外侧套接字只连接原来指定的游戏网关。转发层不拆解操作，也不修改帧号。两个方向各自复用接收缓冲，读完短确认包要重置容量，避免下一份长数据被截断。

⚠️ 这条路径多了本机转发和收发线程，可能增加耗电与调度开销。备用网可达也不能保证它比原网络快。当前决策看连续停滞和网关可达性，没有同时测量两条路线的长期延迟分布。做设备优化时，还要一起记录蜂窝流量、机身温度与恢复期间的帧耗时。

## 🪪 先读旧房间，再拿回操作权

假设黑方已经执行到第 120 帧，WiFi 开始断续。新连接先用本房间的只读票据，从第 120 帧之后请求最多一帧。候选需要收到成功回复并核对决斗编号。服务器还没封出第 121 帧时，空历史也可以证明网关成功处理了请求。**这次回复只验证路径，不会直接送入战斗内核，也不给候选连接代替玩家出招的权力。**

🔄 [候选验证与交接](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Fantasy/FantasyGoTransport.cs#L375-L486)会在主线程等待当前请求空闲，再撤销旧回调的权限。新会话使用先前取得的身份恢复令牌重新握手，不允许悄悄创建新玩家。服务端解除旧会话对该席位的绑定，客户端检查返回的房间和决斗编号。只有原房间匹配，换网成功次数才增加。网络地址变了，原来的棋谱、局号和已执行历史仍然保留。

🎮 [重新就绪入口](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L490-L548)在交接时清掉本端就绪标记、尚未封口的点按和旧预测，避免玩家换网之后突然补出上一秒按下的跳跃。握手期间暂停提交新输入。恢复后重新发送就绪，按已有接收游标续取权威历史，实际执行仍然只接受连续整帧。换网会经历一段等待，不能保证每次切换都没有可见停顿。

🧹 候选验证失败时，释放候选场景并撤销系统网络请求，原连接仍然能用就继续对战。身份交接已经开始以后，旧席位可能已经被撤销，此时失败要走正常重连。若主链在备用路径准备好以前就彻底断开，也可能直接进入重连流程。离开房间时，关闭套接字以唤醒正在等待接收的线程，再注销回调，下一局重新统计。

## 🧪 复核一次完整的来回切换

开发环境进入安卓服务器决斗，在 GM 面板执行 **围棋对战/决斗帧同步状态**，无需参数。自动化使用 `pvp.duel-sync-state` 和空对象 `{}`。记录 `routeKind`、`routeChanges`、`received` 和 `executed`。网络类型为 1 表示 WiFi，0 表示蜂窝，负一表示未知或不可用。最初的类型来自首次观察到的默认网络，接管后查询实际持有的网络。

1. 📍 在稳定 WiFi 上记下房间、席位、执行帧和切换次数。保持移动数据允许使用，并确认两条网络都能访问同一个网关。
2. 📉 在受控环境中让 WiFi 上的游戏流量持续受阻，观察是否转为蜂窝、换网计数是否增加。只看到读链在线，不能证明身份已经换到另一张网。
3. 🔁 恢复 WiFi 并等系统将其重新设为默认网络。核对回切后仍是原房原席，执行进度继续前移，对端同帧指纹一致。
4. 🧯 再检查移动数据关闭、候选网关不可达、握手中退出等情况。旧回调不能让新局收到上一局输入，退出后应释放候选网络。

📌 **验证范围**　[本次实现](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/Android/AndroidManifest.xml)已通过 Unity 编辑态编译、Android 35 平台 Java 源码编译、联机探针工程构建和项目规范检查。[联机探针](https://github.com/Yokino337088/RevGame/blob/6c50b5284d1d27ab4a501361abaf87341092c93c/RevGame_Server/RevGame.Server/Tools/GoRelayProbe/KcpLoadProbe.cs#L778-L807)加入了同一候选连接先读历史、再恢复身份的步骤。本次没有运行对局、生成安装包或在手机上切网。上面的步骤是复核方法，实际耗时和设备兼容性仍需实测。
