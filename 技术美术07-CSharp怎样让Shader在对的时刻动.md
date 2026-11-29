⏱️ 命中刚发生时应亮一下，过一会儿要消失。**游戏脚本报出现在演到哪儿，Shader 按这个数算画面。** 游戏里的扣血、选目标和胜负走 C# 的规则。材质的颜色和进度影响玩家看到的特效。

## 🔌 实际怎么接

```mermaid
flowchart TD
    A["游戏结算命中"] --> B["表现层选择材质并算进度"]
    B --> C["C# 写入纹理、UV、_Progress"]
    C --> D["GPU 根据当前值画命中特效"]
```

🎮 远征的 `BattleEffectView.Pattern` 把本次命中时间换成 0 到 1 的进度，再按表现档位选离散阶段。它用 `MaterialPropertyBlock`（给单个 Renderer 暂时覆盖几个参数的一张小表）写 `_Progress`。`ElementalImpact` 用进度选火、水、圣光的形状阶段。低帧时可跳到对应阶段。背景这种持续动的画面，则可以由时钟驱动。 [C# 命中表现](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/BattleEffectView.Pattern.cs) · [元素着色器](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Combat/ElementalImpact.shader)

## 🧪 做第二个时先查参数归谁

**材质存公用初值，单个世界对象用参数块。** C# 常用 `Shader.PropertyToID` 把名字换成编号，再 `SetFloat` 和 `SetPropertyBlock`。修改 `sharedMaterial` 会影响同时使用者，而取 `renderer.material` 可能产生材质实例。UI 的 `Graphic` 走 CanvasRenderer（UI 提交端），遇到遮罩要沿它的材质链处理。

♻️ 在同一局让两个对象先后播放，再让第一个归还对象池（收起来供下次再用）并重新播放。接线验收要看到**一个的进度不会改掉另一个，归还后下一次从起点开始**。按组件职责清覆盖、停动画和释放临时资源。 [棋子重用与参数块](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/PieceView.cs) · [Unity MaterialPropertyBlock](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/MaterialPropertyBlock.html)

---

[栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [上一篇 · 透明叠加和遮挡怎么排](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF06-%E9%80%8F%E6%98%8E%E5%8F%A0%E5%8A%A0%E5%92%8C%E9%81%AE%E6%8C%A1%E6%80%8E%E4%B9%88%E6%8E%92) · [下一篇 · 静态背景怎么有水波和风雪](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF08-%E9%9D%99%E6%80%81%E8%83%8C%E6%99%AF%E6%80%8E%E4%B9%88%E6%9C%89%E6%B0%B4%E6%B3%A2%E5%92%8C%E9%A3%8E%E9%9B%AA)
