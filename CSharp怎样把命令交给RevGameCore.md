🎮 **第 111 帧，黑方右跳，白方无输入。C# 手里是整帧值 `34`，读回时却已经有黑方离地 `540`。** 这一章沿着同一帧拆开看。C# 先写 20 字节，C++ 把命令收进队列。读取驱动计算并取回 100 字节，C# 核对帧号再更新快照。收件回执先到，起跳结果还得另领。 [上一章的第 111 帧复跑](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7#%E6%99%9A%E5%88%B0%E7%9A%84%E8%B7%B3%E8%B7%83%E6%80%8E%E6%A0%B7%E8%BF%9B%E5%85%A5%E7%AC%AC-111-%E5%B8%A7)

[上一篇｜输入怎样封成连续的整帧](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7) · [第 4 篇，共 8 篇](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜RevGameCore 怎样算出同一个结果](https://github.com/Yokino337088/RevGame/wiki/RevGameCore%E6%80%8E%E6%A0%B7%E7%AE%97%E5%87%BA%E5%90%8C%E4%B8%80%E4%B8%AA%E7%BB%93%E6%9E%9C)


🔍 **本页容易漏掉的边界。** 跨 C# 与 C++ 前核对协议、整数单位和字节布局。回执同时读成功状态与输出时刻。

## 🌉 先看桥的两端是谁

- **C# 宿主**是组织这局的人。它管理连接、席位、准备、帧号、场景和显示。它用 `DuelCorePipe` 建一个独立原生实例，交付两席都齐备的一帧。
- **C++ 规则内核**负责从上一帧重复计算下一步。它维护角色位置、血量、招式、硬直和随机状态，返回读得懂的值。
- 📦 **C ABI（两种语言共同遵守的函数入口、参数类型和调用约定）**是交界。这里用少量 `GameCore_*` 函数和定宽整数。C# 用一个不透明句柄（只用来指定原生实例的值）找到这一局，输入和输出的字节布局则由桥接代码约定。

C# 用 **P/Invoke（从 C# 等托管代码调用原生函数）**接到这两个入口。在 Windows 复跑里，`DllImport` 指向 `RevGameCore` 动态库。C# 声明用 `Cdecl` 对上 C 导出函数的调用约定，即参数与返回值该怎么交接。C++ 用 `extern "C"` 声明这些名字。20 字节、100 字节各是什么布局，由项目读写函数明确规定。 [P/Invoke 说明](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/pinvoke) · [原生导出声明](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/GameCoreExport.h#L14-L38) · [项目中的 P/Invoke 声明](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L114-L131)

| C# 调用时传什么 | C++ 这边用它做什么 |
| --- | --- |
| `_handle`，由 `SafeHandle` 管寿命 | 选择对应的原生 `Pipe` 实例。权威和确认副本各有自己的句柄 |
| `_frame` 写缓冲或带 `[Out]` 的 `_output` 读缓冲 | 写入时借字节读出字段，入队时拷进原生槽。读出时把结果写到宿主提供的空间 |
| `_frame.Length` 或 `_output.Length` | 给原生明确的字节长度或容量。C++ 拿到的是字节地址，需要用这个整数检查边界 |

📌 两个字节数组都由 C# 持有。函数返回后宿主可以复用输入数组，原生队列保存的是刚才解析出的帧号和两席输入。读接口返回的是实际写了多少字节。**C++ 交回的是字节，C# 自己解码成 `DuelSnapshot`（这一步结算后的值副本）。** [缓冲与句柄](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L92-L125) · [原生按值入队](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L152) · [写回实际字节](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L155-L176) · [数组的输入输出方向](https://learn.microsoft.com/en-us/dotnet/standard/native-interop/marshalling-different-types-of-arrays)

| 只需要这几个入口 | 调用完成说明什么 |
| --- | --- |
| `GameCore_Create` / `GameCore_Destroy` | 分配或销毁一局实例及两条队列。传空句柄的情况要按返回值处理 |
| `GameCore_Write` | 显式交开局配置，或提交一条完整输入帧。结果为接纳、背压或拒绝 |
| `GameCore_Read` | 有容量时驱动原生队列，取回最老的完整结果 |
| `GameCore_SaveCheckpoint` / `GameCore_RestoreCheckpoint` | 队列都排空时导出或恢复一个已执行帧的完整状态 |

✅ **同一局也可以有多把句柄。** LAN 黑方有权威实例和本端确认副本，预测给自己另开实例。它们用同一套规则，各自持有自己的状态和队列。每个句柄在自己的宿主线程有单一所有者。C# 用 `SafeHandle` 管理原生实例的释放，在退出或异常时统一销毁。换局或退出时释放当前实例，不能把旧句柄留给下一局复用。 [原生 Pipe 的私有状态](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L19-L53) · [SafeHandle 的收尾](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L98-L119) · [决斗清理](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L747-L786)


🧩 **项目中的 P/Invoke 声明。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
// 保存本步得到的 CallingConvention，下面的计算或调用以它为输入。
[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
// 原生同步写入托管缓冲并返回实际字节数，缓冲所有权仍在 C#。
// 通过 GameCore_Read 执行这一层的动作；顺着实参查输入来自哪里。
private static extern int GameCore_Read(Handle handle, [Out] byte[] buffer, int size);
// 保存本步得到的 CallingConvention，下面的计算或调用以它为输入。
[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
// 空缓冲查询所需字节数，实际保存要求两侧 FIFO 都已消费完。
// 得到或使用带有正确版本与帧号的状态恢复点。
private static extern int GameCore_SaveCheckpoint(Handle handle, [Out] byte[]? buffer, int capacity);
// 保存本步得到的 CallingConvention，下面的计算或调用以它为输入。
[DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
// 校验同局检查点后一次提交，并写回恢复帧的显示基线。
// 得到或使用带有正确版本与帧号的状态恢复点。
private static extern int GameCore_RestoreCheckpoint(Handle handle, byte[] buffer, int size, [Out] byte[] snapshot, int capacity);
```

[原始源码 · DuelCorePipe.cs 第 123–131 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L123-L131)

## 🧱 字节格式从最简单的一帧看

字段统一用 **小端（先写低位字节）32 位整数**，每个整数占 4 字节。比如 111 的十六进制是 `6F`，进包就写成 `6F 00 00 00`。每两个十六进制字符是一字节。C# 的 `Write` 从低位开始拆，C++ 的 `ReadWord` 按相同次序拼回来。

权威封第 111 帧时，黑方输入是右移 2 加跳跃位 32，得到 **34**。白方是 **0**。权威把黑方放低六位，白方放高六位，所以历史里的整数仍是 34。C# 从 `packed & 63` 取出黑方 34，再用 `(packed >> 6) & 63` 取出白方 0。之后才填版本号、操作号、逻辑帧号和两席输入，一共 **5 × 4 = 20 字节**。复跑从 `Append` 实际使用的写缓冲读到了下面这组字节。 [权威的两席打包](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L363) · [托管桥拆两席并填包](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223)

| 整数下标 | 字节偏移 | 十进制值 | 实际四字节 | 是什么 |
| ---: | ---: | ---: | --- | --- |
| 0 | 0 | 9 | `09 00 00 00` | 协议版本 |
| 1 | 4 | 2 | `02 00 00 00` | 操作号 2，表示整帧输入 |
| 2 | 8 | 111 | `6F 00 00 00` | 本次逻辑帧号 |
| 3 | 12 | 34 | `22 00 00 00` | 黑方右跳 |
| 4 | 16 | 0 | `00 00 00 00` | 白方无输入，四个字节照样要给齐 |

```text
09 00 00 00 | 02 00 00 00 | 6F 00 00 00 | 22 00 00 00 | 00 00 00 00
```

📌 这 20 字节是**C# 调 C++ 时的本机格式**。联网发送 `DuelRequest` 和历史回复还有自己的外层协议。角色输入的六位、历史元素和原生的两个 32 位整数，各是到了不同边界后的表示。开发态本机人机还有一个免伤标记，由权威写到历史元素的第 12 位，再映射到原生黑方字的第 6 位，联机确认副本会拒绝带这个测试标记的帧。

[C# 写五个字](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223) · [小端读写](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/WireWords.h#L7-L30) · [C++ 逐字段校验](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L152) · [联机拒绝本地测试帧](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L641-L654)


🧩 **C# 写五个字。** 对同一目标核对是否命中、生命差值和该次回执。

```csharp
    // 通过 Write 执行这一层的动作；顺着实参查输入来自哪里。
    Write(_frame, 3, (packed & InputMask) | ((packed & NoDamageFrame) >> InputBits));
    // 通过 Write 执行这一层的动作；顺着实参查输入来自哪里。
    Write(_frame, 4, (packed >> InputBits) & InputMask);
    // 一次送一整帧并及时消费结果，输入和输出 FIFO 都有固定容量。
    // 按实际逻辑帧判定能否继续，保持顺序和范围。
    if (GameCore_Write(_handle, _frame, _frame.Length) != 1 ||
        // 通过 GameCore_Read 执行这一层的动作；顺着实参查输入来自哪里。
        GameCore_Read(_handle, _output, _output.Length) != _output.Length || Read(0) != frame)
    {
        // 报告本次具体错误，这条路径不继续走。
        throw new InvalidOperationException("原生 FIFO 拒绝封帧或输出序号分歧。");
    }
    // 通过 ReadSnapshot 执行这一层的动作；顺着实参查输入来自哪里。
    ReadSnapshot();
}
```

[原始源码 · DuelCorePipe.cs 第 214–223 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L214-L223)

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


🧩 **C++ 逐字段校验。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return 0;
}
// 只有全包校验通过，才能把该帧放入 FIFO 并提升连续上界。
// 保存本步得到的 Capacity]，下面的计算或调用以它为输入。
pipe->Input[(pipe->ReadInput + pipe->InputCount) % Capacity] =
    // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
    InputPacket{static_cast<int32_t>(frame), static_cast<int32_t>(first), static_cast<int32_t>(second)};
// 更新维护的索引或计数，下一次从新的位置读取。
++pipe->InputCount;
// 把这次席位输入封为正式帧，之后按封好的内容复算。
++pipe->LastSealed;
// 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
return 1;
```

[原始源码 · GameCoreExport.cpp 第 145–152 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L145-L152)

### 写入先把整包检查完

`GameCore_Write` 先查句柄、故障状态和版本。对普通帧再核对操作、长度、是否开过局、连续性和黑白两席的位布局。所有字段通过，且输入环还有空位，才复制整帧并推进 `LastSealed`（已经接纳的最后连续帧号）。**写入返回 1 表示接纳成功。** 这条整帧的写入路径只更新输入环和接纳上界，世界仍等着下一次读取来驱动执行。

`GameCore_Read` 先确保宿主给了至少 100 字节的目标缓冲，再调用 `Drain`。只要输入环还有材料且输出环有空位，就按序把一个个整帧交给 `DuelWorld.Advance`。每步的结果先进输出环；一次 `Read` 交回最早一个。输出环满了会先停在下一帧前。这叫**背压（下游接不住时，让上游放慢）**。留住等待的输入和还没领取的结果，保证需要的判定和命中不会因队列忙而丢掉。


🧩 **写回实际字节。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
// 通过 GameCore_Read 执行这一层的动作；顺着实参查输入来自哪里。
int32_t GameCore_Read(void* handle, uint8_t* data, int32_t capacity)
{
    // 保存本步得到的 pipe，下面的计算或调用以它为输入。
    auto* pipe = static_cast<Pipe*>(handle);
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (!pipe || !data || capacity < OutputBytes || pipe->Fault)
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return -1;
    }
    // 通过 Drain 执行这一层的动作；顺着实参查输入来自哪里。
    Drain(*pipe);
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (pipe->Fault)
```

[原始源码 · GameCoreExport.cpp 第 156–164 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L156-L164)

### 实跑把第 111 帧的写读拆开看

🧪 同一局我们跑了两份 C++ 实例。一份走正常 `DuelCorePipe.Append(111, 34)`，读出真实输入和输出的字节。另一份从已读完的第 110 帧出发，用实验代码分开调用项目原有的 P/Invoke 声明，留出平时 `Append` 一气呵成时看不到的两个断点。以下来自 Windows x64 下的 .NET 8 与项目原生库离线复跑。

| 做了一次什么 | 实际返回与进度 | 这一刻能确认什么 |
| --- | --- | --- |
| `Write` 交第 111 帧的 20 字节 | 返回 `1`，C# 快照仍为 110。此时查询原生检查点返回 `0`，队列有待处理内容 | 111 已入队。此时用原包重写 111 返回 `-1`，因为接纳上界已经到 111 |
| `Read` 给 99 字节容量 | 返回 `-1` | 缓冲太短，在调用 `Drain` 前就被拒绝。待算的 111 还在 |
| `Read` 给 100 字节容量 | 返回 `100`，输出里的帧号为 111。此时原生检查点的帧号也为 111，C# 快照仍为 110 | 这次 `Read` 调 `Drain` 执行到了 111，也已经把结果交到读缓冲。宿主尚未解码 |
| 确认长度与同号后解码 | C# 快照变为 111，高度 540，哈希 `2038915718`。再调用一次 `Read` 得到 `0` | 宿主可以发布 111。这个结果已经取走，后面等下一帧 |

复跑还在 `Write` 成功返回后覆盖了原来的输入字节数组。有效读取拿到的 100 字节仍与常规 `Append` 逐字节相同。原生自己存了那条命令，宿主复用写缓冲时就能放心些。 [接纳和去重](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L128-L152) · [读取才驱动 Drain](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L155-L176) · [有积压时拒绝保存检查点](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L178-L197)

📌 **常规 `Append` 会按这个顺序连续做完。** 检查 `Write == 1`、`Read == 100`、`Read(0) == 111` 三项都通过，才用 `ReadSnapshot` 替换 C# 快照。接着权威才加历史，客户端才加显示快照。若写成功后读取出错，先看返回值和实例状态。原生可能已经执行，重发也可能撞上已接纳的编号。 [C# 检查及解码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L203-L223) · [权威成功后记历史](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L351-L363) · [客户端成功后记显示快照](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L641-L654)

| 复现条件 | 底层会观察到什么 | 宿主怎样处理 |
| --- | --- | --- |
| 正常交第 111 帧 | `Write = 1`，`Read = 100`，结果帧号等于 111 | 解码并更新这局的已确认结果 |
| 接纳到第 110 帧后直接交第 112 帧 | `Write = -1`，接纳上界没进 | 先取得并接纳第 111 帧，再从这一步续跑 |
| 底层批写把输入环占满 | `Write = 0`，本包未入队 | 对直接使用 C API 的宿主，可先读出积压再原样重试那个帧。项目常规 `Append` 遇异常报告失败 |
| 提供不足 100 字节的输出缓冲 | `Read = -1`，原生先拒绝，队列内容保留 | 改用足量缓冲后读，避免重复提交已经在队列的帧 |
| 没有已执行和可执行的结果 | `Read = 0` | 等待新帧。不能拿上次缓冲里的旧数据冒充输出 |
| 内核拒绝已经入队的帧 | 实例标记故障，后续读写失败 | 停止使用这个实例，按当前局的错误路径收尾 |


🧩 **读取才驱动 Drain。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
    // 通过 WriteSnapshot 执行这一层的动作；顺着实参查输入来自哪里。
    WriteSnapshot(data, pipe->Output[pipe->ReadOutput]);
    // 保存本步得到的 pipe->ReadOutput，下面的计算或调用以它为输入。
    pipe->ReadOutput = (pipe->ReadOutput + 1) % Capacity;
    // 更新维护的索引或计数，下一次从新的位置读取。
    --pipe->OutputCount;
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return OutputBytes;
}
```

[原始源码 · GameCoreExport.cpp 第 172–176 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L172-L176)

## ⚙ 开局包和输出包用同一套清晰的布局


🧩 **读取才驱动 Drain。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (pipe->OutputCount == 0)
    {
        // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
        return 0;
    }
    // 通过 WriteSnapshot 执行这一层的动作；顺着实参查输入来自哪里。
    WriteSnapshot(data, pipe->Output[pipe->ReadOutput]);
    // 保存本步得到的 pipe->ReadOutput，下面的计算或调用以它为输入。
    pipe->ReadOutput = (pipe->ReadOutput + 1) % Capacity;
    // 更新维护的索引或计数，下一次从新的位置读取。
    --pipe->OutputCount;
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return OutputBytes;
}
```

[原始源码 · GameCoreExport.cpp 第 168–176 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L168-L176)

### 怎么把 100 字节读回角色结果

每个帧输出是 **25 个 32 位整数，也就是 100 字节**。C++ 执行完一帧后，将状态与本帧命中按固定下标写进结果，输出队列按同样次序交回。下面是复跑读回的完整缓冲，每行 20 字节，偏移从 0 计。

```text
00～19  6F 00 00 00 | 00 00 00 00 | E8 F9 FF FF | 2C 01 00 00 | 64 00 00 00
20～39  00 00 00 00 | 00 00 00 00 | 01 00 00 00 | A4 06 00 00 | 2C 01 00 00
40～59  64 00 00 00 | 00 00 00 00 | 00 00 00 00 | FF FF FF FF | 00 00 00 00
60～79  00 00 00 00 | 86 62 87 79 | 1C 02 00 00 | 00 00 00 00 | 0F 00 00 00
80～99  0F 00 00 00 | 00 00 00 00 | 00 00 00 00 | 00 00 00 00 | 00 00 00 00
```

🔎 **C# 的 `Read(i)` 从偏移 `i × 4` 取四字节，再按小端拼成整数。** 在 `Append` 的检查里，`Read(0)` 取的是缓冲第一个整数 `6F 00 00 00`，确认它是刚交的第 111 帧。过了这一关，`ReadSnapshot` 才按下面的字段顺序全部解出并替换托管快照。 [原生输出字段排布](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L237-L295) · [C# 按下标解码和拼字节](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L270-L297)

| 整数下标 | 内容 | 读它时要注意 |
| --- | --- | --- |
| 0、1 | 完成的帧号、结果 | C# 先检查帧号等于刚提交的号。结果码 0 进行中，1 黑胜，2 白胜，3 平 |
| 2～7 | 黑方位置 X、血量、能量、招式、招式年龄、朝向 | 用固定次序读。白方的位置不从这里开始 |
| 8～13 | 白方同样六项 | 顺序按固定黑白席位，角色可互换或相同 |
| 14、15 | 双方在这一帧分别打出的伤害点数 | 零表示未命中。这是可用于表现的当帧输出 |
| 16 | 世界指纹 | 对账用，同一帧才可比较 |
| 17、18 | 双方高度 | 绘制用，恢复还需要各自的垂直速度 |
| 19～24 | 双方下一帧招式许可、连击数与硬直 | 每类按黑白两个位置，供输入缓冲、预测和 UI 读取 |

📐 拿三个位置练一次。偏移 **8** 的 `E8 F9 FF FF` 读成有符号的 **-1560**，是黑方横坐标。偏移 **64** 的 `86 62 87 79` 是指纹 **2038915718**。偏移 **68** 对应 `Read(17)`，`1C 02 00 00` 拼成 `0x021C`，即黑方高度 **540**。坐标用千分格（1000 单位是一格）。C# 此时才拿到能交给 Unity 绘制的第 111 帧。

**输出字段和恢复字段的范围不同。** 保留屏幕要用的一份值，开销小也好检查。想从第 111 帧存档并继续执行第 112 帧，应另存原生检查点。不要反过来用 `DuelSnapshot` 拼一个原生世界。 [C# 快照解码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L270-L297) · [C++ 快照构造](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L237-L295) · [检查点与回放](https://github.com/Yokino337088/RevGame/wiki/%E6%96%AD%E7%BA%BF%E6%80%8E%E6%A0%B7%E8%A1%A5%E5%B8%A7%EF%BC%8C%E5%BD%95%E5%83%8F%E6%80%8E%E6%A0%B7%E7%BB%AD%E8%B7%91)


🧩 **C# 按下标解码和拼字节。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```csharp
    // 保存本步得到的 Snapshot，下面的计算或调用以它为输入。
    Snapshot = new DuelSnapshot { Frame = Read(0), Result = Read(1), FirstX = Read(2), FirstHealth = Read(3),
        // 保存本步得到的 FirstEnergy，下面的计算或调用以它为输入。
        FirstEnergy = Read(4), FirstAction = Read(5), FirstAge = Read(6), FirstFacing = Read(7),
        // 保存本步得到的 SecondX，下面的计算或调用以它为输入。
        SecondX = Read(8), SecondHealth = Read(9), SecondEnergy = Read(10), SecondAction = Read(11),
        // 以同一逻辑时刻的摘要验对齐，画面差异与这个摘要各有证据。
        SecondAge = Read(12), SecondFacing = Read(13), FirstHit = Read(14), SecondHit = Read(15), Hash = Read(16),
        // 保存本步得到的 FirstY，下面的计算或调用以它为输入。
        FirstY = Read(17), SecondY = Read(18), FirstOptions = Read(19), SecondOptions = Read(20),
        // 保存本步得到的 FirstCombo，下面的计算或调用以它为输入。
        FirstCombo = Read(21), SecondCombo = Read(22), FirstStun = Read(23), SecondStun = Read(24) };
}
```

[原始源码 · DuelCorePipe.cs 第 273–279 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L273-L279)

### 开局先准备规则和种子

开局用操作号 1。当前的包由 **协议版本、操作号、72 个配置字、种子的低 32 位和高 32 位**组成，共 76 个 32 位字，也就是 304 字节。种子是让伪随机序列可复现的起点。RevGame 依次读取局标识**每个 UTF-16 代码单元的小端两字节**得到一个 64 位值，之后拆开传入。两个端用同局标识才能得到同样的种子。不要用随进程变化的字符串哈希替代。

C++ 读取这些字后验证长度与字段范围，按种子的低字和高字还原。 `DuelWorld.Start` 检查角色所用的数值、固定步长、技能窗口等，之后才把队列标成已开局。C# 开局成功后自己构造初始显示快照，给 Unity 一张帧 0 的图。**这个托管初始值里的 `Hash` 默认为 0。真正的内核输出要等处理一帧或读回恢复基线。** [C# 开局与种子](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L141-L189) · [原生开局解码](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/GameCoreExport.cpp#L96-L127) · [原生规则初始检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L22-L73) · [生成的 72 个配置字](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Include/DuelProtocol.Generated.h#L8-L15)

🛠 数值通过 `Duel.v1.json`、策划表和 `GenerateDuelConfig.py` 接入。生成器写出 C# 和 C++ 各自需要的布局，宿主按角色选配置。改 50 毫秒、增加一个输入字段或重排配置字时，要核对生成器、原生解包、联机握手、检查点与录像识别。两个端分别手填，最容易留下「能开局但某招距离不一致」的问题。 [配置与指纹生成](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/GenerateDuelConfig.py#L39-L96) · [实际 C# 帧步长和角色配置](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelConfig.Generated.cs#L44)


🧩 **原生规则初始检查。** 写下这一段使用的帧号、序号或摘要，再对照接下来的实际读取者。

```cpp
// 通过 Start 执行这一层的动作；顺着实参查输入来自哪里。
bool DuelWorld::Start(const Settings& settings, uint64_t seed)
{
    // 保存本步得到的 frameLimit，下面的计算或调用以它为输入。
    const int32_t frameLimit = settings[3];
    // 条件成立才走下面的分支。通过与拒绝的输入都要分开检查。
    if (Valid || settings[0] < 1 || settings[0] > 10000 || settings[1] < 1000 || settings[1] > 100000 ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        settings[2] < 1 || settings[2] > 1000 || (frameLimit != 0 && (frameLimit < 10 || frameLimit > 10000)) ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        settings[4] < 1 || settings[4] >= settings[1] || settings[5] < 1 || settings[5] > 1000 ||
        // 这一行定义或读取当前步骤要用的值，随上方的语句一起理解。
        settings[6] < 0 || settings[6] > settings[5] || settings[7] < 0 || settings[7] > settings[5] ||
        // 这一行继续填写同一调用的参数。参数位置按定义读取。
        settings[8] != FrameMilliseconds)
```

[原始源码 · DuelWorld.cpp 第 23–30 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L23-L30)

## 🧩 放大的对战桥如何用同一原则

较大的对战工程可能有独立模拟线程、多种消息和不同传输方式。宿主先将同帧命令全部写进桥，然后更新连续可执行上界。读回的字节按消息头和长度拆开，逐条交给显示消费者。预算用完时留住已读偏移，下一轮从干净边界继续。这里能借鉴的是**版本化消息、一个实例一个所有者、先交齐再放行、按实际完成才发布**。

RevGame 只有两个决斗者和固定形状的消息，宿主主动在读操作中完成步进，输出也是同样大小的快照。这个同步走法让「接纳」「执行」「展示」可以在单元测试里逐项观察。如果以后增加独立线程，应补明所有权交接和队列同步方式。FIFO 的先后顺序本身并不保护两条线程同时修改计数器。


🧩 **原生规则初始检查。** 对同一目标核对是否命中、生命差值和该次回执。

```cpp
    // 按循环定义读取候选的顺序和范围；每项还要过内部条件。
    for (const Seat seat : SeatOrder)
    {
        // 保存本步得到的 fighter，下面的计算或调用以它为输入。
        Fighter& fighter = Fighters[seat];
        // 保存本步得到的 fighter.Facing，下面的计算或调用以它为输入。
        fighter.Facing = seat == Black ? 1 : -1;
        // 保存本步得到的 fighter.X，下面的计算或调用以它为输入。
        fighter.X = FixedPoint::FromRaw(-fighter.Facing * Config[4]);
        // 保存本步得到的 fighter.Hp，下面的计算或调用以它为输入。
        fighter.Hp = Config[0];
    }
    // 保存本步得到的 Valid，下面的计算或调用以它为输入。
    Valid = true;
    // 这里到达本分支的返回点。调用方用这项结果决定后续是否继续或已完成。
    return true;
}
```

[原始源码 · DuelWorld.cpp 第 64–73 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L64-L73)

## 🧪 下断点和跑检查

1. **先核对加载的是哪个库。** Windows Editor 或桌面使用相应的动态库。Android 使用对应 ABI（处理器与调用约定）的 `.so`。WebGL Player 走静态链接并用 `__Internal`，Editor 切到网页目标也仍使用桌面库。入口无法加载时先查制品与导出，再查命令位。
2. 🔎 **在第 111 帧停住看两边字节。** C# 的 `_frame` 与 C++ 的 `ReadWord` 应解释出同样的版本、操作、帧号和两席。如果画面里的方向跟按键对不上，按偏移 12 和 16 分别查黑席和白席的输入字。
3. **在 `Write` 后、`Read` 后各记一次。** 记录已接纳上界、输出帧号和宿主快照帧号。模拟长缓冲和短缓冲可观察失败前后这三个水位。若写成功后再读失败，保留首个错误和原生状态信息。
4. ✅ **用仓库的双实例验证。** 原生 `PipeChecks` 已覆盖跳号拒绝、环满、短读、128 帧逐帧相同与继续接收第 129 帧。托管测试还会调用真实库，核对预测、恢复和读出的快照。桌面上通过给出桌面 ABI 的证据，手机和浏览器用各自制品再验调用。

[平台入口选择](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L71-L79) · [原生边界用例](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L461-L511) · [原生构建办法](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/README.md#L14-L21) · [WebGL 原生插件与 P/Invoke](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA-WebGL%E5%8E%9F%E7%94%9F%E6%8F%92%E4%BB%B6%E4%B8%8EPInvoke)

[上一篇｜输入怎样封成连续的整帧](https://github.com/Yokino337088/RevGame/wiki/%E8%BE%93%E5%85%A5%E6%80%8E%E6%A0%B7%E5%B0%81%E6%88%90%E8%BF%9E%E7%BB%AD%E7%9A%84%E6%95%B4%E5%B8%A7) · [回《帧同步》](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [下一篇｜RevGameCore 怎样算出同一个结果](https://github.com/Yokino337088/RevGame/wiki/RevGameCore%E6%80%8E%E6%A0%B7%E7%AE%97%E5%87%BA%E5%90%8C%E4%B8%80%E4%B8%AA%E7%BB%93%E6%9E%9C)

🧩 **原生边界用例。** 先找输入和拒绝分支，再看哪一条语句才真正写出结果。

```cpp
        // 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
        Check(ReadWord(left.data() + 64) == 0x63ada13fu);
    }
}
// 通过 Check 执行这一层的动作；顺着实参查输入来自哪里。
Check(GameCore_Write(first, excess.data(), int(excess.size())) == 1);
// 通过 GameCore_Destroy 执行这一层的动作；顺着实参查输入来自哪里。
GameCore_Destroy(first);
// 通过 GameCore_Destroy 执行这一层的动作；顺着实参查输入来自哪里。
GameCore_Destroy(second);
```

[原始源码 · PipeChecks.cpp 第 506–511 行](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L506-L511)
