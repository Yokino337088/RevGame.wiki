# DeepSeek Key 怎样在三端加密保存

🔐 在九路围棋里打开 **DeepSeek Agent 设置**，输入 Key 和模型，再点 **保存并授权云端调用**。下次打开游戏，面板能恢复同一份授权。点 **关闭云端并清除 Key**，游戏先停止本次云端调用，再清掉设备或浏览器里保存的记录。安卓旧版曾经写明文文件，升级后会迁移已有配置。**三端保存的是同一份业务配置，各自交给实际运行平台提供的加密能力来保护。**

![Windows 编辑器真实设置面板，输入框显示隔离测试用的假 Key](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/deepseek-credential-storage/windows-fixture.png)

图中是 Windows 编辑器 Play 的真实设置面板。密码输入框用星号显示隔离测试用的假 Key，面板说明标明本机加密，并保留单独的清除按钮。固定响应测试期间没有向 DeepSeek 发送请求。

## 🔎 先查保存动作把 Key 交给了谁

**“没有调查，没有发言权”**。屏幕上出现星号，只能说明旁边的人看不到原文。保护存储得去查点击按钮之后的路径，再查实际写入的内容。这次从设置面板的保存事件追到 `PvpService.ConfigureSavedAgent`，再进 `PvpAgentSettingsStore`。沿旧代码走到最后，可以看到 Windows 已经调用系统 DPAPI，安卓写的是应用数据目录中的 `DeepSeekAgentSettings.txt`，网页则随当前页面消失。三个按钮看起来相同，重开后的结果却不同。 [保存与撤销入口](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L152)

🔍 **应用私有目录限制的是常规访问，明文文件仍然保留完整的 Key。** 例如备份带走了文件时，获得文件的人只需要文本编辑器。要验证改动，除了检查能否重新打开设置，还要检查保存内容、篡改后的读回、以及清除后再打开时的结果。测试必须使用独立假 Key，否则一次日志误打印或者一个测试槽写错，就可能让验证本身变成泄露或误删。

## 🛠 三端各自怎样保护数据

**“有矛盾存在就是不一律。”** 三端都把 Key、模型名和授权位一起编成版本化 JSON，因为恢复时这三项得来自同一次保存。平台可以分别保护这个 JSON，业务不需要为三端分别维护授权规则。下面的顺序也解释了为什么升级后的旧配置能照常使用。

- 🖥 Windows 延用当前 Windows 用户的 **DPAPI**。保存位置和密文格式沿用原有槽，已经加密的设置由原来的账号继续读取。写入 Prefs 的 Base64 字符串只是把系统生成的密文字节转成可保存的字符。Windows 用户身份和机器环境变化后，原来的密文可能无法解开。 [DPAPI 实现](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/PvpAgentSettingsStore.cs#L245)
- 🤖 Android 6.0 起用 **Android Keystore**（应用调用系统保管密钥的接口）直接生成 AES 密钥，AES-GCM 加密配置并验证密文完整性。加密时随机向量由系统产生，不同次保存拥有新的随机向量。对项目仍支持的 Android 5.1，用 Keystore 的 RSA 公钥包裹一次性 AES 密钥，旧设备的长期私钥仍留在系统里。操作系统升级后按密文版本读取，下一次保存会选择新系统支持的路径。 [Android 加密和版本处理](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/PvpAgentSettingsStore.Android.cs#L73)
- 🌐 WebGL 在安全上下文调用 **Web Crypto**，随机生成 AES-GCM 密钥和随机向量。密钥以浏览器认得的 `CryptoKey` 对象和密文一起由 **IndexedDB**（浏览器本地数据库）保存，普通导出 API 无法导出密钥材料。事务是一份数据库操作的完整提交，写入完成后弹窗才显示保存成功。同一个站点下的游戏目录和预览目录使用不同的记录名。清理网站数据、换浏览器或换站点后，需要重新填写。能够在同源页面执行的恶意脚本仍可能请求解密，所以网页这一层保护的是持久记录，网站自身仍需要控制可执行脚本。 [浏览器加密与事务](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/Plugins/RevGameCore/WebGL/RevGameBrowser.jslib#L47)

## 🔄 先提交密文，再删除安卓旧文件

```mermaid
flowchart TD
    A["PvpAgentSettingsStore.Load"] --> B{"已有加密记录？"}
    B -->|有| C["校验、解密并清理残留旧文件"]
    B -->|无| D{"旧安卓文件是否有效并已授权？"}
    D -->|是| E["Save 写入平台密文"]
    E -->|提交成功| F["删除正式和临时明文"]
    F --> G["PvpService 发布恢复的授权"]
    C --> G
    D -->|无记录| H["保持关闭"]
    E -->|写入失败| H
```

🧩 读迁移代码时，先看 `Exchange("load", slot, "")`。它读取密文并交给当前平台解密。**只有平台槽没有记录时**，下一行才考虑读旧安卓 TXT。旧文件先检查尺寸，再通过 `Decode` 校验版本、Key、模型和授权状态。解码完成后调用 `Save`，先等待 `Exchange("save", ...)` 返回，随后执行 `ClearLegacyAndroid`。这保证游戏在完成新记录持久化之后才丢弃旧来源。若应用在写成密文之后退出，下一次读取会优先用密文，并顺手删除残留旧文件。 [平台迁移与删除顺序](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/PvpAgentSettingsStore.cs#L37)

🧯 切回服务层，保存点击先检查并建立候选设置，存储完成后才调用 `ConfigureAgent` 发布授权。恢复期间面板等待读取完成，避免使用迟到的结果覆盖正在编辑的输入。清除则先执行 `ConfigureAgent("", ... , false)` 取消在途请求，再等平台删除。Android 清除时先移除旧文件，避免重启重新迁移。随后删除密文和系统里的槽密钥。浏览器清除掉同一个事务记录里的密钥和密文。若删除失败，界面会提示本次云端已关闭、持久清除失败。 [授权状态变更](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Services/Pvp/PvpService.Agent.cs#L152) · [旧来源清除](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Agent/PvpAgentSettingsStore.cs#L79)

## 🧪 怎样证明保存、恢复、篡改和清除

**“要揭露矛盾，解决矛盾。”** 用坏数据验证拒绝，用正常数据验证恢复。测试入口只生成假 Key 和独立槽，返回布尔结果，测试日志里无需放入 Key、密文或原始响应。

1. 🎮 在开发态 Play 打开 GM 面板，执行 `测试/围棋/pvp.agent-storage-prepare`。三条命令均无参数。查询 `测试/跨帧状态`，等 `done=true`，再确认 `success=true` 以及 `result.prepared=true`。这一步写入并替换隔离记录。Android 路径还会先造旧版文件，迁移后同时检查正式和临时文件已删除。
2. 🔁 退出再进入 Play，或者在对应开发 Player 中重启应用、在网页中刷新，再执行 `测试/围棋/pvp.agent-storage-verify`。终态应有 `passed=true` 和 `cleaned=true`。原生端还应有 `tamperRejected=true`。该用例重读隔离槽、核对替换后的模型、清除并重读。中断时用 `测试/围棋/pvp.agent-storage-clear` 复位。
3. 📋 Windows 在 Unity 2022.3.15f1c1 的两次 Play 中完成假 Key 的加密写入、跨 Play 恢复、密文篡改拒绝与清除。Edge 在本机安全上下文中运行项目实际浏览器桥，验证页面刷新、目录隔离、重新保存后的随机向量和密文变化、不可导出密钥、篡改拒绝与删除。Android 和 WebGL 的 C# 凭据代码分别以目标编译符号核过；Android 未连真机，Edge 验证的是浏览器桥，完整 WebGL Player 仍需随发布包复验。 [测试夹具与断言](https://github.com/Yokino337088/RevGame/blob/ed379054ac96aa23c0c91bdfd0358125ae04a2ad/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Pvp/PvpAgentChecks.cs#L20)

🔎 排错时可以从提示缩小范围。安卓旧文件还在，就先区分旧记录解码失败和新密文写入失败，再看旧文件是否在下次启动清掉。浏览器刷新后没恢复，先核对打开的地址是否仍在同一站点和发布目录，浏览器是否允许该站点使用持久存储。如果保存时就报失败，检查安全上下文和数据库事务，然后再做重启测试。这样能区分加密、数据库写入、读取和发布授权四个阶段。验证失败分支时也只操作测试槽，测试结束再查第二次读取，确保恢复出来的是关闭状态。

🧪 Windows 测试还复跑了 Agent 的固定响应闭环，覆盖权限检查、取消、非法输出和本地落子回退。编辑器 Console 另有 Burst 初始化错误，凭据用例的断言与清理均完成。对于 Android，要用目标发布包确认 Java 与 Unity 的桥接及 Keystore 行为，尤其要分别验证 Android 5.1 的包裹分支和新版系统的直接 AES 分支。

🔧 把这套方法移到其他凭据时，先选平台密钥的归属，再把业务授权的生效时刻绑到持久提交回执。最后用一个隔离槽跑四次观察：保存看密文，重启看恢复，破坏看拒绝，清除看重启为空。有旧明文时，还要单独模拟应用退出或写入失败，确认旧来源不会丢失，也不会在清除后重新成为有效配置。遇到失败，先查对应的系统密钥或数据库提交状态，再查业务是否发布授权。

[返回跨平台适配](https://github.com/Yokino337088/RevGame/wiki/%E8%B7%A8%E5%B9%B3%E5%8F%B0%E9%80%82%E9%85%8D)
