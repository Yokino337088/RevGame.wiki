using System;
using System.Reflection;
using Revolution.Editor;

namespace RevGame.Editor
{
    /// <summary>把固定的棋子溶解取证动作接到项目现有 Editor 自动化边界。</summary>
    public static class PieceDissolveWikiAutomation
    {
        /// <summary>启动一轮隔离实测，终态由 state 提供。</summary>
        [RevAutomationAction("game.wiki.piece-dissolve.begin", Environment = "play", Keys = new string[0], Description = "启动隔离第一章棋子死亡与同实例出生取景")]
        public static object Begin(RevAutomationRequest request)
        {
            return Invoke("Begin");
        }

        /// <summary>返回回收与取景的实际断言。</summary>
        [RevAutomationAction("game.wiki.piece-dissolve.state", Environment = "play", Keys = new string[0], Description = "读取棋子溶解实测状态与帧路径")]
        public static object State(RevAutomationRequest request)
        {
            return Invoke("State");
        }

        /// <summary>请求退出本次取景，运行者负责完成清理。</summary>
        [RevAutomationAction("game.wiki.piece-dissolve.cancel", Environment = "play", Keys = new string[0], Description = "取消本次实验并请求恢复首页")]
        public static object Cancel(RevAutomationRequest request)
        {
            return Invoke("Cancel");
        }

        /// <summary>沿现有的程序集分层调用固定夹具并保留原始失败原因。</summary>
        private static object Invoke(string method)
        {
            Type type = Type.GetType("RevGame.Editor.PieceDissolveWikiCapture, Assembly-CSharp-Editor", true);
            try
            {
                return type.GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
            }
            catch (TargetInvocationException error)
            {
                throw new InvalidOperationException(error.InnerException?.Message ?? error.Message, error.InnerException ?? error);
            }
        }
    }
}
