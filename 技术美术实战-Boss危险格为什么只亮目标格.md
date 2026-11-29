🎬 **Boss 说要砸哪里，C# 先选出格子。GPU 只给已经提交的格片上色。** 远征第一章的「流星陨落」最适合看这条链。GIF 前半看棋盘左下红色斜纹，中间看流星命中和格面发光，最后看这些格恢复。

![第一章流星陨落，实际 Unity 画面依次显示红色危险格、三段命中和格面收尾](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/ta-boss-warning/meteor-shower.gif)

🧪 实测环境为 **Windows · Unity 2022.3.15f1c1 · Built-in／D3D11 · Editor AB**。用隔离的高生命靶场从游戏正式入口进入，工程自己施法、结算并返回首页。GIF 是游戏帧末读回的 **27 张**画面按顺序合成，每帧 150 毫秒。时间表中的秒数是事件到取景的墙钟时间，玩法的蓄力和段间隔以配置的模拟时间为准。

| 取景阶段 | 帧末读到什么 |
| --- | --- |
| 预警开始，约 0.047 秒 | 18 个危险格，尚未施放，`_Progress=0`。 |
| 第一次命中，约 2.023 秒 | 18 个预警格仍显示，第 1 段已施放，该时刻 9 格有命中动画，累计 3 个伤害事件。 |
| 收尾，约 4.070 秒 | 累计 3 段施放、9 个玩家受伤事件。预警格、正在使用的 Boss 特效组、正在播的格面动画均为 **0**。 |

## 📍 第一步 C# 决定哪几格危险

🗺️ **活着、可被选中的玩家棋子先参与排序，计划只记格子地址。** `BossPatternGeometry.TryPlan` 按棋子的攻击值选 A、B、C。`BossSkillInfo` 把落点、半径、蓄力与段数冻结成快照，再派发 `BossSkillTelegraph`。棋子可以在预警后移动，已经公布的落点地址仍然固定。 [计划与格形规则](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Battle/AI/Boss/BossPatternGeometry.cs) · [事件快照](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Core/Events/BossSkillInfo.cs)

🧮 本轮落点零基坐标为 **(1,2)、(2,1)、(3,2)**，半径 1 格。流星每一段检查 `max(abs(x−中心x), abs(y−中心y)) <= 1`，中心和周围八格共 3×3。预警要覆盖三段的**并集**，用一次 9×9 遍历，每格只需问「任意一段是否盖到这里」。三块相互重叠，结果是 18 个独立格。录制脚本还从实际启用的预警 Renderer 反查格子，读到**和规则的 18 格完全相等，未发现目标外的预警格**。

## 🎛️ 第二步给这些格片同一条时间轨

🎬 `BoardView.OnBossTelegraph` 借用一个 `BossSkillFxView`。`BuildPattern` 遍历棋盘，为匹配的格子调用 `CreateZone`。每个格片对齐格心、用格宽的 0.94 倍做外形，`_Shape=1` 表示方形。**其他格没有开这张预警格片，所以这次绘制不会给它们提交危险色。** 这与棋盘 Shader 是否能画其它区域是两回事。 [棋盘事件接线](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossSkills.cs) · [预警出片和时间轨](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Combat/Effects/Boss/BossSkillFxView.cs)

⏱️ 流星配置为 **蓄力 1.6 秒、三段、间隔 0.55 秒**。共享时间轨在整个 `1.6+2×0.55` 秒跨度内从 0 推到 1。`PrepareBlock` 写纹理页、`_FxUV`、模式、颜色、形状和进度，`SubmitTileProgress` 沿顺序提交到每片 Renderer。**共用时间和素材，几何仍在各自的位置。** [真实配置](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameRes/Data/BossSkillConfig.txt)

## 🎨 第三步 GPU 按格内位置写不同的颜色

🧭 `_FxUV` 是「小图在整张图集的起点和尺寸」。先用 `(图集 UV－起点)/尺寸` 换成格片上自己的 0～1 坐标，再用 `p=uv*2−1` 把格心移到 0。U 量横向，V 量纵向。顶点之间的坐标由 GPU 插值，片元就知道自己在格的左边、中心或右边。 [UV 基础](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF02-%E5%9B%9B%E4%B8%AA%E9%A1%B6%E7%82%B9%E6%80%8E%E4%B9%88%E7%94%BB%E6%BB%A1%E4%B8%80%E5%BC%A0%E5%9B%BE)

| 核心语句 | 对屏幕这个点做什么 |
| --- | --- |
| `max(abs(p.x),abs(p.y))` | 在方形模式，取离中心较远的那个轴。靠近格边时这个值大。 |
| `step(dist,1.0)`、`smoothstep(...)` | 前者圈出方形内侧，后者给格边定亮描边。 |
| `step(dist,t) * inside` | 每个点问当前进度有没有走到自己的距离，形成从中心向外的铺色。 |
| `frac((p.x+p.y)*3−_Time.y*1.6)` | 两轴相加得到斜向分布，随时间移动并折回 0～1，变成斜纹。 |
| `fx.rgb *= fx.a` | 先把输出 RGB 按 Alpha 缩放，再配合此 Pass 的预乘混合写入棋盘底色。 |

🔎 **同一个进度也会得到不同颜色。** 例如 `t=0.6` 时，距中心 0.4 的片元已经被充能填到，距中心 0.9 的点还没被填到，但边框或斜纹仍可有贡献。亮纹只是视觉，真实扣血由玩法在每段结算时完成。 [预警完整着色器](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Combat/BossSkill.shader)

## ♻️ 第四步命中与清理，分别读回

💥 正式技能按段复用格形判断，收集命中对象并结算，再通知画面。`OnBossCast` 用本次段号播爆发，同时只给本段对应的棋格排格面波浪。`BoardCellView.PlayBossTile` 把 `_BossPulse` 提交给章节格面 Shader，屏幕看见格面发光与轻跳，实际棋格根位置和碰撞器保持原位。 [格面命中 C#](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Cells/BoardCellView.BossSkills.cs) · [公共格面计算](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/BoardMagicCommon.cginc)

♻️ **播完的预警片要交还给池，格面覆盖要恢复。** 动效结束回调通知棋盘归还对象，用过的 SpriteRenderer 禁用、清 Sprite 与参数块；格面 Tween 结束走 `ClearBossTile`。换回合或退场走 `ClearBossFx`，还会收回未完成的动画队列。最后一帧的三个零分别验证这些不同的收尾。

## 🧪 用 revolution-ta 从零复跑

1. 🔎 先绑定当前 Unity 工程，`rev_discover` 查询 `material.inspect` 与 `game.boss-impact.begin`。检查 `Assets/GameRes/Material/Combat/BossSkill.mat`，和本页的 Shader 名、模式及参数对应。
2. 📷 如需录制三个阶段，把[帧末取景 C#](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/ta-boss-warning/BossWarningWikiCapture.cs) 放进 `Assets/Editor/RevGame/Rendering`，把[动作桥 C#](https://raw.githubusercontent.com/wiki/Yokino337088/RevGame/media/ta-boss-warning/BossWarningWikiAutomation.cs) 放进 `Assets/Editor/RevGame/ResourceBuild`。刷新、完整重编，用 `editor wait` 和 `editor.compilation` 核对本次工单无错。
3. ▶️ 调 `game.story.test-arm`，参数 `{"flags":3}`，再调 `editor.play`。等 `story.state` 为 Home、隔离有效、过场结束。重新发现动作后调用 `game.wiki.boss-warning.arm`，再调用 `game.boss-impact.begin`，传 `{"first":1,"last":1,"fromSkill":9,"toSkill":9,"extended":false}`。
4. ✅ 轮询 `game.boss-impact.state` 检查 `cases` 真包含且通过 `MeteorShower`，再看 `game.wiki.boss-warning.state` 的 `passed`、三段命中与文件数。截图路径在 `folder`，`frames.csv` 按顺序记录阶段。用 `rev.py gif <各帧按文件名顺序> --out meteor-shower.gif --delay 150 --max-width 720` 合成。看见首页后退出本轮 Play、解除隔离并清理临时脚本。

🔍 **验收首先要证明真施放，再证明帧写出来。** 第四章使用此技能参数会跑空，`IsUnlocked` 按当前章节名单过滤，`cases=[]` 不能判本招通过。首次实际对局也揭示了截图请求会与另一套取证抢帧，改成帧末读回并等待落盘后，才用从预警到收尾齐全的这一组做 GIF。 [章节筛选](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/Data/Progression/BossSkillCatalog.cs) · [帧末截图接口](https://docs.unity3d.com/2022.3/Documentation/ScriptReference/ScreenCapture.CaptureScreenshot.html)

## 📍 预警范围和粒子飞散各验各的

☄️ 判断目标外是否误留预警时，从 `_Mode` 表示预警的活跃格片反查到棋盘坐标，拿集合和规则并集比对。背景星点和爆炸溢光可以穿过界线，测伤害仍看每段实际的目标事件。**画面之外真正要清掉的是本轮格片、覆盖参数和退场时的任务订阅。**

## 🎯 先证明画了哪几张格片，再证明格子里面怎么亮

♟️ **预警的棋盘范围是逻辑集合。** 流星案例如 `(1,2)` 中心半径 1，横纵两轴每轴距离最多 1 都计入方格范围。多段重叠的格子只进一次预警名单。可以用一个小表核对，把「预计位置」和当前开着的预警 Renderer（实际提交绘制的格片）反查坐标逐个比对。这个集合收尾后应该为空。 [棋盘 C# 的预警与撤回](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameScripts/View/Board/Boss/BoardView.BossSkills.cs)

🎨 **格片已经提交，片元只算“你在这张片里面什么位置”。** 当局部距离 `dist=0.4` 时，进度 `t=0.6` 的 `step(dist,t)` 得 1。若另一点距离 `0.9`，则得 0。两点还可能因格边或斜纹有颜色贡献。C# 汇报实际受伤事件时，再对照当段的格子和活棋。红斜纹很醒目，伤害计算仍要拿正确的一段回执来作证。 [预警片元源码](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Combat/BossSkill.shader) · [GPU 生成覆盖候选](https://learn.microsoft.com/en-us/windows/win32/direct3d11/d3d10-graphics-programming-guide-rasterizer-stage-rules)

🧪 做一个边界检查，让一颗测试棋走出当前段覆盖范围，观察原位预警、命中与状态回执。用计划格和实际绘制集合核对空间，再用每段扣血记录核对玩法。只听到“砰”一声，不能替一格棋签收伤害。 [格面和规则位置的基本坐标](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF09-%E6%A3%8B%E7%9B%98%E7%9A%84%E7%BA%BF%E5%92%8C%E5%8D%B1%E9%99%A9%E6%A0%BC%E6%80%8E%E4%B9%88%E7%94%BB)

## 📖 对照项目完整源码与逐行注释

📌 源码取自项目提交 `eee899b2`。展开第一栏可复制完整原文，第二栏逐行对照。注释的 L 后面是项目原文件行号，空行保留原样。

### 🔍 BossSkill.shader

[在项目中核对原文件与行号](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Combat/BossSkill.shader)

<details>
<summary>完整源码 · 422 行</summary>

```hlsl
// ============================================================
// BossSkill —— Boss 技能特效的共享 Shader（25种表现模式，单 Pass，兼容 SpriteRenderer 与图集）。
//
// 【为什么这些效果共用一个 Shader】
// Boss 每个技能的特效由若干“片”（SpriteRenderer）拼成：预警圈、冲击波、激光、火球……
// 用一个 Shader + 每片自己的 _Mode 参数，所有片共享同一个材质与同一份图集贴图，
// 不需要为每种技能克隆材质，也不会因为切换 Shader 造成大量 SetPass。
// _Mode 是“整片统一”的参数，GPU每片只走一个分支；真实成本仍需测量，不能把单Pass当作无额外GPU开销。
//
// 【模式一览】（C# 侧见 BossSkillFxView.FxMode，数值必须一致）
//   0 预警区域  ：半透明填充 + 流动警示斜纹 + 发亮描边；_Progress 0→1 表示“快要命中了”，越接近 1 闪得越急
//   1 冲击波    ：从中心向外扩散的圆环，扩散越远越细越淡
//   2 激光      ：横向光束，白色内芯 + 彩色外辉 + 沿光束流动的能量噪声
//   3 爆炸火球  ：噪声扰动的火球，白芯→主色→暗红边，随进度膨胀并燃尽
//   4 贴图发光  ：直接显示贴图（子弹、刀光、炸弹、准星、焦痕），带轻微闪烁
//   5 传送门    ：多臂旋涡，_Progress 控制开合（0 闭合 → 0.5 全开 → 1 闭合）
//   6 汲取漩涡  ：向内收缩的螺旋条纹，表现“生命被吸走”
//   7 彩色激光  ：保留主色光芯，避免红/黄激光在浅色棋盘上被白芯冲淡
//   8 暗红魔法球：实心球壳、能量裂纹与流动符文光环，圆图只提供网格
//
// 【坐标】图集里的 UV 不是 0~1：每片的 _FxUV 记录当前 Sprite 在图集中的矩形，
// 先换算回“这张图自己的 0~1 局部坐标”，程序化效果才不会采到隔壁的图。
// 【混合】预乘透明度（与项目其他 Sprite Shader 一致）；_Additive=1 时 alpha 输出 0，表现为纯叠加发光。
// ============================================================
Shader "RevGame/Combat/BossSkill"
{
    Properties
    {
        [PerRendererData] _MainTex ("特效贴图（图集页）", 2D) = "white" {}
        _Color ("整体颜色", Color) = (1,1,1,1)
        [PerRendererData] _Mode ("效果模式 0~24", Float) = 4
        _Intensity ("能量亮度（不依赖Bloom）", Range(0.5,3)) = 1.65
        _Contrast ("暗色轮廓强度（浅色棋盘可读性）", Range(0,1)) = 0.8
        _OutlineWidth ("法纹与冲击环粗度", Range(0.05,0.24)) = 0.13
        [PerRendererData] _Progress ("效果进度 0~1", Range(0,1)) = 0
        [PerRendererData] _Tint ("主色", Color) = (1,0.35,0.25,1)
        [PerRendererData] _Shape ("预警形状 0圆 1方", Float) = 0
        [PerRendererData] _Additive ("叠加程度 0正常 1纯发光", Range(0,1)) = 0.6
        [PerRendererData] _FxUV ("当前Sprite在图集中的UV矩形", Vector) = (0,0,1,1)
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SpriteVert
            #pragma fragment FragBossSkill
            #pragma multi_compile_instancing
            #pragma multi_compile _ PIXELSNAP_ON
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            // Android交叉编译先经DX字节码；half/fixed的条件结果被优化进整数比较时，
            // Unity 2022.3可能生成非法min-precision指令（X8000，GLES3/Vulkan）。
            // 本Shader分支、噪声与颜色计算统一float，显式避免混合精度；不能只凭PC编译判定移动端可用。
            float _Mode;
            float _Progress;
            float4 _Tint;
            float _Shape;
            float _Additive;
            float _Intensity, _Contrast, _OutlineWidth;
            float4 _FxUV;

            // ---------------- 噪声工具（不依赖额外贴图，不增加采样） ----------------
            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash(i);
                float b = Hash(i + float2(1, 0));
                float c = Hash(i + float2(0, 1));
                float d = Hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // 两层叠加的分形噪声：低频决定大形状，高频补细节。只叠两层，手机上足够便宜。
            float Fbm(float2 p)
            {
                return Noise(p) * 0.65 + Noise(p * 2.7 + 13.1) * 0.35;
            }

            // ---------------- 0 预警区域 ----------------
            // 内部：低透明度填充 + 斜向流动警示纹；边缘：亮描边；进度越高，脉冲越快越亮。
            float4 Telegraph(float2 p, float t)
            {
                float dist = _Shape > 0.5 ? max(abs(p.x), abs(p.y)) : length(p);
                float inside = step(dist, 1.0);
                float edge = smoothstep(1.0 - _OutlineWidth * 1.5, 0.96, dist) * inside;
                // 从中心向外“充能”的填充：t=1 时铺满整个区域，玩家一眼看出还剩多久。
                float charge = step(dist, t) * inside;
                float stripes = step(0.5, frac((p.x + p.y) * 3.0 - _Time.y * 1.6));
                float pulse = 0.55 + 0.45 * sin(_Time.y * lerp(6.0, 22.0, t));
                float alpha = inside * 0.3 + charge * 0.14 + stripes * inside * 0.1 + edge * (0.65 + 0.3 * pulse);
                // 深色铺底保持棋子仍可见，粗亮边负责远读；冰雪/金色/星空棋盘都有清晰轮廓。
                float3 rgb = lerp(_Tint.rgb * 0.16, _Tint.rgb * (1.2 + pulse * 0.45), saturate(edge + stripes * 0.26));
                rgb += charge * _Tint.rgb * 0.12;
                return float4(rgb, saturate(alpha));
            }

            // ---------------- 1 冲击波 ----------------
            float4 Shockwave(float2 p, float t)
            {
                float radius = lerp(0.1, 0.95, t);
                float width = lerp(_OutlineWidth * 2.3, _OutlineWidth * .8, t);
                float baseDist = length(p);
                // 两圈以外原输出严格透明。Noise属于[0,1]，扰动最多0.03，留足这个边界后才能跳过噪声/角度。
                // 全屏炸弹冲击波仍有原来的尺寸和两层圆环，只省掉大片透明区域的昂贵片元数学。
                [branch] if (abs(baseDist - radius) > width + .03001 && abs(baseDist - radius * .72) > width * .55 + .03001)
                {
                    return 0;
                }
                float dist = baseDist + (Noise(p * 6.0 + _Time.y * 3.0) - 0.5) * 0.06;
                float ring = saturate(1.0 - abs(dist - radius) / width);
                ring *= ring;
                float fade = 1.0 - t;
                float second = saturate(1.0 - abs(dist - radius * .72) / (width * .55)) * .65;
                float rays = pow(saturate(.5 + .5 * sin(atan2(p.y,p.x) * 16.0)), 10.0) * ring;
                float3 rgb = lerp(_Tint.rgb * .1, _Tint.rgb + float3(.7,.7,.7) * ring, saturate(ring + second));
                return float4(rgb * (1.0 + rays * .6), saturate((ring + second) * fade * 1.45));
            }

            // ---------------- 2 激光 ----------------
            // 局部坐标 x 沿光束方向（0 起点 → 1 终点），y 横穿光束。
            float4 Laser(float2 uv, float t, float sourceAlpha, float coreWhiten)
            {
                float across = abs(uv.y - 0.5) * 2.0;
                // 彩色光束用更饱满的光芯；外侧仍然柔和衰减，浅色格子上不会只剩一根淡线。
                float colored = step(coreWhiten, 0.5);
                float core = saturate(1.0 - across / lerp(0.25, 0.38, colored));
                float glow = saturate(1.0 - across);
                glow = glow * glow;
                float flow = Fbm(float2(uv.x * 8.0 - _Time.y * 9.0, uv.y * 3.0));
                // 开光与收光：进度两端变细变暗，中段最粗最亮。
                float envelope = sin(saturate(t) * 3.14159);
                float flicker = 0.85 + 0.15 * sin(_Time.y * 60.0);
                float energy = (core * 1.3 + glow * (0.45 + flow * 0.55)) * envelope * flicker;
                // 两端用原贴图的柔边收尾，光束不会切成生硬的长方形。
                float ends = smoothstep(0.0, 0.08, uv.x) * smoothstep(1.0, 0.92, uv.x);
                // 彩色模式只让光芯略微提亮；仍复用原来的柔边、流动与开收光，不增加贴图采样。
                float3 rgb = lerp(_Tint.rgb, float3(1, 1, 1), core * coreWhiten);
                // 彩色模式提高线身覆盖率并限制过曝；旧白芯模式保持原有亮度与透明度。
                float contour = smoothstep(.46,.72,across) * (1.0-smoothstep(.8,1.0,across));
                float3 light = lerp(rgb * energy, rgb * (1.0 + core * 0.35 + flow * .22), colored);
                light = lerp(light, _Tint.rgb*.065, contour * _Contrast);
                float coverage = max(sourceAlpha, lerp(0.35, 0.85, colored));
                return float4(light, saturate(max(energy,contour*.8*envelope) * ends * coverage));
            }

            // ---------------- 3 爆炸火球 ----------------
            float4 Explosion(float2 p, float t, float sourceAlpha)
            {
                float dist = length(p);
                // 两层噪声权重之和为1，最大半径不超过此上界；原公式在界外heat/alpha均为0。
                [branch] if (dist > lerp(0.25, 1.0, sqrt(t)) * 1.15001 || t >= 1.0)
                {
                    return 0;
                }
                // 噪声扰动边缘，火球不是完美的圆；随时间翻滚。
                float turbulence = Fbm(p * 3.5 + float2(0, -_Time.y * 2.5));
                float radius = lerp(0.25, 1.0, sqrt(t)) * (0.8 + turbulence * 0.35);
                float body = saturate(1.0 - dist / max(radius, 0.001));
                // 燃尽：后半段从内部开始出现“烧穿”的空洞。
                float burnout = smoothstep(t * 1.1 - 0.15, t * 1.1, turbulence * body);
                float heat = body * lerp(1.0, burnout, saturate(t * 1.6 - 0.4));
                float3 hot = float3(1.0, 0.96, 0.8);
                float3 rim = float3(0.35, 0.05, 0.02);
                float3 rgb = lerp(rim, lerp(_Tint.rgb, hot, smoothstep(0.55, 0.95, heat)), smoothstep(0.0, 0.45, heat));
                float alpha = smoothstep(0.02, 0.25, heat) * (1.0 - smoothstep(0.75, 1.0, t)) * max(sourceAlpha, 0.5);
                return float4(rgb * (0.8 + heat), alpha);
            }

            // ---------------- 5 传送门 / 6 汲取漩涡 ----------------
            // direction = +1 向外旋（传送门），-1 向内收（汲取）。
            float4 Vortex(float2 p, float t, float direction)
            {
                float dist = length(p);
                float angle = atan2(p.y, p.x);
                float open = direction > 0 ? sin(saturate(t) * 3.14159) : 1.0 - t * 0.6;
                float twist = angle * 5.0 + dist * 9.0 * direction - _Time.y * 6.0 * direction;
                float arms = saturate(sin(twist) * 0.5 + 0.5);
                arms = arms * arms;
                float disk = saturate(1.0 - dist / max(open, 0.001));
                float rim = saturate(1.0 - abs(dist - open * 0.85) / 0.12);
                float center = saturate(1.0 - dist / 0.25);
                float alpha = disk * (arms * 0.7 + 0.15) + rim * 0.6 + center * open * 0.5;
                float3 rgb = lerp(_Tint.rgb, float3(1, 1, 1), center * 0.7 + rim * 0.3);
                return float4(rgb * (1.0 + rim), saturate(alpha));
            }

            // ---------------- 8 暗红魔法球 ----------------
            // 圆图只承载 FullRect 网格：不乘源图的 RGB/Alpha，避免细图和透明区域把球体消掉。
            // 实心酒红球壳遮住浅色棋盘，亮红裂纹与双层流动光环提供冲击力；不依赖 Bloom。
            float4 MagicOrb(float2 p, float t)
            {
                float dist = length(p);
                float turbulence = Fbm(p * 5.0 + float2(_Time.y * 1.2, -_Time.y * 1.7));
                float body = 1.0 - smoothstep(0.53, 0.62, dist);
                float core = 1.0 - smoothstep(0.05, 0.44, length(p + float2(0.12, -0.1)));
                float veins = pow(saturate(1.0 - abs(turbulence - 0.52) * 11.0), 3.0) * body;
                float angle = atan2(p.y, p.x);
                float flow = 0.55 + 0.45 * sin(angle * 5.0 - _Time.y * 5.0 + turbulence * 5.0);
                float rim = pow(saturate(1.0 - abs(dist - 0.60) / 0.09), 2.0);
                float rune = pow(saturate(1.0 - abs(dist - 0.79) / 0.045), 2.0) * flow;
                float halo = pow(saturate(1.0 - dist), 3.0);
                float pulse = 0.88 + 0.12 * sin(_Time.y * 8.0);
                float3 shell = lerp(float3(0.035, 0.002, 0.009), _Tint.rgb * 0.52, turbulence);
                float3 rgb = shell + float3(1.0, 0.09, 0.035) * (veins * 0.85 + core * 0.55);
                rgb += float3(0.95, 0.035, 0.075) * (rim * 1.15 + rune * 0.8 + halo * 0.22) * pulse;
                float alpha = saturate(body * 0.98 + rim * 0.9 + rune * 0.75 + halo * 0.32);
                return float4(rgb, alpha * (1.0 - smoothstep(0.85, 1.0, t)));
            }

            // 16~24：九种通用技能独立形态。每个受影响格仍只使用一片，不靠无上限堆粒子制造冲击。
            // 深色能量壳+高亮内纹在亮冰盘和暗星盘都可读；所有遮罩保持透明外边缘。
            float4 CommonPattern(float2 p, float t)
            {
                float r = length(p);
                // 16~23 的外壳和能量由单位圆遮罩归零，陨星另有的一项也在圆外归零。
                // 在浮点边界外保留余量。最终颜色按 Alpha 预乘，这些像素原本不会遮住或照亮背景。
                // 24 的末日法印还有跨过单位圆的刻度尾光，完整保留原计算。
                [branch] if (_Mode < 23.5 && r > 1.0001)
                {
                    return 0;
                }
                float a = atan2(p.y,p.x);
                float edge = 1.0-smoothstep(.82,1.0,r);
                float energy = 0, body = 0;
                float envelope = smoothstep(0,.065,t)*(1.0-smoothstep(.63,1.0,t));
                [branch] if (_Mode < 16.5) // 陨星：翻涌火核与裂纹冲击壳。
                {
                    float cloud = Fbm(p*4.0 + float2(_Time.y*1.2,-_Time.y*3.0));
                    body = (1.0-smoothstep(.5,.87,r+cloud*.18))*edge;
                    energy = pow(saturate(1.0-r),2.0)*2.0 + pow(saturate(1.0-abs(cloud-.5)*8.0),3.0)*body;
                }
                else if (_Mode < 17.5) // 十字激光：四臂光核和外侧电弧。
                {
                    float cross = 1.0-smoothstep(.1,.29,min(abs(p.x),abs(p.y)));
                    energy = cross*edge + pow(saturate(.5+.5*sin(r*31.0-_Time.y*19.0)),8.0)*edge*.45;
                    body = (1.0-smoothstep(.24,.39,min(abs(p.x),abs(p.y))))*edge;
                }
                else if (_Mode < 18.5) // 冰霜新星：六角晶枝从内向外爆开。
                {
                    float crystal = pow(saturate(.5+.5*cos(a*6.0)),12.0);
                    float shell = 1.0-smoothstep(_OutlineWidth*.4,_OutlineWidth,abs(r-(.28+t*.63)));
                    energy = (crystal*.8+shell)*edge;
                    body = (crystal*.35+shell*.8)*edge;
                }
                else if (_Mode < 19.5) // 连锁雷电：分叉闪电，随时间迅速摆动。
                {
                    float zig = sin(p.y*15.0+_Time.y*36.0)*.14 + sin(p.y*29.0)*.055;
                    float bolt = 1.0-smoothstep(.045,.14,abs(p.x-zig));
                    float branch = 1.0-smoothstep(.025,.075,abs(p.x+p.y*.6-zig));
                    energy = (bolt+branch*.65)*edge;
                    body = (1.0-smoothstep(.15,.27,abs(p.x-zig)))*edge;
                }
                else if (_Mode < 20.5) // 毒沼：深绿色浆体、发亮泡沫与不规则外沿。
                {
                    float n = Fbm(p*5.0+float2(_Time.y*.5,_Time.y*.2));
                    body = (1.0-smoothstep(.65,.95,r+(n-.5)*.18))*edge;
                    float bubbles = pow(saturate(1.0-abs(n-.56)*12.0),3.0);
                    energy = (bubbles*.95 + pow(saturate(1.0-r),3.0)*.35)*body;
                }
                else if (_Mode < 21.5) // 烈焰墙：火舌向上奔涌，不是普通静态火苗图。
                {
                    float n = Fbm(float2(p.x*4.0,p.y*3.0-_Time.y*5.0));
                    float flame = saturate(1.0-abs(p.x)*(1.4+p.y*.45)+n*.45-p.y*.35);
                    body = smoothstep(.26,.48,flame)*edge;
                    energy = pow(saturate(flame-.2),2.0)*2.0*edge;
                }
                else if (_Mode < 22.5) // 冰枪：粗长棱晶与侧向冰屑。
                {
                    float diamond = abs(p.x)*.72+abs(p.y)*2.7;
                    body = (1.0-smoothstep(.69,.88,diamond))*edge;
                    float facets = pow(saturate(1.0-abs(p.y+p.x*.12)*14.0),2.0);
                    energy = (facets + pow(saturate(1.0-diamond),2.0))*body;
                }
                else if (_Mode < 23.5) // 重力井：深色核心、向内螺旋及发亮视界。
                {
                    float spiral = pow(saturate(.5+.5*sin(a*4.0+r*23.0+_Time.y*10.0)),5.0);
                    body = edge*.8;
                    energy = (spiral*.7+exp(-abs(r-.45)*24.0))*smoothstep(.17,.27,r)*edge;
                }
                else // 末日法印：菱形禁制、旋转刻度与中央裂纹。
                {
                    float diamond = abs(p.x)+abs(p.y);
                    float seal = 1.0-smoothstep(.04,_OutlineWidth,abs(diamond-.71));
                    float rune = pow(saturate(cos(a*12.0-_Time.y*4.0)),12.0)*exp(-abs(r-.61)*20.0);
                    body = (1.0-smoothstep(.75,.98,diamond))*.7;
                    energy = seal+rune+pow(saturate(1.0-min(abs(p.x),abs(p.y))*18.0),4.0)*edge*.65;
                }
                float3 rgb = lerp(_Tint.rgb*.055, _Tint.rgb*1.45+float3(.38,.38,.38)*saturate(energy),saturate(energy));
                return float4(rgb,saturate(max(body*.82,energy))*envelope);
            }

            float4 FragBossSkill(v2f input) : SV_Target
            {
                // 程序化圆环/场不使用原图像素；仅需要素材alpha/颜色的模式才采图。
                float4 source = 0;
                [branch] if ((_Mode > 1.5 && _Mode < 4.5) || (_Mode > 6.5 && _Mode < 7.5) || (_Mode > 8.5 && _Mode < 9.5))
                {
                    source = (float4)SampleSpriteTexture(input.texcoord) * (float4)input.color;
                }
                float2 uv = (input.texcoord - _FxUV.xy) / max(_FxUV.zw, float2(0.0001, 0.0001));
                float2 p = uv * 2.0 - 1.0;
                float t = saturate(_Progress);
                float4 fx;
                [branch] if (_Mode < 0.5)
                {
                    fx = Telegraph(p, t);
                }
                else if (_Mode < 1.5)
                {
                    fx = Shockwave(p, t);
                }
                else if (_Mode < 2.5)
                {
                    fx = Laser(uv, t, source.a, 1.0);
                }
                else if (_Mode < 3.5)
                {
                    fx = Explosion(p, t, source.a);
                }
                else if (_Mode < 4.5)
                {
                    // 贴图本身是白色发光图：用主色染色并加一点闪烁；焦痕这类暗色片用 _Additive=0 正常混合。
                    float flicker = 0.9 + 0.1 * sin(_Time.y * 40.0 + uv.x * 6.0);
                    fx = float4(_Tint.rgb * source.rgb * flicker, source.a * (1.0 - t));
                }
                else if (_Mode < 5.5)
                {
                    fx = Vortex(p, t, 1.0);
                }
                else if (_Mode < 6.5)
                {
                    fx = Vortex(p, t, -1.0);
                }
                else if (_Mode < 7.5)
                {
                    fx = Laser(uv, t, source.a, 0.06);
                }
                else if (_Mode < 8.5)
                {
                    fx = MagicOrb(p, t);
                }
                else if (_Mode < 9.5)
                {
                    // 9 能量炸弹：保留素材alpha，流动扫描与能量裂纹用本地UV生成，不会采到相邻图集。
                    float scan = pow(saturate(1.0 - abs(frac(uv.y - _Time.y * 1.5) - 0.5) * 7.0), 2.0);
                    float crack = pow(saturate(1.0 - abs(Fbm(p * 5.0 + _Time.y) - 0.5) * 12.0), 3.0);
                    float3 shell = lerp(float3(0.055, 0.08, 0.13), _Tint.rgb, scan * 0.65 + crack * 0.45);
                    fx = float4(shell + _Tint.rgb * crack * 0.5, source.a);
                }
                else if (_Mode < 15.5)
                {
                    // 10至15为六章专属程序化场：无需散图Texture，所有图案在Sprite局部坐标生成。
                    float r=length(p), angle=atan2(p.y,p.x);
                    float envelope=smoothstep(0,.08,t)*(1-smoothstep(.82,1,t));
                    float edge=1-smoothstep(.85,1,r);
                    float energy=0;
                    [branch] if (_Mode < 10.5) // 星空：旋臂、星点、暗色视界与发亮吸积环。
                    {
                        float arms=pow(saturate(.5+.5*sin(angle*5+r*18-_Time.y*5)),5);
                        float disk=exp(-abs(r-.45)*18);
                        float stars=pow(Hash(floor(p*22)),35)*edge;
                        energy=(arms*.65+disk+stars)*smoothstep(.18,.29,r);
                    }
                    else if (_Mode < 11.5) // 太阳：扭曲日冕、放射性火舌。
                    { energy=pow(saturate(1-r),2)+pow(saturate(.5+.5*sin(angle*14+Fbm(p*5+_Time.y)*6)),3)*exp(-abs(r-.64)*8); }
                    else if (_Mode < 12.5) // 水流：连续螺旋泡沫与外缘浪花。
                    { energy=pow(saturate(.5+.5*sin(r*29-angle*3+_Time.y*7)),6)*edge+exp(-abs(r-.8)*35)*.7; }
                    else if (_Mode < 13.5) // 沼泽：黏稠涡纹和冒泡裂隙，中心保持深色。
                    { energy=(pow(Fbm(p*7+_Time.y*.5),3)*1.8+exp(-abs(r-.7)*18)) * smoothstep(.12,.4,r)*edge; }
                    else if (_Mode < 14.5) // 冰晶：六向晶枝和破裂冰壳。
                    { energy=pow(saturate(.5+.5*cos(angle*6)),18)*edge+exp(-abs(r-.7)*30)+pow(saturate(1-abs(Fbm(p*12)-.5)*20),3)*edge*.45; }
                    else // 圣域：同心法印、十字圣纹、角向刻度。
                    { energy=exp(-abs(r-.75)*45)+exp(-abs(r-.5)*50)+pow(saturate(1-min(abs(p.x),abs(p.y))*14),3)*edge+pow(saturate(cos(angle*24)),16)*exp(-abs(r-.68)*35); }
                    float3 dark=_Tint.rgb*.08;
                    fx=float4(lerp(dark,_Tint.rgb*1.8+energy*.3,saturate(energy)),saturate(energy*.8+edge*.22)*envelope);
                    // 黑洞独立暗核：遮住棋盘才能读成陷落，而不是另一团紫色光晕。
                    if (_Mode < 10.5 && _Shape > 1.5)
                    {
                        float horizon = 1-smoothstep(.28,.38,r);
                        fx.rgb = lerp(fx.rgb, float3(.006,.002,.018), horizon);
                        fx.a = max(fx.a, horizon * envelope);
                    }
                }
                else
                {
                    fx = CommonPattern(p,t);
                }
                fx.a *= _Tint.a * input.color.a;
                // 高亮芯与深轮廓在同一个Pass内合成；降低浅色棋盘透过量，避免“亮色相加后完全看不见”。
                // 不采屏幕、不做GrabPass/Bloom，也不新建材质；暗色焦痕只保留自身色彩。
                float luminance = max(fx.r,max(fx.g,fx.b));
                fx.rgb *= lerp(1.0,_Intensity,smoothstep(.15,.65,luminance));
                // 预乘：rgb 按 alpha 衰减；再按 _Additive 降低输出 alpha，让发光部分“加”在底图上而不是盖住它。
                fx.rgb *= fx.a;
                fx.a *= 1.0 - min(_Additive,1.0-_Contrast*.7);
                return fx;
            }
            ENDCG
        }
    }
    Fallback "Sprites/Default"
}
```

</details>

<details>
<summary>带逐行注释的完整版</summary>

```hlsl
// L001 源码提示。============================================================
// ============================================================
// L002 源码提示。BossSkill —— Boss 技能特效的共享 Shader（25种表现模式，单 Pass，兼容 SpriteRenderer 与图集）。
// BossSkill —— Boss 技能特效的共享 Shader（25种表现模式，单 Pass，兼容 SpriteRenderer 与图集）。
// L003 源码提示。
//
// L004 源码提示。【为什么这些效果共用一个 Shader】
// 【为什么这些效果共用一个 Shader】
// L005 源码提示。Boss 每个技能的特效由若干“片”（SpriteRenderer）拼成：预警圈、冲击波、激光、火球……
// Boss 每个技能的特效由若干“片”（SpriteRenderer）拼成：预警圈、冲击波、激光、火球……
// L006 源码提示。用一个 Shader + 每片自己的 _Mode 参数，所有片共享同一个材质与同一份图集贴图，
// 用一个 Shader + 每片自己的 _Mode 参数，所有片共享同一个材质与同一份图集贴图，
// L007 源码提示。不需要为每种技能克隆材质，也不会因为切换 Shader 造成大量 SetPass。
// 不需要为每种技能克隆材质，也不会因为切换 Shader 造成大量 SetPass。
// L008 源码提示。_Mode 是“整片统一”的参数，GPU每片只走一个分支。真实成本仍需测量，不能把单Pass当作无额外GPU开销。
// _Mode 是“整片统一”的参数，GPU每片只走一个分支；真实成本仍需测量，不能把单Pass当作无额外GPU开销。
// L009 源码提示。
//
// L010 源码提示。【模式一览】（C# 侧见 BossSkillFxView.FxMode，数值必须一致）
// 【模式一览】（C# 侧见 BossSkillFxView.FxMode，数值必须一致）
// L011 源码提示。0 预警区域  ：半透明填充 + 流动警示斜纹 + 发亮描边。_Progress 0→1 表示“快要命中了”，越接近 1 闪得越急
//   0 预警区域  ：半透明填充 + 流动警示斜纹 + 发亮描边；_Progress 0→1 表示“快要命中了”，越接近 1 闪得越急
// L012 源码提示。1 冲击波    ：从中心向外扩散的圆环，扩散越远越细越淡
//   1 冲击波    ：从中心向外扩散的圆环，扩散越远越细越淡
// L013 源码提示。2 激光      ：横向光束，白色内芯 + 彩色外辉 + 沿光束流动的能量噪声
//   2 激光      ：横向光束，白色内芯 + 彩色外辉 + 沿光束流动的能量噪声
// L014 源码提示。3 爆炸火球  ：噪声扰动的火球，白芯→主色→暗红边，随进度膨胀并燃尽
//   3 爆炸火球  ：噪声扰动的火球，白芯→主色→暗红边，随进度膨胀并燃尽
// L015 源码提示。4 贴图发光  ：直接显示贴图（子弹、刀光、炸弹、准星、焦痕），带轻微闪烁
//   4 贴图发光  ：直接显示贴图（子弹、刀光、炸弹、准星、焦痕），带轻微闪烁
// L016 源码提示。5 传送门    ：多臂旋涡，_Progress 控制开合（0 闭合 → 0.5 全开 → 1 闭合）
//   5 传送门    ：多臂旋涡，_Progress 控制开合（0 闭合 → 0.5 全开 → 1 闭合）
// L017 源码提示。6 汲取漩涡  ：向内收缩的螺旋条纹，表现“生命被吸走”
//   6 汲取漩涡  ：向内收缩的螺旋条纹，表现“生命被吸走”
// L018 源码提示。7 彩色激光  ：保留主色光芯，避免红/黄激光在浅色棋盘上被白芯冲淡
//   7 彩色激光  ：保留主色光芯，避免红/黄激光在浅色棋盘上被白芯冲淡
// L019 源码提示。8 暗红魔法球：实心球壳、能量裂纹与流动符文光环，圆图只提供网格
//   8 暗红魔法球：实心球壳、能量裂纹与流动符文光环，圆图只提供网格
// L020 源码提示。
//
// L021 源码提示。【坐标】图集里的 UV 不是 0~1：每片的 _FxUV 记录当前 Sprite 在图集中的矩形，
// 【坐标】图集里的 UV 不是 0~1：每片的 _FxUV 记录当前 Sprite 在图集中的矩形，
// L022 源码提示。先换算回“这张图自己的 0~1 局部坐标”，程序化效果才不会采到隔壁的图。
// 先换算回“这张图自己的 0~1 局部坐标”，程序化效果才不会采到隔壁的图。
// L023 源码提示。【混合】预乘透明度（与项目其他 Sprite Shader 一致）。_Additive=1 时 alpha 输出 0，表现为纯叠加发光。
// 【混合】预乘透明度（与项目其他 Sprite Shader 一致）；_Additive=1 时 alpha 输出 0，表现为纯叠加发光。
// L024 源码提示。============================================================
// ============================================================
// L025 注册项目着色器 「RevGame/Combat/BossSkill」
Shader "RevGame/Combat/BossSkill"
// L026 进入代码或声明的范围
{
    // L027 进入可配置属性的声明段
    Properties
    // L028 进入代码或声明的范围
    {
        // L029 声明 「_MainTex」（特效贴图（图集页）），输入类型与范围为 「2D」，默认 「"white"」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _MainTex ("特效贴图（图集页）", 2D) = "white" {}
        // L030 声明 「_Color」（整体颜色），输入类型与范围为 「Color」，默认 「(1,1,1,1)」
        _Color ("整体颜色", Color) = (1,1,1,1)
        // L031 声明 「_Mode」（效果模式 0~24），输入类型与范围为 「Float」，默认 「4」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _Mode ("效果模式 0~24", Float) = 4
        // L032 声明 「_Intensity」（能量亮度（不依赖Bloom）），输入类型与范围为 「Range(0.5,3)」，默认 「1.65」
        _Intensity ("能量亮度（不依赖Bloom）", Range(0.5,3)) = 1.65
        // L033 声明 「_Contrast」（暗色轮廓强度（浅色棋盘可读性）），输入类型与范围为 「Range(0,1)」，默认 「0.8」
        _Contrast ("暗色轮廓强度（浅色棋盘可读性）", Range(0,1)) = 0.8
        // L034 声明 「_OutlineWidth」（法纹与冲击环粗度），输入类型与范围为 「Range(0.05,0.24)」，默认 「0.13」
        _OutlineWidth ("法纹与冲击环粗度", Range(0.05,0.24)) = 0.13
        // L035 声明 「_Progress」（效果进度 0~1），输入类型与范围为 「Range(0,1)」，默认 「0」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _Progress ("效果进度 0~1", Range(0,1)) = 0
        // L036 声明 「_Tint」（主色），输入类型与范围为 「Color」，默认 「(1,0.35,0.25,1)」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _Tint ("主色", Color) = (1,0.35,0.25,1)
        // L037 声明 「_Shape」（预警形状 0圆 1方），输入类型与范围为 「Float」，默认 「0」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _Shape ("预警形状 0圆 1方", Float) = 0
        // L038 声明 「_Additive」（叠加程度 0正常 1纯发光），输入类型与范围为 「Range(0,1)」，默认 「0.6」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _Additive ("叠加程度 0正常 1纯发光", Range(0,1)) = 0.6
        // L039 声明 「_FxUV」（当前Sprite在图集中的UV矩形），输入类型与范围为 「Vector」，默认 「(0,0,1,1)」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _FxUV ("当前Sprite在图集中的UV矩形", Vector) = (0,0,1,1)
        // L040 声明 「PixelSnap」（Pixel snap），输入类型与范围为 「Float」，默认 「0」
        [MaterialToggle] PixelSnap ("Pixel snap", Float) = 0
        // L041 声明 「_RendererColor」（RendererColor），输入类型与范围为 「Color」，默认 「(1,1,1,1)」。常规 Inspector 隐藏此项，适合由接线或 UI 运行时提供
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        // L042 声明 「_Flip」（Flip），输入类型与范围为 「Vector」，默认 「(1,1,1,1)」。常规 Inspector 隐藏此项，适合由接线或 UI 运行时提供
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        // L043 声明 「_AlphaTex」（External Alpha），输入类型与范围为 「2D」，默认 「"white"」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        // L044 声明 「_EnableExternalAlpha」（Enable External Alpha），输入类型与范围为 「Float」，默认 「0」。此项通常由具体绘制者提供覆盖值
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    // L045 收束当前代码或声明的范围
    }
    // L046 进入一套可选的着色方案
    SubShader
    // L047 进入代码或声明的范围
    {
        // L048 给引擎标记排队、呈现类型或图集能力。Queue 用 Transparent、IgnoreProjector 用 True、RenderType 用 Transparent、PreviewType 用 Plane、CanUseSpriteAtlas 用 True
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        // L049 配置三角形正面或背面剔除 「Off」
        Cull Off
        // L050 配置这一绘制方案的传统光照状态 「Off」
        Lighting Off
        // L051 配置深度缓冲是否更新 「Off」
        ZWrite Off
        // L052 配置来源与底色的混合因子 「One」。用输出 RGB 加上按一减源 Alpha 缩放的已有颜色
        Blend One OneMinusSrcAlpha
        // L053 定义一次绘制及它需要的程序与状态
        Pass
        // L054 进入代码或声明的范围
        {
            // L055 从此处开始编译着色程序
            CGPROGRAM
            // L056 为这个程序声明所需的 Unity Shader 能力级别 「3.0」
            #pragma target 3.0
            // L057 此 Pass 用 Unity 的 SpriteVert 投影实体格片，并传送图集 UV 与顶点色。
            #pragma vertex SpriteVert
            // L058 每个盖住的点进 FragBossSkill。当前模式决定给这个点出什么候选颜色。
            #pragma fragment FragBossSkill
            // L059 为开关 「multi_compile_instancing」 生成候选编译形态，目标构建决定保留组合
            #pragma multi_compile_instancing
            // L060 为开关 「multi_compile _ PIXELSNAP_ON」 生成候选编译形态，目标构建决定保留组合
            #pragma multi_compile _ PIXELSNAP_ON
            // L061 为开关 「multi_compile _ ETC1_EXTERNAL_ALPHA」 生成候选编译形态，目标构建决定保留组合
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            // L062 在编译前引入 「"UnitySprites.cginc"」 的类型、宏和函数供后面的阶段使用
            #include "UnitySprites.cginc"

            // L064 源码提示。Android交叉编译先经DX字节码。half/fixed的条件结果被优化进整数比较时，
            // Android交叉编译先经DX字节码；half/fixed的条件结果被优化进整数比较时，
            // L065 源码提示。Unity 2022.3可能生成非法min-precision指令（X8000，GLES3/Vulkan）。
            // Unity 2022.3可能生成非法min-precision指令（X8000，GLES3/Vulkan）。
            // L066 源码提示。本Shader分支、噪声与颜色计算统一float，显式避免混合精度。不能只凭PC编译判定移动端可用。
            // 本Shader分支、噪声与颜色计算统一float，显式避免混合精度；不能只凭PC编译判定移动端可用。
            // L067 声明 「_Mode」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _Mode;
            // L068 声明 「_Progress」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _Progress;
            // L069 声明 「_Tint」 为 「float4」 类型的数据，后续按这些名字读取或写入
            float4 _Tint;
            // L070 声明 「_Shape」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _Shape;
            // L071 声明 「_Additive」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _Additive;
            // L072 声明 「_Intensity, _Contrast, _OutlineWidth」 为 「float」 类型的数据，后续按这些名字读取或写入
            float _Intensity, _Contrast, _OutlineWidth;
            // L073 声明 「_FxUV」 为 「float4」 类型的数据，后续按这些名字读取或写入
            float4 _FxUV;

            // L075 源码提示。---------------- 噪声工具（不依赖额外贴图，不增加采样） ----------------
            // ---------------- 噪声工具（不依赖额外贴图，不增加采样） ----------------
            // L076 定义 「Hash」，用 「float2 p」 作输入，返回 「float」，用位置生成可重复的伪随机值
            float Hash(float2 p)
            // L077 进入代码或声明的范围
            {
                // L078 把 「frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453)」（frac 取小数部分，折到一个循环或一格内；sin 算正弦周期波；dot 计算点积，用来量投影、朝向或带权通道和） 作为当前函数结果交回
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            // L079 收束当前代码或声明的范围
            }

            // L081 定义 「Noise」，用 「float2 p」 作输入，返回 「float」，查询连续的伪随机场
            float Noise(float2 p)
            // L082 进入代码或声明的范围
            {
                // L083 声明并将 「i」设为 「floor(p)」（floor 向下取整，常用来得到格号）
                float2 i = floor(p);
                // L084 声明并将 「f」设为 「frac(p)」（frac 取小数部分，折到一个循环或一格内）
                float2 f = frac(p);
                // L085 将 「f」设为 「f * f * (3.0 - 2.0 * f)」
                f = f * f * (3.0 - 2.0 * f);
                // L086 声明并将 「a」设为 「Hash(i)」（Hash 用位置生成可重复的伪随机值）
                float a = Hash(i);
                // L087 声明并将 「b」设为 「Hash(i + float2(1, 0))」（Hash 用位置生成可重复的伪随机值）
                float b = Hash(i + float2(1, 0));
                // L088 声明并将 「c」（本段计算的颜色或结果）设为 「Hash(i + float2(0, 1))」（Hash 用位置生成可重复的伪随机值）
                float c = Hash(i + float2(0, 1));
                // L089 声明并将 「d」设为 「Hash(i + float2(1, 1))」（Hash 用位置生成可重复的伪随机值）
                float d = Hash(i + float2(1, 1));
                // L090 把 「lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y)」（lerp 用第三项作权重，在前两个输入之间插值） 作为当前函数结果交回
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            // L091 收束当前代码或声明的范围
            }

            // L093 源码提示。两层叠加的分形噪声：低频决定大形状，高频补细节。只叠两层，手机上足够便宜。
            // 两层叠加的分形噪声：低频决定大形状，高频补细节。只叠两层，手机上足够便宜。
            // L094 定义 「Fbm」，用 「float2 p」 作输入，返回 「float」，叠加不同尺度的噪声得到更细的变化
            float Fbm(float2 p)
            // L095 进入代码或声明的范围
            {
                // L096 把 「Noise(p) * 0.65 + Noise(p * 2.7 + 13.1) * 0.35」（Noise 查询连续的伪随机场） 作为当前函数结果交回
                return Noise(p) * 0.65 + Noise(p * 2.7 + 13.1) * 0.35;
            // L097 收束当前代码或声明的范围
            }

            // L099 源码提示。---------------- 0 预警区域 ----------------
            // ---------------- 0 预警区域 ----------------
            // L100 源码提示。内部：低透明度填充 + 斜向流动警示纹。边缘：亮描边。进度越高，脉冲越快越亮。
            // 内部：低透明度填充 + 斜向流动警示纹；边缘：亮描边；进度越高，脉冲越快越亮。
            // L101 定义 「Telegraph」，用 「float2 p, float t」 作输入，返回 「float4」，按格内位置和归一化进度画预警填色、斜纹与轮廓
            float4 Telegraph(float2 p, float t)
            // L102 进入代码或声明的范围
            {
                // L103 方格模式用两轴绝对值的最大值。圆形模式改用欧氏长度，靠边点因此分布不同。
                float dist = _Shape > 0.5 ? max(abs(p.x), abs(p.y)) : length(p);
                // L104 dist 小于等于 1 时 step 返回 1；外部形状退出有效覆盖权重。
                float inside = step(dist, 1.0);
                // L105 以轮廓宽度决定从内壁向格边的渐变，乘 inside 避免边外被点亮。
                float edge = smoothstep(1.0 - _OutlineWidth * 1.5, 0.96, dist) * inside;
                // L106 源码提示。从中心向外“充能”的填充：t=1 时铺满整个区域，玩家一眼看出还剩多久。
                // 从中心向外“充能”的填充：t=1 时铺满整个区域，玩家一眼看出还剩多久。
                // L107 t 大于等于当前距离时这点得到充能填充。时间推进从中心逐步扩到边缘。
                float charge = step(dist, t) * inside;
                // L108 横纵相加形成斜分布，减去时间移动，然后用 frac 折回一周期并切成两段。
                float stripes = step(0.5, frac((p.x + p.y) * 3.0 - _Time.y * 1.6));
                // L109 进度越高，lerp 选出的脉冲频率越接近 22；每个区域仍读取它自己的距离与斜纹。
                float pulse = 0.55 + 0.45 * sin(_Time.y * lerp(6.0, 22.0, t));
                // L110 把低透明填色、已充能片元、斜纹和更亮的边按不同力度累加成 Alpha。
                float alpha = inside * 0.3 + charge * 0.14 + stripes * inside * 0.1 + edge * (0.65 + 0.3 * pulse);
                // L111 源码提示。深色铺底保持棋子仍可见，粗亮边负责远读。冰雪/金色/星空棋盘都有清晰轮廓。
                // 深色铺底保持棋子仍可见，粗亮边负责远读；冰雪/金色/星空棋盘都有清晰轮廓。
                // L112 从较深的底色往亮色混合，边缘与斜纹贡献更大，棋盘其它物件仍可看。
                float3 rgb = lerp(_Tint.rgb * 0.16, _Tint.rgb * (1.2 + pulse * 0.45), saturate(edge + stripes * 0.26));
                // L113 已被前沿充到的候选点再得到一点颜色，用于看清填完的范围。
                rgb += charge * _Tint.rgb * 0.12;
                // L114 交给调用者当前格内候选的 RGB 和限制为 0～1 的 Alpha，此处仍由外层决定预乘。
                return float4(rgb, saturate(alpha));
            // L115 收束当前代码或声明的范围
            }

            // L117 源码提示。---------------- 1 冲击波 ----------------
            // ---------------- 1 冲击波 ----------------
            // L118 定义 「Shockwave」，用 「float2 p, float t」 作输入，返回 「float4」，按时间推进冲击波半径与亮度
            float4 Shockwave(float2 p, float t)
            // L119 进入代码或声明的范围
            {
                // L120 声明并将 「radius」（到中心的距离或效果半径，以定义式为准）设为 「lerp(0.1, 0.95, t)」（lerp 用第三项作权重，在前两个输入之间插值）
                float radius = lerp(0.1, 0.95, t);
                // L121 声明并将 「width」设为 「lerp(_OutlineWidth * 2.3, _OutlineWidth * .8, t)」（lerp 用第三项作权重，在前两个输入之间插值）
                float width = lerp(_OutlineWidth * 2.3, _OutlineWidth * .8, t);
                // L122 声明并将 「baseDist」设为 「length(p)」（length 取向量长度，即到局部零点的距离）
                float baseDist = length(p);
                // L123 源码提示。两圈以外原输出严格透明。Noise属于[0,1]，扰动最多0.03，留足这个边界后才能跳过噪声/角度。
                // 两圈以外原输出严格透明。Noise属于[0,1]，扰动最多0.03，留足这个边界后才能跳过噪声/角度。
                // L124 源码提示。全屏炸弹冲击波仍有原来的尺寸和两层圆环，只省掉大片透明区域的昂贵片元数学。
                // 全屏炸弹冲击波仍有原来的尺寸和两层圆环，只省掉大片透明区域的昂贵片元数学。
                // L125 编译提示 「[branch]」。只在满足条件时走此分支 「abs(baseDist - radius) > width + .03001 && abs(baseDist - radius * .72) > width * .55 + .03001」（abs 取绝对值）
                [branch] if (abs(baseDist - radius) > width + .03001 && abs(baseDist - radius * .72) > width * .55 + .03001)
                // L126 进入代码或声明的范围
                {
                    // L127 把 「0」 作为当前函数结果交回
                    return 0;
                // L128 收束当前代码或声明的范围
                }
                // L129 声明并将 「dist」设为 「baseDist + (Noise(p * 6.0 + _Time.y * 3.0) - 0.5) * 0.06」（Noise 查询连续的伪随机场）
                float dist = baseDist + (Noise(p * 6.0 + _Time.y * 3.0) - 0.5) * 0.06;
                // L130 声明并将 「ring」设为 「saturate(1.0 - abs(dist - radius) / width)」（saturate 限制到 0～1；abs 取绝对值）
                float ring = saturate(1.0 - abs(dist - radius) / width);
                // L131 将 「ring」将现有值逐分量乘 「ring」
                ring *= ring;
                // L132 声明并将 「fade」设为 「1.0 - t」
                float fade = 1.0 - t;
                // L133 声明并将 「second」设为 「saturate(1.0 - abs(dist - radius * .72) / (width * .55)) * .65」（saturate 限制到 0～1；abs 取绝对值）
                float second = saturate(1.0 - abs(dist - radius * .72) / (width * .55)) * .65;
                // L134 声明并将 「rays」（十字亮芒）设为 「pow(saturate(.5 + .5 * sin(atan2(p.y,p.x) * 16.0)), 10.0) * ring」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波；atan2 按两轴位置求包含方向的角度）
                float rays = pow(saturate(.5 + .5 * sin(atan2(p.y,p.x) * 16.0)), 10.0) * ring;
                // L135 声明并将 「rgb」设为 「lerp(_Tint.rgb * .1, _Tint.rgb + float3(.7,.7,.7) * ring, saturate(ring + second))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                float3 rgb = lerp(_Tint.rgb * .1, _Tint.rgb + float3(.7,.7,.7) * ring, saturate(ring + second));
                // L136 把 「float4(rgb * (1.0 + rays * .6), saturate((ring + second) * fade * 1.45))」（saturate 限制到 0～1） 作为当前函数结果交回
                return float4(rgb * (1.0 + rays * .6), saturate((ring + second) * fade * 1.45));
            // L137 收束当前代码或声明的范围
            }

            // L139 源码提示。---------------- 2 激光 ----------------
            // ---------------- 2 激光 ----------------
            // L140 源码提示。局部坐标 x 沿光束方向（0 起点 → 1 终点），y 横穿光束。
            // 局部坐标 x 沿光束方向（0 起点 → 1 终点），y 横穿光束。
            // L141 定义 「Laser」，用 「float2 uv, float t, float sourceAlpha, float coreWhiten」 作输入，返回 「float4」，画沿片延伸的光束、边缘和亮芯
            float4 Laser(float2 uv, float t, float sourceAlpha, float coreWhiten)
            // L142 进入代码或声明的范围
            {
                // L143 声明并将 「across」设为 「abs(uv.y - 0.5) * 2.0」（abs 取绝对值）
                float across = abs(uv.y - 0.5) * 2.0;
                // L144 源码提示。彩色光束用更饱满的光芯。外侧仍然柔和衰减，浅色格子上不会只剩一根淡线。
                // 彩色光束用更饱满的光芯；外侧仍然柔和衰减，浅色格子上不会只剩一根淡线。
                // L145 声明并将 「colored」设为 「step(coreWhiten, 0.5)」（step 第二项达到第一项时给 1，否则给 0）
                float colored = step(coreWhiten, 0.5);
                // L146 声明并将 「core」（效果亮芯）设为 「saturate(1.0 - across / lerp(0.25, 0.38, colored))」（saturate 限制到 0～1；lerp 用第三项作权重，在前两个输入之间插值）
                float core = saturate(1.0 - across / lerp(0.25, 0.38, colored));
                // L147 声明并将 「glow」设为 「saturate(1.0 - across)」（saturate 限制到 0～1）
                float glow = saturate(1.0 - across);
                // L148 将 「glow」设为 「glow * glow」
                glow = glow * glow;
                // L149 声明并将 「flow」设为 「Fbm(float2(uv.x * 8.0 - _Time.y * 9.0, uv.y * 3.0))」（Fbm 叠加不同尺度的噪声得到更细的变化）
                float flow = Fbm(float2(uv.x * 8.0 - _Time.y * 9.0, uv.y * 3.0));
                // L150 源码提示。开光与收光：进度两端变细变暗，中段最粗最亮。
                // 开光与收光：进度两端变细变暗，中段最粗最亮。
                // L151 声明并将 「envelope」（效果随时间整体起落的权重）设为 「sin(saturate(t) * 3.14159)」（sin 算正弦周期波；saturate 限制到 0～1）
                float envelope = sin(saturate(t) * 3.14159);
                // L152 声明并将 「flicker」设为 「0.85 + 0.15 * sin(_Time.y * 60.0)」（sin 算正弦周期波）
                float flicker = 0.85 + 0.15 * sin(_Time.y * 60.0);
                // L153 声明并将 「energy」（亮部强度）设为 「(core * 1.3 + glow * (0.45 + flow * 0.55)) * envelope * flicker」
                float energy = (core * 1.3 + glow * (0.45 + flow * 0.55)) * envelope * flicker;
                // L154 源码提示。两端用原贴图的柔边收尾，光束不会切成生硬的长方形。
                // 两端用原贴图的柔边收尾，光束不会切成生硬的长方形。
                // L155 声明并将 「ends」设为 「smoothstep(0.0, 0.08, uv.x) * smoothstep(1.0, 0.92, uv.x)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float ends = smoothstep(0.0, 0.08, uv.x) * smoothstep(1.0, 0.92, uv.x);
                // L156 源码提示。彩色模式只让光芯略微提亮。仍复用原来的柔边、流动与开收光，不增加贴图采样。
                // 彩色模式只让光芯略微提亮；仍复用原来的柔边、流动与开收光，不增加贴图采样。
                // L157 声明并将 「rgb」设为 「lerp(_Tint.rgb, float3(1, 1, 1), core * coreWhiten)」（lerp 用第三项作权重，在前两个输入之间插值）
                float3 rgb = lerp(_Tint.rgb, float3(1, 1, 1), core * coreWhiten);
                // L158 源码提示。彩色模式提高线身覆盖率并限制过曝。旧白芯模式保持原有亮度与透明度。
                // 彩色模式提高线身覆盖率并限制过曝；旧白芯模式保持原有亮度与透明度。
                // L159 声明并将 「contour」设为 「smoothstep(.46,.72,across) * (1.0-smoothstep(.8,1.0,across))」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float contour = smoothstep(.46,.72,across) * (1.0-smoothstep(.8,1.0,across));
                // L160 声明并将 「light」设为 「lerp(rgb * energy, rgb * (1.0 + core * 0.35 + flow * .22), colored)」（lerp 用第三项作权重，在前两个输入之间插值）
                float3 light = lerp(rgb * energy, rgb * (1.0 + core * 0.35 + flow * .22), colored);
                // L161 将 「light」设为 「lerp(light, _Tint.rgb*.065, contour * _Contrast)」（lerp 用第三项作权重，在前两个输入之间插值）
                light = lerp(light, _Tint.rgb*.065, contour * _Contrast);
                // L162 声明并将 「coverage」（此层能贡献颜色的覆盖量）设为 「max(sourceAlpha, lerp(0.35, 0.85, colored))」（max 取较大的值；lerp 用第三项作权重，在前两个输入之间插值）
                float coverage = max(sourceAlpha, lerp(0.35, 0.85, colored));
                // L163 把 「float4(light, saturate(max(energy,contour*.8*envelope) * ends * coverage))」（saturate 限制到 0～1；max 取较大的值） 作为当前函数结果交回
                return float4(light, saturate(max(energy,contour*.8*envelope) * ends * coverage));
            // L164 收束当前代码或声明的范围
            }

            // L166 源码提示。---------------- 3 爆炸火球 ----------------
            // ---------------- 3 爆炸火球 ----------------
            // L167 定义 「Explosion」，用 「float2 p, float t, float sourceAlpha」 作输入，返回 「float4」，按进度生成爆发核心和外缘
            float4 Explosion(float2 p, float t, float sourceAlpha)
            // L168 进入代码或声明的范围
            {
                // L169 声明并将 「dist」设为 「length(p)」（length 取向量长度，即到局部零点的距离）
                float dist = length(p);
                // L170 源码提示。两层噪声权重之和为1，最大半径不超过此上界。原公式在界外heat/alpha均为0。
                // 两层噪声权重之和为1，最大半径不超过此上界；原公式在界外heat/alpha均为0。
                // L171 编译提示 「[branch]」。只在满足条件时走此分支 「dist > lerp(0.25, 1.0, sqrt(t)) * 1.15001 || t >= 1.0」（lerp 用第三项作权重，在前两个输入之间插值；sqrt 取平方根）
                [branch] if (dist > lerp(0.25, 1.0, sqrt(t)) * 1.15001 || t >= 1.0)
                // L172 进入代码或声明的范围
                {
                    // L173 把 「0」 作为当前函数结果交回
                    return 0;
                // L174 收束当前代码或声明的范围
                }
                // L175 源码提示。噪声扰动边缘，火球不是完美的圆。随时间翻滚。
                // 噪声扰动边缘，火球不是完美的圆；随时间翻滚。
                // L176 声明并将 「turbulence」设为 「Fbm(p * 3.5 + float2(0, -_Time.y * 2.5))」（Fbm 叠加不同尺度的噪声得到更细的变化）
                float turbulence = Fbm(p * 3.5 + float2(0, -_Time.y * 2.5));
                // L177 声明并将 「radius」（到中心的距离或效果半径，以定义式为准）设为 「lerp(0.25, 1.0, sqrt(t)) * (0.8 + turbulence * 0.35)」（lerp 用第三项作权重，在前两个输入之间插值；sqrt 取平方根）
                float radius = lerp(0.25, 1.0, sqrt(t)) * (0.8 + turbulence * 0.35);
                // L178 声明并将 「body」（主体覆盖强度）设为 「saturate(1.0 - dist / max(radius, 0.001))」（saturate 限制到 0～1；max 取较大的值）
                float body = saturate(1.0 - dist / max(radius, 0.001));
                // L179 源码提示。燃尽：后半段从内部开始出现“烧穿”的空洞。
                // 燃尽：后半段从内部开始出现“烧穿”的空洞。
                // L180 声明并将 「burnout」设为 「smoothstep(t * 1.1 - 0.15, t * 1.1, turbulence * body)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float burnout = smoothstep(t * 1.1 - 0.15, t * 1.1, turbulence * body);
                // L181 声明并将 「heat」设为 「body * lerp(1.0, burnout, saturate(t * 1.6 - 0.4))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                float heat = body * lerp(1.0, burnout, saturate(t * 1.6 - 0.4));
                // L182 声明并将 「hot」设为 「float3(1.0, 0.96, 0.8)」
                float3 hot = float3(1.0, 0.96, 0.8);
                // L183 声明并将 「rim」设为 「float3(0.35, 0.05, 0.02)」
                float3 rim = float3(0.35, 0.05, 0.02);
                // L184 声明并将 「rgb」设为 「lerp(rim, lerp(_Tint.rgb, hot, smoothstep(0.55, 0.95, heat)), smoothstep(0.0, 0.45, heat))」（lerp 用第三项作权重，在前两个输入之间插值；smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float3 rgb = lerp(rim, lerp(_Tint.rgb, hot, smoothstep(0.55, 0.95, heat)), smoothstep(0.0, 0.45, heat));
                // L185 声明并将 「alpha」（透明度或覆盖权重）设为 「smoothstep(0.02, 0.25, heat) * (1.0 - smoothstep(0.75, 1.0, t)) * max(sourceAlpha, 0.5)」（smoothstep 按两个边界把第三项平滑过渡为 0～1；max 取较大的值）
                float alpha = smoothstep(0.02, 0.25, heat) * (1.0 - smoothstep(0.75, 1.0, t)) * max(sourceAlpha, 0.5);
                // L186 把 「float4(rgb * (0.8 + heat), alpha)」 作为当前函数结果交回
                return float4(rgb * (0.8 + heat), alpha);
            // L187 收束当前代码或声明的范围
            }

            // L189 源码提示。---------------- 5 传送门 / 6 汲取漩涡 ----------------
            // ---------------- 5 传送门 / 6 汲取漩涡 ----------------
            // L190 源码提示。direction = +1 向外旋（传送门），-1 向内收（汲取）。
            // direction = +1 向外旋（传送门），-1 向内收（汲取）。
            // L191 定义 「Vortex」，用 「float2 p, float t, float direction」 作输入，返回 「float4」，用局部角度、距离和旋向画旋涡
            float4 Vortex(float2 p, float t, float direction)
            // L192 进入代码或声明的范围
            {
                // L193 声明并将 「dist」设为 「length(p)」（length 取向量长度，即到局部零点的距离）
                float dist = length(p);
                // L194 声明并将 「angle」（局部方向角）设为 「atan2(p.y, p.x)」（atan2 按两轴位置求包含方向的角度）
                float angle = atan2(p.y, p.x);
                // L195 声明并将 「open」设为 「direction > 0 ? sin(saturate(t) * 3.14159) : 1.0 - t * 0.6」（sin 算正弦周期波；saturate 限制到 0～1）
                float open = direction > 0 ? sin(saturate(t) * 3.14159) : 1.0 - t * 0.6;
                // L196 声明并将 「twist」设为 「angle * 5.0 + dist * 9.0 * direction - _Time.y * 6.0 * direction」
                float twist = angle * 5.0 + dist * 9.0 * direction - _Time.y * 6.0 * direction;
                // L197 声明并将 「arms」设为 「saturate(sin(twist) * 0.5 + 0.5)」（saturate 限制到 0～1；sin 算正弦周期波）
                float arms = saturate(sin(twist) * 0.5 + 0.5);
                // L198 将 「arms」设为 「arms * arms」
                arms = arms * arms;
                // L199 声明并将 「disk」设为 「saturate(1.0 - dist / max(open, 0.001))」（saturate 限制到 0～1；max 取较大的值）
                float disk = saturate(1.0 - dist / max(open, 0.001));
                // L200 声明并将 「rim」设为 「saturate(1.0 - abs(dist - open * 0.85) / 0.12)」（saturate 限制到 0～1；abs 取绝对值）
                float rim = saturate(1.0 - abs(dist - open * 0.85) / 0.12);
                // L201 声明并将 「center」设为 「saturate(1.0 - dist / 0.25)」（saturate 限制到 0～1）
                float center = saturate(1.0 - dist / 0.25);
                // L202 声明并将 「alpha」（透明度或覆盖权重）设为 「disk * (arms * 0.7 + 0.15) + rim * 0.6 + center * open * 0.5」
                float alpha = disk * (arms * 0.7 + 0.15) + rim * 0.6 + center * open * 0.5;
                // L203 声明并将 「rgb」设为 「lerp(_Tint.rgb, float3(1, 1, 1), center * 0.7 + rim * 0.3)」（lerp 用第三项作权重，在前两个输入之间插值）
                float3 rgb = lerp(_Tint.rgb, float3(1, 1, 1), center * 0.7 + rim * 0.3);
                // L204 把 「float4(rgb * (1.0 + rim), saturate(alpha))」（saturate 限制到 0～1） 作为当前函数结果交回
                return float4(rgb * (1.0 + rim), saturate(alpha));
            // L205 收束当前代码或声明的范围
            }

            // L207 源码提示。---------------- 8 暗红魔法球 ----------------
            // ---------------- 8 暗红魔法球 ----------------
            // L208 源码提示。圆图只承载 FullRect 网格：不乘源图的 RGB/Alpha，避免细图和透明区域把球体消掉。
            // 圆图只承载 FullRect 网格：不乘源图的 RGB/Alpha，避免细图和透明区域把球体消掉。
            // L209 源码提示。实心酒红球壳遮住浅色棋盘，亮红裂纹与双层流动光环提供冲击力。不依赖 Bloom。
            // 实心酒红球壳遮住浅色棋盘，亮红裂纹与双层流动光环提供冲击力；不依赖 Bloom。
            // L210 定义 「MagicOrb」，用 「float2 p, float t」 作输入，返回 「float4」，计算能量球的颜色、亮芯与覆盖
            float4 MagicOrb(float2 p, float t)
            // L211 进入代码或声明的范围
            {
                // L212 声明并将 「dist」设为 「length(p)」（length 取向量长度，即到局部零点的距离）
                float dist = length(p);
                // L213 声明并将 「turbulence」设为 「Fbm(p * 5.0 + float2(_Time.y * 1.2, -_Time.y * 1.7))」（Fbm 叠加不同尺度的噪声得到更细的变化）
                float turbulence = Fbm(p * 5.0 + float2(_Time.y * 1.2, -_Time.y * 1.7));
                // L214 声明并将 「body」（主体覆盖强度）设为 「1.0 - smoothstep(0.53, 0.62, dist)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float body = 1.0 - smoothstep(0.53, 0.62, dist);
                // L215 声明并将 「core」（效果亮芯）设为 「1.0 - smoothstep(0.05, 0.44, length(p + float2(0.12, -0.1)))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；length 取向量长度，即到局部零点的距离）
                float core = 1.0 - smoothstep(0.05, 0.44, length(p + float2(0.12, -0.1)));
                // L216 声明并将 「veins」设为 「pow(saturate(1.0 - abs(turbulence - 0.52) * 11.0), 3.0) * body」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值）
                float veins = pow(saturate(1.0 - abs(turbulence - 0.52) * 11.0), 3.0) * body;
                // L217 声明并将 「angle」（局部方向角）设为 「atan2(p.y, p.x)」（atan2 按两轴位置求包含方向的角度）
                float angle = atan2(p.y, p.x);
                // L218 声明并将 「flow」设为 「0.55 + 0.45 * sin(angle * 5.0 - _Time.y * 5.0 + turbulence * 5.0)」（sin 算正弦周期波）
                float flow = 0.55 + 0.45 * sin(angle * 5.0 - _Time.y * 5.0 + turbulence * 5.0);
                // L219 声明并将 「rim」设为 「pow(saturate(1.0 - abs(dist - 0.60) / 0.09), 2.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值）
                float rim = pow(saturate(1.0 - abs(dist - 0.60) / 0.09), 2.0);
                // L220 声明并将 「rune」设为 「pow(saturate(1.0 - abs(dist - 0.79) / 0.045), 2.0) * flow」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值）
                float rune = pow(saturate(1.0 - abs(dist - 0.79) / 0.045), 2.0) * flow;
                // L221 声明并将 「halo」（外侧光晕）设为 「pow(saturate(1.0 - dist), 3.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1）
                float halo = pow(saturate(1.0 - dist), 3.0);
                // L222 声明并将 「pulse」（随时间变化的亮度权重）设为 「0.88 + 0.12 * sin(_Time.y * 8.0)」（sin 算正弦周期波）
                float pulse = 0.88 + 0.12 * sin(_Time.y * 8.0);
                // L223 声明并将 「shell」设为 「lerp(float3(0.035, 0.002, 0.009), _Tint.rgb * 0.52, turbulence)」（lerp 用第三项作权重，在前两个输入之间插值）
                float3 shell = lerp(float3(0.035, 0.002, 0.009), _Tint.rgb * 0.52, turbulence);
                // L224 声明并将 「rgb」设为 「shell + float3(1.0, 0.09, 0.035) * (veins * 0.85 + core * 0.55)」
                float3 rgb = shell + float3(1.0, 0.09, 0.035) * (veins * 0.85 + core * 0.55);
                // L225 将 「rgb」在现有值上加 「float3(0.95, 0.035, 0.075) * (rim * 1.15 + rune * 0.8 + halo * 0.22) * pulse」
                rgb += float3(0.95, 0.035, 0.075) * (rim * 1.15 + rune * 0.8 + halo * 0.22) * pulse;
                // L226 声明并将 「alpha」（透明度或覆盖权重）设为 「saturate(body * 0.98 + rim * 0.9 + rune * 0.75 + halo * 0.32)」（saturate 限制到 0～1）
                float alpha = saturate(body * 0.98 + rim * 0.9 + rune * 0.75 + halo * 0.32);
                // L227 把 「float4(rgb, alpha * (1.0 - smoothstep(0.85, 1.0, t)))」（smoothstep 按两个边界把第三项平滑过渡为 0～1） 作为当前函数结果交回
                return float4(rgb, alpha * (1.0 - smoothstep(0.85, 1.0, t)));
            // L228 收束当前代码或声明的范围
            }

            // L230 源码提示。16~24：九种通用技能独立形态。每个受影响格仍只使用一片，不靠无上限堆粒子制造冲击。
            // 16~24：九种通用技能独立形态。每个受影响格仍只使用一片，不靠无上限堆粒子制造冲击。
            // L231 源码提示。深色能量壳+高亮内纹在亮冰盘和暗星盘都可读。所有遮罩保持透明外边缘。
            // 深色能量壳+高亮内纹在亮冰盘和暗星盘都可读；所有遮罩保持透明外边缘。
            // L232 定义 「CommonPattern」，用 「float2 p, float t」 作输入，返回 「float4」，根据扩展技能编号画不同的程序纹样
            float4 CommonPattern(float2 p, float t)
            // L233 进入代码或声明的范围
            {
                // L234 声明并将 「r」（到效果中心的距离）设为 「length(p)」（length 取向量长度，即到局部零点的距离）
                float r = length(p);
                // L235 源码提示。16~23 的外壳和能量由单位圆遮罩归零，陨星另有的一项也在圆外归零。
                // 16~23 的外壳和能量由单位圆遮罩归零，陨星另有的一项也在圆外归零。
                // L236 源码提示。在浮点边界外保留余量。最终颜色按 Alpha 预乘，这些像素原本不会遮住或照亮背景。
                // 在浮点边界外保留余量。最终颜色按 Alpha 预乘，这些像素原本不会遮住或照亮背景。
                // L237 源码提示。24 的末日法印还有跨过单位圆的刻度尾光，完整保留原计算。
                // 24 的末日法印还有跨过单位圆的刻度尾光，完整保留原计算。
                // L238 编译提示 「[branch]」。只在满足条件时走此分支 「_Mode < 23.5 && r > 1.0001」
                [branch] if (_Mode < 23.5 && r > 1.0001)
                // L239 进入代码或声明的范围
                {
                    // L240 把 「0」 作为当前函数结果交回
                    return 0;
                // L241 收束当前代码或声明的范围
                }
                // L242 声明并将 「a」设为 「atan2(p.y,p.x)」（atan2 按两轴位置求包含方向的角度）
                float a = atan2(p.y,p.x);
                // L243 声明并将 「edge」（边缘权重）设为 「1.0-smoothstep(.82,1.0,r)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float edge = 1.0-smoothstep(.82,1.0,r);
                // L244 声明并将 「energy」（亮部强度）设为 「0, body = 0」
                float energy = 0, body = 0;
                // L245 声明并将 「envelope」（效果随时间整体起落的权重）设为 「smoothstep(0,.065,t)*(1.0-smoothstep(.63,1.0,t))」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                float envelope = smoothstep(0,.065,t)*(1.0-smoothstep(.63,1.0,t));
                // L246 编译提示 「[branch]」。只在满足条件时走此分支 「_Mode < 16.5」
                [branch] if (_Mode < 16.5) // 陨星：翻涌火核与裂纹冲击壳。
                // L247 进入代码或声明的范围
                {
                    // L248 声明并将 「cloud」设为 「Fbm(p*4.0 + float2(_Time.y*1.2,-_Time.y*3.0))」（Fbm 叠加不同尺度的噪声得到更细的变化）
                    float cloud = Fbm(p*4.0 + float2(_Time.y*1.2,-_Time.y*3.0));
                    // L249 将 「body」（主体覆盖强度）设为 「(1.0-smoothstep(.5,.87,r+cloud*.18))*edge」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    body = (1.0-smoothstep(.5,.87,r+cloud*.18))*edge;
                    // L250 将 「energy」（亮部强度）设为 「pow(saturate(1.0-r),2.0)*2.0 + pow(saturate(1.0-abs(cloud-.5)*8.0),3.0)*body」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值）
                    energy = pow(saturate(1.0-r),2.0)*2.0 + pow(saturate(1.0-abs(cloud-.5)*8.0),3.0)*body;
                // L251 收束当前代码或声明的范围
                }
                // L252 前面的分支未命中，再判断 「_Mode < 17.5」
                else if (_Mode < 17.5) // 十字激光：四臂光核和外侧电弧。
                // L253 进入代码或声明的范围
                {
                    // L254 声明并将 「cross」设为 「1.0-smoothstep(.1,.29,min(abs(p.x),abs(p.y)))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；min 取较小的值；abs 取绝对值）
                    float cross = 1.0-smoothstep(.1,.29,min(abs(p.x),abs(p.y)));
                    // L255 将 「energy」（亮部强度）设为 「cross*edge + pow(saturate(.5+.5*sin(r*31.0-_Time.y*19.0)),8.0)*edge*.45」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波）
                    energy = cross*edge + pow(saturate(.5+.5*sin(r*31.0-_Time.y*19.0)),8.0)*edge*.45;
                    // L256 将 「body」（主体覆盖强度）设为 「(1.0-smoothstep(.24,.39,min(abs(p.x),abs(p.y))))*edge」（smoothstep 按两个边界把第三项平滑过渡为 0～1；min 取较小的值；abs 取绝对值）
                    body = (1.0-smoothstep(.24,.39,min(abs(p.x),abs(p.y))))*edge;
                // L257 收束当前代码或声明的范围
                }
                // L258 前面的分支未命中，再判断 「_Mode < 18.5」
                else if (_Mode < 18.5) // 冰霜新星：六角晶枝从内向外爆开。
                // L259 进入代码或声明的范围
                {
                    // L260 声明并将 「crystal」设为 「pow(saturate(.5+.5*cos(a*6.0)),12.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；cos 算余弦周期波）
                    float crystal = pow(saturate(.5+.5*cos(a*6.0)),12.0);
                    // L261 声明并将 「shell」设为 「1.0-smoothstep(_OutlineWidth*.4,_OutlineWidth,abs(r-(.28+t*.63)))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                    float shell = 1.0-smoothstep(_OutlineWidth*.4,_OutlineWidth,abs(r-(.28+t*.63)));
                    // L262 将 「energy」（亮部强度）设为 「(crystal*.8+shell)*edge」
                    energy = (crystal*.8+shell)*edge;
                    // L263 将 「body」（主体覆盖强度）设为 「(crystal*.35+shell*.8)*edge」
                    body = (crystal*.35+shell*.8)*edge;
                // L264 收束当前代码或声明的范围
                }
                // L265 前面的分支未命中，再判断 「_Mode < 19.5」
                else if (_Mode < 19.5) // 连锁雷电：分叉闪电，随时间迅速摆动。
                // L266 进入代码或声明的范围
                {
                    // L267 声明并将 「zig」设为 「sin(p.y*15.0+_Time.y*36.0)*.14 + sin(p.y*29.0)*.055」（sin 算正弦周期波）
                    float zig = sin(p.y*15.0+_Time.y*36.0)*.14 + sin(p.y*29.0)*.055;
                    // L268 声明并将 「bolt」设为 「1.0-smoothstep(.045,.14,abs(p.x-zig))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                    float bolt = 1.0-smoothstep(.045,.14,abs(p.x-zig));
                    // L269 声明并将 「branch」设为 「1.0-smoothstep(.025,.075,abs(p.x+p.y*.6-zig))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                    float branch = 1.0-smoothstep(.025,.075,abs(p.x+p.y*.6-zig));
                    // L270 将 「energy」（亮部强度）设为 「(bolt+branch*.65)*edge」
                    energy = (bolt+branch*.65)*edge;
                    // L271 将 「body」（主体覆盖强度）设为 「(1.0-smoothstep(.15,.27,abs(p.x-zig)))*edge」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                    body = (1.0-smoothstep(.15,.27,abs(p.x-zig)))*edge;
                // L272 收束当前代码或声明的范围
                }
                // L273 前面的分支未命中，再判断 「_Mode < 20.5」
                else if (_Mode < 20.5) // 毒沼：深绿色浆体、发亮泡沫与不规则外沿。
                // L274 进入代码或声明的范围
                {
                    // L275 声明并将 「n」设为 「Fbm(p*5.0+float2(_Time.y*.5,_Time.y*.2))」（Fbm 叠加不同尺度的噪声得到更细的变化）
                    float n = Fbm(p*5.0+float2(_Time.y*.5,_Time.y*.2));
                    // L276 将 「body」（主体覆盖强度）设为 「(1.0-smoothstep(.65,.95,r+(n-.5)*.18))*edge」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    body = (1.0-smoothstep(.65,.95,r+(n-.5)*.18))*edge;
                    // L277 声明并将 「bubbles」设为 「pow(saturate(1.0-abs(n-.56)*12.0),3.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值）
                    float bubbles = pow(saturate(1.0-abs(n-.56)*12.0),3.0);
                    // L278 将 「energy」（亮部强度）设为 「(bubbles*.95 + pow(saturate(1.0-r),3.0)*.35)*body」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1）
                    energy = (bubbles*.95 + pow(saturate(1.0-r),3.0)*.35)*body;
                // L279 收束当前代码或声明的范围
                }
                // L280 前面的分支未命中，再判断 「_Mode < 21.5」
                else if (_Mode < 21.5) // 烈焰墙：火舌向上奔涌，不是普通静态火苗图。
                // L281 进入代码或声明的范围
                {
                    // L282 声明并将 「n」设为 「Fbm(float2(p.x*4.0,p.y*3.0-_Time.y*5.0))」（Fbm 叠加不同尺度的噪声得到更细的变化）
                    float n = Fbm(float2(p.x*4.0,p.y*3.0-_Time.y*5.0));
                    // L283 声明并将 「flame」设为 「saturate(1.0-abs(p.x)*(1.4+p.y*.45)+n*.45-p.y*.35)」（saturate 限制到 0～1；abs 取绝对值）
                    float flame = saturate(1.0-abs(p.x)*(1.4+p.y*.45)+n*.45-p.y*.35);
                    // L284 将 「body」（主体覆盖强度）设为 「smoothstep(.26,.48,flame)*edge」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    body = smoothstep(.26,.48,flame)*edge;
                    // L285 将 「energy」（亮部强度）设为 「pow(saturate(flame-.2),2.0)*2.0*edge」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1）
                    energy = pow(saturate(flame-.2),2.0)*2.0*edge;
                // L286 收束当前代码或声明的范围
                }
                // L287 前面的分支未命中，再判断 「_Mode < 22.5」
                else if (_Mode < 22.5) // 冰枪：粗长棱晶与侧向冰屑。
                // L288 进入代码或声明的范围
                {
                    // L289 声明并将 「diamond」（菱形轮廓权重或距离）设为 「abs(p.x)*.72+abs(p.y)*2.7」（abs 取绝对值）
                    float diamond = abs(p.x)*.72+abs(p.y)*2.7;
                    // L290 将 「body」（主体覆盖强度）设为 「(1.0-smoothstep(.69,.88,diamond))*edge」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    body = (1.0-smoothstep(.69,.88,diamond))*edge;
                    // L291 声明并将 「facets」设为 「pow(saturate(1.0-abs(p.y+p.x*.12)*14.0),2.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值）
                    float facets = pow(saturate(1.0-abs(p.y+p.x*.12)*14.0),2.0);
                    // L292 将 「energy」（亮部强度）设为 「(facets + pow(saturate(1.0-diamond),2.0))*body」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1）
                    energy = (facets + pow(saturate(1.0-diamond),2.0))*body;
                // L293 收束当前代码或声明的范围
                }
                // L294 前面的分支未命中，再判断 「_Mode < 23.5」
                else if (_Mode < 23.5) // 重力井：深色核心、向内螺旋及发亮视界。
                // L295 进入代码或声明的范围
                {
                    // L296 声明并将 「spiral」设为 「pow(saturate(.5+.5*sin(a*4.0+r*23.0+_Time.y*10.0)),5.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波）
                    float spiral = pow(saturate(.5+.5*sin(a*4.0+r*23.0+_Time.y*10.0)),5.0);
                    // L297 将 「body」（主体覆盖强度）设为 「edge*.8」
                    body = edge*.8;
                    // L298 将 「energy」（亮部强度）设为 「(spiral*.7+exp(-abs(r-.45)*24.0))*smoothstep(.17,.27,r)*edge」（exp 算自然指数，负输入越小则衰减越强；abs 取绝对值；smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    energy = (spiral*.7+exp(-abs(r-.45)*24.0))*smoothstep(.17,.27,r)*edge;
                // L299 收束当前代码或声明的范围
                }
                // L300 前面的扩展模式都未命中，在下面处理烙印的几何纹样。
                else // 末日法印：菱形禁制、旋转刻度与中央裂纹。
                // L301 进入代码或声明的范围
                {
                    // L302 声明并将 「diamond」（菱形轮廓权重或距离）设为 「abs(p.x)+abs(p.y)」（abs 取绝对值）
                    float diamond = abs(p.x)+abs(p.y);
                    // L303 声明并将 「seal」设为 「1.0-smoothstep(.04,_OutlineWidth,abs(diamond-.71))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值）
                    float seal = 1.0-smoothstep(.04,_OutlineWidth,abs(diamond-.71));
                    // L304 声明并将 「rune」设为 「pow(saturate(cos(a*12.0-_Time.y*4.0)),12.0)*exp(-abs(r-.61)*20.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；cos 算余弦周期波；exp 算自然指数，负输入越小则衰减越强）
                    float rune = pow(saturate(cos(a*12.0-_Time.y*4.0)),12.0)*exp(-abs(r-.61)*20.0);
                    // L305 将 「body」（主体覆盖强度）设为 「(1.0-smoothstep(.75,.98,diamond))*.7」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    body = (1.0-smoothstep(.75,.98,diamond))*.7;
                    // L306 将 「energy」（亮部强度）设为 「seal+rune+pow(saturate(1.0-min(abs(p.x),abs(p.y))*18.0),4.0)*edge*.65」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；min 取较小的值；abs 取绝对值）
                    energy = seal+rune+pow(saturate(1.0-min(abs(p.x),abs(p.y))*18.0),4.0)*edge*.65;
                // L307 收束当前代码或声明的范围
                }
                // L308 声明并将 「rgb」设为 「lerp(_Tint.rgb*.055, _Tint.rgb*1.45+float3(.38,.38,.38)*saturate(energy),saturate(energy))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                float3 rgb = lerp(_Tint.rgb*.055, _Tint.rgb*1.45+float3(.38,.38,.38)*saturate(energy),saturate(energy));
                // L309 把 「float4(rgb,saturate(max(body*.82,energy))*envelope)」（saturate 限制到 0～1；max 取较大的值） 作为当前函数结果交回
                return float4(rgb,saturate(max(body*.82,energy))*envelope);
            // L310 收束当前代码或声明的范围
            }

            // L312 定义 「FragBossSkill」，用 「v2f input」 作输入，返回 「float4」，根据输入片元数据计算输出
            float4 FragBossSkill(v2f input) : SV_Target
            // L313 进入代码或声明的范围
            {
                // L314 源码提示。程序化圆环/场不使用原图像素。仅需要素材alpha/颜色的模式才采图。
                // 程序化圆环/场不使用原图像素；仅需要素材alpha/颜色的模式才采图。
                // L315 声明并将 「source」（这里读取的原贴图颜色和透明度）设为 「0」
                float4 source = 0;
                // L316 编译提示 「[branch]」。只在满足条件时走此分支 「(_Mode > 1.5 && _Mode < 4.5) || (_Mode > 6.5 && _Mode < 7.5) || (_Mode > 8.5 && _Mode < 9.5)」
                [branch] if ((_Mode > 1.5 && _Mode < 4.5) || (_Mode > 6.5 && _Mode < 7.5) || (_Mode > 8.5 && _Mode < 9.5))
                // L317 进入代码或声明的范围
                {
                    // L318 将 「source」（这里读取的原贴图颜色和透明度）设为 「(float4)SampleSpriteTexture(input.texcoord) * (float4)input.color」（SampleSpriteTexture 按 Sprite 的采样约定读取图集颜色和透明度）
                    source = (float4)SampleSpriteTexture(input.texcoord) * (float4)input.color;
                // L319 收束当前代码或声明的范围
                }
                // L320 从当前采样坐标减掉图集起点并逐轴除宽高，极小分母用 max 保底，得到小图局部 UV。
                float2 uv = (input.texcoord - _FxUV.xy) / max(_FxUV.zw, float2(0.0001, 0.0001));
                // L321 把局部 [0,1] 的正方形平移并放大到 [-1,1]，危险格中心为零。
                float2 p = uv * 2.0 - 1.0;
                // L322 把 C# 提交的进度限制在 0～1，几何所在格子由早先的 CPU 出片决定。
                float t = saturate(_Progress);
                // L323 声明 「fx」 为 「float4」 类型的数据，后续按这些名字读取或写入
                float4 fx;
                // L324 0 是预警模式。阈值 0.5 让整数 mode 进入这处绘制分支。
                [branch] if (_Mode < 0.5)
                // L325 进入代码或声明的范围
                {
                    // L326 以已经换算好的格内位置和受限进度，调用 Telegraph 生成当前点 RGB 与 Alpha。
                    fx = Telegraph(p, t);
                // L327 收束当前代码或声明的范围
                }
                // L328 前面的分支未命中，再判断 「_Mode < 1.5」
                else if (_Mode < 1.5)
                // L329 进入代码或声明的范围
                {
                    // L330 将 「fx」设为 「Shockwave(p, t)」（Shockwave 按时间推进冲击波半径与亮度）
                    fx = Shockwave(p, t);
                // L331 收束当前代码或声明的范围
                }
                // L332 前面的分支未命中，再判断 「_Mode < 2.5」
                else if (_Mode < 2.5)
                // L333 进入代码或声明的范围
                {
                    // L334 将 「fx」设为 「Laser(uv, t, source.a, 1.0)」（Laser 画沿片延伸的光束、边缘和亮芯）
                    fx = Laser(uv, t, source.a, 1.0);
                // L335 收束当前代码或声明的范围
                }
                // L336 前面的分支未命中，再判断 「_Mode < 3.5」
                else if (_Mode < 3.5)
                // L337 进入代码或声明的范围
                {
                    // L338 将 「fx」设为 「Explosion(p, t, source.a)」（Explosion 按进度生成爆发核心和外缘）
                    fx = Explosion(p, t, source.a);
                // L339 收束当前代码或声明的范围
                }
                // L340 前面的分支未命中，再判断 「_Mode < 4.5」
                else if (_Mode < 4.5)
                // L341 进入代码或声明的范围
                {
                    // L342 源码提示。贴图本身是白色发光图：用主色染色并加一点闪烁。焦痕这类暗色片用 _Additive=0 正常混合。
                    // 贴图本身是白色发光图：用主色染色并加一点闪烁；焦痕这类暗色片用 _Additive=0 正常混合。
                    // L343 声明并将 「flicker」设为 「0.9 + 0.1 * sin(_Time.y * 40.0 + uv.x * 6.0)」（sin 算正弦周期波）
                    float flicker = 0.9 + 0.1 * sin(_Time.y * 40.0 + uv.x * 6.0);
                    // L344 将 「fx」设为 「float4(_Tint.rgb * source.rgb * flicker, source.a * (1.0 - t))」
                    fx = float4(_Tint.rgb * source.rgb * flicker, source.a * (1.0 - t));
                // L345 收束当前代码或声明的范围
                }
                // L346 前面的分支未命中，再判断 「_Mode < 5.5」
                else if (_Mode < 5.5)
                // L347 进入代码或声明的范围
                {
                    // L348 将 「fx」设为 「Vortex(p, t, 1.0)」（Vortex 用局部角度、距离和旋向画旋涡）
                    fx = Vortex(p, t, 1.0);
                // L349 收束当前代码或声明的范围
                }
                // L350 前面的分支未命中，再判断 「_Mode < 6.5」
                else if (_Mode < 6.5)
                // L351 进入代码或声明的范围
                {
                    // L352 将 「fx」设为 「Vortex(p, t, -1.0)」（Vortex 用局部角度、距离和旋向画旋涡）
                    fx = Vortex(p, t, -1.0);
                // L353 收束当前代码或声明的范围
                }
                // L354 前面的分支未命中，再判断 「_Mode < 7.5」
                else if (_Mode < 7.5)
                // L355 进入代码或声明的范围
                {
                    // L356 将 「fx」设为 「Laser(uv, t, source.a, 0.06)」（Laser 画沿片延伸的光束、边缘和亮芯）
                    fx = Laser(uv, t, source.a, 0.06);
                // L357 收束当前代码或声明的范围
                }
                // L358 前面的分支未命中，再判断 「_Mode < 8.5」
                else if (_Mode < 8.5)
                // L359 进入代码或声明的范围
                {
                    // L360 将 「fx」设为 「MagicOrb(p, t)」（MagicOrb 计算能量球的颜色、亮芯与覆盖）
                    fx = MagicOrb(p, t);
                // L361 收束当前代码或声明的范围
                }
                // L362 前面的分支未命中，再判断 「_Mode < 9.5」
                else if (_Mode < 9.5)
                // L363 进入代码或声明的范围
                {
                    // L364 源码提示。9 能量炸弹：保留素材alpha，流动扫描与能量裂纹用本地UV生成，不会采到相邻图集。
                    // 9 能量炸弹：保留素材alpha，流动扫描与能量裂纹用本地UV生成，不会采到相邻图集。
                    // L365 声明并将 「scan」设为 「pow(saturate(1.0 - abs(frac(uv.y - _Time.y * 1.5) - 0.5) * 7.0), 2.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值；frac 取小数部分，折到一个循环或一格内）
                    float scan = pow(saturate(1.0 - abs(frac(uv.y - _Time.y * 1.5) - 0.5) * 7.0), 2.0);
                    // L366 声明并将 「crack」设为 「pow(saturate(1.0 - abs(Fbm(p * 5.0 + _Time.y) - 0.5) * 12.0), 3.0)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；abs 取绝对值；Fbm 叠加不同尺度的噪声得到更细的变化）
                    float crack = pow(saturate(1.0 - abs(Fbm(p * 5.0 + _Time.y) - 0.5) * 12.0), 3.0);
                    // L367 声明并将 「shell」设为 「lerp(float3(0.055, 0.08, 0.13), _Tint.rgb, scan * 0.65 + crack * 0.45)」（lerp 用第三项作权重，在前两个输入之间插值）
                    float3 shell = lerp(float3(0.055, 0.08, 0.13), _Tint.rgb, scan * 0.65 + crack * 0.45);
                    // L368 将 「fx」设为 「float4(shell + _Tint.rgb * crack * 0.5, source.a)」
                    fx = float4(shell + _Tint.rgb * crack * 0.5, source.a);
                // L369 收束当前代码或声明的范围
                }
                // L370 前面的分支未命中，再判断 「_Mode < 15.5」
                else if (_Mode < 15.5)
                // L371 进入代码或声明的范围
                {
                    // L372 源码提示。10至15为六章专属程序化场：无需散图Texture，所有图案在Sprite局部坐标生成。
                    // 10至15为六章专属程序化场：无需散图Texture，所有图案在Sprite局部坐标生成。
                    // L373 声明并将 「r」（到效果中心的距离）设为 「length(p), angle=atan2(p.y,p.x)」（length 取向量长度，即到局部零点的距离；atan2 按两轴位置求包含方向的角度）
                    float r=length(p), angle=atan2(p.y,p.x);
                    // L374 声明并将 「envelope」（效果随时间整体起落的权重）设为 「smoothstep(0,.08,t)*(1-smoothstep(.82,1,t))」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    float envelope=smoothstep(0,.08,t)*(1-smoothstep(.82,1,t));
                    // L375 声明并将 「edge」（边缘权重）设为 「1-smoothstep(.85,1,r)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                    float edge=1-smoothstep(.85,1,r);
                    // L376 声明并将 「energy」（亮部强度）设为 「0」
                    float energy=0;
                    // L377 编译提示 「[branch]」。只在满足条件时走此分支 「_Mode < 10.5」
                    [branch] if (_Mode < 10.5) // 星空：旋臂、星点、暗色视界与发亮吸积环。
                    // L378 进入代码或声明的范围
                    {
                        // L379 声明并将 「arms」设为 「pow(saturate(.5+.5*sin(angle*5+r*18-_Time.y*5)),5)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波）
                        float arms=pow(saturate(.5+.5*sin(angle*5+r*18-_Time.y*5)),5);
                        // L380 声明并将 「disk」设为 「exp(-abs(r-.45)*18)」（exp 算自然指数，负输入越小则衰减越强；abs 取绝对值）
                        float disk=exp(-abs(r-.45)*18);
                        // L381 声明并将 「stars」设为 「pow(Hash(floor(p*22)),35)*edge」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；Hash 用位置生成可重复的伪随机值；floor 向下取整，常用来得到格号）
                        float stars=pow(Hash(floor(p*22)),35)*edge;
                        // L382 将 「energy」（亮部强度）设为 「(arms*.65+disk+stars)*smoothstep(.18,.29,r)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                        energy=(arms*.65+disk+stars)*smoothstep(.18,.29,r);
                    // L383 收束当前代码或声明的范围
                    }
                    // L384 前面的分支未命中，再判断 「_Mode < 11.5」
                    else if (_Mode < 11.5) // 太阳：扭曲日冕、放射性火舌。
                    // L385 太阳分支组合核心径向衰减、随角度起伏的光舌与边缘环带，形成日冕。
                    { energy=pow(saturate(1-r),2)+pow(saturate(.5+.5*sin(angle*14+Fbm(p*5+_Time.y)*6)),3)*exp(-abs(r-.64)*8); }
                    // L386 前面的分支未命中，再判断 「_Mode < 12.5」
                    else if (_Mode < 12.5) // 水流：连续螺旋泡沫与外缘浪花。
                    // L387 水流分支把半径角度和时钟变成周期波，再叠外缘的一圈泡沫。
                    { energy=pow(saturate(.5+.5*sin(r*29-angle*3+_Time.y*7)),6)*edge+exp(-abs(r-.8)*35)*.7; }
                    // L388 前面的分支未命中，再判断 「_Mode < 13.5」
                    else if (_Mode < 13.5) // 沼泽：黏稠涡纹和冒泡裂隙，中心保持深色。
                    // L389 沼泽分支用连续噪声与半径衰减一起出涡纹，中心有较暗空隙。
                    { energy=(pow(Fbm(p*7+_Time.y*.5),3)*1.8+exp(-abs(r-.7)*18)) * smoothstep(.12,.4,r)*edge; }
                    // L390 前面的分支未命中，再判断 「_Mode < 14.5」
                    else if (_Mode < 14.5) // 冰晶：六向晶枝和破裂冰壳。
                    // L391 冰晶分支沿六个方向保留亮棱，再叠外圈和噪声裂纹。
                    { energy=pow(saturate(.5+.5*cos(angle*6)),18)*edge+exp(-abs(r-.7)*30)+pow(saturate(1-abs(Fbm(p*12)-.5)*20),3)*edge*.45; }
                    // L392 前面主题模式均不匹配时，从这儿画金色神殿的图案。
                    else // 圣域：同心法印、十字圣纹、角向刻度。
                    // L393 用两条环形距离、两轴垂线与高次角向波组合出神殿光纹。
                    { energy=exp(-abs(r-.75)*45)+exp(-abs(r-.5)*50)+pow(saturate(1-min(abs(p.x),abs(p.y))*14),3)*edge+pow(saturate(cos(angle*24)),16)*exp(-abs(r-.68)*35); }
                    // L394 声明并将 「dark」设为 「_Tint.rgb*.08」
                    float3 dark=_Tint.rgb*.08;
                    // L395 将 「fx」设为 「float4(lerp(dark,_Tint.rgb*1.8+energy*.3,saturate(energy)),saturate(energy*.8+edge*.22)*envelope)」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
                    fx=float4(lerp(dark,_Tint.rgb*1.8+energy*.3,saturate(energy)),saturate(energy*.8+edge*.22)*envelope);
                    // L396 源码提示。黑洞独立暗核：遮住棋盘才能读成陷落，而不是另一团紫色光晕。
                    // 黑洞独立暗核：遮住棋盘才能读成陷落，而不是另一团紫色光晕。
                    // L397 只在满足条件时走此分支 「_Mode < 10.5 && _Shape > 1.5」
                    if (_Mode < 10.5 && _Shape > 1.5)
                    // L398 进入代码或声明的范围
                    {
                        // L399 声明并将 「horizon」设为 「1-smoothstep(.28,.38,r)」（smoothstep 按两个边界把第三项平滑过渡为 0～1）
                        float horizon = 1-smoothstep(.28,.38,r);
                        // L400 将 「fx.rgb」设为 「lerp(fx.rgb, float3(.006,.002,.018), horizon)」（lerp 用第三项作权重，在前两个输入之间插值）
                        fx.rgb = lerp(fx.rgb, float3(.006,.002,.018), horizon);
                        // L401 将 「fx.a」设为 「max(fx.a, horizon * envelope)」（max 取较大的值）
                        fx.a = max(fx.a, horizon * envelope);
                    // L402 收束当前代码或声明的范围
                    }
                // L403 收束当前代码或声明的范围
                }
                // L404 此前的条件都未满足，转入补充分支
                else
                // L405 进入代码或声明的范围
                {
                    // L406 将 「fx」设为 「CommonPattern(p,t)」（CommonPattern 根据扩展技能编号画不同的程序纹样）
                    fx = CommonPattern(p,t);
                // L407 收束当前代码或声明的范围
                }
                // L408 先乘材质色 Alpha 和顶点 Alpha，保留每片透明度和 Sprite 颜色的作用。
                fx.a *= _Tint.a * input.color.a;
                // L409 源码提示。高亮芯与深轮廓在同一个Pass内合成。降低浅色棋盘透过量，避免“亮色相加后完全看不见”。
                // 高亮芯与深轮廓在同一个Pass内合成；降低浅色棋盘透过量，避免“亮色相加后完全看不见”。
                // L410 源码提示。不采屏幕、不做GrabPass/Bloom，也不新建材质。暗色焦痕只保留自身色彩。
                // 不采屏幕、不做GrabPass/Bloom，也不新建材质；暗色焦痕只保留自身色彩。
                // L411 用颜色三通道的最大量作亮度门控，后续重点调强较亮部分。
                float luminance = max(fx.r,max(fx.g,fx.b));
                // L412 对低亮区维持原倍数，对亮芯逐步应用强度，中间按光滑曲线衔接。
                fx.rgb *= lerp(1.0,_Intensity,smoothstep(.15,.65,luminance));
                // L413 源码提示。预乘：rgb 按 alpha 衰减。再按 _Additive 降低输出 alpha，让发光部分“加”在底图上而不是盖住它。
                // 预乘：rgb 按 alpha 衰减；再按 _Additive 降低输出 alpha，让发光部分“加”在底图上而不是盖住它。
                // L414 将输出 RGB 先乘目前的 Alpha，配合 Blend One OneMinusSrcAlpha 的预乘约定。
                fx.rgb *= fx.a;
                // L415 按加色控制降低用于混合的 Alpha，保留更多底色；RGB 已经在上一行预乘。
                fx.a *= 1.0 - min(_Additive,1.0-_Contrast*.7);
                // L416 交给当前颜色目标处理，随后混合决定这一个屏幕位置的新颜色。
                return fx;
            // L417 收束当前代码或声明的范围
            }
            // L418 结束当前着色程序，同时闭合这一行上剩余的 Pass 或 ShaderLab 范围
            ENDCG
        // L419 收束当前代码或声明的范围
        }
    // L420 收束当前代码或声明的范围
    }
    // L421 给不支持此方案的情况设替代项 「"Sprites/Default"」
    Fallback "Sprites/Default"
// L422 收束当前代码或声明的范围
}
```

</details>

### 🔍 BoardMagicCommon.cginc

[在项目中核对原文件与行号](https://github.com/Yokino337088/RevGame/blob/eee899b2203ec16c244b1108384346d24d496288/RevGame_Client/UnityProject/RevGame.Unity/Assets/GameShader/Board/BoardMagicCommon.cginc)

<details>
<summary>完整源码 · 57 行</summary>

```hlsl
// 棋盘公共采样与坐标：只复用底层函数，各章的魔法图案在独立Shader内定义。
// 世界坐标转棋格坐标，不把Sprite Atlas UV当作0~1；图集采样仍使用Unity传入的原UV。
#include "UnityCG.cginc"
struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
sampler2D _MainTex;
fixed4 _Color, _Tint, _Glow, _BossTint;
float _BossPulse;
float _Strength, _Speed, _CellSize, _Origin, _PreviewTime;
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xy; o.uv=v.uv; o.color=v.color*_Color; return o; }
float clockTime() { return (_PreviewTime >= 0 ? _PreviewTime : _Time.y)*_Speed; }
float hash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
// 平滑插值相邻随机值，得到没有固定条带方向的柔和云团；只供需要此形态的章节调用。
float softNoise(float2 p) {
 float2 cell=floor(p); float2 f=frac(p); f=f*f*(3-2*f);
 return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y);
}
float thin(float d,float w) { return 1-smoothstep(w,w+0.012,abs(d)); }
float rim(float2 p) { return thin(max(abs(p.x),abs(p.y))-.435,.006); }
float mote(float2 p,float2 center,float radius) { return 1-smoothstep(radius*.3,radius,length(p-center)); }
float2 tileLocal(float2 world) { return frac((world-_Origin)/_CellSize)-.5; }
float2 tileId(float2 world) { return floor((world-_Origin)/_CellSize); }
float innerMask(float2 p) { return 1-smoothstep(.36,.48,max(abs(p.x),abs(p.y))); }
// 固定整数幂使用乘法，输入与原pow保持同一范围；共享给格面常亮纹，减少通用幂运算。
float power4(float x) { float square=x*x; return square*square; }
float power8(float x) { float fourth=power4(x); return fourth*fourth; }
// Boss命中时使用深色格面衬底和粗亮菱纹；独立于章节底色，因此冰雪盘不会吞掉浅色法纹。
// 只改变颜色，保留源alpha；每格仍共用章节材质，无新增Pass、贴图采样或全屏处理。
float3 bossImpactColor(float3 baseColor,float2 world) {
 [branch] if (_BossPulse <= 0.001) { return baseColor; }
 float2 p=tileLocal(world);
 float diamond=abs(p.x)+abs(p.y);
 float seal=1-smoothstep(.025,.065,abs(diamond-.35));
 float charge=pow(saturate(.5+.5*sin(diamond*35-_Time.y*11)),5);
 float border=1-smoothstep(.012,.045,abs(max(abs(p.x),abs(p.y))-.43));
 float3 dark=_BossTint.rgb*.085;
 float3 rune=_BossTint.rgb*(1.15+charge*.55)+float3(.3,.3,.3)*seal;
 float3 effect=lerp(dark,rune,saturate(seal+border+charge*.35));
 return lerp(baseColor,effect,saturate(_BossPulse)*.93);
}
fixed4 finishTile(v2f i,float light) {
 fixed4 base=tex2D(_MainTex,i.uv)*i.color;
 // 保留原图alpha和格线；低饱和底色承载细节，亮纹有上限，不使用叠加混合烫白棋盘。
 base.rgb=base.rgb*_Tint.rgb + _Glow.rgb*saturate(light)*_Strength;
 // 专属技能时格面亮起法纹，与常驻章节底色叠加，不覆盖原图透明度。
 base.rgb=bossImpactColor(base.rgb,i.world);
 return base;
}
// 明暗起伏只作用于底色的小范围，棋子与格线始终保留足够对比度。
fixed4 finishTileShaded(v2f i,float light,float shade) {
 fixed4 base=tex2D(_MainTex,i.uv)*i.color;
 base.rgb*= _Tint.rgb*(1+clamp(shade,-.7,1)*.18);
 base.rgb+=_Glow.rgb*saturate(light)*_Strength;
 // 专属技能时格面亮起法纹，与常驻章节底色叠加，不覆盖原图透明度。
 base.rgb=bossImpactColor(base.rgb,i.world);
 return base;
}
```

</details>

<details>
<summary>带逐行注释的完整版</summary>

```hlsl
// L001 源码提示。棋盘公共采样与坐标：只复用底层函数，各章的魔法图案在独立Shader内定义。
// 棋盘公共采样与坐标：只复用底层函数，各章的魔法图案在独立Shader内定义。
// L002 源码提示。世界坐标转棋格坐标，不把Sprite Atlas UV当作0~1。图集采样仍使用Unity传入的原UV。
// 世界坐标转棋格坐标，不把Sprite Atlas UV当作0~1；图集采样仍使用Unity传入的原UV。
// L003 在编译前引入 「"UnityCG.cginc"」 的类型、宏和函数供后面的阶段使用
#include "UnityCG.cginc"
// L004 定义 「appdata」 的数据布局。声明 「vertex」 为 「float4」，「POSITION」 约定从网格取得物体空间顶点。声明 「color」 为 「float4」，「COLOR」 约定携带顶点或绘制者提供的颜色与透明度。声明 「uv」 为 「float2」，「TEXCOORD0」 约定携带第零组可插值的数据，通常是采样坐标
struct appdata { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
// L005 定义 「v2f」 的数据布局。声明 「vertex」 为 「float4」，「SV_POSITION」 约定交给光栅化或使用当前片元的系统位置。声明 「color」 为 「float4」，「COLOR」 约定携带顶点或绘制者提供的颜色与透明度。声明 「uv」 为 「float2」，「TEXCOORD0」 约定携带第零组可插值的数据，通常是采样坐标。声明 「world」 为 「float2」，「TEXCOORD1」 约定携带一组额外可传递的数据，由当前代码规定用途
struct v2f { float4 vertex:SV_POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; float2 world:TEXCOORD1; };
// L006 声明 「_MainTex」 为 「sampler2D」 类型的数据，后续按这些名字读取或写入
sampler2D _MainTex;
// L007 声明 「_Color, _Tint, _Glow, _BossTint」 为 「fixed4」 类型的数据，后续按这些名字读取或写入
fixed4 _Color, _Tint, _Glow, _BossTint;
// L008 声明 「_BossPulse」 为 「float」 类型的数据，后续按这些名字读取或写入
float _BossPulse;
// L009 声明 「_Strength, _Speed, _CellSize, _Origin, _PreviewTime」 为 「float」 类型的数据，后续按这些名字读取或写入
float _Strength, _Speed, _CellSize, _Origin, _PreviewTime;
// L010 定义 「vert」，用 「appdata v」 作输入，返回 「v2f」，处理顶点并传下插值数据。声明 「o」 为 「v2f」 类型的数据，后续按这些名字读取或写入。将 「o.vertex」设为 「UnityObjectToClipPos(v.vertex)」（UnityObjectToClipPos 把物体空间的位置乘相应变换，送到裁剪空间）。将 「o.world」设为 「mul(unity_ObjectToWorld,v.vertex).xy」（mul 按参数顺序进行矩阵与向量或矩阵之间的乘法）。将 「o.uv」设为 「v.uv」。将 「o.color」设为 「v.color*_Color」。把 「o」 作为当前函数结果交回
v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.world=mul(unity_ObjectToWorld,v.vertex).xy; o.uv=v.uv; o.color=v.color*_Color; return o; }
// L011 定义 「clockTime」，用 「」 作输入，返回 「float」，按是否提供预览时钟选择表现时间。把 「(_PreviewTime >= 0 ? _PreviewTime : _Time.y)*_Speed」 作为当前函数结果交回
float clockTime() { return (_PreviewTime >= 0 ? _PreviewTime : _Time.y)*_Speed; }
// L012 定义 「hash21」，用 「float2 p」 作输入，返回 「float」，将二维格号映成稳定的伪随机标量。把 「frac(sin(dot(p,float2(127.1,311.7)))*43758.5453)」（frac 取小数部分，折到一个循环或一格内；sin 算正弦周期波；dot 计算点积，用来量投影、朝向或带权通道和） 作为当前函数结果交回
float hash21(float2 p) { return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453); }
// L013 源码提示。平滑插值相邻随机值，得到没有固定条带方向的柔和云团。只供需要此形态的章节调用。
// 平滑插值相邻随机值，得到没有固定条带方向的柔和云团；只供需要此形态的章节调用。
// L014 定义 「softNoise」，用 「float2 p」 作输入，返回 「float」，用连续过渡将邻近的散列值混起来
float softNoise(float2 p) {
 // L015 声明并将 「cell」（当前棋格或噪声格中的数据）设为 「floor(p)」（floor 向下取整，常用来得到格号）。声明并将 「f」设为 「frac(p)」（frac 取小数部分，折到一个循环或一格内）。将 「f」设为 「f*f*(3-2*f)」
 float2 cell=floor(p); float2 f=frac(p); f=f*f*(3-2*f);
 // L016 把 「lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y)」（lerp 用第三项作权重，在前两个输入之间插值；hash21 将二维格号映成稳定的伪随机标量） 作为当前函数结果交回
 return lerp(lerp(hash21(cell),hash21(cell+float2(1,0)),f.x),lerp(hash21(cell+float2(0,1)),hash21(cell+1),f.x),f.y);
// L017 收束当前代码或声明的范围
}
// L018 定义 「thin」，用 「float d,float w」 作输入，返回 「float」，在指定距离附近做一条窄的渐变亮线。把 「1-smoothstep(w,w+0.012,abs(d))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值） 作为当前函数结果交回
float thin(float d,float w) { return 1-smoothstep(w,w+0.012,abs(d)); }
// L019 定义 「rim」，用 「float2 p」 作输入，返回 「float」，用到边框的距离画格子轮廓。把 「thin(max(abs(p.x),abs(p.y))-.435,.006)」（thin 在指定距离附近做一条窄的渐变亮线；max 取较大的值；abs 取绝对值） 作为当前函数结果交回
float rim(float2 p) { return thin(max(abs(p.x),abs(p.y))-.435,.006); }
// L020 定义 「mote」，用 「float2 p,float2 center,float radius」 作输入，返回 「float」，用到小圆中心的距离计算软边小光点。把 「1-smoothstep(radius*.3,radius,length(p-center))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；length 取向量长度，即到局部零点的距离） 作为当前函数结果交回
float mote(float2 p,float2 center,float radius) { return 1-smoothstep(radius*.3,radius,length(p-center)); }
// L021 世界位置相对棋盘原点除以格宽，取小数后减 0.5。格心由 0.5 变为 0。
float2 tileLocal(float2 world) { return frac((world-_Origin)/_CellSize)-.5; }
// L022 同一格单位坐标向下取整，就得到纹样要用的当前格行列号。
float2 tileId(float2 world) { return floor((world-_Origin)/_CellSize); }
// L023 定义 「innerMask」，用 「float2 p」 作输入，返回 「float」，按到方格边缘的距离分配内侧遮罩。把 「1-smoothstep(.36,.48,max(abs(p.x),abs(p.y)))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；max 取较大的值；abs 取绝对值） 作为当前函数结果交回
float innerMask(float2 p) { return 1-smoothstep(.36,.48,max(abs(p.x),abs(p.y))); }
// L024 源码提示。固定整数幂使用乘法，输入与原pow保持同一范围。共享给格面常亮纹，减少通用幂运算。
// 固定整数幂使用乘法，输入与原pow保持同一范围；共享给格面常亮纹，减少通用幂运算。
// L025 定义 「power4」，用 「float x」 作输入，返回 「float」，封装接下来的计算以供其它阶段或函数重复调用。声明并将 「square」设为 「x*x」。把 「square*square」 作为当前函数结果交回
float power4(float x) { float square=x*x; return square*square; }
// L026 定义 「power8」，用 「float x」 作输入，返回 「float」，封装接下来的计算以供其它阶段或函数重复调用。声明并将 「fourth」设为 「power4(x)」。把 「fourth*fourth」 作为当前函数结果交回
float power8(float x) { float fourth=power4(x); return fourth*fourth; }
// L027 源码提示。Boss命中时使用深色格面衬底和粗亮菱纹。独立于章节底色，因此冰雪盘不会吞掉浅色法纹。
// Boss命中时使用深色格面衬底和粗亮菱纹；独立于章节底色，因此冰雪盘不会吞掉浅色法纹。
// L028 源码提示。只改变颜色，保留源alpha。每格仍共用章节材质，无新增Pass、贴图采样或全屏处理。
// 只改变颜色，保留源alpha；每格仍共用章节材质，无新增Pass、贴图采样或全屏处理。
// L029 定义 「bossImpactColor」，用 「float3 baseColor,float2 world」 作输入，返回 「float3」，按格面 Boss 脉冲混合原底色与命中纹样
float3 bossImpactColor(float3 baseColor,float2 world) {
 // L030 普通格的 Boss 脉冲很小，直接返回原底色，不进入后面命中纹样计算。
 [branch] if (_BossPulse <= 0.001) { return baseColor; }
 // L031 声明并将 「p」（当前片元的位置向量）设为 「tileLocal(world)」（tileLocal 把世界位置除以格宽并提取居中的格内比例）
 float2 p=tileLocal(world);
 // L032 横纵距格心的绝对值相加，等距线像菱形。
 float diamond=abs(p.x)+abs(p.y);
 // L033 围绕大小约 .35 的菱形做窄带，从而得到发光法纹的轮廓。
 float seal=1-smoothstep(.025,.065,abs(diamond-.35));
 // L034 声明并将 「charge」设为 「pow(saturate(.5+.5*sin(diamond*35-_Time.y*11)),5)」（pow 乘方调整分布，底数在 0～1 时较大指数会收窄亮区；saturate 限制到 0～1；sin 算正弦周期波）
 float charge=pow(saturate(.5+.5*sin(diamond*35-_Time.y*11)),5);
 // L035 声明并将 「border」设为 「1-smoothstep(.012,.045,abs(max(abs(p.x),abs(p.y))-.43))」（smoothstep 按两个边界把第三项平滑过渡为 0～1；abs 取绝对值；max 取较大的值）
 float border=1-smoothstep(.012,.045,abs(max(abs(p.x),abs(p.y))-.43));
 // L036 声明并将 「dark」设为 「_BossTint.rgb*.085」
 float3 dark=_BossTint.rgb*.085;
 // L037 声明并将 「rune」设为 「_BossTint.rgb*(1.15+charge*.55)+float3(.3,.3,.3)*seal」
 float3 rune=_BossTint.rgb*(1.15+charge*.55)+float3(.3,.3,.3)*seal;
 // L038 声明并将 「effect」设为 「lerp(dark,rune,saturate(seal+border+charge*.35))」（lerp 用第三项作权重，在前两个输入之间插值；saturate 限制到 0～1）
 float3 effect=lerp(dark,rune,saturate(seal+border+charge*.35));
 // L039 用本格覆盖来的 _BossPulse 将原底色向命中效果混合，不改原图 Alpha。
 return lerp(baseColor,effect,saturate(_BossPulse)*.93);
// L040 收束当前代码或声明的范围
}
// L041 定义 「finishTile」，用 「v2f i,float light」 作输入，返回 「fixed4」，封装接下来的计算以供其它阶段或函数重复调用
fixed4 finishTile(v2f i,float light) {
 // L042 声明并将 「base」设为 「tex2D(_MainTex,i.uv)*i.color」（tex2D 在指定坐标读二维贴图，过滤与寻址由实际绑定的采样器决定）
 fixed4 base=tex2D(_MainTex,i.uv)*i.color;
 // L043 源码提示。保留原图alpha和格线。低饱和底色承载细节，亮纹有上限，不使用叠加混合烫白棋盘。
 // 保留原图alpha和格线；低饱和底色承载细节，亮纹有上限，不使用叠加混合烫白棋盘。
 // L044 将 「base.rgb」设为 「base.rgb*_Tint.rgb + _Glow.rgb*saturate(light)*_Strength」（saturate 限制到 0～1）
 base.rgb=base.rgb*_Tint.rgb + _Glow.rgb*saturate(light)*_Strength;
 // L045 源码提示。专属技能时格面亮起法纹，与常驻章节底色叠加，不覆盖原图透明度。
 // 专属技能时格面亮起法纹，与常驻章节底色叠加，不覆盖原图透明度。
 // L046 把算过常驻纹路的 RGB 送进 Boss 命中分支，保留 texture 和 Sprite 输入合成出的 Alpha。
 base.rgb=bossImpactColor(base.rgb,i.world);
 // L047 把 「base」 作为当前函数结果交回
 return base;
// L048 收束当前代码或声明的范围
}
// L049 源码提示。明暗起伏只作用于底色的小范围，棋子与格线始终保留足够对比度。
// 明暗起伏只作用于底色的小范围，棋子与格线始终保留足够对比度。
// L050 定义 「finishTileShaded」，用 「v2f i,float light,float shade」 作输入，返回 「fixed4」，封装接下来的计算以供其它阶段或函数重复调用
fixed4 finishTileShaded(v2f i,float light,float shade) {
 // L051 声明并将 「base」设为 「tex2D(_MainTex,i.uv)*i.color」（tex2D 在指定坐标读二维贴图，过滤与寻址由实际绑定的采样器决定）
 fixed4 base=tex2D(_MainTex,i.uv)*i.color;
 // L052 将 「base.rgb」将现有值逐分量乘 「_Tint.rgb*(1+clamp(shade,-.7,1)*.18)」（clamp 用给出的上下限限制数值或向量的每个分量）
 base.rgb*= _Tint.rgb*(1+clamp(shade,-.7,1)*.18);
 // L053 将 「base.rgb」在现有值上加 「_Glow.rgb*saturate(light)*_Strength」（saturate 限制到 0～1）
 base.rgb+=_Glow.rgb*saturate(light)*_Strength;
 // L054 源码提示。专属技能时格面亮起法纹，与常驻章节底色叠加，不覆盖原图透明度。
 // 专属技能时格面亮起法纹，与常驻章节底色叠加，不覆盖原图透明度。
 // L055 将 「base.rgb」设为 「bossImpactColor(base.rgb,i.world)」（bossImpactColor 按格面 Boss 脉冲混合原底色与命中纹样）
 base.rgb=bossImpactColor(base.rgb,i.world);
 // L056 把 「base」 作为当前函数结果交回
 return base;
// L057 收束当前代码或声明的范围
}
```

</details>

---

[栏目目录](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF) · [上一篇 · 把大厅水波调柔一点](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%8A%8A%E5%A4%A7%E5%8E%85%E6%B0%B4%E6%B3%A2%E8%B0%83%E6%9F%94%E4%B8%80%E7%82%B9) · [下一篇 · 棋子溶解回池实战](https://github.com/Yokino337088/RevGame/wiki/%E6%8A%80%E6%9C%AF%E7%BE%8E%E6%9C%AF%E5%AE%9E%E6%88%98-%E6%A3%8B%E5%AD%90%E6%BA%B6%E8%A7%A3%E5%90%8E%E6%80%8E%E6%A0%B7%E5%B9%B2%E5%87%80%E5%9C%B0%E5%9B%9E%E6%B1%A0)
