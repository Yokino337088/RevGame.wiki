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

## 🧪 给 AI 的任务要能判卷

| 写进需求 | 怎样写得可验证 |
| --- | --- |
| 哪一处该变 | 指定场景、对象和可见区域，比如大厅水塘。让 AI 先定位真正绘制它的 Renderer。 |
| 对照条件 | 明确保持原画、遮罩、镜头尺寸和时间。只调一个可指出名字的参数。 |
| C# 怎样用 | 写清参数谁持有、何时设置、退场怎样恢复。效果时钟与伤害结算分别验。 |
| 哪些叫完成 | 要副本数值读回、两张真实画面、影响区域检查和清理结果。涉及出包时再加目标包复测。 |

🔬 **让 AI 说出失败时会查哪一层。** 找不到效果时先查真实绑定，颜色不对先查导入的 sRGB 和 Alpha，编译或包不对时查目标 API、清单和变体。这样能把截图上的现象变成下一步操作。 [真包排错](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF16-%E4%B8%BA%E4%BB%80%E4%B9%88%E7%BC%96%E8%BE%91%E5%99%A8%E6%AD%A3%E5%B8%B8%E7%9C%9F%E5%8C%85%E5%8D%B4%E7%B2%89%E5%B1%8F)

🧰 **把简单任务交给最小改法。** 已有同类画面时用材质副本和原贴图更容易对照；只有表达不了的部分才补 Shader。局部小公式容易用节点或 AI 快速验证，接到正式场景还要查 C# 生命周期与平台。 [完整大厅实战](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%8A%8A%E5%A4%A7%E5%8E%85%E6%B0%B4%E6%B3%A2%E8%B0%83%E6%9F%94%E4%B8%80%E7%82%B9)

## 🤖 给 AI 一道能判对错的像素题

🎯 **用输入、覆盖、输出描述效果。** 例如输入是原图、只包含河面的灰度遮罩和一份时间。覆盖是完整背景，河外区域希望保持原图。输出是在河内取样点随时间左右移动，其它视觉值先固定。把同一时刻前后图都留出来，再决定接近目标的幅度。 [Khronos 采样规则](https://docs.vulkan.org/spec/latest/chapters/textures.html)

🧪 用 AI 写新公式时，让它指出输出的 RGB 和 Alpha 分别是什么、是否匹配混合、什么时候应该读图集 UV。复用现有效果时先对照原着色器中这些行，从 C# 的进度走到 GPU 最后写色的地方，才能看懂截图改变的原因。

## 🧾 让 AI 把可见结果和回执同时交出来

🤖 写实战任务可以指定三项判卷。截图要带阶段名；阶段要有数值读回，例如 `_Dissolve` 单调增加；下一位借用者要核对实例 ID 和新角色 ID。再告诉 AI 哪些是临时测试素材，超时后先退场，再删本轮文件。完成标准就能用场景证据检查。 [本轮可复跑模板](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%A3%8B%E5%AD%90%E6%BA%B6%E8%A7%A3%E5%90%8E%E6%80%8E%E6%A0%B7%E5%B9%B2%E5%87%80%E5%9C%B0%E5%9B%9E%E6%B1%A0)

## 🤖 给 AI 一份它能实测的任务

🧩 **把愿望翻译成可核对的输入与输出。** 例如「请在 RevGame 的 Built-in 测试工程，从当前大厅 Renderer 读取实际材质和 `_RegionMask`。固定相机和背景时间，复制材质，仅将 `_WaterAmount` 由 `0.006` 改为 `0.002`。水塘区域比对实际偏移，屋顶找一个边缘作参照。读取最终生效的键，再把显示恢复。附上真实帧、测试模式和读回结果。」AI 就能从 Shader、材质和 C# 找到每个值的主人，也知道何时该认为工作完成。 [大厅复跑步骤](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%8A%8A%E5%A4%A7%E5%8E%85%E6%B0%B4%E6%B3%A2%E8%B0%83%E6%9F%94%E4%B8%80%E7%82%B9)

🧪 **给 AI 两个能失败的反例。** 先让对照用同一个时间，之后给水区的遮罩临时设为零，在测试副本上看水波偏移消失时是否仍有亮纹。这能独立验证「取图怎么扭」和「颜色怎么加」。再走一次退出重入，防止参数写到了共享材质或上一轮视图继续持有旧覆盖。Frame Debugger 中的实际材质与截图可互相证实，像素读数和设置都能追。 [Renderer 覆盖](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Renderer.SetPropertyBlock.html) · [Unity Frame Debugger](https://docs.unity3d.com/2022.3/Documentation/Manual/FrameDebugger.html)

📝 把工程和平台都写进去。项目既有 `CGPROGRAM` 示例可当 Built-in 参考。若目标是 URP 或 Shader Graph，先核对生成目标、实际 Pass 与 UI 裁剪接口再迁移。最后请 AI 分别给出「改了哪份规则」「样本中实际确认什么」「哪些条件尚未实测」。别收一句“效果很炫”就走，下一位能按同一处坐标按出同样的结果才好接手。 [Unity 渲染管线](https://docs.unity3d.com/2022.3/Documentation/Manual/render-pipelines-overview.html) · [Unity 的着色语言与目标](https://docs.unity3d.com/2022.3/Documentation/Manual/SL-ShadingLanguage.html)

## 📖 对照项目完整源码与逐行注释

📌 源码取自项目提交 `eee899b2`。展开第一栏可复制完整原文，第二栏逐行对照。注释的 L 后面是项目原文件行号，空行保留原样。

### 🔍 LobbyMagicCottage.shader

[在项目中核对原文件与行号](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Background/LobbyMagicCottage.shader)

<details>
<summary>完整源码 · 89 行</summary>

```hlsl
// 小屋原画的局部魔法动效：RGB遮罩分别限定天空/水面/晶石药瓶发光，屋体与人物站台保持稳定。
Shader "RevGame/Background/LobbyMagicCottage"
{
    Properties
    {
        _ChapterTex ("大厅小屋原画", 2D) = "white" {}
        _RegionMask ("R天空G水面B发光遮罩", 2D) = "black" {}
        _NatureMask ("R草木G小屋B烟囱遮罩", 2D) = "black" {}
        _WaterAmount ("水面折射幅度", Range(0,.015)) = .006
        _WaterSpeed ("水波速度", Range(0,3)) = .8
        _WaterLight ("水波亮纹强度", Range(0,1)) = .32
        _WindAmount ("草木摆动幅度", Range(0,.012)) = .0045
        _WindSpeed ("风速", Range(0,3)) = 1.2
        _MagicGlow ("魔法晶石柔光", Range(0,1)) = .55
        _CottageMagic ("小屋魔法扫光与光点", Range(0,1)) = .38
        _SmokeAmount ("烟囱烟雾摆动", Range(0,.01)) = .003
        _SkyGlow ("天空日照变化", Range(0,.15)) = .025
        _EffectTime ("时钟 -1跟随Unity", Float) = -1
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _ChapterTex, _RegionMask, _NatureMask;
            float _WaterAmount, _WaterSpeed, _WaterLight, _WindAmount, _WindSpeed;
            float _MagicGlow, _CottageMagic, _SmokeAmount, _SkyGlow, _EffectTime;
            struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(app v)
            {
                v2f o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float t=_EffectTime>=0?_EffectTime:_Time.y;
                float3 mask=tex2D(_RegionMask,i.uv).rgb;
                float3 nature=tex2D(_NatureMask,i.uv).rgb;
                // 两个方向的周期波叠加：频率/速度不同才能看见交叉波纹，而不是整池平移。
                // 使用现有G遮罩，睡莲与岸线不随水采样偏移；参数为UV幅度，0关闭该效果。
                float waterTime=t*_WaterSpeed;
                float wave1=i.uv.x*85+i.uv.y*57-waterTime*2.1;
                float wave2=i.uv.x*-41+i.uv.y*103+waterTime*1.6;
                float2 wave=float2(cos(wave1)*.7+cos(wave2)*.3,sin(wave1)*.25+sin(wave2)*.4);
                float2 uv=i.uv;
                uv+=wave*_WaterAmount*mask.g;
                // 植物风动只偏移绿色区域，低频阵风+高频叶片细摆；空间相位使不同草丛不同时摇摆。
                float wind=t*_WindSpeed;
                float gust=sin(i.uv.x*19+i.uv.y*7-wind)*.65+sin(i.uv.y*71+wind*2.2)*.35;
                uv.x+=gust*_WindAmount*nature.r;
                uv.y+=sin(i.uv.x*33-wind*1.3)*_WindAmount*.18*nature.r;
                // 烟雾从烟囱向上漂，B遮罩限制屋顶保持稳定，不重绘整栋房子。
                uv.x+=sin(i.uv.y*49-t*.7)*_SmokeAmount*nature.b;
                fixed3 color=tex2D(_ChapterTex,saturate(uv)).rgb;
                // 用波形导数形成窄亮纹，加扩散圆波，提升水塘辨识度；避免只有透明UV偏移看不出动效。
                float ridge=pow(saturate(.5+.5*sin(wave1+sin(wave2)*.55)),12);
                float2 pond=(i.uv-float2(.80,.095))*float2(1.78,1);
                float rings=pow(saturate(.5+.5*cos(length(pond)*175-waterTime*2.4)),18);
                color+=fixed3(.45,.78,.92)*(ridge*.75+rings*.45)*mask.g*_WaterLight;
                color*=1+gust*nature.r*.025;
                // 原画晶石的轮廓保留，颜色沿遮罩呼吸；窗边周期扫光与稀疏光点构成魔法小屋氛围。
                color+=fixed3(.25,.9,.48)*mask.b*(.58+.42*sin(t*1.4))*_MagicGlow;
                float scan=pow(saturate(.5+.5*sin(i.uv.x*11+i.uv.y*13-t*.6)),16);
                color+=fixed3(.25,.62,.37)*nature.g*scan*_CottageMagic*.42;
                float2 grid=i.uv*float2(38,22);
                float2 cell=floor(grid);
                float seed=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
                float2 local=frac(grid)-float2(.5+sin(t*.35+seed*6)*.16,.5+cos(t*.4+seed*5)*.19);
                float spark=(1-smoothstep(.012,.075,length(local)))*step(.78,seed);
                spark*=pow(saturate(.5+.5*sin(t*1.3+seed*17)),3);
                color+=fixed3(.68,1,.58)*spark*nature.g*_CottageMagic;
                color+=fixed3(1,.88,.6)*mask.r*_SkyGlow*(.5+.5*sin(uv.x*7+t*.18));
                return fixed4(saturate(color),1);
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
// L001 源码提示。小屋原画的局部魔法动效：RGB遮罩分别限定天空/水面/晶石药瓶发光，屋体与人物站台保持稳定。
// 小屋原画的局部魔法动效：RGB遮罩分别限定天空/水面/晶石药瓶发光，屋体与人物站台保持稳定。
// L002 注册项目着色器 「RevGame/Background/LobbyMagicCottage」
Shader "RevGame/Background/LobbyMagicCottage"
// L003 进入代码或声明的范围
{
    // L004 进入可配置属性的声明段
    Properties
    // L005 进入代码或声明的范围
    {
        // L006 声明 「_ChapterTex」（大厅小屋原画），输入类型与范围为 「2D」，默认 「"white"」
        _ChapterTex ("大厅小屋原画", 2D) = "white" {}
        // L007 声明 「_RegionMask」（R天空G水面B发光遮罩），输入类型与范围为 「2D」，默认 「"black"」
        _RegionMask ("R天空G水面B发光遮罩", 2D) = "black" {}
        // L008 声明 「_NatureMask」（R草木G小屋B烟囱遮罩），输入类型与范围为 「2D」，默认 「"black"」
        _NatureMask ("R草木G小屋B烟囱遮罩", 2D) = "black" {}
        // L009 声明 「_WaterAmount」（水面折射幅度），输入类型与范围为 「Range(0,.015)」，默认 「.006」
        _WaterAmount ("水面折射幅度", Range(0,.015)) = .006
        // L010 声明 「_WaterSpeed」（水波速度），输入类型与范围为 「Range(0,3)」，默认 「.8」
        _WaterSpeed ("水波速度", Range(0,3)) = .8
        // L011 声明 「_WaterLight」（水波亮纹强度），输入类型与范围为 「Range(0,1)」，默认 「.32」
        _WaterLight ("水波亮纹强度", Range(0,1)) = .32
        // L012 声明 「_WindAmount」（草木摆动幅度），输入类型与范围为 「Range(0,.012)」，默认 「.0045」
        _WindAmount ("草木摆动幅度", Range(0,.012)) = .0045
        // L013 声明 「_WindSpeed」（风速），输入类型与范围为 「Range(0,3)」，默认 「1.2」
        _WindSpeed ("风速", Range(0,3)) = 1.2
        // L014 声明 「_MagicGlow」（魔法晶石柔光），输入类型与范围为 「Range(0,1)」，默认 「.55」
        _MagicGlow ("魔法晶石柔光", Range(0,1)) = .55
        // L015 声明 「_CottageMagic」（小屋魔法扫光与光点），输入类型与范围为 「Range(0,1)」，默认 「.38」
        _CottageMagic ("小屋魔法扫光与光点", Range(0,1)) = .38
        // L016 声明 「_SmokeAmount」（烟囱烟雾摆动），输入类型与范围为 「Range(0,.01)」，默认 「.003」
        _SmokeAmount ("烟囱烟雾摆动", Range(0,.01)) = .003
        // L017 声明 「_SkyGlow」（天空日照变化），输入类型与范围为 「Range(0,.15)」，默认 「.025」
        _SkyGlow ("天空日照变化", Range(0,.15)) = .025
        // L018 声明 「_EffectTime」（时钟 -1跟随Unity），输入类型与范围为 「Float」，默认 「-1」
        _EffectTime ("时钟 -1跟随Unity", Float) = -1
    // L019 收束当前代码或声明的范围
    }
    // L020 进入一套可选的着色方案
    SubShader
    // L021 进入代码或声明的范围
    {
        // L022 给引擎标记排队、呈现类型或图集能力。Queue 用 Background、RenderType 用 Opaque
        Tags { "Queue"="Background" "RenderType"="Opaque" }
        // L023 配置三角形正面或背面剔除 「Off」
        Cull Off
        // L024 配置深度缓冲是否更新 「Off」
        ZWrite Off
        // L025 配置哪些深度比较结果能继续绘制 「Always」
        ZTest Always
        // L026 配置来源与底色的混合因子 「Off」
        Blend Off
        // L027 定义一次绘制及它需要的程序与状态
        Pass
        // L028 进入代码或声明的范围
        {
            // L029 从此处开始编译着色程序
            CGPROGRAM
            // L030 把 「vert」 指定为顶点入口，负责顶点输出和要插值的数据
            #pragma vertex vert
            // L031 把 「frag」 指定为片元入口，为覆盖位置算出颜色等输出
            #pragma fragment frag
            // L032 在编译前引入 「"UnityCG.cginc"」 的类型、宏和函数供后面的阶段使用
            #include "UnityCG.cginc"
            // L033 声明 「_ChapterTex, _RegionMask, _NatureMask」 为 「sampler2D」 类型的数据，后续按这些名字读取或写入
            sampler2D _ChapterTex, _RegionMask, _NatureMask;
            // L034 声明 「_WaterAmount, _WaterSpeed, _WaterLight, _WindAmount, _WindSpeed」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _WaterAmount, _WaterSpeed, _WaterLight, _WindAmount, _WindSpeed;
            // L035 声明 「_MagicGlow, _CottageMagic, _SmokeAmount, _SkyGlow, _EffectTime」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _MagicGlow, _CottageMagic, _SmokeAmount, _SkyGlow, _EffectTime;
            // L036 定义 「app」 的数据布局。声明 「vertex」 为 「float4」，「POSITION」 约定从网格取得物体空间顶点。声明 「uv」 为 「float2」，「TEXCOORD0」 约定携带第零组可插值的数据，通常是采样坐标
            struct app { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            // L037 定义 「v2f」 的数据布局。声明 「vertex」 为 「float4」，「SV_POSITION」 约定交给光栅化或使用当前片元的系统位置。声明 「uv」 为 「float2」，「TEXCOORD0」 约定携带第零组可插值的数据，通常是采样坐标
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            // L038 定义 「vert」，用 「app v」 作输入，返回 「v2f」，处理顶点并传下插值数据
            v2f vert(app v)
            // L039 进入代码或声明的范围
            {
                // L040 声明 「o」 为 「v2f」 类型的数据，后续按这些名字读取或写入
                v2f o;
                // L041 把已经含物体变换的投影位置输出给光栅化，决定四边形画到屏幕哪一带。
                o.vertex=UnityObjectToClipPos(v.vertex);
                // L042 把顶点上贴图坐标传给光栅化。中间片元会收到插值后的取色地址。
                o.uv=v.uv;
                // L043 把 「o」 作为当前函数结果交回
                return o;
            // L044 收束当前代码或声明的范围
            }
            // L045 定义 「frag」，用 「v2f i」 作输入，返回 「fixed4」，根据输入片元数据计算输出
            fixed4 frag(v2f i):SV_Target
            // L046 进入代码或声明的范围
            {
                // L047 C# 明确写非负秒数时用它，否则跟随 Unity 的 _Time.y。
                float t=_EffectTime>=0?_EffectTime:_Time.y;
                // L048 在还没扭曲的位置读区域遮罩，从 RGB 得到天空、水和晶石权重。遮罩是数据，导入关闭 sRGB。
                float3 mask=tex2D(_RegionMask,i.uv).rgb;
                // L049 在同一原始位置再读自然遮罩，分别供植物、窗口与烟雾使用。
                float3 nature=tex2D(_NatureMask,i.uv).rgb;
                // L050 源码提示。两个方向的周期波叠加：频率/速度不同才能看见交叉波纹，而不是整池平移。
                // 两个方向的周期波叠加：频率/速度不同才能看见交叉波纹，而不是整池平移。
                // L051 源码提示。使用现有G遮罩，睡莲与岸线不随水采样偏移。参数为UV幅度，0关闭该效果。
                // 使用现有G遮罩，睡莲与岸线不随水采样偏移；参数为UV幅度，0关闭该效果。
                // L052 每秒推进多少水波相位由 _WaterSpeed 决定。
                float waterTime=t*_WaterSpeed;
                // L053 第一组波沿 x、y 的加权方向变化，减去时间让波形滚动。
                float wave1=i.uv.x*85+i.uv.y*57-waterTime*2.1;
                // L054 第二组波横向系数反号且频率不同，与第一组交叉而非整片平移。
                float wave2=i.uv.x*-41+i.uv.y*103+waterTime*1.6;
                // L055 把两组波量成横纵两个偏移分量，较小系数控制纵向扭曲的份量。
                float2 wave=float2(cos(wave1)*.7+cos(wave2)*.3,sin(wave1)*.25+sin(wave2)*.4);
                // L056 声明并将 「uv」（取样或图案坐标）设为 「i.uv」
                float2 uv=i.uv;
                // L057 乘水区 G 和幅度后才移动原图取色地址。G 为 0 的屋顶在这一步偏移正好为零。
                uv+=wave*_WaterAmount*mask.g;
                // L058 源码提示。植物风动只偏移绿色区域，低频阵风+高频叶片细摆。空间相位使不同草丛不同时摇摆。
                // 植物风动只偏移绿色区域，低频阵风+高频叶片细摆；空间相位使不同草丛不同时摇摆。
                // L059 声明并将 「wind」（风的时间相位）设为 「t*_WindSpeed」
                float wind=t*_WindSpeed;
                // L060 声明并将 「gust」设为 「sin(i.uv.x*19+i.uv.y*7-wind)*.65+sin(i.uv.y*71+wind*2.2)*.35」（sin 算正弦周期波）
                float gust=sin(i.uv.x*19+i.uv.y*7-wind)*.65+sin(i.uv.y*71+wind*2.2)*.35;
                // L061 只在自然遮罩红通道允许的植物区横移，用这一阵风乘给定幅度。
                uv.x+=gust*_WindAmount*nature.r;
                // L062 给植物另加小量纵向摆动，继续乘同一通道以保住其它区域。
                uv.y+=sin(i.uv.x*33-wind*1.3)*_WindAmount*.18*nature.r;
                // L063 源码提示。烟雾从烟囱向上漂，B遮罩限制屋顶保持稳定，不重绘整栋房子。
                // 烟雾从烟囱向上漂，B遮罩限制屋顶保持稳定，不重绘整栋房子。
                // L064 按高度和时间让烟往侧边摆，蓝通道限定烟雾区域。
                uv.x+=sin(i.uv.y*49-t*.7)*_SmokeAmount*nature.b;
                // L065 把已计算的取色地址限制到整幅 0～1，再读原画。输出位置并没有挪动。
                fixed3 color=tex2D(_ChapterTex,saturate(uv)).rgb;
                // L066 源码提示。用波形导数形成窄亮纹，加扩散圆波，提升水塘辨识度。避免只有透明UV偏移看不出动效。
                // 用波形导数形成窄亮纹，加扩散圆波，提升水塘辨识度；避免只有透明UV偏移看不出动效。
                // L067 把两个波的相位组合后抬高幂次，仅保留峰值附近的窄亮纹。
                float ridge=pow(saturate(.5+.5*sin(wave1+sin(wave2)*.55)),12);
                // L068 以水塘中心为局部零点，修正画幅的横纵比例，让圆环不被拉扁。
                float2 pond=(i.uv-float2(.80,.095))*float2(1.78,1);
                // L069 根据到水塘中心的距离与时钟计算一圈圈推进的窄环纹。
                float rings=pow(saturate(.5+.5*cos(length(pond)*175-waterTime*2.4)),18);
                // L070 以线性 RGB 把亮纹和圆环加到账面颜色，区域 G 和 _WaterLight 决定加多少。
                color+=fixed3(.45,.78,.92)*(ridge*.75+rings*.45)*mask.g*_WaterLight;
                // L071 将 「color」（当前计算出的颜色）将现有值逐分量乘 「1+gust*nature.r*.025」
                color*=1+gust*nature.r*.025;
                // L072 源码提示。原画晶石的轮廓保留，颜色沿遮罩呼吸。窗边周期扫光与稀疏光点构成魔法小屋氛围。
                // 原画晶石的轮廓保留，颜色沿遮罩呼吸；窗边周期扫光与稀疏光点构成魔法小屋氛围。
                // L073 依据区域蓝通道和慢周期给原画晶石加呼吸光，保持其绘制轮廓。
                color+=fixed3(.25,.9,.48)*mask.b*(.58+.42*sin(t*1.4))*_MagicGlow;
                // L074 声明并将 「scan」设为 「pow(saturate(.5+.5*sin(i.uv.x*11+i.uv.y*13-t*.6)),16)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波）
                float scan=pow(saturate(.5+.5*sin(i.uv.x*11+i.uv.y*13-t*.6)),16);
                // L075 窗边自然遮罩的绿通道提供作用范围，一条随扫描值推进的高光再叠上去。
                color+=fixed3(.25,.62,.37)*nature.g*scan*_CottageMagic*.42;
                // L076 声明并将 「grid」设为 「i.uv*float2(38,22)」
                float2 grid=i.uv*float2(38,22);
                // L077 给光尘所在的整数小格分配编号，后续随机数随格子固定。
                float2 cell=floor(grid);
                // L078 声明并将 「seed」（使不同位置节奏错开的稳定数）设为 「frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453)」（frac 取小数部分，折到一个循环或一格内；sin 算正弦周期波；dot 计算点积，用来量投影、朝向或带权通道和）
                float seed=frac(sin(dot(cell,float2(127.1,311.7)))*43758.5453);
                // L079 声明并将 「local」设为 「frac(grid)-float2(.5+sin(t*.35+seed*6)*.16,.5+cos(t*.4+seed*5)*.19)」（frac 取小数部分，折到一个循环或一格内；sin 算正弦周期波；cos 算余弦周期波）
                float2 local=frac(grid)-float2(.5+sin(t*.35+seed*6)*.16,.5+cos(t*.4+seed*5)*.19);
                // L080 只有种子超过阈值的小格可能出光尘，并用到光点中心的距离画软边。
                float spark=(1-smoothstep(.012,.075,length(local)))*step(.78,seed);
                // L081 将 「spark」将现有值逐分量乘 「pow(saturate(.5+.5*sin(t*1.3+seed*17)),3)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波）
                spark*=pow(saturate(.5+.5*sin(t*1.3+seed*17)),3);
                // L082 将 「color」（当前计算出的颜色）在现有值上加 「fixed3(.68,1,.58)*spark*nature.g*_CottageMagic」
                color+=fixed3(.68,1,.58)*spark*nature.g*_CottageMagic;
                // L083 只在区域红通道标出的天空处加弱暖光，用慢周期微调。
                color+=fixed3(1,.88,.6)*mask.r*_SkyGlow*(.5+.5*sin(uv.x*7+t*.18));
                // L084 颜色先限制在可控范围，Alpha 固定 1，向当前不透明背景目标写整点颜色。
                return fixed4(saturate(color),1);
            // L085 收束当前代码或声明的范围
            }
            // L086 结束当前着色程序，同时闭合这一行上剩余的 Pass 或 ShaderLab 范围
            ENDCG
        // L087 收束当前代码或声明的范围
        }
    // L088 收束当前代码或声明的范围
    }
// L089 收束当前代码或声明的范围
}
```

</details>

---

[栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [上一篇 · 画得越热闹为什么越容易卡](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF17-%E7%94%BB%E5%BE%97%E8%B6%8A%E7%83%AD%E9%97%B9%E4%B8%BA%E4%BB%80%E4%B9%88%E8%B6%8A%E5%AE%B9%E6%98%93%E5%8D%A1) · [下一篇 · 八个背景怎样从原图画出动效](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF19-%E5%85%AB%E4%B8%AA%E8%83%8C%E6%99%AF%E6%80%8E%E6%A0%B7%E4%BB%8E%E5%8E%9F%E5%9B%BE%E7%94%BB%E5%87%BA%E5%8A%A8%E6%95%88)
