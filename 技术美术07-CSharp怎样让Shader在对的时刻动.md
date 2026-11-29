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

## 🧩 真正接线时，先把参数的责任写下来

| 参数 | 谁决定 | 复用时查什么 |
| --- | --- | --- |
| 背景 `_WaterAmount` | 美术材质预设 | 只控制 UV 偏移，有没有误改速度、亮纹或遮罩 |
| 大厅 `_EffectTime` | 需要对照时由表现 C# 设置 | 非负数为固定秒数，负数回到 Unity 的时钟 |
| 命中 `_Progress` | C# 根据表现寿命推进 | 0～1 怎么算，暂停和回池后从哪儿开始 |

⏱️ **让参数在正确的生命周期生效。** 要跟游戏暂停一起停，进度由当前效果的时间推进；要让暂停菜单仍有呼吸光，就约定用不受暂停影响的时间。Unity 会给 Shader 提供 `_Time`，C# 也可用显式参数接管。做对照时用固定时刻，两张图才可逐点比。 [大厅时钟的实际接线](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Scene/LobbySceneView.cs)

🛠️ **写一次可读回、可撤销的覆盖。** 先 `GetPropertyBlock` 保留组件已有值，再写自己负责的参数并提交；回收时恢复原状态。一个 Renderer 有多个值变化时，统一写入归属，免得两个脚本下一帧互相盖过去。材质或临时纹理由创建者清理，资源包里的正式实例由原持有者归还。 [照着跑的大厅 C# 例子](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%8A%8A%E5%A4%A7%E5%8E%85%E6%B0%B4%E6%B3%A2%E8%B0%83%E6%9F%94%E4%B8%80%E7%82%B9)

---

[栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [上一篇 · 透明叠加和遮挡怎么排](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF06-%E9%80%8F%E6%98%8E%E5%8F%A0%E5%8A%A0%E5%92%8C%E9%81%AE%E6%8C%A1%E6%80%8E%E4%B9%88%E6%8E%92) · [下一篇 · 静态背景怎么有水波和风雪](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF08-%E9%9D%99%E6%80%81%E8%83%8C%E6%99%AF%E6%80%8E%E4%B9%88%E6%9C%89%E6%B0%B4%E6%B3%A2%E5%92%8C%E9%A3%8E%E9%9B%AA)
