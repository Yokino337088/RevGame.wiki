🤝 A 已经在列表看到 B。A 点了 B 的设备行，B 的屏幕弹出邀请卡。B 点「接受」，页面又等了一小会儿。**接受邀请告诉 A「我愿意来」，握手成功才说明 B 已经到了正确的门口。** 要是一点接受就把棋盘当成已联网，那第一枚棋子很可能下给了加载动画。

## 🚪 邀请为什么先开端口，再发消息

A 点设备行，`Invite` 检查主动搜索是否已开启、有没有正在处理的会话、对方记录是否过期或忙碌。通过以后，先调用 `OpenDriver(true, null, 0, …)`。UTP（Unity Transport，Unity 的底层网络组件）绑定 IPv4 临时端口，房主在这里监听。A 把对方当前地址复制一份存进会话，生成随机邀请票据，并在轮询里定时发送定向 `invite`。**请帖里写的是已经打开的对局端口。** 朋友点得再快，房主也已经在接了。 [邀请入口](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.cs#L206-L242) · [轮询重发与超时](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.cs#L323-L356)

🏷️ 请帖从控制端口寄出，包含双方 ID、票据、实际使用的 UTP 对局端口。B 收到时把 ID、来源地址与控制端口对上近期记录，锁定这条路线。B 的游戏展示邀请卡，经明确接受再连接 A 给出的对局端口。发现列表此后可以更新，当前邀请仍拿着自己的地址副本。对方后台换了网卡或原地址消失时，应让这条邀请失败并重试，别把玩家刚点过的「接受」悄悄搬到另一条未核对的路线。 [控制消息校验](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Discovery.cs#L209-L250) · [来访邀请保存](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Discovery.cs#L324-L358)

⏳ 控制消息还用原始 UDP。邀请可以按节奏重发，B 见到同一票据的重发，就沿用原来的处理。已拒绝的票据在短期内会继续收到拒绝，已经接受的票据再来时可以回接受，新邀请撞上占用的会话则得到忙碌。邀请限时 20 秒，转入连接后的限时为 8 秒，数值来自规则表。**重发解决偶尔漏件，票据让同一件事重发时仍只算一件。** 这是让网络动作可以安全重试的基础。 [来访邀请与重发](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Discovery.cs#L324-L358) · [规则表](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/PvpRule.txt#L14-L18)

## 🔑 连上 UTP 之后还要核对谁来了

A 接收候选连接时核对来源 IP，并限制一条活动连接。B 在 UTP 收到连接事件后，沿可靠通道发 `auth`。传输信封有版本、发件 ID、目标 ID 和当前票据。A 核对通过，把 `welcome` 放进队列，再进入自己的已连接状态。B 收到并核对 `welcome` 后也进入已连接状态。**UTP 连接建立、邀请认证通过、棋局规则通过，是三个先后发生的关口。** 同网票据是会话关联凭据，源码使用默认 UDP 驱动，这套握手本身没有提供账户身份认证或加密通道。 [候选与连接事件](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Driver.cs#L93-L152) · [信封和票据核对](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Driver.cs#L172-L245)

### 🧩 最核心的几行

以下是 `HandleWire` 已验过 ID 和票据后的实际分支。握手用两种包名约定方向，客人先发 `auth`，邀请方回 `welcome`。 [LanPeerTransport.Driver.cs 第 206–228 行](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Driver.cs#L206-L228)

```csharp
if (packet.kind == "auth" && IsHost && !IsConnected)      // 监听方只在握手阶段处理客人的 auth。
{
    QueueWire("welcome", string.Empty);                   // 把回信排在随后可能产生的业务消息前面。
    CompleteConnection();                                 // 标记本端传输就绪，并通知围棋服务。
}
else if (packet.kind == "welcome" && !IsHost && !IsConnected) // 客端要等监听方的回信。
{
    CompleteConnection();                                 // 此时客端才通知围棋服务走下一层握手。
}
```

```mermaid
sequenceDiagram
    participant A as A 邀请方
    participant B as B 接受方
    Note over A: Bind 临时 UTP 端口并 Listen
    A->>B: invite，包含端口和票据
    Note over B: 保存本次路线，玩家点击接受
    B->>A: UTP Connect，另向控制口发 accept
    B->>A: auth
    Note over A: 核对 ID、目标、票据与版本
    A-->>B: 可靠通道先发 welcome
    Note over B: 校验 welcome 后传输就绪
```

## 📦 UDP 上面怎样做到有序可靠

🧱 房主与客人用同一条管线，先用 `FragmentationPipelineStage` 把较大的消息拆成片，再让 `ReliableSequencedPipelineStage` 做确认、重发与顺序控制。丢失的片要等重发，后续消息有可能在连接里排队。**可靠的意思是尽力按顺序交付到对端传输层，业务收到棋步后仍得验座位、序号和棋规。** 两项工作像两张不同的收据，一张写快递已送达，另一张写裁判已认这一手。 [UTP 管线与监听、连接](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Driver.cs#L30-L78) · [Unity Transport 2.0.2](https://docs.unity.cn/Packages/com.unity.transport%402.0/index.html)

🚦 发送先把业务文本装入信封，底层每轮轮询取队首尝试送出，确认提交后才出队。当前源代码限制业务正文 8,192 字节、外层报文 16,384 字节、队列 32 条。两层大小都要考虑 UTF-8 和 JSON 信封。队列拥塞时保留队首，下轮再试。其他发送错误走断线处理。**字符数和字节数是两回事，队列返回成功和对方业务处理完又是两回事。** 排查卡住的发送时，先分清消息进了队列、UTP 接手、对端消费这三个阶段。 [传输上限与入队](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.cs#L23-L39) · [FlushOutbox](https://github.com/Yokino337088/RevGame/blob/23f156b85e0f981bf74845bbda1163282c5adc01/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/Networking/Lan/LanPeerTransport.Driver.cs#L261-L298)

🛎️ 「A 发起了邀请」里其实同时发生两件事，**A 为对局打开对局端口，还要从控制端口告诉 B 这个端口。** 当操作系统或防火墙只允许广播和控制端口时，页面仍有可能收到邀请，甚至显示「已接受」，真正的对局入口却到不了。按阶段给提示，玩家才能知道要换一个允许互访的网络，开发者才能判断该查哪个套接字。

🧪 可以用一张纸做拒绝再接受的推演。第一次拒绝后旧票据重来，B 应继续拒绝。第二次 A 邀请生成新票，B 接受并按新票据连接。把两次票据画在不同的行，就能看出为什么旧的 `accept` 也不能误开一局新棋。最后把业务 `hello` 单独写在 `welcome` 后面，下一篇才轮到棋规登场。

[上一篇：两台设备怎样找到彼此](https://github.com/Yokino337088/RevGame/wiki/%E5%B1%80%E5%9F%9F%E7%BD%9101-%E4%B8%A4%E5%8F%B0%E8%AE%BE%E5%A4%87%E6%80%8E%E6%A0%B7%E6%89%BE%E5%88%B0%E5%BD%BC%E6%AD%A4) · [回到栏目](https://github.com/Yokino337088/RevGame/wiki/%E5%B1%80%E5%9F%9F%E7%BD%91%E8%81%94%E6%9C%BA) · [下一篇：一手棋怎样同步到两块屏幕](https://github.com/Yokino337088/RevGame/wiki/%E5%B1%80%E5%9F%9F%E7%BD%9103-%E4%B8%80%E6%89%8B%E6%A3%8B%E6%80%8E%E6%A0%B7%E5%90%8C%E6%AD%A5%E5%88%B0%E4%B8%A4%E5%9D%97%E5%B1%8F%E5%B9%95)
