⚔️ 黑白双方同一帧都挥中了，先遍历黑方，会让白方刚刚挥出去的一招消失吗？**RevGameCore 先让两人都完成本帧的移动，再收齐两席的候选命中，最后一起扣血。** 开局和每一步输入一致，机器就能重复算出同一局。

## 🧮 数怎么稳定地算

- **固定步长是 50 毫秒。** 传入的完整帧必须是上一帧加一。C++ 不从 Unity 的绘制间隔或电脑日历读取伤害和位移时间。开局配置中的步长也要过校验。
- **位置和高度用定点数（把小数缩放成整数保存）。** 一格换成 1000 个单位，`1.250` 格记录为 1250。乘法先用更宽的整数相乘，再除回比例，向零截断。超出范围饱和在 32 位整数边界。离线例子中，原始值 `-1235` 乘 `0.5` 得到 `-617`。血量、能量和帧号本身也使用整数。 [定点运算及边界](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/FixedPoint.cpp#L21) · [数值与随机的离线检查](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Tests/PipeChecks.cpp#L43)
- 🎲 **开局和随机状态也统一。** C# 把决斗 ID 按 UTF-16（字符以 16 位代码单位进入字符串）小端字节顺序送进 64 位 FNV-1a，得到统一种子。C++ 用 SplitMix64（把一个种子展开成两个状态字的算法）初始化，再提供 xorshift128+（用移位、异或与加法推进随机状态的算法）。当前招式的伤害走固定配置，随机源的两个完整状态字也参加指纹和检查点。 [同局标识怎样生成种子](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelCorePipe.cs#L170) · [随机数的生成与还原](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DeterministicRandom.cpp#L5)

## 一帧内的执行顺序

1. **校验整帧，登记帧号。** 两席输入都合法，编号连续，才能进入当前一步。
2. 🥾 **先让两人都完成动作与位移。** 固定黑、白席位顺序，先处理硬直（挨打后短时间动不了）、跳跃、当前招式年龄（招式已走了几逻辑帧）、起手和位移。两人最终位置确定后再改朝向。招式前冲取“本帧累计位移减上帧累计位移”，整数取整后到命中年龄也能走完预设路程。
3. **先读双方命中，再统一扣血。** 命中候选要看招式是否在本帧达到有效年龄、对手在朝向的前方、横向距离和高度差是否在阈值内。双方候选都算完才一起扣血，所以两人可以在同一帧互相击倒。比如甲乙都只剩 10 点血，本帧各打 12，按相同的两条候选结算，两边都归零。
4. **整理能量、连招状态、受击和胜负，再输出。** 两边的命中已经收齐后处理硬直和打断。输出当前帧快照（可读的战斗状态副本）、命中与同帧指纹。权威判出终局后会停止正常封帧。 [内核按帧推进](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L178) · [收齐双方再扣血](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelDamage.cpp#L29) · [权威的停止条件](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Pvp/Duel/DuelFrames.cs#L149)

## ⚙️ 改一招，哪几个地方要跟着核对

RevGame 的招式距离、命中年龄、持续时间、花费与取消规则走同一份配置源。生成器输出 C# 和 C++ 两边的配套定义。锁角时宿主选该席角色对应的实际配置，写进开局包。**改规则要顺着配置源、生成产物和开局版本核对，两端使用配套的数值开局。**

配置之外，还有 `Landed`（本次招式是否已经命中）、`UsedSkills`（这段连招已经用掉的技能）、`ComboHits`（连中的次数）、`Stun` 和垂直速度这些隐藏数据。它们会改变下一帧的行动。接新系统时一起核对推进顺序、检查点与帧指纹。 [决斗配置源](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/Duel.v1.json#L1) · [两端参数生成器](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Config/GenerateDuelConfig.py#L61) · [隐藏战斗状态如何纳入对账](https://github.com/Yokino337088/RevGame/blob/e04413638d9bd3fdec5d203e1bc4d30945446c8a/RevGame_Client/RevGameCore/Source/DuelWorld.cpp#L262)

本轮的 Windows x64 离线检查从同一 C++ 源构建了内核，用现有测试覆盖定点、随机、队列、检查点与连续帧规则。C# 也加载本次编译的 DLL 跑了预测和动作检查。 [详细验证与排查入口](https://github.com/Yokino337088/RevGame/wiki/%E4%B8%A4%E5%8F%B0%E6%9C%BA%E5%99%A8%E4%B8%8D%E5%90%8C%E6%AD%A5%EF%BC%8C%E5%85%88%E6%9F%A5%E5%93%AA%E4%B8%80%E5%B8%A7)

[回《帧同步》](https://github.com/Yokino337088/RevGame/wiki/%E5%B8%A7%E5%90%8C%E6%AD%A5) · [上一篇｜CSharp 怎样把命令交给 RevGameCore](https://github.com/Yokino337088/RevGame/wiki/CSharp%E6%80%8E%E6%A0%B7%E6%8A%8A%E5%91%BD%E4%BB%A4%E4%BA%A4%E7%BB%99RevGameCore) · [下一篇｜逻辑帧和表现帧怎么分开跑](https://github.com/Yokino337088/RevGame/wiki/%E9%80%BB%E8%BE%91%E5%B8%A7%E5%92%8C%E8%A1%A8%E7%8E%B0%E5%B8%A7%E6%80%8E%E4%B9%88%E5%88%86%E5%BC%80%E8%B7%91)
