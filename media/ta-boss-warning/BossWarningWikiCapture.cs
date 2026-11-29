using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using RevGame.Battle;
using RevGame.Core;
using RevGame.Services;
using RevGame.View;
using Revolution;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RevGame.Editor
{
    /// <summary>隔离 Play 中观察正式流星陨落事件，录制整幅游戏画面，并核对预警 Renderer 与规则格子。</summary>
    public static class BossWarningWikiCapture
    {
        /// <summary>固定事件归属，仅解绑本次观察者。</summary>
        private static readonly object Owner = new object();
        /// <summary>预警 Shader 的模式键，零对应危险格提示。</summary>
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        /// <summary>从画面实际参数块读取的归一化进度键。</summary>
        private static readonly int ProgressId = Shader.PropertyToID("_Progress");
        /// <summary>复用读取参数块的小对象，禁止给被观测 Renderer 写参数。</summary>
        private static readonly MaterialPropertyBlock Block = new MaterialPropertyBlock();
        /// <summary>按真实快照和正式几何函数算出的 81 格内预警并集。</summary>
        private static readonly HashSet<BoardPos> Expected = new HashSet<BoardPos>();
        /// <summary>本时刻开启预警模式的 Renderer 映射回来的棋盘格。</summary>
        private static readonly HashSet<BoardPos> Visible = new HashSet<BoardPos>();
        /// <summary>本次在工作区忽略目录下新建的取证目录。</summary>
        private static string _folder;
        /// <summary>写入每次取景的状态和相对秒数，结束成对关闭。</summary>
        private static StreamWriter _trace;
        /// <summary>使用与项目截图能力相同的运行期宿主，以帧末协程写自己的 PNG。</summary>
        private static RevRuntimeScreenshot _host;
        /// <summary>上一张尚未写完时不提交下一张，避免同帧取景争用。</summary>
        private static bool _pending;
        /// <summary>闲置、待预警、录制和终态供自动化查询。</summary>
        private static string _status = "idle";
        /// <summary>失败时保留首个具体错误。</summary>
        private static string _error;
        /// <summary>预警快照内冻结的目标坐标及段数。</summary>
        private static BossSkillInfo _info;
        /// <summary>收到预警事件的墙钟秒数，用作取景零点。</summary>
        private static double _begin;
        /// <summary>下一次取景允许的墙钟秒数。</summary>
        private static double _next;
        /// <summary>最后一段施放的墙钟秒数，供收招断言使用。</summary>
        private static double _lastCast;
        /// <summary>已计划保存的画面数量，文件按序编号。</summary>
        private static int _frames;
        /// <summary>同类真实施放事件数量。</summary>
        private static int _casts;
        /// <summary>实际玩家受到流星伤害的事件数。</summary>
        private static int _hits;
        /// <summary>记录画面采样中目标外被预警模式绘制的格。</summary>
        private static bool _outside;
        /// <summary>已经对上完整预警并集的时刻。</summary>
        private static bool _matched;
        /// <summary>已经看到命中后有格面动画。</summary>
        private static bool _hitWave;
        /// <summary>首次读到的危险格进度，未观测时为 -1。</summary>
        private static float _firstProgress;
        /// <summary>用于判断实际时间轨推进的最大预警进度。</summary>
        private static float _lastProgress;

        /// <summary>先在已进入的隔离 Play 注册，再由现有 Boss 验收动作启动一招。</summary>
        public static object Arm()
        {
            if (!Application.isPlaying || !RevServices.GetRequired<StoryProgress>().IsIsolated ||
                _status == "armed" || _status == "recording" || _status == "finishing")
            {
                throw new InvalidOperationException("需要隔离 Play 且没有已启动的取景任务。");
            }

            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../..",
                ".codex/work/boss-warning-wiki", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")));
            Directory.CreateDirectory(_folder);
            _trace = new StreamWriter(Path.Combine(_folder, "frames.csv"));
            _trace.WriteLine("file,seconds,stage,warningCells,progress,activeFx,animatedCells,casts,damageEvents");
            _status = "armed";
            _error = "";
            _frames = _casts = _hits = 0;
            _outside = _matched = _hitWave = false;
            _firstProgress = _lastProgress = -1f;
            Expected.Clear();
            var hostObject = new GameObject("[BossWarningWikiCapture]") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(hostObject);
            _host = hostObject.AddComponent<RevRuntimeScreenshot>();
            _pending = false;
            RevEvent.AddEventListener<BossSkillInfo>(Events.BossSkillTelegraph, Telegraph, owner: Owner);
            RevEvent.AddEventListener<BossSkillInfo>(Events.BossSkillCast, Cast, owner: Owner);
            RevEvent.AddEventListener<BattleHitInfo>(Events.BattleHit, Hit, owner: Owner);
            EditorApplication.update += Tick;
            return State();
        }

        /// <summary>读取当前采样回执，调用方据此确认录制终态和完整截图目录。</summary>
        public static object State()
        {
            return new Dictionary<string, object>
            {
                ["status"] = _status,
                ["error"] = _error,
                ["folder"] = _folder,
                ["frames"] = _frames,
                ["casts"] = _casts,
                ["damageEvents"] = _hits,
                ["expectedCells"] = Expected.Count,
                ["matched"] = _matched,
                ["outside"] = _outside,
                ["firstProgress"] = _firstProgress,
                ["lastProgress"] = _lastProgress,
                ["hitWave"] = _hitWave,
                ["a"] = _info.A.X + "," + _info.A.Y,
                ["b"] = _info.B.X + "," + _info.B.Y,
                ["c"] = _info.C.X + "," + _info.C.Y,
                ["radius"] = _info.Radius,
                ["windup"] = _info.Windup,
                ["graphicsApi"] = SystemInfo.graphicsDeviceType.ToString(),
                ["editorAb"] = RevResBootstrap.UseABInEditor
            };
        }

        /// <summary>取消仍在执行的取景并解绑，不更改正式 Boss 验收的业务状态。</summary>
        public static object Cancel()
        {
            if (_status == "armed" || _status == "recording" || _status == "finishing")
            {
                End("cancelled");
            }
            return State();
        }

        /// <summary>取正式预警快照，用所有段的规则并集作为图形验收的预期。</summary>
        private static void Telegraph(BossSkillInfo data)
        {
            if (_status != "armed" || data.Kind != BossSkillKind.MeteorShower)
            {
                return;
            }

            _info = data;
            var plan = new BossSkillPlan { Kind = data.Kind, A = data.A, B = data.B, C = data.C };
            for (int y = 0; y < Consts.BoardSize; y++)
            {
                for (int x = 0; x < Consts.BoardSize; x++)
                {
                    var cell = new BoardPos(x, y);
                    for (int segment = 0; segment < data.Count; segment++)
                    {
                        if (BossPatternGeometry.Contains(data.Kind, data.Origin, data.OriginSize, plan, data.Radius, segment, cell))
                        {
                            Expected.Add(cell);
                            break;
                        }
                    }
                }
            }
            _begin = Time.realtimeSinceStartupAsDouble;
            _next = _begin;
            _status = "recording";
        }

        /// <summary>记录同一招的实际施放段，绝不从画面推断是否扣血。</summary>
        private static void Cast(BossSkillInfo data)
        {
            if (_status == "recording" && data.Kind == BossSkillKind.MeteorShower && data.BossId == _info.BossId)
            {
                _casts++;
                _lastCast = Time.realtimeSinceStartupAsDouble;
            }
        }

        /// <summary>只统计真实流星命中玩家的伤害通知。</summary>
        private static void Hit(BattleHitInfo data)
        {
            if (_status == "recording" && data.DamageKind == BattleDamageKind.BossMeteorShower &&
                data.TargetSide == GameSide.Player && data.Damage > 0)
            {
                _hits++;
            }
        }

        /// <summary>按墙钟间隔取景，持续到战斗内预警、命中特效和格面动画都回收。</summary>
        private static void Tick()
        {
            if (!Application.isPlaying)
            {
                Cancel();
                return;
            }
            if (_status != "recording" || _pending || Time.realtimeSinceStartupAsDouble < _next)
            {
                return;
            }

            try
            {
                double now = Time.realtimeSinceStartupAsDouble;
                double elapsed = now - _begin;
                if (elapsed > 12)
                {
                    throw new TimeoutException("未在本招的可见战斗阶段看见清理完成。");
                }

                BoardView board = Object.FindObjectOfType<BoardView>();
                if (board == null)
                {
                    throw new InvalidOperationException("棋盘在观察到收尾之前已经退出。");
                }

                float progress = ReadWarningCells();
                if (Visible.Count > 0 && _casts == 0)
                {
                    _matched |= Visible.SetEquals(Expected);
                    _outside |= !Visible.IsSubsetOf(Expected);
                    if (_firstProgress < 0)
                    {
                        _firstProgress = progress;
                    }
                    _lastProgress = Mathf.Max(_lastProgress, progress);
                }
                int animated = 0;
                foreach (var cell in Object.FindObjectsOfType<BoardCellView>())
                {
                    if (cell.HasBossSkillAnimation)
                    {
                        animated++;
                    }
                }
                _hitWave |= _casts > 0 && animated > 0;
                bool cleaned = _casts == _info.Count && now - _lastCast > 0.25 &&
                    board.ActiveBossFxCount == 0 && animated == 0 && Visible.Count == 0;
                string phase = cleaned ? "clear" : _casts > 0 ? "impact" : "warning";

                _next = now + 0.09;
                if (cleaned)
                {
                    if (!_matched || _outside || _lastProgress <= _firstProgress || !_hitWave || _hits == 0)
                    {
                        throw new InvalidOperationException("预警并集、参数推进、命中或格面反馈断言失败。");
                    }
                    _status = "finishing";
                }
                string file = "meteor-" + _frames.ToString("D3") + ".png";
                string row = FormattableString.Invariant(
                    $"{file},{elapsed:F3},{phase},{Visible.Count},{progress:F4},{board.ActiveBossFxCount},{animated},{_casts},{_hits}");
                _pending = true;
                _host.StartCoroutine(CaptureFrame(file, row, cleaned));
            }
            catch (Exception error)
            {
                _error = error.Message;
                End("failed");
            }
        }

        /// <summary>等实际游戏帧与 UI 都绘制完，再独立读回 PNG；文件落盘后才登记采样完成。</summary>
        private static IEnumerator CaptureFrame(string file, string row, bool finalFrame)
        {
            yield return new WaitForEndOfFrame();
            Texture2D texture = null;
            try
            {
                texture = ScreenCapture.CaptureScreenshotAsTexture();
                if (texture == null)
                {
                    throw new InvalidOperationException("实际游戏画面不可读。");
                }
                File.WriteAllBytes(Path.Combine(_folder, file), texture.EncodeToPNG());
                _trace.WriteLine(row);
                _frames++;
                if (finalFrame)
                {
                    End("passed");
                }
            }
            catch (Exception error)
            {
                _error = error.Message;
                End("failed");
            }
            finally
            {
                if (texture != null)
                {
                    Object.Destroy(texture);
                }
                _pending = false;
            }
        }

        /// <summary>从开启的预警 SpriteRenderer 读参数，世界坐标反查实际出片的格子。</summary>
        private static float ReadWarningCells()
        {
            Visible.Clear();
            float progress = -1;
            foreach (var fx in Object.FindObjectsOfType<BossSkillFxView>())
            {
                foreach (SpriteRenderer renderer in fx.GetComponentsInChildren<SpriteRenderer>())
                {
                    if (!renderer.enabled || renderer.sprite == null || renderer.sharedMaterial?.shader.name != "RevGame/Combat/BossSkill")
                    {
                        continue;
                    }
                    renderer.GetPropertyBlock(Block);
                    if (Block.isEmpty || Mathf.Abs(Block.GetFloat(ModeId)) > 0.1f)
                    {
                        continue;
                    }
                    Visible.Add(BoardPos.FromWorldPosition(renderer.transform.position, Consts.CellSize, Consts.BoardOriginOffset));
                    progress = Mathf.Max(progress, Block.GetFloat(ProgressId));
                }
            }
            return progress;
        }

        /// <summary>结束时解除更新和订阅，刷新并合上本次的帧记录。</summary>
        private static void End(string status)
        {
            EditorApplication.update -= Tick;
            RevEvent.RemoveAllByOwner(Owner);
            _trace?.Dispose();
            _trace = null;
            if (_host != null)
            {
                Object.Destroy(_host.gameObject);
                _host = null;
            }
            _status = status;
        }
    }
}
