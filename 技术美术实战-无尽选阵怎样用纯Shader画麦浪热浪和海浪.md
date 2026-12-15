🌾 从大厅点「无尽模式」，在「无尽圣坛」停留一会儿。麦浪从左向右压过田野，落日下的空气开始发颤，接着白沫从右上角推向沙滩。**一圈 24 秒，麦田 → 荒野 → 浅海 → 荒野 → 麦田。** 试着在换景时读完「首波打法」，看看哪些地方在动，哪些地方始终稳得住。

| 改造前 · 晴空拱门 | 改造后 · 金色麦田开场 |
| --- | --- |
| [![旧版选阵，拱门下的山谷和台阶](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/sunwind-20261208/entry.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/sunwind-20261208/entry.png) | [![新版选阵，风吹过田埂和三层麦浪](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/wheat.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/wheat.png) |

> 图一 · 左边是 12 月 8 日留存的旧版画面，右边是 12 月 15 日 Windows 编辑器加载 PC 资源包的 1920×1080 实拍。点击可放大。两次选中的棋阵不同，请比较标题上方和说明文字后面的风景。

🎯 这里说的无尽模式选关背景，就是选阵型的这一页。**改造只动选阵背景**，开战后击破领主触发的三地换景仍然使用局内原画，属于[另一套演出](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%97%A0%E5%B0%BD%E6%80%8E%E6%A0%B7%E9%9A%8F%E9%A2%86%E4%B8%BB%E5%87%BB%E7%A0%B4%E6%8D%A2%E6%99%AF)。这次只从三张原画取配色、远近关系和运动方向。天空、山、岩壁和水全部由 Shader（显卡为每个位置算颜色的程序）直接画出来。

## 🎨 先把容易晕的东西拿掉

🔍 先看旧图下半段。石阶的边线、花丛的亮点和三行小字挤在同一片区域。原来的 [EndlessPortal.shader 第 110–111 行](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L110-L111) 每个位置读两次图，第一张提供风景，第二张告诉程序拱沿、云雾和太阳分别能亮多少。把光效强度调到零，石阶、花丛和拱门还是全在。想把这块地方让给文字，得从构图开始改。

🌀 初稿尝试了整屏漩涡。颜色沿弯曲的轨迹流过去，单截一帧很有动感，盯着中间三张卡挑选时，余光却一直觉得整个画面在转。还有个问题，把金黄换成红橙，再换成蓝绿，蒙住颜色以后，三段看起来依然在做同一个动作。

🌊 换个问法。风经过一块田，最先弯下去的是哪一排？热天站在沙地上，脚下的石头和远处的岩柱，哪一个看起来会抖？海水退下去，哪一块沙子刚才还在水底？这三个问题给出了三种不同的运动。**观众从运动里就能认出地方，颜色只需要帮一把。**

✂️ 第二版给边角加过单株麦穗、仙人掌和小鱼。造型虽然也用数学画，硬黑边、孤立的亮面和重复排列却像在软风景上又贴了一套按钮。最后连小花和海星也一起撤了。留下的线都能在场景里找到来源，田里的受光，崖顶的逆光，浪前的反光。判断一件装饰值不值得留，可以把它藏起来再看一遍。藏掉后地貌照样认得出，选阵卡倒是更醒目了。

## ⏳ 先把一天折成来回两程

⌨️ 在开发环境打开选阵页，按 F10。搜索 `无尽/选阵背景定帧`，填入 0 到 24 之间的数字，单位是秒，支持小数。例如输入 `12` 看浅海，输入 `-1` 恢复播放。先填零，再依次试六、十二、十八和二十四。想让朋友也看到同一处浪尖，告诉他停在哪一秒就行。

| 秒 | 观察位置 | 看什么 |
| --- | --- | --- |
| 0 | 左侧日轮和下边缘 | 麦浪从明到暗的层次 |
| 3 | 左右边界 | 麦色被暖沙接过去 |
| 6 | 远山和近处的崖顶 | 热气扭动远景，近景保持稳定 |
| 9 | 右上到左下 | 浪边推过沙地 |
| 12 | 浅水和沙滩之间 | 白沫下面的阴影与湿沙 |
| 15 | 右上和左下交界 | 海面退开，砂岩重新露出 |
| 18 | 再次出现的荒野 | 地点相同，热气并没有倒着走 |
| 24 | 与零秒对照 | 回到开场，再次循环 |

🕒 面板拿到的是一份共享的材质模板。材质就是把绘制程序和需要的参数装在一起的对象。如果往共享模板上记秒数，上一次留在十二秒，下次进门可能就站在海里了。这里让面板在露面时借一份自己的副本，只送一个从零走到一的数，关窗时归还。预热资源花掉的时间不算进开场。

🔬 [EndlessEntryPanel.cs · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Endless/EndlessEntryPanel.cs#L87-L91)

```csharp
// 87  从共享模板复制本面板的专用材质，后面只写这一份。
_portalPaint = RevShader.OwnMaterial(_portalTemplate);
// 88  全幅矩形改用刚才借到的材质。
_portal.material = _portalPaint.Material;
// 89  显示之前先回到整个周期的起点。
PaintPortal(0f);
// 90  让补间工具把数从零送到一，持续二十四秒，每次交给同一个回调。
_portalClock = DOVirtual.Float(0f, 1f, CycleSeconds, PaintPortal)
// 91  匀速无限循环，用不随游戏暂停的时间，不复用旧动画的引用。
.SetEase(Ease.Linear).SetLoops(-1, LoopType.Restart).SetUpdate(true).SetRecyclable(false);
```

🔄 对照下面的计算。把二十四秒看成钟面的一圈，走四分之一圈是六秒。程序里同时留了两个数。第一个一路往前走，给风、水和热气用。第二个在中途折返，决定现在该看哪片风景。这样返程时海水可以继续自然起落，用不着把上一段动画倒放。

🔬 [EndlessPortal.shader · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L86-L88)

```hlsl
// 86  只取进度的小数部分，走完一圈就重新从零开始。
float cycle = frac(_Cycle);
// 87  把一圈换成弧度，方便让各层按不同整数频率起落。
float phase = cycle * 6.2831853;
// 88  装入连续相位和折返路程，另两项留给画幅比例和边缘宽度。
output.clock = float4(phase, 2.0 - abs(cycle * 4.0 - 2.0), _ScreenParams.x / _ScreenParams.y, 1.0 / _ScreenParams.y);
```

```mermaid
flowchart LR
    A["选阵页出现"] --> B["本次材质副本"]
    B --> C["每帧更新 _Cycle"]
    C --> D["连续相位 驱动风与水"]
    C --> E["折返路程 决定画哪一幕"]
    D --> F["同一次全屏绘制"]
    E --> F
    F --> G["保留画布颜色和裁切"]
```

把四分之一代进去，四倍进度等于一，二减一取绝对值还是一，最后用二减它得到一。把四分之三代进去，同样得到一。两次经过荒野时，时钟却已经多走了半圈。**往复的是地点，持续向前的是风。** 正好一整圈时取小数部分会回到零，周期运动也选用整圈的整数倍，因此不会在循环处突然跳到另一阵风。

## 🌬️ 麦浪怎样一排排传过去

![麦田从左侧变成红砂岩与落日](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/sunset.png)

> 第 3 秒 · 从两侧往中间看。左边的麦色已经被赤岩接走，右边田垄还在。两边的运动互不拖拽，卡牌位置也没变。

回到图一。拿一把直尺横着放在屏幕下方。沿同一条横线，有的地方刚被风压低，有的地方正好露出亮尖。为了画出这件事，先让每个位置按横坐标领到一个时间差。左边的变化稍早，右边稍迟。只要把这些位置并排画出来，眼睛就会自动把先后顺序读成一阵风。

🔬 [EndlessPortal.shader · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L166-L175)

```hlsl
// 166  根据横向位置和田垄高度取风力，远近两排不会同时弯下去。
float wave = Gust(float2(p.x, height), phase);
// 167  先定出田垄本来的弧线，保证没风时也有远近。
float slope = height + 0.031 * sin(4.37 * p.x + height * 21.0) + 0.046 * min(p.x * p.x, 1.37);
// 168  以每道田垄为基准，把当前点的高度换成相对于这一排的高度。
float dy = (p.y - slope) / size;
// 169  让风力改变笔触倾斜的程度。
float bend = 0.37 + wave * 0.27;
// 170  距离田垄越远，笔触偏移越明显，形成弯曲的风痕。
float brush = p.x / size - (dy + 0.22 * dy * dy) * bend;
// 171  把横向坐标放大，给细笔触安排更密的变化。
float2 fiber = float2(brush * 23.0, dy * 1.8 + height * 14.31);
// 172  读取连续变化的数值，刻画细密的亮边。
float grain = Noise(fiber);
// 173  对同一片田用更疏的尺度取值，形成一簇一簇的大轮廓。
float tuft = Noise(float2(brush * 3.9, height * 104.0 + dy));
// 174  把风与两层疏密不同的笔触加到边缘距离上。
float tip = dy + wave * 0.09 + 0.29 * (grain - 0.5) + 0.37 * (tuft - 0.5);
// 175  将距离换成柔和的覆盖范围，边缘不会排成整齐的三角。
float mask = 1.0 - smoothstep(-0.19, 0.08, tip);
```

🖌️ 初版把一排排尖端切得很整齐，缩小一看像三把锯子。改过之后，先用宽笔决定成片起伏，再用窄笔决定同一簇里哪些地方稍亮。两层的输入都沿风向弯过，明暗就会跟着弯曲的轮廓走。若每一帧随手换一把随机数，出来的就像电视机没信号，两者的差别在于同一处细节下一帧还找不找得到。

在画面上选一小块，把定帧从零改成零点三，再改成零点六。沿着波峰找亮边，别只看某一颗像素有没有变。光道应该能从上一帧的位置追到下一帧，远山仍然给出同一条天际线。这样就能分清「整片田被往旁边拖」和「风从田里经过」。

## 🌅 荒野怎么让人看见热

![远处的落日和岩柱下方有热雾](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/mesa.png)

> 图二 · 同一页面第六秒。看右侧太阳下边缘被空气切开的亮带，再看左下的崖顶。

🌡️ 热空气本身没有一条橙色描边。隔着一段受热的空气看远处，原来笔直的山脊会轻轻发颤。画这个现象可以倒过来想，站在当前像素，去问稍微偏一点的位置「你本来是什么颜色」。这个偏移幅度随位置和时间变化，远处的轮廓便会晃动。这里连山都是现算的，直接把偏过的坐标交给画山的方法就行。

🔬 [EndlessPortal.shader · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L266-L268)

```hlsl
// 266  地平线附近最热，离开这条带子，形变逐渐减弱。
float envelope = 1.0 - smoothstep(0.06, 0.37, abs(p.y - 0.50));
// 267  向上推进波形，横向再错开一点，让热流有宽有窄。
float plume = sin(p.y * 57.0 - phase * 9.0 + 2.6 * sin(p.x * 17.0 + p.y * 19.0 - phase * 3.0));
// 268  把偏移限制在屏高的很小一部分，只用于远处的景。
float2 air = p + float2(plume * 0.0035, 0.0048 * sin(p.x * 35.0 + plume + p.y * 32.0 - phase * 7.0)) * envelope;
```

🏜️ 下面有一处容易忽视的顺序。程序先用偏移过的坐标画远山，再用稳定坐标补上脚边的岩层。**要是把同样的偏移留到画面最后，按钮旁的近景也会扭动。** 视野里仍有一部分地面和近景完全可靠，轻微的折射才容易被读作热气。下次试着画隔着篝火的树林，也可以把人、火和树按这个思路分开。

## 🌊 退潮比涨潮多画了什么

![浅海的白沫与退水的边缘](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/shoal.png)

> 图三 · 第十二秒。由左下往右上读，依次是暖沙、湿沙、泡沫、浅水和外海。浅水里游动的白线是折光。

🏖️ 画沙滩先给海岸定一个方向。沿岸走用一个数，垂直海岸走用另一个数。后者在边界处是零，往海里走就增大。把浪调到最高时，水可以越过原来的零线。退水时，零线附近又会重新露出来。这样只用一个带正负号的距离，就能决定当前像素是干沙、湿沙还是水。

🔬 [EndlessPortal.shader · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L347-L349)

```hlsl
// 347  沿岸错开节拍，按整圈折算周期为四秒，只有浅海出现时能看到。
float beat = 6.0 * phase - along * 1.27;
// 348  两道节奏叠加，让推进和回撤有快慢之分。
float front = shore + 0.101 * sin(beat) + 0.018 * sin(2.0 * beat + 0.49);
// 349  用两层不同大小的变化打破过于工整的白边。
float crest = front + 0.041 * (foam - 0.5) + 0.014 * (froth - 0.5);
```

🐚 用手指在左下角跟一次浪头。第一波扑过来，白线下有暗影，薄水下面还能透出沙色。等浪退过去，浅滩颜色变深，一截白沫还在慢慢化掉。如果白线、暗影、潮湿范围都绑在同一条线上，它们就会像刷墙的滚筒一样整齐地一起回去。这里用相对稳定的海岸位置画潮湿范围，用即时浪头画白边，两者错开，退水才有痕迹。

## 🎞️ 两幕相接时，该把边界放在哪里

| 第 9 秒 · 海潮漫入 | 第 15 秒 · 海潮退去 |
| --- | --- |
| ![浅海从右上方向砂岩铺开](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/wave.png) | ![砂岩从左下重新露出](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/endless-sky-20261215/ebb.png) |

> 图四 · 两帧都处在荒野和浅海之间。对照左侧的岩柱和上方的白线，换景方向相反，水面花纹仍向前演进。

🌈 红橙和青蓝如果在整张屏幕上一人一半，很容易收获一大块灰。这里先给每个位置定一个到达时间，海侧先到，沙侧后到。只有走到交界的一小段才把两个景色混起来，最前面再铺一道浅浅的亮沫。第一段从麦田走向荒野则沿水平方向接力。两种运动都能从某个方向读出变化，又不需要转动整张画布。

🔬 [EndlessPortal.shader · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L393-L396)

```hlsl
// 393  在路程中加入横向位置，得到各处还剩多少麦色。
float field = 1.0 - smoothstep(0.396, 0.604, road - 0.32 * q.x + 0.53 * ribbon);
// 394  用斜向坐标和小幅曲线决定海潮先盖住哪一角。
float tide = road + 0.364 * (q.y + q.x * 0.61 + ribbon) - 1.5;
// 395  只让潮头左右的窄范围做渐变。
float sea = smoothstep(-0.074, 0.074, tide);
// 396  剩下的份额留给荒野，限制在零到一之间。
float desert = saturate(1.0 - field - sea);
```

🔧 正常停留时只需要当前主题的颜色。交界处可能需要两种，源码把各段计算放在权重大于零的条件里。显卡会成组处理相邻像素，实际省了多少还要看设备。**一遍绘制只说明画布提交的遍数，无法代替手机耗时数据。** 这次在 Windows 编辑器里看 PC 包，未测安卓性能。选阵页没有合适的原生连续采帧入口，这里用定帧截图标位置，实际速度以游戏内播放为准。

### 🪶 为什么换到半途，三行小字仍然清楚

👀 把图四放大看「首波打法」的末尾。浪头会经过这行字，假如白色泡沫和深蓝水纹直接从笔画后面扫过去，人就得一会儿追亮字，一会儿追暗字。这里给页面中心留了一片椭圆形的柔光。它跟着屏幕中心走，潮水只管从下面经过。

🔬 [EndlessPortal.shader 第 387–422 行](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/UI/EndlessPortal.shader#L387-L422) · 节选。先在画面中心定原点，再压低中心的反差和闪点。

```hlsl
// 388  屏幕中心原来是 (0.5, 0.5)，相减后中心变成 (0, 0)。
float2 q = input.uv - 0.5;
// 414  横向和纵向用不同的尺度，控制柔光区域的宽和高。
float2 zone = q * float2(2.18, 1.64);
// 415  用离中心的距离平方做平滑过渡，越靠近中心，柔光权重越接近一。
float focus = 1.0 - smoothstep(0.1, 0.65, dot(zone, zone));
// 420  在原来的景色里混入当前主题的柔光色，中心最多混入 58%。
paint = lerp(paint, haze, focus * 0.58);
// 422  用相反的权重控制浮光，中心不加闪点，两翼仍保留风沙和气泡。
paint = lerp(paint, Dust(paint, p * 7.7, phase, sea, aa), (1.0 - focus) * 0.82);
```

🧮 不用会写代码也能验算。在正中心，两个坐标都是零，距离平方当然也是零。平滑过渡还没开始，`focus` 等于一，原来的景色保留四成多，最后一行的闪点权重正好归零。在最右侧边缘的中点，横坐标是 0.5，乘上 2.18 得到 1.09，平方已经越过 0.65，柔光便退干净了。**这块区域没有硬边，所以看不到一张方形底板跟着文字浮在海上。**

## 📦 怎样确认图片真的退场了

🔍 在同一个调试面板搜索 `无尽/背景状态`，无参数。查看 `entry` 下的绘制程序名、秒数、原图和遮罩。秒数来自当前绘制材质。定住十二秒时应该读到十二，恢复后继续变化。原图和遮罩都应为空。在这次 PC 包实拍中，定在二十四秒时读到的数是二十四，继续后读到约零点四三，关窗后入口字段变为空。这个检查还帮忙找到一个小坑，编辑器会拿占位对象代表空贴图，直接去读它的名字会抛异常。要先让 Unity 判断这个对象是否有效。

🧩 这里还有个容易误会的细节。Unity 的全屏控件叫 `RawImage`。控件自己没有图片时，会去问材质「你有主纹理吗」。把 `_MainTex` 这个属性也删掉，画面虽然能出来，画布更新时却会报缺少属性。给控件留一个空槽就能解决。要判断效果是否真的靠图片，查这个槽里有没有资产，再查绘制代码有没有读取。只搜属性名字，会把用来回答控件询问的空槽也当成一张图。

🔎 再往下查三层。第一层是选阵页里的全屏矩形，纹理槽没有指定图片。第二层是材质，uGUI 的主纹理槽留空，绘制程序没有读图指令。第三层是资源包，旧拱门和光效遮罩都退出了菜单包，素材库保留原文件。只改最后输出的颜色而忘记清掉材质和预制体上的旧引用，屏幕看起来一样，加载时却还要背着两张大图走。

### 🛠️ 哪几处要一起改，才能让旧图真正退出资源包

🧰 在 Unity 工程里找 `EndlessEntryPanel.prefab`，展开 `templeArt`。这个名字沿用了旧页面，仍然是满屏矩形。项目制作配方保留了它的层级和材质引用，只改它给绘制程序提供什么。以后重做预制体，这些设置也要能跟着回来。

🔬 [GameEndlessBackdropBuild.cs 第 56–63 行](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Endless/GameEndlessBackdropBuild.cs#L56-L63) · 选阵资源装配。

```csharp
// 59  撤掉拱门原图，面板不再持有这张纹理。
image.texture = null;
// 60  横纵都从零走到一，背景使用完整画幅，不沿用旧图的裁切窗口。
image.uvRect = new Rect(0, 0, 1, 1);
// 61  同一个矩形继续使用选阵专用材质，保留既有资源地址。
image.material = Require<Material>(GameResourceBuild.EndlessPortalMaterial);
// 62  只负责画背景，不抢卡牌和按钮的点击。
image.raycastTarget = false;
```

📦 接着看[材质重建与旧图退包](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Endless/GameEndlessBackdropBuild.cs#L101-L121)。项目先用新模板更新材质，清掉旧遮罩引用，再保存面板，最后只撤掉两张旧图原有的 `ui_endless` 包标记。原图仍留在素材库。顺序颠倒，资源检查就可能遇到「面板还要这张图，包却不再收它」。

🔗 可以直接打开[改造前的 PC 清单](https://github.com/Yokino337088/RevGame/blob/8f6d01230cc8476f40ff1e341daa03007cdc76cc/RevGame_Client/UnityProject/RevGame.Unity/Assets/StreamingAssets/PC/ui_endless.manifest)和[这次的 PC 清单](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/StreamingAssets/PC/ui_endless.manifest)，用页面查找分别搜 `SunwindPortalPlate.png`、`SunwindPortalMask.png` 和 `EndlessPortal.shader`。前两个名字只在旧清单里出现，最后一个两边都有。再打开[本次材质](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Material/UI/EndlessPortalBackdrop.mat)看 `_MainTex` 对应的 `fileID`，零表示没有指定图片资产。这样就能把「槽位还在」和「图片还在」分开判断。

📏 这次对照本机 PC 目录的 `ui_endless` 文件，从 **5,753,483 字节降到 53,691 字节**。这个数字指单个资源包，不包含其他包里的按钮和卡面，也不代表整款游戏缩小了同样的比例。检查包时，打开同名清单，找选阵材质、预制体和着色器，再搜两个旧图名。公共资源映射也应当不再列出它们。

🧹 最后关掉面板。按下面的次序，先停止继续送时间的动画，再让画布用回原来的模板，最后释放副本。下一次打开，又从麦田开始。用同样思路做其他动态菜单，先在草图上圈出读字区，再给每个景别指定能动的地方。最后分别检查停留、刚好交界、关闭重开三个时刻。能在这三处读清字、认出风景、找到资源去向，才算把这一页交代完整。

🔬 [EndlessEntryPanel.cs · 源码节选](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/UI/Panels/Endless/EndlessEntryPanel.cs#L104-L114)

```csharp
// 104  让动画停止，防止它继续往已经归还的材质写时间。
_portalClock?.Kill();
// 112  控件还在时把模板挂回画布。
_portal.material = _portalTemplate;
// 114  最后才让框架回收这份独立材质。
_portalPaint.Dispose();
```


[返回技术美术](https://github.com/Yokino337088/RevGame/wiki/技术美术) · [选阵页的资源装配](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Endless/GameEndlessBackdropBuild.cs) · [查看诊断入口](https://github.com/Yokino337088/RevGame/blob/f747219dac22ff63801f1e17609258716b20bb1c/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Bootstrap/Diagnostics/Endless/EndlessAutomation.cs#L333-L351)
