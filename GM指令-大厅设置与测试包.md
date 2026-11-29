🏠 **测试包刚开时先查 `测试包/开放状态`**。安卓、Windows 和 WebGL 测试包的 `testPlayer` 应该为真，远征可选到第六章。插画用位图表示（一个章节对应一个开关位），`unlockedMemories=63` 表示六张都能打开。真实通关另看 `clearedMemories`。

🔊 查游戏声音先执行 `RevGame/声音查询`，调过设置后用同一条命令复查。窗口模式先看 `画面/窗口状态`，`available=true` 时可以输入 `true` 或 `false` 给 `画面/设置全屏`，等 `switching` 变回 `false`。

## 📋 指令表

| 完整指令 | 参数顺序 | 用途 |
| --- | --- | --- |
| `测试包/开放状态` | — | 读取测试标记、远征章节、插画位图和续篇开放情况 |
| `大厅/场景状态` | — | 只读StartScene小屋、鸦鸦Renderer/Animator与UI旧背景残留 |
| `RevGame/流程状态` | — | 只读JSON：请求accepted后等待transitioning=false并核对screen/blocked/error |
| `RevGame/返回主界面` | — | 退出当前域并返回主界面 |
| `RevGame/打开选关` | — | 主界面进入选关 |
| `RevGame/返回选关首页` | — | 与选关页返回按钮一致 |
| `RevGame/声音查询` | — | 读取玩家BGM音量、静音与设置面板状态 |
| `RevGame/声音设置` | 以指令用途和默认参数为准 | 打开玩家声音设置面板，accepted表示已接受异步加载 |
| `RevGame/BGM音量` | — | 设置玩家BGM音量百分比0～100；保存并立即生效 |
| `画面/窗口状态` | — | 读取窗口或屏幕像素、全屏和切换状态 |
| `画面/设置全屏` | 全屏&#124;开关(默认 true) | 在支持的桌面包切换全屏或窗口，稍后查看窗口状态 |
| `RevGame/面板` | — | 只读：当前打开的业务面板名，逗号分隔；都没开返回 none |
| `RevGame/玩家操作目录` | — | 只读：当前版本全部人工动作与GM映射 |
| `RevGame/退出游戏` | — | 与首页退出按钮一致；结束本次Play或Player |

↩️ [返回《GM指令对照表》](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4%E5%AF%B9%E7%85%A7%E8%A1%A8)
