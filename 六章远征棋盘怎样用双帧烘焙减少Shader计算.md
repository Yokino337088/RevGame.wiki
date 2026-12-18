[回到技术美术](https://github.com/Yokino337088/RevGame/wiki/技术美术) · [棋盘的线和危险格怎么画](https://github.com/Yokino337088/RevGame/wiki/技术美术09-棋盘的线和危险格怎么画) · [本次实现 1edf04f8](https://github.com/Yokino337088/RevGame/commit/1edf04f805aae1b403599cd456bc49814e4a9fb7)

**如果湖面每隔几秒就有一圈光扫过棋子，玩家会把它当成水波，还是下一次攻击的预警？** 第三章遇到的就是这个问题。我们保留场景里的湖水和倒影，只把棋盘格面上的圆环换成缓慢起伏的蓝色柔光。

| 改前 · 格面有扩散环 | 改后 · 格面只有柔光 |
|---|---|
| [![湖面优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-before.png) | [![湖面烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-after.png) |

两张图都来自 Unity 的 81 格离屏预览，固定在第 0 秒。看左下绿色落点周围那一圈亮弧，再看右图同一位置。预览只画棋盘，所以能把格面变化和场景背景分开。点击任意图片可看 960 × 960 原图。

这次还做了第二件事。我们让 Unity 在制作阶段把六章各自的光影算好，存进图片，游戏运行时再读出来。这个过程叫**烘焙**。在本机的棋盘单项测试里，平均耗时从 **1.502 ms 降到 1.123 ms，减少 25.2%**。代价是每章多一张约 2.85 MiB 的纹理，运动也从连续生成变成了两个时刻之间的往返过渡。

## 一、先看六章实拍，决定哪些东西可以烘焙

打开远征的准备阶段，观察三个地方。格子底下的星雾可以提前画好，绿色落点要等玩家选牌才知道画在哪里，Boss 的命中提示则要等技能发生。后两种信息在制作时还不存在，必须留在运行时。

下面每一对都用相同机位、同一批棋格和相同的落点时刻。第三章旧图用[旧版水波公式](https://github.com/Yokino337088/RevGame/blob/f9058f57/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/Chapter03_Lake_SurfaceShader.shader)在同机补拍，第四章按实战关闭泥涡和气泡。其余各章用原程序纹样直接对照。画面都是编辑器离屏实拍，未叠加游戏背景。

| 章节与观察点 | 原格面 · 0 秒 | 烘焙后 · 0 秒 |
|---|---|---|
| ① 星雾 · 看星点有没有整格重复 | [![星雾优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-before.png) | [![星雾烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-after.png) |
| ② 林荫 · 看相邻格之间的树影 | [![林荫优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-before.png) | [![林荫烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-after.png) |
| ③ 湖面 · 看扩散圆环是否消失 | [![湖面优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-before.png) | [![湖面烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-after.png) |
| ④ 沼泽 · 看深浅过渡与格子边缘 | [![沼泽优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/04-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/04-before.png) | [![沼泽烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/04-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/04-after.png) |
| ⑤ 冰原 · 放大看细冰晶与裂纹 | [![冰原优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-before.png) | [![冰原烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-after.png) |
| ⑥ 神殿 · 看菱形和放射状细线 | [![神殿优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-before.png) | [![神殿烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-after.png) |

**为什么不直接截一张棋盘当背景？** 截图会把当时的落点、颜色和镜头尺寸一起固定下来。这里保留了每一格原来的 SpriteRenderer，也就是 Unity 用来画这张棋格图片的组件。只把费计算的光影数据换成查表，棋盘仍能逐格响应游戏事件。81 个格子还在，这次没有靠合并格子来减少绘制次数。

## 二、把 81 个格子装进一张光照图

Shader 是告诉显卡怎样画出像素的程序。以[第五章冰原](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/Chapter05_Ice_SurfaceShader.shader)为例，画一朵冰晶要算角度、距离和花瓣形状。棋盘铺得越大，要执行这套公式的像素就越多。预先把亮度放进图里，运行时按坐标读取，就能省去这部分重复计算。

| 第五章 · 第 0 秒 | 第 2 秒 · 两帧各占一半 | 第 4 秒 · 第二帧 |
|---|---|---|
| [![冰原烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-after.png) | [![冰原2 秒](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-mid.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-mid.png) | [![冰原4 秒](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-end.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/05-end.png) |

看冰面不同位置的明暗变化。这里是三个固定时刻的实拍，不能从首尾相似推断整段运动与旧版一致。原本会移动的雪点，在两张图上可能表现为一个位置淡出、另一个位置淡入。需要沿精确路线移动的物体应继续交给实时动画。

```mermaid
flowchart TD
 A["编辑器读取本章原材质"] --> B["按战斗设置渲染 0 秒和 4 秒"]
 B --> C["两组亮度和明暗写进一张 RGBA 图"]
 C --> D["导入独立 Sprite，材质引用原始 Texture2D"]
 D --> E{"进章时有有效贴图吗？"}
 E -->|有| F["顶点算整盘坐标，像素读图混合"]
 E -->|没有| G["沿用程序纹样"]
 F --> H["保留原格线、透明度和 Boss 响应"]
 G --> H
```

一张图宽高各 864 像素，横竖各 9 格，每格分到 96 × 96 像素。RGBA 是图片里每个像素的四个数。平常它们表示红、绿、蓝、透明度，这里把它们当成四个独立的储物格。

| 通道 | R | G | B | A |
|---|---|---|---|---|
| 存什么 | 0 秒亮纹 | 0 秒明暗 | 4 秒亮纹 | 4 秒明暗 |

A 已经拿来存第二帧的数据。棋格的透明边缘由原来的棋格图提供。如果直接打开光照 PNG，看到颜色古怪、半透明，先别急着修图。

### 制作阶段的核心代码

以下按执行顺序摘自 [GameBoardMagicPreview.cs 第 74–145 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Rendering/GameBoardMagicPreview.cs#L74-L145)，省略了异常处理和外围声明。注释说明每一行为什么存在。

```csharp
UseBattlePattern(source, name);                  // 第四章选实战底层，避免把预览专用的泥涡、气泡永久画上去。
source.EnableKeyword("REVGAME_BOARD_BAKE");      // 切到输出光照数据的 Shader 分支。
Color32[] first = Sample(source, target, pixels, 0); // 在 0 秒取样，每个像素用四个字节表示。
Color32[] last = Sample(source, target, pixels, 4);  // 同一个盘面推进到 4 秒，得到第二组数据。
for (int i = 0; i < first.Length; i++)           // 同一个下标始终对应同一个棋盘位置。
{
    first[i].b = last[i].r;                      // 蓝通道装第二帧亮纹，第一帧红通道保持不动。
    first[i].a = last[i].g;                      // 透明通道装第二帧明暗，第一帧绿通道保持不动。
}
pixels.SetPixels32(first);                       // 把两帧合并后的像素交回纹理。
File.WriteAllBytes(path, pixels.EncodeToPNG());   // 输出无损 PNG，供后续导入。
```

再往里走一层，看看上面的 `Sample` 怎样把原 Shader 的结果写到一张临时画布上。

```csharp
material.SetFloat("_PreviewTime", seconds);          // 固定采样时刻，机器快慢不会改变花纹位置。
GL.sRGBWrite = false;                                // 写入数值时不做显示颜色转换。
Graphics.Blit(Texture2D.whiteTexture, target, material, 0); // 用第一个 Pass 画满临时纹理，原棋格颜色不参与。
RenderTexture.active = target;                       // 把刚画好的临时纹理设为读回来源。
pixels.ReadPixels(new Rect(0, 0, Resolution, Resolution), 0, 0); // 整张读回，只在编辑器制作时做。
return pixels.GetPixels32();                         // 返回像素数组，随后将第二帧装入 BA。
```

[烘焙入口第 32–62 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Rendering/GameBoardMagicPreview.cs#L32-L62) 用 `finally` 恢复原来的渲染目标、颜色写入和异步编译设置，再归还临时纹理。这样即使某一章烘焙失败，编辑器也不会继续往那块临时画布上绘制。

## 三、游戏运行时怎样把光照还原回来

| 第一章 · 0 秒 | 第一章 · 2 秒 |
|---|---|
| [![星雾烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-after.png) | [![星雾2 秒](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-mid.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/01-mid.png) |

看格线两侧的星雾。每个格子都要读整张地图里属于自己的那一块。直接拿棋格图片在图集里的坐标查光照，很容易让所有格子读到同一朵云。解决办法是给原图和光照图各用一套坐标。

**第一步，在顶点上算位置和时间。** 下面摘自 [BoardMagicCommon.cginc 第 15–22 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/BoardMagicCommon.cginc#L15-L22)。顶点可以理解成组成格子四边形的角。显卡会把角上的数值平滑传给内部像素。

```hlsl
float seconds=_PreviewTime>=0 ? _PreviewTime : _Time.y; // 验收用固定时间，实战用 Unity 时钟。
o.board=float3(                                        // 前两个数记录位置，最后一个数记录混合权重。
    (o.world-_Origin)/(_CellSize*9.0),                  // 减去棋盘起点，再除以整盘宽度，得到 0 到 1 的坐标。
    .5-.5*cos(seconds*.7853981634));                    // 0、2、4、8 秒的权重分别是 0、0.5、1、0。
```

**第二步，在每个像素上读两张图。** 下面摘自 [同文件第 79–86 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/BoardMagicCommon.cginc#L79-L86)。

```hlsl
half4 frames=tex2D(_BoardFrames,i.board.xy); // 读一次光照图，同时拿到 0 秒和 4 秒的数据。
half2 field=lerp(frames.rg,frames.ba,i.board.z); // 按权重混合两帧，得到当前亮纹和明暗。
fixed4 base=tex2D(_MainTex,i.uv)*i.color;   // 用原图集坐标读取棋格，保留顶点色和透明度。
base.rgb=base.rgb*_Tint.rgb*(field.y*.36h+.82h) // 从绿色或透明通道还原明暗，再乘章节底色。
    +_Glow.rgb*(field.x*_Strength);         // 亮纹按强度着色，与底色相加。
base.rgb=bossImpactColor(base.rgb,i.world); // 最后才应用实时命中反馈，避免烘焙图盖住技能。
return base;                                // 只改过 RGB，透明度仍来自原棋格。
```

`lerp` 就是按比例混合。若同一位置两帧亮度为 0.2 和 0.8，第 2 秒两边各取一半，结果是 0.5。明暗项里的 0.36 和 0.82 也有来历。[烘焙时](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/BoardMagicCommon.cginc#L63-L70)把有正负的明暗值 `s` 存成 `y = 0.5s + 0.5`。代回原来的 `1 + 0.18s`，展开就是 `0.82 + 0.36y`。明暗为零时乘数恰好是 1。

**第三步，在切章时决定走哪条路径。** [BoardView.Magic.cs 第 155–176 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Magic/BoardView.Magic.cs#L155-L176) 中的判断只在创建章节材质实例时执行。

```csharp
var nextOwned = new Material(material); // 复制本章材质，避免把运行时关键字写回公共模板。
if (material.HasProperty("_BoardFrames") && material.GetTexture("_BoardFrames") != null) // 旧包没有属性或图丢失时跳过。
{
    nextOwned.EnableKeyword("REVGAME_BOARD_LITE"); // 只有图存在时才启动轻量分支。
}
```

当前章的 81 格共享这个实例。切章时新旧资源可能短暂共存，[退出时由棋盘宿主销毁实例并归还章节资源](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Magic/BoardView.Magic.cs#L248-L265)。贴图跟着章节材质进入同一个包，不需要每格单独加载。

## 四、实测到底省了多少时间

**“没有调查，没有发言权”**。第一次测试看起来很快，但六章的 0 秒和 4 秒画面完全一样。先检查输出，再讨论省下来的毫秒数。

| 第三章 · 柔光程序版 | 同一柔光烘焙后 | 烘焙后 2 秒 |
|---|---|---|
| [![湖面柔光程序版](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-soft.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-soft.png) | [![湖面烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-after.png) | [![湖面2 秒](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-mid.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/03-mid.png) |

**先把两种变化分开。** 上表从左到右检查的是柔光自身的还原度。文章开头的对照则包含了去掉水波的美术调整。下面三轮的第三章计时在第 2 秒使用旧版水波公式作基线，最终版单独复测的柔光程序版为 1.300 ms、烘焙版为 1.204 ms。两组实验的基线不同，不能直接相减来分配收益。

### 三轮原始记录

Unity 2022.3.15f1c1，Intel Iris Xe 核显，Direct3D 11，960 × 960 离屏相机，81 个真实格子。表内每个箭头左侧为原程序路径，右侧为烘焙路径，单位都是毫秒，越小越好。

| 章节 | 第一轮 | 第二轮 | 第三轮 | 三轮均值 | 降幅 |
|---|---:|---:|---:|---:|---:|
| 星雾 | 1.850 → 1.254 | 1.133 → 0.740 | 1.848 → 1.227 | 1.610 → 1.074 | 33.3% |
| 林荫 | 1.555 → 0.946 | 1.428 → 1.060 | 1.795 → 1.226 | 1.593 → 1.077 | 32.4% |
| 湖面 | 1.451 → 1.160 | 0.957 → 0.739 | 1.527 → 1.235 | 1.312 → 1.045 | 20.4% |
| 沼泽 | 1.269 → 1.210 | 1.307 → 1.215 | 1.097 → 1.029 | 1.224 → 1.151 | 6.0% |
| 冰原 | 1.685 → 1.221 | 1.773 → 1.276 | 1.633 → 1.154 | 1.697 → 1.217 | 28.3% |
| 神殿 | 1.622 → 1.340 | 1.568 → 1.012 | 1.529 → 1.163 | 1.573 → 1.172 | 25.5% |
| 六章等权 | 1.572 → 1.188 | 1.361 → 1.007 | 1.571 → 1.172 | 1.502 → 1.123 | 25.2% |

[计时代码第 305–338 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Rendering/GameBoardMagicPreview.cs#L305-L338)先预热，再交替切换两条路径。每轮每条路径取 9 组，各自取中位数。每组的计时核心如下。

```csharp
var timer = System.Diagnostics.Stopwatch.StartNew(); // 预热和上一次同步之后再开表。
for (int frame = 0; frame < 8; frame++)              // 连画八次，分摊一次同步等待的成本。
{
    camera.Render();                                 // 相机、棋格和时间都固定，只切换着色路径。
}
RenderTexture.active = target;                       // 指向刚渲染完成的目标。
pixels.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);       // 读回一个像素，让 CPU 等到渲染结果可读。
timer.Stop();                                        // 记录这组总时间，后面再除以八。
```

以第一章为例，三轮原版中位数相加除以三得到 1.610 ms，烘焙版为 1.074 ms。降幅等于两者之差除以原值。总计行对六章等权，按未舍入的均值计算降幅。**平均每次少用约 0.379 ms**，包含相机提交和同步等待，不能等同于纯 GPU 时间，更不能据此宣称整场 FPS 或手机性能提升 25.2%。

[查看原始计时与画面指标 CSV](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/measurements.csv)。第四章只省约 0.073 ms，原实战变体已经去掉泥涡和气泡。若目标手机受显存带宽限制，最值得优先复测的就是这一章。

## 五、为什么第一次数据必须作废

| 第六章 · 原程序纹样 | 烘焙后 0 秒 | 烘焙后 4 秒 |
|---|---|---|
| [![神殿优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-before.png) | [![神殿烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-after.png) | [![神殿4 秒](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-end.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/06-end.png) |

**“通过实践而发现真理”**。这次踩到的坑很具体。六张 PNG 都写出来了，材质里却是 `m_Texture: {fileID: 0}`。首轮六章动态差异全部为 0，第六章与参考图的误差达到 0.06866。拿掉效果当然可能变快，但这不能算一次有效的画质对照。

[修复位置第 131–145 行](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Rendering/GameBoardMagicPreview.cs#L131-L145)按路径直接取持久化纹理。`Sprite.texture` 可能指向临时打包页，仅看编辑器预览不足以证明材质已经保存了正确引用。

```csharp
Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path); // 找源 PNG 对应的纹理对象。
if (texture == null || !EditorUtility.IsPersistent(texture))       // 空对象、临时对象都拒绝写入。
{
    throw new InvalidOperationException("格面贴图缺少持久化引用：" + path); // 报出具体文件，停止这次制作。
}
asset.SetTexture("_BoardFrames", texture); // 把可随资源包交付的对象绑定给本章材质。
EditorUtility.SetDirty(asset);              // 标记需要保存，由外层在六章处理后统一保存。
```

还有两个容易忽略的设置。第一，关闭 sRGB 和透明扩边，因为四个通道都存数据，导入器自动修色会改变数值。第二，这张 Sprite 要独立使用完整的 0 到 1 坐标，不能再被图集缩放、裁边或旋转。[独立贴图规则](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/ResourceBuild/GameResourceBuild.cs#L66-L78)和[图集收集条件](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/ResourceBuild/GameSpriteAtlasBuild.cs#L152-L179)要一起核对。

**怎样判断画面对得上？** [对照代码](https://github.com/Yokino337088/RevGame/blob/1edf04f8/RevGame_Client/UnityProject/RevGame.Unity/Assets/Editor/RevGame/Rendering/GameBoardMagicPreview.cs#L256-L274)固定绿色落点不动，每隔 8 个像素取一处，统计 RGB 绝对差的均值并除以 255。比较原版与烘焙版在 0 秒、4 秒的差异，取较大值作端点误差。再比较烘焙版自己的 0 秒和 4 秒，检查画面有没有真的动。

- 本项目端点误差上限为 0.012，动态差异下限为 0.0003。修复后六章的最大端点误差为 0.00214，最小动态差异为 0.00347。第三章端点参考使用新柔光。
- 平均误差会漏掉局部细线问题，两个端点也覆盖不了中间的运动。放大冰晶和神殿纹样，再看中间帧，才能判断是否接受淡入淡出的变化。
- 每章新增一张无 mipmap 的 RGBA32 纹理，864 × 864 × 4 字节约为 2.85 MiB。运行时多一次纹理采样。像素计算省下来多少，要和纹理读取、显存及切章时的峰值一起判断。

## 六、在自己的工程里复验

| 第二章 · 原程序 | 第二章 · 轻量路径 |
|---|---|
| [![林荫优化前](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-before.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-before.png) | [![林荫烘焙后](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-after.png)](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/images/board-bake-1edf04f8/02-after.png) |

在 RevGame 仓库根目录打开 PowerShell，先用 Unity 打开 `RevGame_Client/UnityProject/RevGame.Unity`，留在编辑态。**只想看效果先用 preview。bake 会重写六章 PNG 和材质引用**，先确认本地美术改动已经妥善保存。

```powershell
# 指向原工程和随仓库提供的命令行工具。
$project = 'RevGame_Client/UnityProject/RevGame.Unity'
$cli = 'RevGame_Client/UnityProject/Revolution.RevCLI/rev.py'
# 看原程序效果和调参响应，不重写烘焙资产。
py -3.13 $cli --project $project --mode live call game.board-magic.preview
# 确定要重烘时执行，生成双帧图并比较端点、动态和耗时。
py -3.13 $cli --project $project --mode live --timeout 600 call game.board-magic.bake
# 检查资源依赖、图集和分包规则。
py -3.13 $cli --project $project --mode live call game.resources.validate
```

1. 打开工程下的 `Temp/BoardMagicPreview`。同一章先对照 `_source.png` 和 `_lite.png`，再看 `_mid.png`、`_lite4.png`。需要保留的截图及时拷出 Temp，重启编辑器可能清掉它。
2. 看回执中的 30 项材质调节检查、端点误差、动态差异和离屏中位毫秒。当前代码重跑第三章会比较柔光程序版与烘焙版，不会自动切回旧水波。修改源纹样或速度后要重新烘焙。运行时循环仍固定为 8 秒。
3. 打包后检查每章的 `_Frames.png` 是否与对应的 `_Surface.mat` 在同一个章节包里。第三章沿用 `background_chapter03_lake`，所以包会更新。本次背景原图、动态贴图、背景材质与背景 Shader 都没有修改。
4. 本次 PC 构建生成 125 个资源包，映射检查未报错，253 份清单文件及配套元数据通过核验。离屏相机没有覆盖真实战斗中的技能叠加、切章峰值和移动设备带宽。移植时请在目标设备另测相同战斗，尤其注意 Boss 命中和落点提示。

**可以照搬的是判断顺序。** 先找出与玩家输入无关、每帧重复计算的图案。固定镜头和时间，确认烘焙后该动的还在动，再计时。如果效果依赖精确轨迹，或者节省的时间抵不过纹理成本，就保留实时计算。

[回到技术美术](https://github.com/Yokino337088/RevGame/wiki/技术美术)
