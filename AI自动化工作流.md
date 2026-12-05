🧭 **从一句需求，到玩家真能点、能玩、能退出。** 这套教程以 RevGame 的第一章为例，讲 Revolution 怎样给 AI 提供项目规则、Unity 编辑能力和游戏测试入口。刚接手项目，从总论顺着读。正在排错，按手里的问题跳到对应篇章。

## 总论

先看一遍完整流程，分清谁写规矩、谁改工程、谁执行测试，以及每一步交出什么证据。 [AI自动化工作流总论](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81%E6%80%BB%E8%AE%BA)

## 分论

| 篇次 | 手里有什么问题 | 读完能做到什么 |
| --- | --- | --- |
| 01 | [怎样让 AI 按项目规矩写代码](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-01-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%8C%89%E9%A1%B9%E7%9B%AE%E8%A7%84%E7%9F%A9%E5%86%99%E4%BB%A3%E7%A0%81) | 用 `AGENTS.md`、Skill、插件、会话钩子与提交检查，把项目架构要求落实到代码 |
| 02 | [怎样让 AI 操作 Unity 编辑器](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-02-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E6%93%8D%E4%BD%9C-Unity-%E7%BC%96%E8%BE%91%E5%99%A8) | 连对 Unity 工程，发现真实命令，核对刷新、编译请求与编辑器状态 |
| 03 | [怎样让 AI 做出 Unity 资源](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-03-%E6%80%8E%E6%A0%B7%E8%AE%A9-AI-%E5%81%9A%E5%87%BA-Unity-%E8%B5%84%E6%BA%90) | 创建 UI 预制体和 SO 数据资产，接组件、资源引用、逻辑路径与图集 |
| 04 | [怎样自动导表打包和构建](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-04-%E6%80%8E%E6%A0%B7%E8%87%AA%E5%8A%A8%E5%AF%BC%E8%A1%A8%E6%89%93%E5%8C%85%E5%92%8C%E6%9E%84%E5%BB%BA) | 自动导表、打 AB（游戏资源包）、验证映射和发布，再构建并核对目标游戏包 |
| 05 | [怎样让回归测试真的会判卷](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-05-%E6%80%8E%E6%A0%B7%E8%AE%A9%E5%9B%9E%E5%BD%92%E6%B5%8B%E8%AF%95%E7%9C%9F%E7%9A%84%E4%BC%9A%E5%88%A4%E5%8D%B7) | 为正常、拒绝、失败、重入写可判定的条件，用同一份用例复测和定位故障 |
| 06 | [怎样让 Agent 用 RevMCP 和 RevGM 测游戏](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-06-%E6%80%8E%E6%A0%B7%E8%AE%A9-Agent-%E7%94%A8-RevMCP-%E5%92%8C-RevGM-%E6%B5%8B%E6%B8%B8%E6%88%8F) | 让 Agent 发现 RevMCP 能力，使用 RevGM 和真实游戏入口执行动作、看结果和清理 |
| 07 | [怎样把新功能接成可验收的流程](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-07-%E6%80%8E%E6%A0%B7%E6%8A%8A%E6%96%B0%E5%8A%9F%E8%83%BD%E6%8E%A5%E6%88%90%E5%8F%AF%E9%AA%8C%E6%94%B6%E7%9A%84%E6%B5%81%E7%A8%8B) | 设计可观察的提交、首屏、退出、存档恢复，让新功能一开始就可验 |
| 08 | [怎样在不同设备上把结果测准](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81-08-%E6%80%8E%E6%A0%B7%E5%9C%A8%E4%B8%8D%E5%90%8C%E8%AE%BE%E5%A4%87%E4%B8%8A%E6%8A%8A%E7%BB%93%E6%9E%9C%E6%B5%8B%E5%87%86) | 按问题选择离线规则、Editor、Windows 游戏包、安卓或网页，读懂性能采样及证据 |

## 实战案例

🧪 改完规则看到 GitHub 红灯，可以用这次远征案例从编译报错查起，再练习按表推导断言、制造有效反例以及读懂工作流。 [远征回归实战](https://github.com/Yokino337088/RevGame/wiki/%E8%BF%9C%E5%BE%81%E5%9B%9E%E5%BD%92%E5%AE%9E%E6%88%98-%E4%BB%8EGitHub-Actions%E7%BA%A2%E7%81%AF%E6%9F%A5%E5%88%B0%E8%A7%84%E5%88%99)

## 总结

🧪 用「第一章进得去、退得回、再进还能玩」做一次交接练习，附可直接改写给 Agent 的任务模板。 [AI自动化工作流总结](https://github.com/Yokino337088/RevGame/wiki/AI%E8%87%AA%E5%8A%A8%E5%8C%96%E5%B7%A5%E4%BD%9C%E6%B5%81%E6%80%BB%E7%BB%93)

[回《立项》](https://github.com/Yokino337088/RevGame/wiki/%E7%AB%8B%E9%A1%B9) · [《架构》系列](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%B6%E6%9E%84) · [《构建》系列](https://github.com/Yokino337088/RevGame/wiki/%E6%9E%84%E5%BB%BA)
