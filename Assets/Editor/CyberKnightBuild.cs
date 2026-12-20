using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
#if UNITY_POST_PROCESSING_STACK_V2
using UnityEngine.Rendering.PostProcessing;
#endif

namespace CyberKnight.Editor
{
    /// <summary>
    /// 一键打包 Windows 64 位独立 EXE（输出至 D:\CyberKnightFPS\Build\CyberKnightFPS.exe）：
    /// 自动生成入口场景、绑定独立版 PostProcessResources 资产并配置全屏与产品信息。
    /// </summary>
    public static class CyberKnightBuild
    {
        private const string ScenePath = "Assets/Scenes/CyberRoomDemo.unity";
        private const string BuildDir = "D:/CyberKnightFPS/Build";
        private const string ExePath = "D:/CyberKnightFPS/Build/CyberKnightFPS.exe";

        [MenuItem("CyberKnight/Build Windows EXE (D:\\CyberKnightFPS\\Build)")]
        public static void BuildWindowsExe()
        {
            PrepareResourcesAndScene();

            if (!Directory.Exists(BuildDir))
            {
                Directory.CreateDirectory(BuildDir);
            }

            PlayerSettings.companyName = "CyberKnightStudio";
            PlayerSettings.productName = "CyberKnightFPS";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.runInBackground = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[CyberKnightBuild] 开始打包 Windows 64 位 EXE -> {ExePath}");
            BuildReport report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[CyberKnightBuild] 打包成功！文件大小：{report.summary.totalSize / (1024f * 1024f):F1} MB -> {ExePath}");
            }
            else
            {
                Debug.LogError($"[CyberKnightBuild] 打包失败：{report.summary.result}，错误数：{report.summary.totalErrors}");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void PrepareResourcesAndScene()
        {
            // 1. 确保 Assets/Resources/CyberPostProcessConfig.asset 绑定了 PostProcessResources，使 EXE 拥有完整 Bloom
            if (!Directory.Exists("Assets/Resources"))
            {
                Directory.CreateDirectory("Assets/Resources");
            }

#if UNITY_POST_PROCESSING_STACK_V2
            const string cfgPath = "Assets/Resources/CyberPostProcessConfig.asset";
            var cfg = AssetDatabase.LoadAssetAtPath<CyberPostProcessConfig>(cfgPath);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<CyberPostProcessConfig>();
                AssetDatabase.CreateAsset(cfg, cfgPath);
            }

            var ppRes = AssetDatabase.LoadAssetAtPath<PostProcessResources>(
                "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
            if (ppRes == null)
            {
                string[] guids = AssetDatabase.FindAssets("t:PostProcessResources");
                if (guids != null && guids.Length > 0)
                {
                    ppRes = AssetDatabase.LoadAssetAtPath<PostProcessResources>(AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }

            if (ppRes != null)
            {
                cfg.resources = ppRes;
                EditorUtility.SetDirty(cfg);
            }
#endif

            // 1.5 生成/更新硬核科幻免费资产目录（Assets/Resources/SciFiAssetCatalog.asset）
            SciFiAssetCatalogBuilder.BuildOrUpdateCatalog();

            // 2. 确保入口场景存在且包含 GameBootstrap 与一个标准发光材质引用（防止 Standard Shader 变体被裁剪）
            if (!Directory.Exists("Assets/Scenes"))
            {
                Directory.CreateDirectory("Assets/Scenes");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootObj = new GameObject("GameBootstrap");
            bootObj.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, ScenePath);

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
