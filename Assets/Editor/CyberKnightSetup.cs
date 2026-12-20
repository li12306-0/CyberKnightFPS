using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CyberKnight.Editor
{
    /// <summary>
    /// 编辑器自动配置：
    /// 1. 点击 Play 时自动最大化 Game 窗口（沉浸式全屏游玩），退出 Play 时自动还原；
    /// 2. 提供菜单一键生成并打开 Demo 场景。
    /// </summary>
    [InitializeOnLoad]
    public static class CyberKnightSetup
    {
        private const string AutoMaximizePrefKey = "CyberKnight_AutoFullscreenOnPlay";
        private static bool _wasMaximizedBeforePlay;

        static CyberKnightSetup()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static bool AutoMaximizeEnabled
        {
            get => EditorPrefs.GetBool(AutoMaximizePrefKey, true);
            set => EditorPrefs.SetBool(AutoMaximizePrefKey, value);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (!AutoMaximizeEnabled) return;

            var gameView = GetGameViewWindow();
            if (gameView == null) return;

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                _wasMaximizedBeforePlay = gameView.maximized;
                EditorApplication.delayCall += () =>
                {
                    if (EditorApplication.isPlaying && gameView != null)
                    {
                        gameView.maximized = true;
                        gameView.Focus();
                    }
                };
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                bool restore = _wasMaximizedBeforePlay;
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlaying && gameView != null)
                    {
                        gameView.maximized = restore;
                    }
                };
            }
        }

        private static EditorWindow GetGameViewWindow()
        {
            Type gameViewType = Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null) return null;

            var openWindows = Resources.FindObjectsOfTypeAll(gameViewType);
            if (openWindows != null && openWindows.Length > 0)
            {
                return openWindows[0] as EditorWindow;
            }

            return EditorWindow.GetWindow(gameViewType, false, "Game", false);
        }

        [MenuItem("CyberKnight/Setup & Open Demo Scene")]
        public static void SetupDemoScene()
        {
            const string scenesDir = "Assets/Scenes";
            const string scenePath = "Assets/Scenes/CyberRoomDemo.unity";

            if (!Directory.Exists(scenesDir))
            {
                Directory.CreateDirectory(scenesDir);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var bootObj = new GameObject("GameBootstrap");
            bootObj.AddComponent<GameBootstrap>();

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
            Debug.Log("[CyberKnight] Demo 场景已生成并打开，点击 Play 将自动全屏进入游戏！");
        }

        [MenuItem("CyberKnight/Toggle Auto-Fullscreen On Play")]
        public static void ToggleAutoFullscreen()
        {
            AutoMaximizeEnabled = !AutoMaximizeEnabled;
            Debug.Log($"[CyberKnight] 自动全屏进入游戏已{(AutoMaximizeEnabled ? "开启" : "关闭")}");
        }

        [MenuItem("CyberKnight/Toggle Auto-Fullscreen On Play", true)]
        private static bool ValidateToggleAutoFullscreen()
        {
            Menu.SetChecked("CyberKnight/Toggle Auto-Fullscreen On Play", AutoMaximizeEnabled);
            return true;
        }
    }
}
