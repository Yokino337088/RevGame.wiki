using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RevGame.Core;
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
    /// <summary>为 Wiki 在隔离第一章实拍真实落牌，用棋盘相机近景记录空格、出生火焰与收尾。</summary>
    public static class PieceBirthWikiCapture
    {
        /// <summary>近景纹理的边长，像素。原始画面直接写到同样大小的 PNG。</summary>
        private const int FrameSize = 540;
        /// <summary>采样跨过的最小墙钟秒数，游戏进度仍由原 DOTween 推进。</summary>
        private const double FrameInterval = 0.055;
        /// <summary>Renderer 上逐实例使用的出生进度名。</summary>
        private static readonly int BirthId = Shader.PropertyToID("_Birth");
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

        /// <summary>让远征走实际选牌和落子。读 Renderer 后记录原相机渲染，最后归还临时资源。</summary>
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
                var pos = new BoardPos(3, 2);
                Require(logic != null && battle.Chapter == 1 && battle.Round == 1 && battle.Phase == GamePhase.Prepare &&
                    battle.Board.GetPiece(pos) == null, "第一章第 1 回合准备期，目标格是空的");

                // 弓箭手是第一章已解锁棋种，取手牌实物。缺牌时沿用准备期的正常刷新操作。
                int rerolls = 0;
                int cardId = FindBirthCard(logic, battle, ref rerolls);

                // 从棋盘接线取正式战斗相机，然后复制为近景。原相机和新棋的位置均不移动。
                var board = Object.FindObjectOfType<BoardView>();
                Require(board != null, "正式棋盘存在");
                await Wait(() => Object.FindObjectsOfType<BoardCellView>().Any(view => view.Position.Equals(pos)),
                    "等实际空格可见");
                var cell = Object.FindObjectsOfType<BoardCellView>().Single(view => view.Position.Equals(pos));
                var presentation = Object.FindObjectsOfType<GamePresentation>()
                    .Select(item => new SerializedObject(item))
                    .SingleOrDefault(item => item.FindProperty("boardRoot").objectReferenceValue == board.gameObject);
                Require(presentation != null, "找到棋盘相机的正式接线");
                var gameCamera = (Camera)presentation.FindProperty("boardCamera").objectReferenceValue;
                Require(gameCamera != null && gameCamera.orthographic, "棋盘使用正交相机");
                await Wait(() => gameCamera.isActiveAndEnabled &&
                    (gameCamera.cullingMask & (1 << cell.gameObject.layer)) != 0, "等待战斗相机显示棋盘图层");
                Vector3 center = pos.ToWorldPosition(Consts.CellSize, Consts.BoardOriginOffset);
                camera = new GameObject("[PieceBirthWikiCamera]", typeof(Camera)).GetComponent<Camera>();
                camera.CopyFrom(gameCamera);
                camera.enabled = false;
                camera.rect = new Rect(0, 0, 1, 1);
                camera.ResetProjectionMatrix();
                camera.transform.SetPositionAndRotation(new Vector3(center.x, center.y, gameCamera.transform.position.z),
                    gameCamera.transform.rotation);
                camera.orthographicSize = Consts.CellSize * .72f;
                camera.aspect = 1;
                target = RenderTexture.GetTemporary(FrameSize, FrameSize, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                readback = new Texture2D(FrameSize, FrameSize, TextureFormat.RGB24, false);

                // 空格和出生共用镜头。取景期间读回纹理，整段结束后才编码 PNG。
                var frames = new List<Frame>();
                var block = new MaterialPropertyBlock();
                double start = Time.realtimeSinceStartupAsDouble;
                Record("empty", null, null, camera, target, readback, block, frames, start);

                int placements = 0;
                int placedId = 0;
                var owner = new object();
                RevEvent.AddEventListener<int>(Events.PiecePlaced, id =>
                {
                    placements++;
                    placedId = id;
                }, owner: owner);
                try
                {
                    // 手边这张牌要经两道真实入口，先选牌预检，再点格提交占格和扣牌。
                    Require(logic.SelectCard(cardId) && battle.CanPlaySelectedAt(pos) && logic.ClickBoard(pos),
                        "走正式选牌和点格：" + battle.LastError);
                }
                finally
                {
                    RevEvent.RemoveAllByOwner(owner);
                }

                Piece piece = battle.Board.GetPiece(pos);
                Require(placements == 1 && piece != null && piece.Id == placedId && piece.Side == GameSide.Player &&
                    piece.Def.Kind == PieceKind.Archer && piece.Def.Star == StarTier.One &&
                    !battle.Hand.Any(card => card.Id == cardId), "落子事件、弓箭手占格和扣牌一致");
                await Wait(() =>
                {
                    PieceView candidate = FindView(placedId);
                    return candidate != null && candidate.BirthProgress > 0 && GetBody(candidate)?.sprite?.texture != null;
                }, "等待正式落子绑定身体与出生时间");

                PieceView view = FindView(placedId);
                SpriteRenderer body = GetBody(view);
                Material shared = body.sharedMaterial;
                int viewId = view.GetInstanceID();
                Require(shared != null && shared.shader.name == "RevGame/Pieces/ArcanePiece" && shared.shader.isSupported &&
                    shared.HasProperty(BirthId) && (camera.cullingMask & (1 << body.gameObject.layer)) != 0,
                    "取景使用正式棋子的 ArcanePiece 材质");

                // 逐张核对材质、现在的 Sprite、atlas 页、外框矩形和 MPB 时间。两帧换图不应重启时间轴。
                var spriteIds = new HashSet<int>();
                var rects = new HashSet<Vector4>();
                var textureIds = new HashSet<int>();
                float maxBirth = 0f;
                double deadline = Time.realtimeSinceStartupAsDouble + 8;
                while (view.BirthProgress > 0)
                {
                    CheckDeadline(deadline, "等待出生火焰结束");
                    Sprite sprite = body.sprite;
                    body.GetPropertyBlock(block);
                    Vector4 outer = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
                    var expected = new Vector4(outer.x, outer.y, outer.z - outer.x, outer.w - outer.y);
                    var actual = block.GetVector("_DissolveUV");
                    Require(body.sharedMaterial == shared && Mathf.Approximately(view.BirthProgress, block.GetFloat(BirthId)) &&
                        block.GetTexture("_MainTex") == sprite.texture && (actual - expected).sqrMagnitude < .000001f &&
                        block.GetFloat("_Dissolve") == 0 && block.GetFloat("_Storm") == 0 && view.BirthProgress >= maxBirth,
                        "换帧后的纹理、UV 和推进中的出生时间均对上");
                    maxBirth = view.BirthProgress;
                    spriteIds.Add(sprite.GetInstanceID());
                    rects.Add(actual);
                    textureIds.Add(sprite.texture.GetInstanceID());
                    Record("fire", view, body, camera, target, readback, block, frames, start);
                    await WaitNextFrame(FrameInterval);
                }

                CheckCleared(battle, pos, piece, view, body, shared, block);
                Require(maxBirth > .6f && spriteIds.Count >= 2 && rects.Count >= 2 && frames.Count > 4,
                    "自然播放包含中段火焰与至少两个已同步的图集矩形");
                Record("cleared", view, body, camera, target, readback, block, frames, start);
                await WaitNextFrame(.35);
                CheckCleared(battle, pos, piece, view, body, shared, block);
                Record("settled", view, body, camera, target, readback, block, frames, start);

                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../..",
                    ".codex/work/piece-birth-wiki", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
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
                _result["placedAt"] = pos.ToString();
                _result["pieceId"] = piece.Id;
                _result["viewId"] = viewId;
                _result["placements"] = placements;
                _result["rerolls"] = rerolls;
                _result["birthSprites"] = spriteIds.Count;
                _result["birthRects"] = rects.Count;
                _result["birthTexturePages"] = textureIds.Count;
                _result["maxBirth"] = maxBirth;
                _result["birthCleared"] = true;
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

        /// <summary>按准备期门面取得第一张一星弓箭手牌。只读手牌，缺少时请求正常刷新。</summary>
        private static int FindBirthCard(BattleLogic logic, BattleService battle, ref int rerolls)
        {
            for (int i = 0; i <= 16; ++i)
            {
                var card = battle.Hand.FirstOrDefault(item => item.Kind == PieceKind.Archer && item.Star == StarTier.One);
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
            throw new InvalidOperationException("刷新后仍没有可出的一星弓箭手。");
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

        /// <summary>确认出生收尾后，新棋仍占原格且身体有纹理，C# 和实际 Renderer 的出生进度均清零。</summary>
        private static void CheckCleared(BattleService battle, BoardPos pos, Piece piece, PieceView view,
            SpriteRenderer body, Material shared, MaterialPropertyBlock block)
        {
            body.GetPropertyBlock(block);
            Require(battle.Board.GetPiece(pos) == piece && view.isActiveAndEnabled && view.PieceId == piece.Id &&
                view.BirthProgress == 0 && block.GetFloat(BirthId) == 0 &&
                body.enabled && body.sprite != null && body.sprite.texture != null && body.sharedMaterial == shared,
                "火焰已清，弓箭手仍在原格并保持可绘制");
        }

        /// <summary>记录同一帧的真实 Renderer 读数和近景画面，读完立即恢复之前的 RT。</summary>
        private static void Record(string stage, PieceView view, SpriteRenderer body, Camera camera,
            RenderTexture target, Texture2D readback, MaterialPropertyBlock block, List<Frame> frames, double start)
        {
            string name = "birth-" + frames.Count.ToString("D3") + ".png";
            block.Clear();
            if (body != null)
            {
                body.GetPropertyBlock(block);
            }
            Sprite sprite = body != null ? body.sprite : null;
            Vector4 rect = block.GetVector("_DissolveUV");
            int pieceId = view != null ? view.PieceId : 0;
            int viewId = view != null ? view.GetInstanceID() : 0;
            int frameIndex = view != null ? view.AnimationFrameIndex : -1;
            float birth = view != null ? view.BirthProgress : 0;
            int spriteId = sprite != null ? sprite.GetInstanceID() : 0;
            int textureId = sprite != null ? sprite.texture.GetInstanceID() : 0;
            string trace = FormattableString.Invariant(
                $"{name},{Time.realtimeSinceStartupAsDouble - start:F4},{stage},{pieceId},{viewId},{birth:F5},{block.GetFloat(BirthId):F5},{spriteId},{frameIndex},{textureId},{rect.x:F6},{rect.y:F6},{rect.z:F6},{rect.w:F6}");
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
                trace.WriteLine("file,seconds,stage,pieceId,viewId,birth,shaderBirth,spriteId,frameIndex,textureId,u,v,width,height");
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
