🔌 当一条整帧准备好，C# 要把它交给 C++。**RevGame 的做法是先按约定写出一小包字节，再收回同一个帧号的结果。** 可以把它想成寄两张格式统一的表，寄出去的是黑白两席本步输入，寄回来的是结算后的状态。

## 拿什么跨过语言边界

`DuelCorePipe` 是 C# 这一侧的桥。它通过 P/Invoke（C# 用约定好的函数名调用原生库）访问 C ABI（两种语言都遵守的函数签名、参数内存与返回值约定）。每开一个实例，C++ 创建一份独立的 `Pipe`（世界状态和输入、输出队列）。C# 用 `SafeHandle`（负责管理原生指针的托管句柄）接管并释放。权威、客户端确认副本、预测沙盒与录像都可以分别开实例。 [C ABI 声明](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/GameCoreExport.h#L17) · [句柄创建与释放](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L99) · [微软原生互操作指南](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/best-practices)

| 原生入口 | 做什么 |
| --- | --- |
| `GameCore_Create` / `GameCore_Destroy` | 开一个世界及其队列，结束后释放 |
| `GameCore_Write` / `GameCore_Read` | 验整包并入队，再返回已执行的最早一份结果 |
| `GameCore_SaveCheckpoint` / `GameCore_RestoreCheckpoint` | 两边队列排空后存完整的已执行状态，或回到同局帧边界 |

**六个入口管生命周期、收发和存取。** C# 数组的内存只在调用期间借给原生，原生入队时拷贝字段。同一实例由一个宿主线程持有，约定中也明确了 Cdecl（函数如何传参及收尾的一种调用方式）。Windows、Android 和服务器走各自平台的动态库，真实 WebGL（浏览器版）通过 `__Internal` 链接同源的静态库。Unity 编辑器仍按桌面库加载。 [按平台选库、复用整帧缓存](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L71) · [每局独立的队列与世界](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L27)

## 📦 传过去的字节长什么样

这里的“字”是一个固定 32 位整数，占四字节。**小端（低位字节先摆）把同一个整数拆成固定顺序的字节。** 两边逐项读写，协议更换时按版本和长度核对。

| 消息 | RevGame 当前格式 |
| --- | --- |
| 开局输入 | 协议版本 **9**、操作 **1**、**72 个配置字**、64 位种子的低字与高字，共 **304 字节** |
| 一条整帧 | 协议版本 **9**、操作 **2**、逻辑帧号、黑方意图、白方意图，共 **20 字节** |
| 一条输出 | **25 个字、100 字节**。帧号、胜负、黑白位置与战斗状态、双方命中、世界指纹、离地高度与连招资格等 |

例如新局当前在 0 帧，第一条空操作的五个字可写成 `[9, 2, 1, 0, 0]`。第一项说明格式，第二项说明动作类型，之后三项给内核完整的结算材料。实际本地验收还使用一个测试免伤位，联机消费入口会拒绝该类测试帧。 [生成的协议常量与配置字数](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelProtocol.Generated.h#L9) · [开局消息编码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L142) · [单帧输入与同号快照](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L204)

## 写入成功、执行完成、读到结果是三个时刻

1. 原生的输入与输出各是 128 槽的 FIFO（先排进来的先处理）。`Write` 先验协议、两席输入和 `LastSealed + 1`。完整通过才进输入队列并抬高 `LastSealed`（最后接纳的连续帧）。
2. 🕒 `Read` 进入 `Drain`（按队列顺序处理待执行帧）。输出队列有位置才调用 `DuelWorld::Advance`，把生成的状态排进输出队列。宿主供够大的空间才领走最早结果。
3. 常见 `Append` 路径一写就读。**只有成功读到 100 字节且帧号一致，C# 才替换当前快照。** 桥不匹配时会抛错，当前宿主以失败处理该链路。

🧯 **队列满是“先等一会儿”的回执。** 原生写入返回 1 表示接纳、0 表示背压（队列暂时没有空间）、-1 表示非法或故障。收到 0 的调用方可以在消费队列后重试原帧，连续上界还在原处。短读取缓冲也会给出失败回执，结果还在队列。当前游戏的 `Append` 实际期望一写一读正常成功，遇到异常会终止该路推进。 [Drain 如何执行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L73) · [写入、背压和读取](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L132) · [现有宿主对异常的处理](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L204)

在这种分工里，宿主负责完整输入与可执行上界，内核负责实际计算。RevGame 把上界记在 `LastSealed`，用宿主的配对读写驱动 `Drain`。定位跨端问题时，先核对两端的原始字节、版本和帧号，再进入 C++ 的单步逻辑。

[回《帧同步》](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [上一篇｜输入怎样封成连续的整帧](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7) · [下一篇｜RevGameCore 怎样算出同一个结果](https://github.com/Yokino337088/RevGame/wiki/RevGameCore%E6%80%8E%E6%A0%B7%E7%AE%97%E5%87%BA%E5%90%8C%E4%B8%80%E4%B8%AA%E7%BB%93%E6%9E%9C)
