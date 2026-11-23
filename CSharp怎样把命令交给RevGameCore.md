🎮 **C# 已拿到第 11 帧的黑白输入，C++ 怎么知道哪一段字节是帧号、哪一段是白方？** 桥接层把两种语言都能读懂的一包字节交给原生库，再按同一格式取回结果。按键不用认识 C++ 对象，内核也不用认识 Unity 场景中的角色对象。

[上一篇｜输入怎样封成连续的整帧](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7) · [第 4 篇，共 8 篇](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜RevGameCore 怎样算出同一个结果](https://github.com/Yokino337088/RevGame/wiki/RevGameCore%E6%80%8E%E6%A0%B7%E7%AE%97%E5%87%BA%E5%90%8C%E4%B8%80%E4%B8%AA%E7%BB%93%E6%9E%9C)

## 🌉 先看桥的两端是谁

- **C# 宿主**是组织这局的人。它管理连接、席位、准备、帧号、场景和显示。它用 `DuelCorePipe` 建一个独立原生实例，交付两席都齐备的一帧。
- **C++ 规则内核**负责从上一帧重复计算下一步。它维护角色位置、血量、招式、硬直和随机状态，返回读得懂的值。
- 📦 **C ABI（两种语言共同遵守的调用和字节约定）**是交界。这里用少量 `GameCore_*` 函数和定宽整数。实例经过一个不透明句柄（对调用者来说只是一把实例钥匙），外面无法用它直接读写任意角色字段。

C# 用 **P/Invoke（从托管代码调用原生函数）**声明这些入口，调用约定为 `Cdecl`。C++ 用 `extern "C"` 导出可约定的函数名。宿主数组由 C# 持有，C++ 只在函数调用中借用。输入入队时拷到原生自己的槽里，输出同步拷回托管缓冲，原生不会保留数组地址。 [原生导出声明](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/GameCoreExport.h#L14-L38) · [C# 声明与句柄](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L92-L139) · [原生按值入队](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L132-L152)

| 只需要这几个入口 | 调用完成说明什么 |
| --- | --- |
| `GameCore_Create` / `GameCore_Destroy` | 分配或销毁一局实例及两条队列。传空句柄的情况要按返回值处理 |
| `GameCore_Write` | 显式交开局配置，或提交一条完整输入帧。结果为接纳、背压或拒绝 |
| `GameCore_Read` | 有容量时驱动原生队列，取回最老的完整结果 |
| `GameCore_SaveCheckpoint` / `GameCore_RestoreCheckpoint` | 队列都排空时导出或恢复一个已执行帧的完整状态 |

✅ **同一局也可以有多把句柄。** LAN 黑方有权威实例和本端确认副本，预测给自己另开实例。它们用同一套规则，各自持有自己的状态和队列。每个句柄在自己的宿主线程有单一所有者。C# 用 `SafeHandle` 管理原生实例的释放，在退出或异常时统一销毁。换局或退出时释放当前实例，不能把旧句柄留给下一局复用。 [原生 Pipe 的私有状态](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L19-L53) · [SafeHandle 的收尾](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L98-L119) · [决斗清理](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L747-L786)

## 🧱 字节格式从最简单的一帧看

字段统一用 **小端（先写低位字节）32 位整数**。举例 11 存成 `0B 00 00 00`，每个空格隔开一个字节。负数保留 32 位二补码的位型。例如 `-1` 是 `FF FF FF FF`。这么做可以让不同机器按相同字节重组，不依赖 C# 字段内存布局、C++ 对齐或处理器的字节序。

继上一篇的例子，黑方右跳 = 34，白方左移加普攻 = 5。联机历史可以把它们合成 354。写给原生时，C# 按位拆出两份，再把它们放回五个 32 位字。这个例子用当前协议版本 9。

| 包内第几个整数 | 字节偏移 | 值 | 这一格的含义 |
| ---: | ---: | ---: | --- |
| 0 | 0 | 9 | 协议版本。两端读法变更时用它拒绝旧布局 |
| 1 | 4 | 2 | 操作号。2 表示完整逻辑帧 |
| 2 | 8 | 11 | 这是决斗中的第 11 帧。内核要求相对上次接纳连续 |
| 3 | 12 | 34 | 黑方右跳 |
| 4 | 16 | 5 | 白方左移加普攻 |

```text
09 00 00 00 | 02 00 00 00 | 0B 00 00 00 | 22 00 00 00 | 05 00 00 00
```

📌 这 20 字节是**C# 调 C++ 时的本机格式**。联网发送 `DuelRequest` 和历史回复还有自己的外层协议。角色输入的六位、历史元素和原生的两个 32 位整数，各是到了不同边界后的表示。开发态本机人机还有一个免伤标记，由权威写到历史元素的第 12 位，再映射到原生黑方字的第 6 位，联机确认副本会拒绝带这个测试标记的帧。

[C# 写五个字](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223) · [小端读写](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/WireWords.h#L7-L30) · [C++ 逐字段校验](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L152) · [联机拒绝本地测试帧](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L641-L654)

## ⚙ 开局包和输出包用同一套清晰的布局

### 开局先准备规则和种子

开局用操作号 1。当前的包由 **协议版本、操作号、72 个配置字、种子的低 32 位和高 32 位**组成，共 76 个 32 位字，也就是 304 字节。种子是让伪随机序列可复现的起点。RevGame 依次读取局标识**每个 UTF-16 代码单元的小端两字节**得到一个 64 位值，之后拆开传入。两个端用同局标识才能得到同样的种子。不要用随进程变化的字符串哈希替代。

C++ 读取这些字后验证长度与字段范围，按种子的低字和高字还原。 `DuelWorld.Start` 检查角色所用的数值、固定步长、技能窗口等，之后才把队列标成已开局。C# 开局成功后自己构造初始显示快照，给 Unity 一张帧 0 的图。**这个托管初始值里的 `Hash` 默认为 0。真正的内核输出要等处理一帧或读回恢复基线。** [C# 开局与种子](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L141-L189) · [原生开局解码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L96-L127) · [原生规则初始检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L22-L73) · [生成的 72 个配置字](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelProtocol.Generated.h#L8-L15)

🛠 数值通过 `Duel.v1.json`、策划表和 `GenerateDuelConfig.py` 接入。生成器写出 C# 和 C++ 各自需要的布局，宿主按角色选配置。改 50 毫秒、增加一个输入字段或重排配置字时，要核对生成器、原生解包、联机握手、检查点与录像识别。两个端分别手填，最容易留下「能开局但某招距离不一致」的问题。 [配置与指纹生成](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/GenerateDuelConfig.py#L39-L96) · [实际 C# 帧步长和角色配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L44)

### 怎么把 100 字节读回角色结果

每个帧输出是 25 个 32 位字，即 100 字节。C# 复用读缓冲，并按照固定下标做一份值副本 `DuelSnapshot`。

| 整数下标 | 内容 | 读它时要注意 |
| --- | --- | --- |
| 0、1 | 完成的帧号、结果 | C# 先检查帧号等于刚提交的号。结果码 0 进行中，1 黑胜，2 白胜，3 平 |
| 2～7 | 黑方位置 X、血量、能量、招式、招式年龄、朝向 | 用固定次序读。白方的位置不从这里开始 |
| 8～13 | 白方同样六项 | 顺序按固定黑白席位，角色可互换或相同 |
| 14、15 | 双方在这一帧分别打出的伤害点数 | 零表示未命中。这是可用于表现的当帧输出 |
| 16 | 世界指纹 | 对账用，同一帧才可比较 |
| 17、18 | 双方高度 | 绘制用，恢复还需要各自的垂直速度 |
| 19～24 | 双方下一帧招式许可、连击数与硬直 | 每类按黑白两个位置，供输入缓冲、预测和 UI 读取 |

**输出字段和恢复字段的范围不同。** 保留屏幕要用的一份值，开销小也好检查。想在第 11 帧的完整世界继续执行第 12 帧，应另存原生检查点。不要反过来用 `DuelSnapshot` 拼一个原生世界。 [C# 快照解码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L270-L297) · [C++ 快照构造](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L237-L295) · [检查点与回放](https://github.com/Yokino337088/RevGame/wiki/%E6%96%AD%E7%BA%BF%E6%80%8E%E6%A0%B7%E8%A1%A5%E5%B8%A7%EF%BC%8C%E5%BD%95%E5%83%8F%E6%80%8E%E6%A0%B7%E7%BB%AD%E8%B7%91)

## 📬 接纳、执行、发布，中间隔着什么

**FIFO 是先放进去的先被取走的队列。** 原生一个实例有输入和输出两个环，每个容量 128 条。两个环各有自己的读位置和条数。输入环就像待办，输出环是已经做完但还未领走的结果。宿主当前按帧立即写和读，C API 的两段仍各自有意义。

```mermaid
sequenceDiagram
    participant H as C# 宿主
    participant P as 原生桥
    participant W as 决斗规则世界
    H->>P: Write，送连续的完整帧
    P-->>H: 已校验接纳，推进接纳上界
    H->>P: Read，提交输出缓冲
    P->>W: 有输出空间，按顺序推进
    W-->>P: 帧后状态与本帧命中
    P-->>H: 返回最旧的完整结果
    H->>H: 核对帧号并更新快照
```

### 写入先把整包检查完

`GameCore_Write` 先查句柄、故障状态和版本。对普通帧再核对操作、长度、是否开过局、连续性和黑白两席的位布局。所有字段通过，且输入环还有空位，才复制整帧并推进 `LastSealed`（已经接纳的最后连续帧号）。**写入返回 1 只表示帧接纳成功。** 此时原生世界可能仍在上一步。

`GameCore_Read` 先确保宿主给了至少 100 字节的目标缓冲，再调用 `Drain`。只要输入环还有材料且输出环有空位，就按序把一个个整帧交给 `DuelWorld.Advance`。每步的结果先进输出环；一次 `Read` 交回最早一个。输出环满了会先停在下一帧前。这叫**背压（下游接不住时，让上游放慢）**。留住等待的输入和还没领取的结果，保证需要的判定和命中不会因队列忙而丢掉。

📌 C# 的 `Append` 把写、读与帧号核对做成一个同步入口。以第 11 帧为例，写后可认为 `LastSealed = 11`，读后确认输出第 11 帧，再用它替换 `Snapshot`。接着权威才加历史，客户端才加显示快照。如果写成功后发现执行失败、长度错或帧号不合，C# 的 `Append` 报错。此时不要凭着 Write 曾成功就发布历史，也不能当作原帧肯定没执行而盲重试。 [写入时推进接纳上界](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L152) · [读取与 Drain](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L64-L81) · [输出读取](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L155-L176) · [宿主成功之后才发布](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L363)

| 复现条件 | 底层会观察到什么 | 宿主怎样处理 |
| --- | --- | --- |
| 正常交第 11 帧 | `Write = 1`，`Read = 100`，结果帧号等于 11 | 解码并更新这局的已确认结果 |
| 在第 10 帧后直接交第 12 帧 | `Write = -1`，接纳上界没进 | 从正确连续帧补齐，不能拿屏幕坐标补一个假帧 |
| 底层批写把输入环占满 | `Write = 0`，本包未入队 | 对直接使用 C API 的宿主，可先读出积压再原样重试那个帧。项目常规 `Append` 遇异常报告失败 |
| 提供不足 100 字节的输出缓冲 | `Read = -1`，原生先拒绝，队列内容保留 | 改用足量缓冲后读，避免重复提交已经在队列的帧 |
| 没有已执行和可执行的结果 | `Read = 0` | 等待新帧。不能拿上次缓冲里的旧数据冒充输出 |
| 内核拒绝已经入队的帧 | 实例标记故障，后续读写失败 | 停止使用这个实例，按当前局的错误路径收尾 |

## 🧩 放大的对战桥如何用同一原则

较大的对战工程可能有独立模拟线程、多种消息和不同传输方式。宿主先将同帧命令全部写进桥，然后更新连续可执行上界。读回的字节按消息头和长度拆开，逐条交给显示消费者。预算用完时留住已读偏移，下一轮从干净边界继续。这里能借鉴的是**版本化消息、一个实例一个所有者、先交齐再放行、按实际完成才发布**。

RevGame 只有两个决斗者和固定形状的消息，宿主主动在读操作中完成步进，输出也是同样大小的快照。这个同步走法让「接纳」「执行」「展示」可以在单元测试里逐项观察。如果以后增加独立线程，应补明所有权交接和队列同步方式。FIFO 的先后顺序本身并不保护两条线程同时修改计数器。

## 🧪 下断点和跑检查

1. **先核对加载的是哪个库。** Windows Editor 或桌面使用相应的动态库。Android 使用对应 ABI（处理器与调用约定）的 `.so`。WebGL Player 走静态链接并用 `__Internal`，Editor 切到网页目标也仍使用桌面库。入口无法加载时先查制品与导出，再查命令位。
2. 🔎 **在第 11 帧停住看两边字节。** C# 的 `_frame` 与 C++ 的 `ReadWord` 应解释出同样的版本、操作、帧号和两席。白方突然向相反方向时，先把第三、第四个数据字分别按字节读一遍。
3. **在 `Write` 后、`Read` 后各记一次。** 记录已接纳上界、输出帧号和宿主快照帧号。模拟长缓冲和短缓冲可观察失败前后这三个水位。若写成功后再读失败，保留首个错误和原生状态信息。
4. ✅ **用仓库的双实例验证。** 原生 `PipeChecks` 已覆盖跳号拒绝、环满、短读、128 帧逐帧相同与继续接收第 129 帧。托管测试还会调用真实库，核对预测、恢复和读出的快照。桌面上通过给出桌面 ABI 的证据，手机和浏览器用各自制品再验调用。

[平台入口选择](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L71-L79) · [原生边界用例](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L461-L511) · [原生构建办法](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/README.md#L14-L21) · [WebGL 原生插件与 P/Invoke](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke)

[上一篇｜输入怎样封成连续的整帧](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7) · [回《帧同步》](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜RevGameCore 怎样算出同一个结果](https://github.com/Yokino337088/RevGame/wiki/RevGameCore%E6%80%8E%E6%A0%B7%E7%AE%97%E5%87%BA%E5%90%8C%E4%B8%80%E4%B8%AA%E7%BB%93%E6%9E%9C)
