using System;
using System.Reflection;
using Revolution.Editor;

namespace RevGame.Editor
{
    /// <summary>把固定取景动作交给持有运行程序集引用的 Editor 夹具。</summary>
    public static class BossWarningWikiAutomation
    {
        /// <summary>开始当前隔离回合的只观察取景，等待正式预警触发。</summary>
        [RevAutomationAction("game.wiki.boss-warning.arm", Environment = "play", Keys = new string[0], Description = "监听隔离Play流星陨落并录制从预警到退场前的清理")]
        public static object Arm(RevAutomationRequest request)
        {
            return Invoke("Arm");
        }

        /// <summary>返回取景断言、阶段和原始画面目录。</summary>
        [RevAutomationAction("game.wiki.boss-warning.state", Environment = "play", Keys = new string[0], Description = "只读流星预警取景与正式程序集回执")]
        public static object State(RevAutomationRequest request)
        {
            return Invoke("State");
        }

        /// <summary>提前收回观察者，正式业务测试由其自身动作取消。</summary>
        [RevAutomationAction("game.wiki.boss-warning.cancel", Environment = "play", Keys = new string[0], Description = "解除流星预警取景订阅")]
        public static object Cancel(RevAutomationRequest request)
        {
            return Invoke("Cancel");
        }

        /// <summary>沿项目固定的程序集桥接找已知类，保留真实错误消息。</summary>
        private static object Invoke(string method)
        {
            var type = Type.GetType("RevGame.Editor.BossWarningWikiCapture, Assembly-CSharp-Editor", true);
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
