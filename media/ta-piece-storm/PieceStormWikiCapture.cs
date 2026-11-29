using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RevGame.Core;
using RevGame.Data;
using RevGame.Flow;
using RevGame.Pieces;
using RevGame.Services;
using RevGame.View;
using Revolution;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RevGame.Editor
{
    /// <summary>为 Wiki 在隔离第一章实拍真实落牌升星，用棋盘相机近景记录升星前、雷暴与收尾。</summary>
    public static class PieceStormWikiCapture
    {
        /// <summary>近景纹理的边长，像素。原始画面直接写到同样大小的 PNG。</summary>
        private const int FrameSize = 540;
        /// <summary>采样跨过的最小墙钟秒数，游戏进度仍由原 DOTween 推进。</summary>
        private const double FrameInterval = 0.055;
        /// <summary>Renderer 上逐实例使用的升级进度名。</summary>
        private static readonly int StormId = Shader.PropertyToID("_Storm");
        /// <summary>返回给 RevMCP 的当前取证状态。终态在隔离场景清理后才发布。</summary>
        private static Dictionary<string, object> _result = new Dictionary<string, object> { ["status"] = "idle" };
        /// <summary>停拍请求只影响此轮等待，最终统一归还相机和场景。</summary>
        private static bool _cancel;

        /// <summary>记录一张 Unity GPU 读回画面及其同帧业务快照，待全部取完再编码。</summary>
        private sealed class Frame
        {
            /// <summary>PNG 文件名，遍历保存时按这个顺序输出。</summary>
            public readonly string Name;
            /// <summary>导出表里与这张图配对的一行，数字采用固定小数点。</summary>
            public readonly string Trace;
            /// <summary>来自 CPU 可读纹理的 RGB24 字节，引用只属于当前取证。</summary>
            public readonly byte[] Pixels;

            /// <summary>把同一帧的文件名、读数和像素固定在一起。</summary>
            public Frame(string name, string trace, byte[] pixels)
            {
                Name = name;
                Trace = trace;
                Pixels = pixels;
            }
        }

        /// <summary>要求当前是 Play 中的隔离首页。返回 running 代表接单，实际结果请读 State。</summary>
        public static object Begin()
        {
            if (!Application.isPlaying || !RevServices.GetRequired<StoryProgress>().IsIsolated ||
                RevServices.GetRequired<GameFlow>().Screen != GameScreen.Home || _result["status"].Equals("running"))
            {
                throw new InvalidOperationException("请先进入空闲的隔离大厅。");
            }

            _cancel = false;
            _result = new Dictionary<string, object> { ["status"] = "running" };
            Run();
            return State();
        }

        /// <summary>读取本轮证据数值及取证目录，避免把已接单当成已通过。</summary>
        public static object State()
        {
            return _result;
        }

        /// <summary>请求在下一等待点结束，由 Run 的 finally 恢复首页和渲染目标。</summary>
        public static object Cancel()
        {
            _cancel = true;
            return State();
        }

        /// <summary>让远征按实际手牌规则升星。读 Renderer 后记录原相机渲染，最后归还临时资源。</summary>
        private static async void Run()
        {
            GameFlow flow = RevServices.GetRequired<GameFlow>();
            float originalScale = Time.timeScale;
            RenderTexture originalActive = RenderTexture.active;
            Camera camera = null;
            RenderTexture target = null;
            Texture2D readback = null;
            string outcome = "failed";
            try
            {
                Time.timeScale = 1f;
                await Wait(() => !flow.IsGameplayBlocked && !flow.IsTransitioning && flow.Screen == GameScreen.Home,
                    "等待大厅导航可用");
                Require(flow.OpenLevels(), "正式打开选关：" + flow.LastError);
                await Wait(() => !flow.IsGameplayBlocked && flow.Screen == GameScreen.LevelSelect, "等待选关");
                Require(flow.EnterBattle(1), "正式进入第一章：" + flow.LastError);
                await GameSceneTransitionChecks.WaitForFlowAsync(flow);
                // 第一章过场会剔除棋盘图层。等右上角按钮能用，再走它的同一段收尾。
                await Wait(() => !flow.IsStoryPlaying || flow.IsStoryReady, "等待第一章过场就绪");
                if (flow.IsStoryReady)
                {
                    Require(flow.StoryId == "chapter1" && flow.SkipStory(), "正式跳过第一章过场");
                }
                await Wait(() => !flow.IsGameplayBlocked, "等待过场交回战斗控制");

                var battle = (BattleService)RevServices.GetRequired<IBattleService>();
                var logic = RevLogic.Get<BattleLogic>();
                Require(logic != null && battle.LoadDevelopmentScenario("merge"), "加载项目已有的合成验收场景");
                var origin = new BoardPos(0, 0);
                Piece original = battle.Board.GetPiece(origin);
                Require(original != null && original.IsAlive && original.Side == GameSide.Player &&
                    original.Def.Kind == PieceKind.Shield && original.Def.Star == StarTier.One, "原位一星盾战");

                // 夹具只预置一张同类牌的历史计数。读已加载的数值表，再用剩余的真实打牌补到下一档。
                int threshold = Balance.UpgradePairsPerStar;
                int plays = threshold - 1 % threshold;
                int rerolls = 0;
                _result["upgradeThreshold"] = threshold;
                _result["playsFromFixture"] = plays;
                Require(plays <= battle.CardsRemaining && 2 + plays <= Consts.BoardSize, "本轮合法落牌额度与空格充足");
                for (int i = 0; i < plays - 1; ++i)
                {
                    PlayShield(logic, battle, FindShield(logic, battle, ref rerolls), new BoardPos(2 + i, 0));
                    Require(original.Def.Star == StarTier.One, "到达门槛前原棋仍一星");
                }
                int finalCard = FindShield(logic, battle, ref rerolls);
                var destination = new BoardPos(2 + plays - 1, 0);
                await Wait(() => GetBody(FindView(original.Id))?.sprite?.texture != null, "等待目标棋子的真实动画图");

                PieceView view = FindView(original.Id);
                SpriteRenderer body = GetBody(view);
                Material shared = body.sharedMaterial;
                int instance = view.GetInstanceID();
                int originalHp = original.MaxHp;
                Sprite originalSprite = body.sprite;
                var block = new MaterialPropertyBlock();
                body.GetPropertyBlock(block);
                Require(shared != null && shared.shader.name == "RevGame/Pieces/ArcanePiece" && shared.shader.isSupported &&
                    shared.HasProperty(StormId) && view.StormProgress == 0 && block.GetFloat(StormId) == 0,
                    "取景使用正式材质，开始时没有雷暴覆盖");

                // 棋子池使用独立容器。通过正式 BoardView 接线找战斗相机，避免误用仍存在的大厅相机。
                var board = Object.FindObjectOfType<BoardView>();
                Require(board != null, "正式棋盘存在");
                var presentation = Object.FindObjectsOfType<GamePresentation>()
                    .Select(item => new SerializedObject(item))
                    .SingleOrDefault(item => item.FindProperty("boardRoot").objectReferenceValue == board.gameObject);
                Require(presentation != null, "找到棋盘相机的正式接线");
                var gameCamera = (Camera)presentation.FindProperty("boardCamera").objectReferenceValue;
                Require(gameCamera != null && gameCamera.orthographic, "棋盘使用正交相机");
                await Wait(() => gameCamera.isActiveAndEnabled &&
                    (gameCamera.cullingMask & (1 << body.gameObject.layer)) != 0, "等待战斗相机显示棋子图层");

                camera = new GameObject("[PieceStormWikiCamera]", typeof(Camera)).GetComponent<Camera>();
                camera.CopyFrom(gameCamera);
                camera.enabled = false;
                camera.rect = new Rect(0, 0, 1, 1);
                camera.ResetProjectionMatrix();
                camera.transform.SetPositionAndRotation(new Vector3(body.bounds.center.x, body.bounds.center.y,
                    gameCamera.transform.position.z), gameCamera.transform.rotation);
                camera.orthographicSize = Mathf.Max(Consts.CellSize * .72f, body.bounds.extents.y * 1.4f);
                camera.aspect = 1;
                target = RenderTexture.GetTemporary(FrameSize, FrameSize, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                readback = new Texture2D(FrameSize, FrameSize, TextureFormat.RGB24, false);

                // 先拍一星身体。采样期间只复制读回内存，PNG 压缩放到最后，减少对这段真实时间的干扰。
                var frames = new List<Frame>();
                double start = Time.realtimeSinceStartupAsDouble;
                Record("before", original, view, body, camera, target, readback, block, frames, start);

                int mergeEvents = 0;
                int mergedId = 0;
                var owner = new object();
                // 事件监听仅覆盖真实落牌这一笔，读取谁升星，写入仍交给业务。
                RevEvent.AddEventListener<int>(Events.PieceMerged, id =>
                {
                    mergeEvents++;
                    mergedId = id;
                }, owner: owner);
                try
                {
                    PlayShield(logic, battle, finalCard, destination);
                }
                finally
                {
                    RevEvent.RemoveAllByOwner(owner);
                }

                var placed = battle.Board.GetPiece(destination);
                Require(mergeEvents == 1 && mergedId == original.Id && battle.Board.GetPiece(origin) == original &&
                    original.Def.Star == StarTier.Two && original.MaxHp > originalHp, "真实事件已原位升一星");
                Require(placed != null && placed.Id != original.Id && placed.Def.Kind == PieceKind.Shield &&
                    placed.Def.Star == StarTier.One && !battle.Hand.Any(card => card.Id == finalCard),
                    "新盾战仍在落点，落下的手牌已经消费");
                Require(view.GetInstanceID() == instance && view.StormProgress > 0 && body.sprite != originalSprite,
                    "同一视图切到二星身体并自动开启雷暴");

                float maxStorm = 0;
                var stormSprites = new HashSet<int>();
                double deadline = Time.realtimeSinceStartupAsDouble + 8;
                while (view.StormProgress > 0)
                {
                    CheckDeadline(deadline, "等待雷暴结束");
                    Sprite sprite = body.sprite;
                    Vector4 outer = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                    var uv = new Vector4(outer.x, outer.y, outer.z - outer.x, outer.w - outer.y);
                    body.GetPropertyBlock(block);
                    Require(body.sharedMaterial == shared && Mathf.Approximately(view.StormProgress, block.GetFloat(StormId)) &&
                        block.GetTexture("_MainTex") == sprite.texture && (block.GetVector("_DissolveUV") - uv).sqrMagnitude < .000001f &&
                        block.GetFloat("_Dissolve") == 0 && block.GetFloat("_Birth") == 0 && view.StormProgress >= maxStorm,
                        "每次采样用当前帧图集，雷暴独占此身体的短效果");
                    maxStorm = view.StormProgress;
                    stormSprites.Add(sprite.GetInstanceID());
                    Record("storm", original, view, body, camera, target, readback, block, frames, start);
                    await WaitNextFrame(FrameInterval);
                }

                CheckCleared(battle, origin, original, view, body, shared, block);
                Require(maxStorm > .5f && frames.Count >= 4, "已拍到足够的中段雷暴画面");
                Record("cleared", original, view, body, camera, target, readback, block, frames, start);
                await WaitNextFrame(.3);
                CheckCleared(battle, origin, original, view, body, shared, block);
                Record("settled", original, view, body, camera, target, readback, block, frames, start);

                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../..",
                    ".codex/work/piece-storm-wiki", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
                SaveFrames(folder, frames, readback);
                _result["folder"] = folder;
                _result["cameraScene"] = gameCamera.gameObject.scene.name;
                _result["shader"] = shared.shader.name;
                _result["unity"] = Application.unityVersion;
                _result["api"] = SystemInfo.graphicsDeviceType.ToString();
                _result["colorSpace"] = QualitySettings.activeColorSpace.ToString();
                _result["pipeline"] = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
                    ? "Built-in" : UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name;
                _result["editorAB"] = RevResBootstrap.UseABInEditor;
                _result["starBefore"] = (int)StarTier.One;
                _result["starAfter"] = (int)original.Def.Star;
                _result["pieceId"] = original.Id;
                _result["viewId"] = instance;
                _result["placedId"] = placed.Id;
                _result["placedStar"] = (int)placed.Def.Star;
                _result["placedAt"] = destination.ToString();
                _result["beforeMaxHp"] = originalHp;
                _result["afterMaxHp"] = original.MaxHp;
                _result["mergeEvents"] = mergeEvents;
                _result["rerolls"] = rerolls;
                _result["stormSprites"] = stormSprites.Count;
                _result["maxStorm"] = maxStorm;
                _result["stormCleared"] = true;
                _result["frames"] = frames.Count;
                outcome = "passed";
            }
            catch (Exception error)
            {
                outcome = _cancel ? "cancelled" : "failed";
                _result["error"] = error.ToString();
            }
            finally
            {
                RenderTexture.active = originalActive;
                if (camera != null)
                {
                    camera.targetTexture = null;
                    Object.Destroy(camera.gameObject);
                }
                if (target != null)
                {
                    RenderTexture.ReleaseTemporary(target);
                }
                if (readback != null)
                {
                    Object.Destroy(readback);
                }
                Time.timeScale = originalScale;

                try
                {
                    if (Application.isPlaying)
                    {
                        await GameSceneTransitionChecks.ReturnHomeAsync(flow);
                        Require(flow.Screen == GameScreen.Home && !flow.IsTransitioning &&
                            Object.FindObjectsOfType<PieceView>().Length == 0, "实际回到首页且无场上棋子");
                        _result["cleaned"] = true;
                    }
                }
                catch (Exception error)
                {
                    outcome = "failed";
                    _result["cleanupError"] = error.ToString();
                }
                _result["status"] = outcome;
            }
        }

        /// <summary>只在手牌里挑一星盾战。若没有，用准备面板的刷新入口补足随机条件。</summary>
        private static int FindShield(BattleLogic logic, BattleService battle, ref int rerolls)
        {
            for (int i = 0; i <= 16; ++i)
            {
                var card = battle.Hand.FirstOrDefault(item => item.Kind == PieceKind.Shield && item.Star == StarTier.One);
                if (card != null)
                {
                    return card.Id;
                }
                if (i < 16)
                {
                    Require(logic.RefreshHand(), "准备阶段刷新剩余手牌");
                    ++rerolls;
                }
            }
            throw new InvalidOperationException("刷新后仍没有可出的盾战。");
        }

        /// <summary>与手牌按钮和棋格点击共用公开门面，让正式规则消费手牌并发布事件。</summary>
        private static void PlayShield(BattleLogic logic, BattleService battle, int cardId, BoardPos destination)
        {
            Require(battle.Board.GetPiece(destination) == null && logic.SelectCard(cardId) &&
                battle.CanPlaySelectedAt(destination) && logic.ClickBoard(destination), "走合法落牌：" + battle.LastError);
        }

        /// <summary>按业务 Id 找活动棋子，池里空闲的视图不会参与查找。</summary>
        private static PieceView FindView(int id)
        {
            return Object.FindObjectsOfType<PieceView>().SingleOrDefault(view => view.PieceId == id);
        }

        /// <summary>读预制体序列化绑定的身体，而非轮廓、血条或独立效果。</summary>
        private static SpriteRenderer GetBody(PieceView view)
        {
            return view == null ? null : (SpriteRenderer)new SerializedObject(view).FindProperty("bodyRenderer").objectReferenceValue;
        }

        /// <summary>确认自然收尾与下一帧都保有二星身体，Renderer 上也读不到旧的雷暴进度。</summary>
        private static void CheckCleared(BattleService battle, BoardPos origin, Piece piece, PieceView view,
            SpriteRenderer body, Material shared, MaterialPropertyBlock block)
        {
            body.GetPropertyBlock(block);
            Require(battle.Board.GetPiece(origin) == piece && piece.Def.Star == StarTier.Two && view.isActiveAndEnabled &&
                view.PieceId == piece.Id && view.StormProgress == 0 && block.GetFloat(StormId) == 0 &&
                body.enabled && body.sprite != null && body.sprite.texture != null && body.sharedMaterial == shared,
                "二星棋保持原位，雷暴参数已清，贴图仍可绘制");
        }

        /// <summary>渲染近景并在同一游戏帧关联真实数值。临时变更的 active 纹理立即还回。</summary>
        private static void Record(string stage, Piece piece, PieceView view, SpriteRenderer body, Camera camera,
            RenderTexture target, Texture2D readback, MaterialPropertyBlock block, List<Frame> frames, double start)
        {
            string name = "storm-" + frames.Count.ToString("D3") + ".png";
            body.GetPropertyBlock(block);
            string trace = FormattableString.Invariant(
                $"{name},{Time.realtimeSinceStartupAsDouble - start:F4},{stage},{piece.Id},{view.GetInstanceID()},{(int)piece.Def.Star},{piece.MaxHp},{view.StormProgress:F5},{block.GetFloat(StormId):F5},{view.BirthProgress:F5},{body.sprite.GetInstanceID()},{view.AnimationFrameIndex}");
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, FrameSize, FrameSize), 0, 0, false);
                frames.Add(new Frame(name, trace, readback.GetRawTextureData<byte>().ToArray()));
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        /// <summary>自然播放结束后才编码，把每个 PNG 与自己的原始帧记录保存到忽略目录。</summary>
        private static void SaveFrames(string folder, List<Frame> frames, Texture2D readback)
        {
            Directory.CreateDirectory(folder);
            using (var trace = new StreamWriter(Path.Combine(folder, "frames.csv")))
            {
                trace.WriteLine("file,seconds,stage,pieceId,viewId,star,maxHp,storm,shaderStorm,birth,spriteId,frameIndex");
                foreach (Frame frame in frames)
                {
                    readback.LoadRawTextureData(frame.Pixels);
                    File.WriteAllBytes(Path.Combine(folder, frame.Name), readback.EncodeToPNG());
                    trace.WriteLine(frame.Trace);
                }
            }
        }

        /// <summary>让正常游戏帧推进；用墙钟限制读回频率，并保留取消检查。</summary>
        private static async RevTask WaitNextFrame(double seconds)
        {
            double next = Time.realtimeSinceStartupAsDouble + seconds;
            do
            {
                CheckDeadline(next + 3, "等下一次画面采样");
                await RevTask.Yield();
            }
            while (Time.realtimeSinceStartupAsDouble < next);
        }

        /// <summary>等真正交付的业务或绘制条件，加载慢时给出明确的失败阶段。</summary>
        private static async RevTask Wait(Func<bool> condition, string stage)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 24;
            while (!condition())
            {
                CheckDeadline(deadline, stage);
                await RevTask.Yield();
            }
        }

        /// <summary>中止或超时交给 Run 的 finally 清理。</summary>
        private static void CheckDeadline(double time, string stage)
        {
            Require(!_cancel && Application.isPlaying && Time.realtimeSinceStartupAsDouble < time, "停止或超时：" + stage);
        }

        /// <summary>任一业务或像素取证前置丢失，就以失败终态报告该阶段。</summary>
        private static void Require(bool value, string reason)
        {
            if (!value)
            {
                throw new InvalidOperationException(reason);
            }
        }
    }
}
