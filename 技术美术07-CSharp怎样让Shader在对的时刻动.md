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

## ⏱️ C# 写完一个 Float 后，GPU 在哪儿用它

🎛️ Unity 记录本次 Renderer 要用的值，提交绘制时把它配给 Shader。`_Progress=0.8` 给所有已选危险格同一时刻，各片元的 UV 不同，因此它们有的落在亮边，有的落在平填里。**C# 选时刻与输入，覆盖和插值提供片元位置，GPU 用两者一起算色。** [Unity MaterialPropertyBlock](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/MaterialPropertyBlock.html)

♻️ 回收时要知道谁拥有参数。多个系统给一个 Renderer 写变化时，统一读改写可避免互相盖过去；临时接手时保存前值，结束恢复。正式玩法发生与显示提交是两个阶段，降低显示帧率、按预算分帧提交或清掉表现，不应多扣一次血。 [RevGame 棋子表现所有权](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/PieceView.cs)

## ⏱️ 在正常播放之外验一次中断

♻️ 短效至少要想到四条收尾路径。动画正常走完、计时保护兜底、主动退场、对象借出给另一位。RevGame 的普通死亡让 Tween 和独立期限走同一个出口，先摘下回调，再允许归还。当你把同一组件换给新棋时，检查旧回调、Tween、Timer、参数块和业务 Id。这样即使有回调在下一帧到达，也能按绑定归属判断能不能执行。 [项目的统一退场入口](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Pieces/PieceView.cs) · [本轮复用实测](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%A3%8B%E5%AD%90%E6%BA%B6%E8%A7%A3%E5%90%8E%E6%80%8E%E6%A0%B7%E5%B9%B2%E5%87%80%E5%9C%B0%E5%9B%9E%E6%B1%A0)

## ⏱️ 持续时间、按帧取样和参数寿命分别管什么

🎛️ **进度是输入，Shader 负责根据收到的值画当前样子。** 举个示意。一个效果持续 `0.4s`，播到 `0.18s` 时连续进度就是 `0.45`。如果 C# 规定只提交 6 个等距样本，从 `0` 到 `1` 按 `floor(p*5)/5` 取，当前会提交 `0.4`。这是讲离散取样的例子，实际帧表以项目为准。RevGame 的 `ElementalImpact.shader` 接收 C# 的离散 `_Progress`。暂停在一个关键帧看效果时，轮廓和颜色应能与这份输入对得上。 [元素特效源码的进度约定](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Combat/ElementalImpact.shader#L1-L38)

🧩 **时间要选一个主人。** 大厅可以用连续时间表现按秒流动，玩法触发的命中效果则可由 C# 送入明确进度。若程序同时读全局 `_Time` 和每对象 `_Progress`，先说明哪个控制整体消失，哪个只负责一直滚的细纹。停住一个对象的进度时，第二个对象可照常播放。 [Unity 内置时间变量](https://docs.unity3d.com/2022.3/Documentation/Manual/SL-UnityShaderVariables.html)

🧪 **验第二次借出比只看首播更容易查串状态。** 给 A 和 B 提交 `0.25` 与 `0.75`，只终止 A 并回池，再把同一个实例借给 C。检查 C 的 Renderer（实际提交绘制的组件）在首帧现用参数，B 继续在自己的时间线上，旧 A 的回调也没有再写回来。找代码时沿「谁写属性块、谁停回调、谁清覆盖」三处走。清掉实例覆盖后它会回落到材质值，默认值也值得一块儿看。 [Unity Renderer 参数块](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Renderer.SetPropertyBlock.html) · [RevGame 回池实拍与源码](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%A3%8B%E5%AD%90%E6%BA%B6%E8%A7%A3%E5%90%8E%E6%80%8E%E6%A0%B7%E5%B9%B2%E5%87%80%E5%9C%B0%E5%9B%9E%E6%B1%A0)

## 📖 对照项目完整源码与逐行注释

📌 源码取自项目提交 `eee899b2`。展开第一栏可复制完整原文，第二栏逐行对照。注释的 L 后面是项目原文件行号，空行保留原样。

### 🔍 ElementalImpact.shader

[在项目中核对原文件与行号](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Combat/ElementalImpact.shader)

<details>
<summary>完整源码 · 142 行</summary>

```hlsl
// 火、水、圣光使用局部Sprite四边形的一次透明绘制，复用图集载体，不增加粒子系统、GrabPass或全屏后处理。
// 动画只读取离散_Progress，禁止使用_Time偷偷每帧推进；棋盘轮询提交哪一帧，GPU就画哪一帧。
Shader "RevGame/Combat/ElementalImpact"
{
    Properties
    {
        _FireBorder ("火焰范围方框", Range(0,1)) = 1
        _Opacity ("特效透明度", Range(0,1)) = 1
        [PerRendererData] _MainTex ("已有图集载体", 2D) = "white" {}
        [PerRendererData] _SpriteUV ("图集矩形", Vector) = (0,0,1,1)
        [PerRendererData] _Progress ("离散关键帧进度", Float) = 0
        [PerRendererData] _PatternCells ("真实爆区边长格数", Float) = 3
        _Element ("元素：0火焰 1水浪 2圣光", Float) = 0
        _Color ("精灵染色", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off ZWrite Off Lighting Off
        // 预乘透明保留深红/深蓝边缘，亮色棋盘上也能辨认轮廓；不依赖Bloom才能看见亮芯。
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex SpriteVert
            #pragma fragment Frag
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            float4 _SpriteUV;
            float _Progress, _PatternCells, _Element, _FireBorder, _Opacity;

            // 这些常数仅是美术的宽度、颜色与衰减曲线，不参与伤害、治疗或攻击时钟，因此不进策划表。
            float Ring(float radius, float center, float width)
            {
                return 1-smoothstep(width*.45,width,abs(radius-center));
            }

            float Spark(float2 position, float2 center, float size)
            {
                float2 d=abs(position-center);
                return saturate(1-min(d.x*3+d.y,d.x+d.y*3)/size);
            }

            half4 Fire(float2 uv, float t)
            {
                float2 p=uv*2-1;
                float radius=length(p);
                float rise=saturate(t*5);
                float life=saturate((1-t)*1.65);
                // 两条不同频率的横向火舌推动顶缘；不用多层噪声纹理或逐像素循环。
                float tongues=sin(p.x*12+t*17)*.16+sin(p.x*25-t*11)*.075;
                float top=lerp(-.45,.88,rise)+tongues;
                float base=smoothstep(-1,-.72,p.y);
                float crown=1-smoothstep(top-.20,top,p.y);
                float taper=saturate((top-p.y)*.8+.15);
                float sway=sin(p.y*7-t*16)*.065;
                float body=(1-smoothstep(.48*taper,.90*taper,abs(p.x+sway)))*base*crown*life;
                float inner=(1-smoothstep(.10*taper,.47*taper,abs(p.x-sway)))*base*crown*life;
                float hot=inner*inner;
                float shock=Ring(radius,lerp(.12,.95,saturate(t*2.2)),.075)*saturate(1-t*1.3);
                float flash=saturate(1-radius*2.3)*saturate(1-t*4.5);
                float embers=Spark(p,float2(-.55+sin(t*7)*.08,lerp(-.3,.88,t)),.11);
                embers+=Spark(p,float2(.48+sin(t*5+1)*.1,lerp(-.5,.75,t)),.085);
                // 方形边界仍对应真实3×3；主体火焰与亮芯抢眼，细格线只辅助辨认爆区。
                float border=1-smoothstep(.018,.055,abs(max(abs(p.x),abs(p.y))-.95));
                float2 cell=abs(frac(uv*_PatternCells)-.5);
                float grid=smoothstep(.45,.49,max(cell.x,cell.y))*.16;
                float ground=(border*.7+grid)*life*_FireBorder;
                float alpha=saturate(body*.94+shock*.8+flash+embers*life+ground*.48);
                half3 color=lerp(half3(.55,.025,.005),half3(1,.22,.015),saturate(body*1.5));
                color=lerp(color,half3(1,.78,.08),saturate(inner+shock*.75));
                color=lerp(color,half3(1,1,.78),saturate(hot+flash));
                return half4(color,alpha);
            }

            half4 Water(float2 uv, float t)
            {
                float2 p=uv*2-1;
                float sway=sin(uv.x*14-t*13)*.2;
                float distance=abs(p.y-sway);
                float ends=smoothstep(0,.10,uv.x)*(1-smoothstep(.90,1,uv.x));
                float band=(1-smoothstep(.19,.58,distance))*ends;
                float core=(1-smoothstep(.045,.20,distance))*ends;
                float crest=1-smoothstep(.025,.10,abs(p.y-sway-.24));
                float foam=crest*ends*(.55+.45*sin(uv.x*25-t*18));
                float tail=1-smoothstep(.025,.10,abs(p.y+sway*.8+.22));
                float impact=Ring(length((p-float2(.65,0))*float2(.8,1.3)),lerp(.1,.6,t),.065);
                float drops=Spark(p,float2(.12,lerp(.1,.8,t)),.09)+Spark(p,float2(.65,lerp(.1,-.8,t)),.09);
                float alpha=saturate(band*.88+foam*.8+tail*ends*.4+impact*.55+drops);
                half3 color=lerp(half3(.015,.12,.48),half3(.04,.65,1),band);
                color=lerp(color,half3(.78,1,1),saturate(core*.8+foam+impact*.7));
                return half4(color,alpha*saturate((1-t)*3));
            }

            half4 Holy(float2 uv, float t)
            {
                float2 p=uv*2-1;
                float2 ground=(p-float2(0,-.35))*float2(1,2.2);
                float radius=length(ground);
                float ring=Ring(radius,.62,.06)+Ring(radius,.85,.035)*.7;
                float pulse=.75+.25*sin(t*12);
                float beam=(1-smoothstep(.13,.40,abs(p.x)))*smoothstep(-.65,-.30,p.y)*(1-smoothstep(.7,1,p.y));
                float pillar=(1-smoothstep(.025,.12,abs(p.x)))*smoothstep(-.55,-.30,p.y)*(1-smoothstep(.65,.95,p.y));
                float2 star=p-float2(0,.28);
                float cross=(1-smoothstep(.055,.11,min(abs(star.x),abs(star.y))))*(1-smoothstep(.20,.45,max(abs(star.x),abs(star.y))));
                float small=Spark(p,float2(-.55,lerp(-.45,.55,t)),.13)+Spark(p,float2(.55,lerp(-.20,.80,t)),.10);
                float alpha=saturate(ring*.85*pulse+beam*.55+pillar*.6+cross+small);
                half3 color=lerp(half3(.18,.40,.11),half3(1,.70,.12),saturate(ring+beam));
                color=lerp(color,half3(1,1,.86),saturate(pillar+cross+small));
                return half4(color,alpha*saturate(t*7)*saturate((1-t)*3));
            }

            fixed4 Frag(v2f input) : SV_Target
            {
                float2 uv=(input.texcoord-_SpriteUV.xy)/max(_SpriteUV.zw-_SpriteUV.xy,.00001);
                half4 color;
                if (_Element < .5)
                {
                    color=Fire(uv,_Progress);
                }
                else if (_Element < 1.5)
                {
                    color=Water(uv,_Progress);
                }
                else
                {
                    color=Holy(uv,_Progress);
                }
                // 材质、Sprite图集和对象颜色继续遵守SpriteRenderer契约；只在最终输出做一次预乘。
                color*=input.color;
                color.a*=_Opacity;
                color.rgb*=color.a;
                return color;
            }
            ENDCG
        }
    }
}
```

</details>

<details>
<summary>带逐行注释的完整版</summary>

```hlsl
// L001 这一版用同一规则接受元素、图集矩形和分段时间，三个材质只是改变输入。
// 火、水、圣光使用局部Sprite四边形的一次透明绘制，复用图集载体，不增加粒子系统、GrabPass或全屏后处理。
// L002 源码提示。动画只读取离散_Progress，禁止使用_Time偷偷每帧推进。棋盘轮询提交哪一帧，GPU就画哪一帧。
// 动画只读取离散_Progress，禁止使用_Time偷偷每帧推进；棋盘轮询提交哪一帧，GPU就画哪一帧。
// L003 注册项目着色器 「RevGame/Combat/ElementalImpact」
Shader "RevGame/Combat/ElementalImpact"
// L004 进入代码或声明的范围
{
    // L005 进入可配置属性的声明段
    Properties
    // L006 进入代码或声明的范围
    {
        // L007 声明 「_FireBorder」（火焰范围方框），输入类型与范围为 「Range(0,1)」，默认 「1」
        _FireBorder ("火焰范围方框", Range(0,1)) = 1
        // L008 声明 「_Opacity」（特效透明度），输入类型与范围为 「Range(0,1)」，默认 「1」
        _Opacity ("特效透明度", Range(0,1)) = 1
        // L009 声明 「_MainTex」（已有图集载体），输入类型与范围为 「2D」，默认 「"white"」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _MainTex ("已有图集载体", 2D) = "white" {}
        // L010 声明 「_SpriteUV」（图集矩形），输入类型与范围为 「Vector」，默认 「(0,0,1,1)」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _SpriteUV ("图集矩形", Vector) = (0,0,1,1)
        // L011 声明 「_Progress」（离散关键帧进度），输入类型与范围为 「Float」，默认 「0」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _Progress ("离散关键帧进度", Float) = 0
        // L012 声明 「_PatternCells」（真实爆区边长格数），输入类型与范围为 「Float」，默认 「3」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _PatternCells ("真实爆区边长格数", Float) = 3
        // L013 声明 「_Element」（元素：0火焰 1水浪 2圣光），输入类型与范围为 「Float」，默认 「0」
        _Element ("元素：0火焰 1水浪 2圣光", Float) = 0
        // L014 声明 「_Color」（精灵染色），输入类型与范围为 「Color」，默认 「(1,1,1,1)」
        _Color ("精灵染色", Color) = (1,1,1,1)
        // L015 声明 「_RendererColor」（RendererColor），输入类型与范围为 「Color」，默认 「(1,1,1,1)」。常规 Inspector 隐藏此项，适合由接线或 UI 运行时提供
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        // L016 声明 「_Flip」（Flip），输入类型与范围为 「Vector」，默认 「(1,1,1,1)」。常规 Inspector 隐藏此项，适合由接线或 UI 运行时提供
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        // L017 声明 「_AlphaTex」（Alpha），输入类型与范围为 「2D」，默认 「"white"」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _AlphaTex ("Alpha", 2D) = "white" {}
        // L018 声明 「_EnableExternalAlpha」（External Alpha），输入类型与范围为 「Float」，默认 「0」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _EnableExternalAlpha ("External Alpha", Float) = 0
    // L019 收束当前代码或声明的范围
    }
    // L020 进入一套可选的着色方案
    SubShader
    // L021 进入代码或声明的范围
    {
        // L022 给引擎标记排队、呈现类型或图集能力。Queue 用 Transparent、RenderType 用 Transparent、CanUseSpriteAtlas 用 True
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        // L023 配置三角形正面或背面剔除 「Off」。配置深度缓冲是否更新 「Off」。配置这一绘制方案的传统光照状态 「Off」
        Cull Off ZWrite Off Lighting Off
        // L024 源码提示。预乘透明保留深红/深蓝边缘，亮色棋盘上也能辨认轮廓。不依赖Bloom才能看见亮芯。
        // 预乘透明保留深红/深蓝边缘，亮色棋盘上也能辨认轮廓；不依赖Bloom才能看见亮芯。
        // L025 配置来源与底色的混合因子 「One」。用输出 RGB 加上按一减源 Alpha 缩放的已有颜色
        Blend One OneMinusSrcAlpha
        // L026 定义一次绘制及它需要的程序与状态
        Pass
        // L027 进入代码或声明的范围
        {
            // L028 从此处开始编译着色程序
            CGPROGRAM
            // L029 把 「SpriteVert」 指定为顶点入口，负责顶点输出和要插值的数据
            #pragma vertex SpriteVert
            // L030 把 「Frag」 指定为片元入口，为覆盖位置算出颜色等输出
            #pragma fragment Frag
            // L031 为开关 「multi_compile _ ETC1_EXTERNAL_ALPHA」 生成候选编译形态，目标构建决定保留组合
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            // L032 在编译前引入 「"UnitySprites.cginc"」 的类型、宏和函数供后面的阶段使用
            #include "UnitySprites.cginc"
            // L033 声明 「_SpriteUV」 为 「float4」 类型的数据，后续按这些名字读取或写入
            float4 _SpriteUV;
            // L034 声明 「_Progress, _PatternCells, _Element, _FireBorder, _Opacity」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _Progress, _PatternCells, _Element, _FireBorder, _Opacity;

            // L036 源码提示。这些常数仅是美术的宽度、颜色与衰减曲线，不参与伤害、治疗或攻击时钟，因此不进策划表。
            // 这些常数仅是美术的宽度、颜色与衰减曲线，不参与伤害、治疗或攻击时钟，因此不进策划表。
            // L037 定义 「Ring」，用 「float radius, float center, float width」 作输入，返回 「float」，封装接下来的计算以供其它阶段或函数重复调用
            float Ring(float radius, float center, float width)
            // L038 进入代码或声明的范围
            {
                // L039 把 「1-smoothstep(width*.45,width,abs(radius-center))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值） 作为当前函数结果交回
                return 1-smoothstep(width*.45,width,abs(radius-center));
            // L040 收束当前代码或声明的范围
            }

            // L042 定义 「Spark」，用 「float2 position, float2 center, float size」 作输入，返回 「float」，封装接下来的计算以供其它阶段或函数重复调用
            float Spark(float2 position, float2 center, float size)
            // L043 进入代码或声明的范围
            {
                // L044 声明并将 「d」设为 「abs(position-center)」（abs 取绝对值）
                float2 d=abs(position-center);
                // L045 把 「saturate(1-min(d.x*3+d.y,d.x+d.y*3)/size)」（saturate 限制到 0～1；min 取较小的值） 作为当前函数结果交回
                return saturate(1-min(d.x*3+d.y,d.x+d.y*3)/size);
            // L046 收束当前代码或声明的范围
            }

            // L048 定义 「Fire」，用 「float2 uv, float t」 作输入，返回 「half4」，封装接下来的计算以供其它阶段或函数重复调用
            half4 Fire(float2 uv, float t)
            // L049 进入代码或声明的范围
            {
                // L050 声明并将 「p」（当前片元的位置向量）设为 「uv*2-1」
                float2 p=uv*2-1;
                // L051 声明并将 「radius」（到中心的距离或效果半径，以定义式为准）设为 「length(p)」（length 取向量长度，即到局部零点的距离）
                float radius=length(p);
                // L052 声明并将 「rise」设为 「saturate(t*5)」（saturate 限制到 0～1）
                float rise=saturate(t*5);
                // L053 声明并将 「life」设为 「saturate((1-t)*1.65)」（saturate 限制到 0～1）
                float life=saturate((1-t)*1.65);
                // L054 源码提示。两条不同频率的横向火舌推动顶缘。不用多层噪声纹理或逐像素循环。
                // 两条不同频率的横向火舌推动顶缘；不用多层噪声纹理或逐像素循环。
                // L055 声明并将 「tongues」设为 「sin(p.x*12+t*17)*.16+sin(p.x*25-t*11)*.075」（sin 算正弦周期波）
                float tongues=sin(p.x*12+t*17)*.16+sin(p.x*25-t*11)*.075;
                // L056 声明并将 「top」设为 「lerp(-.45,.88,rise)+tongues」（lerp 用第三项作权重，在前两个输入之间插值）
                float top=lerp(-.45,.88,rise)+tongues;
                // L057 声明并将 「base」设为 「smoothstep(-1,-.72,p.y)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float base=smoothstep(-1,-.72,p.y);
                // L058 声明并将 「crown」设为 「1-smoothstep(top-.20,top,p.y)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float crown=1-smoothstep(top-.20,top,p.y);
                // L059 声明并将 「taper」设为 「saturate((top-p.y)*.8+.15)」（saturate 限制到 0～1）
                float taper=saturate((top-p.y)*.8+.15);
                // L060 声明并将 「sway」设为 「sin(p.y*7-t*16)*.065」（sin 算正弦周期波）
                float sway=sin(p.y*7-t*16)*.065;
                // L061 声明并将 「body」（主体覆盖强度）设为 「(1-smoothstep(.48*taper,.90*taper,abs(p.x+sway)))*base*crown*life」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                float body=(1-smoothstep(.48*taper,.90*taper,abs(p.x+sway)))*base*crown*life;
                // L062 声明并将 「inner」设为 「(1-smoothstep(.10*taper,.47*taper,abs(p.x-sway)))*base*crown*life」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                float inner=(1-smoothstep(.10*taper,.47*taper,abs(p.x-sway)))*base*crown*life;
                // L063 声明并将 「hot」设为 「inner*inner」
                float hot=inner*inner;
                // L064 声明并将 「shock」设为 「Ring(radius,lerp(.12,.95,saturate(t*2.2)),.075)*saturate(1-t*1.3)」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                float shock=Ring(radius,lerp(.12,.95,saturate(t*2.2)),.075)*saturate(1-t*1.3);
                // L065 声明并将 「flash」设为 「saturate(1-radius*2.3)*saturate(1-t*4.5)」（saturate 限制到 0～1）
                float flash=saturate(1-radius*2.3)*saturate(1-t*4.5);
                // L066 声明并将 「embers」设为 「Spark(p,float2(-.55+sin(t*7)*.08,lerp(-.3,.88,t)),.11)」（sin 算正弦周期波；lerp 用第三项作权重，在前两个输入之间插值）
                float embers=Spark(p,float2(-.55+sin(t*7)*.08,lerp(-.3,.88,t)),.11);
                // L067 将 「embers」在现有值上加 「Spark(p,float2(.48+sin(t*5+1)*.1,lerp(-.5,.75,t)),.085)」（sin 算正弦周期波；lerp 用第三项作权重，在前两个输入之间插值）
                embers+=Spark(p,float2(.48+sin(t*5+1)*.1,lerp(-.5,.75,t)),.085);
                // L068 源码提示。方形边界仍对应真实3×3。主体火焰与亮芯抢眼，细格线只辅助辨认爆区。
                // 方形边界仍对应真实3×3；主体火焰与亮芯抢眼，细格线只辅助辨认爆区。
                // L069 声明并将 「border」设为 「1-smoothstep(.018,.055,abs(max(abs(p.x),abs(p.y))-.95))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值；max 取较大的值）
                float border=1-smoothstep(.018,.055,abs(max(abs(p.x),abs(p.y))-.95));
                // L070 声明并将 「cell」（当前棋格或噪声格中的数据）设为 「abs(frac(uv*_PatternCells)-.5)」（abs 取绝对值；frac 取小数部分，折到一个循环或一格内）
                float2 cell=abs(frac(uv*_PatternCells)-.5);
                // L071 声明并将 「grid」设为 「smoothstep(.45,.49,max(cell.x,cell.y))*.16」（smoothstep 按两个边界把第三项平滑过渡为 0～1；max 取较大的值）
                float grid=smoothstep(.45,.49,max(cell.x,cell.y))*.16;
                // L072 声明并将 「ground」设为 「(border*.7+grid)*life*_FireBorder」
                float ground=(border*.7+grid)*life*_FireBorder;
                // L073 声明并将 「alpha」（透明度或覆盖权重）设为 「saturate(body*.94+shock*.8+flash+embers*life+ground*.48)」（saturate 限制到 0～1）
                float alpha=saturate(body*.94+shock*.8+flash+embers*life+ground*.48);
                // L074 声明并将 「color」（当前计算出的颜色）设为 「lerp(half3(.55,.025,.005),half3(1,.22,.015),saturate(body*1.5))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                half3 color=lerp(half3(.55,.025,.005),half3(1,.22,.015),saturate(body*1.5));
                // L075 将 「color」（当前计算出的颜色）设为 「lerp(color,half3(1,.78,.08),saturate(inner+shock*.75))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                color=lerp(color,half3(1,.78,.08),saturate(inner+shock*.75));
                // L076 将 「color」（当前计算出的颜色）设为 「lerp(color,half3(1,1,.78),saturate(hot+flash))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                color=lerp(color,half3(1,1,.78),saturate(hot+flash));
                // L077 把 「half4(color,alpha)」 作为当前函数结果交回
                return half4(color,alpha);
            // L078 收束当前代码或声明的范围
            }

            // L080 定义 「Water」，用 「float2 uv, float t」 作输入，返回 「half4」，封装接下来的计算以供其它阶段或函数重复调用
            half4 Water(float2 uv, float t)
            // L081 进入代码或声明的范围
            {
                // L082 声明并将 「p」（当前片元的位置向量）设为 「uv*2-1」
                float2 p=uv*2-1;
                // L083 声明并将 「sway」设为 「sin(uv.x*14-t*13)*.2」（sin 算正弦周期波）
                float sway=sin(uv.x*14-t*13)*.2;
                // L084 声明并将 「distance」设为 「abs(p.y-sway)」（abs 取绝对值）
                float distance=abs(p.y-sway);
                // L085 声明并将 「ends」设为 「smoothstep(0,.10,uv.x)*(1-smoothstep(.90,1,uv.x))」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float ends=smoothstep(0,.10,uv.x)*(1-smoothstep(.90,1,uv.x));
                // L086 声明并将 「band」设为 「(1-smoothstep(.19,.58,distance))*ends」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float band=(1-smoothstep(.19,.58,distance))*ends;
                // L087 声明并将 「core」（效果亮芯）设为 「(1-smoothstep(.045,.20,distance))*ends」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float core=(1-smoothstep(.045,.20,distance))*ends;
                // L088 声明并将 「crest」（显现边缘要比较的位置）设为 「1-smoothstep(.025,.10,abs(p.y-sway-.24))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                float crest=1-smoothstep(.025,.10,abs(p.y-sway-.24));
                // L089 声明并将 「foam」设为 「crest*ends*(.55+.45*sin(uv.x*25-t*18))」（sin 算正弦周期波）
                float foam=crest*ends*(.55+.45*sin(uv.x*25-t*18));
                // L090 声明并将 「tail」设为 「1-smoothstep(.025,.10,abs(p.y+sway*.8+.22))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                float tail=1-smoothstep(.025,.10,abs(p.y+sway*.8+.22));
                // L091 声明并将 「impact」设为 「Ring(length((p-float2(.65,0))*float2(.8,1.3)),lerp(.1,.6,t),.065)」（length 取向量长度，即到局部零点的距离；lerp 用第三项作权重，在前两个输入之间插值）
                float impact=Ring(length((p-float2(.65,0))*float2(.8,1.3)),lerp(.1,.6,t),.065);
                // L092 声明并将 「drops」设为 「Spark(p,float2(.12,lerp(.1,.8,t)),.09)+Spark(p,float2(.65,lerp(.1,-.8,t)),.09)」（lerp 用第三项作权重，在前两个输入之间插值）
                float drops=Spark(p,float2(.12,lerp(.1,.8,t)),.09)+Spark(p,float2(.65,lerp(.1,-.8,t)),.09);
                // L093 声明并将 「alpha」（透明度或覆盖权重）设为 「saturate(band*.88+foam*.8+tail*ends*.4+impact*.55+drops)」（saturate 限制到 0～1）
                float alpha=saturate(band*.88+foam*.8+tail*ends*.4+impact*.55+drops);
                // L094 声明并将 「color」（当前计算出的颜色）设为 「lerp(half3(.015,.12,.48),half3(.04,.65,1),band)」（lerp 用第三项作权重，在前两个输入之间插值）
                half3 color=lerp(half3(.015,.12,.48),half3(.04,.65,1),band);
                // L095 将 「color」（当前计算出的颜色）设为 「lerp(color,half3(.78,1,1),saturate(core*.8+foam+impact*.7))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                color=lerp(color,half3(.78,1,1),saturate(core*.8+foam+impact*.7));
                // L096 把 「half4(color,alpha*saturate((1-t)*3))」（saturate 限制到 0～1） 作为当前函数结果交回
                return half4(color,alpha*saturate((1-t)*3));
            // L097 收束当前代码或声明的范围
            }

            // L099 定义 「Holy」，用 「float2 uv, float t」 作输入，返回 「half4」，封装接下来的计算以供其它阶段或函数重复调用
            half4 Holy(float2 uv, float t)
            // L100 进入代码或声明的范围
            {
                // L101 声明并将 「p」（当前片元的位置向量）设为 「uv*2-1」
                float2 p=uv*2-1;
                // L102 声明并将 「ground」设为 「(p-float2(0,-.35))*float2(1,2.2)」
                float2 ground=(p-float2(0,-.35))*float2(1,2.2);
                // L103 声明并将 「radius」（到中心的距离或效果半径，以定义式为准）设为 「length(ground)」（length 取向量长度，即到局部零点的距离）
                float radius=length(ground);
                // L104 声明并将 「ring」设为 「Ring(radius,.62,.06)+Ring(radius,.85,.035)*.7」
                float ring=Ring(radius,.62,.06)+Ring(radius,.85,.035)*.7;
                // L105 声明并将 「pulse」（随时间变化的亮度权重）设为 「.75+.25*sin(t*12)」（sin 算正弦周期波）
                float pulse=.75+.25*sin(t*12);
                // L106 声明并将 「beam」设为 「(1-smoothstep(.13,.40,abs(p.x)))*smoothstep(-.65,-.30,p.y)*(1-smoothstep(.7,1,p.y))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                float beam=(1-smoothstep(.13,.40,abs(p.x)))*smoothstep(-.65,-.30,p.y)*(1-smoothstep(.7,1,p.y));
                // L107 声明并将 「pillar」设为 「(1-smoothstep(.025,.12,abs(p.x)))*smoothstep(-.55,-.30,p.y)*(1-smoothstep(.65,.95,p.y))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                float pillar=(1-smoothstep(.025,.12,abs(p.x)))*smoothstep(-.55,-.30,p.y)*(1-smoothstep(.65,.95,p.y));
                // L108 声明并将 「star」设为 「p-float2(0,.28)」
                float2 star=p-float2(0,.28);
                // L109 声明并将 「cross」设为 「(1-smoothstep(.055,.11,min(abs(star.x),abs(star.y))))*(1-smoothstep(.20,.45,max(abs(star.x),abs(star.y))))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；min 取较小的值；abs 取绝对值；max 取较大的值）
                float cross=(1-smoothstep(.055,.11,min(abs(star.x),abs(star.y))))*(1-smoothstep(.20,.45,max(abs(star.x),abs(star.y))));
                // L110 声明并将 「small」设为 「Spark(p,float2(-.55,lerp(-.45,.55,t)),.13)+Spark(p,float2(.55,lerp(-.20,.80,t)),.10)」（lerp 用第三项作权重，在前两个输入之间插值）
                float small=Spark(p,float2(-.55,lerp(-.45,.55,t)),.13)+Spark(p,float2(.55,lerp(-.20,.80,t)),.10);
                // L111 声明并将 「alpha」（透明度或覆盖权重）设为 「saturate(ring*.85*pulse+beam*.55+pillar*.6+cross+small)」（saturate 限制到 0～1）
                float alpha=saturate(ring*.85*pulse+beam*.55+pillar*.6+cross+small);
                // L112 声明并将 「color」（当前计算出的颜色）设为 「lerp(half3(.18,.40,.11),half3(1,.70,.12),saturate(ring+beam))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                half3 color=lerp(half3(.18,.40,.11),half3(1,.70,.12),saturate(ring+beam));
                // L113 将 「color」（当前计算出的颜色）设为 「lerp(color,half3(1,1,.86),saturate(pillar+cross+small))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                color=lerp(color,half3(1,1,.86),saturate(pillar+cross+small));
                // L114 把 「half4(color,alpha*saturate(t*7)*saturate((1-t)*3))」（saturate 限制到 0～1） 作为当前函数结果交回
                return half4(color,alpha*saturate(t*7)*saturate((1-t)*3));
            // L115 收束当前代码或声明的范围
            }

            // L117 定义 「Frag」，用 「v2f input」 作输入，返回 「fixed4」，根据输入片元数据计算输出
            fixed4 Frag(v2f input) : SV_Target
            // L118 进入代码或声明的范围
            {
                // L119 声明并将 「uv」（取样或图案坐标）设为 「(input.texcoord-_SpriteUV.xy)/max(_SpriteUV.zw-_SpriteUV.xy,.00001)」（max 取较大的值）
                float2 uv=(input.texcoord-_SpriteUV.xy)/max(_SpriteUV.zw-_SpriteUV.xy,.00001);
                // L120 声明 「color」 为 「half4」 类型的数据，后续按这些名字读取或写入
                half4 color;
                // L121 只在满足条件时走此分支 「_Element < .5」
                if (_Element < .5)
                // L122 进入代码或声明的范围
                {
                    // L123 当选中的元素分支为火时，把格内 UV 和已推进的进度送去火焰图形函数。
                    color=Fire(uv,_Progress);
                // L124 收束当前代码或声明的范围
                }
                // L125 前面的分支未命中，再判断 「_Element < 1.5」
                else if (_Element < 1.5)
                // L126 进入代码或声明的范围
                {
                    // L127 水元素分支改用水纹与波圈的计算，时间仍由项目表现层送来。
                    color=Water(uv,_Progress);
                // L128 收束当前代码或声明的范围
                }
                // L129 此前的条件都未满足，转入补充分支
                else
                // L130 进入代码或声明的范围
                {
                    // L131 圣光分支改用圣光的阶段图形，共用颜色输出和透明混合规则。
                    color=Holy(uv,_Progress);
                // L132 收束当前代码或声明的范围
                }
                // L133 源码提示。材质、Sprite图集和对象颜色继续遵守SpriteRenderer契约。只在最终输出做一次预乘。
                // 材质、Sprite图集和对象颜色继续遵守SpriteRenderer契约；只在最终输出做一次预乘。
                // L134 将 「color」（当前计算出的颜色）将现有值逐分量乘 「input.color」
                color*=input.color;
                // L135 将 「color.a」将现有值逐分量乘 「_Opacity」
                color.a*=_Opacity;
                // L136 将 「color.rgb」将现有值逐分量乘 「color.a」
                color.rgb*=color.a;
                // L137 把 「color」 作为当前函数结果交回
                return color;
            // L138 收束当前代码或声明的范围
            }
            // L139 结束当前着色程序，同时闭合这一行上剩余的 Pass 或 ShaderLab 范围
            ENDCG
        // L140 收束当前代码或声明的范围
        }
    // L141 收束当前代码或声明的范围
    }
// L142 收束当前代码或声明的范围
}
```

</details>

---

[栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [上一篇 · 透明叠加和遮挡怎么排](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF06-%E9%80%8F%E6%98%8E%E5%8F%A0%E5%8A%A0%E5%92%8C%E9%81%AE%E6%8C%A1%E6%80%8E%E4%B9%88%E6%8E%92) · [下一篇 · 静态背景怎么有水波和风雪](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF08-%E9%9D%99%E6%80%81%E8%83%8C%E6%99%AF%E6%80%8E%E4%B9%88%E6%9C%89%E6%B0%B4%E6%B3%A2%E5%92%8C%E9%A3%8E%E9%9B%AA)
