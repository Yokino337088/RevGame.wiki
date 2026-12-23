🌐 **【人话版摘要】**

## 🎮 核心问题：朋友在另一座城市，怎样让他只填一行地址就能和你下一盘棋？

你把本机联调成功的地址 `127.0.0.1:20000` 发给朋友。他很认真地输入，然后，一脸认真地连到了他自己。**朋友在游戏里填 127.0.0.1，游戏就会去找朋友自己的电脑。**

☁️ **GitHub Actions 提供临时电脑，Playit 提供朋友能连的公网地址。** 每次开服，GitHub 都可能换一台 Linux 电脑。我们让这台电脑主动连上 Playit，朋友只需在游戏里填 **公网 IPv4:外部端口**，不用安装任何转发软件。

🐳 **Docker 负责在新电脑上自动启动 Playit 的转发程序（Agent）。** 镜像带着 Alpine 的工具、证书和程序，**容器与游戏共用 GitHub 这台虚拟机的 Linux 内核**。游戏用 **.NET 自包含发布**把执行 C# 代码所需的运行时随游戏一起带上，能在这台 Linux 电脑上直接启动。在 Windows 本机用 Docker Desktop 的 WSL 2 后端时，容器共享本机轻量虚拟机里的 Linux 内核。

🎮 第一次先让 Agent 上线，建好转发通道（隧道）并保存公网地址。以后直接[手动开服](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-playit.yml)，等日志打印出可连接的地址，再叫朋友进来。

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
  subgraph R["GitHub Actions 临时 Linux 电脑"]
    subgraph DockerBox["Docker 容器"]
      D["Playit Agent<br/>转发数据"]
    end
    subgraph GameBox["Linux 直接运行的 RevGame 服务端"]
      E["Fantasy Gate<br/>接收玩家消息"] <--> G["围棋与决斗逻辑<br/>判断落子并更新棋局"]
    end
    D <-->|"本机 UDP 127.0.0.1:20000"| E
  end
  P <-->|Agent 主动建立的双向隧道| D
  style P fill:#fff0ce,stroke:#d97706,color:#713400
  style D fill:#dceaff,stroke:#2563eb,color:#172554
  style E fill:#dcfce7,stroke:#16a34a,color:#14532d
```

⚫ **跟着一手黑棋走一遍。** 朋友点击棋盘，游戏把落子请求发到示例公网端口 **17136**。Playit 把消息送到容器里的 Agent，Agent 再转给本机 **20000** 端口。只有游戏服务端知道该谁下、这一步是否合法。判定完成后，双方沿各自的连接收到结果。

📍 这里用教学保留地址举例，实际填写自己控制台下发的地址。服务端监听 `0.0.0.0` 表示接收本机所有 IPv4 网卡的流量，Agent 可以通过回环地址访问它。内部 TCP 11002～11006 用于服务器自己通信，只留在本机。

我们选 Playit，是因为这次要求朋友打开游戏就能加入。虚拟局域网方案通常要求参与者加入同一个网络，普通网页隧道又只解决 HTTP 等流量。这里直接选 **Custom UDP**。浏览器 WebGL 还需要支持它的独立传输方案。 [Playit 免费套餐](https://playit.gg/pricing) · [GitHub 网络说明](https://docs.github.com/en/actions/how-tos/manage-runners/github-hosted-runners/connect-to-a-private-network/connect-with-wireguard)

## 🧰 2. 准备两样东西：能管理的仓库和 Playit 账号

先确认自己能在目标仓库运行 Actions，能在 Settings 管理 Secrets 和 Variables。使用自己的 Fork 时，把下文链接中的仓库所有者换成自己，打开 Actions 并按页面启用工作流，选择 **main**。仓库中应包含以下两份文件和它们引用的服务端、共享规则、原生库源码。

- [工作流 revgame-playit.yml](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-playit.yml) 决定用哪台机器、何时预构建、何时开服。
- [启动脚本 revgame_playit.py](https://github.com/Yokino337088/RevGame/blob/main/.github/scripts/revgame_playit.py) 负责连接 Playit、验证公网路径、启动 Main、监控和收尾。

迁移自己的游戏时，先把构建命令、监听端口、启动命令和就绪日志四处换成自己项目的值。比如自己的服务只打印 `Ready`，照搬五场景检查就会一直等到超时。若游戏使用 TCP，要重新确认服务商支持的协议和套餐。

### 🐳 在 Playit 选 Docker

注册并登录 [Playit](https://playit.gg/)，进入 **Agents → Add Agent**。看到三个选项时，先看**谁来启动 Agent**。即使游戏直接跑在 Linux 上，转发程序也可以单独放进 Docker。

| 页面选项 | 什么时候选 | 谁来启动 Agent |
|---|---|---|
| **Your computer** | 在自己的 Windows、Mac 或 Linux 电脑上开服，想直接安装运行 | 你或自己的脚本直接启动客户端 |
| **Docker** | 像本项目一样，每次都可能拿到一台新电脑，希望自动启动同一版本 | 工作流调用 Docker 启动容器 |
| **Hosting provider or app** | 使用 Squid Servers 等已集成 Playit、能接收配置码的应用 | 把配置码交给该应用，由它完成接入 |

☁️ **GitHub 提供云电脑，为什么不选第三项？** 第三项需要有应用接收 Playit 配置码。我们的开服脚本读取的是 Agent 密钥。第一项也能做自动化，但要自己处理 Linux 客户端的下载、版本和进程管理。沿用本项目脚本就选 **Docker**，名字可以叫 `RevGame_Server`。

![Playit 首次配置选择中间的 Docker](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/revgame-playit/docker.png)

看到 **Waiting for your playit agent** 先停一下。页面每隔几秒刷新一次，此时云端还没有人来敲门。复制 Docker 命令中 `SECRET_KEY=` 后面的值，到仓库填第一项配置。**密钥只交给 GitHub Secrets**。截图演示时遮住完整命令，泄露后在 Playit 撤销旧凭据并更新 Secret。

| 保存位置 | 名称 | 值与时机 |
|---|---|---|
| [Settings → Secrets and variables → Actions → Secrets](https://github.com/Yokino337088/RevGame/settings/secrets/actions) | `PLAYIT_SECRET_KEY` | 点 New repository secret，粘贴 Agent 密钥本身 |
| [同页 Variables](https://github.com/Yokino337088/RevGame/settings/variables/actions) | `PLAYIT_ENDPOINT` | 第一次先留空，拿到隧道后再点 New repository variable 填公网 IPv4:端口 |

### 📦 上次的电脑都回收了，这次怎么认出同一个 Agent？

🐳 [Docker](https://docs.docker.com/get-started/docker-concepts/the-basics/what-is-a-container/) 是把程序和运行依赖打包、再按这个包启动程序的工具。用 Unity 来类比，**镜像相当于 Prefab，容器像用它创建的实例**。Playit 已经做好了镜像，脚本用 SHA-256 摘要指定具体版本。每次运行 `docker run` 都能从同一份模板创建新容器，结束时再删除它。

🔑 **镜像决定跑哪个版本，密钥决定以谁的身份上线。** 脚本用 `-e SECRET_KEY` 把 GitHub 保存的密钥交给新容器。只要原来的 Agent 和隧道配置还在，新电脑就能沿用原来的入口。玩家只需要公网地址，密钥留在开服端。

🔌 **容器怎么找到外面的游戏？** 默认网络隔离下，容器里的 `127.0.0.1` 只指向容器自己。脚本用 `--network host` 让 Agent 共享这台 Linux 电脑的网络，所以图里的 `127.0.0.1:20000` 能到达同机的游戏服务端。

### 🐣 先有鸡还是先有蛋？第一次只让 Agent 上线

Playit 在等 Agent 上线，开服脚本又想知道公网地址。如果两边都坚持“您先请”，这一盘就要下到明年了。项目专门准备了**首次绑定模式**。

```mermaid
flowchart TD
  A[创建 Docker Agent] --> B[保存密钥]
  B --> C[手动运行 main]
  C --> R[新电脑用 Docker 启动 Agent 并传入密钥]
  R --> D{本次运行读到了 PLAYIT_ENDPOINT 吗}
  D -->|空| E[只启动 Agent 等待最多 10 分钟]
  E --> F[看到 Online 后创建 UDP 隧道]
  F --> G[把公网 IPv4 和端口保存为变量]
  G --> H[取消绑定任务或等它结束]
  H --> I[重新点击 Run workflow]
  I --> R
  D -->|已填| J{公网 UDP 双向验证通过吗}
  J -->|否| K[清理容器并检查地址和隧道配置]
  J -->|是| L[启动游戏并等待就绪日志]
```

🟢 **绿点只说明 Agent 在线。** 首次运行读到的公网地址为空，脚本只等你建隧道。中途保存变量也要重新运行，下一次任务才会读取新地址。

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
  H -->|否| J[用 Docker 启动 Playit Agent]
  I --> J
  J --> K{固定公网 UDP 双向验证}
  K -->|失败| L[报错并释放容器]
  K -->|成功| M[释放探测端口并启动 Main]
  M --> N{五场景和 KCP 监听就绪}
  N -->|失败| L
  N -->|成功| O[打印地址并接受玩家连接]
  O --> P[到时或取消后停止游戏并删除容器]
  style D fill:#dcfce7,stroke:#16a34a,color:#14532d
  style K fill:#fff0ce,stroke:#d97706,color:#713400
```

### 📦 为什么一台刚借来的电脑会有我们编好的程序？

服务端、C++ 内核、共享围棋或决斗规则、部署工作流有更新时，推送 main 会预构建 Linux 程序。**推送只备货，手动才开门。** 工作流把各目录的 Git 对象标识组成缓存键，输入变化就重新编译。命中缓存的机器仍需恢复文件和获取 Agent 镜像。缓存过期或被清理，下次会重新构建。

项目第一次预构建记录的压缩缓存是 **50,328,031 字节，约 48 MiB**。这是当时的数值。包里有 Main、.NET 运行时、Fantasy.config、Hotfix.dll、Hotfix.pdb 和 libRevGameCore.so。只复制一个 Main，程序可能找不到热更程序集。 [首次预构建记录](https://github.com/Yokino337088/RevGame/actions/runs/51091892417) · [仓库缓存](https://github.com/Yokino337088/RevGame/actions/caches)

### 🧳 什么是 .NET 自包含发布？既然能带上运行环境，为什么还用 Docker？

🎮 假设把 RevGame 服务端复制到一台刚装好的 Linux 电脑上，里面没有 .NET。我们用 C# 写的程序需要一套负责执行代码、管理内存的程序，叫 **.NET 运行时**。这套东西从哪里来？

- 🖥️ **依赖框架发布**时，目标电脑要先装好兼容的 .NET 运行时。缺了它，游戏连第一条启动日志都可能打不出来。
- 📦 **自包含发布**时，发布工具把所需的 .NET 运行时和游戏一起放进发布目录。把整套文件带到兼容的电脑上，就可以直接启动 `./Main`。代价是发布目录通常更大，更新随包携带的运行时也要重新发布。

🔍 在[项目工作流](https://github.com/Yokino337088/RevGame/blob/main/.github/workflows/revgame-playit.yml)里，`-r linux-x64` 选定系统和处理器架构，`--self-contained true` 带上 .NET 运行时，`-p:PublishSingleFile=false` 保留多个文件。**自包含回答“带不带运行时”，单文件回答“打成几个文件”。** 构建时仍要用 .NET SDK（开发工具），运行这份成品的机器无需另装 .NET。[微软发布方式说明](https://learn.microsoft.com/zh-cn/dotnet/core/deploying/)

**看发布目录里的两个文件，就知道“自包含”包到哪一层。** `libcoreclr.so` 是随 .NET 发布的运行时核心库。`libRevGameCore.so` 是项目自己的 C++ 原生库，工作流还要用 CMake 单独编译，再复制进同一个目录。即使前者齐全，漏掉后者，项目的启动文件检查照样过不了。

```mermaid
flowchart TD
  A["C# 服务端"] -->|"dotnet publish 自包含发布"| B["Main、游戏程序集和 .NET 运行时"]
  C["C++ 源码"] -->|"CMake 编译"| D["libRevGameCore.so"]
  B --> E["完整的 .linux-server 发布目录"]
  D --> E
  E -->|"当前做法"| F["直接启动 Main<br/>使用主机提供的系统库"]
  E -->|"也可以继续封装"| G["自制游戏镜像<br/>加入所需系统库和启动命令"]
  G --> H["Docker 启动游戏容器"]
  F --> I["使用 Linux 主机内核"]
  H --> I
```

🐳 **两种做法可以叠加。** 沿左边走，换机器时要确认主机上的系统库能支持游戏。沿右边走，可以把已验证的系统库和启动命令也固定在镜像里，减少“同一份游戏在甲机器能跑、乙机器却缺库”的问题。容器仍共享主机内核，也要匹配处理器架构。Docker 还可以用带 .NET 运行时的基础镜像来运行依赖框架发布的游戏。

### 📡 Playit 官方镜像已经带好依赖了吗？能省掉哪些配置？

**带好了运行 Agent 所需的程序和基础文件。** 官方已经替我们完成了准备工作。核对本项目锁定的 [Playit 官方镜像](https://github.com/playit-cloud/playit-agent/pkgs/container/playit-agent)（摘要开头 `sha256:aa410c5b`）的 Linux x64 构建记录，可以看到下面这些内容。[对应版本的构建配方](https://github.com/playit-cloud/playit-agent/blob/d835dac9c30ed3d205bac3e09a854f1b92e201aa/Dockerfile)

| 镜像里有什么 | 每次换电脑时省掉什么 |
|---|---|
| Alpine Linux 用户空间文件和常用工具 | 不用自己为 Agent 拼装基础文件和脚本运行环境 |
| CA 根证书包 | 不用单独给容器安装验证服务器证书所需的根证书 |
| 编译好的 `playitd` 和启动脚本 | 不用自己编译、摆放程序文件或编写容器入口脚本 |

🔑 **镜像解决“程序怎样跑起来”，你的配置决定“它替谁转发、转到哪里”。** Runner 仍需能运行 Docker。第一次要保存 Agent 密钥、创建 UDP 隧道、指定本地目标并记录公网地址。以后开服由脚本传入密钥，新电脑就能复用这些配置。玩家电脑不用安装 Docker。

⏱️ **省下的是反复配置和排查环境的工夫。** 新机器首次拉取镜像也要花时间，直接下载现成的 Agent 程序同样可以很快。这里没有做两种方式的耗时对测。选官方镜像的好处是整套准备工作可以重复使用。

### 🐧 镜像里有 Alpine，为什么还要共享 Ubuntu 的内核？

**把 Alpine 安装到一台电脑上，和把 Alpine 的一套文件放进镜像里，是两件事。** 前者要引导电脑启动自己的内核。后者让程序打开文件时，能找到它熟悉的工具和库。Playit 镜像采用后者。

想象你在电脑上双击一个程序。屏幕上看到的程序、它读取的配置和调用的库，属于**用户空间**。程序想读硬盘、申请内存、收发网络数据，还要请**内核**帮忙。内核是操作系统中负责管理这些资源的核心。程序向内核提出请求的标准方式叫**系统调用**。

📦 放回这次开服就很好分辨。启动脚本要找 `/bin/sh` 来执行命令，就从镜像提供的 Alpine 文件里找。等 `playitd` 要把落子消息发给游戏，它会向**已经在运行的 Linux 内核**请求发送数据。Docker 启动了程序，整个过程只需 Runner 开机时启动的那一份内核。

```mermaid
flowchart TB
  subgraph VM["GitHub 提供的 Ubuntu 24.04 虚拟机（Runner）"]
    subgraph CT["Docker 容器"]
      A["Alpine 文件里的 /bin/sh"] -->|执行启动脚本| B["Playit Agent"]
    end
    B <-->|"收发 UDP 数据"| K["Runner 的 Linux 内核<br/>负责本机网络传输"]
    K <-->|"UDP 20000 收发消息"| M["直接在 Ubuntu 上运行的 RevGame Main"]
    M -->|提交回包| K
    K -->|交回 Agent| B
  end
  P["Playit 公网中转节点"] <-->|隧道| B
  style K fill:#fff0ce,stroke:#d97706,color:#713400
```

⚫ **跟着一次落子看图。** Agent 收到消息，请内核把它送到 `127.0.0.1:20000`。内核把数据交给 Main，游戏判断这步棋能不能下，再沿反方向回包。图中只有一个内核，判断棋局的是 Main。

🔌 **共享内核和共享网络是两个不同的问题。** 同一个内核可以给不同容器各自划出一套网络环境，各有自己的 `127.0.0.1`。本项目特意用了 `--network host`，Agent 才能通过本机地址找到 Runner 上的 Main。去掉这个参数，内核仍然共享，本机地址的指向却可能变了。

### 🖥️ Docker 和虚拟机到底差在哪一步？

看同一台物理机上运行两份程序时，**要启动几份内核**。下面把两种部署方式分开画，方便数清楚。

```mermaid
flowchart TB
  subgraph CTs["一台 Linux 主机开两个普通容器"]
    direction TB
    A["容器 A<br/>Alpine 文件和程序"] --> K["同一个 Linux 内核"]
    B["容器 B<br/>Ubuntu 文件和程序"] --> K
    K --> H["主机硬件"]
  end
  subgraph VMs["一台物理机开两台虚拟机"]
    direction TB
    C["虚拟机 A 的程序"] --> X["虚拟机 A 的内核"]
    D["虚拟机 B 的程序"] --> Y["虚拟机 B 的内核"]
    X --> V["虚拟化层提供虚拟 CPU、内存和网卡"]
    Y --> V
    V --> W["物理机硬件"]
  end
  style K fill:#fff0ce,stroke:#d97706,color:#713400
  style X fill:#fff0ce,stroke:#d97706,color:#713400
  style Y fill:#fff0ce,stroke:#d97706,color:#713400
```

🔍 **数黄色方块。** 两个普通容器里的程序向同一份内核请求资源。两台虚拟机各自开机，分别启动自己的内核。哪怕两台都装同一版本的 Ubuntu，运行中的内核也有两份。

| 你想做什么 | 普通 Linux 容器 | 虚拟机 |
|---|---|---|
| 再开一份服务 | 在现有内核上启动进程，通常启动更快、额外内存更少 | 新开一台虚拟机要引导操作系统，通常开销更大 |
| 换掉运行环境 | 可以换工具和系统库。程序需要主机缺少的内核功能时，单换镜像解决不了 | 可以给虚拟机安装另一版内核，甚至换操作系统 |
| 隔开两份程序 | 同一个内核负责限制各进程能看到和使用的资源 | 每台都有自己的内核，虚拟化层提供的隔离通常更强 |

☁️ **RevGame 同时用到了两者。** [GitHub 提供的标准 Runner](https://docs.github.com/en/actions/concepts/runners/github-hosted-runners) 是一台临时虚拟机。它对外是 GitHub 云端的一台虚拟电脑，对内又是 Docker 的宿主机。开服时虚拟机已经启动，运行 Playit 无需再开一台电脑。[Docker 官方对照说明](https://docs.docker.com/learn/content/what-is-a-container/)

### 🪟 Windows 怎么跑 Linux 镜像？WSL 2 在哪里帮上忙？

你在 Windows 的 PowerShell 里输入 `docker run`，屏幕上马上出现 Linux 程序的输出。看起来像是 Windows 直接运行了它。其实，**敲命令的地方和执行程序的地方可以不同**。就像你在 Windows 浏览器里点 GitHub Actions 的开服按钮，真正跑游戏的是云端的 Linux 电脑。

🐧 **WSL 2（适用于 Linux 的 Windows 子系统第二版）让你在本机也有一份真正运行的 Linux 内核。** Windows 用虚拟化技术在后台管理一台轻量虚拟机，Linux 内核运行在里面。你不必重启电脑切换系统，也不用为每个容器手动安装一台虚拟机。Windows 应用继续使用 Windows 内核，Linux 容器共享虚拟机里的 Linux 内核。

下面以 **Docker Desktop 选择 WSL 2 后端、运行 Linux 容器**为例。后端就是接到命令后，真正负责运行容器的那一侧。

```mermaid
flowchart TB
  subgraph PC["你的 Windows 电脑"]
    A["PowerShell 中的 Docker 客户端"] -->|发送启动请求| B["Docker Desktop"]
    B -->|转交请求| E
    subgraph VM["WSL 2 管理的轻量虚拟机"]
      E["Linux 里的 Docker 引擎"]
      E -->|启动| C["Playit 容器里的 Agent"]
      E -->|启动| D["另一个 Linux 容器里的程序"]
      C -->|收发网络数据| K["同一份 Linux 内核"]
      D -->|读写文件| K
    end
    W["Windows 原生程序"] -->|请求系统服务| N["Windows 内核"]
  end
  style K fill:#fff0ce,stroke:#d97706,color:#713400
  style N fill:#dceaff,stroke:#2563eb,color:#172554
```

🔍 **沿图分两步看。** 启动时，Windows 端的 Docker 客户端把请求交给 Docker Desktop，Linux 里的 Docker 引擎根据镜像创建容器。运行时，Agent 发出一个 UDP 包，处理它的系统调用的是黄色的 Linux 内核。PowerShell 能显示日志，是因为 Docker 把输出传了回来。

| 同一个 Playit 镜像 | Windows 本机用 WSL 2 | RevGame 的 GitHub Actions |
|---|---|---|
| 谁发起启动请求 | 你在 PowerShell 里运行 Docker 命令 | 开服脚本调用 Docker |
| Linux 内核从哪里来 | WSL 2 管理的轻量虚拟机 | GitHub 分配的 Ubuntu Runner 自己已有 |
| 镜像提供什么 | Alpine 文件、证书、Agent 和启动脚本 | 同一套文件和程序 |
| 需要 WSL 2 吗 | 这条运行路径需要 | 不需要，Runner 已经运行 Linux |

### 🔬 怎么亲眼看到镜像和内核来自不同地方？

在使用本机 WSL 2 后端的 Docker Desktop 上切到 Linux 容器模式，打开 PowerShell。下面用小型 Alpine 镜像演示，**无需 Playit 密钥，也不会启动游戏**。第一次执行可能需要下载镜像。

```powershell
docker run --rm alpine cat /etc/os-release
docker run --rm alpine uname -s
docker run --rm alpine uname -r
```

- 📂 第一条读镜像里的文件，能看到 **Alpine Linux**，说明容器里是哪套用户空间。
- 🐧 第二条问正在运行的内核叫什么，预期是 **Linux**。第三条读取内核版本，在微软提供的标准 WSL 2 内核上通常能看到 `microsoft` 或 `WSL2` 字样，具体版本随环境变化。
- 🧹 每条命令结束后，`--rm` 都会删除这次创建的容器，下载的镜像会留在本机。把命令里的 `alpine` 换成 `ubuntu` 再试，同一引擎、同一内核下，**发行版名称会变，内核版本保持相同**。

💡 **需要先装 Ubuntu 吗？** 不需要。Docker Desktop 使用自己的 `docker-desktop` WSL 发行版。给个人安装的 Ubuntu 打开 WSL 集成，只是让你也能从那个终端操作 Docker。WSL 1 没有这份真实的 Linux 内核。Windows 上也可以选用 Docker Desktop 的 Hyper-V 后端，换一种方式提供 Linux 虚拟机。

📚 [微软对 WSL 1 和 WSL 2 的比较](https://learn.microsoft.com/zh-cn/windows/wsl/compare-versions) · [Docker Desktop 的 WSL 2 后端](https://docs.docker.com/desktop/features/wsl/) · [Windows 后端选项](https://docs.docker.com/desktop/setup/install/windows-install/)

### 🐳 为什么只把 Playit 放进 Docker，游戏服务端也能放进去吗？

**能。** 先看换一台电脑开服时，两个程序各自已经准备好了什么。

- 📡 **Playit 已经提供官方镜像。** 我们选好版本、传入密钥就能启动 Agent，省去了自己下载和管理客户端的步骤。
- 🎮 **RevGame 已经有一套可直接运行的 Linux 文件。** 工作流用 `--self-contained true` 把 .NET 运行时一起带上，再配齐热更文件和原生库。脚本进入 `.linux-server` 目录执行 `./Main`，就能直接读日志、等游戏就绪、到点停服。自包含仍然要求机器的系统库和 CPU 架构兼容。

💡 对这台用完就回收的 Linux 电脑，**当前方案已经能自动开服**。如果再做游戏镜像，最值得问的是，除了这台电脑，还有多少地方要运行同一版游戏、复现同一套环境？

```mermaid
flowchart TB
  Q["Playit 公网入口（下方两种部署任选一种）"]
  Q -->|当前方案| A["容器里的 Agent<br/>共享主机网络"]
  Q -->|可选方案| B["容器里的 Agent<br/>共享主机网络"]
  A -->|"127.0.0.1:20000 UDP"| C["Linux 主机直接运行 Main"]
  B -->|"127.0.0.1:20000 UDP"| D["主机将 UDP 20000 转到游戏容器"]
  D --> E["独立游戏容器里的 Main<br/>监听 0.0.0.0:20000"]
  style C fill:#dcfce7,stroke:#16a34a,color:#14532d
  style E fill:#dceaff,stroke:#2563eb,color:#172554
```

🔌 **图中两条路只选一条，玩家填的地址可以不变。** 左边由 Main 直接接收本机数据。右边让 Agent 保留现有网络设置，游戏单独用一个容器，启动游戏时用 `-p 127.0.0.1:20000:20000/udp` 把主机回环端口转给容器。两个程序可以各自升级和重启。若改为让两个容器接入同一个 Docker 桥接网络，Agent 里的 `127.0.0.1` 就找不到隔壁的游戏，必须重新配置转发目标和探测路径。[Docker 端口发布说明](https://docs.docker.com/engine/network/port-publishing/)

| 开服时关心的事 | 只把 Agent 放进 Docker（当前） | Agent 和游戏各用一个容器（可选） |
|---|---|---|
| 更新一版游戏 | 恢复或重新构建发布目录，步骤少 | 还要制作并维护游戏镜像。跨机器复用时要分发镜像 |
| 换机器遇到缺库 | 需要排查主机的系统库，尤其是原生决斗库的依赖 | 可以把所需系统库固定在镜像里，更容易复现测试环境 |
| 查启动失败 | 脚本直接读取 Main 日志和退出码 | 要接入容器日志、退出状态和停止命令，仍需检查游戏是否就绪 |
| 回退到昨天的版本 | 要找回对应发布目录，或从旧源码重建 | 保留旧镜像就能按版本重新启动，存档和数据库兼容性仍要单独检查 |

🧪 **迁移时最容易漏掉的是端口交接。** 当前脚本先临时占用 UDP 20000 做公网往返测试，成功后释放端口，再启动 Main。按右图改造，也要等探测结束才发布游戏容器端口，否则会争用同一个端口。探测通过只证明数据能到主机，仍要等游戏就绪并验证玩家能进大厅。

🎯 **临时约朋友下一盘，保留当前方案。** 如果以后要让开发机、测试服和多台云服务器运行同一版服务端，或经常遇到换机器就缺库、需要快速回退的情况，再考虑独立游戏镜像。两种方案都经过同一个 Playit 中转节点，单靠容器化不能判断延迟或开服速度会改善。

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
