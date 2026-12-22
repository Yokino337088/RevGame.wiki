🌐 **【人话版摘要】**

## 🎮 核心问题：朋友在另一座城市，怎样让他只填一行地址就能和你下一盘棋？

你把本机联调成功的地址 `127.0.0.1:20000` 发给朋友。他很认真地输入，然后，一脸认真地连到了他自己。**127.0.0.1 永远指向填地址的那台机器。**

这次我们让 GitHub Actions 借一台临时 Linux 电脑来跑游戏，让 Playit.gg 给它接一个外面能找到的门牌。玩家只填 **公网 IPv4:外部端口**，穿透软件由云端运行。第一回要先把门牌办下来，往后只需选时间、点开服。

这篇按第一次操作的顺序讲。**先看懂网络，再绑定 Agent，接着建隧道，最后启动游戏、读日志、排查掉线。** 已经配好的人可以直接去 [手动开服](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-playit.yml)。

---

## 🧭 1. 从自己电脑上的一盘棋说起

服务器是一段持续等消息的程序。我落子，它检查轮到谁、这里能不能下，再把结果告诉双方。两个人各自在电脑上运行一份服务端，就像在两张棋桌上等对方落子。联机的第一件事是**让两个人找到同一张桌子**。

| 名词 | 在这次部署里做什么 |
|---|---|
| GitHub Actions | 读取仓库里的 YAML 工作流，安排一台机器执行命令 |
| Runner | 本次任务拿到的临时电脑，任务结束后会被回收 |
| IP 和端口 | IP 找机器或网络入口，端口找这台机器上的服务。还要选对 UDP 或 TCP |
| KCP | RevGame 使用的可靠传输协议，在 UDP 数据包上处理确认、排序和重传 |
| Fantasy Gate | 游戏服务端接待玩家的入口，默认监听 UDP 20000，随后把业务交给对应场景 |
| Playit.gg | 提供游戏公网转发的服务。它给玩家入口，也给服务器一端提供名叫 Agent 的转发程序 |

### 🚪 为什么知道了 Runner 的公网 IP 还连不上？

家里几台设备共用一个出口上网，路由器记得谁发起了请求，回信才知道送给谁。这个过程常会用到**网络地址转换（NAT）**。陌生玩家突然往出口发一包数据，网络设备需要知道该把它交给哪台机器的哪个程序。标准托管 Runner 没有让你给自己配置这条公网入站映射的控制面板。

**内网穿透**在这里的做法是让里面的 Agent 主动联系外面的 Playit 中转节点。玩家把包发到节点分配的公开地址，节点沿已建立的通道交给 Agent，Agent 再把包送给游戏程序。回包反向送回玩家。即使换了 Runner，Agent 仍可用同一身份重新接入。

```mermaid
flowchart TB
  A[Windows 玩家] <-->|KCP / UDP| P["Playit 公网入口<br/>203.0.113.25:17136"]
  B[Android 玩家] <-->|KCP / UDP| P
  C[其他原生客户端] <-->|KCP / UDP| P
  subgraph R["GitHub Actions 临时 Linux Runner"]
    D[Playit Agent] <-->|本机 UDP| E["RevGame 服务端<br/>127.0.0.1:20000"]
    E <--> F[Fantasy Gate]
    F <--> G[围棋与决斗逻辑]
  end
  P <-->|公网隧道| D
  style P fill:#fff0ce,stroke:#d97706,color:#713400
  style D fill:#dceaff,stroke:#2563eb,color:#172554
  style E fill:#dcfce7,stroke:#16a34a,color:#14532d
```

沿图读一次。**朋友填 17136，Playit 本地目标填 20000**。这里用教学保留地址举例，实际填写自己控制台下发的地址。服务端监听 `0.0.0.0` 表示接收本机所有 IPv4 网卡的流量，Agent 可以通过回环地址访问它。内部 TCP 11002～11006 用于服务器自己通信，只留在本机。

我们选 Playit，是因为这次要求朋友打开游戏就能加入。虚拟局域网方案通常要求参与者加入同一个网络，普通网页隧道又只解决 HTTP 等流量。这里直接选 **Custom UDP**。浏览器 WebGL 还需要支持它的独立传输方案。 [Playit 免费套餐](https://playit.gg/pricing) · [GitHub 网络说明](https://docs.github.com/en/actions/how-tos/manage-runners/github-hosted-runners/connect-to-a-private-network/connect-with-wireguard)

## 🧰 2. 准备两样东西：能管理的仓库和 Playit 账号

先确认自己能在目标仓库运行 Actions，能在 Settings 管理 Secrets 和 Variables。使用自己的 Fork 时，把下文链接中的仓库所有者换成自己，打开 Actions 并按页面启用工作流，选择 **main**。仓库中应包含以下两份文件和它们引用的服务端、共享规则、原生库源码。

- [工作流 revgame-playit.yml](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-playit.yml) 决定用哪台机器、何时预构建、何时开服。
- [启动脚本 revgame_playit.py](https://github.com/Yokino337088/RevGame/blob/main/.github/scripts/revgame_playit.py) 负责连接 Playit、验证公网路径、启动 Main、监控和收尾。

迁移自己的游戏时，先把构建命令、监听端口、启动命令和就绪日志四处换成自己项目的值。比如自己的服务只打印 `Ready`，照搬五场景检查就会一直等到超时。若游戏使用 TCP，要重新确认服务商支持的协议和套餐。

### 🐳 在 Playit 选 Docker

注册并登录 [Playit](https://playit.gg/)，进入 **Agents → Add Agent → Docker**。名字可以叫 `RevGame_Server`。Docker 用来在云端运行 Agent，Linux 游戏程序由同一台机器直接启动。

![Playit 首次配置选择中间的 Docker](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/revgame-playit/docker.png)

看到 **Waiting for your playit agent** 先停一下。页面每隔几秒刷新一次，此时云端还没有人来敲门。复制 Docker 命令中 `SECRET_KEY=` 后面的值，到仓库填第一项配置。**密钥只交给 GitHub Secrets**。截图演示时遮住完整命令，泄露后在 Playit 撤销旧凭据并更新 Secret。

| 保存位置 | 名称 | 值与时机 |
|---|---|---|
| [Settings → Secrets and variables → Actions → Secrets](https://github.com/Yokino337088/RevGame/settings/secrets/actions) | `PLAYIT_SECRET_KEY` | 点 New repository secret，粘贴 Agent 密钥本身 |
| [同页 Variables](https://github.com/Yokino337088/RevGame/settings/variables/actions) | `PLAYIT_ENDPOINT` | 第一次先留空，拿到隧道后再点 New repository variable 填公网 IPv4:端口 |

### 🐣 先有鸡还是先有蛋？第一次只让 Agent 上线

Playit 在等 Agent 上线，开服脚本又想知道公网地址。如果两边都坚持“您先请”，这一盘就要下到明年了。项目专门准备了**首次绑定模式**。

```mermaid
flowchart TD
  A[创建 Docker Agent] --> B[保存密钥]
  B --> C[手动运行 main]
  C --> D{填写公网变量了吗}
  D -->|空| E[只启动 Agent 等待最多 10 分钟]
  E --> F[看到 Online 后创建 UDP 隧道]
  F --> G[把公网 IPv4 和端口保存为变量]
  G --> H[取消绑定任务或等它结束]
  H --> I[重新点击 Run workflow]
  I --> D
  D -->|已填| J[验证隧道并启动游戏]
```

打开 [临时公网联机测试服务器](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-playit.yml)，点 **Run workflow → main → 15 → Run workflow**。第一次虽然选了 15 分钟，绑定窗口最多只等 10 分钟。超时就再跑一次。返回 Playit，看到绿点和 **Tunnels 0**，说明 Agent 已在线，玩家还缺一条隧道。

![实际绑定页面，Agent 在线，点击橙色 New Tunnel](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/revgame-playit/agent.png)

图中的 Seattle 表示 Agent 当时连接的中转位置。仅凭这个地名推不出你手机到游戏的延迟。

## 🛠️ 3. 办一张可以反复使用的门牌

点橙色 **New Tunnel**，确认选中刚才的 Agent。在 What are you hosting 页面选 **Other software**。自研游戏不用挤进 Minecraft 的房间。

![选择 Other software](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/revgame-playit/software.png)

在弹窗填游戏名 `RevGame`，选 **UDP Free**，在 **Port your program uses** 填 `20000`，只开一个端口，点 Continue。

![UDP Free 和本地程序端口的填写位置](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/revgame-playit/udp.png)

隧道名称填 RevGame。**How does playit reach your server?** 选择 **This computer**，这里指运行 Agent 的云端机器。检查 Origin Configuration 指向 `127.0.0.1:20000`，区域保持自动，若有 Proxy Protocol 则关闭，避免给 KCP 报文额外塞入协议头。完成创建后，看 **PUBLIC ADDRESS** 下面的数字地址。

举例，假设页面显示 `203.0.113.25:17136`，变量值就按这个格式填。**保留英文冒号，去掉空格和协议前缀**。脚本要求公网数字 IPv4，示例中的保留地址无法用于真实测试。若只看到域名，先查看页面的数字地址行，或在 PowerShell 执行 `Resolve-DnsName 你的域名 -Type A`，端口沿用 Playit 显示的外部端口。

保存变量后结束绑定任务，**新开一次运行**。已经排队的任务可能还拿着旧配置。重复点击也不会得到两台同时抢占这个 Agent 的测试机。

```mermaid
flowchart LR
  A[第一次开服 A] --> D[同一个 Agent 身份]
  B[第二次开服 B] --> D
  C[第三次开服 C] --> D
  D --> E[保留原 UDP 隧道]
  E --> F["登记的公网入口<br/>203.0.113.25:17136"]
  G[玩家收藏的地址] <-->|游戏连接| F
  style D fill:#dbeafe,stroke:#2563eb,color:#172554
  style E fill:#dcfce7,stroke:#16a34a,color:#14532d
  style F fill:#fff0ce,stroke:#d97706,color:#713400
```

**固定的是我们反复使用和检查的入口。** 每次启动 Agent 进程都可以不同。保留原隧道和身份，避免反复删除重建。免费共享 IP 的长期分配取决于服务商。若地址验证失败，先核对控制台，确认确实变化再改变量，同时通知玩家。保留门牌也不会保留虚拟机里上一盘棋的内存。

## 🚀 4. 第二次点击，游戏才真正开张

进入 **Actions → RevGame 临时公网联机测试服务器 → Run workflow**。选择 main，首次联调建议 30 分钟，以后可选 15、30、60、120、180、240 或 300 分钟。点进本次运行的 **server**，展开最后的开服步骤。**看到“玩家连接地址”再邀请朋友**。运行时看实时日志，结束后摘要里的地址只是这次的记录。

```mermaid
flowchart TD
  A[手动开服] --> B[按源码和工作流计算缓存键]
  B --> C{同版缓存可用吗}
  C -->|命中| D[恢复 Linux 自包含程序]
  C -->|缺失| E[安装 .NET 10 并发布 linux-x64]
  E --> F[编译原生决斗库并跑 CTest]
  D --> G[检查 Main 热更文件 运行时和原生库]
  F --> G
  G --> H{本次新构建吗}
  H -->|是| I[先保存干净的程序缓存]
  H -->|否| J[启动 Playit Agent]
  I --> J
  J --> K{固定公网 UDP 双向验证}
  K -->|失败| L[报错并释放容器]
  K -->|成功| M[释放探测端口并启动 Main]
  M --> N{五场景和 KCP 监听就绪}
  N -->|失败| L
  N -->|成功| O[打印地址并接受玩家连接]
  O --> P[到时或取消后关闭]
  style D fill:#dcfce7,stroke:#16a34a,color:#14532d
  style K fill:#fff0ce,stroke:#d97706,color:#713400
```

### 📦 为什么一台刚借来的电脑会有我们编好的程序？

服务端、C++ 内核、共享围棋或决斗规则、部署工作流有更新时，推送 main 会预构建 Linux 程序。**推送只备货，手动才开门。** 工作流把各目录的 Git 对象标识组成缓存键，输入变化就重新编译。命中缓存的机器仍需恢复文件和获取 Agent 镜像。缓存过期或被清理，下次会重新构建。

项目第一次预构建记录的压缩缓存是 **50,328,031 字节，约 48 MiB**。这是当时的数值。包里有 Main、.NET 运行时、Fantasy.config、Hotfix.dll、Hotfix.pdb 和 libRevGameCore.so。只复制一个 Main，程序可能找不到热更程序集。 [首次预构建记录](https://github.com/Yokino337088/RevGame/actions/runs/51091892417) · [仓库缓存](https://github.com/Yokino337088/RevGame/actions/caches)

### 🔬 三次“成功”各证明了什么？

1. **Playit Online** 表示转发程序能联系中转节点。此时隧道数量甚至可以是 0。
2. **公网 UDP 验证通过** 表示 Runner 能向登记地址发送随机数据，经隧道回到本机 20000，再收到正确响应。脚本最多等 90 秒，随后释放端口给 Main。它还没有验证你朋友的运营商线路。
3. **玩家连接地址** 表示程序已输出五个场景启动完成和 Gate 监听记录。真正有客户端登录，还应看到 **握手或恢复成功**。

```bash
# 在发布目录中运行服务端。流水线自动执行，平时无需另开终端。
./Main --m Release --pid 1
```

`./Main` 启动 Linux 程序，`--m Release` 使用发布模式，`--pid 1` 选择配置里的 1 号进程，启动一个 Gate 和四个 Battle。脚本从公网地址中取出主机部分设置 `REVGAME_PUBLIC_HOST`。这个变量告诉服务器公布哪个地址，真正搬运数据的是 Playit。

在九路围棋的**服务器对战**里填公网地址。两位朋友都连上同一台服务器后再匹配。测试结束可以点击 **Cancel workflow**。GitHub 托管 Job 有时限，项目最长开服 5 小时，给准备与收尾留出时间。按需做项目联调，关注账号分钟额度。 [Actions 限制](https://docs.github.com/en/actions/reference/limits) · [使用范围](https://docs.github.com/en/site-policy/github-terms/github-terms-for-additional-products-and-features)

## 💓 5. 已经进了大厅，为什么一会儿又掉了？

这正是第一次公网联机时遇到的现象。玩家已经连接过，过一阵又断了。当时 Actions 还在运行，日志却只写进临时文件。**进程活着，只能证明这家店还开着，没法证明你那通电话还接着。** 当时没有完整的双端时间线，不能据此认定是中转、客户端还是服务端先断的。

旧客户端每两秒想发一次心跳，遇到业务请求占用 Busy 就等。心跳本身也占 Busy，等六秒未收到响应会走失败分支。服务端原先八秒无收包就满足清理条件，每五秒检查一次。现在把三件事分开看。

| 问题 | 当前处理 |
|---|---|
| 对方还听得见吗 | 常规心跳间隔 2 秒，慢回包时降低频率，最多 3 个在途探测。主链的正常推送、业务回复和成功心跳都能刷新收包时间 |
| 这一步棋到底下成了吗 | 普通业务等待上限 15 秒。请求悬挂时重新同步服务端棋谱，避免自动重复落子。初次握手仍有独立的 6 秒期限 |
| 这条连接还能用吗 | 主链连续 15 秒无回应触发客户端故障处理。服务端空闲阈值 30 秒、每 5 秒检查。底层明确断开可以更早触发 |

```mermaid
sequenceDiagram
    participant C as 客户端
    participant P as Playit
    participant G as Fantasy Gate
    C->>P: 提交第 17 手
    P->>G: 转发命令
    Note over C,G: 落子回复暂时未到
    C->>G: 经隧道独立发送心跳
    G-->>C: 主链回包刷新存活时间
    alt 权威回包到达
        G-->>C: 第 17 手已接受
    else 主链持续沉默或业务超时
        C->>G: 携带原身份重新握手
        G-->>C: 返回当前房间和权威棋谱
        Note over C,G: 先核对第 17 手，避免重复提交
    end
```

心跳像问“听得到吗”，落子回执回答“第 17 手算不算”。两句话解决的问题不同。哪怕对方一直喊“听得到”，我们也不能替裁判宣布这手棋已经生效。

### 🔁 掉线之后谁来接回这盘棋？

```mermaid
flowchart TD
  A[传输中断] --> B{主动离开或身份已失效}
  B -->|是| C[停止自动恢复]
  B -->|否| D{是否处于可恢复决斗}
  D -->|是| E[暂停预测并走决斗恢复流程]
  D -->|否| F[大厅或围棋按退避时间重连]
  F --> G{握手与原身份校验}
  G -->|临时失败且尚有次数| F
  G -->|令牌失效或次数耗尽| C
  G -->|成功| H[核对房间并同步棋谱或大厅状态]
  E --> I[核对房号 席位 决斗编号和权威帧]
  I --> J[继续对局]
  H --> J
```

大厅和围棋在已取得恢复凭据后，首次故障下一轮轮询就尝试，再失败就等 **1、2、4、8 秒**，后续间隔上限 8 秒，最多 8 次。每次握手本身也耗时。服务器断线后会移除匹配队列中的玩家，所以回到大厅要看是否仍在排队。玩家主动离开、换地址、原凭据失效都会影响恢复。

决斗沿用独立恢复路径，防止两个流程同时接管一名玩家。旧连接迟到的回复要先核对连接代次。恢复的前提是服务器仍保有可用的身份和房间。**关掉整台 Runner 再开，原来那一局未必还在。** [继续读第 09 课](服务端09-断线重连为什么要复查两份身份)

## 🔎 6. 真掉了，打开哪一页，搜哪几个字？

进入本次运行的 **server → 验证固定公网 UDP 映射，启动限时测试并显示玩家地址**。展开运行中的步骤，搜索 `[服务端]`。脚本逐行转发 Main 的标准输出与错误输出，保留程序时间和场景，过滤常见密钥文本及工作流控制字符。公开仓库的日志可能被其他人看到，测试请用昵称。下面是检索词和判读方法。

| 看到的文字 | 先查哪里 |
|---|---|
| 首次绑定模式 | 检查 Variables 中是否已有 PLAYIT_ENDPOINT。保存后新开一次任务 |
| 固定入口双向 UDP 验证超时 | 核对外部端口、本地 20000、UDP 类型、Agent 身份和 Proxy Protocol |
| Startup Complete SceneCount:5 | 再找 Outer KCPServer Listen，确认 Gate 也起来了 |
| [PVP/连接]、握手或恢复成功 | 记录时间、房间、会话号和身份，区分新建与恢复 |
| session timeout | Fantasy 的空闲检查触发。看同一时间附近的中断事件，框架检查器编号与业务会话号可能不同 |
| 连接中断/等待重连 | 当前绑定失效，找后续同一玩家的恢复记录 |
| 新连接接管 | 看旧会话与新会话。旧连接被先解绑，可能不会再出现单独的掉线通知 |
| Agent 已退出或服务端提前退出 | 看前面最后几行异常，以及任务是否被手动取消或到时 |

### 🧪 新手第一次怎么验收？

1. 两台设备尽量使用不同网络。先在一台登录，看服务端何时出现握手成功。再让另一台加入，核对两边房间和棋谱。
2. 在大厅停留一分钟，再下一手棋。默认日志不逐条打印心跳，**空屏时先看连接状态，再做一次有回执的操作**。
3. 测试局里短时断网再恢复。记下断网和恢复的时间，比较客户端的提示、服务器的会话接管与房间号。数秒波动可以由 KCP 自己恢复，未必出现第二次握手。
4. 主动退出后再观察一会儿。若还在自动接回，记录时间和页面。排查时一起提供客户端平台、步骤、房间号、日志片段，遮住任何凭据。

开发环境可以用 GM `围棋对战/连接服务器 203.0.113.25:17136 棋友`（替换示例地址），再查 `围棋对战/状态`。对应 RevMCP 的 `pvp.connect` 接收 endpoint、nickname，`pvp.state` 用空参数。看 connected、handshakePending、serverRetryCount、lastNetworkError 和 roomId。**历史错误可能在恢复后仍保留**，以当前连接和权威状态为准。

本案例有首次 Linux 预构建、Agent 在线、成功分配 UDP 隧道和玩家首次连接反馈。新版已完成 Unity 与服务端编译，跨网断流、双端恢复和实际延迟仍需在部署新版后记录。

[返回服务端目录](服务端) · [上一课：关房和慢回包怎样互不踩踏](服务端10-关房和慢回包怎样互不踩踏) · [服务端总结](服务端总结)
