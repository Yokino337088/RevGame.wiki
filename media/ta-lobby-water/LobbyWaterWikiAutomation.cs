using System;
using System.Reflection;
using Revolution.Editor;

namespace RevGame.Editor
{
    /// <summary>用项目现有的 Editor 动作边界触发本次固定大厅取景。</summary>
    public static class LobbyWaterWikiAutomation
    {
        /// <summary>Play 中调用已知的比较入口，原样报告编译后接线或画面错误。</summary>
        [RevAutomationAction("game.wiki.lobby-water-capture", Environment = "play", Keys = new string[0], Description = "隔离大厅同相机固定2.5秒对照水波材质，完成后恢复原材质和参数块")]
        public static object Capture(RevAutomationRequest request)
        {
            Type type = Type.GetType("RevGame.Editor.LobbyWaterWikiCapture, Assembly-CSharp-Editor", true);
            try
            {
                return type.GetMethod("Capture", BindingFlags.Public | BindingFlags.Static).Invoke(null, null);
            }
            catch (TargetInvocationException error)
            {
                throw new InvalidOperationException(error.InnerException?.Message ?? error.Message, error.InnerException ?? error);
            }
        }
    }
}
