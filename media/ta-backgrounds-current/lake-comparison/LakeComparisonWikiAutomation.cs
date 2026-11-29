using System;
using System.Reflection;
using Revolution.Editor;

namespace RevGame.Editor
{
    /// <summary>通过项目 Editor 连接执行第三章同机位取证。</summary>
    public static class LakeComparisonWikiAutomation
    {
        /// <summary>开始当前资源模式的第三章两相位取证，完成由 State 报告。</summary>
        [RevAutomationAction("game.wiki.lake-comparison.begin", Environment = "play", Keys = new string[0], Description = "正式进入第三章并拍摄同机位两相位")]
        public static object Begin(RevAutomationRequest request)
        {
            return Invoke("Begin");
        }

        /// <summary>返回本次真实取证进度、目录和回首页状态。</summary>
        [RevAutomationAction("game.wiki.lake-comparison.state", Environment = "play", Keys = new string[0], Description = "读取背景实拍进度和取证结果")]
        public static object State(RevAutomationRequest request)
        {
            return Invoke("State");
        }

        /// <summary>请求收尾并从隔离场景回到大厅。</summary>
        [RevAutomationAction("game.wiki.lake-comparison.cancel", Environment = "play", Keys = new string[0], Description = "停止背景取证并恢复大厅")]
        public static object Cancel(RevAutomationRequest request)
        {
            return Invoke("Cancel");
        }

        /// <summary>沿固定编译边界调用，保留内部异常的证据。</summary>
        private static object Invoke(string method)
        {
            var type = Type.GetType("RevGame.Editor.LakeComparisonWikiCapture, Assembly-CSharp-Editor", true);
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
