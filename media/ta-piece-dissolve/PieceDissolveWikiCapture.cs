using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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
    /// <summary>隔离远征中使用真实伤害与落子，近景采集普通棋子溶解、回池以及复用后的出生。</summary>
    public static class PieceDissolveWikiCapture
    {
        /// <summary>仅用来接入项目已有死棋验收使用的固定伤害入口。</summary>
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        /// <summary>采样按现有帧钟推进，最慢情况下仍以真实证据判断是否拍到各阶段。</summary>
        private const double FrameInterval = 0.075;
        /// <summary>当前取证对象及实际阶段结果。终态在归还临时拍摄资源后发布。</summary>
        private static Dictionary<string, object> _result = new Dictionary<string, object> { ["status"] = "idle" };
        /// <summary>用户或自动化请求结束时取消下一步操作，已发生的业务留给隔离退场归还。</summary>
        private static bool _cancel;

        /// <summary>核对隔离大厅后启动取证。返回 running 表示已受理，之后必须读终态。</summary>
        public static object Begin()
        {
            if (!Application.isPlaying || !RevServices.GetRequired<StoryProgress>().IsIsolated ||
                RevServices.GetRequired<GameFlow>().Screen != GameScreen.Home ||
                _result["status"].Equals("running"))
            {
                throw new InvalidOperationException("需要空闲的隔离大厅。");
            }

            _cancel = false;
            _result = new Dictionary<string, object> { ["status"] = "running" };
            Run();
            return State();
        }

        /// <summary>只读当前任务的回执，供自动化判断是否完成。</summary>
        public static object State()
        {
            return _result;
        }

        /// <summary>请求中断后续截帧，由运行流程统一归还相机、纹理和场景。</summary>
        public static object Cancel()
        {
            _cancel = true;
            return State();
        }

        /// <summary>由正式战斗使用的 C# 对象处理伤害和落子，额外的相机仅用于读回原始渲染。</summary>
        private static async void Run()
        {
            GameFlow flow = RevServices.GetRequired<GameFlow>();
            float oldScale = Time.timeScale;
            RenderTexture previousActive = RenderTexture.active;
            Camera camera = null;
            RenderTexture target = null;
            Texture2D readback = null;
            StreamWriter trace = null;
            string outcome = "failed";
            try
            {
                Time.timeScale = 1f;
                await Wait(() => !flow.IsGameplayBlocked && !flow.IsTransitioning && flow.Screen == GameScreen.Home,
                    "等待大厅导航可用");
                Require(flow.OpenLevels(), "正式打开选关：" + flow.LastError);
                await Wait(() => !flow.IsGameplayBlocked && flow.Screen == GameScreen.LevelSelect, "等待选关可交付");
                Require(flow.EnterBattle(1), "正式进入第一章远征：" + flow.LastError);
                await GameSceneTransitionChecks.WaitForFlowAsync(flow);
                // 第一章引入会暂时从相机剔除棋盘。等面板真能操作，再走右上角跳过按钮的同一入口。
                await Wait(() => !flow.IsStoryPlaying || flow.IsStoryReady, "等待第一章过场就绪");
                if (flow.IsStoryReady)
                {
                    Require(flow.StoryId == "chapter1" && flow.SkipStory(), "通过正式入口结束第一章过场");
                }
                await Wait(() => !flow.IsGameplayBlocked, "等待过场交回战斗控制");
                var battle = (BattleService)RevServices.GetRequired<IBattleService>();
                Require(battle.LoadDevelopmentScenario("boss"), "固定准备期棋盘");
                var pos = new BoardPos(3, 3);
                Piece victim = battle.Board.GetPiece(pos);
                Require(victim != null && victim.IsAlive && victim.Def.Kind == PieceKind.Shield &&
                    victim.Side == GameSide.Player && !victim.IsBoss, "夹具应提供普通 1 格盾战");
                int oldId = victim.Id;
                await Wait(() => !flow.IsTransitioning && !flow.IsStoryPlaying && HasDrawableBody(oldId),
                    "等待盾战实际可绘制的身体 Sprite");

                PieceView view = FindView(oldId);
                var body = (SpriteRenderer)new SerializedObject(view).FindProperty("bodyRenderer").objectReferenceValue;
                Material shared = body.sharedMaterial;
                Sprite frozen = body.sprite;
                Require(shared.shader.name == "RevGame/Pieces/ArcanePiece" && shared.shader.isSupported &&
                    frozen != null && frozen.texture != null, "实测实际 ArcanePiece 材质与贴图");
                int instance = view.GetInstanceID();
                _result["oldFrameCount"] = view.AnimationFrameCount;
                int oldSprite = frozen.GetInstanceID();
                // 棋子的池实例在独立容器中。沿正式 BoardView 的场景接线取相机，绕开仍在场景里的大厅相机。
                var board = Object.FindObjectOfType<BoardView>();
                Require(board != null, "存在正式战斗棋盘");
                var presentation = Object.FindObjectsOfType<GamePresentation>()
                    .Select(item => new SerializedObject(item))
                    .SingleOrDefault(item => item.FindProperty("boardRoot").objectReferenceValue == board.gameObject);
                Require(presentation != null, "找到战斗棋盘的正式相机接线");
                var gameCamera = (Camera)presentation.FindProperty("boardCamera").objectReferenceValue;
                Require(gameCamera != null && gameCamera.orthographic, "棋盘使用正交相机");
                await Wait(() => gameCamera.isActiveAndEnabled &&
                    (gameCamera.cullingMask & (1 << body.gameObject.layer)) != 0, "等待棋盘相机恢复目标图层");
                _result["cameraScene"] = gameCamera.gameObject.scene.name;

                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../..",
                    ".codex/work/piece-dissolve-wiki", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
                Directory.CreateDirectory(folder);
                _result["folder"] = folder;
                trace = new StreamWriter(Path.Combine(folder, "frames.csv"));
                trace.WriteLine("file,seconds,stage,viewId,pieceId,death,birth,active");

                // 只用一台临时近景相机重绘真实棋盘。正式相机、棋子位置和共享材质均保留原来的输入。
                var cameraObject = new GameObject("[PieceDissolveWikiCamera]", typeof(Camera));
                camera = cameraObject.GetComponent<Camera>();
                camera.CopyFrom(gameCamera);
                camera.enabled = false;
                camera.rect = new Rect(0, 0, 1, 1);
                camera.ResetProjectionMatrix();
                camera.transform.SetPositionAndRotation(new Vector3(body.bounds.center.x, body.bounds.center.y,
                    gameCamera.transform.position.z), gameCamera.transform.rotation);
                camera.orthographicSize = Mathf.Max(Consts.CellSize * .72f, body.bounds.extents.y * 1.4f);
                camera.aspect = 1;
                target = RenderTexture.GetTemporary(540, 540, 24, RenderTextureFormat.ARGB32);
                camera.targetTexture = target;
                readback = new Texture2D(540, 540, TextureFormat.RGB24, false);
                double start = Time.realtimeSinceStartupAsDouble;
                int frames = 0;
                Take("before", view, camera, target, readback, trace, folder, start, frames++);

                // 沿用项目验收的受控致死方式。反射仍需传入第五项，让普通伤害使用现有默认值。
                typeof(BattleService).GetMethod("DamagePiece", PrivateInstance).Invoke(
                    battle, new object[] { victim, victim.Hp, null, false, Type.Missing });
                Require(!victim.IsAlive && battle.Board.FindPiece(oldId) == null &&
                    battle.Board.GetPiece(pos) == null && view.DeathDissolveProgress > 0, "规则已释放，原视图正在溶解");
                _result["releasedAtDeath"] = true;

                var block = new MaterialPropertyBlock();
                float maxDeath = 0;
                double deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (view.gameObject.activeSelf)
                {
                    CheckDeadline(deadline, "死亡回池");
                    body.GetPropertyBlock(block);
                    var rect = UnityEngine.Sprites.DataUtility.GetOuterUV(frozen);
                    var expectedUv = new Vector4(rect.x, rect.y, rect.z - rect.x, rect.w - rect.y);
                    Require(body.sprite.GetInstanceID() == oldSprite && body.sharedMaterial == shared &&
                        block.GetTexture("_MainTex") == frozen.texture &&
                        (block.GetVector("_DissolveUV") - expectedUv).sqrMagnitude < .000001f &&
                        Mathf.Approximately(block.GetFloat("_Dissolve"), view.DeathDissolveProgress),
                        "溶解使用被冻结的 Sprite、图集矩形和自己的进度");
                    Require(view.DeathDissolveProgress >= maxDeath, "死亡进度单调推进");
                    maxDeath = view.DeathDissolveProgress;
                    Take("dissolve", view, camera, target, readback, trace, folder, start, frames++);
                    await PauseFrame();
                }

                body.GetPropertyBlock(block);
                Require(maxDeath > .45f && view.PieceId == 0 && view.DeathDissolveProgress == 0 &&
                    view.BirthProgress == 0 && view.StormProgress == 0 && block.GetFloat("_Dissolve") == 0,
                    "已经观察到中段效果，回池后业务绑定与表现清除");
                _result["returnedClean"] = true;
                _result["maxDeath"] = maxDeath;
                Take("returned", view, camera, target, readback, trace, folder, start, frames++);

                // 在同一格用剩下的盾战手牌走玩家共用入口。由正常 BoardView 负责借出、绑定与播放出生。
                var card = battle.Hand.FirstOrDefault(c => c.Kind == PieceKind.Shield && c.Star == StarTier.One);
                Require(card != null && battle.SelectCard(card.Id) && battle.HandleBoardClick(pos), "走正式落牌");
                var newborn = battle.Board.GetPiece(pos);
                Require(newborn != null && newborn.IsAlive && newborn.Id != oldId, "新棋获得独立业务 Id");
                await Wait(() => FindView(newborn.Id) != null, "等待正常 BoardView 绑定");
                var reused = FindView(newborn.Id);
                Require(reused.GetInstanceID() == instance && reused.BirthProgress > 0, "借回同一个视图并播放出生");
                _result["sameInstance"] = true;
                _result["instanceId"] = instance;
                _result["oldPieceId"] = oldId;
                _result["newPieceId"] = newborn.Id;
                _result["shader"] = shared.shader.name;
                _result["api"] = SystemInfo.graphicsDeviceType.ToString();
                _result["colorSpace"] = QualitySettings.activeColorSpace.ToString();
                _result["pipeline"] = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null
                    ? "Built-in" : UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name;
                _result["editorAB"] = RevResBootstrap.UseABInEditor;
                _result["unity"] = Application.unityVersion;
                float maxBirth = 0;
                deadline = Time.realtimeSinceStartupAsDouble + 5;
                while (reused.BirthProgress > 0)
                {
                    CheckDeadline(deadline, "新棋出生");
                    body.GetPropertyBlock(block);
                    var born = body.sprite;
                    var outer = UnityEngine.Sprites.DataUtility.GetOuterUV(born);
                    var bornUv = new Vector4(outer.x, outer.y, outer.z - outer.x, outer.w - outer.y);
                    Require(reused.DeathDissolveProgress == 0 && block.GetFloat("_Dissolve") == 0 &&
                        Mathf.Approximately(block.GetFloat("_Birth"), reused.BirthProgress) &&
                        block.GetTexture("_MainTex") == born.texture &&
                        (block.GetVector("_DissolveUV") - bornUv).sqrMagnitude < .000001f &&
                        body.sharedMaterial == shared, "新棋的火焰、图集矩形和材质归属正确");
                    maxBirth = Mathf.Max(maxBirth, reused.BirthProgress);
                    Take("birth", reused, camera, target, readback, trace, folder, start, frames++);
                    await PauseFrame();
                }
                Require(maxBirth > .45f && reused.gameObject.activeSelf && reused.PieceId == newborn.Id &&
                    body.sprite != null && battle.Board.GetPiece(pos).Id == newborn.Id,
                    "超过旧死亡保护期，新棋仍存在且出生已结束");
                Take("settled", reused, camera, target, readback, trace, folder, start, frames++);
                _result["maxBirth"] = maxBirth;
                _result["frames"] = frames;
                outcome = "passed";
            }
            catch (Exception error)
            {
                outcome = _cancel ? "cancelled" : "failed";
                _result["error"] = error.ToString();
            }
            finally
            {
                trace?.Dispose();
                RenderTexture.active = previousActive;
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
                Time.timeScale = oldScale;
                try
                {
                    if (Application.isPlaying)
                    {
                        await GameSceneTransitionChecks.ReturnHomeAsync(flow);
                        Require(flow.Screen == GameScreen.Home && !flow.IsTransitioning &&
                            FindViewIfActive() == 0, "实际回到首页且无活动棋子视图");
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

        /// <summary>从正式视图按逻辑编号查找本次目标。</summary>
        private static PieceView FindView(int id)
        {
            return Object.FindObjectsOfType<PieceView>().FirstOrDefault(v => v.PieceId == id);
        }

        /// <summary>静态图和序列帧都可溶解。等待实际参与绘制的身体而非猜测帧数。</summary>
        private static bool HasDrawableBody(int id)
        {
            PieceView view = FindView(id);
            if (view == null)
            {
                return false;
            }
            var renderer = (SpriteRenderer)new SerializedObject(view).FindProperty("bodyRenderer").objectReferenceValue;
            return renderer != null && renderer.enabled && renderer.sprite != null && renderer.sprite.texture != null;
        }

        /// <summary>离场后只统计仍在显示的视图，空闲池不应出现在此处。</summary>
        private static int FindViewIfActive()
        {
            return Object.FindObjectsOfType<PieceView>().Length;
        }

        /// <summary>把实际近景渲染到纹理并落盘，保存后才写帧证据；从不推进或篡改 Shader 进度。</summary>
        private static void Take(string stage, PieceView view, Camera camera, RenderTexture target, Texture2D readback,
            StreamWriter trace, string folder, double start, int index)
        {
            string file = "piece-" + index.ToString("D3") + ".png";
            camera.Render();
            RenderTexture previous = RenderTexture.active;
            try
            {
                RenderTexture.active = target;
                readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                readback.Apply(false);
                File.WriteAllBytes(Path.Combine(folder, file), readback.EncodeToPNG());
                trace.WriteLine(FormattableString.Invariant(
                    $"{file},{Time.realtimeSinceStartupAsDouble-start:F4},{stage},{view.GetInstanceID()},{view.PieceId},{view.DeathDissolveProgress:F5},{view.BirthProgress:F5},{view.gameObject.activeSelf}"));
            }
            finally
            {
                RenderTexture.active = previous;
            }
        }

        /// <summary>按实际帧推进到下一次采样，可被取消。</summary>
        private static async RevTask PauseFrame()
        {
            double next = Time.realtimeSinceStartupAsDouble + FrameInterval;
            while (!_cancel && Time.realtimeSinceStartupAsDouble < next)
            {
                await RevTask.Yield();
            }
        }

        /// <summary>等待正式状态，避免把受理或固定时间当作加载完成。</summary>
        private static async RevTask Wait(Func<bool> condition, string label)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 20;
            while (!condition())
            {
                CheckDeadline(deadline, label);
                await RevTask.Yield();
            }
        }

        /// <summary>超时或停止时保留失败阶段并交给统一清理。</summary>
        private static void CheckDeadline(double deadline, string stage)
        {
            if (_cancel || !Application.isPlaying || Time.realtimeSinceStartupAsDouble >= deadline)
            {
                throw new InvalidOperationException("停止或超时：" + stage);
            }
        }

        /// <summary>缺任何真实证据都不发布通过。</summary>
        private static void Require(bool value, string evidence)
        {
            if (!value)
            {
                throw new InvalidOperationException(evidence);
            }
        }
    }
}
