using System;
using System.Collections.Generic;
using System.IO;
using RevGame.Core;
using RevGame.Flow;
using RevGame.Services;
using RevGame.View;
using Revolution;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RevGame.Editor
{
    /// <summary>Wiki 教学专用。在隔离 Play 中用正式大厅相机做一次水面折射对照。</summary>
    public static class LobbyWaterWikiCapture
    {
        /// <summary>编辑态从正式材质复制的实验预设。Play 时只取其中的幅度值。</summary>
        private const string PreviewPath = "Assets/GameRes/Material/Lobby/LobbyWaterWikiPreview.mat";

        /// <summary>同一时刻用于两次渲染，避免把动画时间差当成幅度差。</summary>
        private const float FixedEffectTime = 2.5f;

        /// <summary>绑定已就绪大厅的临时材质并取回两张画面，完成或出错都恢复现场。</summary>
        public static object Capture()
        {
            GameFlow flow = RevServices.GetRequired<GameFlow>();
            if (!RevServices.GetRequired<StoryProgress>().IsIsolated ||
                flow.Screen != GameScreen.Home || flow.IsTransitioning || flow.IsStoryPlaying)
            {
                throw new InvalidOperationException("需要位于无对白和过场的隔离大厅");
            }

            LobbySceneView lobby = Object.FindObjectOfType<LobbySceneView>();
            if (lobby == null || !lobby.Ready)
            {
                throw new InvalidOperationException("正式大厅还未就绪");
            }

            // 只读取场景视图已经绑定的相机和渲染器，两个镜头使用同一批实时对象。
            var scene = new SerializedObject(lobby);
            var renderer = (MeshRenderer)scene.FindProperty("cottageRenderer").objectReferenceValue;
            var camera = (Camera)scene.FindProperty("lobbyCamera").objectReferenceValue;
            Material original = renderer.sharedMaterial;
            Material preset = AssetDatabase.LoadAssetAtPath<Material>(PreviewPath);
            if (original == null || preset == null || original.shader.name != "RevGame/Background/LobbyMagicCottage" ||
                !original.shader.isSupported || preset.shader.name != original.shader.name || !renderer.enabled)
            {
                throw new InvalidOperationException("大厅实际材质、实验预设或 Shader 支持性不符合条件");
            }

            int waterId = Shader.PropertyToID("_WaterAmount");
            int timeId = Shader.PropertyToID("_EffectTime");
            float beforeAmount = original.GetFloat(waterId);
            float afterAmount = preset.GetFloat(waterId);
            int width = Mathf.Min(camera.pixelWidth, 1600);
            int height = Mathf.RoundToInt(width / camera.aspect);

            var previousBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(previousBlock);
            var fixedBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(fixedBlock);
            fixedBlock.SetFloat(timeId, FixedEffectTime);

            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            Material trial = null;
            RenderTexture target = null;
            Texture2D readback = null;
            byte[] before;
            byte[] after;
            bool sameTextures;
            float appliedTime;
            try
            {
                trial = new Material(original);
                trial.SetFloat(waterId, afterAmount);
                sameTextures = trial.GetTexture("_ChapterTex") == original.GetTexture("_ChapterTex") &&
                    trial.GetTexture("_RegionMask") == original.GetTexture("_RegionMask") &&
                    trial.GetTexture("_NatureMask") == original.GetTexture("_NatureMask");
                target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
                readback = new Texture2D(width, height, TextureFormat.RGB24, false);
                camera.targetTexture = target;
                renderer.SetPropertyBlock(fixedBlock);
                before = RenderPng(camera, target, readback);

                // 本次只从预设取一个数。运行副本继续使用正式大厅实际加载的 GPU 素材。
                renderer.sharedMaterial = trial;
                renderer.GetPropertyBlock(fixedBlock);
                appliedTime = fixedBlock.GetFloat(timeId);
                after = RenderPng(camera, target, readback);
            }
            finally
            {
                // 先解绑现场，再归还临时纹理和本次创建的材质。
                renderer.sharedMaterial = original;
                renderer.SetPropertyBlock(previousBlock.isEmpty ? null : previousBlock);
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                if (target != null)
                {
                    RenderTexture.ReleaseTemporary(target);
                }
                if (readback != null)
                {
                    Object.Destroy(readback);
                }
                if (trial != null)
                {
                    Object.Destroy(trial);
                }
            }

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../..", ".codex/work/revgame-wiki-lobby-water-2026-11-29"));
            Directory.CreateDirectory(output);
            File.WriteAllBytes(Path.Combine(output, "lobby-water-before.png"), before);
            File.WriteAllBytes(Path.Combine(output, "lobby-water-after.png"), after);
            return new Dictionary<string, object>
            {
                ["scene"] = lobby.gameObject.scene.name,
                ["unityVersion"] = Application.unityVersion,
                ["graphicsApi"] = SystemInfo.graphicsDeviceType.ToString(),
                ["colorSpace"] = QualitySettings.activeColorSpace.ToString(),
                ["builtIn"] = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null,
                ["abInEditor"] = RevResBootstrap.UseABInEditor,
                ["actualAssetPath"] = AssetDatabase.GetAssetPath(original),
                ["shader"] = original.shader.name,
                ["width"] = width,
                ["height"] = height,
                ["beforeAmount"] = beforeAmount,
                ["afterAmount"] = afterAmount,
                ["time"] = appliedTime,
                ["sameTextures"] = sameTextures,
                ["restored"] = renderer.sharedMaterial == original && camera.targetTexture == previousTarget && RenderTexture.active == previousActive,
                ["output"] = output
            };
        }

        /// <summary>立即从大厅相机绘制到同一个目标，原样读出整幅 PNG 像素。</summary>
        private static byte[] RenderPng(Camera camera, RenderTexture target, Texture2D readback)
        {
            camera.Render();
            RenderTexture.active = target;
            readback.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
            readback.Apply(false);
            return readback.EncodeToPNG();
        }
    }
}
