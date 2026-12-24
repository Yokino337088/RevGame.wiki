# 📦 同一个版本怎样交付完整包和精简包

TapTap 和需要断网安装的玩家选 **Full**。它在本地准备全部资源，远征和主线离线可玩，服务器匹配仍需联网。选择 **Lite** 时，大厅、公共界面、远征和主线留在首包。第一次进入无尽、围棋或鸦鸦回忆时，界面先询问下载。围棋与决斗在匹配前一起准备。

```mermaid
flowchart TD
 A[核对源码和平台原包] --> B{首包选择}
 B -->|Full| F[保留全部 AB]
 B -->|Lite| L[核对签名目录并分离可选组]
 B -->|Both| F
 B -->|Both| L
 F --> C[Android 离线压缩或 Windows 交付]
 L --> C
 C --> D[核对包内文件和 Build ID]
 D --> E[Release 附件]
 L -->|远端版本不匹配| X[停止发行并保留原件]
```

在 [一键发布](https://github.com/Yokino337088/RevGame/actions/workflows/revgame-bundle-release.yml) 选择 **Both** 时，Android 和 Windows 各生成两种正式包及两种测试包。WebGL 只走原有网页流程。自动 AB 任务中的选项用于审计内置范围，资源分支始终保存完整的 Android 和 PC 分发文件。

## 🔍 如何看懂包体数字

本次核对的 Android 业务 AB 从 **120,576,155 字节**降到 **76,818,746 字节**，PC 从 **130,701,884 字节**降到 **84,710,903 字节**。两端各移出 26 个文件及其旁清单。数字来自离线压缩前的目录。签名 APK 大小由正式发布日志给出，包含引擎、原生库和其他文件。

[首批签名资源](https://github.com/Yokino337088/RevGame/tree/639cf52530a1b52f16e1e96a317bc5e3cb0b8be0) 已核对两平台目录签名和抽样文件 SHA-256。若下载失败，先检查游戏目录是否可写、GitHub 是否可达。开发包执行 `资源/分包状态`，在空闲大厅执行 `资源/管理分包` 可进入修复和清理界面。Windows 文件放在可执行文件旁的 `HotUpdate/PC`。Android 使用应用专属目录。清理后再次进入相应玩法需要联网。
