using System;
using System.Reflection;
using Revolution.Editor;

namespace RevGame.Editor
{
    /// <summary>项目 Editor 自动化动作桥，调用固定的背景取证入口。</summary>
    public static class BackgroundWikiLiveAutomation
    {
        /// <summary>接收一次完整背景取证，完成由 State 报告。</summary>
        [RevAutomationAction("game.wiki.backgrounds.begin", Environment = "play", Keys = new string[0], Description = "正式游玩并采集大厅、六章与无尽的当前背景")]
        public static object Begin(RevAutomationRequest request)
        {
            return Invoke("Begin");
        }

        /// <summary>只从正式选关跑第三章，方便交叉核对资源模式。</summary>
        [RevAutomationAction("game.wiki.backgrounds.lake", Environment = "play", Keys = new string[0], Description = "正式进入第三章并记录当前湖面")]
        public static object Lake(RevAutomationRequest request)
        {
            return Invoke("Lake");
        }

        /// <summary>返回本次真实取证进度、目录和回首页状态。</summary>
        [RevAutomationAction("game.wiki.backgrounds.state", Environment = "play", Keys = new string[0], Description = "读取背景实拍进度和取证结果")]
        public static object State(RevAutomationRequest request)
        {
            return Invoke("State");
        }

        /// <summary>请求收尾并从隔离场景回到大厅。</summary>
        [RevAutomationAction("game.wiki.backgrounds.cancel", Environment = "play", Keys = new string[0], Description = "停止背景取证并恢复大厅")]
        public static object Cancel(RevAutomationRequest request)
        {
            return Invoke("Cancel");
        }

        /// <summary>沿固定编译边界调用，保留内部异常的证据。</summary>
        private static object Invoke(string method)
        {
            var type = Type.GetType("RevGame.Editor.BackgroundWikiLiveCapture, Assembly-CSharp-Editor", true);
            try
            {
                return type.GetMethod(method, BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
            }
            catch (TargetInvocationException problem)
            {
                throw new InvalidOperationException(problem.InnerException?.Message ?? problem.Message, problem.InnerException ?? problem);
            }
        }
    }
}
