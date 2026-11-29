using System;
using System.Reflection;
using Revolution.Editor;

namespace RevGame.Editor
{
    /// <summary>把出生火焰取景接到 RevMCP 的 Editor 动作，运行时仍使用项目原来公开的落牌门面。</summary>
    public static class PieceBirthWikiAutomation
    {
        /// <summary>启动一次隔离 Play 实测。等待 state 返回终态才算有结果。</summary>
        [RevAutomationAction("game.wiki.piece-birth.begin", Environment = "play", Keys = new string[0], Description = "隔离远征真实落牌并拍摄出生火焰")]
        public static object Begin(RevAutomationRequest request)
        {
            return Invoke("Begin");
        }

        /// <summary>只读本次棋子、进度、画面和清理状态。</summary>
        [RevAutomationAction("game.wiki.piece-birth.state", Environment = "play", Keys = new string[0], Description = "读取远征棋子出生火焰实测")]
        public static object State(RevAutomationRequest request)
        {
            return Invoke("State");
        }

        /// <summary>请求停止取景，释放所有临时对象并回首页。</summary>
        [RevAutomationAction("game.wiki.piece-birth.cancel", Environment = "play", Keys = new string[0], Description = "请求停止出生火焰取景并恢复首页")]
        public static object Cancel(RevAutomationRequest request)
        {
            return Invoke("Cancel");
        }

        /// <summary>跨项目既有 Editor 程序集调用固定测试动作，并将真实失败还给工具。</summary>
        private static object Invoke(string name)
        {
            Type type = Type.GetType("RevGame.Editor.PieceBirthWikiCapture, Assembly-CSharp-Editor", true);
            try
            {
                return type.GetMethod(name, BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
            }
            catch (TargetInvocationException error)
            {
                throw new InvalidOperationException(error.InnerException?.Message ?? error.Message, error.InnerException ?? error);
            }
        }
    }
}
