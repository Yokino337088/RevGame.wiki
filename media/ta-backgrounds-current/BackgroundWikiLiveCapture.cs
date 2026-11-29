using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RevGame.Core;
using RevGame.Endless;
using RevGame.Flow;
using RevGame.Services;
using RevGame.UI;
using RevGame.View;
using Revolution;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RevGame.Editor
{
    /// <summary>沿正式游玩入口采集当前背景。照片使用刚完成绘制的 Game View 与同机位的真实 Renderer。</summary>
    public static class BackgroundWikiLiveCapture
    {
        /// <summary>沿用项目背景 GPU 验收用的临时层，在同步取景结束前还原原层。</summary>
        private const int CaptureLayer = 31;
        /// <summary>两张背景样本相隔的实际墙钟秒数，效果继续使用正在玩的时间。</summary>
        private const double Interval = 2.5;
        /// <summary>截图单边的上限。控制 GPU 读回开销，Gameplay 原始帧按当前 Game View 取证。</summary>
        private const int ArtMaxSize = 1440;
        /// <summary>取证过程中停止请求只在等待边界生效，统一通过 finally 还原。</summary>
        private static bool _cancel;
        /// <summary>当前任务终态与输出目录，经动作桥只读回传。</summary>
        private static Dictionary<string, object> _state = new Dictionary<string, object> { ["status"] = "idle" };
        /// <summary>每个主题都记录实际挂载的材质属性，便于定位源码默认值与现用参数差异。</summary>
        private static readonly string[] FloatNames =
        {
            "_Strength", "_Speed", "_WaterAmount", "_WaterSpeed", "_WaterLight", "_WindAmount", "_Mode",
            "_UseArt", "_UseArtTexture", "_WaveHeight", "_FlowDistance", "_RippleStrength", "_Distortion",
            "_SpecularStrength", "_SpecularPower", "_ReflectionStrength", "_ReflectionStretch", "_Caustics",
            "_BoardProtection", "_NoiseFieldEnabled", "_UseNoiseField", "_IceFieldReady", "_UseIceField",
            "_GodRays", "_RuneStrength", "_HaloStrength", "_DustStrength", "_Theme"
        };

        /// <summary>本轮环境和证据。报告只在游玩状态中写入，不保存场景或材质。</summary>
        [Serializable]
        private sealed class Report
        {
            /// <summary>当前 Unity 版本。</summary>
            public string unity;
            /// <summary>渲染 API 与颜色空间。</summary>
            public string graphics;
            /// <summary>活动质量档名称。</summary>
            public string quality;
            /// <summary>运行时是否使用真资源包。</summary>
            public bool editorAB;
            /// <summary>已取景的各场景，按实际进入顺序记录。</summary>
            public List<Entry> entries = new List<Entry>();
        }

        /// <summary>同一组图片的场景、材质、纹理、参数和取样时间。</summary>
        [Serializable]
        private sealed class Entry
        {
            /// <summary>对应四类截图的文件前缀。</summary>
            public string key;
            /// <summary>真正提供该背景的场景。</summary>
            public string scene;
            /// <summary>活动背景 Renderer 名称与类型。</summary>
            public string renderer;
            /// <summary>实际绑定的材质和 Shader 名称。</summary>
            public string material;
            public string shader;
            /// <summary>当前绘制使用的基础图纹理及其 Sprite 名称。</summary>
            public string texture;
            public string sprite;
            /// <summary>原图取样范围，单位 UV。</summary>
            public Vector4 artRect;
            /// <summary>该时刻已加载且相关的 AB 名称。</summary>
            public string packs;
            /// <summary>材质默认浮点值；Renderer 的时钟和棋盘区域在下面单独记录。</summary>
            public string settings;
            /// <summary>实际 Game View 与隔离背景使用的像素尺寸。</summary>
            public int width;
            public int height;
            /// <summary>A、B 的 Unity 时间和有效效果时间，单位秒。-1 表示该时钟字段未提交正值。</summary>
            public double timeA;
            public double timeB;
            public float effectA;
            public float effectB;
            public float previewA;
            public float previewB;
            /// <summary>两张背景实拍之间的墙钟秒数。</summary>
            public double wallGap;
            /// <summary>来自实际 Renderer 的棋盘矩形。</summary>
            public Vector4 boardRect;
            /// <summary>背景进入战斗或波次时所处的正式状态。</summary>
            public string phase;
        }

        /// <summary>帧末协程与取证流程之间的单次接力。只有文件已写完才发布 Done。</summary>
        private sealed class FrameRead
        {
            /// <summary>该帧截图是否写完，异常也会设置完成。</summary>
            public bool Done;
            /// <summary>需要让主流程退出并收尾的截图错误。</summary>
            public Exception Error;
            /// <summary>实际帧的 Unity 时间、墙钟和 Renderer 时钟。</summary>
            public double Time;
            public double Wall;
            public float Effect;
            public float Preview;
            /// <summary>真实画面的截图尺寸。</summary>
            public int Width;
            public int Height;
        }

        /// <summary>开始八个背景的正式游玩取证。</summary>
        public static object Begin()
        {
            return Launch(false);
        }

        /// <summary>只跑第三章，供当前 PC AB 与资产直读做实机路线交叉核对。</summary>
        public static object Lake()
        {
            return Launch(true);
        }

        /// <summary>读取受理与终态，返回 passed 才代表取证完成。</summary>
        public static object State()
        {
            return _state;
        }

        /// <summary>请求停止，并由同一流程恢复大厅。</summary>
        public static object Cancel()
        {
            _cancel = true;
            return State();
        }

        /// <summary>只在本轮的隔离大厅接单，避免操作原本的玩家对局。</summary>
        private static object Launch(bool lakeOnly)
        {
            if (!Application.isPlaying || !RevServices.GetRequired<StoryProgress>().IsIsolated ||
                RevServices.GetRequired<GameFlow>().Screen != GameScreen.Home || _state["status"].Equals("running"))
            {
                throw new InvalidOperationException("需要空闲的隔离大厅。");
            }
            _cancel = false;
            _state = new Dictionary<string, object> { ["status"] = "running" };
            Run(lakeOnly);
            return State();
        }

        /// <summary>逐个走真实场景。只预开放选关入口，背景资源、相机、材质和时间轴均由游戏正常装配。</summary>
        private static async void Run(bool lakeOnly)
        {
            GameFlow flow = RevServices.GetRequired<GameFlow>();
            float oldScale = Time.timeScale;
            string status = "failed";
            try
            {
                Time.timeScale = 1f;
                var report = new Report
                {
                    unity = Application.unityVersion,
                    graphics = SystemInfo.graphicsDeviceType + " / " + QualitySettings.activeColorSpace,
                    quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
                    editorAB = RevResBootstrap.UseABInEditor
                };
                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../..",
                    ".codex/work/background-wiki-live", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") +
                    (report.editorAB ? "-ab" : "-direct")));
                Directory.CreateDirectory(folder);
                _state["folder"] = folder;
                _state["editorAB"] = report.editorAB;
                await Wait(() => flow.Screen == GameScreen.Home && !flow.IsGameplayBlocked && !flow.IsTransitioning &&
                    RevUI.IsOpen<HomePanel>(), "首页实际交付");

                if (!lakeOnly)
                {
                    await Wait(() => Object.FindObjectsOfType<LobbySceneView>().Any(item => item.Ready), "大厅原画和材质就绪");
                    LobbySceneView lobby = Object.FindObjectsOfType<LobbySceneView>().Single(item => item.Ready);
                    var view = new SerializedObject(lobby);
                    await Record(report, folder, "lobby", lobby,
                        (MeshRenderer)view.FindProperty("cottageRenderer").objectReferenceValue,
                        (Camera)view.FindProperty("lobbyCamera").objectReferenceValue, "Home");
                }

                var battle = (BattleService)RevServices.GetRequired<IBattleService>();
                Require(battle.UnlockAllChaptersForDevelopment() == Consts.ChapterCount, "仅在本轮内存开放选关");
                // 把用户点名的湖面排在第一章采样之前，优先确认这张画面。
                foreach (int chapter in lakeOnly ? new[] { 3 } : new[] { 3, 1, 2, 4, 5, 6 })
                {
                    await Enter(flow, chapter);
                    GamePresentation presentation = InBattlePresentation();
                    await Wait(() => presentation != null && presentation.IsChapterBackgroundReady &&
                        presentation.BackgroundChapter == chapter && battle.Chapter == chapter &&
                        RevUI.IsOpen<PreparePanel>() && RevUI.IsOpen<BattleHudPanel>() && !flow.IsGameplayBlocked,
                        "章节准备界面与背景全部就绪 " + chapter);
                    var camera = (Camera)new SerializedObject(presentation).FindProperty("boardCamera").objectReferenceValue;
                    await Record(report, folder, "chapter" + chapter, presentation, presentation.BackgroundRenderer,
                        camera, "远征 " + chapter + " / 第 " + battle.Round + " 回合 / " + battle.Phase);
                    await GameSceneTransitionChecks.ReturnHomeAsync(flow);
                    await Wait(() => flow.Screen == GameScreen.Home && !flow.IsGameplayBlocked &&
                        RevUI.IsOpen<HomePanel>(), "退出本章后实际回到首页");
                }

                if (!lakeOnly)
                {
                    Require(flow.EnterEndless(0, 0, 31415, isolated: true), "正式进入隔离无尽");
                    await Wait(() => flow.Screen == GameScreen.Endless && !flow.IsTransitioning &&
                        RevUI.IsOpen<EndlessHudPanel>(), "无尽场景与 HUD 已实际交付");
                    var arena = Object.FindObjectOfType<EndlessArena>();
                    var camera = Object.FindObjectsOfType<Camera>().Single(item =>
                        item.gameObject.scene.name == GameFlow.EndlessSceneName && item.isActiveAndEnabled);
                    var service = RevServices.GetRequired<EndlessService>();
                    Require(arena != null && service.StartWave(), "以正式开战入口推进无尽局");
                    await Wait(() => service.Run != null && service.Run.seconds > .25f, "无尽战斗时钟实际前进");
                    var renderer = (MeshRenderer)new SerializedObject(arena).FindProperty("backgroundRenderer").objectReferenceValue;
                    await Record(report, folder, "endless", arena, renderer, camera, "无尽首轮实际迎战");
                }

                File.WriteAllText(Path.Combine(folder, "run.json"), JsonUtility.ToJson(report, true));
                _state["count"] = report.entries.Count;
                status = "passed";
            }
            catch (Exception error)
            {
                _state["error"] = error.ToString();
                status = _cancel ? "cancelled" : "failed";
            }
            finally
            {
                Time.timeScale = oldScale;
                try
                {
                    if (Application.isPlaying)
                    {
                        await GameSceneTransitionChecks.ReturnHomeAsync(flow);
                        Require(flow.Screen == GameScreen.Home && !flow.IsTransitioning, "正式返回大厅");
                        _state["cleaned"] = true;
                    }
                }
                catch (Exception error)
                {
                    _state["cleanupError"] = error.ToString();
                    status = "failed";
                }
                _state["status"] = status;
            }
        }

        /// <summary>与正式选关按钮共用的门面。等剧情可操作之后再走右上角跳过。</summary>
        private static async RevTask Enter(GameFlow flow, int chapter)
        {
            Require(flow.OpenLevels(), "打开选关 " + flow.LastError);
            await Wait(() => flow.Screen == GameScreen.LevelSelect && !flow.IsGameplayBlocked, "选关交付");
            Require(flow.EnterBattle(chapter), "正式入章 " + chapter + " " + flow.LastError);
            await GameSceneTransitionChecks.WaitForFlowAsync(flow);
            await Wait(() => !flow.IsStoryPlaying || flow.IsStoryReady, "等待开场对白就绪");
            if (flow.IsStoryReady)
            {
                Require(flow.SkipStory(), "用正式入口结束开场对白");
            }
        }

        /// <summary>大厅也有 GamePresentation；只从战斗场景选有背景接线的那一个。</summary>
        private static GamePresentation InBattlePresentation()
        {
            return Object.FindObjectsOfType<GamePresentation>().SingleOrDefault(item => item.BackgroundRenderer != null &&
                item.gameObject.scene.name == "GameScene");
        }

        /// <summary>本组使用同一个当前背景 Renderer 和正式相机。记录运行绑定，再给 A/B 和 Game 截图编号。</summary>
        private static async RevTask Record(Report report, string folder, string key, MonoBehaviour host,
            Renderer renderer, Camera source, string phase)
        {
            Require(host != null && renderer != null && source != null && source.isActiveAndEnabled &&
                renderer.enabled && renderer.sharedMaterial != null, "找到当前真正绘制的背景和相机 " + key);
            Material material = renderer.sharedMaterial;
            Require(material.shader != null && material.shader.isSupported, "Shader 已支持当前运行图形 API " + key);
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            Sprite sprite = (renderer as SpriteRenderer)?.sprite;
            Texture art = MaterialTexture(material, block, "_ChapterTex");
            var rect = new Vector4(0, 0, 1, 1);
            if (art == null && sprite != null)
            {
                art = sprite.texture;
                Vector4 outer = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                rect = new Vector4(outer.x, outer.y, outer.z - outer.x, outer.w - outer.y);
            }
            Require(art != null && rect.z > 0 && rect.w > 0, "当前实际背景有原图可读 " + key);
            string stem = Path.Combine(folder, key);
            SaveTexture(art, rect, stem + "-art.png");
            if (key == "lobby")
            {
                foreach (string mask in new[] { "_RegionMask", "_NatureMask" })
                {
                    Texture tex = MaterialTexture(material, block, mask);
                    Require(tex != null, "大厅实际绑定 " + mask);
                    SaveTexture(tex, new Vector4(0, 0, 1, 1), stem + mask + ".png");
                }
            }

            string packs = string.Join(",", AssetBundle.GetAllLoadedAssetBundles().Select(pack => pack.name)
                .Where(name => name.StartsWith("background_chapter", StringComparison.Ordinal) || name == "lobby_cottage" ||
                    name.Contains("endless")).OrderBy(name => name));
            string settings = string.Join(", ", FloatNames.Where(material.HasProperty)
                .Select(name => name + "=" + material.GetFloat(name).ToString("0.######", CultureInfo.InvariantCulture)));
            var entry = new Entry
            {
                key = key, scene = source.gameObject.scene.name, renderer = renderer.name + " / " + renderer.GetType().Name,
                material = material.name, shader = material.shader.name, texture = art.name, sprite = sprite == null ? "" : sprite.name,
                artRect = rect, packs = packs, settings = settings, boardRect = block.GetVector("_BoardRect"), phase = phase
            };

            FrameRead a = await Frame(host, renderer, source, stem + "-bg-a.png", null);
            await Wait(() => Time.realtimeSinceStartupAsDouble >= a.Wall + Interval, "正常播放到背景 B " + key);
            Require(renderer.sharedMaterial == material, "两个时刻使用同一真实材质");
            FrameRead b = await Frame(host, renderer, source, stem + "-bg-b.png", stem + "-game.png");
            Require(a.Width == b.Width && a.Height == b.Height, "取景期间保持同一 Game View 尺寸");
            entry.width = b.Width;
            entry.height = b.Height;
            entry.timeA = a.Time;
            entry.timeB = b.Time;
            entry.effectA = a.Effect;
            entry.effectB = b.Effect;
            entry.previewA = a.Preview;
            entry.previewB = b.Preview;
            entry.wallGap = b.Wall - a.Wall;
            report.entries.Add(entry);
            File.WriteAllText(Path.Combine(folder, "run.json"), JsonUtility.ToJson(report, true));
            _state["completed"] = report.entries.Count;
            _state["last"] = key + " / " + material.shader.name;
        }

        /// <summary>按当前参数块、再按材质原值查纹理。滤掉未绑定时的内置白图。</summary>
        private static Texture MaterialTexture(Material material, MaterialPropertyBlock block, string name)
        {
            if (!material.HasProperty(name))
            {
                return null;
            }
            Texture tex = block.GetTexture(name) ?? material.GetTexture(name);
            return tex == Texture2D.whiteTexture || tex?.width <= 4 ? null : tex;
        }

        /// <summary>导出同一真实输入纹理。图集只取该 Sprite 外框，独立纹理按原比例导出。</summary>
        private static void SaveTexture(Texture source, Vector4 rect, string path)
        {
            float width = source.width * rect.z;
            float height = source.height * rect.w;
            float scale = Mathf.Min(1f, ArtMaxSize / Mathf.Max(width, height));
            var target = RenderTexture.GetTemporary(Mathf.Max(1, Mathf.RoundToInt(width * scale)),
                Mathf.Max(1, Mathf.RoundToInt(height * scale)), 0, RenderTextureFormat.ARGB32);
            RenderTexture old = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target, new Vector2(rect.z, rect.w), new Vector2(rect.x, rect.y));
                Write(target, path);
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        /// <summary>让正式 Game View 先画完；接力超时时停掉本次协程，避免拖到退场后再截屏。</summary>
        private static async RevTask<FrameRead> Frame(MonoBehaviour host, Renderer renderer, Camera source, string background, string game)
        {
            var snapshot = new FrameRead();
            Coroutine coroutine = host.StartCoroutine(Grab(snapshot, renderer, source, background, game));
            try
            {
                await Wait(() => snapshot.Done, "当前真实 Game View 帧末读回");
            }
            finally
            {
                if (!snapshot.Done && host != null)
                {
                    host.StopCoroutine(coroutine);
                }
            }
            if (snapshot.Error != null)
            {
                throw snapshot.Error;
            }
            return snapshot;
        }

        /// <summary>先读取原游戏全帧，再用相同相机参数单独渲染正在使用的那一张背景。</summary>
        private static IEnumerator Grab(FrameRead result, Renderer renderer, Camera source, string background, string game)
        {
            yield return new WaitForEndOfFrame();
            Texture2D fullFrame = null;
            try
            {
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                result.Time = Time.timeAsDouble;
                result.Wall = Time.realtimeSinceStartupAsDouble;
                result.Effect = FloatValue(renderer.sharedMaterial, block, "_EffectTime");
                result.Preview = FloatValue(renderer.sharedMaterial, block, "_PreviewTime");
                Require(result.Preview < 0, "使用游戏的活动时钟");
                fullFrame = ScreenCapture.CaptureScreenshotAsTexture();
                Require(fullFrame != null && fullFrame.width > 64 && fullFrame.height > 64, "实际 Game View 可读");
                result.Width = fullFrame.width;
                result.Height = fullFrame.height;
                if (game != null)
                {
                    File.WriteAllBytes(game, fullFrame.EncodeToPNG());
                }
                CaptureSingle(renderer, source, fullFrame.width, fullFrame.height, background);
            }
            catch (Exception error)
            {
                result.Error = error;
            }
            finally
            {
                if (fullFrame != null)
                {
                    Object.Destroy(fullFrame);
                }
                result.Done = true;
            }
        }

        /// <summary>先读 Renderer 实例覆盖，否则读材质默认值。无此属性时以 -1 表示。</summary>
        private static float FloatValue(Material material, MaterialPropertyBlock block, string name)
        {
            int id = Shader.PropertyToID(name);
            if (!material.HasProperty(id))
            {
                return -1f;
            }
            return block.HasFloat(id) ? block.GetFloat(id) : material.GetFloat(id);
        }

        /// <summary>复制实际游戏机位，临时只画背景层。绘制在同步方法内完成，原层和渲染目标一定还回。</summary>
        private static void CaptureSingle(Renderer renderer, Camera source, int width, int height, string path)
        {
            Require(!Object.FindObjectsOfType<Renderer>().Any(item => item != renderer &&
                item.enabled && item.gameObject.layer == CaptureLayer), "临时取景层空闲");
            GameObject node = null;
            RenderTexture target = null;
            RenderTexture previous = RenderTexture.active;
            int originalLayer = renderer.gameObject.layer;
            try
            {
                node = new GameObject("[BackgroundWikiCamera]", typeof(Camera));
                var camera = node.GetComponent<Camera>();
                camera.CopyFrom(source);
                camera.enabled = false;
                camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
                camera.cullingMask = 1 << CaptureLayer;
                camera.rect = new Rect(0, 0, 1, 1);
                camera.projectionMatrix = source.projectionMatrix;
                target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                renderer.gameObject.layer = CaptureLayer;
                camera.Render();
                Write(target, path);
            }
            finally
            {
                renderer.gameObject.layer = originalLayer;
                RenderTexture.active = previous;
                if (node != null)
                {
                    node.GetComponent<Camera>().targetTexture = null;
                    Object.Destroy(node);
                }
                if (target != null)
                {
                    RenderTexture.ReleaseTemporary(target);
                }
            }
        }

        /// <summary>把当前真实 GPU 像素落 PNG。调用者负责还原上一张活动纹理。</summary>
        private static void Write(RenderTexture target, string path)
        {
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                File.WriteAllBytes(path, pixels.EncodeToPNG());
            }
            finally
            {
                Object.Destroy(pixels);
            }
        }

        /// <summary>等具体业务和绘制状态；超时或取消统一由主流程处理。</summary>
        private static async RevTask Wait(Func<bool> predicate, string stage)
        {
            double end = Time.realtimeSinceStartupAsDouble + 30;
            while (!predicate())
            {
                Require(!_cancel && Application.isPlaying && Time.realtimeSinceStartupAsDouble < end, "超时或停止：" + stage);
                await RevTask.Yield();
            }
        }

        /// <summary>保留未满足的明确证据，不把部分图片当作验收通过。</summary>
        private static void Require(bool value, string message)
        {
            if (!value)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
