⚔️ 第一章 Boss 先横扫，接着狙击，再下流星。第十招放完，第十一招又是横扫。**表写顺序，战斗负责等这一招放完。** 读这一页，可以学会把一串策划要求变成一个不会走丢的循环。

## 🎮 先跑十一招

1. 🧪 在开发用的 Unity 编辑器中开启隔离 Play（复测数据和玩家进度分开）。在 GM（游戏内测试命令面板）里执行 `RevGame/进入Boss关卡 1`。章号填 1 到 6，等准备回合真正就绪。
2. ▶️ 执行无参数的 `测试/远征/campaign.boss-rotation`。这个检查会用高生命的固定棋局，把一次自然轮换跑完。
3. 📋 执行无参数的 `测试/跨帧状态`。等 `done=true`，看 `casts`（实际出招顺序）有没有十一项，末尾是不是和第一项一样。试完回大厅，再退出 Play。 [Boss 测试准备入口](https://github.com/Yokino337088/RevGame/wiki/GM%E6%8C%87%E4%BB%A4-Boss%E6%A3%8B%E5%AD%90%E4%B8%8E%E8%A1%A8%E7%8E%B0)

![第三章 Boss 准备回合](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/chapter-ready.png)

🖼️ 第三章第十回合就绪的游戏画面。核对顶部章回、棋盘和准备手牌后再启动复测。

## 🧾 谁排队，谁翻到下一项

📚 `BossSkillConfig` 的表每章选出属于自己的十行。游戏读表时按行序编出只读列表。每次 Boss 生成，顺位从 **第 1 招** 起。棋盘变化时，系统会算这一招打哪里，顺位照表走。**“必须是有准备和有步骤的。”** 有了列表就能对着看出哪一招走丢了。 [从表行生成章节列表](https://github.com/Yokino337088/RevGame/blob/2f43262cd77c71d8fa8dd622f61e69ae5c594e30/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Data/Progression/BossSkillCatalog.cs#L268-L294)

```csharp
if (Plan.IsRotationCast)
{
    int count = BossSkillCatalog.RotationFor(Owner.Chapter).Count;
    Owner.NextSkillIndex = (Owner.NextSkillIndex + 1) % count;
}
```

🔁 这一小段在 `Finish`（技能收招）里运行。第一行确认是自然轮换，`count` 是本章招数，最后一行用取余数让第十项之后回到第一个位置。**开打、每一段命中、整个技能结束，是三个不同的时刻。** [最后一段结算、收招与推进顺位](https://github.com/Yokino337088/RevGame/blob/2f43262cd77c71d8fa8dd622f61e69ae5c594e30/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L246-L305)

![第三章放完一圈后再次施放弹幕风暴](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/boss-wrap-3.png)

🖼️ 六章顺序回归中的第三章实测截图。右侧是第 11 招弹幕风暴，也就是本章首招。

## 🧩 冷却、空放和狂暴怎么办

- ⏳ **本招冷却中，等原招。** 冷却是上一回用完以后必须等的时间。Boss 还可以普通攻击，不把冷却中那一页偷偷翻过去。
- 🎯 **暂时没有合法目标，按这一项空放。** 预警、技能画面和声音继续播，对棋盘的伤害、控制和其他业务效果跳过。玩家避开了就该避开，程序可别追着人补上一刀。
- 🔥 **狂暴按血线单独触发。** 发完脾气，回队伍里接着轮到的那一招。 [当前队首的冷却和空放处理](https://github.com/Yokino337088/RevGame/blob/2f43262cd77c71d8fa8dd622f61e69ae5c594e30/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossTactics.cs#L43-L74) · [待机时的血线判定](https://github.com/Yokino337088/RevGame/blob/2f43262cd77c71d8fa8dd622f61e69ae5c594e30/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossStates.cs#L74-L104)

🧪 **“这才是可靠的科学的分析方法。”** 在同一章节核对预警和实际施法两张名单。六章编辑器规则回归分别走了两圈再到第三圈首招。在 Windows Editor 的隔离实战里，六章都观察到 **第 11 招回到第 1 招**。只看右边提示冒了十次，既查不出挤掉的顺位，也查不出漏施法。 [实战对照的预警、施法与狂暴](https://github.com/Yokino337088/RevGame/blob/2f43262cd77c71d8fa8dd622f61e69ae5c594e30/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/BossRotationPlayCheck.cs#L175-L241)

![真实 Boss 战若干施法阶段](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/technical-practice/evidence/boss-live.gif)

🖼️ 隔离 Play 的实际战斗抽帧，右侧可跟着辨认施法提示。同轮回执记录 11 次主动施法，末项为弹幕风暴，且狂暴插入一次。

🧭 [上一页 · 鸦鸦待机为什么会顿一下](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%9801-%E9%B8%A6%E9%B8%A6%E5%BE%85%E6%9C%BA%E4%B8%BA%E4%BB%80%E4%B9%88%E4%BC%9A%E9%A1%BF%E4%B8%80%E4%B8%8B) · [栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%98) · [下一页 · 命中音效怎样有分量又不刺耳](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E5%AE%9E%E6%88%9803-%E5%91%BD%E4%B8%AD%E9%9F%B3%E6%95%88%E6%80%8E%E6%A0%B7%E6%9C%89%E5%88%86%E9%87%8F%E5%8F%88%E4%B8%8D%E5%88%BA%E8%80%B3)
