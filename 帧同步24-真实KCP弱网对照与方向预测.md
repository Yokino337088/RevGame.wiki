🕹️ **【人话版摘要】**

## 🎯 核心问题　为什么输入请求更快了，跳跃有时还会晚？

按下跳跃，玩家先看到本机起跳。服务器收到请求后还要等下一个逻辑帧，把双方输入交给内核，等日志写完，才能发出这次跳跃的确认。普通方向心跳可以很快得到空回复，它并不证明跳跃已经执行。

**把请求、出招确认和画面分开测。** 这一轮让两台模拟客户端真的通过 KCP 连到服务端，在 UDP 数据报经过的路上加入延迟、抖动、丢包和断流。每组用同一台 Runner 先跑旧版再跑新版，记录两边的数据，包含变慢的项目。

---

## 📊 一、先读最终对照

[基线 8b2dfde1](https://github.com/Yokino337088/RevGame/commit/8b2dfde107efca69d2321c5d0656b7aebf593cc7) → [B+ 最终提交](https://github.com/Yokino337088/RevGame/commit/00afb5bd449d66c8b4df2fa053202c91f4c8f047) · [本次 Actions 运行](https://github.com/Yokino337088/RevGame/actions/runs/51511228070) · [上一轮架构与逐行讲解](https://github.com/Yokino337088/RevGame/wiki/帧同步23-弱网决斗从按键到画面的架构与源码详解)

**14 组均通过一致性和恢复检查，12 组的跳跃确认 P95 降低。** 300 ms 稳态组两边都发出 240 次输入，均未达到在途限额。服务处理 P95 从 31.19 降至 1.27 ms，跳跃确认 P95 从 391.37 降至 333.37 ms，缩短 58 ms。空心跳能提前回复，所以服务处理的改善幅度不能套到技能上。

**两组跳跃确认变慢。** 不注入故障时由 73.74 升到 95.10 ms。500 ms、抖动 100 ms、丢包参数 5% 时由 1,139.87 升到 1,676.29 ms，发送受限次数也从 64 增至 71。该组服务器处理更快，但端到端表现更差。需要结合 KCP 重传轨迹与多轮样本定位，单次运行不能确认原因。350 ms 组服务处理 P95 也出现回升，是唯一没有达到降低 20% 目标的一组。

### ⏱️ 每组耗时（毫秒）

左侧为旧版，右侧为新版。第一列的 ± 表示每个方向独立施加的抖动幅度。每组新旧各跑一次，各场景独立分配 Runner。每组只有十个跳跃确认样本，P95 对单次长停顿很敏感。

- **服务处理** 从 Gate 调用 Battle 到收到回复，包含跨场景等待和必要的提交等待。两版测试构建使用同一计时点。
- **RPC** 从探针发起输入到收到该次回复，包含网络和服务器耗时。
- **跳跃确认** 从首次实际发出跳跃到收到包含其已封序号的回复或推送，不含手机采集、客户端写盘与绘制。
- **连续帧间隔** 合并两席连续帧上界前进的时间间隔。P99 可能漏掉单次断流；不能把断流行的 P99 当成最长停顿。

| 场景（点开日志） | 服务处理 P95 | RPC P95 | 跳跃确认 P95 | 连续帧间隔 P99 |
|---|---:|---:|---:|---:|
| [不注入故障](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179643) | 35.12 → 2.15 | 53.35 → 22.47 | 73.74 → 95.10 | 71.22 → 139.75 |
| [50 ±5，0%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179514) | 126.97 → 4.26 | 182.13 → 72.43 | 237.86 → 85.39 | 191.16 → 134.63 |
| [150 ±20，1%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179694) | 34.32 → 10.78 | 322.89 → 312.39 | 329.17 → 315.38 | 265.50 → 258.37 |
| [250 ±40，2%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179693) | 35.12 → 1.92 | 769.77 → 546.70 | 818.85 → 476.56 | 386.77 → 360.93 |
| [300 稳态，0%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179598) | 31.19 → 1.27 | 341.46 → 313.40 | 391.37 → 333.37 | 59.99 → 61.10 |
| [350 ±80，3%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179557) | 35.21 → 42.62 | 940.66 → 853.61 | 949.44 → 796.02 | 562.42 → 532.41 |
| [500 ±100，5%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179594) | 36.08 → 11.03 | 1279.37 → 1449.20 | 1139.87 → 1676.29 | 694.11 → 630.63 |
| [50 对 400](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179649) | 34.37 → 1.20 | 459.70 → 433.60 | 483.38 → 465.27 | 90.86 → 86.83 |
| [50 对 300，白方 5%](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179549) | 34.05 → 2.15 | 793.18 → 744.18 | 1056.32 → 837.17 | 273.19 → 453.15 |
| [白方双向各连丢 5 包](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179611) | 35.01 → 1.49 | 202.01 → 173.41 | 216.66 → 186.69 | 84.13 → 119.99 |
| [白方周期增加 300 ms](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179582) | 35.72 → 1.46 | 353.67 → 368.15 | 537.83 → 486.45 | 205.02 → 202.63 |
| [白方双向断流 3 秒](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179639) | 35.29 → 8.56 | 4027.59 → 3906.90 | 4133.07 → 4106.40 | 87.38 → 168.75 |
| [双席共享限速](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179612) | 35.19 → 2.14 | 232.02 → 254.48 | 241.45 → 207.90 | 70.66 → 117.07 |
| [额外写盘等待 40 ms](https://github.com/Yokino337088/RevGame/actions/runs/51511228070/job/159193179684) | 70.98 → 55.13 | 135.74 → 114.68 | 186.59 → 177.18 | 69.93 → 96.43 |

### 📦 重叠历史和流量

两版共用同一计数规则。重复帧字是收到的帧字数减去按席去重后的帧数。全组由 **23,149 降到 4,316，减少 81.4%**，每组都达到减少 40% 的目标。代理记录的双向 UDP 载荷由 **1,561,085 增至 1,567,955 字节，增加 0.44%**。它包括被代理丢弃的包、KCP 控制与重传数据，且新版多发送 12 次请求。不能把少传的历史条目直接折算成带宽收益。

| 场景 | 共同帧 | 跳过发送 | 重复帧字 | UDP 字节 | 实际丢弃包数 |
|---|---:|---:|---:|---:|---:|
| 不注入故障 | 122 → 123 | 0 → 0 | 674 → 22 | 92948 → 91678 | 0 → 0 |
| 50 ±5，0% | 122 → 121 | 0 → 0 | 827 → 42 | 101548 → 101278 | 0 → 0 |
| 150 ±20，1% | 122 → 121 | 0 → 0 | 1460 → 148 | 104813 → 102509 | 12 → 11 |
| 250 ±40，2% | 127 → 123 | 9 → 0 | 2165 → 378 | 118600 → 112570 | 30 → 23 |
| 300 稳态，0% | 124 → 123 | 0 → 0 | 2148 → 91 | 112005 → 119372 | 0 → 0 |
| 350 ±80，3% | 125 → 130 | 26 → 20 | 2620 → 814 | 118332 → 125044 | 36 → 37 |
| 500 ±100，5% | 128 → 127 | 64 → 71 | 3119 → 1215 | 126936 → 132882 | 49 → 45 |
| 50 对 400 | 124 → 124 | 0 → 0 | 1674 → 71 | 115184 → 106996 | 0 → 0 |
| 50 对 300，白方 5% | 124 → 127 | 14 → 10 | 1670 → 527 | 114749 → 119649 | 34 → 40 |
| 白方双向各连丢 5 包 | 122 → 121 | 0 → 0 | 1124 → 35 | 103701 → 106914 | 10 → 10 |
| 白方周期增加 300 ms | 123 → 121 | 0 → 0 | 1260 → 101 | 114551 → 114827 | 0 → 0 |
| 白方双向断流 3 秒 | 123 → 121 | 72 → 72 | 1757 → 770 | 128769 → 130187 | 268 → 256 |
| 双席共享限速 | 123 → 122 | 0 → 0 | 1453 → 52 | 107248 → 105615 | 0 → 0 |
| 额外写盘等待 40 ms | 122 → 120 | 0 → 0 | 1198 → 50 | 101701 → 98434 | 0 → 0 |

### 🔁 为什么还要再跑一轮？

[加入写盘完成通知前的同条件对照](https://github.com/Yokino337088/RevGame/actions/runs/51510655766/job/159191469275)里，300 ms 稳态组的跳跃确认 P95 曾从 344.13 升到 356.13 ms。检查发现日志完成后仍要等场景定时器收取结果，于是加入按场景合并的唤醒通知。最终一轮同档结果见上表。两轮在不同的 Runner 上，基线也变化了，不能把两轮差值全归到这一个改动。

## 🔬 二、相同故障怎么加到真实网络上？

```mermaid
flowchart TD
    A[黑方探针] <-->|真实 KCP| X[独立 UDP 端口 A]
    B[白方探针] <-->|真实 KCP| Y[独立 UDP 端口 B]
    Z[每 10 ms 一格的双向故障表] --> X
    Z --> Y
    X <--> G[Fantasy Gate]
    Y <--> G
    G <-->|记录跨场景调用耗时| S[Battle 决斗房间]
    S --> D[真实写盘与完成通知]
    D --> P[分席主动推送]
    P --> G
    G --> H[探针按绝对帧号合并推送和回包]
    H --> R[逐帧对照权威历史和两席原生 Hash]
```

[工作流](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/.github/workflows/revgame-duel-link.yml)在 Linux 构建两版服务端，使用相同原生库与同一份[探针](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Server/RevGame.Server/Tools/GoRelayProbe/DuelLinkSample.cs)。四个客户端完成匹配，其中两席进入一间决斗房。准备完成才开启故障，每席每 50 ms 尝试一次输入，共 120 次，左右移动和停止循环，每席五个跳跃序号。每席在途请求到 15 时跳过该次发送机会，下一次携带未确认按钮。统计未发送机会数，避免把少发包误读成省流量。

[弱网代理](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/tools/DuelPredictionChecks/kcp_compare.py)按方向、席位和相对时间格取固定随机数。相邻报文的不同延迟可能改变到达顺序；同一时间格的报文共同受到影响。两个版本发包时刻不同，实际丢弃的数据报数可以不同。表中丢包百分比是注入概率。断流档在第 1 到第 4 秒阻断白方收发，带宽档双席共享每方向 16,000 字节/秒。磁盘档只在两个测试构建的后台写入前增加 40 ms 等待，仍执行真正的写盘。

每组都要求两席收齐五个按钮确认、收到主动帧、共同历史至少 100 帧。探针随后独立读取服务端历史，对照帧字和双方原生副本 Hash，检查每席恰有五次跳跃并离场。**这里的 Hash 比对是两席之间的同帧比对**，服务器提供独立的已封输入历史。八组虚拟时钟测试另做两席对权威的逐帧 Hash 比对。

## 🎛️ 三、七项改动如何配合？

```mermaid
flowchart TD
    I[方向与按钮采集] --> M[64 条方向历史]
    I --> Q[十六槽待确认按钮]
    Q --> W[独立按钮快照后台保护与原子保存]
    W -->|保存成功| N[携带按钮的输入请求]
    M -->|方向可独立发送| N
    M --> L[按预计帧重演]
    Q --> L
    N --> G{推送是否连续}
    G -->|稳定| T[精简普通回包与单步推送]
    G -->|停滞或缺段| F[恢复历史读取与冗余推送]
    T --> C[连续窗口和确认副本]
    F --> C
    C -->|完整检查点和同帧方向回执| L
    L --> E[按距离、受击和误差限制预测]
    E --> V[本机运动和起手]
    C --> O[对手方向过期与显示插值]
    C --> H[权威伤害与结算]
```

设计参考王者 V122 的 FrameWindow、FrameSynchr 和 CmdQueueSender 的分工。连续历史、固定步长、表现采样分别处理。这里的时间、距离和容量均为 RevGame 的选择。下面的短句直接摘自本次提交，各段省略非关键代码，行号链接指向完整实现。

### 💾 1. 按钮保存不再反复阻塞输入主线程

初次双就绪保留原有身份记录。在 Windows 和 Android 支持的路径上，新按钮写入只含批次标识、时间、序号、按钮与期限的二进制快照。主线程制作值副本，后台使用原有平台保护和 RevFileSave 发布。新按钮必须等到保存完成，期间仍可发方向。旧档或后台不可用时沿用同步容错。退出时撤销旧任务资格，读取前核对本局批次。相同序号和期限的重试复用结果。

📄 [PvpService.ColdDuel.cs · L170–L304](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.ColdDuel.cs#L170-L304)

```csharp
// L170　后台用既有平台保护包装按钮副本，身份令牌不进入这个文件。
string value = Convert.ToBase64String(PvpAgentSettingsStore.ProtectDuelButtons(Payload, true));

// L171　由统一存档接口负责临时写入、读回校验和原子替换。
RevFileSave.Write(PathName, value, actual =>

// L269　未完成就返回等待，网络线程无需阻塞在写盘上。
if (!_buttonWrite.Done)

// L282　记住成功序号，下一次相同操作无需重复写盘。
_savedButton = sequence;

// L304　固化本轮值副本，避免后台读取游戏正在修改的数组。
job.Payload = bytes.ToArray();
```

📄 [PvpService.Duel.cs · L846–L848](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Duel.cs#L846-L848)

```csharp
// L846　只有对局进行中才检查待保存的按钮。
if (!finished && DuelBothReady && !PrepareButton(sampled))

// L848　去掉本次尚不可送的按钮位，保留低两位方向。按钮仍在队首。
sampled &= 3;
```

### 🧭 2. 快速变向时，重演保留中间过程

```mermaid
sequenceDiagram
    participant A as 操作采集
    participant P as 本机方向历史
    participant S as 服务端
    A->>P: 41 右、42 左、43 松手
    A->>S: 独立采样号随输入发送
    S-->>P: 已执行第 105 帧，采用方向 41
    P->>P: 裁剪至 41，从检查点重演 42 和 43
    S-->>P: 已执行下一帧，采用方向 43
    P->>P: 清理剩余已确认方向
```

例子中的动作顺序用于说明裁剪。服务端可以在同一帧只采用最新方向，中间未进入权威帧的方向只帮助本地显示。传输接单后登记采样，预测副本已有锚点时才有轨迹可重演。

📄 [DuelPrediction.cs · L79–L359](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L79-L359)

```csharp
// L79　只有采样编号更新且实际生效帧不超前时，才提高确认上界。
DirectionAck = sequence;

// L84　删除已确认前缀，保留更晚的变向。
DirectionCount--;

// L359　重演遇到未来采样时暂停读取，避免用松手覆盖较早的方向。
if (sample.Frame > frame)
```

### 📐 3. 误差、距离和动作共同限制预测

网络时间仍给出 3～10 帧的目标。角色距离以千分格计量。近距离、出招或反复纠正时缩短目标，受击硬直期间退回确认位置。缩窗不会倒播已经显示的轨迹。约一秒的误差按最近 20 个确认帧统计，未比较的跨帧间隔按零填入。这个统计不等于每一帧都有可用的预测样本。

📄 [DuelPrediction.cs · L101–L119](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L101-L119)

```csharp
// L101　双方相距不超过 1600 时上限三帧，3600 内六帧，更远最多十帧。
int limit = distance <= 1600 ? 3 : distance <= 3600 ? 6 : MaxLead;

// L110　最近窗口至少五次位置偏差或平均偏差超过 150 时压到三帧。
if (_corrections >= 5 || MeanError > 150)

// L119　风险降低后连续四个安全样本才放宽一帧，避免频繁跳档。
else if (++_stable >= 4)
```

### 📩 4. 稳定时只发新增帧，发现缺口就恢复历史

客户端最近连续三次收到前进的推送、末次距今不足 150 ms，且没有补洞或阻塞时，才请求精简回包。服务端按席记住这份偏好 200 ms。普通方向空答复不能释放按钮。对账、恢复、终局和补洞保留完整路径。正式推送仍受日志版本约束。

📄 [DuelFrames.cs · L423–L439](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L423-L439)

```csharp
// L423　只有服务器模式的实时输入主动申请才可能精简，旧客户端仍沿用原路径。
bool thin = _networked && request.operation == Input && request.motionStamp > 0 && request.pushHealthy &&

// L425　精简回包省略历史，完整模式按游标和批量上限取帧。
int count = thin ? 0 : Math.Min(limit, Frame - request.afterFrame);

// L439　轻回执禁止夹带封帧确认，预测日志等真正的同帧结果再裁剪。
bool includesReceipt = !thin && _networked && Frame > 0 && request.afterFrame + count == Frame &&
```

### ⏱️ 5. 低负载少等，写盘完成后唤醒所属场景

```mermaid
sequenceDiagram
    participant G as Gate
    participant B as Battle 场景
    participant D as 后台日志
    G->>B: 输入
    alt 无新增按钮的方向心跳且可精简
        B-->>G: 空应答，无已封材料
    else 新按钮或正式结果
        B->>D: 登记提交版本并按负载合并
        D->>D: 写入并刷盘
        D-->>B: 小负载完成通知入场景队列
        B->>B: 核对代次、提交结果和席位
        B-->>G: 只放行已落盘的回执与推送
    end
```

方向在断线恢复时必须回中，故单纯方向更新无需单独持久化。具体采用的整帧输入依然写入权威历史。一次计时推进补了多帧时恢复三帧冗余。小负载回调只负责唤醒，异常仍由原来的提交检查路径捕获。待写房间超过八间时沿用定时批处理。

📄 [GoBattleComponentSystem.cs · L288–L390](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Server/RevGame.Server/Server/Hotfix/Pvp/GoBattleComponentSystem.cs#L288-L390)

```csharp
// L288　稳态偏好仍有效且本次只前进一步时，才考虑发送一帧。
bool compact = duel.CompactUntil[seat] > diskNow && duel.Authority.Frame == before + 1;

// L324　同一 Battle 活跃房间按 2、8、32 分界，合并等待分别为 0、5、10、15 ms。
duel.Commits.Dirty(now, rooms <= 2 ? 0 : rooms <= 8 ? 5 : rooms <= 32 ? 10 : DuelCommitGroup.DelayMs);

// L356　回到所属场景重新轮询日志状态，旧代实体和空队列提前返回。
battle.PollCommits(Environment.TickCount64);

// L365　完成线程投递回调，不在后台执行房间逻辑。
context.Post(Collect);

// L383　原有轮询和唤醒共用提交检查，只有成功完成才能提高可发布版本。
duel.Commits!.Poll(duel.Authority, duel.SeatEpochs, now, notify);

// L390　记录从封帧批次到可发布时刻的等待，包含调度，不是纯磁盘耗时。
push.Message.Payload.CommitMs = (int)Math.Clamp(now - push.SealedAt, 0, int.MaxValue);
```

### 🥊 6. 对手方向限时，近身减少拖尾

[对手表现](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pvp/PvpDuelView.cs#L458)只在地面连续移动时插值。距离不超过 1600 时取消额外历史延迟，3600 内最多一帧。远距离最多三帧，降低余量要连续稳定四个新快照。对手试算方向从最新确认锚点起最多延续四个逻辑步，不能无限沿用最后方向。

📄 [DuelPrediction.cs · L379–L379](https://github.com/Yokino337088/RevGame/blob/00afb5bd449d66c8b4df2fa053202c91f4c8f047/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelPrediction.cs#L379-L379)

```csharp
// L379　对手处于出招或受击状态，或已超过方向有效期时，试算方向回中。
int remote = !interrupted && step <= DuelInputMailbox.HoldFrames ? _otherDirection : 0;
```

### 🧪 7. 故障注入与回归分层验收

同一最终提交的[规范流水线](https://github.com/Yokino337088/RevGame/actions/runs/51511228043)和[服务端双平台工作流](https://github.com/Yokino337088/RevGame/actions/runs/51511228253)均已通过。

| 验证入口 | 本轮实际结果 |
|---|---|
| [决斗预测与虚拟弱网](https://github.com/Yokino337088/RevGame/actions/runs/51511228043/job/159192870626) | 八组各 210 帧。方向回执、历史环容量、精简回包退回补读、失焦清理、分组提交、快照、重连、连招和 20 Hz 节拍均通过 |
| [Windows 离线服务](https://github.com/Yokino337088/RevGame/actions/runs/51511228043/job/159192870257) | 新增按钮保护、后台持久化、同号重试和冷启动读回检查通过。200 条服务断言、745 条战术断言通过 |
| [Windows x64 真 KCP](https://github.com/Yokino337088/RevGame/actions/runs/51511228253/job/159192872861) | 围棋和决斗混合负载，每席至少核对 74 个主动推送帧，每席跳跃一次，周期 Hash 与清理通过 |
| [Linux x64 真 KCP](https://github.com/Yokino337088/RevGame/actions/runs/51511228253/job/159192873030) | 相同混合负载，每席至少核对 79 个主动推送帧，每席跳跃一次，周期 Hash 与清理通过 |

复验可在 Actions 选择「决斗真实 KCP 弱网对照」，运行目标分支后查看 summary 表和每个场景的 KCP_RESULT 行。场景 JSON 保留 14 天。用例校验故障链路确实有流量、权威历史、跳跃次数和离场，300 ms 稳态另查在途限额；其余耗时和百分比用于比较，不是每个指标都设为硬性通过线。

进入支持 GM 的客户端，先执行 `围棋对战/决斗网络统计重置`、`围棋对战/决斗网络面板开启`，连续转身、跳跃和普攻。用 `围棋对战/决斗网络诊断` 或 `围棋对战/决斗预测统计` 查看队列和确认 P95、方向确认、平均位置误差、预测耗尽采样、按钮持久化、日志等待和重复历史。最后执行 `围棋对战/决斗网络面板关闭`。以上命令都无参数。主线程排队与按钮确认各保留最近 128 个样本。满窗与预测耗尽按采样次数统计，不等于按毫秒积分的比例。

部署继续使用[原 Actions + Playit 工作流](https://github.com/Yokino337088/RevGame/wiki/服务端11-用GitHub-Actions和Playit部署临时联机服务器)。代理端口只在 CI 回环地址监听。实际两部设备的触控到首帧、Android 密钥库开销、GPU 帧时和公网中转延迟，需要用同设备和线路实测，不能从本表折算。
