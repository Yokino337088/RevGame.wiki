🤖 **让 AI 做 Shader，最好先说清画什么、拿什么算、用什么画面证明成功。** 颜色、UV、时间这类输入容易固定，输出能马上在 Game 窗口对照。一个局部特效很适合小步迭代。

## 🧰 从已经跑过的配方开做

在 RevGame 工作区点名 `$revolution-ta`，也可以从 Revolution 插件中选该 Skill（供 AI 跟着做的一套步骤和案例）。它把材质、贴图、分包与踩坑整理成了索引。用 `rev_discover` 查当前工具，再用 `material.inspect` 查材质。移到别的项目时，沿这套顺序重新核对资产路径、管线和可用工具。 [RevGame 内置 Skill](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/.codex/skills/revolution-ta/SKILL.md) · [案例索引](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/.codex/skills/revolution-ta/references/revgame-cases.md)

🎛️ **调现成参数、用 Shader Graph 连节点、让 AI 写或改 HLSL，都能做出效果。** 小范围的 GPU 计算可以单独看结果。接到真实游戏，还要处理材质实例、C# 时间、Canvas 遮罩、图集和包。会读「输入 → 输出」的人，拿哪一种工具都能把问题讲明白。

## 🧪 可以这样交任务

```text
使用 revolution-ta。目标是在 RevGame 大厅让水纹轻一点，屋顶原地不动。
先用 material.inspect 读正式材质与贴图，沿用 Built-in 和原有遮罩。
在副本只调 _WaterAmount，保持画幅和时钟一致，给我同位置的前后截图。
说明 C# 或材质谁提供参数，再从真实入口验证一次并清理副本。
```

✅ 这次在线编辑器的 `material.inspect` 已读到正式大厅材质、原画、两张遮罩和参数。涉及新公式时，也让 AI 写清 UV、Alpha 混合、需要的 Pass 和适配平台，按真实目标包验收。**好看的单帧和接入成功，各有一项证据。** [RevMCP 工具说明](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/Revolution.RevMCP/README.md)

---

[栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [上一篇 · 画得越热闹为什么越容易卡](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF17-%E7%94%BB%E5%BE%97%E8%B6%8A%E7%83%AD%E9%97%B9%E4%B8%BA%E4%BB%80%E4%B9%88%E8%B6%8A%E5%AE%B9%E6%98%93%E5%8D%A1) · [下一篇 · 技术美术总结](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E6%80%BB%E7%BB%93)
